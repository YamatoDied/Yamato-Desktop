using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>The desktop widgets: the menu of a widget (the right mouse button). Its size, its style and its options are changed right there and the menu stays open, so the result is seen at once.</summary>
sealed partial class Desk
{
    const float MenuW = 296, MenuEdge = 8;
    readonly List<(float h, Action<float, float> draw)> lines = new(); Action adjusted; internal Area MenuAt;
    /// <summary>the lines are collected first, so the height is known: the whole menu stays on the free part of the screen, never over the taskbar</summary>
    void Menu(View v, Canvas c, in Grid g, uint a, uint b)
    {
        Place m = menu; Widget w = Widget.Get(m.Shown); if (w == null || !C.Places.Contains(m)) { menu = null; return; }
        lines.Clear(); if (menuMode == "add") MenuAdd(v, c, m); else MenuMain(v, c, m, w);
        float mh = 12; foreach (var l in lines) mh += l.h;
        float u = MathF.Min(UiZoom, MathF.Min((g.B - g.T - MenuEdge * 2) / mh, (g.R - g.L - MenuEdge * 2) / MenuW)); c.Magnify(u);
        float x = Math.Clamp(menuX, g.L + MenuEdge, g.R - MenuEdge - MenuW * u) / u, y = Math.Clamp(menuY, g.T + MenuEdge, g.B - MenuEdge - mh * u) / u;
        MenuAt = new Area(x * u, y * u, (x + MenuW) * u, (y + mh) * u);
        Theme.SurfaceL2(c, x, y, MenuW, mh, Theme.RadiusOverlay, a, b, App.Lite, C.Glow); ui.Button(c, "menu", x, y, MenuW, mh, null); Take(c, x, y, MenuW, mh);
        y += 6; foreach (var l in lines) { l.draw(x, y); y += l.h; }
        c.Magnify(1);
    }
    static Action Then(App app, Action f) => f == null ? null : () => { f(); app.Animate(); app.Changed(); };
    /// <summary>on: -1 a plain line, 0 / 1 a switch, -2 "stands on the desktop"</summary>
    void MenuRow(Canvas c, string id, string ico, string text, Action f, int on = -1, bool danger = false) => lines.Add((32, (x, y) =>
    {
        float h = ui.Button(c, id, x + 6, y, MenuW - 12, 32, Then(App, f)); uint ink = f == null ? Theme.InkMuted : danger ? Col.Mix(Theme.InkPrimary, Theme.StatusError, .35f + h * .65f) : Theme.InkPrimary;
        if (h > 0 && f != null) c.Rect(x + 6, y, MenuW - 12, 32, 10, danger ? Col.A(Theme.StatusError, .16f * h) : Col.A(Theme.BgSurfaceHover, h));
        c.Icon(ico, x + 17, y + 7, 18, danger ? ink : f == null ? Theme.InkMuted : Theme.InkSecondary); c.Text(text, x + 46, y + 21, 13.5f, ink, 1, 0, MenuW - (on >= 0 ? 104 : on == -2 ? 130 : 62));
        if (on == -2) c.Text(C.T("на столі", "on desktop"), x + MenuW - 18, y + 21, 11.5f, Theme.InkMuted, 1, 2);
        if (on >= 0) { float sx = x + MenuW - 52; c.Rect(sx, y + 7, 34, 18, 9, on == 1 ? Theme.AccentCyan : Theme.BgSurfacePressed); c.Knob(sx + (on == 1 ? 25 : 9), y + 16, 7, on == 1 ? Theme.InkOnAccent : Theme.InkPrimary); }
    }));
    void MenuLine(Canvas c) => lines.Add((11, (x, y) => c.Rect(x + 16, y + 5, MenuW - 32, 1, 0, Theme.BorderHairline)));
    /// <summary>a name and what can be picked. Without a name the choices share the whole line</summary>
    void MenuPick(Canvas c, string name, params (string id, string text, bool on, Action f)[] items) => lines.Add((36, (x, y) =>
    {
        const float gap = 4; float right = x + MenuW - 14, left = x + 18, size = 13, sum = gap * (items.Length - 1); if (name != "") { c.Text(name, left, y + 22, 13, Theme.InkSecondary, 1); left += c.Measure(name, 13) + 12; } else left = x + 14;
        foreach (var i in items) sum += c.Measure(i.text, size, 2) + 20; float more = name == "" ? MathF.Max(0, right - left - sum) / items.Length : 0; if (sum > right - left) { size *= MathF.Max(.8f, (right - left) / sum); }
        float px = right; for (int n = items.Length - 1; n >= 0; n--)
        {
            var i = items[n]; float cw = MathF.Min(c.Measure(i.text, size, 2) + 20, (right - left - gap * (items.Length - 1)) * .7f) + more; px -= cw; float h = ui.Button(c, i.id, px, y + 3, cw, 28, Then(App, i.f));
            uint fill = i.on ? Col.Mix(Theme.AccentCyan, Col.White, h * .15f) : Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, h);
            c.Rect(px, y + 3, cw, 28, 9, fill); c.Text(i.text, px + cw / 2, y + 21.5f, size, i.on ? Theme.InkOn(fill) : Theme.InkPrimary, 2, 1, cw - 6); px -= gap;
        }
    }));
    void MenuSlide(Canvas c, string id, string name, string value, float at, Action<float> set) => lines.Add((44, (x, y) =>
    {
        float sx = x + 18, sw = MenuW - 36, h = ui.Button(c, id, sx - 8, y + 18, sw + 16, 24, null, (fx, _) => { set(Math.Clamp((fx * (sw + 16) - 8) / sw, 0, 1)); App.Changed(); });
        c.Text(name, sx, y + 16, 13, Theme.InkSecondary, 1, 0, sw - 60); c.TextT(value, sx + sw, y + 16, 13, Theme.InkPrimary, 2, 2);
        c.Rect(sx, y + 28, sw, 4, 2, Theme.BgSurfacePressed); c.Rect(sx, y + 28, MathF.Max(4, sw * at), 4, 2, Theme.AccentCyan); c.Knob(sx + sw * at, y + 30, 6.5f + h * 1.5f, Theme.InkPrimary);
    }));
    void MenuAdd(View v, Canvas c, Place m)
    {
        lines.Add((38, (x, y) => c.Text(C.T("Додати в стопку", "Add to the stack"), x + 18, y + 24, 14.5f, Theme.InkPrimary, 2, 0, MenuW - 36)));
        var all = Joiners(m);
        foreach (Widget j in all) { string k = j.Key; MenuRow(c, "mj" + k, Ico.Plus, C.En ? j.En : j.Ua, () => { StackAdd(m, k); menu = null; menuMode = ""; }, C.Places.Exists(q => q.Holds(k) && ViewOf(q) == v) ? -2 : -1); }   // it stands on the desktop now: it moves in
        if (all.Count == 0) MenuRow(c, "mjn", Ico.Grid, C.T("Немає віджетів цього розміру", "No widgets of this size"), null);
        MenuLine(c); MenuRow(c, "mjb", Ico.Prev, C.T("Назад", "Back"), () => menuMode = "");
    }
    void MenuMain(View v, Canvas c, Place m, Widget w)
    {
        bool st = m.Stk != null; string title = st ? C.T($"Стопка · {m.Stk.Count} відж.", $"Stack · {m.Stk.Count} widgets") : C.En ? w.En : w.Ua, size = $"{m.W}×{m.H}";
        lines.Add((38, (x, y) => { c.Text(title, x + 18, y + 24, 14.5f, Theme.InkPrimary, 2, 0, MenuW - 90); c.Text(size, x + MenuW - 18, y + 24, 13, Theme.InkMuted, 1, 2); }));
        var sizes = SizesOf(m);
        if (!m.Pinned && sizes.Length > 1) lines.Add((42, (x, y) =>
        {
            float bx = x + 14;
            foreach (var s in sizes)
            {
                int sw = s.w, sh = s.h; bool on = m.W == sw && m.H == sh; float h = ui.Button(c, "ms" + sw + sh, bx, y, 36, 36, Then(App, () => Resize(m, sw, sh)));
                uint fill = on ? Theme.AccentCyan : Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, h); c.Rect(bx, y, 36, 36, 10, fill); const float k = 5.4f;
                c.Rect(bx + 18 - sw * k / 2, y + 18 - sh * k / 2, sw * k - 1, sh * k - 1, 1.6f, on ? Theme.InkOn(fill) : Theme.InkPrimary); bx += 40;
            }
        }));
        void Keep() => App.Save();
        if (w.Key == "clock" && !st)
        {
            lines.Add((38, (x, y) =>
            {
                string name = C.En ? Clock.LookEn[C.ClockLook] : Clock.LookUa[C.ClockLook];
                foreach (int step in new[] { -1, 1 })
                {
                    float bx = step < 0 ? x + 14 : x + MenuW - 46, h = ui.Button(c, step < 0 ? "mfp" : "mfn", bx, y + 2, 32, 32, Then(App, () => NextFace(step)));
                    c.Rect(bx, y + 2, 32, 32, 10, Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, h)); c.Icon(step < 0 ? Ico.Prev : Ico.Next, bx + 9, y + 11, 14, Theme.InkPrimary);
                }
                c.Text(name, x + MenuW / 2, y + 23, 13.5f, Theme.InkPrimary, 2, 1, MenuW - 110);
            }));
            MenuPick(c, "", ("mh24", "24 " + C.T("год", "h"), !C.H12, () => { C.H12 = false; Keep(); }), ("mh12", "12 " + C.T("год", "h"), C.H12, () => { C.H12 = true; Keep(); }), ("msec", C.T("Секунди", "Seconds"), C.Sec, () => { C.Sec = !C.Sec; Keep(); }));
        }
        if (w.Key == "wx") MenuPick(c, C.T("Градуси", "Degrees"), ("mwc", "°C", !C.WF, () => { C.WF = false; Keep(); }), ("mwf", "°F", C.WF, () => { C.WF = true; Keep(); }));
        if (w.Key == "pc") MenuPick(c, "", ("mpc0", C.T("Простий", "Simple"), C.PcDetail == 0, () => { C.PcDetail = 0; Keep(); }), ("mpc1", C.T("Детальний", "Detailed"), C.PcDetail == 1, () => { C.PcDetail = 1; Keep(); }), ("mpc2", C.T("Експерт", "Expert"), C.PcDetail == 2, () => { C.PcDetail = 2; Keep(); }));
        if (w.Card || st) MenuPick(c, C.T("Стиль", "Style"), Array.ConvertAll(Look.Pick, s => ("mst" + s, Look.Title(s, C.En), StyleOf(m) == s, (Action)(() => SetStyleOf(m, s)))));
        if (!m.Pinned) MenuSlide(c, "mzoom", C.T("Масштаб", "Scale"), m.Zoom + "%", (m.Zoom - Config.WidMin) / (float)(Config.WidMax - Config.WidMin), f =>
        {
            int z = (int)MathF.Round((Config.WidMin + f * (Config.WidMax - Config.WidMin)) / 5) * 5; if (z != m.Zoom && !ZoomWidget(m, z)) ShowTip(C.T("Бракує місця для цього розміру", "Not enough room for this size"));
        });
        MenuSlide(c, "mopac", C.T("Непрозорість", "Opacity"), m.Opacity + "%", (m.Opacity - 30) / 70f, f => { foreach (Place q in Copies(m)) q.Opacity = (int)MathF.Round((30 + f * 70) / 5) * 5; });
        MenuLine(c);
        MenuRow(c, "mpin", Ico.Lock, C.T("Зафіксувати позицію", "Lock position"), () => { Remember("Фіксація віджета", "Position lock", v); m.Pinned = !m.Pinned; App.Save(); }, m.Pinned ? 1 : 0);
        MenuRow(c, "mset", Ico.Gear, C.T("Усі налаштування віджета", "All settings of the widget"), () => { menu = null; Settings(m); });
        MenuLine(c);
        MenuRow(c, "mcopy", Ico.Layers, C.T("Дублювати", "Duplicate"), () => { menu = null; DuplicateWidget(m); });
        if (App.Views.Count > 1)
        {
            bool all = OnAll(m), two = App.Views.Count == 2;
            if (!all && !m.Pinned) MenuRow(c, "mgo", Ico.Out, two ? C.T("На інший екран", "To the other screen") : C.T("На наступний екран", "To the next screen"), () => { menu = null; ShowOn(new List<Place> { m }, Next(v)); });
            MenuRow(c, "mall", Ico.Screen, two ? C.T("На обох екранах", "On both screens") : C.T("На всіх екранах", "On all screens"), () => { menu = null; ShowOn(new List<Place> { m }, all ? v : null); }, all ? 1 : 0);
        }
        if (w.Card) MenuRow(c, "madd", Ico.Layers, st ? C.T("Додати в стопку…", "Add to the stack…") : C.T("Зробити стопку…", "Make a stack…"), () => menuMode = "add");
        if (st)
        {
            string al = m.Auto && !m.SmartHold ? C.T("Розумний вибір (Авто)", "Smart pick (Auto)") : m.Auto ? C.T("Розумний вибір (Пауза)", "Smart pick (Paused)") : C.T("Зафіксовано (Авто вимк.)", "Pinned (Auto off)");
            MenuRow(c, "mauto", m.Auto ? Ico.Bolt : Ico.Lock, al, () => { Remember("Режим стопки", "Stack mode", v); if (m.Auto && m.SmartHold) { m.SmartHold = false; m.Smart = ""; m.SmartAt = -100; } else { m.Auto = !m.Auto; m.Smart = ""; m.SmartHold = false; m.SmartAt = -100; } App.Save(); }, m.Auto && !m.SmartHold ? 1 : 0);
            MenuRow(c, "mout", Ico.Out, C.T("Вийняти зі стопки", "Take out of the stack"), () => { StackOut(m); menu = null; });
        }
        MenuLine(c);
        MenuRow(c, "medit", Ico.Pen, editMode ? C.T("Завершити редагування", "Finish editing") : C.T("Редагувати стіл", "Edit desktop"), () => { menu = null; SetEditMode(!editMode); });
        MenuRow(c, "mclean", Ico.Eye, C.T("Сховати всі віджети", "Hide all widgets"), () => { menu = null; SetCleanDesktop(true); });
        MenuRow(c, "mdel", Ico.Trash, st ? C.T("Прибрати стопку", "Remove the stack") : C.T("Прибрати віджет", "Remove widget"), () => { Remove(m); menu = null; App.Save(); }, danger: true);
    }
    /// <summary>the next or the previous design of the big clock, in the order of the settings</summary>
    public void NextFace(int step)
    {
        var l = Clock.LookOrder; int i = Array.IndexOf(l, C.ClockLook); SetFace(l[((i < 0 ? 0 : i + step) + l.Length) % l.Length]);
    }
    public void SetFace(int look)
    {
        if (C.ClockLook == look) return; Remember("Циферблат", "Clock design"); C.ClockLook = look; Arrange(); App.Save(); App.Animate(.5);   // it may be wider: then a neighbour steps aside
    }

    /* ------------------------------------------------ the style of all widgets and of one ------------------------------------------------ */
    public int StyleOf(Place p) => p != null && Look.Own(p.Style) ? p.Style : C.Style;
    /// <summary>Look.Ua: all the widgets, also those with a style of their own. The menus and the windows stay as they are (Config.Skin)</summary>
    public void SetStyle(int s)
    {
        if (C.Style == s && !C.Places.Exists(p => p.Style >= 0)) return;
        Remember("Стиль віджетів", "Widget style"); C.Style = s; foreach (Place p in C.Places) p.Style = -1; App.Save(); App.Animate(.5);
    }
    /// <summary>only this widget (and its copies on the other screens)</summary>
    public void SetStyleOf(Place p, int s)
    {
        if (StyleOf(p) == s) return;
        Remember("Стиль віджета", "Widget style"); foreach (Place q in Copies(p)) q.Style = s == C.Style ? -1 : s; App.Save(); App.Animate(.5);
    }
    /// <summary>tests: the menu of a widget open at x, y ("" or "add")</summary>
    public void Pose(Place p, string mode, float x, float y) { menu = p; menuMode = mode; menuV = App.Views[0]; menuX = x; menuY = y; }
}
