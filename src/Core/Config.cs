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
    public double SmartAt = -100; public bool SmartHold;
    public string Shown => Stk != null && Stk.Count > 0 ? Stk[Math.Clamp(At, 0, Stk.Count - 1)] : Key;
    public bool Holds(string k) => Key == k || Stk != null && Stk.Contains(k);
    public Place Copy() => new() { Key = Key, Mon = Mon, X = X, Y = Y, W = W, H = H, Stk = Stk == null ? null : new List<string>(Stk), At = At, Auto = Auto };
}
/// <summary>a profile: a whole desktop (wallpaper, colours, widget style, widgets) switched with one click or by itself (Game = with a game in front, Apps = with these programs in front: exe file names). Lock = it always comes back as it was saved</summary>
sealed class Prof
{
    public string Id = "", Name = "", Ico = "home", Tp = "", Scene = "glass", Own = "", Pal = "scene"; public int Fit, Style, Dim; public uint C1 = 0xFF22D3EE, C2 = 0xFF8B5CF6; public bool Glow = true, Game, Lock;
    // what a ready preset or a saved desktop also keeps: -1 = not kept (an old profile leaves the current value alone)
    public int ClockLook = -1, ClockSize = -1, Zoom = -1, VizStyle = -1, VizPos = -1, VizCol = -1, VizH = -1; public bool Titles, VizMirror = true, Rich;   // Rich: it holds the extra fields above
    public List<Place> Places = new(); public readonly List<(string exe, string name)> Apps = new();
}
/// <summary>something in the dock: a program (its id in the list, name and path kept here, so it shows before the list is read) or a button "@run" (where the open programs stand), "@add", "@set", "@hide"</summary>
sealed class Pin { public string Id = "", Name = "", Path = ""; public List<Pin> Kids; public bool Sys => Id.StartsWith('@'); public bool Folder => Id.StartsWith("#f:"); }   // a folder of the dock: Id "#f:...", the programs in Kids

/// <summary>The settings (core.json next to the settings of the web version). On the first start the wallpaper, the colours and the language are taken from there.</summary>
sealed class Config
{
    public bool En, Sync = true, Glow = true, Sec; public string Scene = "glass", Own = "", Palette = "scene"; public int Fit, Fps = 240, Dim; public bool Eco = true, H12, Music = true, Locked, SnapAll = true;
    public uint C1 = 0xFF22D3EE, C2 = 0xFF8B5CF6; public readonly Dictionary<string, Tune> Tunes = new(); public readonly Dictionary<string, string> MonScene = new(); public readonly List<Place> Places = new();
    public readonly List<string> Tasks = new(); public readonly List<bool> Done = new(); public string Note = ""; public readonly List<Rem> Rems = new();
    public double WLat = double.NaN, WLon = double.NaN; public string WCity = ""; public bool WF;   // вибране місто погоди (NaN = не обрано) та Фаренгейти
    // the dock and the top bar (Shell.cs): on / off, hide the dock until the mouse comes, show open programs, grow under the mouse, icon size; hide the Windows taskbar / the desktop icons; Seeded = the first programs were pinned
    public bool DockOn, BarOn, DockAuto, DockWins = true, DockMag = true, HideBar, HideIcons, Seeded, DeskSeeded; public int DockSize = 46; public readonly List<Pin> Pins = new();
    public int DockLook, DockClear = 55;   // the look of the dock: 0 the wallpaper's colours, 1 the widget colours, 2 dark, 3 no background; how much of the wallpaper shows through (0-100)
    public int Style;   // the widget style: 0 Yamato glass, 1 iOS, 2 Pixel, 3 Nothing (Look.cs)
    public int VizPos, VizCol, VizCount = 64, VizGain = 100, VizAlpha = 90; public bool VizMirror = true, WallMusic;   // where (0 bottom, 1 top, 2 middle), colour (0 wallpaper, 1 widgets, 2 rainbow, 3 white), bars, sensitivity %, opacity %, bass in the middle; WallMusic: the wallpapers themselves move with the music (off by default: only the visualizer scenes and the spectrum do)
    public int VizStyle = 1, VizH = 24;   // the spectrum along the bottom edge: 0 off, 1 bars, 2 round, 3 LED, 4 wave; its height in % of the screen (Viz.cs)
    public int ClockLook, Zoom = 100, ClockSize = 100; public bool Titles, ClockDate = true, ClockGlow = true;   // the design of the big clock (0 = as the widget style, Clock.Looks), the size of the widgets in % of the usual, names under the widgets
    public bool Onboarded, SimpleMode = true, LiteGlass, ReducedMotion, CleanDesktop, IpGeoConsent;
    public bool WinKeyOptIn, AltSpaceOptIn, CornerTrigger; public string PaletteHotkey = "Ctrl+Alt+Y", QuickPanelHotkey = "";
    public bool ConfigRecoveredFromBackup, ReadFailedWithoutBackup;
    public int VizSmooth = 60, VizGap = 30, VizGlow, VizMargin, VizTilt, VizRadius = 28; public bool VizPeaks = true, VizReflect;   // spectrum: smoothing %, gap between bars %, glow %, distance from the edge %, treble tilt, radius of the ring %, falling peak caps, mirrored reflection
    public bool PcGraphs = true, TipDrag; public int PcDetail = 1; public bool PcShowCores = true, PcShowVram = true, PcShowDiskIo = true, PcShowNet = true, PcShowProcs = true;
    public readonly List<Prof> Profs = new(); public string ProfCur = "", ProfBack = "";   // active profile and restore target
    string file; bool fresh; public bool Fresh => fresh;
    int loadedVer;
    public const int Ver = 6;   // 1: state.json. 2: whole blocks. 3: half blocks. 4: Desk.K steps. 5: Yamato 2.0 schema + safe defaults. 6: Yamato 2.1: borrowed styles (iOS/Pixel/Nothing) retired, one Graphite look

    static bool B(JsonNode n, bool d) { try { return n == null ? d : n.GetValueKind() == JsonValueKind.True || n.GetValueKind() != JsonValueKind.False && n.GetValueKind() == JsonValueKind.Number && (double)n != 0; } catch (Exception) { return d; } }
    static int I(JsonNode n, int d, int lo, int hi) { try { return n == null ? d : Math.Clamp((int)(double)n, lo, hi); } catch (Exception) { return d; } }
    static string S(JsonNode n, string d) { try { return n == null ? d : (string)n; } catch (Exception) { return d; } }
    static JsonObject Read(string f) { try { return File.Exists(f) ? JsonNode.Parse(File.ReadAllText(f)) as JsonObject : null; } catch (Exception) { return null; } }

    public void Load(string dir)
    {
        file = Path.Combine(dir, "core.json");
        ConfigRecoveredFromBackup = false; ReadFailedWithoutBackup = false;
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
            if (o != null) { ConfigRecoveredFromBackup = true; Log.Add("core.json corrupt, recovered from core.json.bak"); }
            else { ReadFailedWithoutBackup = true; Log.Add("core.json corrupt and no valid backup; refusing silent overwrite"); return; }
        }
        else if (!mainExists)
        {
            o = Read(file + ".bak");
            if (o != null) { ConfigRecoveredFromBackup = true; Log.Add("core.json missing, recovered from core.json.bak"); }
        }
        int ver = o == null ? 0 : I(o["v"], 1, 0, 99);
        loadedVer = ver;
        if (ver < 2) { fresh = true; Import(Read(Path.Combine(dir, "state.json")), dir); Dock(null, dir); DockOn = false; BarOn = false; HideBar = false; HideIcons = false; Onboarded = false; IpGeoConsent = false; WinKeyOptIn = false; AltSpaceOptIn = false; CornerTrigger = false; PaletteHotkey = "Ctrl+Alt+Y"; return; }
        Dock(o["dock"] as JsonObject, dir);
        int bk = ver < 3 ? Desk.K : ver < 4 ? Desk.K / 2 : 1;   // version 2 counted the places in whole blocks, version 3 in half blocks
        En = S(o["lang"], "uk") == "en"; Scene = Scenes.Find(S(o["scene"], "glass")).Key; Own = S(o["own"], ""); Fit = I(o["fit"], 0, 0, 2); Fps = I(o["fps"], 240, 15, 240); Dim = I(o["dim"], 0, 0, 80); Eco = B(o["eco"], true); H12 = B(o["h12"], false); Sec = B(o["sec"], false);
        Music = B(o["music"], true); Glow = B(o["glow"], true); Sync = B(o["sync"], true); Locked = B(o["lock"], false); Palette = S(o["pal"], "scene"); C1 = Col.Hex(S(o["c1"], ""), C1); C2 = Col.Hex(S(o["c2"], ""), C2); Note = S(o["note"], "");
        if (o["mon"] is JsonObject m) foreach (var k in m) MonScene[k.Key] = Scenes.Find(S(k.Value, "glass")).Key;
        if (o["tune"] is JsonObject t) foreach (var k in t) if (k.Value is JsonArray a && a.Count >= 4) MonTune(k.Key, a);
        if (o["w"] is JsonArray w) Places.AddRange(PlacesOf(w, bk));
        Style = ver < 6 ? 0 : I(o["style"], 0, 0, 3); if (ver >= 2 && ver < 6 && I(o["style"], 0, 0, 3) != 0) Log.Add("2.1 migration: widget style " + I(o["style"], 0, 0, 3) + " retired, switched to Yamato Graphite"); ClockLook = I(o["clk"], 0, 0, 60); ClockSize = I(o["clks"], 100, 60, 160); ClockDate = B(o["clkd"], true); ClockGlow = B(o["clkg"], true); Zoom = I(o["zoom"], 100, 80, 125); Titles = B(o["titles"], false); VizStyle = I(o["viz"], 1, 0, 9); VizSmooth = I(o["vizs"], 60, 0, 95); VizGap = I(o["vizgp"], 30, 0, 80); VizGlow = I(o["vizgl"], 0, 0, 100); VizMargin = I(o["vizmg"], 0, 0, 30); VizTilt = I(o["vizt"], 0, -60, 60); VizRadius = I(o["vizr"], 28, 10, 45); VizPeaks = B(o["vizpk"], true); VizReflect = B(o["vizrf"], false); VizH = I(o["vizh"], 24, 8, 60); VizPos = I(o["vizp"], 0, 0, 2); VizCol = I(o["vizc"], 0, 0, 3); VizCount = I(o["vizn"], 64, 16, 160); VizGain = I(o["vizg"], 100, 30, 250); VizAlpha = I(o["viza"], 90, 20, 100); VizMirror = B(o["vizm"], true); WallMusic = B(o["wmusic"], false); ProfCur = S(o["pcur"], ""); ProfBack = S(o["pback"], "");
        if (ver < 5)
        {
            Onboarded = true; SimpleMode = true; LiteGlass = false; ReducedMotion = false; CleanDesktop = false;
            IpGeoConsent = false; WinKeyOptIn = false; AltSpaceOptIn = false; CornerTrigger = false;
            PaletteHotkey = "Ctrl+Alt+Y"; QuickPanelHotkey = "";
        }
        else
        {
            Onboarded = B(o["onboarded"], false); TipDrag = B(o["tipdrag"], false); SimpleMode = B(o["simple"], true); LiteGlass = B(o["lite"], false); ReducedMotion = B(o["rmotion"], false); CleanDesktop = B(o["clean"], false); IpGeoConsent = B(o["ipgeo"], false);
            var hk = o["hk"] as JsonObject;
            PaletteHotkey = S(hk?["pal"] ?? o["hk.pal"], "Ctrl+Alt+Y");
            QuickPanelHotkey = S(hk?["qp"] ?? o["hk.qp"], "");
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
                PcShowProcs = B(pco["procs"], true); PcGraphs = B(pco["gr"], true);
            }
        }
        if (o["prof"] is JsonArray pl) foreach (JsonNode n in pl) if (n is JsonObject p && S(p["id"], "") != "")
        {
            var f = new Prof { Id = S(p["id"], ""), Name = S(p["n"], "?"), Ico = S(p["ic"], "home"), Tp = S(p["tp"], ""), Scene = S(p["sc"], "glass"), Own = S(p["own"], ""), Pal = S(p["pal"], "scene"), Fit = I(p["fit"], 0, 0, 2), Style = loadedVer < 6 ? 0 : I(p["st"], 0, 0, 3), Dim = I(p["dim"], 0, 0, 80),
                C1 = Col.Hex(S(p["c1"], ""), C1), C2 = Col.Hex(S(p["c2"], ""), C2), Glow = B(p["gl"], true), Game = B(p["g"], false), Lock = B(p["lk"], false),
                ClockLook = I(p["ck"], -1, -1, 60), ClockSize = I(p["cs"], -1, -1, 160), Zoom = I(p["zm"], -1, -1, 125), VizStyle = I(p["vs"], -1, -1, 9), VizPos = I(p["vp"], -1, -1, 2), VizCol = I(p["vc"], -1, -1, 3), VizH = I(p["vh"], -1, -1, 60), Titles = B(p["tt"], false), VizMirror = B(p["vm"], true), Rich = B(p["rich"], false) };
            if (p["w"] is JsonArray pw) f.Places = PlacesOf(pw, ver < 4 ? Desk.K / 2 : 1);
            if (p["ap"] is JsonArray ap) foreach (JsonNode a in ap) if (a is JsonArray qa && qa.Count >= 2 && S(qa[0], "") != "") f.Apps.Add((S(qa[0], "").ToLowerInvariant(), S(qa[1], "")));
            Profs.Add(f);
        }
        if (!Profs.Exists(f => f.Id == ProfCur)) ProfCur = ""; if (!Profs.Exists(f => f.Id == ProfBack)) ProfBack = "";
        if (o["wx"] is JsonObject wx) Weather(wx);
        if (o["tasks"] is JsonArray q) foreach (JsonNode n in q) { string s = S(n, ""); if (s.Length > 1) { Tasks.Add(s.Substring(1)); Done.Add(s[0] == '+'); } }
        while (Done.Count < Tasks.Count) Done.Add(false);
        if (Done.Count > Tasks.Count) Done.RemoveRange(Tasks.Count, Done.Count - Tasks.Count);
        if (o["rem"] is JsonArray rl) foreach (JsonNode n in rl) if (n is JsonArray r && r.Count >= 3 && S(r[0], "") != "") Rems.Add(new Rem { T = S(r[0], ""), D = Day(S(r[1], "")), Done = B(r[2], false) });
    }
    static string Day(string d) => d.Length == 10 && d[4] == '-' && d[7] == '-' ? d : "";
    /// <summary>the widgets of the desktop or of a profile; bk: version 2 counted whole blocks</summary>
    static List<Place> PlacesOf(JsonArray w, int bk)
    {
        var l = new List<Place>();
        foreach (JsonNode n in w)
        {
            if (n is not JsonObject p) continue; var q = new Place { Key = S(p["k"], ""), Mon = S(p["m"], ""), X = I(p["x"], 0, 0, 480) * bk, Y = I(p["y"], 0, 0, 320) * bk, W = I(p["w"], 1, 1, 4), H = I(p["h"], 1, 1, 4) };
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
            var o = new JsonObject { ["k"] = p.Key, ["m"] = p.Mon, ["x"] = p.X, ["y"] = p.Y, ["w"] = p.W, ["h"] = p.H };
            if (p.Stk != null) { var s = new JsonArray(); foreach (string k in p.Stk) s.Add((JsonNode)JsonValue.Create(k)); o["s"] = s; o["a"] = p.At; o["au"] = p.Auto; }
            w.Add((JsonNode)o);
        }
        return w;
    }
    /// <summary>the dock: from core.json, or the first time from the web version (state.json "pn" and its pins in dock.json; the ids are the same)</summary>
    /// <summary>the folders of the dock's "Folders" button (paths); the first run fills them with the usual ones</summary>
    public readonly List<string> Dirs = new(); public bool ToolsSeeded;
    JsonArray DirsJson() { var a = new JsonArray(); foreach (string s in Dirs) a.Add((JsonNode)JsonValue.Create(s)); return a; }
    void Dock(JsonObject d, string dir)
    {
        if (d != null)
        {
            DockOn = B(d["on"], false); BarOn = B(d["bar"], false); DockAuto = B(d["auto"], false); DockWins = B(d["wins"], true); DockMag = B(d["mag"], true); HideBar = B(d["hb"], false); HideIcons = B(d["hi"], false); Seeded = B(d["seeded"], false); DeskSeeded = B(d["dsk"], false); ToolsSeeded = B(d["tls"], false); if (d["dirs"] is JsonArray da) foreach (JsonNode dn in da) if (S(dn, "") is string dp && dp != "") Dirs.Add(dp); DockSize = I(d["size"], 46, 32, 72); DockLook = I(d["look"], 0, 0, 3); DockClear = I(d["clear"], 55, 0, 100);
            if (d["pins"] is JsonArray a) foreach (JsonNode n in a) { if (n is JsonArray p && p.Count >= 3) { var pin = new Pin { Id = S(p[0], ""), Name = S(p[1], ""), Path = S(p[2], "") }; if (pin.Folder) { pin.Kids = new(); if (p.Count >= 4 && p[3] is JsonArray ks) foreach (JsonNode kn in ks) if (kn is JsonArray kp && kp.Count >= 3) pin.Kids.Add(new Pin { Id = S(kp[0], ""), Name = S(kp[1], ""), Path = S(kp[2], "") }); } Pins.Add(pin); } else if (S(n, "") is string s && s.StartsWith('@')) Pins.Add(new Pin { Id = s }); }
            return;
        }
        try
        {
            if (Read(Path.Combine(dir, "state.json")) is JsonObject s && s["pn"] is JsonObject pn) { DockOn = false; BarOn = false; DockAuto = B(pn["a"], false); DockWins = B(pn["w"], true); }
            if (Read(Path.Combine(dir, "dock.json")) is JsonObject k && k["pins"] is JsonArray l)
            {
                foreach (JsonNode n in l) { string id = S(n, ""); if (id == "@cc") id = "@set"; if (id == "" || id == "@edit" || Pins.Exists(p => p.Id == id)) continue; Pins.Add(new Pin { Id = id }); }   // names and paths come with the list of programs
                Seeded = true;
            }
            if (OperatingSystem.IsWindows()) { using var r = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\YamatoDesktop"); if (r?.GetValue("HideTaskbar") is int hb) HideBar = hb == 1; if (r?.GetValue("HideIcons") is int hi) HideIcons = hi == 1; }
            Log.Add($"dock from the web version: on {DockOn}, bar {BarOn}, {Pins.Count} things in it");
        }
        catch (Exception e) { Log.Add("dock import: " + e.Message); }
    }
    void Weather(JsonObject w) { double D(JsonNode n) { try { return n == null ? double.NaN : (double)n; } catch (Exception) { return double.NaN; } } WLat = D(w["lat"]); WLon = D(w["lon"]); WCity = S(w["city"], ""); WF = S(w["unit"], "C") == "F"; if (double.IsNaN(WLat) || double.IsNaN(WLon) || Math.Abs(WLat) > 90 || Math.Abs(WLon) > 180) { WLat = WLon = double.NaN; WCity = ""; } }
    void MonTune(string key, JsonArray a) => Tunes[key] = new Tune { Speed = I(a[0], 100, 0, 300) / 100f, Zoom = I(a[1], 100, 50, 200) / 100f, Sat = I(a[2], 100, 0, 200) / 100f, Bright = I(a[3], 100, 20, 160) / 100f, C1 = Col.White, C2 = Col.White };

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
            if (s["daily"] is JsonObject d && d["tasks"] is JsonArray l) foreach (JsonNode n in l) if (n is JsonObject q && S(q["t"], "") != "") { Tasks.Add(S(q["t"], "")); Done.Add(B(q["d"], false)); }
            if (s["sq"] is JsonObject sq && sq["rem"] is JsonObject re && re["items"] is JsonArray ri) foreach (JsonNode n in ri) if (n is JsonObject r && S(r["t"], "") != "" && Rems.Count < 40) Rems.Add(new Rem { T = S(r["t"], ""), D = Day(S(r["d"], "")), Done = B(r["done"], false) });
            Note = S(s["note"], ""); if (Note == "" && s["nts"] is JsonObject nt && nt["l"] is JsonArray pages && pages.Count > 0) Note = S(pages[0], "");
            if (s["clk"] is JsonObject ck) Sec = B(ck["sec"], false);
            if (s["weather"] is JsonObject we) { Weather(we); if (B(we["auto"], true)) { WLat = WLon = double.NaN; WCity = ""; } }
            if (s["eco"] is JsonObject ec) Eco = B(ec["a"], true);
            if (s["mons"] is JsonObject mo) Sync = B(mo["sync"], true);
            if (s["dsk"] is JsonObject dk) Locked = B(dk["lock"], false);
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

    public void Save()
    {
        if (ReadFailedWithoutBackup || string.IsNullOrEmpty(file)) return;
        try
        {
            if (loadedVer >= 2 && loadedVer < Ver && File.Exists(file))
            {
                string dir = Path.GetDirectoryName(file) ?? ".";
                string bak = Path.Combine(dir, $"core.backup-v{loadedVer}.json");
                if (!File.Exists(bak)) File.Copy(file, bak, false);
                loadedVer = Ver;
            }
        }
        catch (Exception e) { Log.Add("backup before upgrade: " + e.Message); }
        var mon = new JsonObject(); foreach (var k in MonScene) mon[k.Key] = k.Value;
        var tune = new JsonObject(); foreach (var k in Tunes) tune[k.Key] = new JsonArray((int)(k.Value.Speed * 100 + .5f), (int)(k.Value.Zoom * 100 + .5f), (int)(k.Value.Sat * 100 + .5f), (int)(k.Value.Bright * 100 + .5f));
        var w = PlacesJson(Places);
        var prof = new JsonArray();
        foreach (Prof f in Profs)
        {
            var ap = new JsonArray(); foreach (var a in f.Apps) ap.Add((JsonNode)new JsonArray(a.exe, a.name));
            prof.Add((JsonNode)new JsonObject { ["id"] = f.Id, ["n"] = f.Name, ["ic"] = f.Ico, ["tp"] = f.Tp, ["sc"] = f.Scene, ["own"] = f.Own, ["pal"] = f.Pal, ["fit"] = f.Fit, ["st"] = f.Style, ["dim"] = f.Dim, ["c1"] = "#" + (f.C1 & 0xFFFFFF).ToString("x6"), ["c2"] = "#" + (f.C2 & 0xFFFFFF).ToString("x6"), ["gl"] = f.Glow, ["g"] = f.Game, ["lk"] = f.Lock, ["w"] = PlacesJson(f.Places), ["ap"] = ap, ["ck"] = f.ClockLook, ["cs"] = f.ClockSize, ["zm"] = f.Zoom, ["vs"] = f.VizStyle, ["vp"] = f.VizPos, ["vc"] = f.VizCol, ["vh"] = f.VizH, ["tt"] = f.Titles, ["vm"] = f.VizMirror, ["rich"] = f.Rich });
        }
        var wxo = new JsonObject { ["city"] = WCity, ["unit"] = WF ? "F" : "C" }; if (!double.IsNaN(WLat) && !double.IsNaN(WLon)) { wxo["lat"] = WLat; wxo["lon"] = WLon; }
        var q = new JsonArray(); for (int i = 0; i < Tasks.Count; i++) q.Add((JsonNode)JsonValue.Create(((i < Done.Count && Done[i]) ? "+" : "-") + Tasks[i]));
        var rem = new JsonArray(); foreach (Rem r in Rems) rem.Add((JsonNode)new JsonArray(r.T, r.D, r.Done));
        var pins = new JsonArray(); foreach (Pin p in Pins) { if (p.Sys) pins.Add((JsonNode)JsonValue.Create(p.Id)); else if (p.Folder) { var ks = new JsonArray(); foreach (Pin k in p.Kids ?? new()) ks.Add((JsonNode)new JsonArray(k.Id, k.Name, k.Path)); pins.Add((JsonNode)new JsonArray((JsonNode)p.Id, p.Name, p.Path, ks)); } else pins.Add((JsonNode)new JsonArray(p.Id, p.Name, p.Path)); }
        var dock = new JsonObject { ["on"] = DockOn, ["bar"] = BarOn, ["auto"] = DockAuto, ["wins"] = DockWins, ["mag"] = DockMag, ["hb"] = HideBar, ["hi"] = HideIcons, ["seeded"] = Seeded, ["dsk"] = DeskSeeded, ["tls"] = ToolsSeeded, ["dirs"] = DirsJson(), ["size"] = DockSize, ["look"] = DockLook, ["clear"] = DockClear, ["pins"] = pins };
        var hk = new JsonObject { ["pal"] = PaletteHotkey, ["qp"] = QuickPanelHotkey, ["win"] = WinKeyOptIn, ["altsp"] = AltSpaceOptIn };
        var qp = new JsonObject { ["corner"] = CornerTrigger };
        var pco = new JsonObject { ["det"] = PcDetail, ["cores"] = PcShowCores, ["vram"] = PcShowVram, ["disk"] = PcShowDiskIo, ["net"] = PcShowNet, ["procs"] = PcShowProcs, ["gr"] = PcGraphs };
        var o = new JsonObject
        {
            ["v"] = Ver, ["tipdrag"] = TipDrag, ["onboarded"] = Onboarded, ["simple"] = SimpleMode, ["lite"] = LiteGlass, ["rmotion"] = ReducedMotion, ["clean"] = CleanDesktop, ["ipgeo"] = IpGeoConsent,
            ["lang"] = En ? "en" : "uk", ["scene"] = Scene, ["own"] = Own, ["fit"] = Fit, ["fps"] = Fps, ["dim"] = Dim, ["eco"] = Eco, ["h12"] = H12, ["sec"] = Sec, ["music"] = Music, ["glow"] = Glow, ["sync"] = Sync, ["lock"] = Locked, ["pal"] = Palette,
            ["c1"] = "#" + (C1 & 0xFFFFFF).ToString("x6"), ["c2"] = "#" + (C2 & 0xFFFFFF).ToString("x6"), ["note"] = Note, ["mon"] = mon, ["tune"] = tune, ["w"] = w, ["tasks"] = q, ["rem"] = rem, ["wx"] = wxo, ["dock"] = dock, ["hk"] = hk, ["qp"] = qp, ["pc"] = pco,
            ["style"] = Style, ["clk"] = ClockLook, ["clks"] = ClockSize, ["clkd"] = ClockDate, ["clkg"] = ClockGlow, ["vizs"] = VizSmooth, ["vizgp"] = VizGap, ["vizgl"] = VizGlow, ["vizmg"] = VizMargin, ["vizt"] = VizTilt, ["vizr"] = VizRadius, ["vizpk"] = VizPeaks, ["vizrf"] = VizReflect, ["zoom"] = Zoom, ["titles"] = Titles, ["viz"] = VizStyle, ["vizh"] = VizH, ["vizp"] = VizPos, ["vizc"] = VizCol, ["vizn"] = VizCount, ["vizg"] = VizGain, ["viza"] = VizAlpha, ["vizm"] = VizMirror, ["wmusic"] = WallMusic, ["prof"] = prof, ["pcur"] = ProfCur, ["pback"] = ProfBack
        };
        try
        {
            string t = file + ".tmp";
            using (var fs = new FileStream(t, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var sw = new StreamWriter(fs, System.Text.Encoding.UTF8)) { sw.Write(o.ToJsonString()); sw.Flush(); fs.Flush(true); }
            if (File.Exists(file) && !ConfigRecoveredFromBackup) File.Copy(file, file + ".bak", true);
            File.Move(t, file, true);
            ConfigRecoveredFromBackup = false;
            fresh = false;
        }
        catch (Exception e) { Log.Add("settings not saved: " + e.Message); }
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
        Fps = 240; Eco = true; Glow = true; Sync = true; Music = true; H12 = false; Sec = false; Locked = false;
        Style = 0; ClockLook = 0; ClockSize = 100; ClockDate = true; ClockGlow = true; Zoom = 100; Titles = false;
        VizSmooth = 60; VizGap = 30; VizGlow = 0; VizMargin = 0; VizTilt = 0; VizRadius = 28; VizPeaks = true; VizReflect = false; PcGraphs = true;
        VizStyle = 1; VizH = 24; VizPos = 0; VizCol = 0; VizCount = 64; VizGain = 100; VizAlpha = 90; VizMirror = true; WallMusic = false;
        SimpleMode = true; LiteGlass = false; ReducedMotion = false; CleanDesktop = false;
        IpGeoConsent = false; WCity = ""; WLat = double.NaN; WLon = double.NaN; WF = false;
        DockOn = false; BarOn = false; DockAuto = false; DockWins = true; DockMag = true; DockSize = 46; DockLook = 0; DockClear = 55;
        HideBar = false; HideIcons = false;
        WinKeyOptIn = false; AltSpaceOptIn = false; CornerTrigger = false;
        PaletteHotkey = "Ctrl+Alt+Y"; QuickPanelHotkey = "";
        PcDetail = 1; PcShowCores = PcShowVram = PcShowDiskIo = PcShowNet = PcShowProcs = true;
        Places.Clear(); Profs.Clear(); ProfCur = ""; ProfBack = "";
        MonScene.Clear(); Tunes.Clear();
        Onboarded = true; ConfigRecoveredFromBackup = false; ReadFailedWithoutBackup = false;
    }
}
