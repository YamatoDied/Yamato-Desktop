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
    public int SW, SH; public float Q = 1, Mx = .5f, My = .5f; public double Last, QAt; public int Frames; public bool SceneOk, Dirty = true; public int OwnGen = -1; public uint Query; public bool QueryOn; public float GpuMs;
    public Ui Ui; public volatile float[] Boxes = Array.Empty<float>(); public bool Slide; public float Dt = .016f; public double DrawAt;   // the widgets: places for the mouse, is something gliding
    public float LW => W / Scale; public float LH => H / Scale;
    public uint[] Probe; public double ProbeAt; public string Seen = "", CoverBy = "";   // the report: our own pixels, then what the screen showed
    public void Free() { Scene.Free(); Hdr.Free(); foreach (Target t in Blur) t.Free(); foreach (Target t in Glow) t.Free(); SceneOk = false; }
}

enum Ev { Move, Down, Up, Right, Wheel, Leave, Key, Char }

/// <summary>What the operating system does for the program. Windows: Win.cs. Linux: X11.cs and Wayland.cs</summary>
abstract class Platform
{
    public Action<View, Ev, float, float, int> Input = delegate { };   // logical pixels of the monitor; the number: wheel steps, key or letter
    public Action<string> Command = delegate { };                       // menu / tray / another copy of the program: "panel", "quit", "next" ...
    public Func<View, float, float, int> Hit = (v, x, y) => 0;          // 0 nothing, 1 a widget is there (called from the mouse thread: must be quick)
    public volatile bool Quit;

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
    public virtual bool Pointer(out int x, out int y) { x = y = 0; return false; }
    public virtual bool Single(string cmd) => true;                     // false: the program already runs, it got the command
    public abstract string[] Fonts(out List<string> spare);             // light, regular, semibold, bold
    public abstract string DataDir { get; }
    public abstract void OpenUrl(string s);
    public virtual bool Autostart { get => false; set { } }
    public virtual bool OnBattery => false;
    public virtual string PickPicture() => null;
    public virtual void Dispose() { }
    public virtual void TakeOver(Config c) { }                          // the web version runs: it gives the desktop to this program
    public virtual bool GiveBack(Config c) => false;                    // back to the web version (true: it was started, this program quits)
    public virtual string Where(View v) => "";                          // for the report: where the window of the monitor hangs
    public virtual uint ScreenPixel(int x, int y) => 0xFFFFFFFF;        // what the screen really shows there (0xRRGGBB), 0xFFFFFFFF = cannot tell
}
