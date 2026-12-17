using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace Yamato;

/// <summary>Files by name for the search: the names in the user's own folders (desktop, documents, downloads, pictures, music, videos), read by a background thread
/// when the search opens (again after 10 minutes). Only names and paths are kept, in memory; nothing is written anywhere.</summary>
static class Files
{
    sealed record Item(string N, string P, string Where, long T, bool Dir);
    static volatile Item[] all = Array.Empty<Item>(); static long builtAt = long.MinValue / 2; static int busy;
    public static volatile int Gen; public static bool Busy => busy == 1;
    const int Max = 25000, Depth = 5;
    static readonly HashSet<string> skip = new(StringComparer.OrdinalIgnoreCase) { "node_modules", "AppData", "$RECYCLE.BIN", "System Volume Information", "__pycache__", "obj", "bin", ".git", "Cache", "cache", "site-packages", "Windows", "Program Files", "Program Files (x86)", "Packages", ".venv", "venv", "dist", "build", "target", ".vs", ".idea", ".cache" };

    static readonly object indexLock = new();
    static int revision;
    public static void Clear()
    {
        lock (indexLock) { revision++; all = Array.Empty<Item>(); builtAt = long.MinValue / 2; Gen++; }
    }
    public static void Warm()
    {
        if (Environment.TickCount64 - builtAt < 600000 || Interlocked.Exchange(ref busy, 1) == 1) return;
        builtAt = Environment.TickCount64; Gen++;
        int request = revision;
        new Thread(() => { try { Build(request); } catch (Exception e) { Log.Add("files: " + e.Message); } finally { busy = 0; Gen++; } }) { IsBackground = true, Name = "files", Priority = ThreadPriority.BelowNormal }.Start();
    }
    /// <summary>tests: made-up files instead of the user's</summary>
    public static void Fake(params string[] paths) { var l = new List<Item>(); foreach (string p in paths) l.Add(new Item(Path.GetFileName(p), p, Path.GetFileName(Path.GetDirectoryName(p)) ?? "", 0, false)); all = l.ToArray(); builtAt = Environment.TickCount64; Gen++; }

    static List<(string dir, string name)> Roots()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); var l = new List<(string, string)>();
        void Add(string d) { if (!string.IsNullOrEmpty(d) && Directory.Exists(d) && !l.Exists(x => string.Equals(Path.GetFullPath(x.Item1), Path.GetFullPath(d), StringComparison.OrdinalIgnoreCase))) l.Add((d, Path.GetFileName(d.TrimEnd(Path.DirectorySeparatorChar)))); }
        Add(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)); Add(Path.Combine(home, "Downloads"));
        Add(OperatingSystem.IsWindows() ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : Path.Combine(home, "Documents"));
        Add(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)); Add(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)); Add(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos));
        return l;
    }
    static void Build(int request)
    {
        var o = new List<Item>(); var opt = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint, RecurseSubdirectories = false };
        foreach (var (root, rname) in Roots())
        {
            var queue = new Queue<(string d, string where, int depth)>(); queue.Enqueue((root, rname, 0));
            while (queue.Count > 0 && o.Count < Max)
            {
                if (request != Volatile.Read(ref revision)) return;
                var (d, where, depth) = queue.Dequeue();
                try
                {
                    foreach (FileSystemInfo f in new DirectoryInfo(d).EnumerateFileSystemInfos("*", opt))
                    {
                        bool dir = (f.Attributes & FileAttributes.Directory) != 0; string n = f.Name; if (n.StartsWith('.') || n.StartsWith('~')) continue;
                        if (dir && skip.Contains(n)) continue;
                        o.Add(new Item(n, f.FullName, where, f.LastWriteTimeUtc.Ticks, dir));
                        if (dir && depth < Depth) queue.Enqueue((f.FullName, where + Path.DirectorySeparatorChar + n, depth + 1));
                        if (o.Count >= Max) break;
                    }
                }
                catch (Exception err) { Log.Once("files: scan folder", err); }
            }
        }
        lock (indexLock) { if (request != revision) return; all = o.ToArray(); builtAt = Environment.TickCount64; }
        Log.Add($"files: {o.Count} names read");
    }
    /// <summary>the best n: the name begins with the word, then a word in the name begins with it, then anywhere; newer first</summary>
    public static List<(string n, string p, string where, bool dir)> Find(string q, int n)
    {
        q = (q ?? "").Trim(); if (q.Length < 2 || n <= 0) return new();
        Item[] a = all;
        var best = new List<(int r, long t, Item it)>(n + 1);
        int Worse((int r, long t, Item it) x, (int r, long t, Item it) y) => x.r != y.r ? x.r.CompareTo(y.r) : y.t.CompareTo(x.t);
        foreach (Item it in a)
        {
            int i = it.N.IndexOf(q, StringComparison.OrdinalIgnoreCase); if (i < 0) continue;
            int r = i == 0 ? 0 : char.IsLetterOrDigit(it.N[i - 1]) ? 2 : 1;
            var cand = (r, it.T, it);
            if (best.Count < n) { best.Add(cand); if (best.Count == n) best.Sort(Worse); }
            else if (Worse(cand, best[n - 1]) < 0)
            {
                best[n - 1] = cand;
                for (int k = n - 1; k > 0 && Worse(best[k], best[k - 1]) < 0; k--) (best[k], best[k - 1]) = (best[k - 1], best[k]);
            }
        }
        if (best.Count > 1 && best.Count < n) best.Sort(Worse);
        var o = new List<(string, string, string, bool)>(best.Count);
        foreach (var b in best) o.Add((b.it.N, b.it.P, b.it.Where, b.it.Dir));
        return o;
    }
}
