using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;

namespace Yamato;

static class Log
{
    static readonly object gate = new(); static string file;
    public static void Open(string dir) { try { Directory.CreateDirectory(dir); file = Path.Combine(dir, "core.log"); if (File.Exists(file) && new FileInfo(file).Length > 200000) File.Delete(file); } catch (Exception) { file = null; } }
    public static void Add(string s) { lock (gate) { try { Console.Error.WriteLine(s); if (file != null) File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + s + "\n"); } catch (Exception) { } } }   // the log itself must never throw

    static readonly Dictionary<string, int> seen = new();
    /// <summary>A failure that is survivable but worth seeing: the first one of each place and kind goes to the log, the repeats are only counted
    /// (so a per-frame or per-tick path cannot flood core.log). The policy: an empty catch is only for best-effort cleanup (kill, delete, join, dispose).</summary>
    public static void Once(string where, Exception e)
    {
        string key = where + "|" + e.GetType().Name; int n;
        lock (seen) { seen.TryGetValue(key, out n); seen[key] = n + 1; }
        if (n == 0) Add($"{where}: {e.GetType().Name}: {e.Message}");
    }
    /// <summary>How many times Once was called for this place (all kinds), for tests and diagnostics</summary>
    public static int Count(string where) { int s = 0; lock (seen) foreach (var kv in seen) if (kv.Key.StartsWith(where + "|", StringComparison.Ordinal)) s += kv.Value; return s; }
}

/// <summary>The program's version: one source, &lt;Version&gt; in YamatoCore.csproj (also read by the installer and the build scripts)</summary>
static class AppInfo
{
    static readonly System.Version v = typeof(AppInfo).Assembly.GetName().Version ?? new System.Version(0, 0, 0);
    /// <summary>major.minor.patch, e.g. 2.1.0</summary>
    public static readonly string Full = $"{v.Major}.{v.Minor}.{Math.Max(0, v.Build)}";
    /// <summary>major.minor, e.g. 2.1 (labels in the interface)</summary>
    public static readonly string Short = $"{v.Major}.{v.Minor}";
}

static class Png
{
    public static void Save(string path, byte[] rgba, int w, int h, bool flip)
    {
        using var f = File.Create(path); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Part(string t, byte[] d)
        {
            byte[] b = new byte[d.Length + 4]; for (int i = 0; i < 4; i++) b[i] = (byte)t[i]; d.CopyTo(b, 4);
            uint c = 0xFFFFFFFF; foreach (byte x in b) { c ^= x; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; } c = ~c;
            void N(uint v) { f.WriteByte((byte)(v >> 24)); f.WriteByte((byte)(v >> 16)); f.WriteByte((byte)(v >> 8)); f.WriteByte((byte)v); }
            N((uint)d.Length); f.Write(b); N(c);
        }
        Part("IHDR", new byte[] { (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, 2, 0, 0, 0 });
        using var m = new MemoryStream(); using (var z = new ZLibStream(m, CompressionLevel.Fastest, true))
            for (int y = 0; y < h; y++) { z.WriteByte(0); byte[] row = new byte[w * 3]; int s = (flip ? h - 1 - y : y) * w * 4; for (int x = 0; x < w; x++) { row[x * 3] = rgba[s + x * 4]; row[x * 3 + 1] = rgba[s + x * 4 + 1]; row[x * 3 + 2] = rgba[s + x * 4 + 2]; } z.Write(row); }
        Part("IDAT", m.ToArray()); Part("IEND", Array.Empty<byte>());
    }
}

static unsafe class Program
{
    static volatile App activeApp;

    [STAThread]
    static int Main(string[] args)
    {
        try { Console.OutputEncoding = System.Text.Encoding.UTF8; } catch (Exception) { }
        string Arg(string n, string d) { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : d; } bool Has(string n) => Array.IndexOf(args, n) >= 0;
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            var ex = e.ExceptionObject as Exception;
            Log.Add("crash: " + Diagnostics.Scrub(e.ExceptionObject?.ToString() ?? ""));
            string dir = activeApp?.LogDir ?? activeApp?.P.DataDir ?? Path.GetTempPath();
            Diagnostics.WriteReport(dir, "crash", activeApp, ex);
            if (OperatingSystem.IsWindows()) WinTasks.RestoreAll();
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Log.Add("task error: " + Diagnostics.Scrub(e.Exception?.GetBaseException().Message ?? ""));
            e.SetObserved();
        };
        if (Has("--power-status")) return OperatingSystem.IsWindows() ? WinPower.Probe() : 2;
        if (Has("--update-check")) return Updates.Cli();   // network: one request to GitHub Releases, only on this explicit flag
#if YAMATO_TESTS
        if (Has("--text")) return Test.LinuxText();
        if (Has("--test-config")) return Test.ConfigTests();
        if (Has("--test-desk")) return Test.DeskTests();
        if (Has("--test-shell")) return Test.ShellTests();
        if (Has("--test-panel")) return Test.PanelTests();
        if (Has("--test-rel")) return Test.ReliabilityTests();
        if (Has("--chat")) return OperatingSystem.IsWindows() ? new Win().ChatProbe(args[^1]) : 2;
        if (Has("--tube-sheet")) return OperatingSystem.IsWindows() ? new Win().TubeSheet(Arg("--tube-sheet", ""), args[^1]) : 2;
        if (Has("--tube")) return OperatingSystem.IsWindows() ? new Win().TubeProbe(Arg("--tube", ""), args[^1]) : 2;   // L3 by hand: needs the internet
        if (Has("--desk")) return Test.Desktop(Pick(), Arg("--desk", "out"), Arg("--scene", "glass"), Has("--lite"));
#else
        // the test build only (-p:YamatoTests=true): the program people install does not carry the suites
        if (Has("--text") || Has("--test-config") || Has("--test-desk") || Has("--test-shell") || Has("--test-panel") || Has("--test-rel") || Has("--desk"))
        { Console.WriteLine("The self-tests and --desk are only in the test build: Build.bat (Windows) or installer/build-linux.sh (Linux)."); return 2; }
#endif
        if (Has("--guard")) return OperatingSystem.IsWindows() && int.TryParse(Arg("--guard", ""), out int gp) ? WinTasks.Guard(gp) : 0;   // puts back the taskbar / the icons if the program is killed
        Platform p = Pick();
        float Num(string n, string d) => float.Parse(Arg(n, d), System.Globalization.CultureInfo.InvariantCulture);
        if (Has("--shot")) return Test.Scenes(p, Arg("--shot", "out"), Arg("--scene", ""), Num("--day", ".8"), Num("--time", "40"), Num("--mx", ".5"), Num("--my", ".5"), Num("--tap", "0"), Num("--turn", "0"));
        if (Has("--sys")) return Test.SysInfo(p, Has("--net"));
        if (Has("--bench")) return Test.Bench(p, Arg("--bench", ""), Has("--lite"));
        string cmd = Has("--quit") ? "quit" : Has("--next") ? "next" : Has("--edit") ? "edit" : Has("--clean") ? "clean" : Has("--search") ? "palette" : "panel"; if (!p.Single(cmd) || cmd == "quit") return 0;
        string bootLock = Path.Combine(p.DataDir, "boot.lock");
        int crashes = 0;
        try { if (File.Exists(bootLock)) int.TryParse(File.ReadAllText(bootLock).Trim(), out crashes); } catch (Exception err) { Log.Once("bootlock: read", err); }
        (bool safe, bool autoSafe, int nextCrashes) = App.EvalBootLock(Has("--safe"), crashes);
        try { Directory.CreateDirectory(p.DataDir); File.WriteAllText(bootLock, nextCrashes.ToString()); } catch (Exception err) { Log.Once("bootlock: write", err); }
        p.SafeMode = safe;
        var app = new App(p) { Report = Has("--for"), SafeMode = safe, AutoSafe = autoSafe, BootLockPath = bootLock };
        activeApp = app;
        try
        {
            if (!app.Start(false)) { Log.Add("no OpenGL 3.3: the program cannot draw"); return 1; }
            if (int.TryParse(Arg("--for", ""), out int sec)) { var t = new System.Threading.Timer(_ => p.Quit = true, null, sec * 1000, -1); app.Report = true; GC.KeepAlive(t); app.Run(); GC.KeepAlive(t); } else app.Run();
        }
        finally { app.Saver.Finish(); activeApp = null; }
        return 0;
    }
    /// <summary>chooses "wayland" vs "x11" backend on Linux from environment and compositor layer-shell support</summary>
    public static string PickLinuxBackend(string want, string waylandDisplay, string xDisplay, Func<bool> waylandUsable)
    {
        string w = (want ?? "").Trim().ToLowerInvariant();
        if (w == "wayland") return "wayland";
        if (w == "x11") return "x11";
        if (!string.IsNullOrEmpty(waylandDisplay) && waylandUsable()) return "wayland";
        if (!string.IsNullOrEmpty(xDisplay)) return "x11";
        return "wayland";
    }
    /// <summary>Windows; on Linux the layer shell of Wayland when the compositor has it, else X11 (also GNOME through XWayland). YAMATO_BACKEND=x11 / wayland chooses by hand</summary>
    static Platform Pick() => OperatingSystem.IsWindows()
        ? new Win()
        : PickLinuxBackend(Environment.GetEnvironmentVariable("YAMATO_BACKEND"), Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"), Environment.GetEnvironmentVariable("DISPLAY"), Wayland.Usable) == "x11" ? new X11() : new Wayland();
}