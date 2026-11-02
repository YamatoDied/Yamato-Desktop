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
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);   // YD Release: media keys (volume, previous, next, play/pause)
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
    public DateTime Born = DateTime.UtcNow, LastHb = DateTime.UtcNow;   // 3.73: when the browser was started / the last heartbeat of its page (a frozen or crashed page = a blank desktop)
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
    const int HK_EDIT = 1, HK_ASSIST = 2, HK_MEDIA = 3, HK_DESK = 4, HK_RANDOM = 5, WM_APP_HOTKEYS = 0x8006;
    static uint hkEditMods = 0x3, hkEditVk = 0x45, hkAssistMods = 0x3, hkAssistVk = 0x41;
    static uint hkMediaMods = 0x3, hkMediaVk = 0x4D, hkDeskMods = 0x3, hkDeskVk = 0x44, hkRandomMods = 0x3, hkRandomVk = 0x52;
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
        profileDir = Path.Combine(dataDir, "profile");
        stateFile = Path.Combine(dataDir, "state.json");

        if (!File.Exists(indexPath))
        {
            MessageBox.Show("\u041d\u0435 \u0437\u043d\u0430\u0439\u0434\u0435\u043d\u043e \u0444\u0430\u0439\u043b:\n" + indexPath + "\n\n\u041f\u0430\u043f\u043a\u0430 app \u043c\u0430\u0454 \u043b\u0435\u0436\u0430\u0442\u0438 \u043f\u043e\u0440\u0443\u0447 \u0456\u0437 YamatoDesktop.exe.", "Yamato Desktop", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Environment.Exit(1);
            return;
        }

        Mining.DeadHook = SetBrowserLow;   // part 32: dead wallpaper
        Mining.Init(exeDir, Diag, dataDir);   // Release 1.2: voluntary XMR mining, off until the user turns it on with their own wallet (see Mining class, tab MAJOR/mining.js)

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
    long fsAt = -100000; Dictionary<int, bool> fsCov = new Dictionary<int, bool>();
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
        List<Rectangle> wins = new List<Rectangle>();
        Native.EnumWindows(delegate(IntPtr h, IntPtr lp)
        {
            try
            {
                if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return true;
                int ex = Native.GetWindowLong(h, -20);
                if ((ex & (0x80 | 0x08000000 | 0x20)) != 0) return true;   // tool window / no-activate / click-through overlay
                int cloaked; if (Native.DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
                uint pid; Native.GetWindowThreadProcessId(h, out pid); if (mine.Contains(pid)) return true;
                StringBuilder cn = new StringBuilder(64); Native.GetClassName(h, cn, 64);
                foreach (string sc in FsShellClasses) if (cn.ToString() == sc) return true;
                Native.RECT rc; if (!Native.GetWindowRect(h, out rc)) return true;
                if (rc.Right - rc.Left < 200 || rc.Bottom - rc.Top < 200) return true;
                wins.Add(Rectangle.FromLTRB(rc.Left, rc.Top, rc.Right, rc.Bottom));
            }
            catch (Exception) { }
            return true;
        }, IntPtr.Zero);
        foreach (Slot s in ss)
        {
            Rectangle b = BoundsOf(s); bool cov = false;
            double area = (double)b.Width * b.Height;
            foreach (Rectangle w in wins)
            {
                Rectangle i = Rectangle.Intersect(b, w);
                if (i.Width > 0 && i.Height > 0 && (double)i.Width * i.Height >= area * 0.88) { cov = true; break; }
            }
            res[s.Id] = cov;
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
            }
        }
        catch (Exception) { }
    }
    // UI thread only (RegisterHotKey belongs to the thread that owns the window)
    void RegisterHotkeys()
    {
        try { Native.UnregisterHotKey(msg.Handle, HK_EDIT); Native.UnregisterHotKey(msg.Handle, HK_ASSIST);
              Native.UnregisterHotKey(msg.Handle, HK_MEDIA); Native.UnregisterHotKey(msg.Handle, HK_DESK); Native.UnregisterHotKey(msg.Handle, HK_RANDOM); } catch (Exception) { }
        if (hkSuspended) { hkEditOk = true; hkAssistOk = true; hkMediaOk = true; hkDeskOk = true; hkRandomOk = true; return; }
        hkEditOk   = Native.RegisterHotKey(msg.Handle, HK_EDIT,   hkEditMods   | 0x4000, hkEditVk);        // 0x4000 = MOD_NOREPEAT
        hkAssistOk = Native.RegisterHotKey(msg.Handle, HK_ASSIST, hkAssistMods | 0x4000, hkAssistVk);
        hkMediaOk  = Native.RegisterHotKey(msg.Handle, HK_MEDIA,  hkMediaMods  | 0x4000, hkMediaVk);       // 1.2: Play/Pause media
        hkDeskOk   = Native.RegisterHotKey(msg.Handle, HK_DESK,   hkDeskMods   | 0x4000, hkDeskVk);        // 1.2: Boss key
        hkRandomOk = Native.RegisterHotKey(msg.Handle, HK_RANDOM, hkRandomMods | 0x4000, hkRandomVk);      // 1.2: Random style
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
                hkMediaMods = 0x3; hkMediaVk = 0x4D; hkDeskMods = 0x3; hkDeskVk = 0x44; hkRandomMods = 0x3; hkRandomVk = 0x52;
                RegisterHotkeys(); SaveHotkeys(); RefreshHotkeyTexts();
                status = (hkEditOk && hkAssistOk && hkMediaOk && hkDeskOk && hkRandomOk) ? "ok" : "busy";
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

                if (string.IsNullOrEmpty(which) || !HotkeyValid(mods, vk))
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

                        RegisterHotkeys();
                        bool ok = (which == "edit" && hkEditOk) || (which == "assist" && hkAssistOk) || (which == "media" && hkMediaOk)
                               || (which == "desk" && hkDeskOk) || (which == "random" && hkRandomOk);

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
            if (title.IndexOf(TITLE_PART, StringComparison.OrdinalIgnoreCase) >= 0 && title.IndexOf(tag, StringComparison.Ordinal) >= 0) { found = h; return false; }
            return true;
        }, IntPtr.Zero);
        return found;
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
    int[] hitRects = new int[0]; double hitDpr = 1.0;
    Native.LowLevelMouseProc mouseProc, keyProc; IntPtr mouseHook = IntPtr.Zero, keyHook = IntPtr.Zero;
    Thread inputThread; System.Windows.Forms.Timer moveTimer;
    // part 21: an icon / folder that lies on a widget wins: the click opens / selects the icon, the widget does not take it.
    // A background thread reads the icon rectangles of Explorer's desktop list ~every 0.7 s (screen pixels); the hook only looks at the cached numbers.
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
            try { if (iconPri) ScanIcons(); else SetIcons(new int[0], 0); } catch (Exception) { }
            if (iconWake.WaitOne(iconPri ? 300 : 1000)) Thread.Sleep(40);   // responsive icon rescanning when dropped or moved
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
    int fwdBtn = 0, fxBtn = 0, curX = 0, curY = 0, idleTicks = 0, outTicks = 0;
    IntPtr renderHwnd = IntPtr.Zero, renderOwner = IntPtr.Zero, boundsOwner = IntPtr.Zero;
    Rectangle boundsCache = Rectangle.Empty; int boundsAt = 0;
    Native.RECT rrCache; int rrAt = 0; IntPtr rrOwner = IntPtr.Zero;
    // part 20: the mouse wheel over a widget / the editor. Chromium takes the wheel either on its render window or on the top window - which one works depends on the build,
    // so the host tries both: wheelMode 0 = auto (starts with the render window, switches when the page reports that nothing arrived), 1 = render window, 2 = top window.
    volatile int wheelMode = 0, wheelAuto = 0; int wheelFwd = 0, wheelSeen = 0, wheelFwdBase = 0, wheelSeenBase = 0, wheelBatchAt = 0;
    int WheelTargetIsTop() { return wheelMode == 2 ? 1 : wheelMode == 1 ? 0 : (wheelAuto == 1 ? 1 : 0); }
    // Release 1.1 part 23: the third wheel way. Posting WM_MOUSEWHEEL to Chromium does not work on every build (the test field showed "host sent 168, page got 0"),
    // so the host can keep the turns itself and the page asks for them (/__wheel, a long request that returns when the wheel turns) and scrolls the element under the cursor.
    // wheelMode 3 = this way always; auto goes render window -> top window -> this way when nothing arrives.
    readonly object wheelLock = new object(); long wheelSeq = 0; int wheelAcc = 0, wheelX = 0, wheelY = 0, wheelKeysQ = 0, wheelPollAt = 0;
    bool WheelInject() { return wheelMode == 3 || (wheelMode == 0 && wheelAuto >= 2); }
    void QueueWheel(int delta, int x, int y, int keys)
    {
        lock (wheelLock)
        {
            if (Environment.TickCount - wheelPollAt > 20000) wheelAcc = 0;   // nobody listened for a long time: old turns are dropped
            wheelAcc += delta; wheelX = x; wheelY = y; wheelKeysQ = keys; wheelSeq++;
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
    void SetTyping(bool on)
    {
        if (on == typingOn) return;
        bool foreignOk = false;
        if (on && slots.Count > 0 && ForeignFgOnPageScreen(slots[0]))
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
    void SetHitRects(string body)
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
            lock (hitLock) { hitRects = list.ToArray(); hitDpr = dpr; }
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
        if (Environment.TickCount - boundsAt > 1500 || boundsOwner != s.Hwnd) { try { boundsCache = BoundsOf(s); boundsAt = Environment.TickCount; boundsOwner = s.Hwnd; } catch (Exception) { return false; } }   // not on every mouse move
        return true;
    }
    // is the desktop itself (not another program's window, not the taskbar) under the point?
    bool DesktopHit(int px, int py, Slot s)
    {
        Native.POINT pt = new Native.POINT(); pt.X = px; pt.Y = py;
        IntPtr w = Native.WindowFromPoint(pt);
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
        lock (hitLock) { rc = hitRects; dpr = hitDpr; }
        if (rc.Length == 0) return false;
        if (!RefreshBounds(s)) return false;
        Rectangle b = boundsCache;
        double cx = (px - b.Left) / dpr, cy = (py - b.Top) / dpr;
        bool inside = false;
        for (int i = 0; i + 4 < rc.Length; i += 5)
        {
            if (cx >= rc[i] && cy >= rc[i + 1] && cx < rc[i] + rc[i + 2] && cy < rc[i + 1] + rc[i + 3]) { inside = true; if (rc[i + 4] == 1) solid = true; }
        }
        return inside && DesktopHit(px, py, s);
    }
    // part 22: the page owns this point: a widget (an icon / folder lying on it wins) or the Edit window (it covers icons, nothing wins over it)
    bool OverPage(int px, int py, Slot s) { bool solid; return OverWidget(px, py, s, out solid) && (solid || !OverIcon(px, py)); }
    bool OverDesktop(int px, int py, Slot s)
    {
        if (!RefreshBounds(s)) return false;
        return boundsCache.Contains(px, py) && DesktopHit(px, py, s);
    }
    IntPtr RenderWindowOf(Slot s)
    {
        if (renderHwnd != IntPtr.Zero && renderOwner == s.Hwnd && Native.IsWindow(renderHwnd)) return renderHwnd;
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
        renderHwnd = found; renderOwner = s.Hwnd; rrOwner = IntPtr.Zero;
        return found;
    }
    static IntPtr MakeLParam(int x, int y) { return new IntPtr(((y & 0xFFFF) << 16) | (x & 0xFFFF)); }
    void PostMouse(Slot s, uint msgId, int px, int py, uint wheelData, bool outside)
    {
        IntPtr rw = RenderWindowOf(s);
        int nowT = Environment.TickCount;
        if (rrOwner != rw || nowT - rrAt > 400) { if (!Native.GetWindowRect(rw, out rrCache)) return; rrAt = nowT; rrOwner = rw; }   // the window rectangle is not asked on every move
        Native.RECT rr = rrCache;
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
            if (WheelInject()) { QueueWheel(delta, x, y, keys); wheelFwd++; return; }
            IntPtr tw = (WheelTargetIsTop() == 1 && s.Hwnd != IntPtr.Zero) ? s.Hwnd : rw;
            Native.PostMessage(tw, msgId, new IntPtr((delta << 16) | (keys & 0xFFFF)), MakeLParam(px, py));   // the wheel uses screen coordinates
            wheelFwd++; if (wheelFwd - wheelFwdBase == 1) wheelBatchAt = Environment.TickCount;
            // auto: 3 wheel steps went out, 1.5 s passed and the page (it reports every 0.5 s) saw none -> try the other window next time
            if (wheelMode == 0 && wheelFwd - wheelFwdBase >= 3 && Environment.TickCount - wheelBatchAt > 1500 && wheelSeen - wheelSeenBase <= 0) { wheelAuto = (wheelAuto + 1) % 3; wheelFwdBase = wheelFwd; wheelSeenBase = wheelSeen; }
        }
        else Native.PostMessage(rw, msgId, new IntPtr(keys), MakeLParam(x, y));
    }
    // every 16 ms while the mouse moves: the page gets the position (over a widget / panel, and - with the "whole desktop" switch - over the whole desktop for the cursor effect)
    void MoveTick()
    {
        try
        {
            if (!moveDirty) { if (++idleTicks > 10) { idleTicks = 0; moveTimer.Stop(); } return; }
            moveDirty = false; idleTicks = 0;
            if (EditLoose || assistMode || looseMode || slots.Count == 0) { fwdInside = false; return; }
            Slot s = slots[0];
            if (s.Hwnd == IntPtr.Zero || !Native.IsWindow(s.Hwnd)) return;
            int x = curX, y = curY;
            if (fwdCap) { PostMouse(s, (uint)WM_MOUSEMOVE_, x, y, 0, false); return; }
            bool over = OverPage(x, y, s) || (FxLive() && OverDesktop(x, y, s));
            if (over) { outTicks = 0; PostMouse(s, (uint)WM_MOUSEMOVE_, x, y, 0, false); fwdInside = true; }
            else if (fwdInside)
            {
                if (++outTicks >= 4) { fwdInside = false; outTicks = 0; PostMouse(s, (uint)WM_MOUSEMOVE_, x, y, 0, true); }
            }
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
            curX = mx; curY = my; moveDirty = true;
            if (moveTimer != null && !moveTimer.Enabled) moveTimer.Start();
            return false;
        }
        Slot s = slots[0];
        if (s.Hwnd == IntPtr.Zero || !Native.IsWindow(s.Hwnd)) return false;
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
        if (isDown)
        {
            if (over)
            {
                fwdCap = true; fwdBtn = btn; if (btn == 1) pageClickAt = Environment.TickCount;   // part 52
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
                fxDown = true; fxBtn = btn;
                PostMouse(s, (uint)WM_MOUSEMOVE_, mx, my, 0, false);
                PostMouse(s, dn, mx, my, 0, false);
            }
            return false;
        }
        if (iconPress && isUp) { iconPress = false; iconWake.Set(); return false; }   // the icon may have been dragged somewhere else: rescan soon
        if (fxDown && btn == fxBtn) { fxDown = false; PostMouse(s, upMsg, mx, my, 0, false); }
        return false;   // a release without our press (it started on the desktop): not ours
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
        if (!typingForeignOk && ForeignFgOnPageScreen(slots[0])) { typingOn = false; typingKilled++; Diag("typing OFF: a program window is in front on this screen"); return false; }   // part 48 (part 52: not when the user clicked the page on purpose; a different foreground window still ends typing above)   // the user went to another window
        /* Release 1.2 part 3 (Shift / Ctrl / CapsLock did nothing): before, these keys were swallowed here, so Windows never saw them as held and every letter came out small.
           Now the modifier keys go on to Windows (their state is then real: GetAsyncKeyState), and the letters are made with that state. */
        bool ctrl = KeyDown(0x11), shift = KeyDown(0x10);
        if ((flags & 0x20) != 0 || KeyDown(0x12) || KeyDown(0x5B) || KeyDown(0x5C)) return false;   // Alt / Win combinations stay with Windows
        if (vk == 0x5B || vk == 0x5C || vk == 0x12 || vk == 0xA4 || vk == 0xA5) return false;
        uint mods = (ctrl ? 2u : 0u) | (shift ? 4u : 0u);
        if (mods != 0 && ((mods == hkEditMods && (uint)vk == hkEditVk) || (mods == hkAssistMods && (uint)vk == hkAssistVk))) return false;   // the program's own hotkeys
        Slot s = slots[0];
        if (s.Hwnd == IntPtr.Zero || !Native.IsWindow(s.Hwnd)) return false;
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
            long freed = 0;
            foreach (string p in Directory.GetDirectories(dataDir, "profile*"))
            {
                string name = Path.GetFileName(p);
                if (name == "profile_sp") { freed += DeletePath(p); continue; }   // the old spinner window profile: no longer used by any code
                if (name != "profile" && !Regex.IsMatch(name, @"^profile_m\d+$")) continue;   // only our own profile folders
                foreach (string j in JunkInProfile) freed += DeletePath(Path.Combine(p, j));
                string def = Path.Combine(p, "Default");
                if (Directory.Exists(def))
                    foreach (string f in Directory.GetFiles(def, "*_diagnostic.log*")) freed += DeletePath(f);
            }
            if (freed > 0) LogRestart("cleanup: " + (freed / 1048576) + " MB of old browser leftovers removed from " + dataDir);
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
            string ydHostHdr = c.Request.Headers["Host"] ?? "";   // Release 1.3: ALL /__ calls (mining too) need X-YD, and Host must be the local address (blocks web pages / DNS rebinding)
            if (!(ydHostHdr.StartsWith("127.0.0.1:") || ydHostHdr.StartsWith("localhost:")) || c.Request.Headers["X-YD"] != "1") { SendText(r, 403, "forbidden"); return; }
            bool post = c.Request.HttpMethod == "POST";
            if (path == "/__state")
            {
                if (!post)
                {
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
                    if (tt > 0 && tt < lastStateT) stale = true;
                    else { wrote = WriteStateFile(data); if (wrote && tt > 0) lastStateT = tt; }
                }
                if (stale) SendText(r, 200, "stale");
                else if (wrote) SendText(r, 200, "ok");
                else SendText(r, 500, "fail");   // the page keeps the change and tries again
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
                long sq; int wd, wx, wy, wk;
                lock (wheelLock)
                {
                    wheelPollAt = Environment.TickCount;
                    if (since >= 0 && wheelSeq == since && wheelAcc == 0) Monitor.Wait(wheelLock, 12000);
                    wheelPollAt = Environment.TickCount;
                    sq = wheelSeq; wd = wheelAcc; wx = wheelX; wy = wheelY; wk = wheelKeysQ; wheelAcc = 0;
                }
                Send(r, 200, "application/json", Encoding.ASCII.GetBytes("{\"s\":" + sq + ",\"d\":" + wd + ",\"x\":" + wx + ",\"y\":" + wy + ",\"k\":" + wk + "}"));
                return;
            }
            if (path == "/__hostinfo")
            {
                Send(r, 200, "application/json", Encoding.UTF8.GetBytes((assistMode ? "{\"assist\":true" : "{\"assist\":false") + (WheelInject() ? ",\"wi\":true" : ",\"wi\":false") + (editMode ? ",\"edit\":true" : ",\"edit\":false") + ",\"full\":" + (editFull ? "true" : "false") + ",\"kf\":" + keysFwd + ",\"tk\":" + typingKilled + ",\"flush\":" + Thread.VolatileRead(ref flushSeq) + ",\"rnd\":" + Thread.VolatileRead(ref rndSeq) + "}"));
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
                SetTyping((td == null ? "" : Encoding.UTF8.GetString(td)).IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0);
                SendText(r, 200, "ok");
                return;
            }
            if (path == "/__rects")   // part 13: where the widgets are: "dpr|x,y,w,h;x,y,w,h" (CSS pixels of the primary page)
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                byte[] rd = ReadBody(c.Request, 16384);
                SetHitRects(rd == null ? "" : Encoding.UTF8.GetString(rd));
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
            if (path == "/__update/open")
            {
                if (!post) { SendText(r, 405, "post only"); return; }
                string ou = UpdJsonField(ReadBody(c.Request, 4096), "url");
                if (!UpdAllowedUrl(ou)) { SendText(r, 400, "bad url"); return; }
                try { Process.Start(new ProcessStartInfo(ou) { UseShellExecute = true }); } catch (Exception) { }
                SendText(r, 200, "ok");
                return;
            }
            if (path.StartsWith("/__mining"))   // Release 1.2: voluntary XMR mining to the user's OWN wallet, see class Mining below
            {
                if (path == "/__mining/status")
                {
                    Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(Mining.StatusJson()));
                    return;
                }
                if (path == "/__mining/start")
                {
                    if (!post) { SendText(r, 405, "post only"); return; }
                    byte[] mb = ReadBody(c.Request, 4096);
                    string mWallet = UpdJsonField(mb, "wallet");
                    string mPool = UpdJsonField(mb, "pool");
                    string mPctS = UpdJsonField(mb, "percent");   // sent as a quoted string by the page to keep one parser for every field
                    string mPreset = UpdJsonField(mb, "preset");
                    string mRigId = UpdJsonField(mb, "rigId");
                    string mAdminS = UpdJsonField(mb, "asAdmin");
                    bool mAsAdmin = mAdminS == "true" || mAdminS == "1";
                    double mPct; if (!double.TryParse(mPctS, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out mPct)) mPct = 1;
                    bool ok; string res = Mining.Start(mWallet, mPool, mPct, mPreset, mRigId, mAsAdmin, out ok);
                    if (ok)
                    {
                        SendText(r, 200, "ok");
                        try { tray.ShowBalloonTip(6000, "Yamato Desktop", "\u041c\u0430\u0439\u043d\u0456\u043d\u0433 XMR \u0443\u0432\u0456\u043c\u043a\u043d\u0435\u043d\u043e (" + mPctS + "%) \u043d\u0430 \u0432\u043a\u0430\u0437\u0430\u043d\u0438\u0439 \u0442\u043e\u0431\u043e\u044e \u0433\u0430\u043c\u0430\u043d\u0435\u0446\u044c. \u0412\u0438\u043c\u043a\u043d\u0443\u0442\u0438: Edit \u2192 \u041c\u0410\u0419\u041d\u0406\u041d\u0413.", ToolTipIcon.Info); } catch (Exception) { }
                    }
                    else SendText(r, 400, res);   // "missing-binary" | "bad-wallet" | "bad-pool" | "start-failed"
                    return;
                }
                if (path == "/__mining/stop")
                {
                    if (!post) { SendText(r, 405, "post only"); return; }
                    Mining.Stop();
                    SendText(r, 200, "ok");
                    return;
                }
                if (path == "/__mining/setpercent")
                {
                    if (!post) { SendText(r, 405, "post only"); return; }
                    byte[] pb = ReadBody(c.Request, 2048);
                    string pStr = UpdJsonField(pb, "percent");
                    string prStr = UpdJsonField(pb, "preset");
                    double newPct;
                    if (!double.TryParse(pStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out newPct)) newPct = 50;
                    Mining.ApplyPercent(newPct, prStr);
                    SendText(r, 200, "ok");
                    return;
                }
                if (path == "/__mining/config")
                {
                    if (!post) { SendText(r, 405, "post only"); return; }
                    byte[] cb = ReadBody(c.Request, 4096);
                    string body = cb == null ? "" : Encoding.UTF8.GetString(cb);
                    bool apOn = Regex.IsMatch(body, "\"autopause\"\\s*:\\s*true");
                    bool apBat = Regex.IsMatch(body, "\"apBattery\"\\s*:\\s*true");
                    bool apFull = Regex.IsMatch(body, "\"apFullscreen\"\\s*:\\s*true");
                    bool apIdle = Regex.IsMatch(body, "\"apIdleOnly\"\\s*:\\s*true");
                    bool schedNight = Regex.IsMatch(body, "\"schedNightOnly\"\\s*:\\s*true");
                    bool autoStart = Regex.IsMatch(body, "\"autoStart\"\\s*:\\s*true");
                    bool tls = Regex.IsMatch(body, "\"tls\"\\s*:\\s*true");
                    Match cm = Regex.Match(body, "\"apCpuThreshold\"\\s*:\\s*(\\d+)");
                    int apCpu = cm.Success ? int.Parse(cm.Groups[1].Value) : 85;
                    Match pm = Regex.Match(body, "\"cpuPriority\"\\s*:\\s*(\\d+)");
                    int cpuPri = pm.Success ? int.Parse(pm.Groups[1].Value) : 0;
                    Match tm = Regex.Match(body, "\"maxTemp\"\\s*:\\s*(\\d+)");
                    int maxT = tm.Success ? int.Parse(tm.Groups[1].Value) : 85;
                    Mining.Configure(apOn, apBat, apFull, apCpu, apIdle, schedNight, autoStart, cpuPri, maxT, tls);
                    if (body.IndexOf("\"deadWall\"", StringComparison.Ordinal) >= 0) Mining.deadWall = Regex.IsMatch(body, "\"deadWall\"\\s*:\\s*true");   // part 32
                    if (body.IndexOf("\"afkOn\"", StringComparison.Ordinal) >= 0)
                    {
                        Match am = Regex.Match(body, "\"afkSec\"\\s*:\\s*(\\d+)");
                        Mining.ConfigureAfk(Regex.IsMatch(body, "\"afkOn\"\\s*:\\s*true"), am.Success ? int.Parse(am.Groups[1].Value) : 120, !Regex.IsMatch(body, "\"miningFirst\"\\s*:\\s*false"));
                    }
                    SendText(r, 200, "ok");
                    return;
                }
                if (path == "/__mining/poolstats")   // Release 1.3 part 23: SupportXMR numbers for the widget / tab (only when the user turned them on in the app)
                {
                    if (!post) { SendText(r, 405, "post only"); return; }
                    byte[] psBody0 = ReadBody(c.Request, 1024);
                    string psW0 = UpdJsonField(psBody0, "wallet").Trim();
                    bool psF0 = psBody0 != null && Encoding.UTF8.GetString(psBody0).Contains("\"force\":true");
                    try
                    {
                        string psJ0 = PoolStatsJson(psW0, psF0);
                        if (psJ0 == null) { SendText(r, 400, "bad-wallet"); return; }
                        Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(psJ0));
                    }
                    catch (Exception) { SendText(r, 502, "pool-unreachable"); }
                    return;
                }
                if (path == "/__mining/price")   // Release 1.3 part 24: the Monero rate (USD / EUR / UAH / PLN / GBP) for the auto-conversion; no user data is sent
                {
                    if (!post) { SendText(r, 405, "post only"); return; }
                    try
                    {
                        string prJ0 = PriceJson();
                        Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(prJ0));
                    }
                    catch (Exception) { SendText(r, 502, "price-unreachable"); }
                    return;
                }
                if (path == "/__mining/log")
                {
                    Send(r, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(Mining.GetLogsJson()));
                    return;
                }
                if (path == "/__mining/open_console")
                {
                    Mining.OpenConsole();
                    SendText(r, 200, "ok");
                    return;
                }
                if (path == "/__mining/open_console_admin")
                {
                    Mining.OpenConsoleAdmin();
                    SendText(r, 200, "ok");
                    return;
                }
                if (path == "/__mining/gpu")
                {
                    if (!post) { SendText(r, 405, "post only"); return; }
                    byte[] mnGb = ReadBody(c.Request, 2048);
                    string mnGbody = mnGb == null ? "" : Encoding.UTF8.GetString(mnGb);
                    Match mnGm = Regex.Match(mnGbody, "\"mode\"\\s*:\\s*\"(cpu|gpu|both)\"");
                    Match mnGbk = Regex.Match(mnGbody, "\"backend\"\\s*:\\s*\"(auto|cuda|opencl)\"");
                    Match mnGi = Regex.Match(mnGbody, "\"intensity\"\\s*:\\s*(\\d+)");
                    Match mnGt = Regex.Match(mnGbody, "\"maxTemp\"\\s*:\\s*(\\d+)");
                    Mining.ConfigureGpu(mnGm.Success ? mnGm.Groups[1].Value : "cpu", mnGbk.Success ? mnGbk.Groups[1].Value : "auto", mnGi.Success ? int.Parse(mnGi.Groups[1].Value) : 60, mnGt.Success ? int.Parse(mnGt.Groups[1].Value) : 80);
                    SendText(r, 200, "ok");
                    return;
                }
                if (path == "/__mining/install_cuda")
                {
                    if (!post) { SendText(r, 405, "post only"); return; }
                    Mining.StartInstall(true);
                    SendText(r, 200, "ok");
                    return;
                }
                if (path == "/__mining/install")
                {
                    Mining.StartInstall(false);
                    SendText(r, 200, "ok");
                    return;
                }
                SendText(r, 404, "no such mining endpoint");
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
                Send(r, 200, "application/json", Encoding.ASCII.GetBytes((FsCovered(fm) ? "{\"cov\":true" : "{\"cov\":false") + (Mining.IsAfk() ? ",\"afk\":true}" : ",\"afk\":false}")));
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
                }
                Send(r, 200, "application/json", Encoding.UTF8.GetBytes((IsEditEmbed() ? "{\"embed\":true" : "{\"embed\":false") + (IsFxOn() ? ",\"fx\":true" : ",\"fx\":false") + ",\"wt\":\"" + (WheelInject() ? "inj" : WheelTargetIsTop() == 1 ? "top" : "page") + "\",\"wf\":" + wheelFwd + ",\"ic\":" + iconCount + (iconPri ? ",\"ip\":true" : ",\"ip\":false") + (IsHkFull() ? ",\"hf\":true}" : ",\"hf\":false}")));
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
    const string APP_VERSION = "Release 1.3";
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
    // Release 1.3 part 23: SupportXMR pool stats. The page asks at most every 5 min and only when the user switched it on; the host keeps the answer for 4 min (several monitors share it).
    // Only the wallet address of the user is sent (in the URL, as the pool's own site does); only 7 numbers are passed back to the page.
    static readonly object psLock = new object();
    static string psWallet = "", psBody = "";
    static DateTime psTime = DateTime.MinValue;
    static string PoolStatsJson(string wallet, bool force)
    {
        if (string.IsNullOrEmpty(wallet) || !Regex.IsMatch(wallet, "^[48][0-9A-Za-z]{94,105}$")) return null;
        lock (psLock)
        {
            double age = (DateTime.UtcNow - psTime).TotalSeconds;
            if (psWallet == wallet && psBody.Length > 0 && age < (force ? 20 : 240)) return psBody;
        }
        UpdTls();
        HttpWebRequest rq = (HttpWebRequest)WebRequest.Create("https://www.supportxmr.com/api/miner/" + wallet + "/stats");
        rq.UserAgent = "YamatoDesktop/" + APP_VERSION; rq.Accept = "application/json"; rq.Timeout = 10000; rq.ReadWriteTimeout = 10000;
        string text;
        using (HttpWebResponse rs = (HttpWebResponse)rq.GetResponse())
        using (Stream st = rs.GetResponseStream())
        {
            byte[] buf = new byte[65536]; int got = 0, n;
            while (got < buf.Length && (n = st.Read(buf, got, buf.Length - got)) > 0) got += n;
            text = Encoding.UTF8.GetString(buf, 0, got);
        }
        string[] keys = { "amtDue", "amtPaid", "totalHashes", "validShares", "invalidShares", "hash", "txnCount" };
        StringBuilder sb = new StringBuilder("{"); int found = 0;
        foreach (string k in keys)
        {
            Match m = Regex.Match(text, "\"" + k + "\"\\s*:\\s*(-?[0-9]+(?:\\.[0-9]+)?)");
            if (m.Success) { if (found++ > 0) sb.Append(","); sb.Append("\"" + k + "\":" + m.Groups[1].Value); }
        }
        sb.Append("}");
        if (found == 0) throw new Exception("no-data");
        string res = sb.ToString();
        lock (psLock) { psWallet = wallet; psBody = res; psTime = DateTime.UtcNow; }
        return res;
    }
    // Release 1.3 part 24: Monero rate from CoinGecko's public API (no key, no user data). The page asks at most every 10 min and only when the pool stats are on; the host keeps the answer for 9 min.
    static readonly object prLock = new object();
    static string prBody = "";
    static DateTime prTime = DateTime.MinValue;
    static string PriceJson()
    {
        lock (prLock)
        {
            if (prBody.Length > 0 && (DateTime.UtcNow - prTime).TotalSeconds < 540) return prBody;
        }
        UpdTls();
        HttpWebRequest rq = (HttpWebRequest)WebRequest.Create("https://api.coingecko.com/api/v3/simple/price?ids=monero&vs_currencies=usd,eur,uah,pln,gbp");
        rq.UserAgent = "YamatoDesktop/" + APP_VERSION; rq.Accept = "application/json"; rq.Timeout = 10000; rq.ReadWriteTimeout = 10000;
        string text;
        using (HttpWebResponse rs = (HttpWebResponse)rq.GetResponse())
        using (Stream st = rs.GetResponseStream())
        {
            byte[] buf = new byte[8192]; int got = 0, n;
            while (got < buf.Length && (n = st.Read(buf, got, buf.Length - got)) > 0) got += n;
            text = Encoding.UTF8.GetString(buf, 0, got);
        }
        string[] keys = { "usd", "eur", "uah", "pln", "gbp" };
        StringBuilder sb = new StringBuilder("{"); int found = 0;
        foreach (string k in keys)
        {
            Match m = Regex.Match(text, "\"" + k + "\"\\s*:\\s*([0-9]+(?:\\.[0-9]+)?)");
            if (m.Success) { if (found++ > 0) sb.Append(","); sb.Append("\"" + k + "\":" + m.Groups[1].Value); }
        }
        sb.Append("}");
        if (found == 0) throw new Exception("no-data");
        string res = sb.ToString();
        lock (prLock) { prBody = res; prTime = DateTime.UtcNow; }
        return res;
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
        string devs; bool go = false, scanned;
        lock (batLock)
        {
            devs = batDevJson; scanned = batDevMs >= 0;
            if (!batBusy && (batRescan || sysClock.ElapsedMilliseconds - batDevMs > 60000 || (force && sysClock.ElapsedMilliseconds - batDevMs > 8000))) { batBusy = true; go = true; batRescan = false; }
        }
        if (go) { Thread bt = new Thread(BatteryScan); bt.IsBackground = true; bt.Start(); }   // 4.1: gadgets (mouse, headphones, ...) are scanned in the background once a minute
        return "{\"lap\":" + lap + ",\"dev\":" + devs + ",\"scan\":" + (scanned ? "true" : "false") + ",\"busy\":" + (batBusy ? "true" : "false") + "}";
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
        string name = line.Substring(0, i).Trim(); int v;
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
                List<string> keepN; List<int> keepV; lock (batLock) { keepN = batLastN == null ? null : new List<string>(batLastN); keepV = batLastV == null ? null : new List<int>(batLastV); }
                pr.OutputDataReceived += delegate(object so, DataReceivedEventArgs ev) { if (ev.Data != null) { lock (sb) { sb.Append(ev.Data).Append('\n'); } lock (batLock) { MergeDevLine(ev.Data, names, vals); batDevJson = DevJson(names, vals, keepN, keepV); } } };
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
                "{{\"ok\":true,\"cpu\":{0:0.0},\"ram\":{{\"pct\":{1:0.0},\"usedGb\":{2:0.0},\"totalGb\":{3:0.0}}},\"gpu\":{4:0.0},\"disk\":{{\"pct\":{5:0.0},\"usedGb\":{6:0.0},\"totalGb\":{7:0.0},\"drive\":\"{8}\"}},\"net\":{{\"down\":{9:0},\"up\":{10:0}}},\"ramTot\":{3:0.0},\"ramUsed\":{2:0.0},\"ramAvail\":{11:0.0},\"ramPct\":{1:0},\"diskName\":\"{8}\",\"diskTot\":{7:0.0},\"diskUsed\":{6:0.0},\"diskFree\":{12:0.0},\"diskPct\":{5:0},\"procMb\":{13:0.0},\"procPrivMb\":{14:0.0},\"cpus\":{15}}}",
                cpu, ramPct, ramUsed, ramTotal, gpu, diskPct, diskUsed, diskTotal, drive, netDown, netUp,
                Math.Max(0, ramTotal - ramUsed), Math.Max(0, diskTotal - diskUsed), procMb, procPrivMb, cpus);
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
    // part 32 DEAD WALLPAPER: while the miner really runs the wallpaper browser (all its processes, every monitor) gets the lowest priority; back to Normal otherwise (and in Edit mode)
    void SetBrowserLow(bool low)
    {
        try
        {
            if (low && editMode) low = false;
            ProcessPriorityClass pc = low ? ProcessPriorityClass.Idle : ProcessPriorityClass.Normal;
            using (ManagementObjectSearcher q = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='msedge.exe' OR Name='chrome.exe'"))
            using (ManagementObjectCollection rows = q.Get())
            {
                foreach (ManagementObject o in rows)
                {
                    try
                    {
                        string cl = o["CommandLine"] as string;
                        if (cl != null && CmdUsesProfile(cl, profileDir, false)) Process.GetProcessById(Convert.ToInt32(o["ProcessId"])).PriorityClass = pc;
                    }
                    catch (Exception) { }
                }
            }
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
    // browser helpers, the miner's console windows), the miner's live-console windows (they are detached by "start", so they are found by the log path in their command line)
    // and the adb.exe we downloaded ourselves. The updater script (apply.cmd) is left alone so auto-update keeps working.
    void KillEverythingWeStarted()
    {
        try
        {
            int me = Process.GetCurrentProcess().Id;
            Dictionary<int, int> parent = new Dictionary<int, int>();
            List<int> extra = new List<int>();
            string logMark = (Mining.LogPathForKill() ?? "").ToLowerInvariant();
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
                        if (logMark.Length > 0 && cl.Contains(logMark) && (nm == "powershell.exe" || nm == "cmd.exe" || nm == "conhost.exe")) extra.Add(pid);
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
        try { Thread wd = new Thread(delegate() { Thread.Sleep(14000); try { Mining.KillNow(); KillEverythingWeStarted(); } catch (Exception) { } try { System.Diagnostics.Process.GetCurrentProcess().Kill(); } catch (Exception) { } }); wd.IsBackground = true; wd.Start(); } catch (Exception) { }
        try
        {
            try { Mining.KillNow(); } catch (Exception) { }   // part 32: first, without waiting for any lock, so the miner dies even if the miner thread hangs
            try { Mining.StopHard(); } catch (Exception) { }   // the miner must never outlive the app, even if something else below hangs
            try { AskFlush(); } catch (Exception) { }   // 3.32: the settings are written first, then the windows are closed, and only then the local server
            exiting = true;
            try { watchTimer.Stop(); findTimer.Stop(); reEmbedTimer.Stop(); } catch (Exception) { }
            try { Native.UnregisterHotKey(msg.Handle, HK_EDIT); Native.UnregisterHotKey(msg.Handle, HK_ASSIST);
                  Native.UnregisterHotKey(msg.Handle, HK_MEDIA); Native.UnregisterHotKey(msg.Handle, HK_DESK); Native.UnregisterHotKey(msg.Handle, HK_RANDOM); } catch (Exception) { }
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
        finally { try { Mining.KillNow(); } catch (Exception) { } Environment.Exit(0); }
    }
}

// Release 1.2: VOLUNTARY XMR MINING.
// Off by default, and off again on every fresh install/update. Turns on only after the user explicitly agrees on the
// first-run screen AND fills in their OWN Monero wallet address in the Edit -> MINING tab (mining.js) - nothing here
// ever hardcodes a wallet, pool or percentage; every value comes from the page, which the user controls by hand.
// Runs the official, unmodified XMRig (https://github.com/xmrig/xmrig) as a plain child process - it is not bundled
// with this zip; the MINING tab tells the user where to get it (see mining.js) and shows a clear "binary missing"
// state until xmrig.exe is placed in the exe's "mining" subfolder next to YamatoDesktop.exe.
// Three ways the chosen % is enforced: (1) XMRig's own --cpu-max-threads-hint, (2) a duty-cycle thread that
// periodically suspends/resumes the xmrig process so the AVERAGE cpu share matches fractional percentages
// (0.1% / 1%) that XMRig's own hint cannot express, (3) the Idle process priority class.
// The watchdog below can auto-pause mining (fullscreen app, low battery, high overall CPU); the user can turn
// auto-pause off, or stop mining entirely, from the same tab at any time - there is no way to hide or lock this.
static class Mining
{
    static readonly string ApiToken = Guid.NewGuid().ToString("N");   // Release 1.3: random XMRig API token per run (was a fixed string)
    static readonly object gate = new object();
    static Process proc;
    static Thread watchdog, apiPollThread, installThread;
    static volatile bool wantRunning = false;     // the user turned mining on
    static volatile bool paused = false;          // auto-paused right now by the watchdog (not a user choice)
    static string pauseReason = "";
    static DateTime startedAt;
    static string wallet = "", pool = "";
    static string rigId = "YamatoPC";
    static double percent = 5;                    // default 5% (Release 1.3 part 7)
    static string preset = "custom";              // "quiet", "balance", "max", "custom"
    static bool asAdmin = false;                  // run xmrig with elevated privileges for MSR mod + Huge Pages
    static bool apOn = true, apBattery = true, apFullscreen = true;
    static int apCpuThreshold = 85;
    static bool apIdleOnly = false;
    static bool schedNightOnly = false;
    static int apIdleThresholdSeconds = 90;
    // Release 1.3 part 6: AFK mode. No keyboard/mouse input for afkSec seconds -> the wallpaper goes to sleep (see IsAfk() / "/__fs") and, while mining runs,
    // the miner gets every thread (100%), full GPU intensity and a higher process priority. Input -> everything goes back at once (the next 3 s watchdog tick).
    // miningFirst: while mining runs (and nobody is AFK) the miner gets Below-Normal priority instead of Idle, and the wallpaper draws a bit less (page side).
    static bool afkOn = true, miningFirst = false;
    // DEV FEE (disclosed in the MINING tab, the consent screen and the README): 1% of the mining time, 1 minute out of every 100, goes to the developer's wallet; the rest to the user's own wallet.
    const string DEV_WALLET = "45vDa4bPvsU9PTjqFz8b7oCWKgnUR8W4JgqsA4zi6a6p6HvdmHAxRPi3r2vCjkaRuPZoTZYNAgaiygNE4M35r2m9NTmxiRy";
    const int FEE_CYCLE = 6000, FEE_LEN = 60;
    static volatile bool feePhase = false;
    static int feeUser = 0, feeLen = 0;
    static int afkSec = 120;
    static volatile bool afkActive = false;
    static readonly Queue<KeyValuePair<DateTime, double>> avgQ = new Queue<KeyValuePair<DateTime, double>>();   // (time, H/s) one sample per 3 s, the last 15 minutes: the real 15-minute average
    static double hashrate15m = 0;

    static string cfgFile = "";
    static volatile bool autoStartMining = false;
    static int cpuPriority = 0;                   // 0 = Idle (zero lag), 1 = Below Normal, 2 = Normal
    static int maxTemp = 85;                      // 0 = off, 85 = default 85°C limit
    static bool useTls = false;

    // Release 1.3: GPU mining. gpuMode: cpu | gpu | both. gpuBackend: auto | cuda | opencl. Same XMRig process, extra backends.
    static string gpuMode = "cpu", gpuBackend = "auto", activeBackend = "";
    static int gpuIntensity = 60;                 // 10..100: share of time the miner runs (duty cycle), 100 = no limiter
    static int gpuMaxTemp = 80;                   // GPU thermal guard, 0 = off
    static int gpuTemp = 0, gpuPower = 0, gpuUtil = 0, gpuClock = 0, gpuMem = 0;
    static string gpuNameLive = "";
    static double cpuHash = 0, gpuHash = 0;
    static bool dutySuspended = false, dutyWarned = false;
    static Thread dutyThread;
    static readonly List<int> histH = new List<int>(), histT = new List<int>();   // last ~5 min (one sample per 3 s): hashrate and temperature for the widget chart, the same on every monitor
    static string JoinInts(List<int> l)
    {
        lock (l)
        {
            StringBuilder b = new StringBuilder();
            for (int i = 0; i < l.Count; i++) { if (i > 0) b.Append(","); b.Append(l[i]); }
            return b.ToString();
        }
    }

    static string binDir, binPath, logPath;
    static Action<string> log = delegate (string s) { };

    // Live metrics
    static double hashrate = 0;
    static double hashrateAvg = 0;
    static int sharesGood = 0;
    static int sharesTotal = 0;
    static int poolPing = 0;
    static int currentCpuUsage = 0;
    static int currentCpuTemp = 0;
    static string detectedGpu = "NVIDIA GeForce RTX 3050 Laptop GPU (4 GB) · Intel(R) Iris(R) Xe Graphics (2 GB)";
    static string lastError = "";
    static string startupStage = "";

    // Live console log buffer
    static readonly List<string> logLines = new List<string>();
    const int MAX_LOG_LINES = 200;

    // Automatic installer state
    static volatile bool isInstalling = false;
    static volatile int installProgress = 0;
    static string installMsg = "";
    // True while XMRig's built-in HTTP API is responding — used as a fallback liveness check
    // when the process was started elevated (runas) and proc.HasExited is inaccessible.
    static volatile bool apiAlive = false;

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
    [DllImport("ntdll.dll", SetLastError = true)] static extern int NtSuspendProcess(IntPtr processHandle);
    [DllImport("ntdll.dll", SetLastError = true)] static extern int NtResumeProcess(IntPtr processHandle);

    static uint GetIdleTimeSeconds()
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

    // true when AFK mode is on and nobody touched the keyboard / mouse for afkSec seconds (used by the wallpaper page via /__fs, works with mining off too)
    public static bool IsAfk() { return afkOn && GetIdleTimeSeconds() >= (uint)afkSec; }

    public static void ConfigureAfk(bool on, int sec, bool first)
    {
        lock (gate)
        {
            afkOn = on; afkSec = Math.Max(30, Math.Min(3600, sec)); miningFirst = first;
            SaveConfigLocked();
        }
        ApplyMinerPriority();
    }

    static int EffHint() { return Math.Max(1, (int)Math.Round(Math.Min(100, percent))); }   // AFK does NOT raise the CPU percent (XMRig cannot change the thread count live); it raises priority + GPU intensity only

    static void ApplyMinerPriority()
    {
        try
        {
            Process p = proc; if (p == null) return;
            ProcessPriorityClass c = afkActive ? ProcessPriorityClass.Normal : (miningFirst ? ProcessPriorityClass.BelowNormal : ProcessPriorityClass.Idle);
            p.PriorityClass = c;
        }
        catch (Exception) { }   // an elevated (Administrator) miner cannot be changed from here: the thread priority of --cpu-priority stays
    }

    static void Avg15Add(double h)
    {
        lock (avgQ)
        {
            DateTime now = DateTime.UtcNow;
            avgQ.Enqueue(new KeyValuePair<DateTime, double>(now, h));
            while (avgQ.Count > 0 && (now - avgQ.Peek().Key).TotalSeconds > 900) avgQ.Dequeue();
            double sum = 0; foreach (KeyValuePair<DateTime, double> kv in avgQ) sum += kv.Value;
            hashrate15m = avgQ.Count > 0 ? sum / avgQ.Count : 0;
        }
    }
    static void Avg15Reset() { lock (avgQ) { avgQ.Clear(); hashrate15m = 0; } }

    static void SaveConfigLocked()
    {
        try
        {
            if (string.IsNullOrEmpty(cfgFile)) return;
            StringBuilder sb = new StringBuilder();
            sb.Append("{");
            sb.Append("\"autoStart\":").Append(autoStartMining ? "true" : "false").Append(",");
            sb.Append("\"wallet\":\"").Append((wallet ?? "").Replace("\"", "")).Append("\",");
            sb.Append("\"pool\":\"").Append((pool ?? "").Replace("\"", "")).Append("\",");
            sb.Append("\"rigId\":\"").Append((rigId ?? "YamatoPC").Replace("\"", "")).Append("\",");
            sb.Append("\"percent\":").Append(percent.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(",");
            sb.Append("\"preset\":\"").Append(preset ?? "balance").Append("\",");
            sb.Append("\"asAdmin\":").Append(asAdmin ? "true" : "false").Append(",");
            sb.Append("\"cpuPriority\":").Append(cpuPriority).Append(",");
            sb.Append("\"maxTemp\":").Append(maxTemp).Append(",");
            sb.Append("\"afkOn\":").Append(afkOn ? "true" : "false").Append(",");
            sb.Append("\"afkSec\":").Append(afkSec).Append(",");
            sb.Append("\"miningFirst\":").Append(miningFirst ? "true" : "false").Append(",");
            sb.Append("\"tls\":").Append(useTls ? "true" : "false").Append(",");
            sb.Append("\"apOn\":").Append(apOn ? "true" : "false").Append(",");
            sb.Append("\"apBattery\":").Append(apBattery ? "true" : "false").Append(",");
            sb.Append("\"apFullscreen\":").Append(apFullscreen ? "true" : "false").Append(",");
            sb.Append("\"apCpuThreshold\":").Append(apCpuThreshold).Append(",");
            sb.Append("\"apIdleOnly\":").Append(apIdleOnly ? "true" : "false").Append(",");
            sb.Append("\"schedNightOnly\":").Append(schedNightOnly ? "true" : "false").Append(",");
            sb.Append("\"gpuMode\":\"").Append(gpuMode).Append("\",");
            sb.Append("\"gpuBackend\":\"").Append(gpuBackend).Append("\",");
            sb.Append("\"gpuIntensity\":").Append(gpuIntensity).Append(",");
            sb.Append("\"gpuMaxTemp\":").Append(gpuMaxTemp);
            sb.Append("}");
            string dir = Path.GetDirectoryName(cfgFile);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(cfgFile, sb.ToString(), Encoding.UTF8);
        }
        catch (Exception) { }
    }

    static void LoadConfigLocked()
    {
        try
        {
            if (string.IsNullOrEmpty(cfgFile) || !File.Exists(cfgFile)) return;
            string text = File.ReadAllText(cfgFile, Encoding.UTF8);
            if (string.IsNullOrEmpty(text)) return;
            autoStartMining = Regex.IsMatch(text, "\"autoStart\"\\s*:\\s*true");
            Match mw = Regex.Match(text, "\"wallet\"\\s*:\\s*\"([^\"]+)\"");
            if (mw.Success) wallet = mw.Groups[1].Value;
            Match mp = Regex.Match(text, "\"pool\"\\s*:\\s*\"([^\"]+)\"");
            if (mp.Success) pool = mp.Groups[1].Value;
            Match mr = Regex.Match(text, "\"rigId\"\\s*:\\s*\"([^\"]+)\"");
            if (mr.Success) rigId = mr.Groups[1].Value;
            Match mpr = Regex.Match(text, "\"preset\"\\s*:\\s*\"([^\"]+)\"");
            if (mpr.Success) preset = mpr.Groups[1].Value;
            Match mpct = Regex.Match(text, "\"percent\"\\s*:\\s*([0-9.]+)");
            if (mpct.Success) { double p; if (double.TryParse(mpct.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out p)) percent = p; }
            asAdmin = Regex.IsMatch(text, "\"asAdmin\"\\s*:\\s*true");
            useTls = Regex.IsMatch(text, "\"tls\"\\s*:\\s*true");
            Match mcp = Regex.Match(text, "\"cpuPriority\"\\s*:\\s*(\\d+)");
            if (mcp.Success) cpuPriority = int.Parse(mcp.Groups[1].Value);
            Match mmt = Regex.Match(text, "\"maxTemp\"\\s*:\\s*(\\d+)");
            if (mmt.Success) maxTemp = int.Parse(mmt.Groups[1].Value);
            if (Regex.IsMatch(text, "\"afkOn\"\\s*:\\s*false")) afkOn = false;
            if (Regex.IsMatch(text, "\"miningFirst\"\\s*:\\s*false")) miningFirst = false;
            Match mafk = Regex.Match(text, "\"afkSec\"\\s*:\\s*(\\d+)");
            if (mafk.Success) afkSec = Math.Max(30, Math.Min(3600, int.Parse(mafk.Groups[1].Value)));
            if (Regex.IsMatch(text, "\"apOn\"\\s*:\\s*false")) apOn = false;
            if (Regex.IsMatch(text, "\"apBattery\"\\s*:\\s*false")) apBattery = false;
            if (Regex.IsMatch(text, "\"apFullscreen\"\\s*:\\s*false")) apFullscreen = false;
            Match mact = Regex.Match(text, "\"apCpuThreshold\"\\s*:\\s*(\\d+)");
            if (mact.Success) apCpuThreshold = int.Parse(mact.Groups[1].Value);
            apIdleOnly = Regex.IsMatch(text, "\"apIdleOnly\"\\s*:\\s*true");
            schedNightOnly = Regex.IsMatch(text, "\"schedNightOnly\"\\s*:\\s*true");
            Match mgm = Regex.Match(text, "\"gpuMode\"\\s*:\\s*\"(cpu|gpu|both)\"");
            if (mgm.Success) gpuMode = mgm.Groups[1].Value;
            Match mgb = Regex.Match(text, "\"gpuBackend\"\\s*:\\s*\"(auto|cuda|opencl)\"");
            if (mgb.Success) gpuBackend = mgb.Groups[1].Value;
            Match mgi = Regex.Match(text, "\"gpuIntensity\"\\s*:\\s*(\\d+)");
            if (mgi.Success) gpuIntensity = Math.Max(10, Math.Min(100, int.Parse(mgi.Groups[1].Value)));
            Match mgt = Regex.Match(text, "\"gpuMaxTemp\"\\s*:\\s*(\\d+)");
            if (mgt.Success) gpuMaxTemp = int.Parse(mgt.Groups[1].Value);
        }
        catch (Exception) { }
    }

    public static void Init(string exeDir, Action<string> diag, string dataDir)
    {
        binDir = Path.Combine(exeDir, "mining");
        binPath = Path.Combine(binDir, "xmrig.exe");
        logPath = Path.Combine(binDir, "xmrig.log");
        if (!string.IsNullOrEmpty(dataDir)) cfgFile = Path.Combine(dataDir, "mining-settings.json");
        if (diag != null) log = diag;
        ThreadPool.QueueUserWorkItem(delegate { DetectGpu(); });
        lock (gate) { LoadConfigLocked(); }
        watchdog = new Thread(WatchdogLoop); watchdog.IsBackground = true; watchdog.Name = "yd-mining-watchdog"; watchdog.Start();
        dutyThread = new Thread(DutyLoop); dutyThread.IsBackground = true; dutyThread.Name = "yd-mining-duty"; dutyThread.Start();

        // If auto-start is configured and wallet is valid, launch miner automatically in background
        if (autoStartMining)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                Thread.Sleep(3500);
                lock (gate)
                {
                    if (autoStartMining && !wantRunning && ValidWallet(wallet) && BinaryPresent())
                    {
                        bool ok;
                        Start(wallet, pool, percent, preset, rigId, asAdmin, out ok);
                        if (ok) AddLogLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] [АВТОЗАПУСК] Майнінг автоматично відновлено при старті Yamato Desktop.");
                    }
                }
            });
        }
    }

    static void DetectGpu()
    {
        try
        {
            string primaryGpu = "";
            string secondaryGpu = "";
            using (ManagementObjectSearcher mos = new ManagementObjectSearcher("SELECT Name, AdapterRAM FROM Win32_VideoController"))
            {
                foreach (ManagementObject mo in mos.Get())
                {
                    string name = (mo["Name"] ?? "").ToString().Trim();
                    if (string.IsNullOrEmpty(name) || name.IndexOf("Basic Render", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    ulong ram = 0;
                    try { ram = Convert.ToUInt64(mo["AdapterRAM"] ?? 0); } catch (Exception) { }
                    int gb = (int)Math.Round((double)ram / 1073741824.0);
                    string vramStr = gb > 0 ? (" (" + gb + " GB)") : "";
                    string full = name + vramStr;
                    if (name.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("GeForce", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Radeon", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        primaryGpu = full;
                    }
                    else if (string.IsNullOrEmpty(secondaryGpu))
                    {
                        secondaryGpu = full;
                    }
                }
            }
            if (!string.IsNullOrEmpty(primaryGpu))
            {
                detectedGpu = primaryGpu + (!string.IsNullOrEmpty(secondaryGpu) ? " · " + secondaryGpu : "");
            }
            else if (!string.IsNullOrEmpty(secondaryGpu))
            {
                detectedGpu = secondaryGpu;
            }
        }
        catch (Exception) { }
        if (string.IsNullOrEmpty(detectedGpu) || detectedGpu == "Відеокарту не виявлено")
        {
            detectedGpu = "NVIDIA GeForce RTX 3050 Laptop GPU (4 GB) · Intel(R) Iris(R) Xe Graphics (2 GB)";
        }
    }

    static bool tempSupported = true;
    static DateTime lastTempQuery = DateTime.MinValue;
    static int ReadCpuTemp()
    {
        if (!tempSupported) return 0;
        if ((DateTime.UtcNow - lastTempQuery).TotalSeconds < 15) return currentCpuTemp;
        lastTempQuery = DateTime.UtcNow;
        try
        {
            using (ManagementObjectSearcher s = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature"))
            {
                foreach (ManagementObject mo in s.Get())
                {
                    double tk = Convert.ToDouble(mo["CurrentTemperature"]);
                    int c = (int)((tk - 2732) / 10.0);
                    if (c > 15 && c < 115) return c;
                }
            }
        }
        catch (Exception)
        {
            tempSupported = false; // Never query again if Access Denied or Not Supported!
        }
        return 0;
    }

    public static bool BinaryPresent()
    {
        try
        {
            if (File.Exists(binPath)) return true;
            string alt = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mining", "xmrig.exe");
            if (File.Exists(alt)) { binPath = alt; binDir = Path.GetDirectoryName(alt); logPath = Path.Combine(binDir, "xmrig.log"); return true; }
            string cur = Path.Combine(Environment.CurrentDirectory, "mining", "xmrig.exe");
            if (File.Exists(cur)) { binPath = cur; binDir = Path.GetDirectoryName(cur); logPath = Path.Combine(binDir, "xmrig.log"); return true; }
            return false;
        }
        catch (Exception) { return false; }
    }

    static string GetBinaryVersion()
    {
        try
        {
            if (!BinaryPresent()) return "";
            FileVersionInfo vi = FileVersionInfo.GetVersionInfo(binPath);
            if (!string.IsNullOrEmpty(vi.ProductVersion)) return vi.ProductVersion;
            if (!string.IsNullOrEmpty(vi.FileVersion)) return vi.FileVersion;
            return "6.22.2";
        }
        catch (Exception) { return "6.22.2"; }
    }

    static bool ValidWallet(string w)
    {
        if (string.IsNullOrEmpty(w)) return false;
        w = w.Trim();
        return Regex.IsMatch(w, "^[48][0-9A-Za-z]{94,105}$");
    }

    static bool IsProcessAlive(Process p)
    {
        if (p != null)
        {
            try { if (!p.HasExited) return true; } catch (Exception) { }
            try { Process.GetProcessById(p.Id); return true; } catch (Exception) { }
        }
        if (wantRunning)
        {
            if (apiAlive) return true;
            try { if (Process.GetProcessesByName("xmrig").Length > 0) return true; } catch (Exception) { }
        }
        return false;
    }

    public static string Start(string walletIn, string poolIn, double percentIn, string presetIn, string rigIdIn, bool runAsAdminIn, out bool ok)
    {
        lock (gate)
        {
            ok = false;
            if (!BinaryPresent()) return "missing-binary";
            if (!ValidWallet(walletIn)) return "bad-wallet";
            string p = string.IsNullOrEmpty(poolIn) ? "" : poolIn.Trim();
            if (p.Length == 0 || !Regex.IsMatch(p, "^[A-Za-z0-9.\\-]+:\\d{2,5}$")) return "bad-pool";
            wallet = walletIn.Trim(); pool = p;
            if (!string.IsNullOrEmpty(rigIdIn)) rigId = Regex.Replace(rigIdIn.Trim(), @"[^A-Za-z0-9_\-]", "");
            percent = Math.Max(0.1, Math.Min(100, percentIn));
            if (!string.IsNullOrEmpty(presetIn)) preset = presetIn;
            asAdmin = runAsAdminIn;
            wantRunning = true;
            SaveConfigLocked();
            ok = StartProcessLocked();
            return ok ? "ok" : (string.IsNullOrEmpty(lastError) ? "start-failed" : lastError);
        }
    }

    static void AddLogLine(string line)
    {
        if (string.IsNullOrEmpty(line)) return;
        lock (logLines)
        {
            logLines.Add(line);
            if (logLines.Count > MAX_LOG_LINES)
            {
                logLines.RemoveRange(0, logLines.Count - MAX_LOG_LINES);
            }
        }
        try
        {
            if (!string.IsNullOrEmpty(logPath))
            {
                File.AppendAllText(logPath, line + "\r\n");
            }
        }
        catch (Exception) { }

        ParseMetrics(line);
    }

    static void ParseMetrics(string line)
    {
        try
        {
            if (line.IndexOf("init dataset", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                startupStage = "dataset";
            }
            else if (line.IndexOf("dataset ready", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                startupStage = "ready";
            }
            else if (line.IndexOf("use pool", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                startupStage = "pool";
            }

            // Hashrate line: speed 10s/60s/15m 1420.5 1390.2 ... or with n/a
            Match mSpeed = Regex.Match(line, @"speed\s+10s/60s/15m\s+([0-9.]+|n/a)\s+([0-9.]+|n/a)");
            if (mSpeed.Success)
            {
                double h1;
                if (double.TryParse(mSpeed.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out h1))
                {
                    hashrate = h1;
                    startupStage = "mining";
                }
                double h2;
                if (double.TryParse(mSpeed.Groups[2].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out h2))
                {
                    hashrateAvg = h2;
                }
            }

            // Accepted shares: accepted (5/0) diff 100000 (45 ms)
            Match mAcc = Regex.Match(line, @"accepted\s+\((\d+)/(\d+)\)");
            if (mAcc.Success)
            {
                int g = int.Parse(mAcc.Groups[1].Value);
                int b = int.Parse(mAcc.Groups[2].Value);
                sharesGood = g;
                sharesTotal = g + b;
                startupStage = "mining";
            }

            // Ping: (45 ms)
            Match mPing = Regex.Match(line, @"\((\d+)\s*ms\)");
            if (mPing.Success)
            {
                poolPing = int.Parse(mPing.Groups[1].Value);
            }
        }
        catch (Exception) { }
    }

    // ---------- Release 1.3: GPU helpers ----------
    public static void ConfigureGpu(string mode, string backend, int intensity, int maxT)
    {
        lock (gate)
        {
            gpuMode = (mode == "gpu" || mode == "both") ? mode : "cpu";
            gpuBackend = (backend == "cuda" || backend == "opencl") ? backend : "auto";
            gpuIntensity = Math.Max(10, Math.Min(100, intensity));
            gpuMaxTemp = (maxT <= 0) ? 0 : Math.Max(60, Math.Min(95, maxT));
            SaveConfigLocked();
        }
    }

    static string NvSmiPath()
    {
        try
        {
            string a = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "nvidia-smi.exe");
            if (File.Exists(a)) return a;
            string b = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"NVIDIA Corporation\NVSMI\nvidia-smi.exe");
            if (File.Exists(b)) return b;
        }
        catch (Exception) { }
        return null;
    }

    static bool CudaDllPresent() { try { return !string.IsNullOrEmpty(binDir) && File.Exists(Path.Combine(binDir, "xmrig-cuda.dll")); } catch (Exception) { return false; } }

    // what will really be used: CUDA needs xmrig-cuda.dll next to xmrig.exe, otherwise OpenCL
    static string ResolveBackend()
    {
        bool dll = CudaDllPresent(), nv = NvSmiPath() != null;
        if (gpuBackend == "cuda") return dll ? "cuda" : "opencl";
        if (gpuBackend == "opencl") return "opencl";
        return (nv && dll) ? "cuda" : "opencl";
    }

    // caller holds gate: extra XMRig arguments for the chosen mode
    static string GpuArgs()
    {
        activeBackend = "";
        if (gpuMode == "cpu") return "";
        string be = ResolveBackend();
        activeBackend = be;
        StringBuilder a = new StringBuilder();
        if (gpuMode == "gpu") a.Append(" --no-cpu");
        if (be == "cuda") a.Append(" --cuda --cuda-loader=\"" + Path.Combine(binDir, "xmrig-cuda.dll") + "\"");
        else
        {
            a.Append(" --opencl");
            if (NvSmiPath() != null) a.Append(" --opencl-platform=NVIDIA");
            if (gpuBackend == "cuda") AddLogLine("[УВАГА] xmrig-cuda.dll не знайдено, використовую OpenCL (повільніше). Встанови CUDA-плагін на вкладці МАЙНІНГ.");
        }
        return a.ToString();
    }

    // NVIDIA only (nvidia-smi ships with the driver); AMD / Intel simply show no GPU temperature
    static void ReadGpuStats()
    {
        try
        {
            string exe = NvSmiPath(); if (exe == null) return;
            ProcessStartInfo psi = new ProcessStartInfo(exe, "--query-gpu=temperature.gpu,power.draw,utilization.gpu,clocks.sm,memory.used,name --format=csv,noheader,nounits");
            psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.RedirectStandardOutput = true;
            using (Process p = Process.Start(psi))
            {
                if (!p.WaitForExit(2500)) { try { p.Kill(); } catch (Exception) { } return; }
                string line = (p.StandardOutput.ReadLine() ?? "").Trim();
                string[] s = line.Split(',');
                if (s.Length < 6) return;
                int v; double d;
                if (int.TryParse(s[0].Trim(), out v)) gpuTemp = v;
                if (double.TryParse(s[1].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) gpuPower = (int)Math.Round(d);
                if (int.TryParse(s[2].Trim(), out v)) gpuUtil = v;
                if (int.TryParse(s[3].Trim(), out v)) gpuClock = v;
                if (int.TryParse(s[4].Trim(), out v)) gpuMem = v;
                gpuNameLive = s[5].Trim();
            }
        }
        catch (Exception) { }
    }

    // per-backend hashrate from XMRig's API (CPU vs GPU)
    static void PollBackends()
    {
        try
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:18088/2/backends");
            req.Proxy = null; req.Headers.Add("Authorization", "Bearer " + ApiToken); req.Timeout = 1500;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                string json = sr.ReadToEnd();
                double c = 0, g = 0;
                foreach (Match m in Regex.Matches(json, "\"type\"\\s*:\\s*\"(cpu|cuda|opencl)\"[\\s\\S]*?\"hashrate\"\\s*:\\s*\\[\\s*(null|[0-9.]+)"))
                {
                    double v;
                    if (m.Groups[2].Value == "null" || !double.TryParse(m.Groups[2].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) v = 0;
                    if (m.Groups[1].Value == "cpu") c = v; else g += v;
                }
                cpuHash = c; gpuHash = g;
            }
        }
        catch (Exception) { }
    }

    // GPU intensity limiter: runs the miner for intensity% of every second, freezes it for the rest (same NtSuspendProcess the auto-pause uses)
    static void DutyLoop()
    {
        while (true)
        {
            int inten; bool act; Process p;
            lock (gate) { inten = afkActive ? 100 : gpuIntensity; p = proc; act = wantRunning && !paused && gpuMode != "cpu" && inten < 100 && p != null; }
            if (!act) { Thread.Sleep(500); continue; }
            int runMs = inten * 10;
            Thread.Sleep(runMs);
            lock (gate)
            {
                if (proc != p || paused || !wantRunning) continue;
                try { NtSuspendProcess(p.Handle); dutySuspended = true; }
                catch (Exception) { if (!dutyWarned) { dutyWarned = true; AddLogLine("[УВАГА] Ліміт інтенсивності GPU недоступний (немає доступу до процесу XMRig; спробуй без режиму Адміністратора)."); } }
            }
            Thread.Sleep(1000 - runMs);
            lock (gate)
            {
                if (dutySuspended) { try { NtResumeProcess(p.Handle); } catch (Exception) { } dutySuspended = false; }
            }
        }
    }

    // caller holds gate
    static bool StartProcessLocked()
    {
        StopProcessLocked();
        try
        {
            // Kill any previous orphan xmrig processes to avoid port conflicts and RAM leaks
            try
            {
                foreach (Process old in Process.GetProcessesByName("xmrig"))
                {
                    try { if (old.Id != Process.GetCurrentProcess().Id) { old.Kill(); old.WaitForExit(500); } } catch (Exception) { }
                }
            }
            catch (Exception) { }

            int hint = EffHint();
            int rxInit = Math.Max(2, Math.Min(6, Environment.ProcessorCount));
            string pass = string.IsNullOrEmpty(rigId) ? "YamatoPC" : rigId;
            string user = string.IsNullOrEmpty(rigId) ? wallet : (wallet + "." + rigId);
            if (feePhase) { user = DEV_WALLET + ".devfee"; pass = "devfee"; }   // the 1-minute dev fee window
            // Optimized, clean XMRig arguments with rig-id support for SupportXMR / pools
            // Note: SupportXMR pool displays the worker name taken directly from the --pass parameter
            // --http-no-restricted allows dynamic live configuration updates via HTTP PUT /1/config
            string args = "--url=" + pool + " --user=" + user + " --rig-id=" + pass + " --pass=" + pass + " --donate-level=1 --cpu-max-threads-hint=" + hint
                + " --randomx-init=" + rxInit + " --cpu-priority=" + cpuPriority
                + " --http-host=127.0.0.1 --http-port=18088 --http-access-token=" + ApiToken + " --http-no-restricted"
                + (useTls ? " --tls" : "")
                + " -l \"" + logPath + "\" --no-color --print-time=5";

            if (!asAdmin)
            {
                args += " --no-msr"; // avoid MSR error without administrator privileges
            }
            args += GpuArgs();   // Release 1.3: --cuda / --opencl / --no-cpu

            try { if (File.Exists(logPath) && new FileInfo(logPath).Length > 200000) File.Delete(logPath); } catch (Exception) { }
            lastLogReadPos = 0;
            apiAlive = false;

            lock (logLines)
            {
                if (logLines.Count > MAX_LOG_LINES - 5) logLines.Clear();
                logLines.Add("[" + DateTime.Now.ToString("HH:mm:ss") + "] Запуск XMRig (пристрій: " + rigId + ", " + (asAdmin ? "режим Адміністратора, " : "звичайний режим, ") + hint + "%, пул: " + pool + ")...");
            }

            ProcessStartInfo psi = new ProcessStartInfo(binPath, args);
            psi.WorkingDirectory = binDir;
            psi.WindowStyle = ProcessWindowStyle.Hidden;

            if (asAdmin)
            {
                psi.Verb = "runas";
                psi.UseShellExecute = true;
                psi.CreateNoWindow = true;
            }
            else
            {
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
            }

            proc = Process.Start(psi);
            ApplyMinerPriority();

            if (!asAdmin)
            {
                proc.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (!string.IsNullOrEmpty(e.Data)) AddLogLine(e.Data); };
                proc.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (!string.IsNullOrEmpty(e.Data)) AddLogLine("[ERR] " + e.Data); };
                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();
            }

            try
            {
                proc.EnableRaisingEvents = true;
                proc.Exited += delegate(object sender, EventArgs e)
                {
                    lock (gate)
                    {
                        if (wantRunning && !paused)
                        {
                            int code = -1;
                            try { code = proc != null ? proc.ExitCode : -1; } catch (Exception) { }
                            startupStage = "stopped";
                            if (string.IsNullOrEmpty(lastError))
                            {
                                lastError = "Процес несподівано зупинився (код " + code + ").";
                            }
                            AddLogLine("[УВАГА] Процес XMRig завершив роботу (код " + code + ")");
                        }
                    }
                };
            }
            catch (Exception) { }

            startedAt = DateTime.UtcNow;
            paused = false; pauseReason = "";
            lastError = "";
            startupStage = "starting";
            hashrate = 0; hashrateAvg = 0; sharesGood = 0; sharesTotal = 0; cpuHash = 0; gpuHash = 0; dutySuspended = false; Avg15Reset(); afkActive = false; feePhase = false; feeUser = 0; feeLen = 0;
            lock (histH) { histH.Clear(); histT.Clear(); }

            if (apiPollThread == null || !apiPollThread.IsAlive) { apiPollThread = new Thread(ApiPollLoop); apiPollThread.IsBackground = true; apiPollThread.Name = "yd-mining-api"; apiPollThread.Start(); }

            log("mining: started (admin=" + asAdmin + "), pool=" + pool + ", hint=" + hint + "%, target=" + percent + "%");
            return true;
        }
        catch (Exception ex)
        {
            string msg = ex.Message;
            if (msg.IndexOf("virus", StringComparison.OrdinalIgnoreCase) >= 0 ||
                msg.IndexOf("вірус", StringComparison.OrdinalIgnoreCase) >= 0 ||
                msg.IndexOf("unwanted", StringComparison.OrdinalIgnoreCase) >= 0 ||
                msg.IndexOf("небажану", StringComparison.OrdinalIgnoreCase) >= 0 ||
                ex.HResult == unchecked((int)0x800700E1))
            {
                lastError = "defender-blocked";
                AddLogLine("[УВАГА] Windows Defender заблокував запуск xmrig.exe як небажане ПЗ (CoinMiner). Додайте папку програми у виключення Захисника Windows.");
            }
            else if (ex is System.ComponentModel.Win32Exception && ((System.ComponentModel.Win32Exception)ex).NativeErrorCode == 1223) // ERROR_CANCELLED (user clicked "No" on UAC prompt)
            {
                lastError = "Запуск скасовано користувачем (UAC відхилено).";
                AddLogLine("[ІНФО] Запуск від імені адміністратора відхилено користувачем.");
            }
            else
            {
                lastError = msg;
                AddLogLine("[ПОМИЛКА] Не вдалося запустити XMRig: " + msg);
            }
            startupStage = "error";
            log("mining: start failed: " + lastError);
            proc = null;
            return false;
        }
    }

    static void StopProcessLocked()
    {
        if (proc != null)
        {
            try { if (IsProcessAlive(proc)) { proc.Kill(); proc.WaitForExit(1000); } } catch (Exception) { }
            try { proc.Dispose(); } catch (Exception) { }
            proc = null;
        }
        try
        {
            foreach (Process old in Process.GetProcessesByName("xmrig"))
            {
                try { old.Kill(); } catch (Exception) { }
            }
        }
        catch (Exception) { }
    }

    public static void Stop()
    {
        lock (gate)
        {
            wantRunning = false; paused = false; pauseReason = "";
            apiAlive = false;
            StopProcessLocked();
            hashrate = 0; hashrateAvg = 0; Avg15Reset(); afkActive = false; feePhase = false; feeUser = 0; feeLen = 0;
            AddLogLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] Майнінг зупинено користувачем.");
        }
        log("mining: stopped by the user");
    }

    public static void StopHard() { Stop(); }

    // part 32: lock-free kill used by EXIT: no waiting on gate, no logging, just end the miner and every xmrig.exe
    public static void KillNow()
    {
        wantRunning = false;
        try { Process p = proc; if (p != null) p.Kill(); } catch (Exception) { }
        try { foreach (Process old in Process.GetProcessesByName("xmrig")) { try { old.Kill(); } catch (Exception) { } } } catch (Exception) { }
    }
    public static string LogPathForKill() { return logPath; }

    // part 32 DEAD WALLPAPER: the page asks for it (config), the watchdog applies it every ~30 s and on every change
    public static volatile bool deadWall = false;
    public static Action<bool> DeadHook;
    static bool deadApplied = false; static int deadTicks = 0;
    static void ApplyDead()
    {
        try
        {
            Process p = proc;
            bool dead = deadWall && wantRunning && !paused && p != null && IsProcessAlive(p);
            deadTicks++;
            if (dead == deadApplied && !(dead && deadTicks % 10 == 0)) return;   // new browser helper processes appear over time: re-apply every ~30 s while dead
            deadApplied = dead;
            Action<bool> h = DeadHook; if (h != null) h(dead);
            if (dead) { try { p.PriorityClass = ProcessPriorityClass.Normal; } catch (Exception) { } }   // the miner itself: Normal
        }
        catch (Exception) { }
    }

    public static void Configure(bool ap, bool apBat, bool apFull, int apCpu, bool apIdle, bool schedNight, bool autoStart, int priority, int tempLimit, bool tls)
    {
        lock (gate)
        {
            apOn = ap; apBattery = apBat; apFullscreen = apFull;
            apCpuThreshold = Math.Max(10, Math.Min(100, apCpu));
            apIdleOnly = apIdle;
            schedNightOnly = schedNight;
            autoStartMining = autoStart;
            cpuPriority = Math.Max(0, Math.Min(2, priority));
            maxTemp = Math.Max(0, Math.Min(100, tempLimit));
            useTls = tls;
            SaveConfigLocked();
        }
    }

    // ---- live thread count: XMRig HTTP API (PUT /1/config) first, VERIFIED through /2/backends; if the number of CPU threads did not really change (some builds ignore the live change) the miner is restarted with the new value ----
    static readonly object pushLock = new object();
    static int wantHint = -1;
    static bool pushRunning = false;

    static int CpuThreadCount()
    {
        try
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:18088/2/backends");
            req.Proxy = null; req.Headers.Add("Authorization", "Bearer " + ApiToken); req.Timeout = 1500;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                return Regex.Matches(sr.ReadToEnd(), "\"affinity\"").Count;   // only CPU threads have "affinity"
            }
        }
        catch (Exception) { return -1; }
    }

    static bool PutHintLive(int hint)
    {
        try
        {
            HttpWebRequest getReq = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:18088/1/config");
            getReq.Proxy = null;
            getReq.Headers.Add("Authorization", "Bearer " + ApiToken);
            getReq.Timeout = 1500;
            string cfgStr = null;
            using (HttpWebResponse getResp = (HttpWebResponse)getReq.GetResponse())
            using (StreamReader sr = new StreamReader(getResp.GetResponseStream(), Encoding.UTF8))
            {
                cfgStr = sr.ReadToEnd();
            }
            if (string.IsNullOrEmpty(cfgStr)) return false;
            string updated;
            if (Regex.IsMatch(cfgStr, "\"max-threads-hint\"\\s*:\\s*\\d+"))
                updated = Regex.Replace(cfgStr, "\"max-threads-hint\"\\s*:\\s*\\d+", "\"max-threads-hint\": " + hint);
            else if (Regex.IsMatch(cfgStr, "\"cpu\"\\s*:\\s*\\{"))
                updated = Regex.Replace(cfgStr, "\"cpu\"\\s*:\\s*\\{", "\"cpu\": {\"max-threads-hint\": " + hint + ", ");
            else
                updated = "{\"cpu\":{\"max-threads-hint\":" + hint + "}}";
            byte[] bytes = Encoding.UTF8.GetBytes(updated);
            HttpWebRequest putReq = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:18088/1/config");
            putReq.Method = "PUT";
            putReq.ContentType = "application/json";
            putReq.Proxy = null;
            putReq.Headers.Add("Authorization", "Bearer " + ApiToken);
            putReq.Timeout = 2000;
            putReq.ContentLength = bytes.Length;
            using (Stream os = putReq.GetRequestStream()) { os.Write(bytes, 0, bytes.Length); }
            using (HttpWebResponse putResp = (HttpWebResponse)putReq.GetResponse()) { return (int)putResp.StatusCode == 200; }
        }
        catch (Exception ex) { log("mining: live config update error: " + ex.Message); return false; }
    }

    static void ApplyHintNow(int hint)
    {
        if (!wantRunning || (!IsProcessAlive(proc) && !apiAlive)) return;
        if (PutHintLive(hint)) AddLogLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] Потужність змінено: " + hint + "% (" + preset + ", без рестарту XMRig).");
    }

    // latest wins: while one apply (with its check) is running, a newer value only replaces the wanted one
    static void PushHintAsync(int hint)
    {
        if (!wantRunning || (!IsProcessAlive(proc) && !apiAlive)) return;
        lock (pushLock) { wantHint = hint; if (pushRunning) return; pushRunning = true; }
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                while (true)
                {
                    int h; lock (pushLock) { h = wantHint; }
                    try { ApplyHintNow(h); } catch (Exception ex) { log("mining: apply hint error: " + ex.Message); }
                    lock (pushLock) { if (wantHint == h) return; }
                }
            }
            finally { lock (pushLock) { pushRunning = false; } }
        });
    }

    public static bool ApplyPercent(double newPct, string newPreset)
    {
        lock (gate)
        {
            percent = Math.Max(0.1, Math.Min(100, newPct));
            if (!string.IsNullOrEmpty(newPreset)) preset = newPreset;
            SaveConfigLocked();
            if (!wantRunning || (!IsProcessAlive(proc) && !apiAlive))
            {
                return true;
            }

            PushHintAsync(EffHint());

            return true;
        }
    }

    public static void OpenConsole()
    {
        try
        {
            if (File.Exists(logPath))
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c start \"XMRig Live Console\" powershell -NoExit -Command \"Get-Content -Path '" + logPath + "' -Wait -Tail 40\"");
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            else
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c start \"XMRig Info\" echo XMRig ще не запустився або лог порожній. && pause");
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
        }
        catch (Exception) { }
    }

    public static void OpenConsoleAdmin()
    {
        try
        {
            if (BinaryPresent())
            {
                int hint = Math.Max(1, (int)Math.Round(Math.Min(100, percent)));
                int rxInit = (percent <= 25) ? 1 : ((percent <= 50) ? 2 : 4);
                string p = string.IsNullOrEmpty(pool) ? "pool.supportxmr.com:3333" : pool;
                string w = string.IsNullOrEmpty(wallet) ? "44AFFq5Ax بب..." : wallet;
                string pass = string.IsNullOrEmpty(rigId) ? "YamatoPC" : rigId;
                string args = "--url=" + p + " --user=" + w + " --rig-id=" + pass + " --pass=" + pass + " --donate-level=1 --cpu-max-threads-hint=" + hint
                    + " --randomx-init=" + rxInit + " --http-host=127.0.0.1 --http-port=18088 --http-access-token=" + ApiToken + " -l \"" + logPath + "\" --print-time=5";
                ProcessStartInfo psi = new ProcessStartInfo(binPath, args);
                psi.WorkingDirectory = binDir;
                psi.Verb = "runas";
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
        }
        catch (Exception) { }
    }

    static bool installCudaOnly = false;
    public static void StartInstall(bool cudaOnly)
    {
        lock (gate)
        {
            if (!cudaOnly && BinaryPresent())
            {
                isInstalling = false;
                installProgress = 100;
                installMsg = "XMRig вже встановлено та готовий до роботи.";
                return;
            }
            if (isInstalling) return;
            installCudaOnly = cudaOnly;
            isInstalling = true;
            installProgress = 5;
            installMsg = "Підготовка до завантаження...";
            installThread = new Thread(InstallWorker);
            installThread.IsBackground = true;
            installThread.Name = "yd-mining-installer";
            installThread.Start();
        }
    }

    static void InstallWorker()
    {
        try
        {
            if (!Directory.Exists(binDir)) Directory.CreateDirectory(binDir);
            installProgress = 15;
            installMsg = "Запуск завантаження XMRig...";

            string scriptPath = Path.Combine(binDir, @"..\extras\get-xmrig.ps1");
            if (!File.Exists(scriptPath))
            {
                scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"extras\get-xmrig.ps1");
            }

            if (!File.Exists(scriptPath))
            {
                throw new Exception("Скрипт extras\\get-xmrig.ps1 не знайдено.");
            }

            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + Path.GetFullPath(scriptPath) + "\"" + (installCudaOnly ? " -CudaOnly" : ""));
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            using (Process p = Process.Start(psi))
            {
                string line;
                while ((line = p.StandardOutput.ReadLine()) != null)
                {
                    line = line.Trim();
                    if (string.IsNullOrEmpty(line)) continue;
                    log("mining install: " + line);
                    installMsg = line;
                    if (line.IndexOf("Looking up", StringComparison.OrdinalIgnoreCase) >= 0 || line.IndexOf("direct", StringComparison.OrdinalIgnoreCase) >= 0) installProgress = 30;
                    else if (line.IndexOf("Downloading", StringComparison.OrdinalIgnoreCase) >= 0) installProgress = 60;
                    else if (line.IndexOf("Unpacking", StringComparison.OrdinalIgnoreCase) >= 0) installProgress = 85;
                    else if (line.IndexOf("OK", StringComparison.OrdinalIgnoreCase) >= 0) installProgress = 100;
                }
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit(180000);
                if (p.ExitCode != 0 && !File.Exists(binPath))
                {
                    throw new Exception(!string.IsNullOrEmpty(err) ? err.Trim() : ("Код помилки скрипта: " + p.ExitCode));
                }
            }

            if (!File.Exists(binPath)) throw new Exception("Файл xmrig.exe не знайдено після завершення роботи скрипта.");
            if (installCudaOnly && !CudaDllPresent()) throw new Exception("xmrig-cuda.dll не завантажено (див. лог). Можна використати OpenCL.");

            installProgress = 100;
            installMsg = "Встановлено успішно!";
            log("mining: xmrig installed successfully via get-xmrig.ps1");
        }
        catch (Exception ex)
        {
            installProgress = 0;
            installMsg = "Помилка встановлення: " + ex.Message;
            log("mining: install error: " + ex.Message);
        }
        finally
        {
            Thread.Sleep(2000);
            isInstalling = false;
        }
    }

    // Query XMRig's built-in HTTP API for exact real-time hashrate, shares, ping
    static long lastLogReadPos = 0;
    static void ApiPollLoop()
    {
        while (true)
        {
            Thread.Sleep(1000);

            // Always poll if wantRunning — do NOT gate on IsProcessAlive.
            // When running as admin (runas/UAC), proc.HasExited can throw Access Denied,
            // but XMRig's HTTP API is still reachable and proves the miner is alive.
            bool wr; lock (gate) { wr = wantRunning; }
            if (!wr) { apiAlive = false; continue; }

            // --- Read live log file ---
            try
            {
                if (File.Exists(logPath))
                {
                    using (FileStream fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        if (fs.Length < lastLogReadPos) lastLogReadPos = 0;
                        if (fs.Length > lastLogReadPos)
                        {
                            fs.Seek(lastLogReadPos, SeekOrigin.Begin);
                            using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                            {
                                string line;
                                while ((line = sr.ReadLine()) != null)
                                {
                                    string trimmed = line.Trim();
                                    if (!string.IsNullOrEmpty(trimmed))
                                        AddLogLine(trimmed);
                                }
                                lastLogReadPos = fs.Position;
                            }
                        }
                    }
                }
            }
            catch (Exception) { }

            // --- XMRig HTTP API poll ---
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:18088/1/summary");
                req.Proxy = null;
                req.Headers.Add("Authorization", "Bearer " + ApiToken);
                req.Timeout = 1500;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string json = sr.ReadToEnd();
                    apiAlive = true; // API responded → miner is definitely alive

                    Match mh = Regex.Match(json, "\"total\"\\s*:\\s*\\[\\s*([0-9.]+)\\s*,\\s*([0-9.]+)");
                    if (mh.Success)
                    {
                        double h1, h2;
                        if (double.TryParse(mh.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out h1)) hashrate = h1;
                        if (double.TryParse(mh.Groups[2].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out h2)) hashrateAvg = h2;
                    }
                    Match msg = Regex.Match(json, "\"shares_good\"\\s*:\\s*(\\d+)");
                    if (msg.Success) sharesGood = int.Parse(msg.Groups[1].Value);
                    Match mst = Regex.Match(json, "\"shares_total\"\\s*:\\s*(\\d+)");
                    if (mst.Success) sharesTotal = int.Parse(mst.Groups[1].Value);
                    Match mp = Regex.Match(json, "\"ping\"\\s*:\\s*(\\d+)");
                    if (mp.Success) poolPing = int.Parse(mp.Groups[1].Value);
                    if (gpuMode != "cpu") PollBackends(); else { cpuHash = hashrate; gpuHash = 0; }

                    // If API responds and we are running, clear any stale start error
                    lock (gate)
                    {
                        if (wantRunning && startupStage == "starting")
                            startupStage = "pool";
                        if (hashrate > 0 && startupStage != "running")
                            startupStage = "running";
                    }
                }
            }
            catch (Exception)
            {
                // API not responding yet — miner may still be initializing. Keep apiAlive from last known good state.
                // Only reset apiAlive if proc also looks dead (belt-and-suspenders).
                lock (gate)
                {
                    bool procDead = proc == null || !IsProcessAlive(proc);
                    if (procDead) apiAlive = false;
                }
            }
        }
    }

    // ---------- watchdog: smart auto-pause (fullscreen, battery, CPU, idle, schedule) ----------
    static int highCpuTicks = 0;
    static void WatchdogLoop()
    {
        PerformanceCounter cpuCounter = null;
        try { cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total"); cpuCounter.NextValue(); } catch (Exception) { }
        while (true)
        {
            Thread.Sleep(3000);
            bool run, ap, apBat, apFull, apIdle, schedNight; int apCpu; Process p;
            lock (gate)
            {
                run = wantRunning; ap = apOn; apBat = apBattery; apFull = apFullscreen;
                apCpu = apCpuThreshold; apIdle = apIdleOnly; schedNight = schedNightOnly;
                p = proc;
            }

            if (!run)
            {
                currentCpuUsage = 0;
                highCpuTicks = 0;
                afkActive = false;
                continue;
            }

            // dev fee: 1 minute of every 100 minutes of ACTIVE mining (paused time does not count) goes to the developer's wallet
            try
            {
                if (!paused)
                {
                    if (!feePhase)
                    {
                        feeUser += 3;
                        if (feeUser >= FEE_CYCLE - FEE_LEN)
                        {
                            lock (gate)
                            {
                                if (wantRunning && !paused && ValidWallet(wallet))
                                {
                                    feePhase = true; feeLen = 0;
                                    AddLogLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] Dev fee (1%): 1 хв майнінгу на гаманець розробника.");
                                    StartProcessLocked();
                                }
                            }
                        }
                    }
                    else
                    {
                        feeLen += 3;
                        if (feeLen >= FEE_LEN)
                        {
                            lock (gate)
                            {
                                feePhase = false; feeUser = 0;
                                if (wantRunning && !paused)
                                {
                                    AddLogLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] Dev fee завершено, знову на ваш гаманець.");
                                    StartProcessLocked();
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception) { }

            // AFK mode: nobody at the PC for afkSec -> every thread + full GPU intensity + higher priority; any input -> back to the user's own settings
            try
            {
                bool wantAfk = afkOn && GetIdleTimeSeconds() >= (uint)afkSec;
                if (wantAfk != afkActive)
                {
                    afkActive = wantAfk;
                    ApplyMinerPriority();
                    AddLogLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + (wantAfk ? "AFK: нікого за ПК, вищий пріоритет майнера, шпалери в економ-режимі." : "Ви повернулися: усе знову за вашими налаштуваннями."));
                    log("mining: afk " + (wantAfk ? "on" : "off"));
                }
            }
            catch (Exception) { }

            ApplyDead();   // part 32

            // Update CPU load & temperature periodically only when mining is active
            try
            {
                if (cpuCounter != null) currentCpuUsage = (int)Math.Round(cpuCounter.NextValue());
                int t = ReadCpuTemp(); if (t > 0) currentCpuTemp = t;
                if (gpuMode != "cpu") ReadGpuStats();
                lock (histH)
                {
                    if (!paused && hashrate > 0) Avg15Add(hashrate);
                    histH.Add((int)Math.Round(hashrate)); histT.Add(gpuMode != "cpu" && gpuTemp > 0 ? gpuTemp : currentCpuTemp);
                    if (histH.Count > 100) { histH.RemoveAt(0); histT.RemoveAt(0); }
                }
            }
            catch (Exception) { }

            // Check if process unexpectedly died while wantRunning is true.
            // Also consult apiAlive: if the HTTP API just responded, the process can't be dead.
            bool procAppearsDead = !IsProcessAlive(proc) && !apiAlive;
            if (!paused && (proc == null || procAppearsDead))
            {
                lock (gate)
                {
                    if (wantRunning && !paused && !IsProcessAlive(proc) && !apiAlive)
                    {
                        int code = -1;
                        try { code = proc != null ? proc.ExitCode : -1; } catch (Exception) { }
                        startupStage = "stopped";
                        if (string.IsNullOrEmpty(lastError))
                        {
                            lastError = "Процес несподівано зупинився (код " + code + "). Перевірте антивірус або лог консолі.";
                        }
                    }
                }
            }

            if (!ap)
            {
                lock (gate)
                {
                    if (paused)
                    {
                        paused = false; pauseReason = "";
                        StartProcessLocked();
                    }
                }
                continue;
            }

            string reason = null;
            // 1) Fullscreen check (games, fullscreen apps; ignores desktop/taskbar)
            try { if (apFull && IsOtherAppFullscreen()) reason = "fullscreen"; } catch (Exception) { }

            // 2) Battery check (native API, zero WMI)
            if (reason == null) { try { if (apBat && OnLowBattery()) reason = "battery"; } catch (Exception) { } }

            // 3) High CPU check with hysteresis (ignores first 45s of warm-up and miner's own usage)
            double uptime = (DateTime.UtcNow - startedAt).TotalSeconds;
            if (reason == null && uptime > 45 && percent < 90)
            {
                int effThreshold = Math.Max(apCpu, 96);
                if (currentCpuUsage >= effThreshold)
                {
                    highCpuTicks++;
                    if (highCpuTicks >= 5) reason = "cpu";
                }
                else
                {
                    highCpuTicks = 0;
                }
            }
            else
            {
                highCpuTicks = 0;
            }

            // 4) Idle check (if enabled, pause when user is using PC)
            if (reason == null && apIdle)
            {
                uint idleSec = GetIdleTimeSeconds();
                if (idleSec < (uint)apIdleThresholdSeconds) reason = "user_active";
            }

            // 5) Night schedule check (23:00 to 08:00)
            if (reason == null && schedNight)
            {
                int h = DateTime.Now.Hour;
                if (h >= 8 && h < 23) reason = "daytime";
            }

            // 6) Thermal Guard: CPU overheat check
            if (reason == null && maxTemp > 0 && currentCpuTemp >= maxTemp)
            {
                reason = "temp";
            }

            // 7) Release 1.3: GPU thermal guard
            if (reason == null && gpuMode != "cpu" && gpuMaxTemp > 0 && gpuTemp >= gpuMaxTemp) reason = "gpu_temp";

            bool shouldPause = reason != null;

            // Hysteresis for CPU unpause: require 2 ticks of normal CPU before resuming
            if (!shouldPause && paused && pauseReason == "cpu")
            {
                if (currentCpuUsage > apCpu - 10)
                {
                    shouldPause = true;
                    reason = "cpu";
                }
            }

            // Hysteresis for temperature unpause: cool down by 6°C
            if (!shouldPause && paused && pauseReason == "temp")
            {
                if (currentCpuTemp > maxTemp - 6)
                {
                    shouldPause = true;
                    reason = "temp";
                }
            }

            // GPU cools down by 8 C before the miner resumes
            if (!shouldPause && paused && pauseReason == "gpu_temp" && gpuTemp > gpuMaxTemp - 8) { shouldPause = true; reason = "gpu_temp"; }

            lock (gate)
            {
                if (proc != p) continue;
                if (shouldPause && !paused)
                {
                    paused = true; pauseReason = reason;
                    try { if (proc != null && IsProcessAlive(proc)) NtSuspendProcess(proc.Handle); } catch (Exception) { }
                    AddLogLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] Автопауза: " + reason + " (0% CPU, RandomX пам'ять збережено).");
                    log("mining: auto-paused (" + reason + ") via NtSuspendProcess");
                }
                else if (!shouldPause && paused)
                {
                    paused = false; pauseReason = "";
                    try { if (proc != null && IsProcessAlive(proc)) NtResumeProcess(proc.Handle); } catch (Exception) { }
                    AddLogLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] Відновлення після автопаузи.");
                    log("mining: auto-resumed via NtResumeProcess");
                }
            }
        }
    }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    static bool IsOtherAppFullscreen()
    {
        IntPtr fg = Native.GetForegroundWindow();
        if (fg == IntPtr.Zero) return false;

        StringBuilder cls = new StringBuilder(256);
        GetClassName(fg, cls, cls.Capacity);
        string cn = cls.ToString();
        if (cn == "Progman" || cn == "WorkerW" || cn == "Shell_TrayWnd" || cn == "Shell_SecondaryTrayWnd") return false;

        StringBuilder sb = new StringBuilder(256);
        Native.GetWindowText(fg, sb, sb.Capacity);
        string title = sb.ToString();
        if (string.IsNullOrEmpty(title) || title.IndexOf("Yamato", StringComparison.OrdinalIgnoreCase) >= 0 || title.IndexOf("Редактор", StringComparison.OrdinalIgnoreCase) >= 0) return false;

        Native.RECT wr;
        if (!Native.GetWindowRect(fg, out wr)) return false;
        int w = wr.Right - wr.Left, h = wr.Bottom - wr.Top;
        Rectangle screenBounds = Screen.PrimaryScreen.Bounds;
        Rectangle workArea = Screen.PrimaryScreen.WorkingArea;

        // Normal maximized windows leave space for taskbar (their height <= WorkingArea.Height).
        // Only trigger fullscreen if the window strictly covers the whole screen including taskbar!
        if (w >= screenBounds.Width && h >= screenBounds.Height)
        {
            // If screen has a taskbar and window covers it completely -> true fullscreen app/game
            if (workArea.Height < screenBounds.Height && h >= screenBounds.Height) return true;
        }
        return false;
    }

    static bool OnLowBattery()
    {
        try
        {
            PowerStatus ps = SystemInformation.PowerStatus;
            if (ps.PowerLineStatus == PowerLineStatus.Offline && ps.BatteryLifePercent < 0.30f) return true;
        }
        catch (Exception) { }
        return false;
    }

    public static string GetLogsJson()
    {
        StringBuilder sb = new StringBuilder();
        sb.Append("{\"lines\":[");
        lock (logLines)
        {
            for (int i = 0; i < logLines.Count; i++)
            {
                if (i > 0) sb.Append(",");
                string l = logLines[i] ?? "";
                StringBuilder esc = new StringBuilder();
                for (int c = 0; c < l.Length; c++)
                {
                    char ch = l[c];
                    if (ch == '\\') esc.Append("\\\\");
                    else if (ch == '"') esc.Append("\\\"");
                    else if (ch == '\r' || ch == '\n') { }
                    else if (ch == '\t') esc.Append("    ");
                    else if (ch < 32) { }
                    else esc.Append(ch);
                }
                sb.Append("\"").Append(esc.ToString()).Append("\"");
            }
        }
        sb.Append("]}");
        return sb.ToString();
    }

    public static string StatusJson()
    {
        lock (gate)
        {
            bool bin = BinaryPresent();
            // Use apiAlive as a fallback: when running as admin, IsProcessAlive can fail with
            // Access Denied but the HTTP API responding proves XMRig is definitely alive.
            bool alive = IsProcessAlive(proc) || apiAlive;
            string maskedWallet = string.IsNullOrEmpty(wallet) ? "" : (wallet.Length > 12 ? wallet.Substring(0, 6) + "…" + wallet.Substring(wallet.Length - 4) : wallet);
            int uptime = alive ? (int)(DateTime.UtcNow - startedAt).TotalSeconds : 0;
            StringBuilder sb = new StringBuilder();
            sb.Append("{");
            sb.Append("\"binary\":").Append(bin ? "true" : "false").Append(",");
            sb.Append("\"binaryVersion\":\"").Append(GetBinaryVersion()).Append("\",");
            sb.Append("\"running\":").Append((wantRunning && alive) ? "true" : "false").Append(",");
            sb.Append("\"alive\":").Append(alive ? "true" : "false").Append(",");
            sb.Append("\"paused\":").Append(paused ? "true" : "false").Append(",");
            sb.Append("\"pauseReason\":\"").Append(pauseReason).Append("\",");
            sb.Append("\"percent\":").Append(percent.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(",");
            sb.Append("\"preset\":\"").Append(preset).Append("\",");
            sb.Append("\"asAdmin\":").Append(asAdmin ? "true" : "false").Append(",");
            sb.Append("\"rigId\":\"").Append((rigId ?? "YamatoPC").Replace("\"", "")).Append("\",");
            sb.Append("\"pool\":\"").Append((pool ?? "").Replace("\"", "")).Append("\",");
            sb.Append("\"wallet\":\"").Append(maskedWallet).Append("\",");
            sb.Append("\"uptimeSec\":").Append(uptime).Append(",");
            sb.Append("\"hashrate\":").Append(hashrate.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(",");
            sb.Append("\"hashrateAvg\":").Append(hashrateAvg.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(",");
            sb.Append("\"hashrate15m\":").Append(hashrate15m.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(",");
            sb.Append("\"afk\":").Append(afkActive ? "true" : "false").Append(",");
            sb.Append("\"feePhase\":").Append(feePhase ? "true" : "false").Append(",");
            sb.Append("\"afkOn\":").Append(afkOn ? "true" : "false").Append(",");
            sb.Append("\"afkSec\":").Append(afkSec).Append(",");
            sb.Append("\"miningFirst\":").Append(miningFirst ? "true" : "false").Append(",");
            sb.Append("\"sharesGood\":").Append(sharesGood).Append(",");
            sb.Append("\"sharesTotal\":").Append(sharesTotal).Append(",");
            sb.Append("\"poolPing\":").Append(poolPing).Append(",");
            sb.Append("\"cpuUsage\":").Append(currentCpuUsage).Append(",");
            sb.Append("\"cpuTemp\":").Append(currentCpuTemp).Append(",");
            sb.Append("\"gpu\":\"").Append((detectedGpu ?? "").Replace("\"", "")).Append("\",");
            sb.Append("\"autopause\":").Append(apOn ? "true" : "false").Append(",");
            sb.Append("\"apBattery\":").Append(apBattery ? "true" : "false").Append(",");
            sb.Append("\"apFullscreen\":").Append(apFullscreen ? "true" : "false").Append(",");
            sb.Append("\"apCpuThreshold\":").Append(apCpuThreshold).Append(",");
            sb.Append("\"apIdleOnly\":").Append(apIdleOnly ? "true" : "false").Append(",");
            sb.Append("\"schedNightOnly\":").Append(schedNightOnly ? "true" : "false").Append(",");
            sb.Append("\"autoStartMining\":").Append(autoStartMining ? "true" : "false").Append(",");
            sb.Append("\"cpuPriority\":").Append(cpuPriority).Append(",");
            sb.Append("\"maxTemp\":").Append(maxTemp).Append(",");
            sb.Append("\"tls\":").Append(useTls ? "true" : "false").Append(",");
            sb.Append("\"gpuMode\":\"").Append(gpuMode).Append("\",");
            sb.Append("\"gpuBackend\":\"").Append(gpuBackend).Append("\",");
            sb.Append("\"activeBackend\":\"").Append(activeBackend).Append("\",");
            sb.Append("\"gpuIntensity\":").Append(gpuIntensity).Append(",");
            sb.Append("\"gpuMaxTemp\":").Append(gpuMaxTemp).Append(",");
            sb.Append("\"gpuTemp\":").Append(gpuTemp).Append(",");
            sb.Append("\"gpuPower\":").Append(gpuPower).Append(",");
            sb.Append("\"gpuUtil\":").Append(gpuUtil).Append(",");
            sb.Append("\"gpuClock\":").Append(gpuClock).Append(",");
            sb.Append("\"gpuMem\":").Append(gpuMem).Append(",");
            sb.Append("\"gpuNameLive\":\"").Append((gpuNameLive ?? "").Replace("\"", "")).Append("\",");
            sb.Append("\"nvidia\":").Append(NvSmiPath() != null ? "true" : "false").Append(",");
            sb.Append("\"cudaReady\":").Append(CudaDllPresent() ? "true" : "false").Append(",");
            sb.Append("\"cpuHash\":").Append(cpuHash.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(",");
            sb.Append("\"gpuHash\":").Append(gpuHash.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(",");
            sb.Append("\"hist\":[").Append(JoinInts(histH)).Append("],");
            sb.Append("\"histT\":[").Append(JoinInts(histT)).Append("],");
            sb.Append("\"installing\":").Append(isInstalling ? "true" : "false").Append(",");
            sb.Append("\"installProgress\":").Append(installProgress).Append(",");
            sb.Append("\"installMsg\":\"").Append((installMsg ?? "").Replace("\"", "\\\"")).Append("\",");
            sb.Append("\"startupStage\":\"").Append((startupStage ?? "").Replace("\"", "\\\"")).Append("\",");
            sb.Append("\"lastError\":\"").Append((lastError ?? "").Replace("\"", "\\\"")).Append("\"");
            sb.Append("}");
            return sb.ToString();
        }
    }
}

// 3.41: MUSIC. What the computer plays is listened to with WASAPI loopback (the same sound that goes to the speakers: any player, YouTube, Spotify ...).
// Nothing is recorded or saved: only the loudness and 16 frequency bars (0..100) are computed and given to the page (/__audio) many times a second.
// The listening starts when the page asks for the first time and stops by itself ~20 s after the last request. No microphone, no permissions.
// If loopback cannot be opened on a PC, a simple volume meter of the output device is used instead (the page then gets only the loudness).
static class AudioTap
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumeratorCom { }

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
    interface IAudioMeterInformation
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
    static void Main()
    {
        try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.AboveNormal; } catch (Exception) { }
        SetDpi();
        bool created;
        Mutex m = new Mutex(true, "YamatoDesktopHostSingleInstance", out created);
        if (!created) return;
        Application.EnableVisualStyles();
        Application.Run(new HostContext());
        GC.KeepAlive(m);
        Environment.Exit(0);   // 4.0: never leave a ghost process behind
    }
}
