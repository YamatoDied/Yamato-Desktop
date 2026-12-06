using System;

namespace Yamato;

/// <summary>the spectrum along the bottom edge of the screen (the "Spectrum at the bottom" of the web version, music.js): 16 smoothed bands from Music.Bars,
/// mirrored from the centre (bass in the middle, the highs at the corners), in the colours of the wallpaper. Styles: 1 bars, 2 round, 3 LED, 4 wave. It lies under the widgets and the dock.</summary>
static class Viz
{
    public static readonly string[] Ua = { "Вимкнено", "Стовпчики", "Закруглені", "LED", "Хвиля" }, En = { "Off", "Bars", "Round", "LED", "Wave" };
    static float Band(float t)   // t 0..1 over the 16 bands, smooth between them
    {
        float f = Math.Clamp(t, 0, 1) * 15, k = f - MathF.Floor(f); int i = (int)MathF.Floor(f), j = Math.Min(15, i + 1); k = k * k * (3 - 2 * k);
        return Music.Bars[i] + (Music.Bars[j] - Music.Bars[i]) * k;
    }
    /// <summary>true while it draws something (the caller keeps the frames coming)</summary>
    public static bool Draw(View v, Canvas c, Config C, uint a, uint b)
    {
        if (C.VizStyle <= 0 || !Music.On) return false;
        float sum = 0; for (int i = 0; i < 16; i++) sum += Music.Bars[i]; if (sum < .05f) return false;
        float W = v.LW, H = v.LH, maxH = H * Math.Clamp(C.VizH, 8, 60) / 100f; c.Dx = 0; c.Dy = 0;
        int n = C.VizStyle == 2 ? 40 : C.VizStyle == 4 ? 96 : 64; float slot = W / n;
        for (int i = 0; i < n; i++)
        {
            float t = MathF.Abs(i + .5f - n / 2f) / (n / 2f), x = i * slot, v1 = MathF.Pow(Band(t), 1.15f), h = MathF.Max(3, v1 * maxH);
            uint col = Col.Mix(a, b, (float)i / (n - 1)), top = Col.Mix(col, Col.White, .35f);
            switch (C.VizStyle)
            {
                case 1: c.Grad(x + slot * .15f, H - h, slot * .7f, h, 2.5f, Col.A(top, .9f), Col.A(col, .55f), 90); break;
                case 2: { float w = slot * .62f; c.Grad(x + (slot - w) / 2, H - h - 6, w, h, w / 2, Col.A(top, .92f), Col.A(col, .6f), 90); break; }
                case 3:
                {
                    float seg = 7, gap = 3, w = slot * .7f; int cnt = (int)(h / (seg + gap));
                    for (int k = 0; k < cnt; k++) { float f = (float)k / Math.Max(1, (int)(maxH / (seg + gap))); c.Rect(x + slot * .15f, H - (k + 1) * (seg + gap), w, seg, 1.5f, Col.A(Col.Mix(col, Col.White, f * .5f), .9f)); }
                    break;
                }
                default: c.Grad(x, H - h, slot + .6f, h, 0, Col.A(top, .75f), Col.A(col, .06f), 90); break;
            }
        }
        return true;
    }
}
