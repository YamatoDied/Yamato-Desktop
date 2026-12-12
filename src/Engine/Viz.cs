#nullable enable
using System;

namespace Yamato;

/// <summary>the sound spectrum on the screen (the "Spectrum at the bottom" of the web version, music.js): 16 smoothed bands from Music.Bars drawn as 16..160 bars.
/// Settings (Config Viz*): style, place (bottom / top / middle), colours, mirrored from the middle or left to right, count, height, sensitivity, opacity. It lies under the widgets and the dock.</summary>
static class Viz
{
    public static readonly string[] Ua = { "Нема", "Смужки", "Круглі", "LED", "Хвиля" }, En = { "Off", "Bars", "Round", "LED", "Wave" };
    public static readonly string[] PosUa = { "Знизу", "Зверху", "Посередині" }, PosEn = { "Bottom", "Top", "Middle" };
    public static readonly string[] ColUa = { "Як шпалери", "Свої два", "Веселка", "Білий" }, ColEn = { "Wallpaper", "My two", "Rainbow", "White" };
    static float Band(float t)   // t 0..1 over the 16 bands, smooth between them
    {
        float f = Math.Clamp(t, 0, 1) * 15, k = f - MathF.Floor(f); int i = (int)MathF.Floor(f), j = Math.Min(15, i + 1); k = k * k * (3 - 2 * k);
        return Music.Bars[i] + (Music.Bars[j] - Music.Bars[i]) * k;
    }
    static uint Hue(float h)
    {
        h = (h - MathF.Floor(h)) * 6; float x = 1 - MathF.Abs(h % 2 - 1); float r = 0, g = 0, b = 0;
        switch ((int)h) { case 0: r = 1; g = x; break; case 1: r = x; g = 1; break; case 2: g = 1; b = x; break; case 3: g = x; b = 1; break; case 4: r = x; b = 1; break; default: r = 1; b = x; break; }
        return 0xFF000000 | ((uint)(80 + r * 175) << 16) | ((uint)(80 + g * 175) << 8) | (uint)(80 + b * 175);
    }
    /// <summary>true while it draws something (the caller keeps the frames coming)</summary>
    public static bool Draw(View v, Canvas c, Config C, uint a, uint b)
    {
        if (C.VizStyle <= 0 || !Music.On) return false;
        float sum = 0; for (int i = 0; i < 16; i++) sum += Music.Bars[i]; if (sum < .05f) return false;
        if (C.VizCol == 1) { a = C.C1; b = C.C2; }
        float W = v.LW, H = v.LH, maxH = H * Math.Clamp(C.VizH, 8, 60) / 100f, gain = Math.Clamp(C.VizGain, 30, 250) / 100f, al = Math.Clamp(C.VizAlpha, 20, 100) / 100f; c.Dx = 0; c.Dy = 0;
        int n = Math.Clamp(C.VizCount, 16, 160); float slot = W / n;
        bool top = C.VizPos == 1, mid = C.VizPos == 2;
        float[] hs = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = C.VizMirror ? MathF.Abs(i + .5f - n / 2f) / (n / 2f) : (i + .5f) / n;
            hs[i] = Math.Clamp(MathF.Pow(Band(t), 1.15f) * gain, 0, 1);
        }
        if (C.VizStyle == 4)   // a smooth wave: a thin ribbon of short bars on a curve
        {
            for (int i = 0; i < n; i++)
            {
                float h = MathF.Max(3, hs[i] * maxH), x = i * slot; uint col = C.VizCol == 3 ? 0xFFFFFFFF : C.VizCol == 2 ? Hue((float)i / n) : Col.Mix(a, b, (float)i / (n - 1)), tc = Col.Mix(col, Col.White, .35f);
                if (top) c.Grad(x, 0, slot + .6f, h, 0, Col.A(col, .06f * al), Col.A(tc, .75f * al), 90);
                else if (mid) { c.Grad(x, H / 2 - h / 2, slot + .6f, h / 2, 0, Col.A(col, .06f * al), Col.A(tc, .75f * al), 90); c.Grad(x, H / 2, slot + .6f, h / 2, 0, Col.A(tc, .75f * al), Col.A(col, .06f * al), 90); }
                else c.Grad(x, H - h, slot + .6f, h, 0, Col.A(tc, .75f * al), Col.A(col, .06f * al), 90);
            }
            return true;
        }
        for (int i = 0; i < n; i++)
        {
            float x = i * slot, h = MathF.Max(3, hs[i] * maxH);
            uint col = C.VizCol == 3 ? 0xFFFFFFFF : C.VizCol == 2 ? Hue((float)i / n) : Col.Mix(a, b, (float)i / (n - 1)), tc = Col.Mix(col, Col.White, .35f);
            // y0 = the top of the bar; mid bars grow both ways from the centre line
            float y0 = top ? 0 : mid ? H / 2 - h / 2 : H - h;
            switch (C.VizStyle)
            {
                case 2: { float w = slot * .62f; c.Grad(x + (slot - w) / 2, y0 - (top || mid ? 0 : 6), w, h, w / 2, Col.A(top ? col : tc, .92f * al), Col.A(top ? tc : col, .6f * al), 90); break; }
                case 3:
                {
                    float seg = 7, gap = 3, w = slot * .7f; int cnt = (int)(h / (seg + gap)), full = Math.Max(1, (int)(maxH / (seg + gap)));
                    for (int k = 0; k < cnt; k++)
                    {
                        float f = (float)k / full, y = top ? k * (seg + gap) : mid ? H / 2 - h / 2 + k * (seg + gap) : H - (k + 1) * (seg + gap);
                        c.Rect(x + slot * .15f, y, w, seg, 1.5f, Col.A(Col.Mix(col, Col.White, f * .5f), .9f * al));
                    }
                    break;
                }
                default: c.Grad(x + slot * .15f, y0, slot * .7f, h, 2.5f, Col.A(top ? col : tc, .9f * al), Col.A(top ? tc : col, .55f * al), 90); break;
            }
        }
        return true;
    }
}
