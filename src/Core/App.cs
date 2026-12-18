using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace Yamato;

/// <summary>The program itself: draws every monitor when something has changed and sleeps the rest of the time.</summary>
sealed unsafe class App
{
    public readonly Platform P; public readonly Config C = new(); public List<View> Views = new(); public Atlas Font; public Desk Desk; public readonly Stopwatch Clock = Stopwatch.StartNew();
    public double Now => Clock.Elapsed.TotalSeconds; double lastStep, checkAt, animTo, saveAt, mouseAt = -100; public Picture Own; public bool Battery, NoSave, Report, SafeMode, AutoSafe, BgPaused; public string BootLockPath, LogDir; bool bootCleared; byte[] lumScratch;
    public readonly LaptopSaver Saver = new();
    public bool Lite => C.LiteGlass || Saver.Lite;
    public App(Platform p) { P = p; }
    public void ToggleSaver()
    {
        if (SafeMode || Report) return;
        Saver.Toggle(C, !NoSave && !C.NewerFormat && !C.ReadFailedWithoutBackup);
        Changed(); Animate();
    }
    void ClearBootLock() { if (bootCleared || string.IsNullOrEmpty(BootLockPath)) return; bootCleared = true; try { if (File.Exists(BootLockPath)) File.Delete(BootLockPath); } catch (Exception err) { Log.Once("bootlock: clear", err); } }
    public static (bool safe, bool autoSafe, int nextCount) EvalBootLock(bool cliSafe, int prevCrashes) =>
        (!cliSafe && prevCrashes >= 2) ? (true, true, prevCrashes + 1) : (cliSafe, false, prevCrashes + 1);
    public int EffectiveFps(View v, bool anim)
    {
        if (P.Paused) return 0;
        int top = SafeMode ? 30 : anim ? Math.Max(60, C.Fps) : C.Fps;
        if (Battery && C.Eco) top = Math.Min(top, anim ? 60 : 30);
        if ((Game || C.PowerMode == 2) && !v.Over && v != Desk?.Panel.View) top = Math.Min(top, 30);
        if (Saver.Limit > 0 && !v.Over && v != Desk?.Panel.View) top = Math.Min(top, Saver.Limit);
        return Math.Min(top, Math.Max(30, v.Hz));
    }

    public bool Start(bool hidden)
    {
        if (hidden) P.IsolateTests();
        if (!string.IsNullOrEmpty(LogDir)) Log.Open(LogDir);
        else if (!hidden) Log.Open(P.DataDir);
        if (SafeMode) Log.Add(AutoSafe ? "Safe Mode enabled automatically after repeated startup crashes" : "Safe Mode enabled (--safe)");
        if (!P.Start(hidden)) return false;
        Scenes.Init(); Scenes.EnsureWallpapersDir(P.DataDir); Scenes.LoadUserScenes(Scenes.WallpapersDir(P.DataDir));
        Post.Init(); Canvas.Init(); C.Load(P.DataDir); Usage.Use(P.DataDir); AppUse.Load(P.DataDir); Font = new Atlas(P.Fonts(out List<string> spare), spare, OperatingSystem.IsWindows() ? Atlas.FindMono(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts")) : null); Font.Init();
        Own = new Picture(); Desk = new Desk(this); Desk.Prof.ResetSwitch(); P.Input = Desk.Input; P.Hit = Desk.Hit; P.Command = Desk.Command; if (OperatingSystem.IsWindows() && P is Win w) { w.Word = C.T; w.IsOn = id => Commands.IsOn(Desk, id); }
        if (SafeMode) P.Tasks()?.Restore();
        if (!hidden && !NoSave && !SafeMode && !Report && OperatingSystem.IsWindows())
            Saver.Connect(new WinPower(GL.Str(GL.RENDERER)), P.DataDir);
        if (!hidden) P.SetHotkeys(C.WinKeyOptIn, C.AltSpaceOptIn, C.PaletteHotkey, C.QuickPanelHotkey);
        // Перший запуск проходить без примусового автостарту — користувач обирає в Onboarding.
        return true;
    }
    public void Monitors()
    {
        Desk.Shell.Close(); foreach (View v in Views) { P.Current(v); v.Free(); P.Close(v); }
        Views = P.Monitors(); foreach (View v in Views) P.Open(v);
        Desk.Arrange(); Desk.Shell.Sync(); Log.Add("monitors: " + string.Join(", ", Views.ConvertAll(v => $"{v.Id} {v.W}x{v.H} {v.Hz} Hz x{v.Scale}")));
    }
    /// <summary>something moves for a moment: draw full speed until then</summary>
    public void Animate(double sec = .35) => animTo = Math.Max(animTo, Now + (C.ReducedMotion ? Math.Min(sec, .10) : sec));
    public void Changed() { foreach (View v in Views) v.Dirty = true; if (Desk?.Panel.View != null) Desk.Panel.View.Dirty = true; if (Desk?.Shell.Center != null) Desk.Shell.Center.Dirty = true; }
    public void Save() { if (!NoSave) saveAt = Now + .8; Changed(); }
    public string SceneOf(View v) => !v.Main && !C.Sync && C.MonScene.TryGetValue(v.Id, out string s) ? s : C.Scene;

    readonly List<View> all = new(); public bool Game; bool wasPaused;
    public void Run()
    {
        Monitors();
        if (!C.Onboarded && !C.ReadFailedWithoutBackup && !C.NewerFormat && !SafeMode && !Report && !NoSave) { Desk.Panel.StartOnboarding(true); Desk.Panel.Show(); }
        if (!Report && !NoSave && (C.NewerFormat || C.ReadFailedWithoutBackup))
            Desk.ShowTip(C.T("Збереження вимкнено для захисту даних. Відкрийте «Огляд».", "Saving disabled to protect your data. Open Overview."), 12);
        while (!P.Quit)
        {
            double now = Now, next = now + .5;
            if (!bootCleared && now >= 60.0) { ClearBootLock(); Log.Add("boot.lock cleared after 60 s"); }
            if (P.Paused)
            {
                if (!wasPaused) { wasPaused = true; Desk.Data.SetPaused(true); }
                P.Pump(400); continue;
            }
            if (wasPaused) { wasPaused = false; lastStep = now; Desk.Data.SetPaused(false); Changed(); }
            // Check consumes the driver loss and rebuilds the presenter before any new chains are opened.
            if (now - checkAt > .5) { checkAt = now; Battery = P.OnBattery; if (P.Check(Views)) { P.AcknowledgeReset(); Monitors(); } Desk.Tick(); bool g = P.FullFront(); if (g != Game) { Game = g; Log.Add(g ? "a fullscreen program in front: the other monitors 30 FPS" : "no fullscreen program in front"); } }
            if (saveAt > 0 && now > saveAt)
            {
                bool failed = C.WriteFailed;
                C.Save();
                saveAt = C.WriteFailed ? now + 5 : 0;
                if (failed != C.WriteFailed) { if (!failed) Desk.ShowTip(C.T("Не вдалося зберегти зміни. Повтор через 5 с", "Save failed. Retrying in 5s")); Changed(); }
            }
            float dt = (float)Math.Min(.1, now - lastStep); lastStep = now; Scenes.Reacts = C.WallMusic; Music.Step(dt); Desk.Step(dt);
            all.Clear(); all.AddRange(Views); if (Desk.Panel.View != null) all.Add(Desk.Panel.View); Desk.Shell.Add(all);
            foreach (View v in all)
            {
                if (v.Dc == 0 || v.Covered && v.Frames > 0) continue;   // one frame even under a window: when it goes away the desktop is ours at once
                bool anim = now < animTo || Desk.Moving(v);
                bool isPanel = v == Desk.Panel.View;
                bool live = !v.Over && !isPanel && !BgPaused && (SceneOf(v) != "own" || Own.Pending || v.OwnGen != Own.Gen);   // own film: only when a new frame came; panel/dock/bar/center draw when Dirty or animating
                int fps = EffectiveFps(v, anim);
                if (isPanel && Desk.Panel.PreviewOnly && now >= animTo && !v.Dirty) fps = Math.Min(fps, 24);
                if (fps <= 0) continue;
                double gap = 1.0 / fps, due = v.Last + gap;
                if (!live && !anim && !v.Dirty) continue;
                if (now < due - .0006) { next = Math.Min(next, due); continue; }
                v.Last = now - due > gap ? now : due; P.Current(v); if (v.Over) FrameOver(v, P.Fb(v)); else Frame(v, now, live, P.Fb(v));
                if (Report && v.Probe == null && now > 4 && Views.Contains(v)) { v.Probe = ReadBack(v); v.ProbeAt = now; }
                P.Swap(v); next = Math.Min(next, v.Last + gap);
            }
            if (Report) foreach (View v in Views) if (v.Probe != null && v.Seen == "" && now - v.ProbeAt > .12) Compare(v);
            P.Pump(Math.Max(0, (next - Now) * 1000));
        }
        if (saveAt > 0) C.Save();
        ClearBootLock();
        if (Report)
        {
            using var me = Process.GetCurrentProcess(); Log.Add($"report: {Now:0.0} s, private {me.PrivateMemorySize64 >> 20} MB, working set {me.WorkingSet64 >> 20} MB, threads {me.Threads.Count}; widgets got: moves {Desk.Seen[0]}, presses {Desk.Seen[1]}, releases {Desk.Seen[2]}, right clicks {Desk.Seen[3]}, wheel {Desk.Seen[4]}, leaves {Desk.Seen[5]}");
            foreach (View v in Views) Log.Add($"report {v.Id} {v.W}x{v.H} main {v.Main}: frames {v.Frames}, covered now {v.Covered} (last by {v.CoverBy}), quality {v.Q:0.00}, gpu {v.GpuMs:0.00} ms; {P.Where(v)}; screen check: {(v.Seen == "" ? "not done" : v.Seen)}");
        }
        Desk.Shell.End(); Desk.Panel.Close(); Desk.Data.Stop(); Own?.Free(); Usage.Pause();
        foreach (View v in Views) { P.Current(v); v.Free(); P.Close(v); }
        P.Dispose();
    }
    static readonly float[] probeX = { .3f, .5f, .7f }, probeY = { .3f, .6f, .85f };
    /// <summary>the report: 9 pixels of the frame just drawn (before it is shown)</summary>
    uint[] ReadBack(View v)
    {
        var r = new uint[9]; byte* p = stackalloc byte[4];
        for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) { int x = (int)(v.W * probeX[i]), y = (int)(v.H * probeY[j]); GL.ReadPixels(x, v.H - 1 - y, 1, 1, GL.RGBA, GL.UBYTE, p); r[j * 3 + i] = (uint)(p[0] << 16 | p[1] << 8 | p[2]); }
        return r;
    }
    /// <summary>the report: does the screen show the same pixels, i.e. is the wallpaper really visible</summary>
    void Compare(View v)
    {
        int same = 0, known = 0; var l = new List<string>();
        for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++)
        {
            uint a = v.Probe[j * 3 + i], b = P.ScreenPixel(v.X + (int)(v.W * probeX[i]), v.Y + (int)(v.H * probeY[j])); if (b == 0xFFFFFFFF) continue; known++;
            int d = Math.Max(Math.Abs((int)(a >> 16) - (int)(b >> 16)), Math.Max(Math.Abs((int)(a >> 8 & 255) - (int)(b >> 8 & 255)), Math.Abs((int)(a & 255) - (int)(b & 255)))); if (d <= 28) same++; l.Add($"{a:X6}/{b:X6}");
        }
        v.Seen = $"{same} of {known} points match (covered {v.Covered}) [{string.Join(" ", l)}]";
    }
    public void Mouse(View v, float x, float y) { v.Mx = x / v.LW; v.My = 1 - y / v.LH; mouseAt = Now; foreach (View o in Views) if (o != v) { o.Mx = v.Mx; o.My = v.My; } }
    float smx = .5f, smy = .5f; double smAt;

    public void Frame(View v, double now, bool live, uint target = 0)
    {
        if (v == Desk.Panel.View)
        {
            v.Frames++; bool pRedo = v.Dirty || Desk.Moving(v) || v.FontGen != Font.Gen; v.Dirty = false;
            if (pRedo) { for (int i = 0; i < 2; i++) { int g = Font.Gen; v.Canvas.Begin(Font, v.Scale); Desk.Draw(v, v.Canvas); if (g == Font.Gen) break; } v.FontGen = Font.Gen; }
            View m = Views.Count > 0 ? Views[0] : null;
            bool skip = SafeMode || Lite;
            uint pBack = m != null ? (!skip && m.Blur[1].Tex != 0 ? m.Blur[1].Tex : m.Scene.Tex) : 0;
            uint pSharp = m != null ? m.Scene.Tex : 0;
            GL.BindFramebuffer(GL.FRAMEBUFFER, target); GL.Viewport(0, 0, v.W, v.H);
            GL.ClearColor(0.051f, 0.067f, 0.094f, 1f); GL.Clear(GL.COLOR_BIT);
            v.Canvas.Draw(v.W, v.H, pBack, 0, 0, 0, 0, pSharp);
            return;
        }
        string key = SafeMode ? "glass" : SceneOf(v);
        float tx = v.Mx, ty = v.My; double wall = (DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds;
        { double k = wall % 14400; tx = .5f + MathF.Sin((float)k * .31f) * .22f + MathF.Sin((float)k * .113f) * .08f; ty = .5f + MathF.Sin((float)k * .23f + 1) * .14f; }   // the user's wish (2026-12-05): the wallpaper never follows the cursor, it moves by itself
        float s = (float)Math.Min(1, (now - smAt) * 2.5); if (v == Views[0] || Views[0].Covered) { smx += (tx - smx) * s; smy += (ty - smy) * s; smAt = now; }
        if (live || !v.SceneOk || !BgPaused && key == "own")
        {
            if (key == "own" && Own.Ready(C.Own)) { v.Scene.Fit(v.W, v.H); v.Scene.Use(); Post.Picture(Own.Tex, Own.W, Own.H, v.W, v.H, C.Fit, true, 1); v.OwnGen = Own.Gen; }
            else
            {
                var d = Scenes.Find(key == "own" ? "glass" : key);
                float q = Math.Clamp(d.Q * 1.15f, .55f, 1f) * v.Q * MathF.Min(1f, MathF.Sqrt(2073600f / (v.W * v.H)));
                if (!v.SceneOk || v.Frames % 60 == 0 || v.SW == 0) { v.SW = Math.Max(64, (int)(v.W * q)); v.SH = Math.Max(36, (int)(v.H * q)); }   // the size changes at most once a second
                Tune t = C.Tunes.TryGetValue(d.Key, out Tune u) ? u : Tune.Def; bool probe = !v.QueryOn && v.Frames % 8 == 0;
                if (probe) { if (v.Query == 0) { uint id; GL.GenQueries(1, &id); v.Query = id; } GL.BeginQuery(GL.TIME_ELAPSED, v.Query); }
                DateTime n = DateTime.Now; Scenes.Render(d.Key, v.Hdr, v.Glow, v.Scene, v.SW, v.SH, wall, smx, smy, (float)(n.TimeOfDay.TotalHours / 24), t, !SafeMode && !Saver.Lite && C.PowerMode != 2);
                if (probe) { GL.EndQuery(GL.TIME_ELAPSED); v.QueryOn = true; }
                Quality(v, now);
            }
            v.SceneOk = true;
        }
        v.Frames++; bool redo = v.Dirty || Desk.Moving(v) || v.FontGen != Font.Gen; v.Dirty = false;
        if (redo) { for (int i = 0; i < 2; i++) { int g = Font.Gen; v.Canvas.Begin(Font, v.Scale); Desk.Draw(v, v.Canvas); if (g == Font.Gen) break; } v.FontGen = Font.Gen; }
        bool skipBlur = SafeMode || Lite;
        if (!skipBlur && (v.Canvas.N > 0 || Desk.Shell.Over(v))) Post.Blur(v.Scene, v.Blur, v.W, v.H);
        if (!skipBlur && v.Canvas.N > 0 && now - v.LumAt > 4.0 && v.Blur[3].Fb != 0) ReadLum(v, now);
        uint back = !skipBlur && v.Blur[1].Tex != 0 ? v.Blur[1].Tex : v.Scene.Tex;
        GL.BindFramebuffer(GL.FRAMEBUFFER, target); GL.Viewport(0, 0, v.W, v.H); Post.Copy(v.Scene.Tex, v.W, v.H, C.Dim / 100f); v.Canvas.Draw(v.W, v.H, back, 0, 0, 0, 0, v.Scene.Tex);
    }
    /// <summary>the brightness of the wallpaper for the widgets without a card (the big clock): the smallest blurred copy is only ~60 x 34 pixels</summary>
    void ReadLum(View v, double now)
    {
        v.LumAt = now; Target t = v.Blur[3]; int n = t.W * t.H; if (n <= 0 || n > 40000) return; int need = n * 4;
        if (lumScratch == null || lumScratch.Length < need) lumScratch = new byte[need];
        GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); fixed (byte* p = lumScratch) GL.ReadPixels(0, 0, t.W, t.H, GL.RGBA, GL.UBYTE, p);
        var l = v.Lum != null && v.Lum.Length == n ? v.Lum : new byte[n]; for (int i = 0; i < n; i++) l[i] = (byte)Math.Min(255, lumScratch[i * 4] * .2126f + lumScratch[i * 4 + 1] * .7152f + lumScratch[i * 4 + 2] * .0722f);
        v.Lum = l; v.LumW = t.W; v.LumH = t.H;
    }
    /// <summary>a window over everything (the dock, the bar): see-through, its glass is the blurred wallpaper of its monitor under it</summary>
    public void FrameOver(View v, uint target, int tx = -1, int ty = 0)   // tx, ty: tests draw it into a picture of the monitor, at this place (from below)
    {
        v.Frames++; v.Dirty = false;
        for (int i = 0; i < 2; i++) { int g = Font.Gen; v.Canvas.Begin(Font, v.Scale); Desk.Draw(v, v.Canvas); if (g == Font.Gen) break; }
        v.FontGen = Font.Gen;
        GL.BindFramebuffer(GL.FRAMEBUFFER, target); if (tx >= 0) GL.Viewport(tx, ty, v.W, v.H); else { GL.Viewport(0, 0, v.W, v.H); GL.ClearColor(0, 0, 0, 0); GL.Clear(0x4000); }
        View m = v.Mon; uint back = !(SafeMode || Lite) && m.Blur[1].Tex != 0 ? m.Blur[1].Tex : m.Scene.Tex;
        v.Canvas.Draw(v.W, v.H, back, v.X - m.X, v.Y - m.Y, m.W, m.H);
    }
    /// <summary>the graphics card says how long the scene took; a frame may take a quarter of its time (at least 2.2 ms: a fast screen must not shrink a good card's picture), else the picture gets a little smaller</summary>
    void Quality(View v, double now)
    {
        if (!v.QueryOn) return; int r; GL.GetQueryObjectiv(v.Query, GL.QUERY_AVAILABLE, &r); if (r == 0) return;
        GL.GetQueryObjectiv(v.Query, GL.QUERY_RESULT, &r); v.QueryOn = false; if (r <= 0) return;
        float ms = r / 1e6f; v.GpuMs = v.GpuMs == 0 ? ms : v.GpuMs * .75f + ms * .25f;
        if (now - v.QAt < 2 || v.Frames < 30) return;
        float k = MathF.Sqrt(MathF.Max(250f / C.Fps, 2.2f) / MathF.Max(.01f, v.GpuMs)), q = k < .85f ? MathF.Max(.4f, v.Q * MathF.Max(.85f, k)) : k > 1.3f && now - v.QAt > 20 ? MathF.Min(1, v.Q * 1.08f) : v.Q;   // wide band + slow climb: a game behind made it jump up and down every 2-3 s (the picture twitched)
        if (MathF.Abs(q - v.Q) > .01f) { Log.Add($"{v.Id} quality {v.Q:0.00} -> {q:0.00} (gpu {v.GpuMs:0.0} ms)"); v.Q = q; v.GpuMs = 0; v.QAt = now; }
    }
}
