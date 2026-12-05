using System;
using System.Diagnostics;
using System.IO;

namespace Yamato;

/// <summary>Tests without a window on the screen: pictures of what the program would draw.</summary>
static unsafe class Test
{
    static void Mem(string n) { using var q = Process.GetCurrentProcess(); Console.WriteLine($"{n,-14} private {q.PrivateMemorySize64 >> 20} MB, working set {q.WorkingSet64 >> 20} MB"); }
    static void Save(string f, int w, int h) { byte[] px = new byte[w * h * 4]; fixed (byte* q = px) GL.ReadPixels(0, 0, w, h, GL.RGBA, GL.UBYTE, q); Png.Save(f, px, w, h, true); }

    /// <summary>every living wallpaper, with the time the graphics card needed</summary>
    public static int Scenes(Platform p, string dir)
    {
        Directory.CreateDirectory(dir); if (!p.Start(true)) return 1; Console.WriteLine(GL.Str(GL.VENDOR) + " | " + GL.Str(GL.RENDERER) + " | " + GL.Str(GL.VERSION)); Yamato.Scenes.Init(); int w = 1920, h = 1080, bad = 0; var t = new Target(); t.Fit(w, h);
        foreach (string k in Yamato.Scenes.Keys) if (!Array.Exists(Yamato.Scenes.All, d => d.Key == k)) { bad++; Console.WriteLine(k + ": in gl2.js, but not in the list"); }
        foreach (var d in Yamato.Scenes.All)
            try
            {
                t.Use(); Yamato.Scenes.Draw(d.Key, w, h, 40, .5f, .5f, .8f, Tune.Def); GL.Finish(); var sw = Stopwatch.StartNew(); for (int i = 0; i < 20; i++) Yamato.Scenes.Draw(d.Key, w, h, 40 + i, .5f, .5f, .8f, Tune.Def); GL.Finish(); double ms = sw.Elapsed.TotalMilliseconds / 20;
                Save(Path.Combine(dir, d.Key + ".png"), w, h); uint e = GL.GetError(); if (e != 0) bad++; Console.WriteLine($"{d.Key,-10} {ms,6:0.00} ms  error {e}");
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
        s.Music(true); System.Threading.Thread.Sleep(2500); long ago = s.HeardAgo; Console.WriteLine("sound: " + (ago < 1500 ? "hears what plays" : "silence (nothing plays, or it does not hear)")); s.Music(false);
        Console.WriteLine(bad == 0 ? "OK" : bad + " FAILED"); return bad;
    }
    /// <summary>the whole desktop with widgets in all their sizes and every page of the settings. Settings of the user are read, never written</summary>
    public static int Desktop(Platform p, string dir, string scene)
    {
        Directory.CreateDirectory(dir); Mem("start"); var app = new App(p) { NoSave = true }; if (!app.Start(true)) return 1; Mem("started"); Config c = app.C; c.Scene = scene; c.En = false; var v = new View { Id = "t", W = 1920, H = 1080, WW = 1920, WH = 1080, Main = true, Wnd = 1 }; app.Views.Add(v); Data d = app.Desk.Data;
        d.Title = "Bohemian Rhapsody (Remastered 2011)"; d.Artist = "Queen"; d.Len = 354; d.Pos = 120; d.Playing = false; d.Cpu = .37f; d.Gpu = .62f; d.Ram = .55f; d.RamGb = 8.8; d.RamAll = 16; d.Disk = .7f; d.DiskGb = 350; d.DiskAll = 500; d.CpuT = 63; d.GpuT = 56; for (int i = 0; i < 40; i++) { d.CpuH[i] = .3f + .25f * MathF.Sin(i * .4f); d.GpuH[i] = .5f + .3f * MathF.Cos(i * .23f); }
        d.Bats = new() { new Dev { N = "Laptop", Icon = Ico.Laptop, P = 76, Ch = true }, new Dev { N = "OPPO Enco Buds2", Icon = Ico.Phones, P = 60 }, new Dev { N = "MX Master 3S Mouse", Icon = Ico.Mouse, P = 15 }, new Dev { N = "Galaxy Phone", Icon = Ico.Phone, P = 38 } };
        c.Tasks.Clear(); c.Done.Clear(); c.Tasks.AddRange(new[] { "Купити хліб", "Записати кліп для TikTok", "Доробити третій етап", "Подзвонити" }); c.Done.AddRange(new[] { false, false, false, true }); c.Note = "Нативне ядро працює без браузера.\nПеревірити на ноутбуці та другому моніторі.";
        var all = new Place[][]
        {
            new Place[] { new() { Key = "clock", X = 3, Y = 0, W = 4 }, new() { Key = "now", X = 0, Y = 1, W = 2 }, new() { Key = "pc", X = 2, Y = 1, W = 2 }, new() { Key = "cal", X = 4, Y = 1, W = 2 }, new() { Key = "bat", X = 6, Y = 1, W = 2 }, new() { Key = "timer", X = 8, Y = 1, W = 2 }, new() { Key = "tasks", X = 0, Y = 2, W = 2 }, new() { Key = "note", X = 2, Y = 2, W = 2 }, new() { Key = "face", X = 4, Y = 2, W = 2, H = 2 }, new() { Key = "now", X = 6, Y = 2, W = 1 }, new() { Key = "pc", X = 7, Y = 2 }, new() { Key = "cal", X = 8, Y = 2 }, new() { Key = "bat", X = 9, Y = 2 }, new() { Key = "timer", X = 0, Y = 3 }, new() { Key = "tasks", X = 1, Y = 3 }, new() { Key = "note", X = 2, Y = 3 }, new() { Key = "face", X = 3, Y = 3 } },
            new Place[] { new() { Key = "now", X = 0, Y = 0, W = 2, H = 2 }, new() { Key = "pc", X = 2, Y = 0, W = 2, H = 2 }, new() { Key = "cal", X = 4, Y = 0, W = 2, H = 2 }, new() { Key = "bat", X = 6, Y = 0, W = 2, H = 2 }, new() { Key = "tasks", X = 8, Y = 0, W = 2, H = 2 }, new() { Key = "note", X = 0, Y = 2, W = 2, H = 2 }, new() { Key = "clock", X = 3, Y = 3, W = 4, H = 2 } },
        };
        var t = new Target(); int n = 0, bad = 0;
        foreach (var l in all)
        {
            c.Places.Clear(); c.Places.AddRange(l); app.Desk.Arrange(); var g = Desk.GridOf(v);
            foreach (Place o in c.Places) if (o.X < 0 || o.Y < 0 || o.X + o.W > g.Nx || o.Y + o.H > g.Ny) { Console.WriteLine($"{o.Key} outside the grid {g.Nx}x{g.Ny}: {o.X},{o.Y} {o.W}x{o.H}"); bad++; }
            for (int i = 0; i < c.Places.Count; i++) for (int j = i + 1; j < c.Places.Count; j++) { Place a = c.Places[i], b = c.Places[j]; if (a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H) { Console.WriteLine($"{a.Key} lies on {b.Key}"); bad++; } }
            v.Dirty = true; t.Fit(1920, 1080); app.Frame(v, app.Now, true, t.Fb); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, $"desk{n++}.png"), 1920, 1080);
        }
        Mem("desktop"); var q = new View { Id = "panel", W = 1410, H = 960, Scale = 1.5f }; app.Desk.Panel.View = q; t.Fit(q.W, q.H);
        foreach (string s in new[] { "wall", "wid", "look", "sys", "tasks", "note" })
        {
            app.Desk.Panel.Test(s); for (int i = 0; i < (s == "wall" ? 17 : 1); i++) { q.Dirty = true; app.Frame(q, app.Now, true, t.Fb); }
            GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, "panel-" + s + ".png"), q.W, q.H);
        }
        uint e = GL.GetError(); Console.WriteLine("gl error " + e + ", layout problems " + bad); Mem("panel"); return (int)e + bad;
    }
}
