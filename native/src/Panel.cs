using System;
using System.Collections.Generic;
using System.Threading;

namespace Yamato;

/// <summary>The settings: a small window of its own, drawn with the same glass. It is made when it is opened and gives everything back when it is closed.</summary>
sealed class Panel
{
    readonly App app; readonly Desk desk; readonly Config C; public View View; string page = "wall"; public const int PW = 940, PH = 640; float scroll, scrollTo, maxScroll; Ui ui; Canvas c;
    readonly Dictionary<string, Target> thumbs = new(); string text = ""; int caret; float fx, fy, fw, fh; double blink;
    public Panel(App a, Desk d) { app = a; desk = d; C = a.C; }
    public bool Moving => MathF.Abs(scroll - scrollTo) > .5f || page == "wall" && thumbs.Count < Scenes.All.Length || page == "prof" && thumbWant;
    string sel = ""; bool sure, thumbWant;   // the profile opened for editing; "really delete?" asked; a picture of a wallpaper is still missing
    string T(string uk, string en) => C.En ? en : uk;

    public void Show(string p = null)
    {
        if (p != null) Go(p); if (View != null) { app.P.Front(View); return; }
        View m = app.Views[0]; float k = MathF.Min(m.Scale, MathF.Min(m.W / (PW + 40f), m.H / (PH + 80f)));
        View = new View { Id = "panel", W = (int)(PW * k), H = (int)(PH * k), Scale = k, Hz = m.Hz }; View.X = m.X + (m.W - View.W) / 2; View.Y = m.Y + (m.H - View.H) / 2;
        app.P.OpenPanel(View, T("Налаштування Yamato", "Yamato settings")); if (View.Dc == 0) { View = null; return; } app.Animate(1); desk.Prof.Watch = page == "prof";
    }
    public void Close()
    {
        if (View == null) return; desk.Prof.Watch = false; app.P.Current(View); foreach (Target t in thumbs.Values) t.Free(); thumbs.Clear(); View.Free(); app.P.Close(View); View = null; app.P.Current(app.Views[0]);
        var used = new HashSet<string>(); foreach (View v in app.Views) used.Add(app.SceneOf(v)); Scenes.Keep(used); app.Changed();
    }
    public void Test(string p, string open = "") { Go(p); if (desk.Prof.Find(open) is Prof f) { sel = f.Id; text = f.Name; caret = text.Length; } }
    string widSel = "";   // "wid:key": the page of the widgets opens with this widget picked (two clicks on it on the desktop)
    void Go(string p)
    {
        widSel = p.StartsWith("wid:") ? p.Substring(4) : ""; if (widSel != "") p = "wid";
        page = p; scroll = scrollTo = 0; text = p == "note" ? C.Note : ""; caret = text.Length; sel = ""; sure = false; desk.Prof.Watch = p == "prof" && View != null; app.Animate(); if (View != null) View.Dirty = true;
        if (p == "prof") desk.Shell.Tasks?.Ask("wins");
    }

    public void Input(Ui u, Ev e, float x, float y, int n)
    {
        switch (e)
        {
            case Ev.Move: if (u.Move(x, y)) { app.P.Cursor(u.Hot == "" || u.Hot == "text" ? 0 : 1); View.Dirty = true; app.Animate(); } return;
            case Ev.Down: u.Press(x, y); break;
            case Ev.Up: u.Release(x, y); break;
            case Ev.Wheel: scrollTo = Math.Clamp(scrollTo - n * 90, 0, maxScroll); break;
            case Ev.Leave: u.Leave(); break;
            case Ev.Key:
                if (n == 6) { Close(); return; }
                if (n == 1) caret = Math.Max(0, caret - 1); if (n == 2) caret = Math.Min(text.Length, caret + 1); if (n == 3) caret = 0; if (n == 4) caret = text.Length;
                if (n == 5 && caret < text.Length) { text = text.Remove(caret, 1); Typed(); } break;
            case Ev.Char:
                if (page != "tasks" && page != "note" && page != "dock" && page != "rem" && !(page == "prof" && sel != "")) break;
                if (n == 8) { if (caret > 0) { int k = caret > 1 && char.IsLowSurrogate(text[caret - 1]) ? 2 : 1; caret -= k; text = text.Remove(caret, k); Typed(); } }
                else if (n == 13) { if (page == "tasks") AddTask(); else if (page == "rem") AddRem(); else if (page == "prof") sel = ""; else if (page == "dock") { if (found.Count > 0) { desk.Shell.PinApp(found[0]); text = ""; caret = 0; } } else Put("\n"); }
                else if (n == 22) Put((app.P.Clipboard() ?? "").Replace("\r", "").Replace('\t', ' '));
                else if (n >= 32) Put(((char)n).ToString());
                break;
        }
        blink = app.Now; app.Animate(); if (View != null) View.Dirty = true;
    }
    void Put(string s) { if (page != "note") s = s.Replace('\n', ' '); if (text.Length + s.Length > 4000) return; text = text.Insert(caret, s); caret += s.Length; Typed(); }
    void Typed() { if (page == "note") { C.Note = text; app.Save(); } if (page == "prof" && desk.Prof.Find(sel) is Prof p && text.Trim() != "") { p.Name = text.Trim(); app.Save(); } }
    string remDay = "";
    void AddRem() { if (text.Trim() == "" || C.Rems.Count >= 40) return; C.Rems.Insert(0, new Rem { T = text.Trim(), D = remDay }); text = ""; caret = 0; app.Save(); }
    void AddTask() { if (text.Trim() == "") return; C.Tasks.Insert(0, text.Trim()); C.Done.Insert(0, false); text = ""; caret = 0; app.Save(); }

    uint A, B;
    public void Draw(Canvas cv, Ui u)
    {
        c = cv; ui = u; Pv.Begin(); (A, B) = desk.Colors(app.Views[0]); float k = MathF.Min(1, View.Dt * 16); scroll += (scrollTo - scroll) * k; if (MathF.Abs(scroll - scrollTo) <= .5f) scroll = scrollTo;
        c.Glass(-2, -2, PW + 4, PH + 4, 14, Col.A(A, .14f), Col.A(B, .12f), .66f); c.Rect(0, 0, 216, PH, 0, 0x26000000);
        c.Text("Yamato", 26, 46, 23, Col.White, 3); c.Text("Core", 26 + c.Measure("Yamato ", 23, 3), 46, 23, Col.Mix(A, Col.White, .3f), 0);
        // the settings first, then a quiet heading and the user's own notes (they are things, not settings)
        var menu = new (string id, string ico, string n)[] { ("wall", Ico.Picture, T("Шпалери", "Wallpapers")), ("wid", Ico.Grid, T("Віджети", "Widgets")), ("clock", Ico.Clock, T("Годинник", "Clock")), ("look", Ico.Drop, T("Стиль і кольори", "Style and colours")), ("prof", Ico.User, T("Профілі", "Profiles")), ("dock", Ico.Dock, T("Док і панель", "Dock and top bar")), ("viz", Ico.Music, T("Звук і візуалізація", "Sound and visualisation")), ("sys",Ico.Gear, T("Система", "System")),
            ("tasks", Ico.Check, T("Задачі", "Tasks")), ("rem", Ico.Bell, T("Нагадування", "Reminders")), ("note", Ico.Pen, T("Нотатка", "Note")) }; float y = 72;
        for (int i = 0; i < menu.Length; i++)
        {
            var m = menu[i]; if (m.id == "tasks") { c.Text(T("Мої записи", "My notes"), 28, y + 22, 12, 0x80FFFFFF, 2); y += 32; }
            string id = m.id; bool on = id == page; float h = ui.Button(c, "p" + id, 14, y, 188, 40, () => Go(id)); c.Rect(14, y, 188, 40, 14, on ? Col.A(A, .32f) : Col.A(Col.White, h * .1f));
            c.Icon(m.ico, 28, y + 10, 20, on ? Col.White : 0xB8FFFFFF); c.Text(m.n, 60, y + 26, 14.5f, on ? Col.White : 0xD0FFFFFF, on ? 2 : 1, 0, 136); y += 44;
        }
        c.Dx = 216; c.Clip(0, 66, PW - 216, PH - 66); float end = page switch { "wall" => Wall(), "wid" => Wid(), "clock" => ClockPage(), "look" => Look(), "prof" => ProfPage(), "dock" => DockPage(), "sys" => SysPage(), "viz" => VizPage(), "tasks" => TaskPage(), "rem" => RemPage(), _ => NotePage() }; maxScroll = MathF.Max(0, end + scroll - PH + 24); if (scrollTo > maxScroll) scrollTo = maxScroll;
        c.NoClip(); c.Dx = 0; string title = Array.Find(menu, m => m.id == page).n; c.Text(title, 244, 46, 22, Col.White, 2);
        float q = ui.Button(c, "close", PW - 52, 20, 34, 34, Close); c.Dot(PW - 35, 37, 17, Col.A(Col.White, .08f + q * .2f)); c.Icon(Ico.Close, PW - 44, 28, 18, Col.White);
    }
    const float X0 = 28, WW = PW - 216 - 56;
    void Head(string s, ref float y) { c.Text(s, X0, y + 20, 14, 0xA0FFFFFF, 2); y += 34; }
    /// <summary>a row with a switch</summary>
    void Switch(string id, string n, string note, bool on, Action f, ref float y)
    {
        float h = ui.Button(c, id, X0, y, WW, 52, f); c.Rect(X0, y, WW, 52, 16, Col.A(Col.White, .06f + h * .05f)); c.Text(n, X0 + 18, y + (note == "" ? 32 : 24), 15, Col.White, 1); if (note != "") c.Text(note, X0 + 18, y + 41, 12, 0x90FFFFFF, 1, 0, WW - 100);
        c.Rect(X0 + WW - 62, y + 13, 44, 26, 13, on ? Col.Mix(A, 0xFF101420, .1f) : 0x40FFFFFF); c.Dot(X0 + WW - (on ? 31 : 49), y + 26, 10, Col.White); y += 58;
    }
    /// <summary>a row with a few answers</summary>
    void Pick(string id, string n, (string n, bool on, Action f)[] l, ref float y)
    {
        c.Rect(X0, y, WW, 52, 16, 0x10FFFFFF); c.Text(n, X0 + 18, y + 32, 15, Col.White, 1); float x = X0 + WW - 10;
        for (int i = l.Length - 1; i >= 0; i--) { float w = c.Measure(l[i].n, 13.5f, 2) + 26; x -= w; float h = ui.Button(c, id + i, x, y + 10, w, 32, l[i].f); c.Rect(x, y + 10, w, 32, 16, l[i].on ? Col.Mix(A, 0xFF101420, .1f) : Col.A(Col.White, .08f + h * .12f)); c.Text(l[i].n, x + w / 2, y + 31, 13.5f, l[i].on && Col.Lum(A) > .6f ? 0xFF11141C : Col.White, 2, 1); x -= 6; }
        y += 58;
    }
    void Slide(string id, string n, float v, string t, Action<float> set, ref float y)
    {
        c.Rect(X0, y, WW, 52, 16, 0x10FFFFFF); c.Text(n, X0 + 18, y + 32, 15, Col.White, 1); float x = X0 + 230, w = WW - 310, h = ui.Button(c, id, x - 8, y + 10, w + 16, 32, null, (a, b) => { set(Math.Clamp((a * (w + 16) - 8) / w, 0, 1)); app.Save(); View.Dirty = true; });
        c.Rect(x, y + 23, w, 6, 3, 0x30FFFFFF); c.Grad(x, y + 23, MathF.Max(6, w * v), 6, 3, A, B, 0); c.Dot(x + w * v, y + 26, 8 + h * 2, Col.White); c.Text(t, X0 + WW - 18, y + 32, 14, 0xC8FFFFFF, 2, 2); y += 58;
    }

    float Wall()
    {
        float y = 70 - scroll; int cols = 4; float tw = (WW - 12 * (cols - 1)) / cols, th = tw * .5625f; bool made = false;
        for (int i = 0; i <= Scenes.All.Length; i++)
        {
            float x = X0 + i % cols * (tw + 12), ty = y + i / cols * (th + 36); bool own = i == 0; var d = own ? null : Scenes.All[i - 1]; bool on = own ? C.Scene == "own" : C.Scene == d.Key; float h = ui.Button(c, "s" + i, x, ty, tw, th + 26, () => { if (own) PickOwn(); else { C.Scene = d.Key; app.Save(); } });
            if (own) { c.Grad(x, ty, tw, th, 13, Col.A(A, .5f), Col.A(B, .5f), 45); c.Icon(Ico.Plus, x + tw / 2 - 15, ty + th / 2 - 15, 30, Col.White); }
            else if (thumbs.TryGetValue(d.Key, out Target t)) c.Image(t.Tex, x, ty, tw, th, 13, 0, 1, 1, 0);
            else { c.Rect(x, ty, tw, th, 13, 0x18FFFFFF); if (!made) { made = true; Thumb(d); } }
            if (on) c.Line(x - 3, ty - 3, tw + 6, th + 6, 16, 2.5f, Col.White); else if (h > 0) c.Line(x, ty, tw, th, 13, 1.5f, Col.A(Col.White, h * .7f));
            c.Text(own ? T("Своє фото чи відео", "Own picture or video") : C.En ? d.En : d.Ua, x + tw / 2, ty + th + 18, 12.5f, on ? Col.White : 0xC0FFFFFF, on ? 2 : 1, 1, tw);
        }
        y += (Scenes.All.Length / cols + 1) * (th + 36) + 6;
        if (C.Scene != "own")
        {
            string k = C.Scene; Tune u = C.Tunes.TryGetValue(k, out Tune w) ? w : Tune.Def;
            Slide("sp", T("Швидкість", "Speed"), u.Speed / 2, (int)(u.Speed * 100 + .5f) + "%", v => { Tune n = u; n.Speed = MathF.Round(v * 40) / 20; C.Tunes[k] = n; }, ref y); Slide("br", T("Яскравість", "Brightness"), (u.Bright - .3f) / 1.1f, (int)(u.Bright * 100 + .5f) + "%", v => { Tune n = u; n.Bright = .3f + v * 1.1f; C.Tunes[k] = n; }, ref y);
            Slide("sa", T("Насиченість", "Saturation"), u.Sat / 2, (int)(u.Sat * 100 + .5f) + "%", v => { Tune n = u; n.Sat = v * 2; C.Tunes[k] = n; }, ref y);
        }
        else
        {
            Pick("fit", T("Розмір картинки", "Picture size"), new (string, bool, Action)[] { (T("Заповнити", "Fill"), C.Fit == 0, () => { C.Fit = 0; app.Save(); }), (T("Вмістити", "Fit"), C.Fit == 1, () => { C.Fit = 1; app.Save(); }), (T("Розтягнути", "Stretch"), C.Fit == 2, () => { C.Fit = 2; app.Save(); }) }, ref y);
            if (app.Own.Error != null) { c.Text(T("Не вдалося відкрити: ", "Cannot open: ") + app.Own.Error, X0 + 4, y + 16, 13, 0xFFFF9A8A, 1, 0, WW); y += 30; }
        }
        Slide("dim", T("Затемнення", "Dim"), C.Dim / 80f, C.Dim + "%", v => C.Dim = (int)(v * 80 + .5f), ref y); return y;
    }
    void Thumb(Scenes.Def d)
    {
        var t = new Target(); try { Scenes.Render(d.Key, t, 320, 180, 40, .5f, .5f, .8f, Tune.Def); } catch (Exception e) { Log.Add(d.Key + ": " + e.Message); } thumbs[d.Key] = t; View.Dirty = true;
    }
    volatile string picked; bool picking;
    void PickOwn()
    {
        if (picking) return; picking = true;
        var t = new Thread(() => { try { picked = app.P.PickPicture(); } catch (Exception e) { Log.Add("file dialog: " + e.Message); } picking = false; }) { IsBackground = true }; if (OperatingSystem.IsWindows()) t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    public void Tick() { app.Desk.Shell.TickDirs(); string f = picked; if (f == null) return; picked = null; C.Own = f; C.Scene = "own"; app.Save(); if (View != null) View.Dirty = true; }

    Ui pv; Ui Pv => pv ??= new Ui(app);   // the buttons of the small previews go here: nobody clicks them
    /// <summary>a widget drawn small, live, in the size bw x bh blocks, in the middle of x, y, w, h</summary>
    void Mini(Widget g, float x, float y, float w, float h, int bw, int bh, uint a, uint b)
    {
        float wp = bw * 172 + (bw - 1) * 18, hp = bh * 172 + (bh - 1) * 18, S = MathF.Min(w / wp, h / hp), W = wp * S, H = hp * S, r = 172 * S * global::Yamato.Look.Round(C.Style);
        float ox = c.Dx, oy = c.Dy; c.Dx += x + (w - W) / 2; c.Dy += y + (h - H) / 2;
        if (g.Card) global::Yamato.Look.Card(c, C.Style, W, H, r, 0, false, a, b, C.Glow);
        var (ia, ib) = global::Yamato.Look.Ink(C.Style, a, b);
        g.Draw(new Draw { C = c, Ui = Pv, App = app, Data = desk.Data, W = W, H = H, Bw = bw, Bh = bh, S = S, A = ia, B = ib, Style = C.Style, R = r });
        c.Dx = ox; c.Dy = oy; c.Alpha = 1;
    }
    static (int w, int h) First(Widget g) => g.Key == "clock" ? (4, 1) : g.Sizes[0];
    float Wid()
    {
        float y = 70 - scroll; var (a0, b0) = desk.Colors(app.Views[0]);
        if (widSel != "" && Widget.Get(widSel) is Widget sw) y = WidOne(sw, y, a0, b0);
        else { foreach (string l in Note.Wrap(c, T("Натисни на віджет, щоб додати його або прибрати. На столі: перетягуй мишкою, клік відкриває більше, два кліки ведуть сюди.", "Click a widget to add or remove it. On the desktop: drag it, a click shows more, two clicks lead here."), 13, WW)) { c.Text(l, X0 + 2, y + 14, 13, 0xA0FFFFFF, 1); y += 19; } y += 16; }
        int cols = 3; float w = (WW - 12 * (cols - 1)) / cols, ph = 100, ch = ph + 50;
        for (int i = 0; i < Widget.All.Length; i++)
        {
            Widget g = Widget.All[i]; float x = X0 + i % cols * (w + 12), ty = y + i / cols * (ch + 12); bool on = desk.Has(g.Key), sel = g.Key == widSel;
            float h = ui.Button(c, "w_" + g.Key, x, ty, w, ch, () => { desk.Toggle(g.Key); View.Dirty = true; });
            c.Rect(x, ty, w, ch, 18, on ? Col.A(A, .2f + h * .08f) : Col.A(Col.White, .05f + h * .05f)); if (sel) c.Line(x - 3, ty - 3, w + 6, ch + 6, 21, 2.5f, Col.White); else if (h > 0) c.Line(x, ty, w, ch, 18, 1.5f, Col.A(Col.White, h * .5f));
            var sz = First(g); Mini(g, x + 10, ty + 10, w - 20, ph - 4, sz.w, sz.h, a0, b0);
            c.Text(C.En ? g.En : g.Ua, x + 16, ty + ph + 24, 14.5f, Col.White, 2, 0, w - 64); c.Text(on ? T("на столі", "on the desktop") : T("додати", "add"), x + 16, ty + ph + 42, 12, 0xA0FFFFFF, 1);
            c.Dot(x + w - 28, ty + ph + 24, 13, on ? Col.White : 0x28FFFFFF); c.Icon(on ? Ico.Check : Ico.Plus, x + w - 36, ty + ph + 16, 16, on ? 0xFF11141C : Col.White);
        }
        y += (Widget.All.Length + cols - 1) / cols * (ch + 12) + 4;
        Switch("lock", T("Закріпити віджети", "Lock the widgets"), T("їх не можна зсунути випадково", "they cannot be moved by accident"), C.Locked, () => { C.Locked = !C.Locked; app.Save(); }, ref y); return y;
    }
    /// <summary>the widget picked on the desktop: big preview, its sizes, what it can do</summary>
    float WidOne(Widget g, float y, uint a0, uint b0)
    {
        Place p = C.Places.Find(q => q.Key == g.Key) ?? C.Places.Find(q => q.Holds(g.Key)); const float bh = 176; string key = g.Key; void S() { app.Save(); View.Dirty = true; }
        c.Rect(X0, y, WW, bh, 20, Col.A(A, .16f)); c.Line(X0, y, WW, bh, 20, 1.2f, Col.A(Col.Mix(A, Col.White, .4f), .55f));
        var sz = p != null && p.Stk == null ? (p.W, p.H) : First(g); Mini(g, X0 + 14, y + 14, 220, bh - 28, sz.Item1, sz.Item2, a0, b0);
        float x = X0 + 254, ty = y + 34; c.Text(C.En ? g.En : g.Ua, x, ty, 19, Col.White, 2, 0, WW - 300);
        float q = ui.Button(c, "wclose", X0 + WW - 46, y + 12, 34, 34, () => { widSel = ""; View.Dirty = true; }); c.Dot(X0 + WW - 29, y + 29, 17, Col.A(Col.White, .06f + q * .14f)); c.Icon(Ico.Close, X0 + WW - 38, y + 20, 18, Col.White);
        string note = key switch
        {
            "now" => T("Колір картки береться з обкладинки. Клік по обкладинці відкриває програму, що грає.", "The card takes the colours of the cover. A click on the cover opens the program that plays."),
            "wx" => T("Клік по віджету: 12 годин і тиждень. Місце визначається саме.", "A click on it: 12 hours and the week. The place is found by itself."),
            "bat" => T("Клік: усі пристрої з рівнем заряду.", "A click: every device with its level."),
            "cal" => T("Клік: місяць і найближчі нагадування.", "A click: the month and the next reminders."),
            "act" => T("Клік: години дня й до восьми програм. Рахується лише на цьому ПК.", "A click: the hours of the day and up to eight programs. Counted on this PC only."),
            "clock" => T("Вигляд годинника вибирається на сторінці «Годинник».", "The look of the clock is picked on the page Clock."),
            _ => p != null ? T("Правий клік по віджету: розмір, стопка, прибрати.", "Right click on the widget: size, stack, remove.") : T("Цього віджета ще немає на столі.", "This widget is not on the desktop yet."),
        };
        ty += 12; foreach (string l in Note.Wrap(c, note, 12.5f, WW - 274)) { ty += 18; c.Text(l, x, ty, 12.5f, 0xB8FFFFFF, 1); if (ty > y + 90) break; }
        float cx = x, cy = y + bh - 50;
        void Flow(float w) => cx += w + 8;
        if (p != null && p.Stk == null && g.Sizes.Length > 1) foreach (var s in g.Sizes) { int sw = s.w, sh = s.h; Flow(Chip("wsz" + sw + sh, sw + "×" + sh, null, cx, cy, p.W == sw && p.H == sh, () => { desk.Resize(p, sw, sh); S(); })); }
        if (key == "wx") { Flow(Chip("wxc", "°C", null, cx, cy, !C.WF, () => { C.WF = false; S(); })); Flow(Chip("wxf", "°F", null, cx, cy, C.WF, () => { C.WF = true; S(); })); }
        if (key is "clock" or "face") Flow(Chip("wclk", T("Вигляд годинника", "Clock look"), Ico.Clock, cx, cy, false, () => Go("clock")));
        if (p != null) Flow(Chip("wrm", T("Прибрати", "Remove"), Ico.Trash, cx, cy, false, () => { desk.Remove(p); S(); }));
        else Flow(Chip("wad", T("Поставити на стіл", "Put on the desktop"), Ico.Plus, cx, cy, false, () => { desk.Toggle(key); S(); }));
        return y + bh + 18;
    }
    float ClockPage()
    {
        float y = 70 - scroll; var (a0, b0) = desk.Colors(app.Views[0]); Widget clk = Widget.Get("clock"); int[] order = global::Yamato.Clock.LookOrder;
        c.Text(T("Великий годинник над віджетами. Вигляд не залежить від стилю віджетів, крім першого.", "The big clock over the widgets. Its look does not follow the widget style, but the first one."), X0 + 2, y + 14, 13, 0xA0FFFFFF, 1, 0, WW); y += 34;
        float tw = (WW - 12) / 2, th = 116;
        for (int k = 0; k < order.Length; k++)
        {
            int n = order[k]; float x = X0 + k % 2 * (tw + 12), ty = y + k / 2 * (th + 42); bool on = C.ClockLook == n;
            float h = ui.Button(c, "ck" + n, x, ty, tw, th + 32, () => { C.ClockLook = n; app.Save(); app.Animate(.5); });
            c.Rect(x, ty, tw, th, 18, 0x2A000000); global::Yamato.Clock.Force = n; Mini(clk, x + 10, ty + 8, tw - 20, th - 16, 4, 1, a0, b0); global::Yamato.Clock.Force = -1;
            if (on) c.Line(x - 3, ty - 3, tw + 6, th + 6, 21, 2.5f, Col.White); else if (h > 0) c.Line(x, ty, tw, th, 18, 1.5f, Col.A(Col.White, h * .6f));
            c.Text(C.En ? global::Yamato.Clock.LookEn[n] : global::Yamato.Clock.LookUa[n], x + tw / 2, ty + th + 23, 13.5f, on ? Col.White : 0xC0FFFFFF, on ? 2 : 1, 1, tw);
        }
        y += (order.Length + 1) / 2 * (th + 42) + 6; Head(T("Час", "Time"), ref y);
        Pick("h12", T("Формат", "Format"), new (string, bool, Action)[] { ("24", !C.H12, () => { C.H12 = false; app.Save(); }), ("12", C.H12, () => { C.H12 = true; app.Save(); }) }, ref y); Switch("sec", T("Секунди", "Seconds"), "", C.Sec, () => { C.Sec = !C.Sec; app.Save(); }, ref y); return y;
    }
    static readonly (uint a, uint b)[] pairs = { (0xFF7C5CFF, 0xFFFF4F9A), (0xFF3FA9FF, 0xFF62F0C8), (0xFFFF8A4C, 0xFFFFD166), (0xFF38D39F, 0xFFB8F171), (0xFFFF5C7A, 0xFFFFB199), (0xFF8E9BFF, 0xFFD7B8FF), (0xFF00C2D1, 0xFF6C7BFF), (0xFFE8ECF5, 0xFF9AA8C4) };
    float Look()
    {
        float y = 70 - scroll; Head(T("Стиль віджетів", "Widget style"), ref y);
        {   // four small cards, each drawn in its own style
            float tw = (WW - 3 * 12) / 4, th = 112; var (a0, b0) = desk.Colors(app.Views[0]);
            for (int i = 0; i < 4; i++)
            {
                int n = i; float x = X0 + i * (tw + 12); bool on = C.Style == i; float h = ui.Button(c, "st" + i, x, y, tw, th + 30, () => { C.Style = n; app.Save(); app.Animate(.6); });
                c.Rect(x, y, tw, th, 18, 0x22000000); float cw = tw - 36, ch = th - 26, r = ch * global::Yamato.Look.Round(i) * 1.15f; var (ia, ib) = global::Yamato.Look.Ink(i, a0, b0);
                float ox = c.Dx, oy = c.Dy; c.Dx += x + 18; c.Dy += y + 13; global::Yamato.Look.Card(c, i, cw, ch, r, h, false, a0, b0, C.Glow);
                string t = "12:45"; if (i == 3) global::Yamato.Look.Dots(c, t, cw / 2, ch / 2 - 19, 30, Col.White, 1); else if (i == 2) { float w2 = c.Measure(t, 30, 2), x2 = cw / 2 - w2 / 2; c.Text("12", x2, ch / 2 + 6, 30, Col.Mix(ia, Col.White, .15f), 2); c.Text(":45", x2 + c.Measure("12", 30, 2), ch / 2 + 6, 30, Col.White, 2); }
                else c.Text(t, cw / 2, ch / 2 + 6, 30, Col.White, i == 1 ? 3 : 2, 1, 0, -.6f, i == 0 ? Col.A(Col.Mix(ia, Col.White, .55f), .92f) : 0);
                c.Rect(cw / 2 - 28, ch - 16, 56, 5, 2.5f, 0x26FFFFFF); c.Grad(cw / 2 - 28, ch - 16, 36, 5, 2.5f, ia, ib, 0); c.Dx = ox; c.Dy = oy;
                if (on) c.Line(x - 3, y - 3, tw + 6, th + 6, 21, 2.5f, Col.White); else if (h > 0) c.Line(x, y, tw, th, 18, 1.5f, Col.A(Col.White, h * .6f));
                c.Text(C.En ? global::Yamato.Look.En[i] : global::Yamato.Look.Ua[i], x + tw / 2, y + th + 22, 13.5f, on ? Col.White : 0xC0FFFFFF, on ? 2 : 1, 1);
            }
            y += th + 44;
        }
        Head(T("Кольори віджетів", "Colours of the widgets"), ref y); void P(string p) { C.Palette = p; app.Save(); }
        Pick("pal", T("Колір береться з", "The colour comes from"), new (string, bool, Action)[] { (T("Шпалери", "Wallpaper"), C.Palette == "scene", () => P("scene")), (T("Два кольори", "Two colours"), C.Palette == "two", () => P("two")), (T("Спокійне скло", "Calm glass"), C.Palette == "mono", () => P("mono")) }, ref y);
        float w = (WW - 7 * 10) / 8; for (int i = 0; i < pairs.Length; i++) { var q = pairs[i]; float x = X0 + i * (w + 10); bool on = C.Palette == "two" && C.C1 == q.a && C.C2 == q.b; float h = ui.Button(c, "c" + i, x, y, w, 46, () => { C.C1 = q.a; C.C2 = q.b; P("two"); }); c.Grad(x, y, w, 46, 14, q.a, q.b, 30); if (on || h > 0) c.Line(x - 3, y - 3, w + 6, 52, 17, 2, Col.A(Col.White, on ? 1 : h * .6f)); }
        y += 60; Switch("glow", T("Кольорове світіння скла", "Coloured glow of the glass"), "", C.Glow, () => { C.Glow = !C.Glow; app.Save(); }, ref y);
        Head(T("Розмір і підписи", "Size and names"), ref y);
        Slide("zoom", T("Розмір віджетів", "Widget size"), (C.Zoom - 80) / 45f, C.Zoom + "%", v => { int z = 80 + (int)MathF.Round(v * 9) * 5; if (z != C.Zoom) { C.Zoom = z; desk.Arrange(); } }, ref y);
        Switch("titles", T("Назви під віджетами", "Names under the widgets"), T("як на екрані телефона", "like on the home screen of a phone"), C.Titles, () => { C.Titles = !C.Titles; app.Save(); }, ref y); return y;
    }
    /// <summary>a small rounded button with a word (and an icon); its width</summary>
    float Chip(string id, string t, string ico, float x, float y, bool on, Action f)
    {
        float w = c.Measure(t, 13, 2) + (ico != null ? 46 : 28), h = ui.Button(c, id, x, y, w, 32, f);
        c.Rect(x, y, w, 32, 16, on ? Col.Mix(A, 0xFF101420, .1f) : Col.A(Col.White, .08f + h * .12f)); if (ico != null) c.Icon(ico, x + 12, y + 8, 16, Col.White);
        c.Text(t, x + (ico != null ? 34 : 14), y + 21, 13, on && Col.Lum(A) > .6f ? 0xFF11141C : Col.White, 2); return w;
    }
    void Pic(string scene, float x, float y, float w, float h, float r, ref bool made)
    {
        if (scene != "own" && thumbs.TryGetValue(Scenes.Find(scene).Key, out Target t)) { c.Image(t.Tex, x, y, w, h, r, 0, 1, 1, 0); return; }
        c.Grad(x, y, w, h, r, Col.A(A, .5f), Col.A(B, .5f), 45); if (scene != "own" && !made) { made = true; Thumb(Scenes.Find(scene)); } if (scene != "own") thumbWant = true;
    }
    static readonly Dictionary<string, (string ua, string en)> tplNote = new()
    {
        ["work"] = ("Годинник, календар, задачі, нагадування · стиль iOS", "Clock, calendar, tasks, reminders · iOS style"),
        ["game"] = ("Комп’ютер, батареї, музика · вмикається разом із грою", "Computer, batteries, music · switches on with a game"),
        ["music"] = ("Великий плеєр і циферблат · стиль Pixel", "A big player and a clock face · Pixel style"),
        ["calm"] = ("Великий годинник, погода, прогрес дня", "A big clock, the weather, the progress of the day"),
    };
    float ProfPage()
    {
        float y = 70 - scroll; Profiles pf = desk.Prof; thumbWant = false; bool made = false; void S() { app.Save(); View.Dirty = true; }
        foreach (string l in Note.Wrap(c, T("Профіль пам’ятає весь стіл: шпалери, кольори, стиль і віджети. Перемикай одним кліком або дай йому вмикатися самому, коли ти граєш чи відкриваєш певну програму.",
                 "A profile keeps the whole desktop: wallpaper, colours, style and widgets. Switch with one click, or let it switch on by itself while you play or use a certain program."), 13, WW)) { c.Text(l, X0 + 2, y + 14, 13, 0xA8FFFFFF, 1); y += 19; }
        y += 18;
        foreach (Prof p in C.Profs.ToArray())
        {
            bool on = p.Id == C.ProfCur, open = sel == p.Id; const float rh = 76; Prof q = p;
            float h = ui.Button(c, "pf" + p.Id, X0, y, WW - 58, rh, () => { pf.Go(q); View.Dirty = true; });
            c.Rect(X0, y, WW, rh, 18, on ? Col.A(A, .28f + h * .06f) : Col.A(Col.White, .06f + h * .05f)); if (on) c.Line(X0, y, WW, rh, 18, 1.5f, Col.A(Col.Mix(A, Col.White, .4f), .7f));
            Pic(p.Scene, X0 + 12, y + 11, 96, 54, 11, ref made); c.Dot(X0 + 100, y + 60, 13, 0xE0101420); c.Icon(Profiles.IcoOf(p.Ico), X0 + 92, y + 52, 16, Col.White);
            c.Text(p.Name, X0 + 128, y + 33, 16, Col.White, 2, 0, WW - 200); c.Text(pf.Note(p) + (p.Lock ? T(" · не змінюється", " · kept as saved") : ""), X0 + 128, y + 55, 12.5f, on ? Col.Mix(A, Col.White, .55f) : 0x98FFFFFF, 1, 0, WW - 200);
            float e = ui.Button(c, "pe" + p.Id, X0 + WW - 50, y + 20, 36, 36, () => { sel = open ? "" : q.Id; text = q.Name; caret = text.Length; sure = false; });
            c.Dot(X0 + WW - 32, y + 38, 18, Col.A(Col.White, (open ? .18f : .06f) + e * .14f)); c.Icon(open ? Ico.Close : Ico.Pen, X0 + WW - 41, y + 29, 18, Col.White);
            y += rh + 8;
            if (!open) continue;
            Field(y, 48, T("Назва профілю", "The name of the profile")); y += 58;
            Switch("pg" + p.Id, T("Вмикати разом із грою", "Switch on with a game"), T("коли гру закрито, повернеться попередній профіль", "when the game is closed the profile before comes back"), p.Game, () => { q.Game = !q.Game; S(); }, ref y);
            Switch("pl" + p.Id, T("Не змінювати", "Keep as it is"), T("завжди вмикається таким, яким його збережено", "it always comes back the way it was saved"), p.Lock, () => { q.Lock = !q.Lock; if (q.Lock && q.Id == C.ProfCur) pf.Snap(q); S(); }, ref y);
            c.Text(T("Вмикати разом із програмою", "Switch on with a program"), X0 + 4, y + 18, 13.5f, 0xC8FFFFFF, 2); y += 30;
            float x = X0;
            void Flow(float w) { x += w + 8; }
            foreach (var a in p.Apps.ToArray()) { var ap = a; float w = c.Measure(a.name + "  ×", 13, 2) + 28; if (x + w > X0 + WW) { x = X0; y += 40; } Flow(Chip("pa" + a.exe, a.name + "  ×", null, x, y, true, () => { q.Apps.Remove(ap); S(); })); }
            var cand = new List<(string exe, string name)>();
            if (desk.Shell.Tasks?.Groups is Dictionary<string, TGroup> gs) foreach (TGroup g in gs.Values) { string ex = System.IO.Path.GetFileName(g.Exe).ToLowerInvariant(); if (ex.EndsWith(".exe") && g.Name != "" && ex != "explorer.exe" && !cand.Exists(z => z.exe == ex)) cand.Add((ex, g.Name)); }
            foreach (var s in pf.Seen) if (!cand.Exists(z => z.exe == s.exe)) cand.Add(s);
            cand.RemoveAll(z => p.Apps.Exists(a => a.exe == z.exe)); if (cand.Count > 10) cand.RemoveRange(10, cand.Count - 10);
            foreach (var a in cand) { var ap = (a.exe, a.name.Length > 32 ? a.name.Substring(0, 32) : a.name); float w = c.Measure(ap.Item2, 13, 2) + 46; if (x + w > X0 + WW) { x = X0; y += 40; } Flow(Chip("pc" + a.exe, ap.Item2, Ico.Plus, x, y, false, () => { if (q.Apps.Count < 8) q.Apps.Add(ap); S(); })); }
            if (p.Apps.Count + cand.Count == 0) c.Text(T("Відкрий програму, і вона з’явиться тут.", "Open a program and it shows up here."), X0 + 4, y + 20, 13, 0x90FFFFFF, 1);
            y += 46;
            x = X0; Flow(Chip("ps" + p.Id, T("Записати сюди цей стіл", "Save this desktop here"), Ico.Check, x, y, false, () => { pf.Snap(q); if (q.Id != C.ProfCur) { C.ProfCur = q.Id; C.ProfBack = ""; } S(); }));
            Chip("pd" + p.Id, sure ? T("Точно видалити?", "Really delete?") : T("Видалити", "Delete"), Ico.Trash, x, y, sure, () => { if (!sure) { sure = true; return; } sure = false; sel = ""; pf.Remove(q); S(); });
            y += 50;
        }
        float nh = ui.Button(c, "pnew", X0, y, WW, 48, () => { Prof n = pf.Add(); sel = n.Id; text = n.Name; caret = text.Length; View.Dirty = true; });
        c.Rect(X0, y, WW, 48, 16, Col.A(Col.White, .06f + nh * .08f)); c.Line(X0, y, WW, 48, 16, 1.2f, Col.A(Col.White, .14f + nh * .2f)); c.Icon(Ico.Plus, X0 + 16, y + 14, 20, Col.White);
        c.Text(T("Зберегти цей стіл як новий профіль", "Save this desktop as a new profile"), X0 + 46, y + 30, 14.5f, Col.White, 2); y += 62;
        var tpl = Array.FindAll(Profiles.Tpl, t => !C.Profs.Exists(p => p.Tp == t.id));
        if (tpl.Length == 0) return y;
        Head(T("Готові профілі", "Ready profiles"), ref y);
        float tw = (WW - 12) / 2;
        for (int i = 0; i < tpl.Length; i++)
        {
            var t = tpl[i]; string id = t.id; float x = X0 + i % 2 * (tw + 12), ty = y + i / 2 * 92;
            float h = ui.Button(c, "pt" + id, x, ty, tw, 82, () => { pf.FromTpl(id); View.Dirty = true; });
            c.Rect(x, ty, tw, 82, 18, Col.A(Col.White, .06f + h * .06f)); Pic(t.scene, x + 10, ty + 10, 110, 62, 11, ref made); c.Dot(x + 112, ty + 66, 13, 0xE0101420); c.Icon(Profiles.IcoOf(t.ico), x + 104, ty + 58, 16, Col.White);
            c.Text(C.En ? t.en : t.ua, x + 134, ty + 32, 15, Col.White, 2); var nt = tplNote[id]; float ly = ty + 51;
            foreach (string l in Note.Wrap(c, C.En ? nt.en : nt.ua, 12, tw - 146)) { if (ly > ty + 72) break; c.Text(l, x + 134, ly, 12, 0x98FFFFFF, 1); ly += 16; }
        }
        return y + (tpl.Length + 1) / 2 * 92;
    }
    List<TApp> found = new(); bool askedApps;
    float DockPage()
    {
        float y = 70 - scroll; Shell sh = desk.Shell; TaskSys t = sh.Tasks; void S() { app.Save(); View.Dirty = true; }
        if (t == null && OperatingSystem.IsWindows()) { sh.Sync(); t = sh.Tasks; }
        if (t == null) { c.Text(T("Док і верхній бар поки є лише у Windows-версії.", "The dock and the top bar are in the Windows version only for now."), X0 + 2, y + 16, 13.5f, 0xC0FFFFFF, 1, 0, WW); return y + 40; }
        Switch("don", T("Док (експериментально)", "Dock (experimental)"), T("програми й відкриті вікна внизу екрана, поверх вікон; може працювати не скрізь", "programs and open windows at the bottom, over the windows; may not work everywhere"), C.DockOn, () => { C.DockOn = !C.DockOn; S(); }, ref y);
        Switch("bon", T("Верхня панель", "Top bar"), T("меню, звук, мережа, мова, годинник з календарем", "menus, sound, network, language, the clock with a calendar"), C.BarOn, () => { C.BarOn = !C.BarOn; S(); }, ref y);
        if (C.DockOn)
        {
            Switch("dauto", T("Ховати док", "Hide the dock"), T("з'являється, коли миша біля нижнього краю", "it comes when the mouse is at the bottom edge"), C.DockAuto, () => { C.DockAuto = !C.DockAuto; S(); }, ref y);
            Switch("dwins", T("Відкриті програми в доку", "Open programs in the dock"), "", C.DockWins, () => { C.DockWins = !C.DockWins; S(); }, ref y);
            Switch("dmag", T("Збільшувати іконки під мишкою", "Grow the icons under the mouse"), "", C.DockMag, () => { C.DockMag = !C.DockMag; S(); }, ref y);
            Slide("dsz", T("Розмір іконок", "Icon size"), (C.DockSize - 32) / 40f, C.DockSize + " px", v => C.DockSize = 32 + (int)MathF.Round(v * 20) * 2, ref y);
            void Lk(int n) { C.DockLook = n; S(); }
            Pick("dlk", T("Фон доку", "Dock background"), new (string, bool, Action)[] { (T("Як шпалери", "Wallpaper"), C.DockLook == 0, () => Lk(0)), (T("Кольори віджетів", "Widget colours"), C.DockLook == 1, () => Lk(1)), (T("Темний", "Dark"), C.DockLook == 2, () => Lk(2)), (T("Без фону", "No background"), C.DockLook == 3, () => Lk(3)) }, ref y);
            if (C.DockLook != 3) Slide("dclr", T("Прозорість", "See-through"), C.DockClear / 100f, C.DockClear + "%", v => C.DockClear = (int)MathF.Round(v * 20) * 5, ref y);
            Switch("dhb", T("Сховати панель завдань Windows (експериментально)", "Hide the Windows taskbar (experimental)"), T("повернеться, коли Yamato вимкнеться", "it comes back when Yamato is turned off"), C.HideBar, () => { C.HideBar = !C.HideBar; S(); }, ref y);
        }
        Switch("dhi", T("Сховати іконки робочого столу", "Hide the desktop icons"), "", C.HideIcons, () => { C.HideIcons = !C.HideIcons; S(); }, ref y);
        if (!C.DockOn) return y;
        Head(T("У доку", "In the dock"), ref y);
        for (int i = 0; i < C.Pins.Count; i++)
        {
            Pin p = C.Pins[i]; if (p.Id == "@run" || !p.Sys && p.Path == "") continue; string id = p.Id;
            c.Rect(X0, y, WW, 40, 13, 0x10FFFFFF); c.Text(p.Sys ? Shell.SysName(C, id) : p.Name, X0 + 16, y + 25, 14, Col.White, 1, 0, WW - 80);
            float q = ui.Button(c, "dp" + i, X0 + WW - 42, y + 3, 34, 34, () => { sh.Unpin(id); View.Dirty = true; }); c.Icon(Ico.Trash, X0 + WW - 34, y + 11, 18, Col.A(Col.White, .4f + q * .6f)); y += 46;
        }
        foreach (string s in new[] { "@add", "@hide", "@desk", "@dirs", "@tools", "@set" }) if (!sh.Pinned(s)) { string id = s; float q = ui.Button(c, "ds" + s, X0, y, WW, 40, () => { sh.PinSys(id); View.Dirty = true; }); c.Rect(X0, y, WW, 40, 13, Col.A(Col.White, .05f + q * .06f)); c.Icon(Ico.Plus, X0 + 14, y + 11, 18, 0xC0FFFFFF); c.Text(Shell.SysName(C, id), X0 + 42, y + 25, 14, 0xD0FFFFFF, 1); y += 46; }
        y += 8; Head(T("Додати програму", "Add a program"), ref y); Field(y, 48, T("Назва програми, далі Enter", "The name of a program, then Enter")); y += 58;
        if (t.Apps.Count == 0 && !askedApps) { askedApps = true; t.Ask("apps"); }
        found.Clear(); string f = text.Trim();
        if (f != "") foreach (TApp a in t.Apps) if (a.Name.Contains(f, StringComparison.OrdinalIgnoreCase) && !sh.Pinned(a.Id)) { found.Add(a); if (found.Count == 8) break; }
        foreach (TApp a in found)
        {
            TApp ap = a; float q = ui.Button(c, "da" + a.Id, X0, y, WW, 40, () => { sh.PinApp(ap); text = ""; caret = 0; View.Dirty = true; });
            c.Rect(X0, y, WW, 40, 13, Col.A(Col.White, .05f + q * .08f)); c.Text(a.Name, X0 + 16, y + 25, 14, Col.White, 1, 0, WW - 70); c.Icon(Ico.Plus, X0 + WW - 34, y + 11, 18, Col.White); y += 46;
        }
        if (f != "" && found.Count == 0) { c.Text(t.Apps.Count == 0 ? T("Список програм ще читається…", "The list of programs is being read…") : T("Нічого не знайдено", "Nothing found"), X0 + 4, y + 16, 13, 0x90FFFFFF, 1); y += 30; }
        return y;
    }
    float VizPage()
    {
        float y = 70 - scroll;
        (string, bool, Action)[] P(string[] ua, string[] en, Func<int> cur, Action<int> set) { string[] n = C.En ? en : ua; var l = new (string, bool, Action)[n.Length]; for (int i = 0; i < n.Length; i++) { int q = i; l[i] = (n[i], cur() == q, () => { set(q); app.Save(); }); } return l; }
        Switch("wmus", T("Шпалери реагують на музику", "Wallpapers react to music"), T("вимкнено: шпалери спокійні. «Крапки» й «Еквалайзер» грають завжди", "off: wallpapers stay calm. “Dots” and “Equalizer” always play"), C.WallMusic, () => { C.WallMusic = !C.WallMusic; app.Save(); }, ref y);
        Pick("viz", T("Спектр на екрані", "Spectrum on the screen"), P(Viz.Ua, Viz.En, () => C.VizStyle, q => C.VizStyle = q), ref y);
        if (C.VizStyle > 0)
        {
            Pick("vizp", T("Де", "Where"), P(Viz.PosUa, Viz.PosEn, () => C.VizPos, q => C.VizPos = q), ref y);
            Pick("vizc", T("Кольори", "Colours"), P(Viz.ColUa, Viz.ColEn, () => C.VizCol, q => C.VizCol = q), ref y);
            Switch("vizm", T("Бас посередині", "Bass in the middle"), T("вимкнено: зліва направо від низьких до високих", "off: left to right, low to high"), C.VizMirror, () => { C.VizMirror = !C.VizMirror; app.Save(); }, ref y);
            Slide("vizh", T("Висота", "Height"), (C.VizH - 8) / 52f, C.VizH + "%", v => C.VizH = 8 + (int)MathF.Round(v * 52), ref y);
            Slide("vizn", T("Кількість смужок", "Number of bars"), (C.VizCount - 16) / 144f, C.VizCount.ToString(), v => C.VizCount = 16 + (int)MathF.Round(v * 144), ref y);
            Slide("vizg", T("Чутливість", "Sensitivity"), (C.VizGain - 30) / 220f, C.VizGain + "%", v => C.VizGain = 30 + (int)MathF.Round(v * 220), ref y);
            Slide("viza", T("Прозорість", "Opacity"), (C.VizAlpha - 20) / 80f, C.VizAlpha + "%", v => C.VizAlpha = 20 + (int)MathF.Round(v * 80), ref y);
        }
        return y;
    }
    float SysPage()
    {
        float y = 70 - scroll; void F(int n) { C.Fps = n; app.Save(); }
        Pick("lang", T("Мова", "Language"), new (string, bool, Action)[] { ("Українська", !C.En, () => { C.En = false; app.Save(); }), ("English", C.En, () => { C.En = true; app.Save(); }) }, ref y);
        Pick("fps", T("Кадрів на секунду", "Frames a second"), new (string, bool, Action)[] { ("30", C.Fps == 30, () => F(30)), ("60", C.Fps == 60, () => F(60)), ("120", C.Fps == 120, () => F(120)), (T("Як екран", "As the screen"), C.Fps == 240, () => F(240)) }, ref y);
        Switch("eco", T("Економія на батареї", "Save the battery"), T("30 кадрів і без музики, коли ноутбук не заряджається", "30 frames and no music while the laptop is not charging"), C.Eco, () => { C.Eco = !C.Eco; app.Save(); }, ref y);
        Switch("auto", T("Запускати разом із системою", "Start with the system"), "", app.P.Autostart, () => { app.P.Autostart = !app.P.Autostart; View.Dirty = true; }, ref y);
        if (app.Views.Count > 1)
        {
            Switch("sync", T("Однакові шпалери на всіх моніторах", "The same wallpaper on every monitor"), "", C.Sync, () => { C.Sync = !C.Sync; app.Save(); }, ref y);
            if (!C.Sync) for (int i = 1; i < app.Views.Count; i++)
            {
                string id = app.Views[i].Id; int at = Array.FindIndex(Scenes.All, d => d.Key == app.SceneOf(app.Views[i])); void Go(int n) { C.MonScene[id] = Scenes.All[(n + Scenes.All.Length) % Scenes.All.Length].Key; app.Save(); }
                Pick("ms" + i, T("Монітор ", "Monitor ") + (i + 1), new (string, bool, Action)[] { ("<", false, () => Go(at - 1)), (at < 0 ? T("Своє", "Own") : C.En ? Scenes.All[at].En : Scenes.All[at].Ua, true, () => Go(at + 1)), (">", false, () => Go(at + 1)) }, ref y);
            }
        }
        float h = ui.Button(c, "quit", X0, y + 6, 220, 42, () => app.P.Quit = true); c.Rect(X0, y + 6, 220, 42, 21, Col.A(0xFFFF6B6B, .2f + h * .25f)); c.Text(T("Вимкнути Yamato Core", "Turn Yamato Core off"), X0 + 110, y + 32, 14, Col.White, 2, 1);
        c.Text(GL.Str(GL.RENDERER).Split('/')[0], X0 + 240, y + 31, 12.5f, 0x78FFFFFF, 1, 0, WW - 244); return y + 60;
    }
    void Field(float y, float h, string hint)
    {
        fx = X0; fy = y; fw = WW; fh = h; ui.Button(c, "text", X0, y, WW, h, null); c.Rect(X0, y, WW, h, 16, 0x30000000); c.Line(X0, y, WW, h, 16, 1.5f, Col.A(A, .7f)); if (text == "") c.Text(hint, X0 + 18, y + 30, 15, 0x70FFFFFF, 1);
        float ly = y + 30; int at = 0; bool cur = (app.Now - blink) % 1.1 < .6; app.Animate(.6);
        foreach (string l in Lines(text, WW - 36)) { if (ly < y + h - 6) { c.Text(l, X0 + 18, ly, 15, Col.White, 1); if (cur && caret >= at && caret <= at + l.Length && (caret < at + l.Length + 1)) { c.Rect(X0 + 18 + c.Measure(l.Substring(0, caret - at), 15), ly - 14, 1.6f, 18, .8f, Col.White); cur = false; } } at += l.Length + (at + l.Length < text.Length && text[at + l.Length] is '\n' or ' ' ? 1 : 0); ly += 22; }
    }
    List<string> Lines(string t, float w)   // like Note.Wrap, but every letter keeps its number: the text cursor needs it
    {
        var o = new List<string>(); int s = 0, sp = -1; for (int i = 0; i < t.Length; i++) { if (t[i] == '\n') { o.Add(t.Substring(s, i - s)); s = i + 1; sp = -1; } else { if (t[i] == ' ') sp = i; if (sp > s && c.Measure(t.Substring(s, i - s + 1), 15) > w) { o.Add(t.Substring(s, sp - s)); s = sp + 1; sp = -1; } } }
        o.Add(t.Substring(Math.Min(s, t.Length))); return o;
    }
    float TaskPage()
    {
        float y = 70 - scroll; Field(y, 48, T("Нова задача, далі Enter", "New task, then Enter")); y += 62;
        for (int i = 0; i < C.Tasks.Count; i++)
        {
            int n = i; bool on = C.Done[i]; float h = ui.Button(c, "t" + i, X0, y, WW - 52, 44, () => { C.Done[n] = !C.Done[n]; app.Save(); }); c.Rect(X0, y, WW, 44, 14, Col.A(Col.White, .06f + h * .05f));
            if (on) { c.Dot(X0 + 26, y + 22, 10, A); c.Icon(Ico.Check, X0 + 19, y + 15, 14, Col.White); } else c.Line(X0 + 16, y + 12, 20, 20, 10, 2, 0x90FFFFFF); c.Text(C.Tasks[i], X0 + 50, y + 27, 15, on ? 0x80FFFFFF : Col.White, 1, 0, WW - 110);
            float q = ui.Button(c, "td" + i, X0 + WW - 44, y + 4, 36, 36, () => { C.Tasks.RemoveAt(n); C.Done.RemoveAt(n); app.Save(); }); c.Icon(Ico.Trash, X0 + WW - 35, y + 13, 18, Col.A(Col.White, .4f + q * .6f)); y += 50;
        }
        return y;
    }
    float RemPage()
    {
        float y = 70 - scroll; Field(y, 48, T("Нове нагадування, далі Enter", "New reminder, then Enter")); y += 58;
        string t0 = Rems.Today, t1 = Rems.Plus(1), t7 = Rems.Plus(7);
        Pick("rday", T("Коли", "When"), new (string, bool, Action)[] { (T("Без дати", "No day"), remDay == "", () => remDay = ""), (T("Сьогодні", "Today"), remDay == t0, () => remDay = t0), (T("Завтра", "Tomorrow"), remDay == t1, () => remDay = t1), (T("За тиждень", "In a week"), remDay == t7, () => remDay = t7) }, ref y);
        if (remDay != "" && remDay != t0 && remDay != t1 && remDay != t7) remDay = "";   // a day picked yesterday: midnight has passed
        y += 4; bool any = false;
        foreach (Rem r in Rems.Order(C))
        {
            Rem it = r; string key = C.Rems.IndexOf(r).ToString(); any = true;
            float h = ui.Button(c, "r" + key, X0, y, WW - 52, 44, () => { it.Done = !it.Done; app.Save(); }); c.Rect(X0, y, WW, 44, 14, Col.A(Col.White, .06f + h * .05f));
            if (r.Done) { c.Dot(X0 + 26, y + 22, 10, A); c.Icon(Ico.Check, X0 + 19, y + 15, 14, Col.White); } else c.Line(X0 + 16, y + 12, 20, 20, 10, 2, 0x90FFFFFF);
            string w = Rems.When(C.En, r.D, out bool late); float ww = w == "" ? 0 : c.Measure(w, 13, 2) + 16;
            c.Text(r.T, X0 + 50, y + 27, 15, r.Done ? 0x80FFFFFF : Col.White, 1, 0, WW - 110 - ww); if (w != "") c.Text(w, X0 + WW - 56, y + 27, 13, late && !r.Done ? 0xFFFF8A80 : 0xA0FFFFFF, 2, 2);
            float q = ui.Button(c, "rd" + key, X0 + WW - 44, y + 4, 36, 36, () => { C.Rems.Remove(it); app.Save(); }); c.Icon(Ico.Trash, X0 + WW - 35, y + 13, 18, Col.A(Col.White, .4f + q * .6f)); y += 50;
        }
        if (!any) { c.Text(T("Нагадувань ще немає. Дні з нагадуваннями видно в календарі.", "No reminders yet. Days with reminders are marked in the calendar."), X0 + 2, y + 18, 13.5f, 0x90FFFFFF, 1, 0, WW); y += 40; }
        else if (C.Rems.Exists(r => r.Done)) { float h = ui.Button(c, "rclear", X0, y + 4, 200, 38, () => { C.Rems.RemoveAll(r => r.Done); app.Save(); }); c.Rect(X0, y + 4, 200, 38, 19, Col.A(Col.White, .08f + h * .12f)); c.Text(T("Прибрати зроблені", "Clear the done ones"), X0 + 100, y + 28, 13.5f, Col.White, 2, 1); y += 50; }
        return y;
    }
    float NotePage() { Field(70, PH - 70 - 28, T("Пиши тут. Текст зберігається сам.", "Write here. The text saves itself.")); return 0; }
}
