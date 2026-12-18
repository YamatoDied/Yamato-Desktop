using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>The desktop widgets: the grid, free places, responsive preset compositions, edit / clean modes, profile swaps.</summary>
sealed partial class Desk
{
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
    const float Side = 26, Top = 26, Bottom = 26;   // free edges of the screen
    public static float BottomOf(bool dockOn) => Bottom;   // the dock of 2.0 is gone: the bottom edge is the same either way (the argument stays for old callers)
    public static Grid GridOf(View v) => GridOf(v, false);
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
    Grid GridFor(View v) => GridOf(v, false);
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
        if (C.Fresh && !C.CleanDesktop && C.Places.Count == 0) First();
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
        C.ClockLook = Profiles.Sets[0].Clock;
        C.Places.AddRange(Lay(Profiles.Sets[0].Wid));
        App.Save();
    }

    public List<Place> Lay(Profiles.Slot[] slots)
    {
        var view = App.Views.Find(v => v.Main) ?? (App.Views.Count > 0 ? App.Views[0] : null);
        return view == null ? new() : Compose(GridFor(view), slots);
    }

    // The gallery, setup and live desktop all use this solver. Never mutate a saved
    // desktop to make a preview. Exact anchors cost a single intersection test.
    public static List<Place> Compose(Grid g, Profiles.Slot[] slots)
    {
        var result = new List<Place>(slots.Length);
        bool Seat(Profiles.Slot slot, int w, int h)
        {
            int mx = g.Sx - w * K, my = g.Sy - h * K;
            if (mx < 0 || my < 0) return false;
            int x = Math.Clamp((int)MathF.Round(mx * slot.Ax + slot.Dx * K), 0, mx);
            int y = Math.Clamp((int)MathF.Round(my * slot.Ay + slot.Dy * K), 0, my);
            bool Clear(int i, int j)
            {
                foreach (var p in result) if (Over(i, j, w, h, p)) return false;
                return true;
            }
            int bx = x, by = y;
            if (!Clear(x, y))
            {
                int best = int.MaxValue;
                for (int j = 0; j <= my; j++) for (int i = 0; i <= mx; i++)
                {
                    int d = (x - i) * (x - i) + (y - j) * (y - j);
                    if (d >= best || !Clear(i, j)) continue;
                    bx = i; by = j; best = d;
                }
                if (best == int.MaxValue) return false;
            }
            result.Add(new Place { Key = slot.k, W = w, H = h, X = bx, Y = by });
            return true;
        }
        foreach (var slot in slots)
        {
            if (Seat(slot, slot.w, slot.h)) continue;
            var sizes = Widget.Get(slot.k).Sizes;
            bool placed = false;
            for (int area = slot.w * slot.h - 1; area > 0 && !placed; area--)
                foreach (var s in sizes)
                {
                    if (s.w * s.h != area || s.w > slot.w || s.h > slot.h) continue;
                    if (Seat(slot, s.w, s.h)) { placed = true; break; }
                }
        }
        if (result.Count < slots.Length && g.Nx * g.Ny >= slots.Length + 1)
        {
            // Very small work areas may fragment around a centred clock. Use a compact row layout.
            result.Clear();
            int n = 0;
            foreach (var slot in slots)
            {
                int w = slot.k == "clock" ? 2 : 1;
                result.Add(new Place { Key = slot.k, W = w, H = 1, X = (n % g.Nx) * K, Y = (n / g.Nx) * K });
                n += w;
            }
        }
        return result;
    }

    public bool PositionClock(int anchor = -1, int width = 0, int height = 0)
    {
        Place p = C.Places.Find(w => w.Key == "clock");
        if (p?.Pinned == true || p == null && Has("clock")) return false;
        View v = p == null ? App.Views.Find(x => x.Main) ?? App.Views[0] : ViewOf(p);
        Grid g = GridFor(v);
        if (width == 0) { width = p?.W ?? Math.Min(g.Nx, 4); height = p?.H ?? 1; }
        int sx = g.Sx - width * K, sy = g.Sy - height * K;
        int tx = anchor < 0 ? (p == null ? sx / 2 : p.X + (p.W - width) * K / 2) : sx * (anchor % 3) / 2;
        int ty = anchor < 0 ? (p == null ? sy / 2 : p.Y + (p.H - height) * K / 2) : sy * (anchor / 3) / 2;
        if (!Near(v, tx, ty, width, height, p, out int x, out int y)) return false;
        if (p != null && !C.CleanDesktop && p.X == x && p.Y == y && p.W == width && p.H == height) return true;
        Remember("Положення годинника", "Clock placement");
        if (p == null) { p = new Place { Key = "clock" }; C.Places.Add(p); }
        p.W = width; p.H = height; p.X = x; p.Y = y;
        C.CleanDesktop = false; Arrange(); App.Save(); App.Animate(.5); return true;
    }
    public bool Has(string key) => C.Places.Exists(p => p.Holds(key));
    public bool DuplicateWidget(Place source)
    {
        View v = ViewOf(source);
        if (v == null || !Near(v, source.X + K, source.Y, source.W, source.H, null, out int x, out int y))
        {
            ShowTip(C.T("Бракує місця для копії", "No room for another copy")); return false;
        }
        Remember("Копія віджета", "Duplicate widget", v);
        var copy = source.Copy(); copy.Pinned = false; copy.X = x; copy.Y = y;
        C.Places.Add(copy); App.Save(); App.Animate(); return true;
    }
    public void Toggle(string key)
    {
        Place s = C.Places.Find(p => p.Stk != null && p.Stk.Contains(key)); int i = C.Places.FindIndex(p => p.Key == key);
        if (s != null) { Remember("Стопка", "Stack"); s.Stk.Remove(key); Unstack(s); }
        else if (i >= 0) Remove(C.Places[i]);
        else if (App.Views.Count > 0) { Remember("Додано віджет", "Add widget"); Widget w = Widget.Get(key); View v = App.Views[0]; Grid g = GridFor(v); if (Near(v, (g.Sx - w.Sizes[0].w * K) / 2, (g.Sy - w.Sizes[0].h * K) / 2, w.Sizes[0].w, w.Sizes[0].h, null, out int x, out int y)) C.Places.Add(new Place { Key = key, X = x, Y = y, W = w.Sizes[0].w, H = w.Sizes[0].h }); }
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
        Remember("Вирівнювання", "Align widgets");
        foreach (Place p in C.Places) { if (p.Pinned || p.X < 0 || p.Y < 0) continue; p.X = (p.X + K / 2) / K * K; p.Y = (p.Y + K / 2) / K * K; }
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
}
