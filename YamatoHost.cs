// Yamato Desktop - standalone wallpaper host (no Wallpaper Engine needed).
// YD 4.10 (cloud AI providers, keys kept DPAPI-encrypted) / YD 2.9 (2.5 multi-monitor + local AI bridge for Ollama + restart from the page + system info for the SYSTEM panel). Opens app\index.html in Edge/Chrome (kiosk, own profile) - ONE window per monitor - and docks every window behind the desktop icons.
// Settings live in one state.json (written only by the primary monitor's page, the other pages mirror it). Tray icon: edit mode, restart, monitors, autostart, exit.
// Plain C# 5, compiled by the csc.exe that ships with Windows (.NET Framework 4) - see Build.bat.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Management;
using System.Net;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Native
{
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    // Release 1.1 part 13: widgets are clickable without Edit mode (the window stays behind the icons, the mouse is caught by a low-level hook and handed to the page)
    public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] public struct MSLLHOOKSTRUCT { public int X; public int Y; public uint mouseData; public uint flags; public uint time; public IntPtr dwExtraInfo; }
    [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc fn, IntPtr hMod, uint threadId);
    [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfo")] public static extern bool SpiGetInt(uint action, uint param, out int value, uint winIni);   // Release 1.4 part 28: the mouse speed (Workshop widgets)
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfo")] public static extern bool SpiSetPtr(uint action, uint param, IntPtr value, uint winIni);
    [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hook, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();   // part 19
    [DllImport("user32.dll")] public static extern IntPtr GetKeyboardLayout(uint thread);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int ToUnicodeEx(uint vk, uint scan, byte[] keyState, [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder buf, int cch, uint flags, IntPtr hkl);
    [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll")] public static extern short GetKeyState(int vk);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);   // part 24c: Shift / Ctrl / Alt held right now, no focus needed
    [DllImport("user32.dll")] public static extern bool IsChild(IntPtr parent, IntPtr child);
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X; public int Y; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct OSVERSIONINFOEX
    {
        public int dwOSVersionInfoSize; public int dwMajorVersion; public int dwMinorVersion; public int dwBuildNumber; public int dwPlatformId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szCSDVersion;
        public ushort wServicePackMajor; public ushort wServicePackMinor; public ushort wSuiteMask; public byte wProductType; public byte wReserved;
    }
    public delegate bool MonitorEnumProc(IntPtr hMon, IntPtr hdc, ref RECT rc, IntPtr data);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MONITORINFOEX
    {
        public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
    }
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int val, int size);   // 3.77: "cloaked" windows
    [DllImport("user32.dll")] public static extern bool GetLayeredWindowAttributes(IntPtr h, out uint key, out byte alpha, out uint flags);   // 1.3 part 55: a fully transparent overlay does not hide the wallpaper
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
    [DllImport("user32.dll")] public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc cb, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool GetMonitorInfo(IntPtr hMon, ref MONITORINFOEX mi);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder sb, int max);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    // part 21: where the desktop icons are (LVM_GETITEMRECT of Explorer's desktop list, read across the process border)
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
    [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] public static extern IntPtr VirtualAllocEx(IntPtr proc, IntPtr addr, UIntPtr size, uint type, uint protect);
    [DllImport("kernel32.dll")] public static extern bool VirtualFreeEx(IntPtr proc, IntPtr addr, UIntPtr size, uint type);
    [DllImport("kernel32.dll")] public static extern bool ReadProcessMemory(IntPtr proc, IntPtr addr, byte[] buf, UIntPtr size, out UIntPtr read);
    [DllImport("kernel32.dll")] public static extern bool WriteProcessMemory(IntPtr proc, IntPtr addr, byte[] buf, UIntPtr size, out UIntPtr written);
    [DllImport("user32.dll")] public static extern IntPtr SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ScreenToClient(IntPtr h, ref POINT p);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll", EntryPoint = "PostMessageW")] public static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);   // part 22: the UNICODE version (the default was PostMessageA: WM_CHAR lost the high byte, й U+0439 came out as "9")
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, UIntPtr w, IntPtr l, uint flags, uint timeout, out UIntPtr result);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string name);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("ntdll.dll")] public static extern int RtlGetVersion(ref OSVERSIONINFOEX v);
    [DllImport("user32.dll")] public static extern IntPtr LoadCursor(IntPtr inst, IntPtr id);
    [DllImport("user32.dll")] public static extern IntPtr SetCursor(IntPtr c);
    [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr h);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);   // YD Release: media keys (volume, previous, next, play/pause)
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, int dx, int dy, uint data, UIntPtr extra);
    // 2.9: system info (CPU load from the system times, installed / free memory)
    [StructLayout(LayoutKind.Sequential)]
    public struct MEMORYSTATUSEX
    {
        public uint dwLength; public uint dwMemoryLoad; public ulong ullTotalPhys; public ulong ullAvailPhys;
        public ulong ullTotalPageFile; public ulong ullAvailPageFile; public ulong ullTotalVirtual; public ulong ullAvailVirtual; public ulong ullAvailExtendedVirtual;
    }
    [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);
}

class MsgWindow : NativeWindow
{
    public Action<Message> Handler;
    public MsgWindow() { CreateHandle(new CreateParams()); }
    protected override void WndProc(ref Message m)
    {
        if (Handler != null) Handler(m);
        base.WndProc(ref m);
    }
}


// The system cursor over the wallpaper. The wallpaper lies behind the desktop icons, so Windows asks the DESKTOP for the cursor and always shows the arrow.
// While the pointer is over something clickable of the page, this small window (64 x 64, alpha 1 of 255 = not visible) travels under the pointer and gives Windows the right cursor.
// Clicks never reach it: the mouse hook takes them first. It lives on the thread of the mouse hook. It does not change the cursors of the system, so a crash leaves nothing behind.
class CursorPad : NativeWindow
{
    const int R = 32;
    public const int WM_MOVED = 0x8011, WM_KIND = 0x8012;
    public Action Moved, KindChanged;
    public volatile int Kind = 0;   // IDC_* number, 0 = the normal arrow
    bool shown = false;
    public CursorPad()
    {
        CreateParams p = new CreateParams();
        p.Caption = ""; p.Style = unchecked((int)0x80000000); p.ExStyle = 0x80000 | 0x8000000 | 0x80 | 0x8;   // popup; layered, never active, not in Alt+Tab, topmost
        p.X = -500; p.Y = -500; p.Width = R * 2; p.Height = R * 2;
        CreateHandle(p);
        Native.SetLayeredWindowAttributes(Handle, 0, 1, 2);
    }
    public static int FromCss(string css)
    {
        switch (css)
        {
            case "pointer": case "grab": return 32649;
            case "text": case "vertical-text": return 32513;
            case "ew-resize": case "e-resize": case "w-resize": case "col-resize": return 32644;
            case "ns-resize": case "n-resize": case "s-resize": case "row-resize": return 32645;
            case "nwse-resize": case "nw-resize": case "se-resize": return 32642;
            case "nesw-resize": case "ne-resize": case "sw-resize": return 32643;
            case "move": case "all-scroll": case "grabbing": return 32646;
            case "not-allowed": case "no-drop": return 32648;
            case "crosshair": case "cell": return 32515;
            case "wait": return 32514;
            case "progress": return 32650;
            case "help": return 32651;
        }
        return 0;
    }
    void Apply() { Native.SetCursor(Native.LoadCursor(IntPtr.Zero, new IntPtr(Kind == 0 ? 32512 : Kind))); }
    public void Place(int x, int y, bool on)
    {
        if (!on || Kind == 0) { if (shown) { shown = false; Native.ShowWindow(Handle, 0); } return; }
        Native.SetWindowPos(Handle, new IntPtr(-1), x - R, y - R, 0, 0, 0x1 | 0x10 | (shown ? 0u : 0x40u));   // no size, no activate, show
        if (!shown) shown = true; else Apply();
    }
    // what lies under the pad at this point
    public IntPtr Under(Native.POINT pt)
    {
        int ex = Native.GetWindowLong(Handle, -20);
        Native.SetWindowLong(Handle, -20, ex | 0x20);
        IntPtr w = Native.WindowFromPoint(pt);
        Native.SetWindowLong(Handle, -20, ex);
        return w;
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x20) { Apply(); m.Result = new IntPtr(1); return; }   // WM_SETCURSOR
        if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; }            // WM_MOUSEACTIVATE: never take the focus
        if (m.Msg == WM_MOVED) { if (Moved != null) Moved(); return; }
        if (m.Msg == WM_KIND) { if (KindChanged != null) KindChanged(); return; }
        base.WndProc(ref m);
    }
}

// one wallpaper window = one monitor
class Slot
{
    public int Id;                 // 0 = primary monitor (the page there can edit and save), 1.. = read-only mirrors on the other monitors
    public string Device;          // \\.\DISPLAY2 - identifies the monitor
    public string ProfileDir;      // every browser instance has its own profile folder
    public Process Proc;
    public IntPtr Hwnd = IntPtr.Zero;
    public bool Finding;           // waiting for the browser window to appear
    public int FindAttempts, Miss;
    public bool Gone; public DateTime GoneAt = DateTime.UtcNow;   // 3.84: the monitor is not in the list right now (display asleep / switched off / cable): the window is KEPT, not closed and started again
    public DateTime DockedAt = DateTime.MaxValue;   // when the window was put behind the icons the last time
    public DateTime Born = DateTime.UtcNow, LastHb = DateTime.UtcNow;   // 3.73: when the browser was started / the last heartbeat of its page (a frozen or crashed page = a blank desktop)
    // 2.1: the mouse of this monitor: every page has its own hot zones and its own queues (see OverWidget, QueueMouse, QueueWheel)
    public int[] HitRects = new int[0]; public double HitDpr = 1.0;
    public IntPtr Render = IntPtr.Zero, RenderOwner = IntPtr.Zero, BoundsOwner = IntPtr.Zero, RrOwner = IntPtr.Zero;
    public Rectangle Bounds = Rectangle.Empty; public int BoundsAt = 0, RrAt = 0; public Native.RECT Rr;
    public readonly List<string> MouseQ = new List<string>(); public long MouseSeq = 0, WheelSeq = 0;
    public int MousePollAt = 0, WheelPollAt = 0, WheelAcc = 0, WheelX = 0, WheelY = 0, WheelKeys = 0;
}
class MonInfo { public string Device; public Rectangle Bounds; public bool Primary; }

class HostContext : ApplicationContext
{
    const int GWL_STYLE = -16, GWL_EXSTYLE = -20;
    const int WS_POPUP = unchecked((int)0x80000000), WS_CHILD = 0x40000000, WS_VISIBLE = 0x10000000;
    const int WS_CAPTION = 0x00C00000, WS_THICKFRAME = 0x00040000, WS_SYSMENU = 0x00080000, WS_MINIMIZEBOX = 0x00020000, WS_MAXIMIZEBOX = 0x00010000;
    const int WS_EX_TOOLWINDOW = 0x80, WS_EX_APPWINDOW = 0x40000, WS_EX_NOACTIVATE = 0x08000000;
    const uint SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10, SWP_FRAMECHANGED = 0x20, SWP_SHOWWINDOW = 0x40;
    static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    const string RUN_KEY = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RUN_NAME = "YamatoDesktop";
    const string TITLE_PART = "Yamato Desktop";
    const int WM_APP_QUIT = 0x8001, WM_APP_DESKTOP = 0x8002, WM_APP_ASSIST = 0x8003, WM_APP_RESTART = 0x8004;   // posted by the local server (EXIT / back-to-desktop / AI chat on-off from the page)
    const int MAX_MONITORS = 8;
    const int WM_APP_LOOSE = 0x8009;   // part 13: the page needs the keyboard (chat, note window, settings): the primary window leaves the desktop layer for a while

    readonly string appDir, indexPath, dataDir, profileDir;
    NotifyIcon tray;
    MsgWindow msg;
    System.Windows.Forms.Timer findTimer, watchTimer, reEmbedTimer;
    ToolStripMenuItem editItem, autoItem, monItem, aiItem;
    readonly List<Slot> slots = new List<Slot>();
    volatile bool looseMode = false;    // part 13: set by the page while a window that needs typing is open (the window is clickable, icons are covered meanwhile)
    volatile bool assistMode = false;   // Ctrl+Alt+A: the primary window is loose (clickable) and the page shows the AI chat
    bool editMode = false, exiting = false, allMonitors = true, notFoundShown = false, started = false;
    uint taskbarMsg;
    // 3.3: configurable hotkeys (MOD_ALT=1, MOD_CONTROL=2, MOD_SHIFT=4, MOD_WIN=8 + virtual-key code); saved in the registry
    const int HK_EDIT = 1, HK_ASSIST = 2, HK_MEDIA = 3, HK_DESK = 4, HK_RANDOM = 5, HK_FIND = 6, WM_APP_HOTKEYS = 0x8006;
    static uint hkEditMods = 0x3, hkEditVk = 0x45, hkAssistMods = 0x3, hkAssistVk = 0x41;
    static uint hkMediaMods = 0x3, hkMediaVk = 0x4D, hkDeskMods = 0x3, hkDeskVk = 0x44, hkRandomMods = 0x3, hkRandomVk = 0x52;
    static uint hkFindMods = 0x1, hkFindVk = 0x20;   // 2.0: the search, Alt+Space; vk 0 = switched off
    SearchBox finder; bool hkFindOk = true;
    bool hkEditOk = true, hkAssistOk = true, hkMediaOk = true, hkDeskOk = true, hkRandomOk = true, hkSuspended = false;
    int rndSeq = 0;
    System.Windows.Forms.Timer hkResumeTimer;
    readonly object hkLock = new object();
    string hkPendingBody = null, hkResultJson = null;
    readonly ManualResetEvent hkDone = new ManualResetEvent(false);
    HttpListener listener;
    Thread srvThread;
    int port = 0;
    string stateFile;
    readonly object stateLock = new object();
    long lastStateT = 0;                       // 3.32: time stamp of the newest state the page sent; an older request (it overtook on the way) is ignored
    DateTime lastRoll = DateTime.MinValue;     // 3.32: when a rolling backup of state.json was last made
    int flushSeq = 0, flushAck = 0;            // 3.32: the host asks the page to write its settings before the windows are closed (see AskFlush)
    DateTime pageFlushedAt = DateTime.MinValue;

    public HostContext()
    {
        string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
        appDir = Path.Combine(exeDir, "app");
        indexPath = Path.Combine(appDir, "index.html");
        dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YamatoDesktop");
        AppList.CustomFile = Path.Combine(dataDir, "apps-custom.txt");   // before the server starts: the first request builds the list of programs
        Usage.FileName = Path.Combine(dataDir, "activity.txt");
        profileDir = Path.Combine(dataDir, "profile");
        stateFile = Path.Combine(dataDir, "state.json");

        if (!File.Exists(indexPath))
        {
            MessageBox.Show("\u041d\u0435 \u0437\u043d\u0430\u0439\u0434\u0435\u043d\u043e \u0444\u0430\u0439\u043b:\n" + indexPath + "\n\n\u041f\u0430\u043f\u043a\u0430 app \u043c\u0430\u0454 \u043b\u0435\u0436\u0430\u0442\u0438 \u043f\u043e\u0440\u0443\u0447 \u0456\u0437 YamatoDesktop.exe.", "Yamato Desktop", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Environment.Exit(1);
            return;
        }


        allMonitors = ReadAllMonitors();
        LoadHotkeys();
        BuildTray();
        msg = new MsgWindow();
        taskbarMsg = Native.RegisterWindowMessage("TaskbarCreated");
        msg.Handler = OnMessage;
        hkResumeTimer = new System.Windows.Forms.Timer(); hkResumeTimer.Interval = 20000; hkResumeTimer.Tick += delegate { hkResumeTimer.Stop(); HkSetSuspended(false); };   // failsafe: hotkeys come back even if the page never says "resume"
        InstallMouseHook();   // part 13: widgets are clickable without Edit mode
        RegisterHotkeys();   // Edit + AI chat (default Ctrl+Alt+E / Ctrl+Alt+A, changeable in Edit -> Layout -> System); if another program owns a combo the tray menu item still works

        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        SystemEvents.PowerModeChanged += OnPowerChanged;   // 3.73: after sleep the heartbeat clock starts again and the layer is checked
        SystemEvents.SessionSwitch += OnSessionChanged;     // 3.73: unlock / return to the session

        findTimer = new System.Windows.Forms.Timer(); findTimer.Interval = 500; findTimer.Tick += OnFindTick;
        watchTimer = new System.Windows.Forms.Timer(); watchTimer.Interval = 4000; watchTimer.Tick += OnWatchTick;
        reEmbedTimer = new System.Windows.Forms.Timer(); reEmbedTimer.Interval = 2000; reEmbedTimer.Tick += delegate { reEmbedTimer.Stop(); Reconcile(); };

        bool first = FirstRunAutostart();
        if (IsAutostart()) SetAutostart(true);   // keep the Run entry pointing at the current exe
        StartServer();
        KillStaleBrowser(profileDir, false);     // leftovers of ALL our profiles (profile, profile_m1, ...) after a crash
        CleanOldData();                          // Release 1.3: leftovers in %LocalAppData%\YamatoDesktop (old browser components, crash dumps, metrics) are removed
        Reconcile();                             // opens one wallpaper window per monitor
        TaskWins.Own = delegate(IntPtr h) { foreach (Slot s in slots.ToArray()) if (s.Hwnd == h) return true; return false; };
        DeskHide.Start();
        SystemEvents.SessionEnding += delegate { DeskHide.Restore(); };   // sign-out: Windows remembers the hidden taskbar, we may not be there next time
        started = true;
        if (first) tray.ShowBalloonTip(7000, "Yamato Desktop", "\u0410\u0432\u0442\u043e\u0437\u0430\u043f\u0443\u0441\u043a \u0437 Windows \u0443\u0432\u0456\u043c\u043a\u043d\u0435\u043d\u043e. \u0420\u0435\u0436\u0438\u043c \u0440\u0435\u0434\u0430\u0433\u0443\u0432\u0430\u043d\u043d\u044f (Edit): Ctrl+Alt+E. \u0412\u0438\u043c\u043a\u043d\u0443\u0442\u0438 \u0430\u0432\u0442\u043e\u0437\u0430\u043f\u0443\u0441\u043a: Edit \u2192 \u0420\u043e\u0437\u043a\u043b\u0430\u0434\u043a\u0430 \u2192 \u0421\u0438\u0441\u0442\u0435\u043c\u0430.", ToolTipIcon.Info);
        watchTimer.Start();
        CheckUpdateResult();                     // 3.0: after an update the new program tells whether it worked
    }

    // ---------------- tray ----------------
    void BuildTray()
    {
        ContextMenuStrip menu = new ContextMenuStrip();
        editItem = new ToolStripMenuItem(EditText(false)); editItem.Click += delegate { ToggleEdit(); };
        ToolStripMenuItem restart = new ToolStripMenuItem("\u041f\u0435\u0440\u0435\u0437\u0430\u043f\u0443\u0441\u0442\u0438\u0442\u0438 \u0448\u043f\u0430\u043b\u0435\u0440\u0443"); restart.Click += delegate { DoRestart(); };
        monItem = new ToolStripMenuItem("\u0428\u043f\u0430\u043b\u0435\u0440\u0438 \u043d\u0430 \u0432\u0441\u0456\u0445 \u043c\u043e\u043d\u0456\u0442\u043e\u0440\u0430\u0445"); monItem.Checked = allMonitors;
        monItem.Click += delegate { allMonitors = !allMonitors; monItem.Checked = allMonitors; SaveAllMonitors(allMonitors); Reconcile(); };
        autoItem = new ToolStripMenuItem("\u0417\u0430\u043f\u0443\u0441\u043a\u0430\u0442\u0438 \u0440\u0430\u0437\u043e\u043c \u0456\u0437 Windows"); autoItem.Checked = IsAutostart(); autoItem.Click += delegate { SetAutostart(!IsAutostart()); autoItem.Checked = IsAutostart(); };
        ToolStripMenuItem gpuItem = new ToolStripMenuItem("\u0412\u0456\u0434\u0435\u043e\u043a\u0430\u0440\u0442\u0430 \u0437\u0430\u043c\u0456\u0441\u0442\u044c \u043f\u0440\u043e\u0446\u0435\u0441\u043e\u0440\u0430"); gpuItem.Checked = IsGpuOn();
        gpuItem.Click += delegate { SetGpuOn(!IsGpuOn()); gpuItem.Checked = IsGpuOn(); DoRestart(); };
        ToolStripMenuItem megaItem = new ToolStripMenuItem("\u041c\u0415\u0413\u0410 \u043e\u043f\u0442\u0438\u043c\u0456\u0437\u0430\u0446\u0456\u044f (\u043f\u0440\u0438 \u043f\u043e\u0432\u043d\u043e\u043c\u0443 \u0435\u043a\u0440\u0430\u043d\u0456)"); megaItem.Checked = IsMegaOn();
        megaItem.Click += delegate { SetMegaOn(!IsMegaOn()); megaItem.Checked = IsMegaOn(); };
        ToolStripMenuItem folder = new ToolStripMenuItem("\u0412\u0456\u0434\u043a\u0440\u0438\u0442\u0438 \u043f\u0430\u043f\u043a\u0443 \u0437 \u0444\u0430\u0439\u043b\u0430\u043c\u0438"); folder.Click += delegate { try { Process.Start(appDir); } catch (Exception) { } };
        ToolStripMenuItem quit = new ToolStripMenuItem("\u0412\u0438\u0439\u0442\u0438"); quit.Click += delegate { Quit(); };
        aiItem = new ToolStripMenuItem(AiText(false)); aiItem.Click += delegate { SetAssist(!assistMode); };
        menu.Items.Add(editItem); menu.Items.Add(aiItem); menu.Items.Add(restart); menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(monItem); menu.Items.Add(autoItem); menu.Items.Add(gpuItem); menu.Items.Add(megaItem); menu.Items.Add(folder); menu.Items.Add(new ToolStripSeparator()); menu.Items.Add(quit);
        menu.Opening += delegate { megaItem.Checked = IsMegaOn(); gpuItem.Checked = IsGpuOn(); autoItem.Checked = IsAutostart(); monItem.Checked = allMonitors; };

        tray = new NotifyIcon();
        tray.Icon = MakeIcon();
        tray.Text = TrayTipText();
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        tray.DoubleClick += delegate { ToggleEdit(); };
    }
    static string EditText(bool on)
    {
        string k = HotkeyLabel(hkEditMods, hkEditVk);
        return on ? "\u041f\u043e\u0432\u0435\u0440\u043d\u0443\u0442\u0438 \u043d\u0430 \u0440\u043e\u0431\u043e\u0447\u0438\u0439 \u0441\u0442\u0456\u043b  (" + k + ")"
                  : "\u041f\u043e\u0432\u043d\u043e\u0435\u043a\u0440\u0430\u043d\u043d\u0438\u0439 \u0440\u0435\u0436\u0438\u043c  (" + k + ")";
    }
    static string AiText(bool on)
    {
        string k = HotkeyLabel(hkAssistMods, hkAssistVk);
        return on ? "\u0417\u0430\u043a\u0440\u0438\u0442\u0438 \u0428\u0406-\u0447\u0430\u0442  (" + k + ")"
                  : "\u0428\u0406-\u0447\u0430\u0442 / \u0433\u043e\u043b\u043e\u0441  (" + k + ")";
    }
    static string TrayTipText()
    {
        string t = "Yamato Desktop " + APP_VERSION + ": " + HotkeyLabel(hkEditMods, hkEditVk) + " Edit, " + HotkeyLabel(hkAssistMods, hkAssistVk) + " AI";
        return t.Length > 63 ? t.Substring(0, 63) : t;   // NotifyIcon.Text throws above 63 characters
    }
    static Icon MakeIcon()
    {
        // the YD logo (extras\icon.ico, picks the frame that fits the tray size); without that file the old drawn clock stays
        try { string lf = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"extras\icon.ico"); if (File.Exists(lf)) return new Icon(lf, SystemInformation.SmallIconSize); } catch (Exception) { }
        Bitmap bmp = new Bitmap(32, 32);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (Brush b = new SolidBrush(Color.FromArgb(44, 65, 84))) g.FillEllipse(b, 1, 1, 30, 30);
            using (Pen p = new Pen(Color.FromArgb(115, 168, 212), 2)) g.DrawEllipse(p, 2, 2, 27, 27);
            using (Pen p = new Pen(Color.FromArgb(231, 237, 242), 2)) { g.DrawLine(p, 16, 16, 16, 7); g.DrawLine(p, 16, 16, 22, 19); }
        }
        IntPtr h = bmp.GetHicon();
        Icon icon = (Icon)Icon.FromHandle(h).Clone();
        Native.DestroyIcon(h);
        bmp.Dispose();
        return icon;
    }

    // ---------------- 3.77: MEGA OPTIMIZATION: when a maximized / fullscreen window covers a monitor, the wallpaper page on it sleeps (see mega.js) ----------------
    // part 18: Edit mode does not have to take the whole screen: with "embed" ON (default) the wallpaper stays behind the icons while you edit
    static int editEmbed = -1;
    static bool IsEditEmbed()
    {
        if (editEmbed >= 0) return editEmbed == 1;
        try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\YamatoDesktop")) { object v = k == null ? null : k.GetValue("EditEmbed"); editEmbed = (v == null || Convert.ToInt32(v) != 0) ? 1 : 0; } }
        catch (Exception) { editEmbed = 1; }
        return editEmbed == 1;
    }
    static void SetEditEmbed(bool on)
    {
        editEmbed = on ? 1 : 0;
        try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\YamatoDesktop")) k.SetValue("EditEmbed", on ? 1 : 0); } catch (Exception) { }
    }
    // part 21: the Edit hotkey (Ctrl+Alt+E) opens the FULLSCREEN Edit even while the "embed" setting is on (default: yes); the tray item and the Edit button keep the embedded way
    static int hkFull = -1;
    static bool IsHkFull()
    {
        if (hkFull >= 0) return hkFull == 1;
        try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\YamatoDesktop")) { object v = k == null ? null : k.GetValue("HotkeyFull"); hkFull = (v == null || Convert.ToInt32(v) != 0) ? 1 : 0; } }
        catch (Exception) { hkFull = 1; }
        return hkFull == 1;
    }
    static void SetHkFull(bool on)
    {
        hkFull = on ? 1 : 0;
        try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\YamatoDesktop")) k.SetValue("HotkeyFull", on ? 1 : 0); } catch (Exception) { }
    }
    volatile bool editFull = false;
    bool EditLoose { get { return editMode && (!IsEditEmbed() || editFull); } }
    static int megaOn = -1;
    static bool IsMegaOn()
    {
        if (megaOn >= 0) return megaOn == 1;
        try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\YamatoDesktop")) { object v = k == null ? null : k.GetValue("Mega"); megaOn = (v == null || Convert.ToInt32(v) != 0) ? 1 : 0; } }
        catch (Exception) { megaOn = 1; }
        return megaOn == 1;
    }
    static void SetMegaOn(bool on)
    {
        megaOn = on ? 1 : 0;
        try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\YamatoDesktop")) k.SetValue("Mega", on ? 1 : 0); } catch (Exception) { }
    }
    static readonly string[] FsShellClasses = { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "XamlExplorerHostIslandWindow", "Windows.UI.Core.CoreWindow", "TopLevelWindowForOverflowXamlIsland", "NotifyIconOverflowWindow" };
    readonly object fsLock = new object();
    long fsAt = -100000; Dictionary<int, bool> fsCov = new Dictionary<int, bool>(); readonly Dictionary<int, string> fsWhy = new Dictionary<int, string>();
    readonly Dictionary<int, double> fsPart = new Dictionary<int, double>(); readonly Dictionary<int, bool> fsBusy = new Dictionary<int, bool>();   // Stage 1 (F), filled by FsCompute
    // "part" = share of the monitor under other windows (0..1), "busy" = a program on this monitor has the focus: the page goes lighter (mega.js / perf.js)
    string FsPartJson(int mon)
    {
        FsCoveredRaw(mon);   // refreshes the numbers at most every 0.7 s
        lock (fsLock)
        {
            double p; bool bz; fsPart.TryGetValue(mon, out p); fsBusy.TryGetValue(mon, out bz);
            return ",\"part\":" + Math.Round(p, 2).ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"busy\":" + (bz ? "true" : "false");
        }
    }
    bool FsCovered(int mon)
    {
        if (!IsMegaOn() || EditLoose || assistMode || looseMode) return false;
        return FsCoveredRaw(mon);
    }
    // 3.82: the same answer whatever the MEGA switch says (the watchdog needs the truth: the browser throttles a covered page by itself)
    bool FsCoveredRaw(int mon)
    {
        lock (fsLock)
        {
            long now = Environment.TickCount;
            if (unchecked(now - fsAt) > 700 || unchecked(now - fsAt) < 0) { fsAt = now; try { fsCov = FsCompute(); } catch (Exception) { fsCov = new Dictionary<int, bool>(); } }
            bool v; return fsCov.TryGetValue(mon, out v) && v;
        }
    }
    // a monitor is "covered" when a visible, normal, non-minimized window of another program fills at least ~88% of it (a maximized window leaves only the taskbar)
    Dictionary<int, bool> FsCompute()
    {
        Dictionary<int, bool> res = new Dictionary<int, bool>();
        Slot[] ss = slots.ToArray();
        List<uint> mine = new List<uint>(); mine.Add((uint)Process.GetCurrentProcess().Id);
        foreach (Slot s in ss) { try { if (s.Proc != null) mine.Add((uint)s.Proc.Id); } catch (Exception) { } }
        List<Rectangle> wins = new List<Rectangle>(); List<string> winCls = new List<string>(); List<uint> winPid = new List<uint>();
        Native.EnumWindows(delegate(IntPtr h, IntPtr lp)
        {
            try
            {
                if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return true;
                int ex = Native.GetWindowLong(h, -20);
                if ((ex & (0x80 | 0x08000000 | 0x20)) != 0) return true;   // tool window / no-activate / click-through overlay
                int cloaked; if (Native.DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
                if ((ex & 0x80000) != 0) { uint lk; byte la; uint lf; if (Native.GetLayeredWindowAttributes(h, out lk, out la, out lf) && (lf & 2) != 0 && la < 8) return true; }   // 1.3 part 55: an invisible (alpha 0) overlay must not put the wallpaper to sleep
                uint pid; Native.GetWindowThreadProcessId(h, out pid); if (mine.Contains(pid)) return true;
                StringBuilder cn = new StringBuilder(64); Native.GetClassName(h, cn, 64);
                foreach (string sc in FsShellClasses) if (cn.ToString() == sc) return true;
                Native.RECT rc; if (!Native.GetWindowRect(h, out rc)) return true;
                if (rc.Right - rc.Left < 200 || rc.Bottom - rc.Top < 200) return true;
                wins.Add(Rectangle.FromLTRB(rc.Left, rc.Top, rc.Right, rc.Bottom)); winCls.Add(cn.ToString()); winPid.Add(pid);
            }
            catch (Exception) { }
            return true;
        }, IntPtr.Zero);
        foreach (Slot s in ss)
        {
            Rectangle b = BoundsOf(s); bool cov = false; string why = "";
            double area = (double)b.Width * b.Height;
            for (int wi = 0; wi < wins.Count; wi++)
            {
                Rectangle w = wins[wi];
                Rectangle i = Rectangle.Intersect(b, w);
                if (i.Width > 0 && i.Height > 0 && (double)i.Width * i.Height >= area * 0.88)
                {
                    cov = true;
                    string pn = "?"; try { pn = Process.GetProcessById((int)winPid[wi]).ProcessName; } catch (Exception) { }
                    why = winCls[wi] + " / " + pn + " / " + w.Left + "," + w.Top + " " + w.Width + "x" + w.Height;
                    break;
                }
            }
            res[s.Id] = cov;
            // Stage 1 (F): how much of this monitor the windows cover together (a coarse 24 x 14 grid), and whether a program on it has the focus
            int hit = 0;
            if (!cov && b.Width > 0 && b.Height > 0)
                for (int gy = 0; gy < 14; gy++)
                    for (int gx = 0; gx < 24; gx++)
                    {
                        int px = b.Left + (int)((gx + .5) * b.Width / 24.0), py = b.Top + (int)((gy + .5) * b.Height / 14.0);
                        for (int wi = 0; wi < wins.Count; wi++) if (wins[wi].Contains(px, py)) { hit++; break; }
                    }
            fsPart[s.Id] = cov ? 1.0 : hit / (24.0 * 14.0);
            bool busy = false;
            try
            {
                IntPtr fg = Native.GetForegroundWindow(); uint fp; Native.RECT fr;
                if (fg != IntPtr.Zero && Native.GetWindowThreadProcessId(fg, out fp) != 0 && !mine.Contains(fp) && Native.IsWindowVisible(fg) && !Native.IsIconic(fg) && Native.GetWindowRect(fg, out fr))
                {
                    StringBuilder fc = new StringBuilder(64); Native.GetClassName(fg, fc, 64); bool shell = false;
                    foreach (string sc in FsShellClasses) if (fc.ToString() == sc) shell = true;
                    busy = !shell && b.Contains((fr.Left + fr.Right) / 2, (fr.Top + fr.Bottom) / 2);
                }
            }
            catch (Exception) { }
            fsBusy[s.Id] = busy;
            string prevWhy; fsWhy.TryGetValue(s.Id, out prevWhy);   // 1.3 part 55: WHO puts the wallpaper to sleep is written to yd-diag.log (a stuck "covered" state = a dead mouse)
            if ((prevWhy ?? "") != why) { fsWhy[s.Id] = why; Diag(cov ? "screen " + s.Id + " covered by " + why : "screen " + s.Id + " uncovered"); }
        }
        return res;
    }
    // ---------------- 3.76: GPU mode (ON by default): drawing, animations and video decoding go to the graphics card instead of the processor ----------------
    static bool IsGpuOn()
    {
        try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\YamatoDesktop")) { object v = k == null ? null : k.GetValue("Gpu"); return v == null || Convert.ToInt32(v) != 0; } }
        catch (Exception) { return true; }
    }
    static void SetGpuOn(bool on)
    {
        try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\YamatoDesktop")) k.SetValue("Gpu", on ? 1 : 0); } catch (Exception) { }
    }
    static string GpuFlags()
    {
        if (!IsGpuOn()) return " --disable-gpu";
        return " --ignore-gpu-blocklist --enable-gpu-rasterization --enable-zero-copy --enable-accelerated-2d-canvas --enable-accelerated-video-decode --enable-features=CanvasOopRasterization,D3D11VideoDecoder";
    }
    // ---------------- autostart / settings in the registry ----------------
    static bool IsAutostart()
    {
        try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RUN_KEY)) { return k != null && k.GetValue(RUN_NAME) != null; } }
        catch (Exception) { return false; }
    }
    static void SetAutostart(bool on)
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RUN_KEY))
            {
                if (on) k.SetValue(RUN_NAME, "\"" + Application.ExecutablePath + "\"");
                else k.DeleteValue(RUN_NAME, false);
            }
        }
        catch (Exception) { }
    }
    // first start: autostart is switched ON by default (can be turned off in the tray menu or in Edit -> Layout -> System)
    bool FirstRunAutostart()
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\YamatoDesktop"))
            {
                if (k.GetValue("Init") != null) return false;
                k.SetValue("Init", 1);
                SetAutostart(true);
                return true;
            }
        }
        catch (Exception) { return false; }
    }
    // "wallpaper on all monitors" - ON by default; the choice is remembered
    static bool ReadAllMonitors()
    {
        try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\YamatoDesktop")) { if (k == null) return true; object v = k.GetValue("AllMonitors"); return v == null || Convert.ToInt32(v) != 0; } }
        catch (Exception) { return true; }
    }
    static void SaveAllMonitors(bool on)
    {
        try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\YamatoDesktop")) k.SetValue("AllMonitors", on ? 1 : 0); }
        catch (Exception) { }
    }

    // ---------------- hotkeys (3.3) ----------------
    static string HotkeyLabel(uint mods, uint vk)
    {
        StringBuilder sb = new StringBuilder();
        if ((mods & 2) != 0) sb.Append("Ctrl+");
        if ((mods & 1) != 0) sb.Append("Alt+");
        if ((mods & 4) != 0) sb.Append("Shift+");
        if ((mods & 8) != 0) sb.Append("Win+");
        string k;
        if ((vk >= 0x41 && vk <= 0x5A) || (vk >= 0x30 && vk <= 0x39)) k = ((char)vk).ToString();
        else if (vk >= 0x60 && vk <= 0x69) k = "Num" + (vk - 0x60);
        else
        {
            switch (vk)
            {
                case 0xC0: k = "`"; break; case 0xBD: k = "-"; break; case 0xBB: k = "="; break;
                case 0xDB: k = "["; break; case 0xDD: k = "]"; break; case 0xDC: k = "\\"; break;
                case 0xBA: k = ";"; break; case 0xDE: k = "'"; break; case 0xBC: k = ","; break;
                case 0xBE: k = "."; break; case 0xBF: k = "/"; break;
                default: k = ((Keys)vk).ToString(); break;
            }
        }
        sb.Append(k);
        return sb.ToString();
    }
    // a hotkey = two modifiers (or Win) + a plain key (no Shift/Ctrl/Alt/Win keys themselves, no mouse buttons)
    static bool HotkeyValid(uint mods, uint vk)
    {
        if ((mods & 0xF) == 0 || (mods & ~0xFu) != 0) return false;
        int cnt = 0; for (int b = 0; b < 4; b++) if ((mods & (1u << b)) != 0) cnt++;
        if (mods == 1 && vk == 0x20) return true;   // Alt+Space, the usual key of a search
        if (cnt < 2 && (mods & 8) == 0) return false;   // a lone Ctrl / Alt / Shift would hijack ordinary shortcuts (Ctrl+C ...); Win+key or two modifiers are fine
        if (vk < 0x08 || vk > 0xFE) return false;
        if (vk == 0x10 || vk == 0x11 || vk == 0x12 || vk == 0x5B || vk == 0x5C || (vk >= 0xA0 && vk <= 0xA5)) return false;
        if (vk >= 0x01 && vk <= 0x07) return false;
        return true;
    }
    static void LoadHotkeys()
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\YamatoDesktop"))
            {
                if (k == null) return;
                object a = k.GetValue("HkEditMods"), b = k.GetValue("HkEditVk"), c = k.GetValue("HkAssistMods"), d = k.GetValue("HkAssistVk");
                if (a != null && b != null && HotkeyValid((uint)Convert.ToInt32(a), (uint)Convert.ToInt32(b))) { hkEditMods = (uint)Convert.ToInt32(a); hkEditVk = (uint)Convert.ToInt32(b); }
                if (c != null && d != null && HotkeyValid((uint)Convert.ToInt32(c), (uint)Convert.ToInt32(d))) { hkAssistMods = (uint)Convert.ToInt32(c); hkAssistVk = (uint)Convert.ToInt32(d); }
                if (hkEditMods == hkAssistMods && hkEditVk == hkAssistVk) { hkEditMods = 0x3; hkEditVk = 0x45; hkAssistMods = 0x3; hkAssistVk = 0x41; }
                // 1.2: media / desk / random
                object mm = k.GetValue("HkMediaMods"), mv = k.GetValue("HkMediaVk");
                object dm = k.GetValue("HkDeskMods"),  dv = k.GetValue("HkDeskVk");
                object rm = k.GetValue("HkRandomMods"), rv = k.GetValue("HkRandomVk");
                if (mm != null && mv != null && HotkeyValid((uint)Convert.ToInt32(mm), (uint)Convert.ToInt32(mv))) { hkMediaMods = (uint)Convert.ToInt32(mm); hkMediaVk = (uint)Convert.ToInt32(mv); }
                if (dm != null && dv != null && HotkeyValid((uint)Convert.ToInt32(dm), (uint)Convert.ToInt32(dv))) { hkDeskMods  = (uint)Convert.ToInt32(dm); hkDeskVk  = (uint)Convert.ToInt32(dv); }
                if (rm != null && rv != null && HotkeyValid((uint)Convert.ToInt32(rm), (uint)Convert.ToInt32(rv))) { hkRandomMods = (uint)Convert.ToInt32(rm); hkRandomVk = (uint)Convert.ToInt32(rv); }
                object fm = k.GetValue("HkFindMods"), fv = k.GetValue("HkFindVk");
                if (fm != null && fv != null && (Convert.ToInt32(fv) == 0 || HotkeyValid((uint)Convert.ToInt32(fm), (uint)Convert.ToInt32(fv)))) { hkFindMods = (uint)Convert.ToInt32(fm); hkFindVk = (uint)Convert.ToInt32(fv); }
            }
        }
        catch (Exception) { }
    }
    static void SaveHotkeys()
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\YamatoDesktop"))
            {
                k.SetValue("HkEditMods", (int)hkEditMods); k.SetValue("HkEditVk", (int)hkEditVk);
                k.SetValue("HkAssistMods", (int)hkAssistMods); k.SetValue("HkAssistVk", (int)hkAssistVk);
                k.SetValue("HkMediaMods", (int)hkMediaMods); k.SetValue("HkMediaVk", (int)hkMediaVk);
                k.SetValue("HkDeskMods",  (int)hkDeskMods);  k.SetValue("HkDeskVk",  (int)hkDeskVk);
                k.SetValue("HkRandomMods",(int)hkRandomMods); k.SetValue("HkRandomVk",(int)hkRandomVk);
                    k.SetValue("HkFindMods",  (int)hkFindMods);  k.SetValue("HkFindVk",  (int)hkFindVk);
            }
        }
        catch (Exception) { }
    }
    // UI thread only (RegisterHotKey belongs to the thread that owns the window)
    void RegisterHotkeys()
    {
        try { Native.UnregisterHotKey(msg.Handle, HK_EDIT); Native.UnregisterHotKey(msg.Handle, HK_ASSIST);
              Native.UnregisterHotKey(msg.Handle, HK_MEDIA); Native.UnregisterHotKey(msg.Handle, HK_DESK); Native.UnregisterHotKey(msg.Handle, HK_RANDOM); Native.UnregisterHotKey(msg.Handle, HK_FIND); } catch (Exception) { }
        hkFindOk = true; if (hkSuspended) { hkEditOk = true; hkAssistOk = true; hkMediaOk = true; hkDeskOk = true; hkRandomOk = true; return; }
        hkEditOk   = Native.RegisterHotKey(msg.Handle, HK_EDIT,   hkEditMods   | 0x4000, hkEditVk);        // 0x4000 = MOD_NOREPEAT
        hkAssistOk = Native.RegisterHotKey(msg.Handle, HK_ASSIST, hkAssistMods | 0x4000, hkAssistVk);
        hkMediaOk  = Native.RegisterHotKey(msg.Handle, HK_MEDIA,  hkMediaMods  | 0x4000, hkMediaVk);       // 1.2: Play/Pause media
        hkDeskOk   = Native.RegisterHotKey(msg.Handle, HK_DESK,   hkDeskMods   | 0x4000, hkDeskVk);        // 1.2: Boss key
        hkRandomOk = Native.RegisterHotKey(msg.Handle, HK_RANDOM, hkRandomMods | 0x4000, hkRandomVk);      // 1.2: Random style
        if (hkFindVk != 0) hkFindOk = Native.RegisterHotKey(msg.Handle, HK_FIND, hkFindMods | 0x4000, hkFindVk);
    }
    void HkSetSuspended(bool on)
    {
        if (hkSuspended == on) return;
        hkSuspended = on;
        RegisterHotkeys();
    }
    void RefreshHotkeyTexts()
    {
        try { editItem.Text = EditText(editMode); aiItem.Text = AiText(assistMode); tray.Text = TrayTipText(); } catch (Exception) { }
    }
    string HotkeysJson(string status)
    {
        return "{\"edit\":{\"mods\":" + hkEditMods + ",\"vk\":" + hkEditVk + ",\"label\":\"" + JsEsc(HotkeyLabel(hkEditMods, hkEditVk)) + "\",\"ok\":" + (hkEditOk ? "true" : "false") + "},"
             + "\"assist\":{\"mods\":" + hkAssistMods + ",\"vk\":" + hkAssistVk + ",\"label\":\"" + JsEsc(HotkeyLabel(hkAssistMods, hkAssistVk)) + "\",\"ok\":" + (hkAssistOk ? "true" : "false") + "},"
             + "\"media\":{\"mods\":" + hkMediaMods + ",\"vk\":" + hkMediaVk + ",\"label\":\"" + JsEsc(HotkeyLabel(hkMediaMods, hkMediaVk)) + "\",\"ok\":" + (hkMediaOk ? "true" : "false") + "},"
             + "\"desk\":{\"mods\":" + hkDeskMods + ",\"vk\":" + hkDeskVk + ",\"label\":\"" + JsEsc(HotkeyLabel(hkDeskMods, hkDeskVk)) + "\",\"ok\":" + (hkDeskOk ? "true" : "false") + "},"
             + "\"random\":{\"mods\":" + hkRandomMods + ",\"vk\":" + hkRandomVk + ",\"label\":\"" + JsEsc(HotkeyLabel(hkRandomMods, hkRandomVk)) + "\",\"ok\":" + (hkRandomOk ? "true" : "false") + "},"
             + "\"find\":{\"mods\":" + hkFindMods + ",\"vk\":" + hkFindVk + ",\"label\":\"" + (hkFindVk == 0 ? "" : JsEsc(HotkeyLabel(hkFindMods, hkFindVk))) + "\",\"ok\":" + (hkFindOk ? "true" : "false") + "},"
             + "\"status\":\"" + status + "\"}";
    }
    static string JsEsc(string x) { return x.Replace("\\", "\\\\").Replace("\"", "\\\""); }
    static int HkField(string body, string name, int def)
    {
        System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(body, "\"" + name + "\"\\s*:\\s*(-?\\d+)");
        return m.Success ? Convert.ToInt32(m.Groups[1].Value) : def;
    }
    // runs on the UI thread. body: {"action":"suspend"|"resume"|"reset"} or {"which":"edit"|"assist"|"media"|"desk"|"random","mods":N,"vk":N}
    void ApplyHotkeyRequest(string body)
    {
        string status = "ok";
        try
        {
            if (body.IndexOf("\"suspend\"", StringComparison.Ordinal) >= 0) { HkSetSuspended(true); hkResumeTimer.Stop(); hkResumeTimer.Start(); }
            else if (body.IndexOf("\"resume\"", StringComparison.Ordinal) >= 0) { hkResumeTimer.Stop(); HkSetSuspended(false); }
            else if (body.IndexOf("\"reset\"", StringComparison.Ordinal) >= 0)
            {
                hkResumeTimer.Stop(); hkSuspended = false;
                hkEditMods = 0x3; hkEditVk = 0x45; hkAssistMods = 0x3; hkAssistVk = 0x41;
                hkMediaMods = 0x3; hkMediaVk = 0x4D; hkDeskMods = 0x3; hkDeskVk = 0x44; hkRandomMods = 0x3; hkRandomVk = 0x52; hkFindMods = 0x1; hkFindVk = 0x20;
                RegisterHotkeys(); SaveHotkeys(); RefreshHotkeyTexts();
                status = (hkEditOk && hkAssistOk && hkMediaOk && hkDeskOk && hkRandomOk && hkFindOk) ? "ok" : "busy";
            }
            else
            {
                string which = "";
                Match wm = Regex.Match(body, "\"which\"\\s*:\\s*\"([a-zA-Z0-9_]+)\"");
                if (wm.Success) which = wm.Groups[1].Value.ToLowerInvariant();
                else if (body.IndexOf("\"edit\"", StringComparison.Ordinal) >= 0) which = "edit";
                else if (body.IndexOf("\"assist\"", StringComparison.Ordinal) >= 0) which = "assist";
                else if (body.IndexOf("\"media\"", StringComparison.Ordinal) >= 0) which = "media";
                else if (body.IndexOf("\"desk\"", StringComparison.Ordinal) >= 0) which = "desk";
                else if (body.IndexOf("\"random\"", StringComparison.Ordinal) >= 0) which = "random";

                uint mods = (uint)HkField(body, "mods", 0), vk = (uint)HkField(body, "vk", 0);
                hkResumeTimer.Stop(); hkSuspended = false;

                if (which == "find" && vk == 0 && body.IndexOf("\"off\"", StringComparison.Ordinal) >= 0) { hkFindVk = 0; RegisterHotkeys(); SaveHotkeys(); }
                else if (string.IsNullOrEmpty(which) || !HotkeyValid(mods, vk))
                {
                    status = "invalid"; RegisterHotkeys();
                }
                else
                {
                    // Check duplicate conflict across keys
                    bool duplicate = false;
                    if (which != "edit" && mods == hkEditMods && vk == hkEditVk) duplicate = true;
                    if (which != "assist" && mods == hkAssistMods && vk == hkAssistVk) duplicate = true;
                    if (which != "media" && mods == hkMediaMods && vk == hkMediaVk) duplicate = true;
                    if (which != "desk" && mods == hkDeskMods && vk == hkDeskVk) duplicate = true;
                    if (which != "random" && mods == hkRandomMods && vk == hkRandomVk) duplicate = true;
                    if (which != "find" && mods == hkFindMods && vk == hkFindVk) duplicate = true;

                    if (duplicate)
                    {
                        status = "same"; RegisterHotkeys();
                    }
                    else
                    {
                        uint oM = 0, oV = 0;
                        if (which == "edit") { oM = hkEditMods; oV = hkEditVk; hkEditMods = mods; hkEditVk = vk; }
                        else if (which == "assist") { oM = hkAssistMods; oV = hkAssistVk; hkAssistMods = mods; hkAssistVk = vk; }
                        else if (which == "media") { oM = hkMediaMods; oV = hkMediaVk; hkMediaMods = mods; hkMediaVk = vk; }
                        else if (which == "desk") { oM = hkDeskMods; oV = hkDeskVk; hkDeskMods = mods; hkDeskVk = vk; }
                        else if (which == "random") { oM = hkRandomMods; oV = hkRandomVk; hkRandomMods = mods; hkRandomVk = vk; }
                        else if (which == "find") { oM = hkFindMods; oV = hkFindVk; hkFindMods = mods; hkFindVk = vk; }

                        RegisterHotkeys();
                        bool ok = (which == "edit" && hkEditOk) || (which == "assist" && hkAssistOk) || (which == "media" && hkMediaOk)
                               || (which == "desk" && hkDeskOk) || (which == "random" && hkRandomOk) || (which == "find" && hkFindOk);

                        if (ok)
                        {
                            SaveHotkeys(); RefreshHotkeyTexts();
                        }
                        else
                        {
                            // Rollback
                            if (which == "edit") { hkEditMods = oM; hkEditVk = oV; }
                            else if (which == "assist") { hkAssistMods = oM; hkAssistVk = oV; }
                            else if (which == "media") { hkMediaMods = oM; hkMediaVk = oV; }
                            else if (which == "desk") { hkDeskMods = oM; hkDeskVk = oV; }
                            else if (which == "random") { hkRandomMods = oM; hkRandomVk = oV; }
                            else if (which == "find") { hkFindMods = oM; hkFindVk = oV; }
                            RegisterHotkeys();
                            status = "busy";
                        }
                    }
                }
            }
        }
        catch (Exception) { status = "error"; }
        lock (hkLock) { hkResultJson = HotkeysJson(status); }
    }

    // ---------------- monitors ----------------
    // physical pixels (the process is per-monitor DPI aware, see Program.Main); primary first, then left-to-right
    static List<MonInfo> GetMonitors()
    {
        List<MonInfo> list = new List<MonInfo>();
        try
        {
            Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr hMon, IntPtr hdc, ref Native.RECT rc, IntPtr data)
            {
                Native.MONITORINFOEX mi = new Native.MONITORINFOEX();
                mi.cbSize = Marshal.SizeOf(typeof(Native.MONITORINFOEX));
                if (Native.GetMonitorInfo(hMon, ref mi))
                {
                    MonInfo m = new MonInfo();
                    m.Device = mi.szDevice;
                    m.Bounds = Rectangle.FromLTRB(mi.rcMonitor.Left, mi.rcMonitor.Top, mi.rcMonitor.Right, mi.rcMonitor.Bottom);
                    m.Primary = (mi.dwFlags & 1) != 0;
                    list.Add(m);
                }
                return true;
            }, IntPtr.Zero);
        }
        catch (Exception) { }
        if (list.Count == 0)   // should never happen - fall back to the primary screen only
        {
            MonInfo m = new MonInfo(); m.Device = "PRIMARY"; m.Bounds = Screen.PrimaryScreen.Bounds; m.Primary = true; list.Add(m);
        }
        list.Sort(delegate(MonInfo a, MonInfo b)
        {
            if (a.Primary != b.Primary) return a.Primary ? -1 : 1;
            if (a.Bounds.Left != b.Bounds.Left) return a.Bounds.Left.CompareTo(b.Bounds.Left);
            return a.Bounds.Top.CompareTo(b.Bounds.Top);
        });
        if (list.Count > MAX_MONITORS) list.RemoveRange(MAX_MONITORS, list.Count - MAX_MONITORS);
        if (!list[0].Primary) { list[0].Primary = true; }   // safety: index 0 is always treated as the primary
        return list;
    }
    // monitors that should show the wallpaper right now
    List<MonInfo> Wanted()
    {
        List<MonInfo> all = GetMonitors();
        // without the local server the pages cannot stay in sync, so only the primary monitor is used
        if (!allMonitors || port == 0) return all.GetRange(0, 1);
        return all;
    }
    static MonInfo FindMon(List<MonInfo> list, string device)
    {
        foreach (MonInfo m in list) if (m.Device == device) return m;
        return null;
    }
    Slot FindSlot(string device)
    {
        foreach (Slot s in slots) if (s.Device == device) return s;
        return null;
    }
    Rectangle BoundsOf(Slot s)
    {
        List<MonInfo> all = GetMonitors();
        MonInfo m = FindMon(all, s.Device);
        return (m != null ? m : all[0]).Bounds;
    }
    int FreeId()
    {
        for (int id = 1; id <= MAX_MONITORS; id++)
        {
            bool used = false;
            foreach (Slot s in slots) if (s.Id == id) used = true;
            if (!used) return id;
        }
        return MAX_MONITORS + 1;
    }

    // brings the set of wallpaper windows in line with the monitors that exist now (start, hot-plug, resolution change, menu switch)
    void Reconcile()
    {
        if (exiting) return;
        List<MonInfo> want = Wanted();
        // 3.84: a monitor that is missing from the list is NOT closed at once. A display that goes to sleep (or a cable that blinks) drops out of the list for a moment, and the old code killed
        // the browser and started it again when the monitor came back: the wallpaper "restarted by itself" (every time the display woke up). Now the window is kept and docked again when the monitor returns.
        List<Slot> gone = new List<Slot>();
        foreach (Slot s in slots)
        {
            if (FindMon(want, s.Device) == null)
            {
                if (!s.Gone) { s.Gone = true; s.GoneAt = DateTime.UtcNow; LogRestart("monitor " + s.Id + " (" + s.Device + ") left the list of monitors (display asleep / off / unplugged): its wallpaper window is KEPT and waits"); }
                else if ((DateTime.UtcNow - s.GoneAt).TotalHours > 6) gone.Add(s);   // really unplugged for good
            }
            else if (s.Gone) { s.Gone = false; s.Miss = 0; LogRestart("monitor " + s.Id + " (" + s.Device + ") is back: the same window is docked again (no restart)"); }
        }
        // the primary monitor was changed in Windows (the old primary is still there, but is not the primary any more): slot 0 must sit on the primary one -> rebuild everything
        if (slots.Count > 0 && !slots[0].Gone && slots[0].Device != want[0].Device) { LogRestart("the primary monitor changed in Windows (order of monitors); 3.87: NO rebuild any more, the windows stay as they are. Restart by hand: tray -> Restart"); }   // 3.87: the list of monitors changes its order when a display wakes up / sleeps: that rebuilt everything
        if (gone.Count > 0) { foreach (Slot gs in gone) LogRestart("monitor " + gs.Id + " (" + gs.Device + ") was away for more than 6 hours -> its wallpaper window is closed"); CloseSlots(gone); foreach (Slot s in gone) slots.Remove(s); }
        // new monitors
        for (int i = 0; i < want.Count; i++)
        {
            if (FindSlot(want[i].Device) != null) continue;
            Slot s = new Slot();
            bool zeroUsed = false; foreach (Slot z in slots) if (z.Id == 0) zeroUsed = true;   // 3.87: the order of the monitors can change without a rebuild now
            s.Id = (i == 0 && !zeroUsed) ? 0 : FreeId();
            s.Device = want[i].Device;
            s.ProfileDir = (s.Id == 0) ? profileDir : profileDir + "_m" + s.Id;
            slots.Add(s);
            if (started && Directory.Exists(s.ProfileDir)) KillStaleBrowser(s.ProfileDir, true);   // at start everything was already cleaned in one pass
            LogRestart((started ? "monitor " : "program started: monitor ") + s.Id + " (" + s.Device + "): wallpaper window opened");
            LaunchSlot(s);
        }
        // existing windows: new position / size
        foreach (Slot s in slots) if (!s.Gone && !s.Finding && s.Hwnd != IntPtr.Zero && Native.IsWindow(s.Hwnd)) DockSlot(s);
    }

    // ---------------- browser ----------------
    static string FindBrowser()
    {
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        string la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string[] c = new string[] {
            Path.Combine(pf86, @"Microsoft\Edge\Application\msedge.exe"),
            Path.Combine(pf,   @"Microsoft\Edge\Application\msedge.exe"),
            Path.Combine(pf,   @"Google\Chrome\Application\chrome.exe"),
            Path.Combine(pf86, @"Google\Chrome\Application\chrome.exe"),
            Path.Combine(la,   @"Google\Chrome\Application\chrome.exe")
        };
        foreach (string p in c) if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p;
        return null;
    }
    void LaunchSlot(Slot s)
    {
        string exe = FindBrowser();
        if (exe == null)
        {
            MessageBox.Show("\u041d\u0435 \u0437\u043d\u0430\u0439\u0434\u0435\u043d\u043e Microsoft Edge \u0430\u0431\u043e Google Chrome.", "Yamato Desktop", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        try { Directory.CreateDirectory(s.ProfileDir); } catch (Exception) { }
        Rectangle b = BoundsOf(s);
        string page = port > 0 ? "http://127.0.0.1:" + port + "/index.html" : new Uri(indexPath).AbsoluteUri;
        string url = page + "?mon=" + s.Id;
        // --window-position makes kiosk (fullscreen) open on the right monitor from the very start
        string args = "--kiosk \"" + url + "\" --edge-kiosk-type=fullscreen --user-data-dir=\"" + s.ProfileDir + "\""
            + " --window-position=" + b.Left + "," + b.Top
            + " --no-first-run --no-default-browser-check --disable-session-crashed-bubble --noerrdialogs --disable-infobars"
            + " --autoplay-policy=no-user-gesture-required --disable-features=Translate,TranslateUI,CalculateNativeWinOcclusion,IntensiveWakeUpThrottling,OptimizationHints,MediaRouter,AutofillServerCommunication --overscroll-history-navigation=0"
            + " --disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows"
            + " --disable-extensions --disable-sync --disable-component-update --disable-default-apps --disable-breakpad --disable-domain-reliability --no-pings" + GpuFlags() + " --js-flags=--max-old-space-size=768"
            + " --disable-background-mode --use-fake-ui-for-media-stream";   // microphone for the AI chat: no permission bubble in kiosk mode (the page is our own local one)
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false; psi.CreateNoWindow = true;
            s.Proc = Process.Start(psi);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Yamato Desktop", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        s.Hwnd = IntPtr.Zero; s.FindAttempts = 0; s.Finding = true; s.Born = DateTime.UtcNow; s.LastHb = DateTime.UtcNow; findTimer.Start();
    }
    // every page sets its title to "Yamato Desktop ... [YDn]" (n = slot id), that is how the window of each monitor is recognised
    IntPtr FindBrowserWindow(Slot s)
    {
        IntPtr found = IntPtr.Zero;
        string tag = "[YD" + s.Id + "]";
        Native.EnumWindows(delegate(IntPtr h, IntPtr l)
        {
            StringBuilder cls = new StringBuilder(64); Native.GetClassName(h, cls, 64);
            if (cls.ToString() != "Chrome_WidgetWin_1") return true;
            StringBuilder t = new StringBuilder(256); Native.GetWindowText(h, t, 256);
            string title = t.ToString();
            if (title.IndexOf(TITLE_PART, StringComparison.OrdinalIgnoreCase) >= 0 && title.IndexOf(tag, StringComparison.Ordinal) >= 0 && OwnWindow(h, s)) { found = h; return false; }
            return true;
        }, IntPtr.Zero);
        return found;
    }
    // the title alone is not enough: the same page opened in the user's own browser has it too, and that window must never be put behind the icons
    bool OwnWindow(IntPtr h, Slot s)
    {
        uint pid; Native.GetWindowThreadProcessId(h, out pid);
        try { if (s.Proc != null && s.Proc.Id == (int)pid) return true; } catch (Exception) { }
        try   // the browser started itself again (an update): then its command line has our profile folder
        {
            using (ManagementObjectSearcher q = new ManagementObjectSearcher("SELECT CommandLine FROM Win32_Process WHERE ProcessId=" + pid))
                foreach (ManagementObject o in q.Get()) { string cl = o["CommandLine"] as string; return cl != null && CmdUsesProfile(cl, s.ProfileDir, true); }
        }
        catch (Exception) { }
        return false;
    }
    // runs every 500 ms while some window is still being waited for; a found window is docked on the NEXT tick (the page paints once first)
    void OnFindTick(object sender, EventArgs e)
    {
        bool any = false;
        foreach (Slot s in slots.ToArray())
        {
            if (!s.Finding) continue;
            if (s.Hwnd != IntPtr.Zero) { s.Finding = false; DockSlot(s); continue; }
            any = true;
            s.FindAttempts++;
            IntPtr h = FindBrowserWindow(s);
            if (h != IntPtr.Zero) s.Hwnd = h;
            else if (s.FindAttempts > 120)
            {
                s.Finding = false;
                if (!notFoundShown)
                {
                    notFoundShown = true;
                    tray.ShowBalloonTip(5000, "Yamato Desktop", "\u0412\u0456\u043a\u043d\u043e \u0448\u043f\u0430\u043b\u0435\u0440\u0438 \u043d\u0435 \u0437\u043d\u0430\u0439\u0434\u0435\u043d\u043e. \u0421\u043f\u0440\u043e\u0431\u0443\u0439 \u00ab\u041f\u0435\u0440\u0435\u0437\u0430\u043f\u0443\u0441\u0442\u0438\u0442\u0438\u00bb \u0432 \u043c\u0435\u043d\u044e \u0442\u0440\u0435\u044f.", ToolTipIcon.Warning);
                }
            }
        }
        bool wait = false;
        foreach (Slot s in slots) if (s.Finding) wait = true;
        if (!any && !wait) findTimer.Stop();
    }
    // closes the given windows together (asks all of them first, then waits), so 3 monitors do not take 3x longer
    void CloseSlots(List<Slot> list)
    {
        List<Process> procs = new List<Process>();
        foreach (Slot s in list)
        {
            if (s.Hwnd != IntPtr.Zero && Native.IsWindow(s.Hwnd))
            {
                uint pid; Native.GetWindowThreadProcessId(s.Hwnd, out pid);
                Native.PostMessage(s.Hwnd, 0x0010, IntPtr.Zero, IntPtr.Zero); // WM_CLOSE
                try { procs.Add(Process.GetProcessById((int)pid)); } catch (Exception) { }
            }
            else if (s.Proc != null)
            {
                try { if (!s.Proc.HasExited) procs.Add(s.Proc); } catch (Exception) { }
            }
            s.Hwnd = IntPtr.Zero; s.Finding = false;
        }
        DateTime end = DateTime.UtcNow.AddMilliseconds(3000);
        foreach (Process p in procs)
        {
            try
            {
                int ms = (int)Math.Max(100, (end - DateTime.UtcNow).TotalMilliseconds);
                if (!p.WaitForExit(ms)) p.Kill();
            }
            catch (Exception) { }
        }
    }
    // restart from the tray, the RESTART button or the AI chat: edit mode and chat mode are switched off, so the new window goes back behind the icons
    void DoRestart()
    {
        if (exiting) return;
        AskFlush();
        editMode = false; assistMode = false; looseMode = false;
        editItem.Text = EditText(false); aiItem.Text = AiText(false);
        RestartBrowser();
    }
    void RestartBrowser()
    {
        findTimer.Stop(); CloseSlots(new List<Slot>(slots)); slots.Clear(); Thread.Sleep(400); Reconcile();
    }

    // ---------------- docking behind the icons ----------------
    static int GetBuild()
    {
        try
        {
            Native.OSVERSIONINFOEX v = new Native.OSVERSIONINFOEX();
            v.dwOSVersionInfoSize = Marshal.SizeOf(typeof(Native.OSVERSIONINFOEX));
            if (Native.RtlGetVersion(ref v) == 0) return v.dwBuildNumber;
        }
        catch (Exception) { }
        return 0;
    }
    IntPtr FindWorkerW(IntPtr progman)
    {
        bool new24 = GetBuild() >= 26100;      // Windows 11 24H2+: WorkerW lives inside Progman
        IntPtr w = IntPtr.Zero;
        if (new24) w = Native.FindWindowEx(progman, IntPtr.Zero, "WorkerW", null);
        if (w == IntPtr.Zero)
        {
            IntPtr found = IntPtr.Zero;
            Native.EnumWindows(delegate(IntPtr top, IntPtr l)
            {
                if (Native.FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                {
                    IntPtr next = Native.FindWindowEx(IntPtr.Zero, top, "WorkerW", null);
                    if (next != IntPtr.Zero) found = next;
                }
                return true;
            }, IntPtr.Zero);
            w = found;
        }
        if (w == IntPtr.Zero && !new24) w = Native.FindWindowEx(progman, IntPtr.Zero, "WorkerW", null);
        return w;
    }
    // the primary window in edit mode stays "loose" (fullscreen, clickable); every other window - and the primary one outside edit mode - sits behind the icons
    void DockSlot(Slot s)
    {
        if (s.Id == 0 && (EditLoose || assistMode || looseMode)) Detach(); else Embed(s);
    }
    bool Embed(Slot s)
    {
        if (s.Hwnd == IntPtr.Zero || !Native.IsWindow(s.Hwnd)) return false;
        IntPtr progman = Native.FindWindow("Progman", null);
        if (progman == IntPtr.Zero) return false;
        UIntPtr res;
        Native.SendMessageTimeout(progman, 0x052C, new UIntPtr(0xD), new IntPtr(1), 0, 1000, out res);
        Native.SendMessageTimeout(progman, 0x052C, UIntPtr.Zero, IntPtr.Zero, 0, 1000, out res);
        IntPtr worker = FindWorkerW(progman);
        if (worker == IntPtr.Zero) return false;

        Native.SetParent(s.Hwnd, worker);
        int style = Native.GetWindowLong(s.Hwnd, GWL_STYLE);
        style &= ~(WS_POPUP | WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX);
        style |= WS_CHILD | WS_VISIBLE;
        Native.SetWindowLong(s.Hwnd, GWL_STYLE, style);
        int ex = Native.GetWindowLong(s.Hwnd, GWL_EXSTYLE);
        ex |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE; ex &= ~WS_EX_APPWINDOW;
        Native.SetWindowLong(s.Hwnd, GWL_EXSTYLE, ex);

        // WorkerW covers the whole virtual desktop, so the monitor rectangle is converted into its client coordinates
        // (a monitor to the left of / above the primary one simply gets negative coordinates)
        Rectangle b = BoundsOf(s);
        Native.POINT pt = new Native.POINT(); pt.X = b.Left; pt.Y = b.Top;
        Native.ScreenToClient(worker, ref pt);
        Native.SetWindowPos(s.Hwnd, IntPtr.Zero, pt.X, pt.Y, b.Width, b.Height, SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED | SWP_SHOWWINDOW);
        s.DockedAt = DateTime.UtcNow;
        return true;
    }
    void Detach()
    {
        if (slots.Count == 0) return;
        Slot s = slots[0];
        if (s.Hwnd == IntPtr.Zero || !Native.IsWindow(s.Hwnd)) return;
        Native.SetParent(s.Hwnd, IntPtr.Zero);
        int style = Native.GetWindowLong(s.Hwnd, GWL_STYLE);
        style &= ~WS_CHILD; style |= WS_POPUP | WS_VISIBLE;
        Native.SetWindowLong(s.Hwnd, GWL_STYLE, style);
        int ex = Native.GetWindowLong(s.Hwnd, GWL_EXSTYLE);
        ex &= ~(WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE); ex |= WS_EX_APPWINDOW;
        Native.SetWindowLong(s.Hwnd, GWL_EXSTYLE, ex);
        Rectangle b = BoundsOf(s);
        Native.SetWindowPos(s.Hwnd, HWND_TOPMOST, b.Left, b.Top, b.Width, b.Height, SWP_FRAMECHANGED | SWP_SHOWWINDOW);
        Native.SetForegroundWindow(s.Hwnd);
    }
    void ToggleEdit() { ToggleEdit(false); }
    void ToggleEdit(bool viaHotkey)
    {
        if (slots.Count == 0 || slots[0].Hwnd == IntPtr.Zero || !Native.IsWindow(slots[0].Hwnd)) return;
        bool wasLoose = EditLoose;
        editMode = !editMode;
        editFull = editMode && viaHotkey;   // Release 1.2 part 3d: Ctrl+Alt+E ALWAYS opens the fullscreen Edit (the setting is no longer needed)
        editItem.Text = EditText(editMode);
        if (wasLoose != EditLoose) DockSlot(slots[0]);   // part 18: with "embed" the window does not move at all, the page just opens / closes its editor
    }
    // ---------------- part 13: click the widgets without Edit mode ----------------
    // The page stays behind the icons (so every icon is visible). A low-level mouse hook watches the mouse: when it is over a widget (the page reports the rectangles)
    // and nothing else is under it but the desktop, the mouse messages are posted to the browser's render window and the click is not given to the desktop.
    // Windows that need the keyboard (chat, note editor, settings) ask for the loose mode (SetLoose): then the window is clickable the old way.
    // part 19: ALL of this runs on its own thread (own message loop), so a busy tray / HTTP / restart can never freeze the mouse of the whole computer.
    // The hook itself only reads numbers and decides about clicks; mouse MOVES are collected and posted to the page by a 16 ms timer (no work per raw mouse event).
    const int WH_MOUSE_LL = 14, WH_KEYBOARD_LL = 13;
    const int WM_MOUSEMOVE_ = 0x200, WM_LBUTTONDOWN_ = 0x201, WM_LBUTTONUP_ = 0x202, WM_RBUTTONDOWN_ = 0x204, WM_RBUTTONUP_ = 0x205, WM_MBUTTONDOWN_ = 0x207, WM_MBUTTONUP_ = 0x208, WM_MOUSEWHEEL_ = 0x20A;
    const int WM_KEYDOWN_ = 0x100, WM_KEYUP_ = 0x101, WM_CHAR_ = 0x102;
    readonly object hitLock = new object();
    Native.LowLevelMouseProc mouseProc, keyProc; IntPtr mouseHook = IntPtr.Zero, keyHook = IntPtr.Zero;
    Thread inputThread; System.Windows.Forms.Timer moveTimer;
    // part 21: an icon / folder that lies on a widget wins: the click opens / selects the icon, the widget does not take it.
    // A background thread reads the icon rectangles of Explorer's desktop list (screen pixels); the hook only looks at the cached numbers.
    // All of them are read only after something could have changed (a click on the desktop, another number of icons, the first / last icon moved); a still mouse = no reads at all.
    volatile bool iconDirty = true; int iconMoves = 0, iconMovesSeen = -1, iconFullAt = 0; string iconSig = "";
    volatile bool iconPri = true; readonly object iconLock = new object();
    volatile bool mouseLock = false;   // part 22: "lock" - the page gets no mouse at all (widgets do not react), the desktop works as usual
    bool FxLive() { return !mouseLock && IsFxOn(); }   // locked: the wallpaper does not see the mouse over the desktop either
    volatile bool iconPress = false;   // part 22: the current press started on an icon / folder (maybe lying on a widget): the page must not see it
    readonly AutoResetEvent iconWake = new AutoResetEvent(false);
    int[] iconRects = new int[0]; volatile int iconCount = 0; IntPtr iconLv = IntPtr.Zero; Thread iconThread;
    IntPtr FindDesktopList()
    {
        if (iconLv != IntPtr.Zero && Native.IsWindow(iconLv)) return iconLv;
        iconLv = IntPtr.Zero;
        IntPtr dv = IntPtr.Zero;
        IntPtr progman = Native.FindWindow("Progman", null);
        if (progman != IntPtr.Zero) dv = Native.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        if (dv == IntPtr.Zero)
        {
            IntPtr w = IntPtr.Zero;
            while ((w = Native.FindWindowEx(IntPtr.Zero, w, "WorkerW", null)) != IntPtr.Zero)
            {
                dv = Native.FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (dv != IntPtr.Zero) break;
            }
        }
        if (dv == IntPtr.Zero) return IntPtr.Zero;
        iconLv = Native.FindWindowEx(dv, IntPtr.Zero, "SysListView32", null);
        return iconLv;
    }
    void SetIcons(int[] list, int count) { lock (iconLock) { iconRects = list; } iconCount = count; }
    void ScanIcons()
    {
        IntPtr lv = FindDesktopList();
        if (lv == IntPtr.Zero || !Native.IsWindowVisible(lv)) { SetIcons(new int[0], 0); return; }   // desktop icons switched off
        UIntPtr res;
        if (Native.SendMessageTimeout(lv, 0x1004, UIntPtr.Zero, IntPtr.Zero, 2, 120, out res) == IntPtr.Zero) return;   // LVM_GETITEMCOUNT; Explorer busy: keep the old list
        int n = (int)(res.ToUInt64() & 0x7FFFFFFF);
        if (n <= 0 || n > 800) { SetIcons(new int[0], 0); return; }
        uint pid; Native.GetWindowThreadProcessId(lv, out pid);
        IntPtr ph = Native.OpenProcess(0x0438, false, pid);   // VM_OPERATION | VM_READ | VM_WRITE | QUERY_INFORMATION
        if (ph == IntPtr.Zero) { SetIcons(new int[0], 0); return; }
        IntPtr mem = IntPtr.Zero;
        try
        {
            mem = Native.VirtualAllocEx(ph, IntPtr.Zero, new UIntPtr(16), 0x3000, 0x04);
            if (mem == IntPtr.Zero) return;
            Native.POINT org = new Native.POINT(); org.X = 0; org.Y = 0;
            Native.ClientToScreen(lv, ref org);
            List<int> list = new List<int>();
            byte[] zero = new byte[16], buf = new byte[16];
            string sig = n + "|" + org.X + "," + org.Y;
            for (int k = 0; k < 2; k++)
            {
                UIntPtr wr, rd;
                Native.WriteProcessMemory(ph, mem, zero, new UIntPtr(16), out wr);
                if (Native.SendMessageTimeout(lv, 0x100E, new UIntPtr((uint)(k == 0 ? 0 : n - 1)), mem, 2, 120, out res) != IntPtr.Zero && Native.ReadProcessMemory(ph, mem, buf, new UIntPtr(16), out rd)) sig += "|" + BitConverter.ToString(buf);
            }
            if (!iconDirty && sig == iconSig && unchecked(Environment.TickCount - iconFullAt) < 20000) return;
            iconDirty = false; iconSig = sig; iconFullAt = Environment.TickCount;
            for (int i = 0; i < n; i++)
            {
                UIntPtr wr, rd;
                Native.WriteProcessMemory(ph, mem, zero, new UIntPtr(16), out wr);   // rect.left = 0 = LVIR_BOUNDS (icon + name)
                if (Native.SendMessageTimeout(lv, 0x100E, new UIntPtr((uint)i), mem, 2, 120, out res) == IntPtr.Zero || res == UIntPtr.Zero) continue;   // LVM_GETITEMRECT
                if (!Native.ReadProcessMemory(ph, mem, buf, new UIntPtr(16), out rd)) continue;
                int l = BitConverter.ToInt32(buf, 0), tp = BitConverter.ToInt32(buf, 4), r = BitConverter.ToInt32(buf, 8), b = BitConverter.ToInt32(buf, 12);
                if (r <= l || b <= tp) continue;
                list.Add(org.X + l); list.Add(org.Y + tp); list.Add(r - l); list.Add(b - tp);
            }
            SetIcons(list.ToArray(), list.Count / 4);
        }
        finally
        {
            if (mem != IntPtr.Zero) Native.VirtualFreeEx(ph, mem, UIntPtr.Zero, 0x8000);
            Native.CloseHandle(ph);
        }
    }
    void IconLoop()
    {
        while (!exiting)
        {
            int mv = iconMoves;
            try { if (!iconPri) SetIcons(new int[0], 0); else if (iconDirty || mv != iconMovesSeen) { iconMovesSeen = mv; ScanIcons(); } } catch (Exception) { }
            if (iconWake.WaitOne(iconPri ? 400 : 1000)) Thread.Sleep(40);   // at once when an icon was dropped somewhere else
        }
    }
    void StartIconScan()
    {
        if (iconThread != null) return;
        try { iconThread = new Thread(IconLoop); iconThread.IsBackground = true; iconThread.Start(); } catch (Exception) { iconThread = null; }
    }
    bool OverIcon(int px, int py)
    {
        if (!iconPri) return false;
        int[] rc; lock (iconLock) { rc = iconRects; }
        for (int i = 0; i + 3 < rc.Length; i += 4)
            if (px >= rc[i] && py >= rc[i + 1] && px < rc[i] + rc[i + 2] && py < rc[i + 1] + rc[i + 3]) return true;
        return false;
    }
    volatile bool fwdCap = false, fwdInside = false, fxDown = false, moveDirty = false;
    int fwdBtn = 0, fxBtn = 0, curX = 0, curY = 0, idleTicks = 0;
    CursorPad pad = null; volatile bool movePosted = false; long moveAt = 0;
    Slot fwdSlot = null, typeSlot = null;   // 2.1: the page that has the mouse (hover / a press that started there) and the page that gets the keys
    Slot SlotById(string id)
    {
        int n; if (!int.TryParse(id, out n)) n = 0;
        try { foreach (Slot s in slots.ToArray()) if (s.Id == n) return s; } catch (Exception) { }
        return null;
    }
    static bool Alive(Slot s) { return s != null && !s.Gone && s.Hwnd != IntPtr.Zero && Native.IsWindow(s.Hwnd); }
    // the page on the monitor under the point
    Slot SlotAt(int px, int py)
    {
        try { for (int i = 0; i < slots.Count; i++) { Slot s = slots[i]; if (Alive(s) && RefreshBounds(s) && s.Bounds.Contains(px, py)) return s; } } catch (Exception) { }
        return null;
    }
    // part 20: the mouse wheel over a widget / the editor. Chromium takes the wheel either on its render window or on the top window - which one works depends on the build,
    // so the host tries both: wheelMode 0 = auto (starts with the render window, switches when the page reports that nothing arrived), 1 = render window, 2 = top window.
    volatile int wheelMode = 0, wheelAuto = 0; int wheelFwd = 0, wheelSeen = 0, wheelFwdBase = 0, wheelSeenBase = 0, wheelBatchAt = 0;
    int WheelTargetIsTop() { return wheelMode == 2 ? 1 : wheelMode == 1 ? 0 : (wheelAuto == 1 ? 1 : 0); }
    // Release 1.1 part 23: the third wheel way. Posting WM_MOUSEWHEEL to Chromium does not work on every build (the test field showed "host sent 168, page got 0"),
    // so the host can keep the turns itself and the page asks for them (/__wheel, a long request that returns when the wheel turns) and scrolls the element under the cursor.
    // wheelMode 3 = this way always; auto goes render window -> top window -> this way when nothing arrives.
    readonly object wheelLock = new object();
    bool WheelInject() { return wheelMode == 3 || (wheelMode == 0 && (wheelAuto >= 2 || MouseInject())); }
    void QueueWheel(Slot s, int delta, int x, int y, int keys)
    {
        lock (wheelLock)
        {
            if (Environment.TickCount - s.WheelPollAt > 20000) s.WheelAcc = 0;   // nobody listened for a long time: old turns are dropped
            s.WheelAcc += delta; s.WheelX = x; s.WheelY = y; s.WheelKeys = keys; s.WheelSeq++;
            Monitor.PulseAll(wheelLock);
        }
    }
    void SetWheelMode(string m)
    {
        int n = m == "inject" ? 3 : m == "top" ? 2 : m == "page" ? 1 : 0;
        if (n == wheelMode) return;
        wheelMode = n; wheelAuto = 0; wheelFwdBase = wheelFwd; wheelSeenBase = wheelSeen;
    }
    void SetWheelSeen(int seen)
    {
        if (seen < wheelSeen) { wheelSeenBase = 0; wheelFwdBase = wheelFwd; }   // the page was reloaded: its counter started again
        if (seen > wheelSeen) { wheelFwdBase = wheelFwd; wheelSeenBase = seen; }   // the wheel reached the page: this window works
        wheelSeen = seen;
    }
    // Release 1.3 part 55: the MOUSE through the host. Posting WM_MOUSEMOVE / WM_LBUTTON* to Chromium does not reach the page on every browser build (the same thing the wheel had:
    // "host sent 168, page got 0"), and then the wallpaper ignores the mouse whenever it sits behind the icons (not fullscreen). Like the wheel, the host can keep the events itself:
    // the page asks for them (/__mouse, a long request) and plays them to the element under the cursor. mouseMode 1 = posted messages only, 2 = this way always,
    // 0 = auto: this way from the first moment (it works on every build; waiting to find out that the posted messages are lost left the desktop dead for 3 s after every start),
    // a few moves are ALSO posted: if the page really sees them, the posted messages take over (then the browser does hover, lists and the text caret itself).
    readonly object mouseQLock = new object();
    int probeLeft = 48, probeSeen = -1; DateTime probeAt = DateTime.MinValue;
    volatile int mouseMode = 0, mouseAuto = 1; int mouseFwd = 0, mouseSeen = 0, mouseFwdBase = 0, mouseSeenBase = 0, mouseBatchAt = 0;
    bool MouseInject() { return mouseMode == 2 || (mouseMode == 0 && mouseAuto == 1); }
    void QueueMouse(Slot s, uint msgId, int x, int y, int keys)
    {
        string t;
        if (msgId == (uint)WM_MOUSEMOVE_) t = "m,0";
        else if (msgId == (uint)WM_LBUTTONDOWN_) t = "d,1"; else if (msgId == (uint)WM_RBUTTONDOWN_) t = "d,2"; else if (msgId == (uint)WM_MBUTTONDOWN_) t = "d,3";
        else if (msgId == (uint)WM_LBUTTONUP_) t = "u,1"; else if (msgId == (uint)WM_RBUTTONUP_) t = "u,2"; else if (msgId == (uint)WM_MBUTTONUP_) t = "u,3";
        else return;
        string item = t + "," + x + "," + y + "," + keys; List<string> mouseQ = s.MouseQ;
        lock (mouseQLock)
        {
            if (unchecked(Environment.TickCount - s.MousePollAt) > 20000) mouseQ.Clear();   // nobody listened for a long time: old events are dropped
            if (t[0] == 'm' && mouseQ.Count > 0 && mouseQ[mouseQ.Count - 1].StartsWith("m,")) mouseQ[mouseQ.Count - 1] = item;   // moves are merged: only the last position matters
            else { if (mouseQ.Count >= 200) mouseQ.RemoveAt(0); mouseQ.Add(item); }
            s.MouseSeq++;
            Monitor.PulseAll(mouseQLock);
        }
    }
    void SetMouseMode(string m)
    {
        int n = m == "inject" ? 2 : m == "page" ? 1 : 0;
        if (n == mouseMode) return;
        mouseMode = n; mouseAuto = 1; probeLeft = 48; probeSeen = -1; mouseFwdBase = mouseFwd; mouseSeenBase = mouseSeen;
        Diag("mouse path set to " + m);
    }
    void SetMouseSeen(int seen)
    {
        if (seen < mouseSeen) { mouseSeenBase = 0; mouseFwdBase = mouseFwd; }   // the page was reloaded: its counter started again
        if (seen > mouseSeen) { mouseFwdBase = mouseFwd; mouseSeenBase = seen; }   // the mouse reached the page: this way works
        mouseSeen = seen;
        if (mouseMode == 0 && mouseAuto == 1 && probeSeen >= 0 && seen - probeSeen >= 8 && !EditLoose && !assistMode && !looseMode && (DateTime.UtcNow - probeAt).TotalSeconds < 4)
        { mouseAuto = 0; probeSeen = -1; Diag("mouse: the page sees the posted messages -> the direct way"); }
    }
    // typing without leaving the icon layer: while the page has a text field in focus (/__typing) the keys are caught here and posted to the page
    volatile bool typingOn = false; IntPtr typingFg = IntPtr.Zero; int keysFwd = 0, typingKilled = 0;
    volatile bool typingForeignOk = false; int pageClickAt = 0;   // part 52: typing was switched on by a real click on the page while a program window is in front (the window stays in front, its keys are not stolen later)
    static int fxOn = -1;   // "the wallpaper sees the mouse on the whole desktop" (cursor effect, click effect)
    static bool IsFxOn()
    {
        if (fxOn >= 0) return fxOn == 1;
        try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\YamatoDesktop")) { object v = k == null ? null : k.GetValue("Fx"); fxOn = (v == null || Convert.ToInt32(v) != 0) ? 1 : 0; } }
        catch (Exception) { fxOn = 1; }
        return fxOn == 1;
    }
    static void SetFxOn(bool on)
    {
        fxOn = on ? 1 : 0;
        try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\YamatoDesktop")) k.SetValue("Fx", on ? 1 : 0); } catch (Exception) { }
    }
    void SetTyping(bool on, Slot page)
    {
        if (page == null || (!on && typeSlot != page && typeSlot != null)) return;   // a page that lost the keys earlier says "off" later
        if (on == typingOn && typeSlot == page) return;
        typeSlot = page;
        bool foreignOk = false;
        if (on && ForeignFgOnPageScreen(page))
        {
            // part 52: a click on the note / chat field a moment ago = the user MEANS the wallpaper (the program window only stays in front, the click went through the host to the page). No click = a stale field, the browser keeps its keys (part 48)
            if (unchecked(Environment.TickCount - pageClickAt) > 4000) { typingKilled++; Diag("typing refused: a program window is in front on this screen, no click on the page"); return; }
            foreignOk = true;
        }
        typingForeignOk = foreignOk;
        if (on) { typingFg = Native.GetForegroundWindow(); capsHeld = false; capsTog = (Native.GetKeyState(0x14) & 1) != 0; diagKeys = 0; typingOn = true; Diag("typing ON: caps=" + capsTog + " shift=" + KeyDown(0x10) + " ctrl=" + KeyDown(0x11) + " fg=" + typingFg.ToInt64().ToString("X")); }
        else { typingOn = false; Diag("typing OFF"); }
    }
    // Release 1.2 part 3: detailed diagnostics. One text file in %TEMP% (yd-diag.log, capped at 300 KB); the page can add its own lines (/__diag) and read the tail back
    static readonly object diagLock = new object();
    static void Diag(string text)
    {
        try
        {
            lock (diagLock)
            {
                string lf = Path.Combine(Path.GetTempPath(), "yd-diag.log");
                if (File.Exists(lf) && new FileInfo(lf).Length > 300000) { try { File.Delete(lf + ".old"); File.Move(lf, lf + ".old"); } catch (Exception) { File.Delete(lf); } }
                File.AppendAllText(lf, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + text + "\r\n");
            }
        }
        catch (Exception) { }
    }
    static string DiagTail(string name, int max)
    {
        try
        {
            string f = Path.Combine(Path.GetTempPath(), name); if (!File.Exists(f)) return "(no " + name + ")";
            lock (diagLock) { string t = File.ReadAllText(f); return t.Length > max ? t.Substring(t.Length - max) : t; }
        }
        catch (Exception e) { return "(cannot read " + name + ": " + e.Message + ")"; }
    }
    static bool KeyDown(int vk) { return (Native.GetAsyncKeyState(vk) & 0x8000) != 0; }   // the PHYSICAL state: GetKeyState inside a low-level hook is not up to date
    volatile bool capsTog = false, capsHeld = false; int diagKeys = 0;
    void SetLoose(bool on)
    {
        if (looseMode == on) return;
        if (slots.Count == 0 || slots[0].Hwnd == IntPtr.Zero || !Native.IsWindow(slots[0].Hwnd)) return;
        looseMode = on; fwdCap = false; fwdInside = false;
        if (EditLoose || assistMode) return;   // already loose for another reason
        DockSlot(slots[0]);
    }
    void SetHitRects(Slot s, string body)
    {
        try
        {
            int bar = body.IndexOf('|'); double dpr = 1.0;
            if (bar > 0) double.TryParse(body.Substring(0, bar), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dpr);
            if (dpr < 0.5 || dpr > 6) dpr = 1.0;
            string rest = bar >= 0 ? body.Substring(bar + 1) : body;
            List<int> list = new List<int>();
            foreach (string part in rest.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] f = part.Split(',');
                if (f.Length != 4 && f.Length != 5) continue;
                int[] v = new int[5]; bool ok = true;
                for (int i = 0; i < f.Length; i++) { if (!int.TryParse(f[i], out v[i])) { ok = false; break; } }
                if (ok && v[2] > 0 && v[3] > 0) list.AddRange(v);   // v[4] = 1: a solid rectangle (the Edit window): an icon under it does NOT win
                if (list.Count >= 5 * 64) break;
            }
            lock (hitLock) { s.HitRects = list.ToArray(); s.HitDpr = dpr; }
        }
        catch (Exception) { }
    }
    void InstallMouseHook()
    {
        try
        {
            if (inputThread != null) return;
            inputThread = new Thread(InputLoop);
            inputThread.IsBackground = true;
            inputThread.Start();
            StartIconScan();
        }
        catch (Exception) { inputThread = null; }
    }
    void InputLoop()
    {
        try
        {
            mouseProc = new Native.LowLevelMouseProc(MouseHookProc);
            keyProc = new Native.LowLevelMouseProc(KeyHookProc);
            IntPtr hm = Native.GetModuleHandle(null);
            mouseHook = Native.SetWindowsHookEx(WH_MOUSE_LL, mouseProc, hm, 0);
            keyHook = Native.SetWindowsHookEx(WH_KEYBOARD_LL, keyProc, hm, 0);
            try { pad = new CursorPad(); pad.Moved = delegate { movePosted = false; MoveTick(); }; pad.KindChanged = delegate { PlacePad(curX, curY); }; } catch (Exception) { pad = null; }
            moveTimer = new System.Windows.Forms.Timer(); moveTimer.Interval = 10;
            moveTimer.Tick += delegate { MoveTick(); };
            Application.Run();
        }
        catch (Exception) { }
    }
    void RemoveMouseHook()
    {
        try { if (mouseHook != IntPtr.Zero) Native.UnhookWindowsHookEx(mouseHook); } catch (Exception) { }
        try { if (keyHook != IntPtr.Zero) Native.UnhookWindowsHookEx(keyHook); } catch (Exception) { }
        mouseHook = IntPtr.Zero; keyHook = IntPtr.Zero;
    }
    IntPtr MouseHookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && !exiting)
        {
            try { if (HandleMouse(wParam.ToInt32(), lParam)) return new IntPtr(1); } catch (Exception) { fwdCap = false; }
        }
        return Native.CallNextHookEx(mouseHook, nCode, wParam, lParam);
    }
    IntPtr KeyHookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && !exiting && typingOn)
        {
            try { if (HandleKey(wParam.ToInt32(), lParam)) return new IntPtr(1); } catch (Exception) { }
        }
        return Native.CallNextHookEx(keyHook, nCode, wParam, lParam);
    }
    // Release 1.3 part 48: a program window (browser, game, ...) is in front on the same screen as the page: its keys are NOT for the notes / text fields of the wallpaper
    bool ForeignFgOnPageScreen(Slot s)
    {
        try
        {
            IntPtr fg = Native.GetForegroundWindow();
            if (fg == IntPtr.Zero || s == null || s.Hwnd == IntPtr.Zero) return false;
            if (fg == s.Hwnd || Native.IsChild(s.Hwnd, fg)) return false;
            StringBuilder sb = new StringBuilder(64);
            Native.GetClassName(fg, sb, 64);
            string cls = sb.ToString();
            if (IsDeskClass(cls) || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd") return false;
            return Native.MonitorFromWindow(fg, 2) == Native.MonitorFromWindow(s.Hwnd, 2);
        }
        catch (Exception) { return false; }
    }
    static bool IsDeskClass(string cls)
    {
        return cls == "SysListView32" || cls == "SHELLDLL_DefView" || cls == "WorkerW" || cls == "Progman";
    }
    bool RefreshBounds(Slot s)
    {
        if (Environment.TickCount - s.BoundsAt > 1500 || s.BoundsOwner != s.Hwnd) { try { s.Bounds = BoundsOf(s); s.BoundsAt = Environment.TickCount; s.BoundsOwner = s.Hwnd; } catch (Exception) { return false; } }   // not on every mouse move
        return true;
    }
    // is the desktop itself (not another program's window, not the taskbar) under the point?
    bool DesktopHit(int px, int py, Slot s)
    {
        Native.POINT pt = new Native.POINT(); pt.X = px; pt.Y = py;
        IntPtr w = Native.WindowFromPoint(pt);
        if (pad != null && w == pad.Handle) w = pad.Under(pt);
        if (w == IntPtr.Zero) return false;
        if (w == s.Hwnd || Native.IsChild(s.Hwnd, w)) return true;
        StringBuilder sb = new StringBuilder(64);
        Native.GetClassName(w, sb, 64);
        return IsDeskClass(sb.ToString());
    }
    bool OverWidget(int px, int py, Slot s) { bool solid; return OverWidget(px, py, s, out solid); }
    bool OverWidget(int px, int py, Slot s, out bool solid)
    {
        solid = false;
        int[] rc; double dpr;
        lock (hitLock) { rc = s.HitRects; dpr = s.HitDpr; }
        if (rc.Length == 0) return false;
        if (!RefreshBounds(s)) return false;
        Rectangle b = s.Bounds;
        double cx = (px - b.Left) / dpr, cy = (py - b.Top) / dpr;
        bool inside = false;
        for (int i = 0; i + 4 < rc.Length; i += 5)
        {
            if (cx >= rc[i] && cy >= rc[i + 1] && cx < rc[i] + rc[i + 2] && cy < rc[i + 1] + rc[i + 3]) { inside = true; if (rc[i + 4] != 0) solid = true; }   // 2 = the dock: it also takes desktop icons (OverDock)
        }
        return inside && DesktopHit(px, py, s);
    }
    // part 22: the page owns this point: a widget (an icon / folder lying on it wins) or the Edit window (it covers icons, nothing wins over it)
    // 2.0: a desktop icon was dragged onto the dock
    bool OverDock(int px, int py, Slot s)
    {
        if (!Alive(s) || !OverWidget(px, py, s)) return false;
        int[] rc; double dpr; lock (hitLock) { rc = s.HitRects; dpr = s.HitDpr; }
        double cx = (px - s.Bounds.Left) / dpr, cy = (py - s.Bounds.Top) / dpr;
        for (int i = 0; i + 4 < rc.Length; i += 5) if (rc[i + 4] == 2 && cx >= rc[i] && cy >= rc[i + 1] && cx < rc[i] + rc[i + 2] && cy < rc[i + 1] + rc[i + 3]) return true;
        return false;
    }
    bool iconDrag = false; int dragX, dragY;   // the left button went down on an icon here
    // the real release was kept from Explorer: Esc ends its drag (the icon stays where it was), then it gets a release after all
    static void EndDrop(int mon)
    {
        Native.keybd_event(0x1B, 0, 0, UIntPtr.Zero); Native.keybd_event(0x1B, 0, 2, UIntPtr.Zero); Thread.Sleep(60);
        Native.mouse_event(4, 0, 0, 0, UIntPtr.Zero); Thread.Sleep(60);
        TaskWins.Dropped(mon, AppList.AddDesktopSelection());
    }
    bool OverPage(int px, int py, Slot s) { bool solid; return OverWidget(px, py, s, out solid) && (solid || !OverIcon(px, py)); }
    bool OverDesktop(int px, int py, Slot s)
    {
        if (!RefreshBounds(s)) return false;
        return s.Bounds.Contains(px, py) && DesktopHit(px, py, s);
    }
    IntPtr RenderWindowOf(Slot s)
    {
        if (s.Render != IntPtr.Zero && s.RenderOwner == s.Hwnd && Native.IsWindow(s.Render)) return s.Render;
        IntPtr found = IntPtr.Zero;
        try
        {
            Native.EnumChildWindows(s.Hwnd, delegate(IntPtr h, IntPtr l)
            {
                StringBuilder sb = new StringBuilder(64);
                Native.GetClassName(h, sb, 64);
                if (sb.ToString() == "Chrome_RenderWidgetHostHWND") { found = h; return false; }
                return true;
            }, IntPtr.Zero);
        }
        catch (Exception) { }
        if (found == IntPtr.Zero) found = s.Hwnd;
        s.Render = found; s.RenderOwner = s.Hwnd; s.RrOwner = IntPtr.Zero;
        return found;
    }
    static IntPtr MakeLParam(int x, int y) { return new IntPtr(((y & 0xFFFF) << 16) | (x & 0xFFFF)); }
    void PostMouse(Slot s, uint msgId, int px, int py, uint wheelData, bool outside)
    {
        IntPtr rw = RenderWindowOf(s);
        int nowT = Environment.TickCount;
        if (s.RrOwner != rw || nowT - s.RrAt > 400) { if (!Native.GetWindowRect(rw, out s.Rr)) return; s.RrAt = nowT; s.RrOwner = rw; }   // the window rectangle is not asked on every move
        Native.RECT rr = s.Rr;
        int x = px - rr.Left, y = py - rr.Top;
        if (outside) { x = -1; y = -1; }
        int keys = 0;
        if (fwdCap && fwdBtn == 1) keys |= 0x1;
        if (fwdCap && fwdBtn == 2) keys |= 0x2;
        if (fwdCap && fwdBtn == 3) keys |= 0x10;
        if (Native.GetKeyState(0x11) < 0) keys |= 0x8;
        if (Native.GetKeyState(0x10) < 0) keys |= 0x4;
        if (msgId == WM_MOUSEWHEEL_)
        {
            int delta = (short)((wheelData >> 16) & 0xFFFF);
            if (s.Id != 0 || WheelInject()) { QueueWheel(s, delta, x, y, keys); wheelFwd++; return; }
            IntPtr tw = (WheelTargetIsTop() == 1 && s.Hwnd != IntPtr.Zero) ? s.Hwnd : rw;
            Native.PostMessage(tw, msgId, new IntPtr((delta << 16) | (keys & 0xFFFF)), MakeLParam(px, py));   // the wheel uses screen coordinates
            wheelFwd++; if (wheelFwd - wheelFwdBase == 1) wheelBatchAt = Environment.TickCount;
            // auto: 3 wheel steps went out, 1.5 s passed and the page (it reports every 0.5 s) saw none -> try the other window next time
            if (wheelMode == 0 && wheelFwd - wheelFwdBase >= 3 && Environment.TickCount - wheelBatchAt > 1500 && wheelSeen - wheelSeenBase <= 0) { wheelAuto = (wheelAuto + 1) % 3; wheelFwdBase = wheelFwd; wheelSeenBase = wheelSeen; }
        }
        else
        {
            mouseFwd++;
            if (s.Id != 0 || MouseInject())   // the extra monitors always take the sure way
            {
                QueueMouse(s, msgId, x, y, keys);
                if (s.Id == 0 && mouseMode == 0 && probeLeft > 0 && msgId == WM_MOUSEMOVE_ && !outside && !fwdCap && DateTime.UtcNow > s.DockedAt && (DateTime.UtcNow - s.DockedAt).TotalSeconds > 6)
                {
                    if (probeSeen < 0) probeSeen = mouseSeen;
                    probeLeft--; probeAt = DateTime.UtcNow; Native.PostMessage(rw, msgId, IntPtr.Zero, MakeLParam(x, y));
                }
                return;
            }
            Native.PostMessage(rw, msgId, new IntPtr(keys), MakeLParam(x, y));
            if (mouseFwd - mouseFwdBase == 1) mouseBatchAt = Environment.TickCount;
            // auto: the posted messages stopped to arrive (the page reports every 0.5 s) -> the page gets the mouse through /__mouse again
            if (mouseMode == 0 && mouseAuto == 0 && mouseFwd - mouseFwdBase >= 12 && unchecked(Environment.TickCount - mouseBatchAt) > 900 && mouseSeen - mouseSeenBase <= 0)
            {
                mouseAuto = 1; Diag("mouse: " + (mouseFwd - mouseFwdBase) + " posted messages, the page saw none -> the mouse goes through /__mouse now");
            }
        }
    }
    // the right cursor while the pointer is over something clickable of the page (never while a file is being dragged over it)
    void PlacePad(int x, int y)
    {
        if (pad == null) return;
        bool on = false;
        if (pad.Kind != 0 && !(EditLoose || assistMode || looseMode) && !mouseLock && slots.Count > 0 && (fwdCap || !KeyDown(1)))
            try { Slot ps = SlotAt(x, y); on = fwdCap || (ps != null && OverPage(x, y, ps)); } catch (Exception) { }
        pad.Place(x, y, on);
    }
    // while the mouse moves: the page gets the position (over a widget / panel, and - with the "whole desktop" switch - over the whole desktop for the cursor effect)
    void MoveTick()
    {
        try
        {
            if (!moveDirty) { if (++idleTicks > 10) { idleTicks = 0; moveTimer.Stop(); } return; }
            moveDirty = false; idleTicks = 0;
            PlacePad(curX, curY);
            if (EditLoose || assistMode || looseMode || slots.Count == 0) { fwdInside = false; return; }
            int x = curX, y = curY;
            Slot s = fwdCap && fwdSlot != null ? fwdSlot : SlotAt(x, y);
            if (fwdInside && fwdSlot != null && fwdSlot != s) { fwdInside = false; if (Alive(fwdSlot)) PostMouse(fwdSlot, (uint)WM_MOUSEMOVE_, x, y, 0, true); }   // the pointer went to another monitor
            if (!Alive(s)) return;
            if (fwdCap) { PostMouse(s, (uint)WM_MOUSEMOVE_, x, y, 0, false); return; }
            bool over = OverPage(x, y, s) || (FxLive() && OverDesktop(x, y, s));
            if (over) { PostMouse(s, (uint)WM_MOUSEMOVE_, x, y, 0, false); fwdInside = true; fwdSlot = s; }
            else if (fwdInside) { fwdInside = false; PostMouse(s, (uint)WM_MOUSEMOVE_, x, y, 0, true); }   // out at once: the old 4 ticks left a widget lit when the mouse stopped right after it
        }
        catch (Exception) { }
    }
    bool HandleMouse(int m, IntPtr lParam)
    {
        bool isMove = m == WM_MOUSEMOVE_;
        bool isDown = m == WM_LBUTTONDOWN_ || m == WM_RBUTTONDOWN_ || m == WM_MBUTTONDOWN_;
        bool isUp = m == WM_LBUTTONUP_ || m == WM_RBUTTONUP_ || m == WM_MBUTTONUP_;
        bool isWheel = m == WM_MOUSEWHEEL_;
        if (!isMove && !isDown && !isUp && !isWheel) return false;
        int mx = Marshal.ReadInt32(lParam, 0), my = Marshal.ReadInt32(lParam, 4);   // no allocations per mouse event
        if ((Marshal.ReadInt32(lParam, 12) & 1) != 0) return false;   // injected by another program: leave it alone
        if (EditLoose || assistMode || looseMode || slots.Count == 0) { fwdCap = false; fwdInside = false; fxDown = false; iconPress = false; return false; }
        if (isMove)
        {
            curX = mx; curY = my; moveDirty = true; iconMoves++;
            long mt = Stopwatch.GetTimestamp();   // the first move goes out right after this hook returns, the next ones at most every 4 ms; the timer only catches the last one
            if (pad != null && !movePosted && (mt - moveAt) * 1000 > 4 * Stopwatch.Frequency) { movePosted = true; moveAt = mt; Native.PostMessage(pad.Handle, CursorPad.WM_MOVED, IntPtr.Zero, IntPtr.Zero); }
            if (moveTimer != null && !moveTimer.Enabled) moveTimer.Start();
            return false;
        }
        Slot s = (fwdCap || fxDown) && fwdSlot != null ? fwdSlot : SlotAt(mx, my);
        if (!Alive(s)) { fwdCap = false; return false; }
        int btn = (m == WM_LBUTTONDOWN_ || m == WM_LBUTTONUP_) ? 1 : (m == WM_RBUTTONDOWN_ || m == WM_RBUTTONUP_) ? 2 : 3;
        uint dn = btn == 1 ? (uint)WM_LBUTTONDOWN_ : btn == 2 ? (uint)WM_RBUTTONDOWN_ : (uint)WM_MBUTTONDOWN_;
        uint upMsg = btn == 1 ? (uint)WM_LBUTTONUP_ : btn == 2 ? (uint)WM_RBUTTONUP_ : (uint)WM_MBUTTONUP_;
        if (fwdCap)   // a press that started on a widget goes on to the page until the button is released (dragging, sliders)
        {
            if (isUp && btn == fwdBtn)
            {
                PostMouse(s, upMsg, mx, my, 0, false);
                fwdCap = false;
                return true;
            }
            if (isWheel) { PostMouse(s, (uint)WM_MOUSEWHEEL_, mx, my, unchecked((uint)Marshal.ReadInt32(lParam, 8)), false); return true; }
            return isDown || isUp;
        }
        bool over = OverPage(mx, my, s);   // part 21: an icon / folder on a widget keeps its click
        if (isDown && !over && typingOn) { typingOn = false; typingKilled++; Diag("typing OFF: click outside the page"); }   // a click elsewhere ends "typing into the wallpaper"
        if (isWheel)
        {
            if (!over) return false;
            PostMouse(s, (uint)WM_MOUSEWHEEL_, mx, my, unchecked((uint)Marshal.ReadInt32(lParam, 8)), false);
            return true;
        }
        if (!over && pad != null) pad.Place(0, 0, false);   // this click belongs to somebody else: the pad must not lie under it
        if (isUp && !over && OverDesktop(mx, my, s)) { iconDirty = true; iconWake.Set(); }   // an icon may have been moved, sorted, deleted ...
        bool dropped = false;
        if (btn == 1 && isDown) { iconDrag = !over && OverIcon(mx, my); dragX = mx; dragY = my; }
        else if (btn == 1 && iconDrag)
        {
            iconDrag = false; Slot ds = SlotAt(mx, my);
            if (Math.Abs(mx - dragX) + Math.Abs(my - dragY) > 12 && OverDock(mx, my, ds)) { dropped = true; int mon = ds.Id; Thread t = new Thread(delegate() { try { EndDrop(mon); } catch (Exception) { } }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); }
        }
        if (isDown)
        {
            if (over)
            {
                fwdSlot = s; fwdCap = true; fwdBtn = btn; if (btn == 1) pageClickAt = Environment.TickCount;   // part 52
                PostMouse(s, (uint)WM_MOUSEMOVE_, mx, my, 0, false);
                PostMouse(s, dn, mx, my, 0, false);
                return true;
            }
            if (iconPri && OverIcon(mx, my) && OverWidget(mx, my, s))   // part 22: a press on an icon / folder (also one lying under a widget): only the desktop gets it, the widget must not start to move
            {
                iconPress = true;
                return false;
            }
            if (FxLive() && OverDesktop(mx, my, s))   // the desktop keeps the click, the page only SEES it (click effect)
            {
                fwdSlot = s; fxDown = true; fxBtn = btn;
                PostMouse(s, (uint)WM_MOUSEMOVE_, mx, my, 0, false);
                PostMouse(s, dn, mx, my, 0, false);
            }
            return false;
        }
        if (iconPress && isUp) { iconPress = false; iconDirty = true; iconWake.Set(); return dropped; }   // the icon may have been dragged somewhere else: rescan soon
        if (fxDown && btn == fxBtn) { fxDown = false; PostMouse(s, upMsg, mx, my, 0, false); }
        return dropped;   // a release without our press (it started on the desktop): not ours
    }
    // keys while the page has a text field in focus: posted to the page, not given to the program that has the focus
    bool HandleKey(int m, IntPtr lParam)
    {
        bool down = m == 0x100 || m == 0x104, up = m == 0x101 || m == 0x105;
        if (!down && !up) return false;
        int vk = Marshal.ReadInt32(lParam, 0), scan = Marshal.ReadInt32(lParam, 4);
        int flags = Marshal.ReadInt32(lParam, 8);
        if ((flags & 0x10) != 0) return false;   // injected
        if (EditLoose || assistMode || looseMode || slots.Count == 0) return false;
        if (Native.GetForegroundWindow() != typingFg) { typingOn = false; typingKilled++; Diag("typing OFF: the foreground window changed"); return false; }
        if (!typingForeignOk && ForeignFgOnPageScreen(typeSlot)) { typingOn = false; typingKilled++; Diag("typing OFF: a program window is in front on this screen"); return false; }   // part 48 (part 52: not when the user clicked the page on purpose; a different foreground window still ends typing above)   // the user went to another window
        /* Release 1.2 part 3 (Shift / Ctrl / CapsLock did nothing): before, these keys were swallowed here, so Windows never saw them as held and every letter came out small.
           Now the modifier keys go on to Windows (their state is then real: GetAsyncKeyState), and the letters are made with that state. */
        bool ctrl = KeyDown(0x11), shift = KeyDown(0x10);
        if ((flags & 0x20) != 0 || KeyDown(0x12) || KeyDown(0x5B) || KeyDown(0x5C)) return false;   // Alt / Win combinations stay with Windows
        if (vk == 0x5B || vk == 0x5C || vk == 0x12 || vk == 0xA4 || vk == 0xA5) return false;
        uint mods = (ctrl ? 2u : 0u) | (shift ? 4u : 0u);
        if (mods != 0 && ((mods == hkEditMods && (uint)vk == hkEditVk) || (mods == hkAssistMods && (uint)vk == hkAssistVk))) return false;   // the program's own hotkeys
        Slot s = typeSlot;
        if (!Alive(s)) return false;
        IntPtr rw = RenderWindowOf(s);
        int lp = 1 | ((scan & 0xFF) << 16) | ((flags & 1) != 0 ? (1 << 24) : 0);
        if (vk == 0x10 || vk == 0x11 || vk == 0x14 || (vk >= 0xA0 && vk <= 0xA3))   // Shift, Ctrl, CapsLock: the page may see them, Windows must see them too
        {
            if (vk == 0x14) { if (down) { if (!capsHeld) { capsHeld = true; capsTog = !capsTog; } } else capsHeld = false; }
            else Native.PostMessage(rw, (uint)(down ? WM_KEYDOWN_ : WM_KEYUP_), new IntPtr(vk), new IntPtr(down ? lp : (lp | unchecked((int)0xC0000000))));
            if (diagKeys < 12) { diagKeys++; Diag("modifier vk=0x" + vk.ToString("X") + (down ? " down" : " up") + " caps=" + capsTog); }
            return false;
        }
        if (up)
        {
            if (charKeyDown[vk & 0xFF]) { charKeyDown[vk & 0xFF] = false; return true; }   // a letter key: its press was sent as text only, so no release either
            Native.PostMessage(rw, (uint)WM_KEYUP_, new IntPtr(vk), new IntPtr(lp | unchecked((int)0xC0000000)));
            return true;
        }
        // part 22: a key that types a character goes to the page ONLY as text (WM_CHAR in the layout of the window you are in).
        // Before, the same press went out as WM_KEYDOWN too, and the browser made its own letter from it in ITS keyboard layout -> every key typed two different characters.
        if (!ctrl)
        {
            byte[] ks = new byte[256];
            if (shift) ks[0x10] = 0x80;
            if (capsTog) ks[0x14] = 1;
            uint pid; uint tid = Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out pid);
            StringBuilder sb = new StringBuilder(8);
            int n = Native.ToUnicodeEx((uint)vk, (uint)scan, ks, sb, 8, 4, Native.GetKeyboardLayout(tid));   // 4: do not touch the dead-key state of the system
            if (n < 0) { charKeyDown[vk & 0xFF] = true; return true; }   // a dead key (accent): swallowed
            if (n > 0 && sb[0] >= 0x20 && sb[0] != 0x7F)
            {
                charKeyDown[vk & 0xFF] = true;
                for (int i = 0; i < n && i < sb.Length; i++) Native.PostMessage(rw, (uint)WM_CHAR_, new IntPtr((int)sb[i]), new IntPtr(lp));
                if (diagKeys < 12) { diagKeys++; Diag("char vk=0x" + vk.ToString("X") + " -> U+" + ((int)sb[0]).ToString("X4") + " shift=" + shift + " caps=" + capsTog); }
                keysFwd++;
                return true;
            }
        }
        // Enter, Backspace, Tab, arrows, Ctrl+...: the browser handles the key itself
        Native.PostMessage(rw, (uint)WM_KEYDOWN_, new IntPtr(vk), new IntPtr(lp));
        keysFwd++;
        return true;
    }
    readonly bool[] charKeyDown = new bool[256];

    // AI chat: same trick as edit mode (the primary window leaves the desktop layer so it can get the keyboard and the mouse); the page notices it through /__hostinfo
    void SetAssist(bool on)
    {
        if (assistMode == on) return;
        if (slots.Count == 0 || slots[0].Hwnd == IntPtr.Zero || !Native.IsWindow(slots[0].Hwnd)) return;
        assistMode = on;
        aiItem.Text = AiText(on);
        DockSlot(slots[0]);
    }

    // ---------------- local server: page + settings file + autostart ----------------
    void StartServer()
    {
        for (int p = 38417; p < 38437; p++)
        {
            try
            {
                HttpListener l = new HttpListener();
                l.Prefixes.Add("http://127.0.0.1:" + p + "/");
                l.Start();
                listener = l; port = p;
                break;
            }
            catch (Exception) { }
        }
        if (listener == null) return;   // fallback: file:// + browser localStorage
        ThreadPool.SetMinThreads(48, 16);   // every monitor keeps three long requests open (mouse, wheel, settings)
        srvThread = new Thread(ServeLoop); srvThread.IsBackground = true; srvThread.Start();
    }
    // Release 1.3: housekeeping of %LocalAppData%\YamatoDesktop. Runs at start, when no browser uses the profiles (KillStaleBrowser just ended them).
    // Everything removed here is either re-made by the browser by itself (crash dumps, metrics, diagnostic logs) or an optional Edge component that the
    // wallpaper never uses and that is not downloaded again (--disable-component-update): together this was ~700 MB. Settings, localStorage, state.json and backups are never touched.
    static readonly string[] JunkInProfile = {
        @"ProvenanceData", @"ProvenanceDataTensors", @"ProvenanceDataAllowList", @"Edge Entity Extraction", @"Edge Wallet", @"Edge Shopping",
        @"Edge Sidebar", @"Subresource Filter", @"EdgeLanguageDetectionModel", @"BrowserMetrics", @"BrowserMetrics-spare.pma",
        @"Crashpad\reports", @"Crashpad\attachments", @"Default\Sync Data\Logs", @"Default\Workspaces\Logs"
    };
    void CleanOldData()
    {
        try
        {
            if (!Directory.Exists(dataDir)) return;
            string oi = Path.Combine(dataDir, "island.json"), nd = Path.Combine(dataDir, "dock.json");   // the pinned programs had the name of the removed Island
            if (File.Exists(oi)) { if (File.Exists(nd)) File.Delete(oi); else File.Move(oi, nd); }
            long freed = DeletePath(Path.Combine(dataDir, "island-hk.txt"));
            foreach (string p in Directory.GetDirectories(dataDir, "profile*"))
            {
                string name = Path.GetFileName(p);
                if (name == "profile_sp" || name == "profile_island") { freed += DeletePath(p); continue; }   // the profiles of the old spinner and Island windows: no longer used by any code
                if (name != "profile" && !Regex.IsMatch(name, @"^profile_m\d+$")) continue;   // only our own profile folders
                foreach (string j in JunkInProfile) freed += DeletePath(Path.Combine(p, j));
                string def = Path.Combine(p, "Default");
                if (Directory.Exists(def))
                    foreach (string f in Directory.GetFiles(def, "*_diagnostic.log*")) freed += DeletePath(f);
            }
            if (freed > 0) LogRestart("cleanup: " + (freed / 1048576) + " MB of old browser leftovers removed from " + dataDir);
        }
        catch (Exception) { }
        CleanOldMiner();
    }
    // Release 1.4: the XMR miner of 1.2 / 1.3 is gone. The installer deletes its files, but the in-app UPDATE (zip) only copies app\, YamatoHost.cs and Build.bat,
    // so after such an update xmrig.exe and its files would stay. Here they are removed: only OUR old folders / files, and only an xmrig process started from our own mining folder is stopped.
    void CleanOldMiner()
    {
        try
        {
            string exeDir = Path.GetDirectoryName(appDir), mdir = Path.Combine(exeDir, "mining");
            if (Directory.Exists(mdir))
            {
                string full = Path.GetFullPath(mdir).TrimEnd('\\') + "\\";
                foreach (Process p in Process.GetProcessesByName("xmrig"))
                {
                    try { string f = p.MainModule.FileName; if (f != null && f.StartsWith(full, StringComparison.OrdinalIgnoreCase)) { p.Kill(); p.WaitForExit(3000); } }
                    catch (Exception) { }
                    finally { p.Dispose(); }
                }
            }
            long freed = DeletePath(mdir);
            freed += DeletePath(Path.Combine(Path.Combine(exeDir, "extras"), "get-xmrig.ps1"));
            freed += DeletePath(Path.Combine(appDir, "mining.js"));
            freed += DeletePath(Path.Combine(appDir, "mining.css"));   // the user's own mining-settings.json in the data folder is NOT touched (it is their data)
            if (freed > 0) LogRestart("cleanup: files of the old miner (removed in Release 1.4) deleted");
        }
        catch (Exception) { }
    }
    // removes a file or a folder, returns the bytes freed (0 if it did not exist or is locked: it is simply tried again at the next start)
    static long DeletePath(string path)
    {
        long size = 0;
        try
        {
            if (File.Exists(path)) { size = new FileInfo(path).Length; File.Delete(path); return size; }
            if (!Directory.Exists(path)) return 0;
            foreach (string f in Directory.GetFiles(path, "*", SearchOption.AllDirectories)) { try { size += new FileInfo(f).Length; } catch (Exception) { } }
            Directory.Delete(path, true);
            return size;
        }
        catch (Exception) { return 0; }
    }
    // 3.83: every start / restart of a wallpaper window is written here with the REASON (restart.log in the data folder), so a restart at night can be explained
    void LogRestart(string text)
    {
        try
        {
            string lf = Path.Combine(dataDir, "restart.log");
            if (File.Exists(lf) && new FileInfo(lf).Length > 65536) File.Delete(lf);
            File.AppendAllText(lf, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + text + "\r\n");
        }
        catch (Exception) { }
    }
    // ---- 3.32: reliable settings file ----
    void LogSave(string text)
    {
        try
        {
            string lf = Path.Combine(dataDir, "save.log");
            if (File.Exists(lf) && new FileInfo(lf).Length > 65536) File.Delete(lf);
            File.AppendAllText(lf, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + text + "\r\n");
        }
        catch (Exception) { }
    }
    string BackupDir() { return Path.Combine(dataDir, "backups"); }
    string NewestBackup()
    {
        try
        {
            string[] all = Directory.GetFiles(BackupDir(), "state_*.json");
            if (all.Length == 0) return null;
            Array.Sort(all); return all[all.Length - 1];
        }
        catch (Exception) { return null; }
    }
    // a copy of the current state.json (before it is replaced): at most one per 10 minutes (and one at the first save after the program started), the newest 12 are kept
    void RollBackup()
    {
        try
        {
            if (!File.Exists(stateFile) || new FileInfo(stateFile).Length < 2) return;
            DateTime now = DateTime.UtcNow;
            if (lastRoll != DateTime.MinValue && (now - lastRoll).TotalMinutes < 10) return;
            Directory.CreateDirectory(BackupDir());
            File.Copy(stateFile, Path.Combine(BackupDir(), "state_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json"), true);
            lastRoll = now;
            string[] all = Directory.GetFiles(BackupDir(), "state_*.json");
            Array.Sort(all);
            for (int k = 0; k < all.Length - 12; k++) { try { File.Delete(all[k]); } catch (Exception) { } }
        }
        catch (Exception) { }
    }
    // writes state.json: a temporary file first (flushed to the disk), then it replaces the real one. Another program (antivirus, a backup tool) may hold the file for a moment, so it is retried.
    int stateVer = 1, stateBy = 0;   // 2.1: the number of the newest settings and the monitor that wrote them (/__statewait)
    bool WriteOwnState(string file, byte[] data)   // the own settings of an extra monitor
    {
        try
        {
            File.WriteAllBytes(file + ".tmp", data);
            if (File.Exists(file)) File.Replace(file + ".tmp", file, file + ".bak"); else File.Move(file + ".tmp", file);
            return true;
        }
        catch (Exception ex) { LogSave("SAVE FAILED: " + ex.Message); return false; }
    }
    bool WriteStateFile(byte[] data)
    {
        string tmp = stateFile + ".tmp";
        Exception last = null;
        for (int attempt = 0; attempt < 6; attempt++)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(stateFile));
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) { fs.Write(data, 0, data.Length); fs.Flush(true); }
                RollBackup();
                if (File.Exists(stateFile))
                {
                    try { File.Replace(tmp, stateFile, stateFile + ".bak"); }
                    catch (Exception) { File.Copy(tmp, stateFile, true); try { File.Delete(tmp); } catch (Exception) { } }   // the .bak could not be written: the settings themselves matter more
                }
                else File.Move(tmp, stateFile);
                return true;
            }
            catch (Exception ex) { last = ex; Thread.Sleep(60 * (attempt + 1)); }
        }
        LogSave("SAVE FAILED: " + (last == null ? "?" : last.Message));
        return false;
    }
    // before the windows are closed by the host itself (tray: Restart / Exit, monitor change): ask the main page to write its settings and wait (max 1.8 s) for its answer
    void AskFlush()
    {
        if ((DateTime.UtcNow - pageFlushedAt).TotalSeconds < 5) return;   // the page asked for this itself, after it had saved
        if (port == 0 || slots.Count == 0 || slots[0].Hwnd == IntPtr.Zero || !Native.IsWindow(slots[0].Hwnd)) return;
        int want = Interlocked.Increment(ref flushSeq);
        DateTime end = DateTime.UtcNow.AddMilliseconds(1800);
        while (Thread.VolatileRead(ref flushAck) < want && DateTime.UtcNow < end) Thread.Sleep(25);
    }
    void ServeLoop()
    {
        while (listener != null && listener.IsListening)
        {
            HttpListenerContext c;
            try { c = listener.GetContext(); } catch (Exception) { break; }
            HttpListenerContext cx = c;   // every request on its own pool thread: an Ollama answer can take a minute and must not block the state file / other monitors
            ThreadPool.QueueUserWorkItem(delegate(object o)
            {
                try { Handle(cx); }
                catch (Exception) { try { cx.Response.Abort(); } catch (Exception) { } }
            });
        }
    }
    static void Send(HttpListenerResponse r, int code, string mime, byte[] data)
    {
        r.StatusCode = code; r.ContentType = mime; r.ContentLength64 = data.Length;
        r.AddHeader("Cache-Control", "no-store");
        r.OutputStream.Write(data, 0, data.Length);
        r.OutputStream.Close();
    }
    // part 3: types of the user's wallpaper file (null = not allowed); videos must be ones Edge plays (mp4 / webm / ogv)
    static string BgMime(string name)
    {
        switch (Path.GetExtension(name).ToLowerInvariant())
        {
            case ".jpg": case ".jpeg": return "image/jpeg";
            case ".png": return "image/png";
            case ".webp": return "image/webp";
            case ".gif": return "image/gif";
            case ".bmp": return "image/bmp";
            case ".mp4": case ".m4v": return "video/mp4";
            case ".webm": return "video/webm";
            case ".ogv": return "video/ogg";
        }
        return null;
    }
    static void SendText(HttpListenerResponse r, int code, string text) { Send(r, code, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(text)); }
    static string GetSysInfoJson()
    {
        try
        {
            Native.MEMORYSTATUSEX mem = new Native.MEMORYSTATUSEX();
            mem.dwLength = (uint)Marshal.SizeOf(typeof(Native.MEMORYSTATUSEX));
            Native.GlobalMemoryStatusEx(ref mem);
            double ramTotGb = (double)mem.ullTotalPhys / 1073741824.0;
            double ramAvailGb = (double)mem.ullAvailPhys / 1073741824.0;
            double ramUsedGb = ramTotGb - ramAvailGb;
            int ramPct = (int)mem.dwMemoryLoad;

            DriveInfo drive = null;
            try
            {
                string root = Path.GetPathRoot(AppDomain.CurrentDomain.BaseDirectory);
                drive = new DriveInfo(root);
            }
            catch (Exception)
            {
                drive = new DriveInfo("C");
            }
            double diskTotGb = (double)drive.TotalSize / 1073741824.0;
            double diskFreeGb = (double)drive.TotalFreeSpace / 1073741824.0;
            double diskUsedGb = diskTotGb - diskFreeGb;
            int diskPct = diskTotGb > 0 ? (int)(diskUsedGb * 100.0 / diskTotGb) : 0;

            Process p = Process.GetCurrentProcess();
            double procMb = (double)p.WorkingSet64 / 1048576.0;
            double procPrivMb = (double)p.PrivateMemorySize64 / 1048576.0;
            int cpus = Environment.ProcessorCount;

            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{{\"ok\":true,\"ramTot\":{0:F1},\"ramUsed\":{1:F1},\"ramAvail\":{2:F1},\"ramPct\":{3},\"diskName\":\"{4}\",\"diskTot\":{5:F1},\"diskUsed\":{6:F1},\"diskFree\":{7:F1},\"diskPct\":{8},\"procMb\":{9:F1},\"procPrivMb\":{10:F1},\"cpus\":{11}}}",
                ramTotGb, ramUsedGb, ramAvailGb, ramPct, drive.Name.Replace("\\", "/"), diskTotGb, diskUsedGb, diskFreeGb, diskPct, procMb, procPrivMb, cpus);
        }
        catch (Exception ex)
        {
            return "{\"ok\":false,\"err\":\"" + ex.Message.Replace("\"", "'") + "\"}";
        }
    }
    void Handle(HttpListenerContext c)
    {
        string path = c.Request.Url.AbsolutePath;
        HttpListenerResponse r = c.Response;
        if (path.StartsWith("/__"))
        {
            string ydHostHdr = c.Request.Headers["Host"] ?? "";   // Release 1.3: ALL /__ calls need X-YD, and Host must be the local address (blocks web pages / DNS rebinding)
            if (!(ydHostHdr.StartsWith("127.0.0.1:") || ydHostHdr.StartsWith("localhost:")) || c.Request.Headers["X-YD"] != "1") { SendText(r, 403, "forbidden"); return; }
            bool post = c.Request.HttpMethod == "POST";
            if (path == "/__statewait")   // a long request: answers when the shared settings were written
            {
                int sv; if (!int.TryParse(c.Request.QueryString["v"], out sv)) sv = -1;
                string sj;
                lock (stateLock)
                {
                    if (sv >= 0 && sv == stateVer) Monitor.Wait(stateLock, 20000);
                    sj = "{\"v\":" + stateVer + ",\"by\":" + stateBy + ",\"n\":" + slots.Count + "}";
                }
                Send(r, 200, "application/json", Encoding.ASCII.GetBytes(sj));
                return;
            }
            if (path == "/__state")
            {
                int ownM; string ownF = int.TryParse(c.Request.QueryString["own"], out ownM) && ownM > 0 && ownM <= MAX_MONITORS ? Path.Combine(dataDir, "state_m" + ownM + ".json") : null;
                if (!post)
                {
                    if (ownF != null) { lock (stateLock) { if (File.Exists(ownF)) Send(r, 200, "application/json; charset=utf-8", File.ReadAllBytes(ownF)); else SendText(r, 404, "none"); } return; }
                    string bq = c.Request.QueryString["bak"];   // 1 = the previous copy, 2 = the newest rolling backup (the page asks if state.json is unreadable)
                    lock (stateLock)
                    {
                        string src = bq == "1" ? stateFile + ".bak" : bq == "2" ? NewestBackup() : stateFile;
                        if (src != null && File.Exists(src)) Send(r, 200, "application/json; charset=utf-8", File.ReadAllBytes(src));
                        else SendText(r, 404, "none");
                    }
                    return;
                }
                byte[] data = ReadBody(c.Request, 1048576);
                if (data == null) { SendText(r, 413, "too big"); return; }
                int i = 0; while (i < data.Length && (data[i] == 32 || data[i] == 10 || data[i] == 13 || data[i] == 9)) i++;
                int j = data.Length - 1; while (j >= 0 && (data[j] == 32 || data[j] == 10 || data[j] == 13 || data[j] == 9 || data[j] == 0)) j--;
                if (data.Length == 0 || i >= data.Length || data[i] != (byte)'{' || j < i || data[j] != (byte)'}') { SendText(r, 400, "bad"); return; }   // must look like a complete JSON object (a cut-off body is refused)
                long tt = 0; long.TryParse(c.Request.Headers["X-YD-T"], out tt);
                bool wrote = false, stale = false;
                lock (stateLock)
                {
                    if (ownF != null) wrote = WriteOwnState(ownF, data);
                    else if (tt > 0 && tt < lastStateT) stale = true;
                    else { wrote = WriteStateFile(data); if (wrote) { if (tt > 0) lastStateT = tt; stateVer++; int.TryParse(c.Request.QueryString["by"], out stateBy); Monitor.PulseAll(stateLock); } }
                }
                if (stale) SendText(r, 200, "stale");
                else if (wrote) SendText(r, 200, "ok");
                else SendText(r, 500, "fail");   // the page keeps the change and tries again
                return;
            }
            if (path.StartsWith("/__bg/"))   // Release 1.3 part 3: the user's OWN wallpaper picture / GIF / video (stored in %LOCALAPPDATA%\\YamatoDesktop\\media, served at /media/<name>)
            {
                string mdir = Path.Combine(dataDir, "media");
                if (path == "/__bg/up")
                {
                    if (!post) { SendText(r, 405, "post only"); return; }
                    string uext = (c.Request.QueryString["ext"] ?? "").ToLowerInvariant().TrimStart('.');
                    if (BgMime("x." + uext) == null) { SendText(r, 400, "bad type"); return; }
                    string uname = "bg_" + DateTime.UtcNow.Ticks.ToString() + "." + uext, upath = Path.Combine(mdir, uname);
                    long total = 0; bool tooBig = false;
                    try
                    {
                        Directory.CreateDirectory(mdir);
                        using (FileStream ufs = new FileStream(upath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            byte[] ubuf = new byte[65536]; int un; Stream ust = c.Request.InputStream;
                            while ((un = ust.Read(ubuf, 0, ubuf.Length)) > 0) { total += un; if (total > 1610612736L) { tooBig = true; break; } ufs.Write(ubuf, 0, un); }
                        }
                    }
                    catch (Exception) { try { File.Delete(upath); } catch (Exception) { } SendText(r, 500, "fail"); return; }
                    if (tooBig || total == 0) { try { File.Delete(upath); } catch (Exception) { } SendText(r, tooBig ? 413 : 400, tooBig ? "too big" : "empty"); return; }
                    Send(r, 200, "application/json", Encoding.UTF8.GetBytes("{\"ok\":true,\"f\":\"" + uname + "\",\"size\":" + total.ToString() + "}"));
                    return;
                }
                if (path == "/__bg/crop")   // 1.5: where the real picture is inside an own video (black bars that are part of the file); see VidCrop
                {
                    string cf = c.Request.QueryString["f"] ?? "";
                    Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(VidCrop.Get(mdir, cf, Path.Combine(dataDir, "bin"))));
                    return;
                }
                if (path == "/__bg/list")   // 2.0 stage 3: the own LIBRARY = every bg_* picture / video of the media folder (name, size, time), newest first
                {
                    StringBuilder lb = new StringBuilder("{\"ok\":true,\"items\":[");
                    try
                    {
                        if (Directory.Exists(mdir))
                        {
                            FileInfo[] fis = new DirectoryInfo(mdir).GetFiles("bg_*");
                            Array.Sort(fis, delegate(FileInfo fa, FileInfo fb) { return fb.LastWriteTimeUtc.CompareTo(fa.LastWriteTimeUtc); });
                            int lk = 0;
                            foreach (FileInfo fi in fis)
                            {
                                if (!Regex.IsMatch(fi.Name, @"^bg_\d+\.[a-z0-9]{2,5}$") || BgMime(fi.Name) == null) continue;
                                if (lk >= 200) break;
                                if (lk++ > 0) lb.Append(',');
                                long ms = (long)(fi.LastWriteTimeUtc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
                                lb.Append("{\"f\":\"").Append(fi.Name).Append("\",\"size\":").Append(fi.Length.ToString()).Append(",\"t\":").Append(ms.ToString()).Append('}');
                            }
                        }
                    }
                    catch (Exception) { }
                    lb.Append("]}");
                    Send(r, 200, "application/json", Encoding.UTF8.GetBytes(lb.ToString()));
                    return;
                }
                if (path == "/__bg/del")   // f = the name; only "bg_*" files of the media folder; f=* removes all of them
                {
                    string df = c.Request.QueryString["f"] ?? "";
                    try
                    {
                        if (Directory.Exists(mdir))
                        {
                            if (df == "*") { foreach (string ff in Directory.GetFiles(mdir, "bg_*")) { try { File.Delete(ff); } catch (Exception) { } } }
                            else if (Regex.IsMatch(df, @"^bg_\d+\.[a-z0-9]{2,5}$")) { string dp = Path.Combine(mdir, df); if (File.Exists(dp)) File.Delete(dp); if (File.Exists(dp + ".crop")) File.Delete(dp + ".crop"); }   // 1.5: and its VidCrop cache
                        }
                    }
                    catch (Exception) { }
                    SendText(r, 200, "ok");
                    return;
                }
                SendText(r, 404, "not found");
                return;
            }
            if (path == "/__setup/save")   // 2.0: a whole desktop as one file: "YAMATO1", a line of JSON from the page and, when f names an own wallpaper, its picture / video. The user picks the place in a Windows dialog
            {
                byte[] sd = post ? ReadBody(c.Request, 1048576) : null; string sf = c.Request.QueryString["f"] ?? "";
                if (sd == null || sd.Length == 0) { SendText(r, 400, "empty"); return; }
                string sp = Regex.IsMatch(sf, @"^bg_\d+\.[a-z0-9]{2,5}$") ? Path.Combine(Path.Combine(dataDir, "media"), sf) : null; if (sp != null && !File.Exists(sp)) sp = null;
                Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(Setup.Save(sd, sp, c.Request.QueryString["n"] ?? "")));
                return;
            }
            if (path == "/__sys/mouse" || path == "/__sys/brightness")   // Release 1.4 part 28 (part 35: was nested inside the /__yt/ block = always 404 on the real host): Workshop widgets: the mouse speed and the screen brightness
            {
                string sysBody = "";
                if (c.Request.HttpMethod == "POST")
                {
                    byte[] sysb = ReadBody(c.Request, 256);
                    if (sysb == null) { SendText(r, 413, "too big"); return; }
                    sysBody = Encoding.UTF8.GetString(sysb);
                }
                Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(path == "/__sys/mouse" ? SysCtl.Mouse(c.Request.HttpMethod, sysBody) : SysCtl.Brightness(c.Request.HttpMethod, sysBody)));
                return;
            }
            if (path.StartsWith("/__yt/"))   // Release 1.4 part 10: YouTube link as the wallpaper (see YtLib)
            {
                if (path == "/__yt/status") { Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(YtLib.StatusJson())); return; }
                if (!post) { SendText(r, 405, "post only"); return; }
                if (path == "/__yt/start")
                {
                    byte[] ytb = ReadBody(c.Request, 2048);
                    if (ytb == null) { SendText(r, 413, "too big"); return; }
                    Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(YtLib.Start(dataDir, Encoding.UTF8.GetString(ytb))));
                    return;
                }
                if (path == "/__yt/cancel") { YtLib.Cancel(); SendText(r, 200, "ok"); return; }
                if (path == "/__yt/find")   // Release 1.4 part 22: a liked track (only a name) -> the YouTube video id, so that the Media Hub can play it inside the tile (nothing is downloaded)
                {
                    byte[] ytf = ReadBody(c.Request, 1024);
                    if (ytf == null) { SendText(r, 413, "too big"); return; }
                    Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(YtLib.Find(dataDir, Encoding.UTF8.GetString(ytf))));
                    return;
                }
                SendText(r, 404, "not found");
                return;
            }
            if (path.StartsWith("/__we/"))   // Release 1.4 part 5: Wallpaper Engine import (see WeLib): scan the Steam libraries, copy a wallpaper in, upload by hand, list, delete
            {
                if (path == "/__we/scan") { Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(WeLib.Scan())); return; }
                if (path == "/__we/list") { Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(WeLib.ListJson(dataDir))); return; }
                if (path == "/__we/job") { Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(WeLib.JobJson())); return; }
                if (path == "/__we/thumb")
                {
                    string weMime; byte[] weB = WeLib.Thumb(dataDir, c.Request.QueryString["k"], c.Request.QueryString["id"], c.Request.QueryString["p"], out weMime);
                    if (weB == null) { SendText(r, 404, "none"); return; }
                    Send(r, 200, weMime, weB);
                    return;
                }
                if (!post) { SendText(r, 405, "post only"); return; }
                if (path == "/__we/import")
                {
                    string weK = c.Request.QueryString["k"] ?? "", weT = c.Request.QueryString["t"] ?? "", weF = c.Request.QueryString["f"] ?? "", weP = c.Request.QueryString["p"] ?? "";
                    if (!Regex.IsMatch(weT, "^(video|web|scene|application|other)$")) { SendText(r, 400, "bad type"); return; }
                    Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(WeLib.StartImport(dataDir, weK, weT, weF, weP)));
                    return;
                }
                if (path == "/__we/up")
                {
                    int weC = WeLib.Upload(dataDir, c.Request.QueryString["id"], c.Request.QueryString["p"], c.Request.InputStream);
                    if (weC == 200) SendText(r, 200, "ok"); else SendText(r, weC, weC == 413 ? "too big" : weC == 400 ? "bad" : "fail");
                    return;
                }
                if (path == "/__we/del")
                {
                    SendText(r, WeLib.Delete(dataDir, c.Request.QueryString["id"]) ? 200 : 400, "ok");
                    return;
                }
                SendText(r, 404, "not found");
                return;
            }
            if (path == "/__quit" || path == "/__desktop")
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                SendText(r, 200, "ok");
                pageFlushedAt = DateTime.UtcNow;   // the page wrote its settings before it asked
                // the UI thread does the real work (tray / window handles belong to it)
                Native.PostMessage(msg.Handle, (uint)(path == "/__quit" ? WM_APP_QUIT : WM_APP_DESKTOP), IntPtr.Zero, IntPtr.Zero);
                return;
            }
            if (path == "/__diag")   // Release 1.2 part 3: GET = the tails of all diagnostic logs (text); POST = the page adds one line
            {
                if (post)
                {
                    byte[] dgb = ReadBody(c.Request, 2048);
                    string dgt = dgb == null ? "" : Encoding.UTF8.GetString(dgb);
                    if (dgt.Length > 600) dgt = dgt.Substring(0, 600);
                    Diag("page: " + dgt.Replace("\r", " ").Replace("\n", " "));
                    SendText(r, 200, "ok");
                    return;
                }
                string dgRep = "== yd-diag.log ==\r\n" + DiagTail("yd-diag.log", 12000) + "\r\n== yd-media-vol.log ==\r\n" + DiagTail("yd-media-vol.log", 6000) + "\r\n== yd-media-art.log ==\r\n" + DiagTail("yd-media-art.log", 3000);
                Send(r, 200, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(dgRep));
                return;
            }
            if (path == "/__note")   // 3.84: the page writes a line into restart.log before it reloads itself (so every restart has a reason)
            {
                if (post)
                {
                    byte[] nb = ReadBody(c.Request, 1024);
                    string nt = nb == null ? "" : Encoding.UTF8.GetString(nb);
                    if (nt.Length > 300) nt = nt.Substring(0, 300);
                    LogRestart("page: " + nt.Replace("\r", " ").Replace("\n", " "));
                }
                SendText(r, 200, "ok"); return;
            }
            if (path == "/__hb")   // 3.73: the page says "I am alive" every 10 s
            {
                int hm; int.TryParse(c.Request.QueryString["mon"], out hm);
                foreach (Slot hs in slots.ToArray()) if (hs.Id == hm) hs.LastHb = DateTime.UtcNow;
                SendText(r, 200, "ok"); return;
            }
            if (path == "/__mons")   // Release 1.4 part 11: which monitors have a wallpaper window right now (the MONITORS card of MY WALLPAPERS)
            {
                StringBuilder monSb = new StringBuilder("{\"mons\":[");
                bool monFirst = true;
                foreach (Slot monSl in slots.ToArray())
                {
                    if (!monFirst) monSb.Append(',');
                    monFirst = false;
                    monSb.Append("{\"id\":").Append(monSl.Id.ToString()).Append(",\"gone\":").Append(monSl.Gone ? "true" : "false").Append('}');
                }
                monSb.Append("]}");
                Send(r, 200, "application/json", Encoding.ASCII.GetBytes(monSb.ToString()));
                return;
            }
            if (path == "/__restart")
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                SendText(r, 200, "ok");
                pageFlushedAt = DateTime.UtcNow;
                Native.PostMessage(msg.Handle, (uint)WM_APP_RESTART, IntPtr.Zero, IntPtr.Zero);   // the UI thread closes and reopens the wallpaper windows
                return;
            }
            if (path == "/__audio")   // 3.41: loudness and 16 frequency bars of what the computer plays (see AudioTap)
            {
                Send(r, 200, "application/json", Encoding.ASCII.GetBytes(AudioTap.Json()));
                return;
            }
            if (path == "/__wheel")   // part 23: the wheel turns kept by the host (see QueueWheel); a long request: it returns as soon as the wheel turns (or after 12 s with nothing)
            {
                long since; if (!long.TryParse(c.Request.QueryString["since"], out since)) since = -1;
                long sq; int wd, wx, wy, wk; Slot ws = SlotById(c.Request.QueryString["mon"]); if (ws == null) { SendText(r, 404, "no monitor"); return; }
                lock (wheelLock)
                {
                    ws.WheelPollAt = Environment.TickCount; int wEnd = Environment.TickCount + 12000, wl;
                    while (since >= 0 && ws.WheelSeq == since && ws.WheelAcc == 0 && (wl = unchecked(wEnd - Environment.TickCount)) > 0) Monitor.Wait(wheelLock, wl);   // the lock also wakes for the other monitors
                    ws.WheelPollAt = Environment.TickCount;
                    sq = ws.WheelSeq; wd = ws.WheelAcc; wx = ws.WheelX; wy = ws.WheelY; wk = ws.WheelKeys; ws.WheelAcc = 0;
                }
                Send(r, 200, "application/json", Encoding.ASCII.GetBytes("{\"s\":" + sq + ",\"d\":" + wd + ",\"x\":" + wx + ",\"y\":" + wy + ",\"k\":" + wk + "}"));
                return;
            }
            if (path == "/__mouse")   // part 55: the mouse events kept by the host (see QueueMouse); a long request: it returns as soon as something happens (or after 12 s with nothing)
            {
                long msince; if (!long.TryParse(c.Request.QueryString["since"], out msince)) msince = -1;
                long msq; string mbatch; Slot ms = SlotById(c.Request.QueryString["mon"]); if (ms == null) { SendText(r, 404, "no monitor"); return; }
                lock (mouseQLock)
                {
                    ms.MousePollAt = Environment.TickCount; int mEnd = Environment.TickCount + 12000, ml;
                    while (msince >= 0 && ms.MouseSeq == msince && ms.MouseQ.Count == 0 && (ml = unchecked(mEnd - Environment.TickCount)) > 0) Monitor.Wait(mouseQLock, ml);
                    ms.MousePollAt = Environment.TickCount;
                    msq = ms.MouseSeq; mbatch = string.Join(";", ms.MouseQ.ToArray()); ms.MouseQ.Clear();
                }
                Send(r, 200, "application/json", Encoding.ASCII.GetBytes("{\"s\":" + msq + ",\"q\":\"" + mbatch + "\"}"));
                return;
            }
            if (path == "/__hostinfo")
            {
                string hm = c.Request.QueryString["mon"]; bool hx = !string.IsNullOrEmpty(hm) && hm != "0";   // an extra monitor always gets the mouse and the wheel through the host
                Send(r, 200, "application/json", Encoding.UTF8.GetBytes((assistMode ? "{\"assist\":true" : "{\"assist\":false") + (hx || WheelInject() ? ",\"wi\":true" : ",\"wi\":false") + (hx || MouseInject() ? ",\"mi\":true" : ",\"mi\":false") + (editMode ? ",\"edit\":true" : ",\"edit\":false") + ",\"full\":" + (editFull ? "true" : "false") + ",\"kf\":" + keysFwd + ",\"tk\":" + typingKilled + ",\"flush\":" + Thread.VolatileRead(ref flushSeq) + ",\"rnd\":" + Thread.VolatileRead(ref rndSeq) + "}"));
                return;
            }
            if (path == "/__flushed")
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                byte[] fb = ReadBody(c.Request, 256);
                int fn = 0; Match fm = Regex.Match(fb == null ? "" : Encoding.UTF8.GetString(fb), "\\d+");
                if (fm.Success && int.TryParse(fm.Value, out fn) && fn > Thread.VolatileRead(ref flushAck)) Thread.VolatileWrite(ref flushAck, fn);
                SendText(r, 200, "ok");
                return;
            }
            if (path == "/__assist")
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                byte[] ad = ReadBody(c.Request, 1024);
                string abody = ad == null ? "" : Encoding.UTF8.GetString(ad);
                bool aon = abody.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0;
                SendText(r, 200, "ok");
                Native.PostMessage(msg.Handle, (uint)WM_APP_ASSIST, new IntPtr(aon ? 1 : 0), IntPtr.Zero);
                return;
            }
            if (path == "/__loose")   // part 13: {"on":true} while the page has a window that needs the keyboard
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                byte[] ld = ReadBody(c.Request, 1024);
                string lbody = ld == null ? "" : Encoding.UTF8.GetString(ld);
                bool lon = lbody.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0;
                SendText(r, 200, "ok");
                Native.PostMessage(msg.Handle, (uint)WM_APP_LOOSE, new IntPtr(lon ? 1 : 0), IntPtr.Zero);
                return;
            }
            if (path == "/__typing")   // part 19: {"on":true} while a text field of the page has the focus (the keys are then posted to the page)
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                byte[] td = ReadBody(c.Request, 256);
                SetTyping((td == null ? "" : Encoding.UTF8.GetString(td)).IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0, SlotById(c.Request.QueryString["mon"]));
                SendText(r, 200, "ok");
                return;
            }
            if (path == "/__cursor")   // the CSS cursor of the element under the mouse
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                byte[] kd = ReadBody(c.Request, 64); CursorPad cp = pad;
                int kn = CursorPad.FromCss(kd == null ? "" : Encoding.ASCII.GetString(kd));
                if (cp != null && cp.Kind != kn) { cp.Kind = kn; Native.PostMessage(cp.Handle, CursorPad.WM_KIND, IntPtr.Zero, IntPtr.Zero); }
                SendText(r, 200, "ok");
                return;
            }
            if (path == "/__rects")   // part 13: where the widgets are: "dpr|x,y,w,h;x,y,w,h" (CSS pixels of the primary page)
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                byte[] rd = ReadBody(c.Request, 16384);
                Slot rs = SlotById(c.Request.QueryString["mon"]); if (rs != null) SetHitRects(rs, rd == null ? "" : Encoding.UTF8.GetString(rd));
                SendText(r, 200, "ok");
                return;
            }
            if (path.StartsWith("/__ai/"))
            {
                HandleAi(c, path);
                return;
            }
            if (path == "/__ollama/tags" || path == "/__ollama/chat")
            {
                ProxyOllama(c, path == "/__ollama/chat");
                return;
            }
            if (path == "/__update/check")
            {
                bool force = c.Request.QueryString["force"] == "1", notify = c.Request.QueryString["notify"] == "1";
                Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(UpdateCheckJson(force, notify)));
                return;
            }
            if (path == "/__update/status")
            {
                Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(UpdStatusJson()));
                return;
            }
            if (path == "/__update/install")
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                byte[] ub = ReadBody(c.Request, 4096);
                string uu = UpdJsonField(ub, "url"), ut = UpdJsonField(ub, "tag");
                if (!UpdAllowedUrl(uu)) { SendText(r, 400, "bad url"); return; }
                if (!StartUpdate(uu, ut)) { SendText(r, 409, "busy"); return; }
                SendText(r, 200, "ok");
                return;
            }
            if (path.StartsWith("/__apps/"))   // 2.0: the programs of the dock (class AppList)
            {
                if (path == "/__apps/cfg")   // the pinned programs
                {
                    string cf = Path.Combine(dataDir, "dock.json");
                    if (!post) { if (File.Exists(cf)) Send(r, 200, "application/json; charset=utf-8", File.ReadAllBytes(cf)); else SendText(r, 404, "none"); return; }
                    byte[] cb = ReadBody(c.Request, 65536);
                    if (cb == null || cb.Length < 2 || cb[0] != (byte)'{' || cb[cb.Length - 1] != (byte)'}') { SendText(r, 400, "bad"); return; }
                    try { File.WriteAllBytes(cf + ".tmp", cb); if (File.Exists(cf)) File.Delete(cf); File.Move(cf + ".tmp", cf); SendText(r, 200, "ok"); } catch (Exception) { SendText(r, 500, "fail"); }
                    return;
                }
                if (path == "/__apps/list") { Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(AppList.Json(c.Request.QueryString["force"] == "1"))); return; }
                if (path == "/__apps/icon") { SendText(r, 200, AppList.Icon(c.Request.QueryString["id"] ?? "", Path.Combine(dataDir, "icons"))); return; }
                if (path == "/__apps/add")   // a Windows file dialog (the page never sends a path itself)
                {
                    if (!post) { SendText(r, 405, "post only"); return; }
                    Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(AppList.PickAndAdd()));
                    return;
                }
                if (path == "/__apps/remove")
                {
                    if (!post) { SendText(r, 405, "post only"); return; }
                    SendText(r, AppList.RemoveCustom(c.Request.QueryString["id"] ?? "") ? 200 : 404, "ok");
                    return;
                }
                if (path == "/__apps/run")   // only a program from the list can be started (by its id), never a path sent by the page
                {
                    if (!post) { SendText(r, 405, "post only"); return; }
                    SendText(r, AppList.Run(c.Request.QueryString["id"] ?? "") ? 200 : 404, "ok");
                    return;
                }
                SendText(r, 404, "no");
                return;
            }
            if (path.StartsWith("/__tb/"))   // 2.0 (2.3): the dock as a taskbar and the top bar
            {
                System.Collections.Specialized.NameValueCollection q = c.Request.QueryString; string tj = null, icd = Path.Combine(dataDir, "icons"); bool tok = false;
                if (path == "/__tb/live") tj = TaskWins.Wait(q["s"] ?? "");
                else if (path == "/__tb/snd" && !post) tj = Snd.Json(q["apps"] == "1");
                else if (path == "/__tb/net" && !post) tj = Wifi.Json(q["full"] == "1");
                else if (path == "/__tb/hide" && !post) tj = DeskHide.Json();
                else if (path == "/__tb/icon") { SendText(r, 200, q["g"] != null ? TaskWins.Icon(q["g"], icd) : Snd.Icon(q["a"], icd)); return; }
                else if (path == "/__tb/shot") { byte[] sh = null; try { sh = TaskWins.Shot(q["h"]); } catch (Exception) { } if (sh == null) SendText(r, 404, "none"); else Send(r, 200, "image/jpeg", sh); return; }
                else if (path == "/__tb/files" && !post) tj = FileFind.Json(q["q"] ?? "");   // the search of the page: files by name
                else if (path == "/__tb/ficon") { SendText(r, 200, FileFind.Icon(q["id"], icd)); return; }
                else if (!post) { SendText(r, 405, "post only"); return; }
                else if (path == "/__tb/file") tok = q["a"] == "show" ? FileFind.Show(q["id"]) : FileFind.Open(q["id"], true);
                else if (path == "/__tb/win") tok = TaskWins.Do(q["a"], q["h"], q["g"]);
                else if (path == "/__tb/pin") tj = TaskWins.Pin(q["g"]);
                else if (path == "/__tb/open") tok = TaskWins.Open(q["u"]);
                else if (path == "/__tb/net") tok = Wifi.Connect(q["id"] ?? "");
                else if (path == "/__tb/snd") { byte[] sb = ReadBody(c.Request, 512); tok = sb != null && Snd.Set(Encoding.UTF8.GetString(sb)); }
                else if (path == "/__tb/hide") { DeskHide.Set(q["k"], q["on"] == "1"); tj = DeskHide.Json(); }
                if (tj != null) Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(tj)); else SendText(r, tok ? 200 : 404, tok ? "ok" : "no");
                return;
            }
            if (path == "/__activity")   // 2.0 (2.5): the time in every program (class Usage)
            {
                System.Collections.Specialized.NameValueCollection q = c.Request.QueryString;
                if (!post && q["icon"] != null) { SendText(r, 200, Usage.Icon(q["icon"], Path.Combine(dataDir, "icons"))); return; }
                if (!post) { Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(Usage.Json(q["id"]))); return; }
                if (q["clear"] == "1") Usage.Clear(); else Usage.Switch(q["m"], q["on"] == "1", q["w"] != "0");
                SendText(r, 200, "ok"); return;
            }
            if (path == "/__eq")   // Release 1.5: system-wide equalizer through Equalizer APO (class EqApo)
            {
                string eqBody = post ? Encoding.UTF8.GetString(ReadBody(c.Request, 4096)) : null;
                Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(EqApo.Handle(post, eqBody)));
                return;
            }
            if (path == "/__music/open")   // Release 1.4 part 16: the Media Hub opens a music link (YouTube / Spotify / SoundCloud) in the default browser; window.open is blocked on the wallpaper page
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                string mu = UpdJsonField(ReadBody(c.Request, 4096), "url");
                if (!MusicAllowedUrl(mu)) { SendText(r, 400, "bad url"); return; }
                try { Process.Start(new ProcessStartInfo(mu) { UseShellExecute = true }); } catch (Exception) { }
                SendText(r, 200, "ok");
                return;
            }
            if (path == "/__update/open")
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                string ou = UpdJsonField(ReadBody(c.Request, 4096), "url");
                if (!UpdAllowedUrl(ou)) { SendText(r, 400, "bad url"); return; }
                try { Process.Start(new ProcessStartInfo(ou) { UseShellExecute = true }); } catch (Exception) { }
                SendText(r, 200, "ok");
                return;
            }
            if (path == "/__sysinfo")
            {
                Send(r, 200, "application/json", Encoding.UTF8.GetBytes(SysJson()));
                return;
            }
            if (path == "/__battery")   // YD Release: laptop battery + Bluetooth devices (mouse, headphones) that report a battery level
            {
                Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(BatteryJson(c.Request.QueryString["force"] == "1")));
                return;
            }
            if (path == "/__media")   // YD Release: what plays now (title, artist, state, cover) from the Windows media session
            {
                MediaEnsure();
                string mj; lock (medLock) { mj = medJson; }
                Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(mj));
                return;
            }
            if (path == "/__mediaart")
            {
                MediaEnsure();
                string ma; lock (medLock) { ma = medArt; }
                Send(r, 200, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(ma));
                return;
            }
            if (path == "/__mediacmd")   // YD Release: c = vol (0..100) | mute (0 off, 1 on, 2 toggle) | seek (seconds); done by the media loop below
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                string mc = c.Request.QueryString["c"], mv = c.Request.QueryString["v"];
                if ((mc != "vol" && mc != "mute" && mc != "seek") || mv == null || !Regex.IsMatch(mv, "^[0-9]{1,6}$")) { SendText(r, 400, "bad"); return; }
                int mn = int.Parse(mv); if (mc == "vol" && mn > 100) mn = 100;
                MediaEnsure();
                Diag("page asked: " + mc + " " + mn);
                try { lock (medLock) { File.AppendAllText(Path.Combine(Path.GetTempPath(), "yd-media-cmd.txt"), mc + "|" + mn.ToString() + "\n"); } } catch (Exception) { }
                SendText(r, 200, "ok");
                return;
            }
            if (path == "/__mediakey")   // YD Release: presses a media key: k = prev | next | play | stop | volup | voldown | mute
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                string mk = c.Request.QueryString["k"];
                byte vk = 0;
                if (mk == "play") vk = 0xB3; else if (mk == "next") vk = 0xB0; else if (mk == "prev") vk = 0xB1; else if (mk == "stop") vk = 0xB2;
                else if (mk == "volup") vk = 0xAF; else if (mk == "voldown") vk = 0xAE; else if (mk == "mute") vk = 0xAD;
                if (vk == 0) { SendText(r, 400, "bad key"); return; }
                Native.keybd_event(vk, 0, 1, UIntPtr.Zero);   // 1 = extended key down
                Native.keybd_event(vk, 0, 3, UIntPtr.Zero);   // 3 = extended key up
                if (vk >= 0xB0 && vk <= 0xB3) { try { lock (medLock) { File.AppendAllText(Path.Combine(Path.GetTempPath(), "yd-media-cmd.txt"), "fast|0\n"); } } catch (Exception) { } }   // Release 1.1: after a track key the media loop looks at the player very often for a moment
                SendText(r, 200, "ok");
                return;
            }
            if (path == "/__hwinfo")
            {
                Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(HwJson()));
                return;
            }
            if (path == "/__hotkeys")
            {
                if (!post) { Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(HotkeysJson("ok"))); return; }
                byte[] hb = ReadBody(c.Request, 1024);
                string hbody = hb == null ? "" : Encoding.UTF8.GetString(hb);
                string hres;
                lock (hkLock)   // one change at a time: the UI thread does the real work, we wait for its answer
                {
                    hkResultJson = null; hkPendingBody = hbody; hkDone.Reset();
                    Native.PostMessage(msg.Handle, (uint)WM_APP_HOTKEYS, IntPtr.Zero, IntPtr.Zero);
                }
                hkDone.WaitOne(3000);
                lock (hkLock) hres = hkResultJson;
                Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(hres ?? HotkeysJson("error")));
                return;
            }
            if (path == "/__fs")   // 3.77: is this monitor covered by a maximized / fullscreen window?
            {
                int fm; int.TryParse(c.Request.QueryString["mon"], out fm);
                Send(r, 200, "application/json", Encoding.ASCII.GetBytes((FsCovered(fm) ? "{\"cov\":true" : "{\"cov\":false") + FsPartJson(fm) + (Afk.IsAfk() ? ",\"afk\":true}" : ",\"afk\":false}")));
                return;
            }
            if (path == "/__mods")   // part 24c: which of Shift (1) / Ctrl (2) / Alt (4) are held right now; works when the wallpaper has no keyboard focus (it sits behind the icons)
            {
                int mm = 0;
                if (Native.GetAsyncKeyState(0x10) < 0) mm |= 1;
                if (Native.GetAsyncKeyState(0x11) < 0) mm |= 2;
                if (Native.GetAsyncKeyState(0x12) < 0) mm |= 4;
                Send(r, 200, "application/json", Encoding.ASCII.GetBytes("{\"m\":" + mm.ToString() + "}"));
                return;
            }
            if (path == "/__deskopts")   // part 18: {"embed":true} = Edit mode stays behind the icons (no fullscreen)
            {
                if (post)
                {
                    byte[] od = ReadBody(c.Request, 1024);
                    string ob = od == null ? "" : Encoding.UTF8.GetString(od);
                    Match om = Regex.Match(ob, "\"embed\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
                    if (om.Success) SetEditEmbed(om.Groups[1].Value.ToLowerInvariant() == "true");
                    Match fm2 = Regex.Match(ob, "\"fx\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
                    if (fm2.Success) SetFxOn(fm2.Groups[1].Value.ToLowerInvariant() == "true");
                    Match ip2 = Regex.Match(ob, "\"ip\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
                    if (ip2.Success) iconPri = ip2.Groups[1].Value.ToLowerInvariant() == "true";
                    Match lk2 = Regex.Match(ob, "\"lk\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
                    if (lk2.Success) { mouseLock = lk2.Groups[1].Value.ToLowerInvariant() == "true"; if (mouseLock) { fxDown = false; } }
                    Match hf2 = Regex.Match(ob, "\"hf\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
                    if (hf2.Success) SetHkFull(hf2.Groups[1].Value.ToLowerInvariant() == "true");
                    Match wm2 = Regex.Match(ob, "\"wm\"\\s*:\\s*\"(auto|page|top|inject)\"", RegexOptions.IgnoreCase);
                    if (wm2.Success) SetWheelMode(wm2.Groups[1].Value.ToLowerInvariant());
                    Match wr2 = Regex.Match(ob, "\"wr\"\\s*:\\s*(\\d{1,9})");
                    if (wr2.Success) { int wrv; if (int.TryParse(wr2.Groups[1].Value, out wrv)) SetWheelSeen(wrv); }
                    Match mm2 = Regex.Match(ob, "\"mm\"\\s*:\\s*\"(auto|page|inject)\"", RegexOptions.IgnoreCase);
                    if (mm2.Success) SetMouseMode(mm2.Groups[1].Value.ToLowerInvariant());
                    Match mr2 = Regex.Match(ob, "\"mr\"\\s*:\\s*(\\d{1,9})");
                    if (mr2.Success) { int mrv; if (int.TryParse(mr2.Groups[1].Value, out mrv)) SetMouseSeen(mrv); }
                }
                Send(r, 200, "application/json", Encoding.UTF8.GetBytes((IsEditEmbed() ? "{\"embed\":true" : "{\"embed\":false") + (IsFxOn() ? ",\"fx\":true" : ",\"fx\":false") + ",\"wt\":\"" + (WheelInject() ? "inj" : WheelTargetIsTop() == 1 ? "top" : "page") + "\",\"wf\":" + wheelFwd + ",\"mt\":\"" + (MouseInject() ? "inj" : "page") + "\",\"mf\":" + mouseFwd + ",\"ic\":" + iconCount + (iconPri ? ",\"ip\":true" : ",\"ip\":false") + (IsHkFull() ? ",\"hf\":true}" : ",\"hf\":false}")));
                return;
            }
            if (path == "/__mega")
            {
                if (post)
                {
                    byte[] md = ReadBody(c.Request, 1024);
                    string mb = md == null ? "" : Encoding.UTF8.GetString(md);
                    SetMegaOn(mb.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0);
                }
                Send(r, 200, "application/json", Encoding.UTF8.GetBytes(IsMegaOn() ? "{\"on\":true}" : "{\"on\":false}"));
                return;
            }
            if (path == "/__gpu")   // 3.76: GPU mode on/off (applies after the wallpaper restarts)
            {
                if (post)
                {
                    byte[] gd = ReadBody(c.Request, 1024);
                    string gb = gd == null ? "" : Encoding.UTF8.GetString(gd);
                    SetGpuOn(gb.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0);
                }
                Send(r, 200, "application/json", Encoding.UTF8.GetBytes(IsGpuOn() ? "{\"on\":true}" : "{\"on\":false}"));
                return;
            }

            if (path == "/__autostart")
            {
                if (post)
                {
                    byte[] d = ReadBody(c.Request, 1024);
                    string body = d == null ? "" : Encoding.UTF8.GetString(d);
                    SetAutostart(body.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0);
                }
                Send(r, 200, "application/json", Encoding.UTF8.GetBytes(IsAutostart() ? "{\"on\":true}" : "{\"on\":false}"));
                return;
            }
            SendText(r, 404, "not found");
            return;
        }
        if (path.StartsWith("/we/")) { WeLib.Serve(c, dataDir); return; }   // Release 1.4 part 5: files of an imported Wallpaper Engine wallpaper
        if (path.StartsWith("/media/"))   // part 3: the user's wallpaper file (no X-YD header possible for <img> / <video>, so: local Host only, fixed name pattern, picture / video types only)
        {
            string mh = c.Request.Headers["Host"] ?? "";
            string mn = path.Substring(7);
            string mm = Regex.IsMatch(mn, @"^bg_\d+\.[a-z0-9]{2,5}$") ? BgMime(mn) : null;
            string mp = Path.Combine(Path.Combine(dataDir, "media"), mn);
            if (!(mh.StartsWith("127.0.0.1:") || mh.StartsWith("localhost:")) || mm == null || !File.Exists(mp)) { SendText(r, 404, "not found"); return; }
            try
            {
                using (FileStream mfs = new FileStream(mp, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    long len = mfs.Length, from = 0, to = len - 1;
                    string rg = c.Request.Headers["Range"];
                    bool part = false;
                    if (rg != null)
                    {
                        Match rm = Regex.Match(rg, @"^bytes=(\d*)-(\d*)$");
                        if (rm.Success)
                        {
                            if (rm.Groups[1].Value.Length > 0) { from = long.Parse(rm.Groups[1].Value); if (rm.Groups[2].Value.Length > 0) to = Math.Min(len - 1, long.Parse(rm.Groups[2].Value)); }
                            else if (rm.Groups[2].Value.Length > 0) { from = Math.Max(0, len - long.Parse(rm.Groups[2].Value)); }
                            if (from > to || from >= len) { r.StatusCode = 416; r.AddHeader("Content-Range", "bytes */" + len.ToString()); r.OutputStream.Close(); return; }
                            part = true;
                        }
                    }
                    r.ContentType = mm; r.AddHeader("Accept-Ranges", "bytes"); r.AddHeader("Cache-Control", "max-age=3600");
                    long cnt = to - from + 1; r.ContentLength64 = cnt;
                    if (part) { r.StatusCode = 206; r.AddHeader("Content-Range", "bytes " + from.ToString() + "-" + to.ToString() + "/" + len.ToString()); } else r.StatusCode = 200;
                    mfs.Seek(from, SeekOrigin.Begin);
                    byte[] mb = new byte[65536];
                    while (cnt > 0)
                    {
                        int mn2 = mfs.Read(mb, 0, (int)Math.Min((long)mb.Length, cnt)); if (mn2 <= 0) break;
                        r.OutputStream.Write(mb, 0, mn2); cnt -= mn2;
                    }
                }
                r.OutputStream.Close();
            }
            catch (Exception) { try { r.Abort(); } catch (Exception) { } }
            return;
        }
        string rel = path.TrimStart('/'); if (rel.Length == 0) rel = "index.html";
        string ext = Path.GetExtension(rel).ToLowerInvariant();
        string mime = ext == ".html" ? "text/html; charset=utf-8" : ext == ".css" ? "text/css; charset=utf-8" : ext == ".js" ? "application/javascript; charset=utf-8" : null;
        string root = Path.GetFullPath(appDir) + "\\";
        string full = mime == null ? null : Path.GetFullPath(Path.Combine(appDir, rel.Replace('/', '\\')));
        if (full == null || !full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(full)) { SendText(r, 404, "not found"); return; }
        Send(r, 200, mime, File.ReadAllBytes(full));
    }
    // ---------------- updates from GitHub (3.0) ----------------
    // The page never talks to the internet itself: it asks the host. The host reads the latest GitHub release, downloads the package,
    // unpacks it, and a small hidden script (apply.cmd) replaces the files, rebuilds the exe with Build.bat and starts it again.
    // Settings (state.json) live in %LOCALAPPDATA% and are not touched. If the build fails, the previous files are restored.
    const string APP_VERSION = "Release 2.0";
    const string GH_API_LATEST = "https://api.github.com/repos/YamatoDied/Yamato-Desktop/releases/latest";
    const int WM_APP_UPDNOTE = 0x8005;
    readonly object updLock = new object();
    string updStage = "idle", updMsg = "", updCache = null, updNotified = "", updPending = "";
    int updPct = 0;
    long updCacheMs = -1000000;

    static string UpdVerOf(string s)
    {
        if (s == null) return "";
        Match m = Regex.Match(s, @"\d+(?:\.\d+)*");
        return m.Success ? m.Value : "";
    }
    class UpdVerInfo
    {
        public int epoch;
        public int[] nums;
        public int pre;
    }
    static UpdVerInfo ParseUpdVer(string s)
    {
        if (string.IsNullOrEmpty(s)) return null;
        s = s.Trim();
        Match mRel = Regex.Match(s, @"release\s*[-_:]?\s*v?(\d+(?:\.\d+)*)(?:[-._]?(beta|rc|alpha|pre)\.?(\d+)*)?", RegexOptions.IgnoreCase);
        if (mRel.Success)
        {
            string[] a = mRel.Groups[1].Value.Split('.');
            int[] r = new int[a.Length];
            for (int i = 0; i < a.Length; i++) { long v; if (!long.TryParse(a[i], out v) || v > 1000000) v = 1000000; r[i] = (int)v; }
            string preType = mRel.Groups[2].Success ? mRel.Groups[2].Value.ToLower() : null;
            int preNum = 999999;
            if (preType != null) { long v; preNum = (mRel.Groups[3].Success && long.TryParse(mRel.Groups[3].Value, out v)) ? (int)v : 1; if (preNum > 999) preNum = 999; preNum += (preType == "alpha" ? 1 : preType == "rc" ? 3 : 2) * 1000; }
            return new UpdVerInfo { epoch = 1, nums = r, pre = preNum };
        }
        Match mVer = Regex.Match(s, @"(?:^|[^a-zA-Z0-9])v?(\d+(?:\.\d+)*)(?:[-._]?(beta|rc|alpha|pre)\.?(\d+)*)?", RegexOptions.IgnoreCase);
        if (mVer.Success)
        {
            string[] a = mVer.Groups[1].Value.Split('.');
            int[] r = new int[a.Length];
            for (int i = 0; i < a.Length; i++) { long v; if (!long.TryParse(a[i], out v) || v > 1000000) v = 1000000; r[i] = (int)v; }
            bool isLegacy = Regex.IsMatch(s, @"YD\s*[23]\.", RegexOptions.IgnoreCase) || (r.Length > 0 && r[0] >= 2 && r[0] <= 3 && !s.ToLower().Contains("release"));
            if (isLegacy) return new UpdVerInfo { epoch = 0, nums = r, pre = 0 };
            string preType = mVer.Groups[2].Success ? mVer.Groups[2].Value.ToLower() : null;
            int preNum = 999999;
            if (preType != null) { long v; preNum = (mVer.Groups[3].Success && long.TryParse(mVer.Groups[3].Value, out v)) ? (int)v : 1; if (preNum > 999) preNum = 999; preNum += (preType == "alpha" ? 1 : preType == "rc" ? 3 : 2) * 1000; }
            return new UpdVerInfo { epoch = 1, nums = r, pre = preNum };
        }
        return null;
    }
    static int[] UpdRelParts(string s)
    {
        UpdVerInfo v = ParseUpdVer(s);
        return v != null ? v.nums : null;
    }
    // true when version a is newer than version b ("v3.1" vs "3.0")
    static bool UpdNewer(string a, string b)
    {
        UpdVerInfo x = ParseUpdVer(a), y = ParseUpdVer(b);
        if (x == null) return false;
        if (y == null) return true;
        if (x.epoch != y.epoch) return x.epoch > y.epoch;
        int n = Math.Max(x.nums.Length, y.nums.Length);
        for (int i = 0; i < n; i++) { int p = i < x.nums.Length ? x.nums[i] : 0, q = i < y.nums.Length ? y.nums[i] : 0; if (p != q) return p > q; }
        if (x.pre != y.pre) return x.pre > y.pre;
        return false;
    }
    // only our own repository on GitHub may be downloaded or opened
    static bool MusicAllowedUrl(string u)
    {
        Uri x;
        if (string.IsNullOrEmpty(u) || u.Length > 2000 || !Uri.TryCreate(u, UriKind.Absolute, out x)) return false;
        if (x.Scheme != Uri.UriSchemeHttps) return false;
        string h = x.Host.ToLowerInvariant();
        string[] ok = new string[] { "youtube.com", "youtu.be", "spotify.com", "soundcloud.com", "music.apple.com", "deezer.com", "tidal.com", "bandcamp.com" };
        foreach (string d in ok) if (h == d || h.EndsWith("." + d)) return true;
        return false;
    }
    static bool UpdAllowedUrl(string u)
    {
        Uri x;
        if (string.IsNullOrEmpty(u) || !Uri.TryCreate(u, UriKind.Absolute, out x)) return false;
        if (x.Scheme != Uri.UriSchemeHttps) return false;
        string p = x.AbsolutePath;
        if (string.Equals(x.Host, "github.com", StringComparison.OrdinalIgnoreCase)) return p.StartsWith("/YamatoDied/Yamato-Desktop/", StringComparison.OrdinalIgnoreCase);
        if (string.Equals(x.Host, "api.github.com", StringComparison.OrdinalIgnoreCase)) return p.StartsWith("/repos/YamatoDied/Yamato-Desktop/", StringComparison.OrdinalIgnoreCase);
        return false;
    }
    static string UpdJsonField(byte[] data, string name)
    {
        if (data == null) return "";
        Match m = Regex.Match(Encoding.UTF8.GetString(data), "\"" + name + "\"\\s*:\\s*\"([^\"\\\\]*)\"");
        return m.Success ? m.Groups[1].Value : "";
    }
    static void UpdTls()
    {
        try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 768 | 192); } catch (Exception) { }   // TLS 1.2 / 1.1 / 1.0 (GitHub needs 1.2)
    }
    void SetUpd(string stage, int pct, string m)
    {
        lock (updLock) { updStage = stage; updPct = pct; updMsg = m == null ? "" : m; }
    }
    string UpdStatusJson()
    {
        lock (updLock) { return "{\"stage\":\"" + updStage + "\",\"pct\":" + updPct + ",\"msg\":\"" + JsonText(updMsg) + "\"}"; }
    }

    // GET latest release. The answer is GitHub's own JSON wrapped as {"ok":true,"current":"3.0","release":{...}}; the page picks the files itself.
    string UpdateCheckJson(bool force, bool notify)
    {
        string cur = "\"current\":\"" + APP_VERSION + "\"";
        string res = null;
        lock (updLock) { if (!force && updCache != null && sysClock.ElapsedMilliseconds - updCacheMs < 600000) res = updCache; }
        if (res == null)
        {
            try
            {
                UpdTls();
                HttpWebRequest rq = (HttpWebRequest)WebRequest.Create(GH_API_LATEST);
                rq.UserAgent = "YamatoDesktop/" + APP_VERSION; rq.Accept = "application/vnd.github+json";
                rq.Timeout = 15000; rq.ReadWriteTimeout = 15000;
                string body;
                using (WebResponse rs = rq.GetResponse())
                using (StreamReader sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) body = sr.ReadToEnd();
                body = body.Trim();
                if (body.Length < 2 || body[0] != '{') throw new Exception("bad answer");
                res = "{\"ok\":true," + cur + ",\"release\":" + body + "}";
                lock (updLock) { updCache = res; updCacheMs = sysClock.ElapsedMilliseconds; }
            }
            catch (Exception ex)
            {
                string why = ex.Message;
                WebException we = ex as WebException;
                if (we != null)
                {
                    HttpWebResponse hr = we.Response as HttpWebResponse;
                    if (hr == null) why = "offline";
                    else { int code = (int)hr.StatusCode; why = code == 404 ? "no-release" : (code == 403 || code == 429) ? "rate-limit" : "http " + code; }
                }
                res = "{\"ok\":false," + cur + ",\"error\":\"" + JsonText(why) + "\"}";
            }
        }
        if (notify && res.StartsWith("{\"ok\":true", StringComparison.Ordinal))
        {
            Match m = Regex.Match(res, "\"tag_name\"\\s*:\\s*\"([^\"]*)\"[^{]*?\"name\"\\s*:\\s*\"([^\"]*)\"");
            string relName = m.Success && UpdRelParts(m.Groups[2].Value) != null ? m.Groups[2].Value : (m.Success ? m.Groups[1].Value : "");
            if (m.Success && UpdNewer(relName, APP_VERSION))
            {
                string tag = relName; bool fire = false;
                lock (updLock) { if (updNotified != tag) { updNotified = tag; updPending = tag; fire = true; } }
                if (fire && msg != null) Native.PostMessage(msg.Handle, (uint)WM_APP_UPDNOTE, IntPtr.Zero, IntPtr.Zero);   // balloon on the UI thread
            }
        }
        return res;
    }
    void ShowUpdateNote()
    {
        string tag; lock (updLock) { tag = updPending; updPending = ""; }
        if (tag.Length == 0) return;
        try { tray.ShowBalloonTip(9000, "Yamato Desktop", "\u0414\u043e\u0441\u0442\u0443\u043f\u043d\u0430 \u043d\u043e\u0432\u0430 \u0432\u0435\u0440\u0441\u0456\u044f " + tag + ". Edit \u2192 \u0420\u043e\u0437\u043a\u043b\u0430\u0434\u043a\u0430 \u2192 \u041e\u043d\u043e\u0432\u043b\u0435\u043d\u043d\u044f.", ToolTipIcon.Info); } catch (Exception) { }
    }

    static string UpdFindRoot(string dir, int depth)
    {
        if (File.Exists(Path.Combine(dir, "YamatoHost.cs")) && File.Exists(Path.Combine(Path.Combine(dir, "app"), "index.html"))) return dir;
        if (depth <= 0) return null;
        try { foreach (string d in Directory.GetDirectories(dir)) { string r = UpdFindRoot(d, depth - 1); if (r != null) return r; } } catch (Exception) { }
        return null;
    }
    static string UpdErr(Exception ex)
    {
        if (ex is WebException) return "download-failed";
        return ex.Message;
    }
    bool StartUpdate(string url, string tag)
    {
        lock (updLock)
        {
            if (updStage == "downloading" || updStage == "unpacking" || updStage == "applying") return false;
            updStage = "downloading"; updPct = 0; updMsg = "";
        }
        Thread th = new Thread(delegate() { try { RunUpdate(url, tag); } catch (Exception ex) { SetUpd("error", 0, UpdErr(ex)); } });
        th.IsBackground = true; th.Start();
        return true;
    }
    // the script that swaps the files after this program has exited; it only uses environment variables (so non-Latin folder names are safe)
    static readonly string UpdScript = string.Join("\r\n", new string[] {
        "@echo off",
        "setlocal",
        "ping 127.0.0.1 -n 3 >nul",
        "taskkill /f /im YamatoDesktop.exe >nul 2>&1",
        "ping 127.0.0.1 -n 2 >nul",
        "if exist \"%YD_DATA%\\backup\" rd /s /q \"%YD_DATA%\\backup\"",
        "mkdir \"%YD_DATA%\\backup\" >nul 2>&1",
        "robocopy \"%YD_DST%\\app\" \"%YD_DATA%\\backup\\app\" /E /NFL /NDL /NJH /NJS /NP >nul",
        "copy /y \"%YD_DST%\\YamatoHost.cs\" \"%YD_DATA%\\backup\\\" >nul",
        "copy /y \"%YD_DST%\\Build.bat\" \"%YD_DATA%\\backup\\\" >nul",
        "copy /y \"%YD_DST%\\README.txt\" \"%YD_DATA%\\backup\\\" >nul",
        "copy /y \"%YD_DST%\\YamatoDesktop.exe\" \"%YD_DATA%\\backup\\\" >nul",
        "robocopy \"%YD_SRC%\\app\" \"%YD_DST%\\app\" /E /NFL /NDL /NJH /NJS /NP >nul",
        "if errorlevel 8 goto fail",
        "copy /y \"%YD_SRC%\\YamatoHost.cs\" \"%YD_DST%\\YamatoHost.cs\" >nul",
        "if errorlevel 1 goto fail",
        "if exist \"%YD_SRC%\\Build.bat\" copy /y \"%YD_SRC%\\Build.bat\" \"%YD_DST%\\Build.bat\" >nul",
        "if exist \"%YD_SRC%\\README.txt\" copy /y \"%YD_SRC%\\README.txt\" \"%YD_DST%\\README.txt\" >nul",
        "(echo ok^|%YD_TAG%) > \"%YD_DATA%\\result.txt\"",
        "del /f /q \"%YD_DST%\\YamatoDesktop.exe\" >nul 2>&1",
        "echo.| \"%ComSpec%\" /c \"\"%YD_DST%\\Build.bat\"\" >nul 2>&1",
        "if exist \"%YD_DST%\\YamatoDesktop.exe\" goto done",
        ":fail",
        "robocopy \"%YD_DATA%\\backup\\app\" \"%YD_DST%\\app\" /E /NFL /NDL /NJH /NJS /NP >nul",
        "copy /y \"%YD_DATA%\\backup\\YamatoHost.cs\" \"%YD_DST%\\\" >nul",
        "copy /y \"%YD_DATA%\\backup\\Build.bat\" \"%YD_DST%\\\" >nul",
        "copy /y \"%YD_DATA%\\backup\\README.txt\" \"%YD_DST%\\\" >nul",
        "copy /y \"%YD_DATA%\\backup\\YamatoDesktop.exe\" \"%YD_DST%\\\" >nul",
        "(echo fail^|build) > \"%YD_DATA%\\result.txt\"",
        "start \"\" \"%YD_DST%\\YamatoDesktop.exe\"",
        ":done",
        "endlocal",
        ""
    });
    void RunUpdate(string url, string tag)
    {
        string upd = Path.Combine(dataDir, "update");
        try { if (Directory.Exists(upd)) Directory.Delete(upd, true); } catch (Exception) { }
        Directory.CreateDirectory(upd);
        string zip = Path.Combine(upd, "package.zip"), dir = Path.Combine(upd, "x");

        // 1. download (only github.com / api.github.com of our repository; GitHub redirects the file to its own storage)
        UpdTls();
        HttpWebRequest rq = (HttpWebRequest)WebRequest.Create(url);
        rq.UserAgent = "YamatoDesktop/" + APP_VERSION; rq.Accept = "application/octet-stream";
        rq.Timeout = 20000; rq.ReadWriteTimeout = 30000;
        using (HttpWebResponse rs = (HttpWebResponse)rq.GetResponse())
        {
            long total = rs.ContentLength;
            if (total > 200000000L) throw new Exception("too-big");
            using (Stream s = rs.GetResponseStream())
            using (FileStream fs = new FileStream(zip, FileMode.Create, FileAccess.Write))
            {
                byte[] buf = new byte[65536]; long got = 0; int n, last = -1;
                while ((n = s.Read(buf, 0, buf.Length)) > 0)
                {
                    fs.Write(buf, 0, n); got += n;
                    if (got > 200000000L) throw new Exception("too-big");
                    int pct = total > 0 ? (int)(got * 100 / total) : 0;
                    if (pct != last) { last = pct; SetUpd("downloading", pct, ""); }
                }
            }
        }
        if (new FileInfo(zip).Length < 2000) throw new Exception("bad-package");
        // Release 1.3: when the release JSON carries GitHub's SHA-256 digest of this file, the download must match it
        string wantSha = null;
        lock (updLock) { if (updCache != null) { Match updDm = Regex.Match(updCache, "\"digest\"\\s*:\\s*\"sha256:([0-9a-fA-F]{64})\"[^{}]*?\"browser_download_url\"\\s*:\\s*\"" + Regex.Escape(url) + "\""); if (updDm.Success) wantSha = updDm.Groups[1].Value; } }
        if (wantSha == null) throw new Exception("bad-package");   // 1.3 part 16: without GitHub's digest the file cannot be verified, so it is not installed
        {
            string gotSha;
            using (FileStream updHs = File.OpenRead(zip))
            using (System.Security.Cryptography.SHA256 updSha = System.Security.Cryptography.SHA256.Create())
                gotSha = BitConverter.ToString(updSha.ComputeHash(updHs)).Replace("-", "");
            if (!string.Equals(gotSha, wantSha, StringComparison.OrdinalIgnoreCase)) throw new Exception("bad-package");
        }

        // 2. unpack (PowerShell is part of Windows 10/11)
        SetUpd("unpacking", 100, "");
        string ps = "Expand-Archive -LiteralPath '" + zip.Replace("'", "''") + "' -DestinationPath '" + dir.Replace("'", "''") + "' -Force";
        ProcessStartInfo pi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + ps + "\"");
        pi.UseShellExecute = false; pi.CreateNoWindow = true; pi.WindowStyle = ProcessWindowStyle.Hidden;
        using (Process p = Process.Start(pi))
        {
            if (!p.WaitForExit(180000)) { try { p.Kill(); } catch (Exception) { } throw new Exception("unpack-failed"); }
            if (p.ExitCode != 0) throw new Exception("unpack-failed");
        }
        string root = UpdFindRoot(dir, 4);
        if (root == null) throw new Exception("bad-package");   // not the Windows edition (no YamatoHost.cs / app\index.html)

        // 3. hand over to the script and quit; the script replaces the files, rebuilds the exe and starts the new one
        string cmd = Path.Combine(upd, "apply.cmd");
        File.WriteAllText(cmd, UpdScript, Encoding.ASCII);
        ProcessStartInfo ap = new ProcessStartInfo("cmd.exe", "/c \"\"" + cmd + "\"\"");
        ap.UseShellExecute = false; ap.CreateNoWindow = true; ap.WindowStyle = ProcessWindowStyle.Hidden;
        ap.EnvironmentVariables["YD_SRC"] = root;
        ap.EnvironmentVariables["YD_DST"] = Path.GetDirectoryName(Application.ExecutablePath);
        ap.EnvironmentVariables["YD_DATA"] = upd;
        ap.EnvironmentVariables["YD_TAG"] = Regex.Replace(tag == null ? "" : tag, "[^A-Za-z0-9._-]", "");
        SetUpd("applying", 100, "");
        Process.Start(ap);
        Thread.Sleep(1500);   // the page shows "installing" for a moment
        if (msg != null) Native.PostMessage(msg.Handle, (uint)WM_APP_QUIT, IntPtr.Zero, IntPtr.Zero);
    }
    // after a restart: tell whether the update worked, and clean the unpacked files
    void CheckUpdateResult()
    {
        try
        {
            string upd = Path.Combine(dataDir, "update"), f = Path.Combine(upd, "result.txt");
            if (!File.Exists(f)) return;
            string txt = File.ReadAllText(f).Trim();
            try { File.Delete(f); } catch (Exception) { }
            if (txt.StartsWith("ok|", StringComparison.Ordinal))
                tray.ShowBalloonTip(8000, "Yamato Desktop", "\u041e\u043d\u043e\u0432\u043b\u0435\u043d\u043e \u0434\u043e \u0432\u0435\u0440\u0441\u0456\u0457 " + APP_VERSION + ".", ToolTipIcon.Info);
            else if (txt.StartsWith("fail|", StringComparison.Ordinal))
                tray.ShowBalloonTip(10000, "Yamato Desktop", "\u041e\u043d\u043e\u0432\u043b\u0435\u043d\u043d\u044f \u043d\u0435 \u0432\u0434\u0430\u043b\u043e\u0441\u044f: \u0437\u0431\u0456\u0440\u043a\u0430 \u043d\u0435 \u043f\u0440\u043e\u0439\u0448\u043b\u0430, \u043f\u043e\u0432\u0435\u0440\u043d\u0443\u0442\u043e \u043f\u043e\u043f\u0435\u0440\u0435\u0434\u043d\u044e \u0432\u0435\u0440\u0441\u0456\u044e.", ToolTipIcon.Warning);
            ThreadPool.QueueUserWorkItem(delegate(object o)
            {
                Thread.Sleep(30000);
                try { Directory.Delete(Path.Combine(upd, "x"), true); } catch (Exception) { }
                try { File.Delete(Path.Combine(upd, "package.zip")); } catch (Exception) { }
            });
        }
        catch (Exception) { }
    }

    // ---------------- system info for the SYSTEM panel (2.9) ----------------
    // Read-only numbers for the page: CPU / RAM / GPU load, system-drive usage, network speed. Nothing leaves the PC.
    // Several pages (one per monitor) may ask at once, so the answer is cached for ~1 s and every counter is sampled only once per second.
    readonly object sysLock = new object();
    readonly Stopwatch sysClock = Stopwatch.StartNew();
    long sysLastMs = -100000; string sysCache = "{}";
    long cpuIdle0, cpuKern0, cpuUser0; bool cpuHave = false; double cpuPct = 0;
    long netRx0, netTx0, netMs0 = -1; double netDown = 0, netUp = 0;
    readonly Dictionary<string, PerformanceCounter> gpuCounters = new Dictionary<string, PerformanceCounter>();
    long gpuListMs = -100000, gpuRetryMs = 0;

    // 3.1: names of the processor and the graphics card (asked from Windows once, then kept). Empty strings = not known yet, the page asks again a bit later.
    readonly object hwLock = new object();
    string hwCache = null;
    static string JsonText(string s)
    {
        if (s == null) return "";
        StringBuilder sb = new StringBuilder();
        foreach (char ch in s)
        {
            if (ch == '"' || ch == '\\') sb.Append('\\').Append(ch);
            else if (ch < 32) sb.Append(' ');
            else sb.Append(ch);
        }
        return sb.ToString().Trim();
    }
    // the higher the score, the more likely this adapter is the one doing the real work (a discrete card beats the processor's built-in graphics)
    static int GpuScore(string n)
    {
        string u = n.ToUpperInvariant();
        string[] fake = new string[] { "MICROSOFT BASIC", "VIRTUAL", "REMOTE", "PARSEC", "MIRAGE", "DISPLAYLINK", "CITRIX", "VNC", "INDIRECT", "IDD", "META ", "VMWARE", "HYPER-V" };
        foreach (string f in fake) if (u.IndexOf(f, StringComparison.Ordinal) >= 0) return 0;
        if (u.IndexOf("NVIDIA", StringComparison.Ordinal) >= 0 || u.IndexOf("GEFORCE", StringComparison.Ordinal) >= 0 || u.IndexOf("QUADRO", StringComparison.Ordinal) >= 0 || u.IndexOf("RTX", StringComparison.Ordinal) >= 0 || u.IndexOf("GTX", StringComparison.Ordinal) >= 0) return 5;
        if (u.IndexOf("ARC", StringComparison.Ordinal) >= 0 && u.IndexOf("INTEL", StringComparison.Ordinal) >= 0) return 4;
        if (u.IndexOf("RADEON RX", StringComparison.Ordinal) >= 0 || u.IndexOf("RADEON PRO", StringComparison.Ordinal) >= 0 || u.IndexOf(" RX ", StringComparison.Ordinal) >= 0) return 5;
        if (u.IndexOf("RADEON", StringComparison.Ordinal) >= 0 || u.IndexOf("AMD", StringComparison.Ordinal) >= 0) return 2;
        return 1;
    }
    string HwJson()
    {
        lock (hwLock)
        {
            if (hwCache != null) return hwCache;
            string cpu = "", gpu = ""; int best = 0;
            try
            {
                using (ManagementObjectSearcher q = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor"))
                    foreach (ManagementObject o in q.Get())
                    {
                        string n = Convert.ToString(o["Name"]);
                        if (!string.IsNullOrEmpty(n) && n.Trim().Length > 0) { cpu = n.Trim(); break; }
                    }
            }
            catch (Exception) { }
            try
            {
                using (ManagementObjectSearcher q = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                    foreach (ManagementObject o in q.Get())
                    {
                        string n = Convert.ToString(o["Name"]);
                        if (string.IsNullOrEmpty(n)) continue;
                        n = n.Trim(); int sc = GpuScore(n);
                        if (sc > best) { best = sc; gpu = n; }
                    }
            }
            catch (Exception) { }
            string json = "{\"cpu\":\"" + JsonText(cpu) + "\",\"gpu\":\"" + JsonText(gpu) + "\"}";
            if (cpu.Length > 0 && gpu.Length > 0) hwCache = json;   // only a complete answer is kept; otherwise Windows is asked again next time
            return json;
        }
    }

    object batLock = new object();
    string batDevJson = "[]";
    long batDevMs = -1000000;
    bool batBusy = false;
    List<string> batPsN = null; List<int> batPsV = null;   // 2.0: the lists of the PowerShell scan that is running / finished last (batDevJson is built from them)

    // ---- 2.0 (Stage 1, L): FAST Bluetooth battery read straight from the device tree (cfgmgr32), no PowerShell ----
    // The PowerShell scan below runs once a minute and takes many seconds, so a headset switched on showed up late or not at all, and the same
    // headset came twice ("OPPO Enco Buds2" and "OPPO Enco Buds2 Hands-Free AG"). This pass takes a few milliseconds, runs every ~8 s while the
    // page asks, reads the Windows battery property (the one the Settings app shows) of every PRESENT Bluetooth node and names it after the
    // device itself (matched by its Bluetooth address). It also tells whether the Bluetooth radio is on at all (the page says "Bluetooth is off").
    [StructLayout(LayoutKind.Sequential)] struct DevPropKey { public Guid fmtid; public uint pid; public DevPropKey(Guid g, uint p) { fmtid = g; pid = p; } }
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_List_SizeW(out int len, string filter, int flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_ListW(string filter, char[] buf, int len, int flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out int inst, string id, int flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_DevNode_PropertyW(int inst, ref DevPropKey key, out int type, byte[] buf, ref int size, int flags);
    static readonly DevPropKey PK_BAT = new DevPropKey(new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), 2);
    static readonly DevPropKey PK_CONN = new DevPropKey(new Guid("83DA6326-97A6-4088-9453-A1923F573B29"), 15);
    static readonly DevPropKey PK_FNAME = new DevPropKey(new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), 14);
    static readonly DevPropKey PK_DESC = new DevPropKey(new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), 2);
    static List<string> DevIds(string enumerator)
    {
        List<string> r = new List<string>();
        try
        {
            int len;
            if (CM_Get_Device_ID_List_SizeW(out len, enumerator, 0x101) != 0 || len <= 1 || len > 2000000) return r;   // FILTER_ENUMERATOR | FILTER_PRESENT
            char[] buf = new char[len];
            if (CM_Get_Device_ID_ListW(enumerator, buf, len, 0x101) != 0) return r;
            foreach (string s in new string(buf).Split('\0')) if (s.Length > 0) r.Add(s);
        }
        catch (Exception) { }
        return r;
    }
    static byte[] DevProp(int inst, DevPropKey k, out int type)
    {
        type = 0; int size = 0; DevPropKey kk = k;
        CM_Get_DevNode_PropertyW(inst, ref kk, out type, null, ref size, 0);
        if (size <= 0 || size > 8192) return null;
        byte[] b = new byte[size];
        if (CM_Get_DevNode_PropertyW(inst, ref kk, out type, b, ref size, 0) != 0) return null;
        return b;
    }
    static string DevStr(int inst, DevPropKey k)
    {
        int t; byte[] b = DevProp(inst, k, out t);
        if (b == null || t != 0x12) return null;   // DEVPROP_TYPE_STRING
        string s = Encoding.Unicode.GetString(b).TrimEnd('\0').Trim();
        return s.Length > 0 ? s : null;
    }
    static readonly Regex BtAddr = new Regex("(?<![0-9A-F])([0-9A-F]{12})(?![0-9A-F])", RegexOptions.IgnoreCase);
    // "OPPO Enco Buds2 Hands-Free AG" / "... Avrcp Transport" / "... A2DP SNK" -> "OPPO Enco Buds2"
    static readonly Regex BtSuffix = new Regex(@"\s+(Hands-?Free( AG| HF| Audio)?|Avrcp Transport|A2DP( SNK| SRC)?|Stereo|Headset( Gateway)?|LE)$", RegexOptions.IgnoreCase);
    static string CleanBtName(string n)
    {
        if (n == null) return null;
        string s = n.Trim();
        for (int i = 0; i < 3; i++) { string t = BtSuffix.Replace(s, ""); if (t == s || t.Length == 0) break; s = t.Trim(); }
        return s;
    }
    List<string> fastN = new List<string>(); List<int> fastV = new List<int>(); HashSet<string> fastGone = new HashSet<string>(StringComparer.OrdinalIgnoreCase), fastHere = new HashSet<string>(StringComparer.OrdinalIgnoreCase); string plugSig = null;
    long fastMs = -1000000; bool btRadio = true, fastBusy = false;
    void FastBtBattery()
    {
        List<string> n = new List<string>(); List<int> v = new List<int>(); bool radio = false; string sig = string.Join(",", DevIds("USB").ToArray());
        HashSet<string> gone = new HashSet<string>(StringComparer.OrdinalIgnoreCase), here = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            radio = DevIds("BTH").Count > 0;   // BTH\MS_BTHBRB, BTH\MS_BTHLE ... exist only while the Bluetooth radio is on
            Dictionary<string, string> byAddr = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string en in new string[] { "BTHENUM", "BTHLE" })
                foreach (string id in DevIds(en))
                {
                    if (id.IndexOf("\\DEV_", StringComparison.OrdinalIgnoreCase) < 0) continue;   // the device node itself: BTHENUM\DEV_<addr>\..., BTHLE\DEV_<addr>\...
                    int inst; if (CM_Locate_DevNodeW(out inst, id, 0) != 0) continue;
                    string nm = DevStr(inst, PK_FNAME) ?? DevStr(inst, PK_DESC); if (nm == null) continue;
                    Match m = BtAddr.Match(id.Substring(id.IndexOf("\\DEV_", StringComparison.OrdinalIgnoreCase) + 5)); if (m.Success) byAddr[m.Groups[1].Value] = nm;
                    int ct; byte[] cn = DevProp(inst, PK_CONN, out ct);
                    if (cn != null && cn.Length > 0 && ct == 0x11) (cn[0] == 0 ? gone : here).Add(CleanBtName(nm));
                }
            foreach (string en in new string[] { "BTHENUM", "BTHLEDEVICE", "BTHLE", "HID" })
                foreach (string id in DevIds(en))
                {
                    if (en == "HID" && !id.StartsWith("HID\\{0000", StringComparison.OrdinalIgnoreCase)) continue;   // only HID over Bluetooth
                    int inst; if (CM_Locate_DevNodeW(out inst, id, 0) != 0) continue;
                    int t; byte[] b = DevProp(inst, PK_BAT, out t);
                    if (b == null || b.Length < 1 || t != 0x03) continue;   // DEVPROP_TYPE_BYTE
                    int lv = b[0]; if (lv > 100) continue;
                    byte[] c = DevProp(inst, PK_CONN, out t);
                    if (c != null && c.Length > 0 && t == 0x11 && c[0] == 0) continue;   // DEVPROP_TYPE_BOOLEAN false: paired but not connected (an old level)
                    string name = null;
                    foreach (Match m in BtAddr.Matches(id)) { string a; if (byAddr.TryGetValue(m.Groups[1].Value, out a)) { name = a; break; } }
                    if (name == null) name = DevStr(inst, PK_FNAME) ?? DevStr(inst, PK_DESC);
                    name = CleanBtName(name);
                    if (string.IsNullOrEmpty(name) || Regex.IsMatch(name, "^(Bluetooth|Generic|Microsoft|HID|Периферійний)", RegexOptions.IgnoreCase)) continue;
                    MergeDevLine(name + "|" + lv, n, v);
                }
        }
        catch (Exception) { }
        AddXInputBattery(n, v);
        gone.UnionWith(fastHere); gone.UnionWith(fastGone); gone.ExceptWith(here);   // with the radio off there are no nodes at all: who was connected before is gone too
        foreach (string h in here) sig += "|" + h;
        lock (batLock)
        {
            if (plugSig != null && plugSig != sig) batRescan = true;   // something was plugged in, connected or switched off: the full scan now, not in a minute
            plugSig = sig; fastGone = gone; fastHere = here; fastN = n; fastV = v; btRadio = radio; fastMs = sysClock.ElapsedMilliseconds; fastBusy = false;
        }
    }
    // fast levels first (fresh), then the PowerShell scan (adb phones, Xbox pads, BLE GATT, devices without a level), then the previous full scan
    string DevJsonAll()
    {
        List<string> n = new List<string>(fastN); List<int> v = new List<int>(fastV);
        AddOlder(n, v, batPsN, batPsV, fastGone); AddOlder(n, v, batLastN, batLastV, fastGone);
        return DevJson(n, v, null, null);
    }
    // adds the devices of an older list; a device already there keeps its (fresher) level, only an unknown level (-1) is filled in
    static void AddOlder(List<string> n, List<int> v, List<string> on, List<int> ov, HashSet<string> gone)
    {
        if (on == null || ov == null) return;
        for (int i = 0; i < on.Count && i < ov.Count; i++)
        {
            if (gone.Contains(on[i])) continue;   // switched off since that scan
            int at = -1;
            for (int q = 0; q < n.Count; q++) if (string.Compare(n[q], on[i], StringComparison.OrdinalIgnoreCase) == 0) { at = q; break; }
            if (at < 0) { n.Add(on[i]); v.Add(ov[i]); } else if (v[at] < 0 && ov[i] >= 0) v[at] = ov[i];
        }
    }

    string BatteryJson(bool force)
    {
        string lap = "null";
        try
        {
            PowerStatus ps = SystemInformation.PowerStatus;
            if ((ps.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0 && ps.BatteryLifePercent <= 1.0f)
                lap = "{\"p\":" + ((int)Math.Round(ps.BatteryLifePercent * 100)).ToString() + ",\"c\":" + (ps.PowerLineStatus == PowerLineStatus.Online ? "true" : "false") + ",\"e\":" + ps.BatteryLifeRemaining.ToString() + "}";
        }
        catch (Exception) { }
        string devs; bool go = false, goFast = false, scanned, radio;
        lock (batLock) { if (!fastBusy && sysClock.ElapsedMilliseconds - fastMs > (force ? 1500 : 4000)) { fastBusy = true; goFast = true; } }
        if (goFast) FastBtBattery();   // a few milliseconds, so the answer is always fresh (it used to be the one of the last request)
        lock (batLock)
        {
            devs = DevJsonAll(); scanned = batDevMs >= 0 || fastMs >= 0; radio = btRadio;
            if (!batBusy && (batRescan || sysClock.ElapsedMilliseconds - batDevMs > 120000 || (force && sysClock.ElapsedMilliseconds - batDevMs > 8000))) { batBusy = true; go = true; batRescan = false; }
        }
        if (go) { Thread bt = new Thread(BatteryScan); bt.IsBackground = true; bt.Start(); }   // 4.1: gadgets (mouse, headphones, ...) are scanned in the background, every 2 minutes or when something was plugged in
        return "{\"lap\":" + lap + ",\"dev\":" + devs + ",\"scan\":" + (scanned ? "true" : "false") + ",\"busy\":" + (batBusy ? "true" : "false") + ",\"bt\":" + (radio ? "true" : "false") + "}";
    }

    // Xbox controllers (wired, wireless dongle, Bluetooth): Windows reports the battery through XInput in 4 coarse steps only, shown here as 5 / 25 / 60 / 100 %.
    // Returns one "diag:" line for battery_scan.txt.
    [StructLayout(LayoutKind.Sequential)] struct XiBat { public byte Type; public byte Level; }
    [DllImport("xinput1_4.dll")] static extern int XInputGetBatteryInformation(int user, byte devType, out XiBat info);
    string AddXInputBattery(List<string> names, List<int> vals)
    {
        string found = "";
        try
        {
            for (int u = 0; u < 4; u++)
            {
                XiBat b;
                if (XInputGetBatteryInformation(u, 0, out b) != 0 || b.Type == 0) continue;   // 0 = no controller in this slot
                found += (found.Length > 0 ? ", " : "") + "slot " + u + " type=" + b.Type + " level=" + b.Level;
                bool known = false;
                for (int q = 0; q < names.Count; q++) if (names[q].IndexOf("xbox", StringComparison.OrdinalIgnoreCase) >= 0 && vals[q] >= 0) known = true;
                if (known) continue;   // the Bluetooth property already gave an exact level
                int p = -1;   // wired (1) or unknown (255): connected, no level
                if (b.Type == 2 || b.Type == 3) p = b.Level >= 3 ? 100 : b.Level == 2 ? 60 : b.Level == 1 ? 25 : 5;
                string nm = "Xbox controller " + (u + 1);
                int at = names.IndexOf(nm);
                if (at < 0) { names.Add(nm); vals.Add(p); } else if (p > vals[at]) vals[at] = p;
            }
            return "diag: xinput " + (found.Length == 0 ? "no controller" : found) + "\n";
        }
        catch (Exception ex) { return "diag: xinput error; " + ex.Message + "\n"; }
    }

    // ---- part 31: adb (Android debug bridge) is fetched once from Google when it is missing, so a phone on a wire / Wi-Fi shows its real battery level ----
    // Only https://dl.google.com/android/repository/platform-tools-latest-windows.zip is requested, only when no adb.exe is found anywhere, and at most once per 6 hours.
    // Google publishes no checksum for this file, so the zip is checked only for size and for containing platform-tools\adb.exe.
    bool adbBusy = false, batRescan = false;
    string AdbOwnDir() { return Path.Combine(dataDir, "platform-tools"); }
    bool AdbExists()
    {
        try
        {
            if (File.Exists(Path.Combine(AdbOwnDir(), "adb.exe"))) return true;
            string bd = AppDomain.CurrentDomain.BaseDirectory;
            string[] cand = new string[] {
                Path.Combine(bd, "platform-tools\\adb.exe"), Path.Combine(bd, "adb\\adb.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Android\\Sdk\\platform-tools\\adb.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "platform-tools\\adb.exe") };
            foreach (string c in cand) if (File.Exists(c)) return true;
            string envPath = Environment.GetEnvironmentVariable("PATH");
            if (envPath != null)
                foreach (string d0 in envPath.Split(';'))
                {
                    try { string d = d0.Trim().Trim('"'); if (d.Length > 0 && File.Exists(Path.Combine(d, "adb.exe"))) return true; } catch (Exception) { }
                }
        }
        catch (Exception) { }
        return false;
    }
    void StartAdbDownload()
    {
        lock (batLock) { if (adbBusy) return; adbBusy = true; }
        Thread t = new Thread(delegate()
        {
            try { AdbDownload(); }
            catch (Exception ex) { try { LogRestart("adb download failed: " + ex.Message); } catch (Exception) { } }
            lock (batLock) { adbBusy = false; }
        });
        t.IsBackground = true; t.Start();
    }
    void AdbDownload()
    {
        string stamp = Path.Combine(dataDir, "adb_try.txt");
        try
        {
            if (File.Exists(stamp) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(stamp)).TotalHours < 6) return;
            File.WriteAllText(stamp, DateTime.UtcNow.ToString("o"));
        }
        catch (Exception) { return; }
        string tmp = Path.Combine(dataDir, "adb_dl");
        try
        {
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch (Exception) { }
            Directory.CreateDirectory(tmp);
            string zip = Path.Combine(tmp, "pt.zip"), xdir = Path.Combine(tmp, "x");
            UpdTls();
            HttpWebRequest rq = (HttpWebRequest)WebRequest.Create("https://dl.google.com/android/repository/platform-tools-latest-windows.zip");
            rq.UserAgent = "YamatoDesktop/" + APP_VERSION; rq.Timeout = 20000; rq.ReadWriteTimeout = 30000;
            using (HttpWebResponse rs = (HttpWebResponse)rq.GetResponse())
            using (Stream s = rs.GetResponseStream())
            using (FileStream fs = new FileStream(zip, FileMode.Create, FileAccess.Write))
            {
                byte[] buf = new byte[65536]; long got = 0; int n;
                while ((n = s.Read(buf, 0, buf.Length)) > 0)
                {
                    fs.Write(buf, 0, n); got += n;
                    if (got > 150000000L) throw new Exception("too-big");
                }
            }
            if (new FileInfo(zip).Length < 1000000L) throw new Exception("bad-package");
            string ps = "Expand-Archive -LiteralPath '" + zip.Replace("'", "''") + "' -DestinationPath '" + xdir.Replace("'", "''") + "' -Force";
            ProcessStartInfo pi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + ps + "\"");
            pi.UseShellExecute = false; pi.CreateNoWindow = true; pi.WindowStyle = ProcessWindowStyle.Hidden;
            using (Process p = Process.Start(pi))
            {
                if (!p.WaitForExit(180000)) { try { p.Kill(); } catch (Exception) { } throw new Exception("unpack-failed"); }
                if (p.ExitCode != 0) throw new Exception("unpack-failed");
            }
            string src = Path.Combine(xdir, "platform-tools");
            if (!File.Exists(Path.Combine(src, "adb.exe"))) throw new Exception("bad-package");
            string dst = AdbOwnDir();
            try { if (Directory.Exists(dst)) Directory.Delete(dst, true); } catch (Exception) { }
            Directory.Move(src, dst);
            LogRestart("adb: platform-tools downloaded from dl.google.com into " + dst);
            lock (batLock) { batRescan = true; }   // scan again at the next poll instead of waiting a minute
        }
        finally
        {
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch (Exception) { }
        }
    }

    // ---- part 31: HID probe (diagnostics only, nothing is written to any device) ----
    // Lists the vendor-defined and battery-related HID collections (radio dongles of mice / headsets) with their report sizes, so the next step can be built from facts.
    // "battery-usage=yes" means the device declares a standard HID battery value (Generic Device Controls 0x06/0x20 or Battery System 0x85/0x65, 0x66).
    [StructLayout(LayoutKind.Sequential)] struct HidAttr { public int Size; public ushort VendorID; public ushort ProductID; public ushort VersionNumber; }
    [StructLayout(LayoutKind.Sequential)] struct SpDevIf { public int cbSize; public Guid ClassGuid; public int Flags; public IntPtr Reserved; }
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll")] static extern bool HidD_GetAttributes(IntPtr h, ref HidAttr a);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(IntPtr h, out IntPtr pp);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr pp);
    [DllImport("hid.dll", CharSet = CharSet.Unicode)] static extern bool HidD_GetProductString(IntPtr h, StringBuilder b, int len);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr pp, byte[] caps);   // HIDP_CAPS is 64 bytes
    [DllImport("hid.dll")] static extern int HidP_GetValueCaps(int type, byte[] caps, ref ushort len, IntPtr pp);   // HIDP_VALUE_CAPS is 72 bytes each
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr enumerator, IntPtr parent, int flags);
    [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid g, int idx, ref SpDevIf d);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, EntryPoint = "SetupDiGetDeviceInterfaceDetailW")] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SpDevIf d, IntPtr detail, int size, out int req, IntPtr info);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateFileW")] static extern IntPtr HidCreateFile(string name, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr tmpl);
    string HidProbe()
    {
        StringBuilder sb = new StringBuilder();
        try
        {
            Guid g; HidD_GetHidGuid(out g);
            IntPtr set = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);   // DIGCF_PRESENT | DIGCF_DEVICEINTERFACE
            if (set == new IntPtr(-1)) return "diag: hid enumeration failed\n";
            try
            {
                int total = 0, shown = 0;
                for (int i = 0; i < 400 && shown < 100; i++)
                {
                    SpDevIf d = new SpDevIf(); d.cbSize = Marshal.SizeOf(typeof(SpDevIf));
                    if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref d)) break;
                    total++;
                    int req;
                    SetupDiGetDeviceInterfaceDetail(set, ref d, IntPtr.Zero, 0, out req, IntPtr.Zero);
                    if (req <= 4) continue;
                    string path = null;
                    IntPtr dbuf = Marshal.AllocHGlobal(req);
                    try
                    {
                        Marshal.WriteInt32(dbuf, IntPtr.Size == 8 ? 8 : 6);
                        if (SetupDiGetDeviceInterfaceDetail(set, ref d, dbuf, req, out req, IntPtr.Zero)) path = Marshal.PtrToStringUni(new IntPtr(dbuf.ToInt64() + 4));
                    }
                    finally { Marshal.FreeHGlobal(dbuf); }
                    if (path == null) continue;
                    IntPtr h = HidCreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);   // access 0: only asks the driver, cannot disturb the device
                    if (h == new IntPtr(-1)) continue;
                    try
                    {
                        HidAttr a = new HidAttr(); a.Size = Marshal.SizeOf(typeof(HidAttr));
                        if (!HidD_GetAttributes(h, ref a)) continue;
                        IntPtr pp;
                        if (!HidD_GetPreparsedData(h, out pp)) continue;
                        try
                        {
                            byte[] caps = new byte[64];
                            if (HidP_GetCaps(pp, caps) != 0x00110000) continue;
                            int usage = BitConverter.ToUInt16(caps, 0), page = BitConverter.ToUInt16(caps, 2);
                            bool bat = false;
                            for (int t = 0; t < 3; t += 2)   // 0 = input, 2 = feature
                            {
                                int cnt = BitConverter.ToUInt16(caps, t == 0 ? 48 : 60);
                                if (cnt == 0) continue;
                                byte[] vc = new byte[72 * cnt]; ushort len = (ushort)cnt;
                                if (HidP_GetValueCaps(t, vc, ref len, pp) != 0x00110000) continue;
                                for (int k = 0; k < len; k++)
                                {
                                    int up = BitConverter.ToUInt16(vc, k * 72), us = BitConverter.ToUInt16(vc, k * 72 + 56);
                                    if ((up == 0x06 && us == 0x20) || (up == 0x85 && (us == 0x65 || us == 0x66))) bat = true;
                                }
                            }
                            if (page < 0xFF00 && page != 0x85 && page != 0x06 && !bat) continue;   // plain keyboards / mice / consumer keys are not interesting
                            StringBuilder nm = new StringBuilder(128); HidD_GetProductString(h, nm, 256);
                            sb.Append("diag: hid ").Append(a.VendorID.ToString("X4")).Append(':').Append(a.ProductID.ToString("X4"))
                              .Append(" page=0x").Append(page.ToString("X")).Append(" usage=0x").Append(usage.ToString("X"))
                              .Append(" in/out/feat=").Append(BitConverter.ToUInt16(caps, 4)).Append('/').Append(BitConverter.ToUInt16(caps, 6)).Append('/').Append(BitConverter.ToUInt16(caps, 8))
                              .Append(" battery-usage=").Append(bat ? "yes" : "no").Append("; ").Append(nm.ToString().Trim()).Append('\n');
                            shown++;
                        }
                        finally { HidD_FreePreparsedData(pp); }
                    }
                    finally { Native.CloseHandle(h); }
                }
                sb.Append("diag: hid interfaces ").Append(total).Append(", listed ").Append(shown).Append('\n');
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
        }
        catch (Exception ex) { sb.Append("diag: hid error; ").Append(ex.Message).Append('\n'); }
        return sb.ToString();
    }

    // part 23: a phone is also found over a wire / Wi-Fi: (4) Android through adb (USB debugging or wireless debugging; adb.exe from PATH, the Android SDK, or a platform-tools folder next to the exe) gives the real level;
    //   (5) any connected USB phone / player (Windows portable device) is listed even without a level.
    // 4.9: every Bluetooth device the PC is connected to. Three sources are merged:
    //   1) the Windows battery property of the Bluetooth / HID device nodes (classic headsets, phones over Hands-Free, most mice and keyboards)
    //   2) the standard BLE Battery Service (GATT 0x180F) read through WinRT - for devices Windows does not put in the property above
    //   3) connected devices that do not report a level at all (shown only in the settings list, level -1)
    // A failed or timed-out scan never wipes the previous list any more.
    // part 31: one "Name|level" line of the scan script -> the lists (a real level wins over "unknown")
    static void MergeDevLine(string raw, List<string> names, List<int> vals)
    {
        string line = raw.Trim('\r', ' ');
        int i = line.LastIndexOf('|'); if (i <= 0) return;
        string name = CleanBtName(line.Substring(0, i)); int v;   // 2.0: "X Hands-Free AG" and "X" are one device
        if (name.Length == 0 || !int.TryParse(line.Substring(i + 1).Trim(), out v) || v < -1 || v > 100) return;
        int at = -1;
        for (int q = 0; q < names.Count; q++) if (string.Compare(names[q], name, StringComparison.OrdinalIgnoreCase) == 0) { at = q; break; }
        if (at < 0) { names.Add(name); vals.Add(v); }
        else if (v > vals[at]) vals[at] = v;
    }
    static string DevJson(List<string> names, List<int> vals, List<string> keepN, List<int> keepV)
    {
        List<string> items = new List<string>();
        for (int q = 0; q < names.Count; q++) items.Add("{\"n\":\"" + JsonText(names[q]) + "\",\"p\":" + vals[q].ToString() + "}");
        if (keepN != null)   // devices of the previous scan that this scan has not reached yet stay in the list
            for (int q = 0; q < keepN.Count; q++)
            {
                bool seen = false;
                for (int r = 0; r < names.Count; r++) if (string.Compare(names[r], keepN[q], StringComparison.OrdinalIgnoreCase) == 0) { seen = true; break; }
                if (!seen) items.Add("{\"n\":\"" + JsonText(keepN[q]) + "\",\"p\":" + keepV[q].ToString() + "}");
            }
        return "[" + string.Join(",", items.ToArray()) + "]";
    }
    List<string> batLastN = null; List<int> batLastV = null;

    void BatteryScan()
    {
        List<string> names = new List<string>(); List<int> vals = new List<int>(); bool ok = false;
        try
        {
            if (!AdbExists()) StartAdbDownload();   // part 31: the first scan starts the one-time download, the next scan (a minute later) already finds adb
            string script = @"[Console]::OutputEncoding=[System.Text.Encoding]::UTF8
$ErrorActionPreference='SilentlyContinue'
$ProgressPreference='SilentlyContinue'
'diag: powershell '+$PSVersionTable.PSVersion
$k='{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2'
$pk='{4340A6C5-93FA-4706-972C-7B648008AA20} 8'
$ck='{83DA6326-97A6-4088-9453-A1923F573B29} 15'
function Nm($d){
  $n=$d.FriendlyName
  if(-not $n -or $n -match '^(HID|Bluetooth|Generic|Microsoft|Hands-Free|AVRCP|A2DP|Remote Control|Service)'){
    $pp=Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName $pk
    for($j=0;$j -lt 3 -and $pp -and $pp.Data;$j++){
      $par=Get-PnpDevice -InstanceId $pp.Data
      if(-not $par){break}
      if($par.FriendlyName -and $par.FriendlyName -notmatch '^(Bluetooth|Generic|Microsoft)'){ $n=$par.FriendlyName; break }
      $pp=Get-PnpDeviceProperty -InstanceId $par.InstanceId -KeyName $pk
    }
  }
  $n
}
$all=@()
for($try=0;$try -lt 3 -and $all.Count -eq 0;$try++){
  try{ $all=@(Get-PnpDevice -PresentOnly -ErrorAction Stop) }catch{ 'diag: pnp error; '+$_.Exception.Message; Start-Sleep -Milliseconds 800 }
}
'diag: pnp total '+$all.Count
$devs=@($all | Where-Object { $_.InstanceId -like 'BTH*' -or $_.InstanceId -like 'HID\{0000*' })
'diag: pnp nodes (BTH/HID): '+@($devs).Count
$cm=@{}; $pm=@{}
try{
  $ids=@($devs | ForEach-Object { $_.InstanceId })
  if($ids.Count -gt 0){
    foreach($r in @(Get-PnpDeviceProperty -InstanceId $ids -KeyName @($ck,$k) -ErrorAction SilentlyContinue)){
      if([string]$r.KeyName -like '*83DA6326*'){ $cm[[string]$r.InstanceId]=$r.Data } elseif([string]$r.KeyName -like '*104EA319*'){ $pm[[string]$r.InstanceId]=$r.Data }
    }
  }
}catch{ 'diag: pnp prop error; '+$_.Exception.Message }
'diag: pnp props (connected/battery keys): '+$cm.Count+'/'+$pm.Count
foreach($d in $devs){
  $c=$cm[[string]$d.InstanceId]; $p=$pm[[string]$d.InstanceId]
  $conn=($c -eq $true); $gone=($c -eq $false)
  if($conn -or ($p -ne $null)){ 'diag: node '+$d.Class+'; '+$d.FriendlyName+'; connected='+$conn+'; battery='+$p }
  if($p -ne $null){
    if(-not $gone){ $n=Nm $d; if($n){ $n+'|'+$p } }
  } elseif($conn -and $d.InstanceId -match '^BTHENUM\\DEV_' -and $d.FriendlyName){
    $d.FriendlyName+'|-1'
  }
}
try{
  Add-Type -AssemblyName System.Runtime.WindowsRuntime
  $null=[Windows.Devices.Enumeration.DeviceInformation,Windows.Devices.Enumeration,ContentType=WindowsRuntime]
  $null=[Windows.Devices.Enumeration.DeviceInformationKind,Windows.Devices.Enumeration,ContentType=WindowsRuntime]
  $null=[Windows.Devices.Enumeration.DeviceInformationCollection,Windows.Devices.Enumeration,ContentType=WindowsRuntime]
  $at0=([System.WindowsRuntimeSystemExtensions].GetMethods()|Where-Object{$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'})[0]
  $bk='{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2'
  $rq=[string[]]@('System.Devices.Aep.IsConnected',$bk)
  foreach($proto in '{E0CBF06C-CD8B-4647-BB8A-263B43F0F974}','{BB7BB05E-5972-42B5-94FC-76EAA7084D49}'){
    $q0=$at0.MakeGenericMethod([Windows.Devices.Enumeration.DeviceInformationCollection]).Invoke($null,@([Windows.Devices.Enumeration.DeviceInformation]::FindAllAsync(('System.Devices.Aep.ProtocolId:='+[char]34+$proto+[char]34),$rq,[Windows.Devices.Enumeration.DeviceInformationKind]::AssociationEndpoint)))
    [void]$q0.Wait(10000)
    'diag: aep '+$proto+' returned '+@($q0.Result).Count
    foreach($di in $q0.Result){
      $cn=$di.Properties['System.Devices.Aep.IsConnected']; $bl=$di.Properties[$bk]
      if($cn -eq $true -and $di.Name){ if($bl -ne $null){ $di.Name+'|'+[int]$bl } else { $di.Name+'|-1' } }
    }
  }
}catch{ 'diag: aep error; '+$_.Exception.Message }
try{
  Add-Type -AssemblyName System.Runtime.WindowsRuntime
  $null=[Windows.Devices.Bluetooth.BluetoothLEDevice,Windows.Devices.Bluetooth,ContentType=WindowsRuntime]
  $null=[Windows.Devices.Bluetooth.GenericAttributeProfile.GattDeviceServicesResult,Windows.Devices.Bluetooth,ContentType=WindowsRuntime]
  $null=[Windows.Devices.Bluetooth.GenericAttributeProfile.GattCharacteristicsResult,Windows.Devices.Bluetooth,ContentType=WindowsRuntime]
  $null=[Windows.Devices.Bluetooth.GenericAttributeProfile.GattReadResult,Windows.Devices.Bluetooth,ContentType=WindowsRuntime]
  $null=[Windows.Devices.Enumeration.DeviceInformation,Windows.Devices.Enumeration,ContentType=WindowsRuntime]
  $null=[Windows.Devices.Enumeration.DeviceInformationCollection,Windows.Devices.Enumeration,ContentType=WindowsRuntime]
  $null=[Windows.Storage.Streams.DataReader,Windows.Storage.Streams,ContentType=WindowsRuntime]
  $at=([System.WindowsRuntimeSystemExtensions].GetMethods()|Where-Object{$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'})[0]
  function Aw($op,$t){$q=$at.MakeGenericMethod($t).Invoke($null,@($op));[void]$q.Wait(8000);$q.Result}
  $sel=[Windows.Devices.Bluetooth.BluetoothLEDevice]::GetDeviceSelectorFromPairingState($true)
  $col=Aw ([Windows.Devices.Enumeration.DeviceInformation]::FindAllAsync($sel)) ([Windows.Devices.Enumeration.DeviceInformationCollection])
  'diag: ble paired devices '+@($col).Count
  foreach($di in $col){
    try{
      $dv=Aw ([Windows.Devices.Bluetooth.BluetoothLEDevice]::FromIdAsync($di.Id)) ([Windows.Devices.Bluetooth.BluetoothLEDevice])
      if(-not $dv){continue}
      if([string]$dv.ConnectionStatus -eq 'Connected'){
        $lv=-1
        $sv=Aw ($dv.GetGattServicesForUuidAsync([guid]'0000180f-0000-1000-8000-00805f9b34fb')) ([Windows.Devices.Bluetooth.GenericAttributeProfile.GattDeviceServicesResult])
        if($sv -and $sv.Services.Count -gt 0){
          $ch=Aw ($sv.Services[0].GetCharacteristicsForUuidAsync([guid]'00002a19-0000-1000-8000-00805f9b34fb')) ([Windows.Devices.Bluetooth.GenericAttributeProfile.GattCharacteristicsResult])
          if($ch -and $ch.Characteristics.Count -gt 0){
            $rr=Aw ($ch.Characteristics[0].ReadValueAsync()) ([Windows.Devices.Bluetooth.GenericAttributeProfile.GattReadResult])
            if($rr -and [string]$rr.Status -eq 'Success'){ $lv=[int][Windows.Storage.Streams.DataReader]::FromBuffer($rr.Value).ReadByte() }
          }
        }
        if($dv.Name){ $dv.Name+'|'+$lv }
      }
      $dv.Dispose()
    }catch{ 'diag: ble error; '+$_.Exception.Message }
  }
}catch{ 'diag: ble error; '+$_.Exception.Message }
try{
  $ad=@()
  $ad+=(Join-Path 'DATADIRX' 'platform-tools\adb.exe')
  $gc=Get-Command adb.exe -ErrorAction SilentlyContinue; if($gc){ $ad+=$gc.Source }
  $ad+=(Join-Path 'APPDIRX' 'platform-tools\adb.exe'); $ad+=(Join-Path 'APPDIRX' 'adb\adb.exe')
  $ad+=(Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe'); $ad+=(Join-Path $env:USERPROFILE 'platform-tools\adb.exe')
  $adb=$null; foreach($x in $ad){ if($x -and (Test-Path $x)){ $adb=$x; break } }
  'diag: adb '+$(if($adb){$adb}else{'not found'})
  if($adb){
    $own=$adb.StartsWith('DATADIRX',[StringComparison]::OrdinalIgnoreCase)
    [void](& $adb start-server 2>&1)
    $dl=@(& $adb devices 2>&1)
    'diag: adb devices: '+((@($dl | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })) -join ' / ')
    foreach($ln in $dl){
      $q=([string]$ln) -split '\s+'
      if($q.Count -ge 2 -and $q[1] -eq 'device'){
        $sr=$q[0]
        $mdl=([string](& $adb -s $sr shell getprop ro.product.model 2>&1)).Trim()
        $bn=([string](& $adb -s $sr shell settings get secure bluetooth_name 2>&1)).Trim()
        if(-not $bn -or $bn -eq 'null'){ $bn=([string](& $adb -s $sr shell settings get global device_name 2>&1)).Trim() }
        if($bn -and $bn -ne 'null' -and $bn -notmatch 'rror|xception|not found'){ $mdl=$bn }
        $dm=(@(& $adb -s $sr shell dumpsys battery 2>&1) -join ' ')
        if($dm -match 'level:\s*(\d+)'){ if(-not $mdl){ $mdl=$sr }; $mdl+'|'+$Matches[1] }
      } elseif($q.Count -ge 2 -and ($q[1] -eq 'unauthorized' -or $q[1] -eq 'offline')){ 'diag: adb '+$q[0]+' is '+$q[1]+': unlock the phone and allow USB debugging'; 'Android phone (allow USB debugging)|-1' }
    }
    if($own){ [void](& $adb kill-server 2>&1) }
  }
}catch{ 'diag: adb error; '+$_.Exception.Message }
try{
  foreach($w in @(Get-PnpDevice -Class WPD -PresentOnly)){ 'diag: wpd '+$w.FriendlyName+'; status='+$w.Status; if($w.FriendlyName -and $w.Status -eq 'OK'){ $w.FriendlyName+'|-1' } }
}catch{}
try{
  $ul=@($all | Where-Object { $_.InstanceId -like 'USB\VID_*' -and $_.InstanceId -notlike '*&MI_*' } | Select-Object -First 60)
  foreach($u in $ul){ 'diag: usb '+$u.Class+'; '+$u.FriendlyName+'; '+$u.InstanceId }
  $hl=@($all | Where-Object { ($_.Class -in @('HIDClass','Mouse','Keyboard','Bluetooth','Headset','Media')) -and ($_.InstanceId -match '^(USB|HID|BTH)') } | Select-Object -First 80)
  foreach($h in $hl){ 'diag: dev '+$h.Class+'; '+$h.FriendlyName+'; '+$h.InstanceId }
}catch{}";
            script = script.Replace("APPDIRX", AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\').Replace("'", "''"));
            script = script.Replace("DATADIRX", dataDir.TrimEnd('\\').Replace("'", "''"));
            string enc = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + enc);
            psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.RedirectStandardOutput = true; psi.StandardOutputEncoding = Encoding.UTF8; psi.RedirectStandardError = true;
            using (Process pr = Process.Start(psi))
            {
                StringBuilder sb = new StringBuilder(); StringBuilder se = new StringBuilder();
                lock (batLock) { batPsN = names; batPsV = vals; }   // DevJsonAll reads these (under batLock) while the scan streams its lines
                pr.OutputDataReceived += delegate(object so, DataReceivedEventArgs ev) { if (ev.Data != null) { lock (sb) { sb.Append(ev.Data).Append('\n'); } lock (batLock) { MergeDevLine(ev.Data, names, vals); } } };
                pr.ErrorDataReceived += delegate(object so, DataReceivedEventArgs ev) { if (ev.Data != null) { lock (se) { if (se.Length < 8000) se.Append(ev.Data).Append('\n'); } } };
                pr.BeginOutputReadLine(); pr.BeginErrorReadLine();
                if (!pr.WaitForExit(170000))
                {
                    try { pr.Kill(); } catch (Exception) { }
                    string pOut; lock (sb) { pOut = sb.ToString(); }
                    try { File.WriteAllText(Path.Combine(dataDir, "battery_scan.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n" + pOut + "\ndiag: SCAN TIMED OUT after 170 s (partial output above)\n"); } catch (Exception) { }
                }
                else
                {
                    pr.WaitForExit(5000);   // lets the asynchronous output reader finish; bounded, because an adb daemon started by the script may keep the pipes open
                    ok = true;
                    string outp; lock (sb) { outp = sb.ToString(); }
                    string xd;
                    lock (batLock) { foreach (string raw in outp.Split('\n')) MergeDevLine(raw, names, vals); xd = AddXInputBattery(names, vals); }
                    xd += HidProbe();
                    string errs; lock (se) { errs = se.ToString(); }
                    try { File.WriteAllText(Path.Combine(dataDir, "battery_scan.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n" + (outp.Trim().Length == 0 ? "(nothing found)\n" : outp) + xd + (errs.Trim().Length == 0 ? "" : "\n--- PowerShell errors ---\n" + errs)); } catch (Exception) { }
                }
            }
        }
        catch (Exception) { }
        lock (batLock)
        {
            if (ok)
            {
                batDevJson = DevJson(names, vals, null, null);
                batLastN = new List<string>(names); batLastV = new List<int>(vals);
            }
            batPsN = null; batPsV = null;   // a finished scan lives on in batLast*, a failed one does not wipe the previous list
            batDevMs = sysClock.ElapsedMilliseconds; batBusy = false;
        }
    }

    // ---- YD Release: now playing (Windows media session). One hidden PowerShell loop, started on the first request and stopped after 30 s without requests. ----
    object medLock = new object();
    string medJson = "{\"ok\":false}";
    string medArt = "";
    long medAskMs = 0;
    Thread medThread = null;

    void MediaEnsure()
    {
        lock (medLock)
        {
            medAskMs = sysClock.ElapsedMilliseconds;
            if (medThread != null && medThread.IsAlive) return;
            medThread = new Thread(MediaLoop); medThread.IsBackground = true; medThread.Start();
        }
    }

    void MediaLoop()
    {
        Process pr = null;
        try
        {
            string script = @"[Console]::OutputEncoding=[System.Text.Encoding]::UTF8
$ErrorActionPreference='SilentlyContinue'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null=[Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager,Windows.Media.Control,ContentType=WindowsRuntime]
$null=[Windows.Storage.Streams.DataReader,Windows.Storage.Streams,ContentType=WindowsRuntime]
$null=[Windows.Storage.Streams.IRandomAccessStreamWithContentType,Windows.Storage.Streams,ContentType=WindowsRuntime]
$null=[Windows.Storage.Streams.IInputStream,Windows.Storage.Streams,ContentType=WindowsRuntime]
$null=[Windows.Storage.Streams.IRandomAccessStream,Windows.Storage.Streams,ContentType=WindowsRuntime]
$vl=Join-Path $env:TEMP 'yd-media-vol.log'
function Lg($m){ try{ Add-Content $vl ((Get-Date -Format 'HH:mm:ss.fff')+'  '+[string]$m) }catch{} }
try{ if((Test-Path $vl) -and ((Get-Item $vl).Length -gt 200000)){ Remove-Item $vl -Force } }catch{}
Lg ('media script started; PS '+$PSVersionTable.PSVersion+'; apartment '+[Threading.Thread]::CurrentThread.GetApartmentState()+'; OS '+[Environment]::OSVersion.Version)
$hasApp=$false
try{ Add-Type -TypeDefinition 'using System;using System.Diagnostics;using System.Runtime.InteropServices;
[Guid(""D666063F-1587-4E43-81F1-B948E807363F""),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice2{int Activate(ref Guid id,int ctx,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object o);}
[Guid(""A95664D2-9614-4F35-A746-DE8DB63617E6""),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator2{int a();int GetDefaultAudioEndpoint(int flow,int role,out IMMDevice2 d);}
[ComImport,Guid(""BCDE0395-E52F-467C-8E3D-C4579291692E"")]class MMDevEnumCom2{}
[Guid(""77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F""),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IASM2{int a();int b();int GetSessionEnumerator(out IASE e);}
[Guid(""E2F5BB11-0570-40CA-ACDD-3AA01277DEE8""),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IASE{int GetCount(out int n);int GetSession(int i,out IASC2 s);}
[Guid(""BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D""),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IASC2{int GetState(out int st);int b();int c();int d();int e();int f();int g();int h();int i();int j();int k();int GetProcessId(out uint pid);}
[Guid(""87CE5498-68D6-44E5-9215-6DA47EF883D8""),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISAV{int SetMasterVolume(float l,ref Guid g);int GetMasterVolume(out float l);int SetMute([MarshalAs(UnmanagedType.Bool)]bool m,ref Guid g);int GetMute([MarshalAs(UnmanagedType.Bool)]out bool m);}
[Guid(""C02216F6-8C67-4B5B-9D00-D008E73E0064""),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAMI{int GetPeakValue(out float p);}
public class YDApp{
 static IASM2 M(){IMMDeviceEnumerator2 en=(IMMDeviceEnumerator2)(new MMDevEnumCom2());IMMDevice2 d;Marshal.ThrowExceptionForHR(en.GetDefaultAudioEndpoint(0,1,out d));Guid g=typeof(IASM2).GUID;object o;Marshal.ThrowExceptionForHR(d.Activate(ref g,23,IntPtr.Zero,out o));return (IASM2)o;}
 static string Tok(string app){if(app==null)return """";int i=app.IndexOf(""!"");if(i>=0&&i<app.Length-1)app=app.Substring(i+1);if(app.EndsWith("".exe"",StringComparison.OrdinalIgnoreCase))app=app.Substring(0,app.Length-4);return app.ToLowerInvariant().Replace("" "","""").Replace(""_"","""").Replace(""-"","""");}
 static string PN(uint pid){if(pid==0)return """";try{return Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant();}catch(Exception){return """";}}
 static bool Is(string n,string app,string tok){string nn=n.Replace("" "","""").Replace(""_"","""").Replace(""-"","""");if(nn.Length<3)return false;if(tok==nn)return true;string a=(app==null?"""":app.ToLowerInvariant().Replace("" "","""").Replace(""_"","""").Replace(""-"",""""));if(nn.Length>=5&&a.IndexOf(nn)>=0)return true;return tok.Length>=4&&nn.IndexOf(tok)>=0;}
 class S{public ISAV v;public string n;public float pk;}
 static System.Collections.Generic.List<S> Find(string app){
  var res=new System.Collections.Generic.List<S>();var act=new System.Collections.Generic.List<S>();
  string tok=Tok(app);int me=Process.GetCurrentProcess().Id;
  IASM2 m=M();IASE en;Marshal.ThrowExceptionForHR(m.GetSessionEnumerator(out en));int n;en.GetCount(out n);
  for(int i=0;i<n;i++){try{IASC2 s;if(en.GetSession(i,out s)!=0)continue;uint pid;s.GetProcessId(out pid);if(pid==0||pid==(uint)me)continue;
   int st;s.GetState(out st);if(st==2)continue;string pn=PN(pid);if(pn.Length==0)continue;
   S x=new S();x.v=(ISAV)s;x.n=pn;x.pk=0;
   if(Is(pn,app,tok)){res.Add(x);continue;}
   if(st==1){float p=0;try{((IAMI)s).GetPeakValue(out p);}catch(Exception){p=0;}x.pk=p;act.Add(x);}}catch(Exception){}}
  if(res.Count>0)return res;
  var tot=new System.Collections.Generic.Dictionary<string,float>();
  foreach(S y in act){float c;tot.TryGetValue(y.n,out c);tot[y.n]=c+y.pk;}
  if(tot.Count==0)return res;
  string best="""";float bv=-1;bool tie=false;
  foreach(var kv in tot){if(kv.Value>bv){bv=kv.Value;best=kv.Key;tie=false;}else if(kv.Value==bv){tie=true;}}
  if(tot.Count>1&&(tie||bv<=0))return res;
  foreach(S z in act){if(z.n==best)res.Add(z);}
  return res;}
 public static int Do(string app,int vol,int mute){
  int c=0;Guid gg=Guid.Empty;
  foreach(S x in Find(app)){try{ISAV v=x.v;
   if(vol>=0){v.SetMasterVolume(vol/100f,ref gg);if(mute<0)v.SetMute(false,ref gg);}
   if(mute==2){bool cur;v.GetMute(out cur);v.SetMute(!cur,ref gg);}else if(mute==0||mute==1){v.SetMute(mute==1,ref gg);}
   c++;}catch(Exception){}}
  return c;}

 public static string Dump(string app){
  try{
   string tok=Tok(app);
   IASM2 m=M();IASE en;Marshal.ThrowExceptionForHR(m.GetSessionEnumerator(out en));int n;en.GetCount(out n);
   string r=""sessions=""+n;
   for(int i=0;i<n;i++){IASC2 s;if(en.GetSession(i,out s)!=0)continue;uint pid;s.GetProcessId(out pid);int st;s.GetState(out st);
    float l=-1;float pk=-1;bool mu=false;
    try{ISAV v=(ISAV)s;v.GetMasterVolume(out l);v.GetMute(out mu);}catch(Exception){}
    try{((IAMI)s).GetPeakValue(out pk);}catch(Exception){}
    string pn=PN(pid);
    r+="" [""+pid+"":""+pn+"":st""+st+"":v""+(int)Math.Round(l*100)+(mu?""M"":"""")+"":pk""+(int)Math.Round(pk*100)+(Is(pn,app,tok)?"":MATCH"":"""")+""]"";}
   return r;
  }catch(Exception e){return ""dump error: ""+e.Message;}}
 public static string Info(string app){
  var f=Find(app);if(f.Count==0)return """";
  int best=-1;string nm="""";bool mu=false;
  foreach(S x in f){try{float l;bool m2;x.v.GetMasterVolume(out l);x.v.GetMute(out m2);int r=(int)Math.Round(l*100);if(r>best){best=r;mu=m2;}if(nm.IndexOf(x.n)<0){nm+=(nm.Length>0?"","":"""")+x.n;}}catch(Exception){}}
  if(best<0)return """";
  return best.ToString()+""|""+(mu?""1"":""0"")+""|""+nm;}
}'; $hasApp=$true }catch{ Lg ('YDApp compile error: '+$_.Exception.Message) }
if($hasApp -and -not ('YDApp' -as [type])){ $hasApp=$false; Lg 'YDApp type is missing after Add-Type' }
Lg ('YDApp ready: '+$hasApp)
$dgT=[DateTime]::UtcNow;$dgLogT=[DateTime]::UtcNow.AddSeconds(-60);$dgTxt=''
$at=([System.WindowsRuntimeSystemExtensions].GetMethods()|Where-Object{$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'})[0]
function Aw($op,$t){$k=$at.MakeGenericMethod($t).Invoke($null,@($op));[void]$k.Wait(4000);$k.Result}
$mgr=Aw ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager]::RequestAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager])
$cf=Join-Path $env:TEMP 'yd-media-cmd.txt'
Remove-Item $cf -Force
$fast=[DateTime]::UtcNow
$pv=-1;$pvT=[DateTime]::UtcNow
$last='';$n=0;$an=0;$img='';$tries=9;$i=0
while($true){
 if($i % 12 -eq 0 -and -not (Get-Process -Id PARENTPID)){break}
 $s=$null; try{$s=$mgr.GetCurrentSession()}catch{}
 if(Test-Path $cf){
  $lines=@(); $c2=$cf+'.run'
  try{ Move-Item $cf $c2 -Force; $lines=@(Get-Content $c2); Remove-Item $c2 -Force }catch{}
  foreach($ln in $lines){ $q=([string]$ln).Split('|'); try{
   if($q[0] -eq 'vol'){ $dn=0; $aid=''; if($s){ $aid=[string]$s.SourceAppUserModelId }
    if($hasApp -and $s){ try{ $dn=[YDApp]::Do($aid,[int]$q[1],-1) }catch{ Lg ('vol: app volume error: '+$_.Exception.Message) } }
    $rb=''; if($dn -gt 0){ try{ $rb=[YDApp]::Info($aid) }catch{} }
    Lg ('vol cmd '+$q[1]+' app='+$aid+' hasApp='+$hasApp+' session='+[bool]$s+' set='+$dn+' readback(vol|mute|names)='+$rb)
    if($dn -eq 0){ try{ if($hasApp){ Lg ('vol: no audio session found for the app. '+[YDApp]::Dump($aid)) } }catch{}; $pv=[int]$q[1]; $pvT=[DateTime]::UtcNow.AddSeconds(20) } else { $pv=-1 } }
   elseif($q[0] -eq 'mute'){ $dn=0; $aid=''; if($s){ $aid=[string]$s.SourceAppUserModelId }
    if($hasApp -and $s){ try{ $dn=[YDApp]::Do($aid,-1,[int]$q[1]) }catch{ Lg ('mute: app volume error: '+$_.Exception.Message) } }
    Lg ('mute cmd '+$q[1]+' app='+$aid+' set='+$dn) }
   elseif($q[0] -eq 'fast'){ $fast=[DateTime]::UtcNow.AddSeconds(3) }
   elseif($q[0] -eq 'seek' -and $s){ [void](Aw ($s.TryChangePlaybackPositionAsync([long]([double]$q[1]*10000000))) ([bool])) }
  }catch{} }
 }
 if($pv -ge 0){ if([DateTime]::UtcNow -gt $pvT){ Lg 'vol: the pending value expired (no session in 20 s)'; $pv=-1 } elseif($hasApp -and $s){ try{ if([YDApp]::Do([string]$s.SourceAppUserModelId,$pv,-1) -gt 0){ $pv=-1 } }catch{} } }
 if(($i % 2 -eq 0) -or ([DateTime]::UtcNow -lt $fast)){
  $o=@{ok=$false}
  if($s){ try{
   $p=Aw ($s.TryGetMediaPropertiesAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties])
   $b=$s.GetPlaybackInfo();$tl=$s.GetTimelineProperties()
   $ps=[double]$tl.Position.TotalSeconds; $ln2=[double]($tl.EndTime-$tl.StartTime).TotalSeconds
   try{ if([int]$b.PlaybackStatus -eq 4 -and $tl.LastUpdatedTime.Year -gt 2000){ $dl=([DateTimeOffset]::UtcNow-$tl.LastUpdatedTime).TotalSeconds; $rt=1.0; if($b.PlaybackRate){ $rt=[double]$b.PlaybackRate }; if($dl -gt 0 -and $dl -lt 43200){ $ps+=$dl*$rt } } }catch{}
   if($ln2 -gt 0 -and $ps -gt $ln2){ $ps=$ln2 }
   $key=[string]$p.Title+'|'+[string]$p.Artist
   if($key -ne $last){$last=$key;$n++;$img='';$tries=0;$an++;[Console]::Out.WriteLine('I:')}
   if($img -eq '' -and $tries -lt 60 -and ($tries -lt 6 -or $i % 8 -eq 0)){ $tries++
    try{ if($p.Thumbnail){ $st=Aw ($p.Thumbnail.OpenReadAsync()) ([Windows.Storage.Streams.IRandomAccessStreamWithContentType])
     if($st -and $st.Size -lt 8000000){ $by=$null
      try{ $ns=[System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($st); $ms=New-Object System.IO.MemoryStream; $ns.CopyTo($ms); $by=$ms.ToArray() }catch{}
      if(-not $by -or $by.Length -eq 0){ $rd=[Windows.Storage.Streams.DataReader]::new($st); [void](Aw ($rd.LoadAsync([uint32]$st.Size)) ([uint32])); $by=New-Object byte[] ([int]$st.Size); $rd.ReadBytes($by) }
      $ct='image/jpeg'; if($by.Length -gt 12){ if($by[0] -eq 0x89 -and $by[1] -eq 0x50){$ct='image/png'} elseif($by[0] -eq 0x47 -and $by[1] -eq 0x49){$ct='image/gif'} elseif($by[0] -eq 0x52 -and $by[1] -eq 0x49 -and $by[8] -eq 0x57){$ct='image/webp'} elseif($by[0] -eq 0x42 -and $by[1] -eq 0x4D){$ct='image/bmp'} }
      if($by -and $by.Length -gt 0){ $img='data:'+$ct+';base64,'+[Convert]::ToBase64String($by); $an++; [Console]::Out.WriteLine('I:'+$img) } } } else{ if($tries -le 1){ try{ Add-Content (Join-Path $env:TEMP 'yd-media-art.log') ('no thumbnail from the player: '+$key+' / '+[string]$s.SourceAppUserModelId) }catch{} } } }catch{ try{ Add-Content (Join-Path $env:TEMP 'yd-media-art.log') ([string]$_.Exception.Message) }catch{} }
   }
   $o=@{ok=$true;t=[string]$p.Title;a=[string]$p.Artist;al=[string]$p.AlbumTitle;st=[int]$b.PlaybackStatus;app=[string]$s.SourceAppUserModelId;pos=[int]$ps;len=[int]$ln2;n=$n;an=$an}
  }catch{} }
  $o.sc='none'
  if($hasApp -and $s){ try{ $rv=[YDApp]::Info([string]$s.SourceAppUserModelId); if($rv){ $pp=([string]$rv).Split('|'); $o.vol=[int]$pp[0]; $o.mute=[int]$pp[1]; $o.vp=[string]$pp[2]; $o.sc='app' } }catch{ Lg ('app volume read error: '+$_.Exception.Message) } }
  if($o.sc -eq 'none'){
   if([DateTime]::UtcNow -gt $dgT){ $dgT=[DateTime]::UtcNow.AddSeconds(5); $aid2=''; if($s){ $aid2=[string]$s.SourceAppUserModelId }
    $dgTxt='hasApp='+$hasApp+' session='+[bool]$s+' app='+$aid2; if($hasApp){ try{ $dgTxt+=' | '+[YDApp]::Dump($aid2) }catch{ $dgTxt+=' | dump error: '+$_.Exception.Message } }
    if([DateTime]::UtcNow -gt $dgLogT){ $dgLogT=[DateTime]::UtcNow.AddSeconds(30); Lg ('no volume session: '+$dgTxt) } }
   $o.dg=$dgTxt }
  [Console]::Out.WriteLine(($o|ConvertTo-Json -Compress));[Console]::Out.Flush()
 }
 $i++
 $sl=180; if([DateTime]::UtcNow -lt $fast){ $sl=80 }; Start-Sleep -Milliseconds $sl
}".Replace("PARENTPID", Process.GetCurrentProcess().Id.ToString());
            string enc = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            string psArgs = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + enc;
            if (psArgs.Length > 30000)   // Release 1.2 part 3: Windows allows 32767 characters in a command line; a longer script is run from a file
            {
                string psf = Path.Combine(Path.GetTempPath(), "yd-media-" + Process.GetCurrentProcess().Id.ToString() + ".ps1");
                File.WriteAllText(psf, script, new UTF8Encoding(true));
                psArgs = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + psf + "\"";
            }
            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", psArgs);
            psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.RedirectStandardOutput = true; psi.StandardOutputEncoding = Encoding.UTF8; psi.RedirectStandardError = true;
            Diag("media script: " + script.Length + " chars, " + (psArgs.IndexOf("-File") >= 0 ? "run from a file" : "run as a command") + ", command line " + psArgs.Length + " chars");
            pr = Process.Start(psi);
            Process medWdPr = pr;   // 1.3 part 16: watchdog - ReadLine() below blocks while PowerShell is silent, so the idle check there never ran; this thread stops a stuck script
            Thread medWd = new Thread(delegate()
            {
                while (true)
                {
                    Thread.Sleep(2000);
                    try
                    {
                        if (medWdPr.HasExited) break;
                        bool wdIdle; lock (medLock) { wdIdle = sysClock.ElapsedMilliseconds - medAskMs > 30000; }
                        if (wdIdle) { medWdPr.Kill(); break; }
                    }
                    catch (Exception) { break; }
                }
            });
            medWd.IsBackground = true; medWd.Start();
            int medErrN = 0;
            pr.ErrorDataReceived += delegate(object medSender, DataReceivedEventArgs medEv) { if (medEv.Data != null && medErrN < 30) { medErrN++; Diag("media script stderr: " + medEv.Data); } };
            pr.BeginErrorReadLine();
            string line;
            while ((line = pr.StandardOutput.ReadLine()) != null)
            {
                if (line.StartsWith("I:")) { lock (medLock) { medArt = line.Substring(2).Trim(); } }
                else if (line.Length > 1 && line[0] == '{') { lock (medLock) { medJson = line; } }
                bool idle; lock (medLock) { idle = sysClock.ElapsedMilliseconds - medAskMs > 30000; }
                if (idle) break;
            }
        }
        catch (Exception medEx) { Diag("media loop error: " + medEx.Message); }
        try { Diag("media loop ended" + (pr != null && pr.HasExited ? "; exit code " + pr.ExitCode : "")); } catch (Exception) { }
        try { if (pr != null && !pr.HasExited) pr.Kill(); } catch (Exception) { }
        try { string medPs1 = Path.Combine(Path.GetTempPath(), "yd-media-" + Process.GetCurrentProcess().Id.ToString() + ".ps1"); if (File.Exists(medPs1)) File.Delete(medPs1); } catch (Exception) { }   // 1.3 part 16: the long script file was never removed
        lock (medLock) { medThread = null; medJson = "{\"ok\":false}"; medArt = ""; }
    }

    string SysJson()
    {
        lock (sysLock)
        {
            long now = sysClock.ElapsedMilliseconds;
            if (now - sysLastMs < 900) return sysCache;
            sysLastMs = now;
            double cpu = 0, gpu = -1, ramPct = 0, ramUsed = 0, ramTotal = 0, diskPct = -1, diskUsed = 0, diskTotal = 0;
            string drive = "";
            try { cpu = SampleCpu(); } catch (Exception) { }
            try { gpu = SampleGpu(now); } catch (Exception) { gpu = -1; }
            try { SampleNet(now); } catch (Exception) { }
            try
            {
                Native.MEMORYSTATUSEX ms = new Native.MEMORYSTATUSEX();
                ms.dwLength = (uint)Marshal.SizeOf(typeof(Native.MEMORYSTATUSEX));
                if (Native.GlobalMemoryStatusEx(ref ms))
                {
                    ramPct = ms.dwMemoryLoad;
                    ramTotal = ms.ullTotalPhys / 1073741824.0;
                    ramUsed = (ms.ullTotalPhys - ms.ullAvailPhys) / 1073741824.0;
                }
            }
            catch (Exception) { }
            try
            {
                string root = Path.GetPathRoot(Environment.SystemDirectory);
                DriveInfo di = new DriveInfo(root);
                long total = di.TotalSize, free = di.AvailableFreeSpace;
                if (total > 0)
                {
                    diskTotal = total / 1073741824.0; diskUsed = (total - free) / 1073741824.0; diskPct = 100.0 * (total - free) / total;
                    drive = root.TrimEnd('\\').Replace("\"", "");
                }
            }
            catch (Exception) { }

            double procMb = 0, procPrivMb = 0;
            int cpus = Environment.ProcessorCount;
            try
            {
                Process p = Process.GetCurrentProcess();
                procMb = (double)p.WorkingSet64 / 1048576.0;
                procPrivMb = (double)p.PrivateMemorySize64 / 1048576.0;
            }
            catch (Exception) { }

            System.Globalization.CultureInfo ic = System.Globalization.CultureInfo.InvariantCulture;   // always a dot as the decimal separator
            sysCache = string.Format(ic,
                "{{\"ok\":true,\"cpu\":{0:0.0},\"ram\":{{\"pct\":{1:0.0},\"usedGb\":{2:0.0},\"totalGb\":{3:0.0}}},\"gpu\":{4:0.0},\"disk\":{{\"pct\":{5:0.0},\"usedGb\":{6:0.0},\"totalGb\":{7:0.0},\"drive\":\"{8}\"}},\"net\":{{\"down\":{9:0},\"up\":{10:0}}},\"ramTot\":{3:0.0},\"ramUsed\":{2:0.0},\"ramAvail\":{11:0.0},\"ramPct\":{1:0},\"diskName\":\"{8}\",\"diskTot\":{7:0.0},\"diskUsed\":{6:0.0},\"diskFree\":{12:0.0},\"diskPct\":{5:0},\"procMb\":{13:0.0},\"procPrivMb\":{14:0.0},\"cpus\":{15},\"x\":{16}}}",
                cpu, ramPct, ramUsed, ramTotal, gpu, diskPct, diskUsed, diskTotal, drive, netDown, netUp,
                Math.Max(0, ramTotal - ramUsed), Math.Max(0, diskTotal - diskUsed), procMb, procPrivMb, cpus, Sens.Json(now));
            return sysCache;
        }
    }
    double SampleCpu()
    {
        long idle, kern, user;
        if (!Native.GetSystemTimes(out idle, out kern, out user)) return cpuPct;
        if (cpuHave)
        {
            long dIdle = idle - cpuIdle0, dTotal = (kern - cpuKern0) + (user - cpuUser0);   // kernel time already includes idle time
            if (dTotal > 0) { cpuPct = 100.0 * (dTotal - dIdle) / dTotal; if (cpuPct < 0) cpuPct = 0; if (cpuPct > 100) cpuPct = 100; }
        }
        cpuIdle0 = idle; cpuKern0 = kern; cpuUser0 = user; cpuHave = true;
        return cpuPct;
    }
    void SampleNet(long now)
    {
        long rx = 0, tx = 0, rxAll = 0, txAll = 0; bool strict = false;
        foreach (System.Net.NetworkInformation.NetworkInterface ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
            if (ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Tunnel) continue;
            System.Net.NetworkInformation.IPv4InterfaceStatistics st;
            try { st = ni.GetIPv4Statistics(); } catch (Exception) { continue; }
            rxAll += st.BytesReceived; txAll += st.BytesSent;
            string d = ni.Description == null ? "" : ni.Description;
            // virtual adapters (VPN, Hyper-V, VMware, Bluetooth...) would count the same traffic twice
            if (d.IndexOf("virtual", StringComparison.OrdinalIgnoreCase) >= 0 || d.IndexOf("vmware", StringComparison.OrdinalIgnoreCase) >= 0 || d.IndexOf("hyper-v", StringComparison.OrdinalIgnoreCase) >= 0 ||
                d.IndexOf("pseudo", StringComparison.OrdinalIgnoreCase) >= 0 || d.IndexOf("bluetooth", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            strict = true; rx += st.BytesReceived; tx += st.BytesSent;
        }
        if (!strict) { rx = rxAll; tx = txAll; }
        if (netMs0 >= 0 && now > netMs0)
        {
            double sec = (now - netMs0) / 1000.0, dr = rx - netRx0, dt = tx - netTx0;
            netDown = dr < 0 ? 0 : dr / sec; netUp = dt < 0 ? 0 : dt / sec;
        }
        netRx0 = rx; netTx0 = tx; netMs0 = now;
    }
    // GPU load the way Task Manager gets it: the "GPU Engine" counters (Windows 10 1709+). Per engine the load of all processes is added up, the busiest 3D engine is shown.
    // -1 = not available (older Windows / the driver does not provide the counters); we then retry only every two minutes.
    double SampleGpu(long now)
    {
        if (now < gpuRetryMs) return -1;
        try
        {
            if (now - gpuListMs > 30000)
            {
                gpuListMs = now;
                if (!PerformanceCounterCategory.Exists("GPU Engine")) { gpuRetryMs = now + 120000; return -1; }
                string[] names = new PerformanceCounterCategory("GPU Engine").GetInstanceNames();
                Dictionary<string, bool> alive = new Dictionary<string, bool>();
                foreach (string n in names)
                {
                    if (n.IndexOf("engtype_3D", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    alive[n] = true;
                    if (!gpuCounters.ContainsKey(n))
                    {
                        PerformanceCounter pc = new PerformanceCounter("GPU Engine", "Utilization Percentage", n, true);
                        try { pc.NextValue(); } catch (Exception) { }   // the first reading is always 0: prime it
                        gpuCounters[n] = pc;
                    }
                }
                List<string> dead = new List<string>();
                foreach (string k in gpuCounters.Keys) if (!alive.ContainsKey(k)) dead.Add(k);
                foreach (string k in dead) { try { gpuCounters[k].Dispose(); } catch (Exception) { } gpuCounters.Remove(k); }
            }
            Dictionary<string, double> perEngine = new Dictionary<string, double>();
            List<string> bad = new List<string>();
            foreach (KeyValuePair<string, PerformanceCounter> kv in gpuCounters)
            {
                double v;
                try { v = kv.Value.NextValue(); } catch (Exception) { bad.Add(kv.Key); continue; }   // the process has just ended
                int li = kv.Key.IndexOf("luid_", StringComparison.OrdinalIgnoreCase);
                string eng = li >= 0 ? kv.Key.Substring(li) : kv.Key;
                double cur; perEngine.TryGetValue(eng, out cur);
                perEngine[eng] = cur + v;
            }
            foreach (string k in bad) { try { gpuCounters[k].Dispose(); } catch (Exception) { } gpuCounters.Remove(k); }
            double max = 0;
            foreach (double v in perEngine.Values) if (v > max) max = v;
            return max > 100 ? 100 : max;
        }
        catch (Exception) { gpuRetryMs = now + 120000; return -1; }
    }
    // 2.0 (stage 2.5): temperatures, clocks and video memory for the Computer tile, without admin rights and for every maker (the calls Task Manager uses).
    // ct / cf = processor C / MHz, gt / gf = graphics card C / MHz, vu / vt = video memory used / all, GB. What the PC does not tell is left out.
    static class Sens
    {
        [StructLayout(LayoutKind.Sequential)] struct Adapter { public uint H; public uint Lo; public int Hi; public uint Src; public int Present; }
        [StructLayout(LayoutKind.Sequential)] struct EnumArg { public uint N; public IntPtr P; }
        [StructLayout(LayoutKind.Sequential)] struct OpenArg { public uint Lo; public int Hi; public uint H; }
        [StructLayout(LayoutKind.Sequential)] struct InfoArg { public uint H; public int Type; public IntPtr P; public uint Size; }
        [DllImport("gdi32.dll")] static extern int D3DKMTEnumAdapters2(ref EnumArg a);
        [DllImport("gdi32.dll")] static extern int D3DKMTOpenAdapterFromLuid(ref OpenArg a);
        [DllImport("gdi32.dll")] static extern int D3DKMTQueryAdapterInfo(ref InfoArg a);
        [DllImport("gdi32.dll")] static extern int D3DKMTCloseAdapter(ref uint h);
        static long lastMs = -100000, setMs = -1000000; static string last = "{}";
        static uint lo; static int hi; static double vt;   // the card with the most own memory
        static PerformanceCounter vram, freq; static readonly List<PerformanceCounter> zones = new List<PerformanceCounter>();
        static float[] zone0; static bool[] zoneLive;

        static byte[] Ask(uint h, int type, int size)
        {
            byte[] b = new byte[size]; GCHandle g = GCHandle.Alloc(b, GCHandleType.Pinned);
            try { InfoArg q = new InfoArg(); q.H = h; q.Type = type; q.P = g.AddrOfPinnedObject(); q.Size = (uint)size; return D3DKMTQueryAdapterInfo(ref q) == 0 ? b : null; }
            finally { g.Free(); }
        }
        static PerformanceCounter Counter(string cat, string name, string inst)
        {
            try { PerformanceCounter c = new PerformanceCounter(cat, name, inst, true); c.NextValue(); return c; } catch (Exception) { return null; }
        }
        static void FindCard()
        {
            EnumArg e = new EnumArg(); vt = 0;
            if (D3DKMTEnumAdapters2(ref e) != 0 || e.N == 0) return;
            int sz = Marshal.SizeOf(typeof(Adapter)); e.P = Marshal.AllocHGlobal(sz * (int)e.N);
            try
            {
                if (D3DKMTEnumAdapters2(ref e) != 0) return;
                for (int i = 0; i < e.N; i++)
                {
                    Adapter a = (Adapter)Marshal.PtrToStructure(new IntPtr(e.P.ToInt64() + i * sz), typeof(Adapter));
                    byte[] m = Ask(a.H, 3, 24); D3DKMTCloseAdapter(ref a.H);   // KMTQAITYPE_GETSEGMENTSIZE: the own memory of the card comes first
                    double gb = m == null ? 0 : BitConverter.ToUInt64(m, 0) / 1073741824.0;
                    if (gb > vt) { vt = gb; lo = a.Lo; hi = a.Hi; }
                }
            }
            finally { Marshal.FreeHGlobal(e.P); }
        }
        static void Setup()
        {
            if (vram != null) { vram.Dispose(); vram = null; }
            FindCard();
            if (vt > 0) vram = Counter("GPU Adapter Memory", "Dedicated Usage", "luid_0x" + hi.ToString("X8") + "_0x" + lo.ToString("X8") + "_phys_0");
            if (freq == null) freq = Counter("Processor Information", "Actual Frequency", "_Total");
            if (zones.Count > 0) return;
            try
            {
                foreach (string n in new PerformanceCounterCategory("Thermal Zone Information").GetInstanceNames())
                { PerformanceCounter c = Counter("Thermal Zone Information", "High Precision Temperature", n); if (c != null) zones.Add(c); }
            }
            catch (Exception) { }
            zone0 = new float[zones.Count]; zoneLive = new bool[zones.Count];
        }
        static void Add(StringBuilder sb, string k, double v, string f)
        {
            sb.Append(sb.Length > 1 ? "," : "").Append('"').Append(k).Append("\":").Append(v.ToString(f, System.Globalization.CultureInfo.InvariantCulture));
        }
        public static string Json(long now)   // called under sysLock
        {
            if (now - lastMs < 2500) return last;
            lastMs = now;
            StringBuilder sb = new StringBuilder("{");
            try
            {
                if (now - setMs > 300000) { setMs = now; Setup(); }   // every 5 minutes: the driver may have been restarted, a card plugged in
                double t = 0;
                for (int i = 0; i < zones.Count; i++)
                {
                    float v = zones[i].NextValue(); if (zone0[i] == 0) zone0[i] = v;
                    if (v != zone0[i]) zoneLive[i] = true;   // some boards have a made-up zone that always says the same: shown only after it has moved
                    double c = v / 10.0 - 273.15; if (zoneLive[i] && c > 15 && c < 116 && c > t) t = c;
                }
                if (t > 0) Add(sb, "ct", t, "0");
                if (freq != null) { double f = freq.NextValue(); if (f > 100) Add(sb, "cf", f, "0"); }
                if (vram != null)
                {
                    double used = vram.NextValue() / 1073741824.0;
                    if (vt >= .9) { Add(sb, "vu", used, "0.0"); Add(sb, "vt", vt, "0.0"); }
                    OpenArg o = new OpenArg(); o.Lo = lo; o.Hi = hi;
                    if (used > 0 && D3DKMTOpenAdapterFromLuid(ref o) == 0)   // nothing in its memory = a laptop card is asleep: asking it would wake it up
                        try
                        {
                            byte[] p = Ask(o.H, 62, 64), n = Ask(o.H, 61, 56);   // ADAPTERPERFDATA (temperature in 0.1 C), NODEPERFDATA (Hz of the 3D engine)
                            if (p != null && BitConverter.ToUInt32(p, 56) > 0) Add(sb, "gt", BitConverter.ToUInt32(p, 56) / 10.0, "0");
                            if (n != null && BitConverter.ToUInt64(n, 8) > 0) Add(sb, "gf", BitConverter.ToUInt64(n, 8) / 1e6, "0");
                        }
                        finally { D3DKMTCloseAdapter(ref o.H); }
                }
            }
            catch (Exception) { setMs = now - 240000; }   // try again in a minute
            return last = sb.Append('}').ToString();
        }
    }
    // ---------------- Ollama bridge ----------------
    // The page talks to Ollama only through this local server (no CORS setup needed, nothing else on the machine can use it: every /__ call needs the X-YD header).
    // Only two Ollama calls are allowed: the list of installed models and one non-streaming chat request.
    static string OllamaBase()
    {
        string h = Environment.GetEnvironmentVariable("OLLAMA_HOST");
        if (string.IsNullOrEmpty(h)) return "http://127.0.0.1:11434";
        try
        {
            h = h.Trim();
            if (h.IndexOf("://", StringComparison.Ordinal) < 0) h = "http://" + h;
            Uri u;
            if (!Uri.TryCreate(h, UriKind.Absolute, out u)) return "http://127.0.0.1:11434";
            string host = (u.Host == "0.0.0.0" || u.Host == "::" || u.Host == "[::]") ? "127.0.0.1" : u.Host;
            int port = u.IsDefaultPort ? 11434 : u.Port;
            return u.Scheme + "://" + host + ":" + port;
        }
        catch (Exception) { return "http://127.0.0.1:11434"; }
    }
    void ProxyOllama(HttpListenerContext c, bool chat)
    {
        HttpListenerResponse r = c.Response;
        try
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(OllamaBase() + (chat ? "/api/chat" : "/api/tags"));
            req.Proxy = null; req.KeepAlive = false; req.ServicePoint.Expect100Continue = false;
            req.Timeout = chat ? 300000 : 4000; req.ReadWriteTimeout = chat ? 300000 : 4000;
            if (chat)
            {
                if (c.Request.HttpMethod != "POST") { SendText(r, 405, "post only"); return; }
                byte[] body = ReadBody(c.Request, 2097152);
                if (body == null || body.Length == 0) { SendText(r, 400, "bad"); return; }
                req.Method = "POST"; req.ContentType = "application/json"; req.ContentLength = body.Length;
                using (Stream rs = req.GetRequestStream()) rs.Write(body, 0, body.Length);
            }
            else req.Method = "GET";
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream st = resp.GetResponseStream())
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buf = new byte[8192]; int n;
                while ((n = st.Read(buf, 0, buf.Length)) > 0) ms.Write(buf, 0, n);
                Send(r, 200, "application/json; charset=utf-8", ms.ToArray());
            }
        }
        catch (WebException ex)
        {
            string detail = ex.Status == WebExceptionStatus.Timeout ? "ollama timeout (model too slow or still loading)" : "ollama unreachable";
            try
            {
                HttpWebResponse er = ex.Response as HttpWebResponse;
                if (er != null) using (StreamReader sr = new StreamReader(er.GetResponseStream(), Encoding.UTF8)) detail = sr.ReadToEnd();
            }
            catch (Exception) { }
            try { SendText(r, 502, detail); } catch (Exception) { }
        }
        catch (Exception ex2)
        {
            try { SendText(r, 502, ex2.Message); } catch (Exception) { }
        }
    }
    // ---------------- Cloud AI bridge (4.10) ----------------
    // The page never sees an API key: keys live in %LOCALAPPDATA%\YamatoDesktop\ai_keys.dat, encrypted with Windows DPAPI (this Windows user only).
    // /__ai/keys = which providers have a key (true/false), /__ai/key = save or delete one, /__ai/call = forward ONE request to the provider's fixed address and add the key header.
    // Only the "custom" provider may use an address typed by the user (for LM Studio, a company gateway, etc.); every other provider goes to its own official host.
    readonly object aiKeyLock = new object();
    Dictionary<string, string> aiKeys;
    static string AiKind(string p)
    {
        switch (p)
        {
            case "openai": case "openrouter": case "groq": case "custom": return "openai";
            case "anthropic": return "anthropic";
            case "gemini": return "gemini";
        }
        return null;
    }
    static string AiBase(string p, string custom)
    {
        switch (p)
        {
            case "openai": return "https://api.openai.com/v1";
            case "openrouter": return "https://openrouter.ai/api/v1";
            case "groq": return "https://api.groq.com/openai/v1";
            case "anthropic": return "https://api.anthropic.com";
            case "gemini": return "https://generativelanguage.googleapis.com";
            case "custom":
                try
                {
                    Uri u;
                    if (string.IsNullOrEmpty(custom) || !Uri.TryCreate(custom.Trim(), UriKind.Absolute, out u)) return null;
                    if (u.Scheme != "http" && u.Scheme != "https") return null;
                    // YD Release 1: plain http only for this computer (LM Studio, Ollama...); every remote server must use https, otherwise the API key would travel unencrypted
                    if (u.Scheme == "http" && !u.IsLoopback) return null;
                    if (!string.IsNullOrEmpty(u.UserInfo)) return null;
                    return u.GetLeftPart(UriPartial.Path).TrimEnd('/');
                }
                catch (Exception) { return null; }
        }
        return null;
    }
    string AiKeyFile() { return Path.Combine(dataDir, "ai_keys.dat"); }
    void AiKeysLoad()   // call under aiKeyLock
    {
        if (aiKeys != null) return;
        aiKeys = new Dictionary<string, string>();
        try
        {
            string f = AiKeyFile();
            if (!File.Exists(f)) return;
            byte[] raw = System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(f), null, System.Security.Cryptography.DataProtectionScope.CurrentUser);
            foreach (string line in Encoding.UTF8.GetString(raw).Split('\n'))
            {
                int i = line.IndexOf('=');
                if (i <= 0) continue;
                string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                if (k.Length > 0 && v.Length > 0) aiKeys[k] = v;
            }
        }
        catch (Exception) { }   // unreadable (another Windows user / damaged): start empty, the user simply enters the key again
    }
    bool AiKeysSave()   // call under aiKeyLock
    {
        try
        {
            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, string> kv in aiKeys) sb.Append(kv.Key).Append('=').Append(kv.Value).Append('\n');
            byte[] enc = System.Security.Cryptography.ProtectedData.Protect(Encoding.UTF8.GetBytes(sb.ToString()), null, System.Security.Cryptography.DataProtectionScope.CurrentUser);
            string f = AiKeyFile(), tmp = f + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(f));
            File.WriteAllBytes(tmp, enc);
            if (File.Exists(f)) File.Delete(f);
            File.Move(tmp, f);
            return true;
        }
        catch (Exception) { return false; }
    }
    static string AiJsonErr(string msg)
    {
        return "{\"error\":{\"message\":\"" + msg.Replace("\\", "\\\\").Replace("\"", "'").Replace("\r", " ").Replace("\n", " ") + "\"}}";
    }
    void HandleAi(HttpListenerContext c, string path)
    {
        HttpListenerResponse r = c.Response;
        bool post = c.Request.HttpMethod == "POST";
        try
        {
            if (path == "/__ai/keys")
            {
                StringBuilder sb = new StringBuilder("{");
                string[] ids = new string[] { "openai", "anthropic", "gemini", "openrouter", "groq", "custom" };
                lock (aiKeyLock)
                {
                    AiKeysLoad();
                    for (int i = 0; i < ids.Length; i++) { if (i > 0) sb.Append(','); sb.Append('"').Append(ids[i]).Append("\":").Append(aiKeys.ContainsKey(ids[i]) ? "true" : "false"); }
                }
                sb.Append('}');
                Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(sb.ToString()));
                return;
            }
            string p = (c.Request.QueryString["p"] ?? "").ToLowerInvariant();
            string kind = AiKind(p);
            if (kind == null) { SendText(r, 400, "bad provider"); return; }
            if (path == "/__ai/key")
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                byte[] kb = ReadBody(c.Request, 2048);
                if (kb == null) { SendText(r, 400, "too long"); return; }
                StringBuilder clean = new StringBuilder();
                foreach (char ch in Encoding.UTF8.GetString(kb)) if (ch > 32 && ch < 127) clean.Append(ch);   // no spaces / control characters: the key goes into an HTTP header
                string key = clean.ToString();
                if (key.Length > 400) { SendText(r, 400, "too long"); return; }
                bool ok;
                lock (aiKeyLock)
                {
                    AiKeysLoad();
                    if (key.Length == 0) aiKeys.Remove(p); else aiKeys[p] = key;
                    ok = AiKeysSave();
                }
                SendText(r, ok ? 200 : 500, ok ? "ok" : "could not save the key");
                return;
            }
            if (path != "/__ai/call") { SendText(r, 404, "no"); return; }
            if (!post) { SendText(r, 405, "post only"); return; }
            string baseUrl = AiBase(p, c.Request.QueryString["base"]);
            if (baseUrl == null) { Send(r, 400, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(AiJsonErr("bad server address"))); return; }
            string up = c.Request.QueryString["u"] ?? "";
            if (!up.StartsWith("/") || up.StartsWith("//") || up.IndexOf("://", StringComparison.Ordinal) >= 0 || up.IndexOf("..", StringComparison.Ordinal) >= 0 || up.IndexOf('\\') >= 0 || up.IndexOf('@') >= 0 || up.IndexOf('\r') >= 0 || up.IndexOf('\n') >= 0)
            { SendText(r, 400, "bad path"); return; }
            bool isGet = c.Request.QueryString["m"] == "GET";
            string apiKey = null;
            lock (aiKeyLock) { AiKeysLoad(); aiKeys.TryGetValue(p, out apiKey); }
            if (apiKey == null && p != "custom") { Send(r, 401, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(AiJsonErr("no API key saved for this provider"))); return; }
            byte[] body = isGet ? null : ReadBody(c.Request, 4194304);
            if (!isGet && (body == null || body.Length == 0)) { SendText(r, 400, "bad"); return; }
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 768 | 192); } catch (Exception) { }
            Uri target = new Uri(baseUrl + up);
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(target);
            req.KeepAlive = false; req.ServicePoint.Expect100Continue = false; req.UserAgent = "YamatoDesktop";
            req.Timeout = isGet ? 20000 : 180000; req.ReadWriteTimeout = isGet ? 20000 : 180000;
            if (target.IsLoopback) req.Proxy = null;
            if (kind == "anthropic") { req.Headers["x-api-key"] = apiKey; req.Headers["anthropic-version"] = "2023-06-01"; }
            else if (kind == "gemini") req.Headers["x-goog-api-key"] = apiKey;
            else
            {
                if (!string.IsNullOrEmpty(apiKey)) req.Headers["Authorization"] = "Bearer " + apiKey;
                if (p == "openrouter") req.Headers["X-Title"] = "Yamato Desktop";
            }
            if (isGet) req.Method = "GET";
            else
            {
                req.Method = "POST"; req.ContentType = "application/json"; req.ContentLength = body.Length;
                using (Stream rs = req.GetRequestStream()) rs.Write(body, 0, body.Length);
            }
            HttpWebResponse resp;
            try { resp = (HttpWebResponse)req.GetResponse(); }
            catch (WebException ex)
            {
                resp = ex.Response as HttpWebResponse;
                if (resp == null)
                {
                    string d = ex.Status == WebExceptionStatus.Timeout ? "timeout: the server did not answer in time" : "cannot reach the server (" + ex.Status + ")";
                    Send(r, 502, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(AiJsonErr(d)));
                    return;
                }
            }
            using (resp)
            using (Stream st = resp.GetResponseStream())
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buf = new byte[8192]; int n;
                while ((n = st.Read(buf, 0, buf.Length)) > 0) ms.Write(buf, 0, n);
                int code = (int)resp.StatusCode;
                Send(r, code, "application/json; charset=utf-8", ms.ToArray());
            }
        }
        catch (Exception ex2)
        {
            try { Send(r, 502, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(AiJsonErr(ex2.Message))); } catch (Exception) { }
        }
    }
    static byte[] ReadBody(HttpListenerRequest req, int max)
    {
        using (MemoryStream ms = new MemoryStream())
        {
            byte[] buf = new byte[8192]; int n; Stream st = req.InputStream;
            while ((n = st.Read(buf, 0, buf.Length)) > 0) { ms.Write(buf, 0, n); if (ms.Length > max) return null; }
            return ms.ToArray();
        }
    }
    // closes leftovers of OUR browser profiles only (e.g. after a crash), never the user's normal browser.
    // exact = false: every profile whose folder starts with `dir` (profile, profile_m1, ...); exact = true: only this one folder
    void KillStaleBrowser(string dir, bool exact)
    {
        try
        {
            using (ManagementObjectSearcher q = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='msedge.exe' OR Name='chrome.exe'"))
            {
                foreach (ManagementObject o in q.Get())
                {
                    string cl = o["CommandLine"] as string;
                    if (cl != null && CmdUsesProfile(cl, dir, exact))
                    {
                        try { Process.GetProcessById(Convert.ToInt32(o["ProcessId"])).Kill(); } catch (Exception) { }
                    }
                }
            }
            Thread.Sleep(400);
        }
        catch (Exception) { }
    }
    static bool CmdUsesProfile(string cl, string dir, bool exact)
    {
        int from = 0;
        while (true)
        {
            int i = cl.IndexOf(dir, from, StringComparison.OrdinalIgnoreCase);
            if (i < 0) return false;
            if (!exact) return true;
            int e = i + dir.Length;
            if (e >= cl.Length || cl[e] == '"' || cl[e] == ' ') return true;   // "...\profile" must not match "...\profile_m1"
            from = i + 1;
        }
    }

    // ---------------- watchdog / system events ----------------
    void OnWatchTick(object sender, EventArgs e)
    {
        if (exiting) return;
        try { WatchOnce(); } catch (Exception) { }   // 3.73: one bad tick must never stop the watchdog
    }
    void WatchOnce()
    {
        DeskHide.Keep(false);
        DateTime now = DateTime.UtcNow;
        foreach (Slot s in slots.ToArray())
        {
            if (s.Finding || s.Gone) continue;   // 3.84: a monitor that is away is not checked (its window would be 'moved' to the primary one)
            if (s.Hwnd == IntPtr.Zero || !Native.IsWindow(s.Hwnd))
            {
                s.Hwnd = IntPtr.Zero;
                IntPtr h = FindBrowserWindow(s);
                if (h != IntPtr.Zero) { s.Hwnd = h; s.Miss = 0; DockSlot(s); continue; }
                s.Miss++;
                bool dead = s.Proc == null;
                try { if (s.Proc != null && s.Proc.HasExited) dead = true; } catch (Exception) { dead = true; }
                if (dead) { LogRestart("monitor " + s.Id + ": the browser process really exited -> started again"); s.Miss = 0; KillStaleBrowser(s.ProfileDir, true); LaunchSlot(s); }   // 3.87: a window that is only NOT FOUND for a while (display asleep, title busy, game on top) is never a reason to restart: the browser is kept
                continue;
            }
            s.Miss = 0;
            // 3.73: the page is frozen / crashed (no heartbeat) -> the browser is restarted, so the desktop never stays blank.
            // 3.82: a page that a maximized / fullscreen window COVERS is hidden for the browser: its timers are throttled to once a minute and the heartbeat comes late. That is not a freeze:
            // while the monitor is covered the heartbeat clock is held, and a real freeze needs 3 minutes of silence (it was 1 minute: the browser was restarted again and again under a game, and the whole screen flashed).
            bool coveredNow = false;
            try { coveredNow = FsCoveredRaw(s.Id); } catch (Exception) { }
            if (coveredNow) s.LastHb = now;
            // 3.83: NO restart because of a silent page any more (3.73-3.82 killed and relaunched the browser when the heartbeat stopped: that was the wallpaper restarting by itself at night,
            // when the screen sleeps or Windows throttles the page). The browser is restarted only when it is really gone (below). Restart by hand: tray -> Restart, or the RESTART button.
            if (s.Id == 0 && (EditLoose || assistMode || looseMode)) continue;
            // 3.73: not only "has a parent" - it must be the CURRENT WorkerW, visible and covering its monitor (Explorer can rebuild the desktop layer after Win+D, lock, sleep, a theme change ...)
            bool bad = Native.GetParent(s.Hwnd) == IntPtr.Zero || !Native.IsWindowVisible(s.Hwnd);
            if (!bad)
            {
                IntPtr pm = Native.FindWindow("Progman", null);
                IntPtr wk = pm == IntPtr.Zero ? IntPtr.Zero : FindWorkerW(pm);
                if (wk != IntPtr.Zero && Native.GetParent(s.Hwnd) != wk) bad = true;
                else
                {
                    Native.RECT rc; Rectangle b = BoundsOf(s);
                    if (Native.GetWindowRect(s.Hwnd, out rc) && (Math.Abs((rc.Right - rc.Left) - b.Width) > 8 || Math.Abs((rc.Bottom - rc.Top) - b.Height) > 8)) bad = true;
                }
            }
            if (bad) Embed(s);
        }
    }
    // monitor plugged / unplugged, resolution or DPI changed -> wait 2 s until Windows settles, then rebuild the layout
    void OnDisplayChanged(object sender, EventArgs e) { reEmbedTimer.Stop(); reEmbedTimer.Start(); }
    void ResetBeats() { foreach (Slot s in slots.ToArray()) s.LastHb = DateTime.UtcNow; }
    void OnPowerChanged(object sender, PowerModeChangedEventArgs e) { if (e.Mode == PowerModes.Resume) { ResetBeats(); reEmbedTimer.Stop(); reEmbedTimer.Start(); } }
    void OnSessionChanged(object sender, SessionSwitchEventArgs e) { if (e.Reason == SessionSwitchReason.SessionUnlock || e.Reason == SessionSwitchReason.SessionLogon || e.Reason == SessionSwitchReason.ConsoleConnect || e.Reason == SessionSwitchReason.RemoteDisconnect) { ResetBeats(); reEmbedTimer.Stop(); reEmbedTimer.Start(); } }
    void OnMessage(Message m)
    {
        if (m.Msg == 0x0312 && m.WParam.ToInt32() == HK_EDIT) ToggleEdit(true);                 // WM_HOTKEY: Edit (default Ctrl+Alt+E)
        else if (m.Msg == 0x0312 && m.WParam.ToInt32() == HK_ASSIST) SetAssist(!assistMode);   // WM_HOTKEY: AI chat (default Ctrl+Alt+A)
        else if (m.Msg == 0x0312 && m.WParam.ToInt32() == HK_MEDIA)  { Native.keybd_event(0xB3, 0, 0, UIntPtr.Zero); Native.keybd_event(0xB3, 0, 2, UIntPtr.Zero); }  // 1.2: Play/Pause media key (VK_MEDIA_PLAY_PAUSE)
        else if (m.Msg == 0x0312 && m.WParam.ToInt32() == HK_DESK)   { if (editMode) ToggleEdit(); if (assistMode) SetAssist(false); }   // 1.2: Boss key — collapse to desktop
        else if (m.Msg == 0x0312 && m.WParam.ToInt32() == HK_RANDOM) Interlocked.Increment(ref rndSeq);  // 1.2: Random style (notified via /__hostinfo rnd)
        else if (m.Msg == 0x0312 && m.WParam.ToInt32() == HK_FIND) { if (finder == null) finder = new SearchBox(stateFile, Path.Combine(dataDir, "icons")); finder.Toggle(); }   // 2.0: the search
        else if (m.Msg == WM_APP_HOTKEYS) { string hb; lock (hkLock) hb = hkPendingBody ?? ""; ApplyHotkeyRequest(hb); hkDone.Set(); }   // hotkey change from the page
        else if (m.Msg == WM_APP_ASSIST) SetAssist(m.WParam.ToInt32() != 0);          // chat opened / closed from the page
        else if (m.Msg == WM_APP_LOOSE) SetLoose(m.WParam.ToInt32() != 0);             // part 13: a typing window opened / closed in the page
        else if (m.Msg == WM_APP_RESTART) DoRestart();                                 // RESTART button / AI command
        else if (m.Msg == WM_APP_UPDNOTE) ShowUpdateNote();                            // a newer GitHub release was found (balloon)
        else if (m.Msg == WM_APP_QUIT) Quit();                                         // EXIT button in the page
        else if (m.Msg == WM_APP_DESKTOP) { if (editMode) ToggleEdit(); if (assistMode) SetAssist(false); }              // "return wallpaper to desktop" button in the page
        else if (taskbarMsg != 0 && m.Msg == (int)taskbarMsg) { reEmbedTimer.Stop(); reEmbedTimer.Start(); }   // explorer restarted
    }

    // Release 1.3 part 32: EXIT must leave nothing behind. Ends every descendant of this process (PowerShell scripts for media / battery / update check,
    // browser helpers) and the adb.exe we downloaded ourselves. The updater script (apply.cmd) is left alone so auto-update keeps working.
    void KillEverythingWeStarted()
    {
        try
        {
            int me = Process.GetCurrentProcess().Id;
            Dictionary<int, int> parent = new Dictionary<int, int>();
            List<int> extra = new List<int>();
            string adbDir = AdbOwnDir().ToLowerInvariant();
            using (ManagementObjectSearcher q = new ManagementObjectSearcher("SELECT ProcessId, ParentProcessId, Name, CommandLine, ExecutablePath FROM Win32_Process"))
            using (ManagementObjectCollection rows = q.Get())
            {
                foreach (ManagementObject o in rows)
                {
                    try
                    {
                        int pid = Convert.ToInt32(o["ProcessId"]), ppid = Convert.ToInt32(o["ParentProcessId"]);
                        parent[pid] = ppid;
                        string cl = ((o["CommandLine"] as string) ?? "").ToLowerInvariant();
                        string nm = ((o["Name"] as string) ?? "").ToLowerInvariant();
                        string ex = ((o["ExecutablePath"] as string) ?? "").ToLowerInvariant();
                        if (cl.Contains("apply.cmd")) { parent.Remove(pid); continue; }   // never the updater
                        if (nm == "adb.exe" && adbDir.Length > 0 && ex.StartsWith(adbDir)) extra.Add(pid);
                    }
                    catch (Exception) { }
                }
            }
            List<int> victims = new List<int>(extra);
            bool grew = true;
            while (grew)
            {
                grew = false;
                foreach (KeyValuePair<int, int> kv in parent)
                    if (kv.Key != me && !victims.Contains(kv.Key) && (kv.Value == me || victims.Contains(kv.Value))) { victims.Add(kv.Key); grew = true; }
            }
            foreach (int pid in victims)
            {
                if (pid == me) continue;
                try { Process.GetProcessById(pid).Kill(); } catch (Exception) { }
            }
        }
        catch (Exception) { }
    }

    void Quit()
    {
        if (exiting) return;
        // 4.0: the process must really end. A watchdog kills it if something below hangs, and Environment.Exit(0) ends it even if some thread is still alive
        // (before, only the message loop was stopped and YamatoDesktop.exe stayed in the Task Manager as a suspended process).
        try { Thread wd = new Thread(delegate() { Thread.Sleep(14000); try { KillEverythingWeStarted(); } catch (Exception) { } try { System.Diagnostics.Process.GetCurrentProcess().Kill(); } catch (Exception) { } }); wd.IsBackground = true; wd.Start(); } catch (Exception) { }
        try
        {
            try { AskFlush(); } catch (Exception) { }   // 3.32: the settings are written first, then the windows are closed, and only then the local server
            exiting = true;
            try { DeskHide.Restore(); } catch (Exception) { }
            try { Usage.Save(); } catch (Exception) { }
            try { watchTimer.Stop(); findTimer.Stop(); reEmbedTimer.Stop(); } catch (Exception) { }
            try { Native.UnregisterHotKey(msg.Handle, HK_EDIT); Native.UnregisterHotKey(msg.Handle, HK_ASSIST);
                  Native.UnregisterHotKey(msg.Handle, HK_MEDIA); Native.UnregisterHotKey(msg.Handle, HK_DESK); Native.UnregisterHotKey(msg.Handle, HK_RANDOM); Native.UnregisterHotKey(msg.Handle, HK_FIND); } catch (Exception) { }
            RemoveMouseHook();
            try { SystemEvents.DisplaySettingsChanged -= OnDisplayChanged; SystemEvents.PowerModeChanged -= OnPowerChanged; SystemEvents.SessionSwitch -= OnSessionChanged; } catch (Exception) { }
            try { tray.Visible = false; tray.Dispose(); } catch (Exception) { }
            try { CloseSlots(new List<Slot>(slots)); } catch (Exception) { }
            // 4.2: Edge / Chrome may keep its main process (background mode) or helper processes after the window is closed: end EVERY process that uses one of our profiles (profile, profile_m1..., profile_sp)
            try { KillStaleBrowser(profileDir, false); } catch (Exception) { }
            try { if (listener != null) listener.Close(); } catch (Exception) { }
            try { KillEverythingWeStarted(); } catch (Exception) { }   // part 32: scripts, consoles, adb, anything still hanging on us
            try { ExitThread(); } catch (Exception) { }
        }
        finally { Environment.Exit(0); }
    }
}

// Idle detection for the wallpaper's AFK mode: no keyboard / mouse input for 2 minutes -> the page redraws only once per second (see "/__fs").
static class Afk
{
    const int AfkSec = 120;

    [StructLayout(LayoutKind.Sequential)]
    struct LASTINPUTINFO
    {
        public static readonly int SizeOf = Marshal.SizeOf(typeof(LASTINPUTINFO));
        [MarshalAs(UnmanagedType.U4)]
        public int cbSize;
        [MarshalAs(UnmanagedType.U4)]
        public uint dwTime;
    }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

    public static uint Seconds()   // since the last key or mouse move
    {
        try
        {
            LASTINPUTINFO lii = new LASTINPUTINFO();
            lii.cbSize = LASTINPUTINFO.SizeOf;
            if (GetLastInputInfo(ref lii))
            {
                uint tick = (uint)Environment.TickCount;
                return (tick - lii.dwTime) / 1000;
            }
        }
        catch (Exception) { }
        return 0;
    }

    public static bool IsAfk() { return Seconds() >= (uint)AfkSec; }
}

// 3.41: MUSIC. What the computer plays is listened to with WASAPI loopback (the same sound that goes to the speakers: any player, YouTube, Spotify ...).
// Nothing is recorded or saved: only the loudness and 16 frequency bars (0..100) are computed and given to the page (/__audio) many times a second.
// The listening starts when the page asks for the first time and stops by itself ~20 s after the last request. No microphone, no permissions.
// If loopback cannot be opened on a PC, a simple volume meter of the output device is used instead (the page then gets only the loudness).
static class AudioTap
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumeratorCom { }   // the only class for this object: .NET hands out the first wrapper again, a second class with the same Guid throws (class Snd uses this one too)

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(int access, out IntPtr properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
    {
        [PreserveSig] int Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
        [PreserveSig] int GetBufferSize(out uint frames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint padding);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr handle);
        [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioCaptureClient
    {
        [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong devicePosition, out ulong qpcPosition);
        [PreserveSig] int ReleaseBuffer(uint frames);
        [PreserveSig] int GetNextPacketSize(out uint frames);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioMeterInformation
    {
        [PreserveSig] int GetPeakValue(out float peak);
    }

    const int BARS = 16, FFT_N = 2048;
    static readonly object lk = new object();
    static readonly int[] shown = new int[BARS];       // what the page gets (0..100)
    static int showLevel, showBass, showMid, showHigh, showMode;
    static volatile int lastTouch;
    static Thread worker;

    // ---- analysis state (used only by the worker thread) ----
    static float[] ring = new float[FFT_N];
    static int ringPos, fresh;
    static float[] re = new float[FFT_N], im = new float[FFT_N], win = new float[FFT_N], cosT = new float[FFT_N / 2], sinT = new float[FFT_N / 2];
    static int[] rev = new int[FFT_N];
    static float[] bars = new float[BARS];
    static float refDb = -60f, lvl, bass, mid, high;
    static int sampleRate = 48000;
    static bool tables;

    static bool Idle() { return unchecked(Environment.TickCount - lastTouch) > 20000; }

    // called by the HTTP handler: wakes the listener up and returns the newest numbers as JSON
    public static string Json()
    {
        lastTouch = Environment.TickCount;
        lock (lk)
        {
            if (worker == null || !worker.IsAlive)
            {
                worker = new Thread(Run);
                worker.IsBackground = true;
                worker.Name = "YamatoAudioTap";
                worker.Start();
            }
            StringBuilder sb = new StringBuilder(160);
            sb.Append("{\"mode\":").Append(showMode);
            sb.Append(",\"lv\":").Append(showLevel);
            sb.Append(",\"b\":").Append(showBass).Append(",\"m\":").Append(showMid).Append(",\"h\":").Append(showHigh);
            sb.Append(",\"s\":[");
            for (int i = 0; i < BARS; i++) { if (i > 0) sb.Append(','); sb.Append(shown[i]); }
            sb.Append("]}");
            return sb.ToString();
        }
    }

    static void Run()
    {
        while (!Idle())
        {
            try { Session(); } catch (Exception) { }
            Publish(0, true);
            if (!Idle()) Thread.Sleep(1500);   // no sound device / the device was switched: try again in a moment
        }
    }

    static void Session()
    {
        IMMDeviceEnumerator en = null; IMMDevice dev = null; IAudioClient ac = null; IAudioCaptureClient cc = null;
        object o = null, o2 = null; IntPtr fmt = IntPtr.Zero; bool started = false;
        try
        {
            en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
            if (en.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return;   // 0 = eRender (what is played), 1 = eMultimedia
            string id0 = ""; dev.GetId(out id0);
            Guid iidClient = new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2");
            if (dev.Activate(ref iidClient, 23, IntPtr.Zero, out o) != 0 || o == null) { Meter(en, dev, id0); return; }
            ac = (IAudioClient)o;
            if (ac.GetMixFormat(out fmt) != 0 || fmt == IntPtr.Zero) { Meter(en, dev, id0); return; }
            int tag = Marshal.ReadInt16(fmt, 0) & 0xFFFF, ch = Marshal.ReadInt16(fmt, 2), bits = Marshal.ReadInt16(fmt, 14), align = Marshal.ReadInt16(fmt, 12);
            sampleRate = Marshal.ReadInt32(fmt, 4);
            int kind = 0;   // 1 = float32, 2 = int16, 3 = int24, 4 = int32
            if (tag == 0xFFFE && Marshal.ReadInt16(fmt, 16) >= 22) tag = Marshal.ReadInt32(fmt, 24);   // WAVE_FORMAT_EXTENSIBLE: the first part of the sub-format is the real tag
            if (tag == 3 && bits == 32) kind = 1; else if (tag == 1 && bits == 16) kind = 2; else if (tag == 1 && bits == 24) kind = 3; else if (tag == 1 && bits == 32) kind = 4;
            if (kind == 0 || ch < 1 || align < 1 || sampleRate < 8000) { Meter(en, dev, id0); return; }
            // 0 = shared mode, 0x00020000 = AUDCLNT_STREAMFLAGS_LOOPBACK, 1 second buffer
            if (ac.Initialize(0, 0x00020000, 10000000L, 0L, fmt, IntPtr.Zero) != 0) { Meter(en, dev, id0); return; }
            Guid iidCap = new Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317");
            if (ac.GetService(ref iidCap, out o2) != 0 || o2 == null) { Meter(en, dev, id0); return; }
            cc = (IAudioCaptureClient)o2;
            if (ac.Start() != 0) return;
            started = true;
            PrepareTables();
            lock (lk) { showMode = 1; }

            byte[] raw = new byte[align * 4800];
            int lastData = Environment.TickCount, lastCheck = Environment.TickCount;
            while (!Idle())
            {
                Thread.Sleep(8);
                uint packet = 0; int hr;
                bool got = false;
                while ((hr = cc.GetNextPacketSize(out packet)) == 0 && packet > 0)
                {
                    IntPtr data; uint frames, flags; ulong dpos, qpos;
                    if (cc.GetBuffer(out data, out frames, out flags, out dpos, out qpos) != 0) return;
                    int n = (int)frames;
                    if ((flags & 2) != 0) { for (int i = 0; i < n; i++) PushSample(0f); }   // AUDCLNT_BUFFERFLAGS_SILENT
                    else
                    {
                        if (raw.Length < n * align) raw = new byte[n * align];
                        Marshal.Copy(data, raw, 0, n * align);
                        for (int i = 0; i < n; i++)
                        {
                            float sum = 0f; int p = i * align;
                            for (int c = 0; c < ch; c++)
                            {
                                if (kind == 1) sum += BitConverter.ToSingle(raw, p);
                                else if (kind == 2) sum += BitConverter.ToInt16(raw, p) / 32768f;
                                else if (kind == 3) sum += ((raw[p] << 8) | (raw[p + 1] << 16) | (raw[p + 2] << 24)) / 2147483648f;
                                else sum += BitConverter.ToInt32(raw, p) / 2147483648f;
                                p += bits / 8;
                            }
                            PushSample(sum / ch);
                        }
                    }
                    cc.ReleaseBuffer(frames);
                    got = true;
                }
                if (hr != 0) return;   // the device was removed / changed
                int now = Environment.TickCount;
                if (got) lastData = now;
                else if (unchecked(now - lastData) > 120) { Decay(); }
                if (unchecked(now - lastCheck) > 3000)   // the default output device was switched (headphones ...): start again on the new one
                {
                    lastCheck = now;
                    IMMDevice d2 = null; string id2 = "";
                    if (en.GetDefaultAudioEndpoint(0, 1, out d2) == 0 && d2 != null) { d2.GetId(out id2); Marshal.ReleaseComObject(d2); if (id2 != id0) return; }
                }
            }
        }
        finally
        {
            try { if (started && ac != null) ac.Stop(); } catch (Exception) { }
            try { if (cc != null) Marshal.ReleaseComObject(cc); } catch (Exception) { }
            try { if (ac != null) Marshal.ReleaseComObject(ac); } catch (Exception) { }
            try { if (dev != null) Marshal.ReleaseComObject(dev); } catch (Exception) { }
            try { if (en != null) Marshal.ReleaseComObject(en); } catch (Exception) { }
            if (fmt != IntPtr.Zero) Marshal.FreeCoTaskMem(fmt);
        }
    }

    // fallback: only the loudness of the output device
    static void Meter(IMMDeviceEnumerator en, IMMDevice dev, string id0)
    {
        object o = null; Guid iid = new Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064");
        if (dev.Activate(ref iid, 23, IntPtr.Zero, out o) != 0 || o == null) return;
        IAudioMeterInformation mi = (IAudioMeterInformation)o;
        try
        {
            lock (lk) { showMode = 2; }
            int lastCheck = Environment.TickCount;
            while (!Idle())
            {
                Thread.Sleep(20);
                float pk = 0f; mi.GetPeakValue(out pk);
                float v = Math.Min(1f, pk * 1.4f);
                lvl = Math.Max(v, lvl * 0.85f);
                for (int i = 0; i < BARS; i++) bars[i] = lvl;
                bass = mid = high = lvl;
                Publish(0, false);
                int now = Environment.TickCount;
                if (unchecked(now - lastCheck) > 3000)
                {
                    lastCheck = now;
                    IMMDevice d2 = null; string id2 = "";
                    if (en.GetDefaultAudioEndpoint(0, 1, out d2) == 0 && d2 != null) { d2.GetId(out id2); Marshal.ReleaseComObject(d2); if (id2 != id0) return; }
                }
            }
        }
        finally { Marshal.ReleaseComObject(mi); }
    }

    static void PrepareTables()
    {
        if (tables) return;
        tables = true;
        int bitsN = 0; while ((1 << bitsN) < FFT_N) bitsN++;
        for (int i = 0; i < FFT_N; i++)
        {
            int r = 0; for (int b = 0; b < bitsN; b++) if ((i & (1 << b)) != 0) r |= 1 << (bitsN - 1 - b);
            rev[i] = r;
            win[i] = (float)(0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / (FFT_N - 1)));
        }
        for (int i = 0; i < FFT_N / 2; i++) { cosT[i] = (float)Math.Cos(-2.0 * Math.PI * i / FFT_N); sinT[i] = (float)Math.Sin(-2.0 * Math.PI * i / FFT_N); }
    }

    static void PushSample(float s)
    {
        ring[ringPos] = s;
        ringPos = (ringPos + 1) % FFT_N;
        if (++fresh >= 700) { fresh = 0; Analyze(); }   // about 70 updates a second at 48 kHz
    }

    static void Analyze()
    {
        double sq = 0;
        for (int i = 0; i < FFT_N; i++)
        {
            float s = ring[(ringPos + i) % FFT_N];
            sq += s * s;
            re[i] = 0f; im[i] = 0f;
        }
        for (int i = 0; i < FFT_N; i++) re[rev[i]] = ring[(ringPos + i) % FFT_N] * win[i];
        for (int size = 2; size <= FFT_N; size <<= 1)
        {
            int half = size >> 1, step = FFT_N / size;
            for (int start = 0; start < FFT_N; start += size)
            {
                for (int k = 0; k < half; k++)
                {
                    float wr = cosT[k * step], wi = sinT[k * step];
                    int a = start + k, b = a + half;
                    float tr = re[b] * wr - im[b] * wi, ti = re[b] * wi + im[b] * wr;
                    re[b] = re[a] - tr; im[b] = im[a] - ti;
                    re[a] += tr; im[a] += ti;
                }
            }
        }
        double rms = Math.Sqrt(sq / FFT_N);
        float rmsDb = (float)(20.0 * Math.Log10(rms + 1e-7));
        float[] db = new float[BARS];
        float top = -200f;
        for (int bI = 0; bI < BARS; bI++)
        {
            // 16 bars spread on a log scale from 40 Hz to 14 kHz
            double f0 = 40.0 * Math.Pow(350.0, (double)bI / BARS), f1 = 40.0 * Math.Pow(350.0, (double)(bI + 1) / BARS);
            int lo = (int)(f0 * FFT_N / sampleRate), hi = (int)(f1 * FFT_N / sampleRate);
            if (lo < 1) lo = 1; if (hi <= lo) hi = lo + 1; if (hi > FFT_N / 2) hi = FFT_N / 2;
            float mx = 0f;
            for (int k = lo; k < hi; k++) { float m = (float)Math.Sqrt(re[k] * re[k] + im[k] * im[k]) / (FFT_N / 4f); if (m > mx) mx = m; }
            db[bI] = (float)(20.0 * Math.Log10(mx + 1e-7));
            if (db[bI] > top) top = db[bI];
        }
        if (rmsDb < -62f)   // silence (or nearly): everything falls to zero
        {
            Decay();
            return;
        }
        refDb = Math.Max(top, refDb - 0.02f);   // the loudest bar sets the scale and it slowly gets back (so quiet and loud music both look good)
        if (refDb < -55f) refDb = -55f;
        for (int i = 0; i < BARS; i++)
        {
            float v = (db[i] - (refDb - 42f)) / 42f;
            if (v < 0f) v = 0f; if (v > 1f) v = 1f;
            bars[i] = Math.Max(v, bars[i] * 0.80f);
        }
        float l = (rmsDb + 48f) / 40f; if (l < 0f) l = 0f; if (l > 1f) l = 1f;
        lvl = Math.Max(l, lvl * 0.88f);
        float b0 = 0f, m0 = 0f, h0 = 0f;
        for (int i = 0; i < 4; i++) b0 = Math.Max(b0, bars[i]);
        for (int i = 4; i < 11; i++) m0 = Math.Max(m0, bars[i]);
        for (int i = 11; i < BARS; i++) h0 = Math.Max(h0, bars[i]);
        bass = b0; mid = m0; high = h0;
        Publish(0, false);
    }

    static void Decay()
    {
        bool any = false;
        for (int i = 0; i < BARS; i++) { bars[i] *= 0.86f; if (bars[i] < 0.01f) bars[i] = 0f; else any = true; }
        lvl *= 0.86f; bass *= 0.86f; mid *= 0.86f; high *= 0.86f;
        if (lvl < 0.01f) lvl = 0f;
        if (any || lvl > 0f) Publish(0, false); else Publish(0, true);
    }

    static void Publish(int unused, bool clear)
    {
        lock (lk)
        {
            if (clear) { for (int i = 0; i < BARS; i++) { bars[i] = 0f; shown[i] = 0; } lvl = bass = mid = high = 0f; showLevel = showBass = showMid = showHigh = 0; return; }
            for (int i = 0; i < BARS; i++) shown[i] = (int)Math.Round(bars[i] * 100f);
            showLevel = (int)Math.Round(lvl * 100f); showBass = (int)Math.Round(bass * 100f); showMid = (int)Math.Round(mid * 100f); showHigh = (int)Math.Round(high * 100f);
        }
    }
}

// Release 1.4 part 10: YOUTUBE LINK AS THE WALLPAPER (Windows). The page sends a link (POST /__yt/start), the host downloads the video with yt-dlp into
// %LOCALAPPDATA%\YamatoDesktop\media (bg_<n>.mp4 / .webm) and the page plays it like a video of your own (served at /media/<n>).
// Network: only github.com (yt-dlp.exe + SHA2-256SUMS, once; ffmpeg.exe from yt-dlp/FFmpeg-Builds + checksums, once) and what yt-dlp itself asks from YouTube.
// Both downloads are checked against the SHA-256 list published next to them; a file that does not match is deleted. Only youtube.com / youtu.be links, one video
// (playlists are dropped), 1.5 GB at most. Without ffmpeg only ready "picture + sound" files (about 720p at best) are possible.
// A JavaScript runtime (Deno / Node) is used by yt-dlp for some YouTube videos; it is NOT downloaded here, only found if it is installed (see FindRuntimes).
// C# 5: no $"", ?., out var.
// Release 1.4 part 35: brightness of an EXTERNAL monitor through DDC/CI (dxva2.dll: the same thing the buttons on the monitor do). A laptop panel has no DDC/CI, it is driven by WMI (below).
static class DdcBri
{
    delegate bool MonEnum(IntPtr hMon, IntPtr hdc, IntPtr rc, IntPtr data);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
    struct PhysMon { public IntPtr h; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string name; }
    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonEnum cb, IntPtr data);
    [DllImport("dxva2.dll")] static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMon, out uint n);
    [DllImport("dxva2.dll")] static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMon, uint n, [Out] PhysMon[] arr);
    [DllImport("dxva2.dll")] static extern bool GetMonitorBrightness(IntPtr h, out uint min, out uint cur, out uint max);
    [DllImport("dxva2.dll")] static extern bool SetMonitorBrightness(IntPtr h, uint v);
    [DllImport("dxva2.dll")] static extern bool DestroyPhysicalMonitors(uint n, [In] PhysMon[] arr);

    // calls f for every physical monitor; f returns true when it did something useful. Result: how many monitors answered.
    delegate bool PmFn(IntPtr h);
    static int Each(PmFn f)
    {
        List<IntPtr> mons = new List<IntPtr>();
        try { EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr hm, IntPtr hdc, IntPtr rc, IntPtr d) { mons.Add(hm); return true; }, IntPtr.Zero); }
        catch (Exception) { return 0; }
        int okN = 0;
        foreach (IntPtr hm in mons)
        {
            try
            {
                uint n; if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hm, out n) || n == 0) continue;
                PhysMon[] arr = new PhysMon[n];
                if (!GetPhysicalMonitorsFromHMONITOR(hm, n, arr)) continue;
                try { for (int i = 0; i < arr.Length; i++) { try { if (f(arr[i].h)) okN++; } catch (Exception) { } } }
                finally { try { DestroyPhysicalMonitors(n, arr); } catch (Exception) { } }
            }
            catch (Exception) { }
        }
        return okN;
    }
    // 0-100 of the first monitor that answers, or -1
    public static int Get()
    {
        int res = -1;
        Each(delegate(IntPtr h) { if (res >= 0) return false; uint mn, cu, mx; if (!GetMonitorBrightness(h, out mn, out cu, out mx) || mx <= mn) return false; res = (int)Math.Round((cu - mn) * 100.0 / (mx - mn)); return true; });
        return res;
    }
    // sets every monitor that accepts it; true when at least one did
    public static bool Set(int pct)
    {
        return Each(delegate(IntPtr h) { uint mn, cu, mx; if (!GetMonitorBrightness(h, out mn, out cu, out mx) || mx <= mn) return false; return SetMonitorBrightness(h, (uint)(mn + Math.Round((mx - mn) * pct / 100.0))); }) > 0;
    }
}

// Release 1.5: BLACK BARS INSIDE AN OWN VIDEO. ffmpeg's cropdetect looks at ~10 s from the middle of the file; with reset=0 it keeps the LARGEST picture it saw,
// so a dark scene never cuts real picture away. The answer is cached next to the file (<name>.crop, "w h x y W H" or "none"). Only bars of 6 % or more count.
// GET /__bg/crop?f=bg_<n>.<ext> -> {"ok":true,"w":..,"h":..,"x":..,"y":..,"W":..,"H":..} or {"ok":false}
static class VidCrop
{
    static readonly object lk = new object();
    public static string Get(string mdir, string name, string bin)
    {
        if (!Regex.IsMatch(name ?? "", @"^bg_\d+\.(mp4|m4v|webm|ogv)$")) return "{\"ok\":false}";
        string file = Path.Combine(mdir, name), cache = file + ".crop";
        if (!File.Exists(file)) return "{\"ok\":false}";
        lock (lk)
        {
            try { if (File.Exists(cache)) return Json(File.ReadAllText(cache).Trim()); } catch (Exception) { }
            string ff = YtLib.FindExe("ffmpeg.exe", bin);
            if (ff == null) return "{\"ok\":false,\"err\":\"no-ffmpeg\"}";   // not cached: it is tried again once ffmpeg is there
            string res = Detect(ff, file);
            try { File.WriteAllText(cache, res); } catch (Exception) { }
            return Json(res);
        }
    }
    static string Json(string res)
    {
        string[] p = res.Split(' ');
        if (p.Length != 6) return "{\"ok\":false}";
        return "{\"ok\":true,\"w\":" + p[0] + ",\"h\":" + p[1] + ",\"x\":" + p[2] + ",\"y\":" + p[3] + ",\"W\":" + p[4] + ",\"H\":" + p[5] + "}";
    }
    static string Detect(string ff, string file)
    {
        try
        {
            string err = Run(ff, "-hide_banner -i " + Q(file));   // the size and the length
            Match sz = Regex.Match(err, @"Video:.*?(\d{2,5})x(\d{2,5})"), du = Regex.Match(err, @"Duration:\s*(\d+):(\d+):(\d+)");
            if (!sz.Success) return "none";
            int W = int.Parse(sz.Groups[1].Value), H = int.Parse(sz.Groups[2].Value);
            int secs = du.Success ? int.Parse(du.Groups[1].Value) * 3600 + int.Parse(du.Groups[2].Value) * 60 + int.Parse(du.Groups[3].Value) : 0;
            int from = Math.Max(0, secs / 2 - 5);
            err = Run(ff, "-hide_banner -ss " + from + " -i " + Q(file) + " -t 10 -an -vf cropdetect=limit=24:round=2:reset=0 -f null -");
            MatchCollection all = Regex.Matches(err, @"crop=(\d+):(\d+):(\d+):(\d+)");
            if (all.Count == 0) return "none";
            Match last = all[all.Count - 1];
            int w = int.Parse(last.Groups[1].Value), h = int.Parse(last.Groups[2].Value), x = int.Parse(last.Groups[3].Value), y = int.Parse(last.Groups[4].Value);
            if (w < W * 0.3 || h < H * 0.3) return "none";                  // something odd (an almost black clip): leave it alone
            if (w > W * 0.94 && h > H * 0.94) return "none";                // no real bars
            return w + " " + h + " " + x + " " + y + " " + W + " " + H;
        }
        catch (Exception) { return "none"; }
    }
    static string Q(string s) { return "\"" + s.Replace("\"", "") + "\""; }
    static string Run(string exe, string args)
    {
        ProcessStartInfo pi = new ProcessStartInfo(exe, args);
        pi.UseShellExecute = false; pi.CreateNoWindow = true; pi.RedirectStandardError = true; pi.RedirectStandardOutput = true;
        using (Process p = Process.Start(pi))
        {
            p.StandardOutput.ReadToEndAsync();
            System.Threading.Tasks.Task<string> e = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(60000)) { try { p.Kill(); } catch (Exception) { } }   // never hangs the host: after a kill the stream ends too
            return e.Wait(5000) ? e.Result : "";
        }
    }
}

// Release 1.5: a SYSTEM-WIDE equalizer through Equalizer APO (free, open source: it is the audio driver part a normal program cannot be).
// We never touch the user's own EQ lines: our 10 bands live in config\yamato-eq.txt, and config.txt gets ONE line "Include: yamato-eq.txt" (added once).
// GET /__eq -> {"installed":b,"writable":b,"included":b,"on":b,"g":[10 numbers]}   POST /__eq {"on":b,"g":[...]} -> writes the file, answers the same.
// 2.0: the programs the dock can start: shortcuts of the Start menu (all users + this user) and of the desktop, plus a few parts of Windows.
// The page only ever sends an id from this list, so nothing else can be started through the local server.
static class AppList
{
    class Item { public string Id, Name, Path, IconPath, Kind; }
    static List<Item> items = new List<Item>(); static DateTime at = DateTime.MinValue;
    static readonly object lk = new object();
    static readonly Regex Junk = new Regex(@"uninstall|deinstall|\bremove\b|readme|read me|\bhelp\b|documentation|\bmanual\b|licen[cs]e|release notes|revision history|changelog|what'?s new|what is new|web ?site|\bsupport\b|\bdebug|\bguide\b|reference|\bsamples?\b|\bexamples?\b|\bfaq\b|^install |^x \(|report a problem|reset settings|command prompt for|tools for|native tools|cross tools|\bmodule docs\b|\bmanuals\b|\btestnet\b|деінстал|удалить|видалити|сайт", RegexOptions.IgnoreCase);
    static readonly Regex JunkDir = new Regex(@"^(administrative tools|windows tools|system tools|accessibility|windows kits|visual studio tools|maintenance|startup|windows powershell|windows administrative tools)$", RegexOptions.IgnoreCase);
    static string Hash(string s)
    {
        using (System.Security.Cryptography.MD5 md = System.Security.Cryptography.MD5.Create())
        {
            byte[] b = md.ComputeHash(Encoding.UTF8.GetBytes(s.ToLowerInvariant())); StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 6; i++) sb.Append(b[i].ToString("x2"));
            return sb.ToString();
        }
    }
    static void Scan(string dir, string kind, Dictionary<string, Item> seen, int depth)
    {
        if (depth > 4 || string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
        try
        {
            foreach (string f in Directory.GetFiles(dir))
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext != ".lnk" && ext != ".url" && ext != ".appref-ms") continue;
                string n = Path.GetFileNameWithoutExtension(f).Trim();
                if (n.Length == 0 || Junk.IsMatch(n)) continue;
                string key = n.ToLowerInvariant();
                if (seen.ContainsKey(key)) continue;
                Item it = new Item(); it.Name = n; it.Path = f; it.IconPath = f; it.Kind = kind; it.Id = Hash(f);
                seen[key] = it;
            }
            foreach (string d in Directory.GetDirectories(dir)) if (!JunkDir.IsMatch(Path.GetFileName(d))) Scan(d, kind, seen, depth + 1);
        }
        catch (Exception) { }
    }
    static void Sys(Dictionary<string, Item> seen, string name, string run, string icon)
    {
        if (seen.ContainsKey(name.ToLowerInvariant())) return;
        if (!File.Exists(icon)) icon = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        Item it = new Item(); it.Name = name; it.Path = run; it.IconPath = icon; it.Kind = "sys"; it.Id = Hash("sys:" + run);
        seen[name.ToLowerInvariant()] = it;
    }
    static List<Item> Get(bool force)
    {
        lock (lk)
        {
            if (!force && items.Count > 0 && (DateTime.UtcNow - at).TotalSeconds < 120) return items;
            Dictionary<string, Item> seen = new Dictionary<string, Item>();
            Scan(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "desk", seen, 3);
            Scan(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "desk", seen, 3);
            Scan(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "start", seen, 0);
            Scan(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "start", seen, 0);
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows), sys32 = Environment.GetFolderPath(Environment.SpecialFolder.System);
            Sys(seen, "File Explorer", Path.Combine(win, "explorer.exe"), Path.Combine(win, "explorer.exe"));
            Sys(seen, "Settings", "ms-settings:", Path.Combine(win, @"ImmersiveControlPanel\SystemSettings.exe"));
            Sys(seen, "Task Manager", Path.Combine(sys32, "taskmgr.exe"), Path.Combine(sys32, "taskmgr.exe"));
            Sys(seen, "Calculator", Path.Combine(sys32, "calc.exe"), Path.Combine(sys32, "calc.exe"));
            Store(seen);
            // programs the user added himself (a file chosen in a normal Windows file dialog): "path<TAB>name" per line
            try
            {
                if (CustomFile != null && File.Exists(CustomFile))
                    foreach (string line in File.ReadAllLines(CustomFile, Encoding.UTF8))
                    {
                        string[] pp = line.Split('\t'); if (pp.Length < 2 || pp[0].Trim().Length == 0) continue;
                        Item it = new Item(); it.Path = pp[0].Trim(); it.Name = pp[1].Trim().Length > 0 ? pp[1].Trim() : Path.GetFileNameWithoutExtension(it.Path);
                        it.IconPath = File.Exists(it.Path) || Directory.Exists(it.Path) || it.Path.StartsWith("shell:") ? it.Path : Path.Combine(win, "explorer.exe");
                        it.Kind = "custom"; it.Id = Hash("custom:" + it.Path);
                        seen["custom:" + it.Id] = it;
                    }
            }
            catch (Exception) { }
            List<Item> l = new List<Item>(seen.Values);
            l.Sort(delegate(Item a, Item b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            items = l; at = DateTime.UtcNow;
            return items;
        }
    }
    // {id, name} of every program, for the search: the list that is there, fresh = make it new when it is old (takes a moment)
    public static List<string[]> All(bool fresh)
    {
        List<Item> l = items; if (fresh || l.Count == 0) l = Get(false);
        List<string[]> r = new List<string[]>(); foreach (Item it in l) r.Add(new string[] { it.Id, it.Name }); return r;
    }
    static string Esc(string s)
    {
        StringBuilder sb = new StringBuilder();
        foreach (char ch in s) { if (ch == '"' || ch == '\\') sb.Append('\\').Append(ch); else if (ch < 32) sb.Append(' '); else sb.Append(ch); }
        return sb.ToString();
    }
    public static string Json(bool force)
    {
        StringBuilder sb = new StringBuilder("[");
        foreach (Item it in Get(force)) { if (sb.Length > 1) sb.Append(','); sb.Append("{\"id\":\"").Append(it.Id).Append("\",\"n\":\"").Append(Esc(it.Name)).Append("\",\"k\":\"").Append(it.Kind).Append("\"}"); }
        return sb.Append(']').ToString();
    }
    static Item Find(string id)
    {
        if (!Regex.IsMatch(id, "^[0-9a-f]{12}$")) return null;
        foreach (Item it in Get(false)) if (it.Id == id) return it;
        foreach (Item it in Get(true)) if (it.Id == id) return it;   // the list may be older than a program installed a minute ago
        return null;
    }
    public static string CustomFile;   // %LocalAppData%\YamatoDesktop\apps-custom.txt (set by the host at start)
    // the user picks a program / shortcut / any file in a Windows file dialog; it joins the list as a "custom" item. Answer: {"id":..,"n":..} or {"cancel":true}
    public static string PickAndAdd()
    {
        string picked = null;
        Thread t = new Thread(delegate()
        {
            try
            {
                using (Form top = new Form())   // an invisible topmost owner: without one the dialog opened behind the other windows
                using (OpenFileDialog d = new OpenFileDialog())
                {
                    top.TopMost = true; top.ShowInTaskbar = false; top.FormBorderStyle = FormBorderStyle.None; top.Opacity = 0; top.Size = new Size(1, 1); top.StartPosition = FormStartPosition.CenterScreen;
                    top.Show(); top.Activate();
                    d.Title = "Yamato Desktop";
                    d.Filter = "Programs and shortcuts|*.exe;*.lnk;*.url;*.appref-ms;*.bat;*.cmd|All files|*.*";
                    d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                    d.DereferenceLinks = false;   // a chosen shortcut stays a shortcut (it keeps its own icon and arguments)
                    if (d.ShowDialog(top) == DialogResult.OK) picked = d.FileName;
                }
            }
            catch (Exception) { }
        });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); t.Join();
        if (string.IsNullOrEmpty(picked)) return "{\"cancel\":true}";
        return AddPath(picked, NameOf(picked));
    }
    public static string NameOf(string file)
    {
        try
        {
            if (file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) { FileVersionInfo fv = FileVersionInfo.GetVersionInfo(file); if (!string.IsNullOrEmpty(fv.FileDescription) && fv.FileDescription.Trim().Length > 0 && fv.FileDescription.Trim().Length < 40) return fv.FileDescription.Trim(); }
        }
        catch (Exception) { }
        return Path.GetFileNameWithoutExtension(file);
    }
    public static string AddPath(string picked, string name)
    {
        lock (lk)
        {
            try
            {
                List<string> lines = File.Exists(CustomFile) ? new List<string>(File.ReadAllLines(CustomFile, Encoding.UTF8)) : new List<string>();
                bool have = false; foreach (string ln in lines) if (ln.Split('\t')[0].Trim().Equals(picked, StringComparison.OrdinalIgnoreCase)) have = true;
                if (!have) { lines.Add(picked + "\t" + name.Replace("\t", " ")); File.WriteAllLines(CustomFile, lines.ToArray(), new UTF8Encoding(false)); }
            }
            catch (Exception) { return "{\"cancel\":true}"; }
            at = DateTime.MinValue;   // the list is read again
        }
        return "{\"id\":\"" + Hash("custom:" + picked) + "\",\"n\":\"" + Esc(name) + "\"}";
    }
    // the icons selected on the desktop join the list (one that is a program of the list already keeps its id): "id,id". STA thread
    public static string AddDesktopSelection()
    {
        List<string> ids = new List<string>();
        try
        {
            System.Reflection.BindingFlags M = System.Reflection.BindingFlags.InvokeMethod, G = System.Reflection.BindingFlags.GetProperty;
            object sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")), win = Call(Call(sh, "Windows", M), "FindWindowSW", M, 0, 0, 8, 0, 1);   // 8 = the desktop, 1 = with its automation object
            object sel = Call(Call(win, "Document", G), "SelectedItems", M); int n = Convert.ToInt32(Call(sel, "Count", G));
            for (int i = 0; i < n && i < 12; i++)
            {
                object o = Call(sel, "Item", M, i); string p = Call(o, "Path", G) as string, nm = Call(o, "Name", G) as string; if (string.IsNullOrEmpty(p)) continue;
                if (p.StartsWith("::")) p = "shell:" + p;   // This PC, the Recycle Bin
                string id = null; foreach (Item it in Get(false)) if (it.Path.Equals(p, StringComparison.OrdinalIgnoreCase)) id = it.Id;
                if (id == null) { Match m = Regex.Match(AddPath(p, string.IsNullOrEmpty(nm) ? NameOf(p) : nm), "\"id\":\"([0-9a-f]+)\""); if (m.Success) id = m.Groups[1].Value; }
                if (id != null) ids.Add(id);
            }
        }
        catch (Exception) { }
        return string.Join(",", ids.ToArray());
    }
    public static bool RemoveCustom(string id)
    {
        Item it = Find(id); if (it == null || it.Kind != "custom") return false;
        lock (lk)
        {
            try
            {
                List<string> keep = new List<string>();
                foreach (string ln in File.ReadAllLines(CustomFile, Encoding.UTF8)) if (!ln.Split('\t')[0].Trim().Equals(it.Path, StringComparison.OrdinalIgnoreCase)) keep.Add(ln);
                File.WriteAllLines(CustomFile, keep.ToArray(), new UTF8Encoding(false));
            }
            catch (Exception) { return false; }
            at = DateTime.MinValue;
        }
        return true;
    }
    public static bool Run(string id)
    {
        Item it = Find(id); return it != null && Launch(it.Path);
    }
    // Explorer starts the program, not we: a program started by us is our child, and EXIT (KillEverythingWeStarted) or a rebuild closed it together with the wallpaper
    public static bool Launch(string path)
    {
        try
        {
            string ex = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            ProcessStartInfo p = new ProcessStartInfo(ex, path.Equals(ex, StringComparison.OrdinalIgnoreCase) ? "" : "\"" + path + "\""); p.UseShellExecute = false;
            using (Process q = Process.Start(p)) { } return true;
        }
        catch (Exception) { return false; }
    }
    // programs from the Microsoft Store have no shortcut file: they come from the "Applications" folder of the shell
    static List<string[]> store = null; static DateTime storeAt = DateTime.MinValue;
    static object Call(object o, string name, System.Reflection.BindingFlags kind, params object[] a) { return o.GetType().InvokeMember(name, kind, null, o, a); }
    static void Store(Dictionary<string, Item> seen)
    {
        if (store == null || (DateTime.UtcNow - storeAt).TotalMinutes > 15)
        {
            List<string[]> l = new List<string[]>();
            Thread t = new Thread(delegate()
            {
                try
                {
                    System.Reflection.BindingFlags M = System.Reflection.BindingFlags.InvokeMethod, G = System.Reflection.BindingFlags.GetProperty;
                    object sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")), its = Call(Call(sh, "NameSpace", M, "shell:AppsFolder"), "Items", M);
                    int n = Convert.ToInt32(Call(its, "Count", G));
                    for (int i = 0; i < n && i < 1500; i++)
                    {
                        object o = Call(its, "Item", M, i); if (o == null) continue;
                        string p = Call(o, "Path", G) as string, nm = Call(o, "Name", G) as string;
                        if (p != null && nm != null && Regex.IsMatch(p, @"^[\w.\-]+![\w.\-]+$") && !Junk.IsMatch(nm)) l.Add(new string[] { nm.Trim(), p });
                    }
                }
                catch (Exception) { }
            });
            t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); if (t.Join(6000)) { store = l; storeAt = DateTime.UtcNow; }
        }
        if (store != null) foreach (string[] s in store)
        {
            string k = s[0].ToLowerInvariant(); if (seen.ContainsKey(k)) continue;
            Item it = new Item(); it.Name = s[0]; it.Path = it.IconPath = @"shell:AppsFolder\" + s[1]; it.Kind = "store"; it.Id = Hash(it.Path); seen[k] = it;
        }
    }
    // ---- which program of the list does an open window belong to ----
    class Key { public string Aum = "", Exe = "", Sq = ""; }
    static readonly Dictionary<string, Key> keys = new Dictionary<string, Key>();
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLinkCom { }
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellLinkW
    {
        [PreserveSig] int GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int cch, IntPtr fd, uint flags);
        [PreserveSig] int GetIDList(out IntPtr l); [PreserveSig] int SetIDList(IntPtr l);
        [PreserveSig] int GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int cch); [PreserveSig] int SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
        [PreserveSig] int GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int cch); [PreserveSig] int SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
        [PreserveSig] int GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int cch);
    }
    [DllImport("shell32.dll")] static extern int SHGetNameFromIDList(IntPtr pidl, uint kind, out IntPtr name);
    static void Resolve(List<Item> l)   // on an STA thread
    {
        foreach (Item it in l)
        {
            Key k = new Key(); string p = it.Path;
            try
            {
                if (p.StartsWith(@"shell:AppsFolder\")) k.Aum = p.Substring(17).ToLowerInvariant();
                else if (p == "ms-settings:") k.Aum = "windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel";
                else if (p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) k.Exe = p.ToLowerInvariant();
                else if (p.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                {
                    object o = new ShellLinkCom();
                    try
                    {
                        ((System.Runtime.InteropServices.ComTypes.IPersistFile)o).Load(p, 0);
                        StringBuilder sb = new StringBuilder(1024); ((IShellLinkW)o).GetPath(sb, sb.Capacity, IntPtr.Zero, 0); k.Exe = sb.ToString().ToLowerInvariant();
                        sb.Length = 0; ((IShellLinkW)o).GetArguments(sb, sb.Capacity); string ar = sb.ToString().ToLowerInvariant();
                        k.Aum = (Shell.Prop((Shell.IPropertyStore)o, Shell.PK_AUMID) ?? "").ToLowerInvariant();
                        IntPtr il, nm; if (k.Aum.Length == 0 && k.Exe.Length == 0 && ((IShellLinkW)o).GetIDList(out il) == 0 && il != IntPtr.Zero)   // a shortcut of a Store program has no file behind it, only a shell item
                        {
                            if (SHGetNameFromIDList(il, 0x80018001, out nm) == 0) { string tp = Marshal.PtrToStringUni(nm) ?? ""; if (tp.Contains("!")) k.Aum = tp.ToLowerInvariant(); Marshal.FreeCoTaskMem(nm); }
                            Marshal.FreeCoTaskMem(il);
                        }
                        Match m = Regex.Match(ar, "--processstart(?:andwait)?[= ]+\"?([^\\s\"]+\\.exe)");   // Discord and others: Update.exe starts the program
                        if (m.Success) { k.Sq = m.Groups[1].Value; k.Exe = Path.GetDirectoryName(k.Exe) + "\\"; }
                        else if (ar.Trim().Length > 0 && k.Aum.Length == 0 && Regex.IsMatch(k.Exe, @"\\(cmd|powershell|pwsh|explorer|rundll32|mmc|chrome_proxy|msedge_proxy|wscript|javaw?|pythonw?)\.exe$")) k.Exe = "";   // a script or a web page, not the program itself
                    }
                    finally { Marshal.ReleaseComObject(o); }
                }
            }
            catch (Exception) { }
            lock (keys) keys[it.Id] = k;
        }
    }
    // the ids of the list that start this program (a desktop and a Start menu shortcut may both be there); name = how the list calls it
    public static string[] Match(string aum, string exe, out string name)
    {
        name = null; List<Item> all = Get(false), todo = new List<Item>(); List<string> r = new List<string>(); aum = (aum ?? "").ToLowerInvariant(); exe = (exe ?? "").ToLowerInvariant();
        lock (keys) foreach (Item it in all) if (!keys.ContainsKey(it.Id)) todo.Add(it);
        if (todo.Count > 0) { Thread t = new Thread(delegate() { Resolve(todo); }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); t.Join(8000); }
        for (int pass = 0; pass < 3 && r.Count == 0; pass++)   // 0: the same application id, 1: the same file, 2: a helper of the same program (steam.exe -> steamwebhelper.exe)
            foreach (Item it in all)
            {
                Key k; lock (keys) if (!keys.TryGetValue(it.Id, out k)) continue; bool ok = false;
                if (pass == 0) ok = aum.Length > 0 && k.Aum == aum;
                else if (aum.Contains("_crx_") || exe.Length == 0 || k.Exe.Length == 0) continue;
                else if (pass == 1) ok = k.Sq.Length > 0 ? exe.StartsWith(k.Exe) && exe.EndsWith("\\" + k.Sq) : k.Exe == exe;
                else if (k.Sq.Length == 0 && k.Exe.EndsWith(".exe") && !exe.Contains("steamapps")) { string d = Path.GetDirectoryName(k.Exe), b = Path.GetFileNameWithoutExtension(k.Exe); ok = b.Length > 3 && exe.StartsWith(d + "\\") && Path.GetFileName(exe).StartsWith(b); }
                if (ok) { r.Add(it.Id); if (name == null) name = it.Name; }
            }
        return r.ToArray();
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SHFILEINFO { public IntPtr hIcon; public int iIcon; public uint dwAttributes; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string path, uint attr, ref SHFILEINFO fi, uint cb, uint flags);
    // the image list is asked through its COM interface: ImageList_GetIcon of the old comctl32 (this exe has no v6 manifest) cannot read the shell's list
    [ComImport, Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IImageList
    {
        [PreserveSig] int Add(IntPtr a, IntPtr b, out int pi);
        [PreserveSig] int ReplaceIcon(int i, IntPtr hicon, out int pi);
        [PreserveSig] int SetOverlayImage(int iImage, int iOverlay);
        [PreserveSig] int Replace(int i, IntPtr a, IntPtr b);
        [PreserveSig] int AddMasked(IntPtr a, int crMask, out int pi);
        [PreserveSig] int Draw(IntPtr pimldp);
        [PreserveSig] int Remove(int i);
        [PreserveSig] int GetIcon(int i, int flags, out IntPtr picon);
    }
    [DllImport("shell32.dll", EntryPoint = "#727")] static extern int SHGetImageList(int list, ref Guid riid, out IImageList ppv);
    public static string LastErr = "";
    // a 48 px icon with its real transparency, as a data: URL (cached as PNG in %LocalAppData%\YamatoDesktop\icons)
    static readonly object iconLk = new object();
    public static string Icon(string id, string cacheDir)
    {
        Item it = Find(id); if (it == null) return "";
        return IconOf(id, it.IconPath, cacheDir);
    }
    [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(Size size, int flags, out IntPtr hbm); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)] static extern int SHCreateItemFromParsingName(string path, IntPtr bc, ref Guid iid, out IShellItemImageFactory f);
    // src = a file, or shell:AppsFolder\<application id>
    public static string IconOf(string id, string src, string cacheDir)
    {
        string file = Path.Combine(cacheDir, id + "_b.png");
        lock (iconLk) try   // one at a time: the page asks for all its icons at once, and the shell's image list fails when read from several threads together
        {
            if (!File.Exists(file))
            {
                Directory.CreateDirectory(cacheDir);
                bool ok = false;
                Thread t = new Thread(delegate()   // the shell wants a single-threaded (STA) thread for this
                {
                    try
                    {
                        Guid gf = new Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"); IShellItemImageFactory f; IntPtr hb;   // 128 px: sharp in the dock, also when it grows under the mouse
                        if (SHCreateItemFromParsingName(src, IntPtr.Zero, ref gf, out f) == 0 && f.GetImage(new Size(128, 128), 4, out hb) == 0 && hb != IntPtr.Zero)
                            try { using (Bitmap b = FromHbm(hb, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) if (b != null) { b.Save(file, System.Drawing.Imaging.ImageFormat.Png); ok = true; return; } }
                            finally { Native.DeleteObject(hb); }
                        if (src.StartsWith("shell:")) return;
                        SHFILEINFO fi = new SHFILEINFO();
                        if (SHGetFileInfo(src, 0, ref fi, (uint)Marshal.SizeOf(typeof(SHFILEINFO)), 0x4000) == IntPtr.Zero) return;   // SHGFI_SYSICONINDEX
                        Guid g = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"); IImageList il;
                        if (SHGetImageList(2, ref g, out il) != 0 || il == null) return;   // SHIL_EXTRALARGE = 48 px
                        IntPtr hi; if (il.GetIcon(fi.iIcon, 1, out hi) != 0 || hi == IntPtr.Zero) return;
                        try { using (Icon ico = System.Drawing.Icon.FromHandle(hi)) using (Bitmap bmp = ToArgb(ico)) bmp.Save(file, System.Drawing.Imaging.ImageFormat.Png); ok = true; }
                        finally { Native.DestroyIcon(hi); }
                    }
                    catch (Exception ex) { LastErr = ex.GetType().Name + ": " + ex.Message; }
                });
                t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); t.Join(4000);
                if (!ok || !File.Exists(file)) return "";
            }
            return "data:image/png;base64," + Convert.ToBase64String(File.ReadAllBytes(file));
        }
        catch (Exception) { return ""; }
    }
    // Icon.ToBitmap keeps the alpha channel only sometimes: the colour and mask bitmaps are read directly instead
    [StructLayout(LayoutKind.Sequential)] struct ICONINFO { public bool fIcon; public int x; public int y; public IntPtr hbmMask; public IntPtr hbmColor; }
    [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr h, out ICONINFO ii);
    static Bitmap ToArgb(Icon ico)
    {
        ICONINFO ii; if (!GetIconInfo(ico.Handle, out ii) || ii.hbmColor == IntPtr.Zero) return ico.ToBitmap();
        try { return FromHbm(ii.hbmColor, System.Drawing.Imaging.PixelFormat.Format32bppArgb) ?? ico.ToBitmap(); }   // null = an old icon without alpha: the mask is used by ToBitmap
        finally { Native.DeleteObject(ii.hbmColor); if (ii.hbmMask != IntPtr.Zero) Native.DeleteObject(ii.hbmMask); }
    }
    // a 32-bit bitmap with its alpha channel (Bitmap.FromHbitmap drops it); null when it has none
    static Bitmap FromHbm(IntPtr hbm, System.Drawing.Imaging.PixelFormat fmt)
    {
            using (Bitmap col = Bitmap.FromHbitmap(hbm))
            {
                int w = col.Width, h = col.Height;
                System.Drawing.Imaging.BitmapData bd = col.LockBits(new Rectangle(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.ReadOnly, col.PixelFormat);
                try
                {
                    if (System.Drawing.Image.GetPixelFormatSize(col.PixelFormat) != 32) return null;
                    byte[] px = new byte[w * 4 * h];   // rows top to bottom (the stride of a bottom-up bitmap is negative)
                    for (int y = 0; y < h; y++) Marshal.Copy(new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride), px, y * w * 4, w * 4);
                    bool anyAlpha = false; for (int i = 3; i < px.Length; i += 4) if (px[i] != 0) { anyAlpha = true; break; }
                    if (!anyAlpha) return null;
                    Bitmap res = new Bitmap(w, h, fmt);
                    System.Drawing.Imaging.BitmapData rd = res.LockBits(new Rectangle(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.WriteOnly, fmt);
                    for (int y = 0; y < h; y++) Marshal.Copy(px, y * w * 4, new IntPtr(rd.Scan0.ToInt64() + (long)y * rd.Stride), w * 4);
                    res.UnlockBits(rd);
                    return res;
                }
                finally { col.UnlockBits(bd); }
            }
    }
}

static class EqApo
{
    public static readonly int[] Hz = { 31, 62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000 };
    const string OurFile = "yamato-eq.txt", IncludeLine = "Include: yamato-eq.txt", OffMark = "# off: ";
    static readonly object lk = new object();

    static string ConfigDir()
    {
        string p = null;
        try
        {
            using (RegistryKey b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (RegistryKey k = b.OpenSubKey(@"SOFTWARE\EqualizerAPO"))
                if (k != null) p = k.GetValue("InstallPath") as string;
        }
        catch (Exception) { }
        if (string.IsNullOrEmpty(p)) p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "EqualizerAPO");
        string cfg = Path.Combine(p, "config");
        return File.Exists(Path.Combine(cfg, "config.txt")) ? cfg : null;
    }

    static double[] ReadGains(string file, out bool on)
    {
        double[] g = new double[Hz.Length]; on = false;
        try
        {
            if (!File.Exists(file)) return g;
            foreach (string line in File.ReadAllLines(file))
            {
                string rest;
                if (line.StartsWith("GraphicEQ:")) { on = true; rest = line.Substring(10); }
                else if (line.StartsWith(OffMark)) rest = line.Substring(OffMark.Length);   // switched off: the bands are kept as a comment
                else continue;
                string[] parts = rest.Split(';');
                for (int i = 0; i < parts.Length && i < g.Length; i++)
                {
                    string[] fv = parts[i].Trim().Split(' ');
                    double v; if (fv.Length == 2 && double.TryParse(fv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) g[i] = v;
                }
            }
        }
        catch (Exception) { }
        return g;
    }

    static string Json(bool installed, bool writable, bool included, bool on, double[] g, string err)
    {
        StringBuilder sb = new StringBuilder("{\"installed\":" + (installed ? "true" : "false") + ",\"writable\":" + (writable ? "true" : "false") + ",\"included\":" + (included ? "true" : "false") + ",\"on\":" + (on ? "true" : "false") + ",\"g\":[");
        for (int i = 0; i < g.Length; i++) { if (i > 0) sb.Append(','); sb.Append(g[i].ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)); }
        sb.Append(']');
        if (err != null) sb.Append(",\"err\":\"" + err + "\"");
        sb.Append('}');
        return sb.ToString();
    }

    static bool CanWrite(string dir)
    {
        try { string t = Path.Combine(dir, ".yd-write-test"); File.WriteAllText(t, "x"); File.Delete(t); return true; } catch (Exception) { return false; }
    }

    public static string Handle(bool post, string body) { return HandleIn(ConfigDir(), post, body); }

    // dir = Equalizer APO's config folder (a test passes a temporary one)
    public static string HandleIn(string dir, bool post, string body)
    {
        lock (lk)
        {
            if (dir == null) return Json(false, false, false, false, new double[Hz.Length], null);
            string ours = Path.Combine(dir, OurFile), main = Path.Combine(dir, "config.txt");
            bool included = false;
            try { foreach (string line in File.ReadAllLines(main)) if (line.Trim().Equals(IncludeLine, StringComparison.OrdinalIgnoreCase)) included = true; } catch (Exception) { }
            bool on; double[] g = ReadGains(ours, out on);
            if (!post) return Json(true, CanWrite(dir), included, on, g, null);

            // POST: only numbers come from the page, clamped to -15..+15 dB
            Match mo = Regex.Match(body ?? "", "\"on\"\\s*:\\s*(true|false)");
            Match mg = Regex.Match(body ?? "", "\"g\"\\s*:\\s*\\[([^\\]]*)\\]");
            if (mo.Success) on = mo.Groups[1].Value == "true";
            if (mg.Success)
            {
                string[] vs = mg.Groups[1].Value.Split(',');
                for (int i = 0; i < vs.Length && i < g.Length; i++)
                {
                    double v; if (double.TryParse(vs[i].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) g[i] = Math.Max(-15, Math.Min(15, Math.Round(v, 1)));
                }
            }
            try
            {
                StringBuilder f = new StringBuilder("# Yamato Desktop equalizer (written by the app; change it in Yamato Desktop -> Sound)\r\n");
                StringBuilder bands = new StringBuilder();
                for (int i = 0; i < Hz.Length; i++) { if (i > 0) bands.Append("; "); bands.Append(Hz[i] + " " + g[i].ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)); }
                if (on)
                {
                    double max = 0; foreach (double v in g) if (v > max) max = v;
                    if (max > 0) f.Append("Preamp: -" + max.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " dB\r\n");   // no clipping when bands go up
                    f.Append("GraphicEQ: " + bands + "\r\n");
                }
                else f.Append(OffMark + bands + "\r\n");
                File.WriteAllText(ours, f.ToString());
                if (!included) { File.AppendAllText(main, "\r\n" + IncludeLine + "\r\n"); included = true; }
                return Json(true, true, included, on, g, null);
            }
            catch (UnauthorizedAccessException) { return Json(true, false, included, on, g, "no-access"); }
            catch (Exception) { return Json(true, false, included, on, g, "write-failed"); }
        }
    }
}

// Release 1.4 part 28: what the Workshop widgets may CHANGE on the computer: the mouse speed (1-20) and the screen brightness (0-100; a laptop panel, through WMI).
// GET -> {"ok":true,"v":N} or {"ok":false,"err":"..."}, POST {"v":N} sets and answers the same way. Only a number is ever put into a command.
static class SysCtl
{
    const uint SPI_GETMOUSESPEED = 0x70, SPI_SETMOUSESPEED = 0x71, SPIF_SAVE = 3;   // SPIF_UPDATEINIFILE | SPIF_SENDCHANGE
    static int briCache = -1, briMode = 0; static DateTime briAt = DateTime.MinValue; static readonly object briLock = new object();

    public static string Mouse(string method, string json)
    {
        int v;
        if (method == "POST")
        {
            Match m = Regex.Match(json ?? "", "\"v\"\\s*:\\s*(\\d{1,2})");
            if (!m.Success) return "{\"ok\":false,\"err\":\"bad\"}";
            int n = int.Parse(m.Groups[1].Value);
            if (n < 1 || n > 20) return "{\"ok\":false,\"err\":\"range\"}";
            if (!Native.SpiSetPtr(SPI_SETMOUSESPEED, 0, (IntPtr)n, SPIF_SAVE)) return "{\"ok\":false,\"err\":\"failed\"}";
        }
        if (!Native.SpiGetInt(SPI_GETMOUSESPEED, 0, out v, 0)) return "{\"ok\":false,\"err\":\"failed\"}";
        return "{\"ok\":true,\"v\":" + v.ToString() + "}";
    }

    // PowerShell with a FIXED script text (the only variable part is a number 0-100); null when it fails or takes too long
    static string Ps(string script, int ms)
    {
        try
        {
            ProcessStartInfo pi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + script + "\"");
            pi.UseShellExecute = false; pi.CreateNoWindow = true; pi.WindowStyle = ProcessWindowStyle.Hidden; pi.RedirectStandardOutput = true; pi.RedirectStandardError = true;
            using (Process p = Process.Start(pi))
            {
                System.Threading.Tasks.Task<string> t = p.StandardOutput.ReadToEndAsync();
                if (!p.WaitForExit(ms)) { try { p.Kill(); } catch (Exception) { } return null; }
                if (!t.Wait(2000)) return null;
                return p.ExitCode == 0 ? t.Result : null;
            }
        }
        catch (Exception) { return null; }
    }

    public static string Brightness(string method, string json)
    {
        lock (briLock)
        {
            if (method == "POST")
            {
                Match m = Regex.Match(json ?? "", "\"v\"\\s*:\\s*(\\d{1,3})");
                if (!m.Success) return "{\"ok\":false,\"err\":\"bad\"}";
                int n = int.Parse(m.Groups[1].Value);
                if (n > 100) return "{\"ok\":false,\"err\":\"range\"}";
                bool done = false;
                if (briMode != 2) done = Ps("(Get-WmiObject -Namespace root/WMI -Class WmiMonitorBrightnessMethods).WmiSetBrightness(1," + n.ToString() + ")", 10000) != null;   // a laptop panel
                if (done) briMode = 1;
                else if (DdcBri.Set(n)) { done = true; briMode = 2; }   // an external monitor (DDC/CI)
                if (!done) return "{\"ok\":false,\"err\":\"unsupported\"}";
                briCache = n; briAt = DateTime.UtcNow;
                return "{\"ok\":true,\"v\":" + n.ToString() + "}";
            }
            if (briCache >= 0 && (DateTime.UtcNow - briAt).TotalSeconds < 20) return "{\"ok\":true,\"v\":" + briCache.ToString() + "}";   // a PowerShell start is not cheap: the answer is kept for 20 s
            if (briCache < 0 && briMode == -1 && (DateTime.UtcNow - briAt).TotalSeconds < 60) return "{\"ok\":false,\"err\":\"unsupported\"}";   // nothing answered a moment ago: do not start PowerShell on every poll
            int v = -1;
            if (briMode != 2) { string o = Ps("(Get-WmiObject -Namespace root/WMI -Class WmiMonitorBrightness).CurrentBrightness", 10000); int t; if (o != null && int.TryParse(o.Trim(), out t) && t >= 0 && t <= 100) { v = t; briMode = 1; } }
            if (v < 0) { v = DdcBri.Get(); if (v >= 0) briMode = 2; }
            if (v < 0) { briMode = -1; briCache = -1; briAt = DateTime.UtcNow; return "{\"ok\":false,\"err\":\"unsupported\"}"; }
            briCache = v; briAt = DateTime.UtcNow;
            return "{\"ok\":true,\"v\":" + v.ToString() + "}";
        }
    }
}

static class YtLib
{
    static readonly object lk = new object();
    static string st = "idle", msg = "", file = "", title = "", note = "";
    static int pct;
    static Process cur; static bool cancelled;
    const string YTDLP_URL = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
    const string YTDLP_SUMS = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/SHA2-256SUMS";
    const string FF_NAME = "ffmpeg-master-latest-win64-gpl.zip";
    const string FF_URL = "https://github.com/yt-dlp/FFmpeg-Builds/releases/latest/download/ffmpeg-master-latest-win64-gpl.zip";
    const string FF_SUMS = "https://github.com/yt-dlp/FFmpeg-Builds/releases/latest/download/checksums.sha256";

    static string J(string s)
    {
        if (s == null) return "";
        StringBuilder b = new StringBuilder();
        foreach (char ch in s) { if (ch == '\\' || ch == '"') { b.Append('\\'); b.Append(ch); } else if (ch < 32) b.Append(' '); else b.Append(ch); }
        return b.ToString();
    }
    public static string StatusJson()
    {
        lock (lk) { return "{\"st\":\"" + st + "\",\"pct\":" + pct.ToString() + ",\"msg\":\"" + J(msg) + "\",\"f\":\"" + J(file) + "\",\"title\":\"" + J(title) + "\",\"note\":\"" + J(note) + "\"}"; }
    }
    static void SetMsg(string m) { lock (lk) { msg = m; pct = 0; } }
    static void SetPct(int p) { lock (lk) { pct = p; } }
    static void Fail(string m) { lock (lk) { st = "err"; msg = m; } }
    static bool IsCancelled() { lock (lk) { return cancelled; } }

    // a clean watch link or null (only youtube.com / youtu.be, one video, playlists and tracking parameters are dropped)
    public static string UrlOk(string u)
    {
        if (u == null) return null;
        u = u.Trim(); if (u.Length == 0 || u.Length > 300) return null;
        Uri x; if (!Uri.TryCreate(u, UriKind.Absolute, out x)) return null;
        if (x.Scheme != "https" && x.Scheme != "http") return null;
        string h = x.Host.ToLowerInvariant(), vid = null;
        bool yt = h == "youtube.com" || h == "www.youtube.com" || h == "m.youtube.com" || h == "music.youtube.com", yb = h == "youtu.be" || h == "www.youtu.be";
        if (!yt && !yb) return null;
        if (yb) vid = x.AbsolutePath.Trim('/').Split('/')[0];
        else if (x.AbsolutePath == "/watch") { Match qm = Regex.Match(x.Query, "[?&]v=([A-Za-z0-9_-]{6,20})(&|$)"); if (qm.Success) vid = qm.Groups[1].Value; }
        else { Match pm = Regex.Match(x.AbsolutePath, "^/(shorts|live|embed|v)/([A-Za-z0-9_-]{6,20})"); if (pm.Success) vid = pm.Groups[2].Value; }
        if (vid == null || !Regex.IsMatch(vid, "^[A-Za-z0-9_-]{6,20}$")) return null;
        return "https://www.youtube.com/watch?v=" + vid;
    }

    // POST /__yt/start  body {"url":"...","q":1080}
    public static string Start(string dataDir, string json)
    {
        Match um = Regex.Match(json ?? "", "\"url\"\\s*:\\s*\"([^\"\\\\]*)\"");
        string u = um.Success ? UrlOk(um.Groups[1].Value) : null;
        if (u == null) return "{\"ok\":false,\"err\":\"bad-url\"}";
        int q = 1080; Match qm = Regex.Match(json, "\"q\"\\s*:\\s*(\\d+)");
        if (qm.Success) int.TryParse(qm.Groups[1].Value, out q);
        if (q != 480 && q != 720 && q != 1080 && q != 1440) q = 1080;
        lock (lk)
        {
            if (st == "run") return "{\"ok\":false,\"err\":\"busy\"}";
            st = "run"; pct = 0; msg = ""; file = ""; title = ""; note = ""; cancelled = false;
        }
        Thread t = new Thread(delegate()
        {
            try { Job(dataDir, u, q); }
            catch (Exception ex) { if (IsCancelled()) Fail("cancelled"); else Fail("failed: " + ex.Message); }
        });
        t.IsBackground = true; t.Start();
        return "{\"ok\":true}";
    }
    // POST /__yt/find  body {"q":"artist - title"}  ->  {"ok":true,"id":"...","dur":123,"author":"...","title":"..."} or {"ok":false,"err":"..."}
    // yt-dlp "ytsearch1:" looks the track up and prints its data; nothing is downloaded. It uses the yt-dlp that the YouTube wallpapers installed (none yet -> "no-ytdlp").
    public static string Find(string dataDir, string json)
    {
        Match qm = Regex.Match(json ?? "", "\"q\"\\s*:\\s*\"([^\"\\\\]*)\"");
        if (!qm.Success) return "{\"ok\":false,\"err\":\"bad-query\"}";
        string q = qm.Groups[1].Value.Trim();
        if (q.Length < 2 || q.Length > 150) return "{\"ok\":false,\"err\":\"bad-query\"}";
        string bin = Path.Combine(dataDir, "bin");
        string exe = FindExe("yt-dlp.exe", bin);
        if (exe == null) return "{\"ok\":false,\"err\":\"no-ytdlp\"}";
        string args = "--no-playlist --no-warnings --no-cache-dir --encoding utf-8 --socket-timeout 10 --playlist-items 1" + FindRuntimes(bin)
            + " --print " + Q("YDS|%(id)s|%(duration)s|%(channel)s|%(title)s") + " -- " + Q("ytsearch1:" + q);
        string fid = "", fdur = "0", fauthor = "", ftitle = "";
        int code = Run(exe, args, 30000, delegate(string line)
        {
            line = line.TrimEnd('\r', '\n');
            if (!line.StartsWith("YDS|")) return;
            string[] parts = line.Split(new char[] { '|' }, 5);
            if (parts.Length < 5) return;
            fid = parts[1].Trim(); fdur = parts[2].Trim(); fauthor = parts[3].Trim(); ftitle = parts[4].Trim();
        }, false);
        if (code != 0 || !Regex.IsMatch(fid, "^[A-Za-z0-9_-]{11}$")) return "{\"ok\":false,\"err\":\"not-found\"}";
        int dur; if (!int.TryParse(fdur, out dur) || dur < 0 || dur > 86400) dur = 0;
        if (fauthor == "NA") fauthor = "";
        if (fauthor.Length > 80) fauthor = fauthor.Substring(0, 80);
        if (ftitle.Length > 160) ftitle = ftitle.Substring(0, 160);
        return "{\"ok\":true,\"id\":\"" + fid + "\",\"dur\":" + dur.ToString() + ",\"author\":\"" + J(fauthor) + "\",\"title\":\"" + J(ftitle) + "\"}";
    }
    public static void Cancel()
    {
        Process p; lock (lk) { cancelled = true; p = cur; }
        if (p != null) KillTree(p);
    }
    static void KillTree(Process p)
    {
        try
        {
            ProcessStartInfo pi = new ProcessStartInfo("taskkill", "/f /t /pid " + p.Id.ToString());
            pi.UseShellExecute = false; pi.CreateNoWindow = true;
            using (Process k = Process.Start(pi)) { k.WaitForExit(5000); }
        }
        catch (Exception) { }
        try { if (!p.HasExited) p.Kill(); } catch (Exception) { }
    }

    static string Q(string s) { return "\"" + (s ?? "").Replace("\"", "\\\"") + "\""; }

    internal static string FindExe(string name, string bin)   // 1.5: also used by VidCrop
    {
        try
        {
            string own = Path.Combine(bin, name); if (File.Exists(own)) return own;
            string bd = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name); if (File.Exists(bd)) return bd;
            string env = Environment.GetEnvironmentVariable("PATH");
            if (env != null)
                foreach (string d0 in env.Split(';'))
                {
                    try { string d = d0.Trim().Trim('"'); if (d.Length > 0 && File.Exists(Path.Combine(d, name))) return Path.Combine(d, name); } catch (Exception) { }
                }
        }
        catch (Exception) { }
        return null;
    }
    // yt-dlp can use Deno / Node to solve the YouTube player scripts. Only an INSTALLED one is passed (nothing is downloaded for it).
    static string FindRuntimes(string bin)
    {
        StringBuilder b = new StringBuilder();
        try
        {
            string up = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string deno = FindExe("deno.exe", bin);
            if (deno == null) foreach (string c in new string[] { Path.Combine(up, ".deno\\bin\\deno.exe"), Path.Combine(la, "Microsoft\\WinGet\\Links\\deno.exe") }) if (File.Exists(c)) { deno = c; break; }
            if (deno != null) b.Append(" --js-runtimes " + Q("deno:" + deno));
            string node = FindExe("node.exe", bin);
            if (node == null) { string c2 = Path.Combine(pf, "nodejs\\node.exe"); if (File.Exists(c2)) node = c2; }
            if (node != null) b.Append(" --js-runtimes " + Q("node:" + node));
        }
        catch (Exception) { }
        return b.ToString();
    }

    static void Download(string url, string dest, long max, bool report)
    {
        try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 768 | 192); } catch (Exception) { }
        HttpWebRequest rq = (HttpWebRequest)WebRequest.Create(url);
        rq.UserAgent = "YamatoDesktop"; rq.Timeout = 30000; rq.ReadWriteTimeout = 30000;
        using (HttpWebResponse rs = (HttpWebResponse)rq.GetResponse())
        using (Stream s = rs.GetResponseStream())
        using (FileStream fs = new FileStream(dest, FileMode.Create, FileAccess.Write))
        {
            long total = rs.ContentLength, got = 0; byte[] buf = new byte[65536]; int n, last = -1;
            while ((n = s.Read(buf, 0, buf.Length)) > 0)
            {
                if (IsCancelled()) throw new Exception("cancelled");
                got += n; if (got > max) throw new Exception("too-big");
                fs.Write(buf, 0, n);
                if (report && total > 0) { int p = (int)(got * 100 / total); if (p != last) { last = p; SetPct(p); } }
            }
        }
    }
    static string DownloadText(string url)
    {
        string tmp = Path.GetTempFileName();
        try { Download(url, tmp, 2000000L, false); return File.ReadAllText(tmp, Encoding.UTF8); }
        finally { try { File.Delete(tmp); } catch (Exception) { } }
    }
    static string Sha(string path)
    {
        using (FileStream fs = File.OpenRead(path))
        using (System.Security.Cryptography.SHA256 h = System.Security.Cryptography.SHA256.Create())
        {
            byte[] d = h.ComputeHash(fs); StringBuilder b = new StringBuilder();
            foreach (byte x in d) b.Append(x.ToString("x2"));
            return b.ToString();
        }
    }
    static string SumFor(string sums, string name)
    {
        foreach (string line in sums.Split('\n'))
        {
            Match m = Regex.Match(line.Trim(), "^([0-9a-fA-F]{64})\\s+\\*?(.+)$");
            if (m.Success && m.Groups[2].Value.Trim() == name) return m.Groups[1].Value.ToLowerInvariant();
        }
        return null;
    }
    static void CheckSum(string path, string sums, string name)
    {
        string want = SumFor(sums, name);
        if (want == null || Sha(path) != want) { try { File.Delete(path); } catch (Exception) { } throw new Exception("bad-checksum"); }
    }

    static string GetYtDlp(string bin)
    {
        string tmp = Path.Combine(bin, "yt-dlp.new"), dst = Path.Combine(bin, "yt-dlp.exe");
        try
        {
            Download(YTDLP_URL, tmp, 120000000L, true);
            FileInfo fi = new FileInfo(tmp);
            if (fi.Length < 3000000L) throw new Exception("bad-package");
            using (FileStream fs = File.OpenRead(tmp)) { if (fs.ReadByte() != 'M' || fs.ReadByte() != 'Z') throw new Exception("bad-package"); }
            CheckSum(tmp, DownloadText(YTDLP_SUMS), "yt-dlp.exe");
            if (File.Exists(dst)) File.Delete(dst);
            File.Move(tmp, dst);
            return dst;
        }
        finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { } }
    }
    static string GetFfmpeg(string bin)
    {
        string zip = Path.Combine(bin, "ff.zip"), dst = Path.Combine(bin, "ffmpeg.exe");
        try
        {
            Download(FF_URL, zip, 450000000L, true);
            CheckSum(zip, DownloadText(FF_SUMS), FF_NAME);
            string ps = "Add-Type -AssemblyName System.IO.Compression.FileSystem; $z=[IO.Compression.ZipFile]::OpenRead('" + zip.Replace("'", "''") + "'); try { $e=$z.Entries | Where-Object { $_.FullName -like '*/bin/ffmpeg.exe' } | Select-Object -First 1; if(-not $e){ exit 3 }; [IO.Compression.ZipFileExtensions]::ExtractToFile($e,'" + dst.Replace("'", "''") + "',$true) } finally { $z.Dispose() }";
            string enc = Convert.ToBase64String(Encoding.Unicode.GetBytes(ps));
            int code = Run("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + enc, 240000, null, true);
            if (code != 0 || !File.Exists(dst) || new FileInfo(dst).Length < 1000000L) throw new Exception("unpack-failed");
            return dst;
        }
        finally { try { if (File.Exists(zip)) File.Delete(zip); } catch (Exception) { } }
    }

    // runs a program without a window; onLine gets every output line (stdout + stderr); returns the exit code (-1 = killed by the timeout)
    static int Run(string exe, string args, int timeoutMs, Action<string> onLine, bool track)
    {
        ProcessStartInfo pi = new ProcessStartInfo(exe, args);
        pi.UseShellExecute = false; pi.CreateNoWindow = true;
        pi.RedirectStandardOutput = true; pi.RedirectStandardError = true; pi.RedirectStandardInput = true;
        pi.StandardOutputEncoding = Encoding.UTF8; pi.StandardErrorEncoding = Encoding.UTF8;
        pi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
        using (Process p = Process.Start(pi))
        {
            if (track) lock (lk) { cur = p; }
            DataReceivedEventHandler h = delegate(object s, DataReceivedEventArgs e) { if (e.Data != null && onLine != null) { try { onLine(e.Data); } catch (Exception) { } } };
            p.OutputDataReceived += h; p.ErrorDataReceived += h;
            p.BeginOutputReadLine(); p.BeginErrorReadLine();
            try { p.StandardInput.Close(); } catch (Exception) { }
            if (!p.WaitForExit(timeoutMs)) { KillTree(p); lock (lk) { if (cur == p) cur = null; } return -1; }
            p.WaitForExit();
            lock (lk) { if (cur == p) cur = null; }
            return p.ExitCode;
        }
    }

    // leftovers of an earlier stop (only one job runs at a time, so anything like this is stale)
    static void Sweep(string mdir)
    {
        try
        {
            foreach (string f in Directory.GetFiles(mdir, "bg_*"))
            {
                string n = Path.GetFileName(f);
                if (Regex.IsMatch(n, "^bg_\\d+\\.f[0-9A-Za-z-]+\\.") || n.EndsWith(".part", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".ytdl", StringComparison.OrdinalIgnoreCase)) { try { File.Delete(f); } catch (Exception) { } }
            }
        }
        catch (Exception) { }
    }
    // our own copy of yt-dlp is refreshed at most once a day when it is older than a week (YouTube changes often, an old yt-dlp stops working)
    static void MaybeUpdate(string exe, string bin)
    {
        try
        {
            if (!exe.StartsWith(bin, StringComparison.OrdinalIgnoreCase)) return;
            if ((DateTime.UtcNow - File.GetLastWriteTimeUtc(exe)).TotalDays < 7) return;
            string stamp = Path.Combine(bin, "ytdlp_upd.txt");
            if (File.Exists(stamp) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(stamp)).TotalHours < 24) return;
            File.WriteAllText(stamp, DateTime.UtcNow.ToString("o"));
            SetMsg("updating");
            Run(exe, "-U", 90000, null, true);
        }
        catch (Exception) { }
    }

    static void Job(string dataDir, string u, int q)
    {
        string bin = Path.Combine(dataDir, "bin"), mdir = Path.Combine(dataDir, "media");
        Directory.CreateDirectory(bin); Directory.CreateDirectory(mdir);
        Sweep(mdir);
        string exe = FindExe("yt-dlp.exe", bin);
        if (exe == null)
        {
            SetMsg("installing");
            try { exe = GetYtDlp(bin); }
            catch (Exception ex) { Fail(IsCancelled() ? "cancelled" : (ex.Message == "bad-checksum" ? "bad-checksum" : "no-ytdlp")); return; }
        }
        else MaybeUpdate(exe, bin);
        if (IsCancelled()) { Fail("cancelled"); return; }
        string ff = FindExe("ffmpeg.exe", bin);
        if (ff == null)
        {
            SetMsg("installing-ffmpeg");
            try { ff = GetFfmpeg(bin); } catch (Exception) { ff = null; }
            if (IsCancelled()) { Fail("cancelled"); return; }
        }
        SetMsg("");
        string stamp = "bg_" + DateTime.UtcNow.Ticks.ToString(), fmt, mrg = "";
        if (ff != null)
        {
            string hq = "[height<=" + q.ToString() + "]";
            if (q <= 1080) fmt = "bv*" + hq + "[vcodec^=avc1][ext=mp4]+ba[ext=m4a]/bv*" + hq + "[ext=webm]+ba[ext=webm]/b" + hq + "/b";   // H.264 first: the lightest for the video card
            else fmt = "bv*" + hq + "[ext=webm]+ba[ext=webm]/bv*" + hq + "[ext=mp4]+ba[ext=m4a]/b" + hq + "/b";   // above 1080p YouTube has only VP9 / AV1
            mrg = " --merge-output-format webm/mp4 --ffmpeg-location " + Q(ff);
        }
        else
        {
            string pq = "[height<=" + Math.Min(q, 720).ToString() + "]";
            fmt = "b" + pq + "[ext=mp4]/b" + pq + "[ext=webm]/b[ext=mp4]/b[ext=webm]";   // no ffmpeg: only ready files with picture and sound in one
        }
        string args = "--no-playlist --no-warnings --newline --no-part --no-cache-dir --encoding utf-8 --max-filesize 1500M --socket-timeout 20 --retries 3 -f " + Q(fmt) + mrg + FindRuntimes(bin)
            + " -o " + Q(Path.Combine(mdir, stamp + ".%(ext)s")) + " --progress-template " + Q("download:YDP %(progress._percent_str)s")
            + " --print " + Q("after_move:YDF\t%(title)s\t%(filepath)s") + " --no-simulate -- " + Q(u);
        string outFile = "", outTitle = "", tail = "", errTail = "";
        double lastP = 0; int idx = 0, streams = ff != null ? 2 : 1;
        int code = Run(exe, args, 3600000, delegate(string line)
        {
            line = line.TrimEnd('\r', '\n');
            Match m = Regex.Match(line.Trim(), "^YDP\\s+([0-9.]+)%");
            if (m.Success)
            {
                double p; if (!double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out p)) return;
                if (p + 30 < lastP) idx++;   // the next stream (video, then sound) starts again from 0
                lastP = p;
                SetPct(Math.Min(99, (int)((Math.Min(idx, streams - 1) * 100.0 + p) / streams)));
            }
            else if (line.StartsWith("YDF\t"))
            {
                string[] parts = line.Split('\t');
                if (parts.Length >= 3) { outTitle = parts[1].Length > 120 ? parts[1].Substring(0, 120) : parts[1]; outFile = Path.GetFileName(parts[2].Trim()); }
            }
            else if (line.Trim().Length > 0)
            {
                string t = line.Trim(); if (t.Length > 160) t = t.Substring(t.Length - 160);
                tail = t; if (t.StartsWith("ERROR", StringComparison.OrdinalIgnoreCase)) errTail = t;
            }
        }, true);
        string dir = mdir;
        if (code == 0 && outFile.Length == 0)
        {
            try { foreach (string f in Directory.GetFiles(dir, stamp + ".*")) { string n = Path.GetFileName(f); if (Regex.IsMatch(n, "^bg_\\d+\\.(mp4|webm)$")) { outFile = n; break; } } } catch (Exception) { }
        }
        bool ok = code == 0 && !IsCancelled() && Regex.IsMatch(outFile, "^bg_\\d+\\.(mp4|webm)$") && File.Exists(Path.Combine(dir, outFile));
        if (!ok)
        {
            try { foreach (string f in Directory.GetFiles(dir, stamp + ".*")) { try { File.Delete(f); } catch (Exception) { } } } catch (Exception) { }
            if (IsCancelled()) { Fail("cancelled"); return; }
            string why = errTail.Length > 0 ? errTail : tail;
            if (why.IndexOf("larger than", StringComparison.OrdinalIgnoreCase) >= 0) Fail("too-big");
            else if (Regex.IsMatch(why, "(?i)js runtime|javascript runtime|n challenge|signature solving|only images")) Fail("no-js");
            else if (why.IndexOf("Sign in to confirm", StringComparison.OrdinalIgnoreCase) >= 0) Fail("signin");
            else Fail(why.Length > 0 ? "failed: " + why : "failed");
            return;
        }
        lock (lk) { st = "done"; pct = 100; file = outFile; title = outTitle; msg = ""; note = ff == null ? "noffmpeg" : ""; }
    }
}

// Release 1.4 part 5: WALLPAPER ENGINE IMPORT. Lets people put their favourite Wallpaper Engine wallpapers into this program.
// What is read from the disk: only on a button press the host looks into the Steam libraries for Wallpaper Engine folders (workshop\content\431960 and the
// projects folder of Wallpaper Engine), reads each project.json (title, type, file, preview) and the preview picture. Nothing is sent to the internet.
// "Add" COPIES one wallpaper (video: the video file; web: the whole folder; scene / application: only project.json + preview picture) into
// %LOCALAPPDATA%\YamatoDesktop\we\w<12 hex>\ and shows it from http://127.0.0.1:<port>/we/<id>/<file> (see Serve). The page never sends a path: a wallpaper found
// by the scan is named by a key, a wallpaper dropped by hand is uploaded file by file (Upload). A web wallpaper is somebody else's JavaScript: it is shown in a
// SANDBOXED frame (no allow-same-origin) and every /we/ page also carries "Content-Security-Policy: sandbox allow-scripts", so it can not call the /__ endpoints of this host.
static class WeLib
{
    static readonly object lk = new object();
    static readonly Dictionary<string, string> known = new Dictionary<string, string>();   // key -> folder, filled by the last scan
    static readonly Dictionary<string, long> upBytes = new Dictionary<string, long>();     // id -> bytes uploaded by hand
    static readonly Dictionary<string, int> upCount = new Dictionary<string, int>();
    static string jobSt = "idle", jobMsg = "", jobId = "";
    static int jobN, jobOf; static long jobBytes;
    const long MAX_FILE = 1610612736L, MAX_TOTAL = 3221225472L;
    const int MAX_FILES = 6000;
    static readonly char[] BadName = new char[] { '\\', ':', '*', '?', '"', '<', '>', '|' };

    public static string WeDir(string dataDir) { return Path.Combine(dataDir, "we"); }
    public static bool IdOk(string id) { return id != null && Regex.IsMatch(id, "^w[0-9a-f]{12}$"); }

    // file types that may be copied / served; anything else (exe, dll, bat, ...) never is
    public static string Mime(string name)
    {
        switch (Path.GetExtension(name).ToLowerInvariant())
        {
            case ".html": case ".htm": return "text/html; charset=utf-8";
            case ".js": case ".mjs": return "application/javascript; charset=utf-8";
            case ".css": return "text/css; charset=utf-8";
            case ".json": return "application/json; charset=utf-8";
            case ".txt": case ".glsl": case ".frag": case ".vert": case ".mtl": case ".obj": return "text/plain; charset=utf-8";
            case ".xml": return "text/xml; charset=utf-8";
            case ".svg": return "image/svg+xml";
            case ".png": return "image/png";
            case ".jpg": case ".jpeg": return "image/jpeg";
            case ".gif": return "image/gif";
            case ".webp": return "image/webp";
            case ".bmp": return "image/bmp";
            case ".ico": return "image/x-icon";
            case ".mp4": case ".m4v": return "video/mp4";
            case ".webm": return "video/webm";
            case ".ogv": return "video/ogg";
            case ".mov": return "video/quicktime";
            case ".ogg": case ".opus": return "audio/ogg";
            case ".mp3": return "audio/mpeg";
            case ".wav": return "audio/wav";
            case ".flac": return "audio/flac";
            case ".m4a": case ".aac": return "audio/mp4";
            case ".woff": return "font/woff";
            case ".woff2": return "font/woff2";
            case ".ttf": return "font/ttf";
            case ".otf": return "font/otf";
            case ".wasm": return "application/wasm";
            case ".glb": case ".gltf": case ".bin": case ".hdr": case ".ktx2": case ".dds": case ".fbx": return "application/octet-stream";
        }
        return null;
    }

    // a relative path with "/" only: no "..", no drive, no device names, no odd characters, at most 12 levels
    public static bool RelOk(string rel)
    {
        if (rel == null || rel.Length == 0 || rel.Length > 200) return false;
        string[] seg = rel.Split('/');
        if (seg.Length > 12) return false;
        foreach (string s in seg)
        {
            if (s.Length == 0 || s.Length > 100 || s == "." || s == ".." || s.IndexOfAny(BadName) >= 0 || s.EndsWith(".") || s.EndsWith(" ")) return false;
            foreach (char ch in s) { if (ch < 32) return false; }
            string b = s; int dot = b.IndexOf('.'); if (dot >= 0) b = b.Substring(0, dot);
            if (Regex.IsMatch(b, "^(con|prn|aux|nul|com[0-9]|lpt[0-9])$", RegexOptions.IgnoreCase)) return false;
        }
        return true;
    }

    static string Esc(string s)
    {
        if (s == null) return "";
        StringBuilder b = new StringBuilder(s.Length + 16);
        foreach (char ch in s)
        {
            if (ch == '"') b.Append("\\\"");
            else if (ch == '\\') b.Append("\\\\");
            else if (ch < 32) b.Append(' ');
            else b.Append(ch);
        }
        return b.ToString();
    }

    static string Key(string dir)
    {
        using (System.Security.Cryptography.SHA1 sha = System.Security.Cryptography.SHA1.Create())
        {
            byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(dir.ToLowerInvariant()));
            StringBuilder sb = new StringBuilder("w");
            for (int i = 0; i < 6; i++) sb.Append(h[i].ToString("x2"));
            return sb.ToString();
        }
    }

    static void AddLib(List<string> libs, string p)
    {
        try
        {
            if (string.IsNullOrEmpty(p)) return;
            string f = Path.GetFullPath(p.Replace('/', '\\')).TrimEnd('\\');
            foreach (string x in libs) { if (string.Equals(x, f, StringComparison.OrdinalIgnoreCase)) return; }
            if (Directory.Exists(f)) libs.Add(f);
        }
        catch (Exception) { }
    }

    // Steam folders (registry + the usual places) and every library listed in libraryfolders.vdf
    static List<string> Libraries()
    {
        List<string> steam = new List<string>(), libs = new List<string>();
        try { string p = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string; if (!string.IsNullOrEmpty(p)) AddLib(steam, p); } catch (Exception) { }
        try { string p = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string; if (!string.IsNullOrEmpty(p)) AddLib(steam, p); } catch (Exception) { }
        AddLib(steam, @"C:\Program Files (x86)\Steam"); AddLib(steam, @"C:\Program Files\Steam");
        foreach (string s in steam) AddLib(libs, s);
        foreach (string s in steam)
        {
            try
            {
                string vdf = Path.Combine(s, @"steamapps\libraryfolders.vdf");
                if (!File.Exists(vdf)) continue;
                string txt = File.ReadAllText(vdf);
                foreach (Match m in Regex.Matches(txt, "\"path\"\\s+\"([^\"]+)\"")) AddLib(libs, m.Groups[1].Value.Replace("\\\\", "\\"));
            }
            catch (Exception) { }
        }
        return libs;
    }

    // GET /__we/scan: every wallpaper folder of Wallpaper Engine that has a project.json (raw text, cut to 64 KB; the page reads it)
    public static string Scan()
    {
        List<string> libs = Libraries();
        Dictionary<string, string> found = new Dictionary<string, string>();
        StringBuilder sb = new StringBuilder(); bool first = true; int n = 0;
        sb.Append("{\"ok\":true,\"libs\":").Append(libs.Count).Append(",\"items\":[");
        foreach (string lib in libs)
        {
            string[][] roots = new string[][] {
                new string[] { Path.Combine(lib, @"steamapps\workshop\content\431960"), "workshop" },
                new string[] { Path.Combine(lib, @"steamapps\common\wallpaper_engine\projects\myprojects"), "mine" },
                new string[] { Path.Combine(lib, @"steamapps\common\wallpaper_engine\projects\defaultprojects"), "default" } };
            foreach (string[] rt in roots)
            {
                string[] dirs; try { dirs = Directory.GetDirectories(rt[0]); } catch (Exception) { continue; }
                foreach (string d in dirs)
                {
                    if (n >= 800 || sb.Length > 30000000) break;
                    try
                    {
                        string pj = Path.Combine(d, "project.json"); FileInfo fi = new FileInfo(pj);
                        if (!fi.Exists || fi.Length > 65536) continue;
                        string txt = File.ReadAllText(pj).Trim();
                        if (txt.Length < 2 || txt[0] != '{') continue;
                        string key = Key(d); if (found.ContainsKey(key)) continue;
                        found[key] = d;
                        if (!first) sb.Append(","); first = false; n++;
                        sb.Append("{\"k\":\"").Append(key).Append("\",\"s\":\"").Append(rt[1]).Append("\",\"d\":\"").Append(Esc(Path.GetFileName(d))).Append("\",\"j\":\"").Append(Esc(txt)).Append("\"}");
                    }
                    catch (Exception) { }
                }
            }
        }
        sb.Append("]}");
        lock (lk) { known.Clear(); foreach (KeyValuePair<string, string> kv in found) known[kv.Key] = kv.Value; }
        return sb.ToString();
    }

    static byte[] ReadPreview(string dir, string name, out string mime)
    {
        mime = null;
        if (name == null || !RelOk(name)) return null;
        string m = Mime(name); if (m == null || !m.StartsWith("image/")) return null;
        try
        {
            string root = Path.GetFullPath(dir) + "\\", p = Path.GetFullPath(Path.Combine(dir, name.Replace('/', '\\')));
            if (!p.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return null;
            FileInfo fi = new FileInfo(p); if (!fi.Exists || fi.Length > 12582912L) return null;
            mime = m; return File.ReadAllBytes(p);
        }
        catch (Exception) { mime = null; return null; }
    }

    // preview picture of a wallpaper found by the scan (key) or of an imported one (id)
    public static byte[] Thumb(string dataDir, string key, string id, string name, out string mime)
    {
        mime = null;
        if (key != null && IdOk(key)) { string dir; lock (lk) { if (!known.TryGetValue(key, out dir)) return null; } return ReadPreview(dir, name, out mime); }
        if (id != null && IdOk(id)) return ReadPreview(Path.Combine(WeDir(dataDir), id), name, out mime);
        return null;
    }

    static void AddAll(string root, string rel, List<string> files, int depth)
    {
        if (depth > 8 || files.Count > MAX_FILES) return;
        string cur = rel.Length == 0 ? root : Path.Combine(root, rel.Replace('/', '\\'));
        try
        {
            foreach (string f in Directory.GetFiles(cur)) files.Add(rel.Length == 0 ? Path.GetFileName(f) : rel + "/" + Path.GetFileName(f));
            foreach (string d in Directory.GetDirectories(cur)) AddAll(root, rel.Length == 0 ? Path.GetFileName(d) : rel + "/" + Path.GetFileName(d), files, depth + 1);
        }
        catch (Exception) { }
    }

    // POST /__we/import?k=&t=&f=&p=   (t = type, f = main file, p = preview, all read by the page from project.json; checked again here). One job at a time.
    public static string StartImport(string dataDir, string key, string type, string file, string prev)
    {
        string dir;
        lock (lk)
        {
            if (!IdOk(key) || !known.TryGetValue(key, out dir)) return "{\"ok\":false,\"err\":\"unknown\"}";
            if (jobSt == "run") return "{\"ok\":false,\"err\":\"busy\"}";
            if (file.Length > 0 && !RelOk(file)) return "{\"ok\":false,\"err\":\"file\"}";
            if (prev.Length > 0 && !RelOk(prev)) return "{\"ok\":false,\"err\":\"preview\"}";
            jobSt = "run"; jobMsg = ""; jobId = key; jobN = 0; jobOf = 0; jobBytes = 0;
        }
        string dest = Path.Combine(WeDir(dataDir), key), srcDir = dir, t = type, f = file, p = prev, k = key;
        Thread th = new Thread(delegate () { CopyJob(srcDir, dest, k, t, f, p); });
        th.IsBackground = true; th.Start();
        return "{\"ok\":true}";
    }

    static void CopyJob(string src, string dest, string key, string type, string file, string prev)
    {
        try
        {
            List<string> want = new List<string>(); want.Add("project.json");
            if (prev.Length > 0) want.Add(prev);
            if (type == "web") AddAll(src, "", want, 0);
            else if (type == "video" && file.Length > 0) want.Add(file);
            Dictionary<string, bool> seen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            List<string> files = new List<string>(); long total = 0;
            string srcRoot = Path.GetFullPath(src) + "\\";
            foreach (string rel in want)
            {
                if (seen.ContainsKey(rel) || !RelOk(rel) || Mime(rel) == null) continue;
                seen[rel] = true;
                string sp = Path.GetFullPath(Path.Combine(src, rel.Replace('/', '\\')));
                if (!sp.StartsWith(srcRoot, StringComparison.OrdinalIgnoreCase)) continue;
                FileInfo fi = new FileInfo(sp); if (!fi.Exists || fi.Length > MAX_FILE) continue;
                total += fi.Length; files.Add(rel);
            }
            if (total > MAX_TOTAL) { lock (lk) { jobSt = "err"; jobMsg = "too big"; } return; }
            lock (lk) { jobOf = files.Count; }
            if (Directory.Exists(dest)) Directory.Delete(dest, true);
            Directory.CreateDirectory(dest);
            string destRoot = Path.GetFullPath(dest) + "\\";
            foreach (string rel in files)
            {
                string sp = Path.Combine(src, rel.Replace('/', '\\')), dp = Path.GetFullPath(Path.Combine(dest, rel.Replace('/', '\\')));
                if (!dp.StartsWith(destRoot, StringComparison.OrdinalIgnoreCase)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(dp));
                File.Copy(sp, dp, true);
                long len = new FileInfo(dp).Length;
                lock (lk) { jobN++; jobBytes += len; }
            }
            lock (lk) { jobSt = "done"; }
        }
        catch (Exception ex)
        {
            try { if (Directory.Exists(dest)) Directory.Delete(dest, true); } catch (Exception) { }
            lock (lk) { jobSt = "err"; jobMsg = ex.Message; }
        }
    }

    public static string JobJson()
    {
        lock (lk)
        {
            return "{\"st\":\"" + jobSt + "\",\"n\":" + jobN.ToString() + ",\"of\":" + jobOf.ToString() + ",\"bytes\":" + jobBytes.ToString() + ",\"id\":\"" + jobId + "\",\"msg\":\"" + Esc(jobMsg) + "\"}";
        }
    }

    // POST /__we/up?id=&p=   the body is ONE file of a wallpaper folder (picked / dropped on the page). 200 ok, 400 bad name, 413 too big, 500 fail
    public static int Upload(string dataDir, string id, string rel, Stream body)
    {
        if (!IdOk(id) || !RelOk(rel) || Mime(rel) == null) return 400;
        long used; int cnt;
        lock (lk)
        {
            if (upBytes.Count > 60) { upBytes.Clear(); upCount.Clear(); }
            upBytes.TryGetValue(id, out used); upCount.TryGetValue(id, out cnt);
        }
        if (used > MAX_TOTAL || cnt >= MAX_FILES) return 413;
        string dir = Path.Combine(WeDir(dataDir), id), root = Path.GetFullPath(dir) + "\\";
        string full = Path.GetFullPath(Path.Combine(dir, rel.Replace('/', '\\')));
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return 400;
        string part = full + ".part"; long total = 0; bool tooBig = false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            using (FileStream fs = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] buf = new byte[65536]; int n;
                while ((n = body.Read(buf, 0, buf.Length)) > 0)
                {
                    total += n;
                    if (total > MAX_FILE || used + total > MAX_TOTAL) { tooBig = true; break; }
                    fs.Write(buf, 0, n);
                }
            }
            if (tooBig) { try { File.Delete(part); } catch (Exception) { } return 413; }
            if (File.Exists(full)) File.Delete(full);
            File.Move(part, full);
        }
        catch (Exception) { try { File.Delete(part); } catch (Exception) { } return 500; }
        lock (lk) { upBytes[id] = used + total; upCount[id] = cnt + 1; }
        return 200;
    }

    // GET /__we/list: the imported wallpapers, each with its project.json text
    public static string ListJson(string dataDir)
    {
        StringBuilder sb = new StringBuilder("{\"ok\":true,\"items\":["); bool first = true;
        try
        {
            string root = WeDir(dataDir);
            if (Directory.Exists(root))
            {
                foreach (string d in Directory.GetDirectories(root))
                {
                    string id = Path.GetFileName(d); if (!IdOk(id)) continue;
                    string pj = Path.Combine(d, "project.json"); FileInfo fi = new FileInfo(pj);
                    if (!fi.Exists || fi.Length > 262144) continue;
                    string txt; try { txt = File.ReadAllText(pj).Trim(); } catch (Exception) { continue; }
                    if (!first) sb.Append(","); first = false;
                    sb.Append("{\"id\":\"").Append(id).Append("\",\"j\":\"").Append(Esc(txt)).Append("\"}");
                }
            }
        }
        catch (Exception) { }
        return sb.Append("]}").ToString();
    }

    public static bool Delete(string dataDir, string id)
    {
        if (!IdOk(id)) return false;
        try { string d = Path.Combine(WeDir(dataDir), id); if (Directory.Exists(d)) Directory.Delete(d, true); lock (lk) { upBytes.Remove(id); upCount.Remove(id); } return true; }
        catch (Exception) { return false; }
    }

    static void Reply(HttpListenerResponse r, int code, string mime, byte[] data)
    {
        r.StatusCode = code; r.ContentType = mime; r.ContentLength64 = data.Length;
        r.AddHeader("Cache-Control", "no-store");
        r.OutputStream.Write(data, 0, data.Length); r.OutputStream.Close();
    }

    // a web wallpaper gets the Wallpaper Engine API shim (app\weshim.js) as its first script
    static string Inject(string html)
    {
        string tag = "<script src=\"/weshim.js\"></script>";
        Match m = Regex.Match(html, "<head[^>]*>", RegexOptions.IgnoreCase);
        if (m.Success) return html.Insert(m.Index + m.Length, tag);
        m = Regex.Match(html, "^\\s*<!doctype[^>]*>", RegexOptions.IgnoreCase);
        if (m.Success) return html.Insert(m.Index + m.Length, tag);
        return tag + html;
    }

    // GET /we/<id>/<file>   (no X-YD possible for <video> / <iframe>: local Host only, id + path + file type checked, Range for videos)
    public static void Serve(HttpListenerContext c, string dataDir)
    {
        HttpListenerResponse r = c.Response;
        try
        {
            string h = c.Request.Headers["Host"] ?? "";
            string raw = c.Request.Url.AbsolutePath.Substring(4);
            int sl = raw.IndexOf('/');
            if (sl < 0 || !(h.StartsWith("127.0.0.1:") || h.StartsWith("localhost:"))) { Reply(r, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("not found")); return; }
            string id = raw.Substring(0, sl), rel = Uri.UnescapeDataString(raw.Substring(sl + 1));
            string mime = RelOk(rel) ? Mime(rel) : null;
            if (!IdOk(id) || mime == null) { Reply(r, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("not found")); return; }
            string dir = Path.Combine(WeDir(dataDir), id), root = Path.GetFullPath(dir) + "\\";
            string full = Path.GetFullPath(Path.Combine(dir, rel.Replace('/', '\\')));
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(full)) { Reply(r, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("not found")); return; }
            r.AddHeader("Access-Control-Allow-Origin", "*");   // the sandboxed frame has no origin: it may read the files of its own wallpaper (nothing secret in here)
            r.AddHeader("X-Content-Type-Options", "nosniff");
            if (mime.StartsWith("text/html"))
            {
                FileInfo hi = new FileInfo(full);
                if (hi.Length > 8388608L) { Reply(r, 413, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("too big")); return; }
                r.AddHeader("Content-Security-Policy", "sandbox allow-scripts");
                Reply(r, 200, mime, Encoding.UTF8.GetBytes(Inject(File.ReadAllText(full))));
                return;
            }
            using (FileStream fs = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long len = fs.Length, from = 0, to = len - 1;
                string rg = c.Request.Headers["Range"]; bool part = false;
                if (rg != null)
                {
                    Match rm = Regex.Match(rg, "^bytes=(\\d*)-(\\d*)$");
                    if (rm.Success)
                    {
                        if (rm.Groups[1].Value.Length > 0) { from = long.Parse(rm.Groups[1].Value); if (rm.Groups[2].Value.Length > 0) to = Math.Min(len - 1, long.Parse(rm.Groups[2].Value)); }
                        else if (rm.Groups[2].Value.Length > 0) { from = Math.Max(0, len - long.Parse(rm.Groups[2].Value)); }
                        if (from > to || from >= len) { r.StatusCode = 416; r.AddHeader("Content-Range", "bytes */" + len.ToString()); r.OutputStream.Close(); return; }
                        part = true;
                    }
                }
                r.ContentType = mime; r.AddHeader("Accept-Ranges", "bytes"); r.AddHeader("Cache-Control", "max-age=3600");
                long cnt = to - from + 1; r.ContentLength64 = cnt;
                if (part) { r.StatusCode = 206; r.AddHeader("Content-Range", "bytes " + from.ToString() + "-" + to.ToString() + "/" + len.ToString()); } else r.StatusCode = 200;
                fs.Seek(from, SeekOrigin.Begin);
                byte[] bb = new byte[65536];
                while (cnt > 0)
                {
                    int k = fs.Read(bb, 0, (int)Math.Min((long)bb.Length, cnt)); if (k <= 0) break;
                    r.OutputStream.Write(bb, 0, k); cnt -= k;
                }
            }
            r.OutputStream.Close();
        }
        catch (Exception) { try { r.Abort(); } catch (Exception) { } }
    }
}

// ================= 2.0 (stage 2.3): THE DOCK AS A TASKBAR AND THE TOP BAR =================
// What the page may see and do here: the open windows (TaskWins), the sound devices and the volume of every program (Snd), the Wi-Fi (Wifi), the keyboard layout,
// and hiding the desktop icons / the Windows taskbar (DeskHide). All under /__tb/. The page only sends numbers and ids from these lists, never a path or a command.
static class Shell
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)] public struct PKEY { public Guid F; public int Id; public PKEY(string g, int i) { F = new Guid(g); Id = i; } }
    [StructLayout(LayoutKind.Explicit, Size = 24)] public struct PVAR { [FieldOffset(0)] public ushort Vt; [FieldOffset(8)] public IntPtr P; [FieldOffset(8)] public uint U; }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, out PKEY k);
        [PreserveSig] int GetValue(ref PKEY k, out PVAR v); [PreserveSig] int SetValue(ref PKEY k, ref PVAR v); [PreserveSig] int Commit();
    }
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PVAR v);
    [DllImport("shell32.dll")] public static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, out IPropertyStore s);
    public static PKEY PK_AUMID = new PKEY("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3", 5);
    // a text (or an id as text); numbers come back as text too
    public static string Prop(IPropertyStore s, PKEY k)
    {
        PVAR v; if (s == null || s.GetValue(ref k, out v) != 0) return null;
        try
        {
            if (v.Vt == 31 && v.P != IntPtr.Zero) return Marshal.PtrToStringUni(v.P);
            if (v.Vt == 72 && v.P != IntPtr.Zero) return ((Guid)Marshal.PtrToStructure(v.P, typeof(Guid))).ToString();
            if (v.Vt == 19) return v.U.ToString();
            return null;
        }
        finally { PropVariantClear(ref v); }
    }
    public static string Esc(string s)
    {
        StringBuilder sb = new StringBuilder();
        foreach (char ch in s ?? "") { if (ch == '"' || ch == '\\') sb.Append('\\').Append(ch); else if (ch < 32 || ch == 0x2028 || ch == 0x2029) sb.Append(' '); else sb.Append(ch); }
        return sb.ToString();
    }
    public static string Id(string s)
    {
        using (System.Security.Cryptography.MD5 md = System.Security.Cryptography.MD5.Create()) return BitConverter.ToString(md.ComputeHash(Encoding.UTF8.GetBytes(s.ToLowerInvariant())), 0, 6).Replace("-", "").ToLowerInvariant();
    }
    static readonly Dictionary<string, string> names = new Dictionary<string, string>();
    public static string NameOf(string exe) { lock (names) { string n; if (!names.TryGetValue(exe, out n)) names[exe] = n = AppList.NameOf(exe); return n; } }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr p, int flags, StringBuilder sb, ref int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr p, ref int n, StringBuilder sb);
    // the id of a packaged (Microsoft Store) program; its window may wear another one
    public static string StoreId(uint pid)
    {
        IntPtr p = Native.OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return "";
        try { StringBuilder sb = new StringBuilder(256); int n = sb.Capacity; return GetApplicationUserModelId(p, ref n, sb) == 0 ? sb.ToString() : ""; } catch (Exception) { return ""; }
        finally { Native.CloseHandle(p); }
    }
    public static string ExeOf(uint pid)
    {
        IntPtr p = Native.OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return "";   // QUERY_LIMITED_INFORMATION: also for programs that run as administrator
        try { StringBuilder sb = new StringBuilder(1024); int n = sb.Capacity; return QueryFullProcessImageName(p, 0, sb, ref n) ? sb.ToString() : ""; }
        finally { Native.CloseHandle(p); }
    }
}

// 2.0 (stage 2.6): saving a desktop as a .yamato file
static class Setup
{
    public static void Write(string file, byte[] head, string media)
    {
        string tmp = file + ".tmp";
        using (FileStream o = new FileStream(tmp, FileMode.Create, FileAccess.Write))
        {
            byte[] m = Encoding.ASCII.GetBytes("YAMATO1\n"); o.Write(m, 0, m.Length); o.Write(head, 0, head.Length); o.WriteByte(10);
            if (media != null) using (FileStream i = new FileStream(media, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) i.CopyTo(o);
        }
        if (File.Exists(file)) File.Delete(file); File.Move(tmp, file);
    }
    public static string Save(byte[] head, string media, string name)
    {
        string res = "{\"cancel\":true}"; foreach (char ch in Path.GetInvalidFileNameChars()) name = name.Replace(ch, ' '); name = name.Trim(); if (name.Length == 0) name = "Yamato";
        Thread t = new Thread(delegate()
        {
            try
            {
                using (Form top = new Form())   // an invisible topmost owner: without one the dialog opens behind the other windows
                using (SaveFileDialog d = new SaveFileDialog())
                {
                    top.TopMost = true; top.ShowInTaskbar = false; top.FormBorderStyle = FormBorderStyle.None; top.Opacity = 0; top.Size = new Size(1, 1); top.StartPosition = FormStartPosition.CenterScreen; top.Show(); top.Activate();
                    d.Title = "Yamato Desktop"; d.Filter = "Yamato Desktop|*.yamato"; d.DefaultExt = "yamato"; d.AddExtension = true; d.FileName = name + ".yamato"; d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    if (d.ShowDialog(top) == DialogResult.OK) { Write(d.FileName, head, media); res = "{\"ok\":true,\"n\":\"" + Shell.Esc(Path.GetFileName(d.FileName)) + "\"}"; }
                }
            }
            catch (Exception e) { res = "{\"err\":\"" + Shell.Esc(e.Message) + "\"}"; }
        });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); t.Join(); return res;
    }
}

// the windows a taskbar shows, grouped by program
static class TaskWins
{
    class Grp { public string Id, Name, Aum, Exe; public string[] Pins; public bool Game; }
    class Win { public IntPtr H; public string Title; public Grp G; public bool Min, Act; }
    class Known { public uint Pid; public Grp G; public int At; }
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint flags);
    [DllImport("user32.dll")] static extern int GetKeyboardLayoutList(int n, [Out] IntPtr[] l);
    [StructLayout(LayoutKind.Sequential)] struct GUITHREADINFO { public int cb, flags; public IntPtr act, focus, cap, menu, move, caret; public Native.RECT rc; }
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint tid, ref GUITHREADINFO g);
    public static Func<IntPtr, bool> Own;   // our own wallpaper windows
    static readonly Dictionary<IntPtr, Known> known = new Dictionary<IntPtr, Known>();
    static readonly Dictionary<string, Grp> groups = new Dictionary<string, Grp>();
    static readonly object lk = new object();
    static string last = ""; static int lastAt = -100000; static List<Win> wins = new List<Win>();

    static Grp GroupOf(IntPtr h)
    {
        uint pid; Native.GetWindowThreadProcessId(h, out pid); Known k;
        if (known.TryGetValue(h, out k) && k.Pid == pid && unchecked(Environment.TickCount - k.At) < 5000) return k.G;   // asked again now and then: a browser names its window a moment after it appears
        string aum = "", exe = Shell.ExeOf(pid); Guid iid = new Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"); Shell.IPropertyStore ps;
        try { if (Shell.SHGetPropertyStoreForWindow(h, ref iid, out ps) == 0) { aum = Shell.Prop(ps, Shell.PK_AUMID) ?? ""; Marshal.ReleaseComObject(ps); } } catch (Exception) { }
        if (!aum.Contains("!") && exe.IndexOf("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) > 0) { string st = Shell.StoreId(pid); if (st.Length > 0) aum = st; }
        string id = Shell.Id(aum.Length > 0 ? aum : exe.Length > 0 ? exe : "pid" + pid); Grp g;
        if (!groups.TryGetValue(id, out g))
        {
            g = new Grp(); g.Id = id; g.Aum = aum; g.Exe = exe; string n; g.Pins = AppList.Match(aum, exe, out n);
            g.Name = n ?? (exe.Length > 0 ? Shell.NameOf(exe) : ""); g.Game = IsGame(exe); groups[id] = g;
        }
        k = new Known(); k.Pid = pid; k.G = g; k.At = Environment.TickCount; known[h] = k; return g;
    }
    // is it a game? Windows keeps its own list (the Game Bar); a game it does not know yet is told by the folder of its store
    static readonly Regex GameDir = new Regex(@"\\(steamapps\\common|XboxGames|GOG Games|GOG Galaxy\\Games|Riot Games|Ubisoft Game Launcher\\games|EA Games|Origin Games|Epic Games\\(?!Launcher))\\", RegexOptions.IgnoreCase), NoGame = new Regex(@"wallpaper_engine|launcher[^\\]*$|riot ?client|steamvr|\\(blender|obs studio|soundpad|aseprite|krita)\\|crash[^\\]*$", RegexOptions.IgnoreCase);
    static HashSet<string> games = null; static int gamesAt = 0;
    static bool IsGame(string exe)
    {
        if (exe.Length == 0) return false;
        if (games == null || unchecked(Environment.TickCount - gamesAt) > 600000)
        {
            HashSet<string> s = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore\Children"))
                    if (k != null) foreach (string n in k.GetSubKeyNames()) using (RegistryKey c = k.OpenSubKey(n)) { string p = c == null ? null : c.GetValue("MatchedExeFullPath") as string; if (!string.IsNullOrEmpty(p)) s.Add(p); }
            }
            catch (Exception) { }
            games = s; gamesAt = Environment.TickCount;
        }
        return games.Contains(exe) || (GameDir.IsMatch(exe) && !NoGame.IsMatch(exe));
    }
    static void Scan()
    {
        List<Win> l = new List<Win>(); IntPtr fg = Native.GetForegroundWindow(); if (fg != IntPtr.Zero) fg = GetAncestor(fg, 3);   // a dialog belongs to its program's main window
        uint me = (uint)Process.GetCurrentProcess().Id;
        Native.EnumWindows(delegate(IntPtr h, IntPtr lp)
        {
            try
            {
                if (!Native.IsWindowVisible(h)) return true;
                int ex = Native.GetWindowLong(h, -20); bool app = (ex & 0x40000) != 0;
                if (!app && ((ex & (0x80 | 0x08000000)) != 0 || GetWindow(h, 4) != IntPtr.Zero)) return true;
                int cl; if (Native.DwmGetWindowAttribute(h, 14, out cl, 4) == 0 && cl != 0) return true;   // a sleeping Store program or another virtual desktop
                uint pid; Native.GetWindowThreadProcessId(h, out pid); if (pid == me || (Own != null && Own(h))) return true;
                StringBuilder sb = new StringBuilder(64); Native.GetClassName(h, sb, 64); string c = sb.ToString(); if (c == "Progman" || c == "WorkerW" || c == "Windows.UI.Core.CoreWindow" || c == "Shell_TrayWnd") return true;
                sb = new StringBuilder(300); Native.GetWindowText(h, sb, 300); if (sb.Length == 0) return true;
                Win w = new Win(); w.H = h; w.Title = sb.ToString(); w.Min = Native.IsIconic(h); w.Act = h == fg && !w.Min; w.G = GroupOf(h); l.Add(w);
            }
            catch (Exception) { }
            return true;
        }, IntPtr.Zero);
        if (known.Count > 400) known.Clear();
        wins = l;
    }
    static int dropN = Environment.TickCount & 0xFFFF; static string drop = "";   // what was dropped on the dock last: "number:monitor:id,id" (no ids = it cannot be added)
    public static void Dropped(int mon, string ids) { lock (lk) { drop = (++dropN) + ":" + mon + ":" + ids; lastAt -= 1000; groups.Clear(); known.Clear(); } }
    static IntPtr FocusWin() { GUITHREADINFO g = new GUITHREADINFO(); g.cb = Marshal.SizeOf(typeof(GUITHREADINFO)); return GetGUIThreadInfo(0, ref g) && g.focus != IntPtr.Zero ? g.focus : Native.GetForegroundWindow(); }
    static string LangJson()
    {
        IntPtr[] a = new IntPtr[16]; int n = GetKeyboardLayoutList(a.Length, a); uint pid; IntPtr cur = Native.GetKeyboardLayout(Native.GetWindowThreadProcessId(FocusWin(), out pid));
        StringBuilder sb = new StringBuilder("\"k\":\"").Append(unchecked((uint)cur.ToInt64()).ToString("x8")).Append("\",\"kl\":[");
        for (int i = 0; i < n; i++)
        {
            string s = "??", f = ""; try { System.Globalization.CultureInfo ci = new System.Globalization.CultureInfo((int)(a[i].ToInt64() & 0xFFFF)); s = ci.TwoLetterISOLanguageName.ToUpperInvariant(); f = ci.IsNeutralCulture ? ci.NativeName : ci.Parent.NativeName; } catch (Exception) { }
            sb.Append(i > 0 ? "," : "").Append("{\"id\":\"").Append(unchecked((uint)a[i].ToInt64()).ToString("x8")).Append("\",\"n\":\"").Append(s == "UK" ? "UA" : s).Append("\",\"t\":\"").Append(Shell.Esc(f)).Append("\"}");
        }
        return sb.Append(']').ToString();
    }
    static string Json()
    {
        lock (lk)
        {
            if (unchecked(Environment.TickCount - lastAt) < 200) return last;   // several monitors ask at the same time
            Scan(); StringBuilder sb = new StringBuilder("\"w\":["); int i = 0; bool game = false; foreach (Win w in wins) if (w.G.Game) game = true;
            List<Win> o = new List<Win>(wins); o.Sort(delegate(Win a, Win b) { return a.H.ToInt64().CompareTo(b.H.ToInt64()); });   // the order must not jump when another window comes to the front
            foreach (Win w in o)
                sb.Append(i++ > 0 ? "," : "").Append("{\"h\":").Append(w.H.ToInt64()).Append(",\"g\":\"").Append(w.G.Id).Append("\",\"n\":\"").Append(Shell.Esc(w.G.Name)).Append("\",\"p\":\"").Append(string.Join(" ", w.G.Pins)).Append("\",\"t\":\"").Append(Shell.Esc(w.Title)).Append("\",\"m\":").Append(w.Min ? 1 : 0).Append(",\"a\":").Append(w.Act ? 1 : 0).Append('}');
            sb.Append("],\"gm\":").Append(game ? 1 : 0).Append(",\"dr\":\"").Append(drop).Append("\",").Append(LangJson()); last = sb.ToString(); lastAt = Environment.TickCount; return last;
        }
    }
    // a long request: answers when something changed (or after 15 s)
    public static string Wait(string sig)
    {
        int end = Environment.TickCount + 15000;
        while (true)
        {
            string j = Json(), s = Shell.Id(j);
            if (s != sig || unchecked(end - Environment.TickCount) <= 0) return "{\"s\":\"" + s + "\"," + j + "}";
            Thread.Sleep(280);
        }
    }
    // the program in front, for the Activity widget: {name, path for its icon, exe file, title}; an empty name = the desktop, null = nobody is at the computer (lock screen)
    public static string[] Front()
    {
        IntPtr h = Native.GetForegroundWindow(); if (h == IntPtr.Zero) return null;
        IntPtr o = GetAncestor(h, 3); if (o != IntPtr.Zero) h = o;
        StringBuilder sb = new StringBuilder(64); Native.GetClassName(h, sb, 64); string c = sb.ToString(); uint pid; Native.GetWindowThreadProcessId(h, out pid);
        string[] desk = { "", "", "", "" };
        if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd" || pid == (uint)Process.GetCurrentProcess().Id || (Own != null && Own(h))) return desk;
        Grp g; lock (lk) g = GroupOf(h);
        string exe = Path.GetFileName(g.Exe).ToLowerInvariant();
        if (exe == "lockapp.exe" || exe == "logonui.exe") return null;
        if (exe.Length == 0 || exe == "searchhost.exe" || exe == "startmenuexperiencehost.exe" || exe == "shellexperiencehost.exe" || (exe == "explorer.exe" && c != "CabinetWClass")) return desk;   // the Start menu, the search, Alt+Tab
        sb = new StringBuilder(300); Native.GetWindowText(h, sb, 300);
        return new string[] { g.Name.Length > 0 ? g.Name : exe, PathOf(g), g.Aum.Contains("!") ? g.Aum.ToLowerInvariant() : exe, sb.ToString() };
    }
    static Win Find(string h) { long v; if (!long.TryParse(h, out v)) return null; lock (lk) foreach (Win w in wins) if (w.H.ToInt64() == v && Native.IsWindow(w.H)) return w; return null; }
    public static List<string[]> All() { Json(); List<string[]> r = new List<string[]>(); lock (lk) foreach (Win w in wins) r.Add(new string[] { w.H.ToInt64().ToString(), w.Title, w.G.Id, w.G.Name }); return r; }   // {window, title, group, program}
    static Grp FindGrp(string g) { lock (lk) { Grp r; return g != null && groups.TryGetValue(g, out r) ? r : null; } }
    static string PathOf(Grp g) { return g.Aum.Contains("!") ? @"shell:AppsFolder\" + g.Aum : g.Exe; }
    public static bool Do(string a, string h, string grp)
    {
        if (a == "lang")
        {
            IntPtr[] l = new IntPtr[16]; int n = GetKeyboardLayoutList(l.Length, l); IntPtr f = FocusWin();
            for (int i = 0; i < n; i++) if (unchecked((uint)l[i].ToInt64()).ToString("x8") == h) return Native.PostMessage(f, 0x50, IntPtr.Zero, l[i]);   // WM_INPUTLANGCHANGEREQUEST
            return false;
        }
        if (a == "new") { Grp g = FindGrp(grp); if (g != null && g.Pins.Length > 0) return AppList.Run(g.Pins[0]); return g != null && PathOf(g).Length > 0 && AppList.Launch(PathOf(g)); }
        Win w = Find(h); if (w == null) return false;
        if (a == "min") return ShowWindowAsync(w.H, 6);
        if (a == "close") return Native.PostMessage(w.H, 0x112, new IntPtr(0xF060), IntPtr.Zero);   // SC_CLOSE: the program asks about unsaved work as usual
        if (a == "max") { ShowWindowAsync(w.H, 3); Front(w.H); return true; }
        if (a == "show") { if (Native.IsIconic(w.H)) ShowWindowAsync(w.H, 9); Front(w.H); return true; }
        return false;
    }
    static void Front(IntPtr h)
    {
        Native.keybd_event(0xFC, 0, 0, UIntPtr.Zero); Native.keybd_event(0xFC, 0, 2, UIntPtr.Zero);   // VK_NONAME does nothing, but Windows lets only the program with the last input change the front window
        Native.SetForegroundWindow(h);
    }
    // the program of an open window joins the list, so that it can be pinned
    public static string Pin(string grp)
    {
        Grp g = FindGrp(grp); if (g == null) return "{}";
        if (g.Pins.Length > 0) return "{\"id\":\"" + g.Pins[0] + "\"}";
        if (PathOf(g).Length == 0) return "{}";
        string r = AppList.AddPath(PathOf(g), g.Name); lock (lk) { groups.Clear(); known.Clear(); lastAt -= 1000; } return r;
    }
    public static string Icon(string grp, string dir) { Grp g = FindGrp(grp); if (g != null && g.Pins.Length > 0) return AppList.Icon(g.Pins[0], dir); return g == null || PathOf(g).Length == 0 ? "" : AppList.IconOf(g.Id, PathOf(g), dir); }
    // a small picture of a window (a minimized one has none)
    public static byte[] Shot(string h)
    {
        Win w = Find(h); Native.RECT r; if (w == null || Native.IsIconic(w.H) || !Native.GetWindowRect(w.H, out r)) return null;
        int cw = r.Right - r.Left, ch = r.Bottom - r.Top; if (cw < 40 || ch < 40 || cw > 8000 || ch > 5000) return null;
        using (Bitmap b = new Bitmap(cw, ch, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
        {
            using (Graphics g = Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); bool ok = PrintWindow(w.H, dc, 2); g.ReleaseHdc(dc); if (!ok) return null; }   // 2 = PW_RENDERFULLCONTENT
            double k = Math.Min(1, Math.Min(400.0 / cw, 250.0 / ch));
            using (Bitmap s = new Bitmap(Math.Max(1, (int)(cw * k)), Math.Max(1, (int)(ch * k)), System.Drawing.Imaging.PixelFormat.Format24bppRgb))
            using (Graphics g = Graphics.FromImage(s))
            using (MemoryStream ms = new MemoryStream())
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear; g.DrawImage(b, 0, 0, s.Width, s.Height);
                s.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg); return ms.ToArray();
            }
        }
    }
    // parts of Windows the bar can open
    public static bool Open(string u)
    {
        string p = u == "wifi" ? "ms-settings:network-wifi" : u == "nets" ? "ms-availablenetworks:" : u == "bt" ? "ms-settings:bluetooth" : u == "sound" ? "ms-settings:sound" : u == "power" ? "ms-settings:batterysaver" : u == "lang" ? "ms-settings:regionlanguage" : null;
        if (p != null) { try { using (Process q = Process.Start(new ProcessStartInfo(p) { UseShellExecute = true })) { } return true; } catch (Exception) { return false; } }
        if (u == "notif") { Keys(0x5B, 0x4E); return true; }   // Win + N
        if (u == "tray") { Keys(0x5B, 0x42); Thread.Sleep(220); Keys(0, 0x0D); return true; }   // Win + B, Enter: the hidden icons
        return false;
    }
    static void Keys(byte mod, byte vk)
    {
        if (mod != 0) Native.keybd_event(mod, 0, 1, UIntPtr.Zero);
        Native.keybd_event(vk, 0, 0, UIntPtr.Zero); Native.keybd_event(vk, 0, 2, UIntPtr.Zero);
        if (mod != 0) Native.keybd_event(mod, 0, 3, UIntPtr.Zero);
    }
}

// 2.0 (stage 2.6): files by name, from the index Windows keeps itself (nothing is scanned here). Only names are asked for, never what is inside.
static class FileFind
{
    public class Hit { public string Id, Name, Path, Shown; public bool Dir; public DateTime At; public int R; }
    static readonly Dictionary<string, Hit> seen = new Dictionary<string, Hit>();   // what was found lately: the page opens a file only by its id
    static readonly object lk = new object();
    static readonly Regex Skip = new Regex(@"\\(node_modules|__pycache__|site-packages|\.[^\\]+|AppData|Windows|ProgramData|CrossDevice)\\|\\[.~$][^\\]*$|\.(lnk|url|pyc|tmp|ini|dll|sys|obj)$", RegexOptions.IgnoreCase), Exec = new Regex(@"\.(exe|com|scr|pif|bat|cmd|ps1|vbs|vbe|js|jse|wsf|hta|msi|msix|appx|reg|jar|cpl|lnk|url)$", RegexOptions.IgnoreCase);
    static object Call(object o, string name, bool get, params object[] a) { return o.GetType().InvokeMember(name, get ? System.Reflection.BindingFlags.GetProperty : System.Reflection.BindingFlags.InvokeMethod, null, o, a); }

    public static List<Hit> Find(string q, int max)
    {
        List<Hit> l = new List<Hit>(); List<string> w = new List<string>(); int len = 0;
        foreach (string s in Regex.Split(q.ToLowerInvariant(), @"[^\p{L}\p{Nd}.+#&-]+")) if (s.Trim('.', '-').Length > 0 && w.Count < 6) { w.Add(s); len += s.Length; }
        if (len < 2) return l;
        Thread t = new Thread(delegate()
        {
            object c = null;
            try
            {
                c = Activator.CreateInstance(Type.GetTypeFromProgID("ADODB.Connection")); c.GetType().InvokeMember("CommandTimeout", System.Reflection.BindingFlags.SetProperty, null, c, new object[] { 4 });
                Call(c, "Open", false, "Provider=Search.CollatorDSO;Extended Properties='Application=Windows';");
                Rows(c, w, false, l); if (l.Count < max && len > 2) Rows(c, w, true, l);   // first the words that begin so (fast), then anywhere in the name
            }
            catch (Exception) { }
            try { if (c != null) { Call(c, "Close", false); Marshal.FinalReleaseComObject(c); } } catch (Exception) { }
        });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); if (!t.Join(5000)) return new List<Hit>();
        string full = q.Trim().ToLowerInvariant();
        foreach (Hit h in l)
        {
            string n = h.Name.ToLowerInvariant(); double days = (DateTime.UtcNow - h.At).TotalDays;
            h.R = (n == full || Path.GetFileNameWithoutExtension(n) == full ? 60 : n.StartsWith(full) ? 40 : n.Contains(full) ? 20 : 0) + (days < 2 ? 18 : days < 14 ? 12 : days < 90 ? 6 : 0) + (h.Dir ? 5 : 0) - h.Path.Split('\\').Length;
        }
        l.Sort(delegate(Hit a, Hit b) { return a.R != b.R ? b.R.CompareTo(a.R) : b.At.CompareTo(a.At); });
        if (l.Count > max) l.RemoveRange(max, l.Count - max);
        lock (lk) { if (seen.Count > 600) seen.Clear(); foreach (Hit h in l) seen[h.Id] = h; }
        return l;
    }
    static void Rows(object c, List<string> w, bool any, List<Hit> l)
    {
        StringBuilder sql = new StringBuilder("SELECT TOP 250 System.ItemUrl, System.ItemType, System.DateModified, System.ItemPathDisplay FROM SystemIndex WHERE SCOPE='file:'");
        foreach (string s in w) sql.Append(any ? " AND System.FileName LIKE '%" + s + "%'" : " AND (System.FileName LIKE '" + s + "%' OR CONTAINS(System.FileName,'\"" + s + "*\"'))");   // the words hold only letters, digits and . + # & -
        object r = Call(c, "Execute", false, sql.Append(" ORDER BY System.DateModified DESC").ToString());
        if ((bool)Call(r, "EOF", true)) return;
        object[,] a = (object[,])Call(r, "GetRows", false); HashSet<string> have = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (Hit h in l) have.Add(h.Path);
        for (int i = 0; i <= a.GetUpperBound(1); i++)
        {
            string p = a[0, i] as string; if (p == null || !p.StartsWith("file:")) continue;
            p = p.Substring(5).TrimStart('/').Replace('/', '\\'); if (p.Length < 4 || p[1] != ':' || Skip.IsMatch(p) || !have.Add(p)) continue;
            Hit h = new Hit(); h.Path = p; h.Name = Path.GetFileName(p); h.Dir = (a[1, i] as string) == "Directory"; h.At = a[2, i] is DateTime ? (DateTime)a[2, i] : DateTime.MinValue; h.Id = Shell.Id("file:" + p); h.Shown = a[3, i] as string ?? p;   // the same path the way Explorer shows it (translated names of folders)
            if (h.Name.Length > 0 && (h.Dir ? Directory.Exists(p) : File.Exists(p))) l.Add(h);
        }
    }
    public static string FolderOf(Hit h)   // "C:\\Users\\me\\Documents\\Work" -> "Documents\\Work"
    {
        string u = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); int i = h.Shown.LastIndexOf('\\'); string d = i < 0 ? "" : h.Shown.Substring(0, i);
        if (!h.Path.StartsWith(u + "\\", StringComparison.OrdinalIgnoreCase)) return d;
        string[] s = d.Split('\\'); int n = u.Split('\\').Length; return s.Length <= n ? "" : string.Join("\\", s, n, s.Length - n);
    }
    public static string Json(string q)
    {
        StringBuilder sb = new StringBuilder("[");
        foreach (Hit h in Find(q, 6)) sb.Append(sb.Length > 1 ? "," : "").Append("{\"id\":\"").Append(h.Id).Append("\",\"n\":\"").Append(Shell.Esc(h.Name)).Append("\",\"d\":\"").Append(Shell.Esc(FolderOf(h))).Append("\"}");
        return sb.Append(']').ToString();
    }
    static Hit Get(string id) { lock (lk) { Hit h; return id != null && seen.TryGetValue(id, out h) ? h : null; } }
    public static string Icon(string id, string dir) { Hit h = Get(id); return h == null ? "" : Icon(h, dir); }
    public static string Icon(Hit h, string dir)   // one picture per kind of file; a program has its own
    {
        string e = h.Dir ? "folder" : Path.GetExtension(h.Path).ToLowerInvariant(); return AppList.IconOf(Shell.Id("ext:" + (e == ".exe" || e == ".ico" ? h.Path : e)), h.Path, dir);
    }
    // the page never starts a program it found: such a file is shown in its folder
    public static bool Open(string id, bool page) { Hit h = Get(id); return h != null && (page && Exec.IsMatch(h.Path) ? Show(id) : AppList.Launch(h.Path)); }
    public static bool Show(string id)
    {
        Hit h = Get(id); if (h == null) return false;
        try { using (Process p = Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + h.Path + "\"") { UseShellExecute = false })) { } return true; } catch (Exception) { return false; }
    }
}

// 2.0 (stage 2.6): the search over everything (Alt+Space). An own small window: the wallpaper lies behind the programs and its page may be asleep
class SearchBox : Form
{
    class Row { public string Text, Note = "", Kind, Key; public Func<string> Pic; public Action Go, Alt; }
    const int W = 660, HEAD = 62, ROW = 46, PAD = 8, MAX = 9;
    static readonly Color Back = Color.FromArgb(29, 29, 34), Ink = Color.FromArgb(242, 242, 245), Dim = Color.FromArgb(158, 158, 168), Line = Color.FromArgb(48, 48, 55), Sel = Color.FromArgb(56, 56, 65);
    readonly TextBox box = new TextBox(); readonly Label cue = new Label(); readonly System.Windows.Forms.Timer wait = new System.Windows.Forms.Timer();
    readonly string icons, stateFile; readonly Dictionary<string, Image> pics = new Dictionary<string, Image>();
    List<Row> rows = new List<Row>(); int sel = 0, asked = 0; float k = 1; bool en = false, none = false; string shown = ""; Font fText, fNote, fIcon; Point mouse;
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr mon, int type, out uint x, out uint y);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point p, int flags);
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int s);

    public SearchBox(string stateFile, string icons)
    {
        this.stateFile = stateFile; this.icons = icons;
        AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; BackColor = Back; KeyPreview = true; Text = "Yamato";
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        box.BorderStyle = BorderStyle.None; box.BackColor = Back; box.ForeColor = Ink; box.MaxLength = 100;
        cue.BackColor = Back; cue.ForeColor = Dim; cue.UseMnemonic = false; cue.Cursor = Cursors.IBeam; cue.TextAlign = ContentAlignment.MiddleLeft; cue.Click += delegate { box.Focus(); };
        Controls.Add(cue); Controls.Add(box); cue.BringToFront();
        box.TextChanged += delegate { cue.Visible = box.TextLength == 0; wait.Stop(); wait.Start(); };
        wait.Interval = 70; wait.Tick += delegate { wait.Stop(); Ask(); };
        Deactivate += delegate { Hide(); };
    }
    protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80; p.ClassStyle |= 0x20000; return p; } }   // not in Alt+Tab, with a shadow
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try { int round = 2, line = 0x00403A3A; DwmSetWindowAttribute(Handle, 33, ref round, 4); DwmSetWindowAttribute(Handle, 34, ref line, 4); } catch (Exception) { }   // Windows 11
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x112 && (m.WParam.ToInt64() & 0xFFF0) == 0xF100) return;   // letting go of Alt would open the window menu and eat the first letter
        base.WndProc(ref m);
    }
    string L(string ua, string eng) { return en ? eng : ua; }
    int P(float v) { return (int)Math.Round(v * k); }

    public void Toggle()
    {
        if (Visible) { Hide(); return; }
        try { int s; if (SHQueryUserNotificationState(out s) == 0 && s == 3) return; } catch (Exception) { }   // a fullscreen game: it would be thrown out of the screen
        Open(Cursor.Position);
    }
    public void Open(Point at)
    {
        try { en = Regex.IsMatch(File.ReadAllText(stateFile, Encoding.UTF8), "\"uiLang\"\\s*:\\s*\"EN\""); } catch (Exception) { }
        uint dx = 96, dy; try { GetDpiForMonitor(MonitorFromPoint(at, 2), 0, out dx, out dy); } catch (Exception) { }
        float nk = dx / 96f; if (fText == null || nk != k) Fonts(nk);
        cue.Text = L("Програми, вікна, файли, 12 × 8…", "Programs, windows, files, 12 × 8…"); box.Text = ""; cue.Visible = true; rows = new List<Row>(); shown = ""; none = false; sel = 0; asked++;
        Rectangle b = Screen.FromPoint(at).WorkingArea; int w = Math.Min(P(W), b.Width - P(32)); Grow();
        SetBounds(b.Left + (b.Width - w) / 2, b.Top + (int)(b.Height * .2), w, Height);
        int h = box.PreferredHeight; box.SetBounds(P(58), (P(HEAD) - h) / 2, w - P(80), h); cue.SetBounds(P(58) + P(3), (P(HEAD) - h) / 2, w - P(90), h);
        mouse = Cursor.Position; ThreadPool.QueueUserWorkItem(delegate { try { AppList.All(true); } catch (Exception) { } });
        Show(); Activate(); Native.SetForegroundWindow(Handle); box.Focus();
    }
    void Fonts(float nk)
    {
        k = nk; string f = "Segoe UI"; using (Font t = new Font("Segoe UI Variable Text", 12)) if (t.Name == "Segoe UI Variable Text") f = t.Name;
        string g = "Segoe MDL2 Assets"; using (Font t = new Font("Segoe Fluent Icons", 12)) if (t.Name == "Segoe Fluent Icons") g = t.Name;
        fText = new Font(f, P(15), GraphicsUnit.Pixel); fNote = new Font(f, P(12.5f), GraphicsUnit.Pixel); fIcon = new Font(g, P(18), GraphicsUnit.Pixel);
        box.Font = cue.Font = new Font(f, P(19), GraphicsUnit.Pixel); lock (pics) pics.Clear();
    }
    void Grow() { int n = rows.Count > 0 ? rows.Count : none ? 1 : 0; Height = P(HEAD) + (n > 0 ? n * P(ROW) + P(PAD) * 2 : 0); }

    // programs, windows and sums at once; the files follow a moment later
    void Ask()
    {
        string q = box.Text.Trim(); int me = ++asked; if (q.Length == 0) { Put(me, new List<Row>(), true); return; }
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                List<Row> r = Quick(q); bool more = q.Length > 1 && !(r.Count > 0 && r[0].Key == "="); Put(me, r, !more); if (!more || me != asked) return;
                List<FileFind.Hit> f = FileFind.Find(q, Math.Max(3, MAX - r.Count)); if (me != asked) return;
                r = new List<Row>(r); while (r.Count > 0 && r.Count + Math.Min(3, f.Count) > MAX) r.RemoveAt(r.Count - 1);
                foreach (FileFind.Hit h in f)
                {
                    FileFind.Hit x = h; if (r.Count >= MAX) break;
                    Row w = new Row(); w.Text = x.Name; w.Note = FileFind.FolderOf(x); w.Kind = x.Dir ? L("Тека", "Folder") : L("Файл", "File"); w.Key = "f" + x.Id; w.Pic = delegate { return FileFind.Icon(x, icons); };
                    w.Go = delegate { FileFind.Open(x.Id, false); }; w.Alt = delegate { FileFind.Show(x.Id); }; r.Add(w);
                }
                Put(me, r, true);
            }
            catch (Exception) { }
        });
    }
    void Put(int me, List<Row> r, bool last)
    {
        MethodInvoker f = delegate
        {
            if (me != asked || !Visible) return; string now = box.Text.Trim().ToLowerInvariant();
            List<Row> l = r; if (!last) { l = new List<Row>(r); foreach (Row x in rows) if (x.Alt != null && l.Count < MAX && x.Text.ToLowerInvariant().Contains(now)) l.Add(x); }   // the files of the last answer that still fit stay until the new ones come: the window does not jump
            shown = now; string keep = sel > 0 && sel < rows.Count ? rows[sel].Key : null; rows = l; none = last && l.Count == 0 && now.Length > 0; sel = 0; for (int i = 0; i < l.Count; i++) if (keep != null && l[i].Key == keep) sel = i; Grow(); Invalidate();
        };
        if (InvokeRequired) BeginInvoke(f); else f();
        ThreadPool.QueueUserWorkItem(delegate { try { Pics(me, r); } catch (Exception) { } });
    }
    void Pics(int me, List<Row> r)   // they come one by one
    {
        foreach (Row x in r)
        {
            lock (pics) if (x.Pic == null || pics.ContainsKey(x.Key)) continue;
            if (me != asked) return;
            string d = x.Pic(); int c = d.IndexOf(','); Image im = null; int s = P(26);
            if (c > 0) using (MemoryStream ms = new MemoryStream(Convert.FromBase64String(d.Substring(c + 1)))) using (Image a = Image.FromStream(ms))
            {
                im = new Bitmap(s, s, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(im)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality; g.DrawImage(a, 0, 0, s, s); }
            }
            lock (pics) { if (pics.Count > 300) pics.Clear(); pics[x.Key] = im; }
            BeginInvoke(new MethodInvoker(Invalidate));
        }
    }
    const string EN = "qwertyuiop[]asdfghjkl;'zxcvbnm,.", UA = "йцукенгшщзхїфівапролджєячсмитьбю";
    static string Flip(string s) { StringBuilder sb = new StringBuilder(); foreach (char c in s) { int a = EN.IndexOf(c), b = UA.IndexOf(c); sb.Append(a >= 0 ? UA[a] : b >= 0 ? EN[b] : c); } return sb.ToString(); }   // typed with the other keyboard layout on
    static int Score(string t, string s) { int i = t.ToLowerInvariant().IndexOf(s, StringComparison.Ordinal); return i < 0 ? 0 : i == 0 ? 3 : " -_.(«\"".IndexOf(t[i - 1]) >= 0 ? 2 : 1; }
    static int Best(string t, string s, string f) { return Math.Max(Score(t, s) * 2, s.Length > 1 ? Score(t, f) : 0); }
    List<Row> Quick(string q)
    {
        string s = q.ToLowerInvariant(), f = Flip(s); List<KeyValuePair<int, Row>> l = new List<KeyValuePair<int, Row>>(); List<Row> o = new List<Row>(); int n = 0;
        double v; if (Sum.Try(q, out v)) { string t = v.ToString("G12", System.Globalization.CultureInfo.InvariantCulture); if (!en) t = t.Replace('.', ','); Row w = new Row(); w.Text = "= " + t; w.Kind = L("Скопіювати", "Copy"); w.Key = "="; w.Go = delegate { try { Clipboard.SetText(t); } catch (Exception) { } }; o.Add(w); }
        foreach (string[] a in AppList.All(false)) { string id = a[0]; int p = Best(a[1], s, f); if (p == 0) continue; Row w = new Row(); w.Text = a[1]; w.Kind = L("Програма", "Program"); w.Key = "a" + id; w.Pic = delegate { return AppList.Icon(id, icons); }; w.Go = delegate { AppList.Run(id); }; l.Add(new KeyValuePair<int, Row>(p * 1000 + 500 - n++, w)); }
        n = 0;
        foreach (string[] a in TaskWins.All()) { string h = a[0], g = a[2]; int p = Math.Max(Best(a[1], s, f), Best(a[3], s, f)); if (p == 0) continue; Row w = new Row(); w.Text = a[1]; w.Kind = L("Вікно", "Window"); w.Key = "w" + h; w.Pic = delegate { return TaskWins.Icon(g, icons); }; w.Go = delegate { TaskWins.Do("show", h, null); }; l.Add(new KeyValuePair<int, Row>(p * 1000 + 900 - n++, w)); }
        l.Sort(delegate(KeyValuePair<int, Row> a, KeyValuePair<int, Row> b) { return b.Key.CompareTo(a.Key); });
        foreach (KeyValuePair<int, Row> e in l) if (o.Count < MAX) o.Add(e.Value);
        return o;
    }
    void Run(int i, bool alt) { if (i < 0 || i >= rows.Count) return; Row r = rows[i]; Action a = alt && r.Alt != null ? r.Alt : r.Go; Hide(); try { a(); } catch (Exception) { } }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        bool own = true;
        if (e.KeyCode == Keys.Escape) Hide();
        else if (e.KeyCode == Keys.Enter) { if (shown != box.Text.Trim().ToLowerInvariant()) { wait.Stop(); int me = ++asked; Put(me, box.Text.Trim().Length == 0 ? new List<Row>() : Quick(box.Text.Trim()), true); } Run(sel, e.Control); }   // typed and pressed at once: what is on the screen is still the answer to the old text
        else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up) { if (rows.Count > 0) { sel = (sel + (e.KeyCode == Keys.Down ? 1 : rows.Count - 1)) % rows.Count; Invalidate(); } }
        else if (e.KeyCode == Keys.Back && e.Control) { string t = Regex.Replace(box.Text.Substring(0, box.SelectionStart), @"\S*\s*$", ""); box.Text = t + box.Text.Substring(box.SelectionStart + box.SelectionLength); box.SelectionStart = t.Length; }
        else own = false;
        if (own) { e.Handled = true; e.SuppressKeyPress = true; }
        base.OnKeyDown(e);
    }
    int RowAt(Point p) { int y = p.Y - P(HEAD) - P(PAD); int i = y < 0 ? -1 : y / P(ROW); return i < rows.Count ? i : -1; }
    protected override void OnMouseMove(MouseEventArgs e) { if (Cursor.Position == mouse) return; mouse = Cursor.Position; int i = RowAt(e.Location); if (i >= 0 && i != sel) { sel = i; Invalidate(); } }   // the window grew under a mouse that did not move
    protected override void OnMouseUp(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Run(RowAt(e.Location), (ModifierKeys & Keys.Control) != 0); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; g.Clear(Back); if (fText == null) return;
        TextFormatFlags F = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding, M = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding; Size all = new Size(9999, 99);
        TextRenderer.DrawText(g, "\uE721", fIcon, new Rectangle(P(22), 0, P(30), P(HEAD)), Dim, F);
        if (rows.Count == 0 && !none) return;
        using (Pen p = new Pen(Line)) g.DrawLine(p, 0, P(HEAD), Width, P(HEAD));
        int y = P(HEAD) + P(PAD);
        if (rows.Count == 0) { TextRenderer.DrawText(g, L("Нічого не знайдено", "Nothing found"), fText, new Rectangle(P(22), y, Width - P(44), P(ROW)), Dim, F); return; }
        for (int i = 0; i < rows.Count; i++, y += P(ROW))
        {
            Row r = rows[i];
            if (i == sel) { g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; using (SolidBrush b = new SolidBrush(Sel)) using (System.Drawing.Drawing2D.GraphicsPath p = Round(new RectangleF(P(PAD), y, Width - P(PAD) * 2, P(ROW)), P(9))) g.FillPath(b, p); }
            Image im; lock (pics) pics.TryGetValue(r.Key, out im);
            if (im != null) g.DrawImage(im, P(20), y + (P(ROW) - im.Height) / 2, im.Width, im.Height); else if (r.Key == "=") TextRenderer.DrawText(g, "\uE8EF", fIcon, new Rectangle(P(24), y, P(28), P(ROW)), Dim, F);
            string kind = i == sel && r.Alt != null ? L("Ctrl+Enter: показати в теці", "Ctrl+Enter: show in folder") : r.Kind; int kw = TextRenderer.MeasureText(g, kind, fNote, all, M).Width, right = Width - P(22);
            TextRenderer.DrawText(g, kind, fNote, new Rectangle(right - kw, y, kw + 2, P(ROW)), Dim, F);
            int x = P(60), room = right - kw - P(16) - x, tw = Math.Min(room, TextRenderer.MeasureText(g, r.Text, fText, all, M).Width + 2);
            TextRenderer.DrawText(g, r.Text, fText, new Rectangle(x, y, tw, P(ROW)), Ink, F);
            int left = room - tw - P(12); if (r.Note.Length > 0 && left > P(60)) TextRenderer.DrawText(g, r.Note, fNote, new Rectangle(x + tw + P(12), y + P(1), left, P(ROW)), Dim, F | TextFormatFlags.PathEllipsis);
        }
    }
    static System.Drawing.Drawing2D.GraphicsPath Round(RectangleF r, float q)
    {
        System.Drawing.Drawing2D.GraphicsPath p = new System.Drawing.Drawing2D.GraphicsPath(); q *= 2;
        p.AddArc(r.X, r.Y, q, q, 180, 90); p.AddArc(r.Right - q, r.Y, q, q, 270, 90); p.AddArc(r.Right - q, r.Bottom - q, q, q, 0, 90); p.AddArc(r.X, r.Bottom - q, q, q, 90, 90); p.CloseFigure(); return p;
    }
}
// + - * / ^ % ( ) like in the search of the page (spot3.js): 200 + 10% = 220
class Sum
{
    string s; int i;
    class Bad : Exception { }
    public static bool Try(string t, out double v)
    {
        v = 0; t = Regex.Replace(t, @"\s+", "").Replace(',', '.'); t = Regex.Replace(Regex.Replace(Regex.Replace(t, "[×хx]", "*"), "[÷:]", "/"), "−", "-").TrimEnd('=');
        if (!Regex.IsMatch(t, @"^[\d.+\-*/^%()]+$") || !Regex.IsMatch(t, @"\d[+\-*/^%]")) return false;
        try { Sum m = new Sum(); m.s = t; v = m.Add(); return m.i == t.Length && !double.IsNaN(v) && !double.IsInfinity(v); } catch (Bad) { return false; }
    }
    char C { get { return i < s.Length ? s[i] : '\0'; } }
    double Atom()
    {
        double v; if (i > 400) throw new Bad();
        if (C == '-') { i++; return -Pow(); } if (C == '+') { i++; return Pow(); }
        if (C == '(') { i++; v = Add(); if (C != ')') throw new Bad(); i++; }
        else { Match m = new Regex(@"\G(\d+\.?\d*|\.\d+)").Match(s, i); if (!m.Success) throw new Bad(); i += m.Length; v = double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture); }
        while (C == '%' && !(i + 1 < s.Length && (char.IsDigit(s[i + 1]) || s[i + 1] == '.' || s[i + 1] == '('))) { i++; v /= 100; }
        return v;
    }
    double Pow() { double v = Atom(); if (C == '^') { i++; return Math.Pow(v, Pow()); } return v; }
    double Mul() { double v = Pow(); while (C == '*' || C == '/' || C == '%') { char o = C; i++; double b = Pow(); v = o == '*' ? v * b : o == '/' ? v / b : v % b; } return v; }
    double Add() { double v = Mul(); while (C == '+' || C == '-') { char o = C; i++; int j = i; double b = Mul(); if (Regex.IsMatch(s.Substring(j, i - j), @"^[\d.]+%$")) b *= v; v = o == '+' ? v + b : v - b; } return v; }
}

// 2.0 (stage 2.5): the time spent in every program, for the widget "Activity" (act5.js). Counted only while some monitor shows the widget, kept for 24 hours in activity.txt
// (names of programs only) and never sent anywhere. The titles of windows stay in the memory. Time lies in slots of 10 minutes (UTC); "the current session" is worked out from them by the page.
static class Usage
{
    class Row { public string Id, Name = "", Path = "", Exe = ""; public Dictionary<int, int> S = new Dictionary<int, int>(); public Dictionary<string, Row> W = new Dictionary<string, Row>(); }   // S: slot -> milliseconds, W: its windows
    const int DAY = 144, AWAY = 180, FILM = 10800;   // seconds without keyboard and mouse: nobody is here; a film (the screen is kept on AND there is sound) is watched for longer. Some programs keep the screen on all the time, so that alone says nothing
    public static string FileName;
    static readonly object lk = new object();
    static readonly Dictionary<string, Row> rows = new Dictionary<string, Row>();
    static readonly List<string> who = new List<string>();   // the monitors that show the widget
    static bool titles = true, loaded = false, dirty = false; static string cur = ""; static int at = 0, saved = 0; static System.Threading.Timer timer;
    [DllImport("powrprof.dll")] static extern int CallNtPowerInformation(int level, IntPtr i, int il, out uint o, int ol);
    static bool ScreenHeld() { uint e; return CallNtPowerInformation(16, IntPtr.Zero, 0, out e, 4) == 0 && (e & 2) != 0; }   // SystemExecutionState, ES_DISPLAY_REQUIRED
    static int Slot { get { return (int)((DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMinutes / 10); } }

    public static void Switch(string mon, bool on, bool wins)
    {
        lock (lk)
        {
            Load(); who.Remove(mon ?? ""); if (on) { who.Add(mon ?? ""); titles = wins; }
            if (!titles) foreach (Row r in rows.Values) r.W.Clear();
            if (who.Count > 0 && timer == null) { at = Environment.TickCount; timer = new System.Threading.Timer(delegate { try { Tick(); } catch (Exception) { } }, null, 3000, 3000); }
            else if (who.Count == 0 && timer != null) { timer.Dispose(); timer = null; cur = ""; Save(); }
        }
    }
    public static void Clear() { lock (lk) { Load(); rows.Clear(); dirty = true; Save(); } }
    static void Tick()
    {
        string[] f = null; uint idle = Afk.Seconds(); if (idle < AWAY || (idle < FILM && ScreenHeld() && Snd.Playing())) f = TaskWins.Front();
        lock (lk)
        {
            if (timer == null) return;
            int now = Environment.TickCount, dt = unchecked(now - at); at = now; cur = "";
            if (f == null || dt <= 0 || dt > 15000) return;   // a longer step = the computer slept
            string id = f[0].Length == 0 ? "desk" : Shell.Id("act:" + f[0]); Row r;
            if (!rows.TryGetValue(id, out r)) { r = new Row(); r.Id = id; rows[id] = r; }
            r.Name = f[0]; r.Path = f[1]; r.Exe = f[2]; cur = id; int s = Slot; Add(r, s, dt);
            string t = titles ? Title(f[3], f[0]) : ""; Row w;
            if (t.Length > 0) { if (!r.W.TryGetValue(t, out w)) { if (r.W.Count > 250) Old(r.W, s - 6); if (r.W.Count > 250) r.W.Clear(); w = new Row(); r.W[t] = w; } Add(w, s, dt); }
            dirty = true; if (unchecked(now - saved) > 60000) { Old(rows, s - DAY); foreach (Row x in rows.Values) Old(x.W, s - DAY); Save(); }
        }
    }
    static void Add(Row r, int s, int ms) { int v; r.S.TryGetValue(s, out v); r.S[s] = v + ms; }
    static void Old(Dictionary<string, Row> d, int min)
    {
        foreach (string k in new List<string>(d.Keys))
        {
            Row r = d[k]; foreach (int s in new List<int>(r.S.Keys)) if (s <= min) r.S.Remove(s);
            if (r.S.Count == 0) d.Remove(k);
        }
    }
    // "(3) Song - YouTube - Google Chrome" -> "Song - YouTube"; a private window has no title here
    static string Title(string t, string prog)
    {
        if (Regex.IsMatch(t, @"incognito|inprivate|private brows|інкогніто|инкогнито|приватн|анонімн", RegexOptions.IgnoreCase)) return "";
        t = Regex.Replace(t, "[​-‏ ]", " ").Replace("  ", " ").Trim(); t = Regex.Replace(t, @"^(\(\d+\+?\)|[●•*])\s*", "");
        t = Regex.Replace(t, @"\s[-–—]\s(Google Chrome|Microsoft ?Edge|Mozilla Firefox|Opera|Brave|Vivaldi|" + Regex.Escape(prog) + @")( \([^)]*\))?$", "", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"\s(and|та ще|і ще|и еще|и ещё)\s\d+\s(more|стор|стр).*$", "");   // Edge counts its tabs in the title
        t = t.Trim(); return t.Length > 120 ? t.Substring(0, 120) : t;
    }
    static void Load()
    {
        if (loaded) return; loaded = true;
        try
        {
            if (FileName == null || !File.Exists(FileName)) return;
            foreach (string ln in File.ReadAllLines(FileName, Encoding.UTF8))
            {
                string[] p = ln.Split('\t'); if (p.Length < 5) continue; Row r = new Row(); r.Id = p[0]; r.Name = p[1]; r.Path = p[2]; r.Exe = p[3];
                foreach (string x in p[4].Split(' ')) { string[] kv = x.Split(':'); int k, v; if (kv.Length == 2 && int.TryParse(kv[0], out k) && int.TryParse(kv[1], out v)) r.S[k] = v; }
                rows[r.Id] = r;
            }
            Old(rows, Slot - DAY);
        }
        catch (Exception) { }
    }
    public static void Save()
    {
        lock (lk)
        {
            saved = Environment.TickCount; if (!dirty || FileName == null) return;
            try
            {
                List<string> l = new List<string>();
                foreach (Row r in rows.Values) { List<string> s = new List<string>(); foreach (KeyValuePair<int, int> kv in r.S) s.Add(kv.Key + ":" + kv.Value); l.Add(string.Join("\t", new string[] { r.Id, r.Name.Replace('\t', ' '), r.Path, r.Exe, string.Join(" ", s.ToArray()) })); }
                File.WriteAllLines(FileName + ".tmp", l.ToArray(), new UTF8Encoding(false)); if (File.Exists(FileName)) File.Delete(FileName); File.Move(FileName + ".tmp", FileName); dirty = false;
            }
            catch (Exception) { }
        }
    }
    static string Slots(Row r, int s) { StringBuilder sb = new StringBuilder(); foreach (KeyValuePair<int, int> kv in r.S) if (kv.Key > s - DAY) sb.Append(sb.Length > 0 ? "," : "").Append('[').Append(kv.Key).Append(',').Append((kv.Value + 500) / 1000).Append(']'); return sb.ToString(); }
    // s: [slot, seconds]. Without an id: the programs; with one: the windows of that program
    public static string Json(string id)
    {
        lock (lk)
        {
            Load(); int s = Slot, i = 0; Row p; StringBuilder sb = new StringBuilder("{\"on\":").Append(timer != null ? "true" : "false").Append(",\"s\":").Append(s).Append(",\"cur\":\"").Append(cur).Append('"');
            if (!string.IsNullOrEmpty(id))
            {
                sb.Append(",\"w\":["); if (rows.TryGetValue(id, out p)) foreach (KeyValuePair<string, Row> kv in p.W) sb.Append(i++ > 0 ? "," : "").Append("{\"n\":\"").Append(Shell.Esc(kv.Key)).Append("\",\"s\":[").Append(Slots(kv.Value, s)).Append("]}");
                return sb.Append("]}").ToString();
            }
            sb.Append(",\"a\":[");
            foreach (Row r in rows.Values)
                sb.Append(i++ > 0 ? "," : "").Append("{\"id\":\"").Append(r.Id).Append("\",\"n\":\"").Append(Shell.Esc(r.Name)).Append("\",\"x\":\"").Append(Shell.Esc(r.Exe)).Append("\",\"g\":").Append(Regex.IsMatch(r.Path, @"\\(steamapps|epic games|riot games|gog games|gog galaxy\\games|ubisoft game launcher\\games|xboxgames|battle\.net|roblox)\\", RegexOptions.IgnoreCase) ? 1 : 0).Append(",\"s\":[").Append(Slots(r, s)).Append("]}");
            return sb.Append("]}").ToString();
        }
    }
    public static string Icon(string id, string dir) { string p = ""; lock (lk) { Row r; if (id != null && rows.TryGetValue(id, out r)) p = r.Path; } return p.Length == 0 ? "" : AppList.IconOf("u" + id, p, dir); }
}

// the sound of Windows: the devices (also Bluetooth headphones that are not connected yet), the main volume, the volume of every program
static class Snd
{
    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class PolicyCom { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnum { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IColl c); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDev d); [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IDev d); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IColl { [PreserveSig] int GetCount(out uint n); [PreserveSig] int Item(uint i, out IDev d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDev
    {
        [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int access, out Shell.IPropertyStore s);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); [PreserveSig] int GetState(out int st);
    }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVol
    {
        [PreserveSig] int Reg(IntPtr p); [PreserveSig] int Unreg(IntPtr p); [PreserveSig] int GetChannelCount(out uint n); [PreserveSig] int SetDb(float v, ref Guid g); [PreserveSig] int Set(float v, ref Guid g);
        [PreserveSig] int GetDb(out float v); [PreserveSig] int Get(out float v); [PreserveSig] int SetChDb(uint c, float v, ref Guid g); [PreserveSig] int SetCh(uint c, float v, ref Guid g);
        [PreserveSig] int GetChDb(uint c, out float v); [PreserveSig] int GetCh(uint c, out float v); [PreserveSig] int SetMute(int m, ref Guid g); [PreserveSig] int GetMute(out int m);
    }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMgr { [PreserveSig] int A(IntPtr a, int b, out IntPtr c); [PreserveSig] int B(IntPtr a, int b, out IntPtr c); [PreserveSig] int GetSessionEnumerator(out ISesEnum e); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISesEnum { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISes
    {
        [PreserveSig] int GetState(out int s); [PreserveSig] int GetDisplayName(out IntPtr p); [PreserveSig] int SetDisplayName(IntPtr p, IntPtr g); [PreserveSig] int GetIconPath(out IntPtr p); [PreserveSig] int SetIconPath(IntPtr p, IntPtr g);
        [PreserveSig] int GetGroupingParam(out Guid g); [PreserveSig] int SetGroupingParam(IntPtr a, IntPtr b); [PreserveSig] int Reg(IntPtr p); [PreserveSig] int Unreg(IntPtr p);
        [PreserveSig] int GetSessionIdentifier(out IntPtr p); [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr p); [PreserveSig] int GetProcessId(out uint pid); [PreserveSig] int IsSystemSoundsSession();
    }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISVol { [PreserveSig] int Set(float v, ref Guid g); [PreserveSig] int Get(out float v); [PreserveSig] int SetMute(int m, ref Guid g); [PreserveSig] int GetMute(out int m); }
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolicy
    {
        [PreserveSig] int P1(); [PreserveSig] int P2(); [PreserveSig] int P3(); [PreserveSig] int P4(); [PreserveSig] int P5(); [PreserveSig] int P6(); [PreserveSig] int P7(); [PreserveSig] int P8(); [PreserveSig] int P9(); [PreserveSig] int P10();
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
    }
    [ComImport, Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ITopo { [PreserveSig] int GetConnectorCount(out uint n); [PreserveSig] int GetConnector(uint i, out IConn c); }
    [ComImport, Guid("9c2c4058-23f5-41de-877a-df3af236a09e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IConn
    {
        [PreserveSig] int GetType_(out int t); [PreserveSig] int GetDataFlow(out int f); [PreserveSig] int ConnectTo(IntPtr c); [PreserveSig] int Disconnect(); [PreserveSig] int IsConnected(out int b);
        [PreserveSig] int GetConnectedTo(out IConn c); [PreserveSig] int GetConnectorIdConnectedTo(out IntPtr p); [PreserveSig] int GetDeviceIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }
    [StructLayout(LayoutKind.Sequential)] struct KSP { public Guid Set; public int Id, Flags; }
    [ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IKs { [PreserveSig] int KsProperty(ref KSP p, int len, IntPtr data, int dlen, out int ret); }

    static Guid none = Guid.Empty;
    static readonly Shell.PKEY PK_NAME = new Shell.PKEY("a45c254e-df1c-4efd-8020-67d146a850e0", 2), PK_HW = new Shell.PKEY("026e516e-b814-414b-83cd-856d6fef4822", 2), PK_FORM = new Shell.PKEY("1da5d803-d492-4edd-8c23-e0c0ffee7f0e", 0), PK_BOX = new Shell.PKEY("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c", 2);
    static object Act(IDev d, string iid) { Guid g = new Guid(iid); object o; return d != null && d.Activate(ref g, 23, IntPtr.Zero, out o) == 0 ? o : null; }
    static IEnum En() { return (IEnum)new AudioTap.MMDeviceEnumeratorCom(); }
    // something can be heard right now
    public static bool Playing() { float p = 0; AudioTap.IAudioMeterInformation m = (AudioTap.IAudioMeterInformation)Act(Def(), "C02216F6-8C67-4B5B-9D00-D008E73E0064"); if (m != null) m.GetPeakValue(out p); return p > .0005f; }
    static IDev Def() { IDev d; return En().GetDefaultAudioEndpoint(0, 1, out d) == 0 ? d : null; }
    class Out { public string Id, Name, Hw, Box; public int State, Form; public IDev D; public string Bt; }
    // the device behind an endpoint; for Bluetooth it is the part that can be asked to connect
    static string BtOf(IDev d)
    {
        try
        {
            ITopo t = (ITopo)Act(d, "2A07407E-6497-4A18-9787-32F79BD0D98F"); IConn c; string id;
            if (t != null && t.GetConnector(0, out c) == 0 && c.GetDeviceIdConnectedTo(out id) == 0 && id != null && id.IndexOf("\\bth", StringComparison.OrdinalIgnoreCase) >= 0) return id;
        }
        catch (Exception) { }
        return null;
    }
    static List<Out> Devs(int flow)
    {
        List<Out> l = new List<Out>(); IColl c; uint n; if (En().EnumAudioEndpoints(flow, 1 | 8, out c) != 0 || c.GetCount(out n) != 0) return l;   // active + unplugged
        for (uint i = 0; i < n; i++)
        {
            Out o = new Out(); Shell.IPropertyStore ps; if (c.Item(i, out o.D) != 0 || o.D.GetId(out o.Id) != 0 || o.D.GetState(out o.State) != 0) continue;
            if (o.D.OpenPropertyStore(0, out ps) == 0) { o.Name = Shell.Prop(ps, PK_NAME); o.Hw = Shell.Prop(ps, PK_HW); o.Box = Shell.Prop(ps, PK_BOX); int.TryParse(Shell.Prop(ps, PK_FORM), out o.Form); }
            o.Bt = BtOf(o.D); if (o.State != 1 && o.Bt == null) continue;   // an empty socket
            l.Add(o);
        }
        return l;
    }
    public static string Json(bool apps)
    {
        IDev def = Def(); string did = null; if (def != null) def.GetId(out did);
        float v = 0; int m = 0; IVol vol = (IVol)Act(def, "5CDF2C82-841E-4546-9722-0CF74078229A"); if (vol != null) { vol.Get(out v); vol.GetMute(out m); }
        StringBuilder sb = new StringBuilder("{\"ok\":").Append(vol != null ? "true" : "false").Append(",\"v\":").Append((int)Math.Round(v * 100)).Append(",\"m\":").Append(m != 0 ? 1 : 0).Append(",\"dev\":["); int i = 0; List<string> seen = new List<string>();
        List<Out> outs = Devs(0); outs.Sort(delegate(Out a, Out b) { return a.State != b.State ? a.State.CompareTo(b.State) : 0; });
        foreach (Out o in outs)
        {
            if (o.Bt != null) { string k = o.Box ?? o.Hw ?? o.Id; if (seen.Contains(k)) continue; seen.Add(k); }   // headphones have a music and a call endpoint: one line
            string hw = Regex.Replace(o.Hw ?? "", @"\s*(Stereo|Hands-Free.*|Hands-Free AG Audio)$", "").Trim();
            sb.Append(i++ > 0 ? "," : "").Append("{\"id\":\"").Append(Shell.Id(o.Id)).Append("\",\"n\":\"").Append(Shell.Esc(o.Bt != null && hw.Length > 0 ? hw : o.Name)).Append("\",\"h\":\"").Append(Shell.Esc(o.Bt != null ? "" : hw)).Append("\",\"f\":").Append(o.Form).Append(",\"bt\":").Append(o.Bt != null ? 1 : 0).Append(",\"on\":").Append(o.State == 1 ? 1 : 0).Append(",\"d\":").Append(o.Id == did ? 1 : 0).Append('}');
        }
        sb.Append("],\"app\":["); i = 0; List<string> done = new List<string>();
        if (apps) Sessions(def, delegate(string id, string exe, object s, int st)
        {
            if (done.Contains(id)) return; done.Add(id); float av; int am; ISVol x = (ISVol)s; x.Get(out av); x.GetMute(out am);
            sb.Append(i++ > 0 ? "," : "").Append("{\"id\":\"").Append(id).Append("\",\"n\":\"").Append(exe == null ? "" : Shell.Esc(Shell.NameOf(exe))).Append("\",\"v\":").Append((int)Math.Round(av * 100)).Append(",\"m\":").Append(am != 0 ? 1 : 0).Append(",\"a\":").Append(st == 1 ? 1 : 0).Append('}');
        });
        return sb.Append("]}").ToString();
    }
    static readonly Dictionary<string, string> exes = new Dictionary<string, string>();
    static void Sessions(IDev d, Action<string, string, object, int> f)
    {
        IMgr m = (IMgr)Act(d, "77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"); ISesEnum e; int n; if (m == null || m.GetSessionEnumerator(out e) != 0 || e.GetCount(out n) != 0) return;
        for (int i = 0; i < n; i++)
        {
            try
            {
                object o; if (e.GetSession(i, out o) != 0) continue; ISes s = (ISes)o; int st; uint pid; s.GetState(out st); if (st == 2) continue;   // expired
                if (s.IsSystemSoundsSession() == 0) { f("sys", null, o, st); continue; }
                s.GetProcessId(out pid); string exe = Shell.ExeOf(pid); if (exe.Length == 0) continue;
                string id = Shell.Id(exe); lock (exes) exes[id] = exe; f(id, exe, o, st);
            }
            catch (Exception) { }
        }
    }
    public static string Icon(string id, string dir) { string e; lock (exes) if (id == null || !exes.TryGetValue(id, out e)) return ""; return AppList.IconOf(id, e, dir); }
    // {"v":n} | {"m":0/1} for the main volume, with "app":id for one program; {"dev":id} = play there; {"off":id} = disconnect Bluetooth headphones
    public static bool Set(string b)
    {
        Match ma = Regex.Match(b, "\"app\"\\s*:\\s*\"(\\w{1,16})\""), mv = Regex.Match(b, "\"v\"\\s*:\\s*(\\d{1,3})"), mm = Regex.Match(b, "\"m\"\\s*:\\s*([01])"), md = Regex.Match(b, "\"(dev|off)\"\\s*:\\s*\"(\\w{12})\"");
        if (md.Success) return Use(md.Groups[2].Value, md.Groups[1].Value == "off");
        float v = mv.Success ? Math.Min(100, int.Parse(mv.Groups[1].Value)) / 100f : -1; int mu = mm.Success ? int.Parse(mm.Groups[1].Value) : -1; IDev d = Def(); bool ok = false;
        if (ma.Success) { Sessions(d, delegate(string id, string exe, object s, int st) { if (id != ma.Groups[1].Value) return; ISVol x = (ISVol)s; if (v >= 0) x.Set(v, ref none); if (mu >= 0) x.SetMute(mu, ref none); ok = true; }); return ok; }
        IVol vol = (IVol)Act(d, "5CDF2C82-841E-4546-9722-0CF74078229A"); if (vol == null) return false;
        if (v >= 0) ok = vol.Set(v, ref none) == 0; if (mu >= 0) ok = vol.SetMute(mu, ref none) >= 0; return ok;
    }
    static void Default(string id) { IPolicy p = (IPolicy)new PolicyCom(); for (int r = 0; r < 3; r++) p.SetDefaultEndpoint(id, r); }
    static bool Use(string id, bool off)
    {
        Out o = null; foreach (Out x in Devs(0)) if (Shell.Id(x.Id) == id) o = x;
        if (o == null) return false;
        if (!off && o.State == 1) { Default(o.Id); return true; }
        if (o.Bt == null) return false;
        // Bluetooth: every endpoint of the headphones (music, calls, microphone) is asked to connect / disconnect
        List<Out> all = Devs(0); all.AddRange(Devs(1)); bool any = false;
        foreach (Out x in all)
        {
            if (x.Bt == null || x.Box != o.Box) continue;
            try
            {
                IDev f; if (En().GetDevice(x.Bt, out f) != 0) continue; IKs ks = (IKs)Act(f, "28F54685-06FD-11D2-B27A-00A0C9223196"); if (ks == null) continue;
                KSP p = new KSP(); p.Set = new Guid("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D"); p.Id = off ? 1 : 0; p.Flags = 1; int ret; if (ks.KsProperty(ref p, Marshal.SizeOf(typeof(KSP)), IntPtr.Zero, 0, out ret) == 0) any = true;
            }
            catch (Exception) { }
        }
        if (any && !off)
        {
            Thread t = new Thread(delegate()   // they need a few seconds; then the sound goes there
            {
                for (int i = 0; i < 30; i++) { Thread.Sleep(400); try { IDev d; int st; if (En().GetDevice(o.Id, out d) == 0 && d.GetState(out st) == 0 && st == 1) { Default(o.Id); return; } } catch (Exception) { } }
            });
            t.IsBackground = true; t.Start();
        }
        return any;
    }
}

// the network: what this computer is connected to, the Wi-Fi networks around it, connecting to a known one
static class Wifi
{
    [DllImport("wlanapi.dll")] static extern int WlanOpenHandle(uint ver, IntPtr r, out uint neg, out IntPtr h);
    [DllImport("wlanapi.dll")] static extern int WlanCloseHandle(IntPtr h, IntPtr r);
    [DllImport("wlanapi.dll")] static extern int WlanEnumInterfaces(IntPtr h, IntPtr r, out IntPtr list);
    [DllImport("wlanapi.dll")] static extern int WlanGetAvailableNetworkList(IntPtr h, ref Guid itf, uint flags, IntPtr r, out IntPtr list);
    [DllImport("wlanapi.dll")] static extern int WlanScan(IntPtr h, ref Guid itf, IntPtr ssid, IntPtr ie, IntPtr r);
    [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr p);
    [StructLayout(LayoutKind.Sequential)] struct PARAMS { public int Mode; [MarshalAs(UnmanagedType.LPWStr)] public string Profile; public IntPtr Ssid, Bssids; public int Bss; public uint Flags; }
    [DllImport("wlanapi.dll")] static extern int WlanConnect(IntPtr h, ref Guid itf, ref PARAMS p, IntPtr r);
    class Net { public string Name, Profile; public int Q; public bool On, Sec; }
    static List<Net> List(string connect, out bool card, out bool done)
    {
        List<Net> l = new List<Net>(); card = false; done = false; uint neg; IntPtr h, il;
        try { if (WlanOpenHandle(2, IntPtr.Zero, out neg, out h) != 0) return l; } catch (Exception) { return l; }   // no Wi-Fi service
        try
        {
            if (WlanEnumInterfaces(h, IntPtr.Zero, out il) != 0) return l;
            Guid itf = Guid.Empty; if (Marshal.ReadInt32(il) > 0) { card = true; itf = (Guid)Marshal.PtrToStructure(new IntPtr(il.ToInt64() + 8), typeof(Guid)); } WlanFreeMemory(il); if (!card) return l;
            IntPtr nl; if (WlanGetAvailableNetworkList(h, ref itf, 0, IntPtr.Zero, out nl) != 0) return l;   // Windows 11 24H2+ refuses while "location" is off: only the connected network is shown then
            int n = Marshal.ReadInt32(nl);
            for (int i = 0; i < n; i++)
            {
                long p = nl.ToInt64() + 8 + i * 628L; Net e = new Net(); e.Profile = Marshal.PtrToStringUni(new IntPtr(p)); int len = Math.Min(32, Marshal.ReadInt32(new IntPtr(p + 512))); byte[] sb = new byte[len]; Marshal.Copy(new IntPtr(p + 516), sb, 0, len);
                e.Name = Encoding.UTF8.GetString(sb); e.Q = Marshal.ReadInt32(new IntPtr(p + 604)); e.Sec = Marshal.ReadInt32(new IntPtr(p + 608)) != 0; e.On = (Marshal.ReadInt32(new IntPtr(p + 620)) & 1) != 0;
                if (e.Name.Length == 0) continue; Net old = null; foreach (Net x in l) if (x.Name == e.Name) old = x;
                if (old == null) l.Add(e); else { old.On |= e.On; old.Q = Math.Max(old.Q, e.Q); if (old.Profile.Length == 0) old.Profile = e.Profile; }
            }
            WlanFreeMemory(nl);
            if (connect != null) foreach (Net e in l) if (Shell.Id(e.Name) == connect && e.Profile.Length > 0) { PARAMS q = new PARAMS(); q.Profile = e.Profile; q.Bss = 1; done = WlanConnect(h, ref itf, ref q, IntPtr.Zero) == 0; }
            if (connect == null) WlanScan(h, ref itf, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        }
        finally { WlanCloseHandle(h, IntPtr.Zero); }
        l.Sort(delegate(Net a, Net b) { return a.On != b.On ? (a.On ? -1 : 1) : (a.Profile.Length > 0) != (b.Profile.Length > 0) ? (a.Profile.Length > 0 ? -1 : 1) : b.Q - a.Q; });
        return l;
    }
    public static bool Connect(string id) { bool c, d; List(id, out c, out d); return d; }
    // the name Windows gives the connected network (works without the "location" permission)
    static string NlmName()
    {
        try
        {
            object m = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B")));
            foreach (object n in (System.Collections.IEnumerable)m.GetType().InvokeMember("GetNetworks", System.Reflection.BindingFlags.InvokeMethod, null, m, new object[] { 1 }))
                return n.GetType().InvokeMember("GetName", System.Reflection.BindingFlags.InvokeMethod, null, n, null) as string;
        }
        catch (Exception) { }
        return "";
    }
    // k: wifi | lan | none; l only with full
    public static string Json(bool full)
    {
        string k = "none"; int q = -1;
        try
        {
            foreach (System.Net.NetworkInformation.NetworkInterface a in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (a.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up || a.GetIPProperties().GatewayAddresses.Count == 0) continue;
                if (a.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211) { k = "wifi"; break; }
                if (a.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Ethernet) k = "lan";
            }
        }
        catch (Exception) { }
        bool card = false, d; List<Net> l = full || k == "wifi" ? List(full ? null : "", out card, out d) : new List<Net>(); string name = k == "none" ? "" : null;
        foreach (Net e in l) if (e.On && k == "wifi") { name = e.Name; q = e.Q; }
        if (name == null) name = NlmName();
        StringBuilder sb = new StringBuilder("{\"k\":\"").Append(k).Append("\",\"n\":\"").Append(Shell.Esc(name)).Append("\",\"q\":").Append(q).Append(",\"card\":").Append(card ? 1 : 0).Append(",\"l\":["); int i = 0;
        if (full) foreach (Net e in l) { if (i >= 14) break; sb.Append(i++ > 0 ? "," : "").Append("{\"id\":\"").Append(Shell.Id(e.Name)).Append("\",\"n\":\"").Append(Shell.Esc(e.Name)).Append("\",\"q\":").Append(e.Q).Append(",\"on\":").Append(e.On ? 1 : 0).Append(",\"kn\":").Append(e.Profile.Length > 0 ? 1 : 0).Append(",\"sec\":").Append(e.Sec ? 1 : 0).Append('}'); }
        return sb.Append("]}").ToString();
    }
}

// "hide the desktop icons" and "hide the Windows taskbar" (its own auto-hide: it still comes when the mouse touches the edge).
// Whatever was changed is written to the registry first and put back when the program ends; if it is killed, the guard process (--guard) puts it back.
static class DeskHide
{
    const string KEY = @"Software\YamatoDesktop";
    [StructLayout(LayoutKind.Sequential)] struct ABD { public int cb; public IntPtr h; public uint msg, edge; public Native.RECT rc; public IntPtr lp; }
    [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(uint m, ref ABD d);
    public const string MUTEX = "YamatoDesktopHostSingleInstance";
    static int Reg(string n) { try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(KEY)) { object v = k == null ? null : k.GetValue(n); return v == null ? -1 : Convert.ToInt32(v); } } catch (Exception) { return -1; } }
    static void Reg(string n, int v) { try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(KEY)) if (v < 0) k.DeleteValue(n, false); else k.SetValue(n, v); } catch (Exception) { } }
    static ABD New() { ABD d = new ABD(); d.cb = Marshal.SizeOf(typeof(ABD)); d.h = Native.FindWindow("Shell_TrayWnd", null); return d; }
    static int BarState() { ABD d = New(); return SHAppBarMessage(4, ref d).ToInt32(); }
    static void BarState(int s) { ABD d = New(); d.lp = new IntPtr(s); SHAppBarMessage(10, ref d); }
    static IntPtr Icons()
    {
        IntPtr dv = Native.FindWindowEx(Native.FindWindow("Progman", null), IntPtr.Zero, "SHELLDLL_DefView", null), w = IntPtr.Zero;
        while (dv == IntPtr.Zero && (w = Native.FindWindowEx(IntPtr.Zero, w, "WorkerW", null)) != IntPtr.Zero) dv = Native.FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null);
        return dv == IntPtr.Zero ? IntPtr.Zero : Native.FindWindowEx(dv, IntPtr.Zero, "SysListView32", null);
    }
    static bool icons, bar; static bool guard = false;
    public static string Json() { return "{\"icons\":" + (icons ? "true" : "false") + ",\"bar\":" + (bar ? "true" : "false") + "}"; }
    public static void Start() { icons = Reg("HideIcons") == 1; bar = Reg("HideTaskbar") == 1; if (!icons) Restore("icons"); if (!bar) Restore("bar"); Keep(true); }   // also puts back what a killed run left behind
    public static void Set(string what, bool on)
    {
        if (what == "icons") { icons = on; Reg("HideIcons", on ? 1 : 0); } else if (what == "bar") { bar = on; Reg("HideTaskbar", on ? 1 : 0); } else return;
        if (on) Keep(true); else Restore(what);
    }
    // also every few seconds: Explorer may have been restarted (then the icons are back). "first": the taskbar is set once; a user who shows it again in the Windows settings wins
    public static void Keep(bool first)
    {
        if (!icons && !bar) return;
        StartGuard();
        if (icons) { IntPtr l = Icons(); if (l != IntPtr.Zero && Native.IsWindowVisible(l)) { Reg("IconsWere", 1); Native.ShowWindow(l, 0); } }
        if (bar && first) { int s = BarState(); if ((s & 1) == 0) { Reg("TaskbarWas", s); BarState(s | 1); } }
    }
    public static void Restore() { Restore("icons"); Restore("bar"); }
    static void Restore(string what)
    {
        if (what == "icons" && Reg("IconsWere") == 1) { IntPtr l = Icons(); if (l != IntPtr.Zero) { Native.ShowWindow(l, 5); Reg("IconsWere", -1); } }
        if (what == "bar") { int s = Reg("TaskbarWas"); if (s >= 0) { BarState(s); Reg("TaskbarWas", -1); } }
    }
    static void StartGuard()
    {
        if (guard) return; guard = true;
        try { ProcessStartInfo p = new ProcessStartInfo(Application.ExecutablePath, "--guard0 " + Process.GetCurrentProcess().Id); p.UseShellExecute = false; using (Process q = Process.Start(p)) { } } catch (Exception) { guard = false; }
    }
    // --guard0 only starts --guard and ends, so the guard is nobody's child and does not die together with the main program
    public static bool Guard(string[] a)
    {
        int pid; if (a.Length < 2 || (a[0] != "--guard" && a[0] != "--guard0") || !int.TryParse(a[1], out pid)) return false;
        if (a[0] == "--guard0") { try { ProcessStartInfo p = new ProcessStartInfo(Application.ExecutablePath, "--guard " + pid); p.UseShellExecute = false; using (Process q = Process.Start(p)) { } } catch (Exception) { } return true; }
        try { Process.GetProcessById(pid).WaitForExit(); } catch (Exception) { }
        Thread.Sleep(4000);   // a restart or an update: the new program takes over
        try { Mutex m = Mutex.OpenExisting(MUTEX); m.Close(); return true; } catch (Exception) { }
        Restore(); return true;
    }
}

static class Program
{
    // Per-Monitor-V2 DPI awareness: monitors with different scaling (100% / 150% ...) all report real pixels,
    // so every wallpaper window gets exactly the size of its monitor. Falls back to the old system-wide mode on old Windows 10.
    static void SetDpi()
    {
        try { if (Native.SetProcessDpiAwarenessContext(new IntPtr(-4))) return; } catch (Exception) { }
        try { Native.SetProcessDPIAware(); } catch (Exception) { }
    }
    [STAThread]
    static void Main(string[] args)
    {
        if (DeskHide.Guard(args)) return;
        try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.AboveNormal; } catch (Exception) { }
        SetDpi();
        bool created;
        Mutex m = new Mutex(true, DeskHide.MUTEX, out created);
        if (!created) return;
        Application.EnableVisualStyles();
        Application.Run(new HostContext());
        GC.KeepAlive(m);
        Environment.Exit(0);   // 4.0: never leave a ghost process behind
    }
}
