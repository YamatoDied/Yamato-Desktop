using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>The desktop widgets: where exactly a widget stands in pixels (on a step of the grid, at the edge of the screen, in its middle), how much room it really takes, and what it snaps to while it is moved.</summary>
sealed partial class Desk
{
    /// <summary>how near a widget comes to the edge of the screen, and to another widget</summary>
    public const float Edge = 6, Apart = 8;
    /// <summary>a rectangle in logical pixels</summary>
    internal readonly record struct Area(float L, float T, float R, float B)
    {
        public float W => R - L; public float H => B - T;
        public bool Has(float x, float y) => x >= L && y >= T && x < R && y < B;
        public Area Move(float x, float y) => new(L + x, T + y, R + x, B + y);
        public Area Join(in Area o) => new(MathF.Min(L, o.L), MathF.Min(T, o.T), MathF.Max(R, o.R), MathF.Max(B, o.B));
    }

    /* ------------------------------------------------ how much of its box a widget fills ------------------------------------------------ */
    readonly Dictionary<(int look, int w, int h, int bw, int bh, int set), Area> inks = new(); Canvas dry;
    static int Blocks(int have, int steps, int zoom) => Place.Steps(have, zoom) == steps ? have : Math.Max(1, steps % K == 0 ? steps / K : steps * 100 / (K * zoom));
    /// <summary>a card fills its whole box. The big clock has no card: only its digits and its date count, so another widget can stand right beside them.
    /// The size is taken from the widest times and dates, so it does not change with the time</summary>
    internal Area Ink(Place p, in Grid g, int sw, int sh)
    {
        float W = LenS(g, sw), H = LenS(g, sh); var box = new Area(0, 0, W, H);
        if (p == null || p.Stk != null || App.Font == null || Widget.Get(p.Key) is not Widget w || w.Card || C.ClockLook == 9) return box;   // 9: in words, every five minutes another shape
        int bw = Blocks(p.W, sw, p.Zoom), bh = Blocks(p.H, sh, p.Zoom), style = StyleOf(p);
        var key = (C.ClockLook, (int)MathF.Round(W), (int)MathF.Round(H), bw, bh, (C.Sec ? 1 : 0) | (C.H12 ? 2 : 0) | (C.En ? 4 : 0) | style << 3);
        if (inks.TryGetValue(key, out Area k)) return k;
        dry ??= new Canvas(); bool any = false; int force = Clock.Force; Clock.Force = -1;
        foreach (DateTime t in Clock.Widest)
        {
            dry.Begin(App.Font, 1); dry.Dry = true; dry.Code = style == Look.Code; Clock.At = t;
            w.Draw(new Draw { C = dry, Ui = editInertUi ??= new Ui(App), App = App, Data = Data, W = W, H = H, Bw = bw, Bh = bh, S = 1, A = Col.White, B = Col.White, Style = style, R = 0 });
            if (dry.Reach(out float l, out float tp, out float r, out float b)) { var one = new Area(l, tp, r, b); k = any ? k.Join(one) : one; any = true; }
        }
        Clock.At = null; Clock.Force = force; if (inks.Count > 60) inks.Clear();
        k = any ? new Area(Math.Clamp(k.L - 4, 0, W / 2), Math.Clamp(k.T - 4, 0, H / 2), Math.Clamp(k.R + 4, W / 2, W), Math.Clamp(k.B + 4, H / 2, H)) : box;
        return inks[key] = k;
    }

    /* ------------------------------------------------ where it stands ------------------------------------------------ */
    /// <summary>the step at which a widget of n steps is nearest to the middle</summary>
    static int Mid(float centre, float from, float st, int all, int n) => Math.Clamp((int)MathF.Round((centre - (n * st - Gap) / 2 - from) / st), 0, Math.Max(0, all - n));
    static int MidX(in Grid g, int n) => Mid(g.Cx, g.X, g.St, g.Sx, n);
    static int MidY(in Grid g, int n) => Mid(g.Cy, g.Y, g.St, g.Sy, n);
    static float StandX(in Grid g, int a, int x, int n, in Area k) => a switch { 1 => g.L + Edge - k.L + x * g.St, 3 => g.R - Edge - k.R - (g.Sx - n - x) * g.St, 2 when x == MidX(g, n) => g.Cx - (k.L + k.R) / 2, _ => g.Px(x) };
    static float StandY(in Grid g, int a, int y, int n, in Area k) => a switch { 1 => g.T + Edge - k.T + y * g.St, 3 => g.B - Edge - k.B - (g.Sy - n - y) * g.St, 2 when y == MidY(g, n) => g.Cy - (k.T + k.B) / 2, _ => g.Py(y) };
    /// <summary>the upper left corner of its box</summary>
    internal (float x, float y) Stand(in Grid g, Place p) { Area k = Ink(p, g, p.Sw, p.Sh); return (StandX(g, p.Ax, p.X, p.Sw, k), StandY(g, p.Ay, p.Y, p.Sh, k)); }
    /// <summary>what one sees of it</summary>
    internal Area AreaOf(in Grid g, Place p) => AreaAt(g, p, p.X, p.Y, p.Sw, p.Sh);
    /// <summary>the same if it stood at the step x, y and were w x h steps big; p == null: a new card</summary>
    Area AreaAt(in Grid g, Place p, int x, int y, int w, int h) { Area k = Ink(p, g, w, h); return k.Move(StandX(g, p?.Ax ?? 0, x, w, k), StandY(g, p?.Ay ?? 0, y, h, k)); }
    /// <summary>too near to each other to stand side by side (a name under the widget needs its place, too)</summary>
    bool Close(in Area a, in Area b) { float v = C.Titles ? Gap - 1 : Apart; return a.L < b.R + Apart && b.L < a.R + Apart && a.T < b.B + v && b.T < a.B + v; }
    /// <summary>a widget that gets another size keeps the edge or the middle it stands on. Below zero: it does not fit the screen</summary>
    static (int x, int y) Held(in Grid g, Place p, int w, int h) => (Held(p.Ax, p.X, p.Sw, w, g.Sx, MidX(g, p.Sw), MidX(g, w)), Held(p.Ay, p.Y, p.Sh, h, g.Sy, MidY(g, p.Sh), MidY(g, h)));
    static int Held(int a, int at, int was, int now, int all, int mid, int newMid) => Math.Min(a == 3 ? Math.Max(0, at + was - now) : a == 2 && at == mid ? newMid : at, all - now);

    /* ------------------------------------------------ moving with the mouse ------------------------------------------------ */
    const float Pull = 16;   // the middle of the screen takes hold of a widget that comes so near
    readonly List<(int a, int at, float d)> snapX = new(), snapY = new(); (int x, int y, View v) nearTried;
    /// <summary>what is near on one axis, the nearest first: the steps of the grid, the steps between it and the edges of the screen (and the lines of the widgets that stand there), exactly the middle</summary>
    static void Snaps(List<(int a, int at, float d)> l, float pos, float from, float st, int all, int n, float lo, float hi, float centre, float k0, float k1, List<(int a, int at, int n)> others)
    {
        l.Clear(); int max = all - n;
        int Step(float zero) => Math.Clamp((int)MathF.Round((pos - zero) / st), 0, max);
        bool Beside(int a, int at) => others.Exists(o => o.a == a && (o.at == at || o.at + o.n == at || at + n == o.at || at + n == o.at + o.n));
        int i = Step(from); l.Add((0, i, MathF.Abs(pos - from - i * st)));
        // The digits of the clock are smaller than its box: between the last step of the grid and the edge there may be room for two or three steps more. They are counted from the edge
        float e = lo + Edge - k0; i = Step(e); if (i == 0 || e + i * st < from - st * .35f || Beside(1, i)) l.Add((1, i, MathF.Abs(pos - e - i * st)));
        e = hi - Edge - k1 - max * st; i = Step(e); if (i == max || e + i * st > from + max * st + st * .35f || Beside(3, i)) l.Add((3, i, MathF.Abs(pos - e - i * st)));
        float m = MathF.Abs(pos - centre + (k0 + k1) / 2); if (m <= Pull) l.Add((2, Mid(centre, from, st, all, n), m * .1f));
        l.Sort((p, q) => p.d.CompareTo(q.d));
    }
    /// <summary>the widget in hand gets the free place nearest to the mouse. The neighbours never move while a widget is dragged (pushing them made them bounce like ping-pong)</summary>
    void DragTo(View v, in Grid g)
    {
        Place p = drag; int w = p.Sw, h = p.Sh; Area k = Ink(p, g, w, h); var ox = new List<(int, int, int)>(); var oy = new List<(int, int, int)>(); var there = new List<Area>();
        foreach (Place q in C.Places) if (q != p && q.X >= 0 && ViewOf(q) == v) { ox.Add((q.Ax, q.X, q.Sw)); oy.Add((q.Ay, q.Y, q.Sh)); there.Add(AreaOf(g, q)); }
        Snaps(snapX, dx, g.X, g.St, g.Sx, w, g.L, g.R, g.Cx, k.L, k.R, ox); Snaps(snapY, dy, g.Y, g.St, g.Sy, h, g.T, g.B, g.Cy, k.T, k.B, oy);
        float best = float.MaxValue; (int a, int at, float d) bx = default, by = default;
        foreach (var x in snapX) foreach (var y in snapY)
        {
            float d = x.d * x.d + y.d * y.d; if (d >= best) continue; Area a = k.Move(StandX(g, x.a, x.at, w, k), StandY(g, y.a, y.at, h, k));
            bool free = true; foreach (Area o in there) if (Close(a, o)) { free = false; break; }
            if (free) { best = d; bx = x; by = y; }
        }
        if (best < float.MaxValue) { nearTried = (-1, -1, null); Put(bx.a, bx.at, by.a, by.at); return; }
        var at = (snapX.Find(o => o.a == 0).at, snapY.Find(o => o.a == 0).at, v); if (at == nearTried) return; nearTried = at;   // all taken here: the nearest free step, looked for once per step
        int ax = p.Ax, ay = p.Ay; p.Ax = p.Ay = 0; if (Near(v, at.Item1, at.Item2, w, h, p, out int nx, out int ny)) Put(0, nx, 0, ny); else { p.Ax = ax; p.Ay = ay; }
        void Put(int a, int x, int b, int y) { dragV = v; p.Ax = a; p.X = x; p.Ay = b; p.Y = y; p.Mon = v.Main ? "" : v.Id; }
    }
    /// <summary>while a widget is moved: the middle of the screen (bright when the widget stands exactly on it) and the lines it shares with others</summary>
    void Guides(View v, Canvas c, in Grid g, Place p)
    {
        Area a = AreaOf(g, p); bool mx = p.Ax == 2 && p.X == MidX(g, p.Sw), my = p.Ay == 2 && p.Y == MidY(g, p.Sh); uint calm = Col.A(Col.White, .2f * gridA), on = Theme.AccentCyan;
        c.Rect(g.Cx - (mx ? 1 : .5f), 0, mx ? 2 : 1, v.LH, 0, mx ? on : calm); c.Rect(0, g.Cy - (my ? 1 : .5f), v.LW, my ? 2 : 1, 0, my ? on : calm);
        c.Dot(g.Cx, g.Cy, mx || my ? 5 : 3, mx || my ? on : Col.A(Col.White, .5f * gridA));
        uint line = Col.A(on, .6f); Span<bool> done = stackalloc bool[4];
        foreach (Place q in C.Places)
        {
            if (q == p || q.X < 0 || ViewOf(q) != v) continue; Area o = AreaOf(g, q); float t = MathF.Min(a.T, o.T) - 12, b = MathF.Max(a.B, o.B) + 12, l = MathF.Min(a.L, o.L) - 12, r = MathF.Max(a.R, o.R) + 12;
            if (!done[0] && MathF.Abs(o.L - a.L) < 1) { done[0] = true; c.Rect(a.L - .5f, t, 1, b - t, 0, line); }
            if (!done[1] && MathF.Abs(o.R - a.R) < 1) { done[1] = true; c.Rect(a.R - .5f, t, 1, b - t, 0, line); }
            if (!done[2] && MathF.Abs(o.T - a.T) < 1) { done[2] = true; c.Rect(l, a.T - .5f, r - l, 1, 0, line); }
            if (!done[3] && MathF.Abs(o.B - a.B) < 1) { done[3] = true; c.Rect(l, a.B - .5f, r - l, 1, 0, line); }
        }
    }
}
