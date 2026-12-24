using System;
using System.Collections.Generic;
using System.Threading;

namespace Yamato;

/// <summary>Профіль процесу для розширеного моніторингу ПК.</summary>
sealed class ProcStat { public int Pid; public string Name = ""; public float CpuPct; public float RamMb; }
/// <summary>Логічний диск для розширеного моніторингу ПК.</summary>
sealed class DriveStat { public string Root = "", Label = ""; public float UsedGb, TotalGb; public int Pct => TotalGb > 0 ? (int)MathF.Round(UsedGb / TotalGb * 100) : 0; }

/// <summary>a device with a battery</summary>
sealed class Dev { public string N = "", Icon = Ico.Dot; public int P = -1; public bool Ch; }

/// <summary>What the widgets show. One quiet thread asks the system, and only for the widgets that are on the desktop.</summary>
sealed class Data
{
    public volatile bool Fresh; readonly App app; readonly Sys sys; readonly Thread th; volatile bool needPc, needNow, needBat, needAct, sleep, stopping, paused; readonly AutoResetEvent wake = new(false);
    public bool IsPaused => paused;
    public float Cpu = -1, Gpu = -1, Ram, Disk; public double RamGb, RamAll, DiskGb, DiskAll; public int CpuT, GpuT, HistAt;
    public readonly float[] CpuH = new float[60], GpuH = new float[60], RamH = new float[60], DiskH = new float[60], NetDownH = new float[60], NetUpH = new float[60];
    public string CpuName = "", GpuName = "";
    public int CpuMhz, CpuMaxMhz, CoreCount; public volatile float[] CoreLoad = Array.Empty<float>();
    public float Gpu3d = -1, GpuVideo = -1, GpuCopy = -1;
    public double VramGb, VramAll, SharedGpuGb, RamAvailGb, RamCommitGb, RamCommitAll;
    public float DiskBusy = -1, DiskReadMBs, DiskWriteMBs, NetDownMBs, NetUpMBs;
    public int ProcCount, ThreadCount; public long UptimeSec;
    public volatile List<DriveStat> Drives = new();
    public volatile List<ProcStat> TopCpu = new(), TopRam = new();
    public volatile bool PcDetailNeed;
    public volatile List<Dev> Bats = new();
    public volatile Wx Wx; public volatile bool WxFail; long wxUpdated; public DateTime WxUpdated { get { long t = Volatile.Read(ref wxUpdated); return t == 0 ? default : new DateTime(t); } } volatile bool needWx; long wxNext; double ipLat = double.NaN, ipLon; string ipCity = "", wxSig = "";
    public string Title = "", Artist = "", Source = ""; public bool Playing; public volatile uint ArtA, ArtB;   // Source: the program that plays (its app id); ArtA / ArtB: the colours of the cover (0 = none)
    public double Len, Pos; public long PosAt; volatile Pix art; uint tex; bool noArt; string artKey = "";

    public Data(App a) { app = a; sys = OperatingSystem.IsWindows() ? new WinSys() : new LinuxSys(); th = new Thread(Work) { IsBackground = true, Name = "data" }; }
    public double PosNow => Playing ? Math.Min(Len > 0 ? Len : 1e9, Pos + (Environment.TickCount64 - PosAt) / 1000.0) : Pos;
    /// <summary>the program in front (its exe file name, small letters; "" = the desktop or unknown): asked every 2 s while a profile switches with a program or a game</summary>
    public volatile string FrontExe = "", FrontName = ""; public volatile bool FrontNeed;
    long lastReading;
    volatile bool panelSensors;
    public volatile bool MediaRule;
    public bool SensorsCurrent => app.NoSave || Environment.TickCount64 - System.Threading.Interlocked.Read(ref lastReading) < 3500 && lastReading != 0;
    public void Need(HashSet<string> l)
    {
        panelSensors = app.Desk?.Shell.IsQuickOpen == true;
        bool pc = l.Contains("pc"), now = l.Contains("now"), bat = l.Contains("bat"), wx = l.Contains("wx"), act = app.C.TrackActivity && l.Contains("act"), s = !panelSensors && !app.Views.Exists(v => !v.Covered), wakeUp = pc && !needPc || now && !needNow || bat && !needBat || wx && !needWx || sleep && !s; needPc = pc; needNow = now; needBat = bat; needWx = wx; sleep = s;
        if (needAct && !act) Usage.Pause(); needAct = act;   // counted only while the widget is on the desktop (also while the monitor is covered: that is when the programs are used)
        if (!th.IsAlive && (pc || now || bat || wx || act || FrontNeed)) try { th.Start(); } catch (ThreadStateException) { }
        if (wakeUp) wake.Set();
        sys.Music(!app.Saver.Lite && (app.C.WallMusic || app.C.VizStyle > 0 || app.Views.Exists(v => Scenes.Find(app.SceneOf(v)).Key is "dots" or "eq")) && !s && !(app.Battery && app.C.Eco));   // it listens only when something uses the sound: the spectrum, a visualizer scene, or the wish that wallpapers move
        TickTimer();
    }
    public void SetPaused(bool p) { if (paused == p) return; paused = p; if (p) sys.Music(false); else wake.Set(); }
    void Work()
    {
        int n = 0, errs = 0; long actAt = 0, frontAt = 0; sys.Begin();
        while (!stopping)
        {
            if (paused) { wake.WaitOne(2000); continue; }
            try
            {
                if (needAct && app.C.TrackActivity && Environment.TickCount64 - actAt >= 2900) { actAt = Environment.TickCount64; Activity(); }
                if (FrontNeed && Environment.TickCount64 - frontAt >= 1900) { frontAt = Environment.TickCount64; string[] f = sys.Front(); string e = f == null || f.Length < 3 || f[2] == null ? "" : System.IO.Path.GetFileName(f[2]).ToLowerInvariant(); if (e != "") FrontName = f[0]; FrontExe = e; }
                if (needNow && (!sleep || MediaRule)) { string was = Title + Artist + Playing; sys.Media(this); if (was != Title + Artist + Playing) Fresh = true; }
                if (!sleep)
                {
                    if (needPc)
                    {
                        sys.Load(this);
                        System.Threading.Interlocked.Exchange(ref lastReading, Environment.TickCount64);
                        int hIdx = HistAt;
                        CpuH[hIdx] = Math.Max(0, Cpu);
                        GpuH[hIdx] = Math.Max(0, Gpu);
                        RamH[hIdx] = Math.Clamp(Ram, 0, 1);
                        DiskH[hIdx] = Math.Clamp(DiskBusy >= 0 ? DiskBusy : Disk, 0, 1);
                        NetDownH[hIdx] = Math.Max(0, NetDownMBs);
                        NetUpH[hIdx] = Math.Max(0, NetUpMBs);
                        HistAt = (hIdx + 1) % CpuH.Length;
                        if (PcDetailNeed || panelSensors) Fresh = true;
                    }
                    if (needBat && n % 8 == 0) { var l = sys.Batteries(); string Sig(List<Dev> x) { string s = ""; foreach (Dev d in x) s += d.N + d.P + d.Ch; return s; } if (Sig(l) != Sig(Bats)) { Bats = l; Fresh = true; } }
                    if (needWx) Weather();
                    n++;
                }
                errs = 0;
            }
            catch (Exception e) { if (errs++ < 8) Log.Add("data: " + e.Message); }
            wake.WaitOne(stopping ? 0 : errs > 3 ? 5000 : sleep ? (MediaRule || FrontNeed ? 2000 : 5000) : 1000);
        }
    }
    /// <summary>the program in front, unless nobody is here: no key or mouse for 3 minutes (for 3 hours while the screen is kept on and something plays: a film)</summary>
    void Activity()
    {
        int idle = sys.Idle(); string[] f = idle < Usage.AWAY || idle < Usage.FILM && Playing && sys.ScreenHeld() ? sys.Front() : null; Usage.Tick(f);
    }
    /// <summary>the weather every 30 minutes (after a failure again in 5), at once when the place or the unit changes. Only while the widget is on the desktop</summary>
    void Weather()
    {
        Config c = app.C; string sig = c.WLat + "|" + c.WLon + "|" + c.WF + "|" + c.IpGeoConsent; if (sig != wxSig) { wxSig = sig; wxNext = 0; }
        if (Environment.TickCount64 < wxNext) return; wxNext = Environment.TickCount64 + 5 * 60000;
        double lat = c.WLat, lon = c.WLon; string city = c.WCity;
        if (double.IsNaN(lat) || double.IsNaN(lon))
        {
            if (!c.IpGeoConsent) { Wx = null; WxFail = false; Fresh = true; return; }
            if (double.IsNaN(ipLat)) (ipLat, ipLon, ipCity) = Yamato.Wx.Locate();
            lat = ipLat; lon = ipLon; city = ipCity;
        }
        if (double.IsNaN(lat)) { WxFail = true; Fresh = true; return; }
        try { Wx = Yamato.Wx.Fetch(lat, lon, city, c.WF); WxFail = false; Volatile.Write(ref wxUpdated, DateTime.Now.Ticks); wxNext = Environment.TickCount64 + 30 * 60000; }
        catch (Exception e) { WxFail = true; Log.Add("weather: " + e.Message); }
        Fresh = true;
    }
    /// <summary>the weather failed: the user asks again now</summary>
    public void WxAgain() { WxFail = false; wxNext = 0; Fresh = true; wake.Set(); }
    public void Cmd(string c) { ThreadPool.QueueUserWorkItem(_ => { try { sys.Cmd(c); } catch (Exception e) { Log.Add("player: " + e.Message); } Thread.Sleep(250); wake.Set(); }); if (c == "play") { Pos = PosNow; PosAt = Environment.TickCount64; Playing = !Playing; } }
    public void Seek(double s) { Pos = s; PosAt = Environment.TickCount64; seekTo = s; if (seeking) return; seeking = true; ThreadPool.QueueUserWorkItem(_ => { Thread.Sleep(180); seeking = false; try { sys.Seek(seekTo); } catch (Exception err) { Log.Once("music: seek", err); } }); }
    volatile bool seeking; double seekTo;
    /// <summary>the cover: the data thread puts the picture here, the drawing thread makes the texture</summary>
    public void SetArt(string key, Func<byte[]> get)
    {
        if (key == artKey || "?" + key == artKey) return;
        artKey = key; byte[] b = null; try { b = get(); } catch (Exception err) { Log.Once("music: cover art", err); }
        if (b == null || b.Length < 50) { noArt = true; ArtA = ArtB = 0; if (key != "") artKey = "?" + key; }
        else
        {
            try { Pix p = Decoder.Bytes(b, 512); (ArtA, ArtB) = Tones(p); art = p; }
            catch (Exception) { noArt = true; ArtA = ArtB = 0; if (key != "") artKey = "?" + key; }
        }
        Fresh = true;
    }
    /// <summary>the colours of a cover: the strongest colour it has (hue buckets weighted by colour and light) and a deep one for the shade.
    /// A grey cover gives a calm grey-blue, never mud</summary>
    public static (uint a, uint b) Tones(Pix p)
    {
        if (p == null || p.W < 2 || p.H < 2) return (0, 0);
        var w = new float[24]; var r = new float[24]; var g = new float[24]; var bl = new float[24]; float lum = 0; int n = 0, step = Math.Max(1, p.W * p.H / 4096);
        for (int i = 0; i < p.W * p.H; i += step)
        {
            int o = i * 4; if (p.D[o + 3] < 128) continue; float R = p.D[o] / 255f, G = p.D[o + 1] / 255f, B = p.D[o + 2] / 255f, mx = MathF.Max(R, MathF.Max(G, B)), mn = MathF.Min(R, MathF.Min(G, B)), s = mx <= 0 ? 0 : (mx - mn) / mx; lum += .2126f * R + .7152f * G + .0722f * B; n++;
            if (s < .18f || mx < .16f) continue;
            float h = mx == R ? (G - B) / (mx - mn) : mx == G ? 2 + (B - R) / (mx - mn) : 4 + (R - G) / (mx - mn); h = (h / 6 + 1) % 1; int k = (int)(h * 24) % 24; float wt = s * s * MathF.Min(1, mx * 1.4f);
            w[k] += wt; r[k] += R * wt; g[k] += G * wt; bl[k] += B * wt;
        }
        if (n == 0) return (0, 0);
        int best = 0; float bw = 0; for (int k = 0; k < 24; k++) { float v = w[(k + 23) % 24] * .5f + w[k] + w[(k + 1) % 24] * .5f; if (v > bw) { bw = v; best = k; } }
        if (bw < n * .02f) return (0xFF8A98B8, 0xFF2A3040);   // almost no colour on it
        float sw = 0, sr = 0, sg = 0, sb = 0; foreach (int k in new[] { (best + 23) % 24, best, (best + 1) % 24 }) { sw += w[k]; sr += r[k]; sg += g[k]; sb += bl[k]; }
        uint c = 0xFF000000 | (uint)(sr / sw * 255) << 16 | (uint)(sg / sw * 255) << 8 | (uint)(sb / sw * 255);
        float l = Col.Lum(c); if (l > .62f) c = Col.Mix(c, 0xFF000000, (l - .62f) * 1.2f); else if (l < .22f) c = Col.Mix(c, Col.White, (.22f - l) * 1.2f);   // light enough to glow, dark enough for white text
        return (c, Col.Mix(c, 0xFF06070C, .72f));
    }
    public uint Art() { if (noArt) { GL.Drop(ref tex); noArt = false; } Pix p = art; if (p != null) { art = null; GL.Drop(ref tex); tex = Picture.Load(p, true); } return tex; }

    /* the timer */
    public double TimerAll = 300, timerRest = 300; long timerEnd; public bool TimerOn => timerEnd != 0; public bool TimerRing; long ringAt;
    public double TimerLeft => timerEnd != 0 ? Math.Max(0, (timerEnd - Environment.TickCount64) / 1000.0) : timerRest;
    public void TimerSet(double s) { TimerAll = timerRest = s; timerEnd = 0; TimerRing = false; }
    public void TimerReset() { timerRest = TimerAll; timerEnd = 0; TimerRing = false; }
    public void TimerGo() { if (TimerRing) { TimerReset(); return; } if (timerEnd != 0) { timerRest = TimerLeft; timerEnd = 0; } else timerEnd = Environment.TickCount64 + (long)(timerRest * 1000); }
    void TickTimer()
    {
        if (timerEnd != 0 && TimerLeft <= 0) { timerEnd = 0; timerRest = TimerAll; TimerRing = true; ringAt = Environment.TickCount64; Fresh = true; }
        if (TimerRing && Environment.TickCount64 - ringAt < 8000) sys.Beep();
    }
    public void Stop() { stopping = true; sys.Music(false); wake.Set(); try { if (th.IsAlive) th.Join(600); } catch (Exception) { } sys.Dispose(); }
}

/// <summary>asks the operating system. Everything but Music, Cmd, Seek and Beep is called from the data thread</summary>
abstract class Sys
{
    public virtual void Begin() { }
    public virtual void Dispose() { }
    public abstract void Load(Data d);
    public abstract void Media(Data d);
    public abstract void Cmd(string c);
    public abstract void Seek(double s);
    public abstract List<Dev> Batteries();
    public virtual void Beep() { }
    public virtual string[] Front() => null;          // the program in front: name, path, exe ("" = the desktop); null = cannot tell or the screen is locked
    public virtual int Idle() => 0;                   // seconds without a key or the mouse
    public virtual bool ScreenHeld() => false;        // a program keeps the screen on (a film)
    protected abstract void Listen(Spectrum s);       // records what is played until s.Stop
    Spectrum sp; Thread t;
    public long HeardAgo => sp == null || sp.Heard == 0 ? long.MaxValue : Environment.TickCount64 - sp.Heard;   // ms since the last sound (tests)
    public void Music(bool on)
    {
        Spectrum cur = sp;
        Yamato.Music.On = on && cur != null && cur.Live;
        if (on && (t == null || !t.IsAlive)) { Spectrum ns = new(); sp = ns; t = new Thread(() => { while (!ns.Stop) { try { Listen(ns); } catch (Exception e) { Log.Add("sound: " + e.Message); } for (int i = 0; i < 30 && !ns.Stop; i++) Thread.Sleep(100); } }) { IsBackground = true, Name = "sound" }; t.Start(); }
        else if (!on && cur != null) cur.Stop = true;
    }
}

/// <summary>turns the sound into 16 bars (low notes first), each measured against the loudest of the last seconds, so quiet music moves too</summary>
sealed class Spectrum
{
    const int N = 2048; public volatile bool Stop, Live; readonly float[] ring = new float[N], re = new float[N], im = new float[N], win = new float[N]; int at, fresh; float top = .02f; public int Rate = 48000; public long Heard;
    public Spectrum() { for (int i = 0; i < N; i++) win[i] = .5f - .5f * MathF.Cos(MathF.Tau * i / N); }
    public void Push(float v) { ring[at] = v; at = (at + 1) % N; if (v != 0) Heard = Environment.TickCount64; if (++fresh >= Rate / 60) { fresh = 0; Step(); } }
    void Step()
    {
        Live = Environment.TickCount64 - Heard < 400; if (!Live) { Array.Clear(Yamato.Music.To); return; }
        for (int i = 0; i < N; i++) { re[i] = ring[(at + i) % N] * win[i]; im[i] = 0; }
        Fft(re, im); float mx = 0; Span<float> b = stackalloc float[16];
        for (int k = 0; k < 16; k++)
        {
            float f0 = 40 * MathF.Pow(350, k / 16f), f1 = 40 * MathF.Pow(350, (k + 1) / 16f); int a = Math.Max(1, (int)(f0 * N / Rate)), z = Math.Min(N / 2 - 1, Math.Max(a, (int)(f1 * N / Rate))); float m = 0;
            for (int i = a; i <= z; i++) m = MathF.Max(m, MathF.Sqrt(re[i] * re[i] + im[i] * im[i])); b[k] = m * 4 / N * (1 + k * .22f); mx = MathF.Max(mx, b[k]);
        }
        top = MathF.Max(.004f, MathF.Max(mx, top * .997f)); for (int k = 0; k < 16; k++) Yamato.Music.To[k] = MathF.Pow(MathF.Min(1, b[k] / top), .7f);
    }
    public static void Fft(float[] re, float[] im)
    {
        int n = re.Length; for (int i = 1, j = 0; i < n; i++) { int bit = n >> 1; for (; (j & bit) != 0; bit >>= 1) j ^= bit; j ^= bit; if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); } }
        for (int len = 2; len <= n; len <<= 1)
        {
            float a = -MathF.Tau / len, wr = MathF.Cos(a), wi = MathF.Sin(a);
            for (int i = 0; i < n; i += len) { float cr = 1, ci = 0; for (int k = 0; k < len / 2; k++) { int p = i + k, q = p + len / 2; float tr = re[q] * cr - im[q] * ci, ti = re[q] * ci + im[q] * cr; re[q] = re[p] - tr; im[q] = im[p] - ti; re[p] += tr; im[p] += ti; float t = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = t; } }
        }
    }
}
