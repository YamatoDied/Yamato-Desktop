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
    public bool Moving => MathF.Abs(scroll - scrollTo) > .5f || page == "wall" && thumbs.Count < Scenes.All.Length;
    string T(string uk, string en) => C.En ? en : uk;

    public void Show(string p = null)
    {
        if (p != null) Go(p); if (View != null) { app.P.Front(View); return; }
        View m = app.Views[0]; float k = MathF.Min(m.Scale, MathF.Min(m.W / (PW + 40f), m.H / (PH + 80f)));
        View = new View { Id = "panel", W = (int)(PW * k), H = (int)(PH * k), Scale = k, Hz = m.Hz }; View.X = m.X + (m.W - View.W) / 2; View.Y = m.Y + (m.H - View.H) / 2;
        app.P.OpenPanel(View, T("Налаштування Yamato", "Yamato settings")); if (View.Dc == 0) { View = null; return; } app.Animate(1);
    }
    public void Close()
    {
        if (View == null) return; app.P.Current(View); foreach (Target t in thumbs.Values) t.Free(); thumbs.Clear(); View.Free(); app.P.Close(View); View = null; app.P.Current(app.Views[0]);
        var used = new HashSet<string>(); foreach (View v in app.Views) used.Add(app.SceneOf(v)); Scenes.Keep(used); app.Changed();
    }
    public void Test(string p) => Go(p);
    void Go(string p) { page = p; scroll = scrollTo = 0; text = p == "note" ? C.Note : ""; caret = text.Length; app.Animate(); if (View != null) View.Dirty = true; }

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
                if (page != "tasks" && page != "note" && page != "dock" && page != "rem") break;
                if (n == 8) { if (caret > 0) { int k = caret > 1 && char.IsLowSurrogate(text[caret - 1]) ? 2 : 1; caret -= k; text = text.Remove(caret, k); Typed(); } }
                else if (n == 13) { if (page == "tasks") AddTask(); else if (page == "rem") AddRem(); else if (page == "dock") { if (found.Count > 0) { desk.Shell.PinApp(found[0]); text = ""; caret = 0; } } else Put("\n"); }
                else if (n == 22) Put((app.P.Clipboard() ?? "").Replace("\r", "").Replace('\t', ' '));
                else if (n >= 32) Put(((char)n).ToString());
                break;
        }
        blink = app.Now; app.Animate(); if (View != null) View.Dirty = true;
    }
    void Put(string s) { if (page != "note") s = s.Replace('\n', ' '); if (text.Length + s.Length > 4000) return; text = text.Insert(caret, s); caret += s.Length; Typed(); }
    void Typed() { if (page == "note") { C.Note = text; app.Save(); } }
    string remDay = "";
    void AddRem() { if (text.Trim() == "" || C.Rems.Count >= 40) return; C.Rems.Insert(0, new Rem { T = text.Trim(), D = remDay }); text = ""; caret = 0; app.Save(); }
    void AddTask() { if (text.Trim() == "") return; C.Tasks.Insert(0, text.Trim()); C.Done.Insert(0, false); text = ""; caret = 0; app.Save(); }

    uint A, B;
    public void Draw(Canvas cv, Ui u)
    {
        c = cv; ui = u; (A, B) = desk.Colors(app.Views[0]); float k = MathF.Min(1, View.Dt * 16); scroll += (scrollTo - scroll) * k; if (MathF.Abs(scroll - scrollTo) <= .5f) scroll = scrollTo;
        c.Glass(-2, -2, PW + 4, PH + 4, 14, Col.A(A, .14f), Col.A(B, .12f), .66f); c.Rect(0, 0, 216, PH, 0, 0x26000000);
        c.Text("Yamato", 26, 46, 23, Col.White, 3); c.Text("Core", 26 + c.Measure("Yamato ", 23, 3), 46, 23, Col.Mix(A, Col.White, .3f), 0);
        var menu = new (string id, string ico, string n)[] { ("wall", Ico.Picture, T("Шпалери", "Wallpapers")), ("wid", Ico.Grid, T("Віджети", "Widgets")), ("look", Ico.Drop, T("Вигляд", "Look")), ("dock", Ico.Dock, T("Док і бар", "Dock and bar")), ("sys", Ico.Gear, T("Система", "System")), ("tasks", Ico.Check, T("Задачі", "Tasks")), ("rem", Ico.Bell, T("Нагадування", "Reminders")), ("note", Ico.Pen, T("Нотатка", "Note")) }; float y = 76;
        foreach (var m in menu)
        {
            string id = m.id; bool on = id == page; float h = ui.Button(c, "p" + id, 14, y, 188, 42, () => Go(id)); c.Rect(14, y, 188, 42, 14, on ? Col.A(A, .32f) : Col.A(Col.White, h * .1f));
            c.Icon(m.ico, 28, y + 11, 20, on ? Col.White : 0xB8FFFFFF); c.Text(m.n, 60, y + 27, 15, on ? Col.White : 0xD0FFFFFF, on ? 2 : 1); y += 47;
        }
        c.Dx = 216; c.Clip(0, 66, PW - 216, PH - 66); float end = page switch { "wall" => Wall(), "wid" => Wid(), "look" => Look(), "dock" => DockPage(), "sys" => SysPage(), "tasks" => TaskPage(), "rem" => RemPage(), _ => NotePage() }; maxScroll = MathF.Max(0, end + scroll - PH + 24); if (scrollTo > maxScroll) scrollTo = maxScroll;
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
        Slide("dim", T("Затемнити", "Dim"), C.Dim / 80f, C.Dim + "%", v => C.Dim = (int)(v * 80 + .5f), ref y); return y;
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
    public void Tick() { string f = picked; if (f == null) return; picked = null; C.Own = f; C.Scene = "own"; app.Save(); if (View != null) View.Dirty = true; }

    float Wid()
    {
        float y = 70 - scroll; int cols = 3; float w = (WW - 12 * (cols - 1)) / cols;
        for (int i = 0; i < Widget.All.Length; i++)
        {
            Widget g = Widget.All[i]; float x = X0 + i % cols * (w + 12), ty = y + i / cols * 84; bool on = desk.Has(g.Key); float h = ui.Button(c, "w_" + g.Key, x, ty, w, 72, () => { desk.Toggle(g.Key); View.Dirty = true; });
            c.Rect(x, ty, w, 72, 18, on ? Col.A(A, .3f + h * .1f) : Col.A(Col.White, .06f + h * .06f)); c.Text(C.En ? g.En : g.Ua, x + 16, ty + 31, 15, Col.White, 2, 0, w - 60); c.Text(on ? T("на столі", "on the desktop") : T("додати", "add"), x + 16, ty + 51, 12.5f, 0xA0FFFFFF, 1);
            c.Dot(x + w - 28, ty + 36, 13, on ? Col.White : 0x28FFFFFF); c.Icon(on ? Ico.Check : Ico.Plus, x + w - 36, ty + 28, 16, on ? 0xFF11141C : Col.White);
        }
        y += (Widget.All.Length + cols - 1) / cols * 84 + 4; c.Text(T("Перетягни віджет мишкою. Правий клік по ньому: розмір і видалення.", "Drag a widget with the mouse. Right click on it: size and remove."), X0 + 2, y + 16, 13, 0xA0FFFFFF, 1, 0, WW); y += 34;
        Switch("lock", T("Закріпити віджети", "Lock the widgets"), T("їх не можна зсунути випадково", "they cannot be moved by accident"), C.Locked, () => { C.Locked = !C.Locked; app.Save(); }, ref y); return y;
    }
    static readonly (uint a, uint b)[] pairs = { (0xFF7C5CFF, 0xFFFF4F9A), (0xFF3FA9FF, 0xFF62F0C8), (0xFFFF8A4C, 0xFFFFD166), (0xFF38D39F, 0xFFB8F171), (0xFFFF5C7A, 0xFFFFB199), (0xFF8E9BFF, 0xFFD7B8FF), (0xFF00C2D1, 0xFF6C7BFF), (0xFFE8ECF5, 0xFF9AA8C4) };
    float Look()
    {
        float y = 70 - scroll; Head(T("Кольори віджетів", "Colours of the widgets"), ref y); void P(string p) { C.Palette = p; app.Save(); }
        Pick("pal", T("Звідки колір", "Take the colour from"), new (string, bool, Action)[] { (T("Шпалери", "Wallpaper"), C.Palette == "scene", () => P("scene")), (T("Два кольори", "Two colours"), C.Palette == "two", () => P("two")), (T("Спокійне скло", "Calm glass"), C.Palette == "mono", () => P("mono")) }, ref y);
        float w = (WW - 7 * 10) / 8; for (int i = 0; i < pairs.Length; i++) { var q = pairs[i]; float x = X0 + i * (w + 10); bool on = C.Palette == "two" && C.C1 == q.a && C.C2 == q.b; float h = ui.Button(c, "c" + i, x, y, w, 46, () => { C.C1 = q.a; C.C2 = q.b; P("two"); }); c.Grad(x, y, w, 46, 14, q.a, q.b, 30); if (on || h > 0) c.Line(x - 3, y - 3, w + 6, 52, 17, 2, Col.A(Col.White, on ? 1 : h * .6f)); }
        y += 60; Switch("glow", T("Кольорове світіння скла", "Coloured glow of the glass"), "", C.Glow, () => { C.Glow = !C.Glow; app.Save(); }, ref y); Head(T("Годинник", "Clock"), ref y);
        Pick("h12", T("Формат", "Format"), new (string, bool, Action)[] { ("24", !C.H12, () => { C.H12 = false; app.Save(); }), ("12", C.H12, () => { C.H12 = true; app.Save(); }) }, ref y); Switch("sec", T("Секунди", "Seconds"), "", C.Sec, () => { C.Sec = !C.Sec; app.Save(); }, ref y); return y;
    }
    List<TApp> found = new(); bool askedApps;
    float DockPage()
    {
        float y = 70 - scroll; Shell sh = desk.Shell; TaskSys t = sh.Tasks; void S() { app.Save(); View.Dirty = true; }
        if (t == null && OperatingSystem.IsWindows()) { sh.Sync(); t = sh.Tasks; }
        if (t == null) { c.Text(T("Док і верхній бар поки є лише у Windows-версії.", "The dock and the top bar are in the Windows version only for now."), X0 + 2, y + 16, 13.5f, 0xC0FFFFFF, 1, 0, WW); return y + 40; }
        Switch("don", T("Док", "Dock"), T("програми й відкриті вікна внизу екрана, поверх вікон", "programs and open windows at the bottom, over the windows"), C.DockOn, () => { C.DockOn = !C.DockOn; S(); }, ref y);
        Switch("bon", T("Верхній бар", "Top bar"), T("меню, звук, мережа, мова, годинник з календарем", "menus, sound, network, language, the clock with a calendar"), C.BarOn, () => { C.BarOn = !C.BarOn; S(); }, ref y);
        if (C.DockOn)
        {
            Switch("dauto", T("Ховати док", "Hide the dock"), T("з'являється, коли миша біля нижнього краю", "it comes when the mouse is at the bottom edge"), C.DockAuto, () => { C.DockAuto = !C.DockAuto; S(); }, ref y);
            Switch("dwins", T("Відкриті програми в доку", "Open programs in the dock"), "", C.DockWins, () => { C.DockWins = !C.DockWins; S(); }, ref y);
            Switch("dmag", T("Збільшувати під мишею", "Grow under the mouse"), "", C.DockMag, () => { C.DockMag = !C.DockMag; S(); }, ref y);
            Slide("dsz", T("Розмір іконок", "Icon size"), (C.DockSize - 32) / 40f, C.DockSize + " px", v => C.DockSize = 32 + (int)MathF.Round(v * 20) * 2, ref y);
            Switch("dhb", T("Сховати панель завдань Windows", "Hide the Windows taskbar"), T("повернеться, коли Yamato вимкнеться", "it comes back when Yamato is turned off"), C.HideBar, () => { C.HideBar = !C.HideBar; S(); }, ref y);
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
        foreach (string s in new[] { "@add", "@hide", "@set" }) if (!sh.Pinned(s)) { string id = s; float q = ui.Button(c, "ds" + s, X0, y, WW, 40, () => { sh.PinSys(id); View.Dirty = true; }); c.Rect(X0, y, WW, 40, 13, Col.A(Col.White, .05f + q * .06f)); c.Icon(Ico.Plus, X0 + 14, y + 11, 18, 0xC0FFFFFF); c.Text(Shell.SysName(C, id), X0 + 42, y + 25, 14, 0xD0FFFFFF, 1); y += 46; }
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
    float SysPage()
    {
        float y = 70 - scroll; void F(int n) { C.Fps = n; app.Save(); }
        Pick("lang", T("Мова", "Language"), new (string, bool, Action)[] { ("Українська", !C.En, () => { C.En = false; app.Save(); }), ("English", C.En, () => { C.En = true; app.Save(); }) }, ref y);
        Pick("fps", T("Плавність шпалер", "Smoothness"), new (string, bool, Action)[] { ("30", C.Fps == 30, () => F(30)), ("60", C.Fps == 60, () => F(60)), ("120", C.Fps == 120, () => F(120)), (T("Як екран", "As the screen"), C.Fps == 240, () => F(240)) }, ref y);
        Switch("eco", T("Економія на батареї", "Save the battery"), T("30 кадрів і без музики, коли ноутбук не заряджається", "30 frames and no music while the laptop is not charging"), C.Eco, () => { C.Eco = !C.Eco; app.Save(); }, ref y);
        Switch("mus", T("Шпалери чують музику", "The wallpaper hears the music"), T("лише те, що грає в колонках, не мікрофон", "only what the speakers play, not the microphone"), C.Music, () => { C.Music = !C.Music; app.Save(); }, ref y);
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
