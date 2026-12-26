using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>The desktop widgets: smart stacks (several widgets of one size in one place), resizing and pushing others aside.</summary>
sealed partial class Desk
{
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
        Remember("Групування", "Group widgets");
        View here = ViewOf(p); Place o = C.Places.Find(q => q != p && q.Holds(k) && ViewOf(q) == here);   // it stands somewhere else: it moves in
        if (o != null) { if (o.Stk != null) { o.Stk.Remove(k); Unstack(o); } else C.Places.Remove(o); }
        if (p.Stk == null) { p.Stk = new() { p.Key }; p.Key = "stack"; p.Auto = true; }
        p.Stk.Add(k); p.At = p.Stk.Count - 1; p.Smart = ""; p.SmartHold = false; p.SmartAt = -100; App.Save(); App.Animate(.6);
    }
    /// <summary>the widget shown leaves the stack and stands next to it, if there is room</summary>
    public void StackOut(Place p)
    {
        if (p.Stk == null) return; Remember("Вийняти зі стопки", "Unstack"); string k = p.Shown; int oldAt = p.At;
        View v = ViewOf(p); Widget w = Widget.Get(k);
        if (v == null || w == null)
        {
            p.Stk.Remove(k); p.At = Math.Clamp(p.At, 0, Math.Max(0, p.Stk.Count - 1)); Unstack(p);
            App.Save(); return;
        }
        var s = Array.IndexOf(w.Sizes, (p.W, p.H)) >= 0 ? (p.W, p.H) : w.Sizes[0];
        if (!Near(v, p.X + p.Sw, p.Y, Place.Steps(s.Item1, p.Zoom), Place.Steps(s.Item2, p.Zoom), null, out int x, out int y, clear: true))
        {
            ShowTip(C.T("На столі немає місця для виймання зі стопки", "No free space on desktop to unstack"), 4);
            return;
        }
        p.Stk.Remove(k); p.At = Math.Clamp(oldAt, 0, Math.Max(0, p.Stk.Count - 1)); Unstack(p);
        C.Places.Add(new Place { Key = k, Mon = p.Mon, X = x, Y = y, W = s.Item1, H = s.Item2, Zoom = p.Zoom });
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
    /// <summary>the size of a widget in blocks and how big it is drawn (zoom in %, 0 = as it is now)</summary>
    public bool Resize(Place p, int w, int h, bool quiet = false, int zoom = 0)
    {
        View v = ViewOf(p);
        zoom = zoom == 0 ? p.Zoom : Math.Clamp(zoom, Config.WidMin, Config.WidMax);
        if (v == null || p.Pinned || !C.Places.Contains(p) || (w, h, zoom) == (p.W, p.H, p.Zoom) || Array.IndexOf(SizesOf(p), (w, h)) < 0) return false;
        Grid g = GridFor(v);
        var (x, y) = Held(g, p, Place.Steps(w, zoom), Place.Steps(h, zoom));
        var before = Capture("Розмір віджета", "Resize widget", v);
        int ow = p.W, oh = p.H, oz = p.Zoom; p.W = w; p.H = h; p.Zoom = zoom;
        if (x < 0 || y < 0 || !Push(v, p, x, y))
        {
            p.W = ow; p.H = oh; p.Zoom = oz;
            if (!quiet) ShowTip(C.T("Бракує місця для цього розміру", "Not enough room for this size"));
            return false;
        }
        p.Settle(); p.OnIcons = UnderIcon(p);   // the user made it so big: it stays there
        redo = null; undo = before;
        App.Save(); App.Animate(); return true;
    }
    /// <summary>the same size for the copies on the other screens, too (the settings of a widget that is on both). One "undo" for all of them</summary>
    public bool ResizeCopies(Place p, int w, int h)
    {
        var l = Copies(p); if (!Resize(p, w, h)) return false; var first = undo;
        foreach (Place q in l) if (q != p) Resize(q, w, h, quiet: true);
        undo = first; return true;
    }
    Place zoomP; double zoomAt = -10; List<(Place p, int x, int y)> zoomWas; string zoomLeft = "";
    /// <summary>where everything stands and how big it is: a change by anything else shows here</summary>
    string Layout() => string.Join(";", C.Places.ConvertAll(q => $"{q.X},{q.Y},{q.Sw},{q.Sh},{(ViewOf(q) is View v ? KeyOf(v) : "")}"));
    /// <summary>how big a widget is drawn, in % (and its copies). While a slider is moved the neighbours that stepped aside come back when there is room again. False = no room</summary>
    public bool ZoomWidget(Place p, int zoom)
    {
        if (zoomP != p || App.Now - zoomAt > 3 || zoomLeft != Layout()) { zoomP = p; zoomWas = C.Places.ConvertAll(q => (q, q.X, q.Y)); }
        zoomAt = App.Now; bool ok = false; zoom = Math.Clamp(zoom, Config.WidMin, Config.WidMax);
        foreach (Place o in Copies(p))
        {
            if (ViewOf(o) is not View v || o.Pinned) continue; if (o.Zoom == zoom) { ok = true; continue; }
            Grid g = GridFor(v); var now = C.Places.ConvertAll(q => (q, q.X, q.Y)); int was = o.Zoom;
            foreach (var (q, a, b) in zoomWas) if (C.Places.Contains(q) && ViewOf(q) == v) { q.X = a; q.Y = b; }
            var (x, y) = Held(g, o, Place.Steps(o.W, zoom), Place.Steps(o.H, zoom)); o.Zoom = zoom;
            if (x >= 0 && y >= 0 && Push(v, o, x, y)) { o.Settle(); o.OnIcons = UnderIcon(o); ok = true; continue; }
            o.Zoom = was; foreach (var (q, a, b) in now) { q.X = a; q.Y = b; }
        }
        zoomLeft = Layout(); App.Animate(.4); App.Changed(); return ok;
    }
    /// <summary>the widget gets the place, the ones that stand there step aside</summary>
    bool Push(View v, Place p, int x, int y)
    {
        int ox = p.X, oy = p.Y; string om = p.Mon; p.X = x; p.Y = y; p.Mon = v.Main ? "" : v.Id; var back = new List<(Place, int, int)>(); Grid g = GridFor(v); Area mine = AreaOf(g, p);
        foreach (Place q in C.Places)
        {
            if (q == p || q.X < 0 || ViewOf(q) != v || !Close(mine, AreaOf(g, q))) continue;
            if (!q.Pinned && Near(v, q.X, q.Y, q.Sw, q.Sh, q, out int a, out int b, clear: true)) { back.Add((q, q.X, q.Y)); q.X = a; q.Y = b; }
            else { foreach (var r in back) { r.Item1.X = r.Item2; r.Item1.Y = r.Item3; } p.X = ox; p.Y = oy; p.Mon = om; return false; }
        }
        foreach (var r in back) r.Item1.Settle(); p.On = KeyOf(v);
        return true;
    }
}
