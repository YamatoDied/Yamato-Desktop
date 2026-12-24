using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Yamato;

/// <summary>The picture of one window as a texture (Windows.Graphics.Capture), without a copy through the memory of the processor. All calls come from the drawing thread.</summary>
[SupportedOSPlatform("windows")]
sealed unsafe class Capture
{
    [DllImport("combase.dll", CharSet = CharSet.Unicode)] static extern int WindowsCreateString(string s, int n, nint* h);
    [DllImport("combase.dll")] static extern int WindowsDeleteString(nint h);
    [DllImport("combase.dll")] static extern int RoGetActivationFactory(nint name, Guid* iid, nint* f);
    [DllImport("d3d11.dll")] static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgi, nint* dev);

    readonly Dx dx; readonly int gen; nint item, pool, session, frame; Dx.Shared share; public int W, H;
    Capture(Dx d) { dx = d; gen = d.Gen; }
    /// <summary>the Direct3D device it was made with is still the one in use</summary>
    public bool Alive => dx.Ok && dx.Gen == gen && !dx.DeviceLost;

    static nint Factory(string cls, string iid)
    {
        nint s, f = 0; if (WindowsCreateString(cls, cls.Length, &s) < 0) return 0; Guid g = new(iid); int hr = RoGetActivationFactory(s, &g, &f); WindowsDeleteString(s); return hr < 0 ? 0 : f;
    }
    static void Shut(ref nint o) { if (o == 0) return; nint c = Com.Query(o, "30D5A829-7FA4-4026-83BB-D75BAE4EA99E"); if (c != 0) { ((delegate* unmanaged<nint, int>)Com.Fn(c, 6))(c); Com.Free(ref c); } Com.Free(ref o); }

    public static Capture Start(Dx dx, nint wnd)
    {
        if (!dx.Ok) return null; var c = new Capture(dx); string step = "item"; int hr = 0; nint fi = 0, fp = 0, dxgi = 0, insp = 0, dev = 0;
        try
        {
            fi = Factory("Windows.Graphics.Capture.GraphicsCaptureItem", "3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"); if (fi == 0) return null;
            Guid gi = new("79c3f95b-31f7-4ec2-a464-632ef5d30760"); nint it = 0; hr = ((delegate* unmanaged<nint, nint, Guid*, nint*, int>)Com.Fn(fi, 3))(fi, wnd, &gi, &it); if (hr < 0) return null; c.item = it;
            long size = 0; step = "size"; hr = ((delegate* unmanaged<nint, long*, int>)Com.Fn(it, 7))(it, &size); if (hr < 0) return null; c.W = (int)size; c.H = (int)(size >> 32); if (c.W < 8 || c.H < 8) return null;
            step = "device"; dxgi = Com.Query(dx.Dev, "54ec77fa-1377-44e6-8c32-88fd5f44c84c"); if (dxgi == 0) return null; hr = CreateDirect3D11DeviceFromDXGIDevice(dxgi, &insp); if (hr < 0) return null;
            dev = Com.Query(insp, "A37624AB-8D5F-4650-9D3E-9EAE3D9BC670"); if (dev == 0) return null; dx.Shareable();
            step = "pool"; fp = Factory("Windows.Graphics.Capture.Direct3D11CaptureFramePool", "589b103f-6bbc-5df5-a991-02e28b3b66d5"); if (fp == 0) return null;
            nint p = 0; hr = ((delegate* unmanaged<nint, nint, int, int, long, nint*, int>)Com.Fn(fp, 6))(fp, dev, 87, 2, size, &p); if (hr < 0) return null; c.pool = p;
            step = "session"; nint s = 0; hr = ((delegate* unmanaged<nint, nint, nint*, int>)Com.Fn(p, 10))(p, it, &s); if (hr < 0) return null; c.session = s;
            nint s2 = Com.Query(s, "2c39ae40-7d2e-5044-804e-8b6799d4cf9e"); if (s2 != 0) { ((delegate* unmanaged<nint, byte, int>)Com.Fn(s2, 7))(s2, 0); Com.Free(ref s2); }   // no mouse pointer
            nint s3 = Com.Query(s, "f2cdd966-22ae-5ea1-9596-3a289344c3be"); if (s3 != 0) { ((delegate* unmanaged<nint, byte, int>)Com.Fn(s3, 7))(s3, 0); Com.Free(ref s3); }   // no yellow frame
            step = "start"; hr = ((delegate* unmanaged<nint, int>)Com.Fn(s, 6))(s); if (hr < 0) return null;
            c.share = dx.Share(c.W, c.H); step = "texture"; if (c.share == null) return null;
            step = ""; return c;
        }
        finally { Com.Free(ref dev); Com.Free(ref insp); Com.Free(ref dxgi); Com.Free(ref fp); Com.Free(ref fi); if (step != "") { Log.Add($"window picture: no {step} 0x{hr:X8}"); c.Free(); } }
    }
    /// <summary>is there a frame newer than the last one taken. Frames in between are dropped</summary>
    public bool Fresh()
    {
        if (pool == 0 || !Alive) return false;
        for (int i = 0; i < 4; i++)
        {
            nint f = 0; if (((delegate* unmanaged<nint, nint*, int>)Com.Fn(pool, 7))(pool, &f) < 0 || f == 0) break;
            Shut(ref frame); frame = f;
        }
        return frame != 0;
    }
    /// <summary>the newest frame goes to the picture</summary>
    public bool Take(Target to)
    {
        if (frame == 0 || !Alive) return false; nint surf = 0, acc = 0, tex = 0; bool ok = false;
        ((delegate* unmanaged<nint, nint*, int>)Com.Fn(frame, 6))(frame, &surf); if (surf != 0) acc = Com.Query(surf, "A9B3D012-3DF2-4EE3-B8D1-8695F457D3C1");
        if (acc != 0) { Guid t = new("6f15aaf2-d208-4e89-9ab4-489535d34f9c"); ((delegate* unmanaged<nint, Guid*, nint*, int>)Com.Fn(acc, 3))(acc, &t, &tex); }
        if (tex != 0) ok = dx.Take(share, tex, to);
        Com.Free(ref tex); Com.Free(ref acc); Com.Free(ref surf); Shut(ref frame); return ok;
    }
    public void Free() { Shut(ref frame); Shut(ref session); Shut(ref pool); Com.Free(ref item); if (share != null) { dx.Free(share); share = null; } }
}

/// <summary>A YouTube video as the wallpaper: the official player in a window outside of every screen, its picture goes to OpenGL.</summary>
[SupportedOSPlatform("windows")]
sealed class TubeFilm : LiveFilm
{
    readonly string id; readonly Dx dx; readonly int ww, wh; readonly Target rgb = new(); Capture cap;
    volatile bool closed, playing, clean; bool held; int fails; double coverAt, retryAt, bornAt, capAt; volatile bool offline, stopped;   // clean: the player does not write its name over the video now
    // the web thread only
    nint wnd; WebHost.Page page; volatile nint shown;

    static double Now => Environment.TickCount64 / 1000.0;
    public TubeFilm(string video, Dx d, int w, int h) { id = video; dx = d; ww = w; wh = h; Open(); }

    void Open()
    {
        bornAt = Now; playing = clean = offline = stopped = held = false; coverAt = retryAt = 0;
        if (!dx.Ok) { Error = "no capture"; return; }
        WebHost.Do(() =>
        {
            if (closed) return;
            // tool window, never active: not in the taskbar, not in Alt+Tab. Far away, so no new monitor can reach it
            nint w = wnd = WebHost.Window(0x08000080, 0x80000000, "Yamato video", -20000, -20000, ww, wh, (m, a, b) => m == 0x14 ? 1 : m == 0x10 ? 0 : null);
            if (w == 0) { Error = "no webview"; return; }
            W32.ShowWindow(w, 8);
            WebHost.Page.Make(w, p =>
            {
                if (closed || wnd != w) { p.Close(); return; }
                page = p; p.Failed = () => stopped = true;
                p.Message = s =>
                {
                    if (s.StartsWith("play:", StringComparison.Ordinal)) { string t = Tube.Clean(s[5..]); if (t != "") Title = t; playing = true; p.Run(SoundJs()); }
                    else if (s.StartsWith("err:", StringComparison.Ordinal)) Error = Tube.FromPlayer(s[4..]);
                    else if (s is "show" or "cover") clean = s == "show";
                    else if (s == "net") offline = true; else if (s.StartsWith("t:", StringComparison.Ordinal)) Said = s;
                };
                p.Bounds(0, 0, ww, wh); p.Go("https://" + WebHost.Host + "/player.html#" + id); shown = w;
            }, e => { if (e == "stopped") stopped = true; else Error = e; });
        });
    }
    void CloseWindow() => WebHost.Do(() => { page?.Close(); page = null; shown = 0; WebHost.Drop(ref wnd); });

    public override uint Tex => rgb.Tex;
    public override bool HasNew
    {
        get
        {
            if (Error != null || !playing) return false;
            if (cap != null && !cap.Alive) { cap.Free(); cap = null; }
            if (cap == null && shown != 0 && dx.Ok && !dx.DeviceLost && Now > capAt)
            {
                cap = Capture.Start(dx, shown); if (cap != null) fails = 0; else { capAt = Now + 1; if (++fails >= 5) { Error = "no capture"; return false; } }   // a driver that starts again needs a moment
            }
            return cap != null && cap.Fresh() && clean;   // meanwhile the last clean frame stays
        }
    }
    public override bool Take()
    {
        if (cap == null || !cap.Take(rgb)) return false; W = cap.W; H = cap.H; return true;
    }
    public override void Pause(bool on)
    {
        // A window over the desktop for a moment changes nothing. Later the player stops, and the browser rests (it takes no processor time then)
        if (on) { if (coverAt == 0) coverAt = Now; if (!held && Now - coverAt > 12) { held = true; clean = false; WebHost.Do(() => { page?.Run("hold(true)"); page?.Visible(false); }); } }
        else { coverAt = 0; if (held) { held = false; bornAt = Now; WebHost.Do(() => { page?.Visible(true); page?.Run("hold(false)"); }); } }
        if (on || Error != null) return;
        // No network yet (the program starts before the Wi-Fi), a stopped browser, a page that never answers: it tries again, less and less often
        if ((offline || stopped || !playing && Now - bornAt > 45) && retryAt == 0) { retryAt = Now + (stopped ? 3 : Math.Min(120, 8 << Math.Min(4, tries++))); }
        if (retryAt > 0 && Now > retryAt) { Log.Add("web: the video starts again"); cap?.Free(); cap = null; CloseWindow(); Open(); }
    }
    int tries; volatile int vol; volatile bool words, en;
    string SoundJs() => $"sound({vol},{(words ? "true" : "false")},'{(en ? "en" : "uk")}')";
    public override void Sound(int volume, bool captions, bool english)
    {
        if (volume == vol && captions == words && english == en) return; vol = volume; words = captions; en = english;
        WebHost.Do(() => { if (playing) page?.Run(SoundJs()); });   // before it plays the player is not there yet: it gets these when it starts
    }
    internal void Js(string s) => WebHost.Do(() => page?.Run(s));   // tests
    internal volatile string Said;                                      // tests: what the page answered
    internal bool Playing => playing;
    internal bool Held => held;
    public override void Dispose() { closed = true; cap?.Free(); cap = null; rgb.Free(); CloseWindow(); }
}

sealed unsafe partial class Win
{
    string webPath = ""; long webAt;
    public override bool TubeOk
    {
        get
        {   // it can be installed while the program runs: look again every 3 seconds
            if (TestDirectory != null) return false; if (webPath != "" || webAt != 0 && Environment.TickCount64 - webAt < 3000) return webPath != "";
            webAt = Environment.TickCount64; webPath = WebHost.Runtime(); return webPath != "";
        }
    }
    public override LiveFilm OpenTube(string id)
    {
        WebHost.DataDir = DataDir; int w = 1920; foreach (View v in Monitors()) w = Math.Max(w, Math.Min(2560, v.W)); return new TubeFilm(id, dx, w, w * 9 / 16);
    }
    public override void Chat(bool en, Ai.Kind ai)
    {
        if (TestDirectory != null) return; if (WebHost.Runtime() == "") { OpenUrl(ai.Url); return; }
        W32.GetCursorPos(out W32.POINT p); View v = At(p.X, p.Y) ?? (live.Count > 0 ? live[0] : null); var (x, y, w, h) = v != null ? Work(v) : (0, 0, 1280, 720);
        WebHost.DataDir = DataDir; WebHost.Chat(x, y, w, h, v?.Scale ?? 1, ai, u => OpenUrl(u), () => OpenUrl(ai.Url));
    }
    public override void BrowseTube(View near, bool en, string query)
    {
        WebHost.DataDir = DataDir; var (x, y, w, h) = near != null ? Work(near) : (0, 0, 1280, 720);
        WebHost.Browse(x, y, w, h, near?.Scale ?? 1, en, query, (id, title) => TubePick = (id, title), u => OpenUrl(u), e => TubeBad = e);
    }
}
