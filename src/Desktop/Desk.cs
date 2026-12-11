using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>The widgets on the desktop: where they stand, how they are moved, the small menu of a widget.</summary>
sealed class Desk
{
    public readonly App App; readonly Config C; public Panel Panel; public readonly Data Data; public readonly Shell Shell; public readonly Profiles Prof;
    sealed class Spot { public float X, Y, K = -1, Vx, Vy, Hv, Lift; public bool Set, Light; public double Born; } readonly Dictionary<Place, Spot> spots = new();
    sealed class Ghost { public Place P; public float X, Y; public double T; public View V; } readonly List<Ghost> leaving = new(); List<(Place p, Spot s)> pre;   // widgets that are going away fade out; the ones that stay glide to their new places
    int lastGx = -1, lastGy = -1; View lastGv;   // the grid step the mouse was on last while dragging
    Place drag, menu, resizing; View dragV, menuV, resizeV; float dx, dy, px, py, menuX, menuY; bool pressed, moved, editMode, grab; int press = -1, resW, resH; string menuMode = ""; double gridT = -100;
    string tipText = ""; double tipStart, tipUntil;
    Ui editInertUi; float gridA; readonly List<(Place p, int idx)> pillQ = new();
    public const double StackCooldown = 15.0;
    public bool EditMode => editMode;
    public void ShowTip(string msg, double sec = 6) { tipText = msg ?? ""; tipStart = App.Now; tipUntil = App.Now + Math.Max(1, sec); App.Animate(.4); App.Changed(); }
    public Desk(App a) { App = a; C = a.C; Data = new Data(a); Panel = new Panel(a, this); Shell = new Shell(a, this); Prof = new Profiles(a, this); }
    public bool Moving(View v) => drag != null || resizing != null || v.Slide || v.Ui != null && v.Ui.Moving || v == Panel.View && Panel.Moving || v == Shell.Center && Shell.CenterMoving;

    /* ------------------------------------------------ the grid ------------------------------------------------ */
    public const float Gap = 18;
    /// <summary>a widget is W x H blocks big, but it stands on a finer grid: K steps per block (so it can stand in the middle between two blocks). Place.X / Y count steps</summary>
    public const int K = 4;   // a quarter of a block: a widget can be moved a little left / right / up (the user's wish, 2026-12-05)
    public struct Grid
    {
        public float S, X, Y; public int Nx, Ny, Sx, Sy;   // block size, where the grid begins, whole blocks across and down, the grid in steps
        public float St => (S + Gap) / K;                  // one step in pixels
        public float Px(int x) => X + x * St; public float Py(int y) => Y + y * St;
    }
    public static float Zoom = 1;   // Config.Zoom: the widgets bigger or smaller than the usual
    public static bool DockSpace;
    const float Side = 26, Top = 26, BottomNoDock = 26, BottomDock = 84;   // free edges of the screen
    public static float BottomOf(bool dockOn) => BottomNoDock;
    public static Grid GridOf(View v) => GridOf(v, DockSpace);
    public static Grid GridOf(View v, bool dockOn)
    {
        bool hasWork = v.WW > 0 && v.WH > 0;
        float wLeft = hasWork ? (v.WX - v.X) / v.Scale : 0;
        float wTop = hasWork ? (v.WY - v.Y) / v.Scale : 0;
        float wW = hasWork ? v.WW / v.Scale : v.LW;
        float wH = hasWork ? v.WH / v.Scale : v.LH;
        float bot = BottomOf(dockOn);
        float s = Math.Clamp(((wH - 150 + Gap) / 5 - Gap) * Zoom, 100, 240); var g = new Grid { S = s };
        float uw = MathF.Max(s * 2, wW - Side * 2), uh = MathF.Max(s * 2, wH - Top - bot);   // the steps cover the whole free screen, not only whole blocks
        g.Sx = Math.Max(2 * K, (int)((uw + Gap) / g.St)); g.Sy = Math.Max(2 * K, (int)((uh + Gap) / g.St)); g.Nx = g.Sx / K; g.Ny = g.Sy / K;
        g.X = wLeft + (wW - (g.Sx * g.St - Gap)) / 2; g.Y = wTop + Top + (uh - (g.Sy * g.St - Gap)) / 2; return g;
    }
    Grid GridFor(View v) { DockSpace = C.DockOn; return GridOf(v, C.DockOn); }
    static float Len(in Grid g, int n) => n * (g.S + Gap) - Gap;
    View ViewOf(Place p) { foreach (View v in App.Views) if (v.Id == p.Mon) return v; foreach (View v in App.Views) if (v.Main) return v; return App.Views.Count > 0 ? App.Views[0] : null; }
    bool Free(View v, in Grid g, int x, int y, int w, int h, Place not)
    {
        if (x < 0 || y < 0 || x + w * K > g.Sx || y + h * K > g.Sy) return false;
        foreach (Place p in C.Places) if (p != not && ViewOf(p) == v && Over(x, y, w, h, p)) return false;
        return true;
    }
    /// <summary>a widget of w x h blocks at x, y (steps) lies on p</summary>
    static bool Over(int x, int y, int w, int h, Place p) => x < p.X + p.W * K && p.X < x + w * K && y < p.Y + p.H * K && p.Y < y + h * K;
    bool Near(View v, int x, int y, int w, int h, Place not, out int rx, out int ry)
    {
        Grid g = GridFor(v); rx = ry = 0; int best = int.MaxValue;
        for (int j = 0; j < g.Sy; j++) for (int i = 0; i < g.Sx; i++) { int d = (i - x) * (i - x) + (j - y) * (j - y); if (d < best && Free(v, g, i, j, w, h, not)) { best = d; rx = i; ry = j; } }
        return best < int.MaxValue;
    }
    /// <summary>after the monitors changed: everything gets a place that exists and nothing lies on another widget</summary>
    public void Arrange()
    {
        if (spots.Count > 0) { var dead = new List<Place>(); foreach (var k in spots.Keys) if (!C.Places.Contains(k)) dead.Add(k); foreach (Place k in dead) spots.Remove(k); }
        Zoom = Math.Clamp(C.Zoom, 80, 125) / 100f; if (App.Views.Count == 0) return;
        if (C.Fresh && C.Places.Count == 0) First();
        bool seated = false;
        foreach (Place p in new List<Place>(C.Places))
        {
            View v = ViewOf(p); Grid g = GridFor(v); p.W = Math.Min(p.W, g.Nx); p.H = Math.Min(p.H, g.Ny);
            if (p.X == -1 && p.Y == -1) { seated = true; p.X = Math.Max(0, (g.Sx - p.W * K) / 2); p.Y = p.Key == "clock" ? (g.Ny > 3 ? K : 0) : g.Sy - p.H * K; }   // taken from the web version: the clock on top, the rest at the bottom
            if (Free(v, g, p.X, p.Y, p.W, p.H, p)) continue;
            if (Near(v, p.X, p.Y, p.W, p.H, p, out int x, out int y)) { p.X = x; p.Y = y; continue; }
            var all = SizesOf(p); (int w, int h) s = all.Length > 0 ? all[0] : (1, 1);   // no room in its size: the first one it has
            if (Near(v, p.X, p.Y, s.w, s.h, p, out x, out int y2)) { p.X = x; p.Y = y2; p.W = s.w; p.H = s.h; }
            else { p.X = -100; p.Y = -100; }   // the screen is full: it waits off the grid (kept in the settings, not drawn) until there is room
        }
        if (seated) App.Save();
        App.Changed();
    }
    void First()
    {
        C.Places.AddRange(Lay(new[] { ("clock", 4, 1), ("pc", 2, 2), ("now", 2, 1), ("tasks", 2, 1) }));
        App.Save();
    }
    /// <summary>The Yamato Horizon composition (2.1): the clock stands bottom-left as a frameless anchor, everything else is a structural rail
    /// that grows from the top-right corner. The rail is as wide as its widest widget (1..4 blocks), small widgets share a row, and a full rail opens a second column
    /// to the left. The left edge and the middle stay free for the icons and the living scene. Arrange moves whatever still collides.</summary>
    public List<Place> Lay((string k, int w, int h)[] l)
    {
        var o = new List<Place>(); View v = App.Views.Find(x => x.Main) ?? (App.Views.Count > 0 ? App.Views[0] : null); if (v == null) return o; Grid g = GridFor(v);
        var rail = new List<(string k, int w, int h)>(); int colW = 1, clockW = 0;
        foreach (var t in l)
        {
            if (t.k == "clock") { clockW = Math.Min(t.w, g.Nx); int ch = Math.Min(t.h, Math.Max(1, g.Ny - 1)); o.Add(new Place { Key = t.k, X = 0, Y = g.Sy - ch * K, W = clockW, H = ch }); }
            else { rail.Add(t); colW = Math.Max(colW, t.w); }
        }
        colW = Math.Clamp(colW, 1, Math.Min(4, Math.Max(1, g.Nx - 2)));
        if (clockW > 0 && clockW + colW + 1 > g.Nx) { clockW = Math.Max(2, g.Nx - colW - 1); foreach (Place p in o) if (p.Key == "clock") p.W = Math.Min(p.W, clockW); }
        int col = 0, y = 0, rowUsed = 0, rowH = 0, rowY = 0; int xOf(int c) => g.Sx - (c + 1) * colW * K;
        foreach (var t in rail)
        {
            int w = Math.Min(t.w, colW), h = Math.Min(t.h, g.Ny);
            if (rowUsed > 0 && rowUsed + w <= colW && h <= rowH) { o.Add(new Place { Key = t.k, X = xOf(col) + rowUsed * K, Y = rowY, W = w, H = h }); rowUsed += w; continue; }
            y = rowY + rowH * K; if (rowUsed == 0 && rowH == 0) y = 0;
            if (y + h * K > g.Sy) { col++; y = 0; }
            rowY = y; rowH = h; rowUsed = w; o.Add(new Place { Key = t.k, X = Math.Max(0, xOf(col)), Y = y, W = w, H = h });
        }
        return o;
    }    public bool Has(string key) => C.Places.Exists(p => p.Holds(key));
    public void Toggle(string key)
    {
        Place s = C.Places.Find(p => p.Stk != null && p.Stk.Contains(key)); int i = C.Places.FindIndex(p => p.Key == key);
        if (s != null) { s.Stk.Remove(key); Unstack(s); }
        else if (i >= 0) Remove(C.Places[i]);
        else if (App.Views.Count > 0) { Widget w = Widget.Get(key); View v = App.Views[0]; Grid g = GridFor(v); if (Near(v, (g.Sx - w.Sizes[0].w * K) / 2, (g.Sy - w.Sizes[0].h * K) / 2, w.Sizes[0].w, w.Sizes[0].h, null, out int x, out int y)) C.Places.Add(new Place { Key = key, X = x, Y = y, W = w.Sizes[0].w, H = w.Sizes[0].h }); }
        menu = null; App.Save();
    }
    public void SetEditMode(bool on)
    {
        if (on && C.CleanDesktop) C.CleanDesktop = false;
        editMode = on; peek = null; menu = null; gridT = App.Now;
        if (!on) { drag = null; resizing = null; pressed = false; moved = false; App.Save(); }
        else if (C.CleanDesktop == false) App.Save();
        App.Animate(.3); App.Changed();
    }
    public void SetCleanDesktop(bool on)
    {
        if (C.CleanDesktop == on) return;
        C.CleanDesktop = on;
        if (on) { editMode = false; peek = null; menu = null; drag = null; resizing = null; pressed = false; }
        App.Save(); App.Animate(.3); App.Changed();
    }
    public void Tidy()
    {
        foreach (Place p in C.Places) { if (p.X < 0 || p.Y < 0) continue; p.X = (p.X + K / 2) / K * K; p.Y = (p.Y + K / 2) / K * K; }
        Arrange(); App.Save(); App.Animate(.5);
    }
    public void TestEdit(bool on, bool picker = false) { editMode = on; peek = null; menu = null; }
    /// <summary>a profile is about to replace the widgets: remember where they stand now, so the ones that stay glide and the others fade</summary>
    public void BeginSwap() { pre = new(); foreach (Place p in C.Places) if (spots.TryGetValue(p, out Spot s) && s.Set) pre.Add((p, s)); }
    public void EndSwap()
    {
        var old = pre; pre = null; if (old == null) return; var used = new bool[old.Count]; int k = 0;
        foreach (Place n in C.Places)
        {
            for (int i = 0; i < old.Count; i++) if (!used[i] && old[i].p.Key == n.Key && old[i].p.Mon == n.Mon) { used[i] = true; spots[n] = old[i].s; break; }
            if (!spots.ContainsKey(n)) spots[n] = new Spot { Born = App.Now + .12 + k++ * .06 };
        }
        for (int i = 0; i < old.Count; i++) if (!used[i]) leaving.Add(new Ghost { P = old[i].p, X = old[i].s.X, Y = old[i].s.Y, T = App.Now, V = ViewOf(old[i].p) });
        App.Animate(1.2); App.Changed();
    }

    /* ------------------------------------------------ remove with "undo", the settings of a widget, the "more" card ------------------------------------------------ */
    Place gone; int goneAt; double goneT = -100; View goneV;
    /// <summary>the widget goes; for 6 seconds a pill at the bottom can bring it back</summary>
    public void Remove(Place p)
    {
        int i = C.Places.IndexOf(p); if (i < 0) return; goneV = ViewOf(p); C.Places.RemoveAt(i); gone = p; goneAt = i; goneT = App.Now; if (peek == p) peek = null; App.Save(); App.Animate(.4);
    }
    void Undo()
    {
        Place p = gone; gone = null; if (p == null) return; View v = ViewOf(p); if (v == null) return; Grid g = GridFor(v);
        if (!Free(v, g, p.X, p.Y, p.W, p.H, p)) { if (Near(v, p.X, p.Y, p.W, p.H, p, out int x, out int y)) { p.X = x; p.Y = y; } else return; }
        C.Places.Insert(Math.Min(goneAt, C.Places.Count), p); spots.Remove(p); App.Save(); App.Animate(.6);
    }
    /// <summary>the settings open on the page of this widget</summary>
    public void Settings(Place p)
    {
        peek = null; menu = null; string k = p.Shown;
        Panel.Show(k switch { "clock" or "face" => "clock", "tasks" => "tasks", "rem" => "rem", "note" => "note", _ => "wid:" + k });
    }
    Place tapP, peek; double tapAt = -10, peekT; View peekV; float pkX, pkY, pkW, pkH;
    /// <summary>a click on a widget (not on its buttons): its "more" card opens or closes; two clicks open its settings</summary>
    void Tap(View v, Place p)
    {
        tapP = p; tapAt = App.Now;
        if (peek == p) { peek = null; App.Animate(.3); App.Changed(); return; }
        Widget w = Widget.Get(p.Shown); peek = null;
        if (w != null && w.PeekSize(new Draw { App = App, Data = Data }).w > 0) { peek = p; peekV = v; peekT = App.Now; }
        App.Animate(.4); App.Changed();
    }
    bool InPeek(float x, float y) => peek != null && x >= pkX && y >= pkY && x < pkX + pkW && y < pkY + pkH;
    void PeekDraw(View v, Canvas c, in Grid g, uint a, uint b)
    {
        Place p = peek; Widget w = Widget.Get(p.Shown); if (w == null || !C.Places.Contains(p)) { peek = null; return; }
        float S = g.S / 172f; var (ia, ib) = Look.Ink(C.Style, a, b); var d = new Draw { C = c, Ui = ui, App = App, Data = Data, S = S, A = ia, B = ib, Style = C.Style, Bw = 2, Bh = 2 };
        var (pw, ph) = w.PeekSize(d); if (pw <= 0) { peek = null; return; } pw *= S; ph *= S; d.W = pw; d.H = ph;
        spots.TryGetValue(p, out Spot sp); float tx = sp != null ? sp.X : g.Px(p.X), ty = sp != null ? sp.Y : g.Py(p.Y), W = Len(g, p.W), H = Len(g, p.H), gap = 14, x, y;
        if (tx + W + gap + pw <= v.LW - 12) { x = tx + W + gap; y = Math.Clamp(ty, 12, v.LH - ph - 12); }        // at the right
        else if (tx - gap - pw >= 12) { x = tx - gap - pw; y = Math.Clamp(ty, 12, v.LH - ph - 12); }             // at the left
        else { x = Math.Clamp(tx + W / 2 - pw / 2, 12, v.LW - pw - 12); y = ty + H + gap + ph <= v.LH - 12 ? ty + H + gap : Math.Max(12, ty - gap - ph); }
        double dur = C.ReducedMotion ? .10 : .18;
        float k = (float)Math.Clamp((App.Now - peekT) / dur, 0, 1), e = 1 - (1 - k) * (1 - k); if (k < 1) v.Slide = true;
        float r = C.Style == 0 ? Theme.RadiusOverlay : MathF.Min(30, g.S * Look.Round(C.Style)); pkX = x; pkY = y; pkW = pw; pkH = ph; d.R = r;
        c.Alpha = e; c.Dx = x; c.Dy = y + (C.ReducedMotion ? 0 : (1 - e) * 10);
        if (C.Style == 0) Theme.SurfaceL2(c, 0, 0, pw, ph, r, a, b, C.LiteGlass, C.Glow);
        else { c.Shadow(0, 16, pw, ph, r, 40, 0x70000000); Look.Card(c, C.Style, pw, ph, r, 0, false, a, b, C.Glow, C.LiteGlass); }
        ui.Button(c, "pk", 0, 0, pw, ph, null); w.Peek(d);
        c.Dx = c.Dy = 0; c.Alpha = 1; box.Add(x); box.Add(y); box.Add(pw); box.Add(ph);
    }
    /// <summary>the pill "Removed · Undo" at the bottom of the screen</summary>
    void Toast(View v, Canvas c, uint a, uint b)
    {
        double age = App.Now - goneT; if (gone == null || age > 6) return; View on = goneV != null && App.Views.Contains(goneV) ? goneV : App.Views.Find(q => q.Main); if (on != v) return;
        Widget w = Widget.Get(gone.Shown); string t = gone.Stk != null ? C.T("Стопку прибрано", "The stack is removed") : C.T("Прибрано: ", "Removed: ") + (w == null ? "" : C.En ? w.En : w.Ua), bt = C.T("Повернути", "Undo");
        float fs = 14, tw = c.Measure(t, fs, 1), bw = c.Measure(bt, fs, 2) + 48, hh = 48, ww = tw + bw + 36, x = (v.LW - ww) / 2;
        float wBot = v.WH > 0 ? (v.WY - v.Y + v.WH) / v.Scale : v.LH;
        float y = wBot - BottomOf(C.DockOn) - hh - 22;
        double inDur = C.ReducedMotion ? .10 : .18;
        float k = (float)Math.Clamp(Math.Min(age / inDur, (6 - age) / .35), 0, 1); if (age < inDur || age > 5.65) v.Slide = true; c.Alpha = k; if (!C.ReducedMotion) y += (1 - k) * 10;
        Theme.SurfaceL2(c, x, y, ww, hh, hh / 2, a, b, C.LiteGlass, C.Glow); c.Text(t, x + 22, y + 29.5f, fs, Theme.InkPrimary, 1, 0, tw + 2);
        uint fill = Theme.AccentCyan, ink = Theme.InkOn(fill); float bx = x + ww - bw - 6, h = ui.Button(c, "toast_undo", bx, y + 6, bw, hh - 12, () => { Undo(); App.Changed(); });
        c.Rect(bx, y + 6, bw, hh - 12, (hh - 12) / 2, Col.A(fill, .88f + h * .12f)); c.Icon(Ico.Undo, bx + 14, y + 15, 18, ink); c.Text(bt, bx + 38, y + 29.5f, fs, ink, 2);
        box.Add(x); box.Add(y); box.Add(ww); box.Add(hh); c.Alpha = 1;
    }
    void Tip(View v, Canvas c, uint a, uint b)
    {
        if (tipText == "" || App.Now >= tipUntil || (gone != null && App.Now - goneT <= 6)) return;
        if (!(v.Main || App.Views.Count > 0 && v == App.Views[0])) return;
        double age = App.Now - tipStart, left = tipUntil - App.Now;
        double inDur = C.ReducedMotion ? .10 : .18;
        float k = (float)Math.Clamp(Math.Min(age / inDur, left / .35), 0, 1);
        if (age < inDur || left < .35) v.Slide = true;
        c.Alpha = k;
        float fs = 13.5f, tw = c.Measure(tipText, fs, 1), hh = 42, ww = MathF.Min(v.LW - 32, tw + 64), x = (v.LW - ww) / 2;
        float wBot = v.WH > 0 ? (v.WY - v.Y + v.WH) / v.Scale : v.LH;
        float y = wBot - BottomOf(C.DockOn) - hh - 20 + (C.ReducedMotion ? 0 : (1 - k) * 10);
        Theme.SurfaceL2(c, x, y, ww, hh, hh / 2, a, b, C.LiteGlass, C.Glow);
        c.Icon(Ico.Bolt, x + 16, y + 12, 16, Theme.AccentCyan);
        c.Text(tipText, x + 38, y + 26, fs, Theme.InkPrimary, 1, 0, ww - 56);
        ui.Button(c, "tip_hide", x, y, ww, hh, () => { tipUntil = 0; tipText = ""; App.Changed(); });
        box.Add(x); box.Add(y); box.Add(ww); box.Add(hh);
        c.Alpha = 1;
    }
    /// <summary>how light the wallpaper is under a part of the screen (0..1), from the small blurred copy read every 2 s; -1 = not known yet</summary>
    static float Bright(View v, float x, float y, float w, float h, int dim)
    {
        byte[] l = v.Lum; int lw = v.LumW, lh = v.LumH; if (l == null || lw == 0) return -1;
        int i0 = Math.Clamp((int)(x / v.LW * lw), 0, lw - 1), i1 = Math.Clamp((int)((x + w) / v.LW * lw), 0, lw - 1), j0 = Math.Clamp((int)((1 - (y + h) / v.LH) * lh), 0, lh - 1), j1 = Math.Clamp((int)((1 - y / v.LH) * lh), 0, lh - 1);
        float s = 0; int n = 0; for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { s += l[j * lw + i]; n++; }
        return n == 0 ? -1 : s / n / 255f * (1 - dim / 100f);
    }
    /// <summary>tests: a "more" card open, a widget just removed, one dragged</summary>
    public void TestPose(Place pk, Place gn, Place dr, float ddx = 0, float ddy = 0)
    {
        View v = App.Views[0]; peek = pk; peekV = v; peekT = App.Now - 1; gone = gn; goneV = v; goneT = gn == null ? -100 : App.Now - 1; drag = dr; dragV = v; dx = ddx; dy = ddy;
    }

    /* ------------------------------------------------ smart stacks: several widgets of one size in one place; the wheel goes through them, "smart" shows what matters now ------------------------------------------------ */
    /// <summary>the sizes a widget or a stack can take (a stack: the sizes all its widgets have)</summary>
    public static (int w, int h)[] SizesOf(Place p)
    {
        if (p.Stk == null) { Widget w = Widget.Get(p.Key); return w != null ? w.Sizes : new[] { (1, 1) }; }
        var l = new List<(int, int)>(); Widget f = p.Stk.Count > 0 ? Widget.Get(p.Stk[0]) : null; if (f == null) return new[] { (p.W, p.H) };
        foreach (var s in f.Sizes) if (p.Stk.TrueForAll(k => Widget.Get(k) is Widget m && Array.IndexOf(m.Sizes, s) >= 0)) l.Add(s);
        return l.Count > 0 ? l.ToArray() : new[] { (p.W, p.H) };
    }
    /// <summary>widgets that can join this place: a card with the same size, not in it yet</summary>
    public List<Widget> Joiners(Place p)
    {
        var l = new List<Widget>(); foreach (Widget w in Widget.All) if (w.Card && !p.Holds(w.Key) && Array.IndexOf(w.Sizes, (p.W, p.H)) >= 0) l.Add(w); return l;
    }
    public void StackAdd(Place p, string k)
    {
        Place o = C.Places.Find(q => q != p && q.Holds(k));   // it stands somewhere else: it moves in
        if (o != null) { if (o.Stk != null) { o.Stk.Remove(k); Unstack(o); } else C.Places.Remove(o); }
        if (p.Stk == null) { p.Stk = new() { p.Key }; p.Key = "stack"; p.Auto = true; }
        p.Stk.Add(k); p.At = p.Stk.Count - 1; p.Smart = ""; p.SmartHold = false; p.SmartAt = -100; App.Save(); App.Animate(.6);
    }
    /// <summary>the widget shown leaves the stack and stands next to it, if there is room</summary>
    public void StackOut(Place p)
    {
        if (p.Stk == null) return; string k = p.Shown; int oldAt = p.At;
        View v = ViewOf(p); Widget w = Widget.Get(k);
        if (v == null || w == null)
        {
            p.Stk.Remove(k); p.At = Math.Clamp(p.At, 0, Math.Max(0, p.Stk.Count - 1)); Unstack(p);
            App.Save(); return;
        }
        var s = Array.IndexOf(w.Sizes, (p.W, p.H)) >= 0 ? (p.W, p.H) : w.Sizes[0];
        if (!Near(v, p.X + p.W * K, p.Y, s.Item1, s.Item2, null, out int x, out int y))
        {
            ShowTip(C.T("На столі немає місця для виймання зі стопки", "No free space on desktop to unstack"), 4);
            return;
        }
        p.Stk.Remove(k); p.At = Math.Clamp(oldAt, 0, Math.Max(0, p.Stk.Count - 1)); Unstack(p);
        C.Places.Add(new Place { Key = k, Mon = p.Mon, X = x, Y = y, W = s.Item1, H = s.Item2 });
        App.Save(); App.Animate(.6);
    }
    void Unstack(Place p) { if (p.Stk == null) return; if (p.Stk.Count == 0) C.Places.Remove(p); else if (p.Stk.Count == 1) { p.Key = p.Stk[0]; p.Stk = null; p.At = 0; } }
    bool StackWheel(Place p, int n) { int to = Math.Clamp(p.At - Math.Sign(n), 0, p.Stk.Count - 1); if (to == p.At) return false; p.At = to; if (p.Auto) p.SmartHold = true; App.Save(); return true; }
    /// <summary>what a smart stack wants to show now: timer > reminder > playing media > morning weather; "" = nothing special</summary>
    public string SmartWant(Place p, int hour, string today)
    {
        if (p.Stk == null) return "";
        if (p.Stk.Contains("timer") && (Data.TimerOn || Data.TimerRing)) return "timer";
        if (p.Stk.Contains("rem") && C.Rems.Exists(r => !r.Done && r.D != "" && string.CompareOrdinal(r.D, today) <= 0)) return "rem";
        if (p.Stk.Contains("now") && Data.Playing) return "now";
        if (p.Stk.Contains("wx") && hour >= 6 && hour < 9) return "wx";
        return "";
    }
    public bool StepSmart(Place p, double now, int hour, string today)
    {
        if (p?.Stk == null || !p.Auto) return false;
        string want = SmartWant(p, hour, today);
        if (p.SmartHold)
        {
            if (want != "" && p.Shown == want) { p.SmartHold = false; p.Smart = want; p.SmartAt = now; }
            return false;
        }
        if (want == "") { p.Smart = ""; return false; }
        if (want == p.Smart) return false;
        if (p.SmartAt >= 0 && now - p.SmartAt < StackCooldown) return false;
        int i = p.Stk.IndexOf(want); p.Smart = want;
        if (i >= 0 && i != p.At) { p.At = i; p.SmartAt = now; return true; }
        return false;
    }
    public void Resize(Place p, int w, int h)
    {
        View v = ViewOf(p); Grid g = GridFor(v); int x = Math.Min(p.X, g.Sx - w * K), y = Math.Min(p.Y, g.Sy - h * K); if (x < 0 || y < 0) return;
        int ow = p.W, oh = p.H; p.W = w; p.H = h;
        if (!Push(v, p, x, y)) { p.W = ow; p.H = oh; return; }
        App.Save(); App.Animate();
    }
    /// <summary>the widget gets the place, the ones that stand there step aside</summary>
    bool Push(View v, Place p, int x, int y)
    {
        int ox = p.X, oy = p.Y; string om = p.Mon; p.X = x; p.Y = y; p.Mon = v.Main ? "" : v.Id; var back = new List<(Place, int, int)>();
        foreach (Place q in C.Places)
        {
            if (q == p || ViewOf(q) != v || !Over(x, y, p.W, p.H, q)) continue;
            if (Near(v, q.X, q.Y, q.W, q.H, q, out int a, out int b)) { back.Add((q, q.X, q.Y)); q.X = a; q.Y = b; }
            else { foreach (var r in back) { r.Item1.X = r.Item2; r.Item1.Y = r.Item3; } p.X = ox; p.Y = oy; p.Mon = om; return false; }
        }
        return true;
    }

    /* ------------------------------------------------ drawing ------------------------------------------------ */
    public (uint a, uint b) Colors(View v)
    {
        switch (C.Palette) { case "two": return (C.C1, C.C2); case "mono": return (0xFFB8C4D8, 0xFF8794AC); }
        var d = Scenes.Find(App.SceneOf(v)); return App.SceneOf(v) == "own" ? (C.C1, C.C2) : (d.Accent, d.Accent2);
    }
    readonly List<float> box = new(); Ui ui;
    public void Draw(View v, Canvas c)
    {
        ui = v.Ui ??= new Ui(App); ui.Begin(); box.Clear(); v.Slide = false; v.Dt = (float)Math.Clamp(App.Now - v.DrawAt, .004, .05); v.DrawAt = App.Now;
        if (v == Panel.View) { Panel.Draw(c, ui); return; }
        if (Shell.Has(v)) { Shell.Draw(v, c, ui); return; }
        Grid g = GridFor(v); var (a, b) = Colors(v);
        if (Viz.Draw(v, c, C, a, b)) v.Slide = true;   // the spectrum at the bottom edge, under everything; Slide keeps the frames coming while it moves
        if (C.CleanDesktop && !editMode)
        {
            Toast(v, c, a, b);
            v.Boxes = box.ToArray();
            return;
        }
        (editInertUi ??= new Ui(App)).Begin(); pillQ.Clear();
        bool wantGrid = editMode || drag != null || resizing != null; gridA += ((wantGrid ? 1f : 0f) - gridA) * MathF.Min(1, v.Dt * (C.ReducedMotion ? 40 : 11)); if (MathF.Abs((wantGrid ? 1f : 0f) - gridA) < .02f) gridA = wantGrid ? 1 : 0; else v.Slide = true;
        if (gridA > .01f)   // while a widget is moved the blocks of the grid show, so it is clear where it will stand
        {
            float wr = Theme.WidgetRadius(g.S); uint gc = Col.A(0xFFFFFFFFu, .075f * gridA);
            for (int j = 0; j < g.Ny; j++) for (int i = 0; i < g.Nx; i++) c.Line(g.Px(i * K), g.Py(j * K), g.S, g.S, wr, 1, gc);
        }
        DrawGhosts(v, c, g, a, b);
        for (int pass = 0; pass < 2; pass++)
        {
            foreach (Place p in C.Places) if (ViewOf(p) == v && (p == drag || p == resizing) == (pass == 1) && (p == drag || p.X >= 0 && p.Y >= 0 && p.X + p.W * K <= g.Sx && p.Y + p.H * K <= g.Sy)) One(v, c, g, p, a, b);
        }
        foreach (var q in pillQ) Pill(v, c, g, q.p, q.idx, a, b);
        if (peek != null && peekV == v && drag == null) PeekDraw(v, c, g, a, b);
        if (editMode && (v.Main || App.Views.Count > 0 && v == App.Views[0])) DrawLayoutHint(v, c, a, b);
        Toast(v, c, a, b);
        Tip(v, c, a, b);
        if (menu != null && menuV == v) Menu(v, c, a, b);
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
    void One(View v, Canvas c, in Grid g, Place p, uint a, uint b)
    {
        bool st = p.Stk != null; Widget w = Widget.Get(p.Shown); if (w == null) return;
        int idx = C.Places.IndexOf(p); float tx = g.Px(p.X), ty = g.Py(p.Y), W = Len(g, p.W), H = Len(g, p.H); bool rm = C.ReducedMotion, dragging = p == drag, sizing = p == resizing;
        if (!spots.TryGetValue(p, out Spot s)) spots[p] = s = new Spot { Born = App.Now + Math.Min(.6, Math.Max(0, idx) * .05) };   // a new widget pops in; the first ones one after another
        float dt = MathF.Min(v.Dt, .033f);
        if (dragging) { s.X = dx; s.Y = dy; s.Vx = s.Vy = 0; s.Set = true; }
        else if (!s.Set) { s.X = tx; s.Y = ty; s.Set = true; }
        else if (rm) { float k = MathF.Min(1, v.Dt * 28); s.X += (tx - s.X) * k; s.Y += (ty - s.Y) * k; if (MathF.Abs(tx - s.X) + MathF.Abs(ty - s.Y) < .4f) { s.X = tx; s.Y = ty; } else v.Slide = true; }
        else
        {   // a spring: the widget flies to its place and settles with a tiny overshoot
            s.Vx += ((tx - s.X) * 330f - s.Vx * 27f) * dt; s.Vy += ((ty - s.Y) * 330f - s.Vy * 27f) * dt; s.X += s.Vx * dt; s.Y += s.Vy * dt;
            if (MathF.Abs(tx - s.X) + MathF.Abs(ty - s.Y) < .35f && MathF.Abs(s.Vx) + MathF.Abs(s.Vy) < 8) { s.X = tx; s.Y = ty; s.Vx = s.Vy = 0; } else v.Slide = true;
        }
        string cid = st ? "wstack" + idx : "w" + p.Key; string hot = ui.Hot; bool act = hot != "" && (hot == cid || ToolOf(hot, idx));
        float hvT = (act || editMode) && drag == null && resizing == null && menu == null && !dragging && !sizing ? 1 : 0; float hk = MathF.Min(1, dt * (rm ? 40 : 13));
        s.Hv += (hvT - s.Hv) * hk; if (MathF.Abs(hvT - s.Hv) < .02f) s.Hv = hvT; else v.Slide = true;
        s.Lift += ((dragging ? 1f : 0f) - s.Lift) * MathF.Min(1, dt * (rm ? 40 : 16)); if (MathF.Abs((dragging ? 1f : 0f) - s.Lift) < .01f) s.Lift = dragging ? 1 : 0; else v.Slide = true;
        float born = rm ? 1 : (float)Math.Clamp((App.Now - s.Born) / .55, 0, 1); if (born < 1) v.Slide = true;
        float sc = (rm ? 1 : .88f + .12f * Back(born)) * (1 + .05f * s.Lift + .012f * s.Hv), ba = rm ? 1 : MathF.Min(1, born * 3.5f);
        float W2 = W * sc, H2 = H * sc, ox = s.X - (W2 - W) / 2, oy = s.Y - (H2 - H) / 2 - 8 * s.Lift;
        float r = C.Style == 0 ? Theme.WidgetRadius(g.S) : g.S * Look.Round(C.Style);
        if (dragging) { float pulse = rm ? 1 : .75f + .25f * MathF.Sin((float)App.Now * 6); c.Rect(tx, ty, W, H, r, Col.A(Theme.AccentCyan, .13f * pulse)); c.Line(tx, ty, W, H, r, 2, Col.A(Theme.BorderFocus, .6f + .4f * pulse)); v.Slide = true; }
        if (sizing)
        {
            float rw = Len(g, resW), rh = Len(g, resH);
            c.Rect(s.X, s.Y, rw, rh, r, Theme.AccentCyanSoft); c.Line(s.X, s.Y, rw, rh, r, 2, Theme.BorderFocus);
            string rLbl = $"{resW}×{resH}"; float rbw = c.Measure(rLbl, 12, 3) + 18;
            c.Rect(s.X + rw / 2 - rbw / 2, s.Y + rh - 30, rbw, 22, 11, Theme.BgSurfacePressed);
            c.Line(s.X + rw / 2 - rbw / 2, s.Y + rh - 30, rbw, 22, 11, 1f, Theme.AccentCyan);
            c.Text(rLbl, s.X + rw / 2, s.Y + rh - 15, 12, Theme.AccentCyan, 3, 1, rbw);
        }
        if (s.Lift > .02f) { c.Alpha = ba; c.Shadow(ox + 8, oy + 20 * s.Lift, W2 - 16, H2, r * sc, 30 * s.Lift + 6, Col.A(0xFF000000, .5f * s.Lift)); }
        bool inert = editMode || dragging || sizing;
        float hov = ui.Button(c, cid, s.X, s.Y, W, H, editMode ? null : () => Tap(v, p)); box.Add(s.X); box.Add(s.Y); box.Add(W); box.Add(H);
        c.Alpha = ba; c.Dx = ox; c.Dy = oy; r *= sc;
        if (w.Card || st) Look.Card(c, C.Style, W2, H2, r, hov, dragging, a, b, C.Glow, C.LiteGlass);
        var (ia, ib) = Look.Ink(C.Style, a, b); var d = new Draw { C = c, Ui = inert ? editInertUi : ui, App = App, Data = Data, W = W2, H = H2, Bw = p.W, Bh = p.H, S = g.S / 172f * sc, A = ia, B = ib, Hover = hov, Style = C.Style, R = r, Light = !w.Card && s.Light };
        if (!st) w.Draw(d); else Stack(v, c, p, s, d, r);
        if (s.Hv > .02f || editMode) c.Line(0, 0, W2, H2, r, 1.4f, Col.A(editMode && s.Hv < .5f ? Theme.AccentCyan : Theme.BorderFocus, editMode ? .5f + .4f * s.Hv : s.Hv * .85f));
        if (C.Titles && (w.Card || st) && !dragging)   // the name under the widget, like on the home screen of a phone
        {
            string nm = st ? C.T("Стопка", "Stack") : C.En ? w.En : w.Ua; c.Text(nm, W / 2, H + 14.5f, 11.5f, 0x90000000, 2, 1, W); c.Text(nm, W / 2, H + 13.5f, 11.5f, Theme.InkPrimary, 2, 1, W);
        }
        c.Dx = c.Dy = 0; c.NoClip(); c.Alpha = 1;
        if (s.Hv > .02f) pillQ.Add((p, idx));
    }
    /// <summary>the bar over a widget the mouse is on: move, settings, size, remove; the one under the mouse tells what it does. Also the grip in the corner</summary>
    void Pill(View v, Canvas c, in Grid g, Place p, int idx, uint a, uint b)
    {
        if (!spots.TryGetValue(p, out Spot s) || s.Hv < .02f) return; float W = Len(g, p.W), H = Len(g, p.H), al = s.Hv; bool canMove = !C.Locked, canSize = !C.Locked && SizesOf(p).Length > 1;
        string sm = "tbm" + idx, sg = "tbg" + idx, ss = "tbs" + idx, sx = "tbx" + idx;
        string lm = C.T("Перетягнути", "Move"), lg = C.T("Налаштування", "Settings"), ls = C.T("Розмір", "Resize"), lx = C.T("Прибрати", "Remove");
        const float bh = 34, bs = 28, fs = 12.5f, gap = 2;
        float wm = canMove ? bs + ui.Lit(sm) * (c.Measure(lm, fs, 2) + 8) : 0, wg = bs + ui.Lit(sg) * (c.Measure(lg, fs, 2) + 8), ws = canSize ? bs + ui.Lit(ss) * (c.Measure(ls, fs, 2) + 8) : 0, wx = bs + ui.Lit(sx) * (c.Measure(lx, fs, 2) + 8);
        int n = 2 + (canMove ? 1 : 0) + (canSize ? 1 : 0); float tw = 12 + wm + wg + ws + wx + gap * (n - 1);
        float x = Math.Clamp(s.X + W / 2 - tw / 2, 8, MathF.Max(8, v.LW - tw - 8)), y = s.Y > 54 ? s.Y - 30 : s.Y + H - 4;
        c.Alpha = al; c.Dx = 0; c.Dy = 0;
        c.Shadow(x, y + 6, tw, bh, bh / 2, 16, Col.A(0xFF000000, .45f)); c.Rect(x, y, tw, bh, bh / 2, Col.A(Theme.BgBase, .95f)); c.Line(x, y, tw, bh, bh / 2, 1, Col.A(Col.White, .16f));
        ui.Button(c, "tbb" + idx, x, y, tw, bh, null); box.Add(x); box.Add(y); box.Add(tw); box.Add(bh);
        float bx = x + 6, by = y + (bh - bs) / 2 + .5f;
        void Btn(string id, string ico, string lbl, float bw, bool danger, Action click)
        {
            float h = ui.Button(c, id, bx, by, bw, bs, click); uint hc = danger ? Theme.StatusError : Theme.AccentCyan, ink = Col.Mix(Theme.InkPrimary, danger ? Col.White : Theme.InkOnAccent, h);
            if (h > 0) c.Rect(bx, by, bw, bs, bs / 2, Col.A(hc, MathF.Min(1, h * 1.2f)));
            c.Icon(ico, bx + 6, by + 6, 16, ink);
            if (bw > bs + 4) c.Text(lbl, bx + 26, by + bs / 2 + 4.5f, fs, Col.A(ink, MathF.Min(1, (bw - bs) / 24f)), 2, 0, bw - 30);
            bx += bw + gap;
        }
        if (canMove) Btn(sm, Ico.Move, lm, wm, false, null);
        Btn(sg, Ico.Gear, lg, wg, false, () => Settings(p));
        if (canSize) Btn(ss, Ico.Size, ls, ws, false, null);
        Btn(sx, Ico.Close, lx, wx, true, () => { Remove(p); App.Changed(); });
        if (canSize)   // a grip in the corner: pull it to make the widget bigger or smaller
        {
            float gh = ui.Button(c, "edrs" + idx, s.X + W - 30, s.Y + H - 30, 28, 28, null), ga = al * (.55f + .45f * gh); uint gcol = Col.A(Col.Mix(Theme.InkPrimary, Theme.AccentCyan, gh), ga);
            c.Hand(s.X + W - 8, s.Y + H - 22, s.X + W - 22, s.Y + H - 8, 2, gcol); c.Hand(s.X + W - 8, s.Y + H - 14, s.X + W - 14, s.Y + H - 8, 2, gcol);
            box.Add(s.X + W - 30); box.Add(s.Y + H - 30); box.Add(28); box.Add(28);
        }
        c.Alpha = 1;
    }
    /// <summary>layout mode (F2): the grid shows and every widget has its bar; this small hint stands at the bottom, nothing sits over the icons of the desktop</summary>
    void DrawLayoutHint(View v, Canvas c, uint a, uint b)
    {
        string t = C.T("Розкладка · тягни віджети мишкою · Esc — вийти", "Layout · drag the widgets · Esc to leave"), add = C.T("Віджети", "Widgets"), done = C.T("Готово", "Done");
        float fs = 13.5f, tw = c.Measure(t, fs, 1), aw = c.Measure(add, 13, 2) + 40, dw = c.Measure(done, 13, 2) + 36, hh = 46, ww = tw + aw + dw + 58, x = (v.LW - ww) / 2;
        float wBot = v.WH > 0 ? (v.WY - v.Y + v.WH) / v.Scale : v.LH, y = wBot - BottomOf(C.DockOn) - hh - 22;
        Theme.SurfaceL2(c, x, y, ww, hh, hh / 2, a, b, C.LiteGlass, C.Glow); c.Line(x, y, ww, hh, hh / 2, 1.3f, Col.A(Theme.BorderFocus, .8f));
        ui.Button(c, "ebbar", x, y, ww, hh, null); box.Add(x); box.Add(y); box.Add(ww); box.Add(hh);
        c.Dot(x + 20, y + hh / 2, 4.5f, Theme.AccentCyan); c.Text(t, x + 34, y + hh / 2 + 5, fs, Theme.InkPrimary, 1, 0, tw + 2);
        float rx = x + ww - 6 - dw; Theme.Button(c, ui, "ebdone", rx, y + 6, dw, hh - 12, done, () => SetEditMode(false), Ico.Check, primary: true);
        rx -= aw + 6; Theme.Button(c, ui, "ebadd", rx, y + 6, aw, hh - 12, add, () => Panel.Show("wid"), Ico.Plus);
    }
    void DrawGhosts(View v, Canvas c, in Grid g, uint a, uint b)
    {
        for (int i = leaving.Count - 1; i >= 0; i--)
        {
            Ghost q = leaving[i]; float k = (float)((App.Now - q.T) / .3); if (k >= 1) { leaving.RemoveAt(i); continue; }
            v.Slide = true; if (q.V != v) continue; Widget w = Widget.Get(q.P.Shown); if (w == null) continue; bool stk = q.P.Stk != null;
            float W = Len(g, q.P.W), H = Len(g, q.P.H), sc = 1 - .07f * k, W2 = W * sc, H2 = H * sc, r = (C.Style == 0 ? Theme.WidgetRadius(g.S) : g.S * Look.Round(C.Style)) * sc;
            c.Alpha = 1 - k * k; c.Dx = q.X - (W2 - W) / 2; c.Dy = q.Y - (H2 - H) / 2 + 12 * k;
            if (w.Card || stk) Look.Card(c, C.Style, W2, H2, r, 0, false, a, b, C.Glow, C.LiteGlass);
            if (!stk) { var (ia, ib) = Look.Ink(C.Style, a, b); w.Draw(new Draw { C = c, Ui = editInertUi, App = App, Data = Data, W = W2, H = H2, Bw = q.P.W, Bh = q.P.H, S = g.S / 172f * sc, A = ia, B = ib, Style = C.Style, R = r }); }
            c.Dx = c.Dy = 0; c.NoClip(); c.Alpha = 1;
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
    void Menu(View v, Canvas c, uint a, uint b)
    {
        Place m = menu; bool st = m.Stk != null; Widget w = Widget.Get(m.Shown); if (w == null) { menu = null; return; }
        var rows = new List<(string id, string ico, string t, Action f, int on)>();   // on: -1 a plain row, 0 / 1 a switch
        string title;
        if (menuMode == "add")
        {
            title = C.T("Додати в стопку", "Add to the stack");
            foreach (Widget j in Joiners(m)) { string k = j.Key; rows.Add(("mj" + k, Ico.Plus, C.En ? j.En : j.Ua, () => { StackAdd(m, k); menu = null; menuMode = ""; }, Has(k) ? -2 : -1)); }   // -2: it stands on the desktop now (it moves in)
            if (rows.Count == 0) rows.Add(("mjn", Ico.Grid, C.T("Немає віджетів цього розміру", "No widgets of this size"), null, -1));
            rows.Add(("mjb", Ico.Prev, C.T("Назад", "Back"), () => menuMode = "", -1));
        }
        else
        {
            title = st ? C.T($"Стопка · {m.Stk.Count} відж.", $"Stack · {m.Stk.Count} widgets") : C.En ? w.En : w.Ua;
            rows.Add(("medit", Ico.Pen, editMode ? C.T("Завершити редагування", "Finish editing") : C.T("Редагувати стіл", "Edit desktop"), () => { menu = null; SetEditMode(!editMode); }, -1));
            rows.Add(("mset", Ico.Gear, C.T("Налаштування віджета", "Widget settings"), () => { menu = null; Settings(m); }, -1));
            if (w.Card) rows.Add(("madd", Ico.Layers, st ? C.T("Додати в стопку…", "Add to the stack…") : C.T("Зробити стопку…", "Make a stack…"), () => menuMode = "add", -1));
            if (st)
            {
                string al = m.Auto && !m.SmartHold ? C.T("Розумний вибір (Авто)", "Smart pick (Auto)") : m.Auto ? C.T("Розумний вибір (Пауза)", "Smart pick (Paused)") : C.T("Зафіксовано (Авто вимк.)", "Pinned (Auto off)");
                rows.Add(("mauto", m.Auto ? Ico.Bolt : Ico.Lock, al, () => { if (m.Auto && m.SmartHold) { m.SmartHold = false; m.Smart = ""; m.SmartAt = -100; } else { m.Auto = !m.Auto; m.Smart = ""; m.SmartHold = false; m.SmartAt = -100; } App.Save(); }, m.Auto && !m.SmartHold ? 1 : 0));
                rows.Add(("mout", Ico.Out, C.T("Вийняти зі стопки", "Take out of the stack"), () => { StackOut(m); menu = null; }, -1));
            }
            rows.Add(("mclean", Ico.Eye, C.T("Сховати всі віджети", "Hide all widgets"), () => { menu = null; SetCleanDesktop(true); }, -1));
            rows.Add(("mdel", Ico.Trash, st ? C.T("Прибрати стопку", "Remove the stack") : C.T("Прибрати віджет", "Remove widget"), () => { Remove(m); menu = null; App.Save(); }, -1));
        }
        var sizes = menuMode == "" ? SizesOf(m) : Array.Empty<(int w, int h)>();
        float mw = 252, top = sizes.Length > 0 ? 86 : 48, mh = top + rows.Count * 36 + 8, x = Math.Clamp(menuX, 10, v.LW - mw - 10), y = Math.Clamp(menuY, 10, v.LH - mh - 10);
        Theme.SurfaceL2(c, x, y, mw, mh, Theme.RadiusOverlay, a, b, C.LiteGlass, C.Glow); ui.Button(c, "menu", x, y, mw, mh, null); box.Add(x); box.Add(y); box.Add(mw); box.Add(mh);
        c.Text(title, x + 18, y + 30, 14, Theme.InkPrimary, 2, 0, mw - 36);
        float bx = x + 14;
        foreach (var s in sizes)
        {
            string id = "ms" + s.w + s.h; int sw = s.w, sh = s.h; bool on = m.W == s.w && m.H == s.h; float h = ui.Button(c, id, bx, y + 42, 34, 34, () => { Resize(m, sw, sh); });
            c.Rect(bx, y + 42, 34, 34, 10, on ? Col.A(Theme.AccentCyan, .9f) : Col.A(Col.White, .1f + h * .12f)); float k = 5.2f; c.Rect(bx + 17 - s.w * k / 2, y + 59 - s.h * k / 2, s.w * k - 1, s.h * k - 1, 1.6f, on ? Theme.InkOnAccent : Theme.InkPrimary); bx += 38;
        }
        float ry = y + top;
        foreach (var r in rows)
        {
            Action f = r.f; float h = ui.Button(c, r.id, x + 8, ry, mw - 16, 34, f == null ? null : () => { f(); App.Animate(); App.Changed(); });
            c.Rect(x + 8, ry, mw - 16, 34, 12, Col.A(Col.White, f == null ? 0 : h * .14f)); c.Icon(r.ico, x + 18, ry + 8, 18, f == null ? Theme.InkMuted : Theme.InkSecondary); c.Text(r.t, x + 46, ry + 22, 13.5f, f == null ? Theme.InkMuted : Theme.InkPrimary, 1, 0, mw - (r.on >= 0 ? 104 : 60));
            if (r.on == -2) c.Text(C.T("на столі", "on desktop"), x + mw - 18, ry + 22, 11.5f, Theme.InkMuted, 1, 2);
            if (r.on >= 0) { float sx = x + mw - 52; c.Rect(sx, ry + 8, 34, 18, 9, r.on == 1 ? Theme.AccentCyan : 0x40FFFFFFu); c.Dot(sx + (r.on == 1 ? 25 : 9), ry + 17, 7, r.on == 1 ? Theme.InkOnAccent : Theme.InkPrimary); }
            ry += 36;
        }
    }
    /// <summary>tests: the menu of a widget open at x, y ("" or "add")</summary>
    public void Pose(Place p, string mode, float x, float y) { menu = p; menuMode = mode; menuV = App.Views[0]; menuX = x; menuY = y; }

    /* ------------------------------------------------ the mouse ------------------------------------------------ */
    public int Hit(View v, float x, float y) { if (drag != null || resizing != null || pressed) return 1; float[] b = v.Boxes; for (int i = 0; i + 3 < b.Length; i += 4) if (x >= b[i] && y >= b[i + 1] && x < b[i] + b[i + 2] && y < b[i + 1] + b[i + 3]) return 1; return 0; }
    Place At(View v, float x, float y) { Grid g = GridFor(v); for (int i = C.Places.Count - 1; i >= 0; i--) { Place p = C.Places[i]; float a = g.Px(p.X), b = g.Py(p.Y); if (ViewOf(p) == v && x >= a && y >= b && x < a + Len(g, p.W) && y < b + Len(g, p.H)) return p; } return null; }
    public void Input(View v, Ev e, float x, float y, int n)
    {
        Ui Ui = v.Ui ??= new Ui(App); if (v == Panel.View) { Panel.Input(Ui, e, x, y, n); return; }
        if (Shell.Has(v)) { Shell.Input(v, Ui, e, x, y, n); return; }
        Seen[(int)e]++;
        switch (e)
        {
            case Ev.Move:
                if (resizing != null)
                {
                    Grid gr = GridFor(resizeV ?? v);
                    float rx0 = gr.Px(resizing.X), ry0 = gr.Py(resizing.Y);
                    if (MathF.Abs(x - px) + MathF.Abs(y - py) > 5) moved = true;
                    float wantW = MathF.Max(1, (x - rx0 + Gap) / (gr.S + Gap)), wantH = MathF.Max(1, (y - ry0 + Gap) / (gr.S + Gap));
                    float best = float.MaxValue; int bw = resizing.W, bh = resizing.H;
                    foreach (var sz in SizesOf(resizing))
                    {
                        float dist = (sz.w - wantW) * (sz.w - wantW) + (sz.h - wantH) * (sz.h - wantH);
                        if (dist < best) { best = dist; bw = sz.w; bh = sz.h; }
                    }
                    resW = bw; resH = bh; App.Animate(.3); App.Changed(); return;
                }
                if (editMode && !C.Locked && !C.CleanDesktop && pressed && !moved && press >= 0 && press < C.Places.Count && MathF.Abs(x - px) + MathF.Abs(y - py) > (grab ? 2 : 6) && menu == null) { Place p = C.Places[press]; GridFor(v); moved = true; drag = p; dragV = v; lastGx = lastGy = -1; spots.TryGetValue(p, out Spot s); dx = s != null ? s.X : x; dy = s != null ? s.Y : y; px = x - dx; py = y - dy; Ui.Down = ""; }
                if (drag != null)
                {
                    if (v != dragV) { drag.Mon = v.Main ? "" : v.Id; dragV = v; }
                    dx = x - px; dy = y - py; Grid g = GridFor(v); int gx = Math.Clamp((int)MathF.Round((dx - g.X) / g.St), 0, g.Sx - drag.W * K), gy = Math.Clamp((int)MathF.Round((dy - g.Y) / g.St), 0, g.Sy - drag.H * K);
                    // the neighbours never move while a widget is dragged (pushing them made them bounce like ping-pong): it only takes the free place nearest to the mouse, next to them
                    if (gx != lastGx || gy != lastGy || v != lastGv)
                    {
                        lastGx = gx; lastGy = gy; lastGv = v; Grid gg = GridFor(v);
                        if (Free(v, gg, gx, gy, drag.W, drag.H, drag) || Near(v, gx, gy, drag.W, drag.H, drag, out gx, out gy)) { drag.X = gx; drag.Y = gy; drag.Mon = v.Main ? "" : v.Id; }
                    }
                    App.Animate(.5); App.Changed(); return;
                }
                if (Ui.Move(x, y)) { App.P.Cursor(Ui.Hot == "" || Ui.Hot[0] == 'w' && !editMode ? 0 : 1); App.Animate(); App.Changed(); }
                break;
            case Ev.Down:
                if (menu != null && Ui.At(x, y) is int i && (i < 0 || Ui.Zones[i].Id[0] != 'm')) { menu = null; App.Animate(); App.Changed(); return; }
                if (C.CleanDesktop && !editMode) { if (gone != null) { Ui.Press(x, y); App.Animate(); App.Changed(); } return; }
                if (peek != null && !InPeek(x, y) && At(v, x, y) != peek) { peek = null; App.Animate(.3); App.Changed(); }   // a click beside the "more" card closes it
                px = x; py = y; pressed = true; moved = false;
                int z = Ui.At(x, y);
                string zid = z >= 0 ? Ui.Zones[z].Id : ""; grab = false;
                if (!C.Locked && zid.Length > 4 && (zid.StartsWith("edrs") || zid.StartsWith("tbs")) && int.TryParse(zid.AsSpan(zid[0] == 'e' ? 4 : 3), out int ri) && ri >= 0 && ri < C.Places.Count)
                {
                    resizing = C.Places[ri]; resizeV = v; resW = resizing.W; resH = resizing.H; press = -1; menu = null; peek = null;
                    App.Animate(.2); App.Changed(); return;
                }
                if (!C.Locked && zid.StartsWith("tbm") && int.TryParse(zid.AsSpan(3), out int mi) && mi >= 0 && mi < C.Places.Count) { press = mi; grab = true; Ui.Down = ""; App.Animate(); App.Changed(); break; }
                Place q = InPeek(x, y) ? null : At(v, x, y);
                press = q != null && (z < 0 || Ui.Zones[z].Id.StartsWith('w')) ? C.Places.IndexOf(q) : -1;
                Ui.Press(x, y); App.Animate(); App.Changed(); break;
            case Ev.Up:
                pressed = false;
                if (resizing != null)
                {
                    Place rp = resizing; var sz = SizesOf(rp);
                    if (!moved && sz.Length > 1) { int cur = Array.IndexOf(sz, (rp.W, rp.H)); var nx = sz[(cur + 1) % sz.Length]; Resize(rp, nx.w, nx.h); }
                    else if (resW != rp.W || resH != rp.H) Resize(rp, resW, resH);
                    resizing = null; Ui.Down = ""; App.Animate(.5); App.Changed(); break;
                }
                if (drag != null) { drag = null; Ui.Down = ""; App.Save(); } else Ui.Release(x, y); App.Animate(.6); App.Changed(); break;
            case Ev.Right:
                if (C.CleanDesktop && !editMode) return;
                menu = At(v, x, y); menuMode = ""; menuV = v; menuX = x; menuY = y; App.Animate(); App.Changed(); break;
            case Ev.Wheel:
                if (C.CleanDesktop && !editMode) return;
                { Place p = At(v, x, y); if (p != null && (p.Stk != null ? StackWheel(p, n) : !editMode && Widget.Get(p.Key) is Widget w && w.Wheel(Data, n))) { App.Animate(.6); App.Changed(); } break; }
            case Ev.Key:
                if (n == 6)
                {
                    if (menu != null) { menu = null; App.Animate(); App.Changed(); }
                    else if (peek != null) { peek = null; App.Animate(.3); App.Changed(); }
                    else if (editMode) SetEditMode(false);
                }
                break;
            case Ev.Leave: if (n == 1 && (menu != null || peek != null)) { menu = null; peek = null; App.Changed(); } Ui.Leave(); App.Animate(); App.Changed(); break;
        }
    }
    public readonly int[] Seen = new int[9];   // the report: mouse events the widgets got, by kind (Ev)
    public void Step(float dt) { foreach (View v in App.Views) v.Ui?.Step(dt); Panel.View?.Ui?.Step(dt); Shell.Center?.Ui?.Step(dt); Shell.Step(dt); }
    int sec = -1; readonly HashSet<string> keys = new();
    /// <summary>twice a second: what the widgets show may have changed</summary>
    public void Tick()
    {
        Panel.Tick(); Shell.Tick(); Prof.Tick(); keys.Clear();
        if (!C.TipDrag && C.Onboarded && App.Now > 5 && C.Places.Count > 0 && Panel.View == null && !C.CleanDesktop && App.Views.Count > 0) { C.TipDrag = true; App.Save(); ShowTip(C.T("Віджети можна просто перетягувати мишкою. Наведи курсор на віджет - з'явиться панель: налаштування, розмір, видалення", "Drag widgets with the mouse. Hover a widget for its bar: settings, size, remove"), 10); }
        bool pcBig = false;
        if (!C.CleanDesktop || editMode) foreach (Place p in C.Places) { if (p.Stk != null) keys.UnionWith(p.Stk); else keys.Add(p.Key); if (p.Shown == "pc" && p.W >= 3) pcBig = true; }
        Data.PcDetailNeed = keys.Contains("pc") && (pcBig || peek?.Shown == "pc");
        if (Shell.IsQuickOpen) keys.Add("now");
        Data.Need(keys); App.Own.Pause(App.BgPaused || !App.Views.Exists(v => !v.Covered));
        if (C.CleanDesktop && !editMode)
        {
            if (gone != null && App.Now - goneT > 5.5) { App.Animate(.6); if (App.Now - goneT > 6.1) { gone = null; App.Changed(); } }
            return;
        }
        int s = DateTime.Now.Second;
        if (s != sec)
        {
            sec = s;
            int hr = DateTime.Now.Hour; string td = Rems.Today;
            foreach (Place p in C.Places)
            {
                bool live = false;
                if (p.Stk != null && p.Auto && StepSmart(p, App.Now, hr, td)) { live = true; App.Animate(.8); }
                Widget w = Widget.Get(p.Shown); if (live || w != null && w.Live(C, Data, s)) { View v = ViewOf(p); if (v != null) v.Dirty = true; }
            }
        }
        if (Data.Fresh) { Data.Fresh = false; App.Changed(); }
        if (gone != null && App.Now - goneT > 5.5) { App.Animate(.6); if (App.Now - goneT > 6.1) { gone = null; App.Changed(); } }
        // a widget without a card (the big clock) on a light wallpaper gets dark letters
        foreach (Place p in C.Places)
        {
            Widget w = Widget.Get(p.Shown); if (w == null || w.Card || p.Stk != null || !spots.TryGetValue(p, out Spot sp)) continue; View v = ViewOf(p); if (v == null) continue; Grid g = GridFor(v);
            float l = Bright(v, g.Px(p.X), g.Py(p.Y), Len(g, p.W), Len(g, p.H), C.Dim); if (l < 0) continue;
            bool light = sp.Light ? l > .5f : l > .64f; if (light != sp.Light) { sp.Light = light; v.Dirty = true; }
        }
    }
    public void Command(string s)
    {
        switch (s)
        {
            case "panel": Shell.CloseCenter(); Panel.Show(); break;
            case "palette": Shell.TogglePalette(); break;
            case "quickpanel": Shell.ToggleQuickPanel(); break;
            case "pausebg": App.BgPaused = !App.BgPaused; App.Animate(.2); App.Changed(); break;
            case "edit": SetEditMode(!editMode); break;
            case "clean": SetCleanDesktop(!C.CleanDesktop); break;
            case "ctrl": case "dock": Panel.Show("ctrl"); break;
            case "full": Shell.Full(); break;
            case "quit": App.P.Quit = true; break;
            case "next": { int i = Array.FindIndex(Scenes.All, d => d.Key == C.Scene); C.Scene = Scenes.All[(i + 1) % Scenes.All.Length].Key; App.Save(); App.Animate(); break; }
            case "lock": C.Locked = !C.Locked; App.Save(); break;
            case "auto": App.P.Autostart = !App.P.Autostart; break;
        }
    }
}
