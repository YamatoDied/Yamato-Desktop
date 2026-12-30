using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace Yamato;

static unsafe partial class W32
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct NID { public int Size; public nint Wnd; public uint Id, Flags, Msg; public nint Icon; public fixed char Tip[128]; public uint State, Mask; public fixed char Info[256]; public uint Ver; public fixed char Title[64]; public uint InfoFlags; public Guid G; public nint Big; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct OFN { public int Size; public nint Own, Inst; public char* Filter; public nint cf; public uint mc, fi; public char* File; public uint Max; public nint ft; public uint mft; public nint dir, title; public uint Flags; public ushort fo, fe; public nint def, data, hook, tmpl, res; public uint r2, ex; }
    [DllImport("shell32.dll")] public static extern bool Shell_NotifyIconW(uint m, ref NID d);
    [DllImport("comdlg32.dll")] public static extern bool GetOpenFileNameW(ref OFN o);
    [StructLayout(LayoutKind.Sequential)] public struct BROWSEINFO { public nint Owner, Root; public char* Display; public char* Title; public uint Flags; public nint Fn, Lp; public int Image; }
    [DllImport("shell32.dll")] public static extern nint SHBrowseForFolderW(ref BROWSEINFO b);
    [DllImport("shell32.dll")] public static extern bool SHGetPathFromIDListW(nint pidl, char* path);
    [DllImport("ole32.dll")] public static extern void CoTaskMemFree(nint p);
    [DllImport(U)] public static extern nint LoadIconW(nint i, nint n);
    [DllImport(U)] public static extern nint CreatePopupMenu();
    [DllImport(U)] public static extern bool DestroyMenu(nint m);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern bool AppendMenuW(nint m, uint f, nint id, string s);
    [DllImport(U)] public static extern int TrackPopupMenu(nint m, uint f, int x, int y, int r, nint h, nint rc);
    [DllImport(U)] public static extern nint SetCapture(nint h);
    [DllImport(U)] public static extern bool ReleaseCapture();
    [DllImport(U)] public static extern bool OpenClipboard(nint h);
    [DllImport(U)] public static extern bool CloseClipboard();
    [DllImport(U)] public static extern nint GetClipboardData(uint f);
    [DllImport(K)] public static extern char* GlobalLock(nint h);
    [DllImport(K)] public static extern bool GlobalUnlock(nint h);
    [DllImport(K)] public static extern nint GlobalAlloc(uint f, nuint n);
    [DllImport(K)] public static extern nint GlobalFree(nint h);
    [DllImport("user32.dll")] public static extern bool EmptyClipboard();
    [DllImport("user32.dll")] public static extern nint SetClipboardData(uint f, nint h);
    [DllImport(K)] public static extern bool GetSystemPowerStatus(byte* p);
    [DllImport(K)] public static extern nint OpenProcess(uint a, bool i, uint pid);
    [DllImport(K)] public static extern bool CloseHandle(nint h);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(nint h, int a, ref int v, int n);
    [DllImport(U, SetLastError = true)] public static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);
    [DllImport(U)] public static extern bool UnregisterHotKey(nint hWnd, int id);
    [DllImport("wtsapi32.dll")] public static extern bool WTSRegisterSessionNotification(nint hWnd, uint dwFlags);
    [DllImport("wtsapi32.dll")] public static extern bool WTSUnRegisterSessionNotification(nint hWnd);
}

/// <summary>Windows: the mouse over the widgets (they lie behind the desktop icons, so Windows gives the mouse to the desktop), the tray icon, the settings window</summary>
sealed unsafe partial class Win
{
    readonly Queue<(View v, Ev e, float x, float y, int n)> queue = new(); List<View> live = new(); W32.HookProc hookProc; nint hook, pad; uint taskbar, hookTid; Thread th, iconTh; int cursor; volatile int padKind;
    volatile bool suspended, sessionLocked, displayDirty, wtsReg, stopping; int gpuRecoveries, mouseWheelAcc; long lastGpuRecovery;
    public override bool Paused => suspended || sessionLocked;
    public override bool NeedsReset => displayDirty || (dx.DeviceLost && gpuRecoveries < 2);
    public override void AcknowledgeReset() => displayDirty = false;
    void Add(View v, Ev e, float x, float y, int n)
    {
        lock (queue) { if (e == Ev.Move && queue.Count > 0 && queue.Peek().e == Ev.Move && queue.Count == 1) queue.Clear(); queue.Enqueue((v, e, x, y, n)); if (queue.Count > 1) return; }
        W32.PostMessageW(helper, 0x8001, 0, 0);
    }
    void Drain() { while (true) { (View v, Ev e, float x, float y, int n) q; lock (queue) { if (queue.Count == 0) return; q = queue.Dequeue(); } Input(q.v, q.e, q.x, q.y, q.n); } }

    void StartInput(nint inst)
    {
        taskbar = W32.RegisterWindowMessageW("TaskbarCreated"); Tray(0);
        try { wtsReg = W32.WTSRegisterSessionNotification(helper, 0); } catch (Exception) { wtsReg = false; }
        if (SafeMode) return;
        th = new Thread(() =>
        {
            hookTid = W32.GetCurrentThreadId();
            hookProc = Hook; hook = W32.SetWindowsHookExW(14, hookProc, W32.GetModuleHandleW(null), 0); if (hook == 0) { Log.Add("no mouse hook"); return; }
            keyProc = KeyHook; khook = W32.SetWindowsHookExW(13, keyProc, W32.GetModuleHandleW(null), 0); if (khook == 0) Log.Add("no keyboard hook");
            pad = W32.CreateWindowExW(0x8080088, "YamatoCoreWnd", "", POPUP, -500, -500, 64, 64, 0, 0, inst, 0); W32.SetLayeredWindowAttributes(pad, 0, 1, 2);   // an invisible window under the pointer: gives Windows the hand cursor
            while (W32.GetMessageW(out W32.MSG m, 0, 0, 0) > 0) W32.DispatchMessageW(ref m);
            if (pad != 0) { W32.DestroyWindow(pad); pad = 0; }
        }) { IsBackground = true, Name = "mouse" }; th.Start();
        iconTh = new Thread(Icons) { IsBackground = true, Name = "icons" }; iconTh.Start();
    }

    /* ------------------------------------------------ the hook: it only compares numbers ------------------------------------------------ */
    View inside, held; bool heldRight;
    View At(int x, int y) { foreach (View v in live) if (x >= v.X && y >= v.Y && x < v.X + v.W && y < v.Y + v.H) return v; return null; }
    static bool Desk(string c) => c is "SysListView32" or "SHELLDLL_DefView" or "WorkerW" or "Progman" or "YamatoCoreWnd";
    bool OverDesk(W32.POINT p)
    {
        nint w = W32.WindowFromPoint(p);
        if (w == pad) { W32.SetWindowLongPtrW(pad, -20, 0x80800A8); w = W32.WindowFromPoint(p); W32.SetWindowLongPtrW(pad, -20, 0x8080088); }
        return w != 0 && w != panelWnd && !overSet.Contains(w) && Desk(W32.Class(w));
    }
    nint Hook(int code, nint wp, nint lp)
    {
        if (code >= 0) try { if (Mouse((int)wp, (W32.MSLL*)lp)) return 1; } catch (Exception) { held = null; }
        return W32.CallNextHookEx(hook, code, wp, lp);
    }
    /* ------------------------------------------------ the keyboard: the Windows key alone opens our list of programs; the keys of an open list go to it ------------------------------------------------ */
    [StructLayout(LayoutKind.Sequential)] struct KB { public uint Vk, Scan, Flags, Time; public nint X; }
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern short GetKeyState(int vk);
    [DllImport("user32.dll")] static extern nint GetKeyboardLayout(uint th);
    [DllImport("user32.dll")] static extern int ToUnicodeEx(uint vk, uint scan, byte* state, char* buf, int n, uint flags, nint hkl);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint f, nint x);
    W32.HookProc keyProc; nint khook; volatile View winKeyV, keysV; bool winHeld, winOther, altSpace;
    volatile bool winKeyOptIn, altSpaceOptIn;
    const int HK_PALETTE = 1, HK_QUICKPANEL = 2, HK_EDIT = 3; bool regPalette, regQuickPanel, regEdit; string palSpec = "", qpSpec = "";
    public override void WinKey(View v) => winKeyV = v;
    public override bool CtrlHeld => GetAsyncKeyState(0x11) < 0;
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    public override bool LeftHeld => GetAsyncKeyState(GetSystemMetrics(23) != 0 ? 2 : 1) < 0;   // 23: the buttons are swapped, and the state is that of the real button
    public override bool FullFront() => FullInFront();
    public override void SetHotkeys(bool winKey, bool altSpace, string palette, string quickPanel, string edit)
    {
        if (TestDirectory != null) return;
        winKeyOptIn = winKey; altSpaceOptIn = altSpace;
        if (helper == 0) return;
        if (regPalette) { W32.UnregisterHotKey(helper, HK_PALETTE); regPalette = false; }
        if (regQuickPanel) { W32.UnregisterHotKey(helper, HK_QUICKPANEL); regQuickPanel = false; }
        if (regEdit) { W32.UnregisterHotKey(helper, HK_EDIT); regEdit = false; }
        palSpec = palette ?? ""; qpSpec = quickPanel ?? "";
        PaletteError = QuickPanelError = EditError = "";
        if (SafeMode) return;
        regPalette = RegisterNamedHotkey(HK_PALETTE, palSpec, out PaletteError);
        if (!regPalette && string.Equals(palSpec, "Alt+Space", StringComparison.OrdinalIgnoreCase)) regPalette = RegisterNamedHotkey(HK_PALETTE, "Ctrl+Alt+Y", out _);   // other launchers like it too: the search must stay reachable
        regQuickPanel = RegisterNamedHotkey(HK_QUICKPANEL, qpSpec, out QuickPanelError);
        regEdit = RegisterNamedHotkey(HK_EDIT, edit, out EditError);
    }
    bool RegisterNamedHotkey(int id, string spec, out string error)
    {
        error = ""; if (string.IsNullOrWhiteSpace(spec)) return false;
        if (!ParseHotkey(spec, out uint mod, out uint vk)) { error = "invalid"; Log.Add($"hotkey {spec} invalid"); return false; }
        if (W32.RegisterHotKey(helper, id, mod | 0x4000, vk)) return true;
        int err = Marshal.GetLastPInvokeError();
        error = err == 1409 ? "conflict" : "error:" + err;
        Log.Add($"hotkey {spec} conflict ({error})");
        return false;
    }
    public override bool TestHotkey(string spec)
    {
        if (!ParseHotkey(spec, out uint mod, out uint vk)) return false;
        if (regPalette && string.Equals(spec?.Trim(), palSpec.Trim(), StringComparison.OrdinalIgnoreCase)) return true;
        if (regQuickPanel && string.Equals(spec?.Trim(), qpSpec.Trim(), StringComparison.OrdinalIgnoreCase)) return true;
        nint w = helper;
        if (!W32.RegisterHotKey(w, 99, mod | 0x4000, vk)) return false;
        W32.UnregisterHotKey(w, 99);
        return true;
    }
    public static bool ParseHotkey(string spec, out uint mod, out uint vk)
    {
        mod = 0; vk = 0; if (string.IsNullOrWhiteSpace(spec)) return false;
        foreach (string raw in spec.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string p = raw.ToUpperInvariant();
            if (p is "CTRL" or "CONTROL") mod |= 2;
            else if (p == "ALT") mod |= 1;
            else if (p == "SHIFT") mod |= 4;
            else if (p == "WIN") mod |= 8;
            else if (p.Length == 1 && p[0] is >= 'A' and <= 'Z') vk = p[0];
            else if (p.Length == 1 && p[0] is >= '0' and <= '9') vk = p[0];
            else if (p.Length >= 2 && p[0] == 'F' && int.TryParse(p.AsSpan(1), out int fn) && fn is >= 1 and <= 12) vk = (uint)(0x6F + fn);
            else vk = p switch { "SPACE" => 0x20, "TAB" => 0x09, "ENTER" or "RETURN" => 0x0D, "ESC" or "ESCAPE" => 0x1B, "LEFT" => 0x25, "UP" => 0x26, "RIGHT" => 0x27, "DOWN" => 0x28, _ => 0 };
        }
        return mod != 0 && vk != 0;
    }
    /// <summary>the window in front fills its whole monitor (a game, also a borderless one, a film): the Windows key is the system's there.
    /// Checked at the moment of the key itself: the "fullscreen" state of the monitor comes late or never for borderless games, and our list over a game made it stutter</summary>
    static bool FullInFront(bool here = false)   // here: only when the pointer is on that monitor too; a film on one screen must not switch off the search on the other
    {
        nint h = W32.GetForegroundWindow(); if (h == 0) return false; nint r = W32.GetAncestor(h, 2); if (r != 0) h = r;
        if (!W32.IsWindowVisible(h) || W32.IsZoomed(h)) return false;
        W32.GetWindowThreadProcessId(h, out uint pid); if (pid == (uint)Environment.ProcessId) return false;
        string c = W32.Class(h); if (c is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Windows.UI.Core.CoreWindow") return false;
        if (!W32.GetWindowRect(h, out W32.RECT w)) return false;
        var i = new W32.MONINFO { Size = sizeof(W32.MONINFO) };
        if (!W32.GetMonitorInfoW(W32.MonitorFromPoint(new W32.POINT { X = (w.L + w.R) / 2, Y = (w.T + w.B) / 2 }, 2), ref i)) return false;
        if (here && W32.GetCursorPos(out W32.POINT p) && (p.X < i.Mon.L || p.Y < i.Mon.T || p.X >= i.Mon.R || p.Y >= i.Mon.B)) return false;
        return w.L <= i.Mon.L && w.T <= i.Mon.T && w.R >= i.Mon.R && w.B >= i.Mon.B;
    }
    nint keysFront; long keysAt; readonly long[] eaten = new long[256];   // eaten: when this key last went to the open list and not to the program in front, 0 = it is not held
    public override void Keys(View v) { keysFront = W32.GetForegroundWindow(); keysAt = Environment.TickCount64; keysV = v; }
    /// <summary>another window came to the front (Alt+Tab, Start): what is typed now is meant for it and not for the open list</summary>
    public override bool FrontMoved()
    {
        if (keysV == null) return false; nint fg = W32.GetForegroundWindow(); if (fg == 0 || fg == keysFront) return false;
        W32.GetWindowThreadProcessId(fg, out uint pid); if (pid != (uint)Environment.ProcessId && Environment.TickCount64 - keysAt >= 700) return true;
        keysFront = fg; return false;   // the menu or the shortcut the list was opened from is just closing
    }
    nint KeyHook(int code, nint wp, nint lp)
    {
        if (code >= 0) try { if (Key((int)wp, (KB*)lp)) return 1; } catch (Exception err) { Log.Once("keyboard hook", err); }
        return W32.CallNextHookEx(khook, code, wp, lp);
    }
    bool Key(int m, KB* k)
    {
        bool down = m is 0x100 or 0x104, up = m is 0x101 or 0x105; uint vk = k->Vk;
        if (vk < 256 && eaten[vk] != 0)   // a key whose press the program in front never saw: it does not get the release or, after the list has closed, the repeats of a held Enter either
        {
            if (up) { eaten[vk] = 0; return true; }
            if (keysV == null) { bool held = Environment.TickCount64 - eaten[vk] < 1200; eaten[vk] = held ? Environment.TickCount64 : 0; if (held) return true; }
        }
        if ((k->Flags & 0x10) != 0) return down && keysV is { Kind: "pal" } iv && Typed(iv, k);   // injected (also our own keys): only the open search takes them, so the on-screen keyboard and remote control can type there
        if (vk is 0x5B or 0x5C)
        {
            if (!winKeyOptIn) { winHeld = winOther = false; return false; }
            if (down) { if (!winHeld) { winHeld = true; winOther = false; } return false; }
            if (!up) return false;
            bool alone = winHeld && !winOther; winHeld = false; View v = winKeyV;
            if (!alone || SafeMode || GetAsyncKeyState(0x11) < 0 || GetAsyncKeyState(0x12) < 0 || GetAsyncKeyState(0x10) < 0 || FullInFront()) return false;
            // a key between the Win key down and up keeps the Start menu shut (and with it the hidden Windows taskbar); then the Win key goes up as our own key
            keybd_event(0xE8, 0, 0, 0); keybd_event(0xE8, 0, 2, 0); keybd_event((byte)vk, 0, 1 | 2, 0);
            if (v != null) Add(v, Ev.Key, 0, 0, 100); else W32.PostMessageW(helper, 0x8002, 3, 0);
            return true;
        }
        if (winHeld) { if (down) winOther = true; return false; }
        // Alt+Space: opt-in search of Yamato (never in a game). A mask key keeps the program in front from opening its window menu when Alt goes up
        if (vk == 0x20 && up && altSpace && (k->Flags & 0x20) == 0) { altSpace = false; return true; }
        if (altSpaceOptIn && !SafeMode && vk == 0x20 && (k->Flags & 0x20) != 0 && GetAsyncKeyState(0x11) >= 0 && GetAsyncKeyState(0x10) >= 0 && (altSpace || !FullInFront(true)))
        {
            if (down && !altSpace)
            {
                altSpace = true; keybd_event(0xE8, 0, 0, 0); keybd_event(0xE8, 0, 2, 0);
                W32.PostMessageW(helper, 0x8002, 3, 0);
            }
            if (up) altSpace = false;
            return true;
        }
        View kv = keysV; return kv != null && down && Typed(kv, k);
    }
#if YAMATO_TESTS
    static bool Down(int vk) => Held?.Contains(vk) ?? GetAsyncKeyState(vk) < 0;
#else
    static bool Down(int vk) => GetAsyncKeyState(vk) < 0;
#endif
    /// <summary>a key pressed while a list is open; true = it went to the list</summary>
    bool Typed(View kv, KB* k)
    {
        uint vk = k->Vk; bool Eat() { if (vk < 256) eaten[vk] = Environment.TickCount64; return true; }
        if (kv.Kind == "qp" && vk != 0x1B) return false;
        bool pal = kv.Kind == "pal", ctrl = Down(0x11), alt = Down(0x12), shift = Down(0x10);
        if (pal && FrontMoved()) { keysV = null; Add(kv, Ev.Leave, 0, 0, 2); return false; }
        if (ctrl && !alt)   // Ctrl+V, Ctrl+Enter, Ctrl+Backspace, Ctrl+A, Ctrl+C
        {
            int cc = vk switch { 0x56 => 22, 0x0D => 10, 0x08 => 127, 0x41 => 1, 0x43 => 3, _ => 0 };
            if (cc != 0 && (pal && !shift || cc == 22)) { Add(kv, Ev.Char, 0, 0, cc); return Eat(); }
            return pal && !shift && vk is >= 0x30 and <= 0x5A && Eat();   // Ctrl+X or Ctrl+W must not cut a text or close a tab of the program behind the search
        }
        bool slip = false;
        if (alt && !ctrl)
        {
            if (!pal) return false;
            if (vk == 0x73) { Add(kv, Ev.Leave, 0, 0, 2); return Eat(); }   // Alt+F4 closes the search, not the program behind it
            slip = Environment.TickCount64 - keysAt < 1000 && vk is >= 0x30 and <= 0x5A or >= 0xBA and <= 0xE2; if (!slip) return false;   // the first letter came before Alt of Alt+Space went up
        }
        if (vk == 0xE7) { if (k->Scan < 32) return false; Add(kv, Ev.Char, 0, 0, (int)k->Scan); return Eat(); }   // a character without a key: the touch keyboard, emoji, remote control
        int key = vk switch { 0x1B => 6, 0x09 => 11, 0x25 => 1, 0x27 => 2, 0x26 => 7, 0x28 => 8, 0x24 => 3, 0x23 => 4, 0x2E => 5, 0x21 => 9, 0x22 => 10, _ => 0 };
        int ch = vk switch { 0x0D => 13, 0x08 => 8, _ => 0 };
        if (key == 0 && ch == 0 && vk is >= 0x20 and < 0x70 or >= 0xBA and <= 0xE2)
        {
            byte* st = stackalloc byte[256]; for (int i = 0; i < 256; i++) st[i] = 0;
            if (shift) st[0x10] = st[0xA0] = 0x80;
            if (ctrl && alt) { st[0x11] = st[0xA2] = 0x80; st[0x12] = st[0xA5] = 0x80; }
            if ((GetKeyState(0x14) & 1) != 0) st[0x14] = 1;
            char* b = stackalloc char[8]; nint hkl = GetKeyboardLayout(W32.GetWindowThreadProcessId(W32.GetForegroundWindow(), out _));
            if (ToUnicodeEx(vk, k->Scan, st, b, 8, 4, hkl) == 1 && b[0] >= 32) ch = b[0];
        }
        if (key == 0 && ch == 0) return false;
        if (key != 0) Add(kv, Ev.Key, 0, 0, key); else Add(kv, Ev.Char, 0, 0, ch);
        return Eat();   // the program in front does not get it
    }
    bool Mouse(int m, W32.MSLL* e)
    {
        W32.POINT p = e->P; if (winHeld && m is 0x201 or 0x204 or 0x207 or 0x20A) winOther = true; View wv = watch; if (wv != null && m is 0x201 or 0x204 or 0x207 && !InOver(p)) Add(wv, Ev.Leave, 0, 0, 2);   // a click outside closes a menu of the dock / the bar
        View v = held ?? At(p.X, p.Y); if (v == null) return false;
        if (held == null && v.Covered)   // a game or a window fills this monitor: nothing of ours is there, so no Windows calls at all on the way of every mouse move (each one waits for this hook)
        { if (inside != null) { Add(inside, Ev.Leave, 0, 0, 0); inside = null; } if (padOn) Pad(p, false); return false; }
        float x = (p.X - v.X) / v.Scale, y = (p.Y - v.Y) / v.Scale;
        if (held != null && !heldRight && m == 0x200) { View o = At(p.X, p.Y) ?? v; Add(o, Ev.Move, (p.X - o.X) / o.Scale, (p.Y - o.Y) / o.Scale, 0); held = o; Pad(p, true); return false; }
        if (m == 0x202 && held != null && !heldRight) { held = null; Add(v, Ev.Up, x, y, 0); return true; }
        if (m == 0x205 && heldRight) { held = null; heldRight = false; Add(v, Ev.Right, x, y, 0); return true; }
        bool over = Hit(v, x, y) != 0 && OverDesk(p) && !OnIcon(p);
        if (m == 0x200) { if (over) { if (inside != null && inside != v) Add(inside, Ev.Leave, 0, 0, 0); inside = v; Add(v, Ev.Move, x, y, 0); } else if (inside != null) { Add(inside, Ev.Leave, 0, 0, 0); inside = null; } Pad(p, over); return false; }
        if (!over) { if (m is 0x201 or 0x204) { Add(v, Ev.Leave, 0, 0, 1); if (m == 0x201 && OverDesk(p)) Add(v, Ev.Click, x, y, OnIcon(p) ? 0 : 1); } return false; }   // a click somewhere else closes the menu
        switch (m)
        {
            case 0x201: if (held == null) { held = v; heldRight = false; Add(v, Ev.Down, x, y, 0); } return true;
            case 0x204: if (held == null) { held = v; heldRight = true; } return true;
            case 0x20A:
                mouseWheelAcc += (short)(e->Data >> 16);
                int steps = mouseWheelAcc / 120;
                if (steps != 0) { mouseWheelAcc -= steps * 120; Add(v, Ev.Wheel, x, y, steps); }
                return true;
        }
        return false;
    }
    bool padOn; void Pad(W32.POINT p, bool over)
    {
        bool on = over && padKind != 0 && pad != 0; if (!on) { if (padOn) { padOn = false; W32.ShowWindow(pad, 0); } return; }
        W32.SetWindowPos(pad, -1, p.X - 32, p.Y - 32, 0, 0, padOn ? 0x11u : 0x51u); padOn = true;
    }
    static nint Shape(int k) => W32.LoadCursorW(0, k == 1 ? 32649 : k == 2 ? 32646 : 32512);
    public override void Cursor(int kind) { cursor = kind; padKind = panelWnd != 0 && inside == null ? 0 : kind; }

    /* ------------------------------------------------ an icon that lies on a widget wins ------------------------------------------------ */
    volatile int iconScans; public override int[] DeskIcons => icons; public override int IconScans => iconScans;
    volatile int[] icons = Array.Empty<int>(); bool OnIcon(W32.POINT p) { int[] r = icons; for (int i = 0; i + 3 < r.Length; i += 4) if (p.X >= r[i] && p.Y >= r[i + 1] && p.X < r[i + 2] && p.Y < r[i + 3]) return true; return false; }
    void Icons()
    {
        Com.CoInitializeEx(0, 0);
        nint uia = Com.New("ff48dba4-60ef-4201-aa87-54103eef594e", "30cbe57d-d9d0-452a-ab13-7ac5ac4825ee");
        nint cond = 0;
        if (uia != 0) ((delegate* unmanaged<nint, nint*, int>)Com.Fn(uia, 21))(uia, &cond);
        try
        {
            while (!Quit && !stopping)
            {
                try { if (!Paused && uia != 0 && cond != 0 && live.Exists(v => !v.Covered) && !FullInFront()) { int[] r = Scan(uia, cond); icons = r ?? Array.Empty<int>(); if (r != null) iconScans = iconScans + 1; } }
                catch (Exception err) { Log.Once("icons: uia scan", err); }
                for (int i = 0; i < 15 && !Quit && !stopping; i++) Thread.Sleep(100);
            }
        }
        finally { Com.Free(ref cond); Com.Free(ref uia); }
    }
    /// <summary>null = could not be read (Explorer is just building its desktop); empty = no icons, or they are switched off</summary>
    static int[] Scan(nint uia, nint cond)
    {
        nint dv = W32.FindWindowExW(W32.FindWindowW("Progman", null), 0, "SHELLDLL_DefView", null), w = 0;
        while (dv == 0 && (w = W32.FindWindowExW(0, w, "WorkerW", null)) != 0) dv = W32.FindWindowExW(w, 0, "SHELLDLL_DefView", null);
        nint lv = W32.FindWindowExW(dv, 0, "SysListView32", null);
        if (dv == 0 || lv == 0) return null;
        if (!W32.IsWindowVisible(lv)) return Array.Empty<int>();
        nint root = 0, arr = 0;
        try
        {
            if (((delegate* unmanaged<nint, nint, nint*, int>)Com.Fn(uia, 6))(uia, lv, &root) < 0 || root == 0) return null;
            if (((delegate* unmanaged<nint, int, nint, nint*, int>)Com.Fn(root, 6))(root, 2, cond, &arr) < 0 || arr == 0) return null;
            int len = 0;
            if (((delegate* unmanaged<nint, int*, int>)Com.Fn(arr, 3))(arr, &len) < 0) return null;
            int cap = Math.Min(len, 800);
            var l = new List<int>(cap * 4);
            for (int i = 0; i < cap; i++)
            {
                nint el = 0;
                if (((delegate* unmanaged<nint, int, nint*, int>)Com.Fn(arr, 4))(arr, i, &el) < 0 || el == 0) continue;
                W32.RECT rc = default;
                int hr = ((delegate* unmanaged<nint, W32.RECT*, int>)Com.Fn(el, 43))(el, &rc);
                Com.Free(ref el);
                if (hr >= 0 && rc.R > rc.L && rc.B > rc.T) { l.Add(rc.L); l.Add(rc.T); l.Add(rc.R); l.Add(rc.B); }
            }
            return l.ToArray();
        }
        finally { Com.Free(ref arr); Com.Free(ref root); }
    }

    /* ------------------------------------------------ messages: tray, settings window ------------------------------------------------ */
    nint panelWnd; View panel;
    public override void OpenPanel(View v, string title)
    {
        v.Wnd = panelWnd = W32.CreateWindowExW(0x40000, "YamatoCoreWnd", title, POPUP | CLIPS, v.X, v.Y, v.W, v.H, 0, 0, W32.GetModuleHandleW(null), 0); if (v.Wnd == 0) return;
        W32.Dress(v.Wnd, Theme.RadiusPanel * v.Scale, v.W, v.H);
        v.Dc = W32.GetDC(v.Wnd); Format(v.Dc); panel = v; byWnd[v.Wnd] = v; Current(v); Vsync(0); W32.ShowWindow(v.Wnd, 5); Front(v);
    }
    public override void Front(View v)
    {
        nint fg = W32.GetForegroundWindow(); uint a = W32.GetWindowThreadProcessId(fg, out _), b = W32.GetCurrentThreadId();
        bool attached = a != 0 && a != b && W32.AttachThreadInput(b, a, true);
        try { W32.SetWindowPos(v.Wnd, 0, 0, 0, 0, 0, 0x43); W32.SetForegroundWindow(v.Wnd); W32.SetFocus(v.Wnd); }
        finally { if (attached) W32.AttachThreadInput(b, a, false); }
    }
    bool Message(nint h, uint m, nint w, nint l, ref nint r)
    {
        if (h == pad) { if (m == 0x20) { W32.SetCursor(Shape(padKind)); r = 1; return true; } if (m == 0x21) { r = 3; return true; } return false; }
        if (h == helper)
        {
            if (m == 0x0312)
            {
                if (!SafeMode && !FullInFront(true))
                {
                    if ((int)w == HK_PALETTE) { if (palSpec.StartsWith("Alt+", StringComparison.OrdinalIgnoreCase)) { keybd_event(0xE8, 0, 0, 0); keybd_event(0xE8, 0, 2, 0); } Command("palette"); }   // the mask key: Alt going up must not open the menu of the program in front
                    else if ((int)w == HK_QUICKPANEL) Command("quickpanel");
                    else if ((int)w == HK_EDIT) Command("edit");
                }
                return true;
            }
            if (m == 0x0218)
            {
                if (w == 0x0004) { suspended = true; Log.Add("system suspend: pausing rendering & audio"); }
                else if (w is 0x0007 or 0x0012) { suspended = false; displayDirty = true; Log.Add("system resume: scheduling monitor rebuild"); }
                r = 1; return true;
            }
            if (m == 0x02B1)
            {
                if (w == 0x7) { sessionLocked = true; Log.Add("session locked: pausing rendering"); }
                else if (w == 0x8) { sessionLocked = false; displayDirty = true; Log.Add("session unlocked: resuming"); }
                return true;
            }
            if (m == 0x007E || (m == 0x001A && w == 0x002F)) { displayDirty = true; return false; }
            if (m == 0x8002) { Command(w == 1 ? "quit" : w == 2 ? "next" : w == 3 ? "palette" : w == 4 ? "quickpanel" : w == 5 ? "edit" : w == 6 ? "clean" : "panel"); return true; }
            if (m == 0x8003 && (l & 0xFFFF) is 0x202 or 0x400) { Command("quickpanel"); return true; }
            if (m == 0x8003 && (l & 0xFFFF) is 0x205 or 0x7B) { Menu(); return true; }
            if (m == 0x8003 && (l & 0xFFFF) == 0x405) { if (noticed != "") Command(noticed); return true; }   // a click on the notice
            if (m == taskbar && taskbar != 0) { Tray(0); return false; }
            if (m == 0x11) { r = 1; return true; }
            if (m == 0x16) { if (w != 0) Quit = true; return true; }
            return false;
        }
        if (overs.TryGetValue(h, out View ov)) return OverMsg(ov, h, m, w, l, ref r);
        if (panel == null || h != panelWnd) return false;
        float x = (short)(l & 0xFFFF) / panel.Scale, y = (short)(l >> 16 & 0xFFFF) / panel.Scale;
        switch (m)
        {
            case 0x84: { var p = new W32.POINT { X = (short)(l & 0xFFFF), Y = (short)(l >> 16 & 0xFFFF) }; W32.ScreenToClient(h, ref p); float a = p.X / panel.Scale, b = p.Y / panel.Scale; r = b < 62 && (panel.Ui == null || panel.Ui.At(a, b) < 0) ? 2 : 1; return true; }
            case 0x20: if ((l & 0xFFFF) == 1) { W32.SetCursor(Shape(cursor)); r = 1; return true; } return false;
            case 0x200: Add(panel, Ev.Move, x, y, 0); return true;
            case 0x201: W32.SetCapture(h); Add(panel, Ev.Down, x, y, 0); return true;
            case 0x202: W32.ReleaseCapture(); Add(panel, Ev.Up, x, y, 0); return true;
            case 0x20A: Add(panel, Ev.Wheel, 0, 0, (short)(w >> 16 & 0xFFFF) / 120); return true;
            case 0x102: Add(panel, Ev.Char, 0, 0, (int)w); return true;
            case 0x100: { int k = (int)w switch { 0x25 => 1, 0x27 => 2, 0x24 => 3, 0x23 => 4, 0x2E => 5, 0x1B => 6, 0x26 => 7, 0x28 => 8, 0x21 => 9, 0x22 => 10, 9 => GetKeyState(0x10) < 0 ? 12 : 11, _ => 0 }; if (k > 0) Add(panel, Ev.Key, 0, 0, k); return k > 0; }
            case 0x10: Add(panel, Ev.Key, 0, 0, 6); return true;
        }
        return false;
    }
    W32.NID Nid() { var d = new W32.NID { Size = sizeof(W32.NID), Wnd = helper, Id = 1, Flags = 7, Msg = 0x8003, Icon = W32.LoadIconW(W32.GetModuleHandleW(null), 32512) }; if (d.Icon == 0) d.Icon = W32.LoadIconW(0, 32512); "Yamato Core".AsSpan().CopyTo(new Span<char>(d.Tip, 128)); return d; }
    void Tray(uint what) { W32.NID d = Nid(); if (!W32.Shell_NotifyIconW(what, ref d) && what == 0) Log.Add("the tray icon was not added"); }
    string noticed = "";
    public override void Notice(string title, string words, string command)
    {
        W32.NID d = Nid(); d.Flags |= 0x10; d.InfoFlags = 0x84; noticed = command;   // with our own icon; Windows keeps it back while the user does not want to be disturbed
        static ReadOnlySpan<char> Fit(string s, int n) => s.AsSpan(0, Math.Min(s.Length, n - 1));
        Fit(title, 64).CopyTo(new Span<char>(d.Title, 64)); Fit(words, 256).CopyTo(new Span<char>(d.Info, 256));
        if (!W32.Shell_NotifyIconW(1, ref d)) Log.Add("the notice was not shown");
    }
    public Func<string, string, string> Word = (a, b) => a; public Func<string, bool> IsOn = _ => false;
    /// <summary>the tray menu: the commands of Commands.Tray, in their words; a switch (edit, clean, autostart) shows a check mark while it is on</summary>
    void Menu()
    {
        nint m = W32.CreatePopupMenu();
        string hk = string.IsNullOrWhiteSpace(palSpec) ? "" : " (" + palSpec + ")";
        var ids = Commands.Tray;
        for (int i = 0; i < ids.Length; i++)
        {
            if (ids[i] == "-") { W32.AppendMenuW(m, 0x800, 0, null); continue; }
            CommandDef d = Commands.Get(ids[i]); if (d == null) continue;
            bool check = ids[i] is "clean" or "edit" or "auto" && IsOn(ids[i]);
            string text = ids[i] == "clean" ? Word("Чистий стіл (сховати віджети)", "Clean desktop (hide widgets)") : ids[i] == "edit" ? Word(d.Ua, d.En) : ids[i] == "auto" ? Word("Запускати разом із Windows", "Start with Windows") : Word(d.Ua, d.En) + (ids[i] == "palette" ? hk : "");
            W32.AppendMenuW(m, check ? 8u : 0, i + 1, text);
        }
        W32.GetCursorPos(out W32.POINT p); W32.SetForegroundWindow(helper); int n = W32.TrackPopupMenu(m, 0x100, p.X, p.Y, 0, helper, 0); W32.DestroyMenu(m);
        if (n > 0 && n <= ids.Length && ids[n - 1] != "-") Command(ids[n - 1]);
    }

    /* ------------------------------------------------ twice a second ------------------------------------------------ */
    string sig = ""; int wait;
    public override bool Check(List<View> views)
    {
        if (Paused) return false;
        if (dx.DeviceLost)
        {
            long nowMs = Environment.TickCount64;
            if (nowMs - lastGpuRecovery > 60000) gpuRecoveries = 0;
            if (gpuRecoveries >= 2)
            {
                Log.Add("GPU recovery limit reached: disabling DXGI presenter for this session");
                if (helperDc != 0 && rc != 0) W32.wglMakeCurrent(helperDc, rc);
                foreach (Dx.Chain ch in chains.Values) dx.Free(ch);
                chains.Clear();
                dx.ClearDeviceLost();
                dx.Stop();
                displayDirty = false; sig = ""; return true;
            }
            if (nowMs - lastGpuRecovery >= 2000)
            {
                lastGpuRecovery = nowMs; gpuRecoveries++;
                Log.Add($"GPU recovery #{gpuRecoveries}: rebuilding DXGI/D3D11 presenter");
                if (helperDc != 0 && rc != 0) W32.wglMakeCurrent(helperDc, rc);
                foreach (Dx.Chain ch in chains.Values) dx.Free(ch);
                chains.Clear();
                dx.Stop();
                bool ok = dx.Start(n => W32.wglGetProcAddress(n));
                Log.Add(ok ? "GPU recovery: DXGI presenter restarted" : "GPU recovery failed: fallback OpenGL window");
                displayDirty = false; sig = ""; return true;
            }
            return false; // Backoff. Leave the loss pending until the next Check.
        }
        live = new List<View>(views); var now = Monitors(); string s = MonitorSig(now); if (sig == "") sig = s;
        bool lost = views.Count == 0 || views.Exists(v => v.Wnd == 0 || !W32.IsWindow(v.Wnd)) || worker == 0 || !W32.IsWindow(worker) || !W32.IsWindowVisible(worker);
        if (displayDirty || s != sig) { displayDirty = false; sig = s; wait = 0; return true; }
        if (lost && --wait < 0) { wait = 4; worker = 0; return true; }   // Explorer built the desktop again (it was restarted, a theme was changed)
        var cover = new bool[now.Count]; var by = new string[now.Count];
        W32.EnumWindows((h, l) =>
        {
            if (h == worker || W32.Class(h) == "Progman") return false;   // the windows go from the front: what lies under the desktop (a game behind "Show desktop") covers nothing
            if (!W32.IsWindowVisible(h) || W32.IsIconic(h) || h == panelWnd) return true; long ex = W32.GetWindowLongPtrW(h, -20); if ((ex & 0x20) != 0 || (ex & 0x8000080) == 0x8000080) return true;   // clicks go through it / a helper window
            if (W32.DwmGetWindowAttribute(h, 14, out int cl, 4) == 0 && cl != 0) return true; if (W32.DwmGetWindowAttribute(h, 9, out W32.RECT r, 16) != 0 && !W32.GetWindowRect(h, out r)) return true;
            for (int i = 0; i < now.Count; i++) if (!cover[i] && r.L <= now[i].WX + 2 && r.T <= now[i].WY + 2 && r.R >= now[i].WX + now[i].WW - 2 && r.B >= now[i].WY + now[i].WH - 2 && !Desk(W32.Class(h)) && W32.Class(h) is not ("Shell_TrayWnd" or "Windows.UI.Core.CoreWindow" or "XamlExplorerHostIslandWindow")) { cover[i] = true; by[i] = W32.Class(h); }
            return true;
        }, 0);
        foreach (View v in views) { int i = now.FindIndex(n => n.Id == v.Id); bool c = i >= 0 && cover[i] && testData == null; if (v.Covered != c) Log.Add($"{v.Id} {(c ? "covered by " + by[i] : "open")}"); if (v.Covered && !c) v.Dirty = true; v.Covered = c; if (c) v.CoverBy = by[i]; }
        Fulls(views); return false;
    }
    public override bool Pointer(out int x, out int y) { bool ok = W32.GetCursorPos(out W32.POINT p); x = p.X; y = p.Y; return ok; }
    public override bool OnBattery { get { byte* p = stackalloc byte[12]; return W32.GetSystemPowerStatus(p) && p[0] == 0; } }
    const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public override bool Autostart
    {
        get { if (TestDirectory != null) return false; using var k = Registry.CurrentUser.OpenSubKey(RUN); return k?.GetValue("YamatoCore") is string s && System.IO.File.Exists(RunTarget(s)); }   // a line to a program that is gone starts nothing: that is "off"
        set { if (TestDirectory != null) return; using var k = Registry.CurrentUser.CreateSubKey(RUN); if (value) k.SetValue("YamatoCore", "\"" + Environment.ProcessPath + "\""); else k.DeleteValue("YamatoCore", false); }
    }
    /// <summary>the program an autostart line starts: "C:\a b\x.exe" --args, also without the quotes</summary>
    public static string RunTarget(string line)
    {
        line = (line ?? "").Trim(); if (line == "") return "";
        if (line[0] == '"') { int q = line.IndexOf('"', 1); return q > 0 ? line.Substring(1, q - 1) : ""; }
        int e = line.IndexOf(".exe", StringComparison.OrdinalIgnoreCase); return e > 0 ? line.Substring(0, e + 4) : line;
    }
    /// <summary>autostart is wanted but its program is gone (the folder was moved or rebuilt). A copy that runs from the temp folder never takes its place</summary>
    public static bool AutostartLost(string line, string exe, string temp, Func<string, bool> exists) =>
        !string.IsNullOrWhiteSpace(line) && !exists(RunTarget(line)) && !string.IsNullOrEmpty(exe) && !exe.StartsWith(temp, StringComparison.OrdinalIgnoreCase);
    public override void RepairAutostart()
    {
        if (TestDirectory != null) return;
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RUN);
            if (!AutostartLost(k?.GetValue("YamatoCore") as string, Environment.ProcessPath, System.IO.Path.GetTempPath(), System.IO.File.Exists)) return;
            Autostart = true; Log.Add("autostart pointed to a program that is gone: it starts this one now");
        }
        catch (Exception err) { Log.Once("autostart: repair", err); }
    }
    public override string PickPicture()
    {
        char* f = stackalloc char[1024]; f[0] = '\0'; fixed (char* flt = "Pictures, videos\0*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif;*.heic;*.mp4;*.webm;*.mkv;*.mov;*.avi;*.m4v;*.wmv\0\0")
        { var o = new W32.OFN { Size = sizeof(W32.OFN), Own = panelWnd, Filter = flt, File = f, Max = 1024, Flags = 0x81808 }; return W32.GetOpenFileNameW(ref o) ? new string(f) : null; }
    }
    public override string PickFolder()
    {
        char* disp = stackalloc char[520], path = stackalloc char[520]; disp[0] = '\0'; path[0] = '\0';
        fixed (char* title = Word("Виберіть папку", "Choose a folder"))
        {
            var b = new W32.BROWSEINFO { Owner = panelWnd, Display = disp, Title = title, Flags = 0x41 };   // BIF_RETURNONLYFSDIRS | BIF_NEWDIALOGSTYLE
            nint pidl = W32.SHBrowseForFolderW(ref b); if (pidl == 0) return null;
            bool ok = W32.SHGetPathFromIDListW(pidl, path); W32.CoTaskMemFree(pidl); return ok ? new string(path) : null;
        }
    }
    public override string Clipboard() { if (!W32.OpenClipboard(helper)) return null; try { nint h = W32.GetClipboardData(13); if (h == 0) return null; char* p = W32.GlobalLock(h); if (p == null) return null; try { return new string(p); } finally { W32.GlobalUnlock(h); } } finally { W32.CloseClipboard(); } }
    public override bool SetClipboard(string s)
    {
        if (string.IsNullOrEmpty(s) || !W32.OpenClipboard(helper)) return false;
        try
        {
            W32.EmptyClipboard(); nint h = W32.GlobalAlloc(2, (nuint)((s.Length + 1) * 2)); if (h == 0) return false;
            char* p = W32.GlobalLock(h); if (p == null) { W32.GlobalFree(h); return false; }
            s.AsSpan().CopyTo(new Span<char>(p, s.Length)); p[s.Length] = '\0'; W32.GlobalUnlock(h);
            if (W32.SetClipboardData(13, h) != 0) return true; W32.GlobalFree(h); return false;   // on success the memory belongs to Windows
        }
        finally { W32.CloseClipboard(); }
    }
    public override bool Single(string cmd)
    {
        if (testData != null) return true; nint h = W32.FindWindowW("YamatoCoreWnd", "Yamato Core"); if (h == 0) return true; W32.PostMessageW(h, 0x8002, cmd == "quit" ? 1 : cmd == "next" ? 2 : cmd == "edit" ? 5 : cmd == "clean" ? 6 : cmd == "palette" ? 3 : 0, 0); return false;
    }
    public override void Dispose()
    {
        if (regPalette) { W32.UnregisterHotKey(helper, HK_PALETTE); regPalette = false; }
        if (regQuickPanel) { W32.UnregisterHotKey(helper, HK_QUICKPANEL); regQuickPanel = false; }
        if (regEdit) { W32.UnregisterHotKey(helper, HK_EDIT); regEdit = false; }
        if (wtsReg && helper != 0) { try { W32.WTSUnRegisterSessionNotification(helper); } catch (Exception) { } wtsReg = false; }
        if (helperDc != 0 && rc != 0) W32.wglMakeCurrent(helperDc, rc);
        foreach (Dx.Chain ch in chains.Values) dx.Free(ch);
        chains.Clear();
        dx.Stop(); WebHost.Stop();
        Tray(2);
        stopping = true;
        if (hook != 0) { W32.UnhookWindowsHookEx(hook); hook = 0; }
        if (khook != 0) { W32.UnhookWindowsHookEx(khook); khook = 0; }
        if (hookTid != 0) { W32.PostThreadMessageW(hookTid, 0x0012, 0, 0); hookTid = 0; }
        try { if (th != null && th.IsAlive) th.Join(400); } catch (Exception) { }
        try { if (iconTh != null && iconTh.IsAlive) iconTh.Join(400); } catch (Exception) { }
        if (timer != 0) { W32.CloseHandle(timer); timer = 0; }
        if (rc != 0) { W32.wglMakeCurrent(0, 0); W32.wglDeleteContext(rc); rc = 0; }
        if (helper != 0) { if (helperDc != 0) { W32.ReleaseDC(helper, helperDc); helperDc = 0; } W32.DestroyWindow(helper); helper = 0; }
        if (worker != 0) W32.SendMessageTimeoutW(progman, 0x052C, 0, 0, 0, 200, out _);
    }
}
