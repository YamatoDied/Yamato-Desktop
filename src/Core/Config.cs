using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Yamato;

/// <summary>a widget on a monitor: its place in the grid of blocks and its size. A smart stack has Key "stack" and its widgets in Stk (At = the one shown; Auto = it shows by itself what matters now)</summary>
sealed class Place
{
    public string Key, Mon = ""; public int X, Y, W = 1, H = 1; public List<string> Stk; public int At; public bool Auto = true; public string Smart = "";
    public double SmartAt = -100; public bool SmartHold, Pinned; public int Opacity = 100;
    /// <summary>how big the widget is drawn, in % (its letters and buttons grow with it); Sw x Sh = the steps of the grid it takes then</summary>
    public int Zoom = 100; public int Sw => Steps(W, Zoom); public int Sh => Steps(H, Zoom);
    public static int Steps(int blocks, int zoom) => (blocks * Desk.K * zoom + 99) / 100;
    // The icons of Windows stand in front of the widgets, so a widget steps aside. HomeX / HomeY = where it really belongs (-1 = where it stands): it goes back when the icons are gone.
    // OnIcons = the user put it on the icons: there it stays
    public int HomeX = -1, HomeY = -1; public bool OnIcons;
    /// <summary>the style of this widget alone: -1 = like all the others (Config.Style), 0 Graphite, 4 Code, 5 Glass</summary>
    public int Style = -1;
    /// <summary>what its steps are counted from: 0 the grid, 1 the left (upper) edge of the screen, 3 the right (lower) one, 2 exactly in the middle of the screen (only while X (Y) is the step next to it). Desk.StandX</summary>
    public int Ax, Ay;
    public int WantX => HomeX >= 0 ? HomeX : X; public int WantY => HomeX >= 0 ? HomeY : Y;
    /// <summary>this is its place now: nothing to go back to</summary>
    public void Settle() { HomeX = HomeY = -1; Fitted = false; }
    // The place is good for one screen and one size of its grid (On, "\\.\DISPLAY1|41x22"). When that screen goes away or changes, the place waits in Was and is there again when the screen is.
    // Fitted = the program found this place on another screen, the user did not choose it
    public string On = ""; public bool Fitted; public List<(string on, int x, int y, int w, int h, int z)> Was;
    /// <summary>remember the place of now for the screen of now (the last four screens are kept, the newest is the last one)</summary>
    public void Keep() { Was ??= new(); Was.RemoveAll(w => w.on == On); if (Was.Count > 3) Was.RemoveAt(0); Was.Add((On, Math.Max(0, WantX), Math.Max(0, WantY), W, H, Zoom)); }
    public string Shown => Stk != null && Stk.Count > 0 ? Stk[Math.Clamp(At, 0, Stk.Count - 1)] : Key;
    public bool Holds(string k) => Key == k || Stk != null && Stk.Contains(k);
    public Place Copy() => new() { Key = Key, Mon = Mon, X = X, Y = Y, W = W, H = H, Stk = Stk == null ? null : new List<string>(Stk), At = At, Auto = Auto, Pinned = Pinned, Opacity = Opacity, Zoom = Zoom, HomeX = HomeX, HomeY = HomeY, OnIcons = OnIcons, Style = Style, Ax = Ax, Ay = Ay, On = On, Fitted = Fitted, Was = Was == null ? null : new(Was) };
}
/// <summary>a profile: a whole desktop (wallpaper, colours, widget style, widgets) switched with one click or by itself (Game = with a game in front, Apps = with these programs in front: exe file names). Lock = it always comes back as it was saved</summary>
sealed class Prof
{
    public string Id = "", Name = "", Ico = "home", Tp = "", Scene = "glass", Own = "", Pal = "scene"; public int Fit, Style, Dim; public uint C1 = 0xFF22D3EE, C2 = 0xFF8B5CF6; public bool Glow = true, Game, Lock;
    // what a ready preset or a saved desktop also keeps: -1 = not kept (an old profile leaves the current value alone)
    public int Trigger, Priority = 1, StartHour = 9, EndHour = 18, Days;
    public int FrameLimit;
    public bool Lite, SaveBattery, Hidden, Sync = true;
    public readonly Dictionary<string, string> Screens = new();
    public int PcDetail = -1, ClockLook = -1, Zoom = -1, VizStyle = -1, VizPos = -1, VizCol = -1, VizH = -1; public bool Titles, VizMirror = true, Rich;   // Rich: it holds the extra fields above
    public List<Place> Places = new(); public readonly List<(string exe, string name)> Apps = new();
}

/// <summary>The settings (core.json next to the settings of the web version). On the first start the wallpaper, the colours and the language are taken from there.</summary>
sealed class Config
{
    public int SaverFps = 30, GameLimit;
    public bool SaverLite = true, SaverWindows, SaverSilent, SaverGpu, Saver60Hz;
    bool default60Hz;
    public static int ValidLimit(int fps) => fps is 30 or 45 or 60 ? fps : 0;
    public bool En, Sync = true, Glow = true, Sec; public string Scene = "glass", Own = "", Palette = "scene"; public int Fit, Fps = 60, Dim; public bool Eco = true, H12;
    public uint C1 = 0xFF22D3EE, C2 = 0xFF8B5CF6; public readonly Dictionary<string, Tune> Tunes = new(); public readonly Dictionary<string, string> MonScene = new(); public readonly List<Place> Places = new();
    public bool TaskLast; public int TaskDone;   // where a new task goes (false: to the top of the list); the done ones: 0 below the others, 1 where they were, 2 not on the desktop at all
    public bool UpdateCheck = true; public string UpdateSeen = "", UpdateTold = "";   // ask GitHub from time to time whether there is a new version; the version whose plate the user has answered; the one the system has already said (DeskNews.cs)
    public readonly List<Todo> Tasks = new(); public string Note = ""; public readonly List<Rem> Rems = new();
    public double WLat = double.NaN, WLon = double.NaN; public string WCity = ""; public bool WF;   // вибране місто погоди (NaN = не обрано) та Фаренгейти
    public int Style;   // the style of the widgets: 0 Yamato Graphite, 4 Code (Look.Code), 5 Glass (Look.Glass); 1..3 stay only for the --desk pictures of Look.cs
    public int Skin;    // the style of the menus, the search, the control centre and the settings, apart from the widgets: 0 the usual one, 4 Code, 5 Glass (the menus)
    public int VizPos, VizCol, VizCount = 64, VizGain = 100, VizAlpha = 90; public bool VizMirror = true, WallMusic; public int EyeTap = 100;   // EyeTap: how strongly the pupil of an eye answers a click on it, %; where (0 bottom, 1 top, 2 middle), colour (0 wallpaper, 1 widgets, 2 rainbow, 3 white), bars, sensitivity %, opacity %, bass in the middle; WallMusic: the wallpapers themselves move with the music (off by default: only the visualizer scenes and the spectrum do)
    public int VizStyle = 1, VizH = 24;   // the spectrum along the bottom edge: 0 off, 1 bars, 2 round, 3 LED, 4 wave; its height in % of the screen (Viz.cs)
    public int ClockLook, Zoom = 100, UiZoom = 100; public bool Titles;   // the design of the big clock (Clock.Looks), the size of the widgets in % of the usual, the size of the windows, menus and buttons of the program in %, names under the widgets
    public bool Onboarded, LiteGlass, ReducedMotion, CleanDesktop, IpGeoConsent;
    public bool WinKeyOptIn, AltSpaceOptIn, CornerTrigger; public string PaletteHotkey = "Ctrl+Alt+Y", QuickPanelHotkey = "", EditHotkey = "Ctrl+Alt+E";
    public int HoverMode = 1;   // when a widget under the mouse lights up and shows its buttons (settings, resize, remove): 0 always, 1 while the window of the settings is open, 2 while Ctrl is held, 3 never. Editing the desktop shows them in any case
    public bool ConfigRecoveredFromBackup, ReadFailedWithoutBackup;
    public readonly List<string> Favorites = new(), RecentScenes = new();
    public readonly List<(string id, string title)> Tubes = new();   // the YouTube videos chosen lately, the newest first
    public int TubeVol; public bool TubeCc;   // the sound of the YouTube wallpaper in % (0 = silent) and its captions
    public readonly List<Ai> Ais = new();   // the AI services and how much of their limits is used (AiWidget.cs)
    public int RotateMinutes;
    public bool LightPanel, AutoAccent = true;
    public bool RememberApps, TrackActivity = true, SearchFiles = true;
    public bool TipDrag; public int PcDetail = 1; public bool PcShowCores = true, PcShowVram = true, PcShowDiskIo = true, PcShowNet = true, PcShowProcs = true;
    public readonly List<Prof> Profs = new(); public string ProfCur = "", ProfBack = "";   // active profile and restore target
    string file; bool fresh; public bool Fresh => fresh;
    int loadedVer;
    bool protectBackup;
    public bool NewerFormat => loadedVer > Ver;
    public bool WriteFailed { get; private set; }
    public const int ZoomMin = 80, ZoomMax = 200, UiMin = 80, UiMax = 175, WidMin = 75, WidMax = 250;   // the limits of the three sizes, %: all widgets, the windows of the program, one widget
    internal static string Wallpaper(string key) => key == "own" || key.StartsWith("user:", StringComparison.Ordinal) ? key : Scenes.Find(key).Key is var k && k != key && key.StartsWith("eye", StringComparison.Ordinal) ? "eye" : k;   // an eye that is no longer there: the plain one
    public const int Ver = 8; // 8: workspace rules, power presets, history controls.
       // 1: state.json. 2: whole blocks. 3: half blocks. 4: Desk.K steps. 5: Yamato 2.0 schema + safe defaults. 6: Yamato 2.1: borrowed styles (iOS/Pixel/Nothing) retired, one Graphite look. 7: 2.2: the retired dock / top bar and settings no screen used are no longer kept

    static bool B(JsonNode n, bool d) { try { return n == null ? d : n.GetValueKind() == JsonValueKind.True || n.GetValueKind() != JsonValueKind.False && n.GetValueKind() == JsonValueKind.Number && (double)n != 0; } catch (Exception) { return d; } }
    static int I(JsonNode n, int d, int lo, int hi) { try { return n == null ? d : Math.Clamp((int)(double)n, lo, hi); } catch (Exception) { return d; } }
    static long Time(JsonNode n) { try { return n == null ? 0 : Math.Clamp((long)(double)n, 0, 4102444800); } catch (Exception) { return 0; } }
    static string S(JsonNode n, string d) { try { return n == null ? d : (string)n; } catch (Exception) { return d; } }
    static JsonObject Read(string f) { try { return File.Exists(f) ? JsonNode.Parse(File.ReadAllText(f)) as JsonObject : null; } catch (Exception) { return null; } }

    public void Load(string dir, bool supports60Hz = false)
    {
        Saver60Hz = default60Hz = supports60Hz;
        file = Path.Combine(dir, "core.json");
        ConfigRecoveredFromBackup = false; ReadFailedWithoutBackup = false;
        protectBackup = false; WriteFailed = false;
        bool mainExists = File.Exists(file);
        JsonObject o = Read(file);
        if (mainExists && o == null)
        {
            try
            {
                string corrupt = Path.Combine(dir, $"core.corrupt-{DateTime.UtcNow:yyyyMMddHHmmss}.json");
                if (File.Exists(corrupt)) corrupt = Path.Combine(dir, $"core.corrupt-{DateTime.UtcNow:yyyyMMddHHmmssfff}.json");
                File.Copy(file, corrupt, false);
            }
            catch (Exception err) { Log.Once("config: keep corrupt copy", err); }
            o = Read(file + ".bak");
            if (o != null) { protectBackup = ConfigRecoveredFromBackup = true; Log.Add("core.json corrupt, recovered from core.json.bak"); }
            else { protectBackup = true; ReadFailedWithoutBackup = true; Log.Add("core.json corrupt and no valid backup; refusing silent overwrite"); return; }
        }
        else if (!mainExists)
        {
            o = Read(file + ".bak");
            if (o != null) { protectBackup = ConfigRecoveredFromBackup = true; Log.Add("core.json missing, recovered from core.json.bak"); }
        }
        if (o == null && File.Exists(file + ".bak")) { protectBackup = ReadFailedWithoutBackup = true; return; }
        int ver = o == null ? 0 : I(o["v"], 1, 0, 99);
        loadedVer = ver;
        if (ver < 2) { fresh = true; Import(Read(Path.Combine(dir, "state.json")), dir); Onboarded = false; IpGeoConsent = false; WinKeyOptIn = false; AltSpaceOptIn = false; CornerTrigger = false; PaletteHotkey = "Ctrl+Alt+Y"; return; }
        ReadValues(o, ver);
    }

    internal void RestoreSettings(string json)
    {
        // Keep personal content edited since the snapshot. Disk safety flags belong to the file, never to Undo.
        var values = (JsonObject)JsonNode.Parse(json);
        Profs.Clear(); Tunes.Clear(); MonScene.Clear(); Places.Clear();
        ReadValues(values, Ver, settingsOnly: true);
    }

    void ReadValues(JsonObject o, int ver, bool settingsOnly = false)
    {
        int bk = ver < 3 ? Desk.K : ver < 4 ? Desk.K / 2 : 1;   // version 2 counted the places in whole blocks, version 3 in half blocks
        En = S(o["lang"], "uk") == "en"; Scene = Wallpaper(S(o["scene"], "glass")); Own = S(o["own"], ""); Fit = I(o["fit"], 0, 0, 2); Fps = I(o["fps"], 240, 15, 240); Dim = I(o["dim"], 0, 0, 80); Eco = B(o["eco"], true); H12 = B(o["h12"], false); Sec = B(o["sec"], false);
        JsonObject saver = o["saver"] as JsonObject;
        SaverFps = ValidLimit(I(saver?["fps"], 30, 0, 1000));
        GameLimit = ValidLimit(I(saver?["games"], 0, 0, 1000));
        SaverLite = B(saver?["lite"], true);
        SaverWindows = B(saver?["windows"], false);
        SaverSilent = B(saver?["silent"], false);
        SaverGpu = B(saver?["gpu"], false);
        Saver60Hz = B(saver?["display60"], default60Hz);
        Favorites.Clear(); RecentScenes.Clear();
        static void ReadKeys(JsonNode value, List<string> dest, int max)
        {
            if (value is not JsonArray list) return;
            foreach (var item in list)
            {
                string key = S(item, "");
                if (dest.Count < max && !dest.Contains(key) && Array.Exists(Scenes.All, d => d.Key == key)) dest.Add(key);
            }
        }
        ReadKeys(o["favorites"], Favorites, Scenes.All.Length);
        ReadKeys(o["recent"], RecentScenes, 8);
        Tubes.Clear(); if (o["tubes"] is JsonArray tubes) foreach (var x in tubes) if (x is JsonArray a && a.Count == 2 && Tube.ValidId(S(a[0], "")) && Tubes.Count < 9) Tubes.Add((S(a[0], ""), S(a[1], "")));
        RotateMinutes = I(o["rotate"], 0, 0, 1440);
        LightPanel = B(o["lightPanel"], false); Skin = I(o["skin"], 0, 0, Look.Glass); if (!Look.Own(Skin)) Skin = 0; AutoAccent = B(o["autoAccent"], true);
        RememberApps = B(o["rememberApps"], false);
        TrackActivity = B(o["activity"], true);
        SearchFiles = B(o["fileSearch"], true);
        Glow = B(o["glow"], true); Sync = B(o["sync"], true); Palette = S(o["pal"], "scene"); C1 = Col.Hex(S(o["c1"], ""), C1); C2 = Col.Hex(S(o["c2"], ""), C2); if (!settingsOnly) Note = S(o["note"], "");
        if (o["mon"] is JsonObject m) foreach (var k in m) MonScene[k.Key] = Wallpaper(S(k.Value, "glass"));
        if (o["tune"] is JsonObject t) foreach (var k in t) if (k.Value is JsonArray a && a.Count >= 4) MonTune(k.Key, a);
        if (o["w"] is JsonArray w) Places.AddRange(PlacesOf(w, bk));
        Style = ver < 6 ? 0 : I(o["style"], 0, 0, Look.Glass); if (ver >= 2 && ver < 6 && I(o["style"], 0, 0, 3) != 0) Log.Add("2.1 migration: widget style " + I(o["style"], 0, 0, 3) + " retired, switched to Yamato Graphite"); ClockLook = I(o["clk"], 0, 0, 60); Zoom = I(o["zoom"], 100, ZoomMin, ZoomMax); UiZoom = I(o["uizoom"], 100, UiMin, UiMax); HoverMode = I(o["hover"], 1, 0, 3); TubeVol = I(o["tvol"], 0, 0, 100); TubeCc = B(o["tcc"], false); Titles = B(o["titles"], false); VizStyle = I(o["viz"], 1, 0, 9); VizH = I(o["vizh"], 24, 8, 60); VizPos = I(o["vizp"], 0, 0, 2); VizCol = I(o["vizc"], 0, 0, 3); VizCount = I(o["vizn"], 64, 16, 160); VizGain = I(o["vizg"], 100, 30, 250); VizAlpha = I(o["viza"], 90, 20, 100); VizMirror = B(o["vizm"], true); WallMusic = B(o["wmusic"], false); EyeTap = I(o["eyetap"], 100, 0, 200); TaskLast = B(o["tlast"], false); TaskDone = I(o["tdone"], 0, 0, 2); UpdateCheck = B(o["upcheck"], true); ProfCur = S(o["pcur"], ""); ProfBack = S(o["pback"], "");
        if (ver < 5)
        {
            Onboarded = true; LiteGlass = false; ReducedMotion = false; CleanDesktop = false;
            IpGeoConsent = false; WinKeyOptIn = false; AltSpaceOptIn = false; CornerTrigger = false;
            PaletteHotkey = "Ctrl+Alt+Y"; QuickPanelHotkey = "";
        }
        else
        {
            Onboarded = B(o["onboarded"], false); TipDrag = B(o["tipdrag"], false); LiteGlass = B(o["lite"], false); ReducedMotion = B(o["rmotion"], false); CleanDesktop = B(o["clean"], false); IpGeoConsent = B(o["ipgeo"], false);
            var hk = o["hk"] as JsonObject;
            PaletteHotkey = S(hk?["pal"] ?? o["hk.pal"], "Ctrl+Alt+Y");
            QuickPanelHotkey = S(hk?["qp"] ?? o["hk.qp"], ""); EditHotkey = S(hk?["edit"], "Ctrl+Alt+E");
            WinKeyOptIn = B(hk?["win"] ?? o["hk.win"], false);
            AltSpaceOptIn = B(hk?["altsp"] ?? o["hk.altsp"], false);
            var qp = o["qp"] as JsonObject;
            CornerTrigger = B(qp?["corner"] ?? o["qp.corner"], false);
            if (o["pc"] is JsonObject pco)
            {
                PcDetail = I(pco["det"], 1, 0, 2);
                PcShowCores = B(pco["cores"], true);
                PcShowVram = B(pco["vram"], true);
                PcShowDiskIo = B(pco["disk"], true);
                PcShowNet = B(pco["net"], true);
                PcShowProcs = B(pco["procs"], true);
            }
        }
        if (o["prof"] is JsonArray pl) foreach (JsonNode n in pl) if (n is JsonObject p && S(p["id"], "") != "")
        {
            var f = new Prof { Id = S(p["id"], ""), Name = S(p["n"], "?"), Ico = S(p["ic"], "home"), Tp = S(p["tp"], ""), Scene = S(p["sc"], "glass"), Own = S(p["own"], ""), Pal = S(p["pal"], "scene"), Fit = I(p["fit"], 0, 0, 2), Style = ver < 6 ? 0 : I(p["st"], 0, 0, Look.Glass), Dim = I(p["dim"], 0, 0, 80),
                C1 = Col.Hex(S(p["c1"], ""), C1), C2 = Col.Hex(S(p["c2"], ""), C2), Glow = B(p["gl"], true), Game = B(p["g"], false), Lock = B(p["lk"], false),
                PcDetail = I(p["pc"], -1, -1, 2), ClockLook = I(p["ck"], -1, -1, 60), Zoom = I(p["zm"], -1, -1, ZoomMax), VizStyle = I(p["vs"], -1, -1, 9), VizPos = I(p["vp"], -1, -1, 2), VizCol = I(p["vc"], -1, -1, 3), VizH = I(p["vh"], -1, -1, 60), Titles = B(p["tt"], false), VizMirror = B(p["vm"], true), Rich = B(p["rich"], false) };
            f.Trigger = I(p["trigger"], 0, 0, 6); f.Priority = I(p["priority"], 1, 0, 2);
            f.StartHour = I(p["start"], 9, 0, 23); f.EndHour = I(p["end"], 18, 0, 23); f.Days = I(p["days"], 0, 0, 2);
            f.FrameLimit = I(p["fps"], 0, 0, 240); f.Lite = B(p["lite"], false);
            f.Hidden = B(p["hide"], false); f.SaveBattery = B(p["eco"], true); f.Sync = B(p["sync"], true);
            if (p["screens"] is JsonObject screens) foreach (var kv in screens) f.Screens[kv.Key] = Wallpaper(S(kv.Value, "glass"));
            if (p["w"] is JsonArray pw) f.Places = PlacesOf(pw, ver < 4 ? Desk.K / 2 : 1);
            if (p["ap"] is JsonArray ap) foreach (JsonNode a in ap) if (a is JsonArray qa && qa.Count >= 2 && S(qa[0], "") != "") f.Apps.Add((S(qa[0], "").ToLowerInvariant(), S(qa[1], "")));
            Profs.Add(f);
        }
        Ais.Clear(); if (o["ais"] is JsonArray ais) foreach (JsonNode n in ais) if (n is JsonObject x && S(x["id"], "") is string id && Ai.Find(id) != null && I(x["h"], 5, 1, 744) is int hours && !Ais.Exists(a => a.Id == id && a.Hours == hours))
            Ais.Add(new Ai { Id = id, Used = I(x["used"], 0, 0, 100), Hours = hours, Reset = Time(x["reset"]) });
        if (!Profs.Exists(f => f.Id == ProfCur)) ProfCur = ""; if (!Profs.Exists(f => f.Id == ProfBack)) ProfBack = "";
        if (o["wx"] is JsonObject wx) Weather(wx);
        if (settingsOnly) return;
        UpdateSeen = S(o["upseen"], ""); UpdateTold = S(o["uptold"], "");
        if (o["tasks"] is JsonArray q) foreach (JsonNode n in q) if (S(n, "") is { Length: > 1 } s) Tasks.Add(new Todo { T = s.Substring(1), Done = s[0] is '+' or '#', Star = s[0] is '*' or '#' });   // - open, + done, * important, # important and done (before 2.7 only the first two)
        if (o["rem"] is JsonArray rl) foreach (JsonNode n in rl) if (n is JsonArray r && r.Count >= 3 && S(r[0], "") != "") Rems.Add(new Rem { T = S(r[0], ""), D = Day(S(r[1], "")), Done = B(r[2], false) });
    }
    static string Day(string d) => d.Length == 10 && d[4] == '-' && d[7] == '-' ? d : "";
    /// <summary>the widgets of the desktop or of a profile; bk: version 2 counted whole blocks</summary>
    static List<Place> PlacesOf(JsonArray w, int bk)
    {
        var l = new List<Place>();
        foreach (JsonNode n in w)
        {
            if (n is not JsonObject p) continue; var q = new Place { Pinned = B(p["pin"], false), Opacity = I(p["opacity"], 100, 30, 100), Zoom = I(p["z"], 100, WidMin, WidMax), Key = S(p["k"], ""), Mon = S(p["m"], ""), X = I(p["x"], 0, 0, 480) * bk, Y = I(p["y"], 0, 0, 320) * bk, W = I(p["w"], 1, 1, 5), H = I(p["h"], 1, 1, 4) };
            if (p["hx"] != null && p["hy"] != null) { q.HomeX = I(p["hx"], -1, -1, 480); q.HomeY = q.HomeX < 0 ? -1 : I(p["hy"], 0, 0, 320); }
            q.OnIcons = B(p["ico"], false); q.Style = I(p["st"], -1, -1, 99); if (!Look.Own(q.Style)) q.Style = -1; q.Ax = I(p["ax"], 0, 0, 3); q.Ay = I(p["ay"], 0, 0, 3);
            if (p["on"] != null && bk == 1)
            {
                q.On = S(p["on"], ""); q.Fitted = B(p["fit"], false);
                if (p["was"] is JsonArray was) foreach (JsonNode o in was) if (o is JsonObject k && S(k["on"], "") is { Length: > 0 } on && q.Was?.Count is not >= 4) (q.Was ??= new()).Add((on, I(k["x"], 0, 0, 480), I(k["y"], 0, 0, 320), I(k["w"], 1, 1, 5), I(k["h"], 1, 1, 4), I(k["z"], 100, WidMin, WidMax)));
            }
            if (p["s"] is JsonArray s)
            {
                q.Stk = new(); foreach (JsonNode k in s) { string t = S(k, ""); if (t != "" && t != "stack" && !q.Stk.Contains(t)) q.Stk.Add(t); }
                q.At = I(p["a"], 0, 0, 20); q.Auto = B(p["au"], true); q.Key = "stack";
                if (q.Stk.Count == 0) continue; if (q.Stk.Count == 1) { q.Key = q.Stk[0]; q.Stk = null; q.At = 0; }
            }
            else if (q.Key == "stack" || q.Key == "") continue;
            l.Add(q);
        }
        return l;
    }
    static JsonArray PlacesJson(List<Place> l)
    {
        var w = new JsonArray();
        foreach (Place p in l)
        {
            var o = new JsonObject { ["pin"] = p.Pinned, ["opacity"] = p.Opacity, ["k"] = p.Key, ["m"] = p.Mon, ["x"] = p.X, ["y"] = p.Y, ["w"] = p.W, ["h"] = p.H };
            if (p.HomeX >= 0) { o["hx"] = p.HomeX; o["hy"] = p.HomeY; }
            if (p.OnIcons) o["ico"] = true;
            if (p.Style >= 0) o["st"] = p.Style;
            if (p.Ax != 0) o["ax"] = p.Ax;
            if (p.Ay != 0) o["ay"] = p.Ay;
            if (p.Zoom != 100) o["z"] = p.Zoom;
            if (p.On != "") o["on"] = p.On;
            if (p.Fitted) o["fit"] = true;
            if (p.Was != null && p.Was.Count > 0) { var was = new JsonArray(); foreach (var k in p.Was) was.Add((JsonNode)new JsonObject { ["on"] = k.on, ["x"] = k.x, ["y"] = k.y, ["w"] = k.w, ["h"] = k.h, ["z"] = k.z }); o["was"] = was; }
            if (p.Stk != null) { var s = new JsonArray(); foreach (string k in p.Stk) s.Add((JsonNode)JsonValue.Create(k)); o["s"] = s; o["a"] = p.At; o["au"] = p.Auto; }
            w.Add((JsonNode)o);
        }
        return w;
    }
    void Weather(JsonObject w) { double D(JsonNode n) { try { return n == null ? double.NaN : (double)n; } catch (Exception) { return double.NaN; } } WLat = D(w["lat"]); WLon = D(w["lon"]); WCity = S(w["city"], ""); WF = S(w["unit"], "C") == "F"; if (double.IsNaN(WLat) || double.IsNaN(WLon) || Math.Abs(WLat) > 90 || Math.Abs(WLon) > 180) { WLat = WLon = double.NaN; WCity = ""; } }
    void MonTune(string key, JsonArray a) => Tunes[key] = new Tune { Speed = I(a[0], 100, 0, 300) / 100f, Zoom = I(a[1], 100, 50, 200) / 100f, Sat = I(a[2], 100, 0, 200) / 100f, Bright = I(a[3], 100, 20, 160) / 100f, C1 = a.Count >= 7 ? Col.Hex(S(a[5], "")) : Col.White, C2 = a.Count >= 7 ? Col.Hex(S(a[6], "")) : Col.White, Tint = a.Count >= 5 ? I(a[4], 0, 0, 100) / 100f : 0 };

    /// <summary>the first start: what the user has in the web version. Its file is only read</summary>
    void Import(JsonObject s, string dir)
    {
        if (s == null) return;
        try
        {
            En = S(s["uiLang"], "UA") == "EN"; if (s["clk"] is JsonObject c) H12 = B(c["h12"], false);
            string[] ids = { "aurora", "liquid", "synth", "nebula", "ocean", "dots", "blackhole", "silk", "lava", "rain", "glass", "dunes", "bokeh", "waves" };
            if (s["scene"] != null && s["scene"].GetValueKind() == JsonValueKind.String) Scene = Scenes.Find(S(s["scene"], "glass")).Key;
            else { int i = I(s["scene"], -1, -1, 9999) - FirstGl; if (i >= 0 && i < ids.Length) Scene = ids[i]; }
            if (s["wg"] is JsonObject g && I(g["m"], 0, 0, 9) == 2) { C1 = Col.Hex(S(g["c1"], ""), C1); C2 = Col.Hex(S(g["c2"], ""), C2); Palette = "two"; }
            if (s["gt"] is JsonObject gt && gt["s"] is JsonObject ts) foreach (var k in ts) if (k.Value is JsonObject v)
                Tunes[Scenes.Find(k.Key).Key] = new Tune { Speed = I(v["sp"], 100, 0, 300) / 100f, Zoom = 1, Sat = I(v["sat"], 100, 0, 200) / 100f, Bright = I(v["br"], 100, 20, 160) / 100f, C1 = Col.White, C2 = Col.White };
            if (s["mybg"] is JsonObject b && B(b["on"], false)) { string f = Path.Combine(dir, "media", S(b["f"], "")); if (File.Exists(f)) { Own = f; Scene = "own"; } }
            if (s["daily"] is JsonObject d && d["tasks"] is JsonArray l) foreach (JsonNode n in l) if (n is JsonObject q && S(q["t"], "") != "") Tasks.Add(new Todo { T = S(q["t"], ""), Done = B(q["d"], false) });
            if (s["sq"] is JsonObject sq && sq["rem"] is JsonObject re && re["items"] is JsonArray ri) foreach (JsonNode n in ri) if (n is JsonObject r && S(r["t"], "") != "" && Rems.Count < Yamato.Rems.Max) Rems.Add(new Rem { T = S(r["t"], ""), D = Day(S(r["d"], "")), Done = B(r["done"], false) });
            Note = S(s["note"], ""); if (Note == "" && s["nts"] is JsonObject nt && nt["l"] is JsonArray pages && pages.Count > 0) Note = S(pages[0], "");
            if (s["clk"] is JsonObject ck) Sec = B(ck["sec"], false);
            if (s["weather"] is JsonObject we) { Weather(we); if (B(we["auto"], true)) { WLat = WLon = double.NaN; WCity = ""; } }
            if (s["eco"] is JsonObject ec) Eco = B(ec["a"], true);
            if (s["mons"] is JsonObject mo) Sync = B(mo["sync"], true);
            if (s["mybg"] is JsonObject mb2) Fit = I(mb2["fit"], 0, 0, 2);
            Style = 0;   // 2.1: the web version's iOS / Pixel / Nothing styles are no longer imported, everything is Yamato Graphite
            // the widgets the user sees there; they get a place on the grid when the monitors are known (X = Y = -1)
            if (s["hidden"] is JsonObject hid)
            {
                var map = new (string web, string key, int w, int h)[] { ("heroGroup", "clock", 4, 1), ("analog", "face", 1, 1), ("face", "face", 1, 1), ("cal", "cal", 1, 1), ("nowp", "now", 2, 1), ("mediaPanel", "now", 2, 1), ("musicw", "now", 2, 1), ("sysPanel", "pc", 1, 1), ("rings", "pc", 1, 1), ("batr", "bat", 1, 1), ("pct", "bat", 1, 1), ("timer", "timer", 1, 1), ("daily", "tasks", 2, 1), ("notesPanel", "note", 2, 1), ("weather", "wx", 2, 1), ("wxsq", "wx", 2, 1), ("rem", "rem", 2, 1),("progressPanel", "prog", 1, 1), ("calc", "calc", 2, 2), ("act", "act", 1, 1) };
                foreach (var m in map) if (hid[m.web] != null && !B(hid[m.web], true) && !Places.Exists(p => p.Key == m.key)) Places.Add(new Place { Key = m.key, X = -1, Y = -1, W = m.w, H = m.h });
            }
            Log.Add($"imported from state.json: scene {Scene}, widgets {string.Join(" ", Places.ConvertAll(p => p.Key))}, language {(En ? "en" : "uk")}");
        }
        catch (Exception e) { Log.Add("import: " + e.Message); }
    }
    public const int FirstGl = 225;   // the place of "Aurora fjord" in the list of scenes.js

    internal JsonObject Snapshot(bool settingsOnly = false)
    {
        var mon = new JsonObject(); foreach (var k in MonScene) mon[k.Key] = k.Value;
        var tune = new JsonObject(); foreach (var k in Tunes) tune[k.Key] = new JsonArray((int)(k.Value.Speed * 100 + .5f), (int)(k.Value.Zoom * 100 + .5f), (int)(k.Value.Sat * 100 + .5f), (int)(k.Value.Bright * 100 + .5f), (int)(k.Value.Tint * 100 + .5f), "#" + (k.Value.C1 & 0xFFFFFF).ToString("x6"), "#" + (k.Value.C2 & 0xFFFFFF).ToString("x6"));
        var w = PlacesJson(Places);
        var prof = new JsonArray();
        foreach (Prof f in Profs)
        {
            var ap = new JsonArray(); foreach (var a in f.Apps) ap.Add((JsonNode)new JsonArray(a.exe, a.name));
            var screens = new JsonObject();
            foreach (var kv in f.Screens) screens[kv.Key] = kv.Value;
            prof.Add((JsonNode)new JsonObject {
                ["trigger"] = f.Trigger, ["priority"] = f.Priority, ["start"] = f.StartHour, ["end"] = f.EndHour, ["days"] = f.Days,
                ["fps"] = f.FrameLimit, ["lite"] = f.Lite, ["eco"] = f.SaveBattery, ["hide"] = f.Hidden,
                ["screens"] = screens, ["sync"] = f.Sync,
                ["id"] = f.Id, ["n"] = f.Name, ["ic"] = f.Ico, ["tp"] = f.Tp, ["sc"] = f.Scene, ["own"] = f.Own, ["pal"] = f.Pal, ["fit"] = f.Fit, ["st"] = f.Style, ["dim"] = f.Dim, ["c1"] = "#" + (f.C1 & 0xFFFFFF).ToString("x6"), ["c2"] = "#" + (f.C2 & 0xFFFFFF).ToString("x6"), ["gl"] = f.Glow, ["g"] = f.Game, ["lk"] = f.Lock, ["w"] = PlacesJson(f.Places), ["ap"] = ap, ["pc"] = f.PcDetail, ["ck"] = f.ClockLook, ["zm"] = f.Zoom, ["vs"] = f.VizStyle, ["vp"] = f.VizPos, ["vc"] = f.VizCol, ["vh"] = f.VizH, ["tt"] = f.Titles, ["vm"] = f.VizMirror, ["rich"] = f.Rich });
        }
        var wxo = new JsonObject { ["city"] = WCity, ["unit"] = WF ? "F" : "C" }; if (!double.IsNaN(WLat) && !double.IsNaN(WLon)) { wxo["lat"] = WLat; wxo["lon"] = WLon; }
        var q = new JsonArray(); if (!settingsOnly) foreach (Todo t in Tasks) q.Add((JsonNode)JsonValue.Create((t.Star ? t.Done ? "#" : "*" : t.Done ? "+" : "-") + t.T));
        var rem = new JsonArray(); if (!settingsOnly) foreach (Rem r in Rems) rem.Add((JsonNode)new JsonArray(r.T, r.D, r.Done));
        var hk = new JsonObject { ["pal"] = PaletteHotkey, ["qp"] = QuickPanelHotkey, ["edit"] = EditHotkey, ["win"] = WinKeyOptIn, ["altsp"] = AltSpaceOptIn };
        var qp = new JsonObject { ["corner"] = CornerTrigger };
        var pco = new JsonObject { ["det"] = PcDetail, ["cores"] = PcShowCores, ["vram"] = PcShowVram, ["disk"] = PcShowDiskIo, ["net"] = PcShowNet, ["procs"] = PcShowProcs };
        static JsonArray KeyList(List<string> keys)
        {
            var a = new JsonArray();
            foreach (string key in keys) a.Add((JsonNode)JsonValue.Create(key));
            return a;
        }
        var o = new JsonObject
        {
            ["saver"] = new JsonObject { ["fps"] = SaverFps, ["games"] = GameLimit, ["lite"] = SaverLite,
                ["windows"] = SaverWindows, ["silent"] = SaverSilent, ["gpu"] = SaverGpu, ["display60"] = Saver60Hz },
            ["favorites"] = KeyList(Favorites), ["recent"] = KeyList(RecentScenes), ["tubes"] = new JsonArray(Tubes.ConvertAll(x => (JsonNode)new JsonArray((JsonNode)x.id, (JsonNode)x.title)).ToArray()), ["rotate"] = RotateMinutes,
            ["lightPanel"] = LightPanel, ["skin"] = Skin, ["autoAccent"] = AutoAccent,
            ["rememberApps"] = RememberApps, ["activity"] = TrackActivity, ["fileSearch"] = SearchFiles,
            ["v"] = Ver, ["tipdrag"] = TipDrag, ["onboarded"] = Onboarded, ["lite"] = LiteGlass, ["rmotion"] = ReducedMotion, ["clean"] = CleanDesktop, ["ipgeo"] = IpGeoConsent,
            ["lang"] = En ? "en" : "uk", ["scene"] = Scene, ["own"] = Own, ["fit"] = Fit, ["fps"] = Fps, ["dim"] = Dim, ["eco"] = Eco, ["h12"] = H12, ["sec"] = Sec, ["glow"] = Glow, ["sync"] = Sync, ["pal"] = Palette,
            ["c1"] = "#" + (C1 & 0xFFFFFF).ToString("x6"), ["c2"] = "#" + (C2 & 0xFFFFFF).ToString("x6"), ["note"] = settingsOnly ? "" : Note, ["mon"] = mon, ["tune"] = tune, ["w"] = w, ["tasks"] = q, ["rem"] = rem, ["wx"] = wxo, ["hk"] = hk, ["qp"] = qp, ["pc"] = pco,
            ["style"] = Style, ["clk"] = ClockLook, ["zoom"] = Zoom, ["uizoom"] = UiZoom, ["hover"] = HoverMode, ["tvol"] = TubeVol, ["tcc"] = TubeCc, ["ais"] = new JsonArray(Ais.ConvertAll(a => (JsonNode)new JsonObject { ["id"] = a.Id, ["used"] = a.Used, ["h"] = a.Hours, ["reset"] = a.Reset }).ToArray()), ["titles"] = Titles, ["viz"] = VizStyle, ["vizh"] = VizH, ["vizp"] = VizPos, ["vizc"] = VizCol, ["vizn"] = VizCount, ["vizg"] = VizGain, ["viza"] = VizAlpha, ["vizm"] = VizMirror, ["wmusic"] = WallMusic, ["eyetap"] = EyeTap, ["tlast"] = TaskLast, ["tdone"] = TaskDone, ["upcheck"] = UpdateCheck, ["prof"] = prof, ["pcur"] = ProfCur, ["pback"] = ProfBack
        };
        if (!settingsOnly) { o["upseen"] = UpdateSeen; o["uptold"] = UpdateTold; }
        return o;
    }

    static void WriteAtomic(string path, string json)
    {
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false)))
            {
                writer.Write(json);
                writer.Flush();
                stream.Flush(true);
            }
            if (Read(temp) == null) throw new IOException("Invalid configuration");
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public void Save()
    {
        if (ReadFailedWithoutBackup || NewerFormat || string.IsNullOrEmpty(file)) return;
        try
        {
            string json = Snapshot().ToJsonString();
            // Dismissing a notification or resetting settings must never authorize copying a corrupt main file.
            string source = protectBackup ? file + ".bak" : file;
            if (File.Exists(source))
            {
                var previous = Read(source);
                if (previous == null && !protectBackup) throw new IOException("Settings changed or unreadable");
                if (previous != null)
                {
                    if (I(previous["v"], 1, 0, 99) > Ver) throw new IOException("Newer file on disk");
                    string prior = previous.ToJsonString();
                    if (loadedVer >= 2 && loadedVer < Ver)
                    {
                        string bak = Path.Combine(Path.GetDirectoryName(file) ?? ".", $"core.backup-v{loadedVer}.json");
                        if (Read(bak) == null) WriteAtomic(bak, prior);
                    }
                    if (!protectBackup) WriteAtomic(file + ".bak", prior);
                }
            }
            WriteAtomic(file, json);
            loadedVer = Ver;
            protectBackup = ConfigRecoveredFromBackup = WriteFailed = fresh = false;
        }
        catch (Exception e)
        {
            if (!WriteFailed) Log.Add("settings not saved: " + e.Message);
            WriteFailed = true;
        }
    }
    public int PowerMode => (Fps, LiteGlass, Eco) switch
    {
        (240, false, true) => 0,
        (60, false, true) => 1,
        (30, true, true) => 2,
        _ => -1
    };
    public string ModeName(int mode) => mode switch
    {
        0 => T("Якість", "Quality"),
        1 => T("Баланс", "Balanced"),
        2 => T("Еко", "Eco"),
        _ => T("Власний", "Custom")
    };
    public void SetPower(int mode)
    {
        if (mode is < 0 or > 2) return;
        Fps = mode == 0 ? 240 : mode == 1 ? 60 : 30;
        LiteGlass = mode == 2; Eco = true;
    }

    public string T(string uk, string en) => En ? en : uk;

    public static bool DetectDefaultEn()
    {
        try
        {
            string iso = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return !string.Equals(iso, "uk", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception) { return false; }
    }

    public string BackupInfo()
    {
        if (string.IsNullOrEmpty(file)) return "";
        string bak = file + ".bak";
        if (!File.Exists(bak)) return "";
        try { return File.GetLastWriteTime(bak).ToString("yyyy-MM-dd HH:mm"); }
        catch (Exception) { return ""; }
    }

    public void ResetDefaults()
    {
        Scene = "glass"; Own = ""; Fit = 0; Palette = "scene"; Dim = 0;
        C1 = 0xFF22D3EE; C2 = 0xFF8B5CF6;
        Fps = 60; Eco = true; Glow = true; Sync = true; H12 = false; Sec = false;
        Style = 0; ClockLook = 0; Zoom = UiZoom = 100; Titles = false; HoverMode = 1; TubeVol = 0; TubeCc = false; Ais.Clear();
        VizStyle = 1; VizH = 24; VizPos = 0; VizCol = 0; VizCount = 64; VizGain = 100; VizAlpha = 90; VizMirror = true; WallMusic = false; EyeTap = 100;
        SaverFps = 30; GameLimit = 0; SaverLite = true; SaverWindows = SaverSilent = SaverGpu = false; Saver60Hz = default60Hz;
        Favorites.Clear(); RecentScenes.Clear(); Tubes.Clear(); RotateMinutes = 0;
        LightPanel = false; AutoAccent = true; Skin = 0;
        RememberApps = false; TrackActivity = true; SearchFiles = true;
        TaskLast = false; TaskDone = 0; UpdateCheck = true;
        LiteGlass = false; ReducedMotion = false; CleanDesktop = false;
        IpGeoConsent = false; WCity = ""; WLat = double.NaN; WLon = double.NaN; WF = false;
        WinKeyOptIn = false; AltSpaceOptIn = false; CornerTrigger = false;
        PaletteHotkey = "Ctrl+Alt+Y"; QuickPanelHotkey = ""; EditHotkey = "Ctrl+Alt+E";
        PcDetail = 1; PcShowCores = PcShowVram = PcShowDiskIo = PcShowNet = PcShowProcs = true;
        Places.Clear(); Profs.Clear(); ProfCur = ""; ProfBack = "";
        MonScene.Clear(); Tunes.Clear();
        Onboarded = true; ConfigRecoveredFromBackup = false; ReadFailedWithoutBackup = false;
    }
}
