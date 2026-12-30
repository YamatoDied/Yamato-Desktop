using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>The desktop widgets: drawing (widgets, hover bar, layout hint, ghosts, stacks, the widget menu).</summary>
sealed partial class Desk
{
    /* ------------------------------------------------ drawing ------------------------------------------------ */
    public (uint a, uint b) Colors(View v)
    {
        switch (C.Palette) { case "two": return (C.C1, C.C2); case "mono": return (0xFFB8C4D8, 0xFF8794AC); }
        var d = Scenes.Find(App.SceneOf(v)); return App.SceneOf(v) == "own" ? (C.C1, C.C2) : (d.Accent, d.Accent2);
    }
    readonly List<float> box = new(); Ui ui;
    public void Draw(View v, Canvas c)
    {
        c.Soft = Scenes.Find(App.SceneOf(v)).Follow ? .17f : 0;
        ui = v.Ui ??= new Ui(App); ui.Begin(); box.Clear(); v.Slide = false; v.Dt = (float)Math.Clamp(App.Now - v.DrawAt, .004, .05); v.DrawAt = App.Now;
        c.Code = C.Skin == Look.Code; Theme.Cur = Theme.Desktop(C, Colors(v.Mon ?? v).a);   // the menus and the windows; every widget has its own style
        if (v == Panel.View) { Panel.Draw(c, ui); return; }
        if (Shell.Has(v)) { Shell.Draw(v, c, ui); return; }
        Grid g = GridFor(v); var (a, b) = Colors(v);
        if (Viz.Draw(v, c, C, a, b)) v.Slide = true;   // the spectrum at the bottom edge, under everything; Slide keeps the frames coming while it moves
        if (C.CleanDesktop && !editMode)
        {
            Toast(v, c);
            v.Boxes = box.ToArray();
            return;
        }
        (editInertUi ??= new Ui(App)).Begin(); pillQ.Clear();
        bool wantGrid = editMode || drag != null || resizing != null; gridA += ((wantGrid ? 1f : 0f) - gridA) * MathF.Min(1, v.Dt * (C.ReducedMotion ? 40 : 11)); if (MathF.Abs((wantGrid ? 1f : 0f) - gridA) < .02f) gridA = wantGrid ? 1 : 0; else v.Slide = true;
        if (gridA > .01f)   // while a widget is moved the blocks of the grid show, so it is clear where it will stand
        {
            uint gc = Col.A(0xFFFFFFFFu, .26f * gridA);   // a dot between the steps: a widget can stand from any of them to any other
            for (int j = 0; j <= g.Sy; j++) for (int i = 0; i <= g.Sx; i++) c.Dot(g.Px(i) - Gap / 2, g.Py(j) - Gap / 2, 1.1f, gc);
        }
        DrawGhosts(v, c, g, a, b);
        for (int pass = 0; pass < 2; pass++)
        {
            foreach (Place p in C.Places) if (ViewOf(p) == v && (p == drag || p == resizing) == (pass == 1) && (p == drag || p.X >= 0 && p.Y >= 0 && p.X + p.Sw <= g.Sx && p.Y + p.Sh <= g.Sy)) One(v, c, g, p, a, b);
        }
        foreach (var q in pillQ) Pill(v, c, g, q.p, q.idx, q.toolbar);
        if (peek != null && peekV == v && drag == null) PeekDraw(v, c, g, a, b);
        if (editMode && !CanUndo && drag == null && resizing == null && (v.Main || App.Views.Count > 0 && v == App.Views[0])) DrawLayoutHint(v, c);
        Toast(v, c);
        Tip(v, c, a, b);
        NewsPlate(v, c, g);
        if (menu != null && menuV == v) Menu(v, c, g, a, b);
        v.Boxes = box.ToArray();
    }
    static float Back(float t) { t -= 1; return 1 + t * t * (3.2f * t + 2.2f); }   // ease-out with a little overshoot
    /// <summary>the id of a button of the hover bar (tb?N) or of the corner grip (edrsN) belongs to the widget N</summary>
    static bool ToolOf(string id, int idx)
    {
        if (id.Length < 4) return false;
        if (id[0] == 't' && id[1] == 'b') return int.TryParse(id.AsSpan(3), out int n) && n == idx;
        if (id.StartsWith("edrs", StringComparison.Ordinal)) return int.TryParse(id.AsSpan(4), out int m) && m == idx;
        return false;
    }
    static float Rounding(in Grid g, int style) => style == 0 ? Theme.WidgetRadius(g.S) : g.S * Look.Round(style);
    static string BodyId(Place p, int idx) => p.Stk != null ? "wstack" + idx : "w" + p.Key + idx;
    void One(View v, Canvas c, in Grid g, Place p, uint a, uint b)
    {
        bool st = p.Stk != null; Widget w = Widget.Get(p.Shown); if (w == null) return;
        int idx = C.Places.IndexOf(p), style = StyleOf(p); float W = LenS(g, p.Sw), H = LenS(g, p.Sh); bool rm = C.ReducedMotion, dragging = p == drag, sizing = p == resizing, card = w.Card || st;
        Area ink = Ink(p, g, p.Sw, p.Sh); float tx = StandX(g, p.Ax, p.X, p.Sw, ink), ty = StandY(g, p.Ay, p.Y, p.Sh, ink);   // ink: what one sees of it, the box or only the digits of the clock
        if (!spots.TryGetValue(p, out Spot s)) spots[p] = s = new Spot { Born = App.Now + Math.Min(.6, Math.Max(0, idx) * .05) };   // a new widget pops in; the first ones one after another
        float dt = MathF.Min(v.Dt, .033f);
        bool heldX = dragging && p.Ax != 0 && MathF.Abs(tx - dx) <= Pull * 1.5f, heldY = dragging && p.Ay != 0 && MathF.Abs(ty - dy) <= Pull * 1.5f;   // the middle and the edges pull the widget itself like a magnet, so one feels where it stands
        if (!dragging) s.Mx = s.My = 0;
        if (dragging) { float k = rm ? 1 : MathF.Min(1, dt * 26); s.Mx += ((heldX ? tx - dx : 0) - s.Mx) * k; s.My += ((heldY ? ty - dy : 0) - s.My) * k; s.X = dx + s.Mx; s.Y = dy + s.My; s.Vx = s.Vy = 0; s.Set = true; }
        else if (!s.Set) { s.X = tx; s.Y = ty; s.Set = true; }
        else if (rm) { float k = MathF.Min(1, v.Dt * 28); s.X += (tx - s.X) * k; s.Y += (ty - s.Y) * k; if (MathF.Abs(tx - s.X) + MathF.Abs(ty - s.Y) < .4f) { s.X = tx; s.Y = ty; } else v.Slide = true; }
        else
        {   // a spring: the widget flies to its place and settles with a tiny overshoot
            s.Vx += ((tx - s.X) * 330f - s.Vx * 27f) * dt; s.Vy += ((ty - s.Y) * 330f - s.Vy * 27f) * dt; s.X += s.Vx * dt; s.Y += s.Vy * dt;
            if (MathF.Abs(tx - s.X) + MathF.Abs(ty - s.Y) < .35f && MathF.Abs(s.Vx) + MathF.Abs(s.Vy) < 8) { s.X = tx; s.Y = ty; s.Vx = s.Vy = 0; } else v.Slide = true;
        }
        string cid = BodyId(p, idx), hot = ui.Hot;
        bool act = hot == cid || ToolOf(hot, idx) || hot is "note" or "nowart" && p == hoverCover;
        bool lit = Lit; if (act && ctrl) v.Slide = true;   // Ctrl is held: look every frame if it still is
        float hvT = (act && lit || editMode) && drag == null && resizing == null && menu == null && !dragging && !sizing ? 1 : 0; float hk = MathF.Min(1, dt * (rm ? 40 : 13));
        s.Hv += (hvT - s.Hv) * hk; if (MathF.Abs(hvT - s.Hv) < .02f) s.Hv = hvT; else v.Slide = true;
        s.Lift += ((dragging ? 1f : 0f) - s.Lift) * MathF.Min(1, dt * (rm ? 40 : 16)); if (MathF.Abs((dragging ? 1f : 0f) - s.Lift) < .01f) s.Lift = dragging ? 1 : 0; else v.Slide = true;
        float born = rm ? 1 : (float)Math.Clamp((App.Now - s.Born) / .55, 0, 1); if (born < 1) v.Slide = true;
        float sc = (rm ? 1 : .88f + .12f * Back(born)) * (1 + .05f * s.Lift + .012f * s.Hv), ba = rm ? 1 : MathF.Min(1, born * 3.5f);
        float W2 = W * sc, H2 = H * sc, ox = s.X - (ink.L + ink.R) / 2 * (sc - 1), oy = s.Y - (ink.T + ink.B) / 2 * (sc - 1) - (heldY ? 0 : 8 * s.Lift);
        bool code = c.Code; var cur = Theme.Cur; c.Code = false; float r = Rounding(g, style);   // a corner is the one of its card, not the square one of the small things
        if (dragging) { float pulse = rm ? 1 : .75f + .25f * MathF.Sin((float)App.Now * 6); c.Rect(tx + ink.L, ty + ink.T, ink.W, ink.H, r, Col.A(Theme.AccentCyan, .13f * pulse)); c.Line(tx + ink.L, ty + ink.T, ink.W, ink.H, r, 2, Col.A(Theme.BorderFocus, .6f + .4f * pulse)); v.Slide = true; }
        if (dragging) Guides(v, c, g, p);
        if (s.Lift > .02f && card) { c.Alpha = ba; c.Shadow(ox + 8, oy + 20 * s.Lift, W2 - 16, H2, r * sc, 30 * s.Lift + 6, Col.A(0xFF000000, .5f * s.Lift)); }
        bool inert = editMode || dragging || sizing;
        c.Code = style == Look.Code; Theme.Cur = Theme.Desktop(C, a, style);
        float hov = ui.Button(c, cid, s.X + ink.L, s.Y + ink.T, ink.W, ink.H, editMode ? null : () => Tap(v, p)); if (!lit && !editMode) hov = 0; box.Add(s.X + ink.L); box.Add(s.Y + ink.T); box.Add(ink.W); box.Add(ink.H);
        c.Alpha = ba * p.Opacity / 100f; c.Dx = ox; c.Dy = oy; r *= sc;
        if (card) Look.Card(c, style, W2, H2, r, hov, dragging, a, b, C.Glow, App.Lite);
        var (ia, ib) = Look.Ink(style, a, b); var d = new Draw { C = c, Ui = inert ? editInertUi : ui, App = App, Data = Data, W = W2, H = H2, Bw = p.W, Bh = p.H, S = g.S / 172f * sc * ZoomOf(g, p), A = ia, B = ib, Hover = hov, Style = style, R = r, Light = !w.Card && s.Light };
        c.Shade = card ? Look.Shade(style) : 0; if (!st) w.Draw(d); else Stack(v, c, p, s, d, r);
        c.Shade = 0; c.NoClip(); c.Alpha = 1;
        if (s.Hv > .02f && !sizing && !dragging)
        {
            bool sq = c.Code; c.Code = false; c.Line(ink.L * sc, ink.T * sc, ink.W * sc, ink.H * sc, r, 1.25f, Col.A(p.Pinned ? Theme.InkMuted : Theme.BorderFocus, s.Hv * (act ? .86f : .38f))); c.Code = sq;
        }
        if (C.Titles && card && !dragging)   // the name under the widget, like on the home screen of a phone
        {
            string nm = st ? C.T("Стопка", "Stack") : C.En ? w.En : w.Ua; c.Text(nm, W / 2, H + 14.5f, 11.5f, 0x90000000, 2, 1, W); c.Text(nm, W / 2, H + 13.5f, 11.5f, Theme.InkPrimary, 2, 1, W);
        }
        c.Dx = c.Dy = 0; c.NoClip(); c.Alpha = 1; c.Code = code; Theme.Cur = cur;
        if (sizing)
        {
            // Draw above the old card so a smaller preview and its size label remain visible.
            int gw = Place.Steps(resW, resZ), gh = Place.Steps(resH, resZ); var (hx, hy) = Held(g, p, gw, gh);
            var to = AreaAt(g, new Place { Key = p.Key, Stk = p.Stk, W = resW, H = resH, Zoom = resZ, Ax = p.Ax, Ay = p.Ay, Style = p.Style }, hx, hy, gw, gh); float rx = to.L, ry = to.T, rw = to.W, rh = to.H;
            c.Rect(rx, ry, rw, rh, r, Theme.AccentCyanSoft);
            c.Line(rx, ry, rw, rh, r, 2, Theme.AccentCyan);
            string label = resZ == 100 ? $"{resW}×{resH}" : $"{resW}×{resH} · {resZ}%";
            float bw = c.Measure(label, 13, 2) + 22;
            c.Rect(rx + (rw - bw) / 2, ry + rh - 36, bw, 26, 8, Theme.BgElevated);
            c.Text(label, rx + rw / 2, ry + rh - 18, 13, Theme.AccentCyan, 2, 1);
        }
        if (s.Hv > .02f && drag == null && resizing == null && menu == null) pillQ.Add((p, idx, !editMode || act));
    }
    /// <summary>may a widget light up and show its buttons under the mouse now? (Config.HoverMode)</summary>
    bool Lit => C.HoverMode switch { 0 => true, 1 => Panel.View != null, 2 => ctrl = App.P.CtrlHeld, _ => false };
    // Fixed targets keep the buttons under the pointer as hover changes.
    void Pill(View v, Canvas c, in Grid g, Place p, int idx, bool toolbar)
    {
        Spot s = spots[p]; float u = UiZoom; c.Magnify(u);
        Area k = Ink(p, g, p.Sw, p.Sh); float w = k.W / u, h = k.H / u, px = (s.X + k.L) / u, py = (s.Y + k.T) / u, sw = v.LW / u;
        bool canSize = !p.Pinned;
        // Keep the handles visible in grid mode, with only the hovered card's toolbar expanded.
        c.Alpha = s.Hv;
        if (canSize)
        {
            float gx = MathF.Round(px + w - 19), gy = MathF.Round(py + h - 19);
            float hover = ui.Button(c, "edrs" + idx, gx, gy, 28, 28, null);
            Take(c, gx, gy, 28, 28);
            uint ink = Col.Mix(Theme.InkPrimary, Theme.AccentCyan, hover);
            c.Dot(gx + 14, gy + 14, 12, Theme.BgElevated);
            c.Hand(gx + 18, gy + 8, gx + 8, gy + 18, 1.8f, ink);
            c.Hand(gx + 19, gy + 14, gx + 14, gy + 19, 1.8f, ink);
        }
        if (!toolbar) { c.Alpha = 1; c.Magnify(1); return; }
        const float size = 30, gap = 2, height = 38;
        bool canGo = App.Views.Count > 1 && !p.Pinned && !OnAll(p);
        float width = 70 + (canSize ? 32 : 0) + (canGo ? 32 : 0);
        float x = MathF.Round(Math.Clamp(px + (w - width) / 2, 6, MathF.Max(6, sw - width - 6)));
        // In grid mode the row above can have a grip extending 9 dp into the 18 dp gap.
        float y = MathF.Round(MathF.Max(4, py - (editMode ? Gap - 10 : height - 6)));
        BarSurface(c, x, y, width, height, 13);
        ui.Button(c, "tbb" + idx, x, y, width, height, null);
        Take(c, x, y, width, height);
        float bx = x + 4;
        void Tool(string id, string icon, string label, Action click, bool danger = false)
        {
            float hover = ui.Button(c, id, bx, y + 4, size, size, click);
            uint accent = danger ? Theme.StatusError : Theme.AccentCyan;
            if (hover > 0) c.Rect(bx, y + 4, size, size, 9, Col.A(accent, .18f * hover));
            c.Icon(icon, bx + 6, y + 10, 18, Col.Mix(Theme.InkPrimary, accent, hover));
            if (ui.Hot == id && hover > .78f)
            {
                float tw = c.Measure(label, 12.5f, 2) + 18, ty = y >= 36 ? y - 32 : y + height + 6;
                float tx = Math.Clamp(bx + (size - tw) / 2, 4, MathF.Max(4, sw - tw - 4));
                c.Rect(tx, ty, tw, 26, Theme.RadiusCard, Theme.BgElevated);
                c.Text(label, tx + tw / 2, ty + 17, 12.5f, Theme.InkPrimary, 2, 1);
            }
            bx += size + gap;
        }
        Tool("tbg" + idx, Ico.Gear, C.T("Налаштування", "Settings"), () => Settings(p));
        if (canSize) Tool("tbs" + idx, Ico.Size, C.T("Розмір", "Resize"), null);
        if (canGo) Tool("tbm" + idx, Ico.Screen, App.Views.Count == 2 ? C.T("На інший екран", "To the other screen") : C.T("На наступний екран", "To the next screen"), () => ShowOn(new List<Place> { p }, Next(v)));
        Tool("tbx" + idx, Ico.Close, C.T("Прибрати", "Remove"), () => Remove(p), danger: true);
        c.Alpha = 1; c.Magnify(1);
    }
    static void BarSurface(Canvas c, float x, float y, float w, float h, float radius)
    {
        c.Shadow(x, y + 5, w, h, radius, 18, 0x55000000);
        c.Rect(x, y, w, h, radius, Theme.BgElevated);
        c.Line(x, y, w, h, radius, 1, Theme.BorderHairline);
    }
    void DrawLayoutHint(View v, Canvas c)
    {
        string title = C.T("Редагування · Esc для виходу", "Editing · Esc to exit");
        string add = C.T("Додати віджет", "Add widget"), done = C.T("Готово", "Done");
        float aw = Theme.ButtonWidth(c, add, Ico.Plus), dw = Theme.ButtonWidth(c, done, Ico.Check);
        c.Magnify(UiZoom); float lw = v.LW / UiZoom;
        float width = MathF.Min(lw - 24, c.Measure(title, 14, 2) + aw + dw + 54), x = (lw - width) / 2;
        float bottom = (v.WH > 0 ? (v.WY - v.Y + v.WH) / v.Scale : v.LH) / UiZoom, y = bottom - BottomOf(false) - 74;
        BarSurface(c, x, y, width, 52, Theme.RadiusOverlay);
        ui.Button(c, "ebbar", x, y, width, 52, null);
        Take(c, x, y, width, 52);
        float rx = x + width - 8 - dw;
        if (width > aw + dw + 80) c.Text(title, x + 18, y + 31, 14, Theme.InkPrimary, 2, 0, width - aw - dw - 54);
        Theme.Button(c, ui, "ebdone", rx, y + 8, dw, 36, done, () => SetEditMode(false), Ico.Check, primary: true);
        Theme.Button(c, ui, "ebadd", rx - aw - 8, y + 8, aw, 36, add, () => Panel.Show("wid"), Ico.Plus);
        c.Magnify(1);
    }
    void DrawGhosts(View v, Canvas c, in Grid g, uint a, uint b)
    {
        for (int i = leaving.Count - 1; i >= 0; i--)
        {
            Ghost q = leaving[i]; float k = (float)((App.Now - q.T) / .3); if (k >= 1) { leaving.RemoveAt(i); continue; }
            v.Slide = true; if (q.V != v) continue; Widget w = Widget.Get(q.P.Shown); if (w == null) continue; bool stk = q.P.Stk != null;
            float W = LenS(g, q.P.Sw), H = LenS(g, q.P.Sh), sc = 1 - .07f * k, W2 = W * sc, H2 = H * sc; int style = StyleOf(q.P); float r = Rounding(g, style) * sc; bool code = c.Code; var cur = Theme.Cur; c.Code = style == Look.Code; Theme.Cur = Theme.Desktop(C, a, style);
            c.Alpha = 1 - k * k; c.Dx = q.X - (W2 - W) / 2; c.Dy = q.Y - (H2 - H) / 2 + 12 * k;
            if (w.Card || stk) Look.Card(c, style, W2, H2, r, 0, false, a, b, C.Glow, App.Lite);
            if (!stk) { var (ia, ib) = Look.Ink(style, a, b); c.Shade = w.Card ? Look.Shade(style) : 0; w.Draw(new Draw { C = c, Ui = editInertUi, App = App, Data = Data, W = W2, H = H2, Bw = q.P.W, Bh = q.P.H, S = g.S / 172f * sc * ZoomOf(g, q.P), A = ia, B = ib, Style = style, R = r }); }
            c.Shade = 0; c.Dx = c.Dy = 0; c.NoClip(); c.Alpha = 1; c.Code = code; Theme.Cur = cur;
        }
    }
    /// <summary>a stack: the widget shown (two while one slides up or down into the other) and a column of dots at the right edge</summary>
    void Stack(View v, Canvas c, Place p, Spot s, Draw d, float r)
    {
        int n = p.Stk.Count; p.At = Math.Clamp(p.At, 0, n - 1); if (s.K < 0) s.K = p.At;
        float k = MathF.Min(1, v.Dt * (C.ReducedMotion ? 26 : 13)); s.K += (p.At - s.K) * k; if (MathF.Abs(p.At - s.K) < .003f) s.K = p.At; else v.Slide = true;
        int i0 = (int)MathF.Floor(s.K); float f = s.K - i0, oy = c.Dy; c.Clip(0, 0, d.W, d.H);
        for (int j = 0; j < 2; j++)
        {
            int i = i0 + j; if (i < 0 || i >= n || j == 1 && f < .002f) continue; Widget m = Widget.Get(p.Stk[i]); if (m == null) continue;
            float t = i - s.K; c.Dy = oy + t * (d.H + 12); c.Alpha = 1 - MathF.Min(1, MathF.Abs(t)) * .7f; m.Draw(d);
        }
        c.Dy = oy; c.Alpha = 1; c.NoClip();
        if (n < 2) return;
        float sc = d.S, gap = 9 * sc, x = d.W - 8 * sc, y0 = d.H / 2 - (n - 1) * gap / 2;
        bool autoOn = p.Auto && !p.SmartHold;
        c.Icon(autoOn ? Ico.Bolt : Ico.Lock, x - 5 * sc, y0 - 15 * sc, 10 * sc, autoOn ? (p.Smart != "" ? Theme.AccentCyan : Col.A(Theme.AccentCyan, .65f)) : Col.A(Theme.InkSecondary, .75f));
        for (int i = 0; i < n; i++)
        {
            float on = MathF.Max(0, 1 - MathF.Abs(i - s.K));
            uint dc = Col.Mix(Col.A(Theme.InkMuted, .68f), autoOn ? Theme.AccentCyan : Theme.InkPrimary, on);
            c.Dot(x, y0 + i * gap, (2.2f + on * .9f) * sc, dc);
        }
    }
}
