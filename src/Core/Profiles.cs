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
    // Ax/Ay are relative to the free space for the widget, offsets are in whole block units.
    public readonly record struct Slot(string k, int w, int h, float Ax, float Ay, float Dx = 0, float Dy = 0);
    public sealed record SetDef(string Id, string Ua, string En, string SubUa, string SubEn, string Ico, string Scene, string Pal, int Dim, int Clock, int Viz, bool Game, int Pc, Slot[] Wid, int Style = 0);
    public static readonly SetDef[] Sets =
    {
        new("daily", "Щоденний", "Everyday", "Час угорі й чотири картки вздовж нижнього краю", "Time above a dock of four everyday widgets",
            "daily", "glass", "scene", 0, 14, 1, false, -1,
            [new("clock",4,2,.5f,.12f), new("now",2,1,.5f,1,-3), new("cal",2,1,.5f,1,-1), new("wx",2,1,.5f,1,1), new("tasks",2,1,.5f,1,3)]),
        new("focus", "Фокус", "Focus", "Ліворуч задачі, нагадування й таймер. Справа вільний простір", "Tasks, reminders and timer on the left with room to work",
            "focus", "aurora", "mono", 15, 12, 0, false, -1,
            [new("clock",3,2,0,.5f,0,-1.5f), new("tasks",2,2,0,.5f,0,.5f), new("rem",2,1,0,.5f,2), new("timer",1,1,0,.5f,2,1), new("prog",1,1,0,.5f,3,1)]),
        new("minimal", "Мінімал", "Minimal", "Лише час над хребтами в тумані", "A single clock above the misty ridges",
            "minimal", "ridges", "scene", 14, 17, 0, false, -1, [new("clock",4,2,.5f,.42f)]),
        new("game", "Ігри", "Games", "Показники ПК, музика й заряд. Автозапуск разом із грою", "PC stats, music and battery. Switches on with a game",
            "game", "synth", "scene", 10, 5, 1, true, 2,
            [new("clock",2,1,1,0), new("pc",3,2,0,0), new("now",2,1,0,1), new("bat",2,1,1,1)]),
        new("music", "Музика", "Music", "Скляний плеєр у центрі, спектр і погода", "A glass player in the middle with spectrum and weather",
            "music", "waves", "scene", 8, 16, 1, false, -1,
            [new("clock",2,1,.5f,.5f,1,-.5f), new("now",2,2,.5f,.5f,-1), new("wx",2,1,.5f,.5f,1,.5f)], Look.Glass),
        new("monitor", "Моніторинг", "Monitoring", "Навантаження ПК ліворуч, програми й заряд праворуч", "System load on the left, programs and battery on the right",
            "monitor", "blackhole", "scene", 8, 6, 0, false, 2,
            [new("clock",3,2,0,0), new("pc",4,2,0,1), new("act",2,1,1,1), new("bat",2,1,1,1,0,-1)]),
        new("night", "Ніч", "Night", "Приглушене місячне світло й таймер для читання", "A quiet reading timer in the moonlight",
            "calm", "lunar", "mono", 28, 2, 0, false, -1, [new("clock",3,2,.72f,.14f), new("timer",1,1,.5f,.88f)]),
        new("cinema", "Кіно", "Cinema", "Панорама без віджетів у легкому режимі, 30 FPS", "An uninterrupted panorama in Lite at 30 FPS",
            "cinema", "local", "mono", 5, 0, 0, false, -1, []),
        new("battery", "Економія", "Battery saver", "Час і заряд в одному рядку. Легкий режим, 30 FPS", "Time and charge in one row. Lite at 30 FPS",
            "battery", "zen", "mono", 15, 0, 0, false, -1, [new("clock",2,1,0,1), new("bat",2,1,0,1,2)]),
        new("kyoto", "Вечір у Кіото", "Kyoto dusk", "Стрілковий циферблат і календар біля води", "An analogue dial and calendar by the water",
            "calm", "torii", "scene", 6, 11, 0, false, -1, [new("clock",4,2,.04f,.34f), new("cal",2,1,.04f,.34f,.9f,1.5f)]),
        new("orbit", "Орбіта", "Orbit", "Час на кільцях, заряд і прогрес дня праворуч", "Orbital time, battery and day progress on the right",
            "monitor", "saturn", "scene", 5, 10, 0, false, -1, [new("clock",4,2,1,.5f,0,-.5f), new("bat",1,1,1,.5f,-2,1), new("prog",1,1,1,.5f,-1,1)]),
        new("studio", "Майстерня", "Studio", "Календар, нотатник і задачі в одному органайзері", "A desktop planner for notes, tasks and events",
            "work", "paper", "scene", 13, 4, 0, false, -1,
            [new("clock",2,1,.5f,.5f,0,-1.5f), new("cal",2,2,.5f,.5f,-1), new("note",2,2,.5f,.5f,1), new("tasks",2,1,.5f,.5f,0,1.5f)]),
        new("loft", "Опівнічне місто", "Midnight city", "Електронне табло, плеєр і погода під панорамою міста", "A departure board, player and forecast under the skyline",
            "music", "metro", "scene", 4, 13, 2, false, -1, [new("clock",2,1,.5f,1), new("now",2,1,.5f,1,-3), new("wx",2,1,.5f,1,3)]),
        new("cabin", "Зимовий ранок", "Winter morning", "Великий прогноз, час і плани на день", "A generous forecast with time and daily plans",
            "daily", "snowfall", "mono", 8, 15, 0, false, -1, [new("clock",4,2,.5f,0), new("wx",2,2,0,1), new("tasks",2,1,1,1)]),
        new("forest", "Лісова пауза", "Forest break", "Час словами серед сосен і маленький таймер", "Time in words among the pines with a small timer",
            "calm", "taiga", "scene", 19, 9, 0, false, -1, [new("clock",4,2,.52f,.62f), new("timer",1,1,.52f,.62f,0,-1.5f)]),
        new("liquid", "Скло", "Glass", "Прозорі віджети й скляний годинник, як на iPhone", "Clear widgets and a glass clock, like on an iPhone",
            "calm", "fjord", "scene", 0, 1, 0, false, -1,
            [new("clock",4,2,.5f,.12f), new("now",2,1,.5f,1,-2), new("wx",2,1,.5f,1), new("cal",2,1,.5f,1,2)], Look.Glass),
        new("code", "Код", "Code", "Око з рядків коду стежить за курсором, віджети як у терміналі", "An eye made of code follows the cursor, the widgets look like a terminal",
            "code", "eye", "scene", 0, 18, 0, false, -1,
            [new("clock",3,2,0,1), new("pc",2,1,1,1), new("tasks",2,1,1,1,0,-1)], Look.Code),
        new("matrix", "Термінал", "Terminal", "Зелене око, показники ПК і час із символів", "A green eye, PC stats and a time made of characters",
            "code", "eyegreen", "scene", 0, 19, 0, false, 2,
            [new("clock",3,2,.5f,1), new("pc",2,2,0,1), new("act",2,1,1,1), new("now",2,1,1,1,0,-1)], Look.Code),
        new("sharingan", "Шарінган", "Sharingan", "Червоне око в темряві, неоновий час, плеєр і ПК", "A red eye in the dark, a neon time, the player and the PC",
            "eye", "eyesharingan", "scene", 0, 5, 0, false, -1, [new("clock",3,2,0,1), new("now",2,1,1,1), new("pc",2,1,1,1,-2)], Look.Code),
        new("gojo", "Безмежність", "Infinity", "Блакитне око Ґоджо й прозоре скло", "The blue eye of Gojo and clear glass",
            "eye", "eyegojo", "scene", 0, 1, 0, false, -1, [new("clock",2,1,.5f,1), new("now",2,1,0,1), new("wx",2,1,1,1)], Look.Glass),
        new("itachi", "Цукуйомі", "Tsukuyomi", "Мангекьо Ітачі, тонкий час і плеєр. Більше нічого", "The Mangekyo of Itachi, a thin time and the player. Nothing else",
            "eye", "eyeitachi", "scene", 0, 2, 0, false, -1, [new("clock",3,2,1,1), new("now",2,1,0,1)]),
        new("rinnegan", "Шість шляхів", "Six Paths", "Кільця Рінегана й час на такій самій орбіті", "The rings of the Rinnegan and a time on an orbit like them",
            "eye", "eyerinnegan", "scene", 0, 10, 0, false, -1, [new("clock",3,2,0,1), new("cal",2,1,1,1), new("prog",1,1,1,1,-1,-1), new("bat",1,1,1,1,0,-1)], Look.Glass),
        new("denji", "Бензопила", "Chainsaw", "Око Денджі, табло з часом, ПК і музика", "The eye of Denji, a display with the time, the PC and music",
            "eye", "eyedenji", "scene", 0, 6, 0, false, 2, [new("clock",3,2,0,1), new("pc",2,2,1,1), new("now",2,1,1,1,-2)], Look.Code),
        new("jinwoo", "Монарх тіней", "Shadow Monarch", "Задачі як щоденні квести, час із символів", "Tasks as daily quests and a time made of characters",
            "eye", "eyejinwoo", "scene", 0, 19, 0, false, -1, [new("clock",3,2,1,1), new("tasks",2,1,0,1), new("act",2,1,0,1,2)], Look.Code),
        new("kaneki", "Какуган", "Kakugan", "Око Канекі, нотатка й великий час", "The eye of Kaneki, a note and a big time",
            "eye", "eyeghoul", "scene", 0, 12, 0, false, -1, [new("clock",4,2,0,1), new("note",2,1,1,1), new("now",2,1,1,1,0,-1)]),
        new("hole", "Горизонт подій", "Event horizon", "Сліпуча чорна діра, скло й показники ПК", "A blazing black hole, glass and PC readings",
            "monitor", "blaze", "scene", 0, 12, 0, false, -1, [new("clock",3,2,0,0), new("pc",2,1,1,1), new("bat",2,1,1,1,-2), new("now",2,1,0,1)], Look.Glass),
        new("sakura", "Квітень", "April", "Кіото в цвіту за прозорим склом", "Kyoto in blossom behind clear glass",
            "calm", "sakura", "scene", 0, 16, 0, false, -1, [new("clock",3,2,0,0), new("cal",2,2,0,1), new("now",2,1,0,1,2)], Look.Glass),
        new("rainy", "Дощовий вечір", "Rainy evening", "Краплі на склі, вогні міста, плеєр і прогноз", "Drops on the window, city lights, the player and the forecast",
            "music", "rain", "scene", 0, 14, 0, false, -1, [new("clock",4,2,.5f,.2f), new("now",2,2,.5f,1,-1), new("wx",2,2,.5f,1,1)], Look.Glass),
        new("north", "Полярна ніч", "Polar night", "Північне сяйво, скляний час і стрілковий годинник", "Northern lights, a glass time and a dial",
            "calm", "aurora", "scene", 0, 1, 0, false, -1, [new("clock",4,2,.5f,.12f), new("face",2,2,0,1), new("wx",2,2,1,1)], Look.Glass),
        new("hyper", "Гіперпростір", "Hyperspace", "Політ крізь зорі, неоновий час і стан ПК", "A flight through the stars, a neon time and the state of the PC",
            "game", "warp", "scene", 0, 5, 0, false, 2, [new("clock",4,2,.5f,1), new("pc",2,2,0,1), new("now",2,1,1,1), new("bat",2,1,1,1,0,-1)], Look.Glass),
        new("meadow", "Літній день", "Summer day", "Календар, погода й задачі над теплою водою", "Calendar, weather and tasks above warm water",
            "daily", "lagoon", "scene", 0, 1, 0, false, -1, [new("clock",4,2,.5f,.08f), new("cal",2,2,0,1), new("wx",2,2,1,1), new("tasks",2,1,.5f,1)], Look.Glass),
        new("planet", "На орбіті", "In orbit", "Земля внизу, тонкий час над нею", "The Earth below and a thin time above it",
            "calm", "horizon", "scene", 0, 2, 0, false, -1, [new("clock",4,2,1,0), new("wx",2,1,1,1), new("cal",2,1,1,1,-2)], Look.Glass),
        new("koi", "Ставок", "Koi pond", "Коропи, час стовпчиком і таймер для паузи", "Koi, a stacked time and a timer for a break",
            "calm", "koi", "scene", 0, 3, 0, false, -1, [new("clock",3,2,1,0), new("cal",2,1,1,1), new("timer",1,1,1,1,-2)], Look.Glass),
        new("chrome", "Рідкий хром", "Liquid chrome", "Лише величезний скляний час на живому металі", "Only a huge glass time on living metal",
            "minimal", "liquid", "scene", 0, 1, 0, false, -1, [new("clock",5,3,.5f,.45f)], Look.Glass),
    };
    public static SetDef SetOf(string id) => Array.Find(Sets, s => s.Id == id);
    public static string IcoOf(string ic) => ic switch { "work" or "focus" => Ico.Check, "game" => Ico.Pad, "music" => Ico.Music, "calm" or "minimal" => Ico.Drop, "battery" => Ico.Battery, "cinema" => Ico.Play, "daily" => Ico.Screen, "monitor" => Ico.Chart, "code" => Ico.Code, "eye" => Ico.Eye, _ => Ico.User };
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
        int n = C.Profs.Count + 1; string name; do name = L("Стіл ", "Desktop ") + n++; while (C.Profs.Exists(x => x.Name == name));
        var p = new Prof { Id = NewId(), Name = name, Ico = "home" }; Snap(p); C.Profs.Add(p); C.ProfCur = p.Id; C.ProfBack = ""; app.Save(); return p;
    }
    /// <summary>put a ready set straight onto the desktop of now (the first run, the reset): no new profile</summary>
    public void Put(SetDef s)
    {
        if (s == null) return;
        C.Own = ""; C.Fit = 0; C.Style = s.Style; C.CleanDesktop = s.Id == "cinema"; C.Scene = s.Scene; C.Dim = s.Dim; C.Palette = s.Pal; C.ClockLook = s.Clock; C.VizStyle = s.Viz; if (s.Pc >= 0) C.PcDetail = s.Pc;
        C.Places.Clear(); C.Places.AddRange(desk.Lay(s.Wid)); desk.Arrange(); app.Save(); app.Animate(.5);
    }
    // The gallery always offers the authored original. Edited copies remain available in My desktops.
    public bool Matches(SetDef s, Prof p)
    {
        if (p == null) return false;
        if (p == Cur) { p = new Prof(); Snap(p); }
        if (p.Scene != s.Scene || p.Pal != s.Pal || p.Zoom >= 0 && C.Zoom != p.Zoom || p.Dim != s.Dim || p.ClockLook != s.Clock || p.VizStyle != s.Viz
            || p.Style != s.Style || p.Hidden != (s.Id == "cinema") || p.Screens.Count != 0 || s.Pc >= 0 && p.PcDetail != s.Pc
            || s.Id is "battery" or "cinema" && (p.FrameLimit != 30 || !p.Lite) || s.Id == "battery" && !p.SaveBattery) return false;
        var layout = desk.Lay(s.Wid);
        if (layout.Count != p.Places.Count) return false;
        foreach (var target in layout)
            if (!p.Places.Exists(w => w.Key == target.Key && w.WantX == target.X && w.WantY == target.Y &&
                w.W == target.W && w.H == target.H && w.Mon == "" && !w.Pinned && w.Opacity == target.Opacity)) return false;
        return true;
    }
    public Prof ApplyOriginal(SetDef s)
    {
        Prof saved = C.Profs.Find(p => p.Tp == s.Id);
        if (saved == null || Matches(s, saved)) return ApplySet(s.Id);
        var fresh = ApplySet(s.Id, separate: true);
        saved.Tp = ""; fresh.Tp = s.Id;
        app.Save();
        return fresh;
    }
    /// <summary>a ready set from the settings, the Command Palette or the Quick Panel: its set (profile) is switched on, made the first time.
    /// The desktop of now is kept ("My desktop" or its own set) and the change can be taken back with "Undo"</summary>
    public Prof ApplySet(string id, bool separate = false, bool? english = null)
    {
        SetDef s = SetOf(id); if (s == null) return null;
        Prof previous = C.Profs.Find(p => p.Tp == id);
        Prof ex = separate ? null : previous; if (ex != null && ex == Cur) return ex;
        desk.Remember("Пресет «" + s.Ua + "»", "Preset · " + s.En);
        if (ex != null) { Go(ex); return ex; }
        Home();
        var n = new Prof { Id = NewId(), Name = (english ?? C.En) ? s.En : s.Ua, Ico = s.Ico, Tp = s.Id, Scene = s.Scene, Pal = s.Pal, Dim = s.Dim, Style = s.Style, Game = s.Game, C1 = C.C1, C2 = C.C2, Glow = C.Glow,
            ClockLook = s.Clock, VizStyle = s.Viz, Titles = C.Titles, VizMirror = C.VizMirror, Rich = true, Zoom = C.Zoom, Places = desk.Lay(s.Wid) };
        if (previous != null)
        {
            n.Tp = "";
            if (n.Game && C.Profs.Exists(p => p.Game)) n.Game = false;
        }
        string label = n.Name; int number = 2;
        while (C.Profs.Exists(p => p.Name == n.Name)) n.Name = label + " " + number++;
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
        desk.Remember("Видалено стіл «" + p.Name + "»", "Desktop deleted · " + p.Name);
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
                : p.Trigger > 0 ? RuleName(p.Trigger) : L("Мій стіл", "My desktop");
            list.Add(new QuickItem(p, p.Tp, p.Name, sub, IcoOf(p.Ico), active, autoRule));
        }
        foreach (string id in Panel.Featured)
        {
            if (list.Count >= limit) break;
            SetDef s = SetOf(id); if (usedTpl.Contains(s.Id)) continue;
            string sub = s.Game ? L("Пресет · авто з грою", "Preset · auto with a game") : L("Готовий пресет", "Desktop preset");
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
