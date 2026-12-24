using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Yamato;

/// <summary>L3, by hand only (--tube link folder): the real web view, YouTube and capture, without a window on any screen. Needs the internet, so it is not in Build.bat.</summary>
sealed unsafe partial class Win
{
    static void SaveTarget(Target t, string file)
    {
        byte[] px = new byte[t.W * t.H * 4]; GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); fixed (byte* q = px) GL.ReadPixels(0, 0, t.W, t.H, GL.RGBA, GL.UBYTE, q); GL.BindFramebuffer(GL.FRAMEBUFFER, 0); Png.Save(file, px, t.W, t.H, false);
    }
    /// <summary>what the player writes over the video, and when: small pictures at the start, around the end of a round, after a pause and after hiding</summary>
    public int TubeSheet(string link, string file)
    {
        if (!Start(true) || !dx.Start(n => W32.wglGetProcAddress(n))) return 1; Scenes.Init(); Post.Init(); WebHost.DataDir = Path.Combine(Path.GetTempPath(), "yamato-tube-test");
        const int cw = 480, ch = 270, cols = 6, rows = 3; Target sheet = new(), cell = new(); sheet.Fit(cw * cols, ch * rows); sheet.Use(); GL.ClearColor(.4f, 0, .4f, 1); GL.Clear(GL.COLOR_BIT);
        var clock = Stopwatch.StartNew(); var film = new TubeFilm(Tube.IdOf(link), dx, 1920, 1080);
        int taken = 0; void Run(double sec) { double end = clock.Elapsed.TotalSeconds + sec; while (clock.Elapsed.TotalSeconds < end) { if (film.HasNew && film.Take()) taken++; Pump(4); } }
        void Row(int row, params double[] at) { double t0 = clock.Elapsed.TotalSeconds; for (int i = 0; i < at.Length; i++) { Run(Math.Max(0, t0 + at[i] - clock.Elapsed.TotalSeconds)); cell.Fit(cw, ch); cell.Use(); Post.Picture(film.Tex, film.W, film.H, cw, ch, 0, false, 1); GL.BindFramebuffer(GL.READ_FRAMEBUFFER, cell.Fb); GL.BindFramebuffer(GL.DRAW_FRAMEBUFFER, sheet.Fb); GL.BlitFramebuffer(0, 0, cw, ch, i * cw, row * ch, (i + 1) * cw, (row + 1) * ch, GL.COLOR_BIT, (uint)GL.NEAREST); GL.BindFramebuffer(GL.FRAMEBUFFER, 0); } }
        while (!film.Playing && film.Error == null && clock.Elapsed.TotalSeconds < 30) { Pump(5); _ = film.HasNew; } Console.WriteLine($"plays after {clock.Elapsed.TotalSeconds:0.0} s, error {film.Error ?? "none"}"); if (film.Error != null) return 1;
        double c = clock.Elapsed.TotalSeconds; while (film.W == 0 && clock.Elapsed.TotalSeconds < c + 12) Run(.05); Console.WriteLine($"clean picture after {clock.Elapsed.TotalSeconds:0.0} s"); taken = 0; Run(2); Console.WriteLine($"{taken / 2.0:0} frames a second");
        film.Js("p[cur].yt.seekTo(p[cur].yt.getDuration() - 9.5, true)"); Row(0, 1, 2, 3, 4, 5, 6); Row(1, 1, 1.6, 2, 2.4, 3, 4);
        double Cpu() { double s = 0; foreach (Process q in Process.GetProcessesByName("msedgewebview2")) using (q) try { if (q.StartTime > Process.GetCurrentProcess().StartTime) s += q.TotalProcessorTime.TotalSeconds; } catch (Exception) { } return s; }
        double c0 = Cpu(); Run(3); Console.WriteLine($"playing: {(Cpu() - c0) / 3 * 100:0}% of a core in the web view");
        double h = clock.Elapsed.TotalSeconds; while (!film.Held && clock.Elapsed.TotalSeconds < h + 15) { film.Pause(true); Run(.3); } Run(1); c0 = Cpu(); taken = 0; Run(3); Console.WriteLine($"covered: rests after {clock.Elapsed.TotalSeconds - h - 4:0} s, {(Cpu() - c0) / 3 * 100:0}% of a core, {taken} frames");
        film.Pause(false); Row(2, .2, 1, 3, 5, 6, 7); taken = 0; Run(1); Console.WriteLine($"after the pause {taken} frames in a second");
        SaveTarget(sheet, file); film.Dispose(); Pump(100); WebHost.Stop(); return 0;
    }
    /// <summary>L3, by hand (--chat folder): every AI opens in the small window, far outside of the screens, with a clean profile</summary>
    public int ChatProbe(string dir)
    {
        Directory.CreateDirectory(dir); int bad = 0; void Check(bool ok, string what) { Console.WriteLine((ok ? "OK    " : "FAIL  ") + what); if (!ok) bad++; }
        if (!Start(true) || !dx.Start(n => W32.wglGetProcAddress(n))) return 1; WebHost.DataDir = Path.Combine(Path.GetTempPath(), "yamato-chat-test"); var clock = Stopwatch.StartNew(); var show = new Target(); int failed = 0;
        void For(double sec) { double t = clock.Elapsed.TotalSeconds; while (clock.Elapsed.TotalSeconds < t + sec) Pump(20); }
        foreach (Ai.Kind k in Ai.Known)
        {
            WebHost.Chat(-9000, -9000, 1400, 900, 1, k, u => Console.WriteLine("      elsewhere " + u), () => failed++); For(6); WebHost.AskChat(); For(.3); nint w = WebHost.ChatWindow;
            Check(w != 0 && Uri.TryCreate(WebHost.ChatUrl, UriKind.Absolute, out Uri at) && (Ai.Same(at.Host, k.Site) || Ai.SignIn(at.Host)), k.Name + ": " + WebHost.ChatUrl.Split('?')[0]); if (w == 0) continue;
            Capture c = Yamato.Capture.Start(dx, w); if (c == null) continue; WebHost.InChat("document.title = innerWidth + 'x' + innerHeight + ' ' + document.visibilityState + ' text ' + document.body.innerText.length + ' ' + document.body.innerText.slice(0, 60).replace(/\\s+/g, ' ')"); For(.6); WebHost.AskChat(); For(.3); Console.WriteLine("      " + WebHost.ChatTitle); bool got = false; for (int i = 0; i < 80; i++) { Pump(10); if (c.Fresh()) got |= c.Take(show); } if (got) SaveTarget(show, Path.Combine(dir, "chat-" + k.Id + ".png")); c.Free();
        }
        WebHost.Do(() => W32.PostMessageW(WebHost.ChatWindow, 0x10, 0, 0)); For(.4); Check(WebHost.ChatWindow == 0 && failed == 0, "the window closed, no errors");
        WebHost.Stop(); show.Free(); return bad == 0 ? 0 : 1;
    }
    public int TubeProbe(string link, string dir)
    {
        Directory.CreateDirectory(dir); int bad = 0; void Check(bool ok, string what) { Console.WriteLine((ok ? "OK    " : "FAIL  ") + what); if (!ok) bad++; }
        if (!Start(true) || !dx.Start(n => W32.wglGetProcAddress(n))) { Console.WriteLine("FAIL  no graphics"); return 1; }
        string data = Path.Combine(Path.GetTempPath(), "yamato-tube-test"); WebHost.DataDir = data; Console.WriteLine("runtime " + WebHost.Runtime());
        string id = Tube.IdOf(link); Check(id != "", "a link to a video"); var clock = Stopwatch.StartNew(); var film = new TubeFilm(id, dx, 1920, 1080); var show = new Target();
        bool Wait(Func<bool> f, double sec) { double end = clock.Elapsed.TotalSeconds + sec; while (!f()) { if (clock.Elapsed.TotalSeconds > end) return false; Pump(4); film.Pause(false); } return true; }
        int Count(double sec) { int n = 0; double end = clock.Elapsed.TotalSeconds + sec; while (clock.Elapsed.TotalSeconds < end) { if (film.HasNew && film.Take()) n++; Pump(4); } return n; }
        bool first = Wait(() => film.Error != null || film.HasNew && film.Take(), 40);
        Check(first && film.Error == null, $"the first frame after {clock.Elapsed.TotalSeconds:0.0} s {film.W}x{film.H}, error {film.Error ?? "none"}, name: {film.Title}");
        Check(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS")), "programs opened from here do not get the settings of our web view");
        if (film.Error == null && first)
        {
            var t = new Target(); void Shot(string n) { t.Fit(film.W, film.H); GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fb); GL.Viewport(0, 0, t.W, t.H); Post.Picture(film.Tex, film.W, film.H, t.W, t.H, 0, false, 1); SaveTarget(t, Path.Combine(dir, n)); }
            Scenes.Init(); Post.Init(); Shot("tube-1.png");
            using var me = Process.GetCurrentProcess(); TimeSpan cpu = me.TotalProcessorTime; int n = Count(6); me.Refresh();
            Console.WriteLine($"      {n / 6.0:0.0} frames a second, this process {(me.TotalProcessorTime - cpu).TotalSeconds / 6 * 100:0.0}% of a core"); Check(n > 60, "the video moves"); Shot("tube-2.png"); Check(!File.ReadAllBytes(Path.Combine(dir, "tube-1.png")).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(dir, "tube-2.png"))), "two moments of it are two pictures");
            // the sound and the captions, as the player itself tells them
            string Ask() { film.Said = null; film.Js("(() => { const y = p[cur].yt, o = y.getOptions() || []; say('t:' + JSON.stringify({ vol: y.getVolume(), muted: y.isMuted(), captions: o.includes('captions'), track: o.includes('captions') ? (y.getOption('captions', 'track') || {}).languageCode || '' : '' })); })()"); Wait(() => film.Said != null, 5); return film.Said ?? "no answer"; }
            string a = Ask(); Check(a.Contains("\"muted\":true") && a.Contains("\"track\":\"\""), "silent and without captions at the start: " + a);
            film.Sound(1, true, true); Count(6); a = Ask(); Check(a.Contains("\"vol\":1,") && a.Contains("\"muted\":false") && a.Contains("\"captions\":true"), "sound at 1%, captions on: " + a); film.Js("p[cur].yt.seekTo(p[cur].yt.getDuration()*.5, true)"); Count(7); Shot("tube-words-on.png"); film.Js("say('t:list ' + JSON.stringify([(p[cur].yt.getOption('captions', 'tracklist') || []).map(t => t.languageCode), p[cur].yt.getOption('captions', 'track')]))"); Count(1); Console.WriteLine("      " + film.Said);
            film.Sound(0, false, true); Count(4); a = Ask(); Check(a.Contains("\"muted\":true") && a.Contains("\"track\":\"\""), "silent again, captions gone: " + a); film.Js("p[cur].yt.seekTo(p[cur].yt.getDuration()*.5, true)"); Count(7); Shot("tube-words-off.png");
        }
        film.Dispose(); Pump(100);
        // the window for choosing: far outside of the screens, its picture through the same capture
        WebHost.Browse(-9000, -9000, 1400, 900, 1, false, "4k rain window loop", (i, title) => TubePick = (i, title), u => Console.WriteLine("      elsewhere " + u), e => TubeBad = e);
        double t0 = clock.Elapsed.TotalSeconds; while (clock.Elapsed.TotalSeconds < t0 + 9) Pump(20);
        nint wnd = WebHost.BrowseWindow; Check(wnd != 0, "the window for choosing opened"); Capture c = wnd == 0 ? null : Yamato.Capture.Start(dx, wnd);
        if (c != null) { for (int i = 0; i < 200 && !c.Fresh(); i++) Pump(10); if (c.Take(show)) SaveTarget(show, Path.Combine(dir, "browse.png")); c.Free(); }
        WebHost.Do(() => W32.PostMessageW(WebHost.BrowseWindow, 0x10, 0, 0)); Pump(300); Check(WebHost.BrowseWindow == 0, "the window for choosing closed");
        // the whole way: words, then a pasted link in the field, then the button
        void For(double sec) { double t = clock.Elapsed.TotalSeconds; while (clock.Elapsed.TotalSeconds < t + sec) Pump(20); }
        _ = TubePick; WebHost.Browse(-9000, -9000, 1400, 900, 1, true, "", (i, title) => TubePick = (i, title), u => Console.WriteLine("      elsewhere " + u), e => TubeBad = e); For(6);
        WebHost.InBar("document.getElementById('set').click()"); For(.5); Check(TubePick == null && WebHost.BrowseWindow != 0, "without a video the button does nothing");
        WebHost.InBar("const q = document.getElementById('q'); q.value = 'https://youtu.be/" + id + "'; q.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }))"); For(6);
        WebHost.AskUrl(); For(.3); Check(Tube.IdOf(WebHost.TubeUrl) == id, "a link in the field opens the video: " + WebHost.TubeUrl);
        WebHost.InBar("document.getElementById('set').click()"); For(1.5); var pick = TubePick; Check(pick?.id == id && WebHost.BrowseWindow == 0, "the button gives the video and closes the window: " + pick?.title);
        string said = TubeBad; Check(said == null, "no errors: " + (said ?? "none"));
        WebHost.Stop(); show.Free(); return bad == 0 ? 0 : 1;
    }
}
