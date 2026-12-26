using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>The desktop widgets on several screens: which screen a widget stands on, over to another one, on all of them, the screens swapped,
/// and what happens when a screen goes away and comes back.</summary>
sealed partial class Desk
{
    View MainView => App.Views.Find(v => v.Main) ?? (App.Views.Count > 0 ? App.Views[0] : null);
    static string NameOf(View v) => v.Main ? "" : v.Id;   // "" = the main screen, whichever it is
    /// <summary>how much p belongs to this screen: 2 = it is its own, 1 = it stands on the main screen, 0 = a guest whose screen is not connected, -1 = it stands somewhere else</summary>
    int Belongs(Place p, View v, View main)
    {
        if (p.Mon == v.Id) return 2;
        if (p.Mon == "") return v == main ? 1 : -1;
        foreach (View o in App.Views) if (o.Id == p.Mon) return -1;
        return v == main ? 0 : -1;
    }
    /// <summary>the screen a widget stands on. Null = it waits: its own screen is not connected and the same widget already stands on the one that is left</summary>
    View ViewOf(Place p)
    {
        View main = null, v = null; foreach (View o in App.Views) { if (o.Main && main == null) main = o; if (o.Id == p.Mon) v = o; }
        if (v != null) return v;
        main ??= App.Views.Count > 0 ? App.Views[0] : null; if (main == null) return null;
        int mine = p.Mon == "" ? 1 : 0; bool before = true;
        foreach (Place q in C.Places)
        {
            if (q == p) { before = false; continue; }
            if (q.Mon == p.Mon) continue;
            int his = Belongs(q, main, main); if ((his > mine || his == 0 && mine == 0 && before) && Same(p, q)) return null;
        }
        return main;
    }
    /// <summary>the same widget, or a stack of the same widgets</summary>
    static bool Same(Place a, Place b) => a.Stk == null || b.Stk == null ? a.Stk == b.Stk && a.Key == b.Key : a.Stk.Count == b.Stk.Count && a.Stk.TrueForAll(b.Stk.Contains);
    /// <summary>the widget and its copies on the other screens</summary>
    public List<Place> Copies(Place p) { View v = ViewOf(p); var l = new List<Place> { p }; foreach (Place q in C.Places) if (q != p && Same(p, q) && ViewOf(q) is View o && o != v) l.Add(q); return l; }
    /// <summary>the widget with this key that is seen now (one for itself first, then one in a stack)</summary>
    public Place Standing(string key) => C.Places.Find(p => p.Key == key && ViewOf(p) != null) ?? C.Places.Find(p => p.Holds(key) && ViewOf(p) != null);
    public bool OnAll(Place p) => App.Views.Count > 1 && App.Views.TrueForAll(v => On(v, p));
    bool On(View v, Place p) => C.Places.Exists(q => (q == p || Same(p, q)) && ViewOf(q) == v);
    /// <summary>where these widgets stand: the number of the screen, -1 = here and there, Views.Count = each one is on every screen</summary>
    public int ScreenOf(List<Place> l)
    {
        var seen = l.FindAll(p => ViewOf(p) != null); if (seen.Count == 0) return -1;
        if (seen.TrueForAll(OnAll)) return App.Views.Count;
        for (int i = 0; i < App.Views.Count; i++) { View v = App.Views[i]; if (seen.TrueForAll(p => ViewOf(p) == v)) return i; }
        return -1;
    }
    public string ScreenName(int i) => i >= App.Views.Count ? App.Views.Count == 2 ? C.T("Обидва", "Both") : C.T("Усі", "All")
        : App.Views[i].Main ? C.T("Головний", "Main") : App.Views.Count == 2 ? C.T("Другий", "Second") : C.T("Екран ", "Screen ") + (i + 1);

    /// <summary>these widgets stand only on this screen (null = on every screen). Neighbours go over together and keep their shape; one without room stays where it is</summary>
    public bool ShowOn(List<Place> what, View only)
    {
        if (App.Views.Count < 2) return false;
        what = new List<Place>(what); var before = Capture("Екран віджета", "Screen of a widget", null); bool done = false; int full = 0;
        foreach (View to in only != null ? new List<View> { only } : App.Views)
        {
            var need = new List<Place>(); foreach (Place p in what) if (ViewOf(p) != null && p.WantX >= 0 && !On(to, p) && !need.Exists(q => Same(p, q))) need.Add(p);
            foreach (View from in App.Views)
            {
                var group = from == to ? new List<Place>() : need.FindAll(p => ViewOf(p) == from); if (group.Count == 0) continue;   // who has just come over is not moved again
                var made = group.ConvertAll(p => p.Copy()); Grid a = GridFor(from), b = GridFor(to); foreach (Place m in made) { m.X = m.WantX; m.Y = m.WantY; m.Settle(); m.OnIcons = false; }
                Carry(made, a.Sx, a.Sy, b);
                for (int i = 0; i < made.Count; i++)
                {
                    Place m = made[i], p = group[i]; if (!Seat(to, m)) { full++; continue; }
                    done = true; m.Mon = NameOf(to); m.On = KeyOf(to);
                    if (only == null) { m.Pinned = false; m.Was = null; C.Places.Add(m); continue; }
                    if (spots.TryGetValue(p, out Spot s) && s.Set) leaving.Add(new Ghost { P = p.Copy(), X = s.X, Y = s.Y, T = App.Now, V = from });
                    spots.Remove(p); if (peek == p) peek = null;   // it pops in over there instead of flying in from the edge
                    p.X = m.X; p.Y = m.Y; p.W = m.W; p.H = m.H; p.Zoom = m.Zoom; p.Mon = m.Mon; p.On = m.On; p.OnIcons = false; p.Settle();
                }
            }
        }
        if (only != null) done |= C.Places.RemoveAll(q => ViewOf(q) is View v && v != only && what.Exists(p => p == q || Same(p, q)) && C.Places.Exists(r => r != q && Same(r, q) && ViewOf(r) == only)) > 0;
        if (full > 0) ShowTip(full == 1 ? C.T("На тому екрані бракує місця для віджета", "No room for the widget on that screen") : C.T($"На тому екрані бракує місця: {full} відж. залишились як були", $"No room on that screen: {full} widgets stayed as they were"));
        if (!done) return false;
        redo = null; undo = before; undo.T = App.Now;
        if (peek != null && !C.Places.Contains(peek)) peek = null;
        Arrange(); App.Save(); App.Animate(.6); return true;
    }
    /// <summary>what stands on one screen goes to the other one (three screens: each to the next one)</summary>
    public bool SwapScreens()
    {
        int n = App.Views.Count; if (n < 2 || C.Places.Count == 0) return false;
        Remember("Екрани поміняно місцями", "Screens swapped"); menu = peek = null;
        var stood = App.Views.ConvertAll(v => C.Places.FindAll(p => ViewOf(p) == v));
        for (int i = 0; i < n; i++)
        {
            View to = App.Views[(i + 1) % n]; Grid a = GridFor(App.Views[i]), b = GridFor(to);
            foreach (Place p in stood[i]) { p.X = p.WantX; p.Y = p.WantY; p.Settle(); p.OnIcons = false; spots.Remove(p); }
            Carry(stood[i], a.Sx, a.Sy, b);
            foreach (Place p in stood[i]) { p.Mon = NameOf(to); p.On = KeyOf(to); }
        }
        Arrange(); App.Save(); App.Animate(.6); return true;
    }
    View Next(View v) => App.Views[(App.Views.IndexOf(v) + 1) % App.Views.Count];
    /// <summary>a free place for p on this screen, as near as can be; if there is none in its size, in a smaller one</summary>
    bool Seat(View v, Place p)
    {
        Grid g = GridFor(v); if (Free(v, g, p.X, p.Y, p.Sw, p.Sh, p)) return true;
        if (Near(v, p.X, p.Y, p.Sw, p.Sh, p, out int x, out int y, clear: true)) { p.X = x; p.Y = y; return true; }
        if (p.Zoom > 100 && Near(v, p.X, p.Y, p.W * K, p.H * K, p, out x, out y, clear: true)) { p.X = x; p.Y = y; p.Zoom = 100; return true; }
        foreach (var s in SizesOf(p)) if (s.w * s.h < p.W * p.H && Near(v, p.X, p.Y, s.w * K, s.h * K, p, out x, out y, clear: true)) { p.X = x; p.Y = y; p.W = s.w; p.H = s.h; p.Zoom = Math.Min(p.Zoom, 100); return true; }
        return false;
    }
    /// <summary>takes the first widget and everything that touches it out of the list</summary>
    static List<Place> Together(List<Place> left)
    {
        var block = new List<Place> { left[0] }; left.RemoveAt(0);
        for (int i = 0; i < block.Count; i++) for (int j = left.Count - 1; j >= 0; j--) if (Touch(block[i], left[j])) { block.Add(left[j]); left.RemoveAt(j); }
        return block;
    }
    /// <summary>places made for a grid of fx x fy steps go over to another one: every group of neighbours keeps its shape and its place between the edges (what stood in the middle stands in the middle)</summary>
    static void Carry(List<Place> l, int fx, int fy, in Grid to)
    {
        var left = l.FindAll(p => p.X >= 0 && p.Y >= 0);
        while (left.Count > 0)
        {
            var block = Together(left); int x0 = int.MaxValue, y0 = int.MaxValue, x1 = 0, y1 = 0;
            foreach (Place p in block) { x0 = Math.Min(x0, p.X); y0 = Math.Min(y0, p.Y); x1 = Math.Max(x1, p.X + p.Sw); y1 = Math.Max(y1, p.Y + p.Sh); }
            int dx = Shift(x0, fx - (x1 - x0), to.Sx - (x1 - x0)), dy = Shift(y0, fy - (y1 - y0), to.Sy - (y1 - y0));
            foreach (Place p in block)
            {
                p.X += dx; p.Y += dy; int mx = MidX(to, p.Sw), my = MidY(to, p.Sh);
                if (p.Ax == 2 && Math.Abs(p.X - mx) <= 1) p.X = mx; if (p.Ay == 2 && Math.Abs(p.Y - my) <= 1) p.Y = my;
            }
        }
    }
    static int Shift(int at, int from, int to) => (to <= 0 ? 0 : from <= 0 ? to / 2 : Math.Clamp((int)MathF.Round((float)at * to / from), 0, to)) - at;

    /* ------------------------------------------------ a screen goes away, comes back, changes its size ------------------------------------------------ */
    /// <summary>the screen and the size of its grid: places are good only for this one</summary>
    string KeyOf(View v) { Grid g = GridFor(v); return $"{v.Id}|{g.Sx}x{g.Sy}"; }
    static bool Steps(string key, out int sx, out int sy)
    {
        sx = sy = 0; int bar = key.LastIndexOf('|'), x = key.LastIndexOf('x');
        return bar >= 0 && x > bar && int.TryParse(key.AsSpan(bar + 1, x - bar - 1), out sx) && int.TryParse(key.AsSpan(x + 1), out sy) && sx > 0 && sy > 0;
    }
    /// <summary>a new widget learns which screen its place is for</summary>
    internal void Stamp() { foreach (Place p in C.Places) if (p.On == "" && ViewOf(p) is View v) p.On = KeyOf(v); }
    /// <summary>every widget whose screen changed gets back the place it had on this one. If it never stood here, it goes over with its neighbours; those are returned: they give way to the others</summary>
    List<Place> Follow()
    {
        var guests = new List<Place>(); var from = new Dictionary<(string, View), List<Place>>(); bool changed = false;
        foreach (Place p in C.Places)
        {
            if (ViewOf(p) is not View v) continue; string key = KeyOf(v); if (p.On == key) continue;
            if (p.On == "") { p.On = key; continue; }
            changed = true; if (!p.Fitted || p.Was == null || p.Was.Count == 0) p.Keep();
            int i = p.Was.FindIndex(w => w.on == key); bool known = i >= 0; var was = p.Was[known ? i : p.Was.Count - 1];
            if (known) { p.Was.RemoveAt(i); p.Was.Add(was); }
            p.Settle(); p.X = was.x; p.Y = was.y; p.W = was.w; p.H = was.h; p.Zoom = was.z; p.Fitted = !known; p.On = key; if (known) continue;
            guests.Add(p); if (!from.TryGetValue((was.on, v), out var l)) from[(was.on, v)] = l = new(); l.Add(p);
        }
        foreach (var kv in from) if (Steps(kv.Key.Item1, out int sx, out int sy)) Carry(kv.Value, sx, sy, GridFor(kv.Key.Item2));
        if (changed) App.Save();
        return guests;
    }
}
