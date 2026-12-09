using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Quick Panel (Control Center) overlay: independent of Dock and Top Bar (380x560 dp, Material L2).</summary>
sealed class QuickPanel
{
    public const float Width = 380, Height = 560, Pad = 24;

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

    public static (int x, int y, int w, int h) PlaceView(View m)
    {
        float sc = m.Scale > 0 ? m.Scale : 1;
        int vw = (int)MathF.Ceiling((Width + Pad * 2) * sc);
        int vh = (int)MathF.Ceiling((Height + Pad * 2) * sc);
        int padPx = (int)MathF.Round(Pad * sc);
        int wx = m.WW > 0 ? m.WX : m.X, wy = m.WW > 0 ? m.WY : m.Y, ww = m.WW > 0 ? m.WW : m.W, wh = m.WH > 0 ? m.WH : m.H;
        int cx = wx + ww - (int)MathF.Round((Width + 16) * sc);
        int cy = wy + wh - (int)MathF.Round((Height + 16) * sc);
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
        Theme.SurfaceL2(c, px, py, Width, Height, Theme.RadiusOverlay, a, b, C.LiteGlass, C.Glow);
        ui.Button(c, "qpsheet", px, py, Width, Height, null);

        const float M = 18;
        float ix = px + M, iw = Width - M * 2;

        DrawHeader(c, ui, px, py, ix, iw);
        c.Rect(ix, py + 72, iw, 1, .5f, Theme.BorderHairline);

        DrawProfiles(c, ui, ix, py + 82, iw);
        DrawActions(c, ui, ix, py + 220, iw);
        DrawMediaAudio(c, ui, T, dt, ix, py + 348, iw);

        c.Rect(ix, py + 514, iw, 1, .5f, Theme.BorderHairline);
        DrawFooter(v, c, ui, px, py, ix, iw);

        c.Alpha = 1;
        app.P.Shape(v, new[] { Pad, Pad, Width, Height });
    }

    void DrawHeader(Canvas c, Ui ui, float px, float py, float ix, float iw)
    {
        c.Text("Yamato · " + L("Керування", "Control"), ix, py + 34, 15.5f, Theme.InkPrimary, 3, 0, iw - 116);
        uint statusCol = desk.Prof.AutoHold ? Theme.AccentViolet : desk.Prof.LastAuto ? Theme.AccentCyan : Theme.InkSecondary;
        c.Text(desk.Prof.StatusText(), ix, py + 53, 12, statusCol, 1, 0, iw - 116);

        float rx = px + Width - 18, by = py + 22;
        DrawHeadBtn(c, ui, "qpset", rx - 32, by, Ico.Gear, false, () => { shell.CloseCenter(); desk.Panel.Show(); });
        DrawHeadBtn(c, ui, "qppal", rx - 70, by, Ico.Search, false, () => shell.OpenCenter("pal"));
        DrawHeadBtn(c, ui, "qphold", rx - 108, by, Ico.Lock, desk.Prof.AutoHold, () => desk.Prof.ToggleAutoHold());
    }

    static void DrawHeadBtn(Canvas c, Ui ui, string id, float x, float y, string ico, bool on, Action click)
    {
        float hv = ui.Button(c, id, x, y, 32, 32, click);
        uint bg = on ? Theme.AccentCyanSoft : Col.A(Theme.BgSurfaceCard, .86f + hv * .14f);
        uint bd = on ? Theme.AccentCyan : hv > 0 ? Theme.BorderSubtle : Theme.BorderHairline;
        c.Rect(x, y, 32, 32, 9, bg);
        c.Line(x, y, 32, 32, 9, 1, bd);
        c.Icon(ico, x + 8, y + 8, 16, on ? Theme.AccentCyan : Theme.InkSecondary);
    }

    void DrawProfiles(Canvas c, Ui ui, float ix, float y, float iw)
    {
        c.Text(L("ПРОФІЛІ · КОНТЕКСТ", "PROFILES · CONTEXT"), ix, y + 10, 10.5f, Theme.InkMuted, 2, 0, iw - 90, 1.0f);
        if (desk.Prof.AutoHold || desk.Prof.LastAuto)
        {
            string tag = desk.Prof.AutoHold ? L("Авто на паузі", "Auto held") : L("Авто-правило", "Auto rule");
            c.Text(tag, ix + iw, y + 10, 10.5f, desk.Prof.AutoHold ? Theme.AccentViolet : Theme.AccentCyan, 2, 2, 90);
        }

        var items = desk.Prof.QuickItems();
        float tw = (iw - 8) / 2, th = 50, gy = y + 20;
        for (int i = 0; i < items.Count && i < 4; i++)
        {
            var q = items[i];
            float tx = ix + (i % 2) * (tw + 8), ty = gy + (i / 2) * (th + 8);
            float hv = ui.Button(c, "qppr" + i, tx, ty, tw, th, () =>
            {
                if (q.Existing != null) desk.Prof.Go(q.Existing);
                else desk.Prof.FromTpl(q.TplId);
            });
            uint bg = q.Active ? Col.A(Theme.AccentCyan, .14f + hv * .06f) : hv > 0 ? Theme.BgSurfaceHover : Theme.BgSurfaceCard;
            uint bd = q.Active ? Theme.AccentCyan : hv > 0 ? Theme.BorderSubtle : Theme.BorderHairline;
            c.Rect(tx, ty, tw, th, Theme.RadiusRow, bg);
            c.Line(tx, ty, tw, th, Theme.RadiusRow, 1, bd);
            c.Rect(tx + 9, ty + 10, 30, 30, 8, q.Active ? Theme.AccentCyanSoft : Theme.BgSurfaceSubtle);
            c.Icon(q.Icon, tx + 16, ty + 17, 16, q.Active ? Theme.AccentCyan : Theme.InkSecondary);
            c.Text(q.Name, tx + 46, ty + 23, 12.5f, Theme.InkPrimary, q.Active ? 2 : 1, 0, tw - 54);
            c.Text(q.Sub, tx + 46, ty + 39, 10.5f, q.Active ? Theme.AccentCyan : Theme.InkSecondary, 1, 0, tw - 54);
        }
    }

    void DrawActions(Canvas c, Ui ui, float ix, float y, float iw)
    {
        c.Text(L("ДІЇ СТОЛУ", "DESKTOP ACTIONS"), ix, y + 10, 10.5f, Theme.InkMuted, 2, 0, iw, 1.0f);
        var scene = Scenes.Find(C.Scene);
        string sceneName = C.Scene == "own" ? L("Своє зображення", "Custom media") : (C.En ? scene.En : scene.Ua);
        var acts = new (string id, string title, string sub, string ico, bool on, Action act)[]
        {
            ("qpedit", L("Редагувати стіл", "Edit desktop"), desk.EditMode ? L("Режим активний", "Active") : L("Рухати й змінювати", "Move & resize"), Ico.Pen, desk.EditMode, () => { shell.CloseCenter(); desk.Command("edit"); }),
            ("qpclean", C.CleanDesktop ? L("Показати віджети", "Show widgets") : L("Сховати віджети", "Hide widgets"), C.CleanDesktop ? L("Стіл очищено", "Hidden") : L("Видимі на столі", "Visible"), Ico.Eye, C.CleanDesktop, () => desk.Command("clean")),
            ("qpnext", L("Наступні шпалери", "Next wallpaper"), sceneName, Ico.Next, false, () => desk.Command("next")),
            ("qppause", app.BgPaused ? L("Фон на паузі", "BG paused") : L("Пауза фону", "Pause background"), app.BgPaused ? L("Натисни для старту", "Click to resume") : L("Економія GPU", "Save GPU"), app.BgPaused ? Ico.Play : Ico.Pause, app.BgPaused, () => desk.Command("pausebg")),
        };

        float tw = (iw - 8) / 2, th = 46, gy = y + 20;
        for (int i = 0; i < acts.Length; i++)
        {
            var a = acts[i];
            float tx = ix + (i % 2) * (tw + 8), ty = gy + (i / 2) * (th + 8);
            float hv = ui.Button(c, a.id, tx, ty, tw, th, a.act);
            uint bg = a.on ? Theme.AccentVioletSoft : hv > 0 ? Theme.BgSurfaceHover : Theme.BgSurfaceCard;
            uint bd = a.on ? Theme.AccentViolet : hv > 0 ? Theme.BorderSubtle : Theme.BorderHairline;
            c.Rect(tx, ty, tw, th, Theme.RadiusRow, bg);
            c.Line(tx, ty, tw, th, Theme.RadiusRow, 1, bd);
            c.Rect(tx + 9, ty + 9, 28, 28, 7, a.on ? Col.A(Theme.AccentViolet, .26f) : Theme.BgSurfaceSubtle);
            c.Icon(a.ico, tx + 15, ty + 15, 16, a.on ? Theme.AccentViolet : Theme.InkSecondary);
            c.Text(a.title, tx + 44, ty + 21, 12.2f, Theme.InkPrimary, a.on ? 2 : 1, 0, tw - 52);
            c.Text(a.sub, tx + 44, ty + 37, 10.5f, a.on ? Theme.AccentViolet : Theme.InkSecondary, 1, 0, tw - 52);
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
        float sh = ui.Button(c, "qpvol", sx - 6, sy - 13, sw + 12, 26, null, (p, _) => T?.SetVol(Math.Clamp((p * (sw + 12) - 6) / sw, 0, 1)));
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
        string mode = C.LiteGlass ? "Lite" : "L2";
        string status = v.Mon.Hz > 0 ? $"{v.Mon.W}×{v.Mon.H} · {v.Mon.Hz} Hz · {mode}" : $"{v.Mon.W}×{v.Mon.H} · {mode}";
        c.Text(status, ix, py + 538, 11.5f, Theme.InkMuted, 1, 0, iw - 126);

        string setLbl = L("Налаштування →", "Settings →");
        float sw = Math.Clamp(c.Measure(setLbl, 12, 2) + 20, 96, 134);
        float sx = px + Width - 18 - sw, sy = py + 520;
        float hv = ui.Button(c, "qpfset", sx, sy, sw, 28, () => { shell.CloseCenter(); desk.Panel.Show(); });
        if (hv > 0) c.Rect(sx, sy, sw, 28, 8, Theme.AccentCyanSoft);
        c.Text(setLbl, sx + sw / 2, sy + 18, 12, Theme.AccentCyan, 2, 1, sw - 8);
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
                else if (y >= Pad + 350 && y <= Pad + 510 && T != null)
                    T.SetVol(Math.Clamp(T.Vol + n * .04f, 0, 1));
                break;
        }
    }
}
