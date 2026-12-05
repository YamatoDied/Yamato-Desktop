using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>The widgets on the desktop: where they stand, how they are moved, the small menu of a widget.</summary>
sealed class Desk
{
    public readonly App App; readonly Config C; public Panel Panel; public readonly Data Data; public readonly Shell Shell;
    sealed class Spot { public float X, Y; public bool Set; } readonly Dictionary<Place, Spot> spots = new();
    Place drag, menu; View dragV, menuV; float dx, dy, px, py, menuX, menuY; bool pressed, moved; int press = -1;
    public Desk(App a) { App = a; C = a.C; Data = new Data(a); Panel = new Panel(a, this); Shell = new Shell(a, this); }
    public bool Moving(View v) => drag != null || v.Slide || v.Ui != null && v.Ui.Moving || v == Panel.View && Panel.Moving;

    /* ------------------------------------------------ the grid ------------------------------------------------ */
    public const float Gap = 18;
    /// <summary>a widget is W x H blocks big, but it stands on a finer grid: K steps per block (so it can stand in the middle between two blocks). Place.X / Y count steps</summary>
    public const int K = 2;
    public struct Grid
    {
        public float S, X, Y; public int Nx, Ny;           // block size, where the grid begins, blocks across and down
        public float St => (S + Gap) / K;                  // one step in pixels
        public int Sx => Nx * K; public int Sy => Ny * K;  // the grid in steps
        public float Px(int x) => X + x * St; public float Py(int y) => Y + y * St;
    }
    public static Grid GridOf(View v)
    {
        float s = Math.Clamp((v.LH - 150 + Gap) / 5 - Gap, 120, 200); var g = new Grid { S = s, Nx = Math.Max(2, (int)((v.LW - 80 + Gap) / (s + Gap))), Ny = Math.Max(2, (int)((v.LH - 130 + Gap) / (s + Gap))) };
        g.X = (v.LW - g.Nx * (s + Gap) + Gap) / 2; g.Y = (v.LH - 40 - g.Ny * (s + Gap) + Gap) / 2; return g;
    }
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
        Grid g = GridOf(v); rx = ry = 0; int best = int.MaxValue;
        for (int j = 0; j < g.Sy; j++) for (int i = 0; i < g.Sx; i++) { int d = (i - x) * (i - x) + (j - y) * (j - y); if (d < best && Free(v, g, i, j, w, h, not)) { best = d; rx = i; ry = j; } }
        return best < int.MaxValue;
    }
    /// <summary>after the monitors changed: everything gets a place that exists and nothing lies on another widget</summary>
    public void Arrange()
    {
        spots.Clear(); if (App.Views.Count == 0) return;
        if (C.Fresh && C.Places.Count == 0) First();
        bool seated = false;
        foreach (Place p in new List<Place>(C.Places))
        {
            View v = ViewOf(p); Grid g = GridOf(v); p.W = Math.Min(p.W, g.Nx); p.H = Math.Min(p.H, g.Ny);
            if (p.X == -1 && p.Y == -1) { seated = true; p.X = Math.Max(0, (g.Nx - p.W) * K / 2); p.Y = p.Key == "clock" ? (g.Ny > 3 ? K : 0) : (g.Ny - p.H) * K; }   // taken from the web version: the clock on top, the rest at the bottom
            if (Free(v, g, p.X, p.Y, p.W, p.H, p)) continue;
            if (Near(v, p.X, p.Y, p.W, p.H, p, out int x, out int y)) { p.X = x; p.Y = y; continue; }
            Widget w = Widget.Get(p.Key); (int w, int h) s = w != null ? (w.Sizes[0].w, w.Sizes[0].h) : (1, 1);   // no room in its size: the smallest one
            if (Near(v, p.X, p.Y, s.w, s.h, p, out x, out y)) { p.X = x; p.Y = y; p.W = s.w; p.H = s.h; }
            else { p.X = -100; p.Y = -100; }   // the screen is full: it waits off the grid (kept in the settings, not drawn) until there is room
        }
        if (seated) App.Save();
        App.Changed();
    }
    void First()
    {
        View v = App.Views[0]; Grid g = GridOf(v); int m = Math.Max(0, (g.Nx - 4) * K / 2), y = (g.Ny - 1) * K;   // all centred: the clock above, a row of 4 blocks below
        C.Places.Add(new Place { Key = "clock", X = m, Y = g.Ny > 3 ? K : 0, W = 4, H = 1 });
        C.Places.Add(new Place { Key = "now", X = m, Y = y, W = 2 }); C.Places.Add(new Place { Key = "pc", X = m + 2 * K, Y = y }); C.Places.Add(new Place { Key = "cal", X = m + 3 * K, Y = y });
        App.Save();
    }
    public bool Has(string key) => C.Places.Exists(p => p.Key == key);
    public void Toggle(string key)
    {
        int i = C.Places.FindIndex(p => p.Key == key);
        if (i >= 0) C.Places.RemoveAt(i);
        else { Widget w = Widget.Get(key); View v = App.Views[0]; Grid g = GridOf(v); if (Near(v, (g.Nx - w.Sizes[0].w) * K / 2, (g.Ny - w.Sizes[0].h) * K / 2, w.Sizes[0].w, w.Sizes[0].h, null, out int x, out int y)) C.Places.Add(new Place { Key = key, X = x, Y = y, W = w.Sizes[0].w, H = w.Sizes[0].h }); }
        menu = null; App.Save();
    }
    void Resize(Place p, int w, int h)
    {
        View v = ViewOf(p); Grid g = GridOf(v); int x = Math.Min(p.X, (g.Nx - w) * K), y = Math.Min(p.Y, (g.Ny - h) * K); if (x < 0 || y < 0) return;
        p.W = w; p.H = h; Push(v, p, x, y); App.Save(); App.Animate();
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
        Grid g = GridOf(v); var (a, b) = Colors(v);
        for (int pass = 0; pass < 2; pass++) foreach (Place p in C.Places) if (ViewOf(p) == v && (p == drag) == (pass == 1) && (p == drag || p.X >= 0 && p.Y >= 0 && p.X + p.W * K <= g.Sx && p.Y + p.H * K <= g.Sy)) One(v, c, g, p, a, b);
        if (menu != null && menuV == v) Menu(v, c, a, b);
        v.Boxes = box.ToArray();
    }
    void One(View v, Canvas c, in Grid g, Place p, uint a, uint b)
    {
        Widget w = Widget.Get(p.Key); if (w == null) return;
        float tx = g.Px(p.X), ty = g.Py(p.Y), W = Len(g, p.W), H = Len(g, p.H); if (!spots.TryGetValue(p, out Spot s)) spots[p] = s = new Spot();
        if (p == drag) { s.X = dx; s.Y = dy; s.Set = true; } else if (!s.Set) { s.X = tx; s.Y = ty; s.Set = true; }
        else { float k = MathF.Min(1, v.Dt * 14); s.X += (tx - s.X) * k; s.Y += (ty - s.Y) * k; if (MathF.Abs(tx - s.X) + MathF.Abs(ty - s.Y) < .4f) { s.X = tx; s.Y = ty; } else v.Slide = true; }
        float r = g.S * .17f, hov = ui.Button(c, "w" + p.Key, s.X, s.Y, W, H, null); box.Add(s.X); box.Add(s.Y); box.Add(W); box.Add(H);
        if (p == drag) { c.Line(tx, ty, W, H, r, 2, 0x50FFFFFF); }
        c.Dx = s.X; c.Dy = s.Y;
        if (w.Card)
        {
            c.Shadow(0, 8, W, H, r, p == drag ? 34 : 22, p == drag ? 0x70000000u : 0x48000000u); float gl = C.Glow ? 1 : 0;
            c.Glass(0, 0, W, H, r, Col.A(a, (.26f + hov * .08f) * gl), Col.A(b, (.24f + hov * .08f) * gl), .30f - hov * .05f);
        }
        w.Draw(new Draw { C = c, Ui = ui, App = App, Data = Data, W = W, H = H, Bw = p.W, Bh = p.H, S = g.S / 172f, A = a, B = b, Hover = hov });
        c.Dx = c.Dy = 0; c.NoClip();
    }
    void Menu(View v, Canvas c, uint a, uint b)
    {
        Widget w = Widget.Get(menu.Key); float mw = 208, mh = 92 + 38 * 2, x = Math.Clamp(menuX, 10, v.LW - mw - 10), y = Math.Clamp(menuY, 10, v.LH - mh - 10); Place m = menu;
        c.Shadow(x, y + 10, mw, mh, 20, 26, 0x70000000); c.Glass(x, y, mw, mh, 20, Col.A(a, .12f), Col.A(b, .12f), .62f); ui.Button(c, "menu", x, y, mw, mh, null); box.Add(x); box.Add(y); box.Add(mw); box.Add(mh);
        c.Text(C.En ? w.En : w.Ua, x + 18, y + 30, 14, Col.White, 2, 0, mw - 36);
        float bx = x + 14;
        foreach (var s in w.Sizes)
        {
            string id = "ms" + s.w + s.h; int sw = s.w, sh = s.h; bool on = m.W == s.w && m.H == s.h; float h = ui.Button(c, id, bx, y + 42, 34, 34, () => { Resize(m, sw, sh); });
            c.Rect(bx, y + 42, 34, 34, 10, on ? Col.A(a, .9f) : Col.A(Col.White, .1f + h * .12f)); float k = 5.2f; c.Rect(bx + 17 - s.w * k / 2, y + 59 - s.h * k / 2, s.w * k - 1, s.h * k - 1, 1.6f, on ? 0xFF10131C : 0xE0FFFFFF); bx += 38;
        }
        void Row(string id, string ico, string t, float ry, Action f) { float h = ui.Button(c, id, x + 8, ry, mw - 16, 34, f); c.Rect(x + 8, ry, mw - 16, 34, 12, Col.A(Col.White, h * .14f)); c.Icon(ico, x + 18, ry + 8, 18, 0xD0FFFFFF); c.Text(t, x + 46, ry + 22, 13.5f, Col.White, 1); }
        Row("mset", Ico.Gear, C.T("Налаштування", "Settings"), y + 86, () => { menu = null; Panel.Show(); }); Row("mdel", Ico.Trash, C.T("Прибрати віджет", "Remove widget"), y + 122, () => { C.Places.Remove(m); menu = null; App.Save(); });
    }

    /* ------------------------------------------------ the mouse ------------------------------------------------ */
    public int Hit(View v, float x, float y) { if (drag != null || pressed) return 1; float[] b = v.Boxes; for (int i = 0; i + 3 < b.Length; i += 4) if (x >= b[i] && y >= b[i + 1] && x < b[i] + b[i + 2] && y < b[i + 1] + b[i + 3]) return 1; return 0; }
    Place At(View v, float x, float y) { Grid g = GridOf(v); for (int i = C.Places.Count - 1; i >= 0; i--) { Place p = C.Places[i]; float a = g.Px(p.X), b = g.Py(p.Y); if (ViewOf(p) == v && x >= a && y >= b && x < a + Len(g, p.W) && y < b + Len(g, p.H)) return p; } return null; }
    public void Input(View v, Ev e, float x, float y, int n)
    {
        Ui Ui = v.Ui ??= new Ui(App); if (v == Panel.View) { Panel.Input(Ui, e, x, y, n); return; }
        if (Shell.Has(v)) { Shell.Input(v, Ui, e, x, y, n); return; }
        Seen[(int)e]++;
        switch (e)
        {
            case Ev.Move:
                if (pressed && !moved && press >= 0 && MathF.Abs(x - px) + MathF.Abs(y - py) > 9 && !C.Locked && menu == null) { Place p = C.Places[press]; Grid g = GridOf(v); moved = true; drag = p; dragV = v; spots.TryGetValue(p, out Spot s); dx = s != null ? s.X : x; dy = s != null ? s.Y : y; px = x - dx; py = y - dy; Ui.Down = ""; }
                if (drag != null)
                {
                    if (v != dragV) { drag.Mon = v.Main ? "" : v.Id; dragV = v; }
                    dx = x - px; dy = y - py; Grid g = GridOf(v); int gx = Math.Clamp((int)MathF.Round((dx - g.X) / g.St), 0, (g.Nx - drag.W) * K), gy = Math.Clamp((int)MathF.Round((dy - g.Y) / g.St), 0, (g.Ny - drag.H) * K);
                    if (gx != drag.X || gy != drag.Y) Push(v, drag, gx, gy); App.Animate(.5); App.Changed(); return;
                }
                if (Ui.Move(x, y)) { App.P.Cursor(Ui.Hot == "" || Ui.Hot[0] == 'w' ? 0 : 1); App.Animate(); App.Changed(); }
                break;
            case Ev.Down:
                if (menu != null && Ui.At(x, y) is int i && (i < 0 || Ui.Zones[i].Id[0] != 'm')) { menu = null; App.Animate(); App.Changed(); return; }
                px = x; py = y; pressed = true; moved = false; Place q = At(v, x, y); int z = Ui.At(x, y); press = q != null && z >= 0 && Ui.Zones[z].Drag == null ? C.Places.IndexOf(q) : -1; Ui.Press(x, y); App.Animate(); App.Changed(); break;
            case Ev.Up:
                pressed = false; if (drag != null) { drag = null; Ui.Down = ""; App.Save(); } else Ui.Release(x, y); App.Animate(.6); App.Changed(); break;
            case Ev.Right: menu = At(v, x, y); menuV = v; menuX = x; menuY = y; App.Animate(); App.Changed(); break;
            case Ev.Wheel: { Place p = At(v, x, y); if (p != null && Widget.Get(p.Key).Wheel(Data, n)) { App.Animate(); App.Changed(); } break; }
            case Ev.Leave: if (menu != null && n == 1) { menu = null; App.Changed(); } Ui.Leave(); App.Animate(); App.Changed(); break;
        }
    }
    public readonly int[] Seen = new int[9];   // the report: mouse events the widgets got, by kind (Ev)
    public void Step(float dt) { foreach (View v in App.Views) v.Ui?.Step(dt); Panel.View?.Ui?.Step(dt); Shell.Dock?.Ui?.Step(dt); Shell.Bar?.Ui?.Step(dt); Shell.Step(dt); }
    int sec = -1;
    /// <summary>twice a second: what the widgets show may have changed</summary>
    public void Tick()
    {
        Panel.Tick(); Shell.Tick(); Data.Need(C.Places); App.Own.Pause(!App.Views.Exists(v => !v.Covered)); int s = DateTime.Now.Second; if (s != sec) { sec = s; foreach (Place p in C.Places) { Widget w = Widget.Get(p.Key); if (w != null && w.Live(C, Data, s)) { View v = ViewOf(p); if (v != null) v.Dirty = true; } } }
        if (Data.Fresh) { Data.Fresh = false; App.Changed(); }
    }
    public void Command(string s)
    {
        switch (s)
        {
            case "panel": Panel.Show(); break;
            case "dock": Panel.Show("dock"); break;
            case "full": Shell.Full(); break;
            case "abpos": Shell.Repos(); break;
            case "quit": App.P.Quit = true; break;
            case "next": { int i = Array.FindIndex(Scenes.All, d => d.Key == C.Scene); C.Scene = Scenes.All[(i + 1) % Scenes.All.Length].Key; App.Save(); App.Animate(); break; }
            case "lock": C.Locked = !C.Locked; App.Save(); break;
            case "auto": App.P.Autostart = !App.P.Autostart; break;
            case "web": C.Save(); if (App.P.GiveBack(C)) App.P.Quit = true; break;
        }
    }
}
