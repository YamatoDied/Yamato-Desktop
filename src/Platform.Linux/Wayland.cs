using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Yamato;

/// <summary>Linux on Wayland with the layer shell (KDE Plasma, Hyprland, Sway, river, Wayfire, COSMIC ...): a surface on the background layer of every output, drawn with EGL.
/// GNOME has no layer shell: there the program runs through XWayland (X11.cs).</summary>
sealed unsafe class Wayland : Unix
{
    const string WL = "libwayland-client.so.0", WE = "libwayland-egl.so.1", WC = "libwayland-cursor.so.0", EG = "libEGL.so.1", XKB = "libxkbcommon.so.0";
    [StructLayout(LayoutKind.Sequential)] struct Msg { public byte* Name, Sig; public Iface** Types; }
    [StructLayout(LayoutKind.Sequential)] struct Iface { public byte* Name; public int Version, NMethods; public Msg* Methods; public int NEvents; public Msg* Events; }
    [StructLayout(LayoutKind.Sequential)] struct Cur { public uint N; public CurImg** Images; public byte* Name; }
    [StructLayout(LayoutKind.Sequential)] struct CurImg { public uint W, H, Hx, Hy, Delay; }

    [DllImport(WL)] static extern nint wl_display_connect(byte* name);
    [DllImport(WL)] static extern void wl_display_disconnect(nint d);
    [DllImport(WL)] static extern int wl_display_get_fd(nint d);
    [DllImport(WL)] static extern int wl_display_roundtrip(nint d);
    [DllImport(WL)] static extern int wl_display_dispatch_pending(nint d);
    [DllImport(WL)] static extern int wl_display_prepare_read(nint d);
    [DllImport(WL)] static extern int wl_display_read_events(nint d);
    [DllImport(WL)] static extern void wl_display_cancel_read(nint d);
    [DllImport(WL)] static extern int wl_display_flush(nint d);
    [DllImport(WL)] static extern nint wl_proxy_marshal_array_flags(nint p, uint op, Iface* i, uint ver, uint flags, nint* args);
    [DllImport(WL)] static extern int wl_proxy_add_listener(nint p, nint* fns, nint data);
    [DllImport(WL)] static extern uint wl_proxy_get_version(nint p);
    [DllImport(WL)] static extern void wl_proxy_destroy(nint p);
    [DllImport(WE)] static extern nint wl_egl_window_create(nint surface, int w, int h);
    [DllImport(WE)] static extern void wl_egl_window_resize(nint w, int width, int height, int dx, int dy);
    [DllImport(WE)] static extern void wl_egl_window_destroy(nint w);
    [DllImport(WC)] static extern nint wl_cursor_theme_load(byte* name, int size, nint shm);
    [DllImport(WC)] static extern void wl_cursor_theme_destroy(nint theme);
    [DllImport(WC)] static extern Cur* wl_cursor_theme_get_cursor(nint theme, byte* name);
    [DllImport(WC)] static extern nint wl_cursor_image_get_buffer(CurImg* i);
    [DllImport(EG)] static extern nint eglGetDisplay(nint d);
    [DllImport(EG)] static extern int eglInitialize(nint d, int* a, int* b);
    [DllImport(EG)] static extern int eglBindAPI(uint api);
    [DllImport(EG)] static extern int eglChooseConfig(nint d, int* a, nint* c, int n, int* got);
    [DllImport(EG)] static extern nint eglCreateContext(nint d, nint c, nint share, int* a);
    [DllImport(EG)] static extern int eglDestroyContext(nint d, nint ctx);
    [DllImport(EG)] static extern int eglTerminate(nint d);
    [DllImport(EG)] static extern nint eglCreateWindowSurface(nint d, nint c, nint win, nint* a);
    [DllImport(EG)] static extern int eglDestroySurface(nint d, nint s);
    [DllImport(EG)] static extern int eglMakeCurrent(nint d, nint draw, nint read, nint ctx);
    [DllImport(EG)] static extern int eglSwapBuffers(nint d, nint s);
    [DllImport(EG)] static extern int eglSwapInterval(nint d, int n);
    [DllImport(EG)] static extern nint eglGetProcAddress(byte* n);
    [DllImport(EG)] static extern byte* eglQueryString(nint d, int what);
    [DllImport(EG)] static extern int eglGetError();
    [DllImport(XKB)] static extern nint xkb_context_new(int f);
    [DllImport(XKB)] static extern void xkb_context_unref(nint ctx);
    [DllImport(XKB)] static extern nint xkb_keymap_new_from_string(nint ctx, byte* s, int fmt, int flags);
    [DllImport(XKB)] static extern void xkb_keymap_unref(nint k);
    [DllImport(XKB)] static extern nint xkb_state_new(nint k);
    [DllImport(XKB)] static extern void xkb_state_unref(nint s);
    [DllImport(XKB)] static extern int xkb_state_update_mask(nint s, uint dep, uint lat, uint lck, uint bd, uint bl, uint bg);
    [DllImport(XKB)] static extern uint xkb_state_key_get_one_sym(nint s, uint key);
    [DllImport(XKB)] static extern uint xkb_state_key_get_utf32(nint s, uint key);
    [DllImport(XKB)] static extern int xkb_state_mod_name_is_active(nint s, byte* name, int type);

    static Wayland me;
    nint dpy, reg, comp, shell, seat, shm, pointer, keyboard, egl, cfg, ctx, theme, cursorSurf, xctx, keymap, kstate; uint enterSerial;
    Iface* iRegistry, iCompositor, iSurface, iOutput, iSeat, iPointer, iKeyboard, iCallback, iShm, iShell, iLayer;
    sealed class Out { public uint Name; public nint P; public int X, Y, W, H, Hz = 60, Scale = 1, Transform; public string Id = ""; public bool Done; }
    sealed class Wv { public View V; public nint Surf, Layer, Win, Egl, Cb; public int Cw, Ch; public bool Conf, Closed; public double CbAt; public int Id; }
    readonly List<Out> outs = new(); readonly Dictionary<nint, Wv> bySurf = new(), byLayer = new(); readonly Dictionary<int, Wv> byId = new(); readonly Dictionary<View, Wv> byView = new(); int nextId = 1; bool outsChanged;
    readonly nint[] lReg = new nint[2], lOut = new nint[6], lSeat = new nint[2], lPtr = new nint[11], lKey = new nint[6], lLayer = new nint[2], lCb = new nint[1];
    nint* pReg, pOut, pSeat, pPtr, pKey, pLayer, pCb;

    /// <summary>is there a Wayland compositor with the layer shell? (GNOME: no)</summary>
    public static bool Usable()
    {
        try
        {
            nint d = wl_display_connect(null); if (d == 0) return false; var w = new Wayland(); w.dpy = d; w.Interfaces(); w.reg = w.Call(d, 1, w.iRegistry, 1, 0); w.Listen(w.reg, w.pReg, 0); me = w; wl_display_roundtrip(d);
            bool ok = w.shell != 0 && w.comp != 0; wl_display_disconnect(d); me = null; return ok;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { return false; }
    }

    /* ------------------------------------------------ the protocol: core interfaces come from libwayland, the layer shell is described here ------------------------------------------------ */
    static byte* S(string s) { byte[] b = Encoding.ASCII.GetBytes(s + "\0"); byte* p = (byte*)NativeMemory.Alloc((nuint)b.Length); b.CopyTo(new Span<byte>(p, b.Length)); return p; }
    static T* New<T>(int n) where T : unmanaged => (T*)NativeMemory.AllocZeroed((nuint)(n * sizeof(T)));
    static Iface** Types(params nint[] t) { var p = New<nint>(Math.Max(1, t.Length)); for (int i = 0; i < t.Length; i++) p[i] = t[i]; return (Iface**)p; }
    void Interfaces()
    {
        nint lib = NativeLibrary.Load(WL); Iface* I(string n) => (Iface*)NativeLibrary.GetExport(lib, n);
        iRegistry = I("wl_registry_interface"); iCompositor = I("wl_compositor_interface"); iSurface = I("wl_surface_interface"); iOutput = I("wl_output_interface"); iSeat = I("wl_seat_interface");
        iPointer = I("wl_pointer_interface"); iKeyboard = I("wl_keyboard_interface"); iCallback = I("wl_callback_interface"); iShm = I("wl_shm_interface");
        iShell = New<Iface>(1); iLayer = New<Iface>(1); Iface** none = Types(0, 0, 0, 0);
        Msg* sm = New<Msg>(2); sm[0] = new Msg { Name = S("get_layer_surface"), Sig = S("no?ous"), Types = Types((nint)iLayer, (nint)iSurface, (nint)iOutput, 0, 0) }; sm[1] = new Msg { Name = S("destroy"), Sig = S("3"), Types = none };
        *iShell = new Iface { Name = S("zwlr_layer_shell_v1"), Version = 4, NMethods = 2, Methods = sm };
        Msg* lm = New<Msg>(9); string[] ln = { "set_size", "set_anchor", "set_exclusive_zone", "set_margin", "set_keyboard_interactivity", "get_popup", "ack_configure", "destroy", "set_layer" }, ls = { "uu", "u", "i", "iiii", "u", "o", "u", "", "2u" };
        for (int i = 0; i < 9; i++) lm[i] = new Msg { Name = S(ln[i]), Sig = S(ls[i]), Types = none };
        Msg* le = New<Msg>(2); le[0] = new Msg { Name = S("configure"), Sig = S("uuu"), Types = none }; le[1] = new Msg { Name = S("closed"), Sig = S(""), Types = none };
        *iLayer = new Iface { Name = S("zwlr_layer_surface_v1"), Version = 4, NMethods = 9, Methods = lm, NEvents = 2, Events = le };
        pReg = Fns(lReg, (nint)(delegate* unmanaged<nint, nint, uint, byte*, uint, void>)&Global, (nint)(delegate* unmanaged<nint, nint, uint, void>)&GlobalGone);
        pOut = Fns(lOut, (nint)(delegate* unmanaged<nint, nint, int, int, int, int, int, byte*, byte*, int, void>)&OGeo, (nint)(delegate* unmanaged<nint, nint, uint, int, int, int, void>)&OMode, (nint)(delegate* unmanaged<nint, nint, void>)&ODone, (nint)(delegate* unmanaged<nint, nint, int, void>)&OScale, (nint)(delegate* unmanaged<nint, nint, byte*, void>)&OName, (nint)(delegate* unmanaged<nint, nint, byte*, void>)&ONone);
        pSeat = Fns(lSeat, (nint)(delegate* unmanaged<nint, nint, uint, void>)&Caps, (nint)(delegate* unmanaged<nint, nint, byte*, void>)&ONone);
        pPtr = Fns(lPtr, (nint)(delegate* unmanaged<nint, nint, uint, nint, int, int, void>)&PEnter, (nint)(delegate* unmanaged<nint, nint, uint, nint, void>)&PLeave, (nint)(delegate* unmanaged<nint, nint, uint, int, int, void>)&PMotion,
            (nint)(delegate* unmanaged<nint, nint, uint, uint, uint, uint, void>)&PButton, (nint)(delegate* unmanaged<nint, nint, uint, uint, int, void>)&PAxis, (nint)(delegate* unmanaged<nint, nint, void>)&ODone, (nint)(delegate* unmanaged<nint, nint, uint, void>)&PNone1,
            (nint)(delegate* unmanaged<nint, nint, uint, uint, void>)&PNone2, (nint)(delegate* unmanaged<nint, nint, uint, int, void>)&PDiscrete, (nint)(delegate* unmanaged<nint, nint, uint, int, void>)&PNone3, (nint)(delegate* unmanaged<nint, nint, uint, uint, void>)&PNone2);
        pKey = Fns(lKey, (nint)(delegate* unmanaged<nint, nint, uint, int, uint, void>)&KMap, (nint)(delegate* unmanaged<nint, nint, uint, nint, nint, void>)&KEnter, (nint)(delegate* unmanaged<nint, nint, uint, nint, void>)&KLeave,
            (nint)(delegate* unmanaged<nint, nint, uint, uint, uint, uint, void>)&KKey, (nint)(delegate* unmanaged<nint, nint, uint, uint, uint, uint, uint, void>)&KMods, (nint)(delegate* unmanaged<nint, nint, int, int, void>)&KRepeat);
        pLayer = Fns(lLayer, (nint)(delegate* unmanaged<nint, nint, uint, uint, uint, void>)&LConf, (nint)(delegate* unmanaged<nint, nint, void>)&LClosed);
        pCb = Fns(lCb, (nint)(delegate* unmanaged<nint, nint, uint, void>)&CbDone);
    }
    static nint* Fns(nint[] keep, params nint[] f) { nint* p = New<nint>(f.Length); for (int i = 0; i < f.Length; i++) p[i] = keep[i] = f[i]; return p; }
    nint Call(nint proxy, uint op, Iface* make, uint ver, uint flags, params nint[] a) { fixed (nint* p = a.Length == 0 ? new nint[1] : a) return wl_proxy_marshal_array_flags(proxy, op, make, ver, flags, p); }
    nint New(nint proxy, uint op, Iface* make, params nint[] rest) { var a = new nint[rest.Length + 1]; rest.CopyTo(a, 1); return Call(proxy, op, make, wl_proxy_get_version(proxy), 0, a); }   // new_id first
    void Req(nint proxy, uint op, params nint[] a) => Call(proxy, op, null, wl_proxy_get_version(proxy), 0, a);
    void Listen(nint proxy, nint* fns, int data) => wl_proxy_add_listener(proxy, fns, data);
    nint Bind(uint name, Iface* i, uint ver) => Call(reg, 0, i, ver, 0, (nint)name, (nint)i->Name, (nint)ver, 0);

    [UnmanagedCallersOnly] static void Global(nint data, nint r, uint name, byte* iface, uint ver)
    {
        var w = me; if (w == null) return; string n = Marshal.PtrToStringUTF8((nint)iface);
        switch (n)
        {
            case "wl_compositor": w.comp = w.Bind(name, w.iCompositor, Math.Min(ver, 4)); break;
            case "zwlr_layer_shell_v1": w.shell = w.Bind(name, w.iShell, Math.Min(ver, 4)); break;
            case "wl_shm": w.shm = w.Bind(name, w.iShm, 1); break;
            case "wl_seat": if (w.seat == 0) { w.seat = w.Bind(name, w.iSeat, Math.Min(ver, 5)); w.Listen(w.seat, w.pSeat, 0); } break;
            case "wl_output": { var o = new Out { Name = name, P = w.Bind(name, w.iOutput, Math.Min(ver, 4)) }; w.outs.Add(o); w.Listen(o.P, w.pOut, (int)name); w.outsChanged = true; break; }
        }
    }
    [UnmanagedCallersOnly] static void GlobalGone(nint data, nint r, uint name) { var w = me; if (w == null) return; int i = w.outs.FindIndex(o => o.Name == name); if (i >= 0) { w.outs.RemoveAt(i); w.outsChanged = true; } }
    Out OutOf(nint data) => outs.Find(o => o.Name == (uint)data);
    [UnmanagedCallersOnly] static void OGeo(nint data, nint o, int x, int y, int pw, int ph, int sub, byte* make, byte* model, int tr) { Out q = me?.OutOf(data); if (q == null) return; q.X = x; q.Y = y; q.Transform = tr; if (q.Id == "") q.Id = Marshal.PtrToStringUTF8((nint)model) ?? ""; }
    [UnmanagedCallersOnly] static void OMode(nint data, nint o, uint flags, int w, int h, int hz) { Out q = me?.OutOf(data); if (q == null || (flags & 1) == 0) return; q.W = w; q.H = h; q.Hz = hz > 1000 ? (int)Math.Round(hz / 1000.0) : 60; }
    [UnmanagedCallersOnly] static void ODone(nint data, nint o) { Out q = me?.OutOf(data); if (q != null) { q.Done = true; me.outsChanged = true; } }
    [UnmanagedCallersOnly] static void OScale(nint data, nint o, int f) { Out q = me?.OutOf(data); if (q != null) q.Scale = Math.Max(1, f); }
    [UnmanagedCallersOnly] static void OName(nint data, nint o, byte* n) { Out q = me?.OutOf(data); if (q != null) q.Id = Marshal.PtrToStringUTF8((nint)n) ?? q.Id; }
    [UnmanagedCallersOnly] static void ONone(nint data, nint o, byte* s) { }

    /* ------------------------------------------------ the mouse and the keyboard ------------------------------------------------ */
    [UnmanagedCallersOnly] static void Caps(nint data, nint s, uint caps)
    {
        var w = me; if (w == null) return;
        if ((caps & 1) != 0 && w.pointer == 0) { w.pointer = w.New(s, 0, w.iPointer); w.Listen(w.pointer, w.pPtr, 0); }
        if ((caps & 2) != 0 && w.keyboard == 0) { w.keyboard = w.New(s, 1, w.iKeyboard); w.Listen(w.keyboard, w.pKey, 0); }
    }
    Wv over; float px, py; int gx = int.MinValue, gy; int disc;
    void At(nint surf, int fx, int fy) { if (surf != 0) bySurf.TryGetValue(surf, out over); if (over == null) return; px = fx / 256f; py = fy / 256f; gx = over.V.X + (int)(px * over.V.Scale); gy = over.V.Y + (int)(py * over.V.Scale); }
    [UnmanagedCallersOnly] static void PEnter(nint data, nint p, uint serial, nint surf, int x, int y) { var w = me; if (w == null) return; w.enterSerial = serial; w.At(surf, x, y); w.SetCursor(w.cursorKind); if (w.over != null) w.Add(w.over.V, Ev.Move, w.px, w.py, 0); }
    [UnmanagedCallersOnly] static void PLeave(nint data, nint p, uint serial, nint surf) { var w = me; if (w?.over == null) return; w.Add(w.over.V, Ev.Leave, 0, 0, 0); w.over = null; }
    [UnmanagedCallersOnly] static void PMotion(nint data, nint p, uint time, int x, int y) { var w = me; if (w?.over == null) return; w.At(0, x, y); w.Add(w.over.V, Ev.Move, w.px, w.py, 0); }
    bool rightDown;
    [UnmanagedCallersOnly] static void PButton(nint data, nint p, uint serial, uint time, uint button, uint state)
    {
        var w = me; if (w?.over == null) return; View v = w.over.V; bool down = state == 1;
        if (button == 0x110) { w.leftDown = down; w.Add(v, down ? Ev.Down : Ev.Up, w.px, w.py, 0); }
        else if (button == 0x111) { if (down) w.rightDown = true; else if (w.rightDown) { w.rightDown = false; if (w.byView.TryGetValue(v, out Wv q) && q.V != w.panel && w.Hit(v, w.px, w.py) == 0) w.cmd = "panel"; else w.Add(v, Ev.Right, w.px, w.py, 0); } }   // no tray: a right click on the empty desktop opens the settings
    }
    [UnmanagedCallersOnly] static void PAxis(nint data, nint p, uint time, uint axis, int value) { var w = me; if (w?.over == null || axis != 0) return; int n = w.disc != 0 ? -w.disc : value > 0 ? -1 : 1; w.disc = 0; w.Add(w.over.V, Ev.Wheel, w.px, w.py, n); }   // down is positive here, up is positive in the program
    [UnmanagedCallersOnly] static void PDiscrete(nint data, nint p, uint axis, int d) { if (me != null && axis == 0) me.disc = d; }
    [UnmanagedCallersOnly] static void PNone1(nint data, nint p, uint a) { }
    [UnmanagedCallersOnly] static void PNone2(nint data, nint p, uint a, uint b) { }
    [UnmanagedCallersOnly] static void PNone3(nint data, nint p, uint a, int b) { }

    [UnmanagedCallersOnly] static void KMap(nint data, nint k, uint fmt, int fd, uint size)
    {
        var w = me; if (w == null) { Lx.close(fd); return; }
        try
        {
            if (fmt != 1) return; void* m = Lx.mmap(null, size, 1, 2, fd, 0); if (m == (void*)-1) return;   // read, private
            if (w.xctx == 0) w.xctx = xkb_context_new(0); nint km = xkb_keymap_new_from_string(w.xctx, (byte*)m, 1, 0); Lx.munmap(m, size); if (km == 0) return;
            if (w.kstate != 0) xkb_state_unref(w.kstate); if (w.keymap != 0) xkb_keymap_unref(w.keymap); w.keymap = km; w.kstate = xkb_state_new(km);
        }
        catch (Exception e) { Log.Add("keyboard: " + e.Message); }
        finally { Lx.close(fd); }
    }
    [UnmanagedCallersOnly] static void KEnter(nint data, nint k, uint serial, nint surf, nint keys) { }
    [UnmanagedCallersOnly] static void KLeave(nint data, nint k, uint serial, nint surf) { if (me != null) me.repKey = 0; }
    [UnmanagedCallersOnly] static void KKey(nint data, nint k, uint serial, uint time, uint key, uint state)
    {
        var w = me; if (w == null || w.panel == null || w.kstate == 0) return;
        if (state == 1) { w.Press(key + 8); w.repKey = key + 8; w.repAt = Environment.TickCount64 + w.repDelay; } else if (w.repKey == key + 8) w.repKey = 0;
    }
    [UnmanagedCallersOnly] static void KMods(nint data, nint k, uint serial, uint dep, uint lat, uint lck, uint grp) { if (me != null && me.kstate != 0) xkb_state_update_mask(me.kstate, dep, lat, lck, 0, 0, grp); }
    [UnmanagedCallersOnly] static void KRepeat(nint data, nint k, int rate, int delay) { if (me == null) return; me.repRate = rate; me.repDelay = delay; }
    uint repKey; long repAt; int repRate = 25, repDelay = 400; static readonly byte* ctrlName = S("Control");
    void Press(uint code) { if (panel == null) return; uint sym = xkb_state_key_get_one_sym(kstate, code), u = xkb_state_key_get_utf32(kstate, code); bool ctrl = xkb_state_mod_name_is_active(kstate, ctrlName, 8) > 0; Key(panel, sym, u, ctrl); }

    /* ------------------------------------------------ cursors from the theme of the desktop ------------------------------------------------ */
    int cursorKind;
    public override void Cursor(int kind) { if (kind != cursorKind) { cursorKind = kind; SetCursor(kind); } }
    void SetCursor(int kind)
    {
        if (pointer == 0 || shm == 0) return;
        try
        {
            if (theme == 0) { int size = int.TryParse(Environment.GetEnvironmentVariable("XCURSOR_SIZE"), out int z) ? z : 24; string tn = Environment.GetEnvironmentVariable("XCURSOR_THEME"); byte* t = tn != null ? S(tn) : null; try { theme = wl_cursor_theme_load(t, size, shm); } finally { if (t != null) NativeMemory.Free(t); } cursorSurf = New(comp, 0, iSurface); }
            if (theme == 0) return; Cur* c = null;
            foreach (string n in kind == 1 ? new[] { "pointer", "hand2", "hand1" } : kind == 2 ? new[] { "grabbing", "fleur", "move" } : new[] { "default", "left_ptr" }) { byte* s = S(n); c = wl_cursor_theme_get_cursor(theme, s); NativeMemory.Free(s); if (c != null) break; }
            if (c == null || c->N == 0) return; CurImg* img = c->Images[0]; nint buf = wl_cursor_image_get_buffer(img); if (buf == 0) return;
            Req(cursorSurf, 1, buf, 0, 0); Req(cursorSurf, 2, 0, 0, (nint)img->W, (nint)img->H); Req(cursorSurf, 6); Req(pointer, 0, (nint)enterSerial, cursorSurf, (nint)img->Hx, (nint)img->Hy);   // attach, damage, commit, set_cursor
        }
        catch (DllNotFoundException) { shm = 0; }
    }

    /* ------------------------------------------------ the layer surfaces ------------------------------------------------ */
    [UnmanagedCallersOnly] static void LConf(nint data, nint l, uint serial, uint w, uint h) { var m = me; if (m == null || !m.byId.TryGetValue((int)data, out Wv q)) return; q.Cw = (int)w; q.Ch = (int)h; q.Conf = true; m.Req(l, 6, (nint)serial); }   // ack_configure
    [UnmanagedCallersOnly] static void LClosed(nint data, nint l) { var m = me; if (m != null && m.byId.TryGetValue((int)data, out Wv q)) q.Closed = true; }
    [UnmanagedCallersOnly] static void CbDone(nint data, nint cb, uint time)
    {
        var m = me; wl_proxy_destroy(cb); if (m == null || !m.byId.TryGetValue((int)data, out Wv q) || q.Cb != cb) return;
        q.Cb = 0; if (q.V.Covered) { q.V.Covered = false; q.V.Dirty = true; }   // the compositor showed our last frame: the surface is visible
    }

    View panel; string cmd;
    public override bool Start(bool hidden)
    {
        me = this;
        try
        {
            dpy = wl_display_connect(null); if (dpy == 0) { Log.Add("no Wayland display"); return false; }
            Interfaces(); reg = Call(dpy, 1, iRegistry, 1, 0, 0); Listen(reg, pReg, 0); wl_display_roundtrip(dpy); wl_display_roundtrip(dpy);
            if (!hidden && (comp == 0 || shell == 0)) { Log.Add("this compositor has no layer shell"); return false; }
            nint gpd = 0; string cx = Marshal.PtrToStringUTF8((nint)eglQueryString(0, 0x3055)) ?? "";   // client extensions
            if (cx.Contains("EGL_EXT_platform_wayland") || cx.Contains("EGL_KHR_platform_wayland")) { byte* n = S("eglGetPlatformDisplayEXT"); gpd = eglGetProcAddress(n); NativeMemory.Free(n); }
            egl = gpd != 0 ? ((delegate* unmanaged<uint, nint, nint*, nint>)gpd)(0x31D8, dpy, null) : eglGetDisplay(dpy);
            int ma, mi; if (egl == 0 || eglInitialize(egl, &ma, &mi) == 0) { Log.Add("EGL: no display"); return false; }
            eglBindAPI(0x30A2); int* ca = stackalloc int[] { 0x3033, 4, 0x3040, 8, 0x3024, 8, 0x3023, 8, 0x3022, 8, 0x3038 }; nint c; int got;   // window, OpenGL, 8 8 8
            if (eglChooseConfig(egl, ca, &c, 1, &got) == 0 || got == 0) { Log.Add("EGL: no config"); return false; } cfg = c;
            int* xa = stackalloc int[] { 0x3098, 3, 0x30FB, 3, 0x30FD, 1, 0x3038 }; ctx = eglCreateContext(egl, cfg, 0, xa);
            if (ctx == 0 || eglMakeCurrent(egl, 0, 0, ctx) == 0) { Log.Add("EGL: no OpenGL 3.3 context, error " + eglGetError()); return false; }
            nint gl = 0; NativeLibrary.TryLoad("libGL.so.1", out gl); if (gl == 0) NativeLibrary.TryLoad("libOpenGL.so.0", out gl);
            string miss = GL.Load(n => { byte* s = S(n); nint p = eglGetProcAddress(s); NativeMemory.Free(s); if (p == 0 && gl != 0) NativeLibrary.TryGetExport(gl, n, out p); return p; });
            if (miss != "") { Log.Add("OpenGL 3.3 is missing: " + miss); return false; }
            OpenWake(); return true;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { Log.Add("Wayland: " + e.Message); return false; }
    }

    public override List<View> Monitors()
    {
        var l = new List<View>();
        foreach (Out o in outs)
        {
            if (!o.Done || o.W == 0) continue; bool turn = (o.Transform & 1) != 0; int w = (turn ? o.H : o.W) / o.Scale, h = (turn ? o.W : o.H) / o.Scale;
            l.Add(new View { Id = o.Id != "" ? o.Id : "output" + o.Name, X = o.X, Y = o.Y, W = w * o.Scale, H = h * o.Scale, WX = o.X, WY = o.Y, WW = w * o.Scale, WH = h * o.Scale, Hz = o.Hz, Scale = o.Scale });
        }
        if (l.Count > 0) (l.Find(v => v.X == 0 && v.Y == 0) ?? l[0]).Main = true;
        l.Sort((a, b) => a.Main == b.Main ? a.X.CompareTo(b.X) : a.Main ? -1 : 1); return l;
    }
    Wv Make(View v, Out o, uint layer, string ns, int w, int h, uint anchor, int zone, uint keys)
    {
        var q = new Wv { V = v, Id = nextId++ }; byId[q.Id] = q; byView[v] = q;
        q.Surf = New(comp, 0, iSurface); bySurf[q.Surf] = q; byte* n = S(ns);
        q.Layer = New(shell, 0, iLayer, q.Surf, o?.P ?? 0, (nint)layer, (nint)n); NativeMemory.Free(n); byLayer[q.Layer] = q; Listen(q.Layer, pLayer, q.Id);
        Req(q.Layer, 0, w, h); Req(q.Layer, 1, (nint)anchor); Req(q.Layer, 2, zone); Req(q.Layer, 4, (nint)keys);   // size, anchor, exclusive zone, keyboard
        if (wl_proxy_get_version(q.Surf) >= 3) Req(q.Surf, 8, (nint)Math.Max(1, (int)v.Scale));   // buffer scale
        Req(q.Surf, 6); for (int i = 0; i < 4 && !q.Conf && !q.Closed; i++) wl_display_roundtrip(dpy);   // the first configure comes before any picture
        if (!q.Conf) { Log.Add("the compositor did not configure the surface " + ns); Drop(q); return null; }
        int s = Math.Max(1, (int)v.Scale); if (q.Cw > 0) v.W = q.Cw * s; if (q.Ch > 0) v.H = q.Ch * s;
        q.Win = wl_egl_window_create(q.Surf, v.W, v.H); q.Egl = eglCreateWindowSurface(egl, cfg, q.Win, null);
        if (q.Egl == 0) { Log.Add("EGL: no window surface, error " + eglGetError()); Drop(q); return null; }
        v.Wnd = q.Surf; v.Dc = q.Egl; Current(v); eglSwapInterval(egl, 0); return q;   // interval 0: a hidden surface never gets a frame and the swap would wait for ever
    }
    void Drop(Wv q)
    {
        if (q.Egl != 0) { eglMakeCurrent(egl, 0, 0, ctx); eglDestroySurface(egl, q.Egl); } if (q.Win != 0) wl_egl_window_destroy(q.Win);
        if (q.Layer != 0) Call(q.Layer, 7, null, wl_proxy_get_version(q.Layer), 1); if (q.Surf != 0) Call(q.Surf, 0, null, wl_proxy_get_version(q.Surf), 1);   // destroy
        bySurf.Remove(q.Surf); byLayer.Remove(q.Layer); byId.Remove(q.Id); byView.Remove(q.V); if (over == q) over = null; q.V.Wnd = q.V.Dc = 0; q.Cb = 0;
    }
    public override void Open(View v) { Out o = outs.Find(x => (x.Id != "" ? x.Id : "output" + x.Name) == v.Id); Make(v, o, 0, "yamato-wallpaper", 0, 0, 15, -1, 0); }   // background layer, all edges, under every panel
    public override void OpenPanel(View v, string title)
    {
        Out o = outs.Find(x => x.X == 0 && x.Y == 0) ?? (outs.Count > 0 ? outs[0] : null); int s = Math.Max(1, (int)v.Scale);
        var q = Make(v, o, 3, "yamato-settings", v.W / s, v.H / s, 0, 0, 1); if (q != null) panel = v;   // overlay, centred, takes the keyboard
    }
    public override void Close(View v) { if (byView.TryGetValue(v, out Wv q)) Drop(q); if (v == panel) panel = null; wl_display_flush(dpy); }
    public override void Current(View v) => eglMakeCurrent(egl, v == null || v.Dc == 0 ? 0 : v.Dc, v == null || v.Dc == 0 ? 0 : v.Dc, ctx);
    public override void Swap(View v)
    {
        if (!byView.TryGetValue(v, out Wv q)) return;
        if (q.Cb == 0) { q.Cb = New(q.Surf, 3, iCallback); Listen(q.Cb, pCb, q.Id); q.CbAt = Environment.TickCount64 / 1000.0; }   // frame callback: tells whether the surface is seen
        eglSwapBuffers(egl, q.Egl);
    }
    bool leftDown; public override bool LeftHeld => leftDown;
    public override bool Pointer(out int x, out int y) { x = gx; y = gy; return gx != int.MinValue; }

    public override void Pump(double ms)
    {
        Dispatch(0); Drain(); if (Quit || ms < .2) return; Dispatch((int)Math.Ceiling(ms)); Drain();
        if (repKey != 0 && panel != null && Environment.TickCount64 >= repAt && repRate > 0) { Press(repKey); repAt = Environment.TickCount64 + 1000 / repRate; }
    }
    void Dispatch(int wait)
    {
        while (wl_display_prepare_read(dpy) != 0) wl_display_dispatch_pending(dpy);
        wl_display_flush(dpy); Lx.PollFd* f = stackalloc Lx.PollFd[2]; f[0] = new Lx.PollFd { Fd = wl_display_get_fd(dpy), Events = 1 }; f[1] = new Lx.PollFd { Fd = wakeFd, Events = 1 };
        if (repKey != 0 && panel != null) wait = Math.Min(wait, (int)Math.Max(0, repAt - Environment.TickCount64));
        Lx.poll(f, wakeFd >= 0 ? 2u : 1u, wait);
        if ((f[0].Revents & 1) != 0) wl_display_read_events(dpy); else wl_display_cancel_read(dpy);
        if ((f[1].Revents & 1) != 0) EatWake();
        wl_display_dispatch_pending(dpy); if (cmd != null) { string c = cmd; cmd = null; Command(c); }
    }

    /* ------------------------------------------------ twice a second ------------------------------------------------ */
    string sig = "";
    public override bool Check(List<View> views)
    {
        if (outsChanged) outsChanged = false;
        string s = MonitorSig(Monitors()); if (sig == "") sig = s;
        if (s != sig) { sig = s; return true; }
        double now = Environment.TickCount64 / 1000.0;
        foreach (View v in views)
        {
            if (!byView.TryGetValue(v, out Wv q) || q.Closed) return true;   // the compositor took the surface away (an output went to sleep): build again
            if (q.Cb != 0 && now - q.CbAt > 1) { if (!v.Covered) v.CoverBy = "no frame from the compositor"; v.Covered = true; }   // a frame not shown for a second: something covers it
            int sz = Math.Max(1, (int)v.Scale); if (q.Cw > 0 && (q.Cw * sz != v.W || q.Ch * sz != v.H)) { v.W = q.Cw * sz; v.H = q.Ch * sz; wl_egl_window_resize(q.Win, v.W, v.H, 0, 0); v.Dirty = true; }
        }
        return false;
    }
    public override string Where(View v) => byView.TryGetValue(v, out Wv q) ? $"Wayland layer surface {q.Cw}x{q.Ch} (scale {v.Scale}), frame pending {q.Cb != 0}" : "no surface";
    public override void Dispose()
    {
        if (dpy != 0)
        {
            foreach (Wv q in new List<Wv>(byView.Values)) Drop(q);
            if (kstate != 0) { xkb_state_unref(kstate); kstate = 0; }
            if (keymap != 0) { xkb_keymap_unref(keymap); keymap = 0; }
            if (xctx != 0) { xkb_context_unref(xctx); xctx = 0; }
            if (theme != 0) { wl_cursor_theme_destroy(theme); theme = 0; }
            if (egl != 0)
            {
                eglMakeCurrent(egl, 0, 0, 0);
                if (ctx != 0) { eglDestroyContext(egl, ctx); ctx = 0; }
                eglTerminate(egl);
                egl = 0;
            }
            wl_display_flush(dpy);
            wl_display_disconnect(dpy);
            dpy = 0;
        }
        if (me == this) me = null;
        base.Dispose();
    }
}
