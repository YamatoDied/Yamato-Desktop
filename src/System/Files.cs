using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace Yamato;

/// <summary>Files by name for the search: the names in the user's own folders (desktop, documents, downloads, pictures, music, videos), read by a background thread
/// soon after the start and when the search opens (again after 10 minutes). Only names and paths are kept, in memory; nothing is written anywhere.</summary>
static class Files
{
    sealed record Item(string N, string P, string Where, long T, bool Dir, bool Proj = false);
    static volatile bool real;   // the names come from the disk and not from a test
    static volatile Item[] all = Array.Empty<Item>(); static long builtAt = long.MinValue / 2; static int busy;
    public static volatile int Gen; public static bool Busy => busy == 1;
    const int Max = 30000, PerRoot = 8000, PerExtra = 1500, Depth = 5, InProject = 2;   // every folder has its own share: a huge Desktop must not push Downloads out of the search
    static readonly string[] marks = { ".git", "project.godot", "package.json", "Cargo.toml", "go.mod", "pubspec.yaml", "pyproject.toml", "requirements.txt", "CLAUDE.md" }, markExt = { ".sln", ".slnx", ".csproj", ".uproject", ".rbxlx" };
    static readonly HashSet<string> homeSkip = new(StringComparer.OrdinalIgnoreCase) { "Contacts", "Favorites", "Links", "Searches", "Saved Games", "3D Objects", "OneDrive", "IntelGraphicsProfiles", "Postman", "scoop", "go", "snap" };
    static readonly Dictionary<string, Item> used = new(StringComparer.OrdinalIgnoreCase);   // what was opened from the search, for the empty search; in memory only (AppUse keeps digests, not paths)
    static readonly HashSet<string> skip = new(StringComparer.OrdinalIgnoreCase) { "node_modules", "AppData", "$RECYCLE.BIN", "System Volume Information", "__pycache__", "obj", "bin", ".git", "Cache", "cache", "site-packages", "Windows", "Program Files", "Program Files (x86)", "Packages", ".venv", "venv", "dist", "build", "target", ".vs", ".idea", ".cache" };

    static readonly object indexLock = new();
    static int revision;
    public static void Clear()
    {
        lock (indexLock) { revision++; all = Array.Empty<Item>(); used.Clear(); builtAt = long.MinValue / 2; Gen++; }
    }
    public static void Warm()
    {
        if (Environment.TickCount64 - builtAt < 600000 || Interlocked.Exchange(ref busy, 1) == 1) return;
        builtAt = Environment.TickCount64; Gen++;
        int request = revision;
        new Thread(() => { try { Build(request); } catch (Exception e) { Log.Add("files: " + e.Message); } finally { busy = 0; Gen++; } }) { IsBackground = true, Name = "files", Priority = ThreadPriority.BelowNormal }.Start();
    }
    /// <summary>tests: made-up files instead of the user's</summary>
    public static void Fake(params string[] paths) { var l = new List<Item>(); foreach (string p in paths) l.Add(new Item(Path.GetFileName(p), p, Path.GetFileName(Path.GetDirectoryName(p)) ?? "", 0, false)); real = false; all = l.ToArray(); builtAt = Environment.TickCount64; Gen++; }

    static List<(string dir, string name)> Roots()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); var l = new List<(string, string)>();
        void Add(string d) { if (!string.IsNullOrEmpty(d) && Directory.Exists(d) && !l.Exists(x => string.Equals(Path.GetFullPath(x.Item1), Path.GetFullPath(d), StringComparison.OrdinalIgnoreCase))) l.Add((d, Path.GetFileName(d.TrimEnd(Path.DirectorySeparatorChar)))); }
        Add(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)); Add(Path.Combine(home, "Downloads"));
        Add(OperatingSystem.IsWindows() ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : Path.Combine(home, "Documents"));
        Add(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)); Add(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)); Add(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos));
        return l;
    }
    /// <summary>the user's own folders next to the known ones (C:\Users\me\MyProject): many keep their projects there</summary>
    static List<(string dir, string name)> Extras(List<(string dir, string name)> known)
    {
        var l = new List<(string, string)>(); string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        try
        {
            foreach (var d in new DirectoryInfo(home).EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint }))
                if (!d.Name.StartsWith('.') && !skip.Contains(d.Name) && !homeSkip.Contains(d.Name) && !known.Exists(x => string.Equals(Path.GetFullPath(x.dir), d.FullName, StringComparison.OrdinalIgnoreCase))) l.Add((d.FullName, d.Name));
        }
        catch (Exception err) { Log.Once("files: home folder", err); }
        return l;
    }
    static bool Marked(string dir)
    {
        try
        {
            foreach (string m in marks) if (File.Exists(Path.Combine(dir, m)) || m == ".git" && Directory.Exists(Path.Combine(dir, m))) return true;
            foreach (string f in Directory.EnumerateFiles(dir)) if (Array.IndexOf(markExt, Path.GetExtension(f).ToLowerInvariant()) >= 0) return true;
        }
        catch (Exception err) { Log.Once("files: project mark", err); }
        return false;
    }
    static void Build(int request)
    {
        var known = Roots(); var roots = new List<(string dir, string name, int share)>();
        foreach (var (d, n) in known) roots.Add((d, n, PerRoot)); int own = roots.Count;
        foreach (var (d, n) in Extras(known)) roots.Add((d, n, PerExtra));
        var o = new List<Item>(); var opt = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint, RecurseSubdirectories = false };
        int projects = 0;
        for (int ri = 0; ri < roots.Count; ri++)
        {
            var (root, rname, share) = roots[ri]; int limit = Math.Min(Max, o.Count + share);
            var queue = new Queue<(string d, string where, int depth, int inside)>();   // inside: -1 = not in a project, else how deep in one
            bool rp = false;
            if (ri >= own) { rp = Marked(root); if (rp) projects++; o.Add(new Item(rname, root, "~", Directory.GetLastWriteTimeUtc(root).Ticks, true, rp)); }
            queue.Enqueue((root, rname, 0, rp ? 0 : -1));
            while (queue.Count > 0 && o.Count < limit)
            {
                if (request != Volatile.Read(ref revision)) return;
                var (d, where, depth, inside) = queue.Dequeue();
                try
                {
                    foreach (FileSystemInfo f in new DirectoryInfo(d).EnumerateFileSystemInfos("*", opt))
                    {
                        bool dir = (f.Attributes & FileAttributes.Directory) != 0; string n = f.Name; if (n.StartsWith('.') || n.StartsWith('~')) continue;
                        if (dir && skip.Contains(n)) continue;
                        bool proj = dir && inside < 0 && Marked(f.FullName); if (proj) projects++;
                        o.Add(new Item(n, f.FullName, where, f.LastWriteTimeUtc.Ticks, dir, proj));
                        int deep = proj ? 0 : inside < 0 ? -1 : inside + 1;   // the source tree of a project is not what people look for: two levels are enough
                        if (dir && depth < Depth && deep < InProject) queue.Enqueue((f.FullName, where + Path.DirectorySeparatorChar + n, depth + 1, deep));
                        if (o.Count >= limit) break;
                    }
                }
                catch (Exception err) { Log.Once("files: scan folder", err); }
            }
        }
        var again = new List<Item>(); if (AppUse.Any) foreach (Item it in o) if (AppUse.Score(it.P) > 0) again.Add(it);
        lock (indexLock) { if (request != revision) return; used.Clear(); foreach (Item it in again) used[it.P] = it; real = true; all = o.ToArray(); builtAt = Environment.TickCount64; }
        Log.Add($"files: {o.Count} names read, {projects} projects");
    }
    /// <summary>deleted or renamed since the folders were read: such a row would open nothing</summary>
    static bool There(bool dir, string p) => !real || (dir ? Directory.Exists(p) : File.Exists(p));
    /// <summary>opened from the search: it is offered first next time</summary>
    public static void Touch(string path)
    {
        Item it = Array.Find(all, x => string.Equals(x.P, path, StringComparison.OrdinalIgnoreCase)); if (it == null) return;
        lock (indexLock) { used[path] = it; Gen++; }
    }
    /// <summary>what was opened from the search, the most used first</summary>
    public static List<(string n, string p, string where, bool dir, bool proj, float use)> Recent(int n)
    {
        var o = new List<(string n, string p, string where, bool dir, bool proj, float use)>();
        lock (indexLock) foreach (Item it in used.Values) { float s = AppUse.Score(it.P); if (s > 0) o.Add((it.N, it.P, it.Where, it.Dir, it.Proj, s)); }
        o.Sort((x, y) => y.use.CompareTo(x.use)); o.RemoveAll(x => !There(x.dir, x.p)); if (o.Count > n) o.RemoveRange(n, o.Count - n);
        return o;
    }
    /// <summary>the best n by the rank of Query; a project goes before a file of the same rank, then newer first. What was opened before moves up (history: the user lets Yamato remember)</summary>
    public static List<(string n, string p, string where, bool dir, bool proj, int r)> Find(string text, int n, bool history = true)
    {
        text = (text ?? "").Trim(); if (text.Length < 2 || n <= 0) return new();
        var q = new Query(text); Item[] a = all;
        var best = new List<(int r, long t, Item it)>(n + 1);
        int Worse((int r, long t, Item it) x, (int r, long t, Item it) y) => x.r != y.r ? x.r.CompareTo(y.r) : y.t.CompareTo(x.t);
        foreach (Item it in a)
        {
            if (!q.Hit(it.N, out int r)) continue;
            var cand = (r * 2 + (it.Proj ? 0 : 1), it.T, it);
            if (best.Count < n) { best.Add(cand); if (best.Count == n) best.Sort(Worse); }
            else if (Worse(cand, best[n - 1]) < 0)
            {
                best[n - 1] = cand;
                for (int k = n - 1; k > 0 && Worse(best[k], best[k - 1]) < 0; k--) (best[k], best[k - 1]) = (best[k - 1], best[k]);
            }
        }
        best.RemoveAll(b => !There(b.it.Dir, b.it.P));
        if (history && AppUse.Any) for (int i = 0; i < best.Count; i++) if (AppUse.Score(best[i].it.P) > 0) best[i] = (best[i].r - 3, best[i].t, best[i].it);
        best.Sort(Worse);
        var o = new List<(string, string, string, bool, bool, int)>(best.Count);
        foreach (var b in best) o.Add((b.it.N, b.it.P, b.it.Where, b.it.Dir, b.it.Proj, Math.Max(0, b.r / 2)));
        return o;
    }
}
