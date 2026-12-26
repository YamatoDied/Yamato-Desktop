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
        Post.Init(); Canvas.Init();
        bool display60 = false;
        if (!hidden && !NoSave && !SafeMode && !Report && OperatingSystem.IsWindows())
        {
            var device = new WinPower(GL.Str(GL.RENDERER));
            Saver.Connect(device, P.DataDir);
            display60 = device.Check(PowerStep.Refresh) == StepStatus.Done;
        }
        C.Load(P.DataDir, display60); Usage.Use(P.DataDir); AppUse.Load(P.DataDir); Font = new Atlas(P.Fonts(out List<string> spare), spare, OperatingSystem.IsWindows() ? Atlas.FindMono(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts")) : P.MonoFonts()); Font.Init();
        Own = new Picture { OpenTube = P.OpenTube }; Desk = new Desk(this); Desk.Prof.ResetSwitch(); P.Input = Desk.Input; P.Hit = Desk.Hit; P.Command = Desk.Command; if (OperatingSystem.IsWindows() && P is Win w) { w.Word = C.T; w.IsOn = id => Commands.IsOn(Desk, id); }
        if (SafeMode) P.Tasks()?.Restore();
        if (!hidden) P.SetHotkeys(C.WinKeyOptIn, C.AltSpaceOptIn, C.PaletteHotkey, C.QuickPanelHotkey, C.EditHotkey);
        if (!hidden && !NoSave && !SafeMode && !Report) P.RepairAutostart();
        // Перший запуск проходить без примусового автостарту — користувач обирає в Onboarding.
        return true;
    }
    public void Monitors()
    {
        Desk.Shell.Close(); foreach (View v in Views) { P.Current(v); v.Free(); P.Close(v); }
        Views = P.Monitors(); foreach (View v in Views) P.Open(v);
        Desk.IconsMoved(); Desk.Arrange(); Desk.Shell.Sync(); Log.Add("monitors: " + string.Join(", ", Views.ConvertAll(v => $"{v.Id} {v.W}x{v.H} {v.Hz} Hz x{v.Scale}")));
    }
    /// <summary>something moves for a moment: draw full speed until then</summary>
    public void Animate(double sec = .35) => animTo = Math.Max(animTo, Now + (C.ReducedMotion ? Math.Min(sec, .10) : sec));
    public void Changed() { foreach (View v in Views) v.Dirty = true; if (Desk?.Panel.View != null) Desk.Panel.View.Dirty = true; if (Desk?.Shell.Center != null) Desk.Shell.Center.Dirty = true; }
    public void Save() { Desk?.Stamp(); if (!NoSave) saveAt = Now + .8; Changed(); }
    public bool SaveNow()
    {
        if (NoSave) return true;
        if (C.NewerFormat || C.ReadFailedWithoutBackup) { saveAt = 0; return false; }
        if (saveAt > 0 || C.WriteFailed)
        {
            bool failed = C.WriteFailed;
            C.Save();
            saveAt = C.WriteFailed ? Now + 5 : 0;
            if (failed != C.WriteFailed) { if (!failed) Desk.ShowTip(C.T("Не вдалося зберегти зміни. Повтор через 5 с", "Save failed. Retrying in 5s")); Changed(); }
        }
        return !C.WriteFailed;
    }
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
            double now = Now, next = now + (Desk.Shell.IsPaletteOpen ? .05 : .5);   // the open search waits for programs, windows and files that are still being read
            if (!bootCleared && now >= 60.0) { ClearBootLock(); Log.Add("boot.lock cleared after 60 s"); }
            if (P.Paused)
            {
                if (!wasPaused) { wasPaused = true; Desk.Data.SetPaused(true); } Own.Pause(true);   // nobody looks: a film rests too
                P.Pump(400); continue;
            }
            if (wasPaused) { wasPaused = false; lastStep = now; Desk.Data.SetPaused(false); Changed(); }
            // Check consumes the driver loss and rebuilds the presenter before any new chains are opened.
            if (now - checkAt > .5) { checkAt = now; Battery = P.OnBattery; if (P.Check(Views)) { P.AcknowledgeReset(); Monitors(); } Desk.Tick(); bool g = P.FullFront(); if (g != Game) { Game = g; Log.Add(g ? "a fullscreen program in front: the other monitors 30 FPS" : "no fullscreen program in front"); } }
            if (saveAt > 0 && now > saveAt) SaveNow();
            float dt = (float)Math.Min(.1, now - lastStep); lastStep = now; Scenes.Reacts = C.WallMusic; Music.Step(dt); StepEye(dt); Desk.Step(dt);
            all.Clear(); all.AddRange(Views); if (Desk.Panel.View != null) all.Add(Desk.Panel.View); Desk.Shell.Add(all);
            foreach (View v in all)
            {
                if (v.Dc == 0 || v.Covered && v.Frames > 0) continue;   // one frame even under a window: when it goes away the desktop is ours at once
                bool anim = now < animTo || Desk.Moving(v);
                bool isPanel = v == Desk.Panel.View;
                bool live = !v.Over && !isPanel && !BgPaused && (SceneOf(v) != "own" || Own.Pending || v.OwnGen != Own.Gen);   // own film: only when a new frame came; panel/dock/bar/center draw when Dirty or animating
                int fps = EffectiveFps(v, anim);
                if (live && !anim && SceneOf(v) != "own") fps = Pace(fps, v.Skip);
                if (isPanel && Desk.Panel.PreviewOnly && now >= animTo && !v.Dirty) fps = Math.Min(fps, 24);
                if (fps <= 0) continue;
                double gap = 1.0 / fps, due = v.Last + gap;
                if (!live && !anim && !v.Dirty)
                {
                    if (!v.Over && !isPanel && !BgPaused && Own.Playing && SceneOf(v) == "own") next = Math.Min(next, now + .006);   // a film: its next frame can come any moment (without this it was looked at twice a second)
                    continue;
                }
                if (now < due - .0006) { next = Math.Min(next, due); continue; }
                v.Last = now - due > gap ? now : due; P.Current(v); if (v.Over) FrameOver(v, P.Fb(v)); else Frame(v, now, live, P.Fb(v));
                if (Report && v.Probe == null && now > 4 && Views.Contains(v)) { v.Probe = ReadBack(v); v.ProbeAt = now; }
                P.Swap(v); next = Math.Min(next, v.Last + gap);
            }
            if (Report) foreach (View v in Views) if (v.Probe != null && v.Seen == "" && now - v.ProbeAt > .12) Compare(v);
            P.Pump(Math.Max(0, (next - Now) * 1000));
        }
#if YAMATO_TESTS
        if (Report) foreach (View v in Views) if (P.Fb(v) != 0) { P.Current(v); byte[] px = new byte[v.W * v.H * 4]; GL.BindFramebuffer(GL.FRAMEBUFFER, P.Fb(v)); fixed (byte* q = px) GL.ReadPixels(0, 0, v.W, v.H, GL.RGBA, GL.UBYTE, q); Png.Save(Path.Combine(P.DataDir, "last-frame.png"), px, v.W, v.H, true); }
#endif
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
    int ptrX = int.MinValue, ptrY; double ptrAt = -100;   // the cursor of the whole desktop and when it moved last (the eye sees it over any window)
    public const double Bored = 7;
    /// <summary>where an eye on a monitor looks: 0..1 from the left and from the bottom of it, beyond that when the cursor is on another monitor.
    /// The cursor rests for a while: the eye gets bored and looks around by itself, one quick look every few seconds, until the cursor moves again</summary>
    public static (float x, float y) Look(float px, float py, double rest, double now)
    {
        if (rest < Bored) return (Math.Clamp(px, -1.5f, 2.5f), Math.Clamp(py, -1.5f, 2.5f));
        uint h = unchecked((uint)((long)Math.Floor(now / 2.6) * 2654435761L)); h ^= h >> 15; h = unchecked(h * 2246822519u); h ^= h >> 13;
        if (h % 4 == 0) return (.5f, .5f);   // now and then straight at the one who sits in front of it
        return (.5f + ((h >> 4 & 1023) / 1023f - .5f) * 1.1f, .5f + ((h >> 14 & 1023) / 1023f - .5f) * .8f);
    }
    /// <summary>how large a scene is drawn against its monitor. The scenes made of letters: point for point up to 4K, a smaller picture made larger would blur the letters</summary>
    public static float SceneScale(Scenes.Def d, float q, int w, int h) => d.Follow
        ? q * MathF.Min(1f, MathF.Sqrt(8294400f / ((float)w * h)))
        : Math.Clamp(d.Q * 1.15f, .55f, 1f) * q * MathF.Min(1f, MathF.Sqrt(2073600f / (w * h)));
    /// <summary>the eye of this monitor turns to the cursor: quickly at first, softly at the end</summary>
    internal void Follow(View v, double now)
    {
        if (P.Pointer(out int px, out int py) && (px != ptrX || py != ptrY)) { if (ptrX != int.MinValue) ptrAt = now; ptrX = px; ptrY = py; }
        bool known = ptrX != int.MinValue;
        var (x, y) = Look(known ? (ptrX - v.X) / (float)v.W : .5f, known ? 1 - (ptrY - v.Y) / (float)v.H : .5f, C.ReducedMotion ? 0 : now - ptrAt, now);
        float k = 1 - MathF.Exp(-(float)Math.Clamp(now - v.GazeAt, 0, .25) * 11); v.GazeAt = now; v.GazeX += (x - v.GazeX) * k; v.GazeY += (y - v.GazeY) * k;
    }

    float pull;   // what the clicks ask of the pupil, 0..1; Scenes.Tap runs after it
    float hold, holdFor, turnV, turnTo; bool turning;   // the button stays down: how far the pupil is kept shut, for how long already; how fast the iris turns, where it comes to rest
    /// <summary>a click on the wallpaper. On the eye the pupil shrinks at full strength, beside it the eye only winces; clicks one after another add up.
    /// press: a real button went down, and for as long as it stays down the pupil stays shut and the iris turns</summary>
    public void Click(View v, float x, float y, bool press = false)
    {
        if (C.EyeTap == 0 || BgPaused || SafeMode || !Scenes.Find(SceneOf(v)).Follow) return;
        float a = (x / v.LW - .5f) * v.LW / v.LH / .72f, b = (y / v.LH - .5f) / .36f, off = MathF.Max(0, MathF.Sqrt(a * a + b * b) - 1);
        pull = MathF.Min(1, pull + MathF.Max(.4f, 1 - off)); hold = press && P.LeftHeld ? pull : 0; holdFor = 0; Animate(.8);
    }
    const float TurnSpeed = 4.6f;   // of the iris under a held button, radians per second
    /// <summary>shut in a tenth of a second, open again in one or two. A held button keeps it shut and sets the iris turning; let go, the iris runs on softly to its upright place</summary>
    internal void StepEye(float dt)
    {
        if (hold > 0 && !P.LeftHeld) hold = 0;
        if (hold > 0) { pull = MathF.Max(pull, hold); holdFor += dt; ptrAt = Now; Animate(.2); }   // it does not get bored in the meantime
        if (hold > 0 && holdFor > .22f && !C.ReducedMotion) { turning = true; turnV += (TurnSpeed - turnV) * (1 - MathF.Exp(-dt * 3.5f)); Scenes.Turn = (Scenes.Turn + turnV * dt) % MathF.Tau; }
        else if (turning || Scenes.Turn != 0)
        {
            if (turning) { turning = false; turnTo = MathF.Floor((Scenes.Turn + turnV * .5f) / MathF.Tau + .75f) * MathF.Tau; }   // the next whole turn; only just begun, it goes back
            turnV += (9 * (turnTo - Scenes.Turn) - 6 * turnV) * dt; Scenes.Turn += turnV * dt; Animate(.2);
            if (MathF.Abs(turnTo - Scenes.Turn) < .003f && MathF.Abs(turnV) < .02f) Scenes.Turn = turnV = 0;
        }
        if (pull == 0 && Scenes.Tap == 0) return;
        float s = C.EyeTap / 100f, t = Scenes.Tap + (pull * s - Scenes.Tap) * (1 - MathF.Exp(-dt * 20)); pull *= MathF.Exp(-dt * 2.2f);
        if (pull < .004f) pull = 0; if (pull == 0 && t < .004f) t = 0;
        Scenes.Tap = t; if (!C.ReducedMotion) Scenes.TapSum += t * dt * 1.1f;   // what a click sets turning (the chain of Denji) goes on from there
    }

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
        { double k = wall % 14400; tx = .5f + MathF.Sin((float)k * .31f) * .22f + MathF.Sin((float)k * .113f) * .08f; ty = .5f + MathF.Sin((float)k * .23f + 1) * .14f; }   // the user's wish (2026-12-05): the wallpaper never follows the cursor, it moves by itself; only the eyes of code do (2026-12-25, Scenes.Def.Follow)
        float s = (float)Math.Min(1, (now - smAt) * 2.5); if (v == Views[0] || Views[0].Covered) { smx += (tx - smx) * s; smy += (ty - smy) * s; smAt = now; }
        if (live || !v.SceneOk || !BgPaused && key == "own")
        {
            if (key == "own" && Own.Ready(C.Own)) { v.Scene.Fit(v.W, v.H); v.Scene.Use(); Post.Picture(Own.Tex, Own.W, Own.H, v.W, v.H, C.Fit, true, 1); v.OwnGen = Own.Gen; }
            else
            {
                var d = Scenes.Find(key == "own" ? "glass" : key);
                if (v.SceneKey != d.Key) { v.SceneKey = d.Key; v.Q = 1; v.Skip = 1; v.GpuMs = v.CutMs = 0; v.CutAt = 0; v.CutHold = 60; v.QAt = now; v.SW = 0; }   // another scene, another cost: it starts sharp
                float q = SceneScale(d, v.Q, v.W, v.H); float mx = smx, my = smy; if (d.Follow) { Follow(v, now); mx = v.GazeX; my = v.GazeY; }
                if (!v.SceneOk || v.Frames % 60 == 0 || v.SW == 0) { v.SW = Math.Max(64, (int)(v.W * q)); v.SH = Math.Max(36, (int)(v.H * q)); }   // the size changes at most once a second
                Tune t = C.Tunes.TryGetValue(d.Key, out Tune u) ? u : Tune.Def; bool probe = !v.QueryOn && v.Frames % 8 == 0;
                if (probe) { if (v.Query == 0) { uint id; GL.GenQueries(1, &id); v.Query = id; } GL.BeginQuery(GL.TIME_ELAPSED, v.Query); }
                DateTime n = DateTime.Now; Scenes.Render(d.Key, v.Hdr, v.Glow, v.Scene, v.SW, v.SH, wall, mx, my, (float)(n.TimeOfDay.TotalHours / 24), t, !SafeMode && !Saver.Lite && C.PowerMode != 2);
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
    /// <summary>every skip-th frame of fps, but never less than ~60 a second (a limit below that stays as it is)</summary>
    public static int Pace(int fps, int skip) => fps / Math.Clamp(fps / 59, 1, Math.Max(1, skip));
    /// <summary>The graphics card says how long the scene took; the scene may take a quarter of the time (at least 2.2 ms: a fast screen must not shrink a good card's picture).
    /// Too long: first it comes less often, down to ~60 a second (hard to see on a slow wallpaper), only then the picture gets a little smaller.
    /// The time also grows when a game works at the same time or the card rests at a low clock. Fewer pixels do not help then, they only blur:
    /// a cut that brought nothing is taken back and not tried again for a while (1 minute, then 2, 4 ... 16)</summary>
    public static bool Judge(View v, float ms, int fps, double now, out string note)
    {
        note = ""; v.GpuMs = v.GpuMs == 0 ? ms : v.GpuMs * .75f + ms * .25f;
        if (now - v.QAt < 2 || v.Frames < 30) return false;
        float cost = MathF.Max(.01f, v.GpuMs), q = v.Q; int skip = v.Skip; bool useless = false;
        if (v.CutMs > 0)
        {
            useless = cost > v.CutMs * .9f; v.CutMs = 0;
            if (useless) { q = v.CutQ; v.CutAt = now + v.CutHold; v.CutHold = Math.Min(v.CutHold * 2, 960); } else v.CutHold = 60;
        }
        if (!useless)
        {
            float full = cost / (v.Q * v.Q);   // at full sharpness
            bool Fits(int s, float room) => full <= 2.2f * room || full * Pace(fps, s) <= 250f * room;
            while (Pace(fps, skip + 1) < Pace(fps, skip) && !Fits(skip, 1)) skip++;
            if (skip == v.Skip && skip > 1 && now - v.QAt > 20 && Fits(skip - 1, .75f)) skip--;
            if (skip == v.Skip)   // after a new pace look again first
            {
                float k = MathF.Sqrt(MathF.Max(250f / Math.Max(1, Pace(fps, skip)), 2.2f) / cost);
                if (k < .85f && now >= v.CutAt) { q = MathF.Max(.4f, v.Q * MathF.Max(.85f, k)); if (v.Q - q > .01f) { v.CutQ = v.Q; v.CutMs = cost; } }
                else if (k > 1.3f && now - v.QAt > 20) q = MathF.Min(1, v.Q * 1.08f);   // wide band + slow climb: a game behind made it jump up and down every 2-3 s (the picture twitched)
            }
        }
        if (skip == v.Skip && MathF.Abs(q - v.Q) <= .01f) return false;
        note = skip != v.Skip ? $"scene pace {Pace(fps, v.Skip)} -> {Pace(fps, skip)} FPS (gpu {cost:0.0} ms)" : $"quality {v.Q:0.00} -> {q:0.00} (gpu {cost:0.0} ms{(useless ? ", the cut did not help" : "")})";
        v.Q = q; v.Skip = skip; v.GpuMs = 0; v.QAt = now; return true;
    }
    void Quality(View v, double now)
    {
        if (!v.QueryOn) return; int r; GL.GetQueryObjectiv(v.Query, GL.QUERY_AVAILABLE, &r); if (r == 0) return;
        GL.GetQueryObjectiv(v.Query, GL.QUERY_RESULT, &r); v.QueryOn = false; if (r <= 0) return;
        if (Judge(v, r / 1e6f, EffectiveFps(v, false), now, out string note)) Log.Add(v.Id + " " + note);
    }
}
