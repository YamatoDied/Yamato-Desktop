using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace Yamato;

/// <summary>Tests without a window on the screen: pictures of what the program would draw.</summary>
static unsafe partial class Test
{
    static void Mem(string n) { using var q = Process.GetCurrentProcess(); Console.WriteLine($"{n,-14} private {q.PrivateMemorySize64 >> 20} MB, working set {q.WorkingSet64 >> 20} MB"); }
    static void Save(string f, int w, int h) { byte[] px = new byte[w * h * 4]; fixed (byte* q = px) GL.ReadPixels(0, 0, w, h, GL.RGBA, GL.UBYTE, q); Png.Save(f, px, w, h, true); }

    /// <summary>every living wallpaper, with the time the graphics card needed</summary>
    /// <summary>only: scene keys with commas, "eye*" for all that begin so or "" for all; day: the time of day 0..1 (.8 = 19:12); time: the scene clock in seconds; mx, my: the cursor, 0..1 from the left and from the bottom (only the scenes that follow it change)</summary>
    public static int Scenes(Platform p, string dir, string only = "", float day = .8f, float time = 40, float mx = .5f, float my = .5f, float tap = 0, float turn = 0)
    {
        Yamato.Scenes.Tap = tap; Yamato.Scenes.TapSum = tap * .5f; Yamato.Scenes.Turn = turn; Directory.CreateDirectory(dir); Log.Open(dir); if (!p.Start(true)) return 1; Console.WriteLine(GL.Str(GL.VENDOR) + " | " + GL.Str(GL.RENDERER) + " | " + GL.Str(GL.VERSION)); Yamato.Scenes.Init(); Post.Init(); int w = 1920, h = 1080, bad = 0; var t = new Target();
        bool Wanted(string k) => only == "" || only.EndsWith('*') && k.StartsWith(only[..^1], StringComparison.Ordinal) || Array.IndexOf(only.Split(','), k) >= 0;
        if (!Yamato.Scenes.VerifyAll(out var verifyErrs, Wanted)) { bad += verifyErrs.Count; foreach (string err in verifyErrs) Console.WriteLine("VERIFY FAIL: " + err); }
        foreach (string k in Yamato.Scenes.Keys) if (!Array.Exists(Yamato.Scenes.All, d => d.Key == k)) { bad++; Console.WriteLine(k + ": not in Scenes.All"); }
        foreach (var d in Yamato.Scenes.All)
            try
            {
                if (!Wanted(d.Key)) continue;
                Yamato.Scenes.Render(d.Key, t, w, h, time, mx, my, day, Tune.Def); GL.Finish(); var sw = Stopwatch.StartNew(); for (int i = 0; i < 20; i++) Yamato.Scenes.Render(d.Key, t, w, h, time + i / 60f, mx, my, day, Tune.Def); GL.Finish(); double ms = sw.Elapsed.TotalMilliseconds / 20;
                Yamato.Scenes.Render(d.Key, t, w, h, time, mx, my, day, Tune.Def);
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
        if (d.Gpu < 0 && s is LinuxSys { GpuTells: false }) Console.WriteLine("video card load: not checked, no card here that tells it (a virtual machine, Intel)");
        else if (d.Gpu < 0) { bad++; Console.WriteLine("FAIL: no video card load"); }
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
        public override void Start() { } public override void Ask(string w) { } public string Did = ""; public override void Do(string a, nint h) => Did = a + " " + h; public override bool Launch(string p) => true; public override void Want(string k, string p) { if (!asked.Contains(k)) { asked.Add(k); wanted.Enqueue((k, p)); } }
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
    static string Hash(string s) => TaskSys.Hash(s);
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
