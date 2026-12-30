using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Quick Panel (Control Center) overlay: independent of Dock and Top Bar (400x590 dp, Yamato 2.1 L2 sheet).</summary>
sealed class QuickPanel
{
    public const float Width = 400, Height = 590, Pad = 24;

    readonly App app; readonly Desk desk; readonly Shell shell; Config C => app.C;
    double openAt = -100;
    bool showOuts;
    int outScroll;

    public bool Moving { get; private set; }

    public QuickPanel(App a, Desk d, Shell s) { app = a; desk = d; shell = s; }

    string L(string uk, string en) => C.T(uk, en);

    public void Open(bool instant = false)
    {
        openAt = instant ? app.Now - 1 : app.Now;
        showOuts = false;
        outScroll = 0;
        shell.Tasks?.Ask("snd");
        shell.Tasks?.Ask("wins");
    }

    public void Reset()
    {
        showOuts = false;
        outScroll = 0;
        Moving = false;
    }

    /// <summary>the scale the sheet is drawn at: the monitor's own, made smaller when the whole sheet would not fit the work area (small or high-DPI screens), so its bottom is never cut</summary>
    public static float FitScale(View m)
    {
        float sc = (m.Scale > 0 ? m.Scale : 1) * Desk.UiZoom;
        int ww = m.WW > 0 ? m.WW : m.W, wh = m.WH > 0 ? m.WH : m.H;
        float need = MathF.Max((Height + Pad * 2 + 8) / Math.Max(1, wh), (Width + Pad * 2 + 8) / Math.Max(1, ww));
        return MathF.Max(.5f, MathF.Min(sc, 1 / need));
    }

    public static (int x, int y, int w, int h) PlaceView(View m)
    {
        float sc = FitScale(m);
        int wx = m.WW > 0 ? m.WX : m.X, wy = m.WH > 0 ? m.WY : m.Y, ww = m.WW > 0 ? m.WW : m.W, wh = m.WH > 0 ? m.WH : m.H;
        const float fitH = Height;
        int vw = (int)MathF.Ceiling((Width + Pad * 2) * sc);
        int vh = (int)MathF.Ceiling((fitH + Pad * 2) * sc);
        int padPx = (int)MathF.Round(Pad * sc);
        int cx = wx + ww - (int)MathF.Round((Width + 16) * sc);
        int cy = wy + wh - (int)MathF.Round((fitH + 16) * sc);
        int vx = Math.Clamp(cx - padPx, m.X, Math.Max(m.X, m.X + m.W - vw));
        int vy = Math.Clamp(cy - padPx, m.Y, Math.Max(m.Y, m.Y + m.H - vh));
        return (vx, vy, vw, vh);
    }

    public void Draw(View v, Canvas c, Ui ui)
    {
        var (a, b) = desk.Colors(v.Mon);
        TaskSys T = shell.Tasks;
        Data dt = desk.Data;
        double dur = C.ReducedMotion ? .08 : .16;
        float k = Math.Clamp((float)((app.Now - openAt) / dur), 0, 1);
        float e = 1 - (1 - k) * (1 - k);
        Moving = k < 1;
        if (Moving) v.Slide = true;

        float px = Pad, py = Pad + (C.ReducedMotion ? 0 : (1 - e) * 10);
        c.Alpha = e;
        Theme.SurfaceL2(c, px, py, Width, Height, Theme.RadiusOverlay, a, b, app.Lite, C.Glow);
        ui.Button(c, "qpsheet", px, py, Width, Height, null);

        const float M = 18;
        float ix = px + M, iw = Width - M * 2;

        DrawHeader(c, ui, px, py, ix, iw, a, b);
        DrawProfiles(c, ui, ix, py + 90, iw);
        DrawActions(c, ui, ix, py + 180, iw);
        DrawMediaAudio(c, ui, T, dt, ix, py + 276, iw);
        DrawTelemetry(c, dt, ix, py + 452, iw);
        var saver = app.Saver;
        float top = py + 506;
        bool enabled = !app.SafeMode && !app.Report && !saver.Busy;
        bool needsSetup = !LaptopSaver.Selected(C) && !saver.Active && !saver.Recovery;
        void SetupSaver() { shell.CloseCenter(); desk.Panel.Show("saver"); }
        uint accent = saver.Warning ? Theme.StatusWarn : saver.Active ? Theme.StatusOk : Theme.AccentCyan;
        float h = ui.Button(c, "qpSaver", ix, top, iw - 38, 31, enabled ? needsSetup ? SetupSaver : app.ToggleSaver : null);
        c.Rect(ix, top, iw - 38, 31, 8, Col.A(accent, .1f + h * .1f));
        c.Icon(Ico.Battery, ix + 10, top + 6, 19, accent);
        string label = saver.Busy ? L("Застосування…", "Applying…") :
            !enabled ? L("Економія недоступна", "Power saver unavailable") :
            saver.Recovery || saver.Active ? L("Повернути налаштування", "Restore settings") :
            needsSetup ? L("Налаштувати економію", "Configure saver") : L("Увімкнути економію", "Enable power saver");
        c.Text(label, ix + 38, top + 20, 12, Theme.InkPrimary, 2, 0, iw - 123);
        if (saver.Warning) c.Icon(Ico.Warn, ix + iw - 68, top + 7, 16, accent);
        else if (saver.Active) c.Icon(Ico.Check, ix + iw - 68, top + 7, 16, accent);
        DrawHeadBtn(c, ui, "qpSaverSetup", ix + iw - 32, top, Ico.Sliders, false, SetupSaver);

        c.Rect(ix, py + Height - 46, iw, 1, .5f, Theme.BorderHairline);
        DrawFooter(v, c, ui, px, py, ix, iw);

        c.Alpha = 1;
        app.P.Shape(v, new[] { Pad, Pad, Width, Height });
    }

    /// <summary>The live header: a wash of the colours of the running scene, the datum tick, the profile status and the name of the scene in the mono voice.</summary>
    void DrawHeader(Canvas c, Ui ui, float px, float py, float ix, float iw, uint a, uint b)
    {
        c.Grad(px + 1, py + 1, Width - 2, 80, Theme.RadiusOverlay - 1, Col.A(a, .26f), Col.A(b, .03f), 0);
        c.Rect(ix, py + 16, 28, Theme.DatumTick, 1.5f, Theme.AccentCyan);
        c.Text("Yamato", ix, py + 42, 17, Theme.InkPrimary, 3, 0, iw - 130);
        uint statusCol = desk.Prof.AutoHold ? Theme.AccentViolet : desk.Prof.LastAuto ? Theme.AccentCyan : Theme.InkSecondary;
        c.Text(desk.Prof.StatusText(), ix, py + 60, 11.5f, statusCol, 1, 0, iw - 130);
        var scene = Scenes.Find(C.Scene);
        string sceneName = C.Scene == "own" ? L("своє зображення", "custom media") : (C.En ? scene.En : scene.Ua);
        c.Text(sceneName.ToUpperInvariant(), ix, py + 76, 10, Col.A(Theme.InkMuted, .95f), Theme.MonoW, 0, iw - 130, 0.4f);

        float rx = px + Width - 18, by = py + 22;
        DrawHeadBtn(c, ui, "qpset", rx - 32, by, Ico.Gear, false, () => { shell.CloseCenter(); desk.Panel.Show(); });
        if (desk.Panel.Upd.New != null) c.Dot(rx - 4, by + 4, 4.5f, Theme.AccentCyan);   // a new version waits in the settings
        DrawHeadBtn(c, ui, "qppal", rx - 70, by, Ico.Search, false, () => shell.OpenCenter("pal"));
        DrawHeadBtn(c, ui, "qphold", rx - 108, by, Ico.Lock, desk.Prof.AutoHold, () => desk.Command("autohold"));
        c.Rect(ix, py + 88, iw, 1, .5f, Theme.BorderHairline);
    }

    static void DrawHeadBtn(Canvas c, Ui ui, string id, float x, float y, string ico, bool on, Action click)
    {
        float hv = ui.Button(c, id, x, y, 32, 32, click);
        uint bg = on ? Theme.AccentCyanSoft : Col.A(Theme.BgAbyss, .55f + hv * .2f);
        uint bd = on ? Theme.AccentCyan : hv > 0 ? Theme.BorderSubtle : Theme.BorderHairline;
        c.Rect(x, y, 32, 32, Theme.RadiusSlab, bg);
        c.Line(x, y, 32, 32, Theme.RadiusSlab, 1, bd);
        c.Icon(ico, x + 8, y + 8, 16, on ? Theme.AccentCyan : Theme.InkSecondary);
    }

    /// <summary>One hairline slab cut into equal cells (not a row of separate cards); the lit cell carries a 3 px datum tick on top.</summary>
    static void Slab(Canvas c, float x, float y, float w, float h, int n)
    {
        c.Rect(x, y, w, h, Theme.RadiusSlab, Theme.SlabFill);
        c.Line(x, y, w, h, Theme.RadiusSlab, 1, Theme.SlabHairline);
        for (int i = 1; i < n; i++) c.Rect(x + w * i / n, y + 10, 1, h - 20, 0, Col.A(Theme.BorderHairline, .8f));
    }

    void DrawProfiles(Canvas c, Ui ui, float ix, float y, float iw)
    {
        float browse = ui.Button(c, "qpPresets", ix, y - 7, 135, 25, () => { shell.CloseCenter(); desk.Panel.Show("presets"); });
        c.Text(L("УСІ ПРЕСЕТИ →", "ALL PRESETS →"), ix, y + 10, 11, browse > 0 ? Theme.InkPrimary : Theme.AccentCyan, 2, 0, iw - 110, .65f);
        if (desk.Prof.AutoHold || desk.Prof.LastAuto)
        {
            string tag = desk.Prof.AutoHold ? L("авто на паузі", "auto held") : L("авто-правило", "auto rule");
            c.Text(tag, ix + iw, y + 10, 10, desk.Prof.AutoHold ? Theme.AccentViolet : Theme.AccentCyan, Theme.MonoW, 2, 140);
        }

        var items = desk.Prof.QuickItems();
        int n = Math.Max(1, Math.Min(5, items.Count));
        float gy = y + 20, th = 58, cw = iw / n;
        Slab(c, ix, gy, iw, th, n);
        for (int i = 0; i < items.Count && i < 5; i++)
        {
            var q = items[i];
            float tx = ix + i * cw;
            float hv = ui.Button(c, "qppr" + i, tx, gy, cw, th, () =>
            {
                if (q.Existing != null) desk.Prof.Go(q.Existing);
                else desk.Prof.ApplySet(q.TplId);
            });
            if (q.Active) { c.Rect(tx + 1, gy + 1, cw - 2, th - 2, Theme.RadiusSlab - 1, Theme.AccentCyanSoft); c.Rect(tx + 8, gy, cw - 16, Theme.DatumTick, 1.5f, Theme.AccentCyan); }
            else if (hv > 0) c.Rect(tx + 1, gy + 1, cw - 2, th - 2, Theme.RadiusSlab - 1, Theme.BgSurfaceHover);
            if (q.AutoRule) c.Dot(tx + cw - 9, gy + 11, 2.5f, Theme.AccentViolet);
            c.Icon(q.Icon, tx + cw / 2 - 9, gy + 11, 18, q.Active ? Theme.AccentCyan : Theme.InkSecondary);
            c.Text(q.Name, tx + cw / 2, gy + 47, 10.5f, q.Active ? Theme.InkPrimary : Theme.InkSecondary, q.Active ? 2 : 1, 1, cw - 6);
        }
    }

    void DrawActions(Canvas c, Ui ui, float ix, float y, float iw)
    {
        c.Text(L("ДІЇ СТОЛУ", "DESKTOP"), ix, y + 10, 10, Theme.InkMuted, Theme.MonoBoldW, 0, iw, 0.8f);
        // the tiles come from the one list of commands (Commands.cs): the same words and the same action as the palette and the tray
        var acts = Array.ConvertAll(Commands.QuickPanel, id =>
        {
            CommandDef d = Commands.Get(id);
            return (id: "qp" + id, title: Commands.Short(desk, d), ico: Commands.IconOf(desk, d), on: Commands.IsOn(desk, id), act: (Action)(() => { if (!d.Keep) shell.CloseCenter(); desk.Command(id); }));
        });
        float gy = y + 20, th = 62, cw = iw / acts.Length;
        Slab(c, ix, gy, iw, th, acts.Length);
        for (int i = 0; i < acts.Length; i++)
        {
            var a = acts[i];
            float tx = ix + i * cw;
            float hv = ui.Button(c, a.id, tx, gy, cw, th, a.act);
            if (a.on) { c.Rect(tx + 1, gy + 1, cw - 2, th - 2, Theme.RadiusSlab - 1, Theme.AccentVioletSoft); c.Rect(tx + 8, gy, cw - 16, Theme.DatumTick, 1.5f, Theme.AccentViolet); }
            else if (hv > 0) c.Rect(tx + 1, gy + 1, cw - 2, th - 2, Theme.RadiusSlab - 1, Theme.BgSurfaceHover);
            c.Icon(a.ico, tx + cw / 2 - 9, gy + 11, 18, a.on ? Theme.AccentViolet : Theme.InkSecondary);
            c.Text(a.title, tx + cw / 2, gy + 49, 10.8f, a.on ? Theme.InkPrimary : Theme.InkSecondary, a.on ? 2 : 1, 1, cw - 6);
        }
    }

    /// <summary>A compact read-only status strip (CPU / GPU / RAM) in the mono voice: it is a glance, the deep view stays in the PC widget.</summary>
    void DrawTelemetry(Canvas c, Data dt, float ix, float y, float iw)
    {
        c.Text(L("СТАН ПК", "PC STATE"), ix, y + 10, 10, Theme.InkMuted, Theme.MonoBoldW, 0, iw, 0.8f);
        var cells = new (string n, float v, uint col)[] { ("CPU", dt.Cpu, Theme.AccentCyan), ("GPU", dt.Gpu, Theme.AccentViolet), ("RAM", dt.Ram, Theme.StatusOk) };
        float gy = y + 20, cw = iw / 3;
        for (int i = 0; i < 3; i++)
        {
            var q = cells[i]; float tx = ix + i * cw + (i == 0 ? 0 : 10), w = cw - (i == 0 || i == 2 ? 10 : 20) + (i == 1 ? 0 : 0);
            bool ok = float.IsFinite(q.v) && q.v >= 0 && dt.SensorsCurrent; float f = ok ? Math.Clamp(q.v, 0, 1) : 0;
            c.Text(q.n, tx, gy + 11, 10, Theme.InkMuted, Theme.MonoW, 0, w, 0.5f);
            c.Text(ok ? (int)(100 * f + .5f) + "%" : "–", tx + w, gy + 13, 14, f > .9f ? Theme.StatusError : Theme.InkPrimary, Theme.MonoBoldW, 2, w);
            c.Rect(tx, gy + 22, w, 3, 1.5f, Theme.BgAbyss);
            if (f > 0.01f) c.Rect(tx, gy + 22, MathF.Max(3, w * f), 3, 1.5f, f > .9f ? Theme.StatusError : q.col);
        }
    }
    void DrawMediaAudio(Canvas c, Ui ui, TaskSys T, Data dt, float ix, float y, float iw)
    {
        var outs = T?.Outs ?? new List<TOut>();
        TOut curOut = outs.Count > 0 ? (outs.Find(o => o.Def) ?? outs[0]) : null;
        c.Text(L("МЕДІА ТА ЗВУК", "MEDIA & AUDIO"), ix, y + 10, 10.5f, Theme.InkMuted, 2, 0, iw - 140, 1.0f);

        if (outs.Count > 0)
        {
            string pill = showOuts ? L("◀ Назад до медіа", "◀ Back to media") : (curOut?.Name ?? L("Вивід", "Output"));
            float pw = Math.Clamp(c.Measure(pill, 11, 2) + 22, 74, 166);
            float px = ix + iw - pw, py = y - 5;
            float hv = ui.Button(c, "qpouts", px, py, pw, 22, () => { showOuts = !showOuts; outScroll = 0; });
            c.Rect(px, py, pw, 22, 11, showOuts ? Theme.AccentCyanSoft : Col.A(Theme.BgSurfaceCard, .9f + hv * .1f));
            c.Line(px, py, pw, 22, 11, 1, showOuts ? Theme.AccentCyan : Theme.BorderHairline);
            c.Text(pill, px + pw / 2, py + 15, 11, showOuts ? Theme.AccentCyan : Theme.InkSecondary, 2, 1, pw - 14);
        }

        if (showOuts && outs.Count > 0)
        {
            float cy = y + 22, ch = 136;
            c.Rect(ix, cy, iw, ch, Theme.RadiusPanel, Theme.BgSurfaceCard);
            c.Line(ix, cy, iw, ch, Theme.RadiusPanel, 1, Theme.BorderSubtle);
            c.Text(L("Вивід звуку системи", "Audio output devices"), ix + 12, cy + 20, 12, Theme.InkSecondary, 2, 0, iw - 24);
            int maxRows = 3;
            outScroll = Math.Clamp(outScroll, 0, Math.Max(0, outs.Count - maxRows));
            for (int i = outScroll; i < outs.Count && i < outScroll + maxRows; i++)
            {
                TOut o = outs[i];
                string oid = o.Id;
                float ry = cy + 30 + (i - outScroll) * 33;
                float hv = ui.Button(c, "qpout" + i, ix + 8, ry, iw - 16, 30, () => { T?.UseOut(oid); });
                c.Rect(ix + 8, ry, iw - 16, 30, Theme.RadiusCard, o.Def ? Theme.AccentCyanSoft : Col.A(Col.White, hv * .08f));
                if (o.Def) c.Line(ix + 8, ry, iw - 16, 30, Theme.RadiusCard, 1, Theme.AccentCyan);
                string oico = o.Kind == 1 ? Ico.Phones : o.Kind == 2 ? Ico.Screen : Ico.Vol;
                c.Icon(oico, ix + 16, ry + 7, 16, o.Def ? Theme.AccentCyan : Theme.InkSecondary);
                c.Text(o.Name, ix + 40, ry + 20, 12.5f, o.Def ? Theme.InkPrimary : Theme.InkSecondary, o.Def ? 2 : 1, 0, iw - 74);
                if (o.Def) c.Icon(Ico.Check, ix + iw - 30, ry + 7, 16, Theme.AccentCyan);
            }
            return;
        }

        // 1) SMTC Media mini-card
        float my = y + 22, mh = 68;
        c.Rect(ix, my, iw, mh, Theme.RadiusPanel, Theme.BgSurfaceCard);
        c.Line(ix, my, iw, mh, Theme.RadiusPanel, 1, Theme.BorderHairline);
        bool hasTrack = dt.Title != "";
        c.Rect(ix + 10, my + 13, 42, 42, 10, hasTrack ? Theme.AccentCyanSoft : Theme.BgSurfaceSubtle);
        c.Icon(Ico.Music, ix + 22, my + 25, 18, dt.Playing ? Theme.AccentCyan : Theme.InkSecondary);

        string mTitle = hasTrack ? dt.Title : L("Нічого не грає", "Nothing playing");
        string mSub = hasTrack ? (dt.Artist != "" ? dt.Artist : L("Активна медіа-сесія", "Active media session")) : L("Запустіть трек або відео", "Start any media player");
        float tw = iw - 170;
        c.Text(mTitle, ix + 62, my + 30, 13, hasTrack ? Theme.InkPrimary : Theme.InkSecondary, hasTrack ? 2 : 1, 0, tw);
        c.Text(mSub, ix + 62, my + 48, 11.5f, Theme.InkMuted, 1, 0, tw);

        float bx = ix + iw - 100, by = my + 20;
        DrawTransport(c, ui, "qpmprev", bx, by, Ico.Prev, false, hasTrack, () => dt.Cmd("prev"));
        DrawTransport(c, ui, "qpmplay", bx + 32, by, dt.Playing ? Ico.Pause : Ico.Play, true, hasTrack, () => dt.Cmd("play"));
        DrawTransport(c, ui, "qpmnext", bx + 64, by, Ico.Next, false, hasTrack, () => dt.Cmd("next"));

        // 2) Master Volume + output status
        float vy = y + 98, vh = 60;
        c.Rect(ix, vy, iw, vh, Theme.RadiusPanel, Theme.BgSurfaceCard);
        c.Line(ix, vy, iw, vh, Theme.RadiusPanel, 1, Theme.BorderHairline);
        float vol = T == null || T.Vol < 0 ? 0 : Math.Clamp(T.Vol, 0, 1);
        bool mute = T != null && T.Mute;

        float mhBtn = ui.Button(c, "qpmute", ix + 8, vy + 7, 28, 28, () => T?.SetMute(!T.Mute));
        c.Rect(ix + 8, vy + 7, 28, 28, 8, mute ? Col.A(Theme.StatusWarn, .2f) : Col.A(Col.White, mhBtn * .09f));
        c.Icon(mute || vol == 0 ? Ico.Mute : Ico.Vol, ix + 14, vy + 13, 16, mute ? Theme.StatusWarn : Theme.InkPrimary);

        float sx = ix + 44, sw = iw - 102, sy = vy + 21;
        float sh = ui.Button(c, "qpvol", sx - 6, sy - 13, sw + 12, 26, null, (p, _) =>
        {
            if (T == null) return;
            float nv = Math.Clamp((p * (sw + 12) - 6) / sw, 0, 1);
            T.SetVol(nv);
            if (T.Mute && nv > 0) T.SetMute(false);
        });
        c.Rect(sx, sy - 3, sw, 6, 3, Theme.BgBase);
        float fillW = mute ? 0 : sw * vol;
        if (fillW > 2) c.Grad(sx, sy - 3, MathF.Max(6, fillW), 6, 3, Theme.AccentCyan, Theme.AccentViolet, 0);
        c.Dot(sx + fillW, sy, 6.5f + sh * 1.5f, Theme.InkPrimary);

        string pct = T == null || T.Vol < 0 ? "–" : ((int)(vol * 100 + .5f)) + "%";
        c.TextT(pct, ix + iw - 12, sy + 5, 12, Theme.InkPrimary, 2, 2);

        string outLabel = curOut != null ? curOut.Name : L("Звук системи", "System sound");
        string outIco = curOut?.Kind == 1 ? Ico.Phones : curOut?.Kind == 2 ? Ico.Screen : Ico.Vol;
        float oh = ui.Button(c, "qpoutrow", ix + 8, vy + 36, iw - 16, 20, outs.Count > 0 ? () => { showOuts = true; outScroll = 0; } : null);
        if (oh > 0 && outs.Count > 0) c.Rect(ix + 8, vy + 36, iw - 16, 20, 6, Theme.BgSurfaceHover);
        c.Icon(outIco, ix + 16, vy + 40, 12, Theme.InkMuted);
        c.Text(outLabel, ix + 34, vy + 50, 11, Theme.InkSecondary, 1, 0, iw - 54);
    }

    static void DrawTransport(Canvas c, Ui ui, string id, float x, float y, string ico, bool primary, bool active, Action click)
    {
        float hv = ui.Button(c, id, x, y, 28, 28, click);
        uint bg = primary && active ? Col.A(Theme.AccentCyan, .24f + hv * .12f) : Col.A(Theme.BgSurfaceSubtle, .9f + hv * .1f);
        uint fg = primary && active ? Theme.AccentCyan : active ? Theme.InkPrimary : Theme.InkMuted;
        c.Dot(x + 14, y + 14, 14, bg);
        c.Icon(ico, x + 7, y + 7, 14, fg);
    }

    void DrawFooter(View v, Canvas c, Ui ui, float px, float py, float ix, float iw)
    {
        float sy = py + Height - 38, sw = 210, sh = 26;
        c.Rect(ix, sy, sw, sh, Theme.RadiusSlab, Theme.SlabFill);
        for (int i = 0; i < 3; i++)
        {
            int mode = i;
            bool on = C.PowerMode == mode;
            float tx = ix + i * sw / 3;
            float hv = ui.Button(c, "qpMode" + i, tx, sy, sw / 3, sh, () =>
            {
                if (C.PowerMode == mode) return;
                desk.Remember("Режим графіки", "Graphics mode");
                C.SetPower(mode); app.Save();
            });
            if (on || hv > 0) c.Rect(tx, sy, sw / 3, sh, 6, on ? Theme.AccentCyanSoft : Theme.BgSurfaceHover);
            c.Text(C.ModeName(mode), tx + sw / 6, sy + 17, 11.5f, on ? Theme.AccentCyan : Theme.InkSecondary, 2, 1, sw / 3 - 4);
        }
        string status = $"{app.EffectiveFps(v.Mon, false)} FPS";
        c.Text(status, ix + iw, sy + 17, 10.5f, Theme.InkMuted, Theme.MonoW, 2, iw - sw - 12, 0.3f);
    }

    public void Input(View v, Ui ui, Ev e, float x, float y, int n)
    {
        TaskSys T = shell.Tasks;
        switch (e)
        {
            case Ev.Key:
                if (n == 6) shell.CloseCenter();
                break;
            case Ev.Leave:
                if (n == 2) shell.CloseCenter();
                else ui.Leave();
                break;
            case Ev.Move:
                ui.Move(x, y);
                app.P.Cursor(ui.Hot != "" && ui.Hot != "qpsheet" ? 1 : 0);
                break;
            case Ev.Down:
                ui.Press(x, y);
                break;
            case Ev.Up:
                ui.Release(x, y);
                break;
            case Ev.Wheel:
                if (showOuts && T != null && T.Outs.Count > 3)
                    outScroll = Math.Clamp(outScroll - n, 0, Math.Max(0, T.Outs.Count - 3));
                else if (y >= Pad + 278 && y <= Pad + 440 && T != null)
                    T.SetVol(Math.Clamp(T.Vol + n * .04f, 0, 1));
                break;
        }
    }
}
