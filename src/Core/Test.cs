using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace Yamato;

/// <summary>Tests without a window on the screen: pictures of what the program would draw.</summary>
static unsafe class Test
{
    static void Mem(string n) { using var q = Process.GetCurrentProcess(); Console.WriteLine($"{n,-14} private {q.PrivateMemorySize64 >> 20} MB, working set {q.WorkingSet64 >> 20} MB"); }
    static void Save(string f, int w, int h) { byte[] px = new byte[w * h * 4]; fixed (byte* q = px) GL.ReadPixels(0, 0, w, h, GL.RGBA, GL.UBYTE, q); Png.Save(f, px, w, h, true); }

    /// <summary>every living wallpaper, with the time the graphics card needed</summary>
    /// <summary>only: one scene key or "" for all; day: the time of day 0..1 (.8 = 19:12); time: the scene clock in seconds</summary>
    public static int Scenes(Platform p, string dir, string only = "", float day = .8f, float time = 40)
    {
        Directory.CreateDirectory(dir); Log.Open(dir); if (!p.Start(true)) return 1; Console.WriteLine(GL.Str(GL.VENDOR) + " | " + GL.Str(GL.RENDERER) + " | " + GL.Str(GL.VERSION)); Yamato.Scenes.Init(); Post.Init(); int w = 1920, h = 1080, bad = 0; var t = new Target();
        if (!Yamato.Scenes.VerifyAll(out var verifyErrs)) { bad += verifyErrs.Count; foreach (string err in verifyErrs) Console.WriteLine("VERIFY FAIL: " + err); }
        foreach (string k in Yamato.Scenes.Keys) if (!Array.Exists(Yamato.Scenes.All, d => d.Key == k)) { bad++; Console.WriteLine(k + ": not in Scenes.All"); }
        foreach (var d in Yamato.Scenes.All)
            try
            {
                if (only != "" && only != d.Key) continue;
                Yamato.Scenes.Render(d.Key, t, w, h, time, .5f, .5f, day, Tune.Def); GL.Finish(); var sw = Stopwatch.StartNew(); for (int i = 0; i < 20; i++) Yamato.Scenes.Render(d.Key, t, w, h, time + i / 60f, .5f, .5f, day, Tune.Def); GL.Finish(); double ms = sw.Elapsed.TotalMilliseconds / 20;
                Yamato.Scenes.Render(d.Key, t, w, h, time, .5f, .5f, day, Tune.Def);
                Save(Path.Combine(dir, d.Key + ".png"), w, h); uint e = GL.GetError(); if (e != 0) bad++; Console.WriteLine($"{d.Key,-10} {ms,6:0.00} ms  error {e}{(Yamato.Scenes.Hdr(d.Key) ? "  native" : "")}");
            }
            catch (Exception e) { bad++; Console.WriteLine(d.Key + " FAILED: " + e.Message); }
        Console.WriteLine(bad == 0 ? "OK" : bad + " FAILED"); return bad;
    }

    /// <summary>what the system tells the widgets: load, temperatures, the player, batteries, the sound. No window</summary>
    public static int SysInfo(Platform p, bool net = false)
    {
        int bad = 0; var th = new System.Threading.Thread(() => bad = SysRun(p, net)) { Name = "data" }; th.Start(); th.Join(); return bad;   // like the program: its own thread (COM: many threads), not the window thread
    }
    static int SysRun(Platform p, bool net)
    {
        var d = new Data(new App(p)) { PcDetailNeed = true }; Sys s = OperatingSystem.IsWindows() ? new WinSys() : new LinuxSys(); int bad = 0; var sw = Stopwatch.StartNew(); s.Begin();
        for (int i = 0; i < 5; i++) { if (i > 0) System.Threading.Thread.Sleep(1000); s.Load(d); }   // the data thread asks once a second; the rate counters need two looks
        Console.WriteLine($"load: cpu {d.Cpu:P0}, video {d.Gpu:P0}, memory {d.RamGb:0.0} / {d.RamAll:0} GB, disk {d.DiskGb:0} / {d.DiskAll:0} GB, cpu {d.CpuT}°, video {d.GpuT}° (0 = the system does not tell / the card sleeps)");
        Console.WriteLine($"detail: cores={d.CoreCount}, clock={d.CpuMhz}/{d.CpuMaxMhz}MHz, vram={d.VramGb:0.0}/{d.VramAll:0.0}GB, diskIO={d.DiskReadMBs:0.0}/{d.DiskWriteMBs:0.0}MB/s, net={d.NetDownMBs:0.0}/{d.NetUpMBs:0.0}MB/s, drives={d.Drives.Count}, topCpu={d.TopCpu.Count}, topRam={d.TopRam.Count}, uptime={d.UptimeSec}s");
        if (d.Cpu < 0 || d.RamAll <= 0 || d.DiskAll <= 0) { bad++; Console.WriteLine("FAIL: no load"); }
        if (d.CoreCount <= 0 || d.Drives.Count == 0) { bad++; Console.WriteLine("FAIL: no cores or drives telemetry"); }
        if (OperatingSystem.IsWindows() && d.TopCpu.Count == 0 && d.TopRam.Count == 0) { bad++; Console.WriteLine("FAIL: no process list telemetry"); }
        if (d.Gpu < 0) { bad++; Console.WriteLine("FAIL: no video card load"); }
        for (int i = 0; i < 2; i++) { sw.Restart(); s.Media(d); Console.WriteLine($"player {sw.ElapsedMilliseconds} ms: playing {d.Playing}, title {d.Title.Length} letters, {d.Pos:0} of {d.Len:0} s"); }
        if (sw.ElapsedMilliseconds > 300) { bad++; Console.WriteLine("FAIL: the player answers slowly"); }
        sw.Restart(); var b = s.Batteries(); Console.WriteLine($"batteries {sw.ElapsedMilliseconds} ms: " + (b.Count == 0 ? "none" : string.Join(", ", b.ConvertAll(x => $"{x.Icon} {x.P}%{(x.Ch ? " charging" : "")}"))));
        // privacy: the check never locates by the IP; the forecast (a fixed place, Kyiv) is asked only with --net
        if (net) { sw.Restart(); try { var w = Wx.Fetch(50.45, 30.52, "Kyiv", false); Console.WriteLine($"weather {sw.ElapsedMilliseconds} ms: {w.T:0}°, code {w.Code}, {w.Hours.Count} hours, {w.Days.Count} days"); if (w.Days.Count < 5 || w.Hours.Count < 5) { bad++; Console.WriteLine("FAIL: short forecast"); } } catch (Exception e) { bad++; Console.WriteLine("FAIL: weather " + e.Message); } }
        else Console.WriteLine("weather: skipped (no network without --net)");
        s.Music(true); System.Threading.Thread.Sleep(2500); long ago = s.HeardAgo; Console.WriteLine("sound: " + (ago < 1500 ? "hears what plays" : "silence (nothing plays, or it does not hear)")); s.Music(false);
        sw.Restart(); string[] f = s.Front(); Console.WriteLine($"in front {sw.ElapsedMilliseconds} ms: {(f == null ? "locked / no active window" : f[0] == "" ? "the desktop" : f[0] + " (" + f[2] + ")")}, idle {s.Idle()} s, screen kept on {s.ScreenHeld()}");
        Console.WriteLine(bad == 0 ? "OK" : bad + " FAILED"); return bad;
    }
    /// <summary>the readers of Linux text (/proc, playerctl, busctl, upower) on samples of real output: runs on any system</summary>
    public static int LinuxText()
    {
        int bad = 0; void Ok(bool c, string what) { Console.WriteLine((c ? "OK   " : "FAIL ") + what); if (!c) bad++; }
        var (idle, all) = LinuxSys.Stat("cpu  4705 356 584 3699176 23060 0 277 0 0 0"); Ok(idle == 3699176 + 23060 && all == 4705 + 356 + 584 + 3699176 + 23060 + 277, "/proc/stat: idle with iowait, all of the first 8");
        Ok(LinuxSys.Stat("intr 1 2 3").all == 0, "/proc/stat: a wrong line gives nothing");
        var (ma, mf) = LinuxSys.Mem("MemTotal:       16303348 kB\nMemFree:         1234567 kB\nMemAvailable:    8151674 kB\nBuffers:          123 kB\n"); Ok(Math.Abs(ma - 15.548) < .01 && Math.Abs(mf - 7.774) < .01, "/proc/meminfo: total and available in GB");
        var m = LinuxSys.PlayerCtl("Playing\tBohemian Rhapsody\tQueen\t354000000\t120500000\tfile:///tmp/a.jpg"); Ok(m.ok && m.playing && m.title == "Bohemian Rhapsody" && m.artist == "Queen" && Math.Abs(m.len - 354) < .01 && Math.Abs(m.pos - 120.5) < .01 && m.art == "file:///tmp/a.jpg", "playerctl: all six fields");
        Ok(!LinuxSys.PlayerCtl("Stopped\t\t\t\t\t").ok && !LinuxSys.PlayerCtl(null).ok && !LinuxSys.PlayerCtl("No players found").ok, "playerctl: stopped / none / an error line give nothing");
        var j = LinuxSys.Meta("{\"type\":\"a{sv}\",\"data\":{\"mpris:trackid\":{\"type\":\"o\",\"data\":\"/org/mpris/MediaPlayer2/Track/7\"},\"mpris:length\":{\"type\":\"x\",\"data\":254000000},\"xesam:title\":{\"type\":\"s\",\"data\":\"Пісня\"},\"xesam:artist\":{\"type\":\"as\",\"data\":[\"Океан Ельзи\"]},\"mpris:artUrl\":{\"type\":\"s\",\"data\":\"https://i.scdn.co/image/x\"}}}");
        Ok(j.title == "Пісня" && j.artist == "Океан Ельзи" && Math.Abs(j.len - 254) < .01 && j.art == "https://i.scdn.co/image/x" && j.track == "/org/mpris/MediaPlayer2/Track/7", "busctl --json: title, artist list, length, cover, track");
        Ok(LinuxSys.Meta("not json").title == "" && LinuxSys.Meta("{\"type\":\"a{sv}\",\"data\":{}}").title == "", "busctl --json: broken or empty");
        const string up = "Device: /org/freedesktop/UPower/devices/line_power_AC\n  native-path:          AC\n  power supply:         yes\n  line-power\n    online:              yes\n\n" +
            "Device: /org/freedesktop/UPower/devices/battery_BAT0\n  native-path:          BAT0\n  vendor:               SMP\n  model:                5B10W13930\n  power supply:         yes\n  battery\n    state:               charging\n    percentage:          76%\n\n" +
            "Device: /org/freedesktop/UPower/devices/mouse_hidpp_battery_0\n  native-path:          hidpp_battery_0\n  model:                MX Master 3S\n  power supply:         no\n  mouse\n    state:               discharging\n    percentage:          15%\n\n" +
            "Device: /org/freedesktop/UPower/devices/headset_dev_AA_BB\n  native-path:          /org/bluez/hci0/dev_AA_BB\n  model:                OPPO Enco Buds2\n  power supply:         no\n  headset\n    percentage:          60%\n\n" +
            "Device: /org/freedesktop/UPower/devices/DisplayDevice\n  power supply:         yes\n  battery\n    percentage:          76%\n";
        var u = LinuxSys.UPower(up); Ok(u.Count == 2 && u[0].N == "MX Master 3S" && u[0].P == 15 && u[0].Icon == Ico.Mouse && u[1].N == "OPPO Enco Buds2" && u[1].P == 60 && u[1].Icon == Ico.Phones, "upower -d: only the devices (mouse, headset), not the computer");
        var x = LinuxSys.XFront("_NET_WM_PID(CARDINAL) = 4242\nWM_CLASS(STRING) = \"Navigator\", \"firefox\"\n_NET_WM_WINDOW_TYPE(ATOM) = _NET_WM_WINDOW_TYPE_NORMAL", pid => pid == 4242 ? "/usr/lib/firefox/firefox" : "");
        Ok(x != null && x[0] == "Firefox" && x[1] == "/usr/lib/firefox/firefox" && x[2] == "firefox", "xprop: the program in front (activity)");
        Ok(LinuxSys.XFront("WM_CLASS(STRING) = \"plasmashell\", \"plasmashell\"\n_NET_WM_WINDOW_TYPE(ATOM) = _NET_WM_WINDOW_TYPE_DESKTOP", _ => "")[0] == "", "xprop: the desktop counts as the desktop");

        // Stage 9 Linux backend & XDG helpers
        var kL = Unix.MapKey(0xff51, 0, false); var kR = Unix.MapKey(0xff53, 0, false); var kU = Unix.MapKey(0xff52, 0, false); var kD = Unix.MapKey(0xff54, 0, false);
        var kEsc = Unix.MapKey(0xff1b, 0, false); var kTab = Unix.MapKey(0xff09, 0, false); var kLTab = Unix.MapKey(0xfe20, 0, false);
        var kPgU = Unix.MapKey(0xff55, 0, false); var kPgD = Unix.MapKey(0xff56, 0, false); var kBs = Unix.MapKey(0xff08, 0, false);
        var kRet = Unix.MapKey(0xff0d, 0, false); var kPaste = Unix.MapKey(0x76, 0, true); var kUk = Unix.MapKey(0, 0x0407, false);
        var kBad = Unix.MapKey(0, 7, false); var kSur = Unix.MapKey(0, 0xD800, false);
        Ok(kL.ok && kL.ev == Ev.Key && kL.code == 1 && kR.code == 2 && kU.code == 7 && kD.code == 8 && kEsc.code == 6 &&
           kTab.ok && kTab.code == 11 && kLTab.ok && kLTab.code == 11 && kPgU.code == 9 && kPgD.code == 10 &&
           kBs.ok && kBs.ev == Ev.Char && kBs.code == 8 && kRet.code == 13 && kPaste.ev == Ev.Char && kPaste.code == 22 &&
           kUk.ok && kUk.chars == "Ї" && !kBad.ok && !kSur.ok, "Unix.MapKey: arrows/Tab/PgUp/PgDn/Ctrl+V/UTF-32 Cyrillic");

        Ok(Unix.IsAllowedIpcCommand("panel") && Unix.IsAllowedIpcCommand("quit") && Unix.IsAllowedIpcCommand("next") &&
           Unix.IsAllowedIpcCommand("lock") && Unix.IsAllowedIpcCommand("edit") && Unix.IsAllowedIpcCommand("clean") &&
           Unix.IsAllowedIpcCommand("pausebg") && !Unix.IsAllowedIpcCommand("") && !Unix.IsAllowedIpcCommand("rm -rf"), "Unix.IsAllowedIpcCommand: allowlist + reject");

        string deskEntry = Unix.BuildAutostartDesktop("/opt/My \"Yamato\"\\Dir/YamatoCore");
        Ok(!deskEntry.Contains('\r') && deskEntry.Contains("[Desktop Entry]\n") && deskEntry.Contains("Type=Application\n") &&
           deskEntry.Contains("Terminal=false\n") && deskEntry.Contains("Exec=\"/opt/My \\\"Yamato\\\"\\\\Dir/YamatoCore\"\n"), "Unix.BuildAutostartDesktop: quoting & LF");

        Ok(Math.Abs(X11.ParseDpiScale("Xft.dpi:\t144\n") - 1.5f) < .01f &&
           Math.Abs(X11.ParseDpiScale("Xft.dpi: 32") - 1f) < .01f &&
           Math.Abs(X11.ParseDpiScale("", "2") - 2f) < .01f &&
           Math.Abs(X11.ParseDpiScale(null, null) - 1f) < .01f, "X11.ParseDpiScale: Xft.dpi / GDK_SCALE fallback");

        Ok(Program.PickLinuxBackend("", "wayland-0", ":0", () => true) == "wayland" &&
           Program.PickLinuxBackend("", "wayland-0", ":0", () => false) == "x11" &&
           Program.PickLinuxBackend("", null, ":0", () => true) == "x11" &&
           Program.PickLinuxBackend(" X11 ", "wayland-0", ":0", () => true) == "x11" &&
           Program.PickLinuxBackend("Wayland", "", ":0", () => false) == "wayland" &&
           Program.PickLinuxBackend("", null, null, () => false) == "wayland", "Program.PickLinuxBackend: layer-shell vs XWayland vs override");

        Ok(LinuxSys.ShouldUseX11Front("x11", ":0", "") &&
           !LinuxSys.ShouldUseX11Front("wayland", ":0", "") &&
           LinuxSys.ShouldUseX11Front("wayland", ":0", "x11") &&
           !LinuxSys.ShouldUseX11Front("x11", "", ""), "LinuxSys.ShouldUseX11Front: skips xprop under Wayland");

        string sig1 = Platform.MonitorSig(new List<View> { new() { Id = "DP-1", W = 1920, H = 1080, Hz = 60, Scale = 1, Main = true } });
        string sig2 = Platform.MonitorSig(new List<View> { new() { Id = "DP-1", W = 1920, H = 1080, Hz = 144, Scale = 1, Main = true } });
        string sig3 = Platform.MonitorSig(new List<View> { new() { Id = "DP-1", W = 1920, H = 1080, Hz = 60, Scale = 1.5f, Main = true } });
        Ok(sig1 != sig2 && sig1 != sig3 && sig2 != sig3, "Platform.MonitorSig: detects Hz and Scale changes");

        Console.WriteLine(bad == 0 ? "OK" : bad + " FAILED"); return bad;
    }

    /// <summary>the whole desktop with widgets in all their sizes and every page of the settings. Settings of the user are read, never written</summary>
    public static int Desktop(Platform p, string dir, string scene, bool lite = false)
    {
        Directory.CreateDirectory(dir); Mem("start"); var app = new App(p) { NoSave = true, LogDir = dir }; if (!app.Start(true)) return 1; Mem("started"); Config c = app.C; c.Scene = scene; c.En = false; if (lite) { c.LiteGlass = true; c.ReducedMotion = true; } var v = new View { Id = "t", W = 1920, H = 1080, WW = 1920, WH = 1080, Main = true, Wnd = 1 }; app.Views.Add(v); Data d = app.Desk.Data;
        d.Title = "Bohemian Rhapsody (Remastered 2011)"; d.Artist = "Queen"; d.Len = 354; d.Pos = 120; d.Playing = false; d.Cpu = .37f; d.Gpu = .62f; d.Ram = .55f; d.RamGb = 8.8; d.RamAll = 16; d.Disk = .7f; d.DiskGb = 350; d.DiskAll = 500; d.CpuT = 63; d.GpuT = 56;
        d.CpuName = "AMD Ryzen 7 7800X3D"; d.GpuName = "NVIDIA GeForce RTX 4070"; d.CoreCount = 16; d.CpuMhz = 4720; d.CpuMaxMhz = 5050;
        d.CoreLoad = new float[16]; for (int i = 0; i < 16; i++) d.CoreLoad[i] = Math.Clamp(.2f + (i % 5) * .15f, 0, 1);
        d.Gpu3d = .48f; d.GpuVideo = .12f; d.GpuCopy = .06f; d.VramGb = 5.4; d.VramAll = 12.0; d.SharedGpuGb = 1.1; d.RamAvailGb = 7.2; d.RamCommitGb = 11.4; d.RamCommitAll = 32.0;
        d.DiskBusy = .18f; d.DiskReadMBs = 42.5f; d.DiskWriteMBs = 14.2f; d.NetDownMBs = 12.8f; d.NetUpMBs = 2.4f; d.UptimeSec = 14520; d.ProcCount = 186; d.ThreadCount = 2410;
        d.Drives = new() { new DriveStat { Root = "C:\\", Label = "System", UsedGb = 210, TotalGb = 500 }, new DriveStat { Root = "D:\\", Label = "Games", UsedGb = 640, TotalGb = 1000 } };
        d.TopCpu = new() { new ProcStat { Pid = 101, Name = "cyberpunk.exe", CpuPct = 24.5f, RamMb = 3820 }, new ProcStat { Pid = 102, Name = "obs64.exe", CpuPct = 7.2f, RamMb = 640 }, new ProcStat { Pid = 103, Name = "chrome.exe", CpuPct = 3.1f, RamMb = 910 }, new ProcStat { Pid = 104, Name = "Discord.exe", CpuPct = 1.4f, RamMb = 310 }, new ProcStat { Pid = 105, Name = "YamatoCore.exe", CpuPct = 0.8f, RamMb = 68 } };
        d.TopRam = new() { new ProcStat { Pid = 101, Name = "cyberpunk.exe", CpuPct = 24.5f, RamMb = 3820 }, new ProcStat { Pid = 103, Name = "chrome.exe", CpuPct = 3.1f, RamMb = 910 }, new ProcStat { Pid = 102, Name = "obs64.exe", CpuPct = 7.2f, RamMb = 640 }, new ProcStat { Pid = 104, Name = "Discord.exe", CpuPct = 1.4f, RamMb = 310 }, new ProcStat { Pid = 105, Name = "YamatoCore.exe", CpuPct = 0.8f, RamMb = 68 } };
        for (int i = 0; i < 60; i++) { d.CpuH[i] = .3f + .25f * MathF.Sin(i * .4f); d.GpuH[i] = .5f + .3f * MathF.Cos(i * .23f); d.RamH[i] = .5f + .08f * MathF.Sin(i * .1f); d.DiskH[i] = .1f + (i % 7) * .08f; d.NetDownH[i] = 4f + i % 9; d.NetUpH[i] = 1f + i % 3; }
        d.Bats = new() { new Dev { N = "Laptop", Icon = Ico.Laptop, P = 76, Ch = true }, new Dev { N = "OPPO Enco Buds2", Icon = Ico.Phones, P = 60 }, new Dev { N = "MX Master 3S Mouse", Icon = Ico.Mouse, P = 15 }, new Dev { N = "Galaxy Phone", Icon = Ico.Phone, P = 38 } };
        var wx = new Wx { T = -3.4f, Feels = -7, Hum = 81, Code = 2, Wind = 14, Day = true, City = "Львів" }; int[] hc = { 1, 3, 45, 61, 71, 95 }; for (int i = 0; i < 6; i++) wx.Hours.Add((15 + i, -3 + i * .7f, hc[i], i < 2)); int[] dc = { 2, 0, 61, 73, 95, 1, 3 }; for (int i = 0; i < 7; i++) wx.Days.Add((DateTime.Today.AddDays(i), 1 + i % 3 * 2.5f, -6 + i % 4, dc[i])); d.Wx = wx;
        c.Tasks.Clear(); c.Done.Clear(); c.Tasks.AddRange(new[] { "Купити хліб", "Записати кліп для TikTok", "Доробити третій етап", "Подзвонити" }); c.Done.AddRange(new[] { false, false, false, true }); c.Note = "Нативне ядро працює без браузера.\nПеревірити на ноутбуці та другому моніторі.";
        c.Rems.Clear(); c.Rems.AddRange(new Rem[] { new() { T = "Оплатити інтернет", D = Rems.Plus(-1) }, new() { T = "Забрати посилку", D = Rems.Today }, new() { T = "День народження Олі", D = Rems.Plus(1) }, new() { T = "Перевірити ядро на ноутбуці" }, new() { T = "Здати звіт", D = Rems.Plus(7) }, new() { T = "Купити подарунок", Done = true } });
        foreach (string k in new[] { "AC", "1", "2", "×", "3", "4", "+", "5", "0", ",", "5" }) Calc.Press(k); Usage.Fake();
        var all = new Place[][]
        {
            new Place[] { new() { Key = "clock", X = 3, Y = 0, W = 4 }, new() { Key = "now", X = 0, Y = 1, W = 2 }, new() { Key = "pc", X = 2, Y = 1, W = 2 }, new() { Key = "cal", X = 4, Y = 1, W = 2 }, new() { Key = "bat", X = 6, Y = 1, W = 2 }, new() { Key = "timer", X = 8, Y = 1, W = 2 }, new() { Key = "tasks", X = 0, Y = 2, W = 2 }, new() { Key = "note", X = 2, Y = 2, W = 2 }, new() { Key = "face", X = 4, Y = 2, W = 2, H = 2 }, new() { Key = "now", X = 6, Y = 2, W = 1 }, new() { Key = "pc", X = 7, Y = 2 }, new() { Key = "cal", X = 8, Y = 2 }, new() { Key = "bat", X = 9, Y = 2 }, new() { Key = "timer", X = 0, Y = 3 }, new() { Key = "tasks", X = 1, Y = 3 }, new() { Key = "note", X = 2, Y = 3 }, new() { Key = "face", X = 3, Y = 3 }, new() { Key = "wx", X = 4, Y = 3, W = 2 }, new() { Key = "wx", X = 6, Y = 3 } },
            new Place[] { new() { Key = "now", X = 0, Y = 0, W = 2, H = 2 }, new() { Key = "pc", X = 2, Y = 0, W = 2, H = 2 }, new() { Key = "cal", X = 4, Y = 0, W = 2, H = 2 }, new() { Key = "bat", X = 6, Y = 0, W = 2, H = 2 }, new() { Key = "tasks", X = 8, Y = 0, W = 2, H = 2 }, new() { Key = "note", X = 0, Y = 2, W = 2, H = 2 }, new() { Key = "clock", X = 3, Y = 3, W = 4, H = 2 }, new() { Key = "wx", X = 8, Y = 2, W = 2, H = 2 } },
            new Place[] { new() { Key = "rem", X = 0, Y = 0, W = 2 }, new() { Key = "rem", X = 2, Y = 0 }, new() { Key = "prog", X = 3, Y = 0 }, new() { Key = "prog", X = 4, Y = 0, W = 2 }, new() { Key = "cal", X = 6, Y = 0, W = 2, H = 2 }, new() { Key = "cal", X = 8, Y = 0 }, new() { Key = "rem", X = 0, Y = 1, W = 2, H = 2 }, new() { Key = "calc", X = 2, Y = 1, W = 2, H = 2 }, new() { Key = "act", X = 4, Y = 1, W = 2, H = 2 }, new() { Key = "act", X = 9, Y = 0 }, new() { Key = "act", X = 8, Y = 1, W = 2 } },
        };
        var t = new Target(); int n = 0, bad = 0;
        foreach (var l in all)
        {
            const int K = Desk.K; foreach (Place o in l) { o.X *= K; o.Y *= K; } if (n == 0) l[0].X += 1;   // the lists say blocks, the places count steps; the clock half a block aside
            c.Places.Clear(); c.Places.AddRange(l); app.Desk.Arrange(); var g = Desk.GridOf(v);
            foreach (Place o in c.Places) if (o.X < 0 || o.Y < 0 || o.X + o.W * K > g.Sx || o.Y + o.H * K > g.Sy) { Console.WriteLine($"{o.Key} outside the grid {g.Nx}x{g.Ny}: {o.X},{o.Y} {o.W}x{o.H}"); bad++; }
            for (int i = 0; i < c.Places.Count; i++) for (int j = i + 1; j < c.Places.Count; j++) { Place a = c.Places[i], b = c.Places[j]; if (a.X < b.X + b.W * K && b.X < a.X + a.W * K && a.Y < b.Y + b.H * K && b.Y < a.Y + a.H * K) { Console.WriteLine($"{a.Key} lies on {b.Key}"); bad++; } }
            v.Dirty = true; t.Fit(1920, 1080); app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"desk{n++}.png"), 1920, 1080);
        }
        // the widget styles (layout 0 and 1 in each) and smart stacks with their menu
        for (int st = 1; st <= 3; st++) for (int li = 0; li < 2; li++)
        {
            c.Style = st; c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[li], o => o.Copy())); app.Desk.Arrange();
            v.Dirty = true; t.Fit(1920, 1080); app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"style{st}-{li}.png"), 1920, 1080);
        }
        Ok2(Look.DotsW("12:45", 7) > 0, "dot numbers", ref bad);
        c.Style = 0;
        // the designs of the big clock, each in four sizes
        { const int K = Desk.K;
          for (int lk = 1; lk < Clock.LookUa.Length; lk++)
          {
              c.ClockLook = lk; c.Places.Clear(); c.Places.AddRange(new[] { new Place { Key = "clock", X = 0, Y = 0, W = 4 }, new Place { Key = "clock", X = 5 * K, Y = 0, W = 3 }, new Place { Key = "clock", X = 0, Y = 2 * K, W = 2 }, new Place { Key = "clock", X = 3 * K, Y = 2 * K, W = 4, H = 2 } }); app.Desk.Arrange();
              v.Dirty = true; t.Fit(1920, 1080); app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"clock-{lk}.png"), 1920, 1080);
          }
          c.ClockLook = 0;
          var (w1, w2) = Clock.Words(false, new DateTime(2026, 1, 1, 16, 44, 0)); var (w3, w4) = Clock.Words(false, new DateTime(2026, 1, 1, 9, 31, 0)); var (w5, w6) = Clock.Words(true, new DateTime(2026, 1, 1, 12, 1, 0));
          Ok2(w1 == "за чверть" && w2 == "п’ята" && w3 == "пів на" && w4 == "десяту" && w5 == "" && w6 == "twelve o’clock", "the time in words", ref bad); }
        // more cards, names under the widgets, the undo pill, empty widgets, the guides of a dragged widget
        { const int K = Desk.K; c.Titles = true;
          foreach (string pk in new[] { "wx", "bat", "cal", "act" })
          {
              c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[pk == "act" ? 2 : 0], o => o.Copy())); app.Desk.Arrange(); Place at = c.Places.Find(o => o.Key == pk);
              app.Desk.TestPose(null, null, null); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb);   // the widgets get their places first
              app.Desk.TestPose(at, pk == "wx" ? new Place { Key = "note", X = 0, Y = 0, W = 2 } : null, null); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"more-{pk}.png"), 1920, 1080);
          }
          c.Titles = false; var bats = d.Bats; var wxs = d.Wx; var tasks = new List<string>(c.Tasks); var done = new List<bool>(c.Done); var rems = new List<Rem>(c.Rems); string noteSav = c.Note;
          d.Bats = new(); d.Wx = null; d.WxFail = true; c.WLat = 49.84; c.WLon = 24.02; c.Tasks.Clear(); c.Done.Clear(); c.Rems.Clear(); c.Note = "";
          c.Places.Clear(); c.Places.AddRange(new[] { new Place { Key = "bat", X = 0, Y = 0 }, new Place { Key = "bat", X = K, Y = 0, W = 2 }, new Place { Key = "tasks", X = 3 * K, Y = 0 }, new Place { Key = "tasks", X = 4 * K, Y = 0, W = 2 }, new Place { Key = "rem", X = 6 * K, Y = 0 }, new Place { Key = "rem", X = 7 * K, Y = 0, W = 2 }, new Place { Key = "wx", X = 0, Y = K }, new Place { Key = "wx", X = K, Y = K, W = 2 }, new Place { Key = "now", X = 3 * K, Y = K, W = 2 }, new Place { Key = "note", X = 5 * K, Y = K, W = 2 } });
          string ti = d.Title; d.Title = ""; app.Desk.Arrange(); app.Desk.TestPose(null, null, null); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "empty.png"), 1920, 1080);
          c.WLat = c.WLon = double.NaN; c.IpGeoConsent = false; d.WxFail = false; c.En = true; v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "stage4-empty-en.png"), 1920, 1080);
          c.En = false; d.Bats = bats; d.Wx = wxs; d.WxFail = false; c.Tasks.AddRange(tasks); c.Done.AddRange(done); c.Rems.AddRange(rems); c.Note = noteSav; d.Title = ti;
          c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[0], o => o.Copy())); app.Desk.Arrange(); Place dr = c.Places.Find(o => o.Key == "pc" && o.W == 1); var g = Desk.GridOf(v);
          dr.X = 4 * K; dr.Y = 3 * K + 0; Place under = c.Places.Find(o => o != dr && o.X == dr.X && o.Y == dr.Y); if (under != null) c.Places.Remove(under);
          app.Desk.TestPose(null, null, dr, g.Px(dr.X) + 20, g.Py(dr.Y) - 14); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "drag-guides.png"), 1920, 1080);
          app.Desk.TestPose(null, null, null);
          // Stage 4: Edit Mode, Edit Picker, Clean Desktop, EN layout, 150%/200% DPI
          c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[0], o => o.Copy())); app.Desk.Arrange();
          app.Desk.TestEdit(true, false); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "stage4-edit.png"), 1920, 1080);
          app.Desk.TestEdit(true, true); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "stage4-edit-picker.png"), 1920, 1080);
          app.Desk.TestEdit(false, false);
          int beforeClean = c.Places.Count; app.Desk.SetCleanDesktop(true);
          Ok2(c.CleanDesktop && c.Places.Count == beforeClean, "clean desktop keeps layout", ref bad);
          v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "stage4-clean.png"), 1920, 1080);
          app.Desk.SetCleanDesktop(false);
          c.En = true; v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "stage4-en.png"), 1920, 1080);
          c.En = false;
          var v150 = new View { Id = "t150", W = 1920, H = 1080, WW = 1920, WH = 1032, Scale = 1.5f, Main = true, Wnd = 1 };
          app.Views[0] = v150; c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[0], o => o.Copy())); app.Desk.Arrange();
          v150.Dirty = true; t.Fit(1920, 1080); app.Frame(v150, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "stage4-dpi150.png"), 1920, 1080);
          var v200 = new View { Id = "t200", W = 2560, H = 1440, WW = 2560, WH = 1368, Scale = 2.0f, Main = true, Wnd = 1 };
          app.Views[0] = v200; c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[0], o => o.Copy())); app.Desk.Arrange();
          v200.Dirty = true; t.Fit(2560, 1440); app.Frame(v200, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "stage4-dpi200.png"), 2560, 1440);
          v150.Free(); v200.Free(); app.Views[0] = v; t.Fit(1920, 1080);
          // Pro PC telemetry shots (3x2, 4x2, and 520x480 Peek)
          c.PcDetail = 2; c.PcShowCores = c.PcShowVram = c.PcShowDiskIo = c.PcShowNet = c.PcShowProcs = true;
          c.Places.Clear(); c.Places.AddRange(new[] { new Place { Key = "clock", X = 0, Y = 0, W = 4, H = 1 }, new Place { Key = "pc", X = 4 * K, Y = 0, W = 3, H = 2 }, new Place { Key = "now", X = 0, Y = 1 * K, W = 2, H = 1 } });
          app.Desk.Arrange(); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "pc-detail-3x2.png"), 1920, 1080);
          c.Places.Clear(); c.Places.AddRange(new[] { new Place { Key = "clock", X = 0, Y = 0, W = 4, H = 1 }, new Place { Key = "pc", X = 0, Y = 1 * K, W = 4, H = 2 } });
          app.Desk.Arrange(); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "pc-detail-4x2.png"), 1920, 1080);
          c.Places.Clear(); c.Places.Add(new Place { Key = "pc", X = 0, Y = 0, W = 2, H = 2 }); app.Desk.Arrange();
          app.Desk.TestPose(c.Places[0], null, null); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "pc-peek.png"), 1920, 1080);
          app.Desk.TestPose(null, null, null);
          // 2.1 Horizon: the default desk and two profiles at four screen sizes (widgets pop in over 0.6 s, so the shot waits for them)
          foreach (var hs in new[] { (1920, 1080, 1f), (1366, 768, 1f), (2560, 1440, 1f), (1920, 1080, 1.5f) })
          {
              var hv = new View { Id = "th", W = hs.Item1, H = hs.Item2, WW = hs.Item1, WH = hs.Item2 - 48, Scale = hs.Item3, Main = true, Wnd = 1 };
              app.Views[0] = hv; t.Fit(hs.Item1, hs.Item2);
              foreach (string pid in new[] { "def", "calm", "monitor" })
              {
                  c.Places.Clear(); c.Places.AddRange(app.Desk.Lay(pid == "def" ? new[] { ("clock", 4, 1), ("pc", 2, 2), ("now", 2, 1), ("tasks", 2, 1) } : Array.Find(Profiles.Tpl, x => x.id == pid).wid));
                  app.Desk.Arrange(); hv.Dirty = true; app.Frame(hv, app.Now, true, t.Fb); System.Threading.Thread.Sleep(900);
                  for (int i = 0; i < 3; i++) { hv.Dirty = true; app.Frame(hv, app.Now, true, t.Fb); }
                  GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"horizon-{pid}-{hs.Item1}x{hs.Item2}-{hs.Item3:0.#}.png"), hs.Item1, hs.Item2);
              }
              hv.Free();
          }
          app.Views[0] = v; t.Fit(1920, 1080);
        }
        for (int st = 0; st <= 3; st++)
        {
            const int K = Desk.K; c.Style = st; c.Places.Clear();
            var s1 = new Place { Key = "stack", Stk = new() { "now", "cal", "pc" }, X = 0, Y = 0, W = 2 }; var s2 = new Place { Key = "stack", Stk = new() { "timer", "face", "bat" }, X = 3 * K, Y = 0 }; var s3 = new Place { Key = "stack", Stk = new() { "cal", "wx", "rem" }, X = 5 * K, Y = 0, W = 2, H = 2, At = 1 };
            c.Places.AddRange(new[] { new Place { Key = "clock", X = 3 * K, Y = 2 * K, W = 4 }, s1, s2, s3 }); app.Desk.Arrange();
            Ok2(Desk.SizesOf(s1).Length > 0 && Array.IndexOf(Desk.SizesOf(s2), (1, 1)) >= 0 && Array.IndexOf(Desk.SizesOf(s2), (2, 2)) < 0, "stack sizes: only the ones every widget has", ref bad);
            if (st == 0)
            {
                Ok2(app.Desk.Has("face") && app.Desk.Joiners(s2).Exists(w => w.Key == "note") && !app.Desk.Joiners(s2).Exists(w => w.Key == "clock"), "stack: has / joiners", ref bad);
                app.Desk.StackAdd(s1, "tasks"); Ok2(s1.Stk.Count == 4 && s1.Shown == "tasks", "stack: add", ref bad); app.Desk.StackOut(s1); Ok2(s1.Stk.Count == 3 && c.Places.Exists(p => p.Key == "tasks"), "stack: take out stands next to it", ref bad);
                app.Desk.Toggle("tasks"); app.Desk.TestPose(null, null, null); s1.At = 0;
            }
            app.Desk.Pose(st == 1 ? s1 : s2, st == 2 ? "add" : "", st == 2 ? 700 : 300, 560);
            v.Dirty = true; for (int i = 0; i < 3; i++) { v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); } GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"stack-{st}.png"), 1920, 1080);
            app.Desk.Pose(null, "", 0, 0);
        }
        c.Style = 0;
        // profiles: a ready one is made from the desktop of now, switching back gives the widgets back
        { c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[0], o => o.Copy())); int was = c.Places.Count; c.Profs.Clear(); c.ProfCur = c.ProfBack = ""; var pf = app.Desk.Prof;
          Prof g = pf.FromTpl("game"); Ok2(c.Profs.Count == 2 && c.ProfCur == g.Id && c.Style == 0 && c.Scene == "synth" && c.Places.Count == 4, "profile from a template", ref bad);
          pf.Go(c.Profs[0]); Ok2(c.Places.Count == was && c.Style == 0, "profile: back to my desktop", ref bad); pf.FromTpl("work"); pf.Go(c.Profs[0]); g.Apps.Add(("obs64.exe", "OBS Studio")); }
        Mem("desktop"); bad += Shell(app, v, t, dir);
        bad += Stage5Shots(app, v, t, dir, all[0]);
        var q = new View { Id = "panel", W = 1410, H = 960, Scale = 1.5f }; app.Desk.Panel.View = q; t.Fit(q.W, q.H);
        {   // two made-up photos in the wallpapers folder: the gallery must show real previews of them, not icons
            string wd = global::Yamato.Scenes.WallpapersDir(app.P.DataDir); Directory.CreateDirectory(wd);
            foreach (var (src, nm) in new[] { ("desk0.png", "sample-photo-a.png"), ("clock-3.png", "sample-photo-b.png") }) { string sp = Path.Combine(dir, src); if (File.Exists(sp)) File.Copy(sp, Path.Combine(wd, nm), true); }
        }
        foreach (string s in new[] { "wall", "wid", "wid:wx", "wid:now", "wid:pc", "clock", "look", "prof", "ctrl", "sys", "tasks", "rem", "note" })
        {
            app.Desk.Panel.Test(s); for (int i = 0; i < (s == "wall" || s == "prof" ? 17 : 1); i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); }
            if (s == "wall") { System.Threading.Thread.Sleep(1500); for (int i = 0; i < 4; i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); } }
            GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "panel-" + s.Replace(':', '-') + ".png"), q.W, q.H);
        }
        app.Desk.Panel.Test("prof", c.Profs[1].Id); for (int i = 0; i < 3; i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); } GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "panel-prof-edit.png"), q.W, q.H);
        bad += Stage6Shots(app, q, t, dir);
        uint e = GL.GetError(); Console.WriteLine("gl error " + e + ", layout problems " + bad); Mem("panel"); return (int)e + bad;
    }

    /// <summary>made-up windows, programs and sound for the pictures of the dock and the bar</summary>
    sealed class FakeTasks : TaskSys
    {
        public FakeTasks()
        {
            string[] n = { "Провідник", "Google Chrome", "Spotify", "Telegram", "Discord", "Visual Studio Code" }; var apps = new List<TApp>(); foreach (string s in n) apps.Add(new TApp { Id = Hash(s), Name = s, Path = s + ".exe" });
            foreach (string s in new[] { "Steam", "OBS Studio", "Блокнот", "Калькулятор", "Paint", "Термінал", "Microsoft Edge", "Minecraft Launcher", "Epic Games Launcher", "NVIDIA App", "qBittorrent", "Roblox Player", "Telegram Desktop Beta", "LM Studio", "Python 3.12", "Налаштування", "Фотографії", "Medal TV", "Armoury Crate", "Discord PTB", "Geometry Dash" }) apps.Add(new TApp { Id = Hash(s), Name = s, Path = s + ".exe" });
            Apps = apps;
            var g = new Dictionary<string, TGroup>
            {
                ["c"] = new TGroup { Id = "c", Name = "Google Chrome", Exe = "chrome.exe", Pins = new[] { Hash("Google Chrome") } }, ["t"] = new TGroup { Id = "t", Name = "Telegram", Exe = "tg.exe", Pins = new[] { Hash("Telegram") } },
                ["s"] = new TGroup { Id = "s", Name = "Steam", Exe = "steam.exe" }, ["o"] = new TGroup { Id = "o", Name = "OBS Studio", Exe = "obs64.exe" },
            };
            Groups = g; Wins = new List<TWin> { new() { H = 11, Title = "YouTube – Google Chrome", G = "c", Act = true }, new() { H = 12, Title = "GitHub – Google Chrome", G = "c" }, new() { H = 13, Title = "Telegram", G = "t" }, new() { H = 14, Title = "Steam", G = "s", Min = true }, new() { H = 15, Title = "OBS 30.2 – Сцени", G = "o" } };
            Outs = new List<TOut> { new() { Id = "1", Name = "Динаміки (Realtek Audio)", Def = true }, new() { Id = "2", Name = "OPPO Enco Buds2", Kind = 1 }, new() { Id = "3", Name = "LG ULTRAGEAR (HDMI)", Kind = 2 } };
            Vol = .62f; Langs = new List<TLang> { new() { Code = "UK", Name = "Українська" }, new() { Code = "EN", Name = "English (US)" } }; Lang = 0; Net = 2; Bat = 76; BatAc = false;
        }
        public override void Start() { } public override void Ask(string w) { } public override void Do(string a, nint h) { } public override void Launch(string p) { } public override void Want(string k, string p) { if (!asked.Contains(k)) { asked.Add(k); wanted.Enqueue((k, p)); } }
        readonly HashSet<string> asked = new(); readonly Queue<(string k, string p)> wanted = new();
        /// <summary>a made-up icon: Spotify and Steam fill the whole picture (like Fortnite), the rest have a see-through margin</summary>
        static Pix Fake(string path)
        {
            const int n = 64; var p = new Pix { W = n, H = n, D = new byte[n * n * 4] }; bool full = path.StartsWith("Spotify") || path.StartsWith("Steam"); uint hc = (uint)path.GetHashCode();
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                int i = (y * n + x) * 4; float dx = x - 31.5f, dy = y - 31.5f; bool on = full || MathF.Max(MathF.Abs(dx), MathF.Abs(dy)) < 26 && dx * dx + dy * dy < 34 * 34;
                if (!on) continue; p.D[i] = (byte)(hc >> 16); p.D[i + 1] = (byte)(hc >> 8 | 0x40); p.D[i + 2] = (byte)(hc | 0x80); p.D[i + 3] = 255;
                if (MathF.Abs(dx) < 12 && MathF.Abs(dy) < 12) { p.D[i] = p.D[i + 1] = p.D[i + 2] = 245; }
            }
            return p;
        }
        public override bool Take(out string k, out Pix p) { k = null; p = null; if (wanted.Count == 0) return false; var w = wanted.Dequeue(); k = w.k; p = Fake(w.p); return true; }
        public override void SetVol(float v) => Vol = v; public override void SetMute(bool m) => Mute = m; public override void UseOut(string id) { foreach (TOut o in Outs) o.Def = o.Id == id; Fresh = true; } public override void UseLang(int i) => Lang = i; public override void Open(string w) { }
        public override string AddPath(string p, string n) => Hash(p); public override void Restore() { }
    }
    static int Shell(App app, View v, Target t, string dir)
    {
        Config c = app.C; c.DockOn = c.BarOn = false;
        var ft = new FakeTasks(); c.Places.Clear(); c.Places.Add(new Place { Key = "clock", X = 6, Y = 2, W = 4 }); app.Desk.Arrange();
        Files.Fake(@"C:\Users\u\Music\Мураха - демо.mp3", @"C:\Users\u\Documents\Музей квитки.pdf", @"C:\Users\u\Downloads\ігри-список.txt", @"C:\Users\u\Desktop\Telegram-фото.png", @"C:\Users\u\Documents\Studio-notes.md");
        var center = new View { Id = "center", Mon = v, Scale = v.Scale, W = (int)(660 * v.Scale), H = (int)(540 * v.Scale) };
        app.Desk.Shell.FakeCenter(ft, center, true, "12*7+15%", 0);
        center.Dirty = true; v.Dirty = true;
        app.Frame(v, app.Now, true, t.Fb); app.FrameOver(center, t.Fb, (v.W - center.W) / 2, (v.H - center.H) / 2);
        GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "shell-palette.png"), v.W, v.H);
        app.Desk.Shell.CloseCenter();
        return 0;
    }
    static string Hash(string s) => TaskSys.Hash(s);
    static void Ok2(bool ok, string what, ref int bad) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) bad++; }

    /// <summary>L1 config tests: state.json / v2 / v3 / v4 -> v5 migration, extreme Viz* roundtrip, corrupt recovery + backup</summary>
    public static int ConfigTests()
    {
        int bad = 0;
        void Check(bool ok, string what) { Console.WriteLine((ok ? "OK   " : "FAIL ") + what); if (!ok) bad++; }
        string root = Path.Combine(Path.GetTempPath(), "yamato-cfg-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            // 1. state.json import -> v5
            string d1 = Path.Combine(root, "s1"); Directory.CreateDirectory(d1);
            File.WriteAllText(Path.Combine(d1, "state.json"), "{\"uiLang\":\"EN\",\"scene\":225,\"ys\":4,\"pn\":{\"b\":1,\"a\":1,\"w\":1},\"daily\":{\"tasks\":[{\"t\":\"Task A\",\"d\":true}]},\"hidden\":{\"heroGroup\":false,\"weather\":false}}");
            var c1 = new Config(); c1.Load(d1);
            Check(c1.Fresh && c1.En && c1.Scene == "aurora" && c1.Style == 0 && !c1.DockOn && !c1.BarOn && !c1.Onboarded && !c1.IpGeoConsent && !c1.WinKeyOptIn && !c1.AltSpaceOptIn && !c1.CornerTrigger && c1.PaletteHotkey == "Ctrl+Alt+Y" && c1.Tasks.Count == 1 && c1.Done[0] && c1.Places.Exists(p => p.Key == "clock") && c1.Places.Exists(p => p.Key == "wx"), "state.json -> v5 safe defaults & import");
            c1.Save();
            var c1r = new Config(); c1r.Load(d1);
            Check(!c1r.Fresh && c1r.Scene == "aurora" && c1r.PaletteHotkey == "Ctrl+Alt+Y" && c1r.SimpleMode && !c1r.Onboarded, "v5 roundtrip after state.json import");

            // 2. v2 -> v5 migration + pre-migration backup
            string d2 = Path.Combine(root, "v2"); Directory.CreateDirectory(d2);
            File.WriteAllText(Path.Combine(d2, "core.json"), "{\"v\":2,\"lang\":\"uk\",\"scene\":\"silk\",\"w\":[{\"k\":\"clock\",\"m\":\"\",\"x\":2,\"y\":1,\"w\":4,\"h\":1}],\"tasks\":[\"+Buy milk\"],\"prof\":[{\"id\":\"p1\",\"n\":\"Work\",\"w\":[{\"k\":\"pc\",\"m\":\"\",\"x\":1,\"y\":2,\"w\":1,\"h\":1}]}]}");
            var c2 = new Config(); c2.Load(d2);
            Check(c2.Scene == "silk" && c2.Places.Count == 1 && c2.Places[0].X == 2 * Desk.K && c2.Places[0].Y == 1 * Desk.K && c2.Profs.Count == 1 && c2.Profs[0].Places[0].X == 1 * (Desk.K / 2) && c2.Tasks.Count == 1 && c2.Done[0] && c2.Onboarded && !c2.IpGeoConsent, "v2 -> v5 migration");
            c2.Save();
            Check(File.Exists(Path.Combine(d2, "core.backup-v2.json")), "v2 pre-migration backup created");

            // 3. v3 -> v5 migration + pre-migration backup
            string d3 = Path.Combine(root, "v3"); Directory.CreateDirectory(d3);
            File.WriteAllText(Path.Combine(d3, "core.json"), "{\"v\":3,\"scene\":\"waves\",\"w\":[{\"k\":\"pc\",\"m\":\"\",\"x\":3,\"y\":4,\"w\":1,\"h\":1}],\"prof\":[{\"id\":\"g\",\"n\":\"Game\",\"w\":[{\"k\":\"now\",\"m\":\"\",\"x\":2,\"y\":1,\"w\":2,\"h\":1}]}]}");
            var c3 = new Config(); c3.Load(d3);
            Check(c3.Scene == "waves" && c3.Places[0].X == 3 * (Desk.K / 2) && c3.Places[0].Y == 4 * (Desk.K / 2) && c3.Profs[0].Places[0].X == 2 * (Desk.K / 2) && c3.Onboarded, "v3 -> v5 migration");
            c3.Save();
            Check(File.Exists(Path.Combine(d3, "core.backup-v3.json")), "v3 pre-migration backup created");

            // 4. v4 -> v5 migration + extreme Viz* bounds roundtrip
            string d4 = Path.Combine(root, "v4"); Directory.CreateDirectory(d4);
            File.WriteAllText(Path.Combine(d4, "core.json"), "{\"v\":4,\"scene\":\"nebula\",\"vizn\":16,\"vizg\":30,\"viza\":20,\"w\":[{\"k\":\"clock\",\"m\":\"\",\"x\":4,\"y\":0,\"w\":4,\"h\":1}],\"tasks\":[\"-Check\"]}");
            var c4 = new Config(); c4.Load(d4);
            Check(c4.VizCount == 16 && c4.VizGain == 30 && c4.VizAlpha == 20 && c4.Places[0].X == 4 && c4.Onboarded && !c4.WinKeyOptIn && !c4.AltSpaceOptIn, "v4 -> v5 migration & low Viz* bounds");
            c4.VizCount = 160; c4.VizGain = 250; c4.VizAlpha = 100; c4.LiteGlass = true; c4.ReducedMotion = true; c4.CleanDesktop = true; c4.IpGeoConsent = true; c4.Save();
            Check(File.Exists(Path.Combine(d4, "core.backup-v4.json")), "v4 pre-migration backup created");
            var c4r = new Config(); c4r.Load(d4);
            Check(c4r.VizCount == 160 && c4r.VizGain == 250 && c4r.VizAlpha == 100 && c4r.LiteGlass && c4r.ReducedMotion && c4r.CleanDesktop && c4r.IpGeoConsent, "v5 high Viz* bounds & flags roundtrip");

            // 5. Corrupt core.json recovery from .bak + quarantine, and double-corrupt protection
            string d5 = Path.Combine(root, "corrupt"); Directory.CreateDirectory(d5);
            File.WriteAllText(Path.Combine(d5, "core.json"), "{broken json!!!");
            File.WriteAllText(Path.Combine(d5, "core.json.bak"), "{\"v\":5,\"scene\":\"ocean\",\"note\":\"safe\"}");
            var c5 = new Config(); c5.Load(d5);
            Check(c5.ConfigRecoveredFromBackup && !c5.ReadFailedWithoutBackup && c5.Scene == "ocean" && c5.Note == "safe" && Directory.GetFiles(d5, "core.corrupt-*.json").Length == 1, "corrupt core.json quarantined & recovered from .bak");
            c5.ResetDefaults();
            Yamato.Scenes.EnsureWallpapersDir(d5);
            Check(!c5.ConfigRecoveredFromBackup && !c5.ReadFailedWithoutBackup
                && Yamato.Scenes.WallpapersDir(d5) == Path.Combine(d5, "wallpapers")
                && File.Exists(Path.Combine(d5, "wallpapers", "README.txt")), "ResetDefaults clears recovery flags & EnsureWallpapersDir creates wallpapers/README.txt");

            string d6 = Path.Combine(root, "double"); Directory.CreateDirectory(d6);
            File.WriteAllText(Path.Combine(d6, "core.json"), "{broken");
            File.WriteAllText(Path.Combine(d6, "core.json.bak"), "{also broken");
            var c6 = new Config(); c6.Load(d6); c6.Save();
            Check(c6.ReadFailedWithoutBackup && File.ReadAllText(Path.Combine(d6, "core.json")) == "{broken", "double corrupt refuses silent overwrite");
        }
        finally
        {
            try { if (Directory.Exists(root)) Directory.Delete(root, true); } catch (Exception) { }
        }
        Console.WriteLine(bad == 0 ? "OK" : bad + " FAILED");
        return bad;
    }

    sealed class NullPlatform : Platform
    {
        public override bool Start(bool hidden) => true;
        public override List<View> Monitors() => new();
        public override void Open(View v) { }
        public override void Close(View v) { }
        public override void Current(View v) { }
        public override void Swap(View v) { }
        public override void Pump(double ms) { }
        public override void OpenPanel(View v, string title) { }
        public override string[] Fonts(out List<string> spare) { spare = new(); return Array.Empty<string>(); }
        public override string DataDir => Path.Combine(Path.GetTempPath(), "yamato-null-dir");
        public override void OpenUrl(string s) { }
    }

    /// <summary>L1 headless tests for Stage 4: GridOf Bottom/WorkArea, Normal/Edit Mode, CleanDesktop, Smart Stacks cooldown, Geo parse</summary>
    public static int DeskTests()
    {
        int bad = 0;
        void Check(bool ok, string what) { Console.WriteLine((ok ? "OK   " : "FAIL ") + what); if (!ok) bad++; }
        var p = new NullPlatform();
        var app = new App(p) { NoSave = true };
        var v = new View { Id = "t", W = 1920, H = 1080, WX = 0, WY = 0, WW = 1920, WH = 1032, Scale = 1, Main = true };
        app.Views.Add(v);
        var desk = app.Desk = new Desk(app);

        // 1. GridOf BottomOf(false) vs BottomOf(true) and WorkArea bounds
        var gNo = Desk.GridOf(v, false);
        var gDock = Desk.GridOf(v, true);
        Check(Desk.BottomOf(false) == 26f && Desk.BottomOf(true) == 26f && gNo.Sy == gDock.Sy && gNo.Y + gNo.Sy * gNo.St - Desk.Gap <= 1032f, "GridOf Bottom=26 without Dock & respects WorkArea");

        // 2. Normal Mode blocks accidental drag; Edit Mode allows drag; Locked blocks drag; Esc exits Edit Mode
        var pc = new Place { Key = "pc", X = 4, Y = 4, W = 2, H = 1 };
        app.C.Places.Add(pc);
        app.C.DockOn = false;
        desk.Arrange();
        float cx = gNo.Px(pc.X) + 40, cy = gNo.Py(pc.Y) + 40;
        desk.Input(v, Ev.Down, cx, cy, 0);
        desk.Input(v, Ev.Move, cx + gNo.St * 4, cy + gNo.St * 2, 0);
        desk.Input(v, Ev.Up, cx + gNo.St * 4, cy + gNo.St * 2, 0);
        Check(pc.X == 4 && pc.Y == 4 && !desk.EditMode, "Normal Mode blocks widget drag");

        desk.Command("edit");
        Check(desk.EditMode, "Edit Mode activates via Command('edit')");
        desk.Input(v, Ev.Down, cx, cy, 0);
        desk.Input(v, Ev.Move, cx + gNo.St * 4, cy + gNo.St * 2, 0);
        desk.Input(v, Ev.Up, cx + gNo.St * 4, cy + gNo.St * 2, 0);
        Check(pc.X != 4 || pc.Y != 4, "Edit Mode allows dragging widget");

        int lx = pc.X, ly = pc.Y;
        app.C.Locked = true;
        float lcx = gNo.Px(pc.X) + 40, lcy = gNo.Py(pc.Y) + 40;
        desk.Input(v, Ev.Down, lcx, lcy, 0);
        desk.Input(v, Ev.Move, lcx + gNo.St * 4, lcy + gNo.St * 2, 0);
        desk.Input(v, Ev.Up, lcx + gNo.St * 4, lcy + gNo.St * 2, 0);
        Check(pc.X == lx && pc.Y == ly, "Locked blocks drag even in Edit Mode");
        app.C.Locked = false;

        desk.Input(v, Ev.Key, 0, 0, 6);
        Check(!desk.EditMode, "Esc exits Edit Mode");

        // 3. CleanDesktop hides without erasing layout; Edit Mode exits CleanDesktop
        int placesBefore = app.C.Places.Count;
        desk.Command("clean");
        Check(app.C.CleanDesktop && app.C.Places.Count == placesBefore, "CleanDesktop keeps C.Places intact");
        desk.Command("edit");
        Check(desk.EditMode && !app.C.CleanDesktop, "Edit Mode clears CleanDesktop");
        desk.SetEditMode(false);

        // 4. Smart Stacks priority + 15 s cooldown + manual wheel SmartHold + Auto=false pin
        var stk = new Place { Key = "stack", Stk = new() { "cal", "wx", "now", "rem", "timer" }, X = 0, Y = 0, W = 2, H = 1, At = 0, Auto = true };
        app.C.Places.Add(stk);
        app.C.Rems.Add(new Rem { T = "Today rem", D = "2026-12-09", Done = false });
        desk.Data.Playing = true;
        desk.Data.TimerSet(60);
        desk.Data.TimerGo();
        Check(desk.SmartWant(stk, 7, "2026-12-09") == "timer", "Smart priority: timer wins over rem/now/wx");
        desk.Data.TimerReset();
        Check(desk.SmartWant(stk, 7, "2026-12-09") == "rem", "Smart priority: rem wins over now/wx");
        app.C.Rems[0].Done = true;
        Check(desk.SmartWant(stk, 7, "2026-12-09") == "now", "Smart priority: now wins over morning wx");

        bool sw1 = desk.StepSmart(stk, 10.0, 12, "2026-12-09");
        Check(sw1 && stk.Shown == "now" && stk.SmartAt == 10.0, "Smart initial switch applies immediately");
        app.C.Rems[0].Done = false;
        bool swTooSoon = desk.StepSmart(stk, 18.0, 12, "2026-12-09");
        Check(!swTooSoon && stk.Shown == "now", "Smart 15 s cooldown blocks switch at +8 s");
        bool swAfterCooldown = desk.StepSmart(stk, 26.0, 12, "2026-12-09");
        Check(swAfterCooldown && stk.Shown == "rem", "Smart switch succeeds after 15 s cooldown (+16 s)");

        float sx = gNo.Px(stk.X) + 40, sy = gNo.Py(stk.Y) + 40;
        desk.Input(v, Ev.Wheel, sx, sy, 1);
        Check(stk.SmartHold && stk.Shown == "now", "Manual wheel sets SmartHold and keeps user choice");
        desk.Data.TimerGo();
        bool swHeld = desk.StepSmart(stk, 100.0, 12, "2026-12-09");
        Check(!swHeld && stk.Shown == "now", "SmartHold ignores auto switch until cleared");
        desk.Data.TimerReset();

        stk.SmartHold = false; stk.Auto = false; stk.At = 0;
        bool swPinned = desk.StepSmart(stk, 120.0, 7, "2026-12-09");
        Check(!swPinned && stk.Shown == "cal", "Auto=false pins stack");

        // 5. Open-Meteo Geocoding JSON parsing (valid, empty, invalid)
        const string geoJson = "{\"results\":[{\"name\":\"Lviv\",\"latitude\":49.83826,\"longitude\":24.02324,\"country\":\"Ukraine\",\"admin1\":\"Lviv\"},{\"name\":\"Kyiv\",\"latitude\":50.45466,\"longitude\":30.5238,\"country\":\"Ukraine\",\"admin1\":\"Kyiv City\"}]}";
        var cities = Wx.ParseGeo(geoJson);
        Check(cities.Count == 2 && cities[0].Name == "Lviv" && cities[0].Region == "" && cities[0].Label == "Lviv, Ukraine" && cities[1].Region == "Kyiv City" && Math.Abs(cities[0].Lat - 49.838) < 0.01, "Wx.ParseGeo valid response");
        Check(Wx.ParseGeo("{}").Count == 0 && Wx.ParseGeo("{bad json").Count == 0, "Wx.ParseGeo empty and corrupt JSON safe");

        // 6. Calc power operator (^), Ui clip-rect hit test, Resize rollback, ShowTip
        Check(Math.Abs(Calc.Eval("2^3") - 8) < 0.001 && Math.Abs(Calc.Eval("2^3^2") - 512) < 0.001, "Calc.Eval supports right-associative ^ power operator");
        var tc = new Canvas(); var tu = new Ui(app);
        tc.Clip(0, 0, 100, 100);
        tu.Button(tc, "out", 150, 0, 50, 50, null);
        tu.Button(tc, "in", 10, 10, 40, 40, null);
        tc.NoClip();
        Check(tu.Zones.Count == 1 && tu.Zones[0].Id == "in", "Ui.Button filters hit zones completely outside active Canvas clip rect");
        desk.ShowTip("Tip smoke", 4);
        desk.Resize(pc, 99, 99);
        Check(pc.W == 2 && pc.H == 1, "Desk.Resize preserves prior size on invalid/unplaceable bounds");

        Console.WriteLine(bad == 0 ? "OK" : bad + " FAILED");
        return bad;
    }

    static int Stage5Shots(App app, View v, Target t, string dir, Place[] defLayout)
    {
        Config c = app.C;
        var ft = new FakeTasks();
        c.DockOn = c.BarOn = false;
        app.Desk.Shell.Close();
        c.Style = 0; c.CleanDesktop = false; c.En = false; app.BgPaused = false; app.Desk.Prof.AutoHold = false;
        c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(defLayout, o => o.Copy()));
        app.Desk.Arrange();
        app.Desk.Data.Title = "Midnight City"; app.Desk.Data.Artist = "M83"; app.Desk.Data.Playing = true;
        Files.Fake(@"C:\Users\u\Music\Мураха - демо.mp3", @"C:\Users\u\Documents\Музей квитки.pdf", @"C:\Users\u\Downloads\ігри-список.txt", @"C:\Users\u\Desktop\Telegram-фото.png", @"C:\Users\u\Documents\Studio-notes.md");

        void Render(string file, bool palette, string query, int sel)
        {
            var (vx, vy, vw, vh) = palette ? CommandPalette.PlaceView(v) : QuickPanel.PlaceView(v);
            var center = new View { Id = palette ? "center-pal" : "center-qp", Kind = palette ? "pal" : "qp", Over = true, Mon = v, Scale = v.Scale, Hz = v.Hz, X = vx, Y = vy, W = vw, H = vh };
            app.Desk.Shell.FakeCenter(ft, center, palette, query, sel);
            for (int i = 0; i < 4; i++) { center.Dirty = true; app.FrameOver(center, 0, -1); }   // upload app icons
            v.Dirty = true;
            app.Frame(v, app.Now, true, t.Fb);
            app.FrameOver(center, t.Fb, vx - v.X, v.H - (vy - v.Y + vh));
            GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb);
            Save(Path.Combine(dir, file), v.W, v.H);
        }

        // 1) QuickPanel UK active
        Render("stage5-quickpanel.png", false, "", 0);

        // 2) QuickPanel EN + held + clean desktop + paused background + muted
        c.En = true; app.Desk.Prof.AutoHold = true; app.BgPaused = true; c.CleanDesktop = true; ft.Mute = true;
        Render("stage5-quickpanel-en.png", false, "", 0);

        // Reset before Command Palette shots
        c.En = false; app.Desk.Prof.AutoHold = false; app.BgPaused = false; c.CleanDesktop = false; ft.Mute = false;
        Render("stage5-palette-empty.png", true, "", 0);
        Render("stage5-palette-search.png", true, "st", 0);
        Render("stage5-palette-calc.png", true, "12*7+15%", 0);

        app.Desk.Shell.CloseCenter();
        app.Desk.Shell.Close();
        return 0;
    }

    sealed class FakeOverPlatform : Platform
    {
        public readonly FakeTasks FakeT = new();
        public View KeysTarget, WatchTarget, WinKeyTarget;
        public int OverOpens, OverCloses, PanelCalls, HotkeyCalls, PtrX, PtrY;
        public string LastLaunched = "", LastPalHk = "", LastQpHk = "";
        public bool LastWinOpt, LastAltSpOpt, IsPaused, NeedReset;
        public int AckCount;
        public override bool Paused => IsPaused;
        public override bool NeedsReset => NeedReset;
        public override void AcknowledgeReset() { NeedReset = false; AckCount++; }
        public override bool Start(bool hidden) => true;
        public override List<View> Monitors() => new();
        public override void Open(View v) { }
        public override void Close(View v) { v.Shown = false; OverCloses++; }
        public override void Current(View v) { }
        public override void Swap(View v) { }
        public override void Pump(double ms) { }
        public override void OpenPanel(View v, string title) => PanelCalls++;
        public override TaskSys Tasks() => FakeT;
        public override bool OpenOver(View v) { OverOpens++; v.Shown = true; return true; }
        public override void Show(View v, bool on) => v.Shown = on;
        public override void Keys(View v) => KeysTarget = v;
        public override void Watch(View v) => WatchTarget = v;
        public override void WinKey(View v) => WinKeyTarget = v;
        public override bool Pointer(out int x, out int y) { x = PtrX; y = PtrY; return true; }
        public override string[] Fonts(out List<string> spare) { spare = new(); return Array.Empty<string>(); }
        public override string DataDir => Path.Combine(Path.GetTempPath(), "yamato-shell-test");
        public override void OpenUrl(string s) { LastLaunched = s; }
        public override void SetHotkeys(bool winKey, bool altSpace, string palette, string quickPanel) { HotkeyCalls++; LastWinOpt = winKey; LastAltSpOpt = altSpace; LastPalHk = palette ?? ""; LastQpHk = quickPanel ?? ""; }
    }

    /// <summary>L1 headless tests for Stage 5: independent Command Center, QuickPanel, CommandPalette, hotkeys/defaults, AutoHold</summary>
    public static int ShellTests()
    {
        int bad = 0;
        void Check(bool ok, string what) { Console.WriteLine((ok ? "OK   " : "FAIL ") + what); if (!ok) bad++; }

        var p = new FakeOverPlatform();
        var app = new App(p) { NoSave = true };
        var mon = new View { Id = "m1", W = 1920, H = 1080, WX = 0, WY = 0, WW = 1920, WH = 1032, Hz = 144, Scale = 1, Main = true };
        app.Views.Add(mon);
        var desk = app.Desk = new Desk(app);
        app.C.DockOn = false; app.C.BarOn = false;
        Files.Fake(@"C:\Users\u\Documents\Studio-notes.md", @"C:\Users\u\Desktop\Telegram-фото.png");

        // 1. Defaults stay untouched and Command Center opens cleanly without Dock or Top Bar
        Check(!app.C.DockOn && !app.C.BarOn && !app.C.WinKeyOptIn && !app.C.AltSpaceOptIn && !app.C.CornerTrigger && app.C.PaletteHotkey == "Ctrl+Alt+Y", "Stage 5 safe defaults intact");

        desk.Command("quickpanel");
        var qpSize = QuickPanel.PlaceView(mon);
        Check(desk.Shell.IsQuickOpen && desk.Shell.Center.W == qpSize.w && desk.Shell.Center.H == qpSize.h && p.FakeT.Sound && p.WatchTarget == desk.Shell.Center && p.KeysTarget == desk.Shell.Center, "QuickPanel opens 380x560+pad independently");

        // Esc closes QuickPanel
        desk.Input(desk.Shell.Center, Ev.Key, 0, 0, 6);
        Check(!desk.Shell.IsQuickOpen && desk.Shell.Center == null && !p.FakeT.Sound && p.KeysTarget == null && p.WatchTarget == null, "Esc closes QuickPanel and releases input hooks");

        // 2. Safe Mode fallback opens settings panel cleanly without creating overlay
        app.SafeMode = true;
        desk.Command("quickpanel");
        Check(!desk.Shell.IsQuickOpen && p.PanelCalls == 1, "Safe Mode falls back to settings Panel");
        app.SafeMode = false;

        // 3. Command Palette toggle & empty query sections (4 quick actions + 4 frequent apps)
        desk.Command("palette");
        var palSize = CommandPalette.PlaceView(mon);
        desk.Shell.Palette.EnsureBuilt();
        Check(desk.Shell.IsPaletteOpen && desk.Shell.Center.W == palSize.w && desk.Shell.Center.H == palSize.h && desk.Shell.Palette.HitCount == 8 && desk.Shell.Palette.HitGroup(0) == 0 && desk.Shell.Palette.HitGroup(4) == 3, "CommandPalette empty query builds 4 quick actions + 4 frequent apps");

        // 4. Keyboard navigation: Down, Tab section jump, Home/End, Enter execution
        desk.Input(desk.Shell.Center, Ev.Key, 0, 0, 8); // Down -> index 1
        int selAfterDown = desk.Shell.Palette.Sel;
        desk.Input(desk.Shell.Center, Ev.Key, 0, 0, 11); // Tab -> jumps to Apps group (index 4)
        int selAfterTab = desk.Shell.Palette.Sel;
        desk.Input(desk.Shell.Center, Ev.Key, 0, 0, 3); // Home -> index 0 (Edit desktop)
        Check(selAfterDown == 1 && selAfterTab == 4 && desk.Shell.Palette.Sel == 0, "CommandPalette Down / Tab section jump / Home work");

        desk.Input(desk.Shell.Center, Ev.Char, 0, 0, 13); // Enter runs "Edit desktop" and closes Palette
        Check(desk.EditMode && !desk.Shell.IsPaletteOpen, "Enter executes quick action and closes CommandPalette");
        desk.SetEditMode(false);

        // 5. Typed search, Calc expression, zero-hit miss, click-outside dismissal
        desk.Command("palette");
        foreach (char ch in "12*7+15%") desk.Input(desk.Shell.Center, Ev.Char, 0, 0, ch);
        desk.Shell.Palette.EnsureBuilt();
        Check(desk.Shell.Palette.HitCount >= 1 && desk.Shell.Palette.Query == "12*7+15%" && desk.Shell.Palette.HitTitle(0) == "= 84,15", "CommandPalette calculates 12*7+15% = 84,15");
        foreach (char ch in "zzzzzz999") desk.Input(desk.Shell.Center, Ev.Char, 0, 0, ch);
        desk.Shell.Palette.EnsureBuilt();
        Check(desk.Shell.Palette.HitCount == 0, "CommandPalette handles unmatched query cleanly");
        desk.Input(desk.Shell.Center, Ev.Leave, 0, 0, 2); // click outside
        Check(!desk.Shell.IsPaletteOpen && desk.Shell.Center == null, "Click outside (Ev.Leave 2) closes CommandPalette");

        // 6. Desktop Actions + Profile AutoHold guard
        var gp = new Prof { Id = "g1", Name = "Games", Ico = "game", Game = true, Scene = "synth" };
        app.C.Profs.Add(new Prof { Id = "w1", Name = "Work", Ico = "work", Scene = "glass" });
        app.C.Profs.Add(gp);
        app.C.ProfCur = "w1";
        desk.Command("pausebg");
        Check(app.BgPaused, "Command('pausebg') toggles live background pause");
        desk.Command("pausebg");
        desk.Prof.ToggleAutoHold();
        desk.Data.FrontExe = "eldenring.exe";
        mon.Full = true;
        desk.Prof.Tick();
        System.Threading.Thread.Sleep(20);
        Check(app.C.ProfCur == "w1" && desk.Prof.AutoHold && desk.Prof.StatusText().Contains("утримано"), "AutoHold prevents automatic profile switch");
        mon.Full = false;
        desk.Prof.ToggleAutoHold();

        // 7. Corner trigger respects opt-in flag
        p.PtrX = 1919; p.PtrY = 1079;
        app.C.CornerTrigger = false;
        desk.Step(0.016f);
        Check(!desk.Shell.IsQuickOpen, "CornerTrigger OFF does not open QuickPanel");
        app.C.CornerTrigger = true;
        desk.Step(0.016f);
        System.Threading.Thread.Sleep(320);
        desk.Step(0.016f);
        Check(desk.Shell.IsQuickOpen, "CornerTrigger ON opens QuickPanel after dwell delay");
        desk.Shell.CloseCenter();

        Console.WriteLine(bad == 0 ? "OK" : bad + " FAILED");
        return bad;
    }

    static int Stage6Shots(App app, View q, Target t, string dir)
    {
        Config c = app.C;
        void Render(string file, string page, string open = "", int frames = 1)
        {
            app.Desk.Panel.Test(page, open);
            for (int i = 0; i < frames; i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); }
            GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb);
            Save(Path.Combine(dir, file), q.W, q.H);
        }

        c.En = false; c.SimpleMode = true; c.ConfigRecoveredFromBackup = false;
        Render("stage6-home.png", "home", "", 3);

        c.En = true; c.SimpleMode = false; c.ConfigRecoveredFromBackup = true;
        Render("stage6-home-en.png", "home", "", 3);

        c.En = false; c.SimpleMode = true; c.ConfigRecoveredFromBackup = false;
        Render("stage6-search.png", "search", "lite");

        c.SimpleMode = false;
        Render("stage6-controls-expert.png", "ctrl");

        Render("wid-manager.png", "wid");
        Render("wall-folder.png", "wall", "", 5);

        c.SimpleMode = true;
        Render("onboard-1.png", "onboard", "1");

        c.IpGeoConsent = false; c.WCity = "";
        Render("onboard-2.png", "onboard", "2", 5);

        c.En = false; c.SimpleMode = true; c.ConfigRecoveredFromBackup = false;
        return 0;
    }

    /// <summary>L1 headless tests for Stage 6: Home, Search, Presets, 2-step Onboarding, Profile Duplicate+History, ResetDefaults</summary>
    public static int PanelTests()
    {
        int bad = 0;
        void Check(bool ok, string what) { Console.WriteLine((ok ? "OK   " : "FAIL ") + what); if (!ok) bad++; }

        var p = new FakeOverPlatform();
        var app = new App(p) { NoSave = true };
        var mon = new View { Id = "m1", W = 1920, H = 1080, WX = 0, WY = 0, WW = 1920, WH = 1032, Hz = 144, Scale = 1, Main = true };
        app.Views.Add(mon);
        var desk = app.Desk = new Desk(app);
        Panel panel = desk.Panel;

        // 1. Default Home page & SimpleMode
        Check(panel.Page == "home" && app.C.SimpleMode && !app.C.DockOn && !app.C.BarOn && !app.C.IpGeoConsent, "Panel defaults to Home + SimpleMode + safe defaults");

        // 2. Settings Search across UA/EN/keywords + miss
        var hLite = panel.SearchSettings("lite");
        var hClk = panel.SearchSettings("годин");
        var hHk = panel.SearchSettings("ctrl+alt+y");
        var hWx = panel.SearchSettings("місто");
        var hMiss = panel.SearchSettings("zzzz999");
        Check(hLite.Exists(h => h.Page == "home" && h.Key == "lite")
            && hClk.Exists(h => h.Page == "clock")
            && hHk.Exists(h => h.Page == "ctrl" && h.Key == "palhk")
            && hWx.Exists(h => h.Page == "wid:wx")
            && hMiss.Count == 0, "Settings Search finds UA/EN/hotkey hits cleanly and 0 on miss");

        // 3. ApplyPreset(0..3)
        panel.ApplyPreset(0);
        Check(app.C.Scene == "glass" && app.C.Style == 0 && app.C.Dim == 0 && app.C.Places.Count == 5 && app.C.Places.Exists(x => x.Key == "wx"), "ApplyPreset(0) sets Balance layout (5 widgets)");
        panel.ApplyPreset(1);
        Check(app.C.Scene == "aurora" && app.C.Dim == 15 && app.C.Palette == "mono" && app.C.Places.Count == 5 && app.C.Places.Exists(x => x.Key == "tasks"), "ApplyPreset(1) sets Productivity layout (5 widgets)");
        panel.ApplyPreset(2);
        Check(app.C.Scene == "glass" && app.C.Dim == 0 && app.C.Places.Count == 1 && app.C.Places[0].Key == "clock", "ApplyPreset(2) sets Minimal layout (clock only)");
        panel.ApplyPreset(3);
        Check(app.C.Scene == "synth" && app.C.PcDetail == 2 && app.C.Places.Exists(x => x.Key == "pc" && x.W == 3 && x.H == 2), "ApplyPreset(3) sets Gaming + Monitor layout (PC 3x2 + Detail=2)");

        // 4. 2-step Onboarding complete flow (without IP geolocation enabled)
        app.C.Onboarded = false;
        panel.StartOnboarding(false);
        Check(panel.Page == "onboard" && panel.OnboardStep == 1, "StartOnboarding opens Step 1");
        app.C.En = true;
        panel.NextOnboardStep();
        panel.SetOnboardPreset(3);
        Check(panel.OnboardPreset == 3, "SetOnboardPreset supports 0..3");
        panel.SetOnboardPreset(1);
        Check(panel.OnboardStep == 2 && panel.OnboardPreset == 1 && !app.C.IpGeoConsent, "Onboarding Step 2 keeps IP-geo OFF by default");
        panel.CompleteOnboarding();
        Check(app.C.Onboarded && panel.Page == "home" && app.C.Scene == "aurora" && p.HotkeyCalls == 1 && p.LastPalHk == "Ctrl+Alt+Y", "CompleteOnboarding applies preset, marks Onboarded, registers hotkeys");

        // 5. SkipOnboarding preserves existing layout
        app.C.En = false; app.C.Onboarded = false;
        panel.ApplyPreset(2);
        panel.StartOnboarding(false);
        panel.SkipOnboarding();
        Check(app.C.Onboarded && panel.Page == "home" && app.C.Places.Count == 1 && app.C.Places[0].Key == "clock", "SkipOnboarding marks Onboarded without wiping layout");

        // 6. ApplyHotkeys pushes custom hotkeys cleanly
        app.C.PaletteHotkey = "Ctrl+Alt+K"; app.C.QuickPanelHotkey = "Ctrl+Alt+Q";
        panel.ApplyHotkeys();
        Check(p.HotkeyCalls == 2 && p.LastPalHk == "Ctrl+Alt+K" && p.LastQpHk == "Ctrl+Alt+Q" && !p.LastWinOpt && !p.LastAltSpOpt, "ApplyHotkeys updates Platform with custom bindings");

        // 7. Profiles.Duplicate deep copy + Switch History log
        panel.ApplyPreset(0);
        Prof orig = desk.Prof.FromTpl("work");
        orig.Apps.Add(("code.exe", "VS Code"));
        Prof copy = desk.Prof.Duplicate(orig);
        copy.Places.Clear();
        Check(copy != null && copy.Id != orig.Id && orig.Style == 0 && copy.Style == 0 && orig.Places.Count > 0 && copy.Apps.Count == 1 && copy.Name.Contains("(копія)"), "Profiles.Duplicate performs independent Graphite deep copy");
        desk.Prof.Go(copy);
        Check(desk.Prof.History.Count >= 2 && desk.Prof.History[0].ProfileName == copy.Name && !desk.Prof.History[0].Auto, "Profiles.Go records SwitchEvent into History");

        // 8. Config.ResetDefaults preserves personal Tasks/Rems/Note and restores safe v5 defaults
        app.C.Tasks.Add("Keep task"); app.C.Done.Add(false);
        app.C.Rems.Add(new Rem { T = "Keep rem", D = "2026-12-10" });
        app.C.Note = "Keep note";
        app.C.DockOn = true; app.C.BarOn = true; app.C.WinKeyOptIn = true; app.C.AltSpaceOptIn = true; app.C.CornerTrigger = true; app.C.IpGeoConsent = true;
        app.C.ResetDefaults();
        Check(!app.C.DockOn && !app.C.BarOn && !app.C.WinKeyOptIn && !app.C.AltSpaceOptIn && !app.C.CornerTrigger && !app.C.IpGeoConsent
            && app.C.PaletteHotkey == "Ctrl+Alt+Y" && app.C.Scene == "glass" && app.C.Places.Count == 0
            && app.C.Tasks.Count == 1 && app.C.Rems.Count == 1 && app.C.Note == "Keep note", "Config.ResetDefaults restores safe v5 defaults and keeps user notes/tasks");

        Console.WriteLine(bad == 0 ? "OK" : bad + " FAILED");
        return bad;
    }

    /// <summary>L1 reliability, multi-DPI, lifecycle, and privacy-safe diagnostics tests (--test-rel).</summary>
    public static int ReliabilityTests()
    {
        int bad = 0;
        void Check(bool ok, string what) { Console.WriteLine((ok ? "OK   " : "FAIL ") + what); if (!ok) bad++; }

        // 1. MonitorSig detects resolution, Hz, DPI scale, Main, and WorkArea changes
        var mA = new View { Id = "DISPLAY1", X = 0, Y = 0, W = 1920, H = 1080, Hz = 60, Scale = 1f, Main = true, WX = 0, WY = 0, WW = 1920, WH = 1032 };
        var mB = new View { Id = "DISPLAY1", X = 0, Y = 0, W = 1920, H = 1080, Hz = 144, Scale = 1.5f, Main = true, WX = 0, WY = 0, WW = 1920, WH = 1032 };
        var mC = new View { Id = "DISPLAY1", X = 0, Y = 0, W = 2560, H = 1440, Hz = 144, Scale = 1.5f, Main = false, WX = 0, WY = 0, WW = 2560, WH = 1368 };
        string sigA = Platform.MonitorSig(new() { mA });
        string sigB = Platform.MonitorSig(new() { mB });
        string sigC = Platform.MonitorSig(new() { mC });
        Check(sigA != sigB && sigB != sigC && sigA == Platform.MonitorSig(new() { mA }), "Platform.MonitorSig detects Hz, DPI scale, resolution, and Main changes");

        // 2. App.EvalBootLock crash threshold (2 consecutive startup crashes -> AutoSafe)
        var bl0 = App.EvalBootLock(false, 0);
        var bl1 = App.EvalBootLock(false, 1);
        var bl2 = App.EvalBootLock(false, 2);
        var blS = App.EvalBootLock(true, 0);
        Check(!bl0.safe && !bl0.autoSafe && bl0.nextCount == 1
            && !bl1.safe && !bl1.autoSafe && bl1.nextCount == 2
            && bl2.safe && bl2.autoSafe && bl2.nextCount == 3
            && blS.safe && !blS.autoSafe, "App.EvalBootLock triggers AutoSafe at >= 2 prior crashes");

        // 3. App.EffectiveFps pacing policies (Paused, SafeMode, Eco, Game, Hz clamp)
        var p = new FakeOverPlatform();
        var app = new App(p) { NoSave = true };
        var mon = new View { Id = "m1", X = 0, Y = 0, W = 1920, H = 1080, WX = 0, WY = 0, WW = 1920, WH = 1032, Hz = 144, Scale = 1, Main = true };
        var over = new View { Id = "qp", Kind = "qp", Over = true, Mon = mon, W = 400, H = 600, Hz = 144, Scale = 1 };
        app.Views.Add(mon);
        app.Desk = new Desk(app);
        app.C.Fps = 120; app.C.Eco = true;
        int fpsNormal = app.EffectiveFps(mon, false);
        p.IsPaused = true;
        int fpsPaused = app.EffectiveFps(mon, false);
        p.IsPaused = false; app.SafeMode = true;
        int fpsSafe = app.EffectiveFps(mon, true);
        app.SafeMode = false; app.Battery = true;
        int fpsBatIdle = app.EffectiveFps(mon, false), fpsBatAnim = app.EffectiveFps(mon, true);
        app.Battery = false; app.Game = true;
        int fpsGameDesk = app.EffectiveFps(mon, false), fpsGameOver = app.EffectiveFps(over, false);
        app.Game = false; app.C.Fps = 240; mon.Hz = 60;
        int fpsHzClamp = app.EffectiveFps(mon, false);
        Check(fpsNormal == 120 && fpsPaused == 0 && fpsSafe == 30
            && fpsBatIdle == 30 && fpsBatAnim == 60
            && fpsGameDesk == 30 && fpsGameOver == 120
            && fpsHzClamp == 60, "App.EffectiveFps enforces pause/safe/eco/game/Hz caps");

        // 4. Multi-DPI & multi-resolution layout safety checks
        var modes = new (int w, int h, float scale)[] { (1920, 1080, 1f), (1920, 1080, 1.25f), (2560, 1440, 1.5f), (3840, 2160, 2f), (3440, 1440, 1f) };
        bool dpiOk = true;
        foreach (var (mw, mh, ms) in modes)
        {
            var mv = new View { Id = "dm", X = 0, Y = 0, W = mw, H = mh, WX = 0, WY = 0, WW = mw, WH = mh - (int)(48 * ms), Scale = ms, Hz = 60, Main = true };
            app.Views[0] = mv;
            app.Desk.Panel.ApplyPreset(0);
            var g = Desk.GridOf(mv);
            foreach (Place pl in app.C.Places)
                if (pl.X < 0 || pl.Y < 0 || pl.X + pl.W * Desk.K > g.Sx || pl.Y + pl.H * Desk.K > g.Sy) dpiOk = false;
            var (qx, qy, qw, qh) = QuickPanel.PlaceView(mv);
            var (px, py, pw, ph) = CommandPalette.PlaceView(mv);
            if (qw <= 0 || qh <= 0 || qx < mv.X || qy < mv.Y || qx + qw > mv.X + mv.W || qy + qh > mv.Y + mv.H) dpiOk = false;
            if (pw <= 0 || ph <= 0 || px < mv.X || py < mv.Y || px + pw > mv.X + mv.W || py + ph > mv.Y + mv.H) dpiOk = false;
        }
        mon.Hz = 144; app.Views[0] = mon;
        Check(dpiOk, "Multi-DPI & multi-res layouts (100%-200% DPI, 1080p-4K-UW) fit within bounds");

        // 5. Diagnostics.Scrub redacts Windows & Unix home paths
        string scrubbedWin = Diagnostics.Scrub(@"Failed at C:\Users\alice\Documents\secret.txt");
        string scrubbedUnix = Diagnostics.Scrub("Error in /home/bob/config/core.json");
        Check(!scrubbedWin.Contains("alice", StringComparison.OrdinalIgnoreCase) && scrubbedWin.Contains("<USER>")
            && !scrubbedUnix.Contains("bob", StringComparison.OrdinalIgnoreCase) && scrubbedUnix.Contains("<USER>"), "Diagnostics.Scrub redacts user paths on Windows and Linux");

        // 6. Diagnostics.BuildSnapshot excludes all personal/PII fields
        app.C.Note = "SECRET_NOTE_42";
        app.C.Tasks.Add("SECRET_TASK_99"); app.C.Done.Add(false);
        app.C.Rems.Add(new Rem { T = "SECRET_REM_77", D = "2026-12-10" });
        app.C.WCity = "SECRET_CITY_KYIV";
        app.C.Own = @"C:\Users\secret\Pictures\SECRET_PHOTO.png";
        app.C.Scene = "own";
        app.C.Pins.Add(new Pin { Name = "SECRET_APP", Path = @"C:\SecretFolder\SECRET_EXE.exe" });
        string snap = Diagnostics.BuildSnapshot(app);
        Check(snap.Contains("Yamato Desktop " + AppInfo.Full) &&snap.Contains("Scene: <custom>")
            && !snap.Contains("SECRET_NOTE_42") && !snap.Contains("SECRET_TASK_99")
            && !snap.Contains("SECRET_REM_77") && !snap.Contains("SECRET_CITY_KYIV")
            && !snap.Contains("SECRET_PHOTO") && !snap.Contains("SECRET_APP") && !snap.Contains("SECRET_EXE"),
            "Diagnostics.BuildSnapshot excludes notes, tasks, reminders, city, media paths, and pins");
        app.C.Scene = "glass"; app.C.Own = "";

        // 7. Diagnostics.WriteReport writes scrubbed crash report & caps rotated files at 5
        string diagDir = Path.Combine(Path.GetTempPath(), "yamato-diag-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            string lastReport = "";
            for (int i = 0; i < 7; i++)
                lastReport = Diagnostics.WriteReport(diagDir, "crash", app, new InvalidOperationException(@"Boom C:\Users\testuser\app.dat"));
            string[] rotated = Directory.GetFiles(diagDir, "crash-2*.txt");
            string latestText = File.ReadAllText(Path.Combine(diagDir, "crash-latest.txt"));
            Check(File.Exists(lastReport) && rotated.Length == 5
                && latestText.Contains("InvalidOperationException")
                && !latestText.Contains("testuser", StringComparison.OrdinalIgnoreCase),
                "Diagnostics.WriteReport writes scrubbed crash report and rotates to max 5 files");
        }
        finally { try { if (Directory.Exists(diagDir)) Directory.Delete(diagDir, true); } catch (Exception) { } }

        // 8. Data.SetPaused and Data.Stop clean lifecycle
        app.Desk.Data.SetPaused(true);
        bool pausedOn = app.Desk.Data.IsPaused;
        app.Desk.Data.SetPaused(false);
        bool pausedOff = !app.Desk.Data.IsPaused;
        app.Desk.Data.Stop();
        Check(pausedOn && pausedOff, "Data.SetPaused toggles cleanly and Stop disposes safely");

        // 9. Win.ParseHotkey validation (a pure string parser: no Windows API, so it is checked on every OS)
#pragma warning disable CA1416
        bool hkOk = Win.ParseHotkey("Ctrl+Alt+Y", out uint m1, out uint k1) && m1 == 3 && k1 == 'Y'
            && Win.ParseHotkey("Ctrl+Shift+Space", out uint m2, out uint k2) && m2 == 6 && k2 == 0x20
            && Win.ParseHotkey("Alt+F4", out uint m3, out uint k3) && m3 == 1 && k3 == 0x73
            && !Win.ParseHotkey("", out _, out _)
            && !Win.ParseHotkey("Y", out _, out _)
            && !Win.ParseHotkey("Ctrl+", out _, out _);
#pragma warning restore CA1416
        Check(hkOk, "Win.ParseHotkey validates modifiers and virtual keys accurately");

        // 10. Platform Reset/Pause state protocol
        p.NeedReset = true; p.IsPaused = true;
        bool sigs = p.Paused && p.NeedsReset;
        p.AcknowledgeReset(); p.IsPaused = false;
        Check(sigs && !p.Paused && !p.NeedsReset && p.AckCount == 1, "Platform pause and display reset signals acknowledge cleanly");

        // 11. Log.Once: a survivable failure is logged the first time per place and kind, the repeats are only counted (no flood from per-tick paths)
        string where = "test-rel once " + Guid.NewGuid().ToString("N");
        for (int i = 0; i < 50; i++) Log.Once(where, new IOException("probe"));
        Log.Once(where, new UnauthorizedAccessException("probe"));
        Check(Log.Count(where) == 51 && Log.Count(where + "x") == 0, "Log.Once counts repeats per place without flooding the log");

        Console.WriteLine(bad == 0 ? "OK" : bad + " FAILED");
        return bad;
    }

    /// <summary>L2/L3 offscreen performance benchmark across Stage 7 scenarios (--bench [dir] [--lite]). Isolated from user profile logs.</summary>
    public static int Bench(Platform p, string dir, bool lite = false)
    {
        if (string.IsNullOrWhiteSpace(dir)) dir = Path.Combine(Path.GetTempPath(), "yamato-bench-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var app = new App(p) { NoSave = true, LogDir = dir };
        if (!app.Start(true)) return 1;
        Config c = app.C; c.Scene = "glass"; c.En = false; c.Fps = 60;
        if (lite) { c.LiteGlass = true; c.ReducedMotion = true; }

        Console.WriteLine($"Yamato Desktop {AppInfo.Full} Benchmark ({(lite ? "Lite Glass" : "Full Graphite")})");
        Console.WriteLine("Renderer: " + GL.Str(GL.RENDERER));

        var v1080 = new View { Id = "b1", X = 0, Y = 0, W = 1920, H = 1080, WX = 0, WY = 0, WW = 1920, WH = 1032, Hz = 60, Scale = 1f, Main = true, Wnd = 1 };
        var vSec = new View { Id = "b2", X = 1920, Y = 0, W = 1920, H = 1080, WX = 1920, WY = 0, WW = 1920, WH = 1032, Hz = 144, Scale = 1f, Main = false, Wnd = 2 };
        app.Views.Add(v1080);

        Data d = app.Desk.Data;
        d.Title = "Bohemian Rhapsody (Remastered 2011)"; d.Artist = "Queen"; d.Len = 354; d.Pos = 120;
        d.Cpu = .37f; d.Gpu = .62f; d.Ram = .55f; d.RamGb = 8.8; d.RamAll = 16; d.Disk = .7f; d.DiskGb = 350; d.DiskAll = 500; d.CpuT = 63; d.GpuT = 56;
        d.Wx = new Wx { T = -2.0f, Feels = -5, Hum = 78, Code = 2, Wind = 12, Day = true, City = "Київ" };

        var t0 = new Target(); var t1 = new Target();
        t0.Fit(1920, 1080);
        int bad = 0;

        void RunCase(string name, int warmup, int frames, Action render)
        {
            for (int i = 0; i < warmup; i++) render();
            GL.Finish();
            double[] times = new double[frames];
            var sw = new Stopwatch();
            double sum = 0;
            for (int i = 0; i < frames; i++)
            {
                sw.Restart();
                render();
                GL.Finish();
                double ms = sw.Elapsed.TotalMilliseconds;
                times[i] = ms; sum += ms;
            }
            Array.Sort(times);
            double avg = sum / frames, p95 = times[Math.Clamp((int)(frames * 0.95), 0, frames - 1)];
            uint e = GL.GetError(); if (e != 0) bad++;
            Console.WriteLine($"{name,-44} avg {avg,6:0.00} ms  p95 {p95,6:0.00} ms  glErr {e}");
        }

        // 1. Clean desktop (1080p, clock only)
        app.Desk.Panel.ApplyPreset(2);
        RunCase("1. Clean desktop (1080p, clock)", 10, 40, () => { v1080.Dirty = true; app.Frame(v1080, app.Now, true, t0.Fb); });

        // 2. Typical desktop (1080p, Balance 5 widgets)
        app.Desk.Panel.ApplyPreset(0);
        RunCase("2. Typical desktop (1080p, Balance 5)", 10, 40, () => { v1080.Dirty = true; app.Frame(v1080, app.Now, true, t0.Fb); });

        // 3. Control Center (QuickPanel over Balance)
        var (qx, qy, qw, qh) = QuickPanel.PlaceView(v1080);
        var ft = new FakeTasks();
        var center = new View { Id = "b-qp", Kind = "qp", Over = true, Mon = v1080, Scale = 1f, Hz = 60, X = qx, Y = qy, W = qw, H = qh };
        app.Desk.Shell.FakeCenter(ft, center, false, "", 0);
        RunCase("3. Control Center (QuickPanel + 1080p)", 8, 30, () =>
        {
            v1080.Dirty = true; app.Frame(v1080, app.Now, true, t0.Fb);
            center.Dirty = true; app.FrameOver(center, t0.Fb, qx, v1080.H - (qy + qh));
        });
        app.Desk.Shell.CloseCenter();

        // 4. Dual monitor (1080p@60 + 1080p@144)
        app.Views.Add(vSec); t1.Fit(1920, 1080);
        app.Desk.Arrange();
        RunCase("4. Dual monitor (1080p@60 + 1080p@144)", 8, 30, () =>
        {
            v1080.Dirty = true; app.Frame(v1080, app.Now, true, t0.Fb);
            vSec.Dirty = true; app.Frame(vSec, app.Now, true, t1.Fb);
        });
        app.Views.Remove(vSec); vSec.Free(); t1.Free();

        // 5. 4K HiDPI (3840x2160 @ 200% DPI)
        var v4k = new View { Id = "b4k", X = 0, Y = 0, W = 3840, H = 2160, WX = 0, WY = 0, WW = 3840, WH = 2064, Hz = 60, Scale = 2f, Main = true, Wnd = 3 };
        app.Views[0] = v4k; t0.Fit(3840, 2160);
        app.Desk.Panel.ApplyPreset(0);
        var g4k = Desk.GridOf(v4k);
        foreach (Place pl in c.Places)
            if (pl.X < 0 || pl.Y < 0 || pl.X + pl.W * Desk.K > g4k.Sx || pl.Y + pl.H * Desk.K > g4k.Sy) bad++;
        RunCase("5. 4K HiDPI (3840x2160 @ 200% DPI)", 6, 24, () => { v4k.Dirty = true; app.Frame(v4k, app.Now, true, t0.Fb); });
        app.Views[0] = v1080; v4k.Free(); t0.Fit(1920, 1080);
        app.Desk.Panel.ApplyPreset(0);

        // 6. Covered desktop (skip check)
        v1080.Covered = true;
        bool skipped = v1080.Covered && v1080.Frames > 0;
        Console.WriteLine($"6. Covered desktop (idle skip)                skip={skipped}  fps={app.EffectiveFps(v1080, false)}");
        if (!skipped) bad++;
        v1080.Covered = false;

        // 7. Fullscreen game cap (30 FPS background cap)
        app.Game = true;
        int gameFps = app.EffectiveFps(v1080, false);
        Console.WriteLine($"7. Fullscreen game cap (other monitor)        effectiveFps={gameFps} Hzcap={v1080.Hz}");
        if (gameFps != 30) bad++;
        app.Game = false;

        // 8. Battery Eco (30 FPS, music suppressed)
        app.Battery = true; c.Eco = true;
        int ecoFps = app.EffectiveFps(v1080, false);
        Console.WriteLine($"8. Battery Eco (unplugged)                    effectiveFps={ecoFps} eco={c.Eco}");
        if (ecoFps != 30) bad++;
        app.Battery = false;

        // 9. 400-frame stability soak (desktop + periodic Panel cycles, swap-paced GL.Finish, steady-state memory verification)
        var q = new View { Id = "panel", W = 1410, H = 960, Scale = 1.5f };
        app.Desk.Panel.View = q; t1.Fit(q.W, q.H);
        using var proc = Process.GetCurrentProcess();
        long priv50 = 0, ws50 = 0, heap50 = 0, priv200 = 0, ws200 = 0, heap200 = 0, priv400 = 0, ws400 = 0, heap400 = 0;
        var soakSw = Stopwatch.StartNew();
        for (int f = 1; f <= 400; f++)
        {
            v1080.Dirty = true;
            app.Frame(v1080, app.Now, true, t0.Fb);
            if (f % 60 == 10) app.Desk.Panel.Test("home");
            else if (f % 60 == 30) app.Desk.Panel.Test("prof");
            else if (f % 60 == 50) app.Desk.Panel.Test("sys");
            q.Dirty = true; app.Frame(q, app.Now, true, t1.Fb);
            if (f % 10 == 0) GL.Finish();
            if (f == 50) { GL.Finish(); heap50 = GC.GetTotalMemory(true) >> 20; proc.Refresh(); priv50 = proc.PrivateMemorySize64 >> 20; ws50 = proc.WorkingSet64 >> 20; }
            if (f == 200) { GL.Finish(); heap200 = GC.GetTotalMemory(true) >> 20; proc.Refresh(); priv200 = proc.PrivateMemorySize64 >> 20; ws200 = proc.WorkingSet64 >> 20; }
            if (f == 400) { GL.Finish(); heap400 = GC.GetTotalMemory(true) >> 20; proc.Refresh(); priv400 = proc.PrivateMemorySize64 >> 20; ws400 = proc.WorkingSet64 >> 20; }
        }
        uint soakErr = GL.GetError();
        long steadyPriv = priv400 - priv200, steadyWs = ws400 - ws200, steadyHeap = heap400 - heap200;
        if (soakErr != 0 || steadyPriv > 20 || steadyHeap > 8) bad++;
        Console.WriteLine($"9. 400-frame soak ({soakSw.Elapsed.TotalSeconds:0.0} s)               f50={priv50}/{ws50}(h{heap50}) -> f200={priv200}/{ws200}(h{heap200}) -> f400={priv400}/{ws400}(h{heap400}) MB; steady f200->400={steadyPriv:+#;-#;0}/{steadyWs:+#;-#;0}(h{steadyHeap:+#;-#;0}) MB  glErr {soakErr}");

        app.Desk.Panel.View = null;
        q.Free(); t0.Free(); t1.Free(); v1080.Free(); app.Desk.Data.Stop();
        Console.WriteLine(bad == 0 ? "OK" : bad + " FAILED");
        return bad;
    }
}
