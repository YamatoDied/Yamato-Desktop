using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace Yamato;

// Compiled only in a private temporary copy by Run.ps1. Each assertion describes
// the expected user-visible outcome. A failed assertion is a regression candidate.
static unsafe partial class Test
{
    static int failures, checks;
    static void Expect(string id, bool ok, string actual)
    {
        checks++;
        if (!ok) failures++;
        Console.WriteLine($"{id} {(ok ? "PASS" : "FAIL")} {actual}");
    }
    static string Folder(string name) => Directory.CreateDirectory(Path.Combine("fixtures", name)).FullName;
    static App DesktopFixture()
    {
        App a = new(new FakeOverPlatform()) { NoSave = true };
        a.Views.Add(new View { Id = "main", Main = true, W = 1920, H = 1080, WW = 1920, WH = 1032, Hz = 144 });
        a.Desk = new Desk(a);
        return a;
    }

    [STAThread]
    static int Main(string[] args)
    {
        string dir = Folder("media");
        string photo = Path.Combine(dir, "a.png");
        Png.Save(photo, new byte[] { 5, 10, 30, 255 }, 1, 1, false);
        Config c = new();
        c.Load(dir);
        c.Scene = "own"; c.Own = photo; c.Fit = 1; c.Save();
        Config loaded = new();
        loaded.Load(dir);
        Expect("T01", loaded.Scene == "own" && loaded.Own == photo && loaded.Fit == 1,
            $"photo after reload: scene={loaded.Scene}, path retained={loaded.Own == photo}, fit={loaded.Fit}");

        dir = Folder("future");
        string main = Path.Combine(dir, "core.json");
        string future = "{\"v\":" + (Config.Ver + 1) + ",\"futureField\":\"preserve\"}";
        File.WriteAllText(main, future);
        c = new(); c.Load(dir); c.Save(); c.Save();
        string after = File.ReadAllText(main);
        bool kept = after.Contains("futureField");
        bool bak = File.Exists(main + ".bak") && File.ReadAllText(main + ".bak").Contains("futureField");
        Expect("T02", kept, $"future schema after two saves: v={JsonNode.Parse(after)["v"]}, key in main={kept}, in .bak={bak}");

        dir = Folder("corrupt-control");
        main = Path.Combine(dir, "core.json");
        File.WriteAllText(main, "{broken");
        File.WriteAllText(main + ".bak", """{"v":7,"note":"safe"}""");
        c = new(); c.Load(dir); c.Save();
        Expect("T03", c.Note == "safe" && File.ReadAllText(main + ".bak").Contains("safe"),
            "recovery without pressing OK preserves the valid backup");

        App a = DesktopFixture();
        c = a.C;
        c.Fps = 30; c.LiteGlass = true; c.PaletteHotkey = "Ctrl+Shift+Y";
        c.WCity = "Kyiv"; c.WLat = 50.45; c.WLon = 30.52; c.Scene = "ocean";
        c.MonScene["secondary"] = "waves";
        // Same sequence as the confirmed reset in PanelHome.SysPage.
        a.Desk.Remember("reset", "reset"); c.ResetDefaults();
        a.Desk.Panel.ApplyPreset(0); a.Desk.Panel.ApplyHotkeys(); a.Desk.UndoLast();
        Expect("T04", c.Scene == "ocean" && c.Fps == 30 && c.LiteGlass && c.WCity == "Kyiv"
            && c.PaletteHotkey == "Ctrl+Shift+Y" && c.MonScene.ContainsKey("secondary"),
            $"undo reset: scene={c.Scene}, fps={c.Fps}, lite={c.LiteGlass}, city='{c.WCity}', key={c.PaletteHotkey}, monitors={c.MonScene.Count}");

        a = DesktopFixture();
        a.C.PcDetail = 0;
        a.Desk.Prof.ApplySet("game"); a.Desk.UndoLast();
        Expect("T05", a.C.PcDetail == 0, $"undo game set: PcDetail 0 -> {a.C.PcDetail}");

        a = DesktopFixture();
        a.C.Scene = "ocean";
        Prof original = a.Desk.Prof.Add(); original.Lock = true;
        a.C.Scene = "waves"; a.Desk.Prof.Duplicate(original);
        Expect("T06", original.Scene == "ocean", $"duplicate current locked set: source ocean -> {original.Scene}");

        a = DesktopFixture();
        a.Desk.Panel.StartOnboarding(false); a.Desk.Panel.SetOnboardPreset(3);
        a.Desk.Panel.NextOnboardStep(); a.Desk.Panel.CompleteOnboarding();
        Expect("T07", a.C.Profs.Exists(p => p.Game),
            $"onboarding Games: scene={a.C.Scene}, profiles with Game rule={a.C.Profs.FindAll(p => p.Game).Count}");

        a = DesktopFixture();
        a.C.Scene = "user:PRIVATE_PROJECT";
        string report = Diagnostics.BuildSnapshot(a);
        Expect("T08", !report.Contains("PRIVATE_PROJECT"), $"custom GLSL name in exported report={report.Contains("PRIVATE_PROJECT")}");
        report = Diagnostics.BuildSnapshot(a, new IOException(@"Missing D:\PRIVATE_FOLDER\PRIVATE_PHOTO.png"));
        Expect("T09", !report.Contains("PRIVATE_PHOTO") && !report.Contains("PRIVATE_FOLDER"),
            $"synthetic media path in crash report={report.Contains("PRIVATE_PHOTO")}");

        a.Game = true;
        int quiet = a.EffectiveFps(a.Views[0], false), animated = a.EffectiveFps(a.Views[0], true);
        Expect("T10", quiet <= 30 && animated <= 30, $"fullscreen background target on 144 Hz: static={quiet}, animation={animated}");

        if (OperatingSystem.IsWindows())
        {
            // No device or hook is started. Simulate only the flag raised by Dx.Show.
            var win = new Win();
            var dx = (Dx)typeof(Win).GetField("dx", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(win);
            typeof(Dx).GetProperty("DeviceLost").SetValue(dx, true);
            bool need = win.NeedsReset;
            if (need) win.AcknowledgeReset();
            Expect("T11", dx.DeviceLost, $"device-loss flag: NeedsReset={need}, still pending before Win.Check={dx.DeviceLost}");
        }
        if (args.Length > 0 && args[0] == "gl")
        {
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Optional GL checks require Windows");
            GraphicsChecks();
        }
        string small = Calc.Nice(Calc.Eval("1/100000000000"));
        Expect("T16", small != "0" && small != "", $"calculator 1/100000000000 -> {small}");
        Console.WriteLine($"Checks={checks}, passed={checks - failures}, failed={failures}");
        return failures == 0 ? 0 : 1;
    }

    [DllImport("opengl32.dll")]
    static extern byte glIsTexture(uint name);

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    static void GraphicsChecks()
    {
        // Win.Start(true) supplies only a hidden GL context and fonts. No App.Start,
        // live configuration, IPC, system hotkeys, mouse hooks or data worker.
        Win win = new();
        try { RunGraphicsCases(win); }
        finally { win.Dispose(); }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    static void RunGraphicsCases(Win win)
    {
        if (!win.Start(true)) throw new InvalidOperationException("OpenGL 3.3 required");
        global::Yamato.Scenes.Init(); Post.Init(); Canvas.Init();
        var atlas = new Atlas(win.Fonts(out var spare), spare,
            Atlas.FindMono(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts")));
        atlas.Init();
        var q = new View { Id = "panel", W = 940, H = 640, Scale = 1 };
        var target = new Target(); target.Fit(q.W, q.H);
        App a = DesktopFixture();
        void Draw()
        {
            a.Font = atlas;
            a.Desk.Panel.View = q; q.Dirty = true;
            a.Frame(q, a.Now, true, target.Fb);
        }
        void Click(string id)
        {
            Draw();
            var z = q.Ui.Zones.Find(z => z.Id == id);
            if (z.Id == null) throw new InvalidOperationException("Cannot locate " + id);
            float x = z.X + z.W / 2, y = z.Y + z.H / 2;
            if (q.Ui.Zones[q.Ui.At(x, y)].Id != id) throw new InvalidOperationException("Occluded " + id);
            a.Desk.Panel.Input(q.Ui, Ev.Down, x, y, 0);
            a.Desk.Panel.Input(q.Ui, Ev.Up, x, y, 0);
        }

        string dir = Folder("recovery-ok");
        string file = Path.Combine(dir, "core.json");
        File.WriteAllText(file, "{broken");
        File.WriteAllText(file + ".bak", """{"v":7,"note":"safe"}""");
        a.C.Load(dir); Click("hmbn"); a.C.Save();
        string saved = File.ReadAllText(file), backup = File.ReadAllText(file + ".bak");
        Expect("T12", saved.Contains("safe") && backup.Contains("safe"),
            $"recovery + OK: valid main={saved.Contains("safe")}, backup='{backup}'");

        a = DesktopFixture();
        a.C.Onboarded = true; a.C.Scene = "ocean";
        a.C.Places.Add(new Place { Key = "note", W = 2 });
        Click("onb"); Click("onbpr2"); Click("onbskip");
        Expect("T13", a.C.Scene == "ocean" && a.Desk.Has("note"),
            $"repeat wizard -> Minimal -> Skip: scene={a.C.Scene}, note widget={a.Desk.Has("note")}, undo={a.Desk.CanUndo}");

        a = DesktopFixture();
        // FakeOverPlatform points to a separate temp directory. Never call the file picker.
        a.Desk.Panel.Test("wall");
        for (int i = 0; i < 25; i++) Draw();
        var dict = (Dictionary<string, Target>)typeof(Panel).GetField("thumbs", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(a.Desk.Panel);
        var ids = new List<uint>();
        foreach (Target thumb in dict.Values) if (thumb.Tex != 0) ids.Add(thumb.Tex);
        Click("wdir_ref");
        GL.Finish();
        int live = ids.FindAll(id => glIsTexture(id) != 0).Count;
        Expect("T14", ids.Count > 0 && live == 0, $"refresh: old textures alive={live}/{ids.Count}, cached={dict.Count}, glErr={GL.GetError()}");
        // Compare just the CPU readout and the bar, in the same frame position.
        a = DesktopFixture(); a.Font = atlas; a.Own = new Picture();
        View m = a.Views[0];
        var (vx, vy, vw, vh) = QuickPanel.PlaceView(m);
        var qp = new View { Id = "center-qp", Kind = "qp", Over = true, Mon = m, X = vx, Y = vy, W = vw, H = vh };
        a.Desk.Shell.FakeCenter(new FakeTasks(), qp);
        a.Desk.Data.Gpu = .62f; a.Desk.Data.Ram = .55f;
        target.Fit(m.W, m.H);
        a.Frame(m, 0, true, target.Fb);
        target.Fit(vw, vh);
        byte[] Sample(float value)
        {
            a.Desk.Data.Cpu = value;
            a.FrameOver(qp, target.Fb);
            GL.BindFramebuffer(GL.FRAMEBUFFER, target.Fb);
            byte[] pixels = new byte[110 * 28 * 4];
            fixed (byte* p = pixels) GL.ReadPixels(42, vh - 524, 110, 28, GL.RGBA, GL.UBYTE, p);
            return pixels;
        }
        Sample(.10f);
        byte[] low = Sample(.10f), high = Sample(.37f);
        Save("quick-panel.png", vw, vh);
        var err = GL.GetError();
        Expect("T15", !low.AsSpan().SequenceEqual(high) && err == 0,
            $"Quick Panel CPU 10% vs 37%: identical readout pixels={low.AsSpan().SequenceEqual(high)}, glErr={err}");
        target.Free();
        if (File.Exists("sample.mp4"))
        {
            a = DesktopFixture(); a.Font = atlas; a.Own = new Picture();
            a.C.Scene = "own"; a.C.Own = Path.GetFullPath("sample.mp4"); a.C.VizStyle = 0;
            try
            {
                var until = Environment.TickCount64 + 5000;
                while (!a.Own.Ready(a.C.Own) && a.Own.Error == null && Environment.TickCount64 < until)
                    System.Threading.Thread.Sleep(15);
                if (a.Own.Gen == 0) throw new InvalidOperationException("Video fixture could not be decoded: " + a.Own.Error);
                var film = (Film)typeof(Picture).GetField("film", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(a.Own);
                a.Desk.Command("next"); a.Desk.Tick();
                target.Fit(1920, 1080);
                a.Frame(a.Views[0], a.Now, true, target.Fb);
                System.Threading.Thread.Sleep(200);
                film.Take(_ => { });
                System.Threading.Thread.Sleep(300);
                bool fresh = film.HasNew;
                Expect("T17", !fresh, $"after switching from MP4 to {a.C.Scene}, decoded another frame={fresh}");
                target.Free();
            }
            finally { a.Own.Free(); a.Desk.Data.Stop(); }
        }
    }
}
