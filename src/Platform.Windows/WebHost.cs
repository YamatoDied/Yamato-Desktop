using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using Microsoft.Win32;

namespace Yamato;

/// <summary>
/// The web view of Windows (Microsoft Edge WebView2, part of Windows 11; Windows 10 mostly has it too), used for YouTube and the AI chats only: nothing of it is loaded until one is opened.
/// Its objects live on their own thread with a message loop. No library is shipped: the runtime itself is asked, by function numbers as everywhere else here (Com).
/// </summary>
[SupportedOSPlatform("windows")]
static unsafe class WebHost
{
    [DllImport("ole32.dll")] static extern int OleInitialize(nint r);
    [StructLayout(LayoutKind.Sequential)] struct MINMAX { public W32.POINT Res, MaxSize, MaxPos, MinTrack, MaxTrack; }
    public const string Host = "yamato.example";   // our own two pages; .example never exists on the internet
    const uint WORK = 0x8000 + 21;

    /* ------------------------------------------------ the thread ------------------------------------------------ */
    static readonly object gate = new(); static Thread thread; static nint box; static readonly ConcurrentQueue<Action> todo = new(); static readonly W32.WndProc proc = Proc; static readonly Dictionary<nint, Func<uint, nint, nint, nint?>> wnds = new();
    static readonly ManualResetEventSlim ready = new();
    /// <summary>runs it on the web thread (starts the thread the first time)</summary>
    public static void Do(Action a)
    {
        lock (gate)
            if (thread == null) { thread = new Thread(Loop) { IsBackground = true, Name = "web" }; thread.SetApartmentState(ApartmentState.STA); thread.Start(); }
        todo.Enqueue(a); if (ready.IsSet) W32.PostMessageW(box, WORK, 0, 0);
    }
    static void Loop()
    {
        OleInitialize(0); nint inst = W32.GetModuleHandleW(null);
        fixed (char* n = "YamatoWebWnd") { var c = new W32.WNDCLASS { Proc = Marshal.GetFunctionPointerForDelegate(proc), Inst = inst, Icon = W32.LoadIconW(inst, 32512), Cursor = W32.LoadCursorW(0, 32512), Name = n }; W32.RegisterClassW(ref c); }
        box = W32.CreateWindowExW(0, "YamatoWebWnd", "", 0, 0, 0, 0, 0, -3, 0, inst, 0); ready.Set(); W32.PostMessageW(box, WORK, 0, 0);
        while (W32.GetMessageW(out W32.MSG m, 0, 0, 0) > 0) { W32.TranslateMessage(ref m); W32.DispatchMessageW(ref m); }
    }
    static nint Proc(nint h, uint m, nint w, nint l)
    {
        if (m == WORK) { while (todo.TryDequeue(out Action a)) Safe(a); return 0; }
        if (wnds.TryGetValue(h, out var f)) { try { if (f(m, w, l) is nint r) return r; } catch (Exception e) { Log.Once("web window", e); } }
        return W32.DefWindowProcW(h, m, w, l);
    }
    static void Safe(Action a) { try { a(); } catch (Exception e) { Log.Once("web", e); } }
    public static nint Window(uint ex, uint style, string title, int x, int y, int w, int h, Func<uint, nint, nint, nint?> f)
    {
        nint wnd = W32.CreateWindowExW(ex, "YamatoWebWnd", title, style, x, y, w, h, 0, 0, W32.GetModuleHandleW(null), 0); if (wnd != 0) wnds[wnd] = f; return wnd;
    }
    public static void Drop(ref nint wnd) { if (wnd == 0) return; nint h = wnd; wnd = 0; wnds.Remove(h); W32.DestroyWindow(h); }

    /* ------------------------------------------------ the objects we give to it: one function, called back once or many times ------------------------------------------------ */
    static readonly nint table = Table();
    static nint Table()
    {
        nint* t = (nint*)NativeMemory.Alloc(4, (nuint)sizeof(nint));
        t[0] = (nint)(delegate* unmanaged<nint, Guid*, nint*, int>)&Ask; t[1] = (nint)(delegate* unmanaged<nint, uint>)&Keep; t[2] = (nint)(delegate* unmanaged<nint, uint>)&Leave; t[3] = (nint)(delegate* unmanaged<nint, nint, nint, int>)&Call;
        return (nint)t;
    }
    [StructLayout(LayoutKind.Sequential)] struct Obj { public nint Table, Func; public int Refs; public Guid Iid; }
    [UnmanagedCallersOnly] static int Ask(nint o, Guid* iid, nint* p)
    {
        if (*iid == ((Obj*)o)->Iid || *iid == new Guid(0, 0, 0, 0xC0, 0, 0, 0, 0, 0, 0, 0x46)) { Interlocked.Increment(ref ((Obj*)o)->Refs); *p = o; return 0; }
        *p = 0; return unchecked((int)0x80004002);
    }
    [UnmanagedCallersOnly] static uint Keep(nint o) => (uint)Interlocked.Increment(ref ((Obj*)o)->Refs);
    [UnmanagedCallersOnly] static uint Leave(nint o)
    {
        int n = Interlocked.Decrement(ref ((Obj*)o)->Refs); if (n == 0) { GCHandle.FromIntPtr(((Obj*)o)->Func).Free(); NativeMemory.Free((void*)o); } return (uint)Math.Max(0, n);
    }
    [UnmanagedCallersOnly] static int Call(nint o, nint a, nint b)
    {
        try { ((Action<nint, nint>)GCHandle.FromIntPtr(((Obj*)o)->Func).Target)(a, b); } catch (Exception e) { Log.Once("web call", e); }
        return 0;
    }
    static nint Give(string iid, Action<nint, nint> f)
    {
        Obj* o = (Obj*)NativeMemory.Alloc((nuint)sizeof(Obj)); *o = new Obj { Table = table, Func = GCHandle.ToIntPtr(GCHandle.Alloc(f)), Refs = 1, Iid = new Guid(iid) }; return (nint)o;
    }

    /* ------------------------------------------------ the runtime ------------------------------------------------ */
    static nint env; static bool asking; static readonly List<(Action ok, Action<string> bad)> waiting = new(); public static string DataDir = "";
    const string App = @"{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";
    /// <summary>the folder of the installed WebView2, "" = there is none</summary>
    public static string Runtime()
    {
        string arch = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x64";
        foreach (RegistryKey root in new[] { Registry.LocalMachine, Registry.CurrentUser })
            foreach (string soft in new[] { @"SOFTWARE\WOW6432Node\", @"SOFTWARE\" })
                try
                {
                    using (var k = root.OpenSubKey(soft + @"Microsoft\EdgeUpdate\ClientState\" + App))
                        if (k?.GetValue("EBWebView") is string dir && dir != "" && File.Exists(Dll(dir, arch))) return Dll(dir, arch);
                    using (var k = root.OpenSubKey(soft + @"Microsoft\EdgeUpdate\Clients\" + App))
                        if (k?.GetValue("location") is string loc && k.GetValue("pv") is string pv && pv != "" && File.Exists(Dll(Path.Combine(loc, pv), arch))) return Dll(Path.Combine(loc, pv), arch);
                }
                catch (Exception e) { Log.Once("web: registry", e); }
        return "";
        static string Dll(string dir, string arch) => Path.Combine(dir, "EBWebView", arch, "EmbeddedBrowserWebView.dll");
    }
    static void Environment_(Action ok, Action<string> bad)
    {
        if (env != 0) { ok(); return; }
        waiting.Add((ok, bad)); if (asking) return; asking = true;
        string dll = Runtime(); nint lib = dll == "" ? 0 : W32.LoadLibraryW(dll), f = lib == 0 ? 0 : W32.GetProcAddress(lib, "CreateWebViewEnvironmentWithOptionsInternal");
        if (f == 0) { Log.Add("web: " + (dll == "" ? "WebView2 is not installed" : "WebView2 cannot be loaded")); Done("no webview"); return; }
        Flags(true); string user = Path.Combine(DataDir, "web"); Directory.CreateDirectory(user); WritePages(Path.Combine(user, "pages"));
        nint cb = Give("4E8A3389-C9D8-4BD2-B6B5-124FEE6CC14D", (hr, e) =>
        {
            if ((int)hr < 0 || e == 0) { Log.Add("web: no environment 0x" + ((int)hr).ToString("X8")); Done("no webview"); return; }
            ((delegate* unmanaged<nint, uint>)Com.Fn(e, 1))(e); env = e; Done(null);
        });
        int r; fixed (char* u = user) r = ((delegate* unmanaged<byte, int, char*, nint, nint, int>)f)(1, 0, u, 0, cb); Com.Free(ref cb);
        if (r < 0) { Log.Add("web: environment 0x" + r.ToString("X8")); Done("no webview"); }

        static void Done(string error) { asking = false; Flags(false); var l = waiting.ToArray(); waiting.Clear(); foreach (var (ok, bad) in l) Safe(() => { if (error == null) ok(); else bad(error); }); }
    }
    /// <summary>The window of the wallpaper is outside of every screen: Chromium must not think that nobody sees it. Only while the browser starts: a program opened from Yamato must not get these</summary>
    static void Flags(bool on) => Environment.SetEnvironmentVariable("WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS", on ? "--disable-features=CalculateNativeWinOcclusion --autoplay-policy=no-user-gesture-required" : null);
    static string Text(nint o, int fn) { nint p = 0; if (((delegate* unmanaged<nint, nint*, int>)Com.Fn(o, fn))(o, &p) < 0 || p == 0) return ""; string s = new((char*)p); W32.CoTaskMemFree(p); return s; }

    /// <summary>one web page inside a window</summary>
    public sealed class Page
    {
        nint ctl, web; bool closed;
        public Action<string> Message = delegate { }; public Action Moved = delegate { }, Failed = delegate { };
        public Func<string, bool> MayGo;   // null: only our own pages
        public Func<string, bool> Popup = _ => false; public Action<string> Aside;   // Aside: where a link for a new window goes (null: this page). Popup true: this link gets a small window of its own (signing in with another account needs it)
        public string Url => web == 0 ? "" : Text(web, 4);
        public string Title => web == 0 ? "" : Text(web, 48);

        public static void Make(nint wnd, Action<Page> ok, Action<string> bad) => Environment_(() =>
        {
            Flags(true); nint cb = Give("6C4819F3-C9B7-4260-8127-C9F5BDE7F68C", (hr, c) =>
            {
                Flags(false);
                if ((int)hr < 0 || c == 0) { Log.Add("web: no page 0x" + ((int)hr).ToString("X8")); bad("no webview"); return; }
                var p = new Page(); ((delegate* unmanaged<nint, uint>)Com.Fn(c, 1))(c); p.ctl = c;
                nint w = 0; ((delegate* unmanaged<nint, nint*, int>)Com.Fn(c, 25))(c, &w); p.web = w; if (w == 0) { p.Close(); bad("no webview"); return; }
                p.Setup(); ok(p);
            });
            int r = ((delegate* unmanaged<nint, nint, nint, int>)Com.Fn(env, 3))(env, wnd, cb); Com.Free(ref cb);
            if (r < 0)
            {   // the browser behind it is gone: a new one next time
                Log.Add("web: controller 0x" + r.ToString("X8")); Flags(false); Com.Free(ref env); bad("stopped");
            }
        }, bad);

        void On(int fn, string iid, Action<nint> f)
        {
            nint cb = Give(iid, (_, args) => { if (!closed) f(args); }); long token; ((delegate* unmanaged<nint, nint, long*, int>)Com.Fn(web, fn))(web, cb, &token); Com.Free(ref cb);
        }
        void Setup()
        {
            uint back = 0x000000FF; nint c2 = Com.Query(ctl, "C979903E-D4CA-4228-92EB-47EE3FA96EAB"); if (c2 != 0) { ((delegate* unmanaged<nint, uint, int>)Com.Fn(c2, 27))(c2, back); Com.Free(ref c2); }   // black, not a white flash
            nint s = 0; ((delegate* unmanaged<nint, nint*, int>)Com.Fn(web, 3))(web, &s);
            if (s != 0) { foreach (int fn in new[] { 10, 12, 14 }) ((delegate* unmanaged<nint, int, int>)Com.Fn(s, fn))(s, 0); Com.Free(ref s); }   // no status bar, developer tools or browser menu
            nint w3 = Com.Query(web, "A0D6DF20-3B92-416D-AA0C-437A9C727857");
            if (w3 != 0) { fixed (char* host = Host) fixed (char* dir = Path.Combine(DataDir, "web", "pages")) ((delegate* unmanaged<nint, char*, char*, int, int>)Com.Fn(w3, 71))(w3, host, dir, 0); Com.Free(ref w3); }
            nint w4 = Com.Query(web, "20D02D59-6DF2-42DC-BD06-F98A694B1302");
            if (w4 != 0)
            {   // nothing is ever downloaded
                nint cb = Give("EFEDC989-C396-41CA-83F7-07F845A55724", (_, a) => ((delegate* unmanaged<nint, int, int>)Com.Fn(a, 5))(a, 1)); long t; ((delegate* unmanaged<nint, nint, long*, int>)Com.Fn(w4, 75))(w4, cb, &t); Com.Free(ref cb); Com.Free(ref w4);
            }
            On(34, "57213F19-00E6-49FA-8E07-898EA01ECBD2", a => { if (Text(a, 3).StartsWith("https://" + Host + "/", StringComparison.Ordinal)) Message(Text(a, 5)); });   // only our own pages are listened to
            On(23, "15E1C6A3-C72A-4DF3-91D7-D097FBEC6BFD", a => ((delegate* unmanaged<nint, int, int>)Com.Fn(a, 7))(a, 2));                                               // camera, microphone, place, notices: never
            On(7, "9ADBE429-F36D-432B-9DDC-F8881FBD76E3", a =>
            {
                string u = Text(a, 3); if (u.StartsWith("https://" + Host + "/", StringComparison.Ordinal) || u == "about:blank" || MayGo != null && MayGo(u)) return;
                ((delegate* unmanaged<nint, int, int>)Com.Fn(a, 8))(a, 1);
            });
            On(44, "D4C185FE-C81C-4989-97AF-2D3FA7AB5651", a => { string u = Text(a, 3); if (Popup(u)) return; ((delegate* unmanaged<nint, int, int>)Com.Fn(a, 6))(a, 1); if (Aside != null) Aside(u); else if (MayGo != null && MayGo(u)) Go(u); });
            On(11, "3C067F9F-5388-4772-8B48-79F7EF1AB37C", _ => Moved());
            On(46, "F5F2B923-953E-4042-9F95-F3A118E1AFD4", _ => Moved());
            On(25, "79E0AEA4-990B-42D9-AA1D-0FCC2E5BC7F1", a => { int kind = -1; ((delegate* unmanaged<nint, int*, int>)Com.Fn(a, 3))(a, &kind); Log.Add("web: a process of the web view stopped, kind " + kind); if (kind == 0) Com.Free(ref env); if (kind <= 1) Failed(); });
        }
        public void Go(string url) { if (web != 0) fixed (char* u = url) ((delegate* unmanaged<nint, char*, int>)Com.Fn(web, 5))(web, u); }
        public void Run(string js) { if (web != 0) fixed (char* j = js) ((delegate* unmanaged<nint, char*, nint, int>)Com.Fn(web, 29))(web, j, 0); }
        public void Say(string s) { if (web != 0) fixed (char* t = s) ((delegate* unmanaged<nint, char*, int>)Com.Fn(web, 33))(web, t); }
        public void Reload() { if (web != 0) ((delegate* unmanaged<nint, int>)Com.Fn(web, 31))(web); }
        public void Back() { if (web != 0) ((delegate* unmanaged<nint, int>)Com.Fn(web, 40))(web); }
        public void Ahead() { if (web != 0) ((delegate* unmanaged<nint, int>)Com.Fn(web, 41))(web); }
        public void Bounds(int l, int t, int r, int b) { if (ctl != 0) ((delegate* unmanaged<nint, W32.RECT, int>)Com.Fn(ctl, 6))(ctl, new W32.RECT { L = l, T = t, R = r, B = b }); }
        public void Visible(bool on) { if (ctl != 0) ((delegate* unmanaged<nint, int, int>)Com.Fn(ctl, 4))(ctl, on ? 1 : 0); }
        public void Focus() { if (ctl != 0) ((delegate* unmanaged<nint, int, int>)Com.Fn(ctl, 12))(ctl, 0); }
        public void WindowMoved() { if (ctl != 0) ((delegate* unmanaged<nint, int>)Com.Fn(ctl, 23))(ctl); }
        public void Close() { closed = true; if (ctl != 0) ((delegate* unmanaged<nint, int>)Com.Fn(ctl, 24))(ctl); Com.Free(ref web); Com.Free(ref ctl); }
    }

    /* ------------------------------------------------ our two pages ------------------------------------------------ */
    static void WritePages(string dir)
    {
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "player.html"), PlayerPage); File.WriteAllText(Path.Combine(dir, "bar.html"), BarPage);
    }
    /// <summary>The official embedded player, silent until sound(volume, captions, language) is called. It writes the name of the video over it for some seconds after every start, so the picture is
    /// asked for ("show") only after that. Without sound the next round starts early in a second player under the first one, which then fades away: no jump, no end screen.</summary>
    const string PlayerPage = """
        <!doctype html><html><head><meta charset="utf-8"><meta name="referrer" content="strict-origin-when-cross-origin"><title>Yamato</title>
        <style>html,body{margin:0;height:100%;background:#000;overflow:hidden}iframe{position:fixed;inset:0;width:100%;height:100%;border:0;pointer-events:none;z-index:1}iframe.top{z-index:2}iframe.gone{z-index:2;opacity:0;transition:opacity .7s linear}</style></head>
        <body><script>
        const id = location.hash.slice(1), say = s => chrome.webview.postMessage(s), CLEAN = 5000, LEAD = 7, p = [null, null];
        let cur = 0, next = false, clean = false, held = false, vol = 0, cc = false, lang = 'uk', ticks = 0;
        const el = i => document.getElementById('p' + i), cover = () => { if (clean) say('cover'); clean = false; };
        function make(i) {
          const box = document.createElement('div'); box.id = 'p' + i; document.body.append(box); const q = p[i] = { on: false, t0: 0 };
          q.yt = new YT.Player(box.id, { host: 'https://www.youtube-nocookie.com', width: '100%', height: '100%', videoId: id,
            playerVars: { autoplay: 1, mute: 1, controls: 0, disablekb: 1, fs: 0, rel: 0, iv_load_policy: 3, playsinline: 1, origin: location.origin },
            events: {
              onReady: () => { q.ready = true; q.yt.mute(); tune(); if (!held) q.yt.playVideo(); },
              onApiChange: () => { if (performance.now() - (q.at || 0) > 400) { q.set = ''; words(q); } },
              onError: e => { if (i === cur) say('err:' + e.data); },
              onStateChange: e => {
                if (e.data === 1) { if (held) { q.yt.pauseVideo(); return; } if (!q.on) { q.on = true; q.t0 = performance.now(); } if (i === cur) say('play:' + ((q.yt.getVideoData && q.yt.getVideoData().title) || '')); }
                else if (e.data === 2) q.on = false;
                else if (e.data === 0 && i === cur) { cover(); q.on = false; q.yt.seekTo(0, true); q.yt.playVideo(); }
              } } });
          if (i === cur) el(i).className = 'top';
        }
        // The sound of the player that is seen only; the captions of YouTube are taken off, unless they are wanted
        function sound(v, c, l) { vol = v; cc = c; lang = l; tune(); }
        function tune() {
          p.forEach((q, i) => {
            if (!q || !q.ready) return;
            if (i === cur && vol > 0) { q.yt.setVolume(vol); if (q.yt.isMuted()) q.yt.unMute(); } else if (!q.yt.isMuted()) q.yt.mute();
            words(q);
          });
        }
        function words(q) {
          const y = q.yt; if (!y || !y.getOptions) return; q.at = performance.now(); const has = (y.getOptions() || []).includes('captions');
          if (!cc) { q.set = ''; if (has) { y.setOption('captions', 'track', {}); y.unloadModule('captions'); } return; }
          if (!has) { y.loadModule('captions'); return; }
          const l = y.getOption('captions', 'tracklist') || []; if (!l.length || q.set === lang) return; q.set = lang;   // once: every new choice loads them again
          y.setOption('captions', 'track', l.find(t => t.languageCode === lang) || l.find(t => t.languageCode === 'en') || l[0]);
        }
        function onYouTubeIframeAPIReady() { make(0); }
        setInterval(() => {
          if (++ticks % 10 === 0) tune();
          const q = p[cur]; if (!q || !q.ready || held) return; const now = performance.now(), d = q.yt.getDuration(), t = q.yt.getCurrentTime(), info = q.yt.getVideoData ? q.yt.getVideoData() : {};
          if (!clean && q.on && now - q.t0 > CLEAN) { clean = true; say('show'); }
          if (!clean || info.isLive || !(d > 0)) return;
          if (d < 14) { if (t > d - .3) q.yt.seekTo(0, true); return; }
          const j = 1 - cur, o = p[j];
          if (!next) { if (!vol && t > d - LEAD) { next = true; if (!o) make(j); else { o.on = false; o.yt.seekTo(0, true); o.yt.playVideo(); } } return; }
          if (o.on && now - o.t0 > CLEAN) { el(cur).className = 'gone'; const old = cur; cur = j; next = false; tune(); setTimeout(() => { p[old].yt.pauseVideo(); el(old).className = ''; el(cur).className = 'top'; }, 800); }
        }, 100);
        function hold(on) {
          if (held === on) return; held = on; cover(); const q = p[cur]; if (!q || !q.ready) return;
          if (on) { for (const x of p) if (x && x.ready) { x.on = false; x.yt.pauseVideo(); } next = false; } else { q.on = false; q.yt.playVideo(); }
        }
        </script><script src="https://www.youtube.com/iframe_api" onerror="say('net')"></script></body></html>
        """;
    const string BarPage = """
        <!doctype html><html><head><meta charset="utf-8"><title>Yamato</title><style>
        *{box-sizing:border-box}html,body{margin:0;height:100%;background:#0d1118;color:#e8edf5;font:14px "Segoe UI",sans-serif;overflow:hidden;user-select:none}
        body{display:flex;align-items:center;gap:8px;padding:0 12px;border-bottom:1px solid #222a37}
        button{height:36px;border:1px solid #2a3342;border-radius:9px;background:#161c27;color:inherit;font:600 14px "Segoe UI",sans-serif;padding:0 13px;cursor:pointer;white-space:nowrap}
        button:hover{background:#1f2836}button:focus-visible,input:focus{outline:2px solid #22d3ee;outline-offset:-1px}
        input{height:36px;width:min(38%,380px);border:1px solid #2a3342;border-radius:9px;background:#090c12;color:inherit;font:14px "Segoe UI",sans-serif;padding:0 12px;user-select:text}
        #t{flex:1;min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;color:#9aa7ba;text-align:right}
        #set{background:#22d3ee;border-color:#22d3ee;color:#041017}#set:hover{background:#4be0f5}#set:disabled{background:#161c27;border-color:#2a3342;color:#66738a;cursor:default}
        </style></head><body>
        <button id="b" aria-label="Back">←</button><button id="f" aria-label="Forward">→</button><input id="q" spellcheck="false"><div id="t"></div><button id="set" disabled></button>
        <script>
        const en = location.hash === '#en', $ = i => document.getElementById(i), say = s => chrome.webview.postMessage(s);
        $('b').title = en ? 'Back' : 'Назад'; $('f').title = en ? 'Forward' : 'Вперед';
        $('q').placeholder = en ? 'Search YouTube or paste a link' : 'Пошук на YouTube або посилання';
        const hint = en ? 'Open a video, then press the button' : 'Відкрий відео й натисни кнопку'; $('t').textContent = hint;
        $('set').textContent = en ? 'Set as wallpaper' : 'Поставити шпалерами';
        $('b').onclick = () => say('back'); $('f').onclick = () => say('ahead'); $('set').onclick = () => say('set');
        $('q').onkeydown = e => { if (e.key === 'Enter' && $('q').value.trim()) say('go:' + $('q').value.trim()); };
        chrome.webview.addEventListener('message', e => { const s = String(e.data), on = s[0] === '1'; $('set').disabled = !on; $('t').textContent = on ? s.slice(1) : hint; $('t').title = on ? s.slice(1) : ''; });
        say('ready');
        </script></body></html>
        """;

    /* ------------------------------------------------ the window for choosing a video ------------------------------------------------ */
    static nint browse; static Page bar, tube; static string start;
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(nint h);
    [DllImport("user32.dll")] static extern bool GetClientRect(nint h, out W32.RECT r);
    /// <summary>x, y, w, h: the work area of the monitor it opens on. pick: called on the web thread with the video and its title. elsewhere: an address that is not YouTube</summary>
    public static void Browse(int x, int y, int w, int h, float scale, bool en, string query, Action<string, string> pick, Action<string> elsewhere, Action<string> bad) => Do(() =>
    {
        start = Address(query);
        if (browse != 0) { if (query != "") tube?.Go(start); W32.ShowWindow(browse, W32.IsIconic(browse) ? 9 : 5); W32.SetForegroundWindow(browse); return; }
        int ww = Math.Min((int)(1180 * scale), w - 40), hh = Math.Min((int)(780 * scale), h - 40);
        nint wnd = Window(0, 0x00CF0000 | 0x02000000, en ? "Yamato: video from YouTube" : "Yamato: відео з YouTube", x + (w - ww) / 2, y + (h - hh) / 2, ww, hh, (m, a, b) =>
        {
            switch (m)
            {
                case 0x05: Layout(); return 0;                                                                        // WM_SIZE
                case 0x03: bar?.WindowMoved(); tube?.WindowMoved(); return null;                                      // WM_MOVE
                case 0x07: tube?.Focus(); return 0;                                                                   // WM_SETFOCUS
                case 0x14: return 1;
                case 0x24: { var i = (MINMAX*)b; i->MinTrack.X = (int)(640 * scale); i->MinTrack.Y = (int)(420 * scale); return 0; }
                case 0x02E0: { var r = (W32.RECT*)b; W32.SetWindowPos(browse, 0, r->L, r->T, r->R - r->L, r->B - r->T, 0x14); return 0; }   // another monitor, another scale
                case 0x10: CloseBrowse(); return 0;                                                                   // WM_CLOSE
            }
            return null;
        });
        if (wnd == 0) { bad("no webview"); return; }
        browse = wnd; W32.Dress(wnd); W32.ShowWindow(wnd, 5); W32.SetForegroundWindow(wnd);
        void Fail(string e) { if (browse == wnd) { CloseBrowse(); bad(e); } }
        Page.Make(wnd, p =>
        {
            if (browse != wnd) { p.Close(); return; }
            bar = p; p.Failed = () => Fail("stopped");
            p.Message = s =>
            {
                if (s == "ready") Tell();
                else if (s == "back") tube?.Back();
                else if (s == "ahead") tube?.Ahead();
                else if (s.StartsWith("go:", StringComparison.Ordinal)) { tube?.Go(Address(s[3..])); tube?.Focus(); }
                else if (s == "set" && tube != null && Tube.IdOf(tube.Url) is string id && id != "") { string title = Tube.Clean(tube.Title); pick(id, title); Do(CloseBrowse); }
            };
            Layout(); p.Go("https://" + Host + "/bar.html" + (en ? "#en" : ""));
        }, Fail);
        Page.Make(wnd, p =>
        {
            if (browse != wnd) { p.Close(); return; }
            tube = p; p.Failed = () => Fail("stopped"); p.Moved = Tell;
            p.MayGo = u => { if (Tube.Allowed(u)) return true; if (u.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) elsewhere(u); return false; };
            Layout(); p.Go(start); p.Focus();
        }, Fail);
    });
    static string Address(string q)
    {
        q = (q ?? "").Trim(); string id = Tube.IdOf(q);
        return id != "" ? Tube.Url(id) : q == "" ? "https://www.youtube.com/" : Tube.Allowed(q) ? q : "https://www.youtube.com/results?search_query=" + Uri.EscapeDataString(q);
    }
    static void Tell() { if (tube == null) return; string id = Tube.IdOf(tube.Url), t = Tube.Clean(tube.Title); bar?.Say(id == "" ? "0" : "1" + (t == "" ? id : t)); }
    static void Layout()
    {
        if (browse == 0 || !GetClientRect(browse, out W32.RECT r) || r.R <= 0) return; int top = (int)(56 * Math.Max(96, GetDpiForWindow(browse)) / 96f);
        bar?.Bounds(0, 0, r.R, Math.Min(top, r.B)); tube?.Bounds(0, Math.Min(top, r.B), r.R, r.B);
    }
    static void CloseBrowse() { bar?.Close(); tube?.Close(); bar = tube = null; Drop(ref browse); }
    /// <summary>the window for choosing, for the tests</summary>
    internal static nint BrowseWindow => browse;
#if YAMATO_TESTS
    internal static void InBar(string js) => Do(() => bar?.Run(js));
    internal static string ChatUrl = "", ChatTitle = ""; internal static void AskChat() => Do(() => (ChatUrl, ChatTitle) = (chatPage?.Url ?? "", chatPage?.Title ?? "")); internal static void InChat(string js) => Do(() => chatPage?.Run(js));
    internal static string TubeUrl = ""; internal static void AskUrl() => Do(() => TubeUrl = tube?.Url ?? "");
#endif

    /* ------------------------------------------------ a quick chat with an AI: its own site in a small window ------------------------------------------------ */
    static nint chat; static Page chatPage; static Ai.Kind chatAi;
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetWindowTextW(nint h, string s);
    static string HostOf(string u) => Uri.TryCreate(u, UriKind.Absolute, out Uri x) && x.Scheme == "https" ? x.Host.ToLowerInvariant() : "";
    /// <summary>x, y, w, h: the work area of the monitor; the window stands in its lower right corner. The user signs in on the site itself: Yamato sees neither the password nor the talk</summary>
    public static void Chat(int x, int y, int w, int h, float scale, Ai.Kind ai, Action<string> elsewhere, Action bad) => Do(() =>
    {
        void Head() { if (chat == 0) return; string at = HostOf(chatPage?.Url); SetWindowTextW(chat, chatAi.Name + (at == "" || Ai.Same(at, chatAi.Site) ? "" : " · " + at)); }   // the address is named while the page is not the service itself
        if (chat != 0)
        {
            if (chatAi != ai) { chatAi = ai; chatPage?.Go(ai.Url); Head(); }
            W32.ShowWindow(chat, W32.IsIconic(chat) ? 9 : 5); W32.SetForegroundWindow(chat); return;
        }
        int ww = Math.Min((int)(480 * scale), w - 24), hh = Math.Min((int)(760 * scale), h - 24), gap = (int)(12 * scale); chatAi = ai;
        nint wnd = Window(0, 0x00CF0000 | 0x02000000, ai.Name, x + w - ww - gap, y + h - hh - gap, ww, hh, (m, a, b) =>
        {
            switch (m)
            {
                case 0x05: if (GetClientRect(chat, out W32.RECT r) && r.R > 0) chatPage?.Bounds(0, 0, r.R, r.B); return 0;
                case 0x03: chatPage?.WindowMoved(); return null;
                case 0x07: chatPage?.Focus(); return 0;
                case 0x14: return 1;
                case 0x24: { var i = (MINMAX*)b; i->MinTrack.X = (int)(340 * scale); i->MinTrack.Y = (int)(360 * scale); return 0; }
                case 0x02E0: { var q = (W32.RECT*)b; W32.SetWindowPos(chat, 0, q->L, q->T, q->R - q->L, q->B - q->T, 0x14); return 0; }
                case 0x10: CloseChat(); return 0;
            }
            return null;
        });
        if (wnd == 0) { bad(); return; }
        chat = wnd; W32.Dress(wnd); W32.ShowWindow(wnd, 5); W32.SetForegroundWindow(wnd);
        void Fail(string e) { if (chat != wnd) return; CloseChat(); bad(); }
        Page.Make(wnd, p =>
        {
            if (chat != wnd) { p.Close(); return; }
            chatPage = p; p.Failed = () => Fail("stopped"); p.Moved = Head; p.Popup = u => Ai.SignIn(HostOf(u));
            p.MayGo = u => HostOf(u) != "";   // the page itself may lead to its sign-in, wherever that is
            p.Aside = u => { if (Ai.Same(HostOf(u), chatAi.Site)) p.Go(u); else if (HostOf(u) != "") elsewhere(u); };
            if (GetClientRect(wnd, out W32.RECT r)) p.Bounds(0, 0, r.R, r.B); p.Visible(true); p.Go(chatAi.Url); p.Focus();
        }, Fail);
    });
    static void CloseChat() { chatPage?.Close(); chatPage = null; Drop(ref chat); }
    /// <summary>the chat window, for the tests</summary>
    internal static nint ChatWindow => chat;

    /// <summary>the program ends: close the pages, so that the browser writes its data and goes too</summary>
    public static void Stop()
    {
        if (thread == null) return; using var done = new ManualResetEventSlim();
        Do(() => { CloseBrowse(); CloseChat(); Com.Free(ref env); done.Set(); }); done.Wait(1500);
    }
}
