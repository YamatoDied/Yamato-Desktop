using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Command Palette (620x480 dp, Yamato 2.1 L2 sheet): independent launcher for commands, math, profiles, apps, and files.</summary>
sealed class CommandPalette
{
    public const float Width = 620, Height = 480, Pad = 24;
    const float RowH = 42, RowGap = 2, HeadH = 24, ListTop = 112, ListH = Height - ListTop - 38;

    readonly App app; readonly Desk desk; readonly Shell shell; Config C => app.C;
    double openAt = -100;
    string query = "", builtSig = "", builtFor = "", note = ""; bool mark;   // builtFor: the words and the tab the list belongs to; note: "copied" in the footer; mark: Ctrl+A
    long appsAsked = long.MinValue / 2;
    int sel, filter;   // filter: 0 all, 1 commands, 2 apps, 3 files
    float scroll;

    sealed class Entry
    {
        public int Group;
        public string GroupUa = "", GroupEn = "";
        public string Title = "", Sub = "", Ico = global::Yamato.Ico.Grid, Hint = "";
        public TApp App;
        public Action Run, Beside;   // Beside: Ctrl+Enter
        public string BesideHint = "", Copy = "";   // Copy: Ctrl+C
        public bool Keep;
    }

    readonly struct VisualRow
    {
        public readonly bool IsHeader;
        public readonly string Header;
        public readonly int ItemIndex;
        public readonly float Y, H;
        public VisualRow(string header, float y) { IsHeader = true; Header = header; ItemIndex = -1; Y = y; H = HeadH; }
        public VisualRow(int idx, float y) { IsHeader = false; Header = ""; ItemIndex = idx; Y = y; H = RowH; }
    }

    List<Entry> items = new();
    List<VisualRow> visual = new();
    float contentH;

    public string Query => query;
    public int Sel => sel;
    public int HitCount => items.Count;
    public bool Moving { get; private set; }
    internal string HitTitle(int i) => i >= 0 && i < items.Count ? items[i].Title : "";
    internal int HitGroup(int i) => i >= 0 && i < items.Count ? items[i].Group : -1;
    internal void EnsureBuilt() => Build();

    public CommandPalette(App a, Desk d, Shell s) { app = a; desk = d; shell = s; }

    string L(string uk, string en) => C.T(uk, en);

    public void Open(bool instant = false)
    {
        openAt = instant ? app.Now - 1 : app.Now;
        query = "";
        sel = 0; filter = 0; note = ""; mark = false;
        scroll = 0;
        builtSig = "";
        if (shell.Tasks != null)
        {
            shell.Tasks.Ask("wins");
            if (shell.Tasks.Apps.Count == 0 || Environment.TickCount64 - appsAsked > 60000) { appsAsked = Environment.TickCount64; shell.Tasks.Ask("apps"); }   // a program installed since the start is found too
        }
        if (C.SearchFiles && !app.NoSave) Files.Warm();
        Build();
    }

    public void SetPose(string q, int selected = 0, bool instant = true)
    {
        openAt = instant ? app.Now - 1 : app.Now;
        query = q ?? ""; note = ""; mark = false;
        builtSig = "";
        Build();
        sel = items.Count > 0 ? Math.Clamp(selected, 0, items.Count - 1) : 0;
        EnsureVisible();
    }

    public void Invalidate() => builtSig = "";

    /// <summary>the scale the palette is drawn at: the monitor's own, smaller when it would not fit the work area</summary>
    public static float FitScale(View m)
    {
        float sc = (m.Scale > 0 ? m.Scale : 1) * Desk.UiZoom;
        int ww = m.WW > 0 ? m.WW : m.W, wh = m.WH > 0 ? m.WH : m.H;
        float need = MathF.Max((Height + Pad * 2 + 8) / Math.Max(1, wh), (Width + Pad * 2 + 8) / Math.Max(1, ww));
        return MathF.Max(.5f, MathF.Min(sc, 1 / need));
    }

    public static (int x, int y, int w, int h) PlaceView(View m)
    {
        float sc = FitScale(m);
        int vw = (int)MathF.Ceiling((Width + Pad * 2) * sc);
        int vh = (int)MathF.Ceiling((Height + Pad * 2) * sc);
        int padPx = (int)MathF.Round(Pad * sc);
        int wx = m.WW > 0 ? m.WX : m.X, wy = m.WW > 0 ? m.WY : m.Y, ww = m.WW > 0 ? m.WW : m.W, wh = m.WH > 0 ? m.WH : m.H;
        int cardH = (int)MathF.Round(Height * sc);
        int cx = wx + (ww - (int)MathF.Round(Width * sc)) / 2;
        int cy = wy + (int)MathF.Round(MathF.Max(24 * sc, (wh - cardH) * .22f));
        int vx = Math.Clamp(cx - padPx, m.X, Math.Max(m.X, m.X + m.W - vw));
        int vy = Math.Clamp(cy - padPx, m.Y, Math.Max(m.Y, m.Y + m.H - vh));
        return (vx, vy, vw, vh);
    }

    /// <summary>a row of the palette for a command of the one list (Commands.cs): its words while on or off, and Desk.Command as the action</summary>
    Entry CmdEntry(CommandDef d, int group, string gua, string gen)
    {
        string id = d.Id;
        string hint = id == "edit" && C.EditHotkey != "" ? C.EditHotkey : id == "quickpanel" && C.QuickPanelHotkey != "" ? C.QuickPanelHotkey : group == 0 ? L("Дія", "Action") : L("Команда", "Command");
        return new Entry { Group = group, GroupUa = gua, GroupEn = gen, Title = Commands.Title(desk, d), Sub = Commands.Sub(desk, d), Ico = Commands.IconOf(desk, d), Hint = hint, Keep = d.Keep,
            Run = () => { if (id == "quickpanel") shell.OpenCenter("qp"); else if (id == "panel") desk.Panel.Show(); else desk.Command(id); Invalidate(); } };
    }
    Entry AppEntry(TApp ap, int group, string gua, string gen) => new() { Group = group, GroupUa = gua, GroupEn = gen, Title = ap.Name, Sub = L("Програма", "Application"), App = ap, Hint = L("Запуск", "Launch"), Run = () => shell.RunApp(ap.Path) };
    Entry FileEntry(string n, string path, string where, bool dir, bool proj, int group, string gua, string gen) => new()
    {
        Group = group, GroupUa = gua, GroupEn = gen, Title = n, Sub = where, Ico = proj ? Ico.Layers : dir ? Ico.Folder : Ico.File, Copy = path, Hint = proj ? L("Проєкт", "Project") : dir ? L("Папка", "Folder") : L("Файл", "File"),
        Run = () => shell.OpenFile(path), Beside = () => shell.OpenBeside(path, proj), BesideHint = proj ? L("термінал", "terminal") : L("показати в папці", "show in folder")
    };
    Entry WinEntry(TWin w, TGroup g)
    {
        TApp ap = null; if (g != null) { foreach (string id in g.Pins) if ((ap = shell.Tasks.Apps.Find(a => a.Id == id)) != null) break; ap ??= new TApp { Id = "w" + g.Id, Name = g.Name, Path = g.Path }; }
        return new() { Group = 7, GroupUa = "ВІДКРИТІ ВІКНА", GroupEn = "OPEN WINDOWS", Title = w.Title, Sub = (g != null && g.Name != "" ? g.Name : L("Вікно", "Window")) + (w.Min ? L(" · згорнуте", " · minimized") : ""), App = ap, Ico = Ico.Grid, Hint = L("Перейти", "Switch"), Run = () => shell.Tasks?.Do("show", w.H) };
    }
    /// <summary>"localhost:3000", the page a project is tried on</summary>
    static bool IsLocal(string q) => System.Text.RegularExpressions.Regex.IsMatch(q, @"^(http://)?(localhost|127\.0\.0\.1)(:\d{2,5})?(/\S*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    /// <summary>"2026-12-24" is the name of a file or a day, not a subtraction</summary>
    internal static bool IsDate(string q) => System.Text.RegularExpressions.Regex.IsMatch(q, @"^(19|20)\d\d-(0?[1-9]|1[0-2])(-\d{0,2})?$");
    /// <summary>"youtube.com" is an address, "notes.txt" is not</summary>
    internal static bool IsSite(string q) => IsLocal(q) || System.Text.RegularExpressions.Regex.IsMatch(q, @"^(https?://)?([\w-]+\.)+(com|net|org|ua|io|dev|gg|tv|me|app|ai|co|edu|info)(/\S*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    static string Results(int n, bool en)
    {
        if (en) return n == 1 ? "result" : "results";
        int d = n % 10, h = n % 100; return d == 1 && h != 11 ? "результат" : d is >= 2 and <= 4 && h is < 12 or > 14 ? "результати" : "результатів";
    }
    void Build()
    {
        TaskSys T = shell.Tasks;
        string q = query.Trim();
        static int Of(object o) => o == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);   // the lists are replaced as a whole when something changes
        string sig = $"{Of(T?.Apps)}|{Of(T?.Wins)}|{filter}|{q}|{Files.Gen}|{AppUse.Ver}|{C.RememberApps}|{C.SearchFiles}|{C.Profs.Count}|{C.Scene}|{C.Places.Count}|{C.ProfCur}|{C.CleanDesktop}|{app.BgPaused}|{desk.EditMode}|{C.En}";
        if (sig == builtSig) return;
        builtSig = sig;
        string about = filter + "|" + q; Entry old = about == builtFor && sel > 0 && sel < items.Count ? items[sel] : null; builtFor = about;

        var list = new List<Entry>();
        if (q.StartsWith("+") && q.Length > 1 && q.Substring(1).Trim().Length > 0)
        {
            string task = q.Substring(1).Trim();
            list.Add(new Entry { Group = 1, GroupUa = "ШВИДКИЙ ВВІД", GroupEn = "QUICK ADD", Title = L("Додати задачу: ", "Add task: ") + task, Sub = L("Enter — у список задач на столі", "Enter adds it to the desktop task list"), Ico = Ico.Plus, Hint = L("Задача", "Task"), Run = () => { C.Tasks.Add(task); C.Done.Add(false); app.Save(); app.Changed(); } });
        }
        else if (q == "")
        {
            // What you really use comes first: Enter on an empty search goes back to it. Before there is anything to remember: the actions, then the programs
            var recent = new List<(float use, Entry e)>();
            if (C.RememberApps)
            {
                foreach (TApp ap in shell.FoundApps("")) { float use = AppUse.Score(ap.Path); if (use > 0) recent.Add((use, AppEntry(ap, 3, "НЕЩОДАВНЄ", "RECENT"))); }
                if (C.SearchFiles) foreach (var r in Files.Recent(8)) recent.Add((r.use, FileEntry(r.n, r.p, r.where, r.dir, r.proj, 3, "НЕЩОДАВНЄ", "RECENT")));
                recent.Sort((x, y) => y.use.CompareTo(x.use));
                for (int i = 0; i < recent.Count && i < 7; i++) list.Add(recent[i].e);
            }
            foreach (string cid in Commands.PaletteQuick) { CommandDef d = Commands.Get(cid); list.Add(CmdEntry(d, 0, "ШВИДКІ ДІЇ", "QUICK ACTIONS")); }
            if (recent.Count == 0)
            {
                int n = 0;
                foreach (TApp ap in shell.FoundApps("")) { if (n++ >= 4) break; list.Add(AppEntry(ap, 3, "ПРОГРАМИ", "APPLICATIONS")); }
                if (!C.RememberApps) list.Add(new Entry { Group = 6, GroupUa = "НЕЩОДАВНЄ", GroupEn = "RECENT", Title = L("Показувати тут те, що я відкриваю", "Show here what I open"), Sub = L("Лише на цьому ПК · вимикається в налаштуваннях", "Only on this PC · can be turned off in Settings"), Ico = Ico.Clock, Hint = L("Увімкнути", "Turn on"), Keep = true, Run = () => { C.RememberApps = true; app.Save(); Invalidate(); } });
            }
        }
        else
        {
            // 0) A link to a YouTube video, or "youtube something": the wallpaper
            if (app.P.TubeOk && filter <= 1)
            {
                string tid = Tube.IdOf(q);
                if (tid != "") list.Add(new Entry { Group = 1, GroupUa = "ВІДЕО З YOUTUBE", GroupEn = "YOUTUBE VIDEO", Title = L("Поставити це відео шпалерами", "Set this video as the wallpaper"), Sub = L("Грає без звуку, по колу", "Plays without sound, on repeat"), Ico = Ico.Play, Hint = L("Шпалери", "Wallpaper"), Run = () => desk.SetTube(tid, "") });
                else if (System.Text.RegularExpressions.Regex.Match(q, @"^(?:youtube|ютуб|yt)\s+(\S.*)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase) is { Success: true } ym)
                {
                    string words = ym.Groups[1].Value.Trim();
                    list.Add(new Entry { Group = 1, GroupUa = "ВІДЕО З YOUTUBE", GroupEn = "YOUTUBE VIDEO", Title = L("Знайти відео для шпалер: ", "Find a video for the wallpaper: ") + words, Sub = L("Вікно YouTube з кнопкою «Поставити шпалерами»", "A YouTube window with a Set as wallpaper button"), Ico = Ico.Play, Hint = "YouTube", Run = () => app.P.BrowseTube(shell.Center?.Mon ?? app.Views.Find(v => v.Main), C.En, words) });
                }
            }

            // 1) Math calculator (a leading "=" forces it: "= 18*4")
            bool forceCalc = q.StartsWith("=");
            string expr = forceCalc ? q.Substring(1).Trim() : q;
            if (expr.Length > 0 && (forceCalc || !IsDate(expr)) && expr.IndexOfAny("0123456789".ToCharArray()) >= 0 && (forceCalc || expr.IndexOfAny(new[] { '+', '*', '/', '×', '÷', '−', '%', '^' }) >= 0 || expr.IndexOf('-', 1) >= 0))
            {
                double r = Calc.Eval(expr);
                if (!double.IsNaN(r) && !double.IsInfinity(r))
                {
                    string s = Calc.Nice(r);
                    list.Add(new Entry
                    {
                        Group = 1, GroupUa = "ОБЧИСЛЕННЯ", GroupEn = "CALCULATOR",
                        Title = "= " + s,
                        Sub = L("Enter — продовжити обчислення з цим числом", "Enter to continue calculating from result"),
                        Ico = Ico.Sum, Hint = "Calc", Keep = true, Copy = (C.En ? s.Replace(",", ".") : s).Replace(" ", "").Replace("−", "-"),
                        Run = () => { query = r.ToString("R", System.Globalization.CultureInfo.InvariantCulture); sel = 0; scroll = 0; Invalidate(); }
                    });
                }
            }

            // 2) Commands, profiles & settings
            var cmds = new List<(int rank, Entry e)>(); var find = new Query(q);
            void TryCmd(string name, string keys, Entry e, int later = 0)   // later: wallpapers and widgets wait behind the programs
            {
                if (find.Hit(name, out int r) || find.Hit(keys, out r) && r <= 1 && (r += 3) > 0) cmds.Add((r + later, e));
            }
            const string gu = "КОМАНДИ Й НАЛАШТУВАННЯ", ge = "COMMANDS & SETTINGS";
            foreach (CommandDef d in Commands.All) { if (d.Id == "palette") continue; CommandDef dd = d; TryCmd(Commands.Title(desk, dd) + " " + L(dd.Ua, dd.En), dd.Keys, CmdEntry(dd, 2, gu, ge)); }

            if (app.P.TubeOk) TryCmd(L("Відео з YouTube шпалерами", "YouTube video as the wallpaper"), "youtube ютуб yt video відео wallpaper шпалери", new Entry { Group = 2, GroupUa = gu, GroupEn = ge, Title = L("Відео з YouTube шпалерами", "YouTube video as the wallpaper"), Sub = L("Знайти відео й поставити його на стіл", "Find a video and put it on the desktop"), Ico = Ico.Play, Hint = "YouTube", Run = () => app.P.BrowseTube(shell.Center?.Mon ?? app.Views.Find(v => v.Main), C.En, "") });
            if (app.Views.Count > 1 && C.Places.Count > 0)
            {
                bool two = app.Views.Count == 2; string all = two ? L("Усі віджети на обох екранах", "All widgets on both screens") : L("Усі віджети на всіх екранах", "All widgets on all screens"), swap = L("Поміняти екрани місцями", "Swap the screens");
                TryCmd(all, "screen monitor both widgets екран монітор обидва віджети", new Entry { Group = 2, GroupUa = gu, GroupEn = ge, Title = all, Sub = L("Кожен екран матиме свою копію", "Every screen gets its own copy"), Ico = Ico.Screen, Hint = L("Екрани", "Screens"), Run = () => desk.ShowOn(C.Places, null) });
                TryCmd(swap, "swap screens monitors widgets екран монітор віджети поміняти", new Entry { Group = 2, GroupUa = gu, GroupEn = ge, Title = swap, Sub = L("Віджети одного екрана переходять на інший", "The widgets of one screen go to the other"), Ico = Ico.Screen, Hint = L("Екрани", "Screens"), Run = () => desk.SwapScreens() });
            }
            foreach (var qitem in desk.Prof.QuickItems(int.MaxValue))
            {
                var qi = qitem;
                TryCmd(qi.Name, L("профіль", "profile") + " " + qi.Name, new Entry
                {
                    Group = 2, GroupUa = gu, GroupEn = ge, Title = qi.Name,
                    Sub = qi.Active ? L("Активний профіль", "Active profile") : L("Перемкнути профіль", "Switch desktop profile"),
                    Ico = qi.Icon, Hint = L("Профіль", "Profile"),
                    Run = () => { if (qi.Existing != null) desk.Prof.Go(qi.Existing); else desk.Prof.ApplySet(qi.TplId); }
                });
            }
            foreach (var (id, ico, ua, en, keys) in Shell.Pages)
            {
                string pid = id;
                TryCmd(L(ua, en), keys, new Entry { Group = 2, GroupUa = gu, GroupEn = ge, Title = L(ua, en), Sub = L("Сторінка налаштувань", "Settings page"), Ico = ico, Hint = L("Розділ", "Page"), Run = () => desk.Panel.Show(pid) });
            }
            foreach (var d in Scenes.All)
            {
                string k = d.Key;
                TryCmd(C.En ? d.En : d.Ua, L("шпалери", "wallpaper") + " " + d.Key, new Entry { Group = 2, GroupUa = gu, GroupEn = ge, Title = C.En ? d.En : d.Ua, Sub = C.Scene == k ? L("Активні шпалери", "Active wallpaper") : L("Застосувати шпалери", "Apply wallpaper"), Ico = Ico.Picture, Hint = L("Сцена", "Scene"), Keep = true, Run = () => { desk.SelectScene(k); Invalidate(); } }, 3);
            }
            foreach (Widget w in Widget.All)
            {
                string wk = w.Key; bool on = desk.Has(wk);
                TryCmd(C.En ? w.En : w.Ua, L("віджет", "widget") + " " + wk, new Entry { Group = 2, GroupUa = gu, GroupEn = ge, Title = C.En ? w.En : w.Ua, Sub = on ? L("На столі · Enter прибере", "On desktop · Enter removes") : L("Немає · Enter додасть", "Enter to add widget"), Ico = w.Icon, Hint = L("Віджет", "Widget"), Keep = true, Run = () => { desk.Toggle(wk); Invalidate(); } }, 3);
            }

            // 3) Programs, 4) projects and files. The section with the best match goes first, so Enter starts what was meant
            cmds.Sort((x, y) => x.rank - y.rank);
            var apps = shell.FoundApps(q); var files = C.SearchFiles ? Files.Find(q, filter == 3 ? 14 : 6, C.RememberApps) : new();
            var parts = new List<(float key, List<Entry> part)>();
            if (apps.Count > 0)
            {
                if (!find.Hit(apps[0].Name, out int r)) r = 8; var part = new List<Entry>();
                for (int i = 0; i < apps.Count && i < (filter == 2 ? 14 : 6); i++) part.Add(AppEntry(apps[i], 3, "ПРОГРАМИ", "APPLICATIONS"));
                parts.Add((r - (C.RememberApps && AppUse.Score(apps[0].Path) > 0 ? .5f : 0), part));
            }
            var wins = shell.FoundWindows(find, filter == 2 ? 10 : 4);
            if (wins.Count > 0)
            {
                var part = new List<Entry>(); foreach (var w in wins) part.Add(WinEntry(w.w, w.g));
                parts.Add((wins[0].r + .1f, part));
            }
            if (files.Count > 0)
            {
                var part = new List<Entry>(); foreach (var f in files) part.Add(FileEntry(f.n, f.p, f.where, f.dir, f.proj, 4, "ПРОЄКТИ Й ФАЙЛИ", "PROJECTS & FILES"));
                parts.Add((files[0].r + (files[0].proj ? .2f : .6f), part));
            }
            if (cmds.Count > 0)
            {
                int max = filter == 1 ? 14 : parts.Count == 0 ? 10 : 4; var part = new List<Entry>();
                for (int i = 0; i < cmds.Count && i < max; i++) part.Add(cmds[i].e);
                parts.Add((cmds[0].rank + .4f, part));
            }
            parts.Sort((x, y) => x.key.CompareTo(y.key));
            foreach (var p in parts) list.AddRange(p.part);

            // 5) Nothing here is a dead end: the browser is the last row. The words leave this PC only when it is chosen
            if (filter == 0 && !forceCalc)
            {
                bool site = IsSite(q); string url = site ? (q.Contains("://") ? q : (IsLocal(q) ? "http://" : "https://") + q) : "https://www.google.com/search?q=" + Uri.EscapeDataString(q);
                var web = new Entry { Group = 5, GroupUa = "ІНТЕРНЕТ", GroupEn = "WEB", Title = site ? L("Відкрити ", "Open ") + q : L("Шукати в Google: ", "Search Google: ") + q, Sub = L("Відкриється у браузері", "Opens in the browser"), Ico = Ico.Search, Copy = site ? url : "", Hint = L("Браузер", "Browser"), Run = () => app.P.OpenUrl(url) };
                if (site) list.Insert(0, web); else list.Add(web);
            }
        }
        if (filter == 1) list = list.FindAll(x => x.Group <= 2);
        else if (filter == 2) list = list.FindAll(x => x.Group is 3 or 7);
        else if (filter == 3) list = list.FindAll(x => x.Group == 4);
        items = list;
        if (old != null)   // the same words, but a file or a window was found meanwhile: the chosen row stays chosen, so Enter opens what was picked
        {
            int same = items.FindIndex(x => x.Group == old.Group && x.Title == old.Title && x.Sub == old.Sub && x.Copy == old.Copy); if (same < 0) same = items.FindIndex(x => x.Group == old.Group && x.Title == old.Title);
            if (same >= 0) sel = same;
        }
        sel = items.Count > 0 ? Math.Clamp(sel, 0, items.Count - 1) : 0;

        var rows = new List<VisualRow>();
        float y = 0;
        int curGroup = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].Group != curGroup)
            {
                curGroup = items[i].Group;
                if (rows.Count > 0) y += 4;
                rows.Add(new VisualRow(L(items[i].GroupUa, items[i].GroupEn), y));
                y += HeadH;
            }
            rows.Add(new VisualRow(i, y));
            y += RowH + RowGap;
        }
        visual = rows;
        contentH = y;
        EnsureVisible();
    }

    void EnsureVisible()
    {
        if (items.Count == 0) { scroll = 0; return; }
        foreach (VisualRow r in visual)
        {
            if (r.IsHeader || r.ItemIndex != sel) continue;
            float topPad = r.ItemIndex == 0 ? 0 : HeadH;
            if (r.Y - topPad < scroll) scroll = MathF.Max(0, r.Y - topPad);
            else if (r.Y + r.H > scroll + ListH) scroll = MathF.Max(0, r.Y + r.H - ListH);
            break;
        }
        float maxScroll = MathF.Max(0, contentH - ListH);
        scroll = Math.Clamp(scroll, 0, maxScroll);
    }

    public void Draw(View v, Canvas c, Ui ui)
    {
        shell.UploadIcons();
        Build();

        var (a, b) = desk.Colors(v.Mon);
        double dur = C.ReducedMotion ? .08 : .14;
        float k = Math.Clamp((float)((app.Now - openAt) / dur), 0, 1);
        float e = 1 - (1 - k) * (1 - k);
        Moving = k < 1;
        if (Moving) v.Slide = true;

        float px = Pad, py = Pad + (C.ReducedMotion ? 0 : (1 - e) * 10);
        c.Alpha = e;
        Theme.SurfaceL2(c, px, py, Width, Height, Theme.RadiusOverlay, a, b, C.LiteGlass, C.Glow);
        ui.Button(c, "cpsheet", px, py, Width, Height, null);

        // Search input box (46 dp)
        float fx = px + 16, fy = py + 16, fw = Width - 32, fh = 46;
        c.Rect(fx, fy, fw, fh, Theme.RadiusSlab, Theme.BgAbyss);
        c.Line(fx, fy, fw, fh, Theme.RadiusSlab, 1.2f, Theme.BorderFocus);
        c.Icon(Ico.Search, fx + 14, fy + 14, 18, Theme.AccentCyan);

        string hkText = string.IsNullOrWhiteSpace(C.PaletteHotkey) ? "Ctrl+Alt+Y" : C.PaletteHotkey;
        float badgeW = query == "" ? c.Measure(hkText, 10.5f, Theme.MonoW) + 18 : 26;
        float bx = fx + fw - badgeW - 10;
        float maxText = bx - (fx + 44) - 8;

        if (query == "")
        {
            c.Rect(fx + 43, fy + 13, 2, 20, 1, Theme.AccentCyan);
            c.Text(L("Програма, проєкт, файл або 2+2*5…", "An app, a project, a file or 2+2*5…"), fx + 48, fy + 28, 14.5f, Theme.InkMuted, 1, 0, maxText);
            c.Rect(bx, fy + 11, badgeW, 24, Theme.RadiusKey, Theme.BgAbyss);
            c.Line(bx, fy + 11, badgeW, 24, Theme.RadiusKey, 1, Theme.BorderHairline);
            c.Text(hkText, bx + badgeW / 2, fy + 27, 10.5f, Theme.InkSecondary, Theme.MonoW, 1);
        }
        else
        {
            if (mark) c.Rect(fx + 42, fy + 11, MathF.Min(c.Measure(query, 14.5f, 2), maxText) + 4, 24, 4, Col.A(Theme.AccentCyan, .3f));
            float tw = c.Text(query, fx + 44, fy + 28, 14.5f, Theme.InkPrimary, 2, 0, maxText);
            c.Rect(fx + 45 + MathF.Min(tw, maxText), fy + 13, 2, 20, 1, Theme.AccentCyan);
            float chv = ui.Button(c, "cpclr", bx - 2, fy + 9, 28, 28, () => { query = ""; sel = 0; scroll = 0; Invalidate(); });
            c.Dot(bx + 12, fy + 23, 12, Col.A(Theme.BgSurfaceHover, .6f + chv * .4f));
            c.Icon(Ico.Close, bx + 5, fy + 16, 14, Theme.InkSecondary);
        }

        // Filter rail: one hairline slab with four segments (the lit one carries the 3 px datum tick). Prefixes: "=" calculator, "+" new task.
        {
            string[] tabs = { L("Усі", "All"), L("Команди", "Commands"), L("Програми", "Apps"), L("Файли", "Files") };
            float tx0 = px + 16, ty0 = py + 70, tw0 = 4 * 92 + 8, th0 = 28;
            c.Rect(tx0, ty0, tw0, th0, Theme.RadiusSlab, Theme.SlabFill); c.Line(tx0, ty0, tw0, th0, Theme.RadiusSlab, 1, Theme.SlabHairline);
            for (int i = 0; i < 4; i++)
            {
                int fi = i; float sx = tx0 + 4 + i * 92; bool on = filter == i;
                float th = ui.Button(c, "cptab" + i, sx, ty0 + 2, 92, th0 - 4, () => { filter = fi; sel = 0; scroll = 0; Invalidate(); });
                if (on) { c.Rect(sx, ty0 + 2, 92, th0 - 4, Theme.RadiusSlab - 1, Theme.AccentCyanSoft); c.Rect(sx + 14, ty0 + th0 - 2 - Theme.DatumTick + 1, 92 - 28, Theme.DatumTick, 1.5f, Theme.AccentCyan); }
                else if (th > 0) c.Rect(sx, ty0 + 2, 92, th0 - 4, Theme.RadiusSlab - 1, Theme.BgSurfaceHover);
                c.Text(tabs[i], sx + 46, ty0 + 19, 11.5f, on ? Theme.InkPrimary : Theme.InkSecondary, on ? 2 : 1, 1, 86);
            }
            string tip = filter == 0 ? "=  2+2*5   ·   +  " + L("нова задача", "new task") : "";
            if (tip != "") c.Text(tip, px + Width - 18, ty0 + 19, 10.5f, Theme.InkMuted, Theme.MonoW, 2, Width - tw0 - 40, 0.2f);
        }
        c.Rect(px + 16, py + 106, Width - 32, 1, .5f, Theme.BorderHairline);

        // Grouped results viewport
        float lx = px + 14, ly = py + ListTop, lw = Width - 28;
        c.Clip(lx, ly, lw, ListH);
        if (items.Count == 0)
        {
            bool needQ = filter == 3 && query.Trim() == "";
            c.Text(needQ ? L("Введіть назву файлу", "Type a file name") : L("Нічого не знайдено", "Nothing found"), px + Width / 2, ly + ListH * .44f, 15, Theme.InkPrimary, 2, 1);
            c.Text(L("Спробуйте команду, ім'я програми чи вираз (= 18*4, + нова задача)", "Try a command, app name, or expression (= 18*4, + new task)"), px + Width / 2, ly + ListH * .54f, 12, Theme.InkMuted, 1, 1, Width - 40);
        }
        else
        {
            foreach (VisualRow r in visual)
            {
                float ry = ly + r.Y - scroll;
                if (ry + r.H < ly || ry > ly + ListH) continue;
                if (r.IsHeader)
                {
                    c.Text(r.Header, lx + 8, ry + 16, 10.5f, Theme.InkMuted, 2, 0, lw - 16, 1.0f);
                    continue;
                }
                int idx = r.ItemIndex;
                Entry it = items[idx];
                bool selected = idx == sel;
                float hv = ui.Button(c, "cp" + idx, lx, ry, lw - 6, RowH, () => Activate(idx));
                if (selected || hv > 0)
                {
                    c.Rect(lx, ry, lw - 6, RowH, Theme.RadiusSlab, selected ? Theme.AccentCyanSoft : Theme.BgSurfaceHover);
                    if (selected) c.Rect(lx, ry + 6, Theme.DatumTick, RowH - 12, 1.5f, Theme.AccentCyan);   // the 3 px datum tick of the active row
                }

                if (it.App != null)
                {
                    uint tex = shell.AppTex(it.App);
                    if (tex != 0) shell.DrawAppIcon(c, it.App.Id, tex, lx + 8, ry + 6, 30);
                    else
                    {
                        c.Grad(lx + 8, ry + 6, 30, 30, 8, Col.Mix(a, Theme.BgBase, .3f), Theme.BgSurfaceCard, 60);
                        c.Text(it.Title.Substring(0, 1).ToUpperInvariant(), lx + 23, ry + 26, 14, Theme.InkPrimary, 3, 1);
                    }
                }
                else
                {
                    c.Rect(lx + 8, ry + 6, 30, 30, Theme.RadiusSlab, selected ? Col.A(Theme.AccentCyan, .24f) : Theme.BgSurfaceSubtle);
                    c.Icon(it.Ico, lx + 15, ry + 13, 16, selected ? Theme.AccentCyan : Theme.InkSecondary);
                }

                float hintW = it.Hint != "" ? Math.Clamp(c.Measure(it.Hint, 10f, Theme.MonoW) + 16, 40, 96) : 0;
                float titleW = lw - 60 - (hintW > 0 ? hintW + 12 : 12);
                c.Text(it.Title, lx + 48, ry + 19, 13.5f, Theme.InkPrimary, selected ? 2 : 1, 0, titleW);
                c.Text(it.Sub, lx + 48, ry + 34, 11.2f, Theme.InkSecondary, 1, 0, titleW);
                if (hintW > 0)
                {
                    float hx = lx + lw - 12 - hintW;
                    c.Rect(hx, ry + 10, hintW, 22, Theme.RadiusKey, selected ? Col.A(Theme.AccentCyan, .2f) : Theme.BgAbyss);
                    c.Text(it.Hint, hx + hintW / 2, ry + 25, 10f, selected ? Theme.AccentCyan : Theme.InkMuted, Theme.MonoW, 1, hintW - 8);
                }
            }
        }
        c.NoClip();

        // Scroll indicator
        if (contentH > ListH)
        {
            float th = MathF.Max(28, ListH * (ListH / contentH));
            float ty = ly + (ListH - th) * (scroll / (contentH - ListH));
            c.Rect(px + Width - 10, ly, 3, ListH, 1.5f, Theme.BorderHairline);
            c.Rect(px + Width - 10, ty, 3, th, 1.5f, Theme.AccentCyan);
        }

        // Footer
        float fty = py + Height - 36;
        c.Rect(px + 16, fty, Width - 32, 1, .5f, Theme.BorderHairline);
        string left = items.Count + " " + Results(items.Count, C.En) + (Files.Busy ? L(" · індексація…", " · scanning files…") : "");
        c.Text(left, px + 18, fty + 22, 10.5f, Theme.InkMuted, Theme.MonoW, 0, 190);
        string beside = sel < items.Count ? items[sel].BesideHint : ""; bool sum = sel < items.Count && items[sel].Ico == Ico.Sum;
        c.Text(note != "" ? note : sum ? L("Ctrl+C копіювати · Enter рахувати далі · Esc закрити", "Ctrl+C copy · Enter keep counting · Esc close") : beside != "" ? "Ctrl+Enter " + beside + L(" · Enter відкрити · Esc закрити", " · Enter open · Esc close") : L("↑↓ вибір · Tab секція · Enter запуск · Esc закрити", "↑↓ pick · Tab section · Enter run · Esc close"), px + Width - 18, fty + 22, 10.5f, Theme.InkMuted, Theme.MonoW, 2, 380);

        c.Alpha = 1;
        app.P.Shape(v, new[] { Pad, Pad, Width, Height });
    }

    void JumpSection()
    {
        if (items.Count <= 1) return;
        int curGroup = items[sel].Group;
        for (int step = 1; step <= items.Count; step++)
        {
            int idx = (sel + step) % items.Count;
            if (items[idx].Group != curGroup)
            {
                sel = idx;
                EnsureVisible();
                return;
            }
        }
    }

    void Activate(int idx, bool beside = false)
    {
        if (idx < 0 || idx >= items.Count) return;
        sel = idx;
        Entry hit = items[idx];
        if (beside && hit.Beside == null) return;
        if (!hit.Keep) shell.CloseCenter();
        (beside ? hit.Beside : hit.Run)?.Invoke();
    }

    public void Input(View v, Ui ui, Ev e, float x, float y, int n)
    {
        switch (e)
        {
            case Ev.Char:
                note = ""; if (n == 1) { mark = query != ""; break; }   // Ctrl+A
                if (n == 3)   // Ctrl+C: the result, the path or the address; else what was typed
                {
                    Build(); string text = items.Count > 0 && !mark && items[sel].Copy != "" ? items[sel].Copy : query;
                    if (text != "" && app.P.SetClipboard(text)) note = L("Скопійовано: ", "Copied: ") + text;
                    break;
                }
                if (mark) { mark = false; if (n is 8 or 127 or 22 or >= 32) { query = ""; sel = 0; scroll = 0; Invalidate(); } }
                if (n == 8)
                {
                    if (query.Length > 0) query = query.Substring(0, query.Length - 1);
                    sel = 0; scroll = 0; Invalidate();
                }
                else if (n == 13)
                {
                    Build();
                    if (items.Count > 0) Activate(sel);
                }
                else if (n == 10) { Build(); if (items.Count > 0) Activate(sel, true); }   // Ctrl+Enter
                else if (n == 127) { string cut = query.TrimEnd(); int sp = cut.LastIndexOf(' '); query = sp < 0 ? "" : cut.Substring(0, sp + 1); sel = 0; scroll = 0; Invalidate(); }   // Ctrl+Backspace: a word
                else if (n == 22 && query.Length < 80)
                {
                    string paste = (app.P.Clipboard() ?? "").Replace("\r", "").Replace('\n', ' ').Replace('\t', ' ');
                    if (paste.Length > 0)
                    {
                        query += paste;
                        if (query.Length > 80) query = query.Substring(0, 80);
                        sel = 0; scroll = 0; Invalidate();
                    }
                }
                else if (n >= 32 && query.Length < 80)
                {
                    query += (char)n;
                    sel = 0; scroll = 0; Invalidate();
                }
                break;

            case Ev.Key:
                note = ""; mark = false; Build();
                switch (n)
                {
                    case 6: shell.CloseCenter(); return;
                    case 11: JumpSection(); break;
                    case 7: if (items.Count > 0) { sel = Math.Clamp(sel - 1, 0, items.Count - 1); EnsureVisible(); } break;
                    case 8: if (items.Count > 0) { sel = Math.Clamp(sel + 1, 0, items.Count - 1); EnsureVisible(); } break;
                    case 3: sel = 0; EnsureVisible(); break;
                    case 4: sel = Math.Max(0, items.Count - 1); EnsureVisible(); break;
                    case 9: if (items.Count > 0) { sel = Math.Max(0, sel - 6); EnsureVisible(); } break;
                    case 10: if (items.Count > 0) { sel = Math.Min(items.Count - 1, sel + 6); EnsureVisible(); } break;
                }
                break;

            case Ev.Leave:
                if (n == 2) shell.CloseCenter();
                else ui.Leave();
                break;
            case Ev.Move:
                ui.Move(x, y);
                app.P.Cursor(ui.Hot != "" && ui.Hot != "cpsheet" ? 1 : 0);
                break;
            case Ev.Down:
                ui.Press(x, y);
                break;
            case Ev.Up:
                ui.Release(x, y);
                break;
            case Ev.Wheel:
                if (contentH > ListH)
                    scroll = Math.Clamp(scroll - n * 36, 0, MathF.Max(0, contentH - ListH));
                break;
        }
    }
}
