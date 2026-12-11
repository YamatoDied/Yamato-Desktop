using System;
using System.Collections.Generic;
using System.Threading;

namespace Yamato;

/// <summary>The settings & onboarding window (`940x640 dp`, Yamato Graphite L2).</summary>
sealed partial class Panel
{
    readonly App app; readonly Desk desk; readonly Config C; public View View; string page = "home"; public const int PW = 940, PH = 640; float scroll, scrollTo, maxScroll; Ui ui; Canvas c;
    readonly Dictionary<string, Target> thumbs = new(); string text = ""; int caret; double blink;
    public Panel(App a, Desk d) { app = a; desk = d; C = a.C; }
    public bool Moving => (page == "onboard" && onbStep == 2 && Array.Exists(onbWalls, k => !thumbs.ContainsKey(k))) || (page != "onboard" && (MathF.Abs(scroll - scrollTo) > .5f || page == "wall" && thumbs.Count < Scenes.All.Length + Scenes.UserDefs.Count || page == "prof" && thumbWant));
    string sel = ""; bool sure, resetSure, thumbWant;
    readonly List<string> wallFiles = new();
    volatile List<GeoCity> wxCities = new(); volatile bool wxSearching; string wxErr = ""; int wxReq;
    string searchText = ""; int searchCaret, searchSel; bool searchFocus;
    string highlightKey = "", diagSaved = ""; double highlightUntil; bool scrolledToHit;
    public string Page => page;
    string T(string uk, string en) => C.En ? en : uk;

    public void Show(string p = null)
    {
        if (p == "onboard") StartOnboarding(false);
        else if (p != null) Go(p);
        if (View != null) { app.P.Front(View); return; }
        View m = app.Views[0]; float k = MathF.Min(m.Scale, MathF.Min(m.W / (PW + 40f), m.H / (PH + 80f)));
        View = new View { Id = "panel", W = (int)(PW * k), H = (int)(PH * k), Scale = k, Hz = m.Hz }; View.X = m.X + (m.W - View.W) / 2; View.Y = m.Y + (m.H - View.H) / 2;
        string title = page == "onboard" ? T("Ласкаво просимо до Yamato", "Welcome to Yamato") : T("Налаштування Yamato", "Yamato settings");
        app.P.OpenPanel(View, title); if (View.Dc == 0) { View = null; return; } app.Animate(1); desk.Prof.Watch = page == "prof";
    }
    public void Close()
    {
        if (View == null) return; desk.Prof.Watch = false; app.P.Current(View); foreach (Target t in thumbs.Values) t.Free(); thumbs.Clear(); FreeOwnThumbs(); View.Free(); app.P.Close(View); View = null; app.P.Current(app.Views[0]);
        var used = new HashSet<string>(); foreach (View v in app.Views) used.Add(app.SceneOf(v)); Scenes.Keep(used); app.Changed();
    }
    public void Test(string p, string open = "")
    {
        if (p == "onboard") { StartOnboarding(false); onbStep = open == "2" ? 2 : 1; return; }
        if (p == "search") { Go("home"); searchFocus = true; searchText = open ?? ""; searchCaret = searchText.Length; searchSel = 0; return; }
        Go(p); if (desk.Prof.Find(open) is Prof f) { sel = f.Id; text = f.Name; caret = text.Length; }
    }
    string widSel = "";   // "wid:key": the page of the widgets opens with this widget picked (two clicks on it on the desktop)
    void Go(string p)
    {
        widSel = p.StartsWith("wid:") ? p.Substring(4) : ""; if (widSel != "") p = "wid";
        if (p == "dock") p = "ctrl";
        page = p; scroll = scrollTo = 0; scrolledToHit = false; text = p == "note" ? C.Note : ""; caret = text.Length; sel = ""; sure = false; resetSure = false; searchText = ""; searchCaret = 0; searchSel = 0; searchFocus = false; wxCities = new(); wxErr = ""; wxSearching = false; diagSaved = ""; desk.Prof.Watch = p == "prof" && View != null; app.Animate(); if (View != null) View.Dirty = true;
        if (p == "wall") { wallFiles.Clear(); wallFiles.AddRange(Scenes.UserWallpapers(Scenes.WallpapersDir(app.P.DataDir))); }
        if (p == "prof") desk.Shell.Tasks?.Ask("wins");
    }

    public void Input(Ui u, Ev e, float x, float y, int n)
    {
        switch (e)
        {
            case Ev.Move: if (u.Move(x, y)) { app.P.Cursor(u.Hot is "" or "text" or "psearch" ? 0 : 1); View.Dirty = true; app.Animate(); } return;
            case Ev.Down:
                int z = u.At(x, y);
                string zid = z >= 0 ? u.Zones[z].Id : "";
                if (zid == "psearch") { searchFocus = true; searchCaret = searchText.Length; }
                else if (zid != "psclr") searchFocus = false;
                u.Press(x, y); break;
            case Ev.Up: u.Release(x, y); break;
            case Ev.Wheel: scrollTo = Math.Clamp(scrollTo - n * 90, 0, maxScroll); break;
            case Ev.Leave: u.Leave(); break;
            case Ev.Key:
                if (n == 6)
                {
                    if (searchText != "" || searchFocus) { searchText = ""; searchCaret = 0; searchSel = 0; searchFocus = false; break; }
                    if (page == "onboard") { SkipOnboarding(); return; }
                    Close(); return;
                }
                if (searchFocus)
                {
                    var hits = SearchSettings(searchText);
                    if (n == 7) searchSel = Math.Max(0, searchSel - 1);
                    else if (n == 8) searchSel = Math.Clamp(searchSel + 1, 0, Math.Max(0, hits.Count - 1));
                    else if (n == 1) searchCaret = Math.Max(0, searchCaret - 1);
                    else if (n == 2) searchCaret = Math.Min(searchText.Length, searchCaret + 1);
                    else if (n == 3) searchCaret = 0;
                    else if (n == 4) searchCaret = searchText.Length;
                    else if (n == 5 && searchCaret < searchText.Length) { searchText = searchText.Remove(searchCaret, 1); searchSel = 0; }
                    break;
                }
                if (n == 1) caret = Math.Max(0, caret - 1); if (n == 2) caret = Math.Min(text.Length, caret + 1); if (n == 3) caret = 0; if (n == 4) caret = text.Length;
                if (n == 5 && caret < text.Length) { text = text.Remove(caret, 1); Typed(); } break;
            case Ev.Char:
                if (searchFocus)
                {
                    if (n == 8) { if (searchCaret > 0) { searchCaret--; searchText = searchText.Remove(searchCaret, 1); searchSel = 0; } }
                    else if (n == 13) { var hits = SearchSettings(searchText); if (hits.Count > 0) ActivateSearchHit(hits[Math.Clamp(searchSel, 0, hits.Count - 1)]); }
                    else if (n == 22) PutSearch((app.P.Clipboard() ?? "").Replace("\r", "").Replace('\n', ' ').Replace('\t', ' '));
                    else if (n >= 32) PutSearch(((char)n).ToString());
                    break;
                }
                if (page != "tasks" && page != "note" && page != "ctrl" && page != "rem" && !(page == "prof" && sel != "") && !(page == "wid" && widSel == "wx") && !(page == "onboard" && onbStep == 2)) break;
                if (n == 8) { if (caret > 0) { int k = caret > 1 && char.IsLowSurrogate(text[caret - 1]) ? 2 : 1; caret -= k; text = text.Remove(caret, k); Typed(); } }
                else if (n == 13) { if (page == "tasks") AddTask(); else if (page == "rem") AddRem(); else if (page == "prof") sel = ""; else if (page == "wid" && widSel == "wx" || page == "onboard" && onbStep == 2) SearchCity(); else Put("\n"); }
                else if (n == 22) Put((app.P.Clipboard() ?? "").Replace("\r", "").Replace('\t', ' '));
                else if (n >= 32) Put(((char)n).ToString());
                break;
        }
        blink = app.Now; app.Animate(); if (View != null) View.Dirty = true;
    }
    void PutSearch(string s) { if (searchText.Length + s.Length > 80) return; searchText = searchText.Insert(searchCaret, s); searchCaret += s.Length; searchSel = 0; }
    void Put(string s) { if (page != "note") s = s.Replace('\n', ' '); if (text.Length + s.Length > 4000) return; text = text.Insert(caret, s); caret += s.Length; Typed(); }
    void Typed() { if (page == "note") { C.Note = text; app.Save(); } if (page == "prof" && desk.Prof.Find(sel) is Prof p && text.Trim() != "") { p.Name = text.Trim(); app.Save(); } }
    string remDay = "";
    void AddRem() { if (text.Trim() == "" || C.Rems.Count >= 40) return; C.Rems.Insert(0, new Rem { T = text.Trim(), D = remDay }); text = ""; caret = 0; app.Save(); }
    void AddTask() { if (text.Trim() == "") return; C.Tasks.Insert(0, text.Trim()); C.Done.Insert(0, false); text = ""; caret = 0; app.Save(); }

    uint A, B;
    public void Draw(Canvas cv, Ui u)
    {
        c = cv; ui = u; Pv.Begin(); (A, B) = desk.Colors(app.Views[0]);
        if (page == "onboard") { DrawOnboarding(); return; }
        float k = C.ReducedMotion ? 1 : MathF.Min(1, View.Dt * 16); scroll += (scrollTo - scroll) * k; if (MathF.Abs(scroll - scrollTo) <= .5f) scroll = scrollTo;
        c.Rect(0, 0, PW, PH, Theme.RadiusPanel, Theme.BgBase); c.Line(0, 0, PW, PH, Theme.RadiusPanel, 1, Theme.BorderHairline);
        c.Rect(0, 0, 216, PH, 0, Theme.BgVoid); c.Rect(215, 0, 1, PH, 0, Theme.BorderSubtle);
        c.Text("Yamato", 24, 44, Theme.TypeTitleLg.Size, Theme.InkPrimary, 3); c.Text("2.1", 24 + c.Measure("Yamato ", Theme.TypeTitleLg.Size, 3), 44, 16, Theme.AccentCyan, 2);

        var menu = new (string id, string ico, string n)[]
        {
            ("home", Ico.Screen, T("Головна", "Home")),
            ("wall", Ico.Picture, T("Шпалери", "Wallpapers")),
            ("wid", Ico.Grid, T("Віджети", "Widgets")),
            ("look", Ico.Drop, T("Вигляд", "Appearance")),
            ("prof", Ico.User, T("Профілі", "Profiles")),
            ("ctrl", Ico.Sliders, T("Керування і панелі", "Controls & panels")),
            ("sys", Ico.Gear, T("Система", "System")),
        };   // 2.1: tasks, reminders and the note are desktop content, not settings: they live in their widgets and open from the Command Palette

        float y = 68;
        for (int i = 0; i < menu.Length; i++)
        {
            var m = menu[i];
            if (m.id == "tasks") { y += 6; c.Text(T("МОЇ ЗАПИСИ", "MY NOTES"), 24, y + 16, Theme.TypeMicro.Size, Theme.InkMuted, Theme.TypeMicro.Weight, 0, 170, Theme.TypeMicro.TrackPx); y += 26; }
            string id = m.id; bool on = (id == page || id == "look" && (page is "clock" or "viz")) && searchText.Trim() == "";
            float h = ui.Button(c, "p" + id, 14, y, 188, 36, () => { searchText = ""; searchCaret = 0; searchFocus = false; Go(id); });
            c.Rect(14, y, 188, 36, Theme.RadiusCard, on ? Theme.AccentCyanSoft : Col.A(Theme.BgSurfaceHover, h));
            if (on) c.Rect(14, y + 8, 3, 20, 1.5f, Theme.AccentCyan);
            c.Icon(m.ico, 26, y + 9, 18, on ? Theme.AccentCyan : Col.Mix(Theme.InkMuted, Theme.InkSecondary, h));
            c.Text(m.n, 54, y + 23, 13.5f, on ? Theme.InkPrimary : Col.Mix(Theme.InkSecondary, Theme.InkPrimary, h), on ? 2 : 1, 0, 140); y += 40;
        }
        string verText = app.SafeMode ? "Safe Mode" : "v6 · " + (C.LiteGlass ? "Lite" : "Graphite");
        c.Rect(14, PH - 42, 188, 28, 7, app.SafeMode ? Col.A(Theme.StatusWarn, .16f) : Theme.BgSurfaceCard);
        c.Text(verText, 108, PH - 24, 11.5f, app.SafeMode ? Theme.StatusWarn : Theme.InkMuted, app.SafeMode ? 2 : 1, 1, 172);

        // Content viewport
        c.Dx = 216; c.Clip(0, 66, PW - 216, PH - 66);
        float end;
        if (searchText.Trim() != "") end = SearchResultsPage();
        else end = page switch
        {
            "home" => HomePage(),
            "wall" => Wall(),
            "wid" => Wid(),
            "clock" => ClockPage(),
            "look" => Look(),
            "prof" => ProfPage(),
            "ctrl" => ControlsPage(),
            "sys" => SysPage(),
            "viz" => VizPage(),
            "tasks" => TaskPage(),
            "rem" => RemPage(),
            _ => NotePage()
        };
        maxScroll = MathF.Max(0, end + scroll - PH + 24); if (scrollTo > maxScroll) scrollTo = maxScroll;
        c.NoClip(); c.Dx = 0;

        // Top Content Header (title + inline search + Simple/Expert toggle + Close)
        string title = searchText.Trim() != "" ? T("Пошук", "Search") : page switch { "clock" => T("Годинник", "Clock"), "viz" => T("Звук і спектр", "Sound & visuals"), _ => Array.Find(menu, m => m.id == page).n ?? "Yamato" };
        c.Text(title, 244, 44, Theme.TypeTitleLg.Size, Theme.InkPrimary, Theme.TypeTitleLg.Weight, 0, 228);
        DrawSearchBox(480, 16, 210, 34);
        DrawModeToggle(700, 16, 178, 34);

        float q = ui.Button(c, "close", PW - 52, 16, 34, 34, Close); c.Dot(PW - 35, 33, 17, Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, q)); c.Icon(Ico.Close, PW - 44, 24, 18, Theme.InkPrimary);
    }

    void DrawSearchBox(float sx, float sy, float sw, float sh)
    {
        float hv = ui.Button(c, "psearch", sx, sy, sw, sh, () => { searchFocus = true; searchCaret = searchText.Length; });
        c.Rect(sx, sy, sw, sh, Theme.RadiusCard, Theme.BgElevated);
        c.Line(sx, sy, sw, sh, Theme.RadiusCard, searchFocus ? 1.3f : 1, searchFocus ? Theme.BorderFocus : Col.A(Theme.BorderHairline, .8f + hv * .4f));
        c.Icon(Ico.Search, sx + 10, sy + 9, 16, searchFocus ? Theme.AccentCyan : Theme.InkMuted);
        bool hasText = searchText != "";
        float maxW = sw - (hasText ? 62 : 42);
        if (!hasText)
        {
            c.Text(T("Пошук налаштувань…", "Search settings…"), sx + 32, sy + 22, 12.5f, Theme.InkMuted, 1, 0, maxW);
            if (searchFocus && (app.Now - blink) % 1.1 < .6) { c.Rect(sx + 32, sy + 9, 1.5f, 16, .75f, Theme.AccentCyan); app.Animate(.6); }
        }
        else
        {
            float tw = c.Text(searchText, sx + 32, sy + 22, 12.5f, Theme.InkPrimary, 1, 0, maxW);
            if (searchFocus && (app.Now - blink) % 1.1 < .6) { c.Rect(sx + 32 + MathF.Min(tw, maxW), sy + 9, 1.5f, 16, .75f, Theme.AccentCyan); app.Animate(.6); }
            float chv = ui.Button(c, "psclr", sx + sw - 26, sy + 5, 22, 24, () => { searchText = ""; searchCaret = 0; searchSel = 0; searchFocus = true; });
            if (chv > 0) c.Rect(sx + sw - 26, sy + 5, 22, 24, 6, Theme.BgSurfaceHover);
            c.Icon(Ico.Close, sx + sw - 22, sy + 10, 14, Theme.InkSecondary);
        }
    }

    void DrawModeToggle(float tx, float ty, float tw, float th)
    {
        c.Rect(tx, ty, tw, th, Theme.RadiusCard, Theme.BgElevated);
        c.Line(tx, ty, tw, th, Theme.RadiusCard, 1, Theme.BorderHairline);
        float hw = (tw - 6) / 2;
        DrawModeTab("pmode0", tx + 3, ty + 3, hw, th - 6, T("Простий", "Simple"), C.SimpleMode, () => { C.SimpleMode = true; app.Save(); });
        DrawModeTab("pmode1", tx + 3 + hw, ty + 3, hw, th - 6, T("Експерт", "Expert"), !C.SimpleMode, () => { C.SimpleMode = false; app.Save(); });
    }

    void DrawModeTab(string id, float x, float y, float w, float h, string label, bool on, Action click)
    {
        float hv = ui.Button(c, id, x, y, w, h, click);
        if (on) c.Rect(x, y, w, h, 6, Theme.AccentCyan);
        else if (hv > 0) c.Rect(x, y, w, h, 6, Theme.BgSurfaceHover);
        c.Text(label, x + w / 2, y + 19, 12, on ? Theme.InkOnAccent : Theme.InkSecondary, on ? 2 : 1, 1, w - 8);
    }

    public readonly record struct SearchHit(string Page, string Key, string Title, string Sub, bool Expert, int Rank);
    readonly record struct SearchEntry(string Page, string Key, string Ua, string En, string SubUa, string SubEn, string Keys, bool Expert);
    static readonly SearchEntry[] SearchCatalog =
    {
        new("home", "lite", "Легке скло (Lite Glass)", "Lite Glass mode", "Головна · графіка", "Home · graphics", "lite glass blur gpu слабкий ноутбук без розмиття", false),
        new("home", "rmot", "Зменшення руху (Reduced Motion)", "Reduced Motion", "Головна · анімації", "Home · animations", "reduced motion animation анімація рух плавність", false),
        new("home", "auto", "Запускати разом із Windows", "Start with Windows", "Головна · автозапуск", "Home · autostart", "autostart автозапуск windows boot старт", false),
        new("home", "onb", "Майстер знайомства (Onboarding)", "Run onboarding", "Головна · старт", "Home · setup", "onboarding welcome знайомство старт пресет", false),
        new("home", "rst", "Скинути налаштування", "Reset to defaults", "Головна · відновлення", "Home · recovery", "reset defaults скинути заводські", false),
        new("wall", "sp", "Живі шпалери й швидкість сцени", "Live wallpapers & scene speed", "Шпалери · сцена", "Wallpapers · scene", "wallpaper scene шпалери фон відео швидкість яскравість dim", false),
        new("wall", "dim", "Затемнення фону", "Wallpaper dim", "Шпалери", "Wallpapers", "dim brightness contrast затемнення яскравість", false),
        new("wid", "clean", "Чистий стіл (сховати віджети)", "Clean desktop (hide widgets)", "Віджети", "Widgets", "clean hide widgets чистий стіл сховати віджети", false),
        new("wid", "wedit", "Режим редагування столу", "Edit desktop mode", "Віджети · сітка", "Widgets · grid", "edit mode move resize редагувати перетягування", false),
        new("wid", "lock", "Закріпити віджети", "Lock widgets", "Віджети", "Widgets", "lock закріпити замок", false),
        new("wid:wx", "wxip", "Місто погоди та IP-геолокація", "Weather city & IP geolocation", "Віджети · погода", "Widgets · weather", "weather city location ip geo погода місто геолокація", false),
        new("look", "st", "Стиль віджетів (Yamato Graphite / пресети)", "Widget style (Yamato Graphite / presets)", "Вигляд", "Appearance", "style graphite ios pixel nothing тема вигляд", false),
        new("look", "pal", "Кольори й акценти віджетів", "Widget colours & accents", "Вигляд", "Appearance", "palette color two mono кольори палітра акцент", false),
        new("look", "zoom", "Масштаб віджетів", "Widget zoom size", "Вигляд", "Appearance", "zoom size масштаб розмір віджетів", false),
        new("look", "glow", "Кольорове світіння скла", "Coloured glass glow", "Вигляд · Експерт", "Appearance · Expert", "glow світіння скло", true),
        new("look", "titles", "Назви під віджетами", "Titles under widgets", "Вигляд · Експерт", "Appearance · Expert", "titles назви підписи", true),
        new("clock", "h12", "Формат годинника і секунди", "Clock look, 12/24h & seconds", "Вигляд · годинник", "Appearance · clock", "clock годинник 12 24 seconds секунди вигляд часу", false),
        new("viz", "viz", "Спектр звуку й реакція шпалер", "Audio spectrum & music reaction", "Вигляд · звук", "Appearance · visuals", "spectrum equalizer bars sound music спектр візуалізація звук", false),
        new("viz", "vizn", "Тонке налаштування смужок FFT", "FFT bar count, gain & opacity", "Вигляд · Експерт", "Appearance · Expert", "fft gain sensitivity opacity bars смужки чутливість прозорість", true),
        new("prof", "pnew", "Контекстні профілі й автоперемикання", "Contextual profiles & auto rules", "Профілі", "Profiles", "profile game auto duplicate профілі ігри робота автоперемикання", false),
        new("ctrl", "palhk", "Гаряча клавіша Command Palette (Ctrl+Alt+Y)", "Command Palette hotkey (Ctrl+Alt+Y)", "Керування і панелі", "Controls & panels", "ctrl+alt+y palette hotkey палітра пошук комбінація", false),
        new("ctrl", "qphk", "Гаряча клавіша Quick Panel і трей", "Quick Panel hotkey & tray", "Керування і панелі", "Controls & panels", "quick panel control center швидка панель трей", false),
        new("ctrl", "corner", "Кутовий тригер Quick Panel", "Bottom-right corner trigger", "Керування і панелі", "Controls & panels", "corner trigger кут тригер", false),
        new("ctrl", "altsp", "Opt-in Alt+Space для пошуку", "Opt-in Alt+Space search", "Керування · Експерт", "Controls · Expert", "alt+space opt-in пошук", true),
        new("ctrl", "wink", "Перехоплення клавіші Win (Пуск)", "Intercept Windows key (opt-in)", "Керування · Експерт", "Controls · Expert", "win key start menu пуск клавіша він", true),
        new("sys", "lang", "Мова інтерфейсу (Українська / English)", "Interface language", "Система", "System", "language uk en мова українська english", false),
        new("sys", "diag", "Зберегти діагностику (без приватних даних)", "Export privacy-safe diagnostics", "Система", "System", "diag crash log report діагностика звіт збій", false),
        new("sys", "fps", "Ліміт кадрів (FPS) і батарея", "Frame rate limit (FPS) & eco mode", "Система · Експерт", "System · Expert", "fps 30 60 120 240 eco battery кадри батарея", true),
        new("sys", "sync", "Мультимоніторність (спільна/окрема сцена)", "Multi-monitor scene sync", "Система · Експерт", "System · Expert", "monitor multi sync монітор кілька екранів", true),
        new("tasks", "tasks", "Список задач (Todo)", "Tasks checklist", "Мої записи", "My notes", "tasks todo задачі справи", false),
        new("rem", "rem", "Нагадування", "Reminders", "Мої записи", "My notes", "reminders нагадування календар", false),
        new("note", "note", "Нотатка робочого столу", "Desktop note", "Мої записи", "My notes", "note нотатка текст", false),
    };

    public List<SearchHit> SearchSettings(string raw)
    {
        string q = (raw ?? "").Trim();
        var list = new List<SearchHit>();
        if (q == "") return list;
        foreach (SearchEntry e in SearchCatalog)
        {
            string t = C.En ? e.En : e.Ua;
            string alt = C.En ? e.Ua : e.En;
            int rank = 99;
            if (Shell.Fits(t, q, out int r1)) rank = Math.Min(rank, r1);
            if (Shell.Fits(alt, q, out int r2)) rank = Math.Min(rank, r2 + 1);
            if (Shell.Fits(e.Keys, q, out int r3)) rank = Math.Min(rank, r3 + 2);
            if (rank < 99) list.Add(new SearchHit(e.Page, e.Key, t, T(e.SubUa, e.SubEn), e.Expert, rank));
        }
        list.Sort((a, b) => a.Rank != b.Rank ? a.Rank - b.Rank : string.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase));
        if (list.Count > 8) list.RemoveRange(8, list.Count - 8);
        return list;
    }

    void ActivateSearchHit(SearchHit h)
    {
        if (h.Expert && C.SimpleMode) C.SimpleMode = false;
        searchText = ""; searchCaret = 0; searchSel = 0; searchFocus = false;
        highlightKey = h.Key; highlightUntil = app.Now + 3.5; scrolledToHit = false;
        Go(h.Page);
    }

    float SearchResultsPage()
    {
        float y = 76 - scroll;
        var hits = SearchSettings(searchText);
        c.Text(T("РЕЗУЛЬТАТИ ПОШУКУ", "SEARCH RESULTS"), X0, y + 14, Theme.TypeMicro.Size, Theme.InkMuted, Theme.TypeMicro.Weight, 0, WW, Theme.TypeMicro.TrackPx);
        y += 28;
        if (hits.Count == 0)
        {
            c.Rect(X0, y, WW, 120, Theme.RadiusRow, Theme.BgElevated);
            Theme.EmptyState(c, ui, "ps_empty", X0, y, WW, 120, 1, Ico.Search, T("Нічого не знайдено. Спробуйте «шпалери», «lite», «ctrl+alt+y» або «погода»", "No matching settings. Try 'wallpaper', 'lite', 'ctrl+alt+y', or 'weather'"));
            return y + 128;
        }
        searchSel = Math.Clamp(searchSel, 0, hits.Count - 1);
        for (int i = 0; i < hits.Count; i++)
        {
            SearchHit hit = hits[i];
            Theme.Row(c, ui, "pshit" + i, X0, y, WW, 48, hit.Title, hit.Sub, Ico.Search, () => ActivateSearchHit(hit), selected: i == searchSel, rightText: hit.Expert ? T("Експерт", "Expert") : T("Відкрити →", "Open →"));
            y += 54;
        }
        return y;
    }

    const float X0 = 28, WW = PW - 216 - 56;
    void HighlightIf(string id, float y0, float h)
    {
        if (highlightKey != id || app.Now > highlightUntil) return;
        if (!scrolledToHit)
        {
            scrolledToHit = true;
            if (y0 < 84 || y0 + h > PH - 24)
            {
                scrollTo = Math.Max(0, scroll + y0 - 130);
                if (View != null) View.Dirty = true;
            }
        }
        c.Line(X0 - 3, y0 - 2, WW + 6, h + 4, Theme.RadiusRow + 2, 1.8f, Theme.BorderFocus);
    }
    void Head(string s, ref float y) => Theme.Head(c, s, X0, ref y);
    void Switch(string id, string n, string note, bool on, Action f, ref float y) { float y0 = y; Theme.Switch(c, ui, id, X0, y, WW, n, note, on, f, ref y); HighlightIf(id, y0, y - y0 - 8); }
    void Pick(string id, string n, (string n, bool on, Action f)[] l, ref float y) { float y0 = y; Theme.Pick(c, ui, id, X0, y, WW, n, l, ref y); HighlightIf(id, y0, y - y0 - 8); }
    void Slide(string id, string n, float v, string t, Action<float> set, ref float y) { float y0 = y; Theme.Slide(c, ui, id, X0, y, WW, n, v, t, set, () => { app.Save(); View.Dirty = true; }, ref y, A, B); HighlightIf(id, y0, y - y0 - 8); }

    void AppearanceTabs(ref float y)
    {
        var tabs = new (string id, string label)[]
        {
            ("look", T("Стиль і кольори", "Style & colours")),
            ("clock", T("Годинник", "Clock")),
            ("viz", T("Звук і спектр", "Sound & visuals")),
        };
        float x = X0;
        for (int i = 0; i < tabs.Length; i++)
        {
            string pid = tabs[i].id;
            x += Chip("atab_" + pid, tabs[i].label, null, x, y, page == pid, () => Go(pid)) + 8;
        }
        y += 44;
    }

    float Wall()
    {
        float y = 70 - scroll; int cols = 4; float tw = (WW - 12 * (cols - 1)) / cols, th = tw * .5625f; bool made = false;
        string wallDir = Scenes.WallpapersDir(app.P.DataDir);
        // Folder bar for user wallpapers (.png/.jpg/.mp4/.glsl)
        c.Rect(X0, y, WW, 56, Theme.RadiusRow, Theme.BgElevated);
        c.Line(X0, y, WW, 56, Theme.RadiusRow, 1f, Theme.BorderHairline);
        c.Icon(Ico.Folder, X0 + 14, y + 19, 18, Theme.AccentCyan);
        c.Text(T("Папка шпалер: …\\YamatoDesktop\\wallpapers", "Wallpapers folder: …\\YamatoDesktop\\wallpapers"), X0 + 40, y + 23, 13.5f, Theme.InkPrimary, 2, 0, WW - 360);
        c.Text(T("Покладіть фото, відео чи .glsl сюди", "Drop photos, videos, or .glsl here"), X0 + 40, y + 42, 11.5f, Theme.InkMuted, 1, 0, WW - 360);
        string oLbl = T("Відкрити", "Open"), pLbl = T("Обрати…", "Browse…"), rLbl = T("Оновити", "Refresh");
        float rw = c.Measure(rLbl, 13, 2) + 28, pwBtn = c.Measure(pLbl, 13, 2) + 28, owBtn = c.Measure(oLbl, 13, 2) + 44;
        Chip("wdir_ref", rLbl, null, X0 + WW - rw - 10, y + 12, false, () =>
        {
            Scenes.EnsureWallpapersDir(app.P.DataDir);
            Scenes.LoadUserScenes(wallDir);
            wallFiles.Clear(); wallFiles.AddRange(Scenes.UserWallpapers(wallDir));
            thumbs.Clear(); FreeOwnThumbs();
            if (View != null) View.Dirty = true;
        });
        Chip("wdir_pick", pLbl, null, X0 + WW - rw - pwBtn - 18, y + 12, false, PickOwn);
        Chip("wdir_open", oLbl, Ico.Folder, X0 + WW - rw - pwBtn - owBtn - 26, y + 12, false, () => { Scenes.EnsureWallpapersDir(app.P.DataDir); app.P.OpenUrl(wallDir); });
        y += 66;

        int uCount = Scenes.UserDefs.Count + wallFiles.Count;
        if (uCount > 0)
        {
            Head(T("МОЇ ШПАЛЕРИ З ПАПКИ", "MY WALLPAPERS FOLDER"), ref y);
            for (int uiIdx = 0; uiIdx < uCount; uiIdx++)
            {
                float x = X0 + uiIdx % cols * (tw + 12), ty = y + uiIdx / cols * (th + 36);
                if (uiIdx < Scenes.UserDefs.Count)
                {
                    var ud = Scenes.UserDefs[uiIdx]; bool on = C.Scene == ud.Key && C.Own == "";
                    float h = ui.Button(c, "us_" + uiIdx, x, ty, tw, th + 26, () => { C.Own = ""; C.Scene = ud.Key; app.Save(); });
                    if (thumbs.TryGetValue(ud.Key, out Target ut)) c.Image(ut.Tex, x, ty, tw, th, Theme.RadiusCard, 0, 1, 1, 0);
                    else { c.Rect(x, ty, tw, th, Theme.RadiusCard, Theme.BgElevated); if (!made) { made = true; Thumb(ud); } }
                    c.Rect(x + 8, ty + 8, 42, 18, 5, 0xBF0A0E16u);
                    c.Text("GLSL", x + 29, ty + 20.5f, 10, Theme.AccentCyan, 3, 1, 38);
                    if (on) c.Line(x - 2, ty - 2, tw + 4, th + 4, Theme.RadiusCard + 2, 2f, Theme.AccentCyan); else if (h > 0) c.Line(x, ty, tw, th, Theme.RadiusCard, 1.5f, Col.A(Theme.BorderHairline, .6f + h));
                    c.Text(C.En ? ud.En : ud.Ua, x + tw / 2, ty + th + 18, 12.5f, on ? Theme.InkPrimary : Theme.InkSecondary, on ? 2 : 1, 1, tw);
                }
                else
                {
                    string path = wallFiles[uiIdx - Scenes.UserDefs.Count];
                    string name = System.IO.Path.GetFileNameWithoutExtension(path);
                    string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
                    bool isVid = ext is ".mp4" or ".mkv" or ".webm" or ".mov" or ".avi" or ".wmv";
                    bool on = C.Scene == "own" && string.Equals(C.Own, path, StringComparison.OrdinalIgnoreCase);
                    float h = ui.Button(c, "uf_" + uiIdx, x, ty, tw, th + 26, () => { C.Own = path; C.Scene = "own"; app.Save(); });
                    if (OwnThumb(path, isVid, out uint otx, out int ow, out int oh))
                    {   // a real preview (photo: decoded once at thumbnail size; video: its first frame), cropped to fill the 16:9 tile
                        float ta = tw / th, ia = ow / (float)Math.Max(1, oh), u0 = 0, u1 = 1, v0 = 0, v1 = 1;
                        if (ia > ta) { float k = ta / ia; u0 = (1 - k) / 2; u1 = u0 + k; } else { float k = ia / ta; v0 = (1 - k) / 2; v1 = v0 + k; }
                        c.Image(otx, x, ty, tw, th, Theme.RadiusCard, u0, v0, u1, v1);
                        if (isVid) c.Icon(Ico.Play, x + tw / 2 - 12, ty + th / 2 - 12, 24, 0xE6FFFFFF);
                    }
                    else
                    {   // still decoding (or it cannot be read): the tile says so honestly
                        c.Grad(x, ty, tw, th, Theme.RadiusCard, isVid ? 0x448B5CF6u : 0x4422D3EEu, 0x3310151Fu, 45);
                        c.Icon(isVid ? Ico.Play : Ico.Picture, x + tw / 2 - 14, ty + th / 2 - 14, 28, on ? Theme.AccentCyan : Theme.InkPrimary);
                    }
                    c.Rect(x + 8, ty + 8, 46, 18, 5, 0xBF0A0E16u);
                    c.Text(isVid ? T("ВІДЕО", "VIDEO") : T("ФОТО", "PHOTO"), x + 31, ty + 20.5f, 10, Theme.InkPrimary, 2, 1, 42);
                    if (on) c.Line(x - 2, ty - 2, tw + 4, th + 4, Theme.RadiusCard + 2, 2f, Theme.AccentCyan); else if (h > 0) c.Line(x, ty, tw, th, Theme.RadiusCard, 1.5f, Col.A(Theme.BorderHairline, .6f + h));
                    c.Text(name, x + tw / 2, ty + th + 18, 12.5f, on ? Theme.InkPrimary : Theme.InkSecondary, on ? 2 : 1, 1, tw);
                }
            }
            y += ((uCount + cols - 1) / cols) * (th + 36) + 8;
        }

        Head(T("ЖИВІ GPU-СЦЕНИ (21)", "BUILT-IN GPU SCENES (21)"), ref y);
        for (int i = 0; i <= Scenes.All.Length; i++)
        {
            float x = X0 + i % cols * (tw + 12), ty = y + i / cols * (th + 36); bool own = i == 0; var d = own ? null : Scenes.All[i - 1]; bool on = own ? C.Scene == "own" : C.Scene == d.Key && C.Own == ""; float h = ui.Button(c, "s" + i, x, ty, tw, th + 26, () => { if (own) PickOwn(); else { C.Own = ""; C.Scene = d.Key; app.Save(); } });
            if (own) { c.Grad(x, ty, tw, th, Theme.RadiusCard, Col.A(Theme.AccentCyan, .42f), Col.A(Theme.AccentViolet, .42f), 45); c.Icon(Ico.Plus, x + tw / 2 - 15, ty + th / 2 - 15, 30, Theme.InkPrimary); }
            else if (thumbs.TryGetValue(d.Key, out Target t)) c.Image(t.Tex, x, ty, tw, th, Theme.RadiusCard, 0, 1, 1, 0);
            else { c.Rect(x, ty, tw, th, Theme.RadiusCard, Theme.BgElevated); if (!made) { made = true; Thumb(d); } }
            if (on) c.Line(x - 2, ty - 2, tw + 4, th + 4, Theme.RadiusCard + 2, 2f, Theme.AccentCyan); else if (h > 0) c.Line(x, ty, tw, th, Theme.RadiusCard, 1.5f, Col.A(Theme.BorderHairline, .6f + h));
            c.Text(own ? T("Своє фото чи відео", "Own picture or video") : C.En ? d.En : d.Ua, x + tw / 2, ty + th + 18, 12.5f, on ? Theme.InkPrimary : Theme.InkSecondary, on ? 2 : 1, 1, tw);
        }
        y += (Scenes.All.Length / cols + 1) * (th + 36) + 6;
        if (C.Scene == "own")
        {
            Pick("fit", T("Розмір картинки", "Picture size"), new (string, bool, Action)[] { (T("Заповнити", "Fill"), C.Fit == 0, () => { C.Fit = 0; app.Save(); }), (T("Вмістити", "Fit"), C.Fit == 1, () => { C.Fit = 1; app.Save(); }), (T("Розтягнути", "Stretch"), C.Fit == 2, () => { C.Fit = 2; app.Save(); }) }, ref y);
            if (app.Own.Error != null) { c.Text(T("Не вдалося відкрити: ", "Cannot open: ") + app.Own.Error, X0 + 4, y + 16, 13, Theme.StatusError, 1, 0, WW); y += 30; }
        }
        else if (!C.SimpleMode)
        {
            string k = C.Scene; Tune u = C.Tunes.TryGetValue(k, out Tune w) ? w : Tune.Def;
            Slide("sp", T("Швидкість", "Speed"), u.Speed / 2, (int)(u.Speed * 100 + .5f) + "%", v => { Tune n = u; n.Speed = MathF.Round(v * 40) / 20; C.Tunes[k] = n; }, ref y);
            Slide("br", T("Яскравість", "Brightness"), (u.Bright - .3f) / 1.1f, (int)(u.Bright * 100 + .5f) + "%", v => { Tune n = u; n.Bright = .3f + v * 1.1f; C.Tunes[k] = n; }, ref y);
            Slide("sa", T("Насиченість", "Saturation"), u.Sat / 2, (int)(u.Sat * 100 + .5f) + "%", v => { Tune n = u; n.Sat = v * 2; C.Tunes[k] = n; }, ref y);
        }
        Slide("dim", T("Затемнення", "Dim"), C.Dim / 80f, C.Dim + "%", v => C.Dim = (int)(v * 80 + .5f), ref y);
        return y;
    }
    void Thumb(Scenes.Def d)
    {
        var t = new Target(); try { Scenes.Render(d.Key, t, 320, 180, 40, .5f, .5f, .8f, Tune.Def); } catch (Exception e) { Log.Add(d.Key + ": " + e.Message); } thumbs[d.Key] = t; View.Dirty = true;
    }
    /* ------------------------------------------------ thumbnails of the user's own wallpapers (2.1) ------------------------------------------------ */
    readonly Dictionary<string, (uint tex, int w, int h)> ownTex = new(); readonly Dictionary<string, Pix> ownDone = new(); readonly HashSet<string> ownBusy = new(), ownBad = new(); readonly Dictionary<string, Picture> filmTex = new();
    const int MaxFilmThumbs = 4;   // every paused film keeps one decoded frame in video memory: only the first few get a preview
    bool OwnThumb(string path, bool film, out uint tex, out int w, out int h)
    {
        tex = 0; w = h = 0; lock (ownDone) { if (ownBad.Contains(path)) return false; } thumbWant = true;
        if (film)
        {
            if (!filmTex.TryGetValue(path, out Picture p)) { if (filmTex.Count >= MaxFilmThumbs) return false; filmTex[path] = p = new Picture(); }
            if (p.Ready(path) && p.W > 0) { p.Pause(true); tex = p.Tex; w = p.W; h = p.H; return tex != 0; }
            if (p.Error != null) lock (ownDone) ownBad.Add(path);
            return false;
        }
        lock (ownDone) { if (ownDone.Remove(path, out Pix px)) ownTex[path] = (Picture.Load(px), px.W, px.H); }
        if (ownTex.TryGetValue(path, out var t)) { tex = t.tex; w = t.w; h = t.h; return true; }
        if (ownBusy.Add(path))
            System.Threading.ThreadPool.QueueUserWorkItem(_ => { try { Pix px = Decoder.File(path, 480); lock (ownDone) ownDone[path] = px; if (View != null) View.Dirty = true; } catch (Exception e) { Log.Add("thumb: " + e.Message); lock (ownDone) ownBad.Add(path); } });
        return false;
    }
    void FreeOwnThumbs()
    {
        foreach (var t in ownTex.Values) { uint x = t.tex; GL.Drop(ref x); } ownTex.Clear(); lock (ownDone) { ownDone.Clear(); ownBad.Clear(); } ownBusy.Clear();
        foreach (Picture p in filmTex.Values) p.Free(); filmTex.Clear();
    }
    volatile string picked; bool picking;
    void PickOwn()
    {
        if (picking) return; picking = true;
        var t = new Thread(() => { try { picked = app.P.PickPicture(); } catch (Exception e) { Log.Add("file dialog: " + e.Message); } picking = false; }) { IsBackground = true }; if (OperatingSystem.IsWindows()) t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    public void Tick() { string f = picked; if (f == null) return; picked = null; C.Own = f; C.Scene = "own"; if (page == "onboard") onbWallPicked = true; app.Save(); if (View != null) View.Dirty = true; }

    Ui pv; Ui Pv => pv ??= new Ui(app);   // the buttons of the small previews go here: nobody clicks them
    /// <summary>a widget drawn small, live, in the size bw x bh blocks, in the middle of x, y, w, h</summary>
    void Mini(Widget g, float x, float y, float w, float h, int bw, int bh, uint a, uint b)
    {
        float wp = bw * 172 + (bw - 1) * 18, hp = bh * 172 + (bh - 1) * 18, S = MathF.Min(w / wp, h / hp), W = wp * S, H = hp * S, r = 172 * S * global::Yamato.Look.Round(C.Style);
        float ox = c.Dx, oy = c.Dy; c.Dx += x + (w - W) / 2; c.Dy += y + (h - H) / 2;
        if (g.Card) global::Yamato.Look.Card(c, C.Style, W, H, r, 0, false, a, b, C.Glow, C.LiteGlass);
        var (ia, ib) = global::Yamato.Look.Ink(C.Style, a, b);
        g.Draw(new Draw { C = c, Ui = Pv, App = app, Data = desk.Data, W = W, H = H, Bw = bw, Bh = bh, S = S, A = ia, B = ib, Style = C.Style, R = r });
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
    static (int w, int h) First(Widget g) => g.Key == "clock" ? (4, 1) : g.Key == "pc" ? (2, 2) : g.Sizes[0];
    float Wid()
    {
        float y = 70 - scroll; var (a0, b0) = desk.Colors(app.Views[0]);
        if (widSel != "" && Widget.Get(widSel) is Widget sw) y = WidOne(sw, y, a0, b0);
        else
        {
            foreach (string l in Note.Wrap(c, T("Натисніть картку щоб додати чи прибрати віджет, або ⚙ праворуч для точного налаштування розміру й деталей. F2 або кнопка нижче відкриває перетягування на столі.", "Click a card to add/remove a widget, or ⚙ in its top-right corner for size & detail settings. F2 opens desktop layout editing."), 13, WW)) { c.Text(l, X0 + 2, y + 14, 13, Theme.InkSecondary, 1); y += 19; }
            y += 10;
            Theme.Button(c, ui, "wedit", X0, y, 250, 38, desk.EditMode ? T("Завершити редагування (F2)", "Finish editing (F2)") : T("Редагувати на столі (F2)", "Edit on desktop (F2)"), () => { desk.Command("edit"); View.Dirty = true; }, Ico.Pen, primary: !desk.EditMode, selected: desk.EditMode);
            y += 46;
            Switch("clean", T("Чистий стіл", "Clean desktop"), T("тимчасово приховує всі віджети без видалення розкладки", "temporarily hides all widgets without deleting your layout"), C.CleanDesktop, () => { desk.SetCleanDesktop(!C.CleanDesktop); View.Dirty = true; }, ref y);
            y += 8;
        }
        int cols = 3; float w = (WW - 12 * (cols - 1)) / cols, ph = 100, ch = ph + 56;
        for (int i = 0; i < Widget.All.Length; i++)
        {
            Widget g = Widget.All[i]; float x = X0 + i % cols * (w + 12), ty = y + i / cols * (ch + 12); bool on = desk.Has(g.Key), sel = g.Key == widSel;
            Place activeP = C.Places.Find(q => q.Key == g.Key) ?? C.Places.Find(q => q.Holds(g.Key));
            float h = ui.Button(c, "w_" + g.Key, x, ty, w, ch, () => { desk.Toggle(g.Key); View.Dirty = true; });
            c.Rect(x, ty, w, ch, Theme.RadiusPanel, on ? Theme.AccentCyanSoft : Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, h * .4f)); if (sel) c.Line(x - 2, ty - 2, w + 4, ch + 4, Theme.RadiusPanel + 2, 2f, Theme.BorderFocus); else if (h > 0) c.Line(x, ty, w, ch, Theme.RadiusPanel, 1.2f, Col.A(Theme.BorderHairline, .6f + h));
            var sz = First(g); Mini(g, x + 10, ty + 10, w - 42, ph - 4, sz.w, sz.h, a0, b0);
            c.Text(C.En ? g.En : g.Ua, x + 16, ty + ph + 24, 14.5f, Theme.InkPrimary, 2, 0, w - 64);
            string stTxt = !on ? T("додати", "add") : activeP?.Stk != null ? T("у стопці", "stacked") : $"{activeP?.W ?? sz.w}×{activeP?.H ?? sz.h} · " + T("на столі", "on desktop");
            c.Text(stTxt, x + 16, ty + ph + 44, 12, on ? Theme.AccentCyan : Theme.InkSecondary, on ? 2 : 1, 0, w - 64);
            c.Dot(x + w - 28, ty + ph + 26, 13, on ? Theme.AccentCyan : Theme.BgSurfacePressed); c.Icon(on ? Ico.Check : Ico.Plus, x + w - 36, ty + ph + 18, 16, on ? Theme.InkOnAccent : Theme.InkPrimary);
            float hs = ui.Button(c, "wset_" + g.Key, x + w - 34, ty + 8, 26, 26, () => { widSel = g.Key; scroll = scrollTo = 0; View.Dirty = true; });
            c.Dot(x + w - 21, ty + 21, 13, sel ? Theme.AccentCyan : Col.A(Col.White, hs > 0 ? .13f : .055f));
            c.Icon(Ico.Gear, x + w - 28, ty + 14, 14, sel ? Theme.InkOnAccent : Theme.InkPrimary);
        }
        y += (Widget.All.Length + cols - 1) / cols * (ch + 12) + 4;
        Switch("lock", T("Закріпити віджети", "Lock the widgets"), T("їх не можна зсунути навіть у режимі редагування", "they cannot be moved even in Edit Mode"), C.Locked, () => { C.Locked = !C.Locked; app.Save(); }, ref y); return y;
    }
    /// <summary>the widget picked on the desktop: big preview, its sizes, what it can do</summary>
    float WidOne(Widget g, float y, uint a0, uint b0)
    {
        Place p = C.Places.Find(q => q.Key == g.Key) ?? C.Places.Find(q => q.Holds(g.Key)); const float bh = 192; string key = g.Key; void S() { app.Save(); View.Dirty = true; }
        c.Rect(X0, y, WW, bh, Theme.RadiusWidget, Theme.BgElevated); c.Line(X0, y, WW, bh, Theme.RadiusWidget, 1.2f, Theme.BorderFocus);
        var sz = p != null && p.Stk == null ? (p.W, p.H) : First(g); Mini(g, X0 + 14, y + 14, 220, bh - 28, sz.Item1, sz.Item2, a0, b0);
        float x = X0 + 254, ty = y + 34; c.Text(C.En ? g.En : g.Ua, x, ty, 19, Theme.InkPrimary, 2, 0, WW - 300);
        float q = ui.Button(c, "wclose", X0 + WW - 46, y + 12, 34, 34, () => { widSel = ""; View.Dirty = true; }); c.Dot(X0 + WW - 29, y + 29, 17, Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, q)); c.Icon(Ico.Close, X0 + WW - 38, y + 20, 18, Theme.InkPrimary);
        string note = key switch
        {
            "now" => T("Колір картки береться з обкладинки. Клік по обкладинці відкриває програму, що грає.", "The card takes the colours of the cover. A click on the cover opens the program that plays."),
            "wx" => T("Клік по віджету: 12 годин і тиждень. Місто вибирається вручну нижче.", "A click on it: 12 hours and the week. Choose the city manually below."),
            "pc" => T("Натисни на віджет для повної панелі (ядра, VRAM, диск, мережа, топ-процеси). Доступні розміри 1×1..4×2.", "Click the widget on desktop for full dashboard (cores, VRAM, disk IO, network, top processes)."),
            "bat" => T("Клік: усі пристрої з рівнем заряду.", "A click: every device with its level."),
            "cal" => T("Клік: місяць і найближчі нагадування.", "A click: the month and the next reminders."),
            "act" => T("Клік: години дня й до восьми програм. Рахується лише на цьому ПК.", "A click: the hours of the day and up to eight programs. Counted on this PC only."),
            "clock" => T("Вигляд годинника вибирається на сторінці «Годинник».", "The look of the clock is picked on the page Clock."),
            _ => p != null ? T("Правий клік по віджету: редагувати стіл, розмір, стопка, прибрати.", "Right click on the widget: edit desktop, size, stack, remove.") : T("Цього віджета ще немає на столі.", "This widget is not on the desktop yet."),
        };
        ty += 12; foreach (string l in Note.Wrap(c, note, 12.5f, WW - 274)) { ty += 18; c.Text(l, x, ty, 12.5f, Theme.InkSecondary, 1); if (ty > y + 86) break; }
        float cx = x, cy = y + 104, maxCx = X0 + WW - 14;
        void AddChip(string cid, string txt, string ico, bool onChip, Action f)
        {
            float est = c.Measure(txt, 13, 2) + (ico != null ? 44 : 28);
            if (cx > x && cx + est > maxCx) { cx = x; cy += 34; }
            cx += Chip(cid, txt, ico, cx, cy, onChip, f) + 8;
        }
        if (p != null && p.Stk == null && g.Sizes.Length > 1) foreach (var s in g.Sizes) { int sw = s.w, sh = s.h; AddChip("wsz" + sw + sh, sw + "×" + sh, null, p.W == sw && p.H == sh, () => { desk.Resize(p, sw, sh); S(); }); }
        if (key == "wx") { AddChip("wxc", "°C", null, !C.WF, () => { C.WF = false; S(); }); AddChip("wxf", "°F", null, C.WF, () => { C.WF = true; S(); }); }
        if (key is "clock" or "face") AddChip("wclk", T("Вигляд годинника", "Clock look"), Ico.Clock, false, () => Go("clock"));
        if (p != null) AddChip("wrm", T("Прибрати", "Remove"), Ico.Trash, false, () => { desk.Remove(p); S(); });
        else AddChip("wad", T("Поставити на стіл", "Put on the desktop"), Ico.Plus, false, () => { desk.Toggle(key); S(); });
        y += bh + 18;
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
            Switch("pccores", T("Навантаження по ядрах / потоках CPU", "Per-core CPU load bars"), T("показує міні-сітку ядер у великому віджеті й панелі деталей", "shows logical core bars in large widget & Peek dashboard"), C.PcShowCores, () => { C.PcShowCores = !C.PcShowCores; S(); }, ref y);
            Switch("pcvram", T("Відеопам’ять (VRAM) та рушії GPU", "GPU VRAM & engines (3D/Video/Copy)"), "", C.PcShowVram, () => { C.PcShowVram = !C.PcShowVram; S(); }, ref y);
            Switch("pcdisk", T("Читання / запис диска (МБ/с)", "Disk Read / Write speed (MB/s)"), "", C.PcShowDiskIo, () => { C.PcShowDiskIo = !C.PcShowDiskIo; S(); }, ref y);
            Switch("pcnet", T("Мережа (↓ завантаження / ↑ віддача)", "Network throughput (↓ / ↑)"), "", C.PcShowNet, () => { C.PcShowNet = !C.PcShowNet; S(); }, ref y);
            Switch("pcprocs", T("Топ-5 процесів за CPU / RAM", "Top 5 processes by CPU / RAM"), T("працює без прав адміністратора (лише коли віджет великий або відкрито деталі)", "zero-admin native telemetry (active in 4×2 or Peek view)"), C.PcShowProcs, () => { C.PcShowProcs = !C.PcShowProcs; S(); }, ref y);
        }
        return y;
    }
    static readonly (uint a, uint b)[] pairs = { (0xFF22D3EE, 0xFF8B5CF6), (0xFF7C5CFF, 0xFFFF4F9A), (0xFF3FA9FF, 0xFF62F0C8), (0xFFFF8A4C, 0xFFFFD166), (0xFF38D39F, 0xFFB8F171), (0xFFFF5C7A, 0xFFFFB199), (0xFF00C2D1, 0xFF6C7BFF), (0xFFE8ECF5, 0xFF9AA8C4) };
    float Look()
    {
        float y = 70 - scroll; AppearanceTabs(ref y); Head(T("Стиль віджетів", "Widget style"), ref y);
        var (a0, b0) = desk.Colors(app.Views[0]);
        {
            float th = 104;
            c.Rect(X0, y, WW, th, Theme.RadiusPanel, Theme.BgElevated);
            c.Line(X0, y, WW, th, Theme.RadiusPanel, 1.5f, Theme.AccentCyan);
            float cw = 180, ch = th - 24, r = ch * global::Yamato.Look.Round(0) * 1.15f;
            var (ia, ib) = global::Yamato.Look.Ink(0, a0, b0);
            float ox = c.Dx, oy = c.Dy; c.Dx += X0 + 16; c.Dy += y + 12;
            global::Yamato.Look.Card(c, 0, cw, ch, r, 0, false, a0, b0, C.Glow, C.LiteGlass);
            c.Text("12:45", cw / 2, ch / 2 + 6, 30, Col.White, 2, 1, 0, -.6f, Col.A(Col.Mix(ia, Col.White, .55f), .92f));
            c.Rect(cw / 2 - 28, ch - 16, 56, 5, 2.5f, 0x26FFFFFF); c.Grad(cw / 2 - 28, ch - 16, 36, 5, 2.5f, ia, ib, 0);
            c.Dx = ox; c.Dy = oy;
            c.Text("Yamato Graphite", X0 + 214, y + 36, 17, Theme.InkPrimary, 3, 0, WW - 240);
            c.Text(T("Основна дизайн-система Yamato 2.0 (темна, чиста контрастна геометрія).", "Primary Yamato 2.0 design system (dark crisp contrasting geometry)."), X0 + 214, y + 58, 12.5f, Theme.InkSecondary, 1, 0, WW - 240);
            y += th + 18;
        }
        Head(T("Кольори віджетів", "Colours of the widgets"), ref y); void P(string p) { C.Palette = p; app.Save(); }
        Pick("pal", T("Колір береться з", "The colour comes from"), new (string, bool, Action)[] { (T("Шпалери", "Wallpaper"), C.Palette == "scene", () => P("scene")), (T("Два кольори", "Two colours"), C.Palette == "two", () => P("two")), (T("Спокійне скло", "Calm glass"), C.Palette == "mono", () => P("mono")) }, ref y);
        float w = (WW - 7 * 10) / 8; for (int i = 0; i < pairs.Length; i++) { var q = pairs[i]; float x = X0 + i * (w + 10); bool on = C.Palette == "two" && C.C1 == q.a && C.C2 == q.b; float h = ui.Button(c, "c" + i, x, y, w, 46, () => { C.C1 = q.a; C.C2 = q.b; P("two"); }); c.Grad(x, y, w, 46, 14, q.a, q.b, 30); if (on || h > 0) c.Line(x - 3, y - 3, w + 6, 52, 17, 2, Col.A(Col.White, on ? 1 : h * .6f)); }
        y += 60;
        if (!C.SimpleMode) Switch("glow", T("Кольорове світіння скла", "Coloured glass glow"), "", C.Glow, () => { C.Glow = !C.Glow; app.Save(); }, ref y);
        Head(T("Розмір", "Size"), ref y);
        Slide("zoom", T("Розмір віджетів", "Widget size"), (C.Zoom - 80) / 45f, C.Zoom + "%", v => { int z = 80 + (int)MathF.Round(v * 9) * 5; if (z != C.Zoom) { C.Zoom = z; desk.Arrange(); } }, ref y);
        if (!C.SimpleMode || C.Titles) Switch("titles", T("Назви під віджетами", "Names under the widgets"), T("як на екрані телефона", "like on the home screen of a phone"), C.Titles, () => { C.Titles = !C.Titles; app.Save(); }, ref y);
        return y;
    }
    /// <summary>a small rounded button with a word (and an icon); its width</summary>
    float Chip(string id, string t, string ico, float x, float y, bool on, Action f) => Theme.Chip(c, ui, id, x, y, t, ico, on, f);
    void Pic(string scene, float x, float y, float w, float h, float r, ref bool made)
    {
        if (scene != "own" && thumbs.TryGetValue(Scenes.Find(scene).Key, out Target t)) { c.Image(t.Tex, x, y, w, h, r, 0, 1, 1, 0); return; }
        c.Grad(x, y, w, h, r, Col.A(A, .5f), Col.A(B, .5f), 45); if (scene != "own" && !made) { made = true; Thumb(Scenes.Find(scene)); } if (scene != "own") thumbWant = true;
    }
    static readonly Dictionary<string, (string ua, string en)> tplNote = new()
    {
        ["work"] = ("Годинник, календар, задачі, нагадування · фокус", "Clock, calendar, tasks, reminders · focus"),
        ["game"] = ("Комп’ютер, батареї, музика · вмикається разом із грою", "Computer, batteries, music · switches on with a game"),
        ["music"] = ("Великий плеєр і циферблат", "A big player and a clock face"),
        ["calm"] = ("Великий годинник, погода, прогрес дня", "A big clock, the weather, the progress of the day"),
        ["monitor"] = ("Широка телеметрія ПК, батареї, активність · темна сцена", "A wide PC telemetry rail, batteries, activity · a dark scene"),
    };
    void Field(float y, float h, string hint) => FieldAt(X0, y, WW, h, hint);
    void FieldAt(float fx, float y, float fw, float h, string hint)
    {
        ui.Button(c, "text", fx, y, fw, h, null); c.Rect(fx, y, fw, h, Theme.RadiusRow, Theme.BgElevated); c.Line(fx, y, fw, h, Theme.RadiusRow, 1.5f, Theme.BorderFocus); if (text == "") c.Text(hint, fx + 18, y + 30, 15, Theme.InkMuted, 1, 0, fw - 36);
        float ly = y + 30; int at = 0; bool cur = (app.Now - blink) % 1.1 < .6; app.Animate(.6);
        foreach (string l in Lines(text, fw - 36)) { if (ly < y + h - 6) { c.Text(l, fx + 18, ly, 15, Theme.InkPrimary, 1); if (cur && caret >= at && caret <= at + l.Length && (caret < at + l.Length + 1)) { c.Rect(fx + 18 + c.Measure(l.Substring(0, caret - at), 15), ly - 14, 1.6f, 18, .8f, Theme.AccentCyan); cur = false; } } at += l.Length + (at + l.Length < text.Length && text[at + l.Length] is '\n' or ' ' ? 1 : 0); ly += 22; }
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
            int n = i; bool on = C.Done[i]; float h = ui.Button(c, "t" + i, X0, y, WW - 52, 44, () => { C.Done[n] = !C.Done[n]; app.Save(); }); c.Rect(X0, y, WW, 44, Theme.RadiusRow, Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, h * .6f));
            if (on) { c.Dot(X0 + 26, y + 22, 10, Theme.AccentCyan); c.Icon(Ico.Check, X0 + 19, y + 15, 14, Theme.InkOnAccent); } else c.Line(X0 + 16, y + 12, 20, 20, 10, 2, Theme.BorderSubtle);
            c.Text(C.Tasks[i], X0 + 50, y + 27, 15, on ? Theme.InkMuted : Theme.InkPrimary, 1, 0, WW - 110);
            float q = ui.Button(c, "td" + i, X0 + WW - 44, y + 4, 36, 36, () => { C.Tasks.RemoveAt(n); C.Done.RemoveAt(n); app.Save(); }); c.Icon(Ico.Trash, X0 + WW - 35, y + 13, 18, Col.Mix(Theme.InkMuted, Theme.StatusError, q)); y += 50;
        }
        if (C.Tasks.Count == 0) { c.Rect(X0, y, WW, 110, Theme.RadiusRow, Theme.BgElevated); Theme.EmptyState(c, ui, "tsk_empty", X0, y, WW, 110, 1, Ico.Check, T("Задач ще немає. Введіть задачу вгорі та натисніть Enter", "No tasks yet. Type a task above and press Enter")); y += 116; }
        return y;
    }
    float RemPage()
    {
        float y = 70 - scroll; Field(y, 48, T("Нове нагадування, далі Enter", "New reminder, then Enter")); y += 58;
        string t0 = Rems.Today, t1 = Rems.Plus(1), t7 = Rems.Plus(7);
        Pick("rday", T("Коли", "When"), new (string, bool, Action)[] { (T("Без дати", "No day"), remDay == "", () => remDay = ""), (T("Сьогодні", "Today"), remDay == t0, () => remDay = t0), (T("Завтра", "Tomorrow"), remDay == t1, () => remDay = t1), (T("За тиждень", "In a week"), remDay == t7, () => remDay = t7) }, ref y);
        if (remDay != "" && remDay != t0 && remDay != t1 && remDay != t7) remDay = "";
        y += 4; bool any = false;
        foreach (Rem r in Rems.Order(C))
        {
            Rem it = r; string key = C.Rems.IndexOf(r).ToString(); any = true;
            float h = ui.Button(c, "r" + key, X0, y, WW - 52, 44, () => { it.Done = !it.Done; app.Save(); }); c.Rect(X0, y, WW, 44, Theme.RadiusRow, Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, h * .6f));
            if (r.Done) { c.Dot(X0 + 26, y + 22, 10, Theme.AccentCyan); c.Icon(Ico.Check, X0 + 19, y + 15, 14, Theme.InkOnAccent); } else c.Line(X0 + 16, y + 12, 20, 20, 10, 2, Theme.BorderSubtle);
            string w = Rems.When(C.En, r.D, out bool late); float ww = w == "" ? 0 : c.Measure(w, 13, 2) + 16;
            c.Text(r.T, X0 + 50, y + 27, 15, r.Done ? Theme.InkMuted : Theme.InkPrimary, 1, 0, WW - 110 - ww); if (w != "") c.Text(w, X0 + WW - 56, y + 27, 13, late && !r.Done ? Theme.StatusError : Theme.InkSecondary, 2, 2);
            float q = ui.Button(c, "rd" + key, X0 + WW - 44, y + 4, 36, 36, () => { C.Rems.Remove(it); app.Save(); }); c.Icon(Ico.Trash, X0 + WW - 35, y + 13, 18, Col.Mix(Theme.InkMuted, Theme.StatusError, q)); y += 50;
        }
        if (!any) { c.Rect(X0, y, WW, 110, Theme.RadiusRow, Theme.BgElevated); Theme.EmptyState(c, ui, "rem_empty", X0, y, WW, 110, 1, Ico.Bell, T("Нагадувань ще немає. Дні з нагадуваннями видно в календарі", "No reminders yet. Days with reminders are marked in the calendar")); y += 116; }
        else if (C.Rems.Exists(r => r.Done)) { Theme.Button(c, ui, "rclear", X0, y + 4, 210, 38, T("Прибрати зроблені", "Clear completed"), () => { C.Rems.RemoveAll(r => r.Done); app.Save(); }); y += 50; }
        return y;
    }
    float NotePage() { Field(70, PH - 70 - 28, T("Пиши тут. Текст зберігається сам.", "Write here. The text saves itself.")); return 0; }
}
