using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Yamato;

static unsafe partial class W32
{
    [StructLayout(LayoutKind.Sequential)] public struct ABD { public int Cb; public nint H; public uint Msg, Edge; public RECT Rc; public nint Lp; }
    [StructLayout(LayoutKind.Sequential)] public struct TME { public int Cb; public uint Flags; public nint H; public uint Hover; }
    [StructLayout(LayoutKind.Sequential)] public struct THUMB { public uint Flags; public RECT Dest, Src; public byte Opacity; public int Visible, ClientOnly; }
    [DllImport("shell32.dll")] public static extern nint SHAppBarMessage(uint m, ref ABD d);
    [DllImport(U)] public static extern bool TrackMouseEvent(ref TME t);
    [DllImport(U)] public static extern int SetWindowRgn(nint h, nint rgn, bool redraw);
    [DllImport(G)] public static extern nint CreateRectRgn(int a, int b, int c, int d);
    [DllImport(G)] public static extern int CombineRgn(nint d, nint a, nint b, int mode);
    [DllImport(G)] public static extern bool DeleteObject(nint o);
    [DllImport(U)] public static extern nint MonitorFromPoint(POINT p, uint f);
    [DllImport(U)] public static extern bool IsZoomed(nint h);
    [DllImport("dwmapi.dll")] public static extern int DwmRegisterThumbnail(nint dest, nint src, out nint th);
    [DllImport("dwmapi.dll")] public static extern int DwmUnregisterThumbnail(nint th);
    [DllImport("dwmapi.dll")] public static extern int DwmUpdateThumbnailProperties(nint th, ref THUMB p);
    [DllImport("dwmapi.dll")] public static extern int DwmQueryThumbnailSourceSize(nint th, out POINT size);
}

/// <summary>Windows: the windows over everything (dock, top bar, their menus). Each is a tool window that never takes the keyboard, always on top,
/// with a see-through picture (DirectComposition). A region says where the mouse belongs to it; the band of the dock / bar is kept free from maximized windows (an app bar).</summary>
sealed unsafe partial class Win
{
    readonly Dictionary<nint, View> overs = new(); uint abMsg; volatile int[] overRects = Array.Empty<int>(); volatile View watch; bool tracking; nint trackWnd;
    readonly Dictionary<View, Dictionary<nint, nint>> thumbs = new();
    readonly Dictionary<View, string> shapes = new();
    WinTasks tasks;
    public override TaskSys Tasks() => tasks ??= new WinTasks(this);

    public override bool OpenOver(View v)
    {
        if (!dx.Ok || v.Mon == null) return false;
        if (abMsg == 0) abMsg = W32.RegisterWindowMessageW("YamatoCoreAppBar");
        const uint EXO = 0x08000000 | 0x80 | 0x8 | 0x00200000;   // never active, tool window (no taskbar, no Alt+Tab), topmost, no redirection bitmap (only the composition shows)
        v.Wnd = W32.CreateWindowExW(EXO, "YamatoCoreWnd", "Yamato Core " + v.Kind, POPUP, v.X, v.Y, Math.Max(1, v.W), Math.Max(1, v.H), 0, 0, W32.GetModuleHandleW(null), 0);
        if (v.Wnd == 0) { Log.Add("no window over everything: error " + Marshal.GetLastPInvokeError()); return false; }
        W32.SetWindowRgn(v.Wnd, W32.CreateRectRgn(0, 0, 0, 0), false);
        W32.wglMakeCurrent(helperDc, rc); Dx.Chain c = dx.Make(v.Wnd, v.W, v.H, true);
        if (c == null) { W32.DestroyWindow(v.Wnd); v.Wnd = 0; return false; }
        chains[v] = c; v.Dc = W32.GetDC(v.Wnd); byWnd[v.Wnd] = v; overs[v.Wnd] = v; v.Over = true; v.Shown = true;
        Place(v); Rects(); return true;
    }
    /// <summary>the band of an app bar (top / bottom of its monitor), then the window: the top bar under the top edge, the dock with its bottom on the band's bottom</summary>
    public override void Place(View v)
    {
        if (v.Wnd == 0) return; View m = v.Mon; int x = v.X, y = v.Y;
        if (v.Edge != 0)
        {
            var d = new W32.ABD { Cb = sizeof(W32.ABD), H = v.Wnd, Msg = abMsg, Edge = (uint)v.Edge };
            if (!abOn.Contains(v.Wnd)) { W32.SHAppBarMessage(0, ref d); abOn.Add(v.Wnd); WinTasks.RecordAppBar(v.Wnd, true); tasks?.EnsureGuard(); }   // ABM_NEW
            d.Rc = new W32.RECT { L = m.X, T = m.Y, R = m.X + m.W, B = m.Y + m.H }; if (v.Edge == 1) d.Rc.B = d.Rc.T + v.Band; else d.Rc.T = d.Rc.B - v.Band;
            W32.SHAppBarMessage(2, ref d); if (v.Edge == 1) d.Rc.B = d.Rc.T + v.Band; else d.Rc.T = d.Rc.B - v.Band;   // QUERYPOS: the system moves it (e.g. above the Windows taskbar)
            W32.SHAppBarMessage(3, ref d); x = m.X; y = v.Edge == 1 ? d.Rc.T : d.Rc.B - v.H;                          // SETPOS
        }
        else if (abOn.Remove(v.Wnd)) { var d = new W32.ABD { Cb = sizeof(W32.ABD), H = v.Wnd }; W32.SHAppBarMessage(1, ref d); WinTasks.RecordAppBar(v.Wnd, false); }   // ABM_REMOVE: no band any more
        if (v.Edge == 0 && v.Kind == "dock") { var w = Work(m); x = m.X; y = w.y + w.h - v.H; }
        v.X = x; v.Y = y; W32.SetWindowPos(v.Wnd, -1, x, y, v.W, v.H, v.Shown ? 0x50u : 0x10u);   // topmost, no activate (+ show)
    }
    readonly HashSet<nint> abOn = new();
    public override (int x, int y, int w, int h) Work(View mon)
    {
        var p = new W32.POINT { X = mon.X + mon.W / 2, Y = mon.Y + mon.H / 2 }; var i = new W32.MONINFO { Size = sizeof(W32.MONINFO) };
        return W32.GetMonitorInfoW(W32.MonitorFromPoint(p, 2), ref i) ? (i.Work.L, i.Work.T, i.Work.R - i.Work.L, i.Work.B - i.Work.T) : (mon.WX, mon.WY, mon.WW, mon.WH);
    }
    public override void Shape(View v, float[] r)
    {
        if (v.Wnd == 0) return; var s = new System.Text.StringBuilder(); var ints = new List<int>();
        for (int i = 0; i + 3 < r.Length; i += 4) { int a = (int)MathF.Floor(r[i] * v.Scale), b = (int)MathF.Floor(r[i + 1] * v.Scale), c = (int)MathF.Ceiling((r[i] + r[i + 2]) * v.Scale), d = (int)MathF.Ceiling((r[i + 1] + r[i + 3]) * v.Scale); if (c <= a || d <= b) continue; ints.Add(a); ints.Add(b); ints.Add(c); ints.Add(d); s.Append(a).Append(',').Append(b).Append(',').Append(c).Append(',').Append(d).Append(';'); }
        string k = s.ToString(); if (shapes.TryGetValue(v, out string old) && old == k) return; shapes[v] = k;
        nint rgn = W32.CreateRectRgn(0, 0, 0, 0); for (int i = 0; i < ints.Count; i += 4) { nint p = W32.CreateRectRgn(ints[i], ints[i + 1], ints[i + 2], ints[i + 3]); W32.CombineRgn(rgn, rgn, p, 2); W32.DeleteObject(p); }
        W32.SetWindowRgn(v.Wnd, rgn, false); Rects();   // the window owns the region now
    }
    /// <summary>for the mouse hook: every place on the screen a window over everything takes the mouse</summary>
    void Rects()
    {
        var l = new List<int>();
        foreach (View v in overs.Values) if (v.Shown && shapes.TryGetValue(v, out string s)) foreach (string q in s.Split(';', StringSplitOptions.RemoveEmptyEntries)) { string[] n = q.Split(','); l.Add(v.X + int.Parse(n[0])); l.Add(v.Y + int.Parse(n[1])); l.Add(v.X + int.Parse(n[2])); l.Add(v.Y + int.Parse(n[3])); }
        overRects = l.ToArray(); overSet = new HashSet<nint>(overs.Keys);
    }
    volatile HashSet<nint> overSet = new();   // the mouse thread reads only this copy
    bool InOver(W32.POINT p) { int[] r = overRects; for (int i = 0; i + 3 < r.Length; i += 4) if (p.X >= r[i] && p.Y >= r[i + 1] && p.X < r[i + 2] && p.Y < r[i + 3]) return true; return false; }
    public override void Show(View v, bool on)
    {
        if (v.Wnd == 0 || v.Shown == on) return; v.Shown = on;
        if (on) { Place(v); } else W32.ShowWindow(v.Wnd, 0);
        Rects();
    }
    public override void Watch(View v) => watch = v;

    /* ------------------------------------------------ live pictures of other windows (the system draws them into ours) ------------------------------------------------ */
    Dictionary<nint, nint> ThumbsOf(View v) { if (!thumbs.TryGetValue(v, out var d)) thumbs[v] = d = new(); return d; }
    public override (int w, int h) ThumbSize(View v, nint src)
    {
        if (v.Wnd == 0) return (0, 0); var d = ThumbsOf(v);
        if (!d.TryGetValue(src, out nint th)) { if (W32.DwmRegisterThumbnail(v.Wnd, src, out th) != 0) return (0, 0); d[src] = th; var p = new W32.THUMB { Flags = 8, Visible = 0 }; W32.DwmUpdateThumbnailProperties(th, ref p); }
        return W32.DwmQueryThumbnailSourceSize(th, out W32.POINT s) == 0 ? (s.X, s.Y) : (0, 0);
    }
    public override void Thumbs(View v, List<(nint src, float x, float y, float w, float h)> l)
    {
        var d = ThumbsOf(v); var keep = new HashSet<nint>();
        foreach (var t in l)
        {
            ThumbSize(v, t.src); if (!d.TryGetValue(t.src, out nint th)) continue; keep.Add(t.src);
            var p = new W32.THUMB { Flags = 1 | 4 | 8 | 0x10, Opacity = 255, Visible = 1, ClientOnly = 0, Dest = new W32.RECT { L = (int)(t.x * v.Scale), T = (int)(t.y * v.Scale), R = (int)((t.x + t.w) * v.Scale), B = (int)((t.y + t.h) * v.Scale) } };
            W32.DwmUpdateThumbnailProperties(th, ref p);
        }
        foreach (var k in new List<nint>(d.Keys)) if (!keep.Contains(k)) { W32.DwmUnregisterThumbnail(d[k]); d.Remove(k); }
    }
    void CloseOver(View v)
    {
        if (!overs.Remove(v.Wnd)) return;
        if (abOn.Remove(v.Wnd)) { var d = new W32.ABD { Cb = sizeof(W32.ABD), H = v.Wnd }; W32.SHAppBarMessage(1, ref d); WinTasks.RecordAppBar(v.Wnd, false); }
        if (thumbs.Remove(v, out var t)) foreach (nint th in t.Values) W32.DwmUnregisterThumbnail(th);
        shapes.Remove(v); if (watch == v) watch = null; Rects();
    }

    /* ------------------------------------------------ the mouse of these windows: ordinary window messages ------------------------------------------------ */
    bool OverMsg(View o, nint h, uint m, nint w, nint l, ref nint r)
    {
        float x = (short)(l & 0xFFFF) / o.Scale, y = (short)(l >> 16 & 0xFFFF) / o.Scale;
        if (m == abMsg && abMsg != 0) { if (w == 1) Command("abpos"); else if (w == 2) { o.Mon.Full = l != 0; Command("full"); } r = 0; return true; }   // the work area moved / a program went full screen
        switch (m)
        {
            case 0x21: r = 3; return true;                                                    // MA_NOACTIVATE: a click never takes the keyboard from the program in front
            case 0x20: W32.SetCursor(Shape(cursor)); r = 1; return true;
            case 0x200:
                if (!tracking || trackWnd != h) { var t = new W32.TME { Cb = sizeof(W32.TME), Flags = 2, H = h }; W32.TrackMouseEvent(ref t); tracking = true; trackWnd = h; }
                Add(o, Ev.Move, x, y, 0); return true;
            case 0x2A3: if (trackWnd == h) tracking = false; Add(o, Ev.Leave, 0, 0, 0); return true;
            case 0x201: W32.SetCapture(h); Add(o, Ev.Down, x, y, 0); return true;
            case 0x202: W32.ReleaseCapture(); Add(o, Ev.Up, x, y, 0); return true;
            case 0x204: return true;
            case 0x205: Add(o, Ev.Right, x, y, 0); return true;
            case 0x207: Add(o, Ev.Middle, x, y, 0); return true;
            case 0x20A: { var p = new W32.POINT { X = (short)(l & 0xFFFF), Y = (short)(l >> 16 & 0xFFFF) }; W32.ScreenToClient(h, ref p); Add(o, Ev.Wheel, p.X / o.Scale, p.Y / o.Scale, (short)(w >> 16 & 0xFFFF) / 120); return true; }
            case 0x1F: Add(o, Ev.Up, -1, -1, 1); return true;                                  // WM_CANCELMODE: the capture is gone
        }
        return false;
    }
    /// <summary>twice a second: which monitor a program in front fills completely (a game, a film; a maximized window does not count)</summary>
    void Fulls(List<View> views)
    {
        nint fg = W32.GetForegroundWindow(); if (fg != 0) { nint root = W32.GetAncestor(fg, 2); if (root != 0) fg = root; }
        W32.RECT r = default; string cl = fg != 0 ? W32.Class(fg) : "";
        bool ok = fg != 0 && !overs.ContainsKey(fg) && fg != panelWnd && W32.IsWindowVisible(fg) && !W32.IsZoomed(fg) && !Desk(cl) && cl is not ("Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Windows.UI.Core.CoreWindow") && W32.GetWindowRect(fg, out r);
        bool changed = false;
        foreach (View v in views) { bool f = ok && r.L <= v.X && r.T <= v.Y && r.R >= v.X + v.W && r.B >= v.Y + v.H; if (f != v.Full) { v.Full = f; changed = true; } }
        if (changed) Command("full");
    }
    /// <summary>Explorer was started again: every app bar is lost</summary>
    void BarsAgain() { abOn.Clear(); foreach (View v in overs.Values) if (v.Edge != 0) Place(v); }
}
