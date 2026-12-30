using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Yamato;

/// <summary>the functions of Windows the program calls</summary>
static unsafe partial class W32
{
    public delegate nint WndProc(nint h, uint m, nint w, nint l);
    public delegate bool EnumProc(nint h, nint l);
    public delegate bool MonProc(nint m, nint dc, RECT* r, nint l);
    public delegate nint HookProc(int code, nint w, nint l);
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct MSG { public nint H; public uint M; public nint W, L; public uint Time; public POINT P; public uint X; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct WNDCLASS { public uint Style; public nint Proc; public int A, B; public nint Inst, Icon, Cursor, Brush; public char* Menu, Name; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct MONINFO { public int Size; public RECT Mon, Work; public uint Flags; public fixed char Dev[32]; }
    [StructLayout(LayoutKind.Sequential)] public struct PFD { public ushort Size, Ver; public uint Flags; public byte Type, Color, r, rs, g, gs, b, bs, Alpha, as_, Acc, ar, ag, ab, aa, Depth, Stencil, Aux, Layer, Res; public uint lm, vm, dm; }
    [StructLayout(LayoutKind.Sequential)] public struct MSLL { public POINT P; public uint Data, Flags, Time; public nint X; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct DEVMODE { public fixed char Dev[32]; public ushort a, b, Size, c; public uint Fields; public fixed int Pos[4]; public fixed short s[5]; public fixed char Form[32]; public ushort Log; public uint Bpp, W, H, Flags, Hz; public fixed uint rest[8]; }

    const string U = "user32.dll", G = "gdi32.dll", K = "kernel32.dll";
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern ushort RegisterClassW(ref WNDCLASS c);
    [DllImport(U, CharSet = CharSet.Unicode, SetLastError = true)] public static extern nint CreateWindowExW(uint ex, string cls, string name, uint st, int x, int y, int w, int h, nint par, nint menu, nint inst, nint p);
    [DllImport(U)] public static extern bool DestroyWindow(nint h);
    [DllImport(U)] public static extern nint DefWindowProcW(nint h, uint m, nint w, nint l);
    [DllImport(U)] public static extern bool PeekMessageW(out MSG m, nint h, uint a, uint b, uint rm);
    [DllImport(U)] public static extern int GetMessageW(out MSG m, nint h, uint a, uint b);
    [DllImport(U)] public static extern bool TranslateMessage(ref MSG m);
    [DllImport(U)] public static extern nint DispatchMessageW(ref MSG m);
    [DllImport(U)] public static extern uint MsgWaitForMultipleObjectsEx(uint n, nint* h, uint ms, uint mask, uint flags);
    [DllImport(U)] public static extern bool PostMessageW(nint h, uint m, nint w, nint l);
    [DllImport(U)] public static extern bool PostThreadMessageW(uint id, uint m, nint w, nint l);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessageW(string s);
    [DllImport(U)] public static extern nint SendMessageTimeoutW(nint h, uint m, nint w, nint l, uint f, uint ms, out nint r);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern nint FindWindowW(string c, string n);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern nint FindWindowExW(nint p, nint a, string c, string n);
    [DllImport(U)] public static extern bool EnumWindows(EnumProc f, nint l);
    [DllImport(U)] public static extern nint SetParent(nint h, nint p);
    [DllImport(U)] public static extern nint GetParent(nint h);
    [DllImport(U)] public static extern nint GetAncestor(nint h, uint f);
    [DllImport(U)] public static extern bool SetWindowPos(nint h, nint a, int x, int y, int w, int hh, uint f);
    [DllImport(U)] public static extern nint GetWindowLongPtrW(nint h, int i);
    [DllImport(U)] public static extern nint SetWindowLongPtrW(nint h, int i, nint v);
    [DllImport(U)] public static extern bool SetLayeredWindowAttributes(nint h, uint c, byte a, uint f);
    [DllImport(U)] public static extern bool ScreenToClient(nint h, ref POINT p);
    [DllImport(U)] public static extern bool ClientToScreen(nint h, ref POINT p);
    [DllImport(U)] public static extern bool IsWindow(nint h);
    [DllImport(U)] public static extern bool IsWindowVisible(nint h);
    [DllImport(U)] public static extern bool IsIconic(nint h);
    [DllImport(U)] public static extern bool ShowWindow(nint h, int c);
    [DllImport(U)] public static extern bool GetWindowRect(nint h, out RECT r);
    [DllImport(U)] public static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern int GetClassNameW(nint h, char* s, int n);
    [DllImport(U)] public static extern nint WindowFromPoint(POINT p);
    [DllImport(U)] public static extern bool GetCursorPos(out POINT p);
    [DllImport(U)] public static extern nint GetForegroundWindow();
    [DllImport(U)] public static extern bool SetForegroundWindow(nint h);
    [DllImport(U)] public static extern bool AttachThreadInput(uint a, uint b, bool on);
    [DllImport(U)] public static extern nint SetFocus(nint h);
    [DllImport(U)] public static extern nint GetDC(nint h);
    [DllImport(U)] public static extern int ReleaseDC(nint h, nint dc);
    [DllImport(U)] public static extern bool EnumDisplayMonitors(nint dc, nint r, MonProc f, nint l);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern bool GetMonitorInfoW(nint m, ref MONINFO i);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern bool EnumDisplaySettingsW(char* dev, int mode, ref DEVMODE d);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(nint m, int t, out uint x, out uint y);
    [DllImport(U)] public static extern nint SetWindowsHookExW(int id, HookProc f, nint mod, uint th);
    [DllImport(U)] public static extern bool UnhookWindowsHookEx(nint h);
    [DllImport(U)] public static extern nint CallNextHookEx(nint h, int c, nint w, nint l);
    [DllImport(U)] public static extern nint LoadCursorW(nint i, nint n);
    [DllImport(U)] public static extern nint SetCursor(nint c);
    [DllImport(U)] public static extern nint SetTimer(nint h, nint id, uint ms, nint f);
    [DllImport(G)] public static extern int ChoosePixelFormat(nint dc, ref PFD p);
    [DllImport(G)] public static extern bool SetPixelFormat(nint dc, int f, ref PFD p);
    [DllImport(G)] public static extern bool SwapBuffers(nint dc);
    [DllImport(G)] public static extern uint GetPixel(nint dc, int x, int y);
    [DllImport(U)] public static extern nint GetWindow(nint h, uint c);
    [DllImport(K, CharSet = CharSet.Unicode)] public static extern nint GetModuleHandleW(string s);
    [DllImport(K, CharSet = CharSet.Ansi)] public static extern nint GetProcAddress(nint m, string s);
    [DllImport(K, CharSet = CharSet.Unicode)] public static extern nint LoadLibraryW(string s);
    [DllImport(K)] public static extern uint GetCurrentThreadId();
    [DllImport(K, CharSet = CharSet.Unicode)] public static extern nint CreateWaitableTimerExW(nint a, string n, uint f, uint acc);
    [DllImport(K)] public static extern bool SetWaitableTimer(nint h, ref long due, int per, nint f, nint a, bool r);
    [DllImport("opengl32.dll")] public static extern nint wglCreateContext(nint dc);
    [DllImport("opengl32.dll")] public static extern bool wglMakeCurrent(nint dc, nint rc);
    [DllImport("opengl32.dll")] public static extern bool wglDeleteContext(nint rc);
    [DllImport("opengl32.dll", CharSet = CharSet.Ansi)] public static extern nint wglGetProcAddress(string s);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(nint h, int a, out int v, int n);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(nint h, int a, out RECT v, int n);
    [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int s);
    [DllImport("ntdll.dll")] public static extern int RtlGetVersion(int* v);

    public static string Class(nint h) { char* s = stackalloc char[64]; int n = GetClassNameW(h, s, 64); return new string(s, 0, Math.Max(0, n)); }
    public static readonly bool Win11 = Build >= 22000;
    /// <summary>a window of ours that is dark at the top and round at the corners: Windows 11 does both itself, Windows 10 needs the older number for the dark title and a cut for the corners</summary>
    public static void Dress(nint h, float radius = 0, int w = 0, int hh = 0)
    {
        int dark = 1, round = 2; if (DwmSetWindowAttribute(h, 20, ref dark, 4) != 0) DwmSetWindowAttribute(h, 19, ref dark, 4);
        if (radius <= 0) return; if (Win11) { DwmSetWindowAttribute(h, 33, ref round, 4); return; }
        nint cut = CreateRoundRectRgn(0, 0, w + 1, hh + 1, (int)(radius * 2), (int)(radius * 2)); if (cut != 0 && SetWindowRgn(h, cut, false) == 0) DeleteObject(cut);   // the window owns it when it worked
    }
    [DllImport(G)] static extern nint CreateRoundRectRgn(int a, int b, int c, int d, int w, int h);
    [DllImport(U)] static extern bool SystemParametersInfoW(uint what, uint a, out int v, uint f);
    /// <summary>"Show animations in Windows". Without it Windows 10 never makes the layer behind the icons</summary>
    public static bool Animations => !SystemParametersInfoW(0x1042, 0, out int on, 0) || on != 0;
    public static int Build { get { int* v = stackalloc int[71]; v[0] = 284; return RtlGetVersion(v) == 0 ? v[3] : 0; } }
}

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
sealed unsafe partial class Win : Platform
{
    nint rc, timer, helper; static readonly W32.WndProc proc = Proc; static Win me;   // the delegate must stay alive
    const uint CHILD = 0x40000000, POPUP = 0x80000000, VISIBLE = 0x10000000, CLIPS = 0x06000000, EX = 0x08000080;   // tool window, no activate

#if YAMATO_TESTS
    static readonly string testData = Environment.GetEnvironmentVariable("YAMATO_DATA");   // the test build only: a live run with its own settings, next to the real program
#else
    static readonly string testData = null;
#endif
    public override string DataDir => TestDirectory ?? testData ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YamatoDesktop");
    public override string[] Fonts(out List<string> spare)
    {
        string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts") + "\\"; spare = new() { d + "segoeui.ttf", d + "arial.ttf", d + "seguisym.ttf", d + "msgothic.ttc", d + "malgun.ttf", d + "msyh.ttc", d + "leelawui.ttf", d + "nirmala.ttc" };
        return new[] { d + "segoeuil.ttf", d + "segoeui.ttf", d + "seguisb.ttf", d + "segoeuib.ttf" };
    }
    public override void OpenUrl(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return;
        string t = s.Trim();
        bool allowed = t.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || t.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || t.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase)
            || Directory.Exists(t) || File.Exists(t);
        if (!allowed) return;
        try { using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(t) { UseShellExecute = true }); } catch (Exception err) { Log.Once("open link", err); }
    }
    public override bool Install(string setup)
    {
        try { using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(setup) { UseShellExecute = true }); return p != null; } catch (Exception err) { Log.Once("installer", err); return false; }
    }

    static nint Proc(nint h, uint m, nint w, nint l)
    {
        if (m == 0x14) return 1;                           // no background is painted: OpenGL fills the whole window
        if (m == 0x0F && me != null && me.byWnd.TryGetValue(h, out View pv)) pv.Dirty = true;
        nint r = 0; if (me != null && me.Message(h, m, w, l, ref r)) return r;
        return W32.DefWindowProcW(h, m, w, l);
    }
    readonly Dictionary<nint, View> byWnd = new();

    public override bool Start(bool hidden)
    {
        me = this; nint inst = W32.GetModuleHandleW(null);
        fixed (char* n = "YamatoCoreWnd") { var c = new W32.WNDCLASS { Style = 0x23, Proc = Marshal.GetFunctionPointerForDelegate(proc), Inst = inst, Cursor = W32.LoadCursorW(0, 32512), Name = n }; W32.RegisterClassW(ref c); }
        helper = W32.CreateWindowExW(EX, "YamatoCoreWnd", hidden ? "Yamato preview" : "Yamato Core", POPUP, 0, 0, 1, 1, 0, 0, inst, 0);
        nint dc = W32.GetDC(helper); Format(dc);
        nint old = W32.wglCreateContext(dc); if (old == 0) return false; W32.wglMakeCurrent(dc, old);
        var create = (delegate* unmanaged<nint, nint, int*, nint>)W32.wglGetProcAddress("wglCreateContextAttribsARB");
        if (create != null) { int* a = stackalloc int[] { 0x2091, 3, 0x2092, 3, 0x9126, 1, 0 }; rc = create(dc, 0, a); }
        if (rc != 0) { W32.wglMakeCurrent(dc, rc); W32.wglDeleteContext(old); } else rc = old;
        nint lib = W32.LoadLibraryW("opengl32.dll");
        string miss = GL.Load(n => { nint p = W32.wglGetProcAddress(n); return p is > 3 or < -1 ? p : W32.GetProcAddress(lib, n); });
        if (miss != "") { Log.Add("OpenGL 3.3 is missing: " + miss); return false; }
        helperDc = dc; Vsync(0);
        if (!hidden && !dx.Start(n => W32.wglGetProcAddress(n))) Log.Add("frames are shown the old way (an OpenGL window): on Windows 11 24H2+ the wallpaper stays invisible"); timer = W32.CreateWaitableTimerExW(0, null, 2, 0x1F0003); if (timer == 0) timer = W32.CreateWaitableTimerExW(0, null, 0, 0x1F0003);   // 2 = high resolution
        if (!hidden) StartInput(inst);
        return true;
    }
    nint helperDc;
    static void Vsync(int n) { var f = (delegate* unmanaged<int, int>)W32.wglGetProcAddress("wglSwapIntervalEXT"); if (f != null) f(n); }
    static void Format(nint dc)
    {
        var p = new W32.PFD { Size = (ushort)sizeof(W32.PFD), Ver = 1, Flags = 0x25 | 0x8000, Color = 32 };   // window, OpenGL, two buffers, composition
        W32.SetPixelFormat(dc, W32.ChoosePixelFormat(dc, ref p), ref p);
    }

    public override List<View> Monitors()
    {
        var l = new List<View>();
        W32.EnumDisplayMonitors(0, 0, (m, dc, r, x) =>
        {
            var i = new W32.MONINFO { Size = sizeof(W32.MONINFO) }; if (!W32.GetMonitorInfoW(m, ref i)) return true;
            var d = new W32.DEVMODE { Size = (ushort)sizeof(W32.DEVMODE) }; W32.EnumDisplaySettingsW(i.Dev, -1, ref d);
            uint dx = 96, dy; if (W32.GetDpiForMonitor(m, 0, out dx, out dy) != 0) dx = 96;
            l.Add(new View { Id = new string(i.Dev, 0, 32).TrimEnd('\0'), X = i.Mon.L, Y = i.Mon.T, W = i.Mon.R - i.Mon.L, H = i.Mon.B - i.Mon.T, Main = (i.Flags & 1) != 0, WX = i.Work.L, WY = i.Work.T, WW = i.Work.R - i.Work.L, WH = i.Work.B - i.Work.T, Hz = d.Hz > 1 ? (int)d.Hz : 60, Scale = dx / 96f });
            return true;
        }, 0);
        // YAMATO_SCREEN=\\.\DISPLAY1: only this monitor, for a live check that must leave the other ones alone
        if (Environment.GetEnvironmentVariable("YAMATO_SCREEN") is string only && l.Exists(v => v.Id == only)) l.RemoveAll(v => v.Id != only);
        l.Sort((a, b) => a.Main == b.Main ? a.X.CompareTo(b.X) : a.Main ? -1 : 1); return l;
    }

    /* ------------------------------------------------ behind the icons ------------------------------------------------ */
    nint progman, worker; bool raised;   // raised: Windows 11 24H2 and newer, everything lives inside Progman
    nint FindLayer()
    {
        progman = W32.FindWindowW("Progman", null); if (progman == 0) return 0;
        raised = W32.Build >= 26100;
        W32.SendMessageTimeoutW(progman, 0x052C, 0xD, 1, 0, 1000, out _); W32.SendMessageTimeoutW(progman, 0x052C, 0, 0, 0, 1000, out _);
        nint w = raised ? W32.FindWindowExW(progman, 0, "WorkerW", null) : 0;
        // Windows 10 (and 11 before 24H2): the layer is the next WorkerW behind the window with the icons. Explorer has other WorkerW windows too, hidden or without a size: those are passed over
        if (w == 0) W32.EnumWindows((t, l) =>
        {
            if (W32.FindWindowExW(t, 0, "SHELLDLL_DefView", null) == 0) return true;
            for (nint n = t; (n = W32.FindWindowExW(0, n, "WorkerW", null)) != 0;) if (W32.IsWindowVisible(n) && W32.GetWindowRect(n, out W32.RECT r) && r.R - r.L > 64 && r.B - r.T > 64) { w = n; break; }
            return w == 0;
        }, 0);
        if (w == 0) w = W32.FindWindowExW(progman, 0, "WorkerW", null);
        string bad = w != 0 ? "" : W32.Animations ? "none" : "animations";
        if (bad != LayerError) { LayerError = bad; if (bad != "") Log.Add("the layer behind the icons was not found" + (bad == "animations" ? ": \"Show animations in Windows\" is off" : "")); }
        return w;
    }
    public override void Open(View v)
    {
        if (worker == 0 || !W32.IsWindow(worker)) worker = FindLayer();
        if (worker == 0) return;
        var p = new W32.POINT { X = v.X, Y = v.Y }; W32.ScreenToClient(worker, ref p);
        v.Wnd = W32.CreateWindowExW(EX, "YamatoCoreWnd", "Yamato Core", CHILD | VISIBLE | CLIPS, p.X, p.Y, v.W, v.H, worker, 0, W32.GetModuleHandleW(null), 0);
        if (v.Wnd == 0) { Log.Add("no window: error " + Marshal.GetLastPInvokeError()); return; }
        W32.SetWindowPos(v.Wnd, 0, p.X, p.Y, v.W, v.H, 0x10);
        v.Dc = W32.GetDC(v.Wnd); byWnd[v.Wnd] = v;
        if (dx.Ok) { W32.wglMakeCurrent(helperDc, rc); Dx.Chain c = dx.Make(v.Wnd, v.W, v.H); if (c != null) { chains[v] = c; return; } }
        Format(v.Dc); Current(v); Vsync(0);
    }
    readonly Dx dx = new(); readonly Dictionary<View, Dx.Chain> chains = new();
    public override uint Fb(View v) => chains.TryGetValue(v, out Dx.Chain c) ? c.Out.Fb : 0;
    public override void Close(View v) { if (v.Wnd == 0) return; CloseOver(v); byWnd.Remove(v.Wnd); if (chains.Remove(v, out Dx.Chain ch)) { W32.wglMakeCurrent(helperDc, rc); dx.Free(ch); } W32.wglMakeCurrent(helperDc, rc); W32.ReleaseDC(v.Wnd, v.Dc); if (W32.IsWindow(v.Wnd)) W32.DestroyWindow(v.Wnd); if (v == panel) { panel = null; panelWnd = 0; } v.Wnd = v.Dc = 0; }
    public override string Where(View v)
    {
        if (v.Wnd == 0) return "no window"; var s = new System.Text.StringBuilder();
        for (nint h = W32.GetParent(v.Wnd); h != 0; h = W32.GetParent(h)) s.Append(" in ").Append(W32.Class(h));
        nint par = W32.GetParent(v.Wnd), top = par; while (top != 0 && W32.GetParent(top) != 0) top = W32.GetParent(top);
        var order = new List<string>(); for (nint h = W32.GetWindow(top, 5); h != 0; h = W32.GetWindow(h, 2)) order.Add(W32.Class(h) + (h == par ? "*" : "") + (W32.IsWindowVisible(h) ? "" : "(hidden)"));   // children of the top window, the first is in front
        return $"build {W32.Build}, raised {raised}, window{s}; in {W32.Class(top)} from the front: {string.Join(", ", order)}; visible {W32.IsWindowVisible(v.Wnd)}";
    }
    public override uint ScreenPixel(int x, int y) { nint dc = W32.GetDC(0); uint c = W32.GetPixel(dc, x, y); W32.ReleaseDC(0, dc); return c == 0xFFFFFFFF ? c : (c & 0xFF) << 16 | (c & 0xFF00) | (c >> 16 & 0xFF); }
    public override void Current(View v) => W32.wglMakeCurrent(v == null || v.Dc == 0 || chains.ContainsKey(v) ? helperDc : v.Dc, rc);
    public override void Swap(View v) { if (chains.TryGetValue(v, out Dx.Chain c)) dx.Show(c); else W32.SwapBuffers(v.Dc); }
    public override void Pump(double ms)
    {
        while (W32.PeekMessageW(out W32.MSG m, 0, 0, 0, 1)) { if (m.M == 0x12) { Quit = true; return; } W32.TranslateMessage(ref m); W32.DispatchMessageW(ref m); }
        Drain(); if (ms < .2) return;
        long due = -(long)(ms * 10000); W32.SetWaitableTimer(timer, ref due, 0, 0, 0, false);
        nint t = timer; W32.MsgWaitForMultipleObjectsEx(1, &t, 0xFFFFFFFF, 0x4FF, 4);
    }
}
