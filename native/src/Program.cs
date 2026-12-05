using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;

namespace Yamato;

static class Log
{
    static readonly object gate = new(); static string file;
    public static void Open(string dir) { try { Directory.CreateDirectory(dir); file = Path.Combine(dir, "core.log"); if (File.Exists(file) && new FileInfo(file).Length > 200000) File.Delete(file); } catch (Exception) { file = null; } }
    public static void Add(string s) { lock (gate) { try { Console.Error.WriteLine(s); if (file != null) File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + s + "\n"); } catch (Exception) { } } }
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
    [STAThread]
    static int Main(string[] args)
    {
        string Arg(string n, string d) { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : d; } bool Has(string n) => Array.IndexOf(args, n) >= 0;
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Add("crash: " + e.ExceptionObject);
        if (Has("--text")) return Test.LinuxText();
        if (Has("--guard")) return OperatingSystem.IsWindows() && int.TryParse(Arg("--guard", ""), out int gp) ? WinTasks.Guard(gp) : 0;   // puts back the taskbar / the icons if the program is killed
        Platform p = Pick();
        if (Has("--shot")) return Test.Scenes(p, Arg("--shot", "out"), Arg("--scene", ""), float.Parse(Arg("--day", ".8"), System.Globalization.CultureInfo.InvariantCulture), float.Parse(Arg("--time", "40"), System.Globalization.CultureInfo.InvariantCulture));
        if (Has("--sys")) return Test.SysInfo(p);
        if (Has("--desk")) return Test.Desktop(p, Arg("--desk", "out"), Arg("--scene", "glass"));
        string cmd = Has("--quit") ? "quit" : Has("--next") ? "next" : "panel"; if (!p.Single(cmd) || cmd == "quit") return 0;
        var app = new App(p) { KeepWeb = Has("--keep-web"), Report = Has("--for") }; if (!app.Start(false)) { Log.Add("no OpenGL 3.3: the program cannot draw"); return 1; }
        if (int.TryParse(Arg("--for", ""), out int sec)) { var t = new System.Threading.Timer(_ => p.Quit = true, null, sec * 1000, -1); app.Report = true; GC.KeepAlive(t); app.Run(); GC.KeepAlive(t); } else app.Run();
        return 0;
    }
    /// <summary>Windows; on Linux the layer shell of Wayland when the compositor has it, else X11 (also GNOME through XWayland). YAMATO_BACKEND=x11 / wayland chooses by hand</summary>
    static Platform Pick()
    {
        if (OperatingSystem.IsWindows()) return new Win();
        string want = Environment.GetEnvironmentVariable("YAMATO_BACKEND") ?? "", wl = Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"), x = Environment.GetEnvironmentVariable("DISPLAY");
        if (want == "wayland") return new Wayland();
        if (want != "x11" && !string.IsNullOrEmpty(wl) && Wayland.Usable()) return new Wayland();
        if (!string.IsNullOrEmpty(x) || want == "x11") return new X11();
        return new Wayland();   // no X server either: it says in the log what is missing
    }
}