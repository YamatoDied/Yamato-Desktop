using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Yamato;

/// <summary>a decoded picture: 4 bytes a pixel (red first), the first row is the top one</summary>
sealed class Pix { public byte[] D; public int W, H; }

/// <summary>a film: its thread puts the frames (NV12) here, the drawing takes the newest one</summary>
abstract class Film : IDisposable
{
    protected readonly object Gate = new(); protected byte[] Ready, Spare; public int W, H; public double Fps = 30; public string Error; protected volatile bool Stop; protected Thread T; public volatile bool Pause;
    readonly Stopwatch clock = Stopwatch.StartNew();
    public void Begin() { T = new Thread(() => { try { Work(); } catch (Exception e) { Error = e.Message; } }) { IsBackground = true, Name = "film" }; T.Start(); }
    protected abstract void Work();
    /// <summary>waits until this frame is due. false = stop</summary>
    protected bool Wait(double at) { double d; while (!Stop && ((d = at - clock.Elapsed.TotalSeconds) > .001 || Pause)) { Thread.Sleep(Pause ? 40 : (int)Math.Clamp(d * 1000, 1, 40)); if (Pause) Shift = true; } return !Stop; }
    protected bool Shift; protected double Time => clock.Elapsed.TotalSeconds;
    protected void Put(ref byte[] frame) { lock (Gate) { (Ready, frame) = (frame, Ready ?? Spare); Spare = null; fresh = true; } }
    bool fresh; public bool HasNew { get { lock (Gate) return fresh; } }
    public unsafe bool Take(Action<nint> use) { lock (Gate) { if (!fresh || Ready == null) return false; fresh = false; fixed (byte* p = Ready) use((nint)p); return true; } }
    public virtual void Dispose() { Stop = true; }
}

/// <summary>The user's own wallpaper: a picture or a film.</summary>
sealed unsafe class Picture
{
    public int W, H, Gen; public bool Moving; string path;
    /// <summary>something new to show: a film frame waits, a picture is still loading, or it failed (the scene shown instead moves)</summary>
    public bool Pending => live != null ? W == 0 || Error != null || live.Error != null || live.HasNew : film != null ? film.HasNew || Error != null : Moving || Error != null; Film film;
    LiveFilm live; public Func<string, LiveFilm> OpenTube;   // a YouTube link: the platform plays it
    /// <summary>a film runs: the next frame can come at any moment</summary>
    public bool Playing => Error == null && (film != null && !film.Pause || live != null);
    public string Title => live?.Title ?? "";
    uint img, ty, tuv, prog;
    public uint Tex => live != null ? live.Tex : film != null ? rgb.Tex : img;
    int uC, loadGen; readonly Target rgb = new(); Pix wait; volatile bool busy; public string Error;
    static readonly string[] films = { ".mp4", ".webm", ".mkv", ".mov", ".avi", ".m4v", ".wmv" };
    public static bool IsFilm(string p) => Array.IndexOf(films, Path.GetExtension(p).ToLowerInvariant()) >= 0;

    public bool Loaded => path != null;
    readonly object loadLock = new();
    public void Free()
    {
        lock (loadLock) { loadGen++; wait = null; busy = false; Error = null; }
        film?.Dispose(); film = null; live?.Dispose(); live = null;
        GL.Drop(ref img); GL.Drop(ref ty); GL.Drop(ref tuv); rgb.Free();
        if (prog != 0) { GL.DeleteProgram(prog); prog = 0; }
        path = null; Moving = false; W = H = 0;
    }
    public void Sound(int volume, bool captions, bool english) => live?.Sound(volume, captions, english);
    public void Pause(bool on) { if (film != null) film.Pause = on; live?.Pause(on); }
    public bool Ready(string p)
    {
        if (string.IsNullOrEmpty(p)) return false;
        if (p != path)
        {
            Free(); path = p; Error = null; int myGen = ++loadGen;
            if (Tube.IdOf(p) is string id && id != "") { live = OpenTube?.Invoke(id); if (live == null) Error = "no webview"; else Moving = true; }
            else if (!File.Exists(p)) { Error = "no file"; return false; }
            else if (IsFilm(p)) { film = OperatingSystem.IsWindows() ? new MfFilm(p) : new FfFilm(p); film.Begin(); Moving = true; }
            else
            {
                busy = Moving = true;
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    Pix decoded = null; string error = null;
                    try { decoded = Decoder.File(p, 4096); } catch (Exception e) { error = e.Message; }
                    lock (loadLock)
                    {
                        if (loadGen != myGen) return;
                        wait = decoded; Error = error; busy = false;
                    }
                });
            }
        }
        if (live != null)
        {
            if (live.Error != null && Error == null) { Error = live.Error; Moving = false; Log.Add("video: " + Error); }
            if (Error == null && live.HasNew && live.Take()) { W = live.W; H = live.H; Gen++; }
            return Error == null && W > 0 && live.Tex != 0;
        }
        if (film != null) { if (film.Error != null && Error == null) { Error = film.Error; Moving = false; Log.Add("video: " + Error); } Upload(); return W > 0 && rgb.Tex != 0; }
        if (busy) return false;
        if (wait != null) { img = Load(wait, true); W = wait.W; H = wait.H; wait = null; Moving = false; Gen++; }
        else if (!busy && img == 0) Moving = false;
        return img != 0;
    }
    public static uint Load(Pix p, bool mip = false)
    {
        uint t = GL.Texture(mip ? GL.LINEAR_MIPMAP_LINEAR : GL.LINEAR); GL.PixelStorei(GL.UNPACK_ALIGNMENT, 1);
        fixed (byte* d = p.D) GL.TexImage2D(GL.TEXTURE_2D, 0, (int)GL.RGBA8, p.W, p.H, 0, GL.RGBA, GL.UBYTE, d); if (mip) GL.GenerateMipmap(GL.TEXTURE_2D); return t;
    }
    void Upload()
    {
        if (film.W == 0) return;
        bool got = film.Take(p =>
        {
            int w = film.W, h = film.H; GL.PixelStorei(GL.UNPACK_ALIGNMENT, 1);
            if (ty == 0 || w != W || h != H)
            {
                GL.Drop(ref ty); GL.Drop(ref tuv); ty = GL.Texture(GL.LINEAR); GL.TexImage2D(GL.TEXTURE_2D, 0, (int)GL.R8, w, h, 0, GL.RED, GL.UBYTE, null);
                tuv = GL.Texture(GL.LINEAR); GL.TexImage2D(GL.TEXTURE_2D, 0, (int)GL.RG8, w / 2, h / 2, 0, GL.RG, GL.UBYTE, null); W = w; H = h;
            }
            GL.Bind(0, ty); GL.TexSubImage2D(GL.TEXTURE_2D, 0, 0, 0, w, h, GL.RED, GL.UBYTE, (void*)p); GL.Bind(0, tuv); GL.TexSubImage2D(GL.TEXTURE_2D, 0, 0, 0, w / 2, h / 2, GL.RG, GL.UBYTE, (void*)(p + w * h));
        });
        if (!got) return; Gen++;
        if (prog == 0)
        {
            prog = GL.Program(Scenes.VS, "#version 330 core\nout vec4 o; uniform sampler2D Y, U; uniform vec2 C; void main(){ vec2 u = gl_FragCoord.xy*C; float y = (texture(Y, u).r - .0627)*1.1644; vec2 c = texture(U, u).rg - .5; o = vec4(y + 1.7927*c.y, y - .2132*c.x - .5329*c.y, y + 2.1124*c.x, 1.0); }");
            GL.UseProgram(prog); GL.Uniform1i(GL.Loc(prog, "Y"), 0); GL.Uniform1i(GL.Loc(prog, "U"), 1); uC = GL.Loc(prog, "C");
        }
        rgb.Fit(W, H); rgb.Use(); GL.UseProgram(prog); GL.Uniform2f(uC, 1f / W, 1f / H); GL.Bind(1, tuv); GL.Bind(0, ty); Scenes.FullScreen();
    }
}

/// <summary>Linux (and anywhere ffmpeg is): the frames come through a pipe</summary>
sealed class FfFilm : Film
{
    readonly string path; Process p;
    public FfFilm(string f) { path = f; }
    static string Run(string exe, params string[] a)
    {
        var i = new ProcessStartInfo(exe) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false }; foreach (string s in a) i.ArgumentList.Add(s);
        using var q = Process.Start(i); q.ErrorDataReceived += (_, _) => { }; q.BeginErrorReadLine(); string o = q.StandardOutput.ReadToEnd(); q.WaitForExit(5000); return o.Trim();
    }
    protected override void Work()
    {
        string[] s = Run("ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries", "stream=width,height,r_frame_rate", "-of", "csv=p=0", path).Split(',');
        if (s.Length < 3) { Error = "ffprobe: no video"; return; }
        int w = int.Parse(s[0]), h = int.Parse(s[1]); string[] f = s[2].Trim().Split('/'); double fps = f.Length == 2 && double.Parse(f[1]) > 0 ? double.Parse(f[0]) / double.Parse(f[1]) : 30; fps = Math.Clamp(fps, 5, 60);
        double k = Math.Min(1, Math.Sqrt(2073600.0 / (w * (double)h))); w = (int)(w * k) / 2 * 2; h = (int)(h * k) / 2 * 2;
        var i = new ProcessStartInfo("ffmpeg") { RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, UseShellExecute = false };
        foreach (string a in new[] { "-v", "error", "-nostdin", "-hwaccel", "auto", "-stream_loop", "-1", "-i", path, "-an", "-vf", $"scale={w}:{h},fps={fps.ToString(System.Globalization.CultureInfo.InvariantCulture)}", "-pix_fmt", "nv12", "-f", "rawvideo", "-" }) i.ArgumentList.Add(a);
        p = Process.Start(i); p.ErrorDataReceived += (_, _) => { }; p.BeginErrorReadLine(); using Stream o = p.StandardOutput.BaseStream; byte[] buf = new byte[w * h * 3 / 2]; int n = buf.Length; Spare = new byte[n]; double at = Time; W = w; H = h;
        while (!Stop) { o.ReadExactly(buf, 0, n); if (Shift) { Shift = false; at = Time; } if (!Wait(at)) break; at += 1 / fps; Put(ref buf); buf ??= new byte[n]; }
        try { p.Kill(); } catch (Exception) { }
    }
    public override void Dispose() { base.Dispose(); try { p?.Kill(); } catch (Exception) { } }
}
