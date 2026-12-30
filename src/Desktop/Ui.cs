using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Buttons and other places that react to the mouse. A drawing function calls Button() where it draws one; the list is new with every drawing.</summary>
sealed class Ui
{
    public struct Zone { public float X, Y, W, H; public string Id; public Action Click; public Action<float, float> Drag; public Action<int> Adjust; }
    public readonly List<Zone> Zones = new(); public string Hot = "", Down = ""; readonly Dictionary<string, float> hov = new(); readonly List<string> stepKeys = new(); public bool Moving; public readonly App App; Action<float, float> drag; float zx, zy, zw, zh;
    public Ui(App a) { App = a; }
    public void Begin() => Zones.Clear();
    /// <summary>a place for the mouse in the coordinates of the canvas. Returns how much it is lit (0..1, moves softly)</summary>
    public float Button(Canvas c, string id, float x, float y, float w, float h, Action click, Action<float, float> slide = null, Action<int> adjust = null)
    {
        float x0 = x + c.Dx, y0 = y + c.Dy, x1 = x0 + w, y1 = y0 + h;
        if (c.HasClip) { x0 = MathF.Max(x0, c.ClipL); y0 = MathF.Max(y0, c.ClipT); x1 = MathF.Min(x1, c.ClipR); y1 = MathF.Min(y1, c.ClipB); }
        x0 *= c.U; y0 *= c.U; x1 *= c.U; y1 *= c.U;
        if (x1 > x0 && y1 > y0) Zones.Add(new Zone { X = x0, Y = y0, W = x1 - x0, H = y1 - y0, Id = id, Click = click, Drag = slide, Adjust = adjust });
        return hov.TryGetValue(id, out float f) ? f : 0;
    }
    public int At(float x, float y) { for (int i = Zones.Count - 1; i >= 0; i--) { Zone z = Zones[i]; if (x >= z.X && y >= z.Y && x < z.X + z.W && y < z.Y + z.H) return i; } return -1; }
    public bool Move(float x, float y)
    {
        if (drag != null) { drag(zw > 0 ? Math.Clamp((x - zx) / zw, 0, 1) : 0, zh > 0 ? Math.Clamp((y - zy) / zh, 0, 1) : 0); return true; }
        int i = At(x, y); string id = i < 0 ? "" : Zones[i].Id; if (id == Hot) return false; Hot = id; Moving = true; return true;
    }
    public bool Press(float x, float y)
    {
        int i = At(x, y); if (i < 0) return false; Zone z = Zones[i]; Down = z.Id;
        if (z.Drag != null) { drag = z.Drag; zx = z.X; zy = z.Y; zw = z.W; zh = z.H; drag(zw > 0 ? Math.Clamp((x - zx) / zw, 0, 1) : 0, zh > 0 ? Math.Clamp((y - zy) / zh, 0, 1) : 0); }
        Moving = true; return true;
    }
    public bool Release(float x, float y)
    {
        bool was = Down != ""; if (drag != null) { drag = null; Down = ""; Moving = true; return true; }
        int i = At(x, y); string d = Down; Down = ""; Moving = true; if (i >= 0 && Zones[i].Id == d) Zones[i].Click?.Invoke(); return was;
    }
    /// <summary>how much a place is lit now (0..1), without registering it</summary>
    public float Lit(string id) => hov.TryGetValue(id, out float f) ? f : 0;
    public bool IsPressed(string id) => Down == id && Hot == id;
    public void Leave() { if (Hot == "") return; Hot = ""; Moving = true; }
    public void Step(float dt)
    {
        if (!Moving) return; bool m = false, rm = App.C.ReducedMotion;
        if (Hot != "" && !hov.ContainsKey(Hot)) hov[Hot] = 0;
        stepKeys.Clear(); stepKeys.AddRange(hov.Keys);
        foreach (string k in stepKeys) { float to = k == Hot ? k == Down ? .55f : 1 : 0, v = rm ? to : hov[k] + (to - hov[k]) * MathF.Min(1, dt * 18); if (MathF.Abs(to - v) < .01f) v = to; else m = true; if (v == 0 && to == 0) hov.Remove(k); else hov[k] = v; }
        Moving = m;
    }
}

/// <summary>the icons: SVG paths in a 24 x 24 box</summary>
static class Ico
{
    public const string Play = "M8 5.5v13l10.5-6.5z", Pause = "M7 5h3.5v14H7zM13.5 5H17v14h-3.5z", Next = "M6 6v12l8.5-6zM15.5 6H18v12h-2.5z", Prev = "M18 6v12l-8.5-6zM6 6h2.5v12H6z", Close = "M6.4 5 12 10.6 17.6 5 19 6.4 13.4 12 19 17.6 17.6 19 12 13.4 6.4 19 5 17.6 10.6 12 5 6.4z";
    public const string Plus = "M11 5h2v6h6v2h-6v6h-2v-6H5v-2h6z", Minus = "M5 11h14v2H5z", Chat = "M5 4h14a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2h-7l-5 4v-4H5a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2z", Check = "M9.5 16.2 5.3 12 3.9 13.4l5.6 5.6L20.1 8.4 18.7 7z", Reset = "M12 5V1L7 6l5 5V7a5 5 0 1 1-5 5H5a7 7 0 1 0 7-7z", Bolt = "M13 2 5 14h6l-1 8 9-13h-6z", Music = "M10 4v10.3A3.5 3.5 0 1 0 12 17.5V8h6V4z";
    public const string Code = "M9 5.5 2.5 12 9 18.5l1.6-1.6L5.700 12l4.900-4.900zM15 5.500l-1.600 1.600L18.300 12l-4.900 4.900 1.600 1.600L21.500 12z", Phones = "M12 3a9 9 0 0 0-9 9v6a3 3 0 0 0 3 3h3v-8H5v-1a7 7 0 0 1 14 0v1h-4v8h3a3 3 0 0 0 3-3v-6a9 9 0 0 0-9-9z", Mouse = "M11 2.1A6 6 0 0 0 6 8v1h5zM13 2.1V9h5V8a6 6 0 0 0-5-5.9zM6 11v5a6 6 0 0 0 12 0v-5z", Laptop = "M5 5h14v10H5zM2 17h20v2H2z";
    public const string Phone = "M7 2h10a1.5 1.5 0 0 1 1.5 1.5v17A1.5 1.5 0 0 1 17 22H7a1.5 1.5 0 0 1-1.5-1.5v-17A1.5 1.5 0 0 1 7 2zM7.5 5v12.5h9V5z", Keys = "M3 6h18a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H3a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1z", Pad = "M7 6h10a6 6 0 0 1 5.6 8.2l-1 2.6a2.6 2.6 0 0 1-4.4.8L15.5 15h-7l-1.7 2.6a2.6 2.6 0 0 1-4.4-.8l-1-2.6A6 6 0 0 1 7 6z", Dot = "M12 7a5 5 0 1 1 0 10 5 5 0 0 1 0-10z";
    public const string Picture = "M4 4h16a1 1 0 0 1 1 1v14a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V5a1 1 0 0 1 1-1zM5 17h14l-4.5-6-3.5 4.5-2.5-3z", Grid = "M4 4h7v7H4zM13 4h7v7h-7zM4 13h7v7H4zM13 13h7v7h-7z", Drop = "M12 2.5s7 7.6 7 12a7 7 0 0 1-14 0c0-4.4 7-12 7-12z", Gear = "M10.3 2h3.4l.5 2.6 1.6.9 2.5-.9 1.7 3-2 1.7v1.8l2 1.7-1.7 3-2.5-.9-1.6.9-.5 2.6h-3.4l-.5-2.6-1.6-.9-2.5.9-1.7-3 2-1.7V9.3L4 7.6l1.7-3 2.5.9 1.6-.9zM12 7a3.2 3.2 0 1 0 0 6.4A3.2 3.2 0 0 0 12 7z";
    public const string Trash = "M9 3h6v2h5v2H4V5h5zM6 8h12l-1 13H7z", Screen = "M3 4h18v13H3zM9 19h6v2H9z", Pen = "M4 16.5V20h3.5L17.8 9.7l-3.5-3.5zM15.4 5.1l3.5 3.5 1.7-1.7a1.2 1.2 0 0 0 0-1.7l-1.8-1.8a1.2 1.2 0 0 0-1.7 0z", Home = "M10 20v-6h4v6h5v-8h3L12 3 2 12h3v8z";
    public const string Wifi = "M12 20.5 1.6 9.2a15 15 0 0 1 20.8 0z", Lan = "M10 3h4v4h-1v3h6v4h1v4h-4v-4h1v-2H7v2h1v4H4v-4h1v-4h6V7h-1z", NoNet = "M12 20.5 1.6 9.2a15 15 0 0 1 20.8 0zM12 17.6l7.9-8.5a12.8 12.8 0 0 0-15.8 0z";
    public const string Vol = "M4 9h4l5-4v14l-5-4H4zM16 8.5a5 5 0 0 1 0 7l-1.4-1.4a3 3 0 0 0 0-4.2zM18.6 5.9a8.7 8.7 0 0 1 0 12.2l-1.4-1.4a6.7 6.7 0 0 0 0-9.4z", Mute = "M4 9h4l5-4v14l-5-4H4zM15.5 9.4l1.1-1.1 2.1 2.1 2.1-2.1 1.1 1.1-2.1 2.1 2.1 2.1-1.1 1.1-2.1-2.1-2.1 2.1-1.1-1.1 2.1-2.1z";
    public const string Bell = "M12 3a6 6 0 0 1 6 6v4.5l1.8 2.7V17H4.2v-.8L6 13.5V9a6 6 0 0 1 6-6zM10 18.5h4a2 2 0 0 1-4 0z", Eye = "M12 5c5 0 9 4.5 10 7-1 2.5-5 7-10 7S3 14.5 2 12c1-2.5 5-7 10-7zM12 8.5a3.5 3.5 0 1 0 0 7 3.5 3.5 0 0 0 0-7z";
    public const string Layers = "M12 3 22 8.5 12 14 2 8.5zM4.6 11.9 12 16l7.4-4.1 2.6 1.4L12 18.8 2 13.3z", User = "M12 3.5a4.2 4.2 0 1 1 0 8.4 4.2 4.2 0 0 1 0-8.4zM4 20.5c0-3.6 3.6-6.5 8-6.5s8 2.9 8 6.5z";
    public const string Cal = "M7 2h2v2h6V2h2v2h3v17H4V4h3zM6 9v10h12V9z", Clock = "M12 2A10 10 0 1 1 12 22A10 10 0 0 1 12 2zM12 4A8 8 0 1 0 12 20A8 8 0 0 0 12 4zM11 6h2v5.6l3.7 2.2-1 1.7L11 12.7z", Undo = "M9 4 3 9.5 9 15v-4h5a4 4 0 0 1 0 8h-3v2h3a6 6 0 0 0 0-12H9z";
    public const string Size = "M14 3h7v7h-2V6.4l-5.3 5.3-1.4-1.4L17.6 5H14zM10 21H3v-7h2v3.6l5.3-5.3 1.4 1.4L6.4 19H10z";
    public const string Out ="M4 4h9v2H6v12h7v2H4zM15 7.5 20 12l-5 4.5V13H9v-2h6z";
    public const string File ="M6 2h8l5 5v15H6zM13 3.5V8h4.5z", Folder = "M3 5h6.5l2 2H21v12H3z", Sum = "M5 4h14v3.2h-9l5 4.8-5 4.8h9V20H5v-2.6L10.6 12 5 6.6z";
    public const string Search = "M10 3a7 7 0 0 1 5.6 11.2l5 5-1.4 1.4-5-5A7 7 0 1 1 10 3zM10 5a5 5 0 1 0 0 10 5 5 0 0 0 0-10z", Win ="M3 3h8.5v8.5H3zM12.5 3H21v8.5h-8.5zM3 12.5h8.5V21H3zM12.5 12.5H21V21h-8.5z";
    public const string Up = "M6 15l6-6 6 6-1.6 1.6L12 12.2l-4.4 4.4z", Down = "M6 9l6 6 6-6-1.6-1.6L12 11.8 7.6 7.4z", Bt = "M11 3h2v18h-2zM13 3l5.2 5.2-1.4 1.4L13 5.8zM13 12l-1-1 6.2-5.8 1.4 1.4zM13 12l1 1-6.4 6L6.2 17.6zM13 21l5.2-5.2-1.4-1.4L13 18.2z";   // the hidden icons ("^"), Bluetooth
    public const string Sliders ="M3 6h9v2H3zM16 6h5v2h-5zM12 4h4v6h-4zM3 16h4v2H3zM11 16h10v2H11zM7 14h4v6H7z";   // the control centre (two sliders)
    public const string Back ="M9 5h11a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H9l-6-7zM11.4 8.6 10 10l2 2-2 2 1.4 1.4 2-2 2 2 1.4-1.4-2-2 2-2-1.4-1.4-2 2z";
    public const string Battery ="M3 7h15a1 1 0 0 1 1 1v8a1 1 0 0 1-1 1H3a1 1 0 0 1-1-1V8a1 1 0 0 1 1-1zM4 9v6h13V9zM20 10h1.5v4H20z", Chart = "M4 20v-8h3.5v8zM10.25 20V4h3.5v16zM16.5 20v-5.5H20V20z", Dock = "M3 15h18v5H3zM5 9h3.5v4.5H5zM10.25 9h3.5v4.5h-3.5zM15.5 9H19v4.5h-3.5z";
    public const string Lock = "M6 10H18V21H6ZM8 10V7C8 4.8 9.8 3 12 3C14.2 3 16 4.8 16 7V10H14V7C14 5.9 13.1 5 12 5C10.9 5 10 5.9 10 7V10Z", Warn = "M12 3L2 20H22ZM11 9.5H13V14.5H11ZM11 16H13V18H11Z";
    public const string Grip = "M8 4.500h3v3H8zM13 4.500h3v3h-3zM8 10.500h3v3H8zM13 10.500h3v3h-3zM8 16.500h3v3H8zM13 16.500h3v3h-3z", Star = "M12 2.600 14.900 8.600 21.500 9.500 16.700 14.100 17.900 20.700 12 17.500 6.100 20.700 7.300 14.100 2.500 9.500 9.100 8.600z", Load = "M11 3h2v8.800l3.300-3.300 1.400 1.400L12 15.600 6.300 9.900l1.400-1.400 3.300 3.300zM4 18h16v2.500H4z", Left = "M15 6 9 12l6 6 1.600-1.600L12.200 12l4.400-4.400z", Right = "M9 6l6 6-6 6-1.600-1.600L11.800 12 7.400 7.600z";   // a row that can be dragged, an important task, a new version to download, the months of a calendar
    /// <summary>the icon of a device by its name</summary>
    public static string Of(string n)
    {
        n = n.ToLowerInvariant(); bool H(params string[] w) { foreach (string s in w) if (n.Contains(s)) return true; return false; }
        return H("buds", "head", "pods", "ear", "jbl", "sony wh", "навуш", "enco") ? Phones : H("mouse", "master", "миш", "mx ") ? Mouse : H("key", "клав") ? Keys : H("pad", "controller", "xbox", "dual", "joy") ? Pad : H("phone", "galaxy", "pixel", "redmi", "oppo", "телеф") ? Phone : Dot;
    }
}
