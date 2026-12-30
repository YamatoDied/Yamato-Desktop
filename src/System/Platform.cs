using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>one monitor with its window</summary>
sealed class View
{
    public string Id = ""; public int X, Y, W, H, Hz = 60, WX, WY, WW, WH; public float Scale = 1; public bool Main;
    public nint Wnd, Dc;                                  // the window of the system
    public bool Covered;                                  // a window hides the whole monitor: nothing is drawn
    public Target Scene = new(); public Target[] Blur = { new(), new(), new(), new() }; public Canvas Canvas = new();
    public Target Hdr = new(true); public Target[] Glow = { new(true), new(true), new(true), new(true), new(true) };   // a native scene draws light brighter than white here, then the glow and the tone curve make Scene of it
    public string SceneKey = ""; public int Skip = 1; public float CutQ, CutMs; public double CutAt, CutHold = 60;   // App.Judge: every how many frames the scene comes; the last cut of its sharpness (from CutQ, when it took CutMs), when the next one may be tried
    public int SW, SH; public float Q = 1, Mx = .5f, My = .5f, GazeX = .5f, GazeY = .5f; public double Last, QAt, GazeAt; public int Frames; public bool SceneOk, Dirty = true; public int OwnGen = -1, FontGen = -1; public uint Query; public bool QueryOn; public float GpuMs;
    public Ui Ui; public volatile float[] Boxes = Array.Empty<float>(); public bool Slide; public float Dt = .016f; public double DrawAt;   // the widgets: places for the mouse, is something gliding
    public float LW => W / Scale; public float LH => H / Scale;
    public byte[] Lum; public int LumW, LumH; public double LumAt;   // how light the wallpaper is: the smallest blurred copy, read every 2 s (row 0 = the bottom)
    public uint[] Probe; public double ProbeAt; public string Seen = "", CoverBy = "";   // the report: our own pixels, then what the screen showed
    public void Free() { Scene.Free(); Hdr.Free(); foreach (Target t in Blur) t.Free(); foreach (Target t in Glow) t.Free(); GL.DropQuery(ref Query); QueryOn = false; SceneOk = false; }
    // a window over everything (the dock, the top bar, a menu of theirs): Mon = the monitor it stands on; Edge 1 top / 3 bottom = it keeps a band of Band real pixels free from maximized windows
    public bool Over, Shown = true; public View Mon; public string Kind = "";
    public volatile bool Full;   // a monitor: a program in front fills it completely (a game, a video): the dock and the bar step aside
}

enum Ev { Move, Down, Up, Right, Wheel, Leave, Key, Char, Middle, Click }   // Click: on the empty desktop, where nothing of ours stands; n = 1: not on an icon either, the button may be held

/// <summary>What the operating system does for the program. Windows: Win.cs. Linux: X11.cs and Wayland.cs</summary>
abstract class Platform
{
    public Action<View, Ev, float, float, int> Input = delegate { };   // logical pixels of the monitor; the number: wheel steps, key or letter
    public Action<string> Command = delegate { };                       // menu / tray / another copy of the program: "panel", "quit", "next" ...
    public Func<View, float, float, int> Hit = (v, x, y) => 0;          // 0 nothing, 1 a widget is there (called from the mouse thread: must be quick)
    public volatile bool Quit;
    public bool SafeMode;
    public string PaletteError = "", QuickPanelError = "", EditError = "";
    public string LayerError = "";                                      // why nothing can be shown behind the icons: "animations" (switched off in Windows), "none"; "" = it can

    public abstract bool Start(bool hidden);                            // hidden: only a graphics context, no window on the screen (tests)
    public abstract List<View> Monitors();
    public abstract void Open(View v);
    public abstract void Close(View v);
    public abstract void Current(View v);
    public abstract void Swap(View v);
    public virtual uint Fb(View v) => 0;                                // the framebuffer a monitor is drawn into (0 = its window)
    public abstract void Pump(double ms);                               // handles the messages, waits at most this long
    public virtual bool Check(List<View> views) => false;               // twice a second: which monitors are hidden, did Explorer rebuild the desktop; true = the monitors changed
    public virtual void Cursor(int kind) { }                            // 0 arrow, 1 hand, 2 move
    public abstract void OpenPanel(View v, string title);               // the settings: a normal window with the keyboard
    public virtual void Front(View v) { }
    public virtual string Clipboard() => null;
    public virtual bool SetClipboard(string s) => false;
    public virtual bool FrontMoved() => false;                          // since Keys(v) another window came to the front
    public virtual bool Pointer(out int x, out int y) { x = y = 0; return false; }
    public virtual bool Single(string cmd) => true;                     // false: the program already runs, it got the command
    public abstract string[] Fonts(out List<string> spare);             // light, regular, semibold, bold
    public virtual string[] MonoFonts() => null;                        // regular, bold; null = the usual font is used instead
    protected string TestDirectory { get; private set; }
    public void IsolateTests() => TestDirectory = System.IO.Directory.CreateTempSubdirectory("Yamato-preview-").FullName;
    public abstract string DataDir { get; }
    public abstract void OpenUrl(string s);
    public virtual bool Install(string setup) => false;                 // starts the downloaded installer; true = it runs, and the program has to close: its file cannot be replaced while it works
    public virtual void Notice(string title, string words, string command) { }   // a notice of the system itself, seen over the windows; a click on it gives the command
    public virtual bool Autostart { get => false; set { } }
    public virtual void RepairAutostart() { }                           // autostart is on, but its program was moved or deleted: this copy takes its place
    public virtual int[] DeskIcons => Array.Empty<int>();               // the icons of the desktop, real pixels of the screen: left, top, right, bottom of each
    public virtual int IconScans => 0;                                  // how many times they were read; 0 = nobody knows where they are
    public virtual bool OnBattery => false;
    public virtual string PickPicture() => null;
    public virtual string PickFolder() => null;   // a folder dialog (Windows); null = cancelled
    /* a YouTube video as the wallpaper: only where the system has a web view (Windows) */
    public virtual bool TubeOk => false;
    public virtual LiveFilm OpenTube(string id) => null;
    public virtual void BrowseTube(View near, bool en, string query) { }   // a window with youtube.com; the answer comes in TubePick or TubeBad
    /// <summary>a small window with the chat of an AI service (its own site, its own sign-in); without a web view it opens in the browser</summary>
    public virtual void Chat(bool en, Ai.Kind ai) => OpenUrl(ai.Url);
    readonly object tubeLock = new(); (string id, string title)? tubePick; string tubeBad;   // written by the web thread
    public (string id, string title)? TubePick { get { lock (tubeLock) { var p = tubePick; tubePick = null; return p; } } set { lock (tubeLock) tubePick = value; } }
    public string TubeBad { get { lock (tubeLock) { string s = tubeBad; tubeBad = null; return s; } } set { lock (tubeLock) tubeBad = value; } }
    public virtual void Dispose() { }
    public virtual string FolderPick(nint wnd, string title, string initial = "") => "";
    public virtual string Where(View v) => "";                          // for the report: where the window of the monitor hangs
    public virtual uint ScreenPixel(int x, int y) => 0xFFFFFFFF;        // what the screen really shows there (0xRRGGBB), 0xFFFFFFFF = cannot tell

    /* windows over everything (Shell.cs): only where the system can show a see-through window on top. false = the dock and the bar are not there */
    public virtual bool OpenOver(View v) => false;                      // v.Mon, Edge, Band, W, H (real pixels) are set; it finds its place itself
    public virtual void Place(View v) { }                               // the work area changed (or Band): the window takes its place again
    public virtual void Shape(View v, float[] r) { }                    // where the mouse belongs to the window: rectangles x, y, w, h in logical pixels; the rest goes through
    public virtual void Show(View v, bool on) { }
    public virtual void Watch(View v) { }                               // a click anywhere outside the windows over everything: Input(v, Leave, n = 2). null = nobody
    public virtual (int w, int h) ThumbSize(View v, nint src) => (0, 0); // a live picture of another window, drawn by the system into v
    public virtual void Thumbs(View v, List<(nint src, float x, float y, float w, float h)> l) { }
    public virtual TaskSys Tasks() => null;                             // the open windows, the programs, the sound ... (TaskSys.cs)
    public virtual (int x, int y, int w, int h) Work(View mon) => (mon.WX, mon.WY, mon.WW, mon.WH);
    public virtual bool FullFront() => false;                            // the window in front fills its whole monitor (a game, a film)
    public virtual void WinKey(View v) { }                              // the Windows key pressed alone: Input(v, Key, n = 100) instead of the Start menu and the Windows taskbar. null = the system has it
    public virtual void Keys(View v) { }                                // the keyboard goes to v (Char / Key) although it never takes the focus; null = nobody
    public virtual void SetHotkeys(bool winKey, bool altSpace, string palette, string quickPanel, string edit) { }
    public virtual bool CtrlHeld => false;
    public virtual bool LeftHeld => false;                              // the left button of the mouse is down right now
    public virtual bool TestHotkey(string spec) => true;
    public virtual bool Paused => false;
    public virtual bool NeedsReset => false;
    public virtual void AcknowledgeReset() { }
    public static string MonitorSig(List<View> views) =>
        string.Join("|", views.ConvertAll(v => $"{v.Id}:{v.X},{v.Y},{v.W}x{v.H}@{v.Hz}:m{(v.Main ? 1 : 0)}:s{v.Scale:0.###}:w{v.WX},{v.WY},{v.WW}x{v.WH}"));
}
