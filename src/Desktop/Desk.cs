using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>The widgets on the desktop: where they stand, how they are moved, the small menu of a widget.</summary>
sealed partial class Desk
{
    public readonly App App; readonly Config C; public Panel Panel; public readonly Data Data; public readonly Shell Shell; public readonly Profiles Prof;
    sealed class Spot { public float X, Y, K = -1, Vx, Vy, Hv, Lift, Mx, My; public bool Set, Light; public double Born; } readonly Dictionary<Place, Spot> spots = new();
    sealed class Ghost { public Place P; public float X, Y; public double T; public View V; } readonly List<Ghost> leaving = new(); List<(Place p, Spot s)> pre;   // widgets that are going away fade out; the ones that stay glide to their new places
    Place drag, menu, resizing, press, hoverCover; View dragV, menuV, resizeV; float dx, dy, px, py, menuX, menuY; bool pressed, moved, editMode, ctrl; int resW, resH, resZ; string menuMode = ""; double gridT = -100;
    UndoSnap beforeDrag;
    (int x, int y, int ax, int ay, string mon) dragStart;
    string tipText = ""; double tipStart, tipUntil;
    Ui editInertUi; float gridA; readonly List<(Place p, int idx, bool toolbar)> pillQ = new();
    public const double StackCooldown = 15.0;
    public bool EditMode => editMode;
    public void ShowTip(string msg, double sec = 6) { tipText = msg ?? ""; tipStart = App.Now; tipUntil = App.Now + Math.Max(1, sec); App.Animate(.4); App.Changed(); }
    public Desk(App a) { App = a; C = a.C; Data = new Data(a); Panel = new Panel(a, this); Shell = new Shell(a, this); Prof = new Profiles(a, this); }
    public bool Moving(View v) => drag != null || resizing != null || v.Slide || v.Ui != null && v.Ui.Moving || v == Panel.View && Panel.Moving || v == Shell.Center && Shell.CenterMoving;

    /* ------------------------------------------------ remove with "undo", the settings of a widget, the "more" card ------------------------------------------------ */
    /// <summary>"undo" for every change that takes something away: a widget or a stack removed, a set applied, a set deleted, the settings reset.
    /// The whole desktop (widgets, wallpaper, look) and the list of sets are kept for 8 seconds; the pill at the bottom of the screen (and the bar in the settings) brings them back</summary>
    sealed class UndoSnap { public string Ua, En; public string Settings; public double T; public View V; }
    UndoSnap undo, redo; public const double UndoSec = 8;
    public bool CanUndo => undo != null && App.Now - undo.T <= UndoSec;
    internal void ForgetUndo() => undo = redo = null;
    public bool CanRedo => redo != null && App.Now - redo.T <= UndoSec;
    UndoSnap Capture(string ua, string en, View v) => new()
    {
        Ua = ua, En = en, Settings = C.Snapshot(true).ToJsonString(), T = App.Now, V = v
    };
    public string UndoText => undo == null ? "" : C.T(undo.Ua, undo.En);
    internal Action BeginAdjustment(string ua, string en)
    {
        var initial = Capture(ua, en, null);
        var previous = undo;
        return () =>
        {
            // An action with its own more specific snapshot already recorded its change.
            if (undo != previous || initial.Settings == C.Snapshot(true).ToJsonString()) return;
            initial.T = App.Now; undo = initial; redo = null;
            App.Changed();
        };
    }
    internal void SaveChanges()
    {
        if (!CanUndo && !CanRedo) return;
        if (!C.NewerFormat && !C.ReadFailedWithoutBackup && !App.SaveNow()) return;
        if (editMode) SetEditMode(false);
        ForgetUndo();
        App.Changed();
    }
    /// <summary>keep the desktop as it is now, before a change the user may want to take back</summary>
    public void Remember(string ua, string en, View v = null)
    {
        redo = null;
        undo = Capture(ua, en, v);
        App.Animate(.4); App.Changed();
    }
    /// <summary>bring back the desktop kept by Remember</summary>
    public void UndoLast()
    {
        if (!CanUndo) return;
        redo = Capture(undo.Ua, undo.En, undo.V);
        RestoreSnapshot(undo); undo = null;
    }
    public void RedoLast()
    {
        if (!CanRedo) return;
        undo = Capture(redo.Ua, redo.En, redo.V);
        RestoreSnapshot(redo); redo = null;
    }
    void RestoreSnapshot(UndoSnap snap)
    {
        menu = peek = null;
        BeginSwap();
        var keys = (C.WinKeyOptIn, C.AltSpaceOptIn, C.PaletteHotkey, C.QuickPanelHotkey, C.EditHotkey);
        var weather = (C.WCity, C.WLat, C.WLon, C.IpGeoConsent);
        C.RestoreSettings(snap.Settings);
        Prof.ResetSwitch();
        if (keys != (C.WinKeyOptIn, C.AltSpaceOptIn, C.PaletteHotkey, C.QuickPanelHotkey, C.EditHotkey)) Panel.ApplyHotkeys();
        if (weather != (C.WCity, C.WLat, C.WLon, C.IpGeoConsent)) { Data.Wx = null; Data.WxAgain(); }
        Arrange(); EndSwap(); App.Save(); App.Animate(.8); App.Changed();
    }
    /// <summary>the widget goes; for 8 seconds a pill at the bottom can bring it back</summary>
    public void Remove(Place p, bool everywhere = false)
    {
        int i = C.Places.IndexOf(p); if (i < 0) return; Widget w = Widget.Get(p.Shown);
        if (p.Stk != null) Remember("Стопку прибрано", "The stack is removed", ViewOf(p)); else Remember("Прибрано: " + (w?.Ua ?? p.Key), "Removed: " + (w?.En ?? p.Key), ViewOf(p));
        // a copy that waits for its screen would step in here at once, so it goes, too; the copies on the other screens stay, unless the widget is taken away in the settings
        var gone = C.Places.FindAll(q => q == p || Same(p, q) && (ViewOf(q) is not View o || everywhere && o != ViewOf(p)));
        C.Places.RemoveAll(gone.Contains); if (peek == p) peek = null; App.Save(); App.Animate(.4);
    }    /// <summary>the settings open on the page of this widget</summary>
    public void Settings(Place p)
    {
        peek = null; menu = null; string k = p.Shown;
        Panel.Show(k switch { "clock" or "face" => "clock", "tasks" => "tasks", "rem" => "rem", "note" => "note", _ => "wid:" + k }, p);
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
        Place p = peek; Widget w = Widget.Get(p.Shown); if (w == null || !C.Places.Contains(p)) { peek = null; return; } int style = StyleOf(p); bool code = c.Code; var cur = Theme.Cur;
        var (rw, rh) = w.PeekSize(new Draw { C = c, App = App, Data = Data, S = 1, Bw = 2, Bh = 2 }); if (rw <= 0) { peek = null; return; }
        float S = MathF.Min(g.S / 172f * MathF.Max(1, ZoomOf(g, p)), MathF.Min((g.R - g.L - 24) / rw, (g.B - g.T - 24) / rh)); var (ia, ib) = Look.Ink(style, a, b); var d = new Draw { C = c, Ui = ui, App = App, Data = Data, S = S, A = ia, B = ib, Style = style, Bw = 2, Bh = 2 };
        var (pw, ph) = w.PeekSize(d); if (pw <= 0) { peek = null; return; } pw *= S; ph *= S; d.W = pw; d.H = ph;
        spots.TryGetValue(p, out Spot sp); var (px0, py0) = Stand(g, p); float tx = sp != null ? sp.X : px0, ty = sp != null ? sp.Y : py0, W = LenS(g, p.Sw), H = LenS(g, p.Sh), gap = 14, x, y;
        float top = g.T + 12, low = MathF.Max(top, g.B - ph - 12);   // on the free part of the screen, not under the taskbar
        if (tx + W + gap + pw <= g.R - 12) { x = tx + W + gap; y = Math.Clamp(ty, top, low); }        // at the right
        else if (tx - gap - pw >= g.L + 12) { x = tx - gap - pw; y = Math.Clamp(ty, top, low); }             // at the left
        else { x = Math.Clamp(tx + W / 2 - pw / 2, g.L + 12, MathF.Max(g.L + 12, g.R - pw - 12)); y = ty + H + gap + ph <= g.B - 12 ? ty + H + gap : MathF.Max(top, ty - gap - ph); }
        double dur = C.ReducedMotion ? .10 : .18;
        float k = (float)Math.Clamp((App.Now - peekT) / dur, 0, 1), e = 1 - (1 - k) * (1 - k); if (k < 1) v.Slide = true;
        c.Code = style == Look.Code; Theme.Cur = Theme.Desktop(C, a, style);
        float r = style == 0 ? Theme.RadiusOverlay : MathF.Min(30, g.S * Look.Round(style)); pkX = x; pkY = y; pkW = pw; pkH = ph; d.R = r;
        c.Alpha = e; c.Dx = x; c.Dy = y + (C.ReducedMotion ? 0 : (1 - e) * 10);
        if (style is 0 or Look.Glass) Theme.SurfaceL2(c, 0, 0, pw, ph, r, a, b, App.Lite, C.Glow);   // much small text: darker glass than the widget itself
        else { c.Shadow(0, 16, pw, ph, r, 40, 0x70000000); Look.Card(c, style, pw, ph, r, 0, false, a, b, C.Glow, App.Lite); }
        ui.Button(c, "pk", 0, 0, pw, ph, null); w.Peek(d); c.Code = code; Theme.Cur = cur;
        c.Dx = c.Dy = 0; c.Alpha = 1; box.Add(x); box.Add(y); box.Add(pw); box.Add(ph);
    }
    // One set of actions for the desktop and settings. The background consumes clicks too.
    internal void ChangeBar(Canvas c, Ui controls, float center, float bottom, float maxWidth, bool panel)
    {
        bool repeat = !CanUndo;
        string label = C.WriteFailed ? C.T("Не вдалося зберегти", "Save failed") :
            repeat ? C.T("Зміни скасовано", "Changes reverted") : UndoText;
        string action = repeat ? C.T("Повторити", "Redo") : C.T("Скасувати", "Undo");
        string save = repeat || C.NewerFormat || C.ReadFailedWithoutBackup ? C.T("Готово", "Done") : C.T("Зберегти", "Save");
        const float h = 52, pad = 8;
        float aw = Theme.ButtonWidth(c, action, Ico.Undo), sw = Theme.ButtonWidth(c, save, Ico.Check);
        if (aw + sw + 3 * pad > maxWidth) { action = save = ""; aw = sw = 40; }
        float buttons = aw + sw + 3 * pad;
        float textWidth = MathF.Min(c.Measure(label, 14, 2) + 2, maxWidth - buttons - 28);
        bool showText = maxWidth - buttons >= 78;
        float width = buttons + (showText ? textWidth + 28 : 0);
        float x = MathF.Round(center - width / 2), y = MathF.Round(bottom - h);
        BarSurface(c, x, y, width, h, Theme.RadiusOverlay);
        controls.Button(c, "changeBar", x, y, width, h, null);
        if (showText) c.Text(label, x + 18, y + 31, 14, C.WriteFailed ? Theme.StatusWarn : Theme.InkPrimary, 2, 0, textWidth);
        float sx = x + width - pad - sw;
        Theme.Button(c, controls, panel ? "pundo" : "toast_undo", sx - pad - aw, y + pad, aw, h - 2 * pad,
            action, repeat ? RedoLast : UndoLast, Ico.Undo, selected: true);
        Theme.Button(c, controls, panel ? "psave" : "toast_save", sx, y + pad, sw, h - 2 * pad,
            save, SaveChanges, Ico.Check, primary: true);
        if (!panel) Take(c, x, y, width, h);
    }
    void Toast(View v, Canvas c)
    {
        if (!CanUndo || Panel.View != null || drag != null || resizing != null) return;
        View on = undo.V != null && App.Views.Contains(undo.V) ? undo.V : App.Views.Find(q => q.Main) ?? App.Views[0];
        if (on != v) return;
        float bottom = v.WH > 0 ? (v.WY - v.Y + v.WH) / v.Scale : v.LH;
        double age = App.Now - undo.T;
        float k = C.ReducedMotion ? 1 : (float)Math.Clamp(Math.Min(age / .16, (UndoSec - age) / .25), 0, 1);
        if (k < 1) v.Slide = true;
        c.Alpha = k;
        c.Magnify(UiZoom); ChangeBar(c, ui, v.LW / 2 / UiZoom, (bottom - BottomOf(false) - 22 + (1 - k) * 6) / UiZoom, (v.LW - 24) / UiZoom, false);
        c.Magnify(1); c.Alpha = 1;
    }
    /// <summary>the mouse belongs to the program here</summary>
    void Take(Canvas c, float x, float y, float w, float h) { box.Add(x * c.U); box.Add(y * c.U); box.Add(w * c.U); box.Add(h * c.U); }
    void Tip(View v, Canvas c, uint a, uint b)
    {
        if (tipText == "" || App.Now >= tipUntil || CanUndo || editMode || drag != null || resizing != null) return;
        if (!(v.Main || App.Views.Count > 0 && v == App.Views[0])) return;
        double age = App.Now - tipStart, left = tipUntil - App.Now;
        double inDur = C.ReducedMotion ? .10 : .18;
        float k = (float)Math.Clamp(Math.Min(age / inDur, left / .35), 0, 1);
        if (age < inDur || left < .35) v.Slide = true;
        c.Alpha = k; c.Magnify(UiZoom); float lw = v.LW / UiZoom;
        float fs = 13.5f, tw = c.Measure(tipText, fs, 1), hh = 42, ww = MathF.Min(lw - 32, tw + 64), x = (lw - ww) / 2;
        float wBot = (v.WH > 0 ? (v.WY - v.Y + v.WH) / v.Scale : v.LH) / UiZoom;
        float y = wBot - BottomOf(false) - hh - 20 + (C.ReducedMotion ? 0 : (1 - k) * 10);
        Theme.SurfaceL2(c, x, y, ww, hh, hh / 2, a, b, C.LiteGlass, C.Glow);
        c.Icon(Ico.Bolt, x + 16, y + 12, 16, Theme.AccentCyan);
        c.Text(tipText, x + 38, y + 26, fs, Theme.InkPrimary, 1, 0, ww - 56);
        ui.Button(c, "tip_hide", x, y, ww, hh, () => { tipUntil = 0; tipText = ""; App.Changed(); });
        Take(c, x, y, ww, hh); c.Magnify(1);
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
        View v = App.Views[0]; peek = pk; peekV = v; peekT = App.Now - 1; if (gn != null) { Widget gw = Widget.Get(gn.Shown); Remember("Прибрано: " + (gw?.Ua ?? gn.Key), "Removed: " + (gw?.En ?? gn.Key), v); undo.T = App.Now - 1; } else undo = null; drag = dr; dragV = v; dx = ddx; dy = ddy;
    }

    /* ------------------------------------------------ the mouse ------------------------------------------------ */
    public int Hit(View v, float x, float y) { if (drag != null || resizing != null || pressed) return 1; float[] b = v.Boxes; for (int i = 0; i + 3 < b.Length; i += 4) if (x >= b[i] && y >= b[i + 1] && x < b[i] + b[i + 2] && y < b[i + 1] + b[i + 3]) return 1; return 0; }
    Place At(View v, float x, float y)
    {
        Grid g = GridFor(v);
        for (int i = C.Places.Count - 1; i >= 0; i--)
        {
            Place p = C.Places[i];
            if (ViewOf(p) != v || p.X < 0 || p.Y < 0) continue;
            bool drawn = spots.TryGetValue(p, out Spot s) && s.Set;
            if ((drawn ? Ink(p, g, p.Sw, p.Sh).Move(s.X, s.Y) : AreaOf(g, p)).Has(x, y)) return p;
        }
        return null;
    }
    static readonly int[] GripZooms = { 100, 125, 150, 175, 200, 250 };
    static bool ResizeId(string id, out int idx)
    {
        idx = -1;
        int prefix = id.StartsWith("tbs", StringComparison.Ordinal) ? 3 : id.StartsWith("edrs", StringComparison.Ordinal) ? 4 : 0;
        return prefix != 0 && int.TryParse(id.AsSpan(prefix), out idx);
    }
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
                    if (v != resizeV) return;
                    if (MathF.Abs(x - px) + MathF.Abs(y - py) > 5) moved = true;
                    // The toolbar and corner grip use the same relative motion from the initial press.
                    // A size of its own comes first; between and beyond them the widget grows as a whole, with its letters and buttons.
                    float wantW = resizing.Sw + (x - px) / gr.St, wantH = resizing.Sh + (y - py) / gr.St;
                    float best = float.MaxValue; int bw = resizing.W, bh = resizing.H, bz = resizing.Zoom;
                    foreach (var sz in SizesOf(resizing)) foreach (int zoom in GripZooms)
                    {
                        int sw = Place.Steps(sz.w, zoom), sh = Place.Steps(sz.h, zoom); if (sw > gr.Sx || sh > gr.Sy) continue;
                        float dist = (sw - wantW) * (sw - wantW) + (sh - wantH) * (sh - wantH) + (zoom == 100 ? 0 : 1.5f);
                        if (dist < best) { best = dist; bw = sz.w; bh = sz.h; bz = zoom; }
                    }
                    resW = bw; resH = bh; resZ = bz; App.Animate(.3); App.Changed(); return;
                }
                if (pressed && !moved && press != null && !press.Pinned && !C.CleanDesktop && menu == null &&
                    (v != dragV || MathF.Abs(x - px) + MathF.Abs(y - py) > 6) && C.Places.Contains(press))
                {
                    drag = press; moved = true; peek = null;
                    dragStart = (drag.X, drag.Y, drag.Ax, drag.Ay, drag.Mon);
                    beforeDrag = Capture("Переміщення віджета", "Move widget", dragV);
                    nearTried = (-1, -1, null);
                    px -= dx; py -= dy;
                    dragV.Ui.Down = "";
                }
                if (drag != null)
                {
                    Grid g = GridFor(v);
                    if (g.Sx < drag.Sw || g.Sy < drag.Sh) return;
                    dx = x - px; dy = y - py; DragTo(v, g);
                    App.Animate(.5); App.Changed(); return;
                }
                bool hotChanged = Ui.Move(x, y), held = C.HoverMode == 2 && App.P.CtrlHeld;
                if (held != ctrl) { ctrl = held; hotChanged = true; }
                Place cover = Ui.Hot is "note" or "nowart" ? At(v, x, y) : null;
                if (hotChanged || cover != hoverCover)
                {
                    hoverCover = cover;
                    App.P.Cursor(Ui.Hot == "" || Ui.Hot[0] == 'w' && !editMode ? 0 : 1);
                    App.Animate(); App.Changed();
                }
                break;
            case Ev.Click: App.Click(v, x, y, n == 1); break;
            case Ev.Down:
                if (Ui.At(x, y) < 0 && At(v, x, y) == null) App.Click(v, x, y, true);   // Linux sends every press here
                if (menu != null && Ui.At(x, y) is int i && (i < 0 || Ui.Zones[i].Id[0] != 'm')) { menu = null; App.Animate(); App.Changed(); return; }
                if (C.CleanDesktop && !editMode) { if (CanUndo) { Ui.Press(x, y); App.Animate(); App.Changed(); } return; }
                if (peek != null && !InPeek(x, y) && At(v, x, y) != peek) { peek = null; App.Animate(.3); App.Changed(); }   // a click beside the "more" card closes it
                px = x; py = y; pressed = true; moved = false;
                int z = Ui.At(x, y);
                string zid = z >= 0 ? Ui.Zones[z].Id : "";
                press = null;
                if (ResizeId(zid, out int ri) && ri >= 0 && ri < C.Places.Count)
                {
                    if (C.Places[ri].Pinned || ViewOf(C.Places[ri]) != v) { pressed = false; return; }
                    resizing = C.Places[ri]; resizeV = v; resW = resizing.W; resH = resizing.H; resZ = resizing.Zoom; menu = null; peek = null;
                    App.Animate(.2); App.Changed(); return;
                }
                Place q = InPeek(x, y) ? null : At(v, x, y);
                // A note or album cover can fill the whole card. Preserve taps and keep controls such as sliders independent.
                if (q != null && !q.Pinned && (z < 0 || zid == BodyId(q, C.Places.IndexOf(q)) || zid is "note" or "nowart"))
                {
                    press = q; dragV = v;
                    Grid g = GridFor(v);
                    bool drawn = spots.TryGetValue(q, out Spot s) && s.Set;
                    (dx, dy) = drawn ? (s.X, s.Y) : Stand(g, q);
                }
                if (zid == "mzoom") adjusted = BeginAdjustment("Масштаб віджета", "Widget scale"); else if (zid == "mopac") adjusted = BeginAdjustment("Непрозорість віджета", "Widget opacity");
                Ui.Press(x, y); App.Animate(); App.Changed(); break;
            case Ev.Up:
                pressed = false; press = null;
                if (resizing != null)
                {
                    Place rp = resizing; var sz = SizesOf(rp);
                    if (!moved && sz.Length > 1)
                    {
                        int cur = Array.IndexOf(sz, (rp.W, rp.H));
                        for (int step = 1; step <= sz.Length; step++)
                        {
                            var nx = sz[(cur + step) % sz.Length];
                            if (nx == (rp.W, rp.H)) break;
                            if (Resize(rp, nx.w, nx.h, quiet: true)) break;
                        }
                        if ((rp.W, rp.H) == (resW, resH)) ShowTip(C.T("Бракує місця для іншого розміру", "No room for another size"));
                    }
                    else if (resW != rp.W || resH != rp.H || resZ != rp.Zoom) Resize(rp, resW, resH, zoom: resZ);
                    resizing = null; Ui.Down = ""; App.Animate(.5); App.Changed(); break;
                }
                if (drag != null)
                {
                    if (beforeDrag != null && dragStart != (drag.X, drag.Y, drag.Ax, drag.Ay, drag.Mon))
                    {
                        drag.Settle(); if (ViewOf(drag) is View at) drag.On = KeyOf(at); drag.OnIcons = UnderIcon(drag);   // put on the icons by hand: there it stays
                        undo = beforeDrag; undo.T = App.Now; undo.V = dragV; redo = null; App.Save();
                    }
                    drag = null; beforeDrag = null; Ui.Down = "";
                }
                else { Ui.Release(x, y); if (adjusted != null) { adjusted(); adjusted = null; App.Save(); } }
                App.Animate(.6); App.Changed(); break;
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
    public readonly int[] Seen = new int[10];   // the report: mouse events the widgets got, by kind (Ev)
    public void Step(float dt) { foreach (View v in App.Views) v.Ui?.Step(dt); Panel.View?.Ui?.Step(dt); Shell.Center?.Ui?.Step(dt); Shell.Step(dt); }
    int sec = -1; readonly HashSet<string> keys = new();
    long lastPreviewTick;
    /// <summary>twice a second: what the widgets show may have changed</summary>
    public void Tick()
    {
        if (redo != null && !CanRedo) { redo = null; App.Changed(); }
        WatchIcons();
        if (Panel.View != null && Panel.Page is ("power" or "home")) Panel.View.Dirty = true;
        if (Panel.View != null && Panel.Page is ("presets" or "clock" or "onboard"))
        {
            long tick = DateTime.Now.Ticks / (C.Sec ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute);
            if (lastPreviewTick != tick) { lastPreviewTick = tick; Panel.View.Dirty = true; }
        }
        if (App.Saver.Poll()) App.Changed();
        if (C.HoverMode == 2 && App.P.CtrlHeld != ctrl) App.Changed();   // Ctrl pressed while the mouse stands still on a widget
        WatchNews(); Panel.Tick(); Panel.FitWindow(); Shell.Tick(); Prof.Tick(); RotateScene(); keys.Clear();
        if (!C.TipDrag && C.Onboarded && App.Now > 5 && C.Places.Count > 0 && Panel.View == null && !C.CleanDesktop && App.Views.Count > 0) { C.TipDrag = true; App.Save(); ShowTip(C.T("Тягни віджет мишкою. Розмір і налаштування: правий клік", "Drag a widget to move it. Size and settings: right click") + (C.EditHotkey == "" || !OperatingSystem.IsWindows() ? "" : C.T(" або ", " or ") + C.EditHotkey), 10); }
        bool pcBig = false;
        if (!C.CleanDesktop || editMode) foreach (Place p in C.Places) { if (p.Stk != null) keys.UnionWith(p.Stk); else keys.Add(p.Key); if (p.Shown == "pc" && (p.W >= 3 || p.H >= 2 && C.PcDetail == 2)) pcBig = true; }
        Data.PcDetailNeed = keys.Contains("pc") && (pcBig || peek?.Shown == "pc");
        Data.MediaRule = !App.SafeMode && !Prof.AutoHold && C.Profs.Exists(p => p.Trigger == 6);
        if (Data.MediaRule) keys.Add("now");
        if (Shell.IsQuickOpen) { keys.Add("now"); keys.Add("pc"); }
        if (Shell.IsQuickOpen) Shell.Center.Dirty = true;
        Data.Need(keys);
        if (App.P.TubePick is (string, string) tube) SetTube(tube.id, tube.title);
        if (App.P.TubeBad is string bad) ShowTip(Tube.Why(bad, C.En), 8);
        if (App.Own?.Loaded == true)
        {
            if (App.SafeMode || !App.Views.Exists(v => App.SceneOf(v) == "own")) App.Own.Free();
            else
            {
                // a video that is listened to goes on under the windows; only a game or a film over the whole screen stops it
                App.Own.Sound(C.TubeVol, C.TubeCc, C.En);
                App.Own.Pause(App.BgPaused || !App.Views.Exists(v => !v.Covered && App.SceneOf(v) == "own") && (C.TubeVol == 0 || App.P.FullFront()));
                TubeNews();
            }
        }
        if (C.CleanDesktop && !editMode)
        {
            if (undo != null && App.Now - undo.T > UndoSec - .5) { App.Animate(.6); if (App.Now - undo.T > UndoSec + .1) { undo = null; App.Changed(); } }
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
        if (undo != null && App.Now - undo.T > UndoSec - .5) { App.Animate(.6); if (App.Now - undo.T > UndoSec + .1) { undo = null; App.Changed(); } }
        // a widget without a card (the big clock) on a light wallpaper gets dark letters
        foreach (Place p in C.Places)
        {
            Widget w = Widget.Get(p.Shown); if (w == null || w.Card || p.Stk != null || !spots.TryGetValue(p, out Spot sp)) continue; View v = ViewOf(p); if (v == null) continue; Grid g = GridFor(v);
            Area at = AreaOf(g, p); float l = Bright(v, at.L, at.T, at.W, at.H, C.Dim); if (l < 0) continue;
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
            case "aichat": App.P.Chat(C.En, C.Ais.Count > 0 ? C.Ais[0].Of : Ai.Known[0]); break;
            case "pausebg": App.BgPaused = !App.BgPaused; App.Animate(.2); App.Changed(); break;
            case "edit": SetEditMode(!editMode); break;
            case "clean": SetCleanDesktop(!C.CleanDesktop); break;
            case "ctrl": case "dock": Panel.Show("ctrl"); break;
            case "news": NewsSeen(false); Panel.ShowUpdate(false); break;
            case "full": Shell.Full(); break;
            case "quit": App.P.Quit = true; break;
            case "next": NextScene(); break;
            case "autohold": Prof.ToggleAutoHold(); break;
            case "code": SetStyle(C.Style == Look.Code ? 0 : Look.Code); break;
            case "glass": SetStyle(C.Style == Look.Glass ? 0 : Look.Glass); break;
            case "auto": App.P.Autostart = !App.P.Autostart; App.Changed(); break;
            default: Log.Add("unknown command: " + s); break;
        }
    }
    /// <summary>the next live wallpaper: the user's own GLSL scenes first, then the built-in ones; from a photo or video it starts at the first scene</summary>
    double rotateAt;
    string lastScene = "";
    int lastInterval;
    public void SelectScene(string key)
    {
        if (C.Scene != key) Remember("Шпалери", "Wallpaper");
        C.Scene = key; C.Own = "";
        if (Array.Exists(Scenes.All, d => d.Key == key))
        {
            C.RecentScenes.Remove(key); C.RecentScenes.Insert(0, key);
            if (C.RecentScenes.Count > 8) C.RecentScenes.RemoveAt(8);
        }
        rotateAt = 0;
        App.Save(); App.Animate();
    }
    /* ------------------------------------------------ a YouTube video as the wallpaper ------------------------------------------------ */
    string tubeSaid = "";
    public void SetTube(string id, string title)
    {
        if (!Tube.ValidId(id)) return; string url = Tube.Url(id);
        if (C.Own != url || C.Scene != "own") Remember("Шпалери", "Wallpaper");
        if (App.Own?.Error != null) App.Own.Free();
        if (string.IsNullOrEmpty(title)) title = C.Tubes.Find(x => x.id == id).title ?? "";
        C.Own = url; C.Scene = "own"; C.Tubes.RemoveAll(x => x.id == id); C.Tubes.Insert(0, (id, title)); if (C.Tubes.Count > 9) C.Tubes.RemoveRange(9, C.Tubes.Count - 9);
        tubeSaid = ""; App.Save(); App.Animate(); ShowTip(C.T("Відео запускається. Кілька секунд…", "The video is starting. A few seconds…"), 5);
    }
    /// <summary>the name of the video comes from the player; an error is said once</summary>
    void TubeNews()
    {
        string id = Tube.IdOf(C.Own); if (id == "") return;
        int i = C.Tubes.FindIndex(x => x.id == id); string t = App.Own.Title; if (t != "" && i >= 0 && C.Tubes[i].title == "") { C.Tubes[i] = (id, t); App.Save(); }
        if (App.Own.Error is string e && tubeSaid != C.Own) { tubeSaid = C.Own; ShowTip(Tube.Why(e, C.En), 10); }
    }
    void RotateScene()
    {
        if (C.RotateMinutes <= 0 || C.Scene == "own" || C.Scene.StartsWith("user:", StringComparison.Ordinal))
        {
            rotateAt = 0; return;
        }
        if (rotateAt == 0 || lastScene != C.Scene || lastInterval != C.RotateMinutes)
        {
            lastScene = C.Scene; lastInterval = C.RotateMinutes;
            rotateAt = App.Now + C.RotateMinutes * 60;
        }
        if (App.Now < rotateAt || App.BgPaused || App.Game || App.SafeMode || !App.Views.Exists(v => !v.Covered)) return;
        var playlist = C.Favorites.Count > 0 ? C.Favorites : new List<string>(Array.ConvertAll(Array.FindAll(Scenes.All, d => d.Follow == Scenes.Find(C.Scene).Follow), d => d.Key));   // the eyes change to other eyes, the rest to the rest
        int next = (playlist.IndexOf(C.Scene) + 1) % playlist.Count;
        C.Scene = playlist[next]; C.Own = "";
        rotateAt = 0; App.Save();
    }
    public void NextScene()
    {
        var keys = new List<string>(); foreach (var d in Scenes.UserDefs) keys.Add(d.Key); foreach (var d in Scenes.All) keys.Add(d.Key);
        int i = C.Scene == "own" ? -1 : keys.IndexOf(C.Scene);
        SelectScene(keys[(i + 1) % keys.Count]);
    }
}
