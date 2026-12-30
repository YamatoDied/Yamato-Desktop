using System;
using System.Collections.Generic;
using System.Threading;

namespace Yamato;

/// <summary>The settings & onboarding window (`940x640 dp`, Yamato Graphite L2).</summary>
sealed partial class Panel
{
    readonly App app; readonly Desk desk; Config C => page == "onboard" && draft != null ? draft : app.C; public View View; string page = "home"; public const int PW = 940, PH = 640; float scroll, scrollTo, maxScroll; Ui ui; Canvas c;
    readonly Dictionary<string, Target> thumbs = new(); string text = ""; int caret; double blink;
    public Panel(App a, Desk d) { app = a; desk = d; }
    public bool PreviewOnly => !mini && page == "wall" && livePreview && !thumbWant && MathF.Abs(scroll - scrollTo) <= .5f;
    public bool Moving => !mini && ((page == "onboard" && onbStep == 1 && thumbWant) || (page == "onboard" && onbStep == 2 && Array.Exists(onbWalls, k => !thumbs.ContainsKey(k))) || (page != "onboard" && (MathF.Abs(scroll - scrollTo) > .5f || page == "wall" && (thumbWant || livePreview) || (page is "prof" or "home" or "presets" or "clock") && thumbWant)));
    string sel = ""; bool sure, resetSure, quitSure, thumbWant;
    readonly List<string> wallFiles = new();
    volatile List<GeoCity> wxCities = new(); volatile bool wxSearching; string wxErr = ""; int wxReq;
    string searchText = ""; int searchCaret, searchSel; bool searchFocus;
    string highlightKey = "", diagSaved = ""; double highlightUntil; bool scrolledToHit; internal readonly Updates.Job Upd = new();
    public string Page => page;
    string T(string uk, string en) => C.En ? en : uk;

    public void Show(string p = null, Place target = null)
    {
        if (p == "onboard") StartOnboarding(false);
        else if (p != null) { Go(p); widgetTarget = target; }
        if (View != null && mini) Close();   // the settings are asked for while only their small bar is open
        if (View != null) { app.P.Front(View); return; }
        View m = app.Views[0]; float k = ScaleOn(m); int w = mini ? MW : PW, h = mini ? MH : PH;
        View = new View { Id = "panel", W = (int)(w * k), H = (int)(h * k), Scale = k, Hz = m.Hz }; View.X = m.X + (m.W - View.W) / 2; View.Y = mini ? m.WY + (int)(10 * k) : m.Y + (m.H - View.H) / 2;
        string title = page == "onboard" ? T("Ласкаво просимо до Yamato", "Welcome to Yamato") : T("Налаштування Yamato", "Yamato settings");
        app.P.OpenPanel(View, title); if (View.Dc == 0) { View = null; return; } app.Animate(1); app.Changed(); desk.Prof.Watch = page == "prof";
    }
    static float ScaleOn(View m) => MathF.Min(m.Scale * Desk.UiZoom, MathF.Min(m.W / (PW + 40f), m.H / (PH + 80f)));
    /// <summary>a look at the desktop without closing the settings: the window becomes a small bar at the top and comes back on the same page, at the same place</summary>
    const int MW = 404, MH = 58; bool mini; int miniNext;   // miniNext: 1 = the bar is wanted, 2 = the settings. The window changes in the next Tick, not inside a click in it
    internal bool Small { get => mini; set => mini = value; }   // set: tests
    internal int SmallNext => miniNext;
    internal void Shrink(bool on) => miniNext = on ? 1 : 2;
    void SwapMini()
    {
        if (miniNext == 0) return; bool to = miniNext == 1; miniNext = 0; if (View == null || to == mini) return;
        float at = scrollTo; Place target = widgetTarget; Close(); mini = to; Show(); scroll = scrollTo = at; widgetTarget = target; if (View == null) mini = false;
    }
    void DrawMini()
    {
        c.Rect(0, 0, MW, MH, Theme.RadiusPanel, Theme.BgBase); c.Line(0, 0, MW, MH, Theme.RadiusPanel, 1, Theme.BorderHairline);
        c.Grad(13, 13, 32, 32, 10, Theme.AccentCyan, Theme.AccentViolet, 42); c.Icon("M2 5h5l5 7 5-7h5l-8 11v5h-4v-5z", 17.5f, 17, 23, 0xFF0B1728);
        Theme.Button(c, ui, "miniback", 58, 11, 206, 36, T("До налаштувань", "Back to settings"), () => Shrink(false), Ico.Up, primary: true);
        Theme.Button(c, ui, "minidone", 272, 11, 120, 36, T("Готово", "Done"), Close, Ico.Check);
        FocusRing();
    }
    /// <summary>every second: the user chose another size of the windows, so this one opens again in it (not while the slider is held)</summary>
    public void FitWindow()
    {
        if (View == null || numId != "" || View.Ui != null && View.Ui.Down != "" || app.Views.Count == 0 || MathF.Abs(View.Scale - ScaleOn(app.Views[0])) < .005f) return;
        string p = page; float at = scrollTo; bool small = mini; Close(); mini = small; Show(small ? null : p); scroll = scrollTo = at;
    }
    public void Close()
    {
        EndNum(false); DragEnd(true); EndEdit(true); DiscardDraft(); mini = false; miniNext = 0;
        if (View == null) return; desk.Prof.Watch = false; app.P.Current(View); foreach (Target t in thumbs.Values) t.Free(); thumbs.Clear(); preview.Free(); FreeOwnThumbs(); View.Free(); app.P.Close(View); View = null; app.P.Current(app.Views[0]);
        var used = new HashSet<string>(); foreach (View v in app.Views) used.Add(app.SceneOf(v)); Scenes.Keep(used); app.Changed();
    }
    public void Test(string p, string open = "")
    {
        if (p == "onboard") { StartOnboarding(false); onbStep = open == "2" ? 2 : 1; return; }
        if (p == "search") { Go("home"); searchFocus = true; searchText = open ?? ""; searchCaret = searchText.Length; searchSel = 0; return; }
        Go(p); if (p == "presets" && Profiles.SetOf(open) != null) presetId = open; if (desk.Prof.Find(open) is Prof f) { sel = f.Id; text = f.Name; caret = text.Length; }
    }
    Place widgetTarget;
    string widSel = "";   // "wid:key": the page of the widgets opens with this widget picked (two clicks on it on the desktop)
    void Go(string p)
    {
        DragEnd(true); EndEdit(true); goneBack = null; calFor = ""; slots.Clear(); glide.Clear(); showKey = null; showRow = -1; fieldMany = false; half = '\0';
        if (page == "onboard" && p != page) DiscardDraft();
        clearSure = false; clearResult = ""; focusId = ""; numId = ""; miniNext = 0;
        widgetTarget = null; presetId = ""; presetScroll = 0; clockNotice = "";
        widSel = p.StartsWith("wid:") ? p.Substring(4) : ""; if (widSel != "") p = "wid";
        if (p == "dock") p = "ctrl"; bool eyes = p == "wall:eyes"; if (eyes) p = "wall";
        page = p; scroll = scrollTo = 0; scrolledToHit = false; text = p == "note" ? C.Note : ""; caret = text.Length; sel = ""; sure = false; resetSure = false; quitSure = false; searchText = ""; searchCaret = 0; searchSel = 0; searchFocus = false; wxCities = new(); wxErr = ""; wxSearching = false; diagSaved = ""; desk.Prof.Watch = p == "prof" && View != null; app.Animate(); if (View != null) View.Dirty = true;
        if (p == "wall") { wallAdjust = false; eyesTab = eyes || Scenes.Find(C.Scene).Follow; wallFiles.Clear(); wallFiles.AddRange(Scenes.UserWallpapers(Scenes.WallpapersDir(app.P.DataDir))); }
        if (p == "prof") desk.Shell.Tasks?.Ask("wins");
    }

    string focusId = "";
    void FocusNext(Ui u, int direction)
    {
        int i = u.Zones.FindIndex(z => z.Id == focusId);
        if (i < 0 && direction < 0) i = 0;
        for (int step = 0; step < u.Zones.Count; step++)
        {
            i = (i + direction + u.Zones.Count) % u.Zones.Count;
            var z = u.Zones[i];
            if (z.H < 8 || z.Click == null && z.Adjust == null && z.Id != "text" || u.At(z.X + z.W / 2, z.Y + z.H / 2) != i) continue;
            focusId = z.Id; searchFocus = z.Id == "psearch";
            if (z.Id == "text") caret = text.Length;
            return;
        }
    }
    void FocusRing()
    {
        if (focusId == "") return;
        var z = ui.Zones.Find(q => q.Id == focusId);
        if (z.Id == null) { focusId = ""; return; }
        c.Line(z.X + 1, z.Y + 1, z.W - 2, z.H - 2, 7, 2, Theme.AccentCyan);
    }
    // Treat a whole slider gesture as one change. Text, onboarding and external system actions
    // keep their own save/restore rules.
    Action endAdjustment;
    Action BeginAdjustment(string id)
    {
        if (id is "" or "pundo" or "psave" or "close" or "peek" or "text" or "psearch") return null;
        return page switch
        {
            "wid" or "widlook" => desk.BeginAdjustment("Налаштування віджетів", "Widget settings"),
            "wall" => desk.BeginAdjustment("Шпалери", "Wallpaper"),
            "clock" => desk.BeginAdjustment("Годинник", "Clock"),
            "look" or "viz" => desk.BeginAdjustment("Вигляд", "Appearance"),
            "power" => desk.BeginAdjustment("Продуктивність", "Performance"),
            "rules" => desk.BeginAdjustment("Автоматизація", "Automation"),
            "prof" when id.StartsWith("grip") => desk.BeginAdjustment("Порядок столів", "Order of the desktops"),
            _ => null
        };
    }
    public void Input(Ui u, Ev e, float x, float y, int n)
    {
        switch (e)
        {
            case Ev.Move:
                if (dragAt >= 0) { dragMouse = y; app.P.Cursor(2); View.Dirty = true; app.Animate(); return; }
                if (u.Move(x, y)) { app.P.Cursor(u.Hot is "" or "text" or "psearch" or "lbar" ? 0 : u.Hot.StartsWith("grip") ? 2 : 1); View.Dirty = true; app.Animate(); } return;
            case Ev.Down:
                focusId = "";
                int z = u.At(x, y);
                string zid = z >= 0 ? u.Zones[z].Id : ""; downX = x;
                if (zid != numId + "#") EndNum(true);
                if (zid == "psearch") { searchFocus = true; searchCaret = searchText.Length; }
                else if (zid != "psclr") searchFocus = false;
                endAdjustment = x >= 216 && y >= 66 ? BeginAdjustment(zid) : null;
                if (zid == "text") caret = CaretAt(x, y);
                if (zid.StartsWith("grip") && int.TryParse(zid.AsSpan(4), out int row)) DragStart(row, y);
                u.Press(x, y); break;
            case Ev.Up:
                DragEnd(true);
                u.Release(x, y);
                endAdjustment?.Invoke(); endAdjustment = null;
                break;
            case Ev.Wheel: if (mini) break; if (page == "note" && fieldMany && searchText == "") { fieldTop = Math.Clamp(fieldTop - n * 3, 0, Math.Max(0, lines.Count - fieldRows)); break; } scrollTo = Math.Clamp(scrollTo - n * 90, 0, maxScroll); break;
            case Ev.Leave: u.Leave(); break;
            case Ev.Key:
                if (dragAt >= 0) { if (n == 6) DragEnd(false); break; }
                if (mini) { if (n == 6) Shrink(false); else if (n is 11 or 12) FocusNext(u, n == 11 ? 1 : -1); break; }
                if (numId != "")
                {
                    if (n is 7 or 8 && int.TryParse(num, out int was)) { num = ((int)Math.Clamp(was + (n == 7 ? 1 : -1), numFor.lo, numFor.hi)).ToString(); numAll = false; }
                    if (n == 6) EndNum(false); if (n is not (11 or 12)) break;
                    EndNum(true);
                }
                if (n is 11 or 12) { FocusNext(u, n == 11 ? 1 : -1); break; }
                if (n is 9 or 10) { focusId = ""; scrollTo = Math.Clamp(scrollTo + (n == 9 ? -460 : 460), 0, maxScroll); break; }
                if (n == 6)
                {
                    if (searchText != "" || searchFocus) { searchText = ""; searchCaret = 0; searchSel = 0; searchFocus = false; break; }
                    if (page == "onboard") { SkipOnboarding(); return; }
                    if (calFor != "") { calFor = ""; break; } if (editing != null) { EndEdit(false); break; }
                    if (page == "presets" && presetId != "") { BackToPresets(); break; }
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
                if (focusId is not ("" or "text"))
                {
                    if (n is 1 or 2 or 3 or 4 or 7 or 8)
                    {
                        var finish = BeginAdjustment(focusId);
                        u.Zones.Find(z => z.Id == focusId).Adjust?.Invoke(n);
                        finish?.Invoke();
                    }
                    break;
                }
                if (page == "presets" && presetId != "" && n is 1 or 2) { BrowsePresets(n == 1 ? -1 : 1); break; }
                if (n is 1 or 2) caret = Hop(text, caret, n == 1 ? -1 : 1); if (n is 3 or 4) CaretEdge(n == 4); if (n is 7 or 8) CaretLine(n == 7 ? -1 : 1); caret = Math.Clamp(caret, 0, text.Length);
                if (n == 5 && caret < text.Length) { text = text.Remove(caret, Hop(text, caret, 1) - caret); Typed(); } break;
            case Ev.Char:
                if (n == 9 || mini && focusId == "") break;
                if (n == 26 && goneBack != null) { BringBack(); break; }   // Ctrl+Z
                if (numId != "")
                {
                    string add = n == 22 ? new string(Array.FindAll((app.P.Clipboard() ?? "").ToCharArray(), char.IsAsciiDigit)) : n is >= '0' and <= '9' ? ((char)n).ToString() : "";
                    if (n == 13) { EndNum(true); break; }
                    if (n == 8) num = numAll || num == "" ? "" : num[..^1]; else if (add == "") break; else num = numAll ? add : num + add;
                    if (num.Length > 4) num = num[..4]; numAll = false; break;
                }
                if (focusId is not ("" or "text") && !searchFocus)
                {
                    if (n is 13 or 32)
                    {
                        var finish = BeginAdjustment(focusId);
                        u.Zones.Find(z => z.Id == focusId).Click?.Invoke();
                        finish?.Invoke();
                    }
                    break;
                }
                if (searchFocus)
                {
                    if (n == 8) { if (searchCaret > 0) { searchCaret--; searchText = searchText.Remove(searchCaret, 1); searchSel = 0; } }
                    else if (n == 13) { var hits = SearchSettings(searchText); if (hits.Count > 0) ActivateSearchHit(hits[Math.Clamp(searchSel, 0, hits.Count - 1)]); }
                    else if (n == 22) PutSearch((app.P.Clipboard() ?? "").Replace("\r", "").Replace('\n', ' ').Replace('\t', ' '));
                    else if (n >= 32 && n != 127) PutSearch(((char)n).ToString());
                    break;
                }
                if (page != "tasks" && page != "note" && page != "ctrl" && page != "rem" && !(page == "prof" && sel != "") && !(page == "wid" && widSel == "wx") && !(page == "onboard" && onbStep == 2)) break;
                if (n is 8 or 127 && caret > 0)
                {
                    int to = Hop(text, caret, -1); if (n == 127) { while (to > 0 && text[to] == ' ') to--; while (to > 0 && text[to - 1] is not (' ' or '\n')) to--; }   // Ctrl+Backspace: the whole word
                    text = text.Remove(to, caret - to); caret = to; Typed();
                }
                else if (n is 8 or 127) break;
                else if (n == 13) { if (editing != null) EndEdit(true); else if (page == "tasks") AddTask(); else if (page == "rem") AddRem(); else if (page == "prof") sel = ""; else if (page == "wid" && widSel == "wx" || page == "onboard" && onbStep == 2) SearchCity(); else Put("\n"); }
                else if (n == 22) Put((app.P.Clipboard() ?? "").Replace("\r", "").Replace('\t', ' '));
                else if (char.IsHighSurrogate((char)n)) half = (char)n;   // an emoji comes in two halves: one alone cannot be saved
                else if (char.IsLowSurrogate((char)n)) { if (half != '\0') Put(half.ToString() + (char)n); half = '\0'; }
                else if (n >= 32) Put(((char)n).ToString());
                break;
        }
        blink = app.Now; app.Animate(); if (View != null) View.Dirty = true;
    }
    char half;
    void PutSearch(string s) { if (searchText.Length + s.Length > 80) return; searchText = searchText.Insert(searchCaret, s); searchCaret += s.Length; searchSel = 0; }

    uint A, B;
    public void Draw(Canvas cv, Ui u)
    {
        c = cv; ui = u; Pv.Begin(); (A, B) = desk.Colors(app.Views[0]);
        var previous = Theme.Cur;
        Theme.Cur = Theme.Settings(C, A);
        try { DrawSettings(); }
        finally { Theme.Cur = previous; }
    }

    void DrawSettings()
    {
        if (mini) { DrawMini(); return; }
        if (page == "onboard") { c.Rect(0, 0, PW, PH, 14, Theme.BgBase); DrawOnboarding(); FocusRing(); return; }
        float k = C.ReducedMotion ? 1 : MathF.Min(1, View.Dt * 16); scroll += (scrollTo - scroll) * k; if (MathF.Abs(scroll - scrollTo) <= .5f) scroll = scrollTo;
        c.Rect(0, 0, PW, PH, Theme.RadiusPanel, Theme.BgBase); c.Line(0, 0, PW, PH, Theme.RadiusPanel, 1, Theme.BorderHairline);
        c.Rect(0, 0, 216, PH, 0, Theme.BgVoid); c.Rect(215, 0, 1, PH, 0, Theme.BorderSubtle);
        c.Grad(22, 20, 36, 36, 11, Theme.AccentCyan, Theme.AccentViolet, 42);
        c.Icon("M2 5h5l5 7 5-7h5l-8 11v5h-4v-5z", 27, 24, 26, 0xFF0B1728);
        c.Text("Yamato", 70, 45, 22, Theme.InkPrimary, 3);
        c.Text(AppInfo.Short, 158, 44, 12, Theme.InkSecondary, Theme.MonoBoldW);

        var menu = new (string id, string ico, string n)[]
        {
            ("home", Ico.Screen, T("Огляд", "Overview")),
            ("presets", Ico.Layers, T("Пресети", "Presets")),
            ("wall", Ico.Picture, T("Шпалери", "Wallpapers")),
            ("wid", Ico.Grid, T("Віджети", "Widgets")),
            ("clock", Ico.Clock, T("Годинник", "Clock")),
            ("prof", Ico.User, T("Мої столи", "My desktops")),
            ("rules", Ico.Bolt, T("Автоматизація", "Automation")),
            ("look", Ico.Drop, T("Вигляд", "Appearance")),
            ("power", Ico.Chart, T("Продуктивність", "Performance")),
            ("saver", Ico.Battery, T("Економія", "Power saver")),
            ("ctrl", Ico.Sliders, T("Керування і панелі", "Controls & panels")),
            ("sys", Ico.Gear, T("Система", "System")),
        };   // 2.1: tasks, reminders and the note are desktop content, not settings: they live in their widgets and open from the Command Palette

        float y = 76;
        for (int i = 0; i < menu.Length; i++)
        {
            var m = menu[i];
            if (m.id == "look") { y += 10; c.Rect(24, y, 168, 1, 0, Theme.BorderHairline); y += 14; }
            if (m.id == "tasks") { y += 6; c.Text(T("МОЇ ЗАПИСИ", "MY NOTES"), 24, y + 16, Theme.TypeMicro.Size, Theme.InkMuted, Theme.TypeMicro.Weight, 0, 170, Theme.TypeMicro.TrackPx); y += 26; }
            string id = m.id; bool on = (id == page || id == "look" && page == "viz" || id == "wid" && page == "widlook") && searchText.Trim() == "";
            float h = ui.Button(c, "p" + id, 14, y, 188, 36, () => { searchText = ""; searchCaret = 0; searchFocus = false; Go(id); });
            c.Rect(14, y, 188, 36, Theme.RadiusCard, on ? Theme.AccentCyanSoft : Col.A(Theme.BgSurfaceHover, h));
            if (on) c.Rect(14, y + 8, 3, 20, 1.5f, Theme.AccentCyan);
            c.Icon(m.ico, 26, y + 9, 18, on ? Theme.AccentCyan : Col.Mix(Theme.InkMuted, Theme.InkSecondary, h));
            c.Text(m.n, 54, y + 23, 13.5f, on ? Theme.InkPrimary : Col.Mix(Theme.InkSecondary, Theme.InkPrimary, h), on ? 2 : 1, 0, 140); if (id == "sys" && Upd.New != null) c.Dot(188, y + 18, 4.5f, Theme.AccentCyan); y += 37;   // the dot: a new version waits there
        }
        c.Rect(14, PH - 85, 188, 66, 12, Theme.BgElevated);
        c.Line(14, PH - 85, 188, 66, 12, 1, Theme.BorderHairline);
        c.Dot(31, PH - 62, 4, app.SafeMode ? Theme.StatusWarn : Theme.StatusOk);
        c.Text(app.SafeMode ? "Safe Mode" : app.Saver.Active ? T("Економія", "Saver on") : C.ModeName(C.PowerMode), 44, PH - 57, 14, Theme.InkPrimary, 2, 0, 145);
        c.Text((app.Lite ? "Lite" : "Glass") + "  ·  " + app.EffectiveFps(app.Views[0], false) + " FPS", 27, PH - 36, 12, Theme.InkMuted, Theme.MonoW);

        // Content viewport
        float footer = desk.CanUndo || desk.CanRedo ? 76 : 0;
        c.Dx = 216; c.Clip(0, 66, PW - 216, PH - 66 - footer);
        float end;
        if (searchText.Trim() != "") end = SearchResultsPage();
        else end = page switch
        {
            "home" => HomePage(),
            "presets" => PresetsPage(),
            "wall" => Wall(),
            "wid" => Wid(),
            "widlook" => WidLook(),
            "clock" => ClockPage(),
            "look" => Look(),
            "prof" => ProfPage(),
            "ctrl" => ControlsPage(),
            "sys" => SysPage(),
            "power" => PowerPage(),
            "saver" => SaverPage(),
            "rules" => RulesPage(),
            "viz" => VizPage(),
            "tasks" => TaskPage(),
            "rem" => RemPage(),
            _ => NotePage()
        };
        maxScroll = MathF.Max(0, end + scroll - PH + 24 + footer); if (scrollTo > maxScroll) scrollTo = maxScroll;
        if (goneBack != null) maxScroll += 60;
        c.NoClip(); c.Dx = 0; GoneBar(footer);
        if (footer > 0) desk.ChangeBar(c, ui, 216 + (PW - 216) / 2f, PH - 12, PW - 216 - 48, true);

        // Top Content Header (title + inline search + Close); what is rarely needed waits under "More" in its own section
        string title = searchText.Trim() != "" ? T("Пошук", "Search") : page switch { "clock" => T("Годинник", "Clock"), "viz" => T("Звук і спектр", "Sound & visuals"), "widlook" => T("Віджети", "Widgets"), "tasks" or "rem" or "note" => T("Мої записи", "My notes"), _ => Array.Find(menu, m => m.id == page).n ?? "Yamato" };
        c.Text(title, 244, 44, Theme.TypeTitleLg.Size, Theme.InkPrimary, Theme.TypeTitleLg.Weight, 0, 228);
        DrawSearchBox(PW - 444, 16, 222, 34);
        Theme.Button(c, ui, "peek", PW - 214, 16, 154, 34, T("Перегляд столу", "View desktop"), () => Shrink(true), Ico.Eye);   // look at the desktop before the settings are closed

        float q = ui.Button(c, "close", PW - 52, 16, 34, 34, Close); c.Dot(PW - 35, 33, 17, Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, q)); c.Icon(Ico.Close, PW - 44, 24, 18, Theme.InkPrimary);
        FocusRing();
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

    /// <summary>the rarely needed settings of a page wait under one "More" row (a search hit for one of them opens it)</summary>
    readonly HashSet<string> more = new();
    internal void OpenMore(string pg) => more.Add(pg);
    bool More(string pg, ref float y)
    {
        bool open = more.Contains(pg); string t = open ? T("Менше", "Less") : T("Додатково", "More");
        float h = ui.Button(c, "more" + pg, X0, y, WW, 40, () => { if (!more.Remove(pg)) more.Add(pg); View.Dirty = true; });
        c.Rect(X0, y, WW, 40, Theme.RadiusRow, Col.Mix(Theme.BgSurfaceCard, Theme.BgSurfaceHover, h));
        c.Text(t, X0 + 16, y + 25, 13, Theme.InkSecondary, 2, 0, WW - 60);
        c.Icon(open ? Ico.Up : Ico.Down, X0 + WW - 34, y + 11, 18, Theme.InkSecondary);
        y += 48; return open;
    }

    public readonly record struct SearchHit(string Page, string Key, string Title, string Sub, bool Adv, int Rank);
    /// <summary>every setting the user can change: the page and row it lives on (Key = the row id, for the highlight), its words for the search,
    /// Adv = under "More" of its page, Fields = the Config fields it changes (an L1 test checks every setting field of Config is here)</summary>
    internal readonly record struct SettingDef(string Page, string Key, string Ua, string En, string SubUa, string SubEn, string Keys, bool Adv, string Fields = "");
    internal static readonly SettingDef[] Settings =
    {
        new("home", "onb", "Майстер знайомства (Onboarding)", "Run onboarding", "Огляд · старт", "Overview · setup", "onboarding welcome знайомство старт набір", false),
        new("presets", "", "Пресети робочого столу", "Desktop presets", "Пресети", "Presets", "preset set sets ready шаблони стилі набори пресет готовий", false),
        new("wall", "sp", "Живі шпалери: сцена, швидкість, яскравість", "Live wallpapers: scene, speed, brightness", "Шпалери · сцена", "Wallpapers · scene", "wallpaper scene шпалери фон відео швидкість яскравість насиченість", true, "Scene,Own,Fit"),
        new("wall", "rotate", "Улюблені та ротація сцен", "Favourites and rotation", "Шпалери", "Wallpapers", "rotate playlist favourites favorites список улюблені зміна автоматична шпалери", false, "RotateMinutes"),
        new("wall", "dim", "Затемнення фону", "Wallpaper dim", "Шпалери", "Wallpapers", "dim brightness contrast затемнення яскравість", false, "Dim"),
        new("wall:eyes", "eyetap", "Очі: як зіниця реагує на клік", "Eyes: how the pupil answers a click", "Шпалери · очі", "Wallpapers · eyes", "eye eyes pupil click tap naruto anime sharingan око очі зіниця клік натискання аніме наруто шарінган", false, "EyeTap"),
        new("wid", "clean", "Чистий стіл (сховати віджети)", "Clean desktop (hide widgets)", "Віджети", "Widgets", "clean hide widgets чистий стіл сховати віджети", false, "CleanDesktop"),
        new("wid", "allscr", "Віджети на одному чи обох екранах", "Widgets on one or both screens", "Віджети · екрани", "Widgets · screens", "screen monitor both second copy екран монітор обидва другий копія", false),
        new("wid", "wswap", "Поміняти екрани місцями", "Swap the screens", "Віджети · екрани", "Widgets · screens", "swap screen monitor екран монітор поміняти свап", false),
        new("wid", "wedit", "Режим редагування столу", "Edit desktop mode", "Віджети · сітка", "Widgets · grid", "edit mode move resize редагувати перетягування", false),
        new("wid:wx", "wxip", "Місто погоди, °F та IP-геолокація", "Weather city, °F & IP geolocation", "Віджети · погода", "Widgets · weather", "weather city location ip geo fahrenheit погода місто геолокація фаренгейт", false, "WCity,IpGeoConsent,WF"),
        new("wid:pc", "pcdet", "Віджет «Комп’ютер»: детальність і що показувати", "Computer widget: detail and what to show", "Віджети · комп’ютер", "Widgets · computer", "pc cpu gpu ram vram disk net cores процесор відеокарта пам'ять ядра мережа диск", false, "PcDetail,PcShowCores,PcShowVram,PcShowDiskIo,PcShowNet,PcShowProcs"),
        new("widlook", "style", "Стиль віджетів: Графіт, Скло чи Код", "Style of the widgets: Graphite, Glass or Code", "Віджети · вигляд", "Widgets · look", "style glass liquid iphone ios transparent code terminal mono ascii hacker graphite look стиль скло скляний прозорий айфон код термінал моноширинний хакер графіт вигляд", false, "Style"),
        new("widlook", "pal", "Кольори й акценти віджетів", "Widget colours & accents", "Віджети · вигляд", "Widgets · look", "palette color two mono style theme graphite кольори палітра акцент стиль тема вигляд", false, "Palette,C1,C2"),
        new("widlook", "zoom", "Розмір віджетів", "Widget size", "Віджети · вигляд", "Widgets · look", "zoom size scale масштаб розмір віджетів текст більше", false, "Zoom"),
        new("look", "uizoom", "Розмір вікон і меню", "Size of windows and menus", "Вигляд", "Appearance", "zoom size scale text buttons bigger масштаб розмір текст кнопки більше вікно меню", false, "UiZoom"),
        new("wid", "hover", "Підсвітка й кнопки віджетів під мишкою", "Highlight and buttons of widgets under the mouse", "Віджети", "Widgets", "hover highlight toolbar ctrl підсвітка наведення кнопки мишка вимкнути", false, "HoverMode"),
        new("wid:ai", "ailist", "Ліміти ШІ: ChatGPT, Claude, Gemini та інші", "AI limits: ChatGPT, Claude, Gemini and others", "Віджети · ШІ", "Widgets · AI", "ai chatgpt claude gemini copilot grok limit quota chat ші ліміт чат", false, "Ais"),
        new("wall", "tvol", "YouTube: гучність і субтитри", "YouTube: volume and captions", "Шпалери", "Wallpapers", "youtube volume sound mute captions subtitles ютуб звук гучність субтитри", false, "TubeVol,TubeCc"),
        new("ctrl", "edhk", "Гаряча клавіша редагування столу", "Edit desktop hotkey", "Керування і панелі", "Controls & panels", "edit hotkey редагувати комбінація клавіша налаштування віджетів", false, "EditHotkey"),
        new("widlook", "glow", "Кольорове світіння карток", "Coloured glow of the cards", "Віджети · вигляд", "Widgets · look", "glow світіння скло графіт", false, "Glow"),
        new("widlook", "titles", "Назви під віджетами", "Titles under widgets", "Віджети · вигляд", "Widgets · look", "titles назви підписи", false, "Titles"),
        new("clock", "h12", "Годинник: вигляд, 12/24 год і секунди", "Clock look, 12/24h & seconds", "Годинник", "Clock", "clock годинник 12 24 seconds секунди вигляд часу", false, "ClockLook,H12,Sec"),
        new("viz", "viz", "Спектр звуку й реакція шпалер", "Audio spectrum & music reaction", "Вигляд · звук", "Appearance · sound", "spectrum equalizer bars sound music спектр візуалізація звук музика", false, "VizStyle,WallMusic"),
        new("viz", "vizn", "Спектр: де, кольори, висота, смужки, чутливість", "Spectrum: where, colours, height, bars, gain", "Вигляд · звук · додатково", "Appearance · sound · more", "fft gain sensitivity opacity bars height position смужки чутливість прозорість висота", true, "VizPos,VizCol,VizMirror,VizH,VizCount,VizGain,VizAlpha"),
        new("prof", "pnew", "Мої столи й автоперемикання", "My desktops & auto switching", "Мої столи", "My desktops", "profile profiles set game auto duplicate профілі набори ігри робота автоперемикання", false),
        new("ctrl", "palhk", "Гаряча клавіша пошуку (Alt+Space, Ctrl+Alt+Y)", "Search hotkey (Alt+Space, Ctrl+Alt+Y)", "Керування і панелі", "Controls & panels", "alt+space ctrl+alt+y command palette hotkey палітра пошук комбінація", false, "PaletteHotkey"),
        new("ctrl", "qphk", "Гаряча клавіша Quick Panel і трей", "Quick Panel hotkey & tray", "Керування і панелі", "Controls & panels", "quick panel control center швидка панель трей", false, "QuickPanelHotkey"),
        new("ctrl", "corner", "Кутовий тригер Quick Panel", "Bottom-right corner trigger", "Керування і панелі", "Controls & panels", "corner trigger кут тригер", false, "CornerTrigger"),
        new("ctrl", "altsp", "Alt+Space для пошуку", "Alt+Space search", "Керування · додатково", "Controls · more", "alt+space opt-in пошук", true, "AltSpaceOptIn"),
        new("ctrl", "wink", "Перехоплення клавіші Win (Пуск)", "Intercept Windows key", "Керування · додатково", "Controls · more", "win key start menu пуск клавіша він", true, "WinKeyOptIn"),
        new("sys", "lang", "Мова інтерфейсу (Українська / English)", "Interface language", "Система · мова", "System · language", "language uk en мова українська english", false, "En"),
        new("sys", "auto", "Запускати разом із системою", "Start with the system", "Система · запуск", "System · startup", "autostart автозапуск windows boot старт", false),
        new("look", "uitheme", "Тема панелі", "Settings theme", "Вигляд", "Appearance", "світла темна тема акцент light dark accent", false, "LightPanel,AutoAccent"),
        new("look", "uiskin", "Стиль вікон і меню: звичайний, скляні меню чи Код", "Style of windows and menus: usual, glass menus or Code", "Вигляд", "Appearance", "style glass code terminal mono menu window search interface стиль скло код термінал меню вікна пошук інтерфейс", false, "Skin"),
        new("power", "mode", "Якість, баланс та економія", "Quality, balance and eco", "Продуктивність", "Performance", "power mode режим якість баланс еко пам’ять cpu", false),
        new("rules", "rules", "Автоматизація наборів", "Workspace automation", "Автоматизація", "Automation", "rules schedule time автоматизація профілі час розклад умови", false),
        new("saver", "saveFps", "Економія одним натисканням", "One-click power saver", "Економія", "Power saver", "battery laptop energy silent asus tuf g-helper nvidia eco intel rtss fps gpu ноутбук ігри енергозбереження відеокарта тихий", false, "SaverFps,SaverLite,SaverWindows,SaverSilent,SaverGpu,GameLimit"),
        new("saver", "save60", "Частота екрана · 60 Гц", "Display refresh rate · 60 Hz", "Економія", "Power saver", "60hz 60гц герцовка дисплей екран частота ноутбук monitor refresh laptop", false, "Saver60Hz"),
        new("power", "lite", "Легке скло (Lite Glass)", "Lite Glass mode", "Система · продуктивність", "System · performance", "lite glass blur gpu слабкий ноутбук без розмиття", false, "LiteGlass"),
        new("power", "rmot", "Зменшення руху (Reduced Motion)", "Reduced Motion", "Система · продуктивність", "System · performance", "reduced motion animation анімація рух плавність", false, "ReducedMotion"),
        new("power", "eco", "Економія на батареї", "Save the battery", "Система · продуктивність", "System · performance", "eco battery laptop батарея ноутбук економія", false, "Eco"),
        new("sys", "history", "Приватність і локальна історія", "Privacy and local history", "Система", "System", "privacy activity apps files приватність історія активність файли", false, "RememberApps,TrackActivity,SearchFiles"),
        new("power", "fps", "Кадрів на секунду (FPS)", "Frames per second (FPS)", "Система · продуктивність", "System · performance", "fps 30 60 120 240 кадри частота", false, "Fps"),
        new("sys", "sync", "Кілька моніторів: спільна чи окрема сцена", "Several monitors: one scene or each its own", "Система · монітори", "System · monitors", "monitor multi sync монітор кілька екранів", false, "Sync"),
        new("sys", "upd", "Перевірити оновлення (GitHub Releases, SHA-256)", "Check for updates (GitHub Releases, SHA-256)", "Система · оновлення", "System · updates", "update updates version release github оновлення версія реліз", false),
        new("sys", "upauto", "Повідомляти про нові версії", "Tell me about new versions", "Система · оновлення", "System · updates", "update notice automatic new version check оновлення нова версія сповіщення плашка автоматично перевірка", false, "UpdateCheck"),
        new("sys", "diag", "Зберегти діагностику (без приватних даних)", "Export privacy-safe diagnostics", "Система · діагностика", "System · diagnostics", "diag crash log report backup діагностика звіт збій резервна копія", false),
        new("sys", "rst", "Скинути налаштування", "Reset to defaults", "Система · небезпечна зона", "System · danger zone", "reset defaults скинути заводські", false),
        new("tasks", "tasks", "Список задач", "Tasks checklist", "Мої записи", "My notes", "tasks todo add edit задачі справи додати редагувати", false),
        new("tasks", "tplace", "Задачі: куди йдуть нові й зроблені", "Tasks: where new and completed ones go", "Мої записи · задачі", "My notes · tasks", "tasks order sort top end completed done hide задачі порядок сортування зроблені ховати згори знизу", true, "TaskLast,TaskDone"),
        new("rem", "rem", "Нагадування", "Reminders", "Мої записи", "My notes", "reminders нагадування календар", false),
        new("note", "note", "Нотатка робочого столу", "Desktop note", "Мої записи", "My notes", "note нотатка текст", false, "Note"),
    };
    /// <summary>Config fields that are state, not settings (the L1 registry test skips them)</summary>
    internal static readonly string[] NotSettings = { "Onboarded", "ConfigRecoveredFromBackup", "ReadFailedWithoutBackup", "TipDrag", "ProfCur", "ProfBack", "WLat", "WLon", "UpdateSeen", "UpdateTold" };
    internal static readonly string[] Pages = { "home", "presets", "wall", "power", "saver", "rules", "wid", "widlook", "look", "clock", "viz", "prof", "ctrl", "sys", "tasks", "rem", "note" };

    public List<SearchHit> SearchSettings(string raw)
    {
        string q = (raw ?? "").Trim();
        var list = new List<SearchHit>();
        if (q == "") return list;
        foreach (SettingDef e in Settings)
        {
            if (e.Key == "save60" && !OperatingSystem.IsWindows()) continue;
            string t = C.En ? e.En : e.Ua;
            string alt = C.En ? e.Ua : e.En;
            int rank = 99;
            if (Shell.Fits(t, q, out int r1)) rank = Math.Min(rank, r1);
            if (Shell.Fits(alt, q, out int r2)) rank = Math.Min(rank, r2 + 1);
            if (Shell.Fits(e.Keys, q, out int r3)) rank = Math.Min(rank, r3 + 2);
            if (rank < 99) list.Add(new SearchHit(e.Page, e.Key, t, T(e.SubUa, e.SubEn), e.Adv, rank));
        }
        if (q.Length >= 2) foreach (var preset in Profiles.Sets)
        {
            if (!preset.Ua.Contains(q, StringComparison.OrdinalIgnoreCase) && !preset.En.Contains(q, StringComparison.OrdinalIgnoreCase)) continue;
            list.Add(new SearchHit("presets", preset.Id, T(preset.Ua, preset.En), T("Пресети · перегляд", "Presets · preview"), false, 0));
        }
        list.Sort((a, b) => a.Rank != b.Rank ? a.Rank - b.Rank : string.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase));
        if (list.Count > 8) list.RemoveRange(8, list.Count - 8);
        return list;
    }

    void ActivateSearchHit(SearchHit h)
    {
        if (h.Adv) more.Add(h.Page.Split(':')[0]);
        searchText = ""; searchCaret = 0; searchSel = 0; searchFocus = false;
        highlightKey = h.Key; highlightUntil = app.Now + 3.5; scrolledToHit = false;
        Go(h.Page);
        if (page == "wall") wallAdjust = h.Key != "eyetap";
        if (page == "presets")
        {
            presetFilter = 0;
            if (Profiles.SetOf(h.Key) != null) InspectPreset(h.Key);
        }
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
            Theme.Row(c, ui, "pshit" + i, X0, y, WW, 48, hit.Title, hit.Sub, Ico.Search, () => ActivateSearchHit(hit), selected: i == searchSel, rightText: hit.Adv ? T("Додатково", "More") : T("Відкрити →", "Open →"));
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

    /* a slider with a number: the number itself can be clicked and typed */
    string numId = "", num = ""; bool numAll; (float lo, float hi, Action<float> set) numFor;
    /// <summary>a slider for a number from lo to hi (step: how it goes while it is dragged). A click on the number lets the user type his own</summary>
    void Num(string id, string n, float val, float lo, float hi, string unit, Action<float> set, ref float y, int step = 1)
    {
        float y0 = y, span = hi - lo;
        Theme.Slide(c, ui, id, X0, y, WW, n, (val - lo) / span, "", f => set(Math.Clamp(lo + MathF.Round(f * span / step) * step, lo, hi)), () => { app.Save(); View.Dirty = true; }, ref y, A, B, nudge: MathF.Max(.05f, step / span));
        NumBox(id, X0 + WW - 72, y0 + 10, 66, val, lo, hi, unit, set); HighlightIf(id, y0, y - y0 - 8);
    }
    void NumBox(string id, float x, float y, float w, float val, float lo, float hi, string unit, Action<float> set)
    {
        bool typing = numId == id; string was = ((int)MathF.Round(val)).ToString();
        float h = ui.Button(c, id + "#", x, y, w, 32, () => { if (numId == id) return; numId = id; num = was; numAll = true; numFor = (lo, hi, set); focusId = ""; searchFocus = false; }), r = x + w - 10, fs = Theme.TypeBodyStrong.Size;
        if (typing) numFor = (lo, hi, set);
        if (typing || h > 0) { c.Rect(x, y, w, 32, 9, Col.A(Theme.BgSurfacePressed, typing ? 1 : h)); c.Line(x, y, w, 32, 9, 1.3f, Col.A(Theme.BorderFocus, typing ? 1 : h * .6f)); }
        float uw = unit == "" ? 0 : c.MeasureT(unit, fs, Theme.TypeBodyStrong.Weight), nw = typing ? c.MeasureT(num, fs, Theme.TypeBodyStrong.Weight) : 0;
        if (typing && numAll) c.Rect(r - uw - nw - 2, y + 6, nw + 4, 20, 4, Theme.AccentCyanSoft); else if (typing) c.Rect(r - uw + .5f, y + 7, 1.5f, 18, 0, Theme.AccentCyan);
        c.TextT((typing ? num : was) + unit, r, y + 21, fs, typing || h > 0 ? Theme.InkPrimary : Theme.InkSecondary, Theme.TypeBodyStrong.Weight, 2);
    }
    /// <summary>a click on the percent of an AI: its number is ready to be typed</summary>
    public void TypeAi(Ai a) { Show("wid:ai"); if (View == null) return; numId = highlightKey = "ai:" + a.Key; highlightUntil = app.Now + 3.5; scrolledToHit = false; num = a.Used.ToString(); numAll = true; numFor = default; View.Dirty = true; }
    void EndNum(bool apply)
    {
        if (numId == "") return; string id = numId; numId = "";
        if (apply && numFor.set != null && int.TryParse(num, out int v)) { var done = BeginAdjustment(id); numFor.set(Math.Clamp(v, numFor.lo, numFor.hi)); app.Save(); done?.Invoke(); }
        if (View != null) View.Dirty = true;
    }

    void AppearanceTabs(ref float y)
    {
        var tabs = new (string id, string label)[]
        {
            ("look", T("Вікна й меню", "Windows & menus")),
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

    static readonly (uint a, uint b)[] pairs = { (0xFF22D3EE, 0xFF8B5CF6), (0xFF7C5CFF, 0xFFFF4F9A), (0xFF3FA9FF, 0xFF62F0C8), (0xFFFF8A4C, 0xFFFFD166), (0xFF38D39F, 0xFFB8F171), (0xFFFF5C7A, 0xFFFFB199), (0xFF00C2D1, 0xFF6C7BFF), (0xFFE8ECF5, 0xFF9AA8C4) };
    float Look()
    {
        float y = 70 - scroll; AppearanceTabs(ref y);
        Pick("uitheme", T("Тема панелі", "Settings theme"), new (string, bool, Action)[] {
            (T("Темна", "Dark"), !C.LightPanel, () => { C.LightPanel = false; app.Save(); }),
            (T("Світла", "Light"), C.LightPanel, () => { C.LightPanel = true; app.Save(); }) }, ref y);
        void Skin(int s) { C.Skin = s; app.Save(); View.Dirty = true; }
        Pick("uiskin", T("Стиль вікон і меню", "Style of windows and menus"), new (string, bool, Action)[] {
            (T("Звичайний", "Usual"), C.Skin == 0, () => Skin(0)), (T("Скляні меню", "Glass menus"), C.Skin == global::Yamato.Look.Glass, () => Skin(global::Yamato.Look.Glass)), (T("Код", "Code"), C.Skin == global::Yamato.Look.Code, () => Skin(global::Yamato.Look.Code)) }, ref y);
        Switch("accent", T("Акцент із палітри столу", "Desktop accent"),
            T("Колір кнопок підлаштовується до шпалер або вибраної пари", "Tint controls using your wallpaper or colour pair"),
            C.AutoAccent, () => { C.AutoAccent = !C.AutoAccent; app.Save(); }, ref y);
        Num("uizoom", T("Розмір вікон і меню", "Size of windows and menus"), C.UiZoom, Config.UiMin, Config.UiMax, "%", v => { if ((int)v != C.UiZoom) { C.UiZoom = (int)v; desk.Arrange(); } }, ref y, 5);
        y += 6;
        Theme.Row(c, ui, "towidlook", X0, y, WW, 56, T("Стиль, кольори й розмір віджетів", "Style, colours and size of the widgets"), T("скло, код чи графіт: лише віджети на столі", "glass, code or graphite: only the widgets on the desktop"), Ico.Grid, () => Go("widlook"), rightText: T("Відкрити →", "Open →")); y += 64;
        return y;
    }
    /// <summary>a small rounded button with a word (and an icon); its width</summary>
    float Chip(string id, string t, string ico, float x, float y, bool on, Action f) => Theme.Chip(c, ui, id, x, y, t, ico, on, f);
    void Pic(string scene, float x, float y, float w, float h, float r, ref bool made)
    {
        if (scene != "own" && thumbs.TryGetValue(Scenes.Find(scene).Key, out Target t)) { c.Image(t.Tex, x, y, w, h, r, 0, 1, 1, 0); return; }
        c.Grad(x, y, w, h, r, Col.A(A, .5f), Col.A(B, .5f), 45); if (scene != "own" && !made) { made = true; Thumb(Scenes.Find(scene)); } if (scene != "own") thumbWant = true;
    }
}
