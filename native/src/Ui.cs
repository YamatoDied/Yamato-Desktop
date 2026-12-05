using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Buttons and other places that react to the mouse. A drawing function calls Button() where it draws one; the list is new with every drawing.</summary>
sealed class Ui
{
    public struct Zone { public float X, Y, W, H; public string Id; public Action Click; public Action<float, float> Drag; }
    public readonly List<Zone> Zones = new(); public string Hot = "", Down = ""; readonly Dictionary<string, float> hov = new(); public bool Moving; public readonly App App; Action<float, float> drag; float zx, zy, zw, zh;
    public Ui(App a) { App = a; }
    public void Begin() => Zones.Clear();
    /// <summary>a place for the mouse in the coordinates of the canvas. Returns how much it is lit (0..1, moves softly)</summary>
    public float Button(Canvas c, string id, float x, float y, float w, float h, Action click, Action<float, float> slide = null)
    {
        Zones.Add(new Zone { X = x + c.Dx, Y = y + c.Dy, W = w, H = h, Id = id, Click = click, Drag = slide });
        return hov.TryGetValue(id, out float f) ? f : 0;
    }
    public int At(float x, float y) { for (int i = Zones.Count - 1; i >= 0; i--) { Zone z = Zones[i]; if (x >= z.X && y >= z.Y && x < z.X + z.W && y < z.Y + z.H) return i; } return -1; }
    public bool Move(float x, float y)
    {
        if (drag != null) { drag(Math.Clamp((x - zx) / zw, 0, 1), Math.Clamp((y - zy) / zh, 0, 1)); return true; }
        int i = At(x, y); string id = i < 0 ? "" : Zones[i].Id; if (id == Hot) return false; Hot = id; Moving = true; return true;
    }
    public bool Press(float x, float y)
    {
        int i = At(x, y); if (i < 0) return false; Zone z = Zones[i]; Down = z.Id;
        if (z.Drag != null) { drag = z.Drag; zx = z.X; zy = z.Y; zw = z.W; zh = z.H; drag(Math.Clamp((x - zx) / zw, 0, 1), Math.Clamp((y - zy) / zh, 0, 1)); }
        Moving = true; return true;
    }
    public bool Release(float x, float y)
    {
        bool was = Down != ""; if (drag != null) { drag = null; Down = ""; Moving = true; return true; }
        int i = At(x, y); string d = Down; Down = ""; Moving = true; if (i >= 0 && Zones[i].Id == d) Zones[i].Click?.Invoke(); return was;
    }
    public void Leave() { if (Hot == "") return; Hot = ""; Moving = true; }
    public void Step(float dt)
    {
        if (!Moving) return; bool m = false;
        if (Hot != "" && !hov.ContainsKey(Hot)) hov[Hot] = 0;
        foreach (string k in new List<string>(hov.Keys)) { float to = k == Hot ? k == Down ? .55f : 1 : 0, v = hov[k] + (to - hov[k]) * MathF.Min(1, dt * 16); if (MathF.Abs(to - v) < .01f) v = to; else m = true; if (v == 0 && to == 0) hov.Remove(k); else hov[k] = v; }
        Moving = m;
    }
}

/// <summary>the icons: SVG paths in a 24 x 24 box</summary>
static class Ico
{
    public const string Play = "M8 5.5v13l10.5-6.5z", Pause = "M7 5h3.5v14H7zM13.5 5H17v14h-3.5z", Next = "M6 6v12l8.5-6zM15.5 6H18v12h-2.5z", Prev = "M18 6v12l-8.5-6zM6 6h2.5v12H6z", Close = "M6.4 5 12 10.6 17.6 5 19 6.4 13.4 12 19 17.6 17.6 19 12 13.4 6.4 19 5 17.6 10.6 12 5 6.4z";
    public const string Plus = "M11 5h2v6h6v2h-6v6h-2v-6H5v-2h6z", Check = "M9.5 16.2 5.3 12 3.9 13.4l5.6 5.6L20.1 8.4 18.7 7z", Reset = "M12 5V1L7 6l5 5V7a5 5 0 1 1-5 5H5a7 7 0 1 0 7-7z", Bolt = "M13 2 5 14h6l-1 8 9-13h-6z", Music = "M10 4v10.3A3.5 3.5 0 1 0 12 17.5V8h6V4z";
    public const string Phones = "M12 3a9 9 0 0 0-9 9v6a3 3 0 0 0 3 3h3v-8H5v-1a7 7 0 0 1 14 0v1h-4v8h3a3 3 0 0 0 3-3v-6a9 9 0 0 0-9-9z", Mouse = "M11 2.1A6 6 0 0 0 6 8v1h5zM13 2.1V9h5V8a6 6 0 0 0-5-5.9zM6 11v5a6 6 0 0 0 12 0v-5z", Laptop = "M5 5h14v10H5zM2 17h20v2H2z";
    public const string Phone = "M7 2h10a1.5 1.5 0 0 1 1.5 1.5v17A1.5 1.5 0 0 1 17 22H7a1.5 1.5 0 0 1-1.5-1.5v-17A1.5 1.5 0 0 1 7 2zM7.5 5v12.5h9V5z", Keys = "M3 6h18a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H3a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1z", Pad = "M7 6h10a6 6 0 0 1 5.6 8.2l-1 2.6a2.6 2.6 0 0 1-4.4.8L15.5 15h-7l-1.7 2.6a2.6 2.6 0 0 1-4.4-.8l-1-2.6A6 6 0 0 1 7 6z", Dot = "M12 7a5 5 0 1 1 0 10 5 5 0 0 1 0-10z";
    public const string Picture = "M4 4h16a1 1 0 0 1 1 1v14a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V5a1 1 0 0 1 1-1zM5 17h14l-4.5-6-3.5 4.5-2.5-3z", Grid = "M4 4h7v7H4zM13 4h7v7h-7zM4 13h7v7H4zM13 13h7v7h-7z", Drop = "M12 2.5s7 7.6 7 12a7 7 0 0 1-14 0c0-4.4 7-12 7-12z", Gear = "M10.3 2h3.4l.5 2.6 1.6.9 2.5-.9 1.7 3-2 1.7v1.8l2 1.7-1.7 3-2.5-.9-1.6.9-.5 2.6h-3.4l-.5-2.6-1.6-.9-2.5.9-1.7-3 2-1.7V9.3L4 7.6l1.7-3 2.5.9 1.6-.9zM12 7a3.2 3.2 0 1 0 0 6.4A3.2 3.2 0 0 0 12 7z";
    public const string Trash = "M9 3h6v2h5v2H4V5h5zM6 8h12l-1 13H7z", Screen = "M3 4h18v13H3zM9 19h6v2H9z", Pen = "M4 16.5V20h3.5L17.8 9.7l-3.5-3.5zM15.4 5.1l3.5 3.5 1.7-1.7a1.2 1.2 0 0 0 0-1.7l-1.8-1.8a1.2 1.2 0 0 0-1.7 0z";
    /// <summary>the icon of a device by its name</summary>
    public static string Of(string n)
    {
        n = n.ToLowerInvariant(); bool H(params string[] w) { foreach (string s in w) if (n.Contains(s)) return true; return false; }
        return H("buds", "head", "pods", "ear", "jbl", "sony wh", "навуш", "enco") ? Phones : H("mouse", "master", "миш", "mx ") ? Mouse : H("key", "клав") ? Keys : H("pad", "controller", "xbox", "dual", "joy") ? Pad : H("phone", "galaxy", "pixel", "redmi", "oppo", "телеф") ? Phone : Dot;
    }
}
