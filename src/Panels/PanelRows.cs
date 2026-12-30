using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Lists whose rows the user puts in order himself: tasks, reminders, desktops, AIs. A row is dragged by the handle at its left,
/// or moved with the arrow keys while the handle has the focus. What was deleted from a list can be brought back for a few seconds.</summary>
sealed partial class Panel
{
    struct Slot { public float Y, H; public int Lo, Hi; }   // where a row stands in this frame and between which rows it may move
    readonly List<Slot> slots = new(); Action<int, int> moveRow;
    int dragAt = -1, dragFrom, showRow = -1; float dragGrab, dragMouse; object dragKey, showKey;
    readonly Dictionary<object, float> glide = new();   // the rows go softly to their new places

    /// <summary>starts the list of this page. move(a, b): the row number a goes to the place b</summary>
    void Rows(Action<int, int> move)
    {
        moveRow = move;
        if (dragAt >= 0)
        {
            float top = 102, low = PH - 46, past = dragMouse < top ? dragMouse - top : dragMouse > low ? dragMouse - low : 0;   // held at the edge of the page: the list runs on
            if (past != 0) scroll = scrollTo = Math.Clamp(scroll + Math.Clamp(past, -40, 40) * View.Dt * 14, 0, maxScroll);
            app.Animate(.2); DragStep(); if (dragAt >= slots.Count) dragAt = -1;
        }
        slots.Clear();
    }
    /// <summary>the next row of the list: its place is y, it is h high and moves only between the rows lo and hi. False = it is the one in the hand, drawn after all the others (Lifted)</summary>
    bool Stand(object key, float y, float h, int lo, int hi, out float at)
    {
        int i = slots.Count; slots.Add(new Slot { Y = y, H = h, Lo = lo, Hi = hi }); at = y;
        if (key == showKey || i == showRow)
        {
            showKey = null; showRow = -1;
            if (y < 130) scrollTo = MathF.Max(0, scroll + y - 130); else if (y + h > PH - 100) scrollTo = scroll + y + h - PH + 100;
        }
        if (i == dragAt) { dragKey = key; return false; }
        float to = y + scroll; if (!C.ReducedMotion && glide.TryGetValue(key, out float was) && MathF.Abs(to - was) > .5f) { to = was + (to - was) * MathF.Min(1, View.Dt * 18); app.Animate(.1); }
        glide[key] = to; at = to - scroll; return true;
    }
    /// <summary>the row in the hand, if there is one, and where the mouse holds it</summary>
    bool Lifted(out int i, out float at)
    {
        i = dragAt; at = 0; if (i < 0 || i >= slots.Count) return false; Slot s = slots[i], last = slots[s.Hi];
        at = Math.Clamp(dragMouse - dragGrab, slots[s.Lo].Y - 6, MathF.Max(slots[s.Lo].Y, last.Y + last.H - s.H) + 6); glide[dragKey] = at + scroll; return true;
    }
    void DragStep()
    {
        for (int n = 0; n < 200 && dragAt >= 0 && dragAt < slots.Count; n++)
        {
            Slot s = slots[dragAt]; float top = dragMouse - dragGrab; int to = dragAt;
            if (to > s.Lo && top < slots[to - 1].Y + slots[to - 1].H / 2) to--; else if (to < s.Hi && top + s.H > slots[to + 1].Y + slots[to + 1].H / 2) to++; else return;
            moveRow(dragAt, to); bool same = slots[to].H == s.H; dragAt = to; if (!same) return;   // rows of other heights stand elsewhere now: the next step after the next drawing
        }
    }
    void DragStart(int i, float y) { if (i < 0 || i >= slots.Count) return; dragAt = dragFrom = i; dragGrab = y - slots[i].Y; dragMouse = y; if (page == "prof" && sel == C.Profs[i].Id) sel = ""; }
    void DragEnd(bool keep)
    {
        if (dragAt < 0) return; int at = dragAt; dragAt = -1;
        if (!keep) while (at != dragFrom) { int to = at + Math.Sign(dragFrom - at); moveRow(at, to); at = to; }
        else if (at != dragFrom) app.Save();
    }
    /// <summary>the six dots at the left edge of a row; none when there is nothing to move it past</summary>
    void Grip(int i, float x, float y, float h)
    {
        Slot s = slots[i]; if (s.Lo >= s.Hi) return;
        float q = ui.Button(c, "grip" + i, x, y, 28, h, null, null, k =>
        {
            int to = k switch { 7 or 1 => i - 1, 8 or 2 => i + 1, 3 => s.Lo, 4 => s.Hi, _ => i }; if (to == i || to < s.Lo || to > s.Hi) return;
            moveRow(i, to); focusId = "grip" + to; showRow = to; app.Save();
        });
        c.Icon(Ico.Grip, x + 6, y + (h - 16) / 2, 16, Col.Mix(Col.A(Theme.InkMuted, .7f), Theme.InkPrimary, dragAt == i ? 1 : q));
    }

    /* ------------------------------------------------ deleted, with a way back ------------------------------------------------ */
    string goneUa = "", goneEn = ""; Action goneBack; double goneUntil; const double GoneSec = 8;
    void Drop<X>(List<X> l, Predicate<X> which, string ua, string en) where X : class
    {
        var gone = new List<(int at, X it)>(); for (int i = 0; i < l.Count; i++) if (which(l[i])) gone.Add((i, l[i]));
        if (gone.Count == 0) return; if (gone.Exists(g => g.it == editing)) EndEdit(false);
        l.RemoveAll(which); goneUa = ua; goneEn = en; goneUntil = app.Now + GoneSec;
        goneBack = () => { foreach (var (at, it) in gone) l.Insert(Math.Min(at, l.Count), it); showKey = gone[0].it; app.Save(); };
        app.Save();
    }
    void BringBack() { Action a = goneBack; goneBack = null; a?.Invoke(); }
    /// <summary>the bar at the bottom of the page. The undo of the settings has its own one: this one stands above it</summary>
    void GoneBar(float footer)
    {
        if (goneBack == null) return; if (app.Now > goneUntil) { goneBack = null; return; }
        string say = T(goneUa, goneEn), undo = T("Скасувати", "Undo"); float bw = Theme.ButtonWidth(c, undo, Ico.Undo), tw = MathF.Min(c.Measure(say, 14, 2) + 2, WW - bw - 60), w = tw + bw + 36, x = MathF.Round(216 + (PW - 216 - w) / 2), y = PH - 64 - footer;
        c.Shadow(x, y + 8, w, 52, Theme.RadiusOverlay, 22, 0x60000000); c.Rect(x, y, w, 52, Theme.RadiusOverlay, Theme.BgBase); c.Rect(x, y, w, 52, Theme.RadiusOverlay, Theme.BgElevated); c.Line(x, y, w, 52, Theme.RadiusOverlay, 1, Theme.BorderSubtle);
        ui.Button(c, "lbar", x, y, w, 52, null); c.Text(say, x + 18, y + 31, 14, Theme.InkPrimary, 2, 0, tw);
        Theme.Button(c, ui, "lundo", x + w - bw - 8, y + 8, bw, 36, undo, BringBack, Ico.Undo, selected: true);
    }
}
