#nullable enable
using System;

namespace Yamato;

/// <summary>The styles of the widgets (Config.Style) and, chosen apart, of the menus and windows (Config.Skin): 0 Yamato Graphite (default), 4 Code (a terminal: black, letters of one width), 5 Glass (clear, like the glass of iOS 26).
/// 1 iOS (frosted), 2 Pixel (tonal) and 3 Nothing (dot-matrix) are from before 2.1: only the --desk pictures draw them.</summary>
static class Look
{
    public static readonly string[] Ua = { "Yamato Graphite", "iOS", "Pixel", "Nothing", "Код", "Скло" }, En = { "Yamato Graphite", "iOS", "Pixel", "Nothing", "Code", "Glass" };
    public const int Code = 4, Glass = 5;
    /// <summary>the styles that can be chosen, in the order of the settings</summary>
    public static readonly int[] Pick = { 0, Glass, Code };
    public static bool Own(int s) => Array.IndexOf(Pick, s) >= 0;
    public static string Title(int s, bool en) => s == 0 ? en ? "Graphite" : "Графіт" : en ? En[s] : Ua[s];
    public const uint Red = 0xFFD71921;
    /// <summary>the corner radius against the size of a block</summary>
    public static float Round(int s) => s switch { 1 => .2f, 2 => .25f, 3 => .17f, Code => .07f, Glass => .19f, _ => .116f };
    /// <summary>the two colours the widgets draw with</summary>
    public static (uint a, uint b) Ink(int s, uint a, uint b) => s switch
    {
        1 => (Col.Mix(a, Col.White, .18f), Col.Mix(b, Col.White, .18f)),
        2 => (Col.Mix(a, Col.White, .45f), Col.Mix(b, Col.White, .55f)),
        3 => (Red, 0xFFF0F0F0),
        Code => (Theme.AdaptiveAccent(a, 0xFF050607), Theme.AdaptiveAccent(b, 0xFF050607)),
        Glass => (Col.Mix(a, Col.White, .42f), Col.Mix(b, Col.White, .5f)),
        _ => (Theme.AdaptiveAccent(a, Theme.BgSurfaceWidget), Theme.AdaptiveAccent(b, Theme.BgSurfaceWidget)),
    };
    /// <summary>how dark the shadow under the letters of a widget is (Canvas.Shade): only clear glass needs one</summary>
    public static float Shade(int s) => s == Glass ? .5f : 0;
    /// <summary>the card under a widget, at 0, 0 (Canvas.Dx / Dy say where)</summary>
    public static void Card(Canvas c, int s, float w, float h, float r, float hov, bool drag, uint a, uint b, bool glow, bool liteGlass = false)
    {
        switch (s)
        {
            case 1:   // iOS: frosted glass without colour, a hairline edge
                c.Shadow(0, 10, w, h, r, drag ? 36 : 26, drag ? 0x60000000u : 0x34000000u);
                if (liteGlass) c.Grad(0, 0, w, h, r, Col.A(0xFF1A202Cu, .78f + hov * .06f), Col.A(0xFF141822u, .74f + hov * .06f), 90);
                else c.Glass(0, 0, w, h, r, Col.A(Col.White, .08f + hov * .05f), Col.A(Col.White, .05f + hov * .05f), .44f - hov * .05f);
                c.Line(0, 0, w, h, r, 1, 0x22FFFFFF); break;
            case 2:   // Pixel (Material You): an even tonal surface made of the accent
                c.Shadow(0, 6, w, h, r, drag ? 30 : 18, drag ? 0x58000000u : 0x2C000000u);
                if (!liteGlass) c.Glass(0, 0, w, h, r, Col.A(a, .3f), Col.A(b, .22f), .5f);
                c.Rect(0, 0, w, h, r, Col.A(Col.Mix(a, 0xFF15171F, .8f), (liteGlass ? .92f : .87f) - hov * .07f)); break;
            case 3:   // Nothing: black with a thin grey edge
                c.Shadow(0, 8, w, h, r, drag ? 30 : 20, drag ? 0x70000000u : 0x4C000000u);
                c.Rect(0, 0, w, h, r, Col.A(0xFF0A0A0B, .94f)); c.Line(0, 0, w, h, r, 1, Col.A(Col.White, .13f + hov * .12f)); break;
            case Code: Theme.SurfaceCode(c, 0, 0, w, h, r, hov, drag); break;
            case Glass: Theme.SurfaceGlass(c, 0, 0, w, h, r, hov, drag, liteGlass, c.Soft); break;
            default:
                Theme.SurfaceL1(c, 0, 0, w, h, r, hov, drag, a, b, glow, liteGlass); break;
        }
    }

    /* ------------------------------------------------ the dot-matrix numbers of the Nothing style: 5 x 7 dots ------------------------------------------------ */
    static readonly string[] digits =
    {
        "01110100011001110101110011000101110", "00100011000010000100001000010001110", "01110100010000100010001000100011111", "11111000100010000010000011000101110", "00010001100101010010111110001000010",
        "11111100001111000001000011000101110", "00110010001000011110100011000101110", "11111000010001000100010000100001000", "01110100011000101110100011000101110", "01110100011000101111000010001001100",
    };
    /// <summary>is the dot x (0..4), y (0..6) of a digit lit</summary>
    public static bool Lit(char ch, int x, int y) => ch is >= '0' and <= '9' && digits[ch - '0'][y * 5 + x] == '1';
    static int Cols(char ch) => ch == ':' || ch == '.' ? 1 : ch == ' ' ? 2 : 5;
    /// <summary>the width of a number drawn with dots h tall</summary>
    public static float DotsW(string s, float h) { float k = h / 7; int n = 0; foreach (char ch in s) n += Cols(ch) + 1; return Math.Max(0, n - 1) * k; }
    /// <summary>digits, ':' and '.' as round dots; y = the top, align 0 left / 1 centre / 2 right</summary>
    public static void Dots(Canvas c, string s, float x, float y, float h, uint col, int align = 0, uint off = 0)
    {
        float k = h / 7, r = k * .43f; if (align > 0) x -= DotsW(s, h) * (align == 1 ? .5f : 1);
        foreach (char ch in s)
        {
            int cols = Cols(ch);
            if (ch is >= '0' and <= '9') { string m = digits[ch - '0']; for (int j = 0; j < 7; j++) for (int i = 0; i < 5; i++) { bool on = m[j * 5 + i] == '1'; if (on || off != 0) c.Dot(x + (i + .5f) * k, y + (j + .5f) * k, r, on ? col : off); } }
            else if (ch == ':') { c.Dot(x + k * .5f, y + 2.5f * k, r, col); c.Dot(x + k * .5f, y + 4.5f * k, r, col); }
            else if (ch == '.') c.Dot(x + k * .5f, y + 6.5f * k, r, col);
            x += (cols + 1) * k;
        }
    }
}
