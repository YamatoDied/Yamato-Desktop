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
        public float L, T, R, B, Cx, Cy;                   // the free part of the screen (without the taskbar) and the middle of the screen
        public float St => (S + Gap) / K;                  // one step in pixels
        public float Px(int x) => X + x * St; public float Py(int y) => Y + y * St;
    }
    public static float Zoom = 1, UiZoom = 1;   // Config.Zoom: the widgets bigger or smaller than the usual; Config.UiZoom: the windows, menus and buttons of the program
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
        float s = Math.Clamp(MathF.Min((wH - 150 + Gap) / 5 - Gap, 240) * Zoom, 100, 480); var g = new Grid { S = s, L = wLeft, T = wTop, R = wLeft + wW, B = wTop + wH, Cx = v.LW / 2, Cy = v.LH / 2 };
        float uw = MathF.Max(s * 2, wW - Side * 2), uh = MathF.Max(s * 2, wH - Top - bot);   // the steps cover the whole free screen, not only whole blocks
        g.Sx = Math.Max(2 * K, (int)((uw + Gap) / g.St)); g.Sy = Math.Max(2 * K, (int)((uh + Gap) / g.St)); g.Nx = g.Sx / K; g.Ny = g.Sy / K;
        g.X = wLeft + (wW - (g.Sx * g.St - Gap)) / 2; g.Y = wTop + Top + (uh - (g.Sy * g.St - Gap)) / 2; return g;
    }
    Grid GridFor(View v) => GridOf(v, false);
    static float Len(in Grid g, int n) => n * (g.S + Gap) - Gap;
    static float LenS(in Grid g, int steps) => steps * g.St - Gap;
    /// <summary>how much bigger than usual the widget is drawn</summary>
    static float ZoomOf(in Grid g, Place p) => p.Zoom == 100 ? 1 : MathF.Min(p.Zoom / 100f, MathF.Min(LenS(g, p.Sw) / Len(g, p.W), LenS(g, p.Sh) / Len(g, p.H)));
    // In all that follows w and h are steps of the grid, not blocks
    /// <summary>like: the widget it is asked for (when it does not stand yet), null = a card</summary>
    bool Free(View v, in Grid g, int x, int y, int w, int h, Place not, Place like = null)
    {
        if (x < 0 || y < 0 || x + w > g.Sx || y + h > g.Sy) return false;
        Area a = AreaAt(g, like ?? not, x, y, w, h);
        foreach (Place p in C.Places) if (p != not && p.X >= 0 && ViewOf(p) == v && Close(a, AreaOf(g, p))) return false;
        return true;
    }
    /// <summary>a widget of w x h steps at x, y lies on p</summary>
    static bool Over(int x, int y, int w, int h, Place p) => x < p.X + p.Sw && p.X < x + w && y < p.Y + p.Sh && p.Y < y + h;
    /// <summary>the free place nearest to x, y. clear: away from the icons of the desktop, too, if there is such a place</summary>
    bool Near(View v, int x, int y, int w, int h, Place not, out int rx, out int ry, bool clear = false, Place like = null)
    {
        Grid g = GridFor(v); rx = ry = 0; int best = int.MaxValue; Place me = like ?? not; Area k = Ink(me, g, w, h); int ax = me?.Ax ?? 0, ay = me?.Ay ?? 0;
        var there = new List<Area>(); foreach (Place p in C.Places) if (p != not && p.X >= 0 && ViewOf(p) == v) there.Add(AreaOf(g, p));
        for (int j = 0; j <= g.Sy - h; j++) for (int i = 0; i <= g.Sx - w; i++)
        {
            int d = (i - x) * (i - x) + (j - y) * (j - y); if (d >= best) continue;
            Area a = k.Move(StandX(g, ax, i, w, k), StandY(g, ay, j, h, k)); bool free = true; foreach (Area o in there) if (Close(a, o)) { free = false; break; }
            if (free && !(clear && UnderIcon(v, a))) { best = d; rx = i; ry = j; }
        }
        return best < int.MaxValue || clear && Near(v, x, y, w, h, not, out rx, out ry, false, like);
    }

    /* ------------------------------------------------ the icons of Windows: they are drawn in front of the widgets, so the widgets go around them ------------------------------------------------ */
    int[] icons = Array.Empty<int>(), iconsSeen = Array.Empty<int>(); int iconsWant = 1, iconsAt, iconsBlank;   // iconsWant > 0: where the icons are is not known yet, look again at that reading of them
    bool IconsKnown => iconsWant == 0;
    /// <summary>the monitors changed: Explorer moves its icons a moment later, so they are looked at again only after two more readings (~3 s)</summary>
    public void IconsMoved() { icons = iconsSeen = Array.Empty<int>(); iconsBlank = 0; iconsWant = App.P.IconScans + 2; }
    bool UnderIcon(View v, in Area a)
    {
        const float Slack = 4;   // touching with the empty edge of an icon is not lying under it
        float l = v.X + (a.L + Slack) * v.Scale, t = v.Y + (a.T + Slack) * v.Scale, r = v.X + (a.R - Slack) * v.Scale, b = v.Y + (a.B - Slack) * v.Scale;
        int[] k = icons; for (int i = 0; i + 3 < k.Length; i += 4) if (k[i] < r && k[i + 2] > l && k[i + 1] < b && k[i + 3] > t) return true;
        return false;
    }
    internal bool UnderIcon(Place p) => ViewOf(p) is View v && p.X >= 0 && p.Y >= 0 && UnderIcon(v, AreaOf(GridFor(v), p));
    /// <summary>widgets under icons go to the nearest clear place. Neighbours that stand side by side go together, so a column stays a column;
    /// only when there is no room for all of them each one looks for itself. No room at all: it stays where it is</summary>
    void StepAside()
    {
        if (icons.Length == 0) return;
        foreach (View v in App.Views) StepAside(v, C.Places.FindAll(p => !p.Pinned && !p.OnIcons && p.X >= 0 && p.Y >= 0 && ViewOf(p) == v));
    }
    void StepAside(View v, List<Place> left)
    {
        Grid g = GridFor(v);
        while (left.Count > 0)
        {
            var block = Together(left); if (!block.Exists(UnderIcon)) continue;
            int best = int.MaxValue, bx = 0, by = 0; var there = new List<Area>(); foreach (Place q in C.Places) if (q.X >= 0 && !block.Contains(q) && ViewOf(q) == v) there.Add(AreaOf(g, q));
            bool Fits(int dx, int dy)
            {
                foreach (Place p in block)
                {
                    int x = p.X + dx, y = p.Y + dy;
                    if (x < 0 || y < 0 || x + p.Sw > g.Sx || y + p.Sh > g.Sy) return false;
                    Area a = AreaAt(g, p, x, y, p.Sw, p.Sh); if (UnderIcon(v, a)) return false;
                    foreach (Area o in there) if (Close(a, o)) return false;
                }
                return true;
            }
            for (int dy = -g.Sy; dy <= g.Sy; dy++) for (int dx = -g.Sx; dx <= g.Sx; dx++) { int d = dx * dx + dy * dy; if (d < best && Fits(dx, dy)) { best = d; bx = dx; by = dy; } }
            if (best < int.MaxValue) { foreach (Place p in block) Aside(p, p.X + bx, p.Y + by); continue; }
            foreach (Place p in block) if (UnderIcon(p) && Near(v, p.X, p.Y, p.Sw, p.Sh, p, out int x, out int y, clear: true)) Aside(p, x, y);
        }
    }
    static void Aside(Place p, int x, int y) { if (p.X == x && p.Y == y) return; if (p.HomeX < 0) { p.HomeX = p.X; p.HomeY = p.Y; } p.X = x; p.Y = y; }
    /// <summary>nothing between them (corners do not count)</summary>
    static bool Touch(Place a, Place b)
    {
        int x = Math.Min(a.X + a.Sw, b.X + b.Sw) - Math.Max(a.X, b.X), y = Math.Min(a.Y + a.Sh, b.Y + b.Sh) - Math.Max(a.Y, b.Y);
        return x >= 0 && y >= 0 && x + y > 0;
    }
    /// <summary>twice a second. The widgets move only once after the start or a change of the monitors, not every time a file lands on the desktop</summary>
    internal void WatchIcons()
    {
        int n = App.P.IconScans; if (IconsKnown) { if (n != iconsAt) { iconsAt = n; icons = App.P.DeskIcons; } return; }
        if (n < iconsWant || drag != null || resizing != null || pressed || editMode) return;
        // After a login Explorer fills its desktop bit by bit: two readings must be the same, and that there are no icons at all is believed only after ~30 s
        int[] seen = App.P.DeskIcons; bool same = seen.AsSpan().SequenceEqual(iconsSeen); iconsSeen = seen;
        if (!same || seen.Length == 0 && ++iconsBlank < 20) { iconsWant = n + 1; return; }
        iconsWant = 0; iconsAt = n; icons = seen;
        var was = C.Places.ConvertAll(p => (p, p.X, p.Y));
        Arrange();
        var moved = was.FindAll(o => o.p.X != o.X || o.p.Y != o.Y); if (moved.Count == 0) return;
        if (!CanUndo && !C.CleanDesktop)
        {   // "Undo" puts them back where they were, and there they stay, icons or not
            var now = moved.ConvertAll(o => o.p.Copy());
            foreach (var (p, x, y) in moved) { p.X = x; p.Y = y; p.HomeX = p.HomeY = -1; p.OnIcons = true; }
            undo = Capture("Віджети обійшли іконки", "Widgets moved clear of icons", null); redo = null;
            for (int i = 0; i < now.Count; i++) { Place p = moved[i].p; p.X = now[i].X; p.Y = now[i].Y; p.HomeX = now[i].HomeX; p.HomeY = now[i].HomeY; p.OnIcons = now[i].OnIcons; }
        }
        Log.Add($"icons: {icons.Length / 4} on the desktop, {moved.Count} widgets went around them");
        App.Save(); App.Animate(.8);
    }
    /// <summary>after the monitors changed: everything gets a place that exists and nothing lies on another widget</summary>
    public void Arrange()
    {
        if (spots.Count > 0) { var dead = new List<Place>(); foreach (var k in spots.Keys) if (!C.Places.Contains(k)) dead.Add(k); foreach (Place k in dead) spots.Remove(k); }
        Zoom = Math.Clamp(C.Zoom, Config.ZoomMin, Config.ZoomMax) / 100f; UiZoom = Math.Clamp(C.UiZoom, Config.UiMin, Config.UiMax) / 100f; if (App.Views.Count == 0) return;
        if (C.Fresh && !C.CleanDesktop && C.Places.Count == 0) First();
        bool seated = false; var guests = Follow();
        // First everything goes home, then around the icons of now. A home where another widget was put meanwhile is lost
        if (IconsKnown) foreach (Place p in C.Places)
        {
            if (p.HomeX < 0) continue; View hv = ViewOf(p); Grid hg = hv != null ? GridFor(hv) : default;
            if (hv == null || !C.Places.Exists(q => q != p && q.HomeX < 0 && q.X >= 0 && ViewOf(q) == hv && Close(AreaAt(hg, p, p.HomeX, p.HomeY, p.Sw, p.Sh), AreaOf(hg, q)))) { p.X = p.HomeX; p.Y = p.HomeY; }
            p.HomeX = p.HomeY = -1;
        }
        guests.AddRange(C.Places.FindAll(p => !guests.Contains(p)));   // who came over from another screen looks for a place around the others
        foreach (Place p in guests)
        {
            View v = ViewOf(p); if (v == null) continue; Grid g = GridFor(v); if (p.Zoom > 100 && (p.Sw > g.Sx || p.Sh > g.Sy)) p.Zoom = 100; p.W = Math.Min(p.W, g.Nx); p.H = Math.Min(p.H, g.Ny);
            if (p.X == -1 && p.Y == -1) { seated = true; p.X = Math.Max(0, (g.Sx - p.Sw) / 2); p.Y = p.Key == "clock" ? (g.Ny > 3 ? K : 0) : g.Sy - p.Sh; }   // taken from the web version: the clock on top, the rest at the bottom
            if (Free(v, g, p.X, p.Y, p.Sw, p.Sh, p)) continue;
            if (Near(v, p.X, p.Y, p.Sw, p.Sh, p, out int x, out int y)) { p.X = x; p.Y = y; continue; }
            if (p.Zoom > 100 && Near(v, p.X, p.Y, p.W * K, p.H * K, p, out x, out y)) { p.X = x; p.Y = y; p.Zoom = 100; continue; }   // no room for it so big: as usual
            var all = SizesOf(p); (int w, int h) s = all.Length > 0 ? all[0] : (1, 1);   // no room in its size: the first one it has
            if (Near(v, p.X, p.Y, s.w * K, s.h * K, p, out x, out int y2)) { p.X = x; p.Y = y2; p.W = s.w; p.H = s.h; p.Zoom = Math.Min(p.Zoom, 100); }
            else { if (p.X >= 0 && !p.Fitted) { p.Keep(); p.Fitted = true; } p.X = -100; p.Y = -100; }   // the screen is full: it waits off the grid (kept in the settings, not drawn) until there is room
        }
        StepAside();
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
        var view = MainView;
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
                foreach (var p in result) if (Over(i, j, w * K, h * K, p)) return false;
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
        Place p = C.Places.Find(w => w.Key == "clock" && ViewOf(w) != null);
        if (p?.Pinned == true || p == null && Has("clock")) return false;
        View v = p == null ? MainView : ViewOf(p);
        Grid g = GridFor(v);
        if (width == 0) { width = p?.W ?? 2; height = p?.H ?? 1; }
        int z = p?.Zoom ?? 100, sw = Place.Steps(width, z), sh = Place.Steps(height, z);
        var to = Goal(g, p); if (!Near(v, to.X, to.Y, sw, sh, p, out int x, out int y, like: to)) return false;
        if (p != null && !C.CleanDesktop && p.X == x && p.Y == y && p.W == width && p.H == height && p.Ax == to.Ax && p.Ay == to.Ay) return true;
        Remember("Положення годинника", "Clock placement");
        if (p == null) { p = new Place { Key = "clock" }; C.Places.Add(p); }
        p.W = width; p.H = height; p.X = x; p.Y = y; p.Ax = to.Ax; p.Ay = to.Ay; p.Settle(); p.OnIcons = false; p.On = KeyOf(v);
        foreach (Place q in Copies(p))   // the clock of the other screen gets the same size and the same corner
        {
            if (q == p || q.Pinned) continue; View o = ViewOf(q); Grid h = GridFor(o); var there = Goal(h, q);
            if (!Near(o, there.X, there.Y, sw, sh, q, out int qx, out int qy, like: there)) continue;
            q.W = width; q.H = height; q.Zoom = z; q.X = qx; q.Y = qy; q.Ax = there.Ax; q.Ay = there.Ay; q.Settle(); q.OnIcons = false;
        }
        C.CleanDesktop = false; Arrange(); App.Save(); App.Animate(.5); return true;
        // where it should stand: a corner, an edge or the middle; without an anchor it grows around its own middle
        Place Goal(in Grid h, Place was)
        {
            var n = new Place { Key = "clock", W = width, H = height, Zoom = z, Ax = anchor < 0 ? was?.Ax ?? 2 : anchor % 3 == 1 ? 2 : 0, Ay = anchor < 0 ? was?.Ay ?? 2 : anchor / 3 == 1 ? 2 : 0 }; int sx = h.Sx - sw, sy = h.Sy - sh;
            n.X = n.Ax == 2 ? MidX(h, sw) : anchor < 0 ? was.X + (was.Sw - sw) / 2 : sx * (anchor % 3) / 2; n.Y = n.Ay == 2 ? MidY(h, sh) : anchor < 0 ? was.Y + (was.Sh - sh) / 2 : sy * (anchor / 3) / 2;
            n.X = Math.Clamp(n.X, 0, Math.Max(0, sx)); n.Y = Math.Clamp(n.Y, 0, Math.Max(0, sy)); return n;
        }
    }
    public bool Has(string key) => C.Places.Exists(p => p.Holds(key));
    public bool DuplicateWidget(Place source)
    {
        View v = ViewOf(source);
        var copy = source.Copy(); copy.Pinned = copy.OnIcons = false; copy.Ax = copy.Ay = 0;
        if (v == null || !Near(v, source.X + K, source.Y, source.Sw, source.Sh, null, out int x, out int y, clear: true, like: copy))
        {
            ShowTip(C.T("Бракує місця для копії", "No room for another copy")); return false;
        }
        Remember("Копія віджета", "Duplicate widget", v);
        copy.X = x; copy.Y = y; copy.Settle();
        C.Places.Add(copy); App.Save(); App.Animate(); return true;
    }
    public void Toggle(string key)
    {
        var s = C.Places.FindAll(p => p.Stk != null && p.Stk.Contains(key)); Place one = Standing(key) ?? C.Places.Find(p => p.Key == key);
        if (s.Count > 0) { Remember("Стопка", "Stack"); foreach (Place p in s) { p.Stk.Remove(key); Unstack(p); } }
        else if (one != null) Remove(one, everywhere: true);
        else if (App.Views.Count > 0) { Remember("Додано віджет", "Add widget"); Widget w = Widget.Get(key); View v = MainView; Grid g = GridFor(v); if (Near(v, (g.Sx - w.Sizes[0].w * K) / 2, (g.Sy - w.Sizes[0].h * K) / 2, w.Sizes[0].w * K, w.Sizes[0].h * K, null, out int x, out int y, clear: true, like: new Place { Key = key, W = w.Sizes[0].w, H = w.Sizes[0].h })) C.Places.Add(new Place { Key = key, X = x, Y = y, W = w.Sizes[0].w, H = w.Sizes[0].h }); }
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
        foreach (Place p in C.Places)   // to whole blocks; what stands at an edge or in the middle stays there
        {
            if (p.Pinned || p.X < 0 || p.Y < 0) continue; Grid g = ViewOf(p) is View v ? GridFor(v) : default;
            if (p.Ax == 0 || p.Ax == 2 && p.X != MidX(g, p.Sw)) { p.Ax = 0; p.X = (p.WantX + K / 2) / K * K; } if (p.Ay == 0 || p.Ay == 2 && p.Y != MidY(g, p.Sh)) { p.Ay = 0; p.Y = (p.WantY + K / 2) / K * K; } p.Settle();
        }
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
