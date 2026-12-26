using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace Yamato;

/// <summary>Linux with an X server (and GNOME on Wayland through XWayland): one window per monitor of the type "desktop", drawn with GLX.</summary>
sealed unsafe class X11 : Unix
{
    const string X = "libX11.so.6", GLX = "libGL.so.1", XR = "libXrandr.so.2";
    [StructLayout(LayoutKind.Explicit, Size = 112)] struct SWA { [FieldOffset(8)] public nuint BackPixel; [FieldOffset(24)] public nuint BorderPixel; [FieldOffset(72)] public nint EventMask; [FieldOffset(88)] public int Override; [FieldOffset(96)] public nuint Colormap; }
    [StructLayout(LayoutKind.Explicit, Size = 192)] struct XEv { [FieldOffset(0)] public int Type; [FieldOffset(32)] public nuint Win; }
    [StructLayout(LayoutKind.Explicit, Size = 64)] struct XVI { [FieldOffset(0)] public nint Visual; [FieldOffset(20)] public int Depth; }
    [StructLayout(LayoutKind.Explicit, Size = 80)] struct Hints { [FieldOffset(0)] public nint Flags; [FieldOffset(8)] public int X, Y, W, H; [FieldOffset(24)] public int MinW, MinH, MaxW, MaxH; }
    [StructLayout(LayoutKind.Explicit, Size = 56)] struct RMon { [FieldOffset(0)] public nuint Name; [FieldOffset(8)] public int Primary; [FieldOffset(20)] public int X, Y, W, H; }
    [StructLayout(LayoutKind.Explicit, Size = 64)] struct RRes { [FieldOffset(16)] public int NCrtc; [FieldOffset(24)] public nuint* Crtcs; [FieldOffset(48)] public int NMode; [FieldOffset(56)] public RMode* Modes; }
    [StructLayout(LayoutKind.Explicit, Size = 80)] struct RMode { [FieldOffset(0)] public nuint Id; [FieldOffset(16)] public nuint Clock; [FieldOffset(32)] public uint HTotal; [FieldOffset(48)] public uint VTotal; [FieldOffset(72)] public nuint Flags; }
    [StructLayout(LayoutKind.Explicit, Size = 64)] struct RCrtc { [FieldOffset(8)] public int X, Y; [FieldOffset(16)] public uint W, H; [FieldOffset(24)] public nuint Mode; }

    [DllImport(X)] static extern int XInitThreads();
    [DllImport(X)] static extern nint XOpenDisplay(byte* n);
    [DllImport(X)] static extern int XCloseDisplay(nint d);
    [DllImport(X)] static extern int XDefaultScreen(nint d);
    [DllImport(X)] static extern nuint XRootWindow(nint d, int s);
    [DllImport(X)] static extern nuint XInternAtom(nint d, string n, int only);
    [DllImport(X)] static extern byte* XGetAtomName(nint d, nuint a);
    [DllImport(X)] static extern nuint XCreateWindow(nint d, nuint parent, int x, int y, uint w, uint h, uint border, int depth, uint cls, nint visual, nuint mask, SWA* a);
    [DllImport(X)] static extern nuint XCreateColormap(nint d, nuint w, nint visual, int alloc);
    [DllImport(X)] static extern int XFreeColormap(nint d, nuint c);
    [DllImport(X)] static extern int XMapWindow(nint d, nuint w);
    [DllImport(X)] static extern int XDestroyWindow(nint d, nuint w);
    [DllImport(X)] static extern int XRaiseWindow(nint d, nuint w);
    [DllImport(X)] static extern int XLowerWindow(nint d, nuint w);
    [DllImport(X)] static extern int XMoveResizeWindow(nint d, nuint w, int x, int y, uint ww, uint hh);
    [DllImport(X)] static extern int XChangeProperty(nint d, nuint w, nuint prop, nuint type, int format, int mode, void* data, int n);
    [DllImport(X)] static extern int XGetWindowProperty(nint d, nuint w, nuint prop, nint off, nint len, int del, nuint req, nuint* type, int* fmt, nuint* n, nuint* after, byte** data);
    [DllImport(X)] static extern int XSetWMProtocols(nint d, nuint w, nuint* a, int n);
    [DllImport(X)] static extern void XSetWMNormalHints(nint d, nuint w, Hints* h);
    [DllImport(X)] static extern int XPending(nint d);
    [DllImport(X)] static extern int XNextEvent(nint d, XEv* e);
    [DllImport(X)] static extern int XFlush(nint d);
    [DllImport(X)] static extern int XConnectionNumber(nint d);
    [DllImport(X)] static extern nuint XCreateFontCursor(nint d, uint shape);
    [DllImport(X)] static extern int XFreeCursor(nint d, nuint c);
    [DllImport(X)] static extern int XDefineCursor(nint d, nuint w, nuint c);
    [DllImport(X)] static extern int XQueryPointer(nint d, nuint w, nuint* root, nuint* child, int* rx, int* ry, int* wx, int* wy, uint* mask);
    [DllImport(X)] static extern int XGetGeometry(nint d, nuint w, nuint* root, int* x, int* y, uint* ww, uint* hh, uint* border, uint* depth);
    [DllImport(X)] static extern int XTranslateCoordinates(nint d, nuint src, nuint dst, int x, int y, int* dx, int* dy, nuint* child);
    [DllImport(X)] static extern int XSendEvent(nint d, nuint w, int prop, nint mask, XEv* e);
    [DllImport(X)] static extern int XLookupString(XEv* e, byte* buf, int n, nuint* sym, void* status);
    [DllImport(X)] static extern byte* XResourceManagerString(nint d);
    [DllImport(X)] static extern int XSetInputFocus(nint d, nuint w, int revert, nuint time);
    [DllImport(X)] static extern int XUngrabPointer(nint d, nuint time);
    [DllImport(X)] static extern int XFree(void* p);
    [DllImport(X)] static extern nint XSetErrorHandler(delegate* unmanaged<nint, nint, int> f);
    [DllImport(GLX)] static extern nint* glXChooseFBConfig(nint d, int scr, int* a, int* n);
    [DllImport(GLX)] static extern XVI* glXGetVisualFromFBConfig(nint d, nint cfg);
    [DllImport(GLX)] static extern nint glXGetProcAddressARB(byte* n);
    [DllImport(GLX)] static extern int glXMakeCurrent(nint d, nuint draw, nint ctx);
    [DllImport(GLX)] static extern void glXSwapBuffers(nint d, nuint draw);
    [DllImport(GLX)] static extern nint glXCreateNewContext(nint d, nint cfg, int type, nint share, int direct);
    [DllImport(GLX)] static extern void glXDestroyContext(nint d, nint ctx);
    [DllImport(GLX)] static extern byte* glXQueryExtensionsString(nint d, int scr);
    [DllImport(XR)] static extern RMon* XRRGetMonitors(nint d, nuint w, int active, int* n);
    [DllImport(XR)] static extern void XRRFreeMonitors(RMon* m);
    [DllImport(XR)] static extern RRes* XRRGetScreenResourcesCurrent(nint d, nuint w);
    [DllImport(XR)] static extern void XRRFreeScreenResources(RRes* r);
    [DllImport(XR)] static extern RCrtc* XRRGetCrtcInfo(nint d, RRes* r, nuint crtc);
    [DllImport(XR)] static extern void XRRFreeCrtcInfo(RCrtc* c);
    [DllImport("libxkbcommon.so.0")] static extern uint xkb_keysym_to_utf32(uint sym);

    nint d, ctx, visual, cfg; int scr, depth; nuint root, helper, cmap; float scale = 1; bool xkb = true; volatile bool fullFront;
    delegate* unmanaged<nint, nuint, int, void> swapExt; delegate* unmanaged<int, int> swapMesa;
    readonly Dictionary<nuint, View> byWin = new(); View panel, hover, held; bool heldRight; readonly nuint[] cursors = new nuint[3];
    nuint aDel, aProto, aType, aDesktop, aNormal, aDock, aState, aBelow, aSticky, aSkipT, aSkipP, aHidden, aFull, aMaxV, aMaxH, aWmDesk, aCurDesk, aStack, aMotif, aName, aUtf8, aActive, aMove, aClass;

    /// <summary>parses Xresources Xft.dpi or falls back to GDK_SCALE</summary>
    public static float ParseDpiScale(string xResources, string gdkScale = null)
    {
        if (!string.IsNullOrEmpty(xResources))
        {
            int at = xResources.IndexOf("Xft.dpi:", StringComparison.Ordinal);
            if (at >= 0)
            {
                string v = xResources.Substring(at + 8).TrimStart(); int e = 0;
                while (e < v.Length && (char.IsDigit(v[e]) || v[e] == '.')) e++;
                if (float.TryParse(v.AsSpan(0, e), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float dpi) && dpi >= 72 && dpi <= 400)
                    return dpi / 96f;
            }
        }
        if (!string.IsNullOrEmpty(gdkScale) && float.TryParse(gdkScale.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float gs) && gs >= 1f && gs <= 4f)
            return gs;
        return 1f;
    }

    [UnmanagedCallersOnly]
    static int Error(nint d, nint e) { if (errors++ < 5) Log.Add("X11 error " + *((byte*)e + 32) + " (request " + *((byte*)e + 33) + ")"); return 0; }   // the default handler of Xlib ends the program on any error
    static int errors;

    public override bool Start(bool hidden)
    {
        try { XInitThreads(); d = XOpenDisplay(null); } catch (DllNotFoundException) { Log.Add("libX11 is missing"); return false; }
        if (d == 0) { Log.Add("no X display"); return false; }
        XSetErrorHandler(&Error); scr = XDefaultScreen(d); root = XRootWindow(d, scr);
        int* fa = stackalloc int[] { 0x8012, 1, 0x8010, 1, 0x8011, 1, 0x22, 0x8002, 8, 8, 9, 8, 10, 8, 5, 1, 0 }; int nc;   // X renderable, window, RGBA, true colour, 8 8 8, double buffer
        nint* cs = glXChooseFBConfig(d, scr, fa, &nc); if (cs == null || nc == 0) { Log.Add("GLX: no matching config"); return false; }
        cfg = cs[0]; XFree(cs); XVI* vi = glXGetVisualFromFBConfig(d, cfg); if (vi == null) { Log.Add("GLX: no visual"); return false; } visual = vi->Visual; depth = vi->Depth; XFree(vi);
        cmap = XCreateColormap(d, root, visual, 0); helper = Make(1, 1, 0);
        var create = (delegate* unmanaged<nint, nint, nint, int, int*, nint>)Proc("glXCreateContextAttribsARB");
        if (create != null) { int* ca = stackalloc int[] { 0x2091, 3, 0x2092, 3, 0x9126, 1, 0 }; ctx = create(d, cfg, 0, 1, ca); }
        if (ctx == 0) ctx = glXCreateNewContext(d, cfg, 0x8014, 0, 1);
        if (ctx == 0 || glXMakeCurrent(d, helper, ctx) == 0) { Log.Add("GLX: no OpenGL 3.3 context"); return false; }
        string miss = GL.Load(n => Proc(n)); if (miss != "") { Log.Add("OpenGL 3.3 is missing: " + miss); return false; }
        string ext = Marshal.PtrToStringUTF8((nint)glXQueryExtensionsString(d, scr)) ?? "";
        if (ext.Contains("GLX_EXT_swap_control")) swapExt = (delegate* unmanaged<nint, nuint, int, void>)Proc("glXSwapIntervalEXT"); else if (ext.Contains("GLX_MESA_swap_control")) swapMesa = (delegate* unmanaged<int, int>)Proc("glXSwapIntervalMESA");
        nuint At(string n) => XInternAtom(d, n, 0);
        aDel = At("WM_DELETE_WINDOW"); aProto = At("WM_PROTOCOLS"); aType = At("_NET_WM_WINDOW_TYPE"); aDesktop = At("_NET_WM_WINDOW_TYPE_DESKTOP"); aNormal = At("_NET_WM_WINDOW_TYPE_NORMAL"); aDock = At("_NET_WM_WINDOW_TYPE_DOCK");
        aState = At("_NET_WM_STATE"); aBelow = At("_NET_WM_STATE_BELOW"); aSticky = At("_NET_WM_STATE_STICKY"); aSkipT = At("_NET_WM_STATE_SKIP_TASKBAR"); aSkipP = At("_NET_WM_STATE_SKIP_PAGER"); aHidden = At("_NET_WM_STATE_HIDDEN");
        aFull = At("_NET_WM_STATE_FULLSCREEN"); aMaxV = At("_NET_WM_STATE_MAXIMIZED_VERT"); aMaxH = At("_NET_WM_STATE_MAXIMIZED_HORZ"); aWmDesk = At("_NET_WM_DESKTOP"); aCurDesk = At("_NET_CURRENT_DESKTOP"); aStack = At("_NET_CLIENT_LIST_STACKING");
        aMotif = At("_MOTIF_WM_HINTS"); aName = At("_NET_WM_NAME"); aUtf8 = At("UTF8_STRING"); aActive = At("_NET_ACTIVE_WINDOW"); aMove = At("_NET_WM_MOVERESIZE"); aClass = At("WM_CLASS");
        cursors[0] = XCreateFontCursor(d, 68); cursors[1] = XCreateFontCursor(d, 60); cursors[2] = XCreateFontCursor(d, 52);   // left_ptr, hand2, fleur
        string res = Marshal.PtrToStringUTF8((nint)XResourceManagerString(d)) ?? "";
        scale = ParseDpiScale(res, Environment.GetEnvironmentVariable("GDK_SCALE"));
        OpenWake(); return true;
    }
    nint Proc(string n) { byte[] b = Encoding.ASCII.GetBytes(n + "\0"); fixed (byte* p = b) return glXGetProcAddressARB(p); }
    nuint Make(int w, int h, long events) { var a = new SWA { Colormap = cmap, EventMask = (nint)events }; return XCreateWindow(d, root, 0, 0, (uint)w, (uint)h, 0, depth, 1, visual, 2 | 8 | 0x800 | 0x2000, &a); }   // back pixel, border pixel, events, colormap
    void Atoms(nuint w, nuint prop, params nuint[] v) { nint* p = stackalloc nint[v.Length]; for (int i = 0; i < v.Length; i++) p[i] = (nint)v[i]; XChangeProperty(d, w, prop, 4, 32, 0, p, v.Length); }   // format 32 = C long
    void Card(nuint w, nuint prop, nuint type, params long[] v) { nint* p = stackalloc nint[v.Length]; for (int i = 0; i < v.Length; i++) p[i] = (nint)v[i]; XChangeProperty(d, w, prop, type, 32, 0, p, v.Length); }
    void Str(nuint w, nuint prop, nuint type, string s) { byte[] b = Encoding.UTF8.GetBytes(s); fixed (byte* p = b) XChangeProperty(d, w, prop, type, 8, 0, p, b.Length); }
    void Fixed(nuint w, int x, int y, int ww, int hh) { var h = new Hints { Flags = 1 | 2 | 4 | 8 | 16 | 32, X = x, Y = y, W = ww, H = hh, MinW = ww, MinH = hh, MaxW = ww, MaxH = hh }; XSetWMNormalHints(d, w, &h); }
    void Common(nuint w, string title, nuint type)
    {
        Str(w, aClass, 31, "yamato-core\0Yamato-core\0"); Str(w, aName, aUtf8, title); Str(w, 39, 31, title);   // WM_NAME
        Atoms(w, aType, type); Card(w, aMotif, aMotif, 2, 0, 0, 0, 0);   // no frame
        nuint del = aDel; XSetWMProtocols(d, w, &del, 1);
    }
    nuint[] Prop(nuint w, nuint prop)
    {
        nuint type, n, after; int fmt; byte* data = null;
        if (XGetWindowProperty(d, w, prop, 0, 4096, 0, 0, &type, &fmt, &n, &after, &data) != 0 || data == null) return Array.Empty<nuint>();
        var r = new nuint[fmt == 32 ? (int)n : 0]; for (int i = 0; i < r.Length; i++) r[i] = ((nuint*)data)[i]; XFree(data); return r;
    }

    public override List<View> Monitors()
    {
        var l = new List<View>(); var hz = new List<(int x, int y, int hz)>();
        try
        {
            RRes* r = XRRGetScreenResourcesCurrent(d, root);
            if (r != null)
            {
                for (int i = 0; i < r->NCrtc; i++)
                {
                    RCrtc* c = XRRGetCrtcInfo(d, r, r->Crtcs[i]); if (c == null) continue;
                    if (c->Mode != 0) for (int m = 0; m < r->NMode; m++) if (r->Modes[m].Id == c->Mode && r->Modes[m].HTotal > 0 && r->Modes[m].VTotal > 0) { double f = (double)r->Modes[m].Clock / ((double)r->Modes[m].HTotal * r->Modes[m].VTotal); if ((r->Modes[m].Flags & 0x10) != 0) f *= 2; if ((r->Modes[m].Flags & 0x20) != 0) f /= 2; hz.Add((c->X, c->Y, (int)Math.Round(f))); }   // interlace, double scan
                    XRRFreeCrtcInfo(c);
                }
                XRRFreeScreenResources(r);
            }
            int n; RMon* ms = XRRGetMonitors(d, root, 1, &n);
            for (int i = 0; ms != null && i < n; i++)
            {
                RMon m = ms[i]; byte* nm = XGetAtomName(d, m.Name); string id = nm != null ? Marshal.PtrToStringUTF8((nint)nm) : "screen" + i; if (nm != null) XFree(nm);
                int f = hz.Find(h => h.x == m.X && h.y == m.Y).hz; l.Add(new View { Id = id, X = m.X, Y = m.Y, W = m.W, H = m.H, WX = m.X, WY = m.Y, WW = m.W, WH = m.H, Main = m.Primary != 0, Hz = f > 1 ? f : 60, Scale = scale });
            }
            if (ms != null) XRRFreeMonitors(ms);
        }
        catch (DllNotFoundException) { }
        if (l.Count == 0) { nuint rr; int x, y; uint w, h, b, dp; XGetGeometry(d, root, &rr, &x, &y, &w, &h, &b, &dp); l.Add(new View { Id = "screen", W = (int)w, H = (int)h, WW = (int)w, WH = (int)h, Main = true, Scale = scale }); }
        if (!l.Exists(v => v.Main)) (l.Find(v => v.X == 0 && v.Y == 0) ?? l[0]).Main = true;
        l.Sort((a, b) => a.Main == b.Main ? a.X.CompareTo(b.X) : a.Main ? -1 : 1); return l;
    }

    public override void Open(View v)
    {
        nuint w = Make(v.W, v.H, 4 | 8 | 0x20 | 0x40 | 0x8000 | 0x20000);   // buttons, leave, motion, expose, structure
        Common(w, "Yamato Core", aDesktop); Atoms(w, aState, aBelow, aSticky, aSkipT, aSkipP); Card(w, aWmDesk, 6, 0xFFFFFFFF); Fixed(w, v.X, v.Y, v.W, v.H);
        XMapWindow(d, w); XMoveResizeWindow(d, w, v.X, v.Y, (uint)v.W, (uint)v.H); XLowerWindow(d, w); XFlush(d);
        v.Wnd = v.Dc = (nint)w; byWin[w] = v; Current(v); Vsync(w);
    }
    void Vsync(nuint w) { if (swapExt != null) swapExt(d, w, 0); else if (swapMesa != null) swapMesa(0); }
    public override void Close(View v)
    {
        if (v.Wnd == 0) return; nuint w = (nuint)v.Wnd; byWin.Remove(w); glXMakeCurrent(d, helper, ctx); XDestroyWindow(d, w); XFlush(d);
        if (v == panel) panel = null; if (v == hover) hover = null; if (v == held) held = null; v.Wnd = v.Dc = 0;
    }
    public override void Current(View v) => glXMakeCurrent(d, v == null || v.Dc == 0 ? helper : (nuint)v.Dc, ctx);
    public override void Swap(View v) => glXSwapBuffers(d, (nuint)v.Dc);

    public override void OpenPanel(View v, string title)
    {
        nuint w = Make(v.W, v.H, 1 | 4 | 8 | 0x20 | 0x40 | 0x8000 | 0x20000 | 0x200000);   // + keys and focus
        Common(w, title, aNormal); Fixed(w, v.X, v.Y, v.W, v.H); XMapWindow(d, w); XMoveResizeWindow(d, w, v.X, v.Y, (uint)v.W, (uint)v.H); XFlush(d);
        v.Wnd = v.Dc = (nint)w; byWin[w] = v; panel = v; Current(v); Vsync(w); Front(v);
    }
    public override void Front(View v)
    {
        nuint w = (nuint)v.Wnd; XRaiseWindow(d, w);
        var e = new XEv { Type = 33, Win = w }; byte* p = (byte*)&e; *(nuint*)(p + 40) = aActive; *(int*)(p + 48) = 32; *(nint*)(p + 56) = 2; XSendEvent(d, root, 0, 0x180000, &e);   // _NET_ACTIVE_WINDOW from a pager-like source
        XFlush(d);
    }
    public override void Cursor(int kind) { View v = panel != null && hover == panel ? panel : hover; if (v != null && v.Wnd != 0) XDefineCursor(d, (nuint)v.Wnd, cursors[Math.Clamp(kind, 0, 2)]); }
    public override bool LeftHeld => held != null && !heldRight;
    public override bool Pointer(out int x, out int y) { nuint r, c; int wx, wy; uint m; int a, b; bool ok = XQueryPointer(d, root, &r, &c, &a, &b, &wx, &wy, &m) != 0; x = a; y = b; return ok; }

    public override void Pump(double ms)
    {
        Events(); Drain(); if (Quit || ms < .2) return;
        XFlush(d); Lx.PollFd* f = stackalloc Lx.PollFd[2]; f[0] = new Lx.PollFd { Fd = XConnectionNumber(d), Events = 1 }; f[1] = new Lx.PollFd { Fd = wakeFd, Events = 1 };
        Lx.poll(f, wakeFd >= 0 ? 2u : 1u, (int)Math.Ceiling(ms)); if ((f[1].Revents & 1) != 0) EatWake();
        Events(); Drain();
    }
    void Events()
    {
        XEv e; byte* buf = stackalloc byte[32];
        while (XPending(d) > 0)
        {
            XNextEvent(d, &e); byte* p = (byte*)&e; if (!byWin.TryGetValue(e.Win, out View v)) continue;
            float x = *(int*)(p + 64) / v.Scale, y = *(int*)(p + 68) / v.Scale; uint b = *(uint*)(p + 84);
            switch (e.Type)
            {
                case 2: if (v == panel) { nuint sym; int n = XLookupString(&e, buf, 32, &sym, null); uint u = 0; if (xkb) try { u = xkb_keysym_to_utf32((uint)sym); } catch (Exception) { xkb = false; } if (u == 0 && sym >= 0x1000000 && sym <= 0x110FFFF) u = (uint)sym & 0xFFFFFF; if (u == 0 && n == 1) u = buf[0]; Key(v, (uint)sym, u, (*(uint*)(p + 80) & 4) != 0); } break;
                case 4:
                    hover = v;
                    if (b == 1)
                    {
                        if (v == panel && y < 62 && (v.Ui == null || v.Ui.At(x, y) < 0)) { MoveBy(v, *(int*)(p + 72), *(int*)(p + 76)); break; }   // the top of the settings moves the window
                        held = v; Add(v, Ev.Down, x, y, 0);
                    }
                    else if (b == 3) { held = v; heldRight = true; }
                    else if (b is 4 or 5) Add(v, Ev.Wheel, x, y, b == 4 ? 1 : -1);
                    break;
                case 5:
                    if (b == 1 && held != null && !heldRight) { Add(held, Ev.Up, x, y, 0); held = null; }
                    else if (b == 3 && heldRight) { heldRight = false; held = null; if (v != panel && Hit(v, x, y) == 0) Command("panel"); else Add(v, Ev.Right, x, y, 0); }   // no tray here: a right click on the empty desktop opens the settings
                    break;
                case 6: hover = v; Add(v, Ev.Move, x, y, 0); break;
                case 8: if (hover == v) hover = null; Add(v, Ev.Leave, 0, 0, 0); break;
                case 12: v.Dirty = true; break;
                case 33: if (*(nuint*)(p + 56) == aDel) { if (v == panel) Add(v, Ev.Key, 0, 0, 6); } break;
            }
        }
    }
    void MoveBy(View v, int rx, int ry)
    {
        XUngrabPointer(d, 0); var e = new XEv { Type = 33, Win = (nuint)v.Wnd }; byte* p = (byte*)&e; *(nuint*)(p + 40) = aMove; *(int*)(p + 48) = 32;
        nint* a = (nint*)(p + 56); a[0] = rx; a[1] = ry; a[2] = 8; a[3] = 1; a[4] = 1; XSendEvent(d, root, 0, 0x180000, &e); XFlush(d);   // _NET_WM_MOVERESIZE: move, left button
    }

    /* ------------------------------------------------ twice a second: monitors, and which ones a window hides ------------------------------------------------ */
    string sig = "";
    public override bool FullFront() => fullFront;
    public override bool Check(List<View> views)
    {
        var now = Monitors(); string s = MonitorSig(now); if (sig == "") sig = s; if (s != sig) { sig = s; return true; }
        var cover = new bool[now.Count]; var by = new string[now.Count]; nuint[] cur = Prop(root, aCurDesk); nuint desk = cur.Length > 0 ? cur[0] : 0; bool anyFull = false;
        foreach (nuint w in Prop(root, aStack))
        {
            if (byWin.ContainsKey(w)) continue; nuint[] dk = Prop(w, aWmDesk); if (dk.Length > 0 && dk[0] != desk && dk[0] != 0xFFFFFFFF) continue;
            nuint[] st = Prop(w, aState); if (Array.IndexOf(st, aHidden) >= 0) continue; nuint[] ty = Prop(w, aType); if (Array.IndexOf(ty, aDesktop) >= 0 || Array.IndexOf(ty, aDock) >= 0) continue;
            bool isFull = Array.IndexOf(st, aFull) >= 0; if (isFull) anyFull = true;
            if (!isFull && !(Array.IndexOf(st, aMaxV) >= 0 && Array.IndexOf(st, aMaxH) >= 0)) continue;
            int x, y; nuint ch, rr; int gx, gy; uint ww, hh, bb, dd; if (XTranslateCoordinates(d, w, root, 0, 0, &x, &y, &ch) == 0 || XGetGeometry(d, w, &rr, &gx, &gy, &ww, &hh, &bb, &dd) == 0) continue;
            int cx = x + (int)ww / 2, cy = y + (int)hh / 2;
            for (int i = 0; i < now.Count; i++) if (cx >= now[i].X && cy >= now[i].Y && cx < now[i].X + now[i].W && cy < now[i].Y + now[i].H && ww >= now[i].W * .9 && hh >= now[i].H * .8) { cover[i] = true; by[i] = "window " + w; }
        }
        fullFront = anyFull;
        foreach (View v in views) { int i = now.FindIndex(n => n.Id == v.Id); bool c = i >= 0 && cover[i]; if (v.Covered && !c) v.Dirty = true; v.Covered = c; if (c) v.CoverBy = by[i]; }
        return false;
    }
    public override string Where(View v) => v.Wnd == 0 ? "no window" : $"X11 window {v.Wnd} of the type desktop, below, sticky; scale {scale}";
    public override void Dispose()
    {
        if (d != 0)
        {
            foreach (View v in new List<View>(byWin.Values)) Close(v);
            glXMakeCurrent(d, 0, 0);
            if (ctx != 0) { glXDestroyContext(d, ctx); ctx = 0; }
            if (helper != 0) { XDestroyWindow(d, helper); helper = 0; }
            for (int i = 0; i < cursors.Length; i++) if (cursors[i] != 0) { XFreeCursor(d, cursors[i]); cursors[i] = 0; }
            if (cmap != 0) { XFreeColormap(d, cmap); cmap = 0; }
            XCloseDisplay(d);
            d = 0;
        }
        base.Dispose();
    }
}
