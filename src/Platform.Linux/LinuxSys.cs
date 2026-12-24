using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Yamato;

/// <summary>Linux: load from /proc and /sys, temperatures from hwmon, the player through MPRIS (playerctl or busctl), batteries from /sys and UPower,
/// the sound from the monitor of the default output (parec, PipeWire and PulseAudio both have it). No root needed.</summary>
sealed class LinuxSys : Sys
{
    long idle0, all0; int tick; string cpuHeat, gpuHeat, gpuDev; string[] busy; bool scanned, nvidia;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /* ------------------------------------------------ the readers: plain functions of text, tested on any system (Test.LinuxText) ------------------------------------------------ */
    /// <summary>the first line of /proc/stat: (idle, all) ticks</summary>
    public static (long idle, long all) Stat(string line)
    {
        string[] p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (p.Length < 5 || p[0] != "cpu") return (0, 0); long all = 0;
        for (int i = 1; i < Math.Min(p.Length, 9); i++) all += long.TryParse(p[i], out long v) ? v : 0;   // user nice system idle iowait irq softirq steal (guest is already in user)
        return (long.Parse(p[4], Inv) + (p.Length > 5 ? long.Parse(p[5], Inv) : 0), all);
    }
    /// <summary>/proc/meminfo: total and available, GB</summary>
    public static (double all, double free) Mem(string text)
    {
        double all = 0, free = -1; foreach (string l in text.Split('\n')) { string[] p = l.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (p.Length < 2) continue; if (p[0] == "MemTotal:") all = double.Parse(p[1], Inv) / 1048576; if (p[0] == "MemAvailable:") free = double.Parse(p[1], Inv) / 1048576; }
        return (all, free < 0 ? 0 : free);
    }
    /// <summary>playerctl metadata --format with tabs: status, title, artist, length µs, position µs, cover</summary>
    public static (bool ok, bool playing, string title, string artist, double len, double pos, string art) PlayerCtl(string o)
    {
        if (string.IsNullOrEmpty(o)) return default; string[] p = o.Split('\t'); if (p.Length < 6 || p[0] is not ("Playing" or "Paused")) return default;
        return (true, p[0] == "Playing", p[1], p[2], double.TryParse(p[3], NumberStyles.Float, Inv, out double l) ? l / 1e6 : 0, double.TryParse(p[4], NumberStyles.Float, Inv, out double q) ? q / 1e6 : 0, p[5]);
    }
    /// <summary>busctl --json=short get-property ... Metadata</summary>
    public static (string title, string artist, double len, string art, string track) Meta(string json)
    {
        string title = "", artist = "", art = "", track = ""; double len = 0; if (string.IsNullOrEmpty(json)) return (title, artist, len, art, track);
        try
        {
            using var d = JsonDocument.Parse(json); if (!d.RootElement.TryGetProperty("data", out JsonElement m) || m.ValueKind != JsonValueKind.Object) return (title, artist, len, art, track);
            JsonElement V(string k) => m.TryGetProperty(k, out JsonElement e) && e.TryGetProperty("data", out JsonElement x) ? x : default;
            JsonElement t = V("xesam:title"), a = V("xesam:artist"), l = V("mpris:length"), u = V("mpris:artUrl"), id = V("mpris:trackid");
            if (t.ValueKind == JsonValueKind.String) title = t.GetString(); if (a.ValueKind == JsonValueKind.Array && a.GetArrayLength() > 0) artist = a[0].GetString(); else if (a.ValueKind == JsonValueKind.String) artist = a.GetString();
            if (l.ValueKind == JsonValueKind.Number) len = l.GetDouble() / 1e6; if (u.ValueKind == JsonValueKind.String) art = u.GetString(); if (id.ValueKind == JsonValueKind.String) track = id.GetString();
        }
        catch (JsonException err) { Log.Once("linux: json", err); }
        return (title, artist, len, art, track);
    }
    /// <summary>upower -d: devices that are not the power of the computer (mice, headsets, keyboards, phones ...)</summary>
    public static List<Dev> UPower(string text)
    {
        var l = new List<Dev>(); if (string.IsNullOrEmpty(text)) return l;
        foreach (string block in text.Replace("\r", "").Split("\n\n"))
        {
            string b = block.Trim('\n'); if (!b.StartsWith("Device:") || b.Contains("DisplayDevice") || b.Contains("line_power")) continue;
            string model = "", kind = "", supply = "", state = ""; double pct = -1;
            foreach (string raw in b.Split('\n'))
            {
                string s = raw.Trim(); int c = s.IndexOf(':'); if (c < 0) { if (raw.StartsWith("  ") && !raw.StartsWith("    ") && s != "") kind = s; continue; }
                string k = s.Substring(0, c).Trim(), v = s.Substring(c + 1).Trim();
                switch (k) { case "model": model = v; break; case "power supply": supply = v; break; case "state": state = v; break; case "percentage": double.TryParse(v.TrimEnd('%').Replace(',', '.').Split(' ')[0], NumberStyles.Float, Inv, out pct); break; }
            }
            if (supply == "yes" || pct < 0 || pct > 100 || kind is "line-power" or "battery" or "ups") continue;
            string n = model != "" ? model : kind; if (n == "" || l.Exists(x => string.Equals(x.N, n, StringComparison.OrdinalIgnoreCase))) continue;
            l.Add(new Dev { N = n, P = (int)Math.Round(pct), Ch = state == "charging", Icon = Ico.Of(n + " " + kind) });
        }
        return l;
    }

    /* ------------------------------------------------ load and temperatures ------------------------------------------------ */
    void Scan()
    {
        scanned = true; int best = -1;
        try
        {
            foreach (string h in Directory.GetDirectories("/sys/class/hwmon"))
            {
                string n = Lx.Text(Path.Combine(h, "name")) ?? ""; string t = Path.Combine(h, "temp1_input"); if (!File.Exists(t)) continue;
                int rank = n switch { "coretemp" => 3, "k10temp" => 3, "zenpower" => 3, "cpu_thermal" => 2, "soc_thermal" => 2, "acpitz" => 1, _ => 0 };
                if (n == "coretemp" || n == "k10temp") foreach (string f in Directory.GetFiles(h, "temp*_label")) { string lb = Lx.Text(f); if (lb is "Package id 0" or "Tctl" or "Tdie") { t = f.Replace("_label", "_input"); break; } }
                if (rank > best) { best = rank; cpuHeat = t; }
                if (n is "amdgpu" or "radeon" or "nouveau" && gpuHeat == null) { gpuHeat = t; gpuDev = Path.Combine(h, "device"); }
            }
        }
        catch (Exception err) { Log.Once("linux: hwmon", err); }
        if (cpuHeat == null) try { foreach (string z in Directory.GetDirectories("/sys/class/thermal", "thermal_zone*")) if (Lx.Text(Path.Combine(z, "type")) is "x86_pkg_temp" or "cpu-thermal" or "soc-thermal") { cpuHeat = Path.Combine(z, "temp"); break; } } catch (Exception err) { Log.Once("linux: thermal zones", err); }
        var b = new List<string>(); try { foreach (string c in Directory.GetDirectories("/sys/class/drm", "card*")) { string f = Path.Combine(c, "device", "gpu_busy_percent"); if (File.Exists(f) && !c.Contains('-')) b.Add(f); } } catch (Exception err) { Log.Once("linux: drm", err); }
        busy = b.ToArray(); nvidia = Lx.Which("nvidia-smi") != null && Directory.Exists("/proc/driver/nvidia");
    }
    static bool Sleeping(string dev) => dev != null && Lx.Text(Path.Combine(dev, "power", "runtime_status")) == "suspended";   // a laptop card that sleeps is not woken up to be asked
    /// <summary>is there a card that tells its load at all? amdgpu and the driver of NVIDIA do; Intel and virtual machines do not</summary>
    public bool GpuTells => busy is { Length: > 0 } || nvidia;
    static bool NvidiaSleeps()
    {
        try { foreach (string d in Directory.GetDirectories("/sys/bus/pci/devices")) if (Lx.Text(Path.Combine(d, "vendor")) == "0x10de" && (Lx.Text(Path.Combine(d, "class")) ?? "").StartsWith("0x03")) return Sleeping(d); } catch (Exception err) { Log.Once("linux: nvidia power", err); }
        return false;
    }
    public override void Load(Data d)
    {
        if (!scanned) Scan();
        d.CoreCount = Environment.ProcessorCount;
        d.UptimeSec = Environment.TickCount64 / 1000;
        if (string.IsNullOrEmpty(d.CpuName)) d.CpuName = Environment.ProcessorCount + " CPU cores";
        try { using var r = new StreamReader("/proc/stat"); var (idle, all) = Stat(r.ReadLine() ?? ""); if (all0 > 0 && all > all0) d.Cpu = Math.Clamp(1 - (float)(idle - idle0) / (all - all0), 0, 1); idle0 = idle; all0 = all; } catch (Exception err) { Log.Once("linux: cpu stat", err); }
        var (ma, mf) = Mem(Lx.Text("/proc/meminfo") ?? ""); if (ma > 0) { d.RamAll = ma; d.RamAvailGb = mf; d.RamGb = ma - mf; d.Ram = (float)(d.RamGb / ma); }
        if (tick % 30 == 0) try { var dr = new DriveInfo("/"); d.DiskAll = dr.TotalSize / 1073741824.0; d.DiskGb = (dr.TotalSize - dr.AvailableFreeSpace) / 1073741824.0; d.Disk = (float)(d.DiskGb / d.DiskAll); d.Drives = new List<DriveStat> { new() { Root = "/", Label = "Root", UsedGb = (float)d.DiskGb, TotalGb = (float)d.DiskAll } }; } catch (Exception err) { Log.Once("linux: disk", err); }
        if (tick % 2 == 0)
        {
            int c = Lx.Int(cpuHeat ?? "", 0); d.CpuT = c > 1000 ? c / 1000 : 0; int g = 0; float load = -1;
            foreach (string f in busy) { int v = Lx.Int(f); if (v >= 0) load = Math.Max(load, v / 100f); }
            if (gpuHeat != null && !Sleeping(gpuDev)) g = Lx.Int(gpuHeat, 0) / 1000;
            if (nvidia && tick % 4 == 0 && !NvidiaSleeps()) { string o = Lx.Run("nvidia-smi", 3000, "--query-gpu=utilization.gpu,temperature.gpu", "--format=csv,noheader,nounits"); if (o != null) { string[] p = o.Split('\n')[0].Split(','); if (p.Length == 2 && int.TryParse(p[0].Trim(), out int u) && int.TryParse(p[1].Trim(), out int t)) { load = Math.Max(load, u / 100f); g = Math.Max(g, t); nvLoad = u / 100f; nvHeat = t; } } }
            else if (nvidia && !NvidiaSleeps()) { load = Math.Max(load, nvLoad); g = Math.Max(g, nvHeat); }
            if (load >= 0) d.Gpu = Math.Min(1, load); d.GpuT = g is > 10 and < 120 ? g : 0;
        }
        tick++;
    }
    float nvLoad = -1; int nvHeat;

    /* ------------------------------------------------ the player: MPRIS ------------------------------------------------ */
    string bus, track; static readonly HttpClient web = new() { Timeout = TimeSpan.FromSeconds(4) };
    const string Path0 = "/org/mpris/MediaPlayer2", Pl = "org.mpris.MediaPlayer2.Player";
    public override void Media(Data d)
    {
        if (Lx.Which("playerctl") != null)
        {
            var m = PlayerCtl(Lx.Run("playerctl", 2000, "metadata", "--format", "{{status}}\t{{xesam:title}}\t{{xesam:artist}}\t{{mpris:length}}\t{{position}}\t{{mpris:artUrl}}"));
            Set(d, m.ok, m.playing, m.title, m.artist, m.len, m.pos, m.art); return;
        }
        if (Lx.Which("busctl") == null) { Set(d, false, false, "", "", 0, 0, ""); return; }
        string list = Lx.Run("busctl", 2000, "--user", "--no-legend", "--no-pager", "list") ?? ""; string pick = null, paused = null;
        foreach (string l in list.Split('\n'))
        {
            string n = l.Split(' ', 2)[0]; if (!n.StartsWith("org.mpris.MediaPlayer2.")) continue; string st = Lx.Run("busctl", 1500, "--user", "get-property", n, Path0, Pl, "PlaybackStatus") ?? "";
            if (st.Contains("\"Playing\"")) { pick = n; break; } if (st.Contains("\"Paused\"")) paused ??= n;
        }
        bus = pick ?? paused; if (bus == null) { Set(d, false, false, "", "", 0, 0, ""); return; }
        var (title, artist, len, art, tr) = Meta(Lx.Run("busctl", 2000, "--user", "--json=short", "get-property", bus, Path0, Pl, "Metadata")); track = tr;
        string ps = Lx.Run("busctl", 1500, "--user", "get-property", bus, Path0, Pl, "Position") ?? ""; double pos = ps.StartsWith("x ") && double.TryParse(ps.Substring(2), NumberStyles.Float, Inv, out double p) ? p / 1e6 : 0;
        Set(d, true, pick != null, title, artist, len, pos, art);
    }
    static void Set(Data d, bool ok, bool playing, string title, string artist, double len, double pos, string art)
    {
        if (!ok) { d.Title = d.Artist = ""; d.Playing = false; d.SetArt("", () => null); return; }
        d.Title = title ?? ""; d.Artist = artist ?? ""; d.Playing = playing; d.Len = len; d.Pos = pos; d.PosAt = Environment.TickCount64;
        string u = art ?? ""; d.SetArt(d.Title + "|" + d.Artist + "|" + u, () => Cover(u));
    }
    static byte[] Cover(string u)
    {
        try
        {
            if (u.StartsWith("file://")) { string f = new Uri(u).LocalPath; return File.Exists(f) && new FileInfo(f).Length < 8_000_000 ? File.ReadAllBytes(f) : null; }
            if (u.StartsWith("https://") || u.StartsWith("http://"))
            {
                using var resp = web.GetAsync(u, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode || resp.Content.Headers.ContentLength > 8_000_000) return null;
                byte[] b = resp.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
                return b.Length <= 8_000_000 ? b : null;
            }
        }
        catch (Exception err) { Log.Once("linux: cover art", err); }
        return null;
    }
    public override void Cmd(string c)
    {
        if (Lx.Which("playerctl") != null) { Lx.Run("playerctl", 2000, c == "next" ? "next" : c == "prev" ? "previous" : "play-pause"); return; }
        if (bus != null) Lx.Run("busctl", 2000, "--user", "call", bus, Path0, Pl, c == "next" ? "Next" : c == "prev" ? "Previous" : "PlayPause");
    }
    public override void Seek(double s)
    {
        if (Lx.Which("playerctl") != null) { Lx.Run("playerctl", 2000, "position", s.ToString("0.###", Inv)); return; }
        if (bus != null && !string.IsNullOrEmpty(track)) Lx.Run("busctl", 2000, "--user", "call", bus, Path0, Pl, "SetPosition", "ox", track, ((long)(s * 1e6)).ToString(Inv));
    }

    /* ------------------------------------------------ batteries ------------------------------------------------ */
    public override List<Dev> Batteries()
    {
        var l = new List<Dev>();
        try
        {
            foreach (string dir in Directory.GetDirectories("/sys/class/power_supply"))
            {
                if (Lx.Text(Path.Combine(dir, "type")) != "Battery" || Lx.Text(Path.Combine(dir, "present")) == "0") continue; int cap = Lx.Int(Path.Combine(dir, "capacity")); if (cap is < 0 or > 100) continue;
                string st = Lx.Text(Path.Combine(dir, "status")) ?? "", scope = Lx.Text(Path.Combine(dir, "scope")) ?? "";
                if (scope == "Device") { string n = Lx.Text(Path.Combine(dir, "model_name")) ?? Path.GetFileName(dir); if (!l.Exists(x => x.N == n)) l.Add(new Dev { N = n, P = cap, Ch = st == "Charging", Icon = Ico.Of(n) }); }
                else if (!l.Exists(x => x.Icon == Ico.Laptop)) l.Insert(0, new Dev { N = Environment.MachineName, Icon = Ico.Laptop, P = cap, Ch = st is "Charging" or "Full" or "Not charging" });
            }
        }
        catch (Exception err) { Log.Once("linux: power devices", err); }
        if (Lx.Which("upower") != null) foreach (Dev v in UPower(Lx.Run("upower", 3000, "-d"))) if (!l.Exists(x => string.Equals(x.N, v.N, StringComparison.OrdinalIgnoreCase))) l.Add(v);   // Bluetooth through BlueZ, wireless mice through their receiver
        return l;
    }

    /* ------------------------------------------------ the sound: what the speakers play, never a microphone ------------------------------------------------ */
    protected override void Listen(Spectrum s)
    {
        if (Lx.Which("parec") == null) { if (!told) { told = true; Log.Add("no parec: wallpapers do not hear the music (install pulseaudio-utils)"); } return; }
        var i = new System.Diagnostics.ProcessStartInfo(Lx.Which("parec")) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (string a in new[] { "--raw", "--format=float32le", "--rate=48000", "--channels=1", "--latency-msec=30", "--client-name=Yamato Core", "-d", "@DEFAULT_MONITOR@" }) i.ArgumentList.Add(a);
        using var p = System.Diagnostics.Process.Start(i); _ = p.StandardError.ReadToEndAsync(); s.Rate = 48000; Stream o = p.StandardOutput.BaseStream; byte[] b = new byte[8192]; int keep = 0; Task<int> rd = null;
        try
        {
            while (!s.Stop && !p.HasExited)
            {
                rd ??= o.ReadAsync(b, keep, b.Length - keep);
                if (!rd.Wait(150)) { for (int k = 0; k < 800; k++) s.Push(0); continue; }   // the output sleeps: silence
                int n = rd.Result; rd = null; if (n <= 0) break; n += keep; int whole = n / 4 * 4;
                for (int k = 0; k < whole; k += 4) s.Push(BitConverter.ToSingle(b, k));
                keep = n - whole; if (keep > 0) Array.Copy(b, whole, b, 0, keep);
            }
        }
        finally { try { if (!p.HasExited) p.Kill(); } catch (Exception) { } }
    }
    /// <summary>whether X11 active window polling (xprop) should run in this Linux session</summary>
    public static bool ShouldUseX11Front(string sessionType, string display, string wantBackend) =>
        !string.IsNullOrEmpty(display) && (!string.Equals(sessionType, "wayland", StringComparison.OrdinalIgnoreCase) || string.Equals((wantBackend ?? "").Trim(), "x11", StringComparison.OrdinalIgnoreCase));

    /* the activity: X11 only (Wayland does not tell other programs which window is in front) */
    public override int Idle() { string s = Lx.Which("xprintidle") != null ? Lx.Run("xprintidle", 1000) : null; return long.TryParse(s?.Trim(), out long ms) ? (int)(ms / 1000) : 0; }
    public override string[] Front()
    {
        if (!ShouldUseX11Front(Environment.GetEnvironmentVariable("XDG_SESSION_TYPE"), Environment.GetEnvironmentVariable("DISPLAY"), Environment.GetEnvironmentVariable("YAMATO_BACKEND")) || Lx.Which("xprop") == null) return null;
        string a = Lx.Run("xprop", 1000, "-root", "_NET_ACTIVE_WINDOW"); int at = a?.LastIndexOf("0x", StringComparison.Ordinal) ?? -1; if (at < 0) return null;
        string id = a.Substring(at).Trim().Split(' ', ',')[0]; if (id is "0x0" or "0x00") return new[] { "", "", "" };
        string w = Lx.Run("xprop", 1000, "-id", id, "_NET_WM_PID", "WM_CLASS", "_NET_WM_WINDOW_TYPE") ?? ""; return XFront(w, pid => { try { return new FileInfo("/proc/" + pid + "/exe").LinkTarget ?? ""; } catch (Exception) { return ""; } });
    }
    /// <summary>xprop of the window in front -> name, path, exe. The name is the class ("firefox" -> "Firefox"); the desktop and docks are the desktop</summary>
    public static string[] XFront(string w, Func<int, string> exeOf)
    {
        if (w.Contains("_NET_WM_WINDOW_TYPE_DESKTOP") || w.Contains("_NET_WM_WINDOW_TYPE_DOCK")) return new[] { "", "", "" };
        string cls = ""; var m = System.Text.RegularExpressions.Regex.Match(w, "WM_CLASS\\(STRING\\) = \"([^\"]*)\", \"([^\"]*)\""); if (m.Success) cls = m.Groups[2].Value.Length > 0 ? m.Groups[2].Value : m.Groups[1].Value;
        var p = System.Text.RegularExpressions.Regex.Match(w, @"_NET_WM_PID\(CARDINAL\) = (\d+)"); string exe = p.Success ? exeOf(int.Parse(p.Groups[1].Value)) : "";
        if (cls == "") cls = Path.GetFileName(exe); if (cls == "") return null;
        string name = cls.Length > 1 && char.IsLower(cls[0]) ? char.ToUpperInvariant(cls[0]) + cls.Substring(1) : cls;
        return new[] { name, exe, (exe != "" ? Path.GetFileName(exe) : cls).ToLowerInvariant() };
    }
    bool told; long beepAt;
    public override void Beep()
    {
        if (Environment.TickCount64 - beepAt < 1400) return; beepAt = Environment.TickCount64;
        if (Lx.Which("canberra-gtk-play") != null) Lx.Spawn("canberra-gtk-play", "-i", "complete");
        else if (File.Exists("/usr/share/sounds/freedesktop/stereo/complete.oga")) Lx.Spawn(Lx.Which("pw-play") != null ? "pw-play" : "paplay", "/usr/share/sounds/freedesktop/stereo/complete.oga");
    }
}
