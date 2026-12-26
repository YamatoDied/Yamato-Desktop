using System;
using System.Collections.Generic;
using System.IO;

namespace Yamato;

/// <summary>--desk: the widgets under a real mouse path (the letters are measured, so it needs the font and GL): the menu, the snapping, the room of the clock</summary>
static unsafe partial class Test
{
    static int DeskChecks(App app, View v, Target t, string dir)
    {
        int bad = 0; Config c = app.C; var d = app.Desk; var kept = c.Places.ConvertAll(o => o.Copy()); int wh = v.WH, style0 = c.Style, look0 = c.ClockLook, skin0 = c.Skin, ui0 = c.UiZoom, zoom0 = c.Zoom, det0 = c.PcDetail; bool still = c.ReducedMotion, en0 = c.En, h12 = c.H12;
        v.WH = 1032; c.ReducedMotion = true; c.Zoom = 100; d.Panel.View = null;
        void Paint(string name = "") { t.Fit(v.W, v.H); for (int i = 0; i < 3; i++) { v.Dirty = true; v.DrawAt = app.Now - .05; app.Frame(v, app.Now, true, t.Fb); } if (name != "") { GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); Save(Path.Combine(dir, name + ".png"), v.W, v.H); } }
        void Set(params Place[] l) { c.Places.Clear(); c.Places.AddRange(l); d.Arrange(); d.ForgetUndo(); d.Input(v, Ev.Leave, 0, 0, 1); Paint(); }
        Desk.Area Of(Place p) => d.AreaOf(Desk.GridOf(v), p);
        void Menu(Place p) { var a = Of(p); float x = (a.L + a.R) / 2, y = (a.T + a.B) / 2; d.Input(v, Ev.Leave, 0, 0, 1); Paint(); d.Input(v, Ev.Move, x, y, 0); d.Input(v, Ev.Right, x, y, 0); Paint(); }
        bool Tap(string id, float at = .5f) { Paint(); var z = v.Ui.Zones.Find(z => z.Id == id); if (z.Id == null) return false; float x = z.X + z.W * at, y = z.Y + z.H / 2; d.Input(v, Ev.Move, x, y, 0); d.Input(v, Ev.Down, x, y, 0); d.Input(v, Ev.Up, x, y, 0); Paint(); return true; }
        void Drag(Place p, float x, float y) { var a = Of(p); float cx = (a.L + a.R) / 2, cy = (a.T + a.B) / 2; d.Input(v, Ev.Move, cx, cy, 0); d.Input(v, Ev.Down, cx, cy, 0); d.Input(v, Ev.Move, cx + 9, cy, 0); d.Input(v, Ev.Move, x, y, 0); Paint(); d.Input(v, Ev.Up, x, y, 0); Paint(); }
        bool Near(float a, float b) => MathF.Abs(a - b) < .6f;
        var g = Desk.GridOf(v);

        // the menu never reaches the taskbar, whatever the widget, the language, the style and the size of the menus
        bool inside = true; string where = "";
        foreach (int size in new[] { 100, 135, Config.UiMax }) foreach (bool en in new[] { false, true })
        {
            c.UiZoom = size; c.En = en; c.Style = c.Skin = size == 135 ? Look.Code : 0;
            Set(new Place { Key = "clock", X = 2, Y = 14, W = 3, H = 2 }, new Place { Key = "pc", X = 16, Y = 14, W = 2, H = 2 }, new Place { Key = "stack", Stk = new() { "cal", "wx" }, X = 33, Y = 18, W = 2 }, new Place { Key = "wx", X = 33, Y = 0, W = 2 });
            foreach (Place p in c.Places.ToArray())
            {
                Menu(p); var m = d.MenuAt; bool ok = m.W > 0 && m.B <= g.B - 7.5f && m.T >= 7.5f && m.L >= 7.5f && m.R <= v.LW - 7.5f;
                var last = v.Ui.Zones.Find(z => z.Id == "mdel"); ok &= last.Id != null && last.Y + last.H <= g.B && v.Ui.At(last.X + last.W / 2, last.Y + last.H / 2) == v.Ui.Zones.IndexOf(last); if (!ok) { inside = false; where += $" {p.Key} {size}%: {m}"; }
            }
        }
        c.UiZoom = 100; c.En = false; c.Style = c.Skin = 0; Ok2(inside, "menu: all of it stands above the taskbar, also in the biggest size" + where, ref bad);

        // the options are changed right in the menu, it stays open, every change can be undone
        Set(new Place { Key = "clock", X = 2, Y = 2, W = 3, H = 2 }, new Place { Key = "pc", X = 2, Y = 12, W = 2 }, new Place { Key = "wx", X = 16, Y = 12, W = 2 }); Place clock = c.Places[0], pc = c.Places[1]; c.ClockLook = Clock.LookOrder[0]; c.H12 = false;
        Menu(clock); bool faces = Tap("mfn") && c.ClockLook == Clock.LookOrder[1] && Tap("mfp") && c.ClockLook == Clock.LookOrder[0] && Tap("mfp") && c.ClockLook == Clock.LookOrder[^1] && Tap("mh12") && c.H12 && Tap("mh24") && !c.H12 && v.Ui.Zones.Exists(z => z.Id == "mdel"); Ok2(faces, "menu: the design and the hours of the clock", ref bad);
        d.ForgetUndo(); c.ClockLook = 5; Menu(pc); bool own = Tap("mst" + Look.Glass) && pc.Style == Look.Glass && d.StyleOf(c.Places[2]) == 0 && c.Style == 0 && v.Ui.Zones.Exists(z => z.Id == "mdel") && d.CanUndo; d.UndoLast(); own &= c.Places[1].Style < 0;
        pc = c.Places[1]; Menu(pc); own &= Tap("mst" + Look.Code) && pc.Style == Look.Code; Paint("menu-own-style"); d.SetStyle(Look.Glass); own &= c.Places.TrueForAll(p => d.StyleOf(p) == Look.Glass); d.SetStyle(0); Ok2(own, "menu: one widget gets its own style, Undo takes it back, a style for all wins over it", ref bad); d.ForgetUndo();
        Menu(pc); bool slides = Tap("mpc2") && c.PcDetail == 2 && Tap("mopac", .3f) && pc.Opacity is > 30 and < 80 && Tap("mzoom", .6f) && pc.Zoom > 100 && d.CanUndo; int op = pc.Opacity; d.UndoLast(); slides &= c.Places[1].Zoom == 100 && c.Places[1].Opacity == op; Ok2(slides, "menu: detail, opacity and scale; Undo takes back one slider at a time", ref bad); d.ForgetUndo();

        // moving: the exact middle, the very edges, and it stays there
        Set(new Place { Key = "clock", X = 2, Y = 2, W = 3, H = 2 }, new Place { Key = "wx", X = 30, Y = 4, W = 2 }); clock = c.Places[0]; Place wx = c.Places[1];
        bool middle = true; foreach (Place p in new[] { clock, wx }) { Drag(p, g.Cx + 9, g.Cy - 8); var a = Of(p); middle &= p.Ax == 2 && p.Ay == 2 && Near((a.L + a.R) / 2, g.Cx) && Near((a.T + a.B) / 2, g.Cy); Drag(p, p == clock ? 300 : 1500, 150); } Ok2(middle, "drag: the middle of the screen is met to the pixel, for a card and for the clock", ref bad);
        bool edges = true; Drag(clock, 960, 200); Drag(wx, 100, 1000); var e1 = Of(wx); edges &= Near(e1.L, Desk.Edge) && Near(e1.B, g.B - Desk.Edge); d.Arrange(); edges &= Of(wx) == e1; Drag(wx, 1900, 20); var e2 = Of(wx); edges &= Near(e2.R, v.LW - Desk.Edge) && Near(e2.T, Desk.Edge); Ok2(edges, $"drag: a widget goes to the very edge of the screen ({Desk.Edge} px) and stays there: {e1}, {e2}", ref bad);
        var cfg = new Config { }; cfg.RestoreSettings(c.Snapshot(true).ToJsonString()); Place back = cfg.Places.Find(p => p.Key == "wx"); Ok2(back != null && back.Ax == 3 && back.Ay == 1 && back.X == wx.X && back.Y == wx.Y, "drag: the edge is saved with the widget", ref bad);

        // near the edges there are the same small steps as everywhere: a slow hand never meets one big jump
        string rough = ""; foreach (int look in new[] { 5, 18, 0, 11, -1 }) for (int side = 0; side < 4; side++)
        {
            if (look >= 0) c.ClockLook = look; Set(look >= 0 ? new Place { Key = "clock", X = 14, Y = 6, W = 3, H = 2 } : new Place { Key = "cal", X = 16, Y = 8, W = 2 }); Place p = c.Places[0]; var a = Of(p); float cx = (a.L + a.R) / 2, cy = (a.T + a.B) / 2, px = cx, py = cy;
            d.Input(v, Ev.Move, cx, cy, 0); d.Input(v, Ev.Down, cx, cy, 0); var seen = new SortedSet<float>();
            for (float m = 9; ; m += 5) { px = cx + (side == 0 ? -m : side == 2 ? m : 0); py = cy + (side == 1 ? -m : side == 3 ? m : 0); if (px < 0 || py < 0 || px > v.LW || py > g.B) break; d.Input(v, Ev.Move, px, py, 0); var q = Of(p); seen.Add(MathF.Round(side switch { 0 => q.L, 1 => q.T, 2 => q.R, _ => q.B })); }
            d.Input(v, Ev.Up, px, py, 0); float last = -1e9f, jump = 0; foreach (float s in seen) { if (last > -1e8f) jump = MathF.Max(jump, s - last); last = s; }
            float end = side < 2 ? seen.Min : seen.Max, want = side < 2 ? Desk.Edge : side == 2 ? v.LW - Desk.Edge : g.B - Desk.Edge; if (jump > g.St * 1.4f || MathF.Abs(end - want) > 1.5f || seen.Count < 6) rough += $" {(look < 0 ? "card" : Clock.LookEn[look])} {"LTRB"[side]}: {jump:0} px, ends at {end:0} of {want:0};";
        }
        Ok2(rough == "", "drag: only small steps up to every edge, for a card and for the clock" + rough, ref bad); c.ClockLook = 5;

        // the clock takes only the room of its digits: a card stands right beside it
        string far = ""; foreach (int look in Clock.LookOrder)
        {
            if (look == 9) continue; c.ClockLook = look; Set(new Place { Key = "clock", X = 2, Y = 4, W = 3, H = 2 }, new Place { Key = "cal", X = 30, Y = 14, W = 2 }); clock = c.Places[0]; Place cal = c.Places[1]; var k = Of(clock);
            float want = k.R + Desk.Apart + 171, best = 1e9f; for (float x = want; x < want + g.St * 1.5f; x += 9) { Drag(cal, x, (k.T + k.B) / 2); var b = Of(cal); if (b.T < k.B && k.T < b.B) best = MathF.Min(best, b.L - k.R); if (best < g.St + Desk.Apart) break; }
            if (best < Desk.Apart - .5f || best > g.St + Desk.Apart) far += $" {Clock.LookEn[look]}: {best:0}";
        }
        Ok2(far == "", "clock: another widget stands right beside its digits, in every design" + far, ref bad);

        // the sign clock moves by itself, the terminal does not blink
        c.ClockLook = 19; c.ReducedMotion = false; bool live = Widget.Get("clock").Live(c, d.Data, 7); c.ReducedMotion = true; live &= !Widget.Get("clock").Live(c, d.Data, 7); c.ReducedMotion = false; c.ClockLook = 18; live &= !Widget.Get("clock").Live(c, d.Data, 7); Ok2(live, "clock: the signs change by themselves, the terminal stands still", ref bad);

        v.WH = wh; c.Style = style0; c.Skin = skin0; c.ClockLook = look0; c.UiZoom = ui0; c.Zoom = zoom0; c.PcDetail = det0; c.En = en0; c.H12 = h12; c.ReducedMotion = still; c.Places.Clear(); c.Places.AddRange(kept); d.Input(v, Ev.Leave, 0, 0, 1); d.Arrange(); d.ForgetUndo();
        return bad;
    }
}
