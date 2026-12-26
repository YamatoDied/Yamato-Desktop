using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Командний центр Yamato 2.0 (QuickPanel + CommandPalette + пошук програм). Без Dock, Top Bar та системного втручання.</summary>
sealed class Shell
{
    readonly App app; readonly Desk desk; readonly Config C; TaskSys T; bool started;
    public View Center;
    public readonly QuickPanel Quick;
    public readonly CommandPalette Palette;
    readonly Dictionary<string, uint> tex = new();
    readonly Dictionary<string, (float k, bool sq)> fit = new();

    public Shell(App a, Desk d)
    {
        app = a; desk = d; C = a.C;
        Quick = new QuickPanel(a, d, this);
        Palette = new CommandPalette(a, d, this);
    }

    string L(string uk, string en) => C.T(uk, en);
    public bool Has(View v) => v != null && v == Center;
    public bool Over(View m) => Center != null && Center.Mon == m && Center.Shown;
    public void Add(List<View> l) { if (Center != null && Center.Shown) l.Add(Center); }
    public bool IsQuickOpen => Center != null && Center.Shown && Center.Kind == "qp";
    public bool IsPaletteOpen => Center != null && Center.Shown && Center.Kind == "pal";
    public bool CenterMoving => Center != null && Center.Shown && (Center.Kind == "qp" ? Quick.Moving : Palette.Moving);
    public TaskSys Tasks => T;

    public void Sync()
    {
        if (app.SafeMode) return;
        EnsureTasks();
        if (Center != null && Center.Shown && Center.Mon != null && Center.Mon.Full) CloseCenter();
        if (T != null) { T.Live = false; T.Sound = IsQuickOpen; }
    }

    void EnsureTasks()
    {
        if (started || app.SafeMode) return;
        T = app.P.Tasks();
        if (T != null) T.Start();
        started = true;
    }

    public void Close()
    {
        CloseCenter();
        foreach (uint old in tex.Values) if (old != 0) { uint t = old; GL.Drop(ref t); }
        tex.Clear(); fit.Clear();
        if (T != null) { T.Live = false; T.Sound = false; }
        app.P.WinKey(null);
    }

    public void ToggleQuickPanel() { if (IsQuickOpen) CloseCenter(); else OpenCenter("qp"); }
    public void TogglePalette() { if (IsPaletteOpen) CloseCenter(); else OpenCenter("pal"); }

    public void OpenCenter(string kind)
    {
        if (app.SafeMode) { desk.Panel.Show(); return; }
        EnsureTasks();
        View m = null;
        if (app.P.Pointer(out int px, out int py))
            m = app.Views.Find(v => px >= v.X && px < v.X + v.W && py >= v.Y && py < v.Y + v.H);
        m ??= app.Views.Find(v => v.Main) ?? (app.Views.Count > 0 ? app.Views[0] : null);
        if (m == null) return;

        CloseCenter();
        var (vx, vy, vw, vh) = kind == "pal" ? CommandPalette.PlaceView(m) : QuickPanel.PlaceView(m);
        var v = new View { Id = "center-" + kind, Kind = kind, Mon = m, Scale = kind == "pal" ? CommandPalette.FitScale(m) : QuickPanel.FitScale(m), Hz = m.Hz, X = vx, Y = vy, W = vw, H = vh, Main = false };
        if (!app.P.OpenOver(v)) { desk.Panel.Show(); return; }
        Center = v; Center.Shown = true;
        if (kind == "pal") Palette.Open(); else Quick.Open();
        if (T != null) T.Sound = kind == "qp";
        app.P.Watch(v); app.P.Keys(v);
        app.Changed(); app.Animate(.4);
    }

    public void CloseCenter()
    {
        if (Center == null) return;
        View v = Center;
        Center = null;
        app.P.Watch(null); app.P.Keys(null); app.P.WinKey(null);
        app.P.Current(v); v.Free(); app.P.Close(v);
        if (T != null) T.Sound = false;
        app.Changed();
    }

    public void End() { Close(); T?.Restore(); T?.Stop(); }

    public void Full()
    {
        if (Center != null && Center.Shown && Center.Mon != null && Center.Mon.Full) CloseCenter();
    }

    public void Tick()
    {
        if (T == null || !T.Fresh) return;
        T.Fresh = false; UploadIcons();
        if (Center != null) Center.Dirty = true;
    }

    double cornerAt; bool cornerFired, warmed; int filesGen;
    public void Step(float dt)
    {
        if (IsPaletteOpen)   // what was read in the background shows up at once and not with the next key
        {
            Tick(); if (filesGen != Files.Gen) { filesGen = Files.Gen; Center.Dirty = true; }
            if (app.P.FrontMoved()) CloseCenter();
        }
        if (!warmed && app.Now > 15) { warmed = true; if (T != null && !app.NoSave && !app.SafeMode && !app.Report && C.PaletteHotkey != "") { T.Ask("apps"); if (C.SearchFiles) Files.Warm(); } }   // the first search after the start already knows everything
        if (C.CornerTrigger && !app.SafeMode && !IsQuickOpen && !IsPaletteOpen && app.P.Pointer(out int cpx, out int cpy))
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
    }

    internal List<TApp> FoundApps(string rawQuery)
    {
        var l = new List<(int r, float use, TApp a)>();
        if (T == null) return new List<TApp>();
        string q = (rawQuery ?? "").Trim(); var find = new Query(q);
        foreach (TApp a in T.Apps)
        {
            if (q == "") l.Add((0, C.RememberApps ? AppUse.Score(a.Path) : 0, a));
            else if (find.Hit(a.Name, out int r)) l.Add((r, C.RememberApps ? AppUse.Score(a.Path) : 0, a));
        }
        if (l.Count == 0 && q != "") foreach (TApp a in T.Apps) if (find.Near(a.Name)) l.Add((8, C.RememberApps ? AppUse.Score(a.Path) : 0, a));
        l.Sort((x, y) =>
        {
            int c = x.r.CompareTo(y.r); if (c != 0) return c;
            c = y.use.CompareTo(x.use); if (c != 0) return c;
            return string.Compare(x.a.Name, y.a.Name, StringComparison.CurrentCultureIgnoreCase);
        });
        int lim = q == "" ? 8 : 24;
        var res = new List<TApp>(Math.Min(lim, l.Count));
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // a program with a shortcut and an entry added by hand is still one program: the more used of the two stays
        for (int i = 0; i < l.Count && res.Count < lim; i++) if (names.Add(l[i].a.Name)) res.Add(l[i].a);
        return res;
    }

    /// <summary>open windows by their title or program: the search goes to a window that is already there. The one in front comes last</summary>
    internal List<(TWin w, TGroup g, int r)> FoundWindows(Query find, int n)
    {
        var l = new List<(TWin w, TGroup g, int r)>(); if (T == null) return l; var groups = T.Groups;
        foreach (TWin w in T.Wins)
        {
            groups.TryGetValue(w.G, out TGroup g); bool title = find.Hit(w.Title, out int r); int by = 9; bool name = g != null && find.Hit(g.Name, out by);
            if (title || name) l.Add((w, g, Math.Min(r, by)));
        }
        l.Sort((x, y) => { int c = x.r.CompareTo(y.r); if (c == 0) c = x.w.Act.CompareTo(y.w.Act); return c != 0 ? c : string.Compare(x.w.Title, y.w.Title, StringComparison.CurrentCultureIgnoreCase); });
        if (l.Count > n) l.RemoveRange(n, l.Count - n); return l;
    }

    internal void RunApp(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        EnsureTasks();
        if (T?.Launch(path) == true && C.RememberApps && !app.NoSave) AppUse.Bump(path);
    }

    internal void UploadIcons()
    {
        if (T == null) return;
        while (T.Take(out string k, out Pix p))
        {
            if (tex.Count > 256)
            {
                foreach (uint old in tex.Values) if (old != 0) { uint t0 = old; GL.Drop(ref t0); }
                tex.Clear(); fit.Clear();
            }
            if (tex.TryGetValue(k, out uint prev) && prev != 0) GL.Drop(ref prev);
            tex[k] = p != null && p.W > 0 ? Picture.Load(p, true) : 0;
            if (p != null && p.W > 0) fit[k] = Fit(p);
        }
    }

    internal uint AppTex(TApp a)
    {
        if (T == null || a == null) return 0;
        if (tex.TryGetValue(a.Id, out uint t)) return t;
        if (a.Path != "") T.Want(a.Id, a.Path);
        return 0;
    }

    static (float k, bool sq) Fit(Pix p)
    {
        int w = p.W, h = p.H, x0 = w, y0 = h, x1 = -1, y1 = -1;
        byte A(int x, int y) => p.D[(y * w + x) * 4 + 3];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (A(x, y) > 20) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        if (x1 < 0) return (1, false);
        float ext = MathF.Max(x1 - x0 + 1, y1 - y0 + 1) / (float)Math.Max(w, h);
        int m = Math.Max(1, w / 32);
        bool sq = A(m, m) > 200 && A(w - 1 - m, m) > 200 && A(m, h - 1 - m) > 200 && A(w - 1 - m, h - 1 - m) > 200;
        return (ext < .4f ? 1f : .94f / Math.Clamp(ext, .4f, 1f), sq);
    }

    internal void DrawAppIcon(Canvas c, string key, uint t, float x, float y, float z)
    {
        if (t == 0) return;
        float k = 1; bool sq = false;
        if (fit.TryGetValue(key, out var f)) { k = f.k; sq = f.sq; }
        float s = z * k, ix = x + (z - s) / 2, iy = y + (z - s) / 2;
        c.Image(t, ix, iy, s, s, sq ? s * .22f : 0);
    }

    internal static bool Fits(string name, string q, out int rank)
    {
        return new Query(q).Hit(name, out rank);
    }
    /// <summary>opens a file or a folder found by the search and remembers it, when the user lets Yamato remember</summary>
    internal void OpenFile(string path)
    {
        EnsureTasks();
        if (T?.Launch(path) == true && C.RememberApps && !app.NoSave) { AppUse.Bump(path); Files.Touch(path); }
    }
    /// <summary>Ctrl+Enter: a project opens in the terminal, anything else is shown in its folder</summary>
    internal void OpenBeside(string path, bool terminal)
    {
        EnsureTasks(); if (T == null || path.Contains('"')) return;
        if (!terminal) { T.Tool("explorer.exe", "/select,\"" + path + "\""); return; }
        string wt = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "wt.exe");
        if (System.IO.File.Exists(wt)) T.Tool(wt, "-d \"" + path + "\"");
        else T.Tool("powershell.exe", "-NoExit -Command \"Set-Location -LiteralPath '" + path.Replace("'", "''") + "'\"");
        if (C.RememberApps && !app.NoSave) { AppUse.Bump(path); Files.Touch(path); }
    }

    internal static readonly (string id, string ico, string ua, string en, string keys)[] Pages =
    {
        ("home", Ico.Home, "Огляд", "Overview", "overview огляд home головна старт профілі presets"),
        ("power", Ico.Chart, "Продуктивність", "Performance", "режими баланс еко fps power"),
        ("rules", Ico.Bolt, "Автоматизація", "Automation", "rules правила розклад schedule"),
        ("wall", Ico.Picture, "Шпалери", "Wallpapers", "wallpaper шпалери фон картинка відео video glsl"),
        ("wid", Ico.Grid, "Віджети", "Widgets", "widgets віджети додати pc моніторинг"),
        ("widlook", Ico.Drop, "Вигляд віджетів", "Look of the widgets", "look style glass code graphite стиль скло код графіт колір розмір віджети widgets colour size"),
        ("clock", Ico.Clock, "Годинник", "Clock", "clock годинник шрифт час font"),
        ("look", Ico.Drop, "Вигляд вікон", "Windows", "look theme тема світла темна акцент colour accent size розмір звук спектр"),
        ("presets", Ico.Layers, "Пресети", "Presets", "presets templates шаблони пресети"),
        ("prof", Ico.Sliders, "Мої столи", "My desktops", "sets набори profiles профілі ігри робота ніч"),
        ("ctrl", Ico.Bolt, "Керування", "Controls", "controls керування гарячі клавіші hotkeys tray"),
        ("tasks", Ico.Check, "Задачі", "Tasks", "tasks todo задачі список справи"),
        ("rem", Ico.Bell, "Нагадування", "Reminders", "reminders нагадування дати"),
        ("note", Ico.Pen, "Нотатка", "Note", "note нотатка записи")
    };

    public void FakeCenter(TaskSys t, View center, bool palette = false, string q = "", int selection = 0)
    {
        T = t; Center = center;
        if (Center != null)
        {
            Center.Shown = true;
            Center.Kind = palette ? "pal" : "qp";
            if (palette) Palette.SetPose(q, selection, true);
            else Quick.Open(true);
        }
    }

    public void Draw(View v, Canvas c, Ui ui)
    {
        if (v != Center || v == null) return;
        if (v.Kind == "pal") Palette.Draw(v, c, ui);
        else Quick.Draw(v, c, ui);
    }

    public void Input(View v, Ui ui, Ev e, float x, float y, int n)
    {
        if (v != Center || v == null) return;
        if (v.Kind == "pal") Palette.Input(v, ui, e, x, y, n);
        else Quick.Input(v, ui, e, x, y, n);
        if (Center != null) Center.Dirty = true;
        app.Animate();
    }
}
