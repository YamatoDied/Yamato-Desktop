using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>The widgets on the desktop: where they stand, how they are moved, the small menu of a widget.</summary>
sealed partial class Desk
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
        BeginSwap();
        var keys = (C.WinKeyOptIn, C.AltSpaceOptIn, C.PaletteHotkey, C.QuickPanelHotkey);
        var weather = (C.WCity, C.WLat, C.WLon, C.IpGeoConsent);
        C.RestoreSettings(snap.Settings);
        Prof.ResetSwitch();
        if (keys != (C.WinKeyOptIn, C.AltSpaceOptIn, C.PaletteHotkey, C.QuickPanelHotkey)) Panel.ApplyHotkeys();
        if (weather != (C.WCity, C.WLat, C.WLon, C.IpGeoConsent)) { Data.Wx = null; Data.WxAgain(); }
        Arrange(); EndSwap(); App.Save(); App.Animate(.8); App.Changed();
    }
    /// <summary>the widget goes; for 8 seconds a pill at the bottom can bring it back</summary>
    public void Remove(Place p)
    {
        int i = C.Places.IndexOf(p); if (i < 0) return; Widget w = Widget.Get(p.Shown);
        if (p.Stk != null) Remember("Стопку прибрано", "The stack is removed", ViewOf(p)); else Remember("Прибрано: " + (w?.Ua ?? p.Key), "Removed: " + (w?.En ?? p.Key), ViewOf(p));
        C.Places.RemoveAt(i); if (peek == p) peek = null; App.Save(); App.Animate(.4);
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
        if (undo == null) return; double age = App.Now - undo.T; if (age > UndoSec) return; View on = undo.V != null && App.Views.Contains(undo.V) ? undo.V : App.Views.Find(q => q.Main) ?? (App.Views.Count > 0 ? App.Views[0] : null); if (on != v) return;
        string t = UndoText, bt = C.T("Скасувати", "Undo");
        float fs = 14, tw = c.Measure(t, fs, 1), bw = c.Measure(bt, fs, 2) + 48, hh = 48, ww = tw + bw + 36, x = (v.LW - ww) / 2;
        float wBot = v.WH > 0 ? (v.WY - v.Y + v.WH) / v.Scale : v.LH;
        float y = wBot - BottomOf(false) - hh - 22;
        double inDur = C.ReducedMotion ? .10 : .18;
        float k = (float)Math.Clamp(Math.Min(age / inDur, (UndoSec - age) / .35), 0, 1); if (age < inDur || age > UndoSec - .35) v.Slide = true; c.Alpha = k; if (!C.ReducedMotion) y += (1 - k) * 10;
        Theme.SurfaceL2(c, x, y, ww, hh, hh / 2, a, b, C.LiteGlass, C.Glow); c.Text(t, x + 22, y + 29.5f, fs, Theme.InkPrimary, 1, 0, tw + 2);
        uint fill = Theme.AccentCyan, ink = Theme.InkOn(fill); float bx = x + ww - bw - 6, h = ui.Button(c, "toast_undo", bx, y + 6, bw, hh - 12, () => { UndoLast(); App.Changed(); });
        c.Rect(bx, y + 6, bw, hh - 12, (hh - 12) / 2, Col.A(fill, .88f + h * .12f)); c.Icon(Ico.Undo, bx + 14, y + 15, 18, ink); c.Text(bt, bx + 38, y + 29.5f, fs, ink, 2);
        box.Add(x); box.Add(y); box.Add(ww); box.Add(hh); c.Alpha = 1;
    }    void Tip(View v, Canvas c, uint a, uint b)
    {
        if (tipText == "" || App.Now >= tipUntil || CanUndo) return;
        if (!(v.Main || App.Views.Count > 0 && v == App.Views[0])) return;
        double age = App.Now - tipStart, left = tipUntil - App.Now;
        double inDur = C.ReducedMotion ? .10 : .18;
        float k = (float)Math.Clamp(Math.Min(age / inDur, left / .35), 0, 1);
        if (age < inDur || left < .35) v.Slide = true;
        c.Alpha = k;
        float fs = 13.5f, tw = c.Measure(tipText, fs, 1), hh = 42, ww = MathF.Min(v.LW - 32, tw + 64), x = (v.LW - ww) / 2;
        float wBot = v.WH > 0 ? (v.WY - v.Y + v.WH) / v.Scale : v.LH;
        float y = wBot - BottomOf(false) - hh - 20 + (C.ReducedMotion ? 0 : (1 - k) * 10);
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
        View v = App.Views[0]; peek = pk; peekV = v; peekT = App.Now - 1; if (gn != null) { Widget gw = Widget.Get(gn.Shown); Remember("Прибрано: " + (gw?.Ua ?? gn.Key), "Removed: " + (gw?.En ?? gn.Key), v); undo.T = App.Now - 1; } else undo = null; drag = dr; dragV = v; dx = ddx; dy = ddy;
    }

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
                if ((editMode || grab) && !C.CleanDesktop && pressed && !moved && press >= 0 && press < C.Places.Count && MathF.Abs(x - px) + MathF.Abs(y - py) > (grab ? 2 : 6) && menu == null) { Place p = C.Places[press]; if (p.Pinned) return; Remember("Переміщення", "Move", v); GridFor(v); moved = true; drag = p; dragV = v; lastGx = lastGy = -1; spots.TryGetValue(p, out Spot s); dx = s != null ? s.X : x; dy = s != null ? s.Y : y; px = x - dx; py = y - dy; Ui.Down = ""; }
                if (drag != null)
                {
                    if (v != dragV && (GridFor(v).Sx < drag.W * K || GridFor(v).Sy < drag.H * K)) return;
                    dx = x - px; dy = y - py; Grid g = GridFor(v); int gx = Math.Clamp((int)MathF.Round((dx - g.X) / g.St), 0, g.Sx - drag.W * K), gy = Math.Clamp((int)MathF.Round((dy - g.Y) / g.St), 0, g.Sy - drag.H * K);
                    // the neighbours never move while a widget is dragged (pushing them made them bounce like ping-pong): it only takes the free place nearest to the mouse, next to them
                    if (gx != lastGx || gy != lastGy || v != lastGv)
                    {
                        lastGx = gx; lastGy = gy; lastGv = v; Grid gg = GridFor(v);
                        if (Free(v, gg, gx, gy, drag.W, drag.H, drag) || Near(v, gx, gy, drag.W, drag.H, drag, out gx, out gy)) { dragV = v; drag.X = gx; drag.Y = gy; drag.Mon = v.Main ? "" : v.Id; }
                    }
                    App.Animate(.5); App.Changed(); return;
                }
                if (Ui.Move(x, y)) { App.P.Cursor(Ui.Hot == "" || Ui.Hot[0] == 'w' && !editMode ? 0 : 1); App.Animate(); App.Changed(); }
                break;
            case Ev.Down:
                if (menu != null && Ui.At(x, y) is int i && (i < 0 || Ui.Zones[i].Id[0] != 'm')) { menu = null; App.Animate(); App.Changed(); return; }
                if (C.CleanDesktop && !editMode) { if (CanUndo) { Ui.Press(x, y); App.Animate(); App.Changed(); } return; }
                if (peek != null && !InPeek(x, y) && At(v, x, y) != peek) { peek = null; App.Animate(.3); App.Changed(); }   // a click beside the "more" card closes it
                px = x; py = y; pressed = true; moved = false;
                int z = Ui.At(x, y);
                string zid = z >= 0 ? Ui.Zones[z].Id : ""; grab = false;
                if (zid.Length > 4 && (zid.StartsWith("edrs") || zid.StartsWith("tbs")) && int.TryParse(zid.AsSpan(zid[0] == 'e' ? 4 : 3), out int ri) && ri >= 0 && ri < C.Places.Count)
                {
                    if (C.Places[ri].Pinned) { pressed = false; return; }
                    resizing = C.Places[ri]; resizeV = v; resW = resizing.W; resH = resizing.H; press = -1; menu = null; peek = null;
                    App.Animate(.2); App.Changed(); return;
                }
                if (zid.StartsWith("tbm") && int.TryParse(zid.AsSpan(3), out int mi) && mi >= 0 && mi < C.Places.Count) { press = mi; grab = true; Ui.Down = ""; App.Animate(); App.Changed(); break; }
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
    long lastPreviewTick;
    /// <summary>twice a second: what the widgets show may have changed</summary>
    public void Tick()
    {
        if (redo != null && !CanRedo) { redo = null; App.Changed(); }
        if (Panel.View != null && Panel.Page is ("power" or "home")) Panel.View.Dirty = true;
        if (Panel.View != null && Panel.Page is ("presets" or "clock" or "onboard"))
        {
            long tick = DateTime.Now.Ticks / (C.Sec ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute);
            if (lastPreviewTick != tick) { lastPreviewTick = tick; Panel.View.Dirty = true; }
        }
        if (App.Saver.Poll()) App.Changed();
        Panel.Tick(); Shell.Tick(); Prof.Tick(); RotateScene(); keys.Clear();
        if (!C.TipDrag && C.Onboarded && App.Now > 5 && C.Places.Count > 0 && Panel.View == null && !C.CleanDesktop && App.Views.Count > 0) { C.TipDrag = true; App.Save(); ShowTip(C.T("Наведи курсор на віджет — з'явиться панель: перемістити, налаштування, розмір, прибрати. Ctrl+Alt+E — редагувати весь стіл", "Hover a widget for its bar: move, settings, size, remove. Ctrl+Alt+E edits the whole desktop"), 10); }
        bool pcBig = false;
        if (!C.CleanDesktop || editMode) foreach (Place p in C.Places) { if (p.Stk != null) keys.UnionWith(p.Stk); else keys.Add(p.Key); if (p.Shown == "pc" && p.W >= 3) pcBig = true; }
        Data.PcDetailNeed = keys.Contains("pc") && (pcBig || peek?.Shown == "pc");
        Data.MediaRule = !App.SafeMode && !Prof.AutoHold && C.Profs.Exists(p => p.Trigger == 6);
        if (Data.MediaRule) keys.Add("now");
        if (Shell.IsQuickOpen) { keys.Add("now"); keys.Add("pc"); }
        if (Shell.IsQuickOpen) Shell.Center.Dirty = true;
        Data.Need(keys);
        if (App.Own?.Loaded == true)
        {
            if (App.SafeMode || !App.Views.Exists(v => App.SceneOf(v) == "own")) App.Own.Free();
            else App.Own.Pause(App.BgPaused || !App.Views.Exists(v => !v.Covered && App.SceneOf(v) == "own"));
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
            case "next": NextScene(); break;
            case "autohold": Prof.ToggleAutoHold(); break;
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
        var playlist = C.Favorites.Count > 0 ? C.Favorites : new List<string>(Array.ConvertAll(Scenes.All, d => d.Key));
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
