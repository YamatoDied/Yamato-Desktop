using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Yamato;

/// <summary>Linux: the C library and the small programs every desktop has (fc-match, xdg-open, zenity / kdialog, wl-paste / xclip)</summary>
static unsafe class Lx
{
    const string C = "libc.so.6";
    [StructLayout(LayoutKind.Sequential)] public struct PollFd { public int Fd; public short Events, Revents; }
    [DllImport(C)] public static extern int poll(PollFd* f, nuint n, int ms);
    [DllImport(C)] public static extern int eventfd(uint init, int flags);
    [DllImport(C)] public static extern nint read(int fd, void* b, nint n);
    [DllImport(C)] public static extern nint write(int fd, void* b, nint n);
    [DllImport(C)] public static extern int close(int fd);
    [DllImport(C)] public static extern void* mmap(void* a, nuint n, int prot, int flags, int fd, nint off);
    [DllImport(C)] public static extern int munmap(void* a, nuint n);
    [DllImport(C)] public static extern uint geteuid();

    static readonly Dictionary<string, string> found = new();
    /// <summary>the full path of a program in PATH, or null</summary>
    public static string Which(string n)
    {
        lock (found)
        {
            if (found.TryGetValue(n, out string p)) return p; p = null;
            foreach (string d in (Environment.GetEnvironmentVariable("PATH") ?? "/usr/local/bin:/usr/bin:/bin").Split(':')) { if (d == "") continue; string f = Path.Combine(d, n); if (File.Exists(f)) { p = f; break; } }
            found[n] = p; return p;
        }
    }
    /// <summary>runs a program and gives what it printed; null when it is missing, failed or took longer than ms</summary>
    public static string Run(string file, int ms, params string[] args)
    {
        string exe = file.Contains('/') ? file : Which(file); if (exe == null) return null;
        try
        {
            var i = new ProcessStartInfo(exe) { RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, UseShellExecute = false }; foreach (string a in args) i.ArgumentList.Add(a);
            using var p = Process.Start(i); p.StandardInput.Close(); var o = p.StandardOutput.ReadToEndAsync(); _ = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(ms)) { try { p.Kill(true); } catch (Exception) { } return null; }
            p.WaitForExit(); return p.ExitCode == 0 ? o.Result.TrimEnd('\n', '\r') : null;
        }
        catch (Exception) { return null; }
    }
    /// <summary>starts a program and does not wait for it</summary>
    public static void Spawn(string file, params string[] args)
    {
        string exe = Which(file); if (exe == null) return;
        try { var i = new ProcessStartInfo(exe) { UseShellExecute = false }; foreach (string a in args) i.ArgumentList.Add(a); Process.Start(i)?.Dispose(); } catch (Exception err) { Log.Once("launch", err); }
    }
    public static string Text(string path) { try { return File.ReadAllText(path).Trim(); } catch (Exception) { return null; } }
    public static int Int(string path, int d = -1) => int.TryParse(Text(path), out int v) ? v : d;
    public static string Home => Environment.GetEnvironmentVariable("HOME") ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
}

/// <summary>What X11 and Wayland share: data folder, fonts, one copy of the program, autostart, files, clipboard, battery.</summary>
abstract unsafe class Unix : Platform
{
    protected int wakeFd = -1;
    readonly ConcurrentQueue<(View v, Ev e, float x, float y, int n)> queue = new(); readonly ConcurrentQueue<string> cmds = new();
    protected void Add(View v, Ev e, float x, float y, int n) { if (e == Ev.Move && queue.Count > 8) return; queue.Enqueue((v, e, x, y, n)); }
    protected void Wake() { if (wakeFd < 0) return; ulong one = 1; Lx.write(wakeFd, &one, 8); }
    protected void EatWake() { if (wakeFd < 0) return; ulong x; Lx.read(wakeFd, &x, 8); }
    protected void Drain() { while (cmds.TryDequeue(out string c)) Command(c); while (queue.TryDequeue(out var q)) Input(q.v, q.e, q.x, q.y, q.n); }
    protected void OpenWake() { if (wakeFd < 0) wakeFd = Lx.eventfd(0, 0x800 | 0x80000); }   // non-blocking, closed on exec

    public override string DataDir { get { if (TestDirectory != null) return TestDirectory; string x = Environment.GetEnvironmentVariable("XDG_DATA_HOME"); return Path.Combine(string.IsNullOrEmpty(x) ? Path.Combine(Lx.Home, ".local", "share") : x, "YamatoDesktop"); } }   // the same folder the Linux scripts use
    public override void OpenUrl(string s) => Lx.Spawn("xdg-open", s);

    /* ------------------------------------------------ fonts: what fontconfig chooses, only TrueType outlines (the reader takes no CFF) ------------------------------------------------ */
    public override string[] Fonts(out List<string> spare)
    {
        static string F(string q) { string r = Lx.Run("fc-match", 3000, "-f", "%{file}", q + ":fontformat=TrueType"); return !string.IsNullOrEmpty(r) && File.Exists(r) ? r : null; }
        string reg = F("sans-serif") ?? Known("DejaVuSans.ttf", "NotoSans-Regular.ttf", "LiberationSans-Regular.ttf", "Ubuntu-R.ttf", "Cantarell-Regular.ttf");
        if (reg == null) Log.Add("no TrueType font found: install fonts-dejavu or fonts-noto");
        string light = F("sans-serif:weight=50") ?? reg, semi = F("sans-serif:weight=180") ?? F("sans-serif:bold") ?? reg, bold = F("sans-serif:bold") ?? semi;
        spare = new(); foreach (string q in new[] { "sans-serif:lang=uk", "sans-serif:lang=ja", "sans-serif:lang=ko", "sans-serif:lang=zh-cn", "sans-serif:lang=th", "sans-serif:lang=hi", "sans-serif:lang=ar", "DejaVu Sans", "symbol" }) { string f = F(q); if (f != null && !spare.Contains(f)) spare.Add(f); }
        return new[] { light, reg, semi, bold };
    }
    public override string[] MonoFonts()
    {
        static string F(string q) { string r = Lx.Run("fc-match", 3000, "-f", "%{file}", q + ":fontformat=TrueType"); return !string.IsNullOrEmpty(r) && File.Exists(r) ? r : null; }
        string reg = F("monospace") ?? Known("DejaVuSansMono.ttf", "NotoSansMono-Regular.ttf", "LiberationMono-Regular.ttf", "UbuntuMono-R.ttf");
        return new[] { reg, F("monospace:bold") ?? reg };
    }
    static string Known(params string[] names)
    {
        foreach (string root in new[] { "/usr/share/fonts", "/usr/local/share/fonts", Path.Combine(Lx.Home, ".local/share/fonts"), Path.Combine(Lx.Home, ".fonts") })
            try { if (!Directory.Exists(root)) continue; foreach (string n in names) foreach (string f in Directory.EnumerateFiles(root, n, SearchOption.AllDirectories)) return f; } catch (Exception err) { Log.Once("find file", err); }
        return null;
    }

    /* ------------------------------------------------ one copy: a socket in the run folder; a second start only sends its command ------------------------------------------------ */
    /// <summary>allowed single-instance IPC commands on Linux</summary>
    public static bool IsAllowedIpcCommand(string s) => Commands.IsExternal(s);

    Socket server; string sockPath;
    public override bool Single(string cmd)
    {
        string run = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR"); sockPath = Path.Combine(string.IsNullOrEmpty(run) ? Path.GetTempPath() : run, "yamato-core-" + Lx.geteuid() + ".sock");
        try { using var c = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified); c.Connect(new UnixDomainSocketEndPoint(sockPath)); c.Send(Encoding.UTF8.GetBytes(cmd + "\n")); return false; }
        catch (SocketException) { }
        if (cmd == "quit") return false;
        try { File.Delete(sockPath); } catch (Exception) { }
        try
        {
            server = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified); server.Bind(new UnixDomainSocketEndPoint(sockPath));
            if (OperatingSystem.IsLinux()) try { File.SetUnixFileMode(sockPath, UnixFileMode.UserRead | UnixFileMode.UserWrite); } catch (Exception) { }
            server.Listen(4);
            new Thread(() =>
            {
                byte[] b = new byte[256];
                while (true)
                {
                    try { using Socket c = server.Accept(); c.ReceiveTimeout = 1000; int n = c.Receive(b); string s = Encoding.UTF8.GetString(b, 0, Math.Max(0, n)).Trim(); if (IsAllowedIpcCommand(s)) { cmds.Enqueue(s); Wake(); } }
                    catch (ObjectDisposedException) { return; } catch (Exception) { Thread.Sleep(200); }
                }
            }) { IsBackground = true, Name = "single" }.Start();
        }
        catch (Exception e) { Log.Add("no command socket: " + e.Message); }
        return true;
    }
    protected void CloseSingle() { try { if (server == null) return; server.Dispose(); server = null; if (sockPath != null) File.Delete(sockPath); } catch (Exception) { } }

    /// <summary>formats an XDG autostart .desktop entry with escaped Exec path and LF endings</summary>
    public static string BuildAutostartDesktop(string exe)
    {
        string quoted = "\"" + (exe ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        return "[Desktop Entry]\nType=Application\nName=Yamato Desktop\nComment=Native live wallpapers and glass widgets\nExec=" + quoted + "\nIcon=yamato-desktop\nTerminal=false\nX-GNOME-Autostart-enabled=true\n";
    }

    /* ------------------------------------------------ autostart: the XDG way, every desktop reads it ------------------------------------------------ */
    static string AutoFile => Path.Combine(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is string c && c != "" ? c : Path.Combine(Lx.Home, ".config"), "autostart", "yamato-core.desktop");
    public override bool Autostart
    {
        get => File.Exists(AutoFile);
        set
        {
            try
            {
                if (!value) { File.Delete(AutoFile); return; }
                string exe = Environment.GetEnvironmentVariable("APPIMAGE") ?? Environment.ProcessPath; Directory.CreateDirectory(Path.GetDirectoryName(AutoFile));
                File.WriteAllText(AutoFile, BuildAutostartDesktop(exe));
            }
            catch (Exception e) { Log.Add("autostart: " + e.Message); }
        }
    }

    /* ------------------------------------------------ battery: no power line plugged in, and a battery of the computer itself ------------------------------------------------ */
    double batAt; bool bat;
    public override bool OnBattery
    {
        get
        {
            if (Environment.TickCount64 - batAt < 5000) return bat; batAt = Environment.TickCount64; bool mains = false, own = false;
            try
            {
                foreach (string d in Directory.GetDirectories("/sys/class/power_supply"))
                {
                    string t = Lx.Text(Path.Combine(d, "type")); if (t is "Mains" or "USB" or "USB_C" && Lx.Int(Path.Combine(d, "online"), 0) == 1) mains = true;
                    if (t == "Battery" && Lx.Text(Path.Combine(d, "scope")) != "Device") own = true;
                }
            }
            catch (Exception err) { Log.Once("linux: power supply", err); }
            return bat = own && !mains;
        }
    }

    /* ------------------------------------------------ a file: the dialog of the desktop (GNOME: zenity, KDE: kdialog) ------------------------------------------------ */
    public override string PickPicture()
    {
        const string ext = "*.png *.jpg *.jpeg *.webp *.bmp *.gif *.mp4 *.webm *.mkv *.mov *.avi *.m4v";
        bool kde = (Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "").Contains("KDE", StringComparison.OrdinalIgnoreCase);
        string r = kde && Lx.Which("kdialog") != null ? Lx.Run("kdialog", 600000, "--getopenfilename", Lx.Home, ext + "|Pictures, videos")
                 : Lx.Which("zenity") != null ? Lx.Run("zenity", 600000, "--file-selection", "--title=Yamato", "--file-filter=Pictures, videos | " + ext)
                 : Lx.Which("kdialog") != null ? Lx.Run("kdialog", 600000, "--getopenfilename", Lx.Home, ext + "|Pictures, videos") : null;
        if (r == null && Lx.Which("zenity") == null && Lx.Which("kdialog") == null) Log.Add("no file dialog: install zenity or kdialog");
        return string.IsNullOrWhiteSpace(r) || !File.Exists(r) ? null : r;
    }
    public override string Clipboard()
    {
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")) && Lx.Which("wl-paste") != null) return Lx.Run("wl-paste", 1500, "-n", "-t", "text");
        return Lx.Run("xclip", 1500, "-o", "-selection", "clipboard") ?? Lx.Run("xsel", 1500, "-bo");
    }
    public override void Dispose() { CloseSingle(); if (wakeFd >= 0) { Lx.close(wakeFd); wakeFd = -1; } }

    /// <summary>maps X11 / xkbcommon key symbols to settings/UI input events</summary>
    public static (bool ok, Ev ev, int code, string chars) MapKey(uint sym, uint uni, bool ctrl)
    {
        int k = sym switch { 0xff51 or 0xff96 => 1, 0xff53 or 0xff98 => 2, 0xff50 or 0xff95 => 3, 0xff57 or 0xff9c => 4, 0xffff or 0xff9f => 5, 0xff1b => 6, 0xff52 or 0xff97 => 7, 0xff54 or 0xff99 => 8, 0xff55 or 0xff9a => 9, 0xff56 or 0xff9b => 10, 0xff09 => 11, 0xfe20 => 12, _ => 0 };
        if (k > 0) return (true, Ev.Key, k, null);
        if (sym == 0xff08) return (true, Ev.Char, 8, null);
        if (sym is 0xff0d or 0xff8d) return (true, Ev.Char, 13, null);
        if (ctrl) return sym is 0x76 or 0x56 || uni is 0x16 ? (true, Ev.Char, 22, null) : (false, default, 0, null);
        if (uni < 32 || uni == 127 || uni > 0x10FFFF || uni is >= 0xD800 and <= 0xDFFF) return (false, default, 0, null);
        return (true, Ev.Char, 0, char.ConvertFromUtf32((int)uni));
    }

    /// <summary>key symbols (the same numbers in X11 and xkbcommon) to what the settings window wants</summary>
    protected void Key(View v, uint sym, uint uni, bool ctrl)
    {
        var (ok, ev, code, chars) = MapKey(sym, uni, ctrl);
        if (!ok) return;
        if (chars != null) { foreach (char c in chars) Add(v, ev, 0, 0, c); return; }
        Add(v, ev, 0, 0, code);
    }
}
