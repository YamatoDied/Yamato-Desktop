using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace Yamato;

/// <summary>Windows for the dock and the bar: the open windows grouped by program, the programs of the Start menu, their icons, the sound, the keyboard layouts.
/// The same rules as the web host (YamatoHost.cs: TaskWins, AppList, Snd, DeskHide), so the ids of the programs are the same. COM only through its tables.</summary>
sealed unsafe class WinTasks : TaskSys
{
    static class N
    {
        [StructLayout(LayoutKind.Sequential)] public struct GTI { public int Cb, Flags; public nint Act, Focus, Cap, Menu, Move, Caret; public W32.RECT Rc; }
        [StructLayout(LayoutKind.Sequential)] public struct BMP { public int Type, W, H, Stride; public ushort Planes, Bits; public nint P; }
        [StructLayout(LayoutKind.Sequential)] public struct BIH { public int Size, W, H; public ushort Planes, Bits; public int Comp, Img, Xp, Yp, Used, Imp; }
        const string U = "user32.dll", K = "kernel32.dll", S = "shell32.dll";
        [DllImport(U, CharSet = CharSet.Unicode)] public static extern int GetWindowTextW(nint h, char* s, int n);
        [DllImport(U)] public static extern bool ShowWindowAsync(nint h, int c);
        [DllImport(U)] public static extern void keybd_event(byte vk, byte scan, uint f, nint x);
        [DllImport(U)] public static extern bool AllowSetForegroundWindow(int pid);
        [DllImport(U)] public static extern int GetKeyboardLayoutList(int n, nint* l);
        [DllImport(U)] public static extern nint GetKeyboardLayout(uint th);
        [DllImport(U)] public static extern bool GetGUIThreadInfo(uint th, ref GTI g);
        [DllImport(K, CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageNameW(nint p, int f, char* s, int* n);
        [DllImport(K, CharSet = CharSet.Unicode)] public static extern int GetApplicationUserModelId(nint p, int* n, char* s);
        [DllImport(K, CharSet = CharSet.Unicode)] public static extern int LCIDToLocaleName(uint l, char* s, int n, uint f);
        [DllImport(K, CharSet = CharSet.Unicode)] public static extern int GetLocaleInfoEx(string l, uint t, char* s, int n);
        [DllImport(S)] public static extern int SHGetPropertyStoreForWindow(nint h, Guid* iid, nint* o);
        [DllImport(S, CharSet = CharSet.Unicode)] public static extern int SHCreateItemFromParsingName(string p, nint bc, Guid* iid, nint* o);
        [DllImport(S)] public static extern int SHGetNameFromIDList(nint pidl, uint k, char** s);
        [DllImport("ole32.dll")] public static extern int PropVariantClear(byte* v);
        [DllImport("ole32.dll")] public static extern void CoTaskMemFree(void* p);
        [DllImport("gdi32.dll")] public static extern int GetObjectW(nint h, int n, void* o);
        [DllImport("gdi32.dll")] public static extern int GetDIBits(nint dc, nint b, uint a, uint n, void* bits, BIH* i, uint u);
    }
    readonly Win win; Thread th; readonly AutoResetEvent wake = new(false); readonly ConcurrentQueue<Action> jobs = new();
    readonly ConcurrentQueue<(string key, string path)> want = new(); readonly ConcurrentQueue<(string key, Pix p)> done = new(); readonly HashSet<string> asked = new();
    volatile bool askApps, askSnd, askNet, askWins, raising; long launchAt, trayUntil; HashSet<nint> before = new();
    readonly string custom; readonly uint me = (uint)Environment.ProcessId;
    public WinTasks(Win w) { win = w; custom = Path.Combine(w.DataDir, "apps-custom.txt"); }

    public override void Start()
    {
        if (th != null) return;
        th = new Thread(Work) { IsBackground = true, Name = "tasks" }; th.SetApartmentState(ApartmentState.STA); th.Start();   // the shell wants a single-threaded apartment
    }
    public override void Ask(string w) { if (w == "apps") askApps = true; else if (w == "snd") askSnd = true; else if (w == "net") askNet = true; else askWins = true; wake.Set(); }
    void Work()
    {
        long appsAt = -1000000, sndAt = -100000, netAt = -100000; int errors = 0;
        while (true)
        {
            while (jobs.TryDequeue(out Action a)) try { a(); } catch (Exception e) { Log.Add("tasks: " + e.Message); }
            try
            {
                long now = Environment.TickCount64; bool any = Live || Sound;
                if (hideBar && now > trayUntil) Tray(true);   // Explorer shows its taskbar again after some events (restart, Win+T, a display change); not while the hidden icons are shown on request
                if (askApps || any && (Apps.Count == 0 || now - appsAt > 120000)) { askApps = false; LoadApps(); appsAt = now; }
                if (Live || askWins || raising) { askWins = false; Scan(); }
                if (raising)   // a program was just started from the dock: its new window comes to the front (a started program otherwise opens behind the one that is open now)
                {
                    if (now - launchAt > 12000) raising = false;
                    else foreach (TWin w in Wins) if (!before.Contains(w.H) && !w.Min) { raising = false; Do("show", w.H); break; }
                }
                if (Sound || askSnd) { if (askSnd || now - sndAt > 2500) { askSnd = false; Snd(); sndAt = now; } Layouts(); }
                if (Sound && (askNet || now - netAt > 10000)) { askNet = false; NetNow(); netAt = now; }
                for (int i = 0; i < 6 && want.TryDequeue(out var q); i++) { Pix p = null; try { p = IconOf(q.path, 128); } catch (Exception) { } done.Enqueue((q.key, p)); Fresh = true; }
            }
            catch (Exception e) { if (errors++ < 8) Log.Add("tasks: " + e.Message); }
            wake.WaitOne(!want.IsEmpty || !jobs.IsEmpty ? 0 : Live || Sound || raising ? 280 : 3000);
        }
    }
    void Job(Action a) { jobs.Enqueue(a); wake.Set(); }

    /* ------------------------------------------------ the open windows ------------------------------------------------ */
    sealed class Known { public uint Pid; public TGroup G; public long At; }
    readonly Dictionary<nint, Known> known = new(); readonly Dictionary<string, TGroup> groups = new(); string sig = "";
    void Scan()
    {
        var l = new List<TWin>(); nint fg = W32.GetForegroundWindow(); if (fg != 0) { nint o = W32.GetAncestor(fg, 3); if (o != 0) fg = o; }
        W32.EnumWindows((h, _) =>
        {
            try
            {
                char* t = stackalloc char[300];
                if (!W32.IsWindowVisible(h)) return true; long ex = W32.GetWindowLongPtrW(h, -20); bool app = (ex & 0x40000) != 0;
                if (!app && ((ex & (0x80 | 0x08000000)) != 0 || W32.GetWindow(h, 4) != 0)) return true;            // a tool window, a window that never activates, an owned window
                if (W32.DwmGetWindowAttribute(h, 14, out int cl, 4) == 0 && cl != 0) return true;                  // cloaked: a sleeping Store program or another virtual desktop
                W32.GetWindowThreadProcessId(h, out uint pid); if (pid == me) return true;
                string c = W32.Class(h); if (c is "Progman" or "WorkerW" or "Windows.UI.Core.CoreWindow" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd") return true;
                int n = N.GetWindowTextW(h, t, 300); if (n <= 0) return true;
                bool min = W32.IsIconic(h); l.Add(new TWin { H = h, Title = new string(t, 0, n), Min = min, Act = h == fg && !min, G = GroupOf(h, pid).Id });
            }
            catch (Exception) { }
            return true;
        }, 0);
        if (known.Count > 400) known.Clear();
        l.Sort((a, b) => a.H.CompareTo(b.H));   // the order must not jump when another window comes to the front
        var s = new StringBuilder(); foreach (TWin w in l) s.Append(w.H).Append(w.G).Append(w.Title).Append(w.Min ? 'm' : '-').Append(w.Act ? 'a' : '-');
        string k = s.ToString(); if (k == sig) return; sig = k; Groups = new Dictionary<string, TGroup>(groups); Wins = l; Fresh = true;
    }
    TGroup GroupOf(nint h, uint pid)
    {
        long now = Environment.TickCount64;
        if (known.TryGetValue(h, out Known k) && k.Pid == pid && now - k.At < 5000) return k.G;   // asked again now and then: a browser names its window a moment after it appears
        string exe = ExeOf(pid), aum = WindowAum(h);
        if (!aum.Contains('!') && exe.Contains(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase)) { string st = StoreId(pid); if (st != "") aum = st; }
        string id = Hash(aum != "" ? aum : exe != "" ? exe : "pid" + pid);
        if (!groups.TryGetValue(id, out TGroup g)) { g = new TGroup { Id = id, Aum = aum, Exe = exe }; g.Pins = Match(aum, exe, out string n); g.Name = n ?? (exe != "" ? NameOf(exe) : ""); groups[id] = g; }
        known[h] = new Known { Pid = pid, G = g, At = now }; return g;
    }
    static string ExeOf(uint pid)
    {
        nint p = W32.OpenProcess(0x1000, false, pid); if (p == 0) return "";   // limited information: also for programs that run as administrator
        try { char* s = stackalloc char[1024]; int n = 1024; return N.QueryFullProcessImageNameW(p, 0, s, &n) ? new string(s, 0, n) : ""; } finally { W32.CloseHandle(p); }
    }
    static string StoreId(uint pid)
    {
        nint p = W32.OpenProcess(0x1000, false, pid); if (p == 0) return "";
        try { char* s = stackalloc char[256]; int n = 256; return N.GetApplicationUserModelId(p, &n, s) == 0 ? new string(s).TrimEnd('\0') : ""; } finally { W32.CloseHandle(p); }
    }
    static readonly Guid PsId = new("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), AumKey = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
    static string WindowAum(nint h) { Guid g = PsId; nint ps; if (N.SHGetPropertyStoreForWindow(h, &g, &ps) < 0 || ps == 0) return ""; try { return Prop(ps, AumKey, 5) ?? ""; } finally { Com.Free(ref ps); } }
    /// <summary>a text (or a number as text) from a property store</summary>
    static string Prop(nint ps, Guid f, uint id)
    {
        byte* key = stackalloc byte[20]; *(Guid*)key = f; *(uint*)(key + 16) = id; byte* v = stackalloc byte[24]; new Span<byte>(v, 24).Clear();
        if (((delegate* unmanaged<nint, byte*, byte*, int>)Com.Fn(ps, 5))(ps, key, v) < 0) return null;
        try { ushort vt = *(ushort*)v; char* p = *(char**)(v + 8); return vt == 31 && p != null ? new string(p) : vt == 19 ? (*(uint*)(v + 8)).ToString() : null; }
        finally { N.PropVariantClear(v); }
    }
    static readonly Dictionary<string, string> names = new();
    static string NameOf(string exe)
    {
        if (names.TryGetValue(exe, out string n)) return n;
        try { var v = FileVersionInfo.GetVersionInfo(exe); string d = (v.FileDescription ?? "").Trim(); n = d.Length > 0 && d.Length < 40 ? d : Path.GetFileNameWithoutExtension(exe); } catch (Exception) { n = Path.GetFileNameWithoutExtension(exe); }
        return names[exe] = n;
    }

    public override void Do(string a, nint h)
    {
        if (a == "desk") { Keys(0x5B, 0x44); return; }   // Win + D: every window goes away, again = they come back
        if (h == 0 || !W32.IsWindow(h)) return;
        if (a == "min") N.ShowWindowAsync(h, 6);
        else if (a == "close") W32.PostMessageW(h, 0x112, 0xF060, 0);   // SC_CLOSE: the program asks about unsaved work as usual
        else { if (W32.IsIconic(h)) N.ShowWindowAsync(h, 9); N.keybd_event(0xFC, 0, 0, 0); N.keybd_event(0xFC, 0, 2, 0); W32.SetForegroundWindow(h); }   // VK_NONAME: Windows lets only the program with the last input change the front window
        Ask("wins");
    }
    /// <summary>Explorer starts the program, not this one: a program started here would be its child</summary>
    public override void Tool(string file, string args)
    {
        Job(() =>
        {
            try
            {
                var seen = new HashSet<nint>(); foreach (TWin w in Wins) seen.Add(w.H); before = seen; launchAt = Environment.TickCount64; raising = true; N.AllowSetForegroundWindow(-1); wake.Set();
                using var p = Process.Start(new ProcessStartInfo(file, args ?? "") { UseShellExecute = true });
            }
            catch (Exception e) { Log.Add("tool " + file + ": " + e.Message); }
        });
    }
    public override void Launch(string path)
    {
        try
        {
            var seen = new HashSet<nint>(); foreach (TWin w in Wins) seen.Add(w.H); before = seen; launchAt = Environment.TickCount64; raising = true; N.AllowSetForegroundWindow(-1); wake.Set();   // ASFW_ANY: the new program may take the front
            string ex = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            using var p = Process.Start(new ProcessStartInfo(ex, path.Equals(ex, StringComparison.OrdinalIgnoreCase) ? "" : "\"" + path + "\"") { UseShellExecute = false });
        }
        catch (Exception e)
        {
            Log.Add("start: " + e.Message);
            try { using var q = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch (Exception e2) { Log.Add("start 2: " + e2.Message); }
        }
    }

    /* ------------------------------------------------ the programs of the list ------------------------------------------------ */
    static readonly Regex Junk = new(@"uninstall|deinstall|\bremove\b|readme|read me|\bhelp\b|documentation|\bmanual\b|licen[cs]e|release notes|revision history|changelog|what'?s new|what is new|web ?site|\bsupport\b|\bdebug|\bguide\b|reference|\bsamples?\b|\bexamples?\b|\bfaq\b|^install |^x \(|report a problem|reset settings|command prompt for|tools for|native tools|cross tools|\bmodule docs\b|\bmanuals\b|\btestnet\b|деінстал|удалить|видалити|сайт", RegexOptions.IgnoreCase);
    static readonly Regex JunkDir = new(@"^(administrative tools|windows tools|system tools|accessibility|windows kits|visual studio tools|maintenance|startup|windows powershell|windows administrative tools)$", RegexOptions.IgnoreCase), StoreRe = new(@"^[\w.\-]+![\w.\-]+$");
    static void Dir(string dir, string kind, Dictionary<string, TApp> seen, int depth)
    {
        if (depth > 4 || string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
        try
        {
            foreach (string f in Directory.GetFiles(dir))
            {
                string e = Path.GetExtension(f).ToLowerInvariant(); if (e != ".lnk" && e != ".url" && e != ".appref-ms") continue;
                string n = Path.GetFileNameWithoutExtension(f).Trim(); if (n.Length == 0 || Junk.IsMatch(n) || seen.ContainsKey(n.ToLowerInvariant())) continue;
                seen[n.ToLowerInvariant()] = new TApp { Name = n, Path = f, Kind = kind, Id = Hash(f) };
            }
            foreach (string d in Directory.GetDirectories(dir)) if (!JunkDir.IsMatch(Path.GetFileName(d))) Dir(d, kind, seen, depth + 1);
        }
        catch (Exception) { }
    }
    void LoadApps()
    {
        var seen = new Dictionary<string, TApp>(); string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows), sys = Environment.GetFolderPath(Environment.SpecialFolder.System);
        Dir(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "desk", seen, 3); Dir(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "desk", seen, 3);
        Dir(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "start", seen, 0); Dir(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "start", seen, 0);
        void Sys(string n, string run) { if (!seen.ContainsKey(n.ToLowerInvariant())) seen[n.ToLowerInvariant()] = new TApp { Name = n, Path = run, Kind = "sys", Id = Hash("sys:" + run) }; }
        Sys("File Explorer", Path.Combine(win, "explorer.exe")); Sys("Settings", "ms-settings:"); Sys("Task Manager", Path.Combine(sys, "taskmgr.exe")); Sys("Calculator", Path.Combine(sys, "calc.exe"));
        foreach (var (n, aum) in Store()) { string k = n.ToLowerInvariant(); if (!seen.ContainsKey(k)) { string p = @"shell:AppsFolder\" + aum; seen[k] = new TApp { Name = n, Path = p, Kind = "store", Id = Hash(p) }; } }
        try { if (File.Exists(custom)) foreach (string line in File.ReadAllLines(custom, Encoding.UTF8)) { string[] p = line.Split('\t'); if (p.Length < 2 || p[0].Trim() == "") continue; string path = p[0].Trim(), id = Hash("custom:" + path); seen["custom:" + id] = new TApp { Path = path, Name = p[1].Trim() != "" ? p[1].Trim() : Path.GetFileNameWithoutExtension(path), Kind = "custom", Id = id }; } } catch (Exception) { }
        var l = new List<TApp>(seen.Values); l.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        Apps = l; foreach (TGroup g in groups.Values) g.Pins = Match(g.Aum, g.Exe, out _); known.Clear(); sig = ""; Fresh = true;
    }
    static readonly Guid ItemId = new("43826d1e-e718-42ee-bc55-a1e261c37bfe"), EnumItems = new("94f60519-2850-4924-aa5a-d15e84868039"), EnumId = new("70629033-e363-4a28-a567-0db78006e6d7");
    List<(string, string)> store; long storeAt = -10000000;
    /// <summary>programs of the Microsoft Store have no shortcut file: the Applications folder of the shell lists them</summary>
    List<(string name, string aum)> Store()
    {
        if (store != null && Environment.TickCount64 - storeAt < 900000) return store;
        var l = new List<(string, string)>(); nint folder = 0, en = 0; Guid ii = ItemId, bh = EnumItems, ei = EnumId;
        try
        {
            if (N.SHCreateItemFromParsingName("shell:AppsFolder", 0, &ii, &folder) < 0) return l;
            if (((delegate* unmanaged<nint, nint, Guid*, Guid*, nint*, int>)Com.Fn(folder, 3))(folder, 0, &bh, &ei, &en) < 0) return l;
            for (int i = 0; i < 1500; i++)
            {
                nint it; uint got; if (((delegate* unmanaged<nint, uint, nint*, uint*, int>)Com.Fn(en, 3))(en, 1, &it, &got) != 0 || got == 0) break;
                try { string p = Name(it, 0x80018001), n = Name(it, 0); if (p != null && n != null && StoreRe.IsMatch(p) && !Junk.IsMatch(n)) l.Add((n.Trim(), p)); } finally { Com.Free(ref it); }
            }
        }
        catch (Exception) { }
        finally { Com.Free(ref en); Com.Free(ref folder); }
        store = l; storeAt = Environment.TickCount64; return l;
    }
    static string Name(nint item, uint kind) { char* s = null; if (((delegate* unmanaged<nint, uint, char**, int>)Com.Fn(item, 5))(item, kind, &s) < 0 || s == null) return null; string r = new(s); N.CoTaskMemFree(s); return r; }
    public override string AddPath(string path, string name)
    {
        try
        {
            var lines = File.Exists(custom) ? new List<string>(File.ReadAllLines(custom, Encoding.UTF8)) : new List<string>();
            if (!lines.Exists(x => x.Split('\t')[0].Trim().Equals(path, StringComparison.OrdinalIgnoreCase))) { lines.Add(path + "\t" + name.Replace('\t', ' ')); File.WriteAllLines(custom, lines, new UTF8Encoding(false)); }
        }
        catch (Exception e) { Log.Add("add a program: " + e.Message); }
        string id = Hash("custom:" + path); var l = new List<TApp>(Apps); if (!l.Exists(a => a.Id == id)) { l.Add(new TApp { Id = id, Name = name, Path = path, Kind = "custom" }); Apps = l; }
        Ask("apps"); return id;
    }

    /* ---- which program of the list an open window belongs to (a shortcut is read: its file, arguments, application id) ---- */
    sealed class Key { public string Aum = "", Exe = "", Sq = ""; }
    readonly Dictionary<string, Key> keys = new();
    static readonly Regex Squirrel = new("--processstart(?:andwait)?[= ]+\"?([^\\s\"]+\\.exe)"), Helper = new(@"\\(cmd|powershell|pwsh|explorer|rundll32|mmc|chrome_proxy|msedge_proxy|wscript|javaw?|pythonw?)\.exe$");
    static Key Resolve(string p)
    {
        var k = new Key();
        if (p.StartsWith(@"shell:AppsFolder\", StringComparison.OrdinalIgnoreCase)) k.Aum = p.Substring(17).ToLowerInvariant();
        else if (p == "ms-settings:") k.Aum = "windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel";
        else if (p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) k.Exe = p.ToLowerInvariant();
        else if (p.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            nint sl = Com.New("00021401-0000-0000-C000-000000000046", "000214F9-0000-0000-C000-000000000046"), pf = 0, ps = 0; if (sl == 0) return k;
            try
            {
                pf = Com.Query(sl, "0000010b-0000-0000-C000-000000000046"); if (pf == 0) return k;
                fixed (char* f = p) if (((delegate* unmanaged<nint, char*, uint, int>)Com.Fn(pf, 5))(pf, f, 0) < 0) return k;
                char* s = stackalloc char[1024]; s[0] = '\0'; ((delegate* unmanaged<nint, char*, int, void*, uint, int>)Com.Fn(sl, 3))(sl, s, 1024, null, 0); k.Exe = new string(s).ToLowerInvariant();
                s[0] = '\0'; ((delegate* unmanaged<nint, char*, int, int>)Com.Fn(sl, 10))(sl, s, 1024); string ar = new string(s).ToLowerInvariant();
                ps = Com.Query(sl, PsId.ToString()); if (ps != 0) k.Aum = (Prop(ps, AumKey, 5) ?? "").ToLowerInvariant();
                if (k.Aum == "" && k.Exe == "")   // a shortcut of a Store program has no file behind it, only a shell item
                {
                    nint il = 0; if (((delegate* unmanaged<nint, nint*, int>)Com.Fn(sl, 4))(sl, &il) >= 0 && il != 0) { char* nm; if (N.SHGetNameFromIDList(il, 0x80018001, &nm) >= 0 && nm != null) { string tp = new(nm); if (tp.Contains('!')) k.Aum = tp.ToLowerInvariant(); N.CoTaskMemFree(nm); } N.CoTaskMemFree((void*)il); }
                }
                Match m = Squirrel.Match(ar);   // Discord and others: Update.exe starts the program
                if (m.Success) { k.Sq = m.Groups[1].Value; k.Exe = Path.GetDirectoryName(k.Exe) + "\\"; }
                else if (ar.Trim() != "" && k.Aum == "" && Helper.IsMatch(k.Exe)) k.Exe = "";   // a script or a web page, not the program itself
            }
            catch (Exception) { }
            finally { Com.Free(ref ps); Com.Free(ref pf); Com.Free(ref sl); }
        }
        return k;
    }
    /// <summary>the ids of the list (and the pins) that start this program; name = how the list calls it</summary>
    string[] Match(string aum, string exe, out string name)
    {
        name = null; aum = (aum ?? "").ToLowerInvariant(); exe = (exe ?? "").ToLowerInvariant(); var all = new List<(string id, string path, string n)>();
        foreach (TApp a in Apps) all.Add((a.Id, a.Path, a.Name)); foreach (var p in Pins) if (!all.Exists(x => x.id == p.id)) all.Add((p.id, p.path, null));
        var r = new List<string>();
        for (int pass = 0; pass < 3 && r.Count == 0; pass++)   // 0: the same application id, 1: the same file, 2: a helper of the same program (steam.exe -> steamwebhelper.exe)
            foreach (var it in all)
            {
                if (!keys.TryGetValue(it.id, out Key k)) keys[it.id] = k = Resolve(it.path); bool ok = false;
                if (pass == 0) ok = aum != "" && k.Aum == aum;
                else if (aum.Contains("_crx_") || exe == "" || k.Exe == "") continue;
                else if (pass == 1) ok = k.Sq != "" ? exe.StartsWith(k.Exe) && exe.EndsWith("\\" + k.Sq) : k.Exe == exe;
                else if (k.Sq == "" && k.Exe.EndsWith(".exe") && !exe.Contains("steamapps")) { string d = Path.GetDirectoryName(k.Exe), b = Path.GetFileNameWithoutExtension(k.Exe); ok = b.Length > 3 && exe.StartsWith(d + "\\") && Path.GetFileName(exe).StartsWith(b); }
                if (ok) { r.Add(it.id); name ??= it.n; }
            }
        return r.ToArray();
    }

    /* ------------------------------------------------ icons: 128 px with their own transparency ------------------------------------------------ */
    public override void Want(string key, string path) { lock (asked) if (!asked.Add(key)) return; want.Enqueue((key, path)); wake.Set(); }
    public override bool Take(out string key, out Pix p) { bool ok = done.TryDequeue(out var d); key = d.key; p = d.p; return ok; }
    static readonly Guid Factory = new("bcc18b79-ba16-442f-80c4-8a59c30c463b");
    static Pix IconOf(string path, int size)
    {
        if (string.IsNullOrEmpty(path)) return null; if (path == "ms-settings:") path = @"shell:AppsFolder\windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel";
        Guid g = Factory; nint f = 0, hb = 0; if (N.SHCreateItemFromParsingName(path, 0, &g, &f) < 0 || f == 0) return null;
        try
        {
            long sz = (uint)size | (long)size << 32; if (((delegate* unmanaged<nint, long, int, nint*, int>)Com.Fn(f, 3))(f, sz, 4, &hb) < 0 || hb == 0) return null;   // ICONONLY
            N.BMP b; if (N.GetObjectW(hb, sizeof(N.BMP), &b) == 0 || b.W <= 0 || b.H == 0) return null; int w = b.W, h = Math.Abs(b.H);
            var px = new byte[w * h * 4]; var bi = new N.BIH { Size = sizeof(N.BIH), W = w, H = -h, Planes = 1, Bits = 32 }; nint dc = W32.GetDC(0);
            try { fixed (byte* p = px) if (N.GetDIBits(dc, hb, 0, (uint)h, p, &bi, 0) == 0) return null; } finally { W32.ReleaseDC(0, dc); }
            bool alpha = false; for (int i = 3; i < px.Length; i += 4) if (px[i] != 0) { alpha = true; break; }
            for (int i = 0; i < px.Length; i += 4)   // BGRA with the colour multiplied by alpha -> RGBA as it is
            {
                byte bl = px[i], gr = px[i + 1], re = px[i + 2], a = alpha ? px[i + 3] : (byte)255; int k = a == 0 ? 0 : 255 * 256 / a;
                px[i] = (byte)Math.Min(255, alpha ? re * k >> 8 : re); px[i + 1] = (byte)Math.Min(255, alpha ? gr * k >> 8 : gr); px[i + 2] = (byte)Math.Min(255, alpha ? bl * k >> 8 : bl); px[i + 3] = a;
            }
            return new Pix { D = px, W = w, H = h };
        }
        finally { if (hb != 0) W32.DeleteObject(hb); Com.Free(ref f); }
    }

    /* ------------------------------------------------ the sound ------------------------------------------------ */
    const string EnumCls = "BCDE0395-E52F-467C-8E3D-C4579291692E", EnumIid = "A95664D2-9614-4F35-A746-DE8DB63617E6", VolIid = "5CDF2C82-841E-4546-9722-0CF74078229A";
    static readonly Guid NameKey = new("a45c254e-df1c-4efd-8020-67d146a850e0"), HwKey = new("026e516e-b814-414b-83cd-856d6fef4822"), FormKey = new("1da5d803-d492-4edd-8c23-e0c0ffee7f0e");
    static nint Act(nint dev, string iid) { if (dev == 0) return 0; Guid g = new(iid); nint o; return ((delegate* unmanaged<nint, Guid*, int, nint, nint*, int>)Com.Fn(dev, 3))(dev, &g, 23, 0, &o) >= 0 ? o : 0; }
    static string DevId(nint d) { char* p = null; ((delegate* unmanaged<nint, char**, int>)Com.Fn(d, 5))(d, &p); string s = p == null ? "" : new string(p); N.CoTaskMemFree(p); return s; }
    static nint Default(nint en) { nint d = 0; ((delegate* unmanaged<nint, int, int, nint*, int>)Com.Fn(en, 4))(en, 0, 1, &d); return d; }
    void Snd()
    {
        nint en = Com.New(EnumCls, EnumIid), def = 0, vol = 0, col = 0; if (en == 0) return;
        try
        {
            def = Default(en); string did = def != 0 ? DevId(def) : ""; vol = Act(def, VolIid);
            if (vol != 0) { float v; int m; ((delegate* unmanaged<nint, float*, int>)Com.Fn(vol, 9))(vol, &v); ((delegate* unmanaged<nint, int*, int>)Com.Fn(vol, 15))(vol, &m); if (!volBusy) { Vol = v; Mute = m != 0; } }
            else Vol = -1;
            var l = new List<TOut>(); uint n = 0;
            if (((delegate* unmanaged<nint, int, int, nint*, int>)Com.Fn(en, 3))(en, 0, 1, &col) >= 0 && col != 0 && ((delegate* unmanaged<nint, uint*, int>)Com.Fn(col, 3))(col, &n) >= 0)
                for (uint i = 0; i < n && i < 24; i++)
                {
                    nint d = 0, ps = 0; if (((delegate* unmanaged<nint, uint, nint*, int>)Com.Fn(col, 4))(col, i, &d) < 0 || d == 0) continue;
                    try
                    {
                        var o = new TOut { Id = DevId(d) }; o.Def = o.Id == did;
                        if (((delegate* unmanaged<nint, int, nint*, int>)Com.Fn(d, 4))(d, 0, &ps) >= 0 && ps != 0)
                        {
                            string desc = Prop(ps, NameKey, 2) ?? "", hw = Prop(ps, HwKey, 2) ?? ""; int.TryParse(Prop(ps, FormKey, 0), out int form); hw = Regex.Replace(hw, @"\s*(Stereo|Hands-Free.*)$", "").Trim();
                            bool head = form is 3 or 5 || Regex.IsMatch(desc + " " + hw, "head|навуш|buds|airpods|гарнітур", RegexOptions.IgnoreCase);
                            o.Name = hw != "" && hw != desc ? desc + " (" + hw + ")" : desc; o.Kind = head ? 1 : form is 8 or 9 ? 2 : 0;
                        }
                        if (o.Name != "") l.Add(o);
                    }
                    finally { Com.Free(ref ps); Com.Free(ref d); }
                }
            string s = Vol.ToString("0.00") + Mute; foreach (TOut o in l) s += o.Id + o.Def; if (s != sndSig) { sndSig = s; Outs = l; Fresh = true; }
        }
        finally { Com.Free(ref col); Com.Free(ref vol); Com.Free(ref def); Com.Free(ref en); }
    }
    volatile bool volBusy; float volTo = -1; int muteTo = -1; string sndSig = "";
    /// <summary>a slider sends many values: only the newest is set</summary>
    void VolJob()
    {
        float v; int m; lock (jobs) { v = volTo; m = muteTo; volTo = -1; muteTo = -1; } if (v < 0 && m < 0) return;
        nint en = Com.New(EnumCls, EnumIid), def = 0, vol = 0; if (en == 0) return;
        try { def = Default(en); vol = Act(def, VolIid); if (vol == 0) return; if (v >= 0) ((delegate* unmanaged<nint, float, Guid*, int>)Com.Fn(vol, 7))(vol, Math.Clamp(v, 0, 1), null); if (m >= 0) ((delegate* unmanaged<nint, int, Guid*, int>)Com.Fn(vol, 14))(vol, m, null); }
        finally { Com.Free(ref vol); Com.Free(ref def); Com.Free(ref en); volBusy = false; }
    }
    public override void SetVol(float v) { Vol = Math.Clamp(v, 0, 1); volBusy = true; lock (jobs) volTo = Vol; if (v > 0 && Mute) { Mute = false; lock (jobs) muteTo = 0; } Job(VolJob); }
    /* ------------------------------------------------ the volume mixer: one line for every program that makes sound (IAudioSessionManager2 of the default device) ------------------------------------------------ */
    const string SessMgrIid = "77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F", Ctl2Iid = "BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D", SimpleVolIid = "87CE5498-68D6-44E5-9215-6DA47EF883D8";
    /// <summary>calls f for every session of the default device that is not expired: its volume object, its process, is it the system sounds, is it playing now</summary>
    static void EachSession(Action<nint, uint, bool, bool> f)
    {
        nint en = Com.New(EnumCls, EnumIid), def = 0, mgr = 0, se = 0; if (en == 0) return;
        try
        {
            def = Default(en); mgr = Act(def, SessMgrIid); if (mgr == 0) return;
            if (((delegate* unmanaged<nint, nint*, int>)Com.Fn(mgr, 5))(mgr, &se) < 0 || se == 0) return;
            int n = 0; ((delegate* unmanaged<nint, int*, int>)Com.Fn(se, 3))(se, &n);
            for (int i = 0; i < n && i < 48; i++)
            {
                nint sc = 0, c2 = 0, sv = 0;
                try
                {
                    if (((delegate* unmanaged<nint, int, nint*, int>)Com.Fn(se, 4))(se, i, &sc) < 0 || sc == 0) continue;
                    int state = 0; ((delegate* unmanaged<nint, int*, int>)Com.Fn(sc, 3))(sc, &state); if (state == 2) continue;   // 0 inactive, 1 active, 2 expired
                    c2 = Com.Query(sc, Ctl2Iid); sv = Com.Query(sc, SimpleVolIid); if (c2 == 0 || sv == 0) continue;
                    uint pid = 0; ((delegate* unmanaged<nint, uint*, int>)Com.Fn(c2, 14))(c2, &pid);
                    bool sys = ((delegate* unmanaged<nint, int>)Com.Fn(c2, 15))(c2) == 0;   // IsSystemSoundsSession: S_OK = yes
                    f(sv, pid, sys, state == 1);
                }
                finally { Com.Free(ref sv); Com.Free(ref c2); Com.Free(ref sc); }
            }
        }
        finally { Com.Free(ref se); Com.Free(ref mgr); Com.Free(ref def); Com.Free(ref en); }
    }
    static string ProcName(uint pid)
    {
        try { using var p = Process.GetProcessById((int)pid); string n = p.ProcessName; return n.Length > 0 ? char.ToUpperInvariant(n[0]) + n.Substring(1) : ""; } catch (Exception) { return ""; }
    }
    long mixAt; volatile bool mixBusy;
    public override void ScanMix()
    {
        long now = Environment.TickCount64; if (mixBusy || now - mixAt < 1000) return; mixBusy = true; mixAt = now;
        Job(() =>
        {
            try
            {
                var by = new Dictionary<string, TMix>(); var l = new List<TMix>();
                EachSession((sv, pid, sys, act) =>
                {
                    float v = 1; int m = 0; ((delegate* unmanaged<nint, float*, int>)Com.Fn(sv, 4))(sv, &v); ((delegate* unmanaged<nint, int*, int>)Com.Fn(sv, 6))(sv, &m);
                    string name = sys ? "" : ProcName(pid); if (!sys && name == "") return;
                    string key = sys ? "sys" : name;
                    if (by.TryGetValue(key, out TMix x)) { x.Id += "," + pid; x.Vol = Math.Max(x.Vol, v); x.Mute &= m != 0; x.Active |= act; }   // a browser: all its sessions are one line
                    else { x = new TMix { Id = sys ? "sys" : pid.ToString(), Name = name, Vol = v, Mute = m != 0, Sys = sys, Active = act }; by[key] = x; l.Add(x); }
                });
                l.Sort((a, b) => a.Active != b.Active ? (a.Active ? -1 : 1) : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase)); Mix = l; Fresh = true;
            }
            catch (Exception e) { Log.Add("mixer: " + e.Message); }
            mixBusy = false;
        });
    }
    public override void SetMix(string id, float vol, bool mute)
    {
        foreach (TMix x in Mix) if (x.Id == id) { x.Vol = vol; x.Mute = mute; }   // the slider follows the hand at once
        Job(() =>
        {
            try
            {
                var pids = new HashSet<uint>(); foreach (string s in id.Split(',')) if (uint.TryParse(s, out uint u)) pids.Add(u);
                EachSession((sv, pid, sys, act) =>
                {
                    if (!(id == "sys" ? sys : !sys && pids.Contains(pid))) return;
                    ((delegate* unmanaged<nint, float, Guid*, int>)Com.Fn(sv, 3))(sv, Math.Clamp(vol, 0, 1), null); ((delegate* unmanaged<nint, int, Guid*, int>)Com.Fn(sv, 5))(sv, mute ? 1 : 0, null);
                });
            }
            catch (Exception e) { Log.Add("mixer set: " + e.Message); }
        });
    }
    public override void SetMute(bool m) { Mute = m; volBusy = true; lock (jobs) muteTo = m ? 1 : 0; Job(VolJob); }
    public override void UseOut(string id)
    {
        Job(() =>
        {
            nint p = Com.New("870af99c-171d-4f9e-af0d-e63df40c2bc9", "f8679f50-850a-41cf-9c72-430f290290c8"); if (p == 0) return;   // the policy of the sound panel of Windows (SetDefaultEndpoint)
            try { fixed (char* s = id) for (int r = 0; r < 3; r++) ((delegate* unmanaged<nint, char*, int, int>)Com.Fn(p, 13))(p, s, r); } finally { Com.Free(ref p); }
            Snd();
        });
    }

    /* ------------------------------------------------ keyboard layouts, network ------------------------------------------------ */
    static nint Focus() { var g = new N.GTI { Cb = sizeof(N.GTI) }; return N.GetGUIThreadInfo(0, ref g) && g.Focus != 0 ? g.Focus : W32.GetForegroundWindow(); }
    void Layouts()
    {
        nint* a = stackalloc nint[16]; int n = N.GetKeyboardLayoutList(16, a); nint cur = N.GetKeyboardLayout(W32.GetWindowThreadProcessId(Focus(), out _));
        var l = Langs; bool same = l.Count == n; for (int i = 0; same && i < n; i++) same = l[i].Hkl == a[i];
        if (!same)
        {
            l = new List<TLang>(); char* s = stackalloc char[90];
            for (int i = 0; i < n; i++)
            {
                string loc = N.LCIDToLocaleName((uint)(a[i] & 0xFFFF), s, 90, 0) > 0 ? new string(s).TrimEnd('\0') : "", code = loc.Length >= 2 ? loc.Substring(0, 2).ToUpperInvariant() : "??", nm = loc;
                if (loc != "" && N.GetLocaleInfoEx(loc, 0x04, s, 90) > 0) nm = new string(s).TrimEnd('\0');   // the name of the language in itself
                l.Add(new TLang { Hkl = a[i], Code = code == "UK" ? "UA" : code, Name = nm.Length > 0 ? char.ToUpperInvariant(nm[0]) + nm.Substring(1) : code });
            }
            Langs = l; Fresh = true;
        }
        int at = l.FindIndex(x => x.Hkl == cur); if (at != Lang) { Lang = at; Fresh = true; }
    }
    public override void UseLang(int i) { var l = Langs; if (i < 0 || i >= l.Count) return; W32.PostMessageW(Focus(), 0x50, 0, l[i].Hkl); Lang = i; Ask("snd"); }   // WM_INPUTLANGCHANGEREQUEST to the program in front
    void NetNow()
    {
        int k = 0;
        try
        {
            foreach (var a in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (a.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up || a.GetIPProperties().GatewayAddresses.Count == 0) continue;
                if (a.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211) { k = 2; break; }
                if (a.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Ethernet) k = 1;
            }
        }
        catch (Exception) { }
        if (k != Net) { Net = k; Fresh = true; }
        byte* p = stackalloc byte[12]; int b = -1; bool ac = true;   // SYSTEM_POWER_STATUS: AC line, flags (128 = no battery), percent
        if (W32.GetSystemPowerStatus(p) && (p[1] & 128) == 0 && p[2] <= 100) { b = p[2]; ac = p[0] == 1; }
        if (b != Bat || ac != BatAc) { Bat = b; BatAc = ac; Fresh = true; }
    }
    public override void Open(string what)
    {
        if (what == "notif") { Keys(0x5B, 0x4E); return; }   // Win + N
        if (what == "tray") { trayUntil = Environment.TickCount64 + 10000; Job(() => { Tray(false); Thread.Sleep(200); Keys(0x5B, 0x42); }); return; }   // the hidden icons: the taskbar shows for 10 s, Win + B opens the "^" list
        if (what == "start") { N.keybd_event(0x5B, 0, 1, 0); N.keybd_event(0x5B, 0, 3, 0); return; }   // the Start menu of Windows (injected: our keyboard hook lets it through)
        string u = what switch { "sound" => "ms-settings:sound", "net" => "ms-settings:network", "nets" => "ms-availablenetworks:", "bt" => "ms-settings:bluetooth", "power" => "ms-settings:batterysaver", "lang" => "ms-settings:regionlanguage", "date" => "ms-settings:dateandtime", _ => null };
        if (u != null) try { using var p = Process.Start(new ProcessStartInfo(u) { UseShellExecute = true }); } catch (Exception e) { Log.Add("open " + what + ": " + e.Message); }
    }
    /* ------------------------------------------------ Wi-Fi: the networks around, one click connects (netsh; the names are read as UTF-8) ------------------------------------------------ */
    static string Netsh(string args)
    {
        var psi = new ProcessStartInfo("cmd.exe", "/c chcp 65001>nul & netsh " + args) { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8 };
        using var p = Process.Start(psi); string o = p.StandardOutput.ReadToEnd(); p.WaitForExit(8000); return o;
    }
    static List<TNet> ReadNets()
    {
        string cur = ""; foreach (string ln in Netsh("wlan show interfaces").Split('\n')) { var m = Regex.Match(ln, @"^\s*SSID\s*:\s*(.+?)\s*$"); if (m.Success) { cur = m.Groups[1].Value; break; } }
        var known = new HashSet<string>(); foreach (string ln in Netsh("wlan show profiles").Split('\n')) { int i = ln.IndexOf(" : ", StringComparison.Ordinal); if (i > 0 && ln.Length > i + 3) { string n = ln.Substring(i + 3).Trim(); if (n != "") known.Add(n); } }
        var sig = new Dictionary<string, int>(); string at = "";
        foreach (string ln in Netsh("wlan show networks mode=bssid").Split('\n'))
        {
            var m = Regex.Match(ln, @"^\s*SSID\s+\d+\s*:\s*(.*?)\s*$"); if (m.Success) { at = m.Groups[1].Value; if (at != "" && !sig.ContainsKey(at)) sig[at] = 0; continue; }
            var s = Regex.Match(ln, @":\s*(\d+)\s*%"); if (s.Success && at != "") sig[at] = Math.Max(sig[at], int.Parse(s.Groups[1].Value));
        }
        if (cur != "" && !sig.ContainsKey(cur)) sig[cur] = 100;
        var l = new List<TNet>(); foreach (var kv in sig) l.Add(new TNet { Name = kv.Key, Sig = kv.Value, Cur = kv.Key == cur, Known = known.Contains(kv.Key) });
        l.Sort((a, b) => a.Cur != b.Cur ? (a.Cur ? -1 : 1) : b.Sig.CompareTo(a.Sig)); if (l.Count > 14) l.RemoveRange(14, l.Count - 14); return l;
    }
    public override void ScanNets()
    {
        if (NetsBusy) return; NetsBusy = true; Fresh = true;
        ThreadPool.QueueUserWorkItem(_ => { try { Nets = ReadNets(); } catch (Exception e) { Log.Add("wifi: " + e.Message); } NetsBusy = false; Fresh = true; Ask("net"); });
    }
    public override void Connect(string name)
    {
        if (name == "" || name.Contains('"')) return;
        ThreadPool.QueueUserWorkItem(_ => { try { Netsh("wlan connect name=\"" + name + "\""); Thread.Sleep(2500); Nets = ReadNets(); } catch (Exception e) { Log.Add("wifi connect: " + e.Message); } Fresh = true; Ask("net"); });
    }
    static void Keys(byte mod, byte vk) { N.keybd_event(mod, 0, 1, 0); N.keybd_event(vk, 0, 0, 0); N.keybd_event(vk, 0, 2, 0); N.keybd_event(mod, 0, 3, 0); }

    /* ------------------------------------------------ hide the Windows taskbar / the desktop icons (written down first, put back at the end; a guard process puts it back if this one is killed) ------------------------------------------------ */
    const string KEY = @"Software\YamatoDesktop";
    static int Reg(string n) { try { using var k = Registry.CurrentUser.OpenSubKey(KEY); object v = k?.GetValue(n); return v == null ? -1 : Convert.ToInt32(v); } catch (Exception) { return -1; } }
    static void Reg(string n, int v) { try { using var k = Registry.CurrentUser.CreateSubKey(KEY); if (v < 0) k.DeleteValue(n, false); else k.SetValue(n, v); } catch (Exception) { } }
    static int BarState() { var d = new W32.ABD { Cb = sizeof(W32.ABD), H = W32.FindWindowW("Shell_TrayWnd", null) }; return (int)W32.SHAppBarMessage(4, ref d); }
    static void BarState(int s) { var d = new W32.ABD { Cb = sizeof(W32.ABD), H = W32.FindWindowW("Shell_TrayWnd", null), Lp = s }; W32.SHAppBarMessage(10, ref d); }
    /// <summary>the Windows taskbar windows (main + one per other monitor): hidden for real, so the mouse at the bottom edge does not slide them up over the dock (auto-hide alone does that)</summary>
    static void Tray(bool hide)
    {
        foreach (string c in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
        {
            nint w = 0;
            while ((w = W32.FindWindowExW(0, w, c, null)) != 0) if (W32.IsWindowVisible(w) == hide) W32.ShowWindow(w, hide ? 0 : 8);   // 0 SW_HIDE, 8 SW_SHOWNA
        }
    }
    static nint IconList()
    {
        nint dv = W32.FindWindowExW(W32.FindWindowW("Progman", null), 0, "SHELLDLL_DefView", null), w = 0;
        while (dv == 0 && (w = W32.FindWindowExW(0, w, "WorkerW", null)) != 0) dv = W32.FindWindowExW(w, 0, "SHELLDLL_DefView", null);
        return dv == 0 ? 0 : W32.FindWindowExW(dv, 0, "SysListView32", null);
    }
    bool hideBar, hideIcons, guard;
    public override bool Hidden(string what) => what == "bar" ? hideBar : hideIcons;
    public void EnsureGuard()
    {
        if (guard || string.IsNullOrEmpty(Environment.ProcessPath)) return;
        guard = true;
        try { using var p = Process.Start(new ProcessStartInfo(Environment.ProcessPath, "--guard " + Environment.ProcessId) { UseShellExecute = false, CreateNoWindow = true }); }
        catch (Exception) { guard = false; }
    }
    public static void RecordAppBar(nint hwnd, bool add)
    {
        if (hwnd == 0) return;
        try
        {
            using var k = Registry.CurrentUser.CreateSubKey(KEY);
            string cur = k?.GetValue("AppBars") as string ?? "";
            var list = new List<string>(cur.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            string s = hwnd.ToInt64().ToString();
            if (add) { if (!list.Contains(s)) list.Add(s); }
            else list.RemoveAll(x => x == s);
            if (list.Count == 0) k?.DeleteValue("AppBars", false); else k?.SetValue("AppBars", string.Join(",", list));
        }
        catch (Exception) { }
    }
    static void ClearAppBars()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(KEY, true);
            string cur = k?.GetValue("AppBars") as string ?? "";
            if (cur == "") return;
            bool any = false;
            foreach (string s in cur.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (long.TryParse(s, out long raw) && raw != 0)
                {
                    var d = new W32.ABD { Cb = sizeof(W32.ABD), H = (nint)raw };
                    W32.SHAppBarMessage(1, ref d);
                    any = true;
                }
            }
            k?.DeleteValue("AppBars", false);
            if (any)
            {
                nint tray = W32.FindWindowW("Shell_TrayWnd", null);
                if (tray != 0) W32.SendMessageTimeoutW(tray, 0x001A, 0x002F, 0, 2, 500, out _);
            }
        }
        catch (Exception) { }
    }
    public override void Hide(string what, bool on)
    {
        if (what == "bar") { hideBar = on; Reg("HideTaskbar", on ? 1 : 0); if (on) { int s = BarState(); if ((s & 1) == 0) { Reg("TaskbarWas", s); BarState(s | 1); } Tray(true); } else PutBack("bar"); }
        else { hideIcons = on; Reg("HideIcons", on ? 1 : 0); if (on) { nint l = IconList(); if (l != 0 && W32.IsWindowVisible(l)) { Reg("IconsWere", 1); W32.ShowWindow(l, 0); } } else PutBack("icons"); }
        if (on) EnsureGuard();
    }
    /// <summary>Explorer was started again: the icons are back</summary>
    public void Keep() { if (hideIcons) { nint l = IconList(); if (l != 0 && W32.IsWindowVisible(l)) W32.ShowWindow(l, 0); } }
    static void PutBack(string what)
    {
        if (what == "icons" && Reg("IconsWere") == 1) { nint l = IconList(); if (l != 0) { W32.ShowWindow(l, 5); Reg("IconsWere", -1); } }
        if (what == "bar") { int s = Reg("TaskbarWas"); if (s >= 0) { BarState(s); Reg("TaskbarWas", -1); } Tray(false); }
    }
    public static void RestoreAll() { ClearAppBars(); PutBack("icons"); PutBack("bar"); }
    public override void Restore() => RestoreAll();
    /// <summary>--guard pid: waits for the program to end; if no other copy took over, puts back what it hid and removes orphaned AppBars</summary>
    public static int Guard(int pid)
    {
        if (pid <= 0) { RestoreAll(); return 0; }
        try { using var proc = Process.GetProcessById(pid); proc.WaitForExit(); } catch (Exception) { }
        Thread.Sleep(4000);
        nint w = W32.FindWindowW("YamatoCoreWnd", "Yamato Core");
        if (w != 0) { W32.GetWindowThreadProcessId(w, out uint ownerPid); if (ownerPid != 0 && ownerPid != (uint)pid) return 0; }
        RestoreAll(); return 0;
    }
}
