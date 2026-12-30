using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace Yamato;

/// <summary>The L1 self-test suites (--text, --test-config, --test-desk, --test-shell, --test-panel, --test-rel) and the --desk picture set.
/// Only in the test build (-p:YamatoTests=true, see Build.bat / installer/build-linux.sh): the program people install does not carry them.</summary>
static unsafe partial class Test
{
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
           kTab.ok && kTab.code == 11 && kLTab.ok && kLTab.code == 12 && kPgU.code == 9 && kPgD.code == 10 &&
           kBs.ok && kBs.ev == Ev.Char && kBs.code == 8 && kRet.code == 13 && kPaste.ev == Ev.Char && kPaste.code == 22 &&
           kUk.ok && kUk.chars == "Ї" && !kBad.ok && !kSur.ok, "Unix.MapKey: arrows/Tab/PgUp/PgDn/Ctrl+V/UTF-32 Cyrillic");

        Ok(Unix.IsAllowedIpcCommand("panel") && Unix.IsAllowedIpcCommand("quit") && Unix.IsAllowedIpcCommand("next") &&
           !Unix.IsAllowedIpcCommand("lock") && !Unix.IsAllowedIpcCommand("autohold") && Unix.IsAllowedIpcCommand("edit") && Unix.IsAllowedIpcCommand("clean") &&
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
        c.Tasks.Clear(); c.Tasks.AddRange(new Todo[] { new() { T = "Купити хліб", Star = true }, new() { T = "Записати кліп для TikTok" }, new() { T = "Доробити третій етап" }, new() { T = "Подзвонити", Done = true } }); c.Note = "Нативне ядро працює без браузера.\nПеревірити на ноутбуці та другому моніторі.";
        c.Rems.Clear(); c.Rems.AddRange(new Rem[] { new() { T = "Оплатити інтернет", D = Rems.Plus(-1) }, new() { T = "Забрати посилку", D = Rems.Today }, new() { T = "День народження Олі", D = Rems.Plus(1) }, new() { T = "Перевірити ядро на ноутбуці" }, new() { T = "Здати звіт", D = Rems.Plus(7) }, new() { T = "Купити подарунок", Done = true } });
        foreach (string k in new[] { "AC", "1", "2", "×", "3", "4", "+", "5", "0", ",", "5" }) Calc.Press(k); Usage.Fake();
        if (dir.EndsWith("lists")) { int lb = Lists(app, v, new Target(), dir); Console.WriteLine("lists: problems " + lb); return lb; }   // only the lists of the settings and the notice of a new version
        if (dir.EndsWith("checks")) { int cb = DeskChecks(app, v, new Target(), dir); Console.WriteLine("checks: problems " + cb); return cb; }   // only the widgets under the mouse: a few seconds
        bool originalMotion = c.ReducedMotion;
        c.ReducedMotion = true; // Capture fully visible widgets even on their first frame.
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
        for (int st = 1; st <= Look.Glass; st++) for (int li = 0; li < (st >= Look.Code ? 3 : 2); li++)
        {
            c.Style = st; c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[li], o => o.Copy())); app.Desk.Arrange();
            v.Dirty = true; t.Fit(1920, 1080); app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"style{st}-{li}.png"), 1920, 1080);
        }
        Ok2(Look.DotsW("12:45", 7) > 0, "dot numbers", ref bad);
        c.Style = 0;
        // the designs of the big clock, each in four sizes
        { const int K = Desk.K;
          for (int lk = 0; lk < Clock.LookUa.Length; lk++)
          {
              c.ClockLook = lk; c.Places.Clear(); c.Places.AddRange(new[] { new Place { Key = "clock", X = 0, Y = 0, W = 2 }, new Place { Key = "clock", X = 0, Y = K, W = 3, H = 2 }, new Place { Key = "clock", X = 5 * K, Y = 0, W = 4, H = 2 }, new Place { Key = "clock", X = 4 * K, Y = 2 * K, W = 5, H = 3 } }); app.Desk.Arrange();
              v.Dirty = true; t.Fit(1920, 1080); app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"clock-{lk}.png"), 1920, 1080);
          }
          c.ClockLook = 0;
          var (w1, w2) = Clock.Words(false, new DateTime(2026, 1, 1, 16, 44, 0)); var (w3, w4) = Clock.Words(false, new DateTime(2026, 1, 1, 9, 31, 0)); var (w5, w6) = Clock.Words(true, new DateTime(2026, 1, 1, 12, 1, 0));
          Ok2(w1 == "за чверть" && w2 == "п’ята" && w3 == "пів на" && w4 == "десяту" && w5 == "" && w6 == "twelve o’clock", "the time in words", ref bad); }
        // the PC widget: every size at every level of detail; a level that draws the same as another one is a switch that does nothing
        { const int K = Desk.K; int wasDet = c.PcDetail; var seen = new Dictionary<string, string>(); bool differ = true;
          c.PcShowCores = c.PcShowVram = c.PcShowDiskIo = c.PcShowNet = c.PcShowProcs = true;
          for (int lv = 0; lv < 3; lv++)
          {
              c.PcDetail = lv; c.Places.Clear(); c.Places.AddRange(new[] { new Place { Key = "pc", X = 0, Y = 0, W = 1, H = 1 }, new Place { Key = "pc", X = K, Y = 0, W = 2, H = 1 }, new Place { Key = "pc", X = 0, Y = K, W = 2, H = 2 }, new Place { Key = "pc", X = 3 * K, Y = 0, W = 3, H = 2 }, new Place { Key = "pc", X = 3 * K, Y = 2 * K, W = 4, H = 2 } }); app.Desk.Arrange();
              v.Dirty = true; t.Fit(1920, 1080); app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"pc-level-{lv}.png"), 1920, 1080);
              foreach (var (w, h) in Widget.Get("pc").Sizes)
              {
                  v.Canvas.Begin(app.Font, 1); var (ia, ib) = Look.Ink(0, 0xFF66CCFF, 0xFFFF99CC); Widget.Get("pc").Draw(new Draw { C = v.Canvas, Ui = new Ui(app), App = app, Data = app.Desk.Data, W = w * 190 - 18, H = h * 190 - 18, Bw = w, Bh = h, S = 1, A = ia, B = ib });
                  string sign = w + "x" + h + ":" + v.Canvas.N; if (!seen.TryAdd(sign, lv.ToString())) { differ = false; Console.WriteLine($"  pc {w}x{h}: levels {seen[sign]} and {lv} draw the same"); }
              }
          }
          c.PcDetail = wasDet; Ok2(differ, "PC widget: every level of detail looks different at every size", ref bad); }
        // Drive the actual rendered controls, including the short tbs0 id and both change actions.
        {
            c.HoverMode = 0;   // the pictures show the buttons of a widget under the mouse
            var pc = new Place { Key = "pc", X = 16, Y = 5, W = 2 };
            c.Places.Clear(); c.Places.Add(pc); app.Desk.Arrange();
            void Frame(string name = null)
            {
                app.Desk.Step(.05f); v.DrawAt = app.Now - .05; v.Dirty = true; app.Frame(v, app.Now, true, t.Fb);
                if (name == null) return;
                GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, name + ".png"), v.W, v.H);
            }
            bool Press(string id)
            {
                var z = v.Ui.Zones.Find(z => z.Id == id);
                if (z.Id == null) return false;
                float x = z.X + z.W / 2, y = z.Y + z.H / 2;
                int hit = v.Ui.At(x, y);
                if (hit < 0 || v.Ui.Zones[hit].Id != id || app.Desk.Hit(v, x, y) == 0) return false;
                app.Desk.Input(v, Ev.Move, x, y, 0);
                Frame();
                app.Desk.Input(v, Ev.Down, x, y, 0);
                app.Desk.Input(v, Ev.Up, x, y, 0);
                return true;
            }
            Frame();
            var grid = Desk.GridOf(v);
            app.Desk.Input(v, Ev.Move, grid.Px(pc.X) + 50, grid.Py(pc.Y) + 50, 0);
            Frame();
            Ok2(!v.Ui.Zones.Exists(z => z.Id.StartsWith("tbm")) && Press("tbs0") && pc.H == 2,
                "Rendered toolbar resizes without a Move button", ref bad);
            Frame("widget-changes");
            Ok2(Press("toast_undo") && c.Places[0].H == 1, "Desktop Undo reverts the resize", ref bad);
            Frame();
            app.Desk.Input(v, Ev.Move, grid.Px(pc.X) + 50, grid.Py(pc.Y) + 50, 0);
            Frame();
            Ok2(Press("edrs0") && c.Places[0].H == 2, "Rendered corner grip resizes", ref bad);
            Frame();
            Ok2(Press("toast_save") && !app.Desk.CanUndo && c.Places[0].H == 2, "Desktop Save keeps the resize", ref bad);
            app.Desk.Input(v, Ev.Leave, 0, 0, 0);
            Frame();
            Ok2(!v.Ui.Zones.Exists(z => z.Id == "toast_save"), "Saved changes leave no invisible hit targets", ref bad);
        }
        var beforePresets = new Prof();
        app.Desk.Prof.Snap(beforePresets);
        foreach (var preset in Profiles.Sets)
        {
            app.Desk.Prof.Put(preset);
            for (int f = 0; f < 3; f++) { v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); }
            GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb);
            Save(Path.Combine(dir, "layout-" + preset.Id + ".png"), v.W, v.H);
        }
        app.Desk.Prof.Restore(beforePresets);
        app.Desk.Arrange();
        c.ReducedMotion = originalMotion;
        // more cards, names under the widgets, the undo pill, empty widgets, the guides of a dragged widget
        { const int K = Desk.K; c.Titles = true;
          foreach (string pk in new[] { "wx", "bat", "cal", "act" })
          {
              c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[pk == "act" ? 2 : 0], o => o.Copy())); app.Desk.Arrange(); Place at = c.Places.Find(o => o.Key == pk);
              app.Desk.TestPose(null, null, null); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb);   // the widgets get their places first
              app.Desk.TestPose(at, pk == "wx" ? new Place { Key = "note", X = 0, Y = 0, W = 2 } : null, null); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"more-{pk}.png"), 1920, 1080);
          }
          c.Titles = false; var bats = d.Bats; var wxs = d.Wx; var tasks = new List<Todo>(c.Tasks); var rems = new List<Rem>(c.Rems); string noteSav = c.Note;
          d.Bats = new(); d.Wx = null; d.WxFail = true; c.WLat = 49.84; c.WLon = 24.02; c.Tasks.Clear(); c.Rems.Clear(); c.Note = "";
          c.Places.Clear(); c.Places.AddRange(new[] { new Place { Key = "bat", X = 0, Y = 0 }, new Place { Key = "bat", X = K, Y = 0, W = 2 }, new Place { Key = "tasks", X = 3 * K, Y = 0 }, new Place { Key = "tasks", X = 4 * K, Y = 0, W = 2 }, new Place { Key = "rem", X = 6 * K, Y = 0 }, new Place { Key = "rem", X = 7 * K, Y = 0, W = 2 }, new Place { Key = "wx", X = 0, Y = K }, new Place { Key = "wx", X = K, Y = K, W = 2 }, new Place { Key = "now", X = 3 * K, Y = K, W = 2 }, new Place { Key = "note", X = 5 * K, Y = K, W = 2 } });
          string ti = d.Title; d.Title = ""; app.Desk.Arrange(); app.Desk.TestPose(null, null, null); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "empty.png"), 1920, 1080);
          c.WLat = c.WLon = double.NaN; c.IpGeoConsent = false; d.WxFail = false; c.En = true; v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "stage4-empty-en.png"), 1920, 1080);
          c.En = false; d.Bats = bats; d.Wx = wxs; d.WxFail = false; c.Tasks.AddRange(tasks); c.Rems.AddRange(rems); c.Note = noteSav; d.Title = ti;
          c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[0], o => o.Copy())); app.Desk.Arrange(); Place dr = c.Places.Find(o => o.Key == "pc" && o.W == 1); var g = Desk.GridOf(v);
          dr.X = 4 * K; dr.Y = 3 * K + 0; Place under = c.Places.Find(o => o != dr && o.X == dr.X && o.Y == dr.Y); if (under != null) c.Places.Remove(under);
          app.Desk.TestPose(null, null, dr, g.Px(dr.X) + 20, g.Py(dr.Y) - 14); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "drag-guides.png"), 1920, 1080);
          app.Desk.TestPose(null, null, null);
          // Stage 4: Edit Mode, Edit Picker, Clean Desktop, EN layout, 150%/200% DPI
          c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[0], o => o.Copy())); app.Desk.Arrange();
          c.ReducedMotion = true; v.DrawAt = app.Now - .05;
          app.Desk.TestEdit(true, false); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "stage4-edit.png"), 1920, 1080);
          var editGrid = Desk.GridOf(v);
          var hover = c.Places.Find(p => p.Key == "bat" && p.W == 2);
          app.Desk.Input(v, Ev.Move, editGrid.Px(hover.X) + 50, editGrid.Py(hover.Y) + 50, 0);
          v.DrawAt = app.Now - .05; v.Dirty = true; app.Frame(v, app.Now, true, t.Fb);
          Ok2(v.Ui.Zones.FindAll(z => z.Id.StartsWith("tbb")).Count == 1, "Only the hovered widget shows a toolbar on a dense grid", ref bad);
          bool clearGrips = true;
          foreach (var grip in v.Ui.Zones) if (grip.Id.StartsWith("edrs"))
              foreach (var bar in v.Ui.Zones) if (bar.Id.StartsWith("tbb") && grip.X < bar.X + bar.W && bar.X < grip.X + grip.W
                  && grip.Y < bar.Y + bar.H && bar.Y < grip.Y + grip.H) clearGrips = false;
          Ok2(clearGrips && v.Ui.Zones.Exists(z => z.Id == "edrs0"), "Edit toolbars leave the resize grips clear", ref bad);
          app.Desk.TestEdit(true, true); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "stage4-edit-picker.png"), 1920, 1080);
          app.Desk.Input(v, Ev.Leave, 0, 0, 0);
          app.Desk.TestEdit(false, false); c.ReducedMotion = originalMotion;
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
              foreach (string pid in new[] { "def", "minimal", "monitor" })
              {
                  c.Places.Clear(); c.Places.AddRange(app.Desk.Lay(Profiles.SetOf(pid == "def" ? "daily" : pid).Wid));
                  app.Desk.Arrange(); hv.Dirty = true; app.Frame(hv, app.Now, true, t.Fb); System.Threading.Thread.Sleep(900);
                  for (int i = 0; i < 3; i++) { hv.Dirty = true; app.Frame(hv, app.Now, true, t.Fb); }
                  GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"horizon-{pid}-{hs.Item1}x{hs.Item2}-{hs.Item3:0.#}.png"), hs.Item1, hs.Item2);
              }
              hv.Free();
          }
          app.Views[0] = v; t.Fit(1920, 1080);
        }
        for (int st = 0; st <= Look.Code; st++)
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
          Prof g = pf.ApplySet("game"); Ok2(c.Profs.Count == 2 && c.ProfCur == g.Id && c.Style == 0 && c.Scene == "synth" && c.Places.Count == 4, "profile from a template", ref bad);
          pf.Go(c.Profs[0]); Ok2(c.Places.Count == was && c.Style == 0, "profile: back to my desktop", ref bad); pf.ApplySet("focus"); pf.Go(c.Profs[0]); g.Apps.Add(("obs64.exe", "OBS Studio")); app.Desk.ForgetUndo(); }
        bad += DeskChecks(app, v, t, dir); Mem("desktop"); bad += Shell(app, v, t, dir);
        bad += Stage5Shots(app, v, t, dir, all[0]);
        var q = new View { Id = "panel", W = 1410, H = 960, Scale = 1.5f }; app.Desk.Panel.View = q; t.Fit(q.W, q.H);
        {   // two made-up photos in the wallpapers folder: the gallery must show real previews of them, not icons
            string wd = global::Yamato.Scenes.WallpapersDir(app.P.DataDir); Directory.CreateDirectory(wd);
            foreach (var (src, nm) in new[] { ("desk0.png", "sample-photo-a.png"), ("clock-3.png", "sample-photo-b.png") }) { string sp = Path.Combine(dir, src); if (File.Exists(sp)) File.Copy(sp, Path.Combine(wd, nm), false); }
        }
        // Real hit testing + press and release, including the wizard exit after changing the draft.
        bool PressControl(string id)
        {
            q.Dirty = true; app.Frame(q, app.Now, true, t.Fb);
            var z = q.Ui.Zones.Find(z => z.Id == id);
            if (z.Id == null) return false;
            float x = z.X + z.W / 2, y = z.Y + z.H / 2;
            int index = q.Ui.At(x, y);
            if (index < 0 || q.Ui.Zones[index].Id != id) return false;
            app.Desk.Panel.Input(q.Ui, Ev.Down, x, y, 0);
            app.Desk.Panel.Input(q.Ui, Ev.Up, x, y, 0);
            return true;
        }
        c.Onboarded = true;
        string beforeSetup = c.Snapshot().ToJsonString();
        app.Desk.Panel.StartOnboarding();
        Ok2(PressControl("onbpr2") && PressControl("onbnext") && PressControl("onblite") && PressControl("onbclose")
            && c.Snapshot().ToJsonString() == beforeSetup, "Wizard cancel leaves the complete settings unchanged", ref bad);
        app.Desk.Panel.Test("home");
        Ok2(PressControl("hmMode2") && c.PowerMode == 2 && PressControl("pundo") && c.Snapshot().ToJsonString() == beforeSetup,
            "Mode selection and Undo work through the real panel input path", ref bad);
        Ok2(PressControl("psave") && !app.Desk.CanRedo && !app.Desk.CanUndo, "Done dismisses the redo action", ref bad);
        app.Desk.Panel.Test("saver");
        if (OperatingSystem.IsWindows())
        {
            Ok2(PressControl("save60") && c.Saver60Hz && app.Desk.CanUndo, "60 Hz can be selected independently", ref bad);
        }
        else Ok2(PressControl("saveLite") && app.Desk.CanUndo, "Power options offer undo", ref bad);
        q.Dirty = true; app.Frame(q, app.Now, true, t.Fb);
        GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "panel-change-bar.png"), q.W, q.H);
        Ok2(PressControl("psave") && !app.Desk.CanUndo && (OperatingSystem.IsWindows() ? c.Saver60Hz : !c.SaverLite)
            && PressControl(OperatingSystem.IsWindows() ? "save60" : "saveLite") && PressControl("psave")
            && c.Snapshot().ToJsonString() == beforeSetup, "Save keeps the selected action and dismisses the bar", ref bad);
        app.Desk.Panel.Test("home");
        Ok2(PressControl("homeSaver") && app.Saver.Active && PressControl("homeSaver") && !app.Saver.Active,
            "Overview power saver applies and restores", ref bad);
        app.Desk.Panel.Test("presets");
        Ok2(PressControl("preset_sharingan") && PressControl("presetNext") && PressControl("presetPrevious")
            && c.Snapshot().ToJsonString() == beforeSetup
            && PressControl("presetApply") && c.Scene == "eyesharingan" && c.ClockLook == 5 && c.Style == Look.Code && c.Skin == 0 && c.Places.Count == 3
            && PressControl("pundo") && c.Snapshot().ToJsonString() == beforeSetup, "Preview is inert, Apply and Undo restore exact desktop via UI", ref bad);
        app.Desk.ForgetUndo();
        app.Desk.Panel.Test("wall");
        int startDim = c.Dim, startMinutes = c.RotateMinutes;
        bool motion = c.ReducedMotion;
        c.ReducedMotion = true;
        for (int i = 0; i < 16; i++)
        {
            q.Dirty = true; app.Frame(q, app.Now, true, t.Fb);
            if (q.Ui.Zones.Exists(z => z.Id == "dim" && z.H >= 24)) break;
            app.Desk.Panel.Input(q.Ui, Ev.Key, 0, 0, 10);
        }
        for (int i = 0; i < 6 && !q.Ui.Zones.Exists(z => z.Id == "dim#" && z.Y + z.H < q.LH - 110); i++) { app.Desk.Panel.Input(q.Ui, Ev.Wheel, 0, 0, -1); q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); }   // the bar with Undo comes over the lower edge: the slider stands above it
        Ok2(PressControl("rotate1") && c.RotateMinutes == 15, "Page Down and press/release change rotation below the first screen", ref bad);
        for (int i = 0; i < q.Ui.Zones.Count && c.Dim == startDim; i++)
        {
            app.Desk.Panel.Input(q.Ui, Ev.Key, 0, 0, 11);
            app.Desk.Panel.Input(q.Ui, Ev.Key, 0, 0, startDim == 0 ? 4 : 3);
        }
        Ok2(c.Dim == (startDim == 0 ? 80 : 0), "Tab and Home/End adjust a visible slider", ref bad);
        Ok2(PressControl("pundo") && c.Dim == startDim && c.RotateMinutes == 15, "Undo a keyboard adjustment without losing the earlier selection", ref bad);
        void Type(string s) { foreach (char ch in s) app.Desk.Panel.Input(q.Ui, Ev.Char, 0, 0, ch); }
        bool opened = PressControl("dim#"); Type("4x2\r"); Ok2(opened && c.Dim == 42, "A click on the percent lets the user type his own number", ref bad);
        opened = PressControl("dim#"); Type("999\r"); Ok2(opened && c.Dim == 80, "A typed number stays inside its limits", ref bad);
        opened = PressControl("dim#"); Type("7"); app.Desk.Panel.Input(q.Ui, Ev.Key, 0, 0, 6); Ok2(opened && c.Dim == 80, "Esc leaves the old number", ref bad);
        app.Desk.ForgetUndo();
        c.Dim = startDim; c.RotateMinutes = startMinutes; c.ReducedMotion = motion;
        {   // the eyes have their own part of the gallery; its button still leaves room for the one beside it, in both languages and styles
            bool en0 = c.En, room = true; int style0 = c.Style; void Frames(int n) { for (int i = 0; i < n; i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); } } bool Drawn() { Frames(4); return true; }
            app.Desk.Panel.Test("wall"); Frames(2); bool picked = PressControl("wtab1"); Frames(30);
            Ok2(picked && q.Ui.Zones.Exists(z => z.Id == "scene_eyesharingan") && !q.Ui.Zones.Exists(z => z.Id.StartsWith("scene_") && !z.Id.StartsWith("scene_eye")) && PressControl("eyef2") && Drawn() && q.Ui.Zones.Exists(z => z.Id == "scene_eyesharingan") && !q.Ui.Zones.Exists(z => z.Id == "scene_eye") && PressControl("eyef0"), "Gallery: the part Eyes shows the eyes and nothing else, its filters work", ref bad); Frames(4);
            int tap0 = c.EyeTap; c.EyeTap = 20; bool weak = PressControl("eyetap") && c.EyeTap == 100; c.EyeTap = tap0; Ok2(weak, "Gallery: how strong the pupil answers a click is set beside the eyes", ref bad);
            GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "panel-wall-eyes.png"), q.W, q.H);
            for (int k = 1; k < 6; k++) { app.Desk.Panel.Input(q.Ui, Ev.Wheel, 0, 0, -6); Frames(14); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"panel-wall-eyes-{k}.png"), q.W, q.H); }
            app.Desk.Panel.Test("wall");
            foreach (int st in new[] { 0, Look.Code, Look.Glass }) foreach (bool en in new[] { false, true })
            {
                c.Style = c.Skin = st; c.En = en; foreach (string part in new[] { "wtab1", "wtab0" }) { PressControl(part); Frames(2); var f9 = q.Ui.Zones.FindLast(z => z.Id.StartsWith(part == "wtab1" ? "eyef" : "filter")); var adj = q.Ui.Zones.Find(z => z.Id == "adjustScene"); room &= f9.W > 0 && (f9.X + f9.W + 4 <= adj.X || f9.Y >= adj.Y + adj.H || f9.Y + f9.H <= adj.Y); }
            }
            Ok2(room, "Gallery: the buttons of the parts do not run into the button Adjust", ref bad);
            c.Style = style0; c.Skin = 0; c.En = en0; PressControl("wtab0"); PressControl("filter0"); app.Desk.ForgetUndo();
        }
        bad += Lists(app, v, t, dir); app.Desk.Panel.View = q; t.Fit(q.W, q.H);
        Theme.Track = true; Theme.Overflow.Clear();   // the words of the settings pages must fit their buttons, switches and picks
        c.Ais.Clear(); c.Ais.AddRange(new[] { new Ai { Id = "claude", Used = 72, Reset = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 7900 }, new Ai { Id = "claude", Used = 91, Hours = 168, Reset = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 190000 }, new Ai { Id = "gpt", Used = 35, Hours = 168, Reset = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 300000 }, new Ai { Id = "gemini", Used = 0, Hours = 24 } });
        foreach (string s in new[] { "presets", "wall", "wid", "wid:wx", "wid:now", "wid:pc", "wid:ai", "widlook", "clock", "look", "prof", "ctrl", "sys", "tasks", "rem", "note" })
        {
            app.Desk.Panel.Test(s); for (int i = 0; i < (s is "wall" or "prof" or "presets" or "clock" ? 18 : 1); i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); }
            if (s == "wall") { System.Threading.Thread.Sleep(1500); for (int i = 0; i < 4; i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); } }
            GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "panel-" + s.Replace(':', '-') + ".png"), q.W, q.H);
        }
        app.Desk.Panel.Test("prof", c.Profs[1].Id); for (int i = 0; i < 3; i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); } GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "panel-prof-edit.png"), q.W, q.H);
        bad += Stage6Shots(app, q, t, dir);
        {   // the code style: every page in both languages. The mono letters are wider, the words must still fit; a light page keeps its letters readable
            string scene0 = c.Scene; bool en0 = c.En; c.Style = c.Skin = Look.Code; c.Scene = "eye";
            foreach (bool en in new[] { false, true }) foreach (string s in new[] { "home", "presets", "wall", "wid", "wid:wx", "wid:pc", "wid:ai", "widlook", "clock", "look", "viz", "prof", "power", "saver", "rules", "ctrl", "sys", "tasks", "rem", "note", "onboard" })
            {
                c.En = en; app.Desk.Panel.Test(s); for (int i = 0; i < (s is "wall" or "prof" or "presets" or "clock" ? 6 : 2); i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); }
                GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "code-panel-" + s.Replace(':', '-') + (en ? "-en" : "") + ".png"), q.W, q.H);
            }
            c.En = false; app.Desk.Panel.Test("presets", "code"); for (int i = 0; i < 4; i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); } GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "code-preset.png"), q.W, q.H);
            c.LightPanel = true; foreach (string s in new[] { "wid", "widlook", "look" }) { app.Desk.Panel.Test(s); for (int i = 0; i < 2; i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); } GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "code-light-" + s + ".png"), q.W, q.H); }
            c.LightPanel = false; c.Style = c.Skin = 0; c.Scene = scene0; c.En = en0;
            app.Desk.Panel.Test("wid"); q.Dirty = true; app.Frame(q, app.Now, true, t.Fb);
            Ok2(PressControl("widtab1") && PressControl("style4") && c.Style == Look.Code && PressControl("pundo") && c.Style == 0 && PressControl("style5") && c.Style == Look.Glass && PressControl("style0") && c.Style == 0, "The style is chosen on its page, Undo brings the old one back", ref bad); app.Desk.ForgetUndo();
            uint ink = Theme.Desktop(c, 0xFF66AAFF).BgBase; bool apart = PressControl("style4") && c.Skin == 0 && Theme.Desktop(c, 0xFF66AAFF).BgBase == ink; app.Desk.Panel.Test("look"); q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); apart &= !q.Canvas.Code && PressControl("style0") == false;
            c.Style = 0; foreach (var (id, skin) in new[] { ("uiskin2", Look.Code), ("uiskin1", Look.Glass), ("uiskin0", 0) }) apart &= PressControl(id) && c.Skin == skin && c.Style == 0;
            Ok2(apart, "The style of the widgets leaves the windows and menus alone, and the other way round", ref bad); app.Desk.ForgetUndo();
            // the look at the desktop: the button in the head asks for the small bar, its words fit in every style
            bool peek = PressControl("peek") && app.Desk.Panel.SmallNext == 1; app.Desk.Panel.Test("home"); var bar = new View { Id = "panel", W = 606, H = 87, Scale = 1.5f }; app.Desk.Panel.View = bar; app.Desk.Panel.Small = true; t.Fit(bar.W, bar.H);
            foreach (int skin in Look.Pick) foreach (bool en in new[] { false, true }) { c.Skin = skin; c.En = en; bar.Dirty = true; app.Frame(bar, app.Now, true, t.Fb); peek &= bar.Ui.Zones.Exists(z => z.Id == "miniback") && bar.Ui.Zones.Exists(z => z.Id == "minidone") && !bar.Ui.Zones.Exists(z => z.Id == "phome"); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"panel-small-{skin}{(en ? "-en" : "")}.png"), bar.W, bar.H); }
            app.Desk.Panel.Small = false; app.Desk.Panel.View = q; t.Fit(q.W, q.H); c.Skin = 0; c.En = en0; Ok2(peek, "The desktop can be looked at from the settings: a small bar with the way back", ref bad);
        }
        // two screens: the menu and the bar of a widget, both desktops, the settings, every new button pressed like with the mouse
        {
            var side = new View { Id = "t2", X = 1920, W = 1920, H = 1080, WX = 1920, WW = 1920, WH = 1020, Scale = 1.25f, Wnd = 1 }; var kept = c.Places.ConvertAll(o => o.Copy()); bool still = c.ReducedMotion; c.ReducedMotion = true; int wasZoom = c.Zoom; c.Zoom = 100;
            app.Desk.Panel.View = null; app.Views.Add(side); app.Desk.ForgetUndo();
            c.Places.Clear(); c.Places.AddRange(new[] { new Place { Key = "clock", X = 12, Y = 4, W = 4, H = 2 }, new Place { Key = "now", X = 4, Y = 17, W = 2 }, new Place { Key = "cal", X = 12, Y = 17, W = 2 }, new Place { Key = "wx", X = 20, Y = 17, W = 2 }, new Place { Key = "pc", X = 28, Y = 17, W = 2 } }); app.Desk.Arrange();
            void Paint(View w, string name) { t.Fit(w.W, w.H); for (int i = 0; i < 3; i++) { w.Dirty = true; w.DrawAt = app.Now - .05; app.Frame(w, app.Now, true, t.Fb); } if (name != "") { GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, name + ".png"), w.W, w.H); } }
            bool Tap(View w, string id) { Paint(w, ""); var z = w.Ui.Zones.Find(z => z.Id == id); if (z.Id == null) return false; float x = z.X + z.W / 2, y = z.Y + z.H / 2; app.Desk.Input(w, Ev.Move, x, y, 0); app.Desk.Input(w, Ev.Down, x, y, 0); app.Desk.Input(w, Ev.Up, x, y, 0); return true; }
            void Over(View w, Place p, Ev e) { var g = Desk.GridOf(w); app.Desk.Input(w, e, g.Px(p.X) + 60, g.Py(p.Y) + 50, 0); }
            c.HoverMode = 1; Paint(v, ""); Paint(side, ""); Place sun = c.Places[3]; Over(v, sun, Ev.Move); Paint(v, "hover-off"); Ok2(!v.Ui.Zones.Exists(z => z.Id.StartsWith("tb") || z.Id.StartsWith("edrs")), "hover: no buttons over a widget while the settings are closed", ref bad); c.HoverMode = 0; Over(v, sun, Ev.Move); Paint(v, "screens-bar");
            Ok2(Tap(v, "tbm3") && sun.Mon == "t2" && app.Desk.CanUndo, "screens: the button of the hover bar moves the widget", ref bad); app.Desk.ForgetUndo();
            Paint(side, ""); Over(side, sun, Ev.Right); Paint(side, "screens-menu");
            Ok2(Tap(side, "mgo") && sun.Mon == "" && sun.X == 20 && sun.Y == 17, "screens: the menu moves it back", ref bad); Over(v, sun, Ev.Right);
            Ok2(Tap(v, "mall") && app.Desk.OnAll(sun) && c.Places.Count == 6, "screens: the menu puts it on both", ref bad); Over(v, sun, Ev.Right);
            Ok2(Tap(v, "mall") && !app.Desk.OnAll(sun) && c.Places.Count == 5 && c.Places.Contains(sun), "screens: and off again, here it stays", ref bad);
            app.Desk.ShowOn(c.Places, null); app.Desk.ForgetUndo(); app.Desk.Input(v, Ev.Leave, 0, 0, 1); app.Desk.Input(side, Ev.Leave, 0, 0, 1); d.Wx = wx; c.WLat = 49.84; c.WLon = 24.02; app.Desk.ShowTip("", 0); c.En = true; Paint(v, ""); Paint(side, ""); System.Threading.Thread.Sleep(700); Paint(v, "screens-main"); Paint(side, "screens-second"); c.WLat = c.WLon = double.NaN;
            app.Desk.Panel.View = q; t.Fit(q.W, q.H); c.En = false;
            foreach (string s in new[] { "wid", "wid:wx", "clock" }) foreach (bool en in new[] { false, true }) { c.En = en; app.Desk.Panel.Test(s); q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"screens-panel-{s.Replace(':', '-')}{(en ? "-en" : "")}.png"), q.W, q.H); }
            c.En = false; bad += ButtonAudit(app, q, t, "wid", "wid:wx", "clock");
            app.Views.Remove(side); side.Free(); c.Places.Clear(); c.Places.AddRange(kept); c.ReducedMotion = still; c.Zoom = wasZoom; app.Desk.ForgetUndo(); app.Desk.Arrange();
        }
        {   // the sizes: every widget bigger, one widget bigger still, bigger windows and menus; the AI widget in its sizes
            var kept = c.Places.ConvertAll(o => o.Copy()); bool still = c.ReducedMotion; c.ReducedMotion = true; int z0 = c.Zoom, u0 = c.UiZoom, m0 = c.HoverMode; c.HoverMode = 0; app.Desk.Panel.View = null;
            void Shot(string name) { t.Fit(v.W, v.H); for (int i = 0; i < 3; i++) { v.Dirty = true; v.DrawAt = app.Now - .05; app.Frame(v, app.Now, true, t.Fb); } GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, name + ".png"), v.W, v.H); }
            c.Places.Clear(); c.Places.AddRange(new[] { new Place { Key = "ai", X = 0, Y = 0 }, new Place { Key = "ai", X = 4, Y = 0, W = 2 }, new Place { Key = "ai", X = 12, Y = 0, W = 2, H = 2 }, new Place { Key = "wx", X = 20, Y = 0, W = 2, Zoom = 150 }, new Place { Key = "pc", X = 0, Y = 8, W = 2 } }); app.Desk.Arrange(); Shot("ai-widget");
            Ok2(c.Places.TrueForAll(a => c.Places.TrueForAll(b => a == b || a.X + a.Sw <= b.X || b.X + b.Sw <= a.X || a.Y + a.Sh <= b.Y || b.Y + b.Sh <= a.Y)), "sizes: a widget at 150% stands apart from its neighbours", ref bad);
            var none = c.Ais.ToArray(); c.Ais.Clear(); Shot("ai-empty"); c.Ais.AddRange(none);
            foreach (int zoom in new[] { 80, 150 }) { c.Zoom = c.UiZoom = zoom; app.Desk.Arrange(); Shot("zoom-" + zoom); var g = Desk.GridOf(v); app.Desk.Input(v, Ev.Move, g.Px(c.Places[3].X) + 60, g.Py(c.Places[3].Y) + 50, 0); app.Desk.Input(v, Ev.Right, g.Px(c.Places[3].X) + 60, g.Py(c.Places[3].Y) + 50, 0); Shot("zoom-" + zoom); app.Desk.Input(v, Ev.Leave, 0, 0, 1); }
            c.Zoom = z0; c.UiZoom = u0; c.HoverMode = m0; c.Places.Clear(); c.Places.AddRange(kept); c.ReducedMotion = still; app.Desk.ForgetUndo(); app.Desk.Arrange(); app.Desk.Panel.View = q; t.Fit(q.W, q.H);
        }
        Theme.Track = false; foreach (string o in Theme.Overflow) Console.WriteLine("text does not fit: " + o); bad += Theme.Overflow.Count;
        bad += ButtonAudit(app, q, t);
        uint e = GL.GetError(); Console.WriteLine("gl error " + e + ", layout problems " + bad); Mem("panel"); return (int)e + bad;
    }

    /// <summary>"every button does something" (L1/L2, real GL): every clickable zone of every settings page is clicked and the state
    /// (Config, Panel, Desk, sets, Shell, platform switches) is compared before and after. A button that changes nothing is clicked again after
    /// each other button of its page (an option already chosen, the page already open); only one that never changes anything is reported.
    /// Skipped: buttons that touch the real system (autostart, global hotkeys, network, file dialogs, Explorer) or close the test window.</summary>
    static int ButtonAudit(App app, View q, Target t, params string[] pages)
    {
        string[] skip = { "homeSaver", "saverAction", "saverCheck", "saverSettings", "saverGraphics", "pundo", "psave", "hmbn", "privacyclear", "close", "quit", "hmedit", "auto", "palhk", "qphk", "altsp", "wink", "sysupd", "sysnews", "sysdiag", "wdir_pick", "wdir_open", "wxgo", "wxip", "s0", "aicgpt", "aicclaude", "aicgemini", "tubewv" };
        bool Skip(string id) { string bare = id.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').TrimEnd('_'); return Array.IndexOf(skip, id) >= 0 || Array.IndexOf(skip, bare) >= 0; }
        var fl = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        string Fp()
        {
            var sb = new System.Text.StringBuilder();
            void Dump(object o, [System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicFields | System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.NonPublicFields)] Type ty)
            {
                if (o == null) return;
                foreach (var f in ty.GetFields(fl))
                {
                    // Input restarts the caret timer even when a control does nothing.
                    if (f.Name is "blink" or "previewAt" or "nextSample" or "lastSample" or "cpuMilliseconds" or "focusId" or "downX") continue;
                    object v = f.GetValue(o);
                    if (f.FieldType.IsPrimitive || f.FieldType == typeof(string) || f.FieldType.IsEnum) sb.Append(f.Name).Append('=').Append(v).Append(';');
                    else if (v is System.Collections.IEnumerable en) { int n = 0; sb.Append(f.Name).Append('#'); foreach (object x in en) { n++; if (x is string || x != null && x.GetType().IsPrimitive) sb.Append(x).Append(','); } sb.Append(n).Append(';'); }
                }
            }
            sb.Append(app.C.Snapshot().ToJsonString());
            Dump(app.C, typeof(Config)); Dump(app.Desk.Panel, typeof(Panel)); Dump(app.Desk, typeof(Desk)); Dump(app.Desk.Prof, typeof(Profiles)); Dump(app.Desk.Shell, typeof(Shell));
            foreach (Place p in app.C.Places) sb.Append(p.Key).Append(p.X).Append(',').Append(p.Y).Append(',').Append(p.W).Append(p.H).Append(p.Stk?.Count).Append(';');
            foreach (var kv in app.C.Tunes) sb.Append(kv.Key).Append(kv.Value.Speed).Append(kv.Value.Bright).Append(kv.Value.Sat).Append(';');
            foreach (Prof p in app.C.Profs) sb.Append(p.Id).Append(p.Name).Append(p.Game).Append(p.Lock).Append(p.Apps.Count).Append(p.Places.Count).Append(';');
            foreach (Rem r in app.C.Rems) sb.Append(r.T).Append(r.D).Append(r.Done).Append(';');
            sb.Append(app.BgPaused).Append(app.Desk.EditMode);
            return sb.ToString();
        }
        string baseline = app.C.Snapshot(true).ToJsonString();
        List<Ui.Zone> Draw(string page) { app.C.RestoreSettings(baseline); app.Desk.Prof.ResetSwitch(); app.Desk.ForgetUndo(); app.Desk.Panel.Test(page); q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); return Live(); }
        List<Ui.Zone> Live() { var z = new List<Ui.Zone>(); foreach (Ui.Zone x in q.Ui.Zones) if (x.Click != null && x.Id != null && !Skip(x.Id)) z.Add(x); return z; }
        List<Ui.Zone> Again() { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); return Live(); }
        bool Changes(Ui.Zone z)
        {
            float x = z.X + z.W / 2, y = z.Y + z.H / 2;
            int index = q.Ui.At(x, y);
            if (index < 0 || q.Ui.Zones[index].Id != z.Id) return false;
            string before = Fp();
            app.Desk.Panel.Input(q.Ui, Ev.Down, x, y, 0);
            app.Desk.Panel.Input(q.Ui, Ev.Up, x, y, 0);
            return Fp() != before;
        }
        int dead = 0, clicked = 0;
        foreach (string page in pages.Length > 0 ? pages : new[] { "home", "presets", "wall", "wid", "wid:wx", "wid:now", "wid:pc", "widlook", "clock", "look", "viz", "prof", "power", "rules", "saver", "ctrl", "sys", "tasks", "rem", "note", "wid:ai" })
        {
            app.Desk.ForgetUndo();
            var ids = Draw(page).ConvertAll(z => z.Id); var still = new List<string>();
            foreach (string id in ids) { var z = Draw(page).Find(x => x.Id == id); if (z.Id == null) continue; clicked++; if (!Changes(z)) still.Add(id); }
            foreach (string id in still)
            {
                bool ok = false; string bare = id.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
                var order = new List<string>(ids); order.Remove(id); order.Sort((a, b) => (a.StartsWith(bare) ? 0 : 1) - (b.StartsWith(bare) ? 0 : 1));
                foreach (string other in order)
                {
                    var o = Draw(page).Find(x => x.Id == other); if (o.Id == null) continue; Changes(o);
                    var z = Again().Find(x => x.Id == id); if (z.Id == null) continue;
                    if (Changes(z)) { ok = true; break; }
                }
                if (!ok) { Console.WriteLine("dead button: " + page + " / " + id); dead++; }
            }
        }
        Console.WriteLine($"button audit: {clicked} clicked, {dead} dead (skipped: system / network / dialogs)");
        return dead;
    }

    static int Shell(App app, View v, Target t, string dir)
    {
        Config c = app.C;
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
            Check(c1.Fresh && c1.En && c1.Scene == "aurora" && c1.Style == 0 && !c1.Onboarded && !c1.IpGeoConsent && !c1.WinKeyOptIn && !c1.AltSpaceOptIn && !c1.CornerTrigger && c1.PaletteHotkey == "Ctrl+Alt+Y" && c1.Tasks.Count == 1 && c1.Tasks[0].Done && c1.Places.Exists(p => p.Key == "clock") && c1.Places.Exists(p => p.Key == "wx"), "state.json -> v5 safe defaults & import");
            c1.Save();
            var c1r = new Config(); c1r.Load(d1);
            Check(!c1r.Fresh && c1r.Scene == "aurora" && c1r.PaletteHotkey == "Ctrl+Alt+Y" && !c1r.Onboarded, "v5 roundtrip after state.json import");

            // 2. v2 -> v5 migration + pre-migration backup
            string d2 = Path.Combine(root, "v2"); Directory.CreateDirectory(d2);
            File.WriteAllText(Path.Combine(d2, "core.json"), "{\"v\":2,\"lang\":\"uk\",\"scene\":\"silk\",\"w\":[{\"k\":\"clock\",\"m\":\"\",\"x\":2,\"y\":1,\"w\":4,\"h\":1}],\"tasks\":[\"+Buy milk\"],\"prof\":[{\"id\":\"p1\",\"n\":\"Work\",\"w\":[{\"k\":\"pc\",\"m\":\"\",\"x\":1,\"y\":2,\"w\":1,\"h\":1}]}]}");
            var c2 = new Config(); c2.Load(d2);
            Check(c2.Scene == "silk" && c2.Places.Count == 1 && c2.Places[0].X == 2 * Desk.K && c2.Places[0].Y == 1 * Desk.K && c2.Profs.Count == 1 && c2.Profs[0].Places[0].X == 1 * (Desk.K / 2) && c2.Tasks.Count == 1 && c2.Tasks[0].Done && c2.Tasks[0].T == "Buy milk" && c2.Onboarded && !c2.IpGeoConsent, "v2 -> v5 migration");
            c2.Save();
            Check(File.Exists(Path.Combine(d2, "core.backup-v2.json")), "v2 pre-migration backup created");
            Check(c2.HoverMode == 1 && c2.UiZoom == 100 && c2.Places[0].Zoom == 100 && c2.TubeVol == 0 && !c2.TubeCc && c2.EditHotkey == "Ctrl+Alt+E", "old settings get the defaults of the new ones");

            // the sizes, the buttons on hover, the sound of the video, the AI limits: written and read back; nonsense is cut to the limits
            string dn = Path.Combine(root, "new"); Directory.CreateDirectory(dn); var cn = new Config(); cn.Load(dn); cn.UiZoom = 135; cn.HoverMode = 3; cn.TubeVol = 45; cn.TubeCc = true; cn.EditHotkey = ""; cn.Places.Clear(); cn.Places.Add(new Place { Key = "pc", W = 2, H = 1, Zoom = 175 }); cn.Ais.Add(new Ai { Id = "claude", Used = 61, Hours = 168, Reset = 1900000000 }); cn.Ais.Add(new Ai { Id = "claude", Used = 5, Hours = 5 }); cn.Save();
            var cr = new Config(); cr.Load(dn);
            Check(cr.UiZoom == 135 && cr.HoverMode == 3 && cr.TubeVol == 45 && cr.TubeCc && cr.EditHotkey == "" && cr.Places[0].Zoom == 175 && cr.Ais.Count == 2 && cr.Ais[1].Hours == 5 && cr.Ais[0].Id == "claude" && cr.Ais[0].Used == 61 && cr.Ais[0].Hours == 168 && cr.Ais[0].Reset == 1900000000, "sizes, hover mode, video sound and AI limits roundtrip");
            string raw = File.ReadAllText(Path.Combine(dn, "core.json")).Replace("\"uizoom\":135", "\"uizoom\":9000").Replace("\"uizoom\": 135", "\"uizoom\": 9000").Replace("\"claude\"", "\"nobody\""); File.WriteAllText(Path.Combine(dn, "core.json"), raw); cr = new Config(); cr.Load(dn);
            Check(cr.UiZoom == Config.UiMax && cr.Ais.Count == 0, "a size out of range is cut, an unknown AI is left out");
            string dt = Directory.CreateDirectory(Path.Combine(root, "tasks")).FullName; var ct = new Config(); ct.Load(dt); ct.TaskLast = true; ct.TaskDone = 2; ct.UpdateCheck = false; ct.UpdateSeen = "v3.0.0"; ct.UpdateTold = "v3.1.0"; ct.Tasks.AddRange(new Todo[] { new() { T = "+a" }, new() { T = "b", Done = true }, new() { T = "*c", Star = true }, new() { T = "d", Star = true, Done = true } }); ct.Save(); var cu = new Config(); cu.Load(dt);
            Check(new Config().UpdateCheck && !new Config().TaskLast && cu.TaskLast && cu.TaskDone == 2 && !cu.UpdateCheck && cu.UpdateSeen == "v3.0.0" && cu.UpdateTold == "v3.1.0" && string.Join("|", cu.Tasks.ConvertAll(x => x.T + x.Done + x.Star)) == "+aFalseFalse|bTrueFalse|*cFalseTrue|dTrueTrue" && !ct.Snapshot(true).ToJsonString().Contains("v3."), "tasks with a star, where they go, the notice of a new version roundtrip");
            string da = Directory.CreateDirectory(Path.Combine(root, "anchors")).FullName; var ca = new Config(); ca.Load(da); ca.EyeTap = 145; ca.Style = Look.Glass; ca.Skin = Look.Code; ca.Places.Clear(); ca.Places.Add(new Place { Key = "wx", X = 3, Y = 2, W = 2, Ax = 1, Ay = 3, Style = Look.Code }); ca.Places.Add(new Place { Key = "pc", X = 16, Y = 8, W = 2, Ax = 2, Ay = 2 }); ca.Save(); var cb = new Config(); cb.Load(da);
            Check(cb.EyeTap == 145 && cb.Style == Look.Glass && cb.Skin == Look.Code && new Config().Skin == 0 && cb.Places.Count == 2 && cb.Places[0].Ax == 1 && cb.Places[0].Ay == 3 && cb.Places[0].Style == Look.Code && cb.Places[1].Ax == 2 && cb.Places[1].Ay == 2 && cb.Places[1].Style == -1, "the edge or the middle a widget stands on, its own style, the glass style, the style of the windows and the click on the eye roundtrip");

            // the style of the program: the code style is kept for the desktop and for a profile, a number nobody knows is cut, a style from before 2.1 is not taken over
            string ds = Directory.CreateDirectory(Path.Combine(root, "style")).FullName; var cs = new Config(); cs.Load(ds); cs.Style = Look.Code; cs.ClockLook = 19; cs.Scene = "eyesharingan"; cs.Profs.Add(new Prof { Id = "c", Name = "C", Style = Look.Code }); cs.Save();
            var csr = new Config(); csr.Load(ds); bool kept = csr.Style == Look.Code && csr.ClockLook == 19 && csr.Scene == "eyesharingan" && csr.Profs[0].Style == Look.Code;
            File.WriteAllText(Path.Combine(ds, "core.json"), "{\"v\":8,\"scene\":\"glass\",\"style\":99,\"w\":[]}"); csr = new Config(); csr.Load(ds); bool cut = csr.Style == Look.Glass;
            File.WriteAllText(Path.Combine(ds, "core.json"), "{\"v\":5,\"scene\":\"glass\",\"style\":3,\"w\":[]}"); csr = new Config(); csr.Load(ds);
            Check(kept && cut && csr.Style == 0, "The code style survives reload, alone and in a profile; an unknown number is cut");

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

            // 4b. v6 -> v7: the retired dock / top bar and the settings no screen used are dropped, a backup of v6 is kept, the rest stays
            string d7 = Path.Combine(root, "v6"); Directory.CreateDirectory(d7);
            File.WriteAllText(Path.Combine(d7, "core.json"), "{\"v\":6,\"scene\":\"ocean\",\"clk\":3,\"zoom\":110,\"music\":false,\"clks\":140,\"vizs\":80,\"dock\":{\"on\":true,\"pins\":[[\"a\",\"App\",\"C:\\\\a.exe\"]]},\"prof\":[{\"id\":\"p\",\"n\":\"P\",\"ck\":2,\"cs\":120,\"zm\":90,\"rich\":true,\"w\":[]}]}");
            var c7 = new Config(); c7.Load(d7); c7.Save();
            string j7 = File.ReadAllText(Path.Combine(d7, "core.json"));
            Check(c7.Scene == "ocean" && c7.ClockLook == 3 && c7.Zoom == 110 && c7.Profs.Count == 1 && c7.Profs[0].ClockLook == 2 && c7.Profs[0].Zoom == 90 && c7.Profs[0].Rich
                && File.Exists(Path.Combine(d7, "core.backup-v6.json")) && j7.Contains("\"v\":" + Config.Ver) && !j7.Contains("\"dock\"") && !j7.Contains("\"music\"") && !j7.Contains("\"clks\"") && !j7.Contains("\"vizs\"") && !j7.Contains("\"cs\""),
                "v6 -> v7: dead keys dropped, backup kept, clock / zoom / rich profile kept");

            string[] links = { "https://www.youtube.com/watch?v=aqz-KE-bpKQ", "https://www.youtube.com/watch?list=PL1&v=aqz-KE-bpKQ&t=5s", "youtu.be/aqz-KE-bpKQ?si=x", " https://m.youtube.com/shorts/aqz-KE-bpKQ ", "https://www.youtube.com/live/aqz-KE-bpKQ?feature=share", "https://www.youtube-nocookie.com/embed/aqz-KE-bpKQ", "https://music.youtube.com/watch?v=aqz-KE-bpKQ" };
            string[] others = { "", "https://www.youtube.com/", "https://www.youtube.com/watch?v=short", "https://evilyoutube.com/watch?v=aqz-KE-bpKQ", "https://youtube.com.evil.net/watch?v=aqz-KE-bpKQ", "https://example.com/?u=https://youtu.be/aqz-KE-bpKQ", "aqz-KE-bpKQ", @"C:\video.mp4", "https://youtu.be/aqz-KE-bpKQxx", "https://youtu.be/відеовідеов" };
            Check(Array.TrueForAll(links, l => Tube.IdOf(l) == "aqz-KE-bpKQ") && Array.TrueForAll(others, l => Tube.IdOf(l) == "") && Tube.IdOf(Tube.Url("aqz-KE-bpKQ")) == "aqz-KE-bpKQ", "YouTube: every kind of link is understood, anything else is not");
            Check(Tube.Allowed("https://www.youtube.com/results?search_query=x") && Tube.Allowed("https://consent.google.com/x") && Tube.Allowed("https://accounts.google.com.ua/x") && !Tube.Allowed("http://www.youtube.com/") && !Tube.Allowed("https://youtube.com.evil.net/") && !Tube.Allowed("https://google.com@evil.net/") && !Tube.Allowed("javascript:alert(1)"), "YouTube: the window for choosing stays on YouTube");
            Check(Tube.Clean("(3) Rain - YouTube") == "Rain" && Tube.Clean("YouTube") == "" && Tube.FromPlayer("150") == "blocked" && Tube.FromPlayer("100") == "gone", "YouTube: the name of the video and the errors of the player");

            string roundDir = Directory.CreateDirectory(Path.Combine(root, "workspace")).FullName;
            var settings = new Config(); settings.Load(roundDir);
            settings.Scene = "own"; settings.Own = "missing.mp4"; settings.LightPanel = true;
            settings.Favorites.Add("aurora"); settings.RotateMinutes = 15; settings.SetPower(2); settings.Tubes.Add(("aqz-KE-bpKQ", "Кролик \"60\"")); settings.Tubes.Add(("not a video", "bad"));
            settings.Profs.Add(new Prof { Id = "night", Trigger = 1, StartHour = 22, EndHour = 7, Days = 1, Priority = 2, FrameLimit = 30, Lite = true });
            settings.Places.Add(new Place { Key = "now", Pinned = true, Opacity = 60 });
            settings.Places.Add(new Place { Key = "cal", X = 9, Y = 8, HomeX = 9, HomeY = 0 }); settings.Places.Add(new Place { Key = "wx", X = 3, OnIcons = true });
            settings.SaverFps = 45; settings.GameLimit = 60; settings.Saver60Hz = true; settings.SaverSilent = settings.SaverWindows = true;
            settings.Save();
            var readBack = new Config(); readBack.Load(roundDir);
            Check(readBack.Scene == "own" && readBack.Own == "missing.mp4" && readBack.PowerMode == 2 && readBack.LightPanel
                && readBack.Favorites.Contains("aurora") && readBack.RotateMinutes == 15 && readBack.Tubes.Count == 1 && readBack.Tubes[0] == ("aqz-KE-bpKQ", "Кролик \"60\"")
                && readBack.Profs.Exists(p => p.Trigger == 1 && p.StartHour == 22 && p.EndHour == 7 && p.Days == 1 && p.Priority == 2)
                && readBack.Places.Exists(p => p.Pinned && p.Opacity == 60), "Workspace, media, preferences, playlist and automation survive reload");
            Check(readBack.Places.Exists(p => p.Key == "cal" && p.Y == 8 && p.WantX == 9 && p.WantY == 0 && !p.OnIcons) && readBack.Places.Exists(p => p.Key == "wx" && p.OnIcons && p.HomeX < 0)
                && readBack.Places.Exists(p => p.Key == "now" && p.HomeX < 0 && !p.OnIcons), "The home of a widget that stepped aside survives reload");
            Check(readBack.SaverFps == 45 && readBack.Saver60Hz && readBack.GameLimit == 60 && readBack.SaverWindows && readBack.SaverSilent && !readBack.SaverGpu,
                "The one-click plan survives reload without enabling GPU changes");
            SaverTests(root, Check);
            string saveDir = Directory.CreateDirectory(Path.Combine(root, "save-now")).FullName;
            var local = new App(new NullPlatform());
            local.C.Load(saveDir); local.Desk = new Desk(local);
            local.Desk.Remember("Вигляд", "Appearance"); local.C.Dim = 31; local.Save();
            local.Desk.SaveChanges();
            var committed = new Config(); committed.Load(saveDir);
            Check(committed.Dim == 31 && !local.Desk.CanUndo, "Save writes pending changes to disk immediately and dismisses Undo");
            string name = Path.Combine(roundDir, "core.json");
            string next = "{\"v\":" + (Config.Ver + 1) + ",\"unknown\":true}";
            File.WriteAllText(name, next);
            var future = new Config(); future.Load(roundDir); future.ResetDefaults(); future.Save(); future.Save();
            Check(future.NewerFormat && File.ReadAllText(name) == next, "Unknown newer version is read-only even on reset");
            string denied = Directory.CreateDirectory(Path.Combine(root, "denied")).FullName;
            string main = Path.Combine(denied, "core.json");
            string old = "{\"v\":5,\"note\":\"safe\"}";
            File.WriteAllText(main, old);
            string obstacle = Path.Combine(denied, "core.backup-v5.json");
            Directory.CreateDirectory(obstacle);
            var retry = new Config(); retry.Load(denied); retry.Save();
            Check(retry.WriteFailed && File.ReadAllText(main) == old, "Failed migration backup leaves the original intact");
            Directory.Delete(obstacle);
            retry.Save();
            Check(!retry.WriteFailed && File.ReadAllText(obstacle).Contains("safe"), "Saving retries when the obstacle disappears");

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

            c5.Save();
            File.WriteAllText(Path.Combine(d5, "core.json"), "{bad");
            var recovered = new Config(); recovered.Load(d5);
            Check(recovered.Note == "safe" && recovered.ConfigRecoveredFromBackup, "A second failure after reset still recovers a valid backup");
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
        public int[] Icons = Array.Empty<int>(); public int Scans;
        public override int[] DeskIcons => Icons;
        public override int IconScans => Scans;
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

        // Desktop gestures start at the original press, including when Move events are coalesced.
        var pc = new Place { Key = "pc", X = 4, Y = 4, W = 2, H = 1 };
        app.C.Places.Add(pc);
        desk.Arrange();
        float cx = gNo.Px(pc.X) + 40, cy = gNo.Py(pc.Y) + 40;
        var canvas = new Canvas();
        var ui = v.Ui = new Ui(app);
        void Gesture(string id, float mx, float my, Action click = null, Action<float, float> slide = null)
        {
            ui.Begin();
            ui.Button(canvas, id, cx - 10, cy - 10, 28, 28, click, slide);
            desk.Input(v, Ev.Down, cx, cy, 0);
            desk.Input(v, Ev.Move, cx + mx, cy + my, 0);
            desk.Input(v, Ev.Up, cx + mx, cy + my, 0);
        }
        int taps = 0;
        Gesture("wpc0", 2, 2, () => taps++);
        Check(taps == 1 && !desk.CanUndo, "Small pointer jitter preserves taps");
        Gesture("wpc0", 10, 0, () => taps++);
        Check(taps == 1 && !desk.CanUndo, "A drag within one grid step neither taps nor creates a change");
        Gesture("wpc0", gNo.St * 4, gNo.St * 2, () => taps++);
        Check(pc.X == 8 && pc.Y == 6 && !desk.EditMode && desk.CanUndo && taps == 1, "Drag directly in normal mode without triggering a tap");
        desk.UndoLast(); pc = app.C.Places[0];
        Check(pc.X == 4 && pc.Y == 4 && desk.CanRedo, "Undo moves the widget back");
        desk.SaveChanges();
        pc.Pinned = true;
        Gesture("wpc0", gNo.St * 4, gNo.St * 2);
        Gesture("tbs0", 0, 0);
        Check(pc.X == 4 && pc.Y == 4 && pc.H == 1 && !desk.CanUndo, "Pinned widgets cannot be moved or resized");
        pc.Pinned = false;
        int slides = 0;
        Gesture("nowvol", gNo.St * 4, 0, slide: (x, y) => slides++);
        Check(slides == 2 && pc.X == 4 && !desk.CanUndo, "Slider gestures remain inside widgets");
        Gesture("tbs0", 0, 0);
        Check(pc.W == 2 && pc.H == 2 && desk.CanUndo, "Resize button works for index zero");
        Gesture("tbs0", gNo.St * 4, 0);
        Check(pc.W == 3 && pc.H == 2, "Dragging the toolbar size button uses relative motion");
        Gesture("edrs0", -gNo.St * 4, -gNo.St * 4);
        Check(pc.W == 2 && pc.H == 1, "Corner grip can shrink the widget");
        desk.SaveChanges();
        Check(!desk.CanUndo && !desk.CanRedo && pc.W == 2 && pc.H == 1, "Save dismisses the change bar and keeps the resize");
        desk.Command("edit");
        Check(desk.EditMode, "Edit Mode activates via Command('edit')");
        Gesture("wpc0", gNo.St * 4, gNo.St * 2);
        Check(pc.X == 8 && pc.Y == 6 && desk.CanUndo, "Edit Mode also allows dragging widgets");
        desk.Input(v, Ev.Key, 0, 0, 6);
        Check(!desk.EditMode, "Esc exits Edit Mode");
        ui.Begin();

        // one widget bigger: whole grid steps, everything in it grows, and back
        desk.SaveChanges(); int sw = pc.Sw, sh = pc.Sh; desk.Remember("Масштаб", "Scale", v);
        Check(desk.ZoomWidget(pc, 150) && pc.Zoom == 150 && pc.Sw == (sw * 3 + 1) / 2 && pc.Sh == (sh * 3 + 1) / 2, "Scale of one widget: 150% takes one and a half of its place");
        Check(desk.CanUndo, "Scale of one widget can be undone"); desk.UndoLast(); pc = app.C.Places[0]; Check(pc.Zoom == 100 && pc.Sw == sw, "Undo brings the scale back");
        var beside = new Place { Key = "cal", X = pc.X + pc.Sw, Y = pc.Y, W = 2, H = 1 }; app.C.Places.Add(beside); desk.Arrange(); desk.ZoomWidget(pc, 200);
        Check(pc.Zoom == 200 && (beside.X >= pc.X + pc.Sw || beside.X + beside.Sw <= pc.X || beside.Y >= pc.Y + pc.Sh || beside.Y + beside.Sh <= pc.Y), "A growing widget moves its neighbour aside");
        desk.ZoomWidget(pc, 100); app.C.Places.Remove(beside); desk.SaveChanges();
        float block = Desk.GridOf(v).St; app.C.Zoom = 150; desk.Arrange(); Check(Desk.GridOf(v).St > block * 1.35f, "Scale of all widgets grows the whole grid"); app.C.Zoom = 100; desk.Arrange();

        // 1500 random steps with the three sizes: no widget lies on another one or leaves the screen
        var wasAll = app.C.Places.ConvertAll(q => q.Copy()); var dice = new Random(7); string wrong = ""; var some = new[] { "clock", "pc", "cal", "wx", "ai", "now" };
        app.C.Places.Clear(); foreach (string k in some) { var (bw, bh) = Widget.Get(k).Sizes[0]; app.C.Places.Add(new Place { Key = k, W = bw, H = bh }); }
        desk.Arrange();
        for (int i = 0; i < 1500 && wrong == ""; i++)
        {
            Place one = app.C.Places[dice.Next(app.C.Places.Count)]; int zoom = dice.Next(Config.WidMin, Config.WidMax + 1); string did; var sizes = Widget.Get(one.Key).Sizes; var to = sizes[dice.Next(sizes.Length)];
            switch (dice.Next(4))
            {
                case 0: did = "scale " + zoom; desk.ZoomWidget(one, zoom); break;
                case 1: did = $"size {to.w}x{to.h} {zoom}"; desk.Resize(one, to.w, to.h, true, zoom); break;
                case 2: did = $"size {to.w}x{to.h}"; desk.Resize(one, to.w, to.h, true); break;
                default: did = "all " + (app.C.Zoom = dice.Next(Config.ZoomMin, Config.ZoomMax + 1)); desk.Arrange(); break;
            }
            Desk.Grid fg = Desk.GridOf(v);
            foreach (Place a in app.C.Places) foreach (Place o in app.C.Places)
                if (a.X == -100 && a.Y == -100) continue;   // the screen is full: it waits
                else if (a.X < 0 || a.Y < 0 || a.X + a.Sw > fg.Sx || a.Y + a.Sh > fg.Sy) wrong = $"step {i} ({did} of {one.Key}): {a.Key} is outside, {a.X},{a.Y} {a.Sw}x{a.Sh} at {a.Zoom}%, grid {fg.Sx}x{fg.Sy}, all {app.C.Zoom}%";
                else if (a != o && o.X >= 0 && a.X < o.X + o.Sw && o.X < a.X + a.Sw && a.Y < o.Y + o.Sh && o.Y < a.Y + a.Sh) wrong = $"step {i} ({did} of {one.Key}): {a.Key} lies on {o.Key}, all {app.C.Zoom}%";
        }
        Check(wrong == "", "1500 random changes of the sizes keep every widget on the screen and beside the others" + (wrong == "" ? "" : ": " + wrong));
        app.C.Zoom = 100; app.C.Places.Clear(); app.C.Places.AddRange(wasAll); pc = app.C.Places[0]; desk.Arrange(); desk.SaveChanges();

        // the limits of the AIs: the time starts with the first percent and frees the limit when it is over
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); var ai = new Ai { Id = "claude" }; ai.Use(40);
        Check(ai.Used == 40 && Math.Abs(ai.Reset - now - 5 * 3600) < 5 && ai.Minutes is 299 or 300, "AI limit: 40% typed, the 5 hours start to run");
        ai.Use(55); ai.Minutes = 90; Check(ai.Used == 55 && Math.Abs(ai.Reset - now - 5400) < 5, "AI limit: the time to the reset can be set");
        var lims = new List<Ai>(); Ai.Toggle(lims, "claude", 168); Ai.Toggle(lims, "gpt", 5); Ai.Toggle(lims, "claude", 5); bool order = lims.ConvertAll(a => a.Key) is { Count: 3 } ks && ks[0] == "claude-5" && ks[1] == "claude-168" && ks[2] == "gpt-5"; Ai.Toggle(lims, "claude", 168);
        Check(order && lims.Count == 2 && lims[0].Key == "claude-5", "AI limits: 5 hours, the week or both of one AI, the short one first");
        ai.Reset = now - 1; Check(ai.Fresh().Used == 0 && ai.Reset == 0, "AI limit: free again after the reset"); ai.Use(500); Check(ai.Used == 100, "AI limit: never over 100%"); ai.Use(0); Check(ai.Reset == 0, "AI limit: nothing used, no time runs");
        Check(Array.TrueForAll(Ai.Known, k => Uri.TryCreate(k.Url, UriKind.Absolute, out Uri u) && u.Scheme == "https" && Ai.Same(u.Host.StartsWith("www.") ? u.Host[4..] : u.Host, k.Site)) && !Ai.Same("evilclaude.ai", "claude.ai") && !Ai.SignIn("accounts.google.com.evil.example"), "AI chat: every address is https and on its own site");

        // 2c. "next" goes through the scenes and leaves a photo for the first scene
        app.C.Scene = "own"; app.C.Own = @"C:\x.png"; desk.Command("next");
        string firstKey = global::Yamato.Scenes.UserDefs.Count > 0 ? global::Yamato.Scenes.UserDefs[0].Key : global::Yamato.Scenes.All[0].Key;
        Check(app.C.Own == "" && app.C.Scene == firstKey, "Command('next') from a photo goes to the first scene");
        app.C.Scene = global::Yamato.Scenes.All[^1].Key; desk.Command("next");
        Check(app.C.Scene == firstKey, "Command('next') wraps around");

        // a YouTube video as the wallpaper: remembered once, the newest first, replaced like any other wallpaper
        app.C.Tubes.Clear(); desk.SetTube("aqz-KE-bpKQ", "Bunny"); desk.SetTube("jNQXAC9IVRw", ""); desk.SetTube("aqz-KE-bpKQ", "");
        bool tubes = app.C.Scene == "own" && Tube.IdOf(app.C.Own) == "aqz-KE-bpKQ" && app.C.Tubes.Count == 2 && app.C.Tubes[0] == ("aqz-KE-bpKQ", "Bunny"); desk.SetTube("<script>", "x"); tubes &= app.C.Tubes.Count == 2;
        desk.Command("next"); Check(tubes && app.C.Own == "" && app.C.Scene == firstKey, "YouTube: a video becomes the wallpaper, stays in the list once, and the next wallpaper replaces it"); app.C.Tubes.Clear();

        // 2d. QuickPanel and Palette shrink to fit a small work area instead of being cut
        var small = new View { Id = "s", W = 1366, H = 768, WW = 1366, WH = 728, Scale = 1.25f, Main = true };
        float qs = QuickPanel.FitScale(small), ps = CommandPalette.FitScale(small);
        Check(qs < 1.25f && (QuickPanel.Height + QuickPanel.Pad * 2) * qs <= 728 && ps <= 1.25f && (CommandPalette.Height + CommandPalette.Pad * 2) * ps <= 728 && QuickPanel.FitScale(v) == 1f, "QuickPanel/Palette FitScale keeps the whole sheet on 1366x768 @125%");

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

        // 5b. Desktop icons. These are the 36 real icons of a full desktop (1920x1080, 100%), as Windows reports them
        {
            int[] strip =
            {
                0,5,76,75, 0,105,76,190, 76,5,152,75, 76,105,152,175, 152,5,228,75, 228,5,304,75, 760,105,836,175, 304,5,380,75, 380,5,456,75, 456,5,532,75, 532,5,608,90, 608,5,684,75,
                684,5,760,75, 760,5,836,90, 836,5,912,75, 836,105,912,190, 912,5,988,90, 912,105,988,175, 988,5,1064,75, 1064,5,1140,75, 1140,5,1216,90, 1216,5,1292,75, 1292,5,1368,75, 1368,5,1444,75,
                1444,5,1520,90, 1520,5,1596,75, 1596,5,1672,90, 1672,5,1748,90, 1672,105,1748,190, 1748,5,1824,75, 1748,105,1824,190, 1748,205,1824,290, 1824,5,1900,75, 1824,105,1900,175, 1824,205,1900,290, 1824,905,1900,975
            };
            var np = new NullPlatform(); var ap = new App(np) { NoSave = true }; ap.Views.Add(new View { Id = "t", W = 1920, H = 1080, WW = 1920, WH = 1032, Scale = 1, Main = true });
            var dk = ap.Desk = new Desk(ap); var at = ap.C.Places; var gi = Desk.GridOf(ap.Views[0]);
            void Put(params Place[] l) { at.Clear(); at.AddRange(l); }
            void Scan(int[] now, int times) { np.Icons = now; for (int i = 0; i < times; i++) { np.Scans++; dk.WatchIcons(); } }
            void Read(int[] now) { dk.IconsMoved(); Scan(now, 40); }
            bool Sane() => at.TrueForAll(a => a.X >= 0 && a.Y >= 0 && a.X + a.W * Desk.K <= gi.Sx && a.Y + a.H * Desk.K <= gi.Sy
                && !at.Exists(b => a != b && a.X < b.X + b.W * Desk.K && b.X < a.X + a.W * Desk.K && a.Y < b.Y + b.H * Desk.K && b.Y < a.Y + a.H * Desk.K));
            Place[] Column() => new[] { new Place { Key = "clock", X = 0, Y = 18, W = 4 }, new Place { Key = "now", X = 33, Y = 0, W = 2 }, new Place { Key = "cal", X = 33, Y = 4, W = 2 }, new Place { Key = "wx", X = 33, Y = 8, W = 2 }, new Place { Key = "tasks", X = 33, Y = 12, W = 2 } };

            Put(Column()); np.Icons = strip; dk.IconsMoved(); dk.Arrange(); dk.WatchIcons();
            Check(at[1].Y == 0 && at[1].HomeX < 0, "Icons: nothing moves while their places are unknown");
            Read(strip);
            int cx1 = at[1].X, cy1 = at[1].Y;
            Check(!at.Exists(dk.UnderIcon) && Sane() && at[0].X == 0 && at[0].Y == 18 && at[2].X == cx1 && at[2].Y == cy1 + 4 && at[3].X == cx1 && at[3].Y == cy1 + 8 && at[4].X == cx1 && at[4].Y == cy1 + 12
                && at[1].WantX == 33 && at[1].WantY == 0 && dk.CanUndo, "Icons: a column of widgets goes around them as one, the others stay");
            dk.Arrange(); dk.Arrange();
            Check(at[1].X == cx1 && at[1].Y == cy1, "Icons: arranging again does not wander");
            dk.UndoLast(); dk.Arrange(); Read(strip);
            Check(at[1].X == 33 && at[1].Y == 0 && at[1].OnIcons && at[4].Y == 12, "Icons: after Undo the widgets stay where the user had them");
            dk.ForgetUndo(); Put(Column()); Read(strip); Read(Array.Empty<int>());
            Check(at[1].X == 33 && at[1].Y == 0 && at[4].Y == 12 && at[1].HomeX < 0, "Icons: the widgets go home when the icons are gone");
            Put(Column()); dk.IconsMoved(); Scan(Array.Empty<int>(), 8); Scan(strip[..80], 1); Scan(strip, 1); bool waits = at[1].Y == 0 && at[1].HomeX < 0; Scan(strip, 1);
            Check(waits && at[1].HomeX >= 0 && !at.Exists(dk.UnderIcon), "Icons: right after a login it waits until Explorer has shown them all");
            dk.ForgetUndo(); Put(Column()); Read(strip); at.Add(new Place { Key = "pc", X = 33, Y = 0, OnIcons = true }); Read(Array.Empty<int>());
            Check(Sane() && at[5].X == 33 && at[5].Y == 0, "Icons: a home taken by another widget is given up");

            int under = 0, total = 0; bool sane = true;
            foreach (var s in Profiles.Sets) { Put(dk.Lay(s.Wid).ToArray()); dk.Arrange(); sane &= Sane(); total += at.Count; under += at.FindAll(dk.UnderIcon).Count; }
            Check(sane, $"Icons: {Profiles.Sets.Length} ready sets keep every widget on the screen and off the others");
            np.Icons = strip; Read(strip); int before = 0; under = 0; sane = true; string who = "";
            foreach (var s in Profiles.Sets)
            {
                Put(dk.Lay(s.Wid).ToArray()); before += at.FindAll(dk.UnderIcon).Count; dk.Arrange(); sane &= Sane();
                int n = at.FindAll(dk.UnderIcon).Count; under += n; if (n > 0) who += " " + s.Id + ":" + n;
            }
            Check(before > 0 && under == 0 && sane, $"Icons: {Profiles.Sets.Length} ready sets on a full desktop: {before} of {total} widgets under icons before, {under} after{who}");

            ap.C.Profs.Clear(); Prof made = dk.Prof.ApplyOriginal(Profiles.SetOf("daily")); int count = ap.C.Profs.Count; Prof again = dk.Prof.ApplyOriginal(Profiles.SetOf("daily"));
            Check(made == again && ap.C.Profs.Count == count, "Icons: a ready set that stepped aside is still the original, no copies pile up");

            dk.ForgetUndo(); var free = new Place { Key = "pc", X = 20, Y = 12 }; Put(free); Read(strip);
            var su = ap.Views[0].Ui = new Ui(ap); su.Begin(); float fx = gi.Px(20) + 30, fy = gi.Py(12) + 30;
            dk.Input(ap.Views[0], Ev.Down, fx, fy, 0); dk.Input(ap.Views[0], Ev.Move, fx, fy - gi.St * 12, 0); dk.Input(ap.Views[0], Ev.Up, fx, fy - gi.St * 12, 0); dk.Arrange(); Read(strip);
            Check(free.X == 20 && free.Y == 0 && free.OnIcons, "Icons: a widget dragged onto them by hand stays there");
            dk.ForgetUndo(); at.Clear(); dk.Toggle("cal");
            Check(at.Count == 1 && !dk.UnderIcon(at[0]), "Icons: a new widget gets a clear place");
        }

        // 5b. Two screens: a widget goes over, stands on both, the screens are swapped, one is unplugged and comes back
        {
            var ap = new App(new NullPlatform()) { NoSave = true }; var c = ap.C; const int K = Desk.K; var at = c.Places;
            View Main(string id = @"\\.\DISPLAY2") => new() { Id = id, W = 1920, H = 1080, WW = 1920, WH = 1032, Scale = 1, Main = true };
            View Side(bool main = false) => new() { Id = @"\\.\DISPLAY1", X = main ? 0 : 1920, W = 1920, H = 1080, WX = main ? 0 : 1920, WW = 1920, WH = 1020, Scale = 1.25f, Main = main };
            View A = Main(), B = Side(); ap.Views.AddRange(new[] { A, B }); var dk = ap.Desk = new Desk(ap); Desk.Grid ga = Desk.GridOf(A), gb = Desk.GridOf(B);
            Place[] Day() => new[] { new Place { Key = "clock", X = 12, Y = 4, W = 4, H = 2 }, new Place { Key = "now", X = 4, Y = 17, W = 2 }, new Place { Key = "cal", X = 12, Y = 17, W = 2 }, new Place { Key = "wx", X = 20, Y = 17, W = 2 }, new Place { Key = "pc", X = 28, Y = 17, W = 2 }, new Place { Key = "act", X = 28, Y = 13, W = 2 } };
            void Put(params Place[] l) { dk.ForgetUndo(); at.Clear(); at.AddRange(l); dk.Arrange(); }
            void Screens(params View[] l) { ap.Views.Clear(); ap.Views.AddRange(l); dk.IconsMoved(); dk.Arrange(); }
            string Look() => string.Join(" ", at.ConvertAll(p => $"{p.Key}@{p.Mon}:{p.X},{p.Y},{p.W}x{p.H}"));
            List<Place> On(View v) => at.FindAll(p => dk.ScreenOf(new List<Place> { p }) is int i && i >= 0 && i < ap.Views.Count && ap.Views[i] == v || dk.OnAll(p) && (p.Mon == v.Id || p.Mon == "" && v.Main));
            bool Sane(View v)
            {
                var g = Desk.GridOf(v); var l = On(v);
                return l.TrueForAll(a => a.X >= 0 && a.Y >= 0 && a.X + a.W * K <= g.Sx && a.Y + a.H * K <= g.Sy && !l.Exists(b => a != b && a.X < b.X + b.W * K && b.X < a.X + a.W * K && a.Y < b.Y + b.H * K && b.Y < a.Y + a.H * K));
            }
            Put(Day()); string day = Look();

            A.Ui = new Ui(ap); B.Ui = new Ui(ap); A.Ui.Begin(); B.Ui.Begin(); Place wx = at[3];
            float px = ga.Px(wx.X) + 40, py = ga.Py(wx.Y) + 40; dk.Input(A, Ev.Down, px, py, 0); dk.Input(A, Ev.Move, px + 30, py, 0); dk.Input(B, Ev.Move, gb.Px(8) + 40, gb.Py(8) + 40, 0); dk.Input(B, Ev.Up, gb.Px(8) + 40, gb.Py(8) + 40, 0);
            Check(wx.Mon == B.Id && wx.X == 8 && wx.Y == 8 && On(A).Count == 5 && On(B).Count == 1, "Screens: a widget is dragged over to the other screen");
            dk.UndoLast(); Check(Look() == day, "Screens: Undo brings the dragged widget back");

            wx = at[3]; var one = new List<Place> { wx }; bool went = dk.ShowOn(one, B);
            int right = (int)MathF.Round(20f * (gb.Sx - 8) / (ga.Sx - 8)); Check(went && at.Count == 6 && at.Contains(wx) && wx.X == right && wx.Y == 17 + gb.Sy - ga.Sy && dk.ScreenOf(one) == 1 && Sane(B) && dk.CanUndo, "Screens: one click moves a widget to the other screen");
            dk.UndoLast(); Check(Look() == day, "Screens: Undo brings the moved widget back");

            wx = at[3]; one = new List<Place> { wx }; dk.ShowOn(one, null); Place twin = at.Find(p => p.Key == "wx" && p != wx);
            Check(at.Count == 7 && dk.OnAll(wx) && dk.ScreenOf(one) == 2 && twin.Mon == B.Id && wx.X == 20 && wx.Y == 17 && !dk.ShowOn(one, null), "Screens: a widget on both, the first one does not move, asking again adds nothing");
            dk.ResizeCopies(wx, 1, 1); bool both = wx.W == 1 && twin.W == 1; dk.UndoLast(); Check(both && at.FindAll(p => p.Key == "wx" && p.W == 2).Count == 2, "Screens: the settings resize both copies, one Undo for both");
            wx = at.Find(p => p.Key == "wx" && p.Mon == ""); dk.Remove(at.Find(p => p.Key == "wx" && p.Mon == B.Id)); Check(at.Contains(wx) && at.Count == 6, "Screens: removing one copy leaves the other");
            dk.ShowOn(new List<Place> { wx }, null); dk.Toggle("wx"); Check(!dk.Has("wx") && at.Count == 5, "Screens: the card of the settings takes both away"); dk.UndoLast(); Check(at.Count == 7, "Screens: and one Undo brings both back");
            dk.ShowOn(new List<Place> { at.Find(p => p.Key == "wx" && p.Mon == "") }, B); Check(at.FindAll(p => p.Key == "wx").Count == 1 && On(B).Count == 1, "Screens: from both to only one");

            Put(Day()); dk.ShowOn(at, null); var copies = On(B); int ax = On(A).Find(p => p.Key == "now").X, bx = copies.Find(p => p.Key == "now").X;
            Check(at.Count == 12 && copies.Count == 6 && Sane(A) && Sane(B) && dk.ScreenOf(at) == 2 && Look().StartsWith(day) && copies.TrueForAll(p => On(A).Find(q => q.Key == p.Key) is Place q && (p.Key == "clock" || p.X - bx == q.X - ax)), "Screens: the whole desktop on both, the row keeps its shape");
            string full = Look();
            Screens(A); Check(On(A).Count == 6 && Look() == full, "Screens: the second screen is unplugged: no widget twice, nothing moves");
            Screens(A, B); Check(Look() == full, "Screens: it is back, everything stands as before");
            Screens(Side(main: true)); Check(ap.Views[0].Main && at.FindAll(p => dk.ScreenOf(new List<Place> { p }) == 0).Count == 6 && Look() == full, "Screens: only the laptop is left: its own copies, not both");
            dk.Remove(at.Find(p => p.Key == "pc" && p.Mon == B.Id)); Check(!dk.Has("pc"), "Screens: a removed widget is not replaced by its hidden copy"); dk.UndoLast();
            Screens(A, B); Check(Look() == full, "Screens: docked again, everything stands as before");

            Put(Day()); at[4].Mon = at[5].Mon = B.Id; at[1].X = 0; foreach (Place o in at) o.On = ""; dk.Arrange(); string mixed = Look();
            Screens(A); bool guests = On(A).Count == 6 && Sane(A); Screens(A, B); Check(guests && Look() == mixed, "Screens: widgets of a missing screen visit the other one and go back to their own places");
            Screens(Side(main: true)); bool lap = On(ap.Views[0]).Count == 6 && Sane(ap.Views[0]); var kept = new Config(); kept.RestoreSettings(c.Snapshot(true).ToJsonString());
            at.Clear(); at.AddRange(kept.Places); Screens(A, B); Check(lap && Look() == mixed, "Screens: also when Yamato was closed in between");
            var low = Main(); low.W = low.WW = 1280; low.H = 720; low.WH = 672; Screens(low, B); bool fits = Sane(low); Screens(A, B); Check(fits && Look() == mixed, "Screens: a game changes the resolution and gives it back: every widget is where it was");
            Screens(A); Place far = at[4]; far.X = 0; far.Y = 0; at[0].X = 12; far.Mon = ""; far.Settle(); Screens(A, B); Check(far.X == 0 && far.Y == 0 && at[4].Mon == "", "Screens: what the user puts somewhere else meanwhile stays there");

            Put(Day()); at[4].Mon = at[5].Mon = B.Id; foreach (Place o in at) o.On = ""; dk.Arrange(); dk.SwapScreens(); var onA = On(A); var onB = On(B);
            Check(onA.Count == 2 && onB.Count == 4 && onA.Exists(p => p.Key == "pc") && onB.Exists(p => p.Key == "clock") && Sane(A) && Sane(B), "Screens: swapped"); dk.SwapScreens();
            Check(On(A).Count == 4 && On(B).Count == 2 && Sane(A) && Sane(B) && On(A).TrueForAll(p => Day() is var d && Array.Find(d, q => q.Key == p.Key) is Place q && Math.Abs(p.X - q.X) <= 1 && Math.Abs(p.Y - q.Y) <= 1), "Screens: swapped twice is as before");

            Put(Day()); for (int i = 0; i < 40; i++) at.Add(new Place { Key = "face", Mon = B.Id, X = i % 10 * K, Y = i / 10 * K }); foreach (Place o in at) o.On = ""; dk.Arrange(); while (dk.DuplicateWidget(at.Find(p => p.Mon == B.Id && p.X >= 0))) { } int many = at.Count;
            Check(!dk.ShowOn(new List<Place> { at[0] }, B) && at.Count == many && at[0].Mon == "" && at[0].X == 12, "Screens: no room over there: the widget stays where it was");

            Put(new Place { Key = "stack", Stk = new() { "cal", "wx", "now" }, X = 0, Y = 0, W = 2 }); dk.ShowOn(at, null); at[1].At = 2; dk.StackAdd(at[0], "rem");
            Check(at.Count == 2 && at[0].Stk.Count == 4 && at[1].Stk.Count == 3 && at[1].Shown == "now", "Screens: each copy of a stack turns by itself"); dk.StackAdd(at[1], "rem"); Check(at.Count == 2 && at[0].Stk.Contains("rem") && dk.OnAll(at[0]), "Screens: a stack takes no widget away from the other screen");
            Screens(A); Check(!dk.ShowOn(at, null) && !dk.SwapScreens(), "Screens: with one screen there is nothing to do");
        }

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
        app.Desk.Shell.Close();
        c.Style = 0; c.CleanDesktop = false; c.En = false; app.BgPaused = false; app.Desk.Prof.AutoHold = false;
        c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(defLayout, o => o.Copy()));
        app.Desk.Arrange();
        app.Desk.Data.Title = "Midnight City"; app.Desk.Data.Artist = "M83"; app.Desk.Data.Playing = true;
        Files.Fake(@"C:\Users\u\Music\Мураха - демо.mp3", @"C:\Users\u\Documents\Музей квитки.pdf", @"C:\Users\u\Downloads\ігри-список.txt", @"C:\Users\u\Desktop\Telegram-фото.png", @"C:\Users\u\Documents\Studio-notes.md");

        void Render(string file, bool palette, string query, int sel)
        {
            var (vx, vy, vw, vh) = palette ? CommandPalette.PlaceView(v) : QuickPanel.PlaceView(v);
            var center = new View { Id = palette ? "center-pal" : "center-qp", Kind = palette ? "pal" : "qp", Over = true, Mon = v, Scale = palette ? CommandPalette.FitScale(v) : QuickPanel.FitScale(v), Hz = v.Hz, X = vx, Y = vy, W = vw, H = vh };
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

        var centerView = app.Desk.Shell.Center;
        var button = centerView.Ui.Zones.Find(z => z.Id == "qpSaver");
        bool ToggleSaver()
        {
            if (button.Id == null) return false;
            float x = button.X + button.W / 2, y = button.Y + button.H / 2;
            app.Desk.Input(centerView, Ev.Down, x, y, 0);
            app.Desk.Input(centerView, Ev.Up, x, y, 0);
            return true;
        }
        if (!(ToggleSaver() && app.Saver.Active && app.Saver.Limit == 30 && ToggleSaver() && !app.Saver.Active))
        { Console.WriteLine("FAIL Quick Panel power saver"); return 1; }
        Console.WriteLine("ok    Quick Panel power saver toggles through real pointer events");

        // 2) QuickPanel EN + held + clean desktop + paused background + muted
        c.En = true; app.Desk.Prof.AutoHold = true; app.BgPaused = true; c.CleanDesktop = true; ft.Mute = true;
        Render("stage5-quickpanel-en.png", false, "", 0);

        // Reset before Command Palette shots
        c.En = false; app.Desk.Prof.AutoHold = false; app.BgPaused = false; c.CleanDesktop = false; ft.Mute = false;
        Render("stage5-palette-empty.png", true, "", 0);
        Render("stage5-palette-search.png", true, "st", 0);
        Render("stage5-palette-calc.png", true, "12*7+15%", 0);

        // 3) the same in the code style
        string scene0 = c.Scene; c.Skin = Look.Code; c.Scene = "eye";
        Render("code-quickpanel.png", false, "", 0);
        Render("code-palette.png", true, "", 0);
        Render("code-palette-search.png", true, "стиль", 0);
        c.Skin = 0; c.Scene = scene0;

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
        public int AckCount, Notices; public bool Full;
        public override void Notice(string title, string words, string command) => Notices++;
        public string Setup = ""; public bool SetupOpens; public override bool Install(string setup) { Setup = setup; return SetupOpens; }
        public override bool FullFront() => Full;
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
        public override void OpenPanel(View v, string title) { PanelCalls++; if (Windows) v.Dc = 1; }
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
        public string Copied = ""; public bool Moved, Pressed, Windows;   // Pressed: the left button is down; Windows: the settings get a (made-up) window
        public override bool SetClipboard(string s) { Copied = s; return true; }
        public override bool FrontMoved() => Moved;
        public override bool LeftHeld => Pressed;
        public override void SetHotkeys(bool winKey, bool altSpace, string palette, string quickPanel, string edit) { HotkeyCalls++; LastWinOpt = winKey; LastAltSpOpt = altSpace; LastPalHk = palette ?? ""; LastQpHk = quickPanel ?? ""; }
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
        Files.Fake(@"C:\Users\u\Documents\Studio-notes.md", @"C:\Users\u\Desktop\Telegram-фото.png");

        // 1. Defaults stay untouched and Command Center opens cleanly without Dock or Top Bar
        Check(!app.C.WinKeyOptIn && !app.C.AltSpaceOptIn && !app.C.CornerTrigger && app.C.PaletteHotkey == "Ctrl+Alt+Y", "Stage 5 safe defaults intact");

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
        Check(desk.Shell.IsPaletteOpen && desk.Shell.Center.W == palSize.w && desk.Shell.Center.H == palSize.h && desk.Shell.Palette.HitCount == 9 && desk.Shell.Palette.HitGroup(0) == 0 && desk.Shell.Palette.HitGroup(4) == 3 && desk.Shell.Palette.HitGroup(8) == 6, "CommandPalette empty query builds 4 quick actions + 4 apps + the offer to remember");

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
        Check(desk.Shell.Palette.HitCount == 1 && desk.Shell.Palette.HitGroup(0) == 5, "CommandPalette: an unmatched query offers only the web search");
        {
            var pal = desk.Shell.Palette;
            void Ask(string text) { pal.SetPose(text); pal.EnsureBuilt(); }
            bool Hit(string name, string text, int want) { bool ok = new Query(text).Hit(name, out int r) && r == want; if (!ok) Console.WriteLine($"     {name} / {text}: rank {r}, wanted {want}"); return ok; }
            Check(Hit("Google Chrome", "goo", 0) && Hit("Google Chrome", "chr", 1) && Hit("Google Chrome", "hrom", 2) && Hit("YBrawlStudio", "brawl", 1), "Query: beginning, word, inside, CamelCase");
            Check(Hit("Google Chrome", "сркщьу", 5) && Hit("Steam", "іеуфь", 4) && Hit("Музей квитки.pdf", "veptq", 4), "Query: the wrong keyboard layout, both ways");
            Check(Hit("Visual Studio Code", "vsc", 2) && Hit("Visual Studio Code", "code vis", 2) && Hit("Google Chrome", "хром", 1), "Query: first letters, words in any order, Ukrainian names");
            Check(!new Query("vsc").Hit("Discord", out _) && !new Query("s").Hit("іграшка", out _) && !new Query("").Hit("Steam", out _), "Query: no made-up matches");
            Ask("steam"); string first = pal.HitTitle(0); Ask("іеуфь"); Check(first == "Steam" && pal.HitTitle(0) == "Steam", "CommandPalette: Enter starts the program that was meant, also in the wrong layout");
            p.FakeT.Apps = new List<TApp>(p.FakeT.Apps) { new TApp { Id = "twice", Name = "Steam", Path = @"C:\Games\steam.exe" } }; pal.Invalidate(); Ask("steam");
            int same = 0; for (int i = 0; i < pal.HitCount; i++) if (pal.HitGroup(i) == 3 && pal.HitTitle(i) == "Steam") same++; Check(same == 1, "CommandPalette: a program found twice is shown once");
            Ask("youtube.com"); Check(pal.HitGroup(0) == 5 && !CommandPalette.IsSite("notes.txt") && CommandPalette.IsSite("https://github.com/a/b"), "CommandPalette: an address opens the browser, a file name does not");
            Ask("studio-notes"); Check(pal.HitGroup(0) == 4, "CommandPalette: a file comes first when nothing matches better");
            desk.Input(desk.Shell.Center, Ev.Char, 0, 0, 127); Check(pal.Query == "", "CommandPalette: Ctrl+Backspace removes a word");

            // open windows: found by the title and by the program, the switch goes to the right one, a minimized one too
            Ask("youtube"); bool byTitle = pal.HitGroup(0) == 7 && pal.HitTitle(0).StartsWith("YouTube"); desk.Input(desk.Shell.Center, Ev.Char, 0, 0, 13);
            Check(byTitle && p.FakeT.Did == "show 11" && !desk.Shell.IsPaletteOpen, "CommandPalette: a word of a title goes to that open window");
            desk.Command("palette"); Ask("chrome"); int wins = 0; for (int i = 0; i < pal.HitCount; i++) if (pal.HitGroup(i) == 7) wins++;
            Check(pal.HitGroup(0) == 3 && pal.HitTitle(0) == "Google Chrome" && wins == 2 && pal.HitTitle(1).StartsWith("GitHub"), "CommandPalette: the program first, then its windows, the one in front last");
            Ask("іеуфь"); wins = 0; for (int i = 0; i < pal.HitCount; i++) if (pal.HitGroup(i) == 7) wins++; Check(wins == 1, "CommandPalette: a window is found in the wrong layout too");

            // a slip of the finger
            bool Near(string text, string name) => new Query(text).Near(name);
            Check(Near("chorme", "Google Chrome") && Near("discrod", "Discord") && Near("telegam", "Telegram") && Near("steaam", "Steam") && Near("fortnitw", "Fortnite"), "Query: one slip of the finger is forgiven");
            Check(!Near("cho", "Chrome") && !Near("crmhoe", "Chrome") && !Near("stat", "Discord") && !Near("notepad", "Steam") && !Near("", "Steam"), "Query: a different word is not a slip");
            Ask("chorme"); Check(pal.HitTitle(0) == "Google Chrome", "CommandPalette: a misspelled program is offered"); Ask("гугл хром"); Check(pal.HitTitle(0) == "Google Chrome", "CommandPalette: two Ukrainian words name a program");

            // the chosen row stays chosen when something is found meanwhile
            Ask("st"); desk.Input(desk.Shell.Center, Ev.Key, 0, 0, 8); desk.Input(desk.Shell.Center, Ev.Key, 0, 0, 8); string chosen = pal.HitTitle(pal.Sel);
            p.FakeT.Apps = new List<TApp>(p.FakeT.Apps) { new TApp { Id = "st1", Name = "Stardew", Path = @"C:\Games\stardew.exe" }, new TApp { Id = "st2", Name = "Star", Path = @"C:\Games\star.exe" } }; pal.EnsureBuilt();
            Check(chosen != "" && pal.HitTitle(pal.Sel) == chosen && pal.HitTitle(0) == "Star", "CommandPalette: the chosen row stays chosen when the list grows");

            // Ctrl+A, Ctrl+C, dates, a local page
            Ask("1200*3"); desk.Input(desk.Shell.Center, Ev.Char, 0, 0, 3); bool sum = p.Copied == "3600"; Ask("studio-notes"); desk.Input(desk.Shell.Center, Ev.Char, 0, 0, 3);
            Check(sum && p.Copied == @"C:\Users\u\Documents\Studio-notes.md", "CommandPalette: Ctrl+C copies the result or the path");
            desk.Input(desk.Shell.Center, Ev.Char, 0, 0, 1); desk.Input(desk.Shell.Center, Ev.Char, 0, 0, (int)(char)0x78); bool typed = pal.Query == "x"; desk.Input(desk.Shell.Center, Ev.Char, 0, 0, 1); desk.Input(desk.Shell.Center, Ev.Char, 0, 0, 8);
            Check(typed && pal.Query == "", "CommandPalette: Ctrl+A marks everything, the next key replaces it");
            Ask("2026-12-24"); bool date = pal.HitGroup(0) != 1; Ask("2026-12"); date &= pal.HitGroup(0) != 1; Ask("=2026-12"); Check(date && pal.HitTitle(0).EndsWith("014") && CommandPalette.IsSite("localhost:3000"), "CommandPalette: a date is not a sum, = still counts");
            Ask("localhost:3000"); desk.Input(desk.Shell.Center, Ev.Char, 0, 0, 13); Check(p.LastLaunched == "http://localhost:3000", "CommandPalette: a local page opens over http"); desk.Command("palette");

            // speed: a full index has to answer between two keys
            var many = new string[30000]; for (int i = 0; i < many.Length; i++) many[i] = @"C:\Users\u\Documents\Папка " + i % 700 + @"\Звіт про роботу " + i + " final_version-" + i * 7 % 1000 + ".docx";
            Files.Fake(many); foreach (string text in new[] { "zv", "звіт 29", "сркщьу", "zzzz" }) Files.Find(text, 6);
            var sw = System.Diagnostics.Stopwatch.StartNew(); int runs = 0; foreach (string text in new[] { "zv", "звіт 29", "сркщьу", "zzzz" }) for (int i = 0; i < 5; i++) { Files.Find(text, 6); runs++; }
            Console.WriteLine($"     30000 names: {sw.Elapsed.TotalMilliseconds / runs:0.0} ms for one search");
            Files.Fake(@"C:\Users\u\Documents\Studio-notes.md", @"C:\Users\u\Desktop\Telegram-фото.png");

            // Alt+Tab: another window came to the front, the search does not keep the keyboard
            p.Moved = true; desk.Step(.016f); Check(!desk.Shell.IsPaletteOpen && p.KeysTarget == null, "CommandPalette closes when another window comes to the front"); p.Moved = false; desk.Command("palette");
        }
        desk.Input(desk.Shell.Center, Ev.Leave, 0, 0, 2); // click outside
        Check(!desk.Shell.IsPaletteOpen && desk.Shell.Center == null, "Click outside (Ev.Leave 2) closes CommandPalette");

        if (OperatingSystem.IsWindows()) Win.KeyChecks(Check);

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

        // 6b. the one list of commands: every id the tray, Quick Panel and palette offer exists, the IPC allowlist is the external ones,
        //     and every command really changes something (or opens what it says)
        bool listOk = true;
        foreach (string id in Commands.Tray) if (id != "-" && Commands.Get(id) == null) listOk = false;
        foreach (string id in Commands.QuickPanel) if (Commands.Get(id) == null) listOk = false;
        foreach (string id in Commands.PaletteQuick) if (Commands.Get(id) == null) listOk = false;
        foreach (CommandDef d in Commands.All) if (Unix.IsAllowedIpcCommand(d.Id) != d.External || d.Ua == "" || d.En == "" || d.Icon == null) listOk = false;
        Check(listOk && !Commands.Known("lock") && Commands.Known("full"), "Commands: tray / Quick Panel / palette ids exist, IPC allowlist = external commands");
        bool edit0 = desk.EditMode; desk.Command("edit"); bool editT = desk.EditMode != edit0; desk.Command("edit");
        bool clean0 = app.C.CleanDesktop; desk.Command("clean"); bool cleanT = app.C.CleanDesktop != clean0; desk.Command("clean");
        bool bg0 = app.BgPaused; desk.Command("pausebg"); bool bgT = app.BgPaused != bg0; desk.Command("pausebg");
        bool ah0 = desk.Prof.AutoHold; desk.Command("autohold"); bool ahT = desk.Prof.AutoHold != ah0; desk.Command("autohold");
        string sc0 = app.C.Scene; desk.Command("next"); bool nextT = app.C.Scene != sc0;
        desk.Command("quickpanel"); bool qpT = desk.Shell.IsQuickOpen; desk.Shell.CloseCenter();
        desk.Command("palette"); bool palT = desk.Shell.IsPaletteOpen; desk.Shell.CloseCenter();
        int st0 = app.C.Style; desk.Command("code"); bool codeT = st0 == 0 && app.C.Style == Look.Code && desk.CanUndo; desk.Command("code"); codeT &= app.C.Style == 0; desk.Command("glass"); codeT &= app.C.Style == Look.Glass; desk.Command("glass"); codeT &= app.C.Style == 0; desk.ForgetUndo();
        int pc0 = p.PanelCalls; desk.Command("panel"); bool panelT = p.PanelCalls > pc0;
        Check(editT && cleanT && bgT && ahT && nextT && qpT && palT && codeT && panelT, "Commands: edit / clean / pausebg / autohold / next / quickpanel / palette / code / panel each do something");
        desk.Shell.OpenCenter("qp"); var qpLabels = new List<string>(); foreach (string id in Commands.QuickPanel) qpLabels.Add(Commands.Short(desk, Commands.Get(id)));
        Check(qpLabels.Count == 4 && !qpLabels.Exists(string.IsNullOrEmpty), "Commands: Quick Panel tiles have words from the list");
        desk.Shell.CloseCenter();

        // 6c. the eyes of code: where they look, how sharp they are drawn, each monitor its own eye
        {
            var (ex, ey) = App.Look(.9f, .2f, 0, 100); var (fx, fy) = App.Look(9, -9, 1, 100);
            var seen = new HashSet<(float, float)>(); bool inside = true;
            for (double at = 1000; at < 1060; at += .5) { var g = App.Look(.9f, .2f, App.Bored + 1, at); seen.Add(g); inside &= g.x is >= -.1f and <= 1.1f && g.y is >= 0 and <= 1; }
            Check(ex == .9f && ey == .2f && fx == 2.5f && fy == -1.5f && inside && seen.Count is > 8 and < 30, "Eye: looks at the cursor, not beyond its limits; a resting cursor bores it and it looks around");
            var eye = global::Yamato.Scenes.Find("eye"); var glass = global::Yamato.Scenes.Find("glass");
            Check(App.SceneScale(eye, 1, 1920, 1080) == 1 && App.SceneScale(eye, 1, 3840, 2160) == 1 && App.SceneScale(eye, 1, 7680, 4320) == .5f && MathF.Abs(App.SceneScale(glass, 1, 3840, 2160) * 2 - App.SceneScale(glass, 1, 1920, 1080)) < .001f, "Eye: drawn point for point up to 4K, the other scenes as before");
            var left = new View { Id = "e1", X = 0, Y = 0, W = 1920, H = 1080 }; var right = new View { Id = "e2", X = 1920, Y = 0, W = 1920, H = 1080 }; double now = 50;
            void Turn(int px, int py) { p.PtrX = px; p.PtrY = py; for (int i = 0; i < 120; i++) { now += 1 / 60.0; app.Follow(left, now); app.Follow(right, now); } }
            Turn(10, 10); Turn(1440, 270); bool a1 = MathF.Abs(left.GazeX - .75f) < .01f && MathF.Abs(left.GazeY - .75f) < .01f && MathF.Abs(right.GazeX + .25f) < .01f;
            Turn(3360, 1080); bool a2 = MathF.Abs(left.GazeX - 1.75f) < .01f && MathF.Abs(right.GazeX - .75f) < .01f && MathF.Abs(right.GazeY) < .01f;
            app.C.ReducedMotion = true; now += 60; for (int i = 0; i < 300; i++) { now += 1 / 60.0; app.Follow(left, now); } bool calm = MathF.Abs(left.GazeX - 1.75f) < .01f; app.C.ReducedMotion = false;
            Check(a1 && a2 && calm, "Eye: on two monitors both look at the same cursor; with reduced motion it does not look around by itself");
        }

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

        c.En = false; c.ConfigRecoveredFromBackup = false;
        var allWidgets = c.Places.ToArray();
        c.Places.Clear(); c.Places.AddRange(app.Desk.Lay(Profiles.Sets[0].Wid)); app.Desk.Arrange();
        int previousClock = c.ClockLook; c.ClockLook = Profiles.Sets[0].Clock;
        Render("stage6-home.png", "home", "", 8);
        Render("presets.png", "presets", "", 15);
        Render("preset-kyoto.png", "presets", "kyoto", 4);
        Render("clocks.png", "clock", "", 4);
        bool seconds = c.Sec, twelve = c.H12;
        c.Sec = true; c.H12 = true; c.En = true;
        Render("clocks-12h.png", "clock", "", 4);
        c.Sec = seconds; c.H12 = twelve; c.En = false;
        c.LightPanel = true; c.En = true; Render("presets-light.png", "presets", "", 10);
        c.LightPanel = false; c.En = false;
        c.LightPanel = true; Render("settings-light.png", "home", "", 4); c.LightPanel = false;
        c.ClockLook = previousClock; c.Places.Clear(); c.Places.AddRange(allWidgets); app.Desk.Arrange();
        app.Desk.Panel.Test("power"); q.Dirty = true; app.Frame(q, app.Now, true, t.Fb);
        System.Threading.Thread.Sleep(1050);
        Render("performance.png", "power", "", 3);
        Render("automation.png", "rules", "", 3);
        Render("saver.png", "saver", "", 3);
        c.En = true; Render("saver-en.png", "saver", "", 3); c.En = false;

        c.En = true; c.ConfigRecoveredFromBackup = true;
        Render("stage6-home-en.png", "home", "", 3);

        c.En = false; c.ConfigRecoveredFromBackup = false;
        Render("stage6-search.png", "search", "lite");

       
        app.Desk.Panel.OpenMore("ctrl"); app.Desk.Panel.OpenMore("look");
        Render("stage6-controls-expert.png", "ctrl");

        Render("wid-manager.png", "wid");
        Render("wall-folder.png", "wall", "", 18);
        app.C.Tubes.Add(("aqz-KE-bpKQ", "Big Buck Bunny 60fps 4K - Official Blender Foundation Short Film")); app.C.Tubes.Add(("jNQXAC9IVRw", "Дощ за вікном")); app.C.Tubes.Add(("M7lc1UVf-VE", "")); Render("wall-youtube.png", "wall"); app.C.Tubes.Clear();

       
        Render("onboard-1.png", "onboard", "1");

        c.IpGeoConsent = false; c.WCity = "";
        Render("onboard-2.png", "onboard", "2", 5);

        c.En = false; c.ConfigRecoveredFromBackup = false;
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

        // 1. Default Overview page & safe defaults
        Check(panel.Page == "home" && !app.C.IpGeoConsent && !app.C.WinKeyOptIn && !app.C.AltSpaceOptIn, "Panel defaults to Overview + safe defaults");

        // 2. Settings Search across UA/EN/keywords + miss
        var hLite = panel.SearchSettings("lite");
        var hClk = panel.SearchSettings("годин");
        var hHk = panel.SearchSettings("ctrl+alt+y");
        var hWx = panel.SearchSettings("місто");
        var hMiss = panel.SearchSettings("zzzz999");
        Check(hLite.Exists(h => h.Page == "power" && h.Key == "lite")
            && hClk.Exists(h => h.Page == "clock")
            && hHk.Exists(h => h.Page == "ctrl" && h.Key == "palhk")
            && hWx.Exists(h => h.Page == "wid:wx")
            && hMiss.Count == 0, "Settings Search finds UA/EN/hotkey hits cleanly and 0 on miss");

        // 2b. the settings registry: every setting field of Config has a row in the search (or is named as state), every row's page exists,
        //     and a hit for a "More" setting opens that section
        {
            var named = new HashSet<string>(Panel.NotSettings);
            foreach (var sd in Panel.Settings) foreach (string fld in sd.Fields.Split(',', StringSplitOptions.RemoveEmptyEntries)) named.Add(fld.Trim());
            var missing = new List<string>();
            foreach (var fi in typeof(Config).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                if ((fi.FieldType.IsPrimitive || fi.FieldType == typeof(string)) && !fi.IsInitOnly && !named.Contains(fi.Name)) missing.Add(fi.Name);
            var badField = new List<string>();
            foreach (string n in named) if (typeof(Config).GetField(n) == null) badField.Add(n);
            bool pagesOk = Array.TrueForAll(Panel.Settings, sd => Array.IndexOf(Panel.Pages, sd.Page.Split(':')[0]) >= 0 && (!sd.Page.StartsWith("wid:") || Widget.Get(sd.Page.Substring(4)) != null));
            Check(missing.Count == 0 && badField.Count == 0 && pagesOk, "Settings registry covers every Config setting, names only real fields and real pages" + (missing.Count + badField.Count > 0 ? " (missing: " + string.Join(",", missing) + "; unknown: " + string.Join(",", badField) + ")" : ""));
            var moreHit = panel.SearchSettings("fft").Find(h => h.Key == "vizn");
            Check(moreHit.Adv && moreHit.Page == "viz", "Search: a 'More' setting is found and marked");
            Check(Array.TrueForAll(new[] { "style", "pal", "zoom", "titles", "glow" }, k => Array.Exists(Panel.Settings, sd => sd.Key == k && sd.Page == "widlook")) && panel.SearchSettings("айфон").Exists(h => h.Key == "style") && panel.SearchSettings("шарінган").Exists(h => h.Page == "wall:eyes"),
                "Search: how the widgets look is found on the page of the widgets, the eyes on their own part");
            Check(string.Join(",", Array.ConvertAll(Widget.All, w => w.Key)).StartsWith("clock,face,now,pc,bat,wx,note,") && Widget.All.Length == 15, "Widgets: the ones people want most come first");
            Check(Weather.Hour(15, false) == "15:00" && Weather.Hour(0, false) == "00:00" && Weather.Hour(15, true) == "3pm" && Weather.Hour(0, true) == "12am", "Weather: an hour is written as 15:00 or 3pm, not as a bare number that looks like a date");
            Check(string.Join("|", Prog.Left(new DateTime(2026, 12, 26, 13, 10, 0), false)) == "ще 10 год|ще 1 день|ще 5 днів|ще 5 днів" && string.Join("|", Prog.Left(new DateTime(2026, 12, 31, 23, 20, 0), true)) == "40 min left|3 days left|last day|last day" && Prog.Left(new DateTime(2028, 1, 1), false)[3] == "ще 365 днів" && Prog.Left(new DateTime(2026, 5, 9), false)[2] == "ще 22 дні", "Progress: what is left of the day, week, month and year is said in words");
        }

        var keys = new HashSet<string>();
        Check(global::Yamato.Scenes.All.Length == 105 && Array.TrueForAll(global::Yamato.Scenes.All, s =>
            keys.Add(s.Key) && s.Group is "land" or "city" or "space" or "design" or "eyes" or "naruto" or "anime"), "Gallery has 105 unique scene keys with categories");
        int firstEye = Array.FindIndex(global::Yamato.Scenes.All, s => s.Follow);
        Check(Array.TrueForAll(global::Yamato.Scenes.All, s => s.Follow == s.Key.StartsWith("eye") && s.Follow == s.Group is "eyes" or "naruto" or "anime") && global::Yamato.Scenes.All.Length - firstEye == 47
            && Array.FindLastIndex(global::Yamato.Scenes.All, s => !s.Follow) == firstEye - 1, "Only the 47 eyes of code follow the cursor, they stand together at the end of the list");
        {   // a click on the eye: the pupil shrinks at once and opens again; as strong as the user wants it, not at all on other wallpapers
            string scene0 = app.C.Scene; int tap0 = app.C.EyeTap; float Peak(string scene, int strength) { app.C.Scene = scene; app.C.EyeTap = strength; float top = 0; app.Click(mon, 960, 540); for (int i = 0; i < 240; i++) { app.StepEye(.0166f); top = MathF.Max(top, global::Yamato.Scenes.Tap); } return top; }
            float full = Peak("eyesharingan", 100), twice = Peak("eyesharingan", 200), none = Peak("eyesharingan", 0), other = Peak("glass", 100);
            Check(full is > .6f and <= 1f && twice > full * 1.8f && none == 0 && other == 0 && global::Yamato.Scenes.Tap < .02f, $"A click makes the pupil shrink and it opens again ({full:0.00}; {twice:0.00} at 200%)"); app.C.Scene = scene0; app.C.EyeTap = tap0;
            // the button stays down: the pupil stays shut, the iris turns without an end; let go, it comes back to its upright place
            bool still0 = app.C.ReducedMotion; app.C.ReducedMotion = false; app.C.Scene = "eyesharingan"; app.C.EyeTap = 100; p.Pressed = true; app.Click(mon, 960, 540, true); float low = 9, path = 0, was = 0;
            for (int i = 0; i < 600; i++) { app.StepEye(.0166f); if (i > 30) low = MathF.Min(low, global::Yamato.Scenes.Tap); path += (global::Yamato.Scenes.Turn - was + MathF.Tau * 1.5f) % MathF.Tau - MathF.PI; was = global::Yamato.Scenes.Turn; }
            p.Pressed = false; for (int i = 0; i < 480; i++) app.StepEye(.0166f);
            Check(low > .6f && path > MathF.Tau * 5 && global::Yamato.Scenes.Turn == 0 && global::Yamato.Scenes.Tap < .02f, $"A held button keeps the pupil shut ({low:0.00}) and turns the iris ({path / MathF.Tau:0.0} times in 10 s); let go, both come back");
            app.C.ReducedMotion = true; p.Pressed = true; app.Click(mon, 960, 540, true); for (int i = 0; i < 120; i++) app.StepEye(.0166f); bool calm = global::Yamato.Scenes.Turn == 0 && global::Yamato.Scenes.Tap > .5f; p.Pressed = false; for (int i = 0; i < 300; i++) app.StepEye(.0166f);
            Check(calm, "With reduced motion a held button shuts the pupil and turns nothing"); app.C.ReducedMotion = still0; app.C.Scene = scene0; app.C.EyeTap = tap0;
        }
        var faces = new HashSet<int>(Clock.LookOrder);
        Check(faces.Count == 20 && Clock.LookEn.Length == faces.Count && Clock.LookUa.Length == faces.Count &&
              Array.TrueForAll(Clock.LookOrder, i => i >= 0 && i < faces.Count), "20 localized clock designs with distinct IDs");
        Check(panel.SearchSettings("пресет").Exists(h => h.Page == "presets"), "Search opens Presets directly");
        Check(panel.SearchSettings("Кіото").Exists(h => h.Key == "kyoto") && panel.SearchSettings("Orbit").Exists(h => h.Key == "orbit")
            && new HashSet<string>(Panel.Featured).Count == Profiles.Sets.Length
            && Array.TrueForAll(Profiles.Sets, item => Array.IndexOf(Panel.Featured, item.Id) >= 0), "Every preset is in the gallery and searchable in both languages");
        var compositions = new HashSet<string>();
        bool validLayouts = true;
        foreach (var (w, h, scale) in new[] { (1920,1080,1f), (1366,768,1f), (1920,1080,1.5f),
            (1920,1080,2f), (1080,1920,1f), (3440,1440,1f), (1280,720,1.5f) })
        foreach (float zoom in new[] { 1f, .8f, 1.25f })
        {
            Desk.Zoom = zoom;
            var grid = Desk.GridOf(new View { W = w, H = h, WW = w, WH = h-48, Scale = scale, Main = true });
            foreach (var s in Profiles.Sets)
            {
                var places = Desk.Compose(grid, s.Wid);
                if (w==1920 && scale==1 && zoom==1)
                    compositions.Add(string.Join("|",places.ConvertAll(p => $"{p.X},{p.Y},{p.W},{p.H}")));
                if (places.Count != s.Wid.Length || !faces.Contains(s.Clock)) validLayouts = false;
                foreach (Place a in places)
                {
                    if (a.X<0 || a.Y<0 || a.X+a.W*Desk.K>grid.Sx || a.Y+a.H*Desk.K>grid.Sy
                        || !Array.Exists(Widget.Get(a.Key).Sizes, z => z == (a.W,a.H))) validLayouts = false;
                    if (places.Exists(b => a != b && a.X < b.X+b.W*Desk.K && b.X < a.X+a.W*Desk.K
                        && a.Y < b.Y+b.H*Desk.K && b.Y < a.Y+a.H*Desk.K)) validLayouts = false;
                }
            }
        }
        Desk.Zoom = 1;
        Check(validLayouts && compositions.Count == Profiles.Sets.Length, $"{compositions.Count} geometrically distinct layouts of {Profiles.Sets.Length}, {Profiles.Sets.Length * 21} size/DPI/zoom combinations fit with no overlap");
        panel.ApplyPreset(2);
        Check(desk.PositionClock(8,2,1) && app.C.Places[0].X == Desk.GridOf(mon).Sx - 8 &&
            app.C.Places[0].Y == Desk.GridOf(mon).Sy - 4, "Clock snaps to bottom right and changes size");
        app.C.Places[0].Pinned = true;
        Check(!desk.PositionClock(0), "Locked clocks cannot be shifted");
        desk.ForgetUndo();

        // 3. ApplyPreset(0..3)
        panel.ApplyPreset(0);
        Check(app.C.Scene == "glass" && app.C.Style == 0 && app.C.Dim == 0 && app.C.Places.Count == 5 && app.C.Places.Exists(x => x.Key == "wx"), "ApplyPreset(0) sets Balance layout (5 widgets)");
        panel.ApplyPreset(1);
        Check(app.C.Scene == "aurora" && app.C.Dim == 15 && app.C.Palette == "mono" && app.C.Places.Count == 5 && app.C.Places.Exists(x => x.Key == "tasks"), "ApplyPreset(1) sets Productivity layout (5 widgets)");
        panel.ApplyPreset(2);
        Check(app.C.Scene == "ridges" && app.C.Places.Count == 1 && app.C.Places[0].Key == "clock" && app.C.Places[0].H == 2, "ApplyPreset(2) sets Minimal layout (a big clock only)");
        panel.ApplyPreset(3);
        Check(app.C.Scene == "synth" && app.C.PcDetail == 2 && app.C.Places.Exists(x => x.Key == "pc" && x.W == 3 && x.H == 2), "ApplyPreset(3) sets Gaming + Monitor layout (PC 3x2 + Detail=2)");

        {   // a look at the desktop: the settings become a small bar at the top and come back on the same page
            p.Windows = true; panel.Show("clock"); int full = panel.View?.W ?? 0; panel.Shrink(true); panel.Tick(); bool bar = full > 0 && panel.Small && panel.View != null && panel.View.W < full / 2 && panel.View.H < 90 && panel.View.Y < mon.WY + 40 && !panel.Moving;
            panel.Input(new Ui(app), Ev.Key, 0, 0, 6); panel.Tick(); bool back = !panel.Small && panel.View != null && panel.View.W == full && panel.Page == "clock";
            panel.Shrink(true); panel.Tick(); panel.Show("wid"); bool other = !panel.Small && panel.View != null && panel.View.W == full && panel.Page == "wid"; panel.Shrink(true); panel.Tick(); panel.Close(); bool done = !panel.Small && panel.View == null; panel.Tick(); done &= panel.View == null; p.Windows = false;
            Check(bar && back && other && done, $"Settings: the look at the desktop is a small bar ({bar}), Esc brings the same page back ({back}), another page opens big ({other}), Done closes ({done})");
        }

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
        Prof orig = desk.Prof.ApplySet("focus");
        orig.Apps.Add(("code.exe", "VS Code"));
        Prof copy = desk.Prof.Duplicate(orig);
        copy.Places.Clear();
        Check(copy != null && copy.Id != orig.Id && orig.Style == 0 && copy.Style == 0 && orig.Places.Count > 0 && copy.Apps.Count == 1 && copy.Name.Contains("(копія)"), "Profiles.Duplicate performs independent Graphite deep copy");
        desk.Prof.Go(copy);
        Check(desk.Prof.History.Count >= 2 && desk.Prof.History[0].ProfileName == copy.Name && !desk.Prof.History[0].Auto, "Profiles.Go records SwitchEvent into History");

        // 7b. a profile keeps the clock look, widget size, spectrum and names: switching away and back brings them back
        app.C.ClockLook = 4; app.C.Zoom = 115; app.C.VizStyle = 3; app.C.Titles = true;
        desk.Prof.Go(orig);
        app.C.ClockLook = 1; app.C.Zoom = 90; app.C.VizStyle = 0; app.C.Titles = false;
        desk.Prof.Go(copy);
        Check(app.C.ClockLook == 4 && app.C.Zoom == 115 && app.C.VizStyle == 3 && app.C.Titles, "Profiles keep clock look, zoom, spectrum and titles");

        // 7c. the ready sets: applying one keeps the desktop of now as a set, applying it again switches to the same set, Undo brings everything back
        {
            app.C.Profs.Clear(); app.C.ProfCur = app.C.ProfBack = ""; panel.ApplyPreset(0); int w0 = app.C.Places.Count; string sc0 = app.C.Scene;
            Prof mu = desk.Prof.ApplySet("music");
            bool made = mu != null && app.C.Profs.Count == 2 && app.C.ProfCur == mu.Id && app.C.Scene == "waves" && app.C.Places.Exists(x => x.Key == "now" && x.W == 2 && x.H == 2) && desk.CanUndo;
            Prof again = desk.Prof.ApplySet("music");
            bool same = again == mu && app.C.Profs.Count == 2;
            desk.UndoLast();
            Check(made && same && app.C.Profs.Count == 0 && app.C.ProfCur == "" && app.C.Scene == sc0 && app.C.Places.Count == w0 && !desk.CanUndo, "Sets: applied as their own set, the desktop of now kept, Undo restores it");
            bool ids = true; foreach (var s in Profiles.Sets) if (Profiles.SetOf(s.Id) != s || Array.Exists(s.Wid, x => Widget.Get(x.k) == null) || global::Yamato.Scenes.Find(s.Scene).Key != s.Scene) ids = false;
            Check(ids && Profiles.Sets.Length == 34, "Sets: 34 sets, every widget and scene exists");
            Check(Array.IndexOf(Panel.Featured, "sharingan") == 0 && desk.Prof.QuickItems().Exists(q => q.TplId == "sharingan") && new HashSet<string>(Array.ConvertAll(Profiles.Sets, s => s.Scene)).Count >= 33 && new HashSet<string>(Array.ConvertAll(Profiles.Sets, s => s.Ua)).Count == 34, "Sets: names of their own, hardly a wallpaper twice, the strongest stand first");
            Prof cd = desk.Prof.ApplySet("code"); bool codeOn = app.C.Style == Look.Code && app.C.Scene == "eye" && app.C.ClockLook == 18 && cd.Style == Look.Code && desk.Prof.Matches(Profiles.SetOf("code"), cd);
            desk.Prof.Go(app.C.Profs[0]); bool codeOff = app.C.Style == 0; desk.Prof.Go(cd); bool codeBack = app.C.Style == Look.Code && desk.Prof.Duplicate(cd).Style == Look.Code; desk.Prof.Go(app.C.Profs[0]);
            Check(codeOn && codeOff && codeBack, "Sets: the Code preset brings its style, the desktop before it keeps its own"); app.C.Profs.RemoveRange(1, app.C.Profs.Count - 1); desk.ForgetUndo();
            Prof mset = desk.Prof.ApplySet("monitor"); desk.Prof.Go(app.C.Profs[0]); int n0 = app.C.Profs.Count;
            desk.Prof.Remove(mset); bool gone = app.C.Profs.Count == n0 - 1; desk.UndoLast();
            Place first = app.C.Places[0]; string fk = first.Key; desk.Remove(first); bool rm = !app.C.Places.Exists(x => x.Key == fk); desk.UndoLast();
            Check(gone && app.C.Profs.Exists(x => x.Id == mset.Id) && rm && app.C.Places.Exists(x => x.Key == fk), "Undo: a deleted set and a removed widget come back");
            app.C.Profs.Clear(); app.C.ProfCur = app.C.ProfBack = "";
        }

        {
            var original = Profiles.SetOf("kyoto");
            Prof custom = desk.Prof.ApplyOriginal(original);
            app.C.ClockLook = 17;
            Prof again = desk.Prof.ApplyOriginal(original);
            Check(custom.Id != again.Id && custom.ClockLook == 17 && custom.Tp == "" && app.C.ClockLook == 11
                && desk.Prof.ApplyOriginal(original) == again, "Gallery restores original once, keeping customized copy");
            desk.UndoLast();
            Check(app.C.ClockLook == 17 && desk.Prof.Cur?.Tp == "kyoto", "Undo recovers customized layout and association");
            app.C.Profs.Clear(); app.C.ProfCur = app.C.ProfBack = "";
            desk.ForgetUndo();
        }
        var night = new Prof { Id = "n", Name = "Night", Trigger = 1, Days = 1, StartHour = 22, EndHour = 7 };
        var friday = new DateTime(2026, 12, 18, 22, 0, 0);
        Check(Profiles.Scheduled(night, friday) && Profiles.Scheduled(night, friday.AddHours(8))
            && !Profiles.Scheduled(night, friday.AddHours(9)) && !Profiles.Scheduled(night, friday.AddDays(1)),
            "Schedule handles Friday night through Saturday and an exclusive end time");
        app.C.Profs.Add(night);
        var music = new Prof { Id = "m", Name = "Media", Trigger = 6, Priority = 2 };
        app.C.Profs.Add(music); desk.Data.Playing = true;
        Check(desk.Prof.Match("", friday).target == music, "Higher priority wins across workspace triggers");
        desk.Data.Playing = false;
        Check(desk.Prof.Match("", friday).target == night, "Lower priority resumes when the stronger condition ends");
        Check(desk.Prof.QuickItems().Count == 5 && desk.Prof.QuickItems(int.MaxValue).Exists(item => item.TplId == "monitor"),
            "Compact panel is bounded and the palette includes all templates");
        app.C.Profs.Clear();
        var screen = app.Views[0];
        app.Battery = app.Game = false; app.C.SetPower(0);
        app.C.SaverFps = 45; app.C.SaverLite = true;
        app.ToggleSaver();
        Check(app.Lite && app.EffectiveFps(screen, true) == 45 && app.C.Fps == 240 && !app.C.LiteGlass,
            "Saver limits desktop animation without altering profile graphics");
        app.C.SetPower(1); app.ToggleSaver();
        Check(!app.Lite && app.EffectiveFps(screen, false) == 60, "Leaving saver respects changes made to the base mode");
        app.C.Places.Clear();
        var pin = new Place { Key = "pc", Pinned = true, W = 1, H = 1 };
        app.C.Places.Add(pin); desk.Resize(pin, 2, 2);
        Check(pin.W == 1 && desk.DuplicateWidget(pin) && app.C.Places.Count == 2 &&
            !app.C.Places[1].Pinned && (app.C.Places[1].X != pin.X || app.C.Places[1].Y != pin.Y),
            "Position lock prevents resize and a duplicate occupies another slot");
        desk.UndoLast(); bool undone = app.C.Places.Count == 1;
        desk.RedoLast();
        Check(undone && app.C.Places.Count == 2, "Undo and redo restore independent layouts");
        Check(Calc.Eval(Calc.Nice(1e-11) + "*2") == 2e-11 && double.IsNaN(Calc.Eval("(2+3")),
            "Scientific notation round-trips and broken expressions are rejected");

        // 7d. the lists without a window: where a new task goes, the shown order, a move, the AIs, the reminders of one day
        {
            Config lc = new(); foreach (string w in new[] { "c", "b", "a" }) Tasks.Add(lc, w); lc.Tasks[1].Done = true; string L(bool onDesk) => string.Join("", Tasks.Order(lc, onDesk).ConvertAll(i => lc.Tasks[i].T));
            bool order = L(true) == "acb" && (lc.TaskDone = 1) == 1 && L(true) == "abc" && (lc.TaskDone = 2) == 2 && L(true) == "ac" && L(false) == "acb"; lc.TaskLast = true; Tasks.Add(lc, " d "); order &= lc.Tasks[3].T == "d"; lc.TaskDone = 0; Tasks.Move(lc, 0, 2); order &= L(false) == "cdab"; Tasks.Move(lc, 2, 0); order &= L(false) == "acdb";
            var al = new List<Ai> { new() { Id = "gpt" }, new() { Id = "claude" }, new() { Id = "gpt", Hours = 168 } }; Ai.Move(al, 1, 0); bool ais = string.Join(",", al.ConvertAll(a => a.Key)) == "claude-5,gpt-5,gpt-168";
            foreach (var (w, dd) in new[] { ("x", "2027-01-02"), ("y", "2027-01-01"), ("z", "2027-01-02"), ("n", "") }) lc.Rems.Add(new Rem { T = w, D = dd }); string R() => string.Join("", Rems.Order(lc).ConvertAll(r => r.T)); bool days = R() == "yxzn"; Rems.Move(lc, 1, 2); days &= R() == "yzxn";
            string cut = ""; bool gone = true; for (int m = 1; m <= 12; m++) { cut += Rems.When(false, "2031-" + m.ToString("00") + "-15", out bool late)[3..]; gone &= !late; } days &= gone && cut == "січ.лют.бер.квіт.трав.черв.лип.серп.вер.жовт.лист.груд.";
            Check(order && ais && days, $"Lists: new tasks, the order with the done ones, moves of tasks, AIs and reminders ({order}, {ais}, {days})");
        }
        {   // 7e. a new version: said once by the system, kept as a plate until the answer, never asked for in tests or when it is switched off
            app.C.Onboarded = true; app.C.UpdateCheck = true; app.C.UpdateSeen = app.C.UpdateTold = ""; p.Notices = 0; var job = panel.Upd; Updates.Release Ver(int n) => new() { Tag = "v" + n + ".0.0", Ver = new Version(n, 0, 0) };
            desk.WatchNews(); bool quiet = desk.News == null && job.New == null && !desk.NewsAsk && p.Notices == 0; job.Take(new Updates.Release { Tag = "v" + AppInfo.Full, Ver = Updates.Local }); desk.WatchNews(); quiet &= desk.News == null && job.Stage == 2 && p.Notices == 0;
            p.Full = true; job.Take(Ver(90)); desk.WatchNews(); bool said = desk.News?.Tag == "v90.0.0" && p.Notices == 0; p.Full = false; desk.WatchNews(); desk.WatchNews(); said &= p.Notices == 1; app.C.UpdateCheck = false; said &= desk.News == null && job.New != null; app.C.UpdateCheck = true;
            desk.NewsSeen(false); desk.WatchNews(); bool later = desk.News == null && job.New != null && p.Notices == 1; job.Take(Ver(91)); desk.WatchNews(); later &= desk.News?.Tag == "v91.0.0" && p.Notices == 2; desk.Command("news"); later &= desk.News == null && panel.Page == "sys" && job.Stage == 3;
            app.NoSave = false; bool asks = desk.NewsAsk; app.SafeMode = true; asks &= !desk.NewsAsk; app.SafeMode = false; app.C.UpdateCheck = false; asks &= !desk.NewsAsk; app.C.UpdateCheck = true; app.NoSave = true;
            job.Setup = "new.exe"; job.Stage = 5; p.SetupOpens = false; panel.UpdateStep(); bool closes = !p.Quit && job.Stage == 9 && job.New != null && p.Setup == "new.exe"; job.Stage = 5; p.SetupOpens = true; panel.UpdateStep(); closes &= p.Quit; p.Quit = false;
            Check(closes, "New version: Yamato closes itself for the installer, and stays when the installer did not open");
            Check(quiet && said && later && asks, $"New version: quiet when there is none ({quiet}), said once and not over a game ({said}), Later lasts until the next one ({later}), the switch and the safe mode stop the questions ({asks})");
            job.Found = null; job.Setup = null; job.Stage = 0; app.C.UpdateSeen = app.C.UpdateTold = "";
        }

        // 8. Config.ResetDefaults preserves personal Tasks/Rems/Note and restores safe v5 defaults
        app.C.Tasks.Clear(); app.C.Tasks.Add(new Todo { T = "Keep task" });
        app.C.Rems.Add(new Rem { T = "Keep rem", D = "2026-12-10" });
        app.C.Note = "Keep note";
        app.C.WinKeyOptIn = true; app.C.AltSpaceOptIn = true; app.C.CornerTrigger = true; app.C.IpGeoConsent = true;
        app.C.ResetDefaults();
        Check(!app.C.WinKeyOptIn && !app.C.AltSpaceOptIn && !app.C.CornerTrigger && !app.C.IpGeoConsent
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

        // 3b. Sharpness of the wallpaper: the real log of 18.12.2026 went from 1.00 to 0.40 while the time stayed at 4.4 ms
        {
            (float q, int pace, double blurred, int changes) Watch(Func<float, float> cost, int fps, double seconds, View on = null)
            {
                View w = on ?? new View { Frames = 100 }; double t = w.QAt, end = t + seconds, blur = 0; int n = 0;
                while (t < end) { double step = 8.0 / App.Pace(fps, w.Skip); t += step; if (w.Q < .99f) blur += step; if (App.Judge(w, cost(w.Q), fps, t, out _)) n++; }
                return (w.Q, App.Pace(fps, w.Skip), blur / seconds, n);
            }
            Check(App.Pace(180, 1) == 180 && App.Pace(180, 3) == 60 && App.Pace(180, 9) == 60 && App.Pace(144, 5) == 72 && App.Pace(60, 4) == 60 && App.Pace(30, 4) == 30 && App.Pace(0, 2) == 0, "Scene pace: whole parts of the refresh rate, never below ~60");
            var logged = Watch(q => 4.4f, 180, 600);
            Check(logged.q == 1 && logged.pace == 60 && logged.changes == 1, $"Sharpness: the logged case stays sharp (Q {logged.q:0.00}, {logged.pace} FPS)");
            var busy = Watch(q => 9f, 180, 1800);
            Check(busy.q >= .99f && busy.blurred < .02, $"Sharpness: a game that slows the card does not blur the wallpaper ({busy.blurred:P1} of 30 minutes in trials)");
            var heavyView = new View { Frames = 100 }; var heavy = Watch(q => 14f * q * q, 144, 300, heavyView); var calm = Watch(q => 14f * q * q, 144, 600, heavyView);
            Check(heavy.pace == 72 && heavy.q > .45f && heavy.q < .65f && calm.changes == 0, $"Sharpness: a scene that is really heavy settles (Q {heavy.q:0.00}, {heavy.pace} FPS) and does not twitch");
            var light = Watch(q => 1f * q * q, 144, 600, heavyView);
            Check(light.q == 1 && light.pace == 144, "Sharpness: it comes back when the card has time again");
            var easy = Watch(q => 1.3f, 180, 300); var saving = Watch(q => 6f, 30, 300);
            Check(easy.q == 1 && easy.pace == 180 && easy.changes == 0 && saving.q == 1 && saving.pace == 30, "Sharpness: light scenes keep the full refresh rate, a limit of 30 stays 30");
        }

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
        app.C.Tasks.Add(new Todo { T = "SECRET_TASK_99" });
        app.C.Rems.Add(new Rem { T = "SECRET_REM_77", D = "2026-12-10" });
        app.C.WCity = "SECRET_CITY_KYIV";
        app.C.Own = @"C:\Users\secret\Pictures\SECRET_PHOTO.png";
        app.C.Scene = "own";
        app.C.Profs.Add(new Prof { Id = "sx", Name = "SECRET_APP" }); app.C.Profs[^1].Apps.Add(("secret_exe.exe", "SECRET_EXE"));        string snap = Diagnostics.BuildSnapshot(app);
        Check(snap.Contains("Yamato Desktop " + AppInfo.Full) &&snap.Contains("Scene: <custom>")
            && !snap.Contains("SECRET_NOTE_42") && !snap.Contains("SECRET_TASK_99")
            && !snap.Contains("SECRET_REM_77") && !snap.Contains("SECRET_CITY_KYIV")
            && !snap.Contains("SECRET_PHOTO") && !snap.Contains("SECRET_APP") && !snap.Contains("SECRET_EXE"),
            "Diagnostics.BuildSnapshot excludes notes, tasks, reminders, city, media paths, profile names and programs");
        app.C.Scene = "glass"; app.C.Own = ""; app.C.Profs.RemoveAll(x => x.Id == "sx");

        app.C.Scene = "user:privateproject";
        string filtered = Diagnostics.BuildSnapshot(app, new IOException(@"D:\private\photo.jpg", new Exception("/mnt/secret/foo")));
        Check(!filtered.Contains("privateproject") && !filtered.Contains("photo.jpg") && !filtered.Contains("secret/foo"), "Diagnostic and crash reports omit scene names and arbitrary exception content");
        app.C.Scene = "glass";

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
        const string here = @"D:\Yamato\YamatoCore.exe", gone = "\"C:\\Old folder\\YamatoCore.exe\" --hidden"; bool There(string f) => f == here;
        bool autoOk = Win.RunTarget(gone) == @"C:\Old folder\YamatoCore.exe" && Win.RunTarget(here + " -x") == here && Win.RunTarget("") == "" && Win.RunTarget(null) == ""
            && Win.AutostartLost(gone, here, @"C:\Temp\", There) && !Win.AutostartLost("\"" + here + "\"", @"E:\other.exe", @"C:\Temp\", There)
            && !Win.AutostartLost(null, here, @"C:\Temp\", There) && !Win.AutostartLost(gone, @"C:\Temp\YamatoCore.exe", @"C:\Temp\", There);
#pragma warning restore CA1416
        Check(hkOk, "Win.ParseHotkey validates modifiers and virtual keys accurately");
        Check(autoOk, "Autostart: a line to a program that is gone is repaired; a working one, a switched off one and temp copies are left alone");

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

        // 12. Updates (offline): tags, the GitHub answer, foreign links and pre-releases refused, SHA256SUMS lines, the file hash
        bool tags = Updates.ParseTag("v2.1.0") == new Version(2, 1, 0) && Updates.ParseTag("2.2") == new Version(2, 2, 0) && Updates.ParseTag("v3.0.1-rc1") == new Version(3, 0, 1)
            && Updates.ParseTag("latest") == null && Updates.ParseTag("") == null && Updates.Local == Updates.ParseTag(AppInfo.Full) && Updates.ParseTag("v9.0.0") > Updates.Local;
        string dl = "https://github.com/" + Updates.Repo + "/releases/download/v2.2.0/";
        string relJson = "{\"tag_name\":\"v2.2.0\",\"draft\":false,\"prerelease\":false,\"html_url\":\"https://github.com/" + Updates.Repo + "/releases/tag/v2.2.0\",\"assets\":["
            + "{\"name\":\"YamatoDesktop-2.2-Setup.exe\",\"browser_download_url\":\"" + dl + "YamatoDesktop-2.2-Setup.exe\"},"
            + "{\"name\":\"SHA256SUMS.txt\",\"browser_download_url\":\"https://evil.example/SHA256SUMS.txt\"}]}";
        var rel = Updates.Parse(relJson);
        bool parsed = rel != null && rel.Tag == "v2.2.0" && rel.Ver == new Version(2, 2, 0) && rel.SetupName == "YamatoDesktop-2.2-Setup.exe" && rel.SetupUrl == dl + "YamatoDesktop-2.2-Setup.exe"
            && rel.SumsUrl == null && rel.Page.EndsWith("/releases/tag/v2.2.0")
            && Updates.Parse(relJson.Replace("\"prerelease\":false", "\"prerelease\":true")) == null && Updates.Parse("{broken") == null && Updates.Parse("[]") == null;
        string h1 = new string('a', 64), h2 = new string('B', 64);
        string sums = h1 + "  YamatoCore.exe\r\n" + h2 + " *YamatoDesktop-2.2-Setup.exe\n" + "xyz  bad.txt\n";
        bool sumsOk = Updates.HashFor(sums, "YamatoCore.exe") == h1 && Updates.HashFor(sums, "YamatoDesktop-2.2-Setup.exe") == h2.ToLowerInvariant() && Updates.HashFor(sums, "bad.txt") == null && Updates.HashFor(sums, "missing.exe") == null;
        string hf = Path.Combine(Path.GetTempPath(), "yamato-upd-" + Guid.NewGuid().ToString("N") + ".bin");
        File.WriteAllText(hf, "abc"); bool hashOk = Updates.Sha256(hf) == "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"; File.Delete(hf);
        Check(tags && parsed && sumsOk && hashOk, "Updates: tags, GitHub answer (foreign links / pre-releases refused), SHA256SUMS lines, SHA-256");

        Console.WriteLine(bad == 0 ? "OK" : bad + " FAILED");
        return bad;
    }
}
