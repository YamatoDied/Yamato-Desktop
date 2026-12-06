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
        Directory.CreateDirectory(dir); if (!p.Start(true)) return 1; Console.WriteLine(GL.Str(GL.VENDOR) + " | " + GL.Str(GL.RENDERER) + " | " + GL.Str(GL.VERSION)); Yamato.Scenes.Init(); Post.Init(); int w = 1920, h = 1080, bad = 0; var t = new Target();
        foreach (string k in Yamato.Scenes.Keys) if (!Array.Exists(Yamato.Scenes.All, d => d.Key == k)) { bad++; Console.WriteLine(k + ": in gl2.js, but not in the list"); }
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
    public static int SysInfo(Platform p)
    {
        int bad = 0; var th = new System.Threading.Thread(() => bad = SysRun(p)) { Name = "data" }; th.Start(); th.Join(); return bad;   // like the program: its own thread (COM: many threads), not the window thread
    }
    static int SysRun(Platform p)
    {
        var d = new Data(new App(p)); Sys s = OperatingSystem.IsWindows() ? new WinSys() : new LinuxSys(); int bad = 0; var sw = Stopwatch.StartNew(); s.Begin();
        for (int i = 0; i < 5; i++) { if (i > 0) System.Threading.Thread.Sleep(1000); s.Load(d); }   // the data thread asks once a second; the rate counters need two looks
        Console.WriteLine($"load: cpu {d.Cpu:P0}, video {d.Gpu:P0}, memory {d.RamGb:0.0} / {d.RamAll:0} GB, disk {d.DiskGb:0} / {d.DiskAll:0} GB, cpu {d.CpuT}°, video {d.GpuT}° (0 = the system does not tell / the card sleeps)");
        if (d.Cpu < 0 || d.RamAll <= 0 || d.DiskAll <= 0) { bad++; Console.WriteLine("FAIL: no load"); }
        if (d.Gpu < 0) { bad++; Console.WriteLine("FAIL: no video card load"); }
        for (int i = 0; i < 2; i++) { sw.Restart(); s.Media(d); Console.WriteLine($"player {sw.ElapsedMilliseconds} ms: playing {d.Playing}, title {d.Title.Length} letters, {d.Pos:0} of {d.Len:0} s"); }
        if (sw.ElapsedMilliseconds > 300) { bad++; Console.WriteLine("FAIL: the player answers slowly"); }
        sw.Restart(); var b = s.Batteries(); Console.WriteLine($"batteries {sw.ElapsedMilliseconds} ms: " + (b.Count == 0 ? "none" : string.Join(", ", b.ConvertAll(x => $"{x.Icon} {x.P}%{(x.Ch ? " charging" : "")}"))));
        sw.Restart(); var at = Wx.Locate(); if (!double.IsNaN(at.lat)) { try { var w = Wx.Fetch(at.lat, at.lon, at.city, false); Console.WriteLine($"weather {sw.ElapsedMilliseconds} ms: {w.T:0}°, code {w.Code}, {w.Hours.Count} hours, {w.Days.Count} days"); if (w.Days.Count < 5 || w.Hours.Count < 5) { bad++; Console.WriteLine("FAIL: short forecast"); } } catch (Exception e) { bad++; Console.WriteLine("FAIL: weather " + e.Message); } } else Console.WriteLine("weather: no place by the IP (offline?)");
        s.Music(true); System.Threading.Thread.Sleep(2500); long ago = s.HeardAgo; Console.WriteLine("sound: " + (ago < 1500 ? "hears what plays" : "silence (nothing plays, or it does not hear)")); s.Music(false);
        sw.Restart(); string[] f = s.Front(); Console.WriteLine($"in front {sw.ElapsedMilliseconds} ms: {(f == null ? "cannot tell" : f[0] == "" ? "the desktop" : f[0] + " (" + f[2] + ")")}, idle {s.Idle()} s, screen kept on {s.ScreenHeld()}");
        if (OperatingSystem.IsWindows() && f == null) { bad++; Console.WriteLine("FAIL: no program in front"); }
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
        Console.WriteLine(bad == 0 ? "OK" : bad + " FAILED"); return bad;
    }

    /// <summary>the whole desktop with widgets in all their sizes and every page of the settings. Settings of the user are read, never written</summary>
    public static int Desktop(Platform p, string dir, string scene)
    {
        Directory.CreateDirectory(dir); Mem("start"); var app = new App(p) { NoSave = true }; if (!app.Start(true)) return 1; Mem("started"); Config c = app.C; c.Scene = scene; c.En = false; var v = new View { Id = "t", W = 1920, H = 1080, WW = 1920, WH = 1080, Main = true, Wnd = 1 }; app.Views.Add(v); Data d = app.Desk.Data;
        d.Title = "Bohemian Rhapsody (Remastered 2011)"; d.Artist = "Queen"; d.Len = 354; d.Pos = 120; d.Playing = false; d.Cpu = .37f; d.Gpu = .62f; d.Ram = .55f; d.RamGb = 8.8; d.RamAll = 16; d.Disk = .7f; d.DiskGb = 350; d.DiskAll = 500; d.CpuT = 63; d.GpuT = 56; for (int i = 0; i < 40; i++) { d.CpuH[i] = .3f + .25f * MathF.Sin(i * .4f); d.GpuH[i] = .5f + .3f * MathF.Cos(i * .23f); }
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
          c.Titles = false; var bats = d.Bats; var wxs = d.Wx; var tasks = new List<string>(c.Tasks); var done = new List<bool>(c.Done); var rems = new List<Rem>(c.Rems);
          d.Bats = new(); d.Wx = null; d.WxFail = true; c.Tasks.Clear(); c.Done.Clear(); c.Rems.Clear();
          c.Places.Clear(); c.Places.AddRange(new[] { new Place { Key = "bat", X = 0, Y = 0 }, new Place { Key = "bat", X = K, Y = 0, W = 2 }, new Place { Key = "tasks", X = 3 * K, Y = 0 }, new Place { Key = "tasks", X = 4 * K, Y = 0, W = 2 }, new Place { Key = "rem", X = 6 * K, Y = 0 }, new Place { Key = "rem", X = 7 * K, Y = 0, W = 2 }, new Place { Key = "wx", X = 0, Y = K }, new Place { Key = "wx", X = K, Y = K, W = 2 }, new Place { Key = "now", X = 3 * K, Y = K, W = 2 } });
          string ti = d.Title; d.Title = ""; app.Desk.Arrange(); app.Desk.TestPose(null, null, null); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "empty.png"), 1920, 1080);
          d.Bats = bats; d.Wx = wxs; d.WxFail = false; c.Tasks.AddRange(tasks); c.Done.AddRange(done); c.Rems.AddRange(rems); d.Title = ti;
          c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[0], o => o.Copy())); app.Desk.Arrange(); Place dr = c.Places.Find(o => o.Key == "pc" && o.W == 1); var g = Desk.GridOf(v);
          dr.X = 4 * K; dr.Y = 3 * K + 0; Place under = c.Places.Find(o => o != dr && o.X == dr.X && o.Y == dr.Y); if (under != null) c.Places.Remove(under);
          app.Desk.TestPose(null, null, dr, g.Px(dr.X) + 20, g.Py(dr.Y) - 14); v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "drag-guides.png"), 1920, 1080);
          app.Desk.TestPose(null, null, null); }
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
                app.Desk.Toggle("tasks"); s1.At = 0;
            }
            app.Desk.Pose(st == 1 ? s1 : s2, st == 2 ? "add" : "", st == 2 ? 700 : 300, 560);
            v.Dirty = true; for (int i = 0; i < 3; i++) { v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); } GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"stack-{st}.png"), 1920, 1080);
            app.Desk.Pose(null, "", 0, 0);
        }
        c.Style = 0;
        // profiles: a ready one is made from the desktop of now, switching back gives the widgets back
        { c.Places.Clear(); c.Places.AddRange(Array.ConvertAll(all[0], o => o.Copy())); int was = c.Places.Count; c.Profs.Clear(); c.ProfCur = c.ProfBack = ""; var pf = app.Desk.Prof;
          Prof g = pf.FromTpl("game"); Ok2(c.Profs.Count == 2 && c.ProfCur == g.Id && c.Style == 3 && c.Scene == "synth" && c.Places.Count == 4, "profile from a template", ref bad);
          pf.Go(c.Profs[0]); Ok2(c.Places.Count == was && c.Style == 0, "profile: back to my desktop", ref bad); pf.FromTpl("work"); pf.Go(c.Profs[0]); g.Apps.Add(("obs64.exe", "OBS Studio")); }
        Mem("desktop"); bad += Shell(app, v, t, dir);
        var q = new View { Id = "panel", W = 1410, H = 960, Scale = 1.5f }; app.Desk.Panel.View = q; t.Fit(q.W, q.H);
        foreach (string s in new[] { "wall", "wid", "wid:wx", "wid:now", "clock", "look", "prof", "dock", "sys", "tasks", "rem", "note" })
        {
            app.Desk.Panel.Test(s); for (int i = 0; i < (s == "wall" || s == "prof" ? 17 : 1); i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); }
            GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "panel-" + s.Replace(':', '-') + ".png"), q.W, q.H);
        }
        app.Desk.Panel.Test("prof", c.Profs[1].Id); for (int i = 0; i < 3; i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); } GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "panel-prof-edit.png"), q.W, q.H);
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
        public override void SetVol(float v) => Vol = v; public override void SetMute(bool m) => Mute = m; public override void UseOut(string id) { } public override void UseLang(int i) => Lang = i; public override void Open(string w) { }
        public override string AddPath(string p, string n) => Hash(p); public override bool Hidden(string w) => false; public override void Hide(string w, bool on) { } public override void Restore() { }
    }
    static int Shell(App app, View v, Target t, string dir)
    {
        Config c = app.C; c.Pins.Clear(); var ft = new FakeTasks(); foreach (TApp a in ft.Apps.GetRange(0, 3)) c.Pins.Add(new Pin { Id = a.Id, Name = a.Name, Path = a.Path }); c.Pins.Add(new Pin { Id = "#f:test", Name = "Folder 1", Kids = ft.Apps.GetRange(3, 3).ConvertAll(a => new Pin { Id = a.Id, Name = a.Name, Path = a.Path }) }); foreach (string s in new[] { "@run", "@add", "@set" }) c.Pins.Add(new Pin { Id = s });
        c.DockOn = c.BarOn = true; c.DockMag = true; c.DockSize = 52;
        float k = v.Scale; var dock = new View { Id = "dock", Kind = "dock", Over = true, Mon = v, Scale = k, W = v.W, H = (int)(560 * k) }; dock.Y = v.H - dock.H;
        var bar = new View { Id = "bar", Kind = "bar", Over = true, Mon = v, Scale = k, W = v.W, H = (int)(572 * k) };
        app.Desk.Shell.Fake(ft, dock, bar); c.Places.Clear(); c.Places.Add(new Place { Key = "clock", X = 6, Y = 2, W = 4 }); app.Desk.Arrange();
        var poses = new (string name, string pop, View pv, string key, float x, float y)[]
        {
            ("idle", "", dock, "", -1, -1), ("hover", "", dock, "", 960, 520), ("prev", "prev", dock, Hash("Google Chrome"), 900, 520), ("menu", "menu", dock, "g:o", 1100, 520),
            ("sound", "snd", bar, "", 1500, 10), ("cal", "cal", bar, "", 1620, 10), ("wall", "wall", bar, "", 160, 10), ("brand", "brand", bar, "", 50, 10), ("apps", "apps", dock, "", -1, -1), ("find", "apps", dock, "te", -1, -1),
            ("calc", "apps", dock, "12*7+15%", -1, -1), ("search", "apps", dock, "му", -1, -1), ("search2", "apps", bar, "ігр", -1, -1),
        };
        Files.Fake(@"C:\Users\u\Music\Мураха - демо.mp3", @"C:\Users\u\Documents\Музей квитки.pdf", @"C:\Users\u\Downloads\ігри-список.txt", @"C:\Users\u\Desktop\Telegram-фото.png");
        foreach (var p in poses)
        {
            app.Desk.Shell.Pose(p.pop, p.pv, p.key, p.x, p.y);
            for (int i = 0; i < 40; i++) { dock.Dirty = bar.Dirty = true; dock.DrawAt = bar.DrawAt = app.Now - .03; app.Desk.Shell.Pose(p.pop == "" ? "" : p.pop, p.pv, p.key, p.x, p.y); app.FrameOver(dock, 0, -1); }   // the icons grow over a few frames
            v.Dirty = true; app.Frame(v, app.Now, true, t.Fb); app.FrameOver(dock, t.Fb, 0, 0); app.FrameOver(bar, t.Fb, 0, v.H - bar.H);
            GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "shell-" + p.name + ".png"), v.W, v.H);
        }
        return 0;
    }
    static string Hash(string s) => TaskSys.Hash(s);
    static void Ok2(bool ok, string what, ref int bad) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) bad++; }
}
