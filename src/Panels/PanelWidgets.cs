using System;
using System.Collections.Generic;
using System.Threading;

namespace Yamato;

/// <summary>Settings: the widget pages (cards, live previews, one widget's sizes and options, the weather city, the PC monitor).</summary>
sealed partial class Panel
{
    Ui pv; Ui Pv => pv ??= new Ui(app);   // the buttons of the small previews go here: nobody clicks them
    /// <summary>a widget drawn small, live, in the size bw x bh blocks, in the middle of x, y, w, h. data: the made-up readings of a preset, then nothing of the user is shown</summary>
    void Mini(Widget g, float x, float y, float w, float h, int bw, int bh, uint a, uint b, int style = -1, Data data = null)
    {
        if (style < 0) style = C.Style; bool code = c.Code; c.Code = false;
        float wp = bw * 172 + (bw - 1) * 18, hp = bh * 172 + (bh - 1) * 18, S = MathF.Min(w / wp, h / hp), W = wp * S, H = hp * S, r = 172 * S * global::Yamato.Look.Round(style); c.Thin = Math.Clamp(S, .4f, 1);
        float ox = c.Dx, oy = c.Dy; c.Dx += x + (w - W) / 2; c.Dy += y + (h - H) / 2;
        var page = Theme.Cur; c.Code = style == global::Yamato.Look.Code; Theme.Cur = Theme.Desktop(C, a, style);   // as on the desktop, on a light page, too
        if (g.Card) global::Yamato.Look.Card(c, style, W, H, r, 0, false, a, b, C.Glow, C.LiteGlass);
        var (ia, ib) = global::Yamato.Look.Ink(style, a, b); c.Shade = g.Card ? global::Yamato.Look.Shade(style) : 0;
        if (data != null && g.Key is "tasks" or "note" or "rem" or "act" or "ai") Outline(g, W, H, S, ia, ib);
        else g.Draw(new Draw { C = c, Ui = Pv, App = app, Data = data ?? desk.Data, W = W, H = H, Bw = bw, Bh = bh, S = S, A = ia, B = ib, Style = style, R = r });
        c.Shade = 0; c.Thin = 1; Theme.Cur = page; c.Code = code;
        c.Dx = ox; c.Dy = oy; c.Alpha = 1;
    }
    void SearchCity()
    {
        string q = text.Trim();
        if (q.Length < 2) { wxCities = new(); wxErr = T("Введи принаймні 2 літери", "Type at least 2 letters"); View?.Dirty = true; return; }
        int id = ++wxReq; wxSearching = true; wxErr = ""; wxCities = new(); bool en = C.En;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            var res = Wx.SearchCity(q, en, out string err);
            if (id != wxReq) return;
            wxCities = res; wxErr = err; wxSearching = false;
            if (View != null) View.Dirty = true;
            app.Animate(.2);
        });
        if (View != null) View.Dirty = true;
    }
    static (int w, int h) First(Widget g) => g.Key == "pc" ? (2, 2) : g.Sizes[0];
    float Wid()
    {
        float y = 70 - scroll; var (a0, b0) = desk.Colors(app.Views[0]); WidTabs(ref y);
        if (widSel != "" && Widget.Get(widSel) is Widget sw) y = WidOne(sw, y, a0, b0);
        else
        {
            foreach (string l in Note.Wrap(c, T("Натисніть картку, щоб додати або прибрати віджет. На столі перетягуйте його мишкою. Щоб змінити розмір, потягніть за нижній правий кут.", "Click a card to add or remove a widget. On the desktop, drag the widget to move it or pull its bottom-right corner to resize."), 13, WW)) { c.Text(l, X0 + 2, y + 14, 13, Theme.InkSecondary, 1); y += 19; }
            y += 10;
            string weLbl = desk.EditMode ? T("Завершити редагування", "Finish editing") : T("Показати сітку", "Show layout grid");
            Theme.Button(c, ui, "wedit", X0, y, Theme.ButtonWidth(c, weLbl, Ico.Pen), 38, weLbl, () => { desk.Command("edit"); View.Dirty = true; }, Ico.Pen, primary: !desk.EditMode, selected: desk.EditMode);
            HighlightIf("wedit", y, 38); y += 46;
            Switch("clean", T("Чистий стіл", "Clean desktop"), T("тимчасово приховує всі віджети без видалення розкладки", "temporarily hides all widgets without deleting your layout"), C.CleanDesktop, () => { desk.SetCleanDesktop(!C.CleanDesktop); View.Dirty = true; }, ref y);
            if (app.Views.Count > 1)
            {
                Screens("allscr", T("Усі віджети на екрані", "All widgets on the screen"), C.Places, ref y);
                string swap = T("Поміняти екрани місцями", "Swap the screens");
                Theme.Button(c, ui, "wswap", X0, y, Theme.ButtonWidth(c, swap, Ico.Screen), 38, swap, () => { desk.SwapScreens(); View.Dirty = true; }, Ico.Screen);
                HighlightIf("wswap", y, 38); y += 46;
            }
            PickBlock("hover", T("Підсвітка й кнопки під мишкою", "Highlight and buttons under the mouse"), T("правий клік по віджету працює завжди", "a right click on a widget always works"), HoverModes(), ref y);
            y += 8;
        }
        int cols = 3; float w = (WW - 12 * (cols - 1)) / cols, ph = 100, ch = ph + 56;
        for (int i = 0; i < Widget.All.Length; i++)
        {
            Widget g = Widget.All[i]; float x = X0 + i % cols * (w + 12), ty = y + i / cols * (ch + 12); bool on = desk.Has(g.Key), sel = g.Key == widSel;
            Place activeP = desk.Standing(g.Key);
            float h = ui.Button(c, "w_" + g.Key, x, ty, w, ch, () => { desk.Toggle(g.Key); View.Dirty = true; });
            c.Rect(x, ty, w, ch, Theme.RadiusPanel, on ? Theme.AccentCyanSoft : Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, h * .4f)); if (sel) c.Line(x - 2, ty - 2, w + 4, ch + 4, Theme.RadiusPanel + 2, 2f, Theme.BorderFocus); else if (h > 0) c.Line(x, ty, w, ch, Theme.RadiusPanel, 1.2f, Col.A(Theme.BorderHairline, .6f + h));
            var sz = First(g); Mini(g, x + 10, ty + 10, w - 42, ph - 4, sz.w, sz.h, a0, b0);
            c.Text(C.En ? g.En : g.Ua, x + 16, ty + ph + 24, 14, Theme.InkPrimary, 2, 0, w - 58);
            string stTxt = !on ? T("додати", "add") : activeP?.Stk != null ? T("у стопці", "stacked") : $"{activeP?.W ?? sz.w}×{activeP?.H ?? sz.h} · " + (activeP != null && desk.OnAll(activeP) ? app.Views.Count == 2 ? T("обидва екрани", "both screens") : T("усі екрани", "all screens") : T("на столі", "on desktop"));
            c.Text(stTxt, x + 16, ty + ph + 44, 12, on ? Theme.AccentCyan : Theme.InkSecondary, on ? 2 : 1, 0, w - 64);
            c.Dot(x + w - 28, ty + ph + 26, 13, on ? Theme.AccentCyan : Theme.BgSurfacePressed); c.Icon(on ? Ico.Check : Ico.Plus, x + w - 36, ty + ph + 18, 16, on ? Theme.InkOnAccent : Theme.InkPrimary);
            float hs = ui.Button(c, "wset_" + g.Key, x + w - 34, ty + 8, 26, 26, () => { widgetTarget = null; widSel = g.Key; scroll = scrollTo = 0; View.Dirty = true; });
            c.Dot(x + w - 21, ty + 21, 13, sel ? Theme.AccentCyan : Col.A(Col.White, hs > 0 ? .13f : .055f));
            c.Icon(Ico.Gear, x + w - 28, ty + 14, 14, sel ? Theme.InkOnAccent : Theme.InkPrimary);
        }
        y += (Widget.All.Length + cols - 1) / cols * (ch + 12) + 4;
        return y;
    }
    /// <summary>the page has two parts: the widgets and how all of them look</summary>
    void WidTabs(ref float y)
    {
        float half = (WW - 8) / 2; bool look = page == "widlook";
        Theme.Button(c, ui, "widtab0", X0, y, half, 42, T("Віджети", "Widgets"), () => Go("wid"), Ico.Grid, selected: !look, focused: !look);
        Theme.Button(c, ui, "widtab1", X0 + half + 8, y, half, 42, T("Вигляд віджетів", "How they look"), () => Go("widlook"), Ico.Drop, selected: look, focused: look);
        y += 54;
    }
    static readonly (int s, string ua, string en)[] styleWords = { (0, "темні спокійні картки", "dark calm cards"), (global::Yamato.Look.Glass, "прозорі, як на iPhone", "clear, like on an iPhone"), (global::Yamato.Look.Code, "чорні, як термінал", "black, like a terminal") };
    /// <summary>the look of all the widgets: the style (each one shown live), the colours, the size</summary>
    float WidLook()
    {
        float y = 70 - scroll; thumbWant = false; bool made = false; View main = app.Views[0]; var (a, b) = desk.Colors(main); WidTabs(ref y);
        float y0 = y, w = (WW - 24) / 3, ph = MathF.Round(w * .6f), h = ph + 58; Widget show = Widget.Get("cal"); string scene = app.SceneOf(main); int own = C.Places.FindAll(p => p.Style >= 0).Count;
        for (int i = 0; i < styleWords.Length; i++)
        {
            var (s, ua, en) = styleWords[i]; float x = X0 + i * (w + 12); bool on = C.Style == s; float hv = ui.Button(c, "style" + s, x, y, w, h, () => { desk.SetStyle(s); View.Dirty = true; });
            c.Rect(x, y, w, h, Theme.RadiusPanel, on ? Theme.AccentCyanSoft : Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, hv * .4f));
            Pic(scene, x + 4, y + 4, w - 8, ph, Theme.RadiusPanel - 3, ref made); c.Behind(x + 4, y + 4, w - 8, (w - 8) * main.H / Math.Max(1, main.W)); Mini(show, x + 22, y + 18, w - 44, ph - 28, 2, 1, a, b, s); c.Behind(0, 0, 0, 0);
            if (on) c.Line(x, y, w, h, Theme.RadiusPanel, 2, Theme.BorderFocus); else if (hv > 0) c.Line(x, y, w, h, Theme.RadiusPanel, 1.2f, Col.A(Theme.BorderHairline, .6f + hv));
            c.Text(global::Yamato.Look.Title(s, C.En), x + 16, y + ph + 28, 15, Theme.InkPrimary, 2); c.Text(T(ua, en), x + 16, y + ph + 46, 12, on ? Theme.AccentCyan : Theme.InkSecondary, 1, 0, w - 26);
            if (on) { c.Dot(x + w - 24, y + ph + 24, 11, Theme.AccentCyan); c.Icon(Ico.Check, x + w - 31, y + ph + 17, 14, Theme.InkOnAccent); }
        }
        y += h; HighlightIf("style", y0, h); y += 10;
        foreach (string l in Note.Wrap(c, own > 0 ? T("Деякі віджети мають свій стиль. Вибери стиль тут, і він стане однаковим для всіх.", "Some widgets have a style of their own. Pick one here and all of them take it.")
            : T("Один віджет може мати свій стиль: правий клік по ньому на столі, рядок «Стиль».", "One widget can have a style of its own: right click on it on the desktop, the line Style."), 12.5f, WW - 8)) { c.Text(l, X0 + 4, y + 12, 12.5f, Theme.InkSecondary, 1); y += 18; }
        c.Text(T("Вікна й меню програми при цьому не змінюються.", "The windows and menus of the program stay as they are."), X0 + 4, y + 12, 12.5f, Theme.InkSecondary, 1, 0, WW - 8); y += 18;
        y += 12;
        Head(T("Кольори", "Colours"), ref y); void P(string p) { C.Palette = p; app.Save(); }
        Pick("pal", T("Колір береться з", "The colour comes from"), new (string, bool, Action)[] { (T("Шпалери", "Wallpaper"), C.Palette == "scene", () => P("scene")), (T("Два кольори", "Two colours"), C.Palette == "two", () => P("two")), (T("Спокійні", "Calm"), C.Palette == "mono", () => P("mono")) }, ref y);
        float cw = (WW - 7 * 10) / 8; for (int i = 0; i < pairs.Length; i++) { var q = pairs[i]; float x = X0 + i * (cw + 10); bool on = C.Palette == "two" && C.C1 == q.a && C.C2 == q.b; float hv = ui.Button(c, "c" + i, x, y, cw, 46, () => { C.C1 = q.a; C.C2 = q.b; P("two"); }); c.Grad(x, y, cw, 46, 14, q.a, q.b, 30); if (on || hv > 0) c.Line(x - 3, y - 3, cw + 6, 52, 17, 2, Col.A(Theme.InkPrimary, on ? 1 : hv * .6f)); }
        y += 60;
        Head(T("Розмір і дрібниці", "Size and details"), ref y);
        Num("zoom", T("Розмір усіх віджетів", "Size of all widgets"), C.Zoom, Config.ZoomMin, Config.ZoomMax, "%", v => { if ((int)v != C.Zoom) { C.Zoom = (int)v; desk.Arrange(); } }, ref y, 5);
        Switch("titles", T("Назви під віджетами", "Names under the widgets"), T("як на екрані телефона", "like on the home screen of a phone"), C.Titles, () => { C.Titles = !C.Titles; app.Save(); }, ref y);
        Switch("glow", T("Кольорове світіння карток", "Coloured glow of the cards"), T("відблиск кольорів шпалер, лише в стилі «Графіт»", "a glow of the wallpaper colours, only in the style Graphite"), C.Glow, () => { C.Glow = !C.Glow; app.Save(); }, ref y);
        y += 6; Theme.Row(c, ui, "tolook", X0, y, WW, 56, T("Стиль вікон і меню", "Style of windows and menus"), T("окремо від віджетів: звичайний, скляні меню чи код", "apart from the widgets: usual, glass menus or code"), Ico.Drop, () => Go("look"), rightText: T("Відкрити →", "Open →")); y += 64;
        return y;
    }
    (string, bool, Action)[] HoverModes()
    {
        var l = new List<(string, bool, Action)>(); void Add(int mode, string name) => l.Add((name, C.HoverMode == mode, () => { C.HoverMode = mode; app.Save(); View.Dirty = true; }));
        Add(1, T("Коли відкрите це вікно", "While this window is open")); if (OperatingSystem.IsWindows()) Add(2, T("Із Ctrl", "With Ctrl")); Add(3, T("Лише в редагуванні", "Only while editing")); Add(0, T("Завжди", "Always"));
        return l.ToArray();
    }
    /// <summary>one screen, another one, or each of them</summary>
    void Screens(string id, string name, List<Place> what, ref float y)
    {
        int at = desk.ScreenOf(what); var l = new (string, bool, Action)[app.Views.Count + 1];
        for (int i = 0; i < l.Length; i++) { View to = i < app.Views.Count ? app.Views[i] : null; l[i] = (desk.ScreenName(i), at == i, () => { desk.ShowOn(what, to); if (widgetTarget != null && !C.Places.Contains(widgetTarget)) widgetTarget = null; View.Dirty = true; }); }
        Pick(id, name, l, ref y);
    }
    /// <summary>the widget picked on the desktop: big preview, its sizes, what it can do</summary>
    /// <summary>which AIs the user has, how much of each is used and when it is free again</summary>
    void AiLimits(ref float y)
    {
        void S() { app.Save(); View.Dirty = true; }
        Head(T("Мої ШІ", "My AIs"), ref y); float x = X0, y0 = y;
        foreach (Ai.Kind k in Ai.Known)
        {
            float est = c.Measure(k.Name, 13, 2) + 28; if (x > X0 && x + est > X0 + WW) { x = X0; y += 40; } bool on = C.Ais.Exists(a => a.Id == k.Id);
            x += Chip("aik_" + k.Id, k.Name, null, x, y, on, () => { if (on) C.Ais.RemoveAll(a => a.Id == k.Id); else Ai.Toggle(C.Ais, k.Id, k.Hours); S(); }) + 8;
        }
        y += 48; HighlightIf("ailist", y0, y - y0 - 12);
        Rows((a, b) => Ai.Move(C.Ais, a, b)); var names = Ai.Names(C.Ais); if (names.Count == 0) return;
        float High(string id) { float h = 42; foreach (Ai a in C.Ais) if (a.Id == id) h += a.Fresh().Used > 0 ? 124 : 66; return h; }   // the line with the name; every limit: one slider, or two while its time runs
        for (int i = 0; i < names.Count; i++) { float h = High(names[i]); if (Stand(names[i], y, h, 0, names.Count - 1, out float at)) AiGroup(i, names[i], at); y += h; }
        if (Lifted(out int hand, out float hy)) { float h = High(names[hand]) - 4; c.Shadow(X0 - 6, hy, WW + 12, h, Theme.RadiusRow, 20, 0x60000000); c.Rect(X0 - 6, hy - 4, WW + 12, h, Theme.RadiusRow, Theme.BgBase); c.Line(X0 - 6, hy - 4, WW + 12, h, Theme.RadiusRow, 1.5f, Theme.BorderFocus); AiGroup(hand, names[hand], hy); }
    }
    /// <summary>one AI: its name, which of its limits are shown, its chat; under it the limits. The first AI of the list is the one the chat opens with</summary>
    void AiGroup(int i, string id, float y)
    {
        void S() { app.Save(); View.Dirty = true; }
        Ai.Kind k = Ai.Find(id); float x = X0 + 4; if (slots[i].Hi > 0) { Grip(i, X0 - 4, y, 32); x += 22; }
        c.Text(k.Name, x, y + 21, 15, Theme.InkPrimary, 2); x += MathF.Max(98, c.Measure(k.Name, 15, 2) + 14);
        foreach (var w in Ai.Windows) x += Chip("aiw" + w.h + id, T(w.ua, w.en), null, x, y, C.Ais.Exists(o => o.Id == id && o.Hours == w.h), () => { Ai.Toggle(C.Ais, id, w.h); S(); }) + 6;
        float cw = c.Measure(T("Чат", "Chat"), 13, 2) + 44; Chip("aic" + id, T("Чат", "Chat"), Ico.Chat, X0 + WW - cw, y, false, () => app.P.Chat(C.En, k)); y += 42;
        foreach (Ai one in C.Ais.ToArray())
        {
            if (one.Id != id) continue; Ai a = one.Fresh(); string name = a.Window(C.En, false); Num("ai:" + a.Key, char.ToUpper(name[0]) + name[1..] + T(", використано", ", used"), a.Used, 0, 100, "%", v => a.Use((int)v), ref y);
            if (a.Used > 0)
            {
                bool days = a.Hours > 24; int left = a.Minutes;
                if (days) Num("aih:" + a.Key, T("Скине через", "Free again in"), (left + 59) / 60, 1, a.Hours, T(" год", " h"), v => a.Minutes = (int)v * 60, ref y);
                else Num("aih:" + a.Key, T("Скине через", "Free again in"), left, 1, a.Hours * 60, T(" хв", " min"), v => a.Minutes = (int)v, ref y);
            }
            y += 8;
        }
    }
    float WidOne(Widget g, float y, uint a0, uint b0)
    {
        Place p = widgetTarget != null && C.Places.Contains(widgetTarget) && widgetTarget.Holds(g.Key)
            ? widgetTarget : desk.Standing(g.Key);
        const float bh = 192; string key = g.Key; void S() { app.Save(); View.Dirty = true; }
        c.Rect(X0, y, WW, bh, Theme.RadiusWidget, Theme.BgElevated); c.Line(X0, y, WW, bh, Theme.RadiusWidget, 1.2f, Theme.BorderFocus);
        var sz = p != null && p.Stk == null ? (p.W, p.H) : First(g); Mini(g, X0 + 14, y + 14, 220, bh - 28, sz.Item1, sz.Item2, a0, b0, desk.StyleOf(p));
        float x = X0 + 254, ty = y + 34; c.Text(C.En ? g.En : g.Ua, x, ty, 19, Theme.InkPrimary, 2, 0, WW - 300);
        float q = ui.Button(c, "wclose", X0 + WW - 46, y + 12, 34, 34, () => { widgetTarget = null; widSel = ""; View.Dirty = true; }); c.Dot(X0 + WW - 29, y + 29, 17, Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, q)); c.Icon(Ico.Close, X0 + WW - 38, y + 20, 18, Theme.InkPrimary);
        string note = key switch
        {
            "now" => T("Колір картки береться з обкладинки. Клік по обкладинці відкриває програму, що грає.", "The card takes the colours of the cover. A click on the cover opens the program that plays."),
            "wx" => T("Клік по віджету: 12 годин і тиждень. Місто вибирається вручну нижче.", "A click on it: 12 hours and the week. Choose the city manually below."),
            "pc" => T("Натисни на віджет для повної панелі (ядра, VRAM, диск, мережа, топ-процеси). Доступні розміри 1×1..4×2.", "Click the widget on desktop for full dashboard (cores, VRAM, disk IO, network, top processes)."),
            "bat" => T("Клік: усі пристрої з рівнем заряду.", "A click: every device with its level."),
            "cal" => T("Клік: місяць і найближчі нагадування.", "A click: the month and the next reminders."),
            "ai" => T("Клік по назві відкриває чат, клік по відсотку дає ввести свій. Сервіси не віддають ліміти іншим програмам, тому їх ставиш ти.", "A click on a name opens the chat, a click on the percent lets you type yours. The services do not share the limits, so you set them."),
            "act" => T("Клік: години дня й до восьми програм. Рахується лише на цьому ПК.", "A click: the hours of the day and up to eight programs. Counted on this PC only."),
            "clock" => T("Вигляд годинника: сторінка «Годинник» або правий клік по ньому на столі.", "The look of the clock: the page Clock or a right click on it on the desktop."),
            _ => p != null ? T("Усе це є й на столі: правий клік по віджету.", "All of this is on the desktop, too: right click on the widget.") : T("Цього віджета ще немає на столі.", "This widget is not on the desktop yet."),
        };
        ty += 12; foreach (string l in Note.Wrap(c, note, 12.5f, WW - 274)) { ty += 18; c.Text(l, x, ty, 12.5f, Theme.InkSecondary, 1); if (ty > y + 86) break; }
        float cx = x, cy = MathF.Max(y + 104, ty + 12), maxCx = X0 + WW - 14;
        void AddChip(string cid, string txt, string ico, bool onChip, Action f)
        {
            float est = c.Measure(txt, 13, 2) + (ico != null ? 44 : 28);
            if (cx > x && cx + est > maxCx) { cx = x; cy += 34; }
            cx += Chip(cid, txt, ico, cx, cy, onChip, f) + 8;
        }
        if (p != null && !p.Pinned && p.Stk == null && g.Sizes.Length > 1) foreach (var s in g.Sizes) { int sw = s.w, sh = s.h; AddChip("wsz" + sw + sh, sw + "×" + sh, null, p.W == sw && p.H == sh, () => { desk.ResizeCopies(p, sw, sh); S(); }); }
        if (key == "wx") { AddChip("wxc", "°C", null, !C.WF, () => { C.WF = false; S(); }); AddChip("wxf", "°F", null, C.WF, () => { C.WF = true; S(); }); }
        if (key is "tasks" or "rem" or "note") AddChip("wlist", key == "note" ? T("Відкрити нотатку", "Open the note") : T("Відкрити список", "Open the list"), Ico.Pen, false, () => Go(key));
        if (key is "clock" or "face") AddChip("wclk", T("Вигляд годинника", "Clock look"), Ico.Clock, false, () => Go("clock"));
        if (p != null) AddChip("wrm", T("Прибрати", "Remove"), Ico.Trash, false, () => { desk.Remove(p, everywhere: true); widgetTarget = null; widSel = ""; S(); });
        else AddChip("wad", T("Поставити на стіл", "Put on the desktop"), Ico.Plus, false, () => { desk.Toggle(key); S(); });
        y += bh + 18;
        if (key == "ai") AiLimits(ref y);
        if (p != null)
        {
            if (g.Card || p.Stk != null) Pick("wstyle", T("Стиль цього віджета", "Style of this widget"), Array.ConvertAll(global::Yamato.Look.Pick, s => (global::Yamato.Look.Title(s, C.En), desk.StyleOf(p) == s, (Action)(() => { desk.SetStyleOf(p, s); View.Dirty = true; }))), ref y);
            Switch("pinwidget", T("Закріпити позицію", "Lock position"),
                T("Блокує переміщення й зміну розміру", "Prevent moving and resizing"),
                p.Pinned, () => { bool pin = !p.Pinned; foreach (Place o in desk.Copies(p)) o.Pinned = pin; S(); }, ref y);
            if (!p.Pinned) Num("widzoom", T("Масштаб: текст і кнопки", "Scale: text and buttons"), p.Zoom, Config.WidMin, Config.WidMax, "%", f => { if (!desk.ZoomWidget(p, (int)f)) desk.ShowTip(T("Бракує місця для цього розміру", "Not enough room for this size")); }, ref y, 5);
            Num("opacity", T("Непрозорість", "Opacity"), p.Opacity, 30, 100, "%", f => { foreach (Place o in desk.Copies(p)) o.Opacity = (int)f; }, ref y);
            if (app.Views.Count > 1 && !p.Pinned) Screens("scr", T("Екран", "Screen"), new List<Place> { p }, ref y);
        }
        if (key == "wx")
        {
            Head(T("Місто для погоди", "Weather location"), ref y);
            string curLoc = !double.IsNaN(C.WLat) && C.WCity != "" ? C.WCity : C.IpGeoConsent ? T("Автовизначення за IP", "Auto-locate by IP") : T("Місто не вибрано", "No city selected");
            c.Rect(X0, y, WW, 44, Theme.RadiusRow, Theme.BgSurfaceSubtle);
            c.Icon(Ico.Search, X0 + 14, y + 13, 18, Theme.AccentCyan);
            c.Text(curLoc, X0 + 42, y + 27, Theme.TypeBodyStrong.Size, Theme.InkPrimary, Theme.TypeBodyStrong.Weight, 0, WW - 180);
            if (!double.IsNaN(C.WLat) || C.WCity != "")
            {
                float rw = c.Measure(T("Скинути", "Clear"), 13, 2) + 28;
                Chip("wxclr", T("Скинути", "Clear"), null, X0 + WW - rw - 8, y + 6, false, () => { C.WCity = ""; C.WLat = C.WLon = double.NaN; desk.Data.Wx = null; S(); desk.Data.WxAgain(); });
            }
            y += 52;
            FieldAt(X0, y, WW - 118, 46, T("Введи місто, наприклад Львів чи Kyiv", "Type a city, e.g. Lviv or London"));
            Theme.Button(c, ui, "wxgo", X0 + WW - 110, y, 110, 46, T("Пошук", "Search"), SearchCity, Ico.Search, primary: true);
            y += 54;
            if (wxSearching) { c.Text(T("Шукаю місто…", "Searching cities…"), X0 + 4, y + 18, Theme.TypeCaption.Size, Theme.InkSecondary, 1); y += 30; }
            else if (!string.IsNullOrEmpty(wxErr)) { c.Text(T("Помилка пошуку: ", "Search failed: ") + wxErr, X0 + 4, y + 18, Theme.TypeCaption.Size, Theme.StatusError, 1, 0, WW - 8); y += 30; }
            var foundCities = wxCities;
            for (int ci = 0; ci < foundCities.Count && ci < 5; ci++)
            {
                GeoCity gc = foundCities[ci];
                string coords = string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00}, {1:0.00}", gc.Lat, gc.Lon);
                Theme.Row(c, ui, "wxcity" + ci, X0, y, WW, 44, gc.Label, null, Ico.Plus, () =>
                {
                    C.WCity = gc.Name; C.WLat = gc.Lat; C.WLon = gc.Lon;
                    wxCities = new(); text = ""; caret = 0; wxErr = "";
                    S(); desk.Data.WxAgain();
                }, rightText: coords);
                y += 48;
            }
            Switch("wxip", T("Автовизначення за IP", "Auto-locate by IP"), T("вимкнено за замовчуванням; використовується лише коли місто не вибрано", "off by default; used only when no city is chosen"), C.IpGeoConsent, () => { C.IpGeoConsent = !C.IpGeoConsent; S(); desk.Data.WxAgain(); }, ref y);
            y += 6;
        }
        else if (key == "pc")
        {
            Head(T("Деталізація моніторингу ПК", "PC Monitoring Detail"), ref y);
            Pick("pcdet", T("Рівень деталей", "Detail level"), new (string, bool, Action)[]
            {
                (T("Простий", "Simple"), C.PcDetail == 0, () => { C.PcDetail = 0; S(); }),
                (T("Детальний", "Detailed"), C.PcDetail == 1, () => { C.PcDetail = 1; S(); }),
                (T("Експерт", "Expert"), C.PcDetail == 2, () => { C.PcDetail = 2; S(); }),
            }, ref y);
            string about = C.PcDetail == 0 ? T("Лише навантаження, великими цифрами.", "Only the load, in big numbers.")
                : C.PcDetail == 1 ? T("Навантаження, температура й диск. Від 2×2 ще частота, пам’ять і мережа.", "Load, temperatures and the disk. From 2×2 also clock speed, memory and network.")
                : T("Усі цифри: частота, пам’ять, диск, мережа. Від 2×2 ще ядра й найактивніші програми.", "All the numbers: clock speed, memory, disk, network. From 2×2 also cores and the busiest programs.");
            c.Text(about, X0 + 4, y + 10, 12.5f, Theme.InkSecondary, 1, 0, WW - 8); y += 28;
            if (C.PcDetail > 0)   // the simple level has none of these
            {
                Switch("pccores", T("Навантаження по ядрах / потоках CPU", "Per-core CPU load bars"), T("від 3×2, а в рівні «Експерт» від 2×2", "from 3×2, at the level Expert from 2×2"), C.PcShowCores, () => { C.PcShowCores = !C.PcShowCores; S(); }, ref y);
                Switch("pcvram", T("Відеопам’ять (VRAM)", "GPU memory (VRAM)"), T("від 2×2, а в рівні «Експерт» від 2×1", "from 2×2, at the level Expert from 2×1"), C.PcShowVram, () => { C.PcShowVram = !C.PcShowVram; S(); }, ref y);
                Switch("pcdisk", T("Читання / запис диска (МБ/с)", "Disk Read / Write speed (MB/s)"), T("від 2×2, а в рівні «Експерт» від 2×1; інакше видно зайняте місце", "from 2×2, at the level Expert from 2×1; otherwise the used space is shown"), C.PcShowDiskIo, () => { C.PcShowDiskIo = !C.PcShowDiskIo; S(); }, ref y);
                Switch("pcnet", T("Мережа (↓ завантаження / ↑ віддача)", "Network throughput (↓ / ↑)"), T("від 2×2, а в рівні «Експерт» від 2×1", "from 2×2, at the level Expert from 2×1"), C.PcShowNet, () => { C.PcShowNet = !C.PcShowNet; S(); }, ref y);
                Switch("pcprocs", T("Топ-5 процесів за CPU / RAM", "Top 5 processes by CPU / RAM"), T("у віджеті 4×2, у рівні «Експерт» від 2×2 і в деталях за кліком", "in the 4×2 widget, at the level Expert from 2×2, and in the details on a click"), C.PcShowProcs, () => { C.PcShowProcs = !C.PcShowProcs; S(); }, ref y);
            }
        }
        return y;
    }
}
