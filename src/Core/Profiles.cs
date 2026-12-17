using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Profiles: whole desktops (wallpaper, colours, widget style, widgets) switched with one click, or by themselves while a game or a chosen program is in front.
/// The same rules as prof6.js of the web version: the changes of a profile are kept in it (unless Lock), an automatic switch goes back when the program leaves.</summary>
sealed class Profiles
{
    readonly App app; readonly Desk desk; Config C => app.C;
    public Profiles(App a, Desk d) { app = a; desk = d; }
    string L(string uk, string en) => C.T(uk, en);

    /// <summary>a ready set: a whole desktop made for one purpose (wallpaper, colours, clock look, spectrum, widgets). Applying one never destroys the desktop of now:
    /// it becomes a set (profile) of its own and the old desktop stays as "My desktop". Clock: Clock.LookUa index; Viz: 0 off .. (Viz.cs); Pc: the PC widget detail, -1 = leave it</summary>
    public sealed record SetDef(string Id, string Ua, string En, string SubUa, string SubEn, string Ico, string Scene, string Pal, int Dim, int Clock, int Viz, bool Game, int Pc, (string k, int w, int h)[] Wid);
    public static readonly SetDef[] Sets =
    {
        new("daily", "Щоденний", "Everyday", "Годинник, плеєр, календар, погода й задачі", "Clock, player, calendar, weather and tasks",
            "daily", "glass", "scene", 0, 1, 1, false, -1, new[] { ("clock", 4, 1), ("now", 2, 1), ("cal", 2, 1), ("wx", 2, 1), ("tasks", 2, 1) }),
        new("focus", "Фокус", "Focus", "Задачі, нагадування й таймер; спокійні кольори, без спектра", "Tasks, reminders and a timer; calm colours, no spectrum",
            "focus", "aurora", "mono", 15, 2, 0, false, -1, new[] { ("clock", 4, 1), ("tasks", 2, 2), ("rem", 2, 1), ("timer", 1, 1), ("prog", 1, 1) }),
        new("minimal", "Мінімал", "Minimal", "Лише великий годинник і жива сцена", "Only a big clock and the live scene",
            "minimal", "ridges", "scene", 10, 2, 0, false, -1, new[] { ("clock", 4, 2) }),
        new("game", "Ігри", "Games", "Телеметрія ПК і музика; вмикається сам разом із грою", "PC telemetry and music; switches on with a game",
            "game", "synth", "scene", 10, 5, 1, true, 2, new[] { ("clock", 3, 1), ("pc", 3, 2), ("now", 2, 1), ("bat", 2, 1) }),
        new("music", "Музика", "Music", "Великий плеєр, спектр і погода", "A big player, the spectrum and the weather",
            "music", "waves", "scene", 0, 1, 1, false, -1, new[] { ("clock", 4, 1), ("now", 2, 2), ("wx", 2, 1) }),
        new("monitor", "Моніторинг", "Monitoring", "Широка панель ПК, активність і батареї на темній сцені", "A wide PC panel, activity and batteries on a dark scene",
            "monitor", "blackhole", "scene", 15, 6, 0, false, 2, new[] { ("clock", 3, 1), ("pc", 4, 2), ("act", 2, 1), ("bat", 2, 1) }),
        new("night", "Ніч", "Night", "Темний фон і годинник", "Dim wallpaper and a clock",
            "calm", "ridges", "mono", 55, 2, 0, false, -1, new[] { ("clock", 4, 1), ("timer", 1, 1) }),
        new("cinema", "Кіно", "Cinema", "Чистий стіл, без віджетів", "Clean desktop without widgets",
            "cinema", "nebula", "mono", 45, 1, 0, false, -1, Array.Empty<(string, int, int)>()),
        new("battery", "Економія", "Battery saver", "Легке скло й 30 кадрів/с", "Lite Glass and 30 FPS",
            "battery", "glass", "mono", 15, 1, 0, false, -1, new[] { ("clock", 3, 1), ("bat", 2, 1) }),
    };
    public static SetDef SetOf(string id) => Array.Find(Sets, s => s.Id == id);
    public static string IcoOf(string ic) => ic switch { "work" or "focus" => Ico.Check, "game" => Ico.Pad, "music" => Ico.Music, "calm" or "minimal" => Ico.Drop, "battery" => Ico.Battery, "cinema" => Ico.Play, "daily" => Ico.Screen, "monitor" => Ico.Chart, _ => Ico.User };
    public Prof Cur => C.Profs.Find(p => p.Id == C.ProfCur);
    public Prof Find(string id) => C.Profs.Find(p => p.Id == id);
    static string NewId() => Guid.NewGuid().ToString("N").Substring(0, 8);

    /// <summary>the desktop as it is now goes into the profile</summary>
    public void Snap(Prof p)
    {
        p.Scene = C.Scene; p.Own = C.Own; p.Fit = C.Fit; p.Pal = C.Palette; p.C1 = C.C1; p.C2 = C.C2; p.Glow = C.Glow; p.Style = C.Style; p.Dim = C.Dim;
        p.ClockLook = C.ClockLook; p.Zoom = C.Zoom; p.Titles = C.Titles; p.VizStyle = C.VizStyle; p.VizPos = C.VizPos; p.VizCol = C.VizCol; p.VizH = C.VizH; p.VizMirror = C.VizMirror; p.Rich = true;
        p.FrameLimit = C.Fps; p.Lite = C.LiteGlass; p.SaveBattery = C.Eco; p.Hidden = C.CleanDesktop;
        p.Sync = C.Sync; p.Screens.Clear(); foreach (var kv in C.MonScene) p.Screens[kv.Key] = kv.Value;
        p.PcDetail = C.PcDetail;
        p.Places = C.Places.ConvertAll(x => x.Copy());
    }
    void Load(Prof p)
    {
        C.Scene = Config.Wallpaper(p.Scene); C.Own = p.Own; C.Fit = p.Fit; C.Palette = p.Pal; C.C1 = p.C1; C.C2 = p.C2; C.Glow = p.Glow; C.Style = p.Style; C.Dim = p.Dim;
        // what a profile also keeps since 2.2 (an older profile, Rich = false, leaves these as they are)
        if (p.ClockLook >= 0) C.ClockLook = p.ClockLook; if (p.Zoom >= 0) C.Zoom = p.Zoom; if (p.VizStyle >= 0) C.VizStyle = p.VizStyle; if (p.VizPos >= 0) C.VizPos = p.VizPos; if (p.VizCol >= 0) C.VizCol = p.VizCol; if (p.VizH >= 0) C.VizH = p.VizH;
        if (p.FrameLimit >= 15)
        {
            C.Fps = p.FrameLimit; C.LiteGlass = p.Lite; C.Eco = p.SaveBattery; C.CleanDesktop = p.Hidden;
            C.Sync = p.Sync; C.MonScene.Clear(); foreach (var kv in p.Screens) C.MonScene[kv.Key] = kv.Value;
        }
        if (p.PcDetail >= 0) C.PcDetail = p.PcDetail;
        if (p.Rich) { C.Titles = p.Titles; C.VizMirror = p.VizMirror; }
        C.Places.Clear(); C.Places.AddRange(p.Places.ConvertAll(x => x.Copy()));
    }
    /// <summary>the desktop before the first profile is never lost: it becomes "My desktop"</summary>
    Prof Home()
    {
        Prof h = Cur; if (h != null) return h;
        h = new Prof { Id = NewId(), Name = L("Мій стіл", "My desktop"), Ico = "home" }; Snap(h); C.Profs.Insert(0, h); C.ProfCur = h.Id; return h;
    }
    public readonly record struct SwitchEvent(string Time, string ProfileName, bool Auto, string Reason);
    public readonly List<SwitchEvent> History = new();

    public void Go(Prof p, bool auto = false, string reason = "")
    {
        if (p == null) return; Prof cur = Home(); if (cur == p) return;
        if (!cur.Lock) Snap(cur);
        desk.BeginSwap(); Load(p); C.ProfCur = p.Id; if (!auto) { hot = ""; want = ""; C.ProfBack = ""; LastReason = ""; } else LastReason = reason ?? "";
        string r = auto ? (LastReason != "" ? LastReason : L("Автоправило", "Auto rule")) : L("Вручну", "Manual");
        History.Insert(0, new SwitchEvent(DateTime.Now.ToString("HH:mm:ss"), p.Name, auto, r));
        if (History.Count > 10) History.RemoveRange(10, History.Count - 10);
        desk.Arrange(); desk.EndSwap(); app.Save(); app.Animate(1); Log.Add("profile: " + p.Name + (auto ? " (by itself)" : ""));
    }
    /// <summary>create an independent copy of an existing profile</summary>
    public Prof Duplicate(Prof src)
    {
        if (src == null) return null;
        if (src == Cur && !src.Lock) Snap(src);
        string baseName = src.Name + L(" (копія)", " (copy)");
        string name = baseName; int n = 2;
        while (C.Profs.Exists(x => x.Name == name)) name = $"{baseName} {n++}";
        var copy = new Prof
        {
            Id = NewId(), Name = name, Ico = src.Ico, Tp = "",
            Scene = src.Scene, Own = src.Own, Fit = src.Fit, Pal = src.Pal,
            C1 = src.C1, C2 = src.C2, Glow = src.Glow, Style = src.Style, Dim = src.Dim,
            Game = src.Game, Lock = src.Lock, PcDetail = src.PcDetail,
            ClockLook = src.ClockLook, Zoom = src.Zoom, VizStyle = src.VizStyle, VizPos = src.VizPos, VizCol = src.VizCol, VizH = src.VizH, Titles = src.Titles, VizMirror = src.VizMirror, Rich = src.Rich,
            Places = src.Places.ConvertAll(x => x.Copy())
        };
        copy.Trigger = src.Trigger; copy.Priority = src.Priority; copy.Days = src.Days;
        copy.StartHour = src.StartHour; copy.EndHour = src.EndHour;
        copy.Hidden = src.Hidden; copy.FrameLimit = src.FrameLimit; copy.Lite = src.Lite; copy.SaveBattery = src.SaveBattery;
        copy.Sync = src.Sync; foreach (var kv in src.Screens) copy.Screens[kv.Key] = kv.Value;
        copy.Apps.AddRange(src.Apps);
        int at = C.Profs.IndexOf(src);
        if (at >= 0) C.Profs.Insert(at + 1, copy); else C.Profs.Add(copy);
        app.Save();
        return copy;
    }
    /// <summary>a new profile of the desktop as it is now</summary>
    public Prof Add()
    {
        Prof before = Home(); if (!before.Lock) Snap(before);
        int n = C.Profs.Count + 1; string name; do name = L("Набір ", "Set ") + n++; while (C.Profs.Exists(x => x.Name == name));
        var p = new Prof { Id = NewId(), Name = name, Ico = "home" }; Snap(p); C.Profs.Add(p); C.ProfCur = p.Id; C.ProfBack = ""; app.Save(); return p;
    }
    /// <summary>put a ready set straight onto the desktop of now (the first run, the reset): no new profile</summary>
    public void Put(SetDef s)
    {
        if (s == null) return;
        C.Own = ""; C.Fit = 0; C.Style = 0; C.CleanDesktop = false; C.Scene = s.Scene; C.Dim = s.Dim; C.Palette = s.Pal; C.ClockLook = s.Clock; C.VizStyle = s.Viz; if (s.Pc >= 0) C.PcDetail = s.Pc;
        C.Places.Clear(); C.Places.AddRange(desk.Lay(s.Wid)); desk.Arrange(); app.Save(); app.Animate(.5);
    }
    /// <summary>a ready set from the settings, the Command Palette or the Quick Panel: its set (profile) is switched on, made the first time.
    /// The desktop of now is kept ("My desktop" or its own set) and the change can be taken back with "Undo"</summary>
    public Prof ApplySet(string id, bool separate = false)
    {
        SetDef s = SetOf(id); if (s == null) return null;
        Prof previous = C.Profs.Find(p => p.Tp == id);
        Prof ex = separate ? null : previous; if (ex != null && ex == Cur) return ex;
        desk.Remember("Набір: " + s.Ua, "Set: " + s.En);
        if (ex != null) { Go(ex); return ex; }
        Home();
        var n = new Prof { Id = NewId(), Name = C.En ? s.En : s.Ua, Ico = s.Ico, Tp = s.Id, Scene = s.Scene, Pal = s.Pal, Dim = s.Dim, Style = 0, Game = s.Game, C1 = C.C1, C2 = C.C2, Glow = C.Glow,
            ClockLook = s.Clock, VizStyle = s.Viz, Titles = C.Titles, VizMirror = C.VizMirror, Rich = true, Places = desk.Lay(s.Wid) };
        if (previous != null)
        {
            n.Tp = "";
            string label = n.Name; int number = 2;
            while (C.Profs.Exists(p => p.Name == n.Name)) n.Name = label + " " + number++;
            if (n.Game && C.Profs.Exists(p => p.Game)) n.Game = false;
        }
        n.PcDetail = s.Pc;
        n.FrameLimit = id is "battery" or "cinema" ? 30 : C.Fps;
        n.Lite = id is "battery" or "cinema" || C.LiteGlass;
        n.SaveBattery = id == "battery" || C.Eco;
        n.Hidden = id == "cinema";
        if (id == "night") { n.StartHour = 22; n.EndHour = 7; }
        C.Profs.Add(n); Go(n); return n;
    }
    /// <summary>the desktop kept by Desk.Remember comes back</summary>
    public void Restore(Prof p) => Load(p);
    public void Remove(Prof p)
    {
        desk.Remember("Набір видалено: " + p.Name, "Set deleted: " + p.Name);
        C.Profs.Remove(p); if (C.ProfCur == p.Id) C.ProfCur = ""; if (C.ProfBack == p.Id) C.ProfBack = ""; if (hot == p.Id) hot = ""; app.Save();
    }    /// <summary>what the switch of a profile says under its name</summary>
    public string Note(Prof p) => p.Id == C.ProfCur ? L("Увімкнено", "On") : p.Apps.Count > 0 ? L("Разом із ", "With ") + p.Apps[0].name + (p.Apps.Count > 1 ? " +" + (p.Apps.Count - 1) : "") : p.Game ? L("Разом із грою", "With a game") : L("Натисни, щоб увімкнути", "Click to switch on");

    /* ------------------------------------------------ switching by itself ------------------------------------------------ */
    static readonly HashSet<string> notGames = new() { "chrome.exe", "msedge.exe", "firefox.exe", "opera.exe", "opera_gx.exe", "brave.exe", "vivaldi.exe", "yandex.exe", "vlc.exe", "mpv.exe", "mpc-hc64.exe", "mpc-be64.exe", "potplayermini64.exe", "wmplayer.exe", "video.ui.exe", "applicationframehost.exe", "powerpnt.exe", "explorer.exe", "yamatocore.exe",
        // programs and system windows that can cover the whole screen but are not games (a full-screen chat or editor, the screenshot overlay, Start, search, the lock screen)
        "claude.exe", "telegram.exe", "discord.exe", "code.exe", "cursor.exe", "devenv.exe", "windowsterminal.exe", "cmd.exe", "powershell.exe", "notepad.exe", "obs64.exe", "taskmgr.exe", "systemsettings.exe",
        "snippingtool.exe", "screenclippinghost.exe", "shellexperiencehost.exe", "searchhost.exe", "startmenuexperiencehost.exe", "textinputhost.exe", "lockapp.exe", "dwm.exe", "sihost.exe" };
    string hot = "", want = ""; double wantAt; public bool Watch, AutoHold;   // Watch: the settings page of profiles is open; AutoHold: pause automatic switches from Quick Panel
    public void ResetSwitch() { hot = C.ProfBack != "" ? C.ProfCur : ""; want = ""; wantAt = app.Now; LastReason = ""; }
    public bool LastAuto => C.ProfBack != "" || hot != "";
    public string LastReason { get; private set; } = "";
    public readonly List<(string exe, string name)> Seen = new();
    public string StatusText()
    {
        Prof cur = Cur;
        string name = cur != null && cur.Name != "" ? cur.Name : L("Стандартний", "Default");
        if (AutoHold) return name + " · " + L("утримано", "held");
        if (LastAuto) return name + " · " + (LastReason != "" ? L("авто: ", "auto: ") + LastReason : L("авто", "auto"));
        return name + (cur == null ? " · " + L("готовий", "ready") : "");
    }
    public readonly record struct QuickItem(Prof Existing, string TplId, string Name, string Sub, string Icon, bool Active, bool AutoRule);
    public List<QuickItem> QuickItems(int limit = 5)
    {
        var list = new List<QuickItem>(5);
        var usedTpl = new HashSet<string>();
        Prof cur = Cur;
        var ordered = new List<Prof>();
        if (cur != null) ordered.Add(cur);
        foreach (Prof p in C.Profs) if (p != cur) ordered.Add(p);
        foreach (Prof p in ordered)
        {
            if (list.Count >= limit) break;
            if (p.Tp != "") usedTpl.Add(p.Tp);
            bool active = p.Id == C.ProfCur;
            bool autoRule = p.Game || p.Apps.Count > 0 || p.Trigger > 0;
            string sub = active
                ? (LastAuto ? L("Авто · активний", "Auto · active") : L("Активний", "Active"))
                : p.Apps.Count > 0 ? L("Авто: ", "Auto: ") + p.Apps[0].name
                : p.Game ? L("Авто · гра", "Auto · game")
                : p.Trigger > 0 ? RuleName(p.Trigger) : L("Мій набір", "My set");
            list.Add(new QuickItem(p, p.Tp, p.Name, sub, IcoOf(p.Ico), active, autoRule));
        }
        foreach (SetDef s in Sets)
        {
            if (list.Count >= limit) break;
            if (usedTpl.Contains(s.Id)) continue;
            string sub = s.Game ? L("Набір · авто з грою", "Set · auto with a game") : L("Готовий набір", "Ready set");
            list.Add(new QuickItem(null, s.Id, C.En ? s.En : s.Ua, sub, IcoOf(s.Ico), false, s.Game));
        }
        return list;
    }
    public void ToggleAutoHold() { AutoHold = !AutoHold; app.Changed(); }
    public string RuleName(int trigger) => trigger switch
    {
        1 => L("Розклад", "Schedule"),
        2 => L("На батареї", "On battery"),
        3 => L("Від мережі", "Plugged in"),
        4 => L("Кілька екранів", "Multiple displays"),
        5 => L("Повний екран", "Fullscreen"),
        6 => L("Музика", "Music playing"),
        _ => L("Вимкнено", "Off")
    };
    internal static bool Scheduled(Prof p, DateTime local)
    {
        // A Friday evening shift continues into Saturday morning.
        int hour = local.Hour;
        bool wraps = p.StartHour >= p.EndHour;
        if (wraps ? hour >= p.EndHour && hour < p.StartHour : hour < p.StartHour || hour >= p.EndHour) return false;
        var day = wraps && hour < p.EndHour ? local.AddDays(-1).DayOfWeek : local.DayOfWeek;
        bool weekend = day is DayOfWeek.Saturday or DayOfWeek.Sunday;
        return p.Days == 0 || (p.Days == 2) == weekend;
    }

    internal (Prof target, string reason, bool game) Match(string exe, DateTime local)
    {
        bool full = app.Views.Exists(v => v.Full);
        bool game = full && !string.IsNullOrEmpty(exe) && !notGames.Contains(exe);
        Prof best = null; string reason = ""; int bestRank = -1; bool guessed = false;
        foreach (Prof p in C.Profs)
        {
            bool direct = exe != "" && p.Apps.Exists(a => a.exe == exe);
            bool gaming = !direct && game && p.Game;
            bool match = direct || gaming || (p.Trigger switch
            {
                1 => Scheduled(p, local),
                2 => app.Battery,
                3 => !app.Battery,
                4 => app.Views.Count > 1,
                5 => full,
                6 => desk.Data.Playing,
                _ => false
            });
            if (!match) continue;
            int rank = p.Priority * 4 + (direct ? 3 : gaming ? 2 : 1);
            if (rank <= bestRank) continue;
            bestRank = rank; best = p; guessed = gaming;
            reason = direct ? exe : gaming ? L("Гра", "Game") : RuleName(p.Trigger);
        }
        return (best, reason, guessed);
    }

    public void Tick()
    {
        if (app.SafeMode) return;
        desk.Data.FrontNeed = Watch || !AutoHold && C.Profs.Exists(p => p.Game || p.Apps.Count > 0);
        string exe = desk.Data.FrontNeed ? desk.Data.FrontExe : "";
        if (exe != "" && !notGames.Contains(exe) && !Seen.Exists(s => s.exe == exe)) { Seen.Insert(0, (exe, desk.Data.FrontName)); if (Seen.Count > 12) Seen.RemoveAt(12); }
        if (AutoHold) return;
        var (m, reason, guessed) = Match(exe, DateTime.Now);
        string id = m?.Id ?? "";
        // a rule starts at once, it ends after 12 s (Alt+Tab out of a game for a while changes nothing: every switch rebuilds the desktop)
        if (id != want) { want = id; wantAt = app.Now; }
        if (id == hot || id == "" && app.Now - wantAt < 12) return;
        if (guessed && app.Now - wantAt < 3) return;   // "a game" is a guess (a full-screen program in front): it must stay in front for 3 s, a pop-up window must not change the desktop
        string was = hot; hot = id;
        if (id != "")
        {
            if (C.ProfCur != id)
            {
                string from = C.ProfBack != "" ? C.ProfBack : Home().Id;
                Go(m, true, reason); C.ProfBack = from; app.Save();
            }
        }
        else if (C.ProfBack != "" && C.ProfCur == was) { Prof b = Find(C.ProfBack); C.ProfBack = ""; if (b != null) Go(b, true, ""); }
        else C.ProfBack = "";
    }
}
