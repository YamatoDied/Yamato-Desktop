using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>The dock and the top bar: two windows over everything (Platform.OpenOver) on the main monitor. Their menus are drawn inside them (the windows are taller
/// than the dock / bar, the region says where the mouse belongs). The system data comes from TaskSys (one quiet thread).</summary>
sealed class Shell
{
    readonly App app; readonly Desk desk; readonly Config C; TaskSys T; bool none;   // none: this system cannot show windows over everything
    public View Dock, Bar, Center;
    public readonly QuickPanel Quick; public readonly CommandPalette Palette;
    public Shell(App a, Desk d) { app = a; desk = d; C = a.C; Quick = new QuickPanel(a, d, this); Palette = new CommandPalette(a, d, this); }
    string L(string uk, string en) => C.T(uk, en);
    public bool Has(View v) => v != null && (v == Dock || v == Bar || v == Center);
    public bool Over(View m) => Dock != null && Dock.Mon == m && Dock.Shown || Bar != null && Bar.Mon == m && Bar.Shown || Center != null && Center.Mon == m && Center.Shown;
    public void Add(List<View> l) { if (Dock != null && Dock.Shown) l.Add(Dock); if (Bar != null && Bar.Shown) l.Add(Bar); if (Center != null && Center.Shown) l.Add(Center); }
    public bool IsQuickOpen => Center != null && Center.Shown && Center.Kind == "qp";
    public bool IsPaletteOpen => Center != null && Center.Shown && Center.Kind == "pal";
    public bool CenterMoving => Center != null && Center.Shown && (Center.Kind == "qp" ? Quick.Moving : Palette.Moving);
    public TaskSys Tasks => T;

    const float P = 9, G = 8, B = 8, BH = 32, RH = 30;   // dock: padding of the pill, gap, margin under it; bar height; menu row
    float S => C.DockSize;
    float Pill => S + P * 2;
    float DockBand => Pill + B + 4;
    float DockRoom => DockBand + 24 + AH;               // the window: the dock, the list of programs over it (also room for the grown icons and the menus)
    const int AC = 7, AR = 3; const float ACW = 100, ACH = 104, AH = 22 + 44 + 14 + AR * ACH + 52;   // the list of programs: columns, rows, a cell, its whole height

    /* ------------------------------------------------ the windows ------------------------------------------------ */
    string sig = "";
    /// <summary>twice a second and after the monitors changed: the windows the settings want</summary>
    public void Sync()
    {
        if (app.SafeMode) { Close(); return; }
        View m = app.Views.Find(v => v.Main) ?? (app.Views.Count > 0 ? app.Views[0] : null);
        string s = m == null ? "" : $"{m.Id}|{m.X}|{m.Y}|{m.W}|{m.H}|{m.Scale}|{C.DockOn}|{C.BarOn}|{C.DockAuto}|{C.DockSize}";
        if (s != sig)
        {
            sig = s; Close(); if (m == null || none) return;
            T ??= app.P.Tasks(); if (T == null) { none = true; return; }
            if (C.DockOn) Dock = Open("dock", m); if (C.BarOn) Bar = Open("bar", m);
            if (C.DockOn && Dock == null || C.BarOn && Bar == null) { none = true; Log.Add("the dock and the bar cannot stand over the windows here"); }
            T.Start(); PushPins(); Full();
        }
        if (T == null) return;
        bool snd = Bar != null && Bar.Shown || IsQuickOpen;
        if (T.Sound != snd) T.Sound = snd;
        bool hb = Dock != null && C.HideBar; if (T.Hidden("bar") != hb) T.Hide("bar", hb); if (T.Hidden("icons") != C.HideIcons) T.Hide("icons", C.HideIcons);
    }
    View Open(string kind, View m)
    {
        bool dock = kind == "dock"; float h = dock ? DockRoom : BH + 16 + MathF.Max(540, AH);
        var v = new View { Id = kind, Kind = kind, Mon = m, Scale = m.Scale, Hz = m.Hz, X = m.X, W = m.W, H = (int)MathF.Ceiling(h * m.Scale), Main = false };
        v.Y = dock ? m.Y + m.H - v.H : m.Y; v.Edge = dock ? (C.DockAuto ? 0 : 3) : 1; v.Band = (int)MathF.Ceiling((dock ? DockBand : BH) * m.Scale);
        if (!app.P.OpenOver(v)) return null;
        v.Dirty = true; app.Animate(); return v;
    }
    public void Close()
    {
        ClosePop();
        CloseCenter();
        foreach (View v in new[] { Dock, Bar }) if (v != null) { app.P.Thumbs(v, new()); app.P.Current(v); v.Free(); app.P.Close(v); }
        Dock = Bar = null; if (T != null) { T.Live = false; T.Sound = false; } app.P.WinKey(null);
    }
    public void ToggleQuickPanel() { if (IsQuickOpen) CloseCenter(); else OpenCenter("qp"); }
    public void TogglePalette() { if (IsPaletteOpen) CloseCenter(); else OpenCenter("pal"); }
    public void OpenCenter(string kind)
    {
        if (app.SafeMode || none) { desk.Panel.Show(); return; }
        View m = app.Views.Find(v => v.Main) ?? (app.Views.Count > 0 ? app.Views[0] : null);
        if (m == null || m.Full) return;
        ClosePop();
        if (T == null)
        {
            T = app.P.Tasks();
            if (T == null) { none = true; desk.Panel.Show(); return; }
            T.Start();
            PushPins();
        }
        CloseCenter();
        var (vx, vy, vw, vh) = kind == "pal" ? CommandPalette.PlaceView(m) : QuickPanel.PlaceView(m);
        var v = new View { Id = "center-" + kind, Kind = kind, Mon = m, Scale = m.Scale, Hz = m.Hz, X = vx, Y = vy, W = vw, H = vh, Main = false };
        if (!app.P.OpenOver(v)) { desk.Panel.Show(); return; }
        Center = v;
        if (kind == "pal") Palette.Open(); else Quick.Open();
        T.Sound = Bar != null && Bar.Shown || kind == "qp";
        app.P.Show(v, true);
        app.P.Watch(v);
        app.P.Keys(v);
        v.Dirty = true; v.Frames = 0;
        app.Changed();
        app.Animate(.25);
    }
    public void CloseCenter()
    {
        if (Center == null) return;
        View v = Center;
        Center = null;
        Quick.Reset();
        if (pop == "") app.P.Watch(null);
        if (pop != "apps") app.P.Keys(null);
        if (T != null) T.Sound = Bar != null && Bar.Shown;
        if (v.Dc != 0) { app.P.Thumbs(v, new()); app.P.Current(v); v.Free(); app.P.Close(v); }
        else app.P.Close(v);
        cornerAt = 0; cornerFired = false;
        app.Changed();
        app.Animate(.2);
    }
    /// <summary>where the Windows key and the list of programs go: the dock, else the bar (none while a program fills the monitor: a game keeps its Start menu)</summary>
    View Home => Dock != null && Dock.Shown ? Dock : Bar != null && Bar.Shown ? Bar : null;
    /// <summary>the program ends: the windows go, what was hidden comes back</summary>
    public void End() { Close(); T?.Restore(); }
    /// <summary>a program fills the monitor (a game, a film): the dock and the bar step aside</summary>
    public void Full()
    {
        foreach (View v in new[] { Dock, Bar })
        {
            if (v == null) continue; bool on = !v.Mon.Full;
            if (on != v.Shown) { if (!on && popV == v) ClosePop(); app.P.Show(v, on); v.Dirty = true; v.Frames = 0; }
        }
        if (Center != null && Center.Shown && Center.Mon.Full) CloseCenter();
        if (T != null) { T.Live = Dock != null && Dock.Shown; T.Sound = Bar != null && Bar.Shown || IsQuickOpen; }
        app.P.WinKey(Home); app.Changed();
    }
    bool repos; double reposAt;
    /// <summary>the work area moved: placed again (at most once a second: two app bars tell each other)</summary>
    public void Repos() { if (!repos) { repos = true; reposAt = app.Now + .3; } }
    void Mark() { if (Dock != null) Dock.Dirty = true; if (Bar != null) Bar.Dirty = true; if (Center != null) Center.Dirty = true; }

    int minute = -1;
    public void Tick()
    {
        Sync(); if (T == null) return;
        if (T.Fresh) { T.Fresh = false; Fill(); Mark(); if (desk.Panel.View != null) desk.Panel.View.Dirty = true; }
        int mm = DateTime.Now.Minute; if (mm != minute) { minute = mm; if (Bar != null) Bar.Dirty = true; }
        if ((pop == "apps" && popV != null || IsPaletteOpen) && Files.Gen != filesGen)
        {
            filesGen = Files.Gen;
            if (popV != null) popV.Dirty = true;
            if (Center != null) { Palette.Invalidate(); Center.Dirty = true; }
        }
    }
    int filesGen; double cornerAt; bool cornerFired;
    public void Step(float dt)
    {
        if (T == null) return;
        if (repos && app.Now > reposAt) { repos = false; reposAt = app.Now + 1; foreach (View v in new[] { Dock, Bar }) if (v != null && v.Shown) app.P.Place(v); }
        if (C.CornerTrigger && !app.SafeMode && !none && pop == "" && !IsQuickOpen && !IsPaletteOpen && app.P.Pointer(out int cpx, out int cpy))
        {
            View cm = app.Views.Find(v => v.Main) ?? (app.Views.Count > 0 ? app.Views[0] : null);
            if (cm != null && !cm.Full)
            {
                bool hot = cpx >= cm.X + cm.W - 6 && cpx < cm.X + cm.W && cpy >= cm.Y + cm.H - 6 && cpy < cm.Y + cm.H;
                if (hot) { if (cornerAt == 0) cornerAt = app.Now; else if (!cornerFired && app.Now - cornerAt >= .28) { cornerFired = true; OpenCenter("qp"); } }
                else if (cpx < cm.X + cm.W - 14 || cpy < cm.Y + cm.H - 14) { cornerAt = 0; cornerFired = false; }
            }
        }
        else if (!C.CornerTrigger) { cornerAt = 0; cornerFired = false; }
        if (Dock == null || !Dock.Shown) return;
        if (hoverKey != "" && !pressed && drag == "" && pop == "" && app.Now - hoverAt > .5) OpenPop(Dock, "prev", hoverKey, 0, 0);
        float to = 0;
        if (C.DockAuto)
        {
            bool want = over || pressed || drag != "" || pop != "" && popV == Dock;
            if (!want && app.P.Pointer(out int px, out int py)) want = px >= Dock.X && px < Dock.X + Dock.W && py >= Dock.Y + Dock.H - 3 && py < Dock.Y + Dock.H + 2;
            if (want) leftAt = app.Now; to = want || app.Now - leftAt < .7 ? 0 : 1;
        }
        if (to != hideTo) { hideTo = to; Dock.Dirty = true; }
    }

    /* ------------------------------------------------ the pinned programs ------------------------------------------------ */
    void Fill()
    {
        var apps = T.Apps; if (apps.Count == 0) return; bool ch = false;
        foreach (Pin p in C.Pins) if (!p.Sys && p.Path == "") { TApp a = apps.Find(x => x.Id == p.Id); if (a != null) { p.Name = a.Name; p.Path = a.Path; ch = true; } }
        if (!C.Seeded) { Seed(apps); ch = true; }
        if (!C.DeskSeeded) { C.DeskSeeded = true; ch = true; if (!C.Pins.Exists(p => p.Id == "@desk")) { int at = C.Pins.FindIndex(p => p.Id == "@add"); C.Pins.Insert(at >= 0 ? at : C.Pins.Count, new Pin { Id = "@desk" }); } }   // the "show the desktop" button comes once; whoever removes it keeps it removed
        if (!C.ToolsSeeded)   // once: the buttons "Folders" and "Tools" join the dock (whoever removes them keeps them removed)
        {
            C.ToolsSeeded = true; ch = true; int at = C.Pins.FindIndex(p => p.Id == "@add"); if (at < 0) at = C.Pins.Count;
            foreach (string s in new[] { "@dirs", "@tools" }) if (!C.Pins.Exists(p => p.Id == s)) C.Pins.Insert(at++, new Pin { Id = s });
            if (C.Dirs.Count == 0) foreach (var f in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos }) { string d = Environment.GetFolderPath(f); if (d != "") C.Dirs.Add(d); }
            string dl = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"); if (System.IO.Directory.Exists(dl)) C.Dirs.Insert(Math.Min(1, C.Dirs.Count), dl);
        }
        if (ch) { PushPins(); app.Save(); }
    }
    /* ------------------------------------------------ "Folders": the folders of Windows you use, "Tools": what the Windows taskbar and Start menu keep ------------------------------------------------ */
    volatile string pickedDir; bool pickingDir;
    void AddDir()
    {
        if (pickingDir) return; pickingDir = true;
        var t = new System.Threading.Thread(() => { try { pickedDir = app.P.PickFolder(); } catch (Exception e) { Log.Add("folder dialog: " + e.Message); } pickingDir = false; }) { IsBackground = true };
        if (OperatingSystem.IsWindows()) t.SetApartmentState(System.Threading.ApartmentState.STA); t.Start();
    }
    public void TickDirs() { string f = pickedDir; if (f == null) return; pickedDir = null; if (f != "" && !C.Dirs.Exists(x => x.Equals(f, StringComparison.OrdinalIgnoreCase))) { C.Dirs.Add(f); app.Save(); Mark(); } }
    static string DirName(string p) { string n = System.IO.Path.GetFileName(p.TrimEnd('\\', '/')); return n == "" ? p : n; }
    void Tool(string f, string a = "") => T.Tool(f, a);
    List<Row> DirRows()
    {
        var l = new List<Row>(); l.Add(new Row { T = L("Папки", "Folders") });
        foreach (string d in C.Dirs) { string p = d; l.Add(new Row { T = DirName(p), F = () => T.Tool("explorer.exe", "\"" + p + "\"") }); }
        if (C.Dirs.Count == 0) l.Add(new Row { T = L("Тут порожньо: додай першу папку", "Empty: add the first folder") });
        l.Add(new Row { Sep = true });
        l.Add(new Row { T = L("＋ Додати папку…", "＋ Add a folder…"), F = AddDir });
        if (C.Dirs.Count > 0) l.Add(new Row { T = L("Прибрати папку…", "Remove a folder…"), Keep = true, F = () => OpenPop(popV, "dirdel", popKey, popAx, popAy) });
        l.Add(new Row { T = L("Цей комп’ютер", "This PC"), F = () => T.Tool("explorer.exe", "shell:MyComputerFolder") });
        return l;
    }
    List<Row> DirDelRows()
    {
        var l = new List<Row>(); l.Add(new Row { T = L("Яку папку прибрати зі списку?", "Which folder to remove from the list?") });
        foreach (string d in C.Dirs.ToArray()) { string p = d; l.Add(new Row { T = "✕  " + DirName(p), F = () => { C.Dirs.Remove(p); app.Save(); Mark(); } }); }
        l.Add(new Row { Sep = true }); l.Add(new Row { T = L("Назад", "Back"), Keep = true, F = () => OpenPop(popV, "dirs", popKey, popAx, popAy) });
        return l;
    }
    List<Row> ToolRows()
    {
        var l = new List<Row>(); l.Add(new Row { T = L("Інструменти Windows", "Windows tools") });
        l.Add(new Row { T = L("Диспетчер завдань", "Task Manager"), F = () => Tool("taskmgr.exe") });
        l.Add(new Row { T = L("Налаштування Windows", "Windows Settings"), F = () => Tool("ms-settings:") });
        l.Add(new Row { T = L("Панель керування", "Control Panel"), F = () => Tool("control.exe") });
        l.Add(new Row { T = L("Термінал", "Terminal"), F = () => Tool("wt.exe") });
        l.Add(new Row { T = L("Калькулятор", "Calculator"), F = () => Tool("calc.exe") });
        l.Add(new Row { T = L("Знімок екрана", "Screenshot"), F = () => Tool("ms-screenclip:") });
        l.Add(new Row { T = L("Виконати…", "Run…"), F = () => Tool("explorer.exe", "shell:::{2559a1f3-21d7-11d4-bdaf-00c04f60b9f0}") });
        l.Add(new Row { Sep = true });
        l.Add(new Row { T = L("Диспетчер пристроїв", "Device Manager"), F = () => Tool("devmgmt.msc") });
        l.Add(new Row { T = L("Керування дисками", "Disk Management"), F = () => Tool("diskmgmt.msc") });
        l.Add(new Row { T = L("Служби", "Services"), F = () => Tool("services.msc") });
        l.Add(new Row { T = L("Перегляд подій", "Event Viewer"), F = () => Tool("eventvwr.msc") });
        l.Add(new Row { T = L("Монітор ресурсів", "Resource Monitor"), F = () => Tool("resmon.exe") });
        l.Add(new Row { Sep = true });
        l.Add(new Row { T = L("Екран", "Display"), F = () => Tool("ms-settings:display") });
        l.Add(new Row { T = L("Додатки та програми", "Apps"), F = () => Tool("ms-settings:appsfeatures") });
        l.Add(new Row { T = L("Оновлення Windows", "Windows Update"), F = () => Tool("ms-settings:windowsupdate") });
        l.Add(new Row { Sep = true });
        l.Add(new Row { T = L("Заблокувати", "Lock"), F = () => Tool("rundll32.exe", "user32.dll,LockWorkStation") });
        l.Add(new Row { T = L("Сон, перезавантаження, вимкнення…", "Sleep, restart, shut down…"), Keep = true, F = () => OpenPop(popV, "power2", popKey, popAx, popAy) });
        return l;
    }
    List<Row> PowerRows()
    {
        var l = new List<Row>(); l.Add(new Row { T = L("Живлення ПК (одразу, без запитань)", "PC power (at once, no questions)") });
        l.Add(new Row { T = L("Сон", "Sleep"), F = () => Tool("rundll32.exe", "powrprof.dll,SetSuspendState 0,1,0") });
        l.Add(new Row { T = L("Вийти з акаунта", "Sign out"), F = () => Tool("shutdown.exe", "/l") });
        l.Add(new Row { T = L("Перезавантажити", "Restart"), F = () => Tool("shutdown.exe", "/r /t 0") });
        l.Add(new Row { T = L("Вимкнути", "Shut down"), F = () => Tool("shutdown.exe", "/s /t 0") });
        l.Add(new Row { Sep = true }); l.Add(new Row { T = L("Назад", "Back"), Keep = true, F = () => OpenPop(popV, "tools", popKey, popAx, popAy) });
        return l;
    }
    void Seed(List<TApp> apps)
    {
        C.Seeded = true; if (C.Pins.Count > 0) return;
        TApp F(params string[] n) { foreach (string s in n) { TApp a = apps.Find(x => x.Name.Equals(s, StringComparison.OrdinalIgnoreCase)); if (a != null) return a; } return null; }
        foreach (TApp a in new[] { F("File Explorer", "Провідник"), F("Google Chrome", "Microsoft Edge", "Firefox", "Brave", "Opera GX Browser", "Opera Browser"), F("Spotify"), F("Telegram", "Telegram Desktop"), F("Discord"), F("Steam") })
            if (a != null && !C.Pins.Exists(p => p.Id == a.Id)) C.Pins.Add(new Pin { Id = a.Id, Name = a.Name, Path = a.Path });
        foreach (string s in new[] { "@run", "@add", "@set" }) C.Pins.Add(new Pin { Id = s });
    }
    void PushPins() { if (T == null) return; var l = new List<(string, string)>(); foreach (Pin p in C.Pins) if (!p.Sys && p.Path != "") l.Add((p.Id, p.Path)); T.Pins = l.ToArray(); }
    void Changed() { PushPins(); app.Save(); Mark(); }
    public bool Pinned(string id) => C.Pins.Exists(p => p.Id == id);
    public void Unpin(string id) { int i = C.Pins.FindIndex(p => p.Id == id); if (i >= 0) { C.Pins.RemoveAt(i); Changed(); } }
    public void PinApp(TApp a) => Insert(new Pin { Id = a.Id, Name = a.Name, Path = a.Path }, -1);
    public void PinSys(string id) => Insert(new Pin { Id = id }, -1);
    void Insert(Pin p, int at)
    {
        if (C.Pins.Exists(x => x.Id == p.Id)) return; int r = C.Pins.FindIndex(x => x.Id == "@run");
        if (at < 0 || at > C.Pins.Count) at = p.Sys || r < 0 ? C.Pins.Count : r;
        C.Pins.Insert(at, p); Changed(); T?.Ask("apps");
    }
    /// <summary>an open program joins the pinned ones: by its entry of the list, else its file is added to the list</summary>
    void PinRun(Item it, int at)
    {
        if (it.Path == "") return; TApp ap = null;
        if (T.Groups.TryGetValue(it.Key.Substring(2), out TGroup g)) foreach (string k in g.Pins) { ap = T.Apps.Find(x => x.Id == k); if (ap != null) break; }
        Insert(ap != null ? new Pin { Id = ap.Id, Name = ap.Name, Path = ap.Path } : new Pin { Id = T.AddPath(it.Path, it.Name), Name = it.Name, Path = it.Path }, at);
    }
    public static string SysName(Config c, string id) => id switch { "@add" => c.T("Додати програму", "Add a program"), "@hide" => c.T("Сховати панель Windows та іконки", "Hide the Windows taskbar and icons"), "@set" => c.T("Налаштування", "Settings"), "@desk" => c.T("Показати стіл (сховати всі вікна)", "Show the desktop (hide all windows)"), "@dirs" => c.T("Папки", "Folders"), "@tools" => c.T("Інструменти Windows", "Windows tools"), _ => id };
    static string SysIco(string id) => id switch { "@dirs" => Ico.Folder, "@tools" => Ico.Sliders, "@add" => Ico.Plus, "@hide" => Ico.Eye, "@desk" => Ico.Screen, _ => Ico.Gear };

    /* ------------------------------------------------ the dock ------------------------------------------------ */
    sealed class Item { public string Key = "", Name = "", Path = ""; public int Kind; public bool Fold; public readonly List<TWin> W = new(); public float X, Y, Sz, Cx, Bx; public bool Act => W.Exists(w => w.Act); }   // Kind 0 pinned, 1 only open, 2 a part of the dock
    List<Item> items = new(); readonly Dictionary<string, float> grow = new(); readonly Dictionary<string, double> bounce = new(); readonly Dictionary<string, uint> tex = new();
    float mx = -1, my = -1, hideK, hideTo, top, bottom; bool over, pressed; double leftAt; string drag = "", hoverKey = ""; double hoverAt; float pressX, pressY; Item pressIt;

    List<Item> Build()
    {
        var l = new List<Item>(); var wins = T.Wins; var gr = T.Groups; var pins = new List<Item>(); int run = -1;
        foreach (Pin p in C.Pins)
        {
            if (p.Id == "@run") { run = l.Count; continue; }
            if (p.Sys) { if (p.Id is "@add" or "@hide" or "@set" or "@desk" or "@dirs" or "@tools") l.Add(new Item { Key = p.Id, Name = SysName(C, p.Id), Kind = 2 }); continue; }
            if (p.Folder) { l.Add(new Item { Key = p.Id, Name = p.Name, Fold = true }); continue; }   // a folder: its programs open from a list
            if (p.Path == "") continue;
            var it = new Item { Key = p.Id, Name = p.Name, Path = p.Path }; l.Add(it); pins.Add(it);
        }
        var owner = new Dictionary<string, Item>();
        foreach (TGroup g in gr.Values) foreach (Item it in pins) if (Array.IndexOf(g.Pins, it.Key) >= 0) { owner[g.Id] = it; break; }
        var runs = new List<Item>(); var byG = new Dictionary<string, Item>();
        foreach (TWin w in wins)
        {
            if (owner.TryGetValue(w.G, out Item it)) { it.W.Add(w); continue; }
            if (!C.DockWins) continue;
            if (!byG.TryGetValue(w.G, out it)) { gr.TryGetValue(w.G, out TGroup g); byG[w.G] = it = new Item { Key = "g:" + w.G, Name = g != null && g.Name != "" ? g.Name : w.Title, Path = g?.Path ?? "", Kind = 1 }; runs.Add(it); }
            it.W.Add(w);
        }
        l.InsertRange(run < 0 ? l.Count : run, runs); return l;
    }
    uint Tex(Item it) { if (tex.TryGetValue(it.Key, out uint t)) return t; if (it.Path != "") T.Want(it.Key, it.Path); return 0; }
    void Upload() { while (T.Take(out string k, out Pix p)) { tex[k] = p != null && p.W > 0 ? Picture.Load(p, true) : 0; if (p != null && p.W > 0) fit[k] = Fit(p); } }
    /// <summary>how to draw an icon: most have a see-through margin; one that fills its whole picture (a game: Fortnite) would touch the edge of the dock.
    /// Such an icon is drawn smaller (its content at most 84 % of the place) and, when its corners are full too, with round corners</summary>
    readonly Dictionary<string, (float k, bool sq)> fit = new();
    static (float k, bool sq) Fit(Pix p)
    {
        int w = p.W, h = p.H, x0 = w, y0 = h, x1 = -1, y1 = -1; byte A(int x, int y) => p.D[(y * w + x) * 4 + 3];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (A(x, y) > 24) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        if (x1 < 0) return (1, false);
        float ext = MathF.Max(x1 - x0 + 1, y1 - y0 + 1) / (float)Math.Max(w, h); int m = Math.Max(1, w / 32);
        bool sq = A(m, m) > 200 && A(w - 1 - m, m) > 200 && A(m, h - 1 - m) > 200 && A(w - 1 - m, h - 1 - m) > 200;
        return (ext > .88f ? .84f / ext : 1, sq);
    }
    void Img(Canvas c, string key, uint t, float x, float y, float z)
    {
        var (k, sq) = fit.TryGetValue(key, out var f) ? f : (1, false); float s = z * k, o = (z - s) / 2;
        c.Image(t, x + o, y + o, s, s, sq ? s * .225f : 0);
    }
    internal void UploadIcons() => Upload();
    internal void DrawAppIcon(Canvas c, string key, uint t, float x, float y, float z) => Img(c, key, t, x, y, z);
    static float Bell(float t) => MathF.Abs(t) >= 1 ? 0 : (MathF.Cos(t * MathF.PI) + 1) / 2;
    static bool Sep(List<Item> l, int i) => i > 0 && l[i].Kind != l[i - 1].Kind;

    void DrawDock(View v, Canvas c, Ui ui)
    {
        Upload(); items = Build(); var (a, b) = desk.Colors(v.Mon); float W = v.LW, H = v.LH, s = S, M = C.DockMag ? 1.5f : 1; bool anim = false;
        float k = MathF.Min(1, v.Dt * 10); hideK += (hideTo - hideK) * k; if (MathF.Abs(hideK - hideTo) < .01f) hideK = hideTo; else anim = true;
        bottom = H - B + hideK * (Pill + B + 8); top = bottom - Pill;
        int n = items.Count; float tot = 0; var bx = new float[n];
        for (int i = 0; i < n; i++) { if (i > 0) tot += Sep(items, i) ? G * 2 + 1 : G; bx[i] = tot + s / 2; tot += s; }
        float left0 = (W - tot) / 2; bool near = over && drag == "" && my > top - s * (M - 1) - 6 && (pop == "" || pop == "prev");
        float tw = 0;
        for (int i = 0; i < n; i++)
        {
            Item it = items[i]; it.Bx = left0 + bx[i]; float g = near ? 1 + (M - 1) * Bell((mx - it.Bx) / (s * 2.6f)) : 1;
            float cur = grow.TryGetValue(it.Key, out float q) ? q : 1; cur += (g - cur) * MathF.Min(1, v.Dt * 14); if (MathF.Abs(g - cur) < .003f) cur = g; else anim = true;
            grow[it.Key] = cur; it.Sz = s * cur; if (i > 0) tw += Sep(items, i) ? G * 2 + 1 : G; tw += it.Sz;
        }
        float px = (W - tw) / 2 - P, pw = tw + P * 2, r = MathF.Min(24, Pill * .36f);
        if (n > 0 && hideK < .99f)
        {
            Back(v, c, px, top, pw, Pill, r, a, b);
            float x = px + P; string hot = At(mx, my)?.Key ?? "";
            for (int i = 0; i < n; i++)
            {
                Item it = items[i];
                if (i > 0) { if (Sep(items, i)) { c.Rect(x + G - .5f, top + P + 4, 1, Pill - P * 2 - 8, .5f, 0x40FFFFFF); x += G * 2 + 1; } else x += G; }
                float up = 0; if (bounce.TryGetValue(it.Key, out double bt)) { float t = (float)(app.Now - bt); if (t > 1.2f || it.W.Count > 0) bounce.Remove(it.Key); else { up = MathF.Abs(MathF.Sin(t * MathF.PI * 2.5f)) * s * .3f * (1 - t / 1.2f); anim = true; } }
                it.X = x; it.Y = bottom - P - it.Sz - up; it.Cx = x + it.Sz / 2;
                if (it.Key != drag)
                {
                    if (M == 1 && it.Key == hot && drag == "") c.Rect(it.X - 4, it.Y - 4, it.Sz + 8, it.Sz + 8, 12, 0x22FFFFFF);
                    Icon(c, it, it.X, it.Y, it.Sz, a, b);
                    if (it.W.Count > 0) { if (it.Act) c.Rect(it.Cx - 7, bottom - P / 2 - 1.25f, 14, 2.5f, 1.25f, Col.White); else c.Dot(it.Cx, bottom - P / 2, 2, 0xC8FFFFFF); }
                }
                x += it.Sz;
            }
        }
        var th = new List<(nint, float, float, float, float)>();
        if (pop != "" && popV == v) { if (pop == "prev") Prev(v, c, ui, a, b, th); else Menu(v, c, ui, a, b); }
        if (pop == "" && drag == "" && !pressed && over) { Item h = At(mx, my); if (h != null) Tip(c, h.Name, h.Cx, h.Y - 10, a, b); }
        if (drag != "")
        {
            Item d = items.Find(i => i.Key == drag);
            if (d != null) { float z = s * 1.1f; c.Alpha = .92f; Icon(c, d, mx - z / 2, my - z / 2, z, a, b); c.Alpha = 1; if (my < top - 60 && d.Kind != 1) Tip(c, L("Прибрати", "Remove"), mx, my - z / 2 - 8, a, b); }
        }
        v.Slide = anim || v.Slide;
        var rg = new List<float>();
        if (hideK < .98f && n > 0)
        {
            float up = 0; foreach (Item it in items) up = MathF.Max(up, bottom - P - it.Y - s);   // how far the grown icons stand over the pill
            // the room over the icons only while the mouse is on an icon (its name shows there) or drags one; else only the dock and its grown icons
            if (pressed || drag != "" || over && At(mx, my) != null) { float y0 = top - up - 40; rg.AddRange(new[] { px - s, y0, pw + s * 2, H - y0 }); }
            else rg.AddRange(new[] { px, top - up, pw, H - top + up });
        }
        if (pop == "apps" && popV == v) rg.AddRange(popR);
        else if (pop != "" && popV == v) { rg.AddRange(popR); rg.AddRange(new[] { popR[0], popR[1] + popR[3] - 2, popR[2], top - popR[1] - popR[3] + 4 }); }
        if (drag != "") rg.AddRange(new[] { 0f, 0f, W, H });
        app.P.Shape(v, rg.ToArray()); app.P.Thumbs(v, th);
    }
    /// <summary>the pill of the dock in the look the user chose; its glass is always the blurred wallpaper under it, the look says how much colour and shade goes over it</summary>
    void Back(View v, Canvas c, float x, float y, float w, float h, float r, uint a, uint b)
    {
        float k = 1 - C.DockClear / 100f;   // 0 = clear, 1 = solid
        switch (C.DockLook)
        {
            case 0:   // the wallpaper's own colours (not the widget colours): the dock looks like a piece of the wallpaper
            {
                string key = app.SceneOf(v.Mon); var d = Scenes.Find(key); uint wa = key == "own" ? C.C1 : d.Accent, wb = key == "own" ? C.C2 : d.Accent2;
                c.Shadow(x, y + 6, w, h, r, 22, Col.A(0xFF000000, .16f + k * .22f)); c.Glass(x, y, w, h, r, Col.A(wa, .1f + k * .18f), Col.A(wb, .08f + k * .16f), .04f + k * .34f, .06f);
                c.Line(x, y, w, h, r, 1, Col.A(Col.Mix(wa, Col.White, .6f), .22f + k * .1f)); break;
            }
            case 1: c.Shadow(x, y + 6, w, h, r, 22, 0x50000000); c.Glass(x, y, w, h, r, Col.A(a, .22f), Col.A(b, .2f), .12f + k * .4f); c.Line(x, y, w, h, r, 1, 0x26FFFFFF); break;
            case 2: c.Shadow(x, y + 6, w, h, r, 22, 0x60000000); c.Glass(x, y, w, h, r, 0x0CFFFFFF, 0x06FFFFFF, .4f + k * .5f); c.Line(x, y, w, h, r, 1, 0x1CFFFFFF); break;
            // 3: no background, only the icons
        }
        if (C.DockLook != 3) c.Rect(x + r * .8f, y + 1, w - r * 1.6f, 1, .5f, 0x2EFFFFFF);   // light on the upper edge: the pill reads as glass, not a flat plate
    }
    void Icon(Canvas c, Item it, float x, float y, float z, uint a, uint b)
    {
        if (it.Kind == 2)
        {
            bool on = it.Key == "@hide" && (T.Hidden("bar") || T.Hidden("icons"));
            // the dock's own buttons stay quiet (a round piece of glass) so the programs keep the eye; "on" = the accent
            float d = z * .8f, o = (z - d) / 2;
            c.Glass(x + o, y + o, d, d, d / 2, on ? Col.A(a, .85f) : 0x1EFFFFFFu, on ? Col.A(b, .85f) : 0x10FFFFFFu, on ? .2f : .1f);
            c.Line(x + o, y + o, d, d, d / 2, 1, on ? 0x50FFFFFFu : 0x2AFFFFFFu);
            c.Icon(SysIco(it.Key), x + z * .31f, y + z * .31f, z * .38f, on ? Col.White : 0xE6FFFFFFu); return;
        }
        if (it.Fold) { FoldIcon(c, it, x, y, z, a, b); return; }
        uint t = Tex(it);
        if (t != 0) Img(c, it.Key, t, x, y, z);
        else { c.Grad(x + z * .04f, y + z * .04f, z * .92f, z * .92f, z * .24f, Col.Mix(a, 0xFF202634, .25f), Col.Mix(b, 0xFF202634, .4f), 60); c.Text(it.Name.Length > 0 ? it.Name.Substring(0, 1).ToUpperInvariant() : "?", x + z / 2, y + z * .67f, z * .44f, Col.White, 3, 1); }
    }
    /// <summary>a folder of the dock (like macOS): a glass square with the first programs of it as small icons</summary>
    void FoldIcon(Canvas c, Item it, float x, float y, float z, uint a, uint b)
    {
        Pin f = C.Pins.Find(p => p.Id == it.Key); float d = z * .92f, o = z * .04f;
        c.Glass(x + o, y + o, d, d, z * .24f, Col.A(a, .38f), Col.A(b, .32f), .3f); c.Line(x + o, y + o, d, d, z * .24f, 1, 0x44FFFFFF);
        if (f?.Kids == null || f.Kids.Count == 0) { c.Icon(Ico.Folder, x + z * .26f, y + z * .26f, z * .48f, 0xE6FFFFFF); return; }
        float cell = z * .34f, gap = z * .07f, x0 = x + (z - cell * 2 - gap) / 2, y0 = y + (z - cell * 2 - gap) / 2;
        for (int i = 0; i < 4 && i < f.Kids.Count; i++)
        {
            Pin k = f.Kids[i]; float cx = x0 + i % 2 * (cell + gap), cy = y0 + i / 2 * (cell + gap);
            if (tex.TryGetValue(k.Id, out uint t) && t != 0) Img(c, k.Id, t, cx, cy, cell);
            else { if (k.Path != "") T.Want(k.Id, k.Path); c.Rect(cx, cy, cell, cell, cell * .24f, 0x30FFFFFF); c.Text(k.Name.Length > 0 ? k.Name.Substring(0, 1).ToUpperInvariant() : "?", cx + cell / 2, cy + cell * .7f, cell * .5f, Col.White, 3, 1); }
        }
    }
    /// <summary>a pinned program goes into a folder (f = null: a new folder takes its place in the dock)</summary>
    void ToFolder(Item it, Pin f)
    {
        int i = C.Pins.FindIndex(p => p.Id == it.Key); if (i < 0 || C.Pins[i].Folder) return; Pin pin = C.Pins[i];
        if (f == null) { int n = 1; while (C.Pins.Exists(p => p.Folder && p.Name == L("Папка ", "Folder ") + n)) n++; f = new Pin { Id = "#f:" + Guid.NewGuid().ToString("N").Substring(0, 6), Name = L("Папка ", "Folder ") + n, Kids = new() }; C.Pins[i] = f; }
        else C.Pins.RemoveAt(i);
        (f.Kids ??= new()).Add(pin); Changed();
    }
    /// <summary>the programs of a folder go back into the dock where the folder was</summary>
    void Unfold(Pin f) { int i = C.Pins.IndexOf(f); if (i < 0) return; C.Pins.RemoveAt(i); int at = i; foreach (Pin k in f.Kids ?? new()) if (!C.Pins.Exists(p => p.Id == k.Id)) C.Pins.Insert(at++, k); Changed(); }
    void Tip(Canvas c, string t, float cx, float by, uint a, uint b)
    {
        float w = MathF.Min(c.Measure(t, 12.5f, 2), 320) + 22, x = cx - w / 2, y = by - 26;
        c.Shadow(x, y + 4, w, 26, 9, 12, 0x50000000); c.Glass(x, y, w, 26, 9, Col.A(a, .1f), Col.A(b, .1f), .62f); c.Text(t, cx, y + 17.5f, 12.5f, Col.White, 2, 1, 320);
    }
    Item At(float x, float y)
    {
        if (x < 0 || hideK > .5f) return null;
        foreach (Item it in items) if (x >= it.X - G / 2 && x < it.X + it.Sz + G / 2 && y >= it.Y - 4 && y < bottom + 2) return it;
        return null;
    }

    void DockInput(View v, Ui ui, Ev e, float x, float y, int n)
    {
        switch (e)
        {
            case Ev.Move:
            {
                // the window is taller than the dock (room for the grown icons and the name over them): the mouse above the icons is not the dock's.
                // It lets go at once, the window shrinks to the dock again and the program under it gets the mouse (the user could not click the bottom of a window)
                if (!pressed && drag == "" && pop == "" && y < top - 2 && At(x, y) == null && ui.At(x, y) < 0)
                {
                    if (over) { over = false; mx = my = -1; ui.Leave(); hoverKey = ""; leftAt = app.Now; app.P.Cursor(0); v.Dirty = true; app.Animate(); }
                    break;
                }
                mx = x; my = y; over = true; ui.Move(x, y);
                if (pressed && drag == "" && pressIt != null && MathF.Abs(x - pressX) + MathF.Abs(y - pressY) > 8) { drag = pressIt.Key; ClosePop(); }
                if (drag != "") { Reorder(x); break; }
                Item h = At(x, y); string k = h != null && h.W.Count > 0 ? h.Key : "";
                if (k != hoverKey) { hoverKey = k; hoverAt = app.Now; }
                if (pop == "prev" && popV == v && h != null) { if (h.W.Count == 0) ClosePop(); else popKey = h.Key; }
                app.P.Cursor(h != null || ui.Hot != "" && ui.Hot != "psheet" ? 1 : 0); break;
            }
            case Ev.Down:
                if (pop != "" && (popV != v || !InPop(x, y))) { ClosePop(); break; }
                if (ui.At(x, y) >= 0) { ui.Press(x, y); break; }
                pressIt = At(x, y); pressed = pressIt != null; pressX = x; pressY = y; break;
            case Ev.Up:
                if (x < 0 && n == 1) { pressed = false; pressIt = null; drag = ""; break; }   // the system took the mouse away
                if (drag != "") Drop(x, y);
                else if (pressed) { if (pressIt != null && MathF.Abs(x - pressX) + MathF.Abs(y - pressY) <= 12) Click(pressIt); }   // the icon moves under the pointer while it grows: a click is a press and release near the same spot
                else ui.Release(x, y);
                pressed = false; pressIt = null; drag = ""; break;
            case Ev.Right: { Item it = At(x, y); if (it != null) OpenPop(v, "menu", it.Key, 0, 0); else if (!InPop(x, y)) OpenPop(v, "menu", "", 0, 0); break; }
            case Ev.Middle: { Item it = At(x, y); if (it != null && it.Kind < 2) Launch(it); break; }
            case Ev.Leave:
                if (n == 2) { ClosePop(); break; }
                if (pressed || drag != "") break;
                over = false; mx = my = -1; ui.Leave(); hoverKey = ""; leftAt = app.Now; if (pop == "prev") ClosePop(); break;
        }
    }
    void Click(Item it)
    {
        switch (it.Key)
        {
            case "@add": desk.Panel.Show("dock"); return;
            case "@set": desk.Panel.Show(); return;
            case "@desk": T.Do("desk", 0); return;
            case "@dirs": if (pop == "dirs" || pop == "dirdel") ClosePop(); else OpenPop(Dock, "dirs", it.Key, 0, 0); return;
            case "@tools": if (pop == "tools" || pop == "power2") ClosePop(); else OpenPop(Dock, "tools", it.Key, 0, 0); return;
            case "@hide": { bool on = !(T.Hidden("bar") || T.Hidden("icons")); C.HideBar = on; C.HideIcons = on; app.Save(); Sync(); return; }
        }
        if (it.Fold) { OpenPop(Dock, "fold", it.Key, 0, 0); return; }
        if (it.W.Count == 0) { Launch(it); return; }
        if (it.W.Count == 1) { TWin w = it.W[0]; T.Do(w.Act ? "min" : "show", w.H); return; }
        OpenPop(Dock, "prev", it.Key, 0, 0);
    }
    void Run(string path) { AppUse.Bump(path); T.Launch(path); }
    void Launch(Item it) { if (it.Path == "") return; Run(it.Path); bounce[it.Key] = app.Now; app.Animate(1.3); }
    /// <summary>the pin under the pointer moves to where the pointer is (base places: the growing icons do not count)</summary>
    void Reorder(float x)
    {
        int from = C.Pins.FindIndex(p => p.Id == drag); if (from < 0) return;   // an open program: it is pinned when dropped
        int to = Before(x); if (to < 0) return; Pin p = C.Pins[from]; if (to > from) to--; if (to == from) return;
        C.Pins.RemoveAt(from); C.Pins.Insert(Math.Min(to, C.Pins.Count), p); Mark();
    }
    /// <summary>the index of C.Pins to put a dropped thing at; -1 = among the open programs (no pin there)</summary>
    int Before(float x)
    {
        foreach (Item it in items)
        {
            if (it.Key == drag || x >= it.Bx) continue;
            if (it.Kind == 1) { int r = C.Pins.FindIndex(p => p.Id == "@run"); return r >= 0 ? r : C.Pins.Count; }
            int i = C.Pins.FindIndex(p => p.Id == it.Key); return i >= 0 ? i : C.Pins.Count;
        }
        return C.Pins.Count;
    }
    void Drop(float x, float y)
    {
        Item it = items.Find(i => i.Key == drag); if (it == null) return;
        if (y < top - 60) { if (it.Kind != 1) Unpin(it.Key); return; }   // dragged up and out: a pin leaves (an open program stays until it is closed)
        if (it.Kind == 1) { int at = Before(x); if (at >= 0 && !(at < C.Pins.Count && C.Pins[at].Id == "@run" && items.Exists(i => i.Kind == 1 && i.Key != drag && i.Bx < x))) PinRun(it, at); return; }
        Changed();
    }

    /* ------------------------------------------------ the menus (drawn in the window they belong to) ------------------------------------------------ */
    sealed class Row { public string T = ""; public Action F; public bool On, Sep, Keep; }
    string pop = "", popKey = ""; View popV; float popAx, popAy; float[] popR = new float[4]; int calM;
    void OpenPop(View v, string kind, string key, float ax, float ay)
    {
        if (pop != "" && popV != v) ClosePop();
        pop = kind; popV = v; popKey = key; popAx = ax; popAy = ay; calM = 0; app.P.Watch(v); v.Dirty = true; app.Animate();
        if (kind == "snd") T.Ask("snd");
        if (kind == "net") T.ScanNets();
        if (kind == "apps") { query = ""; sel = 0; row = 0; lit = false; app.P.Keys(v); if (T.Apps.Count == 0) T.Ask("apps"); Files.Warm(); }
    }
    void ClosePop()
    {
        if (pop == "") return; View v = popV; if (pop == "apps") app.P.Keys(null); pop = ""; popV = null; popKey = "";
        if (v != null) { app.P.Thumbs(v, new()); v.Dirty = true; } app.P.Watch(null); app.Animate();
    }
    void Toggle(View v, string kind, float ax, float ay) { if (pop == kind && popV == v) ClosePop(); else OpenPop(v, kind, "", ax, ay); }
    bool InPop(float x, float y) => pop != "" && x >= popR[0] && y >= popR[1] && x < popR[0] + popR[2] && y < popR[1] + popR[3];
    void Sheet(Canvas c, Ui ui, float x, float y, float w, float h, uint a, uint b)
    {
        float r = h > 300 ? 22 : 16;
        c.Shadow(x, y + 10, w, h, r, 26, 0x66000000); c.Glass(x, y, w, h, r, Col.A(a, .14f), Col.A(b, .12f), .6f); c.Line(x, y, w, h, r, 1, 0x20FFFFFF); ui.Button(c, "psheet", x, y, w, h, null); popR = new[] { x, y, w, h };
    }
    void Rows(View v, Canvas c, Ui ui, List<Row> l, float ax, float ay, bool up, uint a, uint b)
    {
        float w = 230, h = 12; foreach (Row r in l) { h += r.Sep ? 9 : RH; if (!r.Sep) w = MathF.Max(w, MathF.Min(420, c.Measure(r.T, 13.5f) + 64)); }
        float x = Math.Clamp(ax - (up ? w / 2 : 0), 8, v.LW - w - 8), y = up ? ay - h : ay; Sheet(c, ui, x, y, w, h, a, b);
        float ry = y + 6;
        for (int i = 0; i < l.Count; i++)
        {
            Row r = l[i]; if (r.Sep) { c.Rect(x + 14, ry + 4, w - 28, 1, .5f, 0x24FFFFFF); ry += 9; continue; }
            Action f = r.F; bool keep = r.Keep; float hv = ui.Button(c, "pm" + i, x + 6, ry, w - 12, RH, () => { if (!keep) ClosePop(); f?.Invoke(); Mark(); });
            c.Rect(x + 6, ry, w - 12, RH, 9, Col.A(Col.White, hv * .14f)); if (r.On) c.Icon(Ico.Check, x + 15, ry + 7, 16, Col.White);
            c.Text(r.T, x + 38, ry + 20, 13.5f, f == null ? 0x80FFFFFF : Col.White, 1, 0, w - 52); ry += RH;
        }
    }
    void Menu(View v, Canvas c, Ui ui, uint a, uint b)
    {
        if (pop == "apps") { Apps(v, c, ui, a, b); return; }
        if (v == Dock)
        {
            Item it = popKey == "" ? null : items.Find(i => i.Key == popKey); if (popKey != "" && it == null) { ClosePop(); return; }
            float ax = it != null ? it.Cx : mx >= 0 ? mx : v.LW / 2, ay = top - S * .3f - 10; Rows(v, c, ui, ItemRows(it), ax, ay, true, a, b); return;
        }
        if (pop == "snd") { Sound(v, c, ui, a, b); return; }
        if (pop == "cal") { Calendar(v, c, ui, a, b); return; }
        Rows(v, c, ui, BarRows(pop), popAx, popAy, false, a, b);
    }
    List<Row> ItemRows(Item it)
    {
        if (pop is "dirs" or "dirdel" or "tools" or "power2") return BarRows(pop);
        var l = new List<Row>();
        if (it != null && it.Kind == 2) l.Add(new Row { T = L("Прибрати з дока", "Remove from the dock"), F = () => Unpin(it.Key) });
        else if (it != null && it.Fold)
        {
            Pin f = C.Pins.Find(p => p.Id == it.Key);
            if (f?.Kids != null) foreach (Pin k in f.Kids) { Pin q = k; l.Add(new Row { T = k.Name, F = () => { if (q.Path != "") { Run(q.Path); app.Animate(1.3); } } }); }
            if (f?.Kids == null || f.Kids.Count == 0) l.Add(new Row { T = L("Папка порожня: відкрий меню іконки програми в доці", "Empty: open the menu of a program in the dock") });
            l.Add(new Row { Sep = true }); if (f != null) l.Add(new Row { T = L("Розформувати папку", "Unfold the folder"), F = () => Unfold(f) });
            l.Add(new Row { Sep = true });
        }
        else if (it != null)
        {
            for (int i = 0; i < it.W.Count && i < 8; i++) { nint h = it.W[i].H; l.Add(new Row { T = it.W[i].Title, On = it.W[i].Act, F = () => T.Do("show", h) }); }
            if (it.W.Count > 0) l.Add(new Row { Sep = true });
            if (it.Path != "") l.Add(new Row { T = it.W.Count > 0 ? L("Нове вікно", "New window") : L("Відкрити", "Open"), F = () => Launch(it) });
            if (it.Kind == 0) { l.Add(new Row { T = L("Відкріпити від дока", "Unpin from the dock"), F = () => Unpin(it.Key) }); l.Add(new Row { T = L("У нову папку", "Into a new folder"), F = () => ToFolder(it, null) }); foreach (Pin fp in C.Pins) if (fp.Folder) { Pin g = fp; l.Add(new Row { T = L("У папку «", "Into the folder «") + fp.Name + "»", F = () => ToFolder(it, g) }); } }
            else if (it.Path != "") l.Add(new Row { T = L("Закріпити в доку", "Keep in the dock"), F = () => PinRun(it, -1) });
            if (it.W.Count > 0) l.Add(new Row { T = it.W.Count > 1 ? L("Закрити всі вікна", "Close all windows") : L("Закрити вікно", "Close the window"), F = () => { foreach (TWin w in it.W) T.Do("close", w.H); } });
            l.Add(new Row { Sep = true });
        }
        l.Add(new Row { T = L("Ховати док, доки не прийде миша", "Hide the dock until the mouse comes"), On = C.DockAuto, F = () => { C.DockAuto = !C.DockAuto; app.Save(); } });
        l.Add(new Row { T = L("Налаштування дока", "Dock settings"), F = () => desk.Panel.Show("dock") });
        return l;
    }
    void Prev(View v, Canvas c, Ui ui, uint a, uint b, List<(nint, float, float, float, float)> th)
    {
        Item it = items.Find(i => i.Key == popKey); if (it == null || it.W.Count == 0) { ClosePop(); return; }
        int n = Math.Min(it.W.Count, 6); const float cw = 210, ch = 156, gap = 10; float pw = n * cw + (n - 1) * gap + 20, ph = ch + 20;
        float x = Math.Clamp(it.Cx - pw / 2, 8, v.LW - pw - 8), y = top - S * (C.DockMag ? .5f : 0) - 18 - ph; Sheet(c, ui, x, y, pw, ph, a, b);
        for (int i = 0; i < n; i++)
        {
            TWin w = it.W[i]; nint h = w.H; float cx = x + 10 + i * (cw + gap), cy = y + 10;
            float hv = ui.Button(c, "pw" + i, cx, cy, cw, ch, () => { T.Do("show", h); ClosePop(); });
            c.Rect(cx, cy, cw, ch, 12, Col.A(Col.White, (w.Act ? .12f : .05f) + hv * .08f)); c.Text(w.Title, cx + 10, cy + 20, 12.5f, Col.White, w.Act ? 2 : 1, 0, cw - 40);
            float bx = cx + 8, by = cy + 30, bw = cw - 16, bh = ch - 38; var (sw, sh) = w.Min ? (0, 0) : app.P.ThumbSize(v, h);
            if (sw > 0 && sh > 0) { float k = MathF.Min(bw / sw, bh / sh); float tw = sw * k, tth = sh * k; th.Add((h, bx + (bw - tw) / 2, by + (bh - tth) / 2, tw, tth)); }
            else { Icon(c, it, cx + cw / 2 - 26, by + bh / 2 - 34, 52, a, b); if (w.Min) c.Text(L("згорнуто", "minimized"), cx + cw / 2, by + bh / 2 + 38, 12, 0x90FFFFFF, 1, 1); }
            float q = ui.Button(c, "px" + i, cx + cw - 28, cy + 5, 22, 22, () => T.Do("close", h));
            if (hv > 0 || q > 0) { c.Dot(cx + cw - 17, cy + 16, 10, Col.A(Col.White, .12f + q * .2f)); c.Icon(Ico.Close, cx + cw - 24, cy + 9, 14, Col.White); }
        }
    }

    /* ------------------------------------------------ the list of programs (the Windows key, the first button of the bar): type to find, Enter starts ------------------------------------------------ */
    string query = ""; int sel, row; List<TApp> found = new(); string foundSig = "";
    public void ToggleApps() { View h = Home; if (h == null) return; if (pop == "apps") ClosePop(); else OpenPop(h, "apps", "", 0, 0); }
    internal List<TApp> FoundApps(string customQuery) => RankApps(customQuery);
    List<TApp> Found() => RankApps(query);
    List<TApp> RankApps(string rawQuery)
    {
        if (T == null) return new List<TApp>();
        var all = T.Apps; bool useCache = ReferenceEquals(rawQuery, query);
        string s = all.GetHashCode() + "|" + all.Count + "|" + rawQuery + "|" + AppUse.Ver;
        if (useCache && s == foundSig) return found;
        string q = (rawQuery ?? "").Trim(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var l = new List<(int rank, TApp a)>();
        foreach (TApp a in all)
        {
            if (a.Name == "" || !seen.Add(a.Name)) continue; int r = 0;
            if (q != "") { int i = a.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase); if (i < 0) continue; r = i == 0 ? 0 : a.Name[i - 1] == ' ' ? 1 : 2; }
            l.Add((r, a));
        }
        // what you use comes first (often and lately), then the rest by the alphabet; with a word typed the best match wins, then the same order
        l.Sort((x, y) => { if (x.rank != y.rank) return x.rank - y.rank; float sx = AppUse.Score(x.a.Path), sy = AppUse.Score(y.a.Path); if (sx != sy) return sy.CompareTo(sx); return string.Compare(x.a.Name, y.a.Name, StringComparison.CurrentCultureIgnoreCase); });
        var ranked = l.ConvertAll(x => x.a);
        if (useCache) { foundSig = s; found = ranked; }
        return ranked;
    }
    internal uint AppTex(TApp a) { if (T == null) return 0; if (tex.TryGetValue(a.Id, out uint t)) return t; if (a.Path != "") T.Want(a.Id, a.Path); return 0; }
    internal void RunApp(string path) => Run(path);
    void Start(TApp a) { ClosePop(); Run(a.Path); if (Pinned(a.Id)) { bounce[a.Id] = app.Now; app.Animate(1.3); } }

    /* ------------------------------------------------ the search: with a word typed the list shows everything that fits (Alt+Space opens it too) ------------------------------------------------ */
    sealed class Hit { public string T = "", Sub = "", Ico = global::Yamato.Ico.Grid; public TApp App; public Action F; public bool Keep; }
    List<Hit> hits = new(); string hitSig = ""; const float HR = 46; const int HN = 7;
    internal static bool Fits(string name, string q, out int rank)
    {
        rank = 9; int i = name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase); if (i < 0) return false;
        rank = i == 0 ? 0 : char.IsLetterOrDigit(name[i - 1]) ? 2 : 1; return true;
    }
    List<Hit> Hits()
    {
        string q = query.Trim(); string sig = T.Apps.Count + "|" + q + "|" + Files.Gen + "|" + C.Profs.Count + "|" + C.Scene + "|" + C.Places.Count + "|" + C.ProfCur; if (sig == hitSig) return hits; hitSig = sig;
        var l = new List<Hit>(); if (q == "") return hits = l;
        // a sum: 12*7+1, 15% ...
        if (q.IndexOfAny(new[] { '+', '-', '*', '/', '×', '÷', '−', '%' }) > 0 && q.IndexOfAny("0123456789".ToCharArray()) >= 0) { double r = Calc.Eval(q); if (!double.IsNaN(r) && !double.IsInfinity(r)) { string s = Calc.Nice(r); l.Add(new Hit { T = "= " + s, Sub = L("Enter: далі рахувати з цим", "Enter: go on from this"), Ico = Ico.Sum, Keep = true, F = () => { query = s.Replace(" ", "").Replace('−', '-'); sel = 0; } }); } }
        // programs: the best ones first
        int n = 0; foreach (TApp a in Found()) { if (n++ == 6) break; TApp ap = a; l.Add(new Hit { T = a.Name, Sub = L("Програма", "Program"), App = a, F = () => Start(ap) }); }
        // Yamato itself: the profiles, the pages of the settings, the wallpapers, the widgets, a few commands
        var mine = new List<(int r, Hit h)>(); void Add(string name, string keys, Hit h) { if (Fits(name, q, out int r) || Fits(keys, q, out r) && r <= 1 && (r = r + 3) > 0) mine.Add((r, h)); }   // the extra words count only from the start of a word
        foreach (Prof p in C.Profs) { Prof pp = p; Add(p.Name, L("профіль", "profile"), new Hit { T = p.Name, Sub = p.Id == C.ProfCur ? L("Профіль · увімкнено", "Profile · on") : L("Профіль", "Profile"), Ico = Profiles.IcoOf(p.Ico), F = () => { ClosePop(); desk.Prof.Go(pp); } }); }
        foreach (var (id, ico, ua, en, keys) in Pages) { string pid = id; Add(L(ua, en), keys, new Hit { T = L(ua, en), Sub = L("Налаштування", "Settings"), Ico = ico, F = () => { ClosePop(); desk.Panel.Show(pid); } }); }
        foreach (var d in Scenes.All) { string k = d.Key; Add(C.En ? d.En : d.Ua, L("шпалери", "wallpaper") + " " + d.Key, new Hit { T = C.En ? d.En : d.Ua, Sub = C.Scene == k ? L("Шпалери · зараз", "Wallpaper · now") : L("Шпалери", "Wallpaper"), Ico = Ico.Picture, Keep = true, F = () => { C.Scene = k; app.Save(); app.Animate(); hitSig = ""; } }); }
        foreach (Widget w in Widget.All) { string k = w.Key; bool on = desk.Has(k); Add(C.En ? w.En : w.Ua, L("віджет", "widget"), new Hit { T = C.En ? w.En : w.Ua, Sub = on ? L("Віджет · на столі, Enter прибере", "Widget · on the desktop, Enter removes") : L("Віджет · Enter додасть", "Widget · Enter adds"), Ico = w.Icon, Keep = true, F = () => { desk.Toggle(k); hitSig = ""; } }); }
        for (int i = 0; i < 4; i++) { int s = i; Add(L("Стиль віджетів ", "Widget style ") + Look.Ua[i], L("вигляд", "look"), new Hit { T = L("Стиль віджетів: ", "Widget style: ") + Look.Ua[i], Sub = C.Style == i ? L("Вигляд · зараз", "Look · now") : L("Вигляд", "Look"), Ico = Ico.Drop, Keep = true, F = () => { C.Style = s; app.Save(); app.Animate(.6); hitSig = ""; } }); }
        Add(L("Редагувати стіл", "Edit desktop"), "edit", new Hit { T = L("Редагувати стіл", "Edit desktop"), Sub = L("Дія", "Action"), Ico = Ico.Pen, F = () => { ClosePop(); desk.Command("edit"); } });
        Add(L("Чистий стіл", "Clean desktop"), "clean hide", new Hit { T = C.CleanDesktop ? L("Показати віджети", "Show widgets") : L("Чистий стіл (сховати віджети)", "Clean desktop (hide widgets)"), Sub = L("Дія", "Action"), Ico = Ico.Eye, Keep = true, F = () => { desk.Command("clean"); hitSig = ""; } });
        Add(L("Наступні шпалери", "Next wallpaper"), "next", new Hit { T = L("Наступні шпалери", "Next wallpaper"), Sub = L("Дія", "Action"), Ico = Ico.Next, Keep = true, F = () => { desk.Command("next"); hitSig = ""; } });
        Add(L("Закріпити віджети", "Lock the widgets"), "lock", new Hit { T = C.Locked ? L("Відкріпити віджети", "Unlock the widgets") : L("Закріпити віджети", "Lock the widgets"), Sub = L("Дія", "Action"), Ico = Ico.Check, Keep = true, F = () => { C.Locked = !C.Locked; app.Save(); hitSig = ""; } });
        Add(L("Вимкнути Yamato", "Turn Yamato off"), "quit exit", new Hit { T = L("Вимкнути Yamato", "Turn Yamato off"), Sub = L("Дія", "Action"), Ico = Ico.Close, F = () => app.P.Quit = true });
        mine.Sort((x, y) => x.r - y.r); foreach (var m in mine) { if (l.Count >= 30) break; l.Add(m.h); }
        // files by name: the desktop, documents, downloads, pictures, music, videos
        foreach (var f in Files.Find(q, 8)) { string path = f.p; l.Add(new Hit { T = f.n, Sub = f.where, Ico = f.dir ? Ico.Folder : Ico.File, F = () => { ClosePop(); T.Launch(path); } }); }
        return hits = l;
    }
    /// <summary>the pages of the settings the search knows, with more words that lead to them</summary>
    internal static readonly (string id, string ico, string ua, string en, string keys)[] Pages =
    {
        ("wall", Ico.Picture, "Шпалери", "Wallpapers", "wallpaper шпалери фон картинка відео video background"), ("wid", Ico.Grid, "Віджети", "Widgets", "widgets віджети додати add"),
        ("clock", Ico.Clock, "Годинник", "Clock", "clock годинник шрифт час font"), ("look", Ico.Drop, "Вигляд", "Look", "look style стиль колір colour color iOS Pixel Nothing"),
        ("prof", Ico.User, "Профілі", "Profiles", "profiles профілі робота ігри музика work games music"), ("dock", Ico.Dock, "Док і панель", "Dock and bar", "dock bar док бар панель taskbar"),
        ("viz", Ico.Music, "Звук і візуалізація", "Sound & visuals", "viz sound music spectrum звук візуалізація спектр"), ("sys", Ico.Gear, "Система", "System", "system система мова language fps автозапуск"),
        ("tasks", Ico.Check, "Задачі", "Tasks", "tasks задачі todo справи"), ("rem", Ico.Bell, "Нагадування", "Reminders", "reminders нагадування"), ("note", Ico.Pen, "Нотатка", "Note", "note нотатка"),
    };
    void Results(Canvas c, Ui ui, List<Hit> l, float x, float y, float w, uint a)
    {
        row = Math.Clamp(row, 0, Math.Max(0, l.Count - HN)); if (sel < row) row = sel; else if (sel >= row + HN) row = sel - HN + 1;
        for (int i = row; i < l.Count && i < row + HN; i++)
        {
            Hit hit = l[i]; float ry = y + (i - row) * HR; Action f = hit.F; bool keep = hit.Keep; int at = i;
            float hv = ui.Button(c, "ph" + i, x, ry, w, HR - 4, () => { sel = at; if (!keep) ClosePop(); f?.Invoke(); Mark(); });
            bool on = i == sel; if (hv > 0 || on) c.Rect(x, ry, w, HR - 4, 12, Col.A(on ? a : Col.White, on ? .3f + hv * .06f : hv * .1f));
            if (hit.App != null) { uint t = AppTex(hit.App); if (t != 0) Img(c, hit.App.Id, t, x + 8, ry + 5, 32); else { c.Grad(x + 9, ry + 6, 30, 30, 9, Col.Mix(a, 0xFF202634, .25f), 0xFF2A3040, 60); c.Text(hit.T.Substring(0, 1).ToUpperInvariant(), x + 24, ry + 27, 15, Col.White, 3, 1); } }
            else { c.Rect(x + 9, ry + 6, 30, 30, 9, 0x1CFFFFFF); c.Icon(hit.Ico, x + 15, ry + 12, 18, 0xE8FFFFFF); }
            float sw = MathF.Min(c.Measure(hit.Sub, 12.5f, 1), w * .42f); c.Text(hit.T, x + 52, ry + 27, 15, Col.White, on ? 2 : 1, 0, w - 76 - sw); c.Text(hit.Sub, x + w - 14, ry + 27, 12.5f, 0x90FFFFFF, 1, 2, w * .42f);
        }
        if (l.Count == 0) c.Text(L("Нічого не знайдено", "Nothing found"), x + w / 2, y + HN * HR / 2, 15, 0x90FFFFFF, 1, 1);
    }
    void Apps(View v, Canvas c, Ui ui, uint a, uint b)
    {
        Upload(); bool search = query.Trim() != ""; var l = Found(); var hl = search ? Hits() : null; int rows = (l.Count + AC - 1) / AC;
        if (!search) { row = Math.Clamp(row, 0, Math.Max(0, rows - AR)); sel = Math.Clamp(sel, 0, Math.Max(0, l.Count - 1)); } else sel = Math.Clamp(sel, 0, Math.Max(0, hl.Count - 1));
        float w = AC * ACW + 40, h = AH, x = MathF.Round((v.LW - w) / 2), y = MathF.Round(v == Dock ? top - 16 - h : BH + 8);
        Sheet(c, ui, x, y, w, h, a, b);
        // the search line: the keys go here while the list is open (the windows never take the focus: a keyboard hook brings them)
        float fx = x + 20, fy = y + 22, fw = w - 40, fh = 44;
        c.Rect(fx, fy, fw, fh, 14, 0x1AFFFFFF); c.Line(fx, fy, fw, fh, 14, 1, 0x1CFFFFFF); c.Icon(Ico.Search, fx + 14, fy + 12, 20, 0xB0FFFFFF);
        if (query == "") c.Text(L("Пошук: програми, файли, налаштування, шпалери… просто друкуйте", "Search programs, files, settings, wallpapers… just type"), fx + 46, fy + 28, 15, 0x80FFFFFF, 1, 0, fw - 60);
        else { float tw = c.Text(query, fx + 46, fy + 28, 15, Col.White, 2, 0, fw - 70); c.Rect(fx + 47 + MathF.Min(tw, fw - 70), fy + 12, 2, 20, 1, Col.A(a, .95f)); }
        float gx = x + 20, gy = fy + fh + 14;
        if (search)
        {
            Results(c, ui, hl, gx, gy, w - 40, a); float fy2 = y + h - 42;
            c.Text(hl.Count + " " + L("знайдено", "found") + (Files.Busy ? L(" · ще шукаю у файлах…", " · still looking in the files…") : ""), x + 24, fy2 + 23.5f, 12.5f, 0x80FFFFFF, 1);
            c.Text(L("↑ ↓ вибрати · Enter відкрити · Esc закрити", "↑ ↓ pick · Enter open · Esc close"), x + w - 24, fy2 + 23.5f, 12.5f, 0x80FFFFFF, 1, 2);
            return;
        }
        if (l.Count == 0) c.Text(T.Apps.Count == 0 ? L("Збираю програми…", "Looking for programs…") : L("Нічого не знайдено", "Nothing found"), x + w / 2, gy + AR * ACH / 2, 15, 0x90FFFFFF, 1, 1);
        for (int i = row * AC, end = Math.Min(l.Count, (row + AR) * AC); i < end; i++)
        {
            TApp ap = l[i]; int k = i - row * AC; float cx = gx + k % AC * ACW, cy = gy + k / AC * ACH; int at = i;
            float hv = ui.Button(c, "pa" + i, cx + 3, cy, ACW - 6, ACH - 4, () => Start(ap));
            bool on = i == sel && Lit; if (hv > 0 || on) c.Rect(cx + 3, cy, ACW - 6, ACH - 4, 16, Col.A(Col.White, MathF.Max(hv * .12f, on ? .16f : 0)));
            const float z = 54; float ix = cx + (ACW - z) / 2, iy = cy + 10; uint t = AppTex(ap);
            if (t != 0) Img(c, ap.Id, t, ix, iy, z);
            else { c.Grad(ix + 2, iy + 2, z - 4, z - 4, 14, Col.Mix(a, 0xFF202634, .25f), Col.Mix(b, 0xFF202634, .4f), 60); c.Text(ap.Name.Substring(0, 1).ToUpperInvariant(), ix + z / 2, iy + z * .67f, z * .42f, Col.White, 3, 1); }
            c.Text(ap.Name, cx + ACW / 2, cy + ACH - 18, 12, 0xE8FFFFFF, 1, 1, ACW - 14);
        }
        float by = y + h - 42;
        int n10 = l.Count % 10, n100 = l.Count % 100; string pl = n10 == 1 && n100 != 11 ? "програма" : n10 is >= 2 and <= 4 && n100 is < 12 or > 14 ? "програми" : "програм";
        c.Text(l.Count + " " + L(pl, l.Count == 1 ? "program" : "programs"), x + 24, by + 23.5f, 12.5f, 0x80FFFFFF, 1);
        if (rows > AR)   // where the page stands: a thin rail, the wheel scrolls
        {
            float rw = 120, rx = x + (w - rw) / 2, k = AR / (float)rows, p = row / (float)Math.Max(1, rows - AR);
            c.Rect(rx, by + 15, rw, 4, 2, 0x22FFFFFF); c.Rect(rx + (rw - rw * k) * p, by + 15, rw * k, 4, 2, 0xB0FFFFFF);
        }
        float sw = c.Measure(L("Пуск Windows", "Windows Start"), 12.5f, 2) + 44, sx = x + w - 16 - sw;
        float q2 = ui.Button(c, "pwin", sx, by + 4, sw, 30, () => { ClosePop(); T.Open("start"); });
        c.Rect(sx, by + 4, sw, 30, 10, Col.A(Col.White, .08f + q2 * .1f)); c.Icon(Ico.Win, sx + 12, by + 12, 14, 0xD0FFFFFF); c.Text(L("Пуск Windows", "Windows Start"), sx + 34, by + 24, 12.5f, 0xE0FFFFFF, 2);
    }
    void AppsKey(Ev e, int n)
    {
        var l = Found(); bool search = query.Trim() != "";
        if (e == Ev.Char)
        {
            if (n == 8) { if (query.Length > 0) query = query.Substring(0, query.Length - 1); sel = 0; row = 0; }
            else if (n == 13)
            {
                if (search) { var hl = Hits(); if (hl.Count > 0) { Hit hit = hl[Math.Clamp(sel, 0, hl.Count - 1)]; if (!hit.Keep) ClosePop(); hit.F?.Invoke(); Mark(); } }
                else if (l.Count > 0) Start(l[Math.Clamp(sel, 0, l.Count - 1)]);
            }
            else if (n >= 32 && query.Length < 60) { query += (char)n; sel = 0; row = 0; }
            return;
        }
        if (search)   // the list of results: up and down
        {
            int c = Hits().Count; if (n == 6) { ClosePop(); return; }
            sel = Math.Clamp(n switch { 7 or 1 => sel - 1, 8 or 2 => sel + 1, 9 => sel - HN, 10 => sel + HN, 3 => 0, 4 => c - 1, _ => sel }, 0, Math.Max(0, c - 1)); return;
        }
        int to = sel;
        switch (n)
        {
            case 6: ClosePop(); return;
            case 1: to--; break; case 2: to++; break; case 7: to -= AC; break; case 8: to += AC; break;
            case 9: to -= AC * AR; break; case 10: to += AC * AR; break; case 3: to = 0; break; case 4: to = l.Count - 1; break;
        }
        if (!Lit) to = sel;   // the first arrow only lights the program
        lit = true; sel = Math.Clamp(to, 0, Math.Max(0, l.Count - 1));
        if (sel / AC < row) row = sel / AC; else if (sel / AC >= row + AR) row = sel / AC - AR + 1;
    }
    bool lit; bool Lit => lit || query != "";   // the program Enter starts is lit

    /* ------------------------------------------------ the top bar ------------------------------------------------ */
    static readonly string[] MSU = { "січ.", "лют.", "бер.", "квіт.", "трав.", "черв.", "лип.", "серп.", "вер.", "жовт.", "лист.", "груд." }, MSE = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
    void DrawBar(View v, Canvas c, Ui ui)
    {
        var (a, b) = desk.Colors(v.Mon); float W = v.LW;
        c.Glass(0, 0, W, BH, 0, Col.A(a, .16f), Col.A(b, .14f), .5f); c.Rect(0, BH - 1, W, 1, 0, 0x1EFFFFFF);
        TWin act = T.Wins.Find(w => w.Act); string front = act != null && T.Groups.TryGetValue(act.G, out TGroup g) && g.Name != "" ? g.Name : L("Робочий стіл", "Desktop");
        float x = 6;
        x = Btn(v, c, ui, "apps", "", Ico.Grid, x, 1, false, ToggleApps);
        x = Btn(v, c, ui, "brand", "Yamato", null, x, 3, false, null); x = Btn(v, c, ui, "app", front, null, x, 2, false, null);
        x = Btn(v, c, ui, "wall", L("Шпалери", "Wallpapers"), null, x, 1, false, null); x = Btn(v, c, ui, "wid", L("Віджети", "Widgets"), null, x, 1, false, null);
        x = Btn(v, c, ui, "dirs", L("Папки", "Folders"), null, x, 1, false, null); Btn(v, c, ui, "tools", L("Інструменти", "Tools"), null, x, 1, false, null);
        DateTime n = DateTime.Now; int dw = ((int)n.DayOfWeek + 6) % 7;
        string clock = C.En ? $"{Widget.Short(true, dw)} {MSE[n.Month - 1]} {n.Day}   {Widget.Time(C, n)}" : $"{Widget.Short(false, dw)} {n.Day} {MSU[n.Month - 1]}   {Widget.Time(C, n)}";
        float r = W - 8;
        r = Btn(v, c, ui, "cal", clock, null, r, 2, true, null);
        r = Btn(v, c, ui, "cc", "", Ico.Sliders, r, 1, true, null);          // the control centre (like macOS): quick switches
        r = Btn(v, c, ui, "srch", "", Ico.Search, r, 1, true, ToggleApps);   // search (like Spotlight)
        if (desk.Data.Title != "") r = Btn(v, c, ui, "np", "", Ico.Music, r, 1, true, null);   // what plays now: the buttons under it
        r = Btn(v, c, ui, "bell", "", Ico.Bell, r, 1, true, () => T.Open("notif"));
        if (T.Bat >= 0) r = Btn(v, c, ui, "bat", T.Bat + "%", T.BatAc ? Ico.Bolt : Ico.Battery, r, 1, true, () => T.Open("power"));
        r = Btn(v, c, ui, "snd", "", T.Mute || T.Vol == 0 ? Ico.Mute : Ico.Vol, r, 1, true, null);
        r = Btn(v, c, ui, "net", "", T.Net == 2 ? Ico.Wifi : T.Net == 1 ? Ico.Lan : Ico.NoNet, r, 1, true, null);   // the menu: Wi-Fi networks, one click connects
        r = Btn(v, c, ui, "bt", "", Ico.Bt, r, 1, true, () => T.Open("bt"));        // Bluetooth settings of Windows
        r = Btn(v, c, ui, "tray", "", Ico.Up, r, 1, true, () => T.Open("tray"));    // the hidden icons of the Windows taskbar (it shows for 10 s)
        var langs = T.Langs; if (langs.Count > 1 && T.Lang >= 0 && T.Lang < langs.Count) Btn(v, c, ui, "lang", langs[T.Lang].Code, null, r, 2, true, null);
        if (pop != "" && popV == v) Menu(v, c, ui, a, b);
        var rg = new List<float> { 0, 0, W, BH }; if (pop != "" && popV == v) rg.AddRange(popR); app.P.Shape(v, rg.ToArray());
    }
    /// <summary>a word / an icon of the bar: its menu opens under it (do = an action instead)</summary>
    float Btn(View v, Canvas c, Ui ui, string id, string t, string ico, float x, int weight, bool right, Action act)
    {
        float tw = (t != "" ? c.Measure(t, 13.5f, weight) : 0) + (ico != null ? 18 + (t != "" ? 6 : 0) : 0) + 20; if (right) x -= tw;
        bool open = pop == id && popV == v; float ax = right ? x + tw : x;
        float h = ui.Button(c, "bm" + id, x, 3, tw, BH - 6, act ?? (() => Toggle(v, id, right ? MathF.Max(8, ax - Width(id)) : ax, BH + 6)));
        c.Rect(x, 4, tw, BH - 8, 8, Col.A(Col.White, open ? .2f : h * .12f));
        float tx = x + 10; if (ico != null) { c.Icon(ico, tx, BH / 2 - 9, 18, 0xF0FFFFFF); tx += 24; }
        if (t != "") c.Text(t, tx, BH / 2 + 5, 13.5f, Col.White, weight);
        return right ? x - 2 : x + tw + 2;
    }
    static float Width(string id) => id switch { "snd" => 310, "cal" => 290, "cc" => 300, "np" => 300, "net" => 330, _ => 240 };
    List<Row> BarRows(string kind)
    {
        var l = new List<Row>();
        switch (kind)
        {
            case "brand":
                if (C.Profs.Count > 0)
                {
                    foreach (Prof p in C.Profs) { Prof q = p; l.Add(new Row { T = p.Name, On = p.Id == C.ProfCur, F = () => desk.Prof.Go(q) }); }
                    l.Add(new Row { T = L("Профілі…", "Profiles…"), F = () => desk.Panel.Show("prof") }); l.Add(new Row { Sep = true });
                }
                l.Add(new Row { T = L("Показати стіл (сховати всі вікна)", "Show the desktop (hide all windows)"), F = () => T.Do("desk", 0) });
                l.Add(new Row { T = L("Пошук…   Alt+Пробіл", "Search…   Alt+Space"), F = ToggleApps });
                l.Add(new Row { T = L("Налаштування Yamato", "Yamato settings"), F = () => desk.Panel.Show() }); l.Add(new Row { T = L("Шпалери…", "Wallpapers…"), F = () => desk.Panel.Show("wall") });
                l.Add(new Row { T = L("Віджети…", "Widgets…"), F = () => desk.Panel.Show("wid") }); l.Add(new Row { T = L("Док і бар…", "Dock and bar…"), F = () => desk.Panel.Show("dock") }); l.Add(new Row { Sep = true });
                l.Add(new Row { T = L("Редагувати стіл", "Edit desktop"), On = desk.EditMode, F = () => desk.Command("edit") });
                l.Add(new Row { T = L("Чистий стіл (сховати віджети)", "Clean desktop (hide widgets)"), On = C.CleanDesktop, F = () => desk.Command("clean") });
                l.Add(new Row { T = L("Закріпити віджети", "Lock the widgets"), On = C.Locked, F = () => { C.Locked = !C.Locked; app.Save(); } });
                l.Add(new Row { T = L("Сховати іконки робочого столу", "Hide the desktop icons"), On = C.HideIcons, F = () => { C.HideIcons = !C.HideIcons; app.Save(); Sync(); } });
                l.Add(new Row { Sep = true }); l.Add(new Row { T = L("Вимкнути Yamato", "Turn Yamato off"), F = () => app.P.Quit = true }); break;
            case "dirs": return DirRows();
            case "dirdel": return DirDelRows();
            case "tools": return ToolRows();
            case "power2": return PowerRows();
            case "app":
            {
                TWin act = T.Wins.Find(w => w.Act);
                if (act != null)
                {
                    nint h = act.H; string path = T.Groups.TryGetValue(act.G, out TGroup g) ? g.Path : "";
                    if (path != "") l.Add(new Row { T = L("Нове вікно", "New window"), F = () => T.Launch(path) });
                    l.Add(new Row { T = L("Згорнути", "Minimize"), F = () => T.Do("min", h) }); l.Add(new Row { T = L("Закрити вікно", "Close the window"), F = () => T.Do("close", h) });
                }
                else l.Add(new Row { T = L("Налаштування Yamato", "Yamato settings"), F = () => desk.Panel.Show() });
                break;
            }
            case "wall":
                foreach (var d in Scenes.All) { string k = d.Key; l.Add(new Row { T = C.En ? d.En : d.Ua, On = C.Scene == k, Keep = true, F = () => { C.Scene = k; app.Save(); app.Animate(); } }); }
                l.Add(new Row { Sep = true }); l.Add(new Row { T = L("Своє фото чи відео…", "Own picture or video…"), F = () => desk.Panel.Show("wall") }); break;
            case "wid":
                foreach (Widget w in Widget.All) { string k = w.Key; l.Add(new Row { T = C.En ? w.En : w.Ua, On = desk.Has(k), Keep = true, F = () => desk.Toggle(k) }); }
                break;
            case "cc":
            {
                l.Add(new Row { T = L("Центр керування", "Control centre") });
                l.Add(new Row { T = L("Наступні шпалери", "Next wallpaper"), F = () => desk.Command("next") });
                l.Add(new Row { T = L("Шпалери реагують на музику", "Wallpapers react to music"), On = C.WallMusic, Keep = true, F = () => { C.WallMusic = !C.WallMusic; app.Save(); } });
                l.Add(new Row { T = L("Спектр звуку", "Sound spectrum"), On = C.VizStyle > 0, Keep = true, F = () => { C.VizStyle = C.VizStyle > 0 ? 0 : 1; app.Save(); } });
                l.Add(new Row { T = L("Налаштування звуку й спектра…", "Sound and spectrum settings…"), F = () => desk.Panel.Show("viz") });
                l.Add(new Row { T = L("Редагувати стіл", "Edit desktop"), On = desk.EditMode, F = () => desk.Command("edit") });
                l.Add(new Row { T = L("Чистий стіл (сховати віджети)", "Clean desktop (hide widgets)"), On = C.CleanDesktop, Keep = true, F = () => desk.Command("clean") });
                l.Add(new Row { T = L("Закріпити віджети", "Lock the widgets"), On = C.Locked, Keep = true, F = () => { C.Locked = !C.Locked; app.Save(); } });
                l.Add(new Row { T = L("Назви під віджетами", "Names under the widgets"), On = C.Titles, Keep = true, F = () => { C.Titles = !C.Titles; app.Save(); } });
                l.Add(new Row { T = L("Сховати іконки робочого столу", "Hide the desktop icons"), On = C.HideIcons, Keep = true, F = () => { C.HideIcons = !C.HideIcons; app.Save(); Sync(); } });
                l.Add(new Row { Sep = true });
                l.Add(new Row { T = L("Показати стіл (сховати всі вікна)", "Show the desktop (hide all windows)"), F = () => T.Do("desk", 0) });
                l.Add(new Row { T = L("Приховані піктограми панелі Windows", "Hidden icons of the Windows taskbar"), F = () => T.Open("tray") });
                l.Add(new Row { T = L("Bluetooth…", "Bluetooth…"), F = () => T.Open("bt") }); l.Add(new Row { T = L("Живлення і заряд…", "Power and charging…"), F = () => T.Open("power") });
                l.Add(new Row { T = L("Звук…", "Sound…"), F = () => T.Open("sound") }); l.Add(new Row { T = L("Мережі Windows…", "Windows networks…"), F = () => T.Open("nets") });
                l.Add(new Row { Sep = true });
                l.Add(new Row { T = L("Налаштування Yamato…", "Yamato settings…"), F = () => desk.Panel.Show() });
                break;
            }
            case "net":
            {
                string now = T.Net == 2 ? L("Wi-Fi підключено", "Wi-Fi connected") : T.Net == 1 ? L("Кабель підключено", "Cable connected") : L("Немає мережі", "No network");
                l.Add(new Row { T = now });
                var nets = T.Nets;
                if (nets.Count == 0) l.Add(new Row { T = T.NetsBusy ? L("Шукаю мережі…", "Looking for networks…") : L("Wi-Fi мереж не знайдено", "No Wi-Fi networks found") });
                foreach (TNet n in nets)
                {
                    TNet q = n; string t = n.Name + "   " + n.Sig + " %" + (n.Cur ? "" : n.Known ? "" : L("   · потрібен пароль", "   · needs a password"));
                    l.Add(new Row { T = t, On = n.Cur, Keep = !n.Cur && n.Known, F = n.Cur ? () => { } : n.Known ? () => T.Connect(q.Name) : () => T.Open("nets") });
                }
                l.Add(new Row { T = L("Оновити список", "Refresh the list"), Keep = true, F = () => T.ScanNets() });
                l.Add(new Row { Sep = true });
                l.Add(new Row { T = L("Налаштування мережі…", "Network settings…"), F = () => T.Open("net") });
                break;
            }
            case "np":
            {
                Data dt = desk.Data; l.Add(new Row { T = dt.Title + (dt.Artist != "" ? " — " + dt.Artist : "") });
                l.Add(new Row { T = L("Попередній", "Previous"), Keep = true, F = () => dt.Cmd("prev") });
                l.Add(new Row { T = dt.Playing ? L("Пауза", "Pause") : L("Грати", "Play"), Keep = true, F = () => dt.Cmd("play") });
                l.Add(new Row { T = L("Наступний", "Next"), Keep = true, F = () => dt.Cmd("next") });
                break;
            }
            case "lang":
            {
                var langs = T.Langs; for (int i = 0; i < langs.Count; i++) { int n = i; l.Add(new Row { T = langs[i].Name, On = i == T.Lang, F = () => T.UseLang(n) }); }
                l.Add(new Row { Sep = true }); l.Add(new Row { T = L("Налаштування мови", "Language settings"), F = () => T.Open("lang") }); break;
            }
        }
        return l;
    }
    void Sound(View v, Canvas c, Ui ui, uint a, uint b)
    {
        var outs = T.Outs; float w = Width("snd"), h = 108 + (outs.Count > 0 ? 26 + outs.Count * RH : 0) + 8 + RH + 8, x = Math.Clamp(popAx, 8, v.LW - w - 8), y = popAy;
        Sheet(c, ui, x, y, w, h, a, b); c.Text(L("Звук", "Sound"), x + 18, y + 30, 15, Col.White, 2);
        float vol = Math.Clamp(T.Vol, 0, 1); bool mute = T.Mute;
        float mh = ui.Button(c, "pmute", x + 12, y + 50, 36, 36, () => { T.SetMute(!T.Mute); Mark(); }); c.Dot(x + 30, y + 68, 17, Col.A(Col.White, mute ? .3f : .1f + mh * .1f)); c.Icon(mute ? Ico.Mute : Ico.Vol, x + 20, y + 58, 20, Col.White);
        float sx = x + 60, sw = w - 120, sy = y + 68; float sh = ui.Button(c, "pvol", sx - 8, sy - 14, sw + 16, 28, null, (p, _) => { T.SetVol(Math.Clamp((p * (sw + 16) - 8) / sw, 0, 1)); Mark(); });
        c.Rect(sx, sy - 3, sw, 6, 3, 0x30FFFFFF); c.Grad(sx, sy - 3, MathF.Max(6, sw * (mute ? 0 : vol)), 6, 3, a, b, 0); c.Dot(sx + sw * (mute ? 0 : vol), sy, 8 + sh * 2, Col.White);
        c.Text(T.Vol < 0 ? "–" : (int)(vol * 100 + .5f) + "%", x + w - 16, sy + 5, 13, 0xC8FFFFFF, 2, 2);
        float ry = y + 104;
        if (outs.Count > 0)
        {
            c.Text(L("Виводити звук через", "Play the sound on"), x + 18, ry + 14, 12, 0x90FFFFFF, 2); ry += 26;
            for (int i = 0; i < outs.Count; i++)
            {
                TOut o = outs[i]; string id = o.Id; float hv = ui.Button(c, "po" + i, x + 6, ry, w - 12, RH, () => { T.UseOut(id); Mark(); });
                c.Rect(x + 6, ry, w - 12, RH, 9, Col.A(Col.White, hv * .14f)); c.Icon(o.Kind == 1 ? Ico.Phones : o.Kind == 2 ? Ico.Screen : Ico.Vol, x + 16, ry + 7, 16, o.Def ? Col.White : 0xA0FFFFFF);
                c.Text(o.Name, x + 42, ry + 20, 13.5f, o.Def ? Col.White : 0xC8FFFFFF, o.Def ? 2 : 1, 0, w - 80); if (o.Def) c.Icon(Ico.Check, x + w - 32, ry + 7, 16, Col.White); ry += RH;
            }
        }
        c.Rect(x + 14, ry + 4, w - 28, 1, .5f, 0x24FFFFFF); ry += 8;
        float q = ui.Button(c, "pset", x + 6, ry, w - 12, RH, () => { ClosePop(); T.Open("sound"); }); c.Rect(x + 6, ry, w - 12, RH, 9, Col.A(Col.White, q * .14f)); c.Text(L("Налаштування звуку…", "Sound settings…"), x + 18, ry + 20, 13.5f, Col.White, 1);
    }
    void Calendar(View v, Canvas c, Ui ui, uint a, uint b)
    {
        DateTime now = DateTime.Today, m = new DateTime(now.Year, now.Month, 1).AddMonths(calM); int weeks = ((((int)m.DayOfWeek + 6) % 7) + DateTime.DaysInMonth(m.Year, m.Month) + 6) / 7;
        float w = Width("cal"), cell = 36, h = 96 + weeks * cell + (calM != 0 ? 40 : 12), x = Math.Clamp(popAx, 8, v.LW - w - 8), y = popAy; Sheet(c, ui, x, y, w, h, a, b);
        c.Text(Widget.DateText(C.En, now), x + 18, y + 28, 13, 0xB0FFFFFF, 1, 0, w - 36);
        c.Text(Widget.Month(C.En, m) + " " + m.Year, x + 18, y + 56, 17, Col.White, 2);
        float h1 = ui.Button(c, "pcl", x + w - 78, y + 36, 30, 30, () => { calM--; Mark(); }), h2 = ui.Button(c, "pcr", x + w - 44, y + 36, 30, 30, () => { calM++; Mark(); });
        c.Dot(x + w - 63, y + 51, 14, Col.A(Col.White, .06f + h1 * .14f)); c.Text("‹", x + w - 63, y + 57, 18, Col.White, 2, 1); c.Dot(x + w - 29, y + 51, 14, Col.A(Col.White, .06f + h2 * .14f)); c.Text("›", x + w - 29, y + 57, 18, Col.White, 2, 1);
        float gx = x + (w - 7 * cell) / 2, gy = y + 76;
        for (int i = 0; i < 7; i++) c.Text(Widget.Short(C.En, i), gx + i * cell + cell / 2, gy + 12, 11.5f, i >= 5 ? 0x90FFB4B4 : 0x90FFFFFF, 2, 1);
        int off = ((int)m.DayOfWeek + 6) % 7, days = DateTime.DaysInMonth(m.Year, m.Month);
        for (int d = 1; d <= days; d++)
        {
            int at = off + d - 1; float cx = gx + at % 7 * cell + cell / 2, cy = gy + 22 + at / 7 * cell + cell / 2; bool today = calM == 0 && d == now.Day;
            if (today) c.Dot(cx, cy, 15, a);
            c.Text(d.ToString(), cx, cy + 5, 13.5f, today && Col.Lum(a) > .6f ? 0xFF10131C : at % 7 >= 5 ? 0xFFFFC4C4 : Col.White, today ? 3 : 1, 1);
        }
        if (calM != 0) { float q = ui.Button(c, "pctd", x + 18, y + h - 34, 90, 26, () => { calM = 0; Mark(); }); c.Text(L("Сьогодні", "Today"), x + 18, y + h - 16, 12.5f, Col.A(Col.White, .7f + q * .3f), 2); }
    }
    void BarInput(View v, Ui ui, Ev e, float x, float y, int n)
    {
        switch (e)
        {
            case Ev.Move:
                ui.Move(x, y); app.P.Cursor(ui.Hot != "" && ui.Hot != "psheet" ? 1 : 0);
                if (pop != "" && popV == v && ui.Hot.StartsWith("bm") && pop != ui.Hot.Substring(2) && Array.IndexOf(BarPops, ui.Hot.Substring(2)) >= 0)   // a menu is open: the others open under the pointer
                { int i = ui.At(x, y); if (i >= 0) ui.Zones[i].Click?.Invoke(); }
                break;
            case Ev.Down: if (pop != "" && (popV != v || !InPop(x, y) && y >= BH)) { ClosePop(); break; } ui.Press(x, y); break;
            case Ev.Up: ui.Release(x, y); break;
            case Ev.Wheel: if (ui.Hot == "bmsnd" || ui.Hot == "pvol") T.SetVol(Math.Clamp(T.Vol, 0, 1) + n * .04f); break;
            case Ev.Leave: if (n == 2) ClosePop(); else ui.Leave(); break;
        }
    }
    static readonly string[] BarPops = { "brand", "app", "wall", "wid", "lang", "snd", "cal" };

    /// <summary>tests: made-up data and views that are not windows; a menu open, the mouse somewhere</summary>
    public void Fake(TaskSys t, View dock, View bar) { T = t; Dock = dock; Bar = bar; none = true; }
    public void FakeCenter(TaskSys t, View center, bool palette = false, string q = "", int selection = 0)
    {
        T = t; Center = center;
        if (Center != null) { Center.Shown = true; Center.Kind = palette ? "pal" : "qp"; if (palette) Palette.SetPose(q, selection, true); else Quick.Open(true); }
    }
    public void Pose(string kind, View v, string key, float x, float y) { pop = ""; popV = null; if (kind != "") OpenPop(v, kind, key, v == Bar ? x : 0, v == Bar ? BH + 6 : 0); if (kind == "apps") { query = key; popKey = ""; } mx = x; my = y; over = v == Dock && x >= 0; hoverKey = ""; }

    /* ------------------------------------------------ from Desk ------------------------------------------------ */
    public void Draw(View v, Canvas c, Ui ui)
    {
        if (v == Center) { if (v.Kind == "pal") Palette.Draw(v, c, ui); else Quick.Draw(v, c, ui); return; }
        if (T == null) return; if (v == Dock) DrawDock(v, c, ui); else if (v == Bar) DrawBar(v, c, ui);
    }
    public void Input(View v, Ui ui, Ev e, float x, float y, int n)
    {
        if (v == Center) { if (v.Kind == "pal") Palette.Input(v, ui, e, x, y, n); else Quick.Input(v, ui, e, x, y, n); if (Center != null) Center.Dirty = true; app.Animate(); return; }
        if (T == null) return;
        if (e == Ev.Key && n is 100 or 101) { if (n == 101) TogglePalette(); else ToggleApps(); return; }
        if (e is Ev.Key or Ev.Char) { if (pop == "apps") { AppsKey(e, n); if (popV != null) popV.Dirty = true; app.Animate(); } return; }
        if (e == Ev.Wheel && pop == "apps" && popV == v && InPop(x, y)) { if (query.Trim() != "") sel = Math.Max(0, sel - n); else row -= n; v.Dirty = true; app.Animate(); return; }
        if (e == Ev.Down && pop != "" && popV != v) ClosePop();
        if (v == Dock) DockInput(v, ui, e, x, y, n); else BarInput(v, ui, e, x, y, n);
        v.Dirty = true; app.Animate();
    }
}
