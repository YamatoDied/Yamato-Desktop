using System;
using System.Collections.Generic;
using System.Threading;

namespace Yamato;

/// <summary>a device with a battery</summary>
sealed class Dev { public string N = "", Icon = Ico.Dot; public int P = -1; public bool Ch; }

/// <summary>What the widgets show. One quiet thread asks the system, and only for the widgets that are on the desktop.</summary>
sealed class Data
{
    public volatile bool Fresh; readonly App app; readonly Sys sys; readonly Thread th; volatile bool needPc, needNow, needBat, needAct, sleep; readonly AutoResetEvent wake = new(false);
    public float Cpu = -1, Gpu = -1, Ram, Disk; public double RamGb, RamAll, DiskGb, DiskAll; public int CpuT, GpuT, HistAt; public readonly float[] CpuH = new float[40], GpuH = new float[40];
    public volatile List<Dev> Bats = new();
    public volatile Wx Wx; public volatile bool WxFail; volatile bool needWx; long wxNext; double ipLat = double.NaN, ipLon; string ipCity = "", wxSig = "";
    public string Title = "", Artist = ""; public bool Playing; public double Len, Pos; public long PosAt; volatile Pix art; uint tex; bool noArt; string artKey = "";

    public Data(App a) { app = a; sys = OperatingSystem.IsWindows() ? new WinSys() : new LinuxSys(); th = new Thread(Work) { IsBackground = true, Name = "data" }; }
    public double PosNow => Playing ? Math.Min(Len > 0 ? Len : 1e9, Pos + (Environment.TickCount64 - PosAt) / 1000.0) : Pos;
    /// <summary>the program in front (its exe file name, small letters; "" = the desktop or unknown): asked every 2 s while a profile switches with a program or a game</summary>
    public volatile string FrontExe = "", FrontName = ""; public volatile bool FrontNeed;
    public void Need(HashSet<string> l)
    {
        bool pc = l.Contains("pc"), now = l.Contains("now"), bat = l.Contains("bat"), wx = l.Contains("wx"), act = l.Contains("act"), s = !app.Views.Exists(v => !v.Covered), wakeUp = pc && !needPc || now && !needNow || bat && !needBat || wx && !needWx || sleep && !s; needPc = pc; needNow = now; needBat = bat; needWx = wx; sleep = s;
        if (needAct && !act) Usage.Pause(); needAct = act;   // counted only while the widget is on the desktop (also while the monitor is covered: that is when the programs are used)
        if (!th.IsAlive && (pc || now || bat || wx || act || FrontNeed)) try { th.Start(); } catch (ThreadStateException) { }
        if (wakeUp) wake.Set();
        sys.Music(app.C.Music && !s && !(app.Battery && app.C.Eco)); TickTimer();
    }
    void Work()
    {
        int n = 0; long actAt = 0, frontAt = 0; sys.Begin();
        while (true)
        {
            try
            {
                if (needAct && Environment.TickCount64 - actAt >= 2900) { actAt = Environment.TickCount64; Activity(); }
                if (FrontNeed && Environment.TickCount64 - frontAt >= 1900) { frontAt = Environment.TickCount64; string[] f = sys.Front(); string e = f == null || f.Length < 3 || f[2] == null ? "" : System.IO.Path.GetFileName(f[2]).ToLowerInvariant(); if (e != "") FrontName = f[0]; FrontExe = e; }
                if (!sleep)
                {
                    if (needPc) { sys.Load(this); HistAt = (HistAt + 1) % CpuH.Length; CpuH[(HistAt + CpuH.Length - 1) % CpuH.Length] = Math.Max(0, Cpu); GpuH[(HistAt + GpuH.Length - 1) % GpuH.Length] = Math.Max(0, Gpu); }
                    if (needNow) { string was = Title + Artist + Playing; sys.Media(this); if (was != Title + Artist + Playing) Fresh = true; }
                    if (needBat && n % 8 == 0) { var l = sys.Batteries(); string Sig(List<Dev> x) { string s = ""; foreach (Dev d in x) s += d.N + d.P + d.Ch; return s; } if (Sig(l) != Sig(Bats)) { Bats = l; Fresh = true; } }
                    if (needWx) Weather();
                    n++;
                }
            }
            catch (Exception e) { if (n++ < 5) Log.Add("data: " + e.Message); }
            wake.WaitOne(sleep ? 5000 : 1000);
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
        Config c = app.C; string sig = c.WLat + "|" + c.WLon + "|" + c.WF; if (sig != wxSig) { wxSig = sig; wxNext = 0; }
        if (Environment.TickCount64 < wxNext) return; wxNext = Environment.TickCount64 + 5 * 60000;
        double lat = c.WLat, lon = c.WLon; string city = c.WCity;
        if (double.IsNaN(lat) || double.IsNaN(lon)) { if (double.IsNaN(ipLat)) (ipLat, ipLon, ipCity) = Yamato.Wx.Locate(); lat = ipLat; lon = ipLon; city = ipCity; }
        if (double.IsNaN(lat)) { WxFail = true; Fresh = true; return; }
        try { Wx = Yamato.Wx.Fetch(lat, lon, city, c.WF); WxFail = false; wxNext = Environment.TickCount64 + 30 * 60000; }
        catch (Exception e) { WxFail = true; Log.Add("weather: " + e.Message); }
        Fresh = true;
    }
    public void Cmd(string c) { ThreadPool.QueueUserWorkItem(_ => { try { sys.Cmd(c); } catch (Exception e) { Log.Add("player: " + e.Message); } Thread.Sleep(250); wake.Set(); }); if (c == "play") { Pos = PosNow; PosAt = Environment.TickCount64; Playing = !Playing; } }
    public void Seek(double s) { Pos = s; PosAt = Environment.TickCount64; seekTo = s; if (seeking) return; seeking = true; ThreadPool.QueueUserWorkItem(_ => { Thread.Sleep(180); seeking = false; try { sys.Seek(seekTo); } catch (Exception) { } }); }
    volatile bool seeking; double seekTo;
    /// <summary>the cover: the data thread puts the picture here, the drawing thread makes the texture</summary>
    public void SetArt(string key, Func<byte[]> get)
    {
        if (key == artKey) return; artKey = key; byte[] b = null; try { b = get(); } catch (Exception) { }
        if (b == null || b.Length < 50) { noArt = true; if (key != "") artKey = "?" + key; } else try { art = Decoder.Bytes(b, 512); } catch (Exception) { noArt = true; }
        Fresh = true;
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
    public void Stop() => sys.Music(false);
}

/// <summary>asks the operating system. Everything but Music, Cmd, Seek and Beep is called from the data thread</summary>
abstract class Sys
{
    public virtual void Begin() { }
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
        Yamato.Music.On = on && sp != null && sp.Live;
        if (on && (t == null || !t.IsAlive)) { sp = new Spectrum(); t = new Thread(() => { while (!sp.Stop) { try { Listen(sp); } catch (Exception e) { Log.Add("sound: " + e.Message); } for (int i = 0; i < 30 && !sp.Stop; i++) Thread.Sleep(100); } }) { IsBackground = true, Name = "sound" }; t.Start(); }
        else if (!on && sp != null) sp.Stop = true;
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
