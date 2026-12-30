using System;
using System.Collections.Generic;
using System.Globalization;

namespace Yamato;

sealed partial class Clock : Widget
{
    public Clock() { Key = "clock"; Ua = "Годинник"; En = "Clock"; Card = false; Sizes = new[] { (2, 1), (3, 2), (4, 2), (5, 3) }; }   // every step is visibly bigger. A wider clock of the same height is not (the digits fill the height), so 3x1 and 4x1 are only read from old settings
    public override bool Live(Config c, Data d, int s) => c.Sec || s == 0 || c.ClockLook == 19 && !c.ReducedMotion;   // the signs of the digits change by themselves
    /// <summary>the size is worked out from the widest time of this shape ("12:34" -> "00:00"), so it does not grow and shrink with the time</summary>
    static string Wide(string s) => new string(Array.ConvertAll(s.ToCharArray(), ch => char.IsDigit(ch) ? '0' : ch));
    /* ------------------------------------------------ the designs of the big clock (Config.ClockLook; 0 = as the widget style). Only append: the number is saved ------------------------------------------------ */
    public static readonly string[] LookUa = { "Горизонт", "Рідке скло", "Тонкий", "Стовпчиком", "Перекидний", "Неон", "Табло", "Крапки", "Збоку", "Словами", "Орбіта", "Меридіан", "Редакція", "Вокзал", "Панорама", "Вежа", "Дует", "Дихання", "Термінал", "Символи" };
    public static readonly string[] LookEn = { "Horizon", "Liquid glass", "Thin", "Stacked", "Flip", "Neon", "LCD", "Dots", "Side", "In words", "Orbit", "Meridian", "Editorial", "Station", "Panorama", "Tower", "Duet", "Breath", "Terminal", "Characters" };
    /// <summary>the order in the settings: the best looking first</summary>
    public static readonly int[] LookOrder = { 1, 11, 14, 19, 18, 5, 10, 13, 12, 17, 15, 16, 0, 2, 3, 8, 4, 7, 6, 9 };
    public static int Force = -1;   // the settings draw every design in a small preview
    /// <summary>the time to draw instead of now, and the times and dates that take the most room (Desk.Ink)</summary>
    public static DateTime? At; public static readonly DateTime[] Widest = { new(2026, 11, 30, 20, 58, 58), new(2026, 9, 30, 12, 38, 38), new(2026, 9, 28, 10, 48, 48) };
    /// <summary>the biggest size at which s fits w x h (cap height)</summary>
    static float Fit(Canvas c, string s, int weight, float w, float h, float track = 0) { float w1 = c.MeasureT(Wide(s), 100, weight, track * 100) / 100; return MathF.Min(w / MathF.Max(.01f, w1), h / MathF.Max(.3f, c.Font.Face(weight).CapH)); }
    /// <summary>the size of a date that has to go into the width w: a little smaller where the widget is narrow, never cut</summary>
    static float Whole(Canvas c, string s, float size, int weight, float w, float track = 0) { float need = c.Measure(s, size, weight, track); return need > w ? size * w / need * .985f : size; }
    public override void Draw(in Draw d)
    {
        DateTime t = At ?? DateTime.Now; Config cf = d.App.C; string s = Time(cf, t); if (cf.Sec) s += t.Second.ToString(":00"); string date = DateText(cf.En, t) + (cf.H12 ? (t.Hour < 12 ? "  AM" : "  PM") : ""); Canvas c = d.C; float x = d.W / 2;
        int look = Force >= 0 ? Force : cf.ClockLook; if (look >= 10 && look < LookUa.Length) { Studio(d, look, t, s, date); return; }
        if (look > 0 && look < LookUa.Length) { Designs(d, look, t, s, date); return; }
        if (d.Style == 0) { Horizon(d, t, s, date); return; }   // 2.1: the default clock is the frameless Horizon anchor
        uint fg = d.Light ? Theme.InkLightBg : 0xFAFFFFFFu, sh = d.Light ? 0x40FFFFFFu : 0x38000000u;
        switch (d.Style)
        {
            case 1:   // iOS lock screen: the date above, a heavy white time
            {
                float w1 = c.MeasureT(Wide(s), 100, 3, -3) / 100, size = MathF.Min(d.W * .94f / w1, d.H * (d.Bh == 1 ? .84f : .7f)), cap = size * c.Font.Face(3).CapH, ds = MathF.Max(13, MathF.Min(size * .16f, 28)), y = (d.H + cap + ds * 1.5f) / 2, dy = y - cap - ds;
                c.Text(date, x, dy + 1.5f, ds, 0x48000000, 2, 1, d.W); c.Text(date, x, dy, ds, 0xEEFFFFFF, 2, 1, d.W);
                c.TextT(s, x, y + 3, size, 0x30000000, 3, 1, -size * .03f); c.TextT(s, x, y, size, 0xF4FFFFFF, 3, 1, -size * .03f); return;
            }
            case 2:   // Pixel: hours in the light accent, minutes white; two lines when the widget is tall
            {
                int col = s.IndexOf(':'); string hh = s.Substring(0, col), mm = s.Substring(col + 1); uint ha = Col.Mix(d.A, Col.White, .15f);
                if (d.Bh > 1)
                {
                    float w1 = c.MeasureT("00", 100, 2) / 100, size = MathF.Min(d.W * .9f / w1, d.H * .43f), cap = size * c.Font.Face(2).CapH, gap = size * .12f, y1 = (d.H - cap * 2 - gap) / 2 + cap - 6;
                    c.TextT(hh, x, y1, size, ha, 2, 1); c.TextT(mm, x, y1 + cap + gap, size, 0xF4FFFFFF, 2, 1); c.Text(date, x, y1 + cap * 2 + gap + MathF.Max(18, size * .2f), MathF.Max(13, size * .12f), 0xD8FFFFFF, 1, 1, d.W); return;
                }
                float w2 = c.MeasureT(Wide(s), 100, 2) / 100, sz = MathF.Min(d.W * .92f / w2, d.H * .7f), cp = sz * c.Font.Face(2).CapH, ds = MathF.Max(13, MathF.Min(sz * .17f, 26)), yy = (d.H + cp - ds * 1.6f) / 2, x0 = x - c.MeasureT(s, sz, 2) / 2;
                c.TextT(hh, x0, yy, sz, ha, 2); c.TextT(":" + mm, x0 + c.MeasureT(hh, sz, 2), yy, sz, 0xF4FFFFFF, 2); c.Text(date, x, yy + ds * 1.7f, ds, 0xD8FFFFFF, 1, 1, d.W); return;
            }
            case 3:   // Nothing: dot-matrix time, the date in spaced capitals after a red dot
            {
                float h = MathF.Min(d.H * (d.Bh == 1 ? .6f : .5f), d.W * .92f / MathF.Max(1, Look.DotsW(s, 1))), ds = MathF.Max(12, MathF.Min(h * .2f, 24)), top = (d.H - h - ds * 2.2f) / 2;
                Look.Dots(c, s, x, top, h, 0xF4FFFFFF, 1); string dt = date.ToUpperInvariant();
                float tw = c.Measure(dt, ds, 1, ds * .14f), bx = x - tw / 2 + ds * .5f, by = top + h + ds * 2f; c.Dot(bx - ds * .9f, by - ds * .36f, ds * .22f, Look.Red); c.Text(dt, bx, by, ds, 0xD8FFFFFF, 1, 0, 0, ds * .14f); return;
            }
        }
        {
            float w1 = c.MeasureT(Wide(s), 100, 2) / 100, size = MathF.Min(d.W * .96f / w1, d.H * (d.Bh == 1 ? .86f : .72f)), cap = size * c.Font.Face(2).CapH, ds = MathF.Max(13, MathF.Min(size * .17f, 30)), y = (d.H + cap + ds * 1.4f) / 2;
            float dy = y - cap - ds * .9f;
            c.Text(date, x, dy + 1.5f, ds, d.Light ? 0x40FFFFFFu : 0x50000000u, 2, 1, d.W); c.Text(date, x, dy, ds, Col.A(fg, .93f), 2, 1, d.W);
            c.TextT(s, x, y + 3, size, sh, 2, 1, -size * .02f); c.TextT(s, x, y, size, fg, 2, 1, -size * .02f, d.Light ? Col.Mix(d.A, 0xFF101114, .55f) : Col.A(Col.Mix(d.A, Col.White, .55f), .92f));
        }
    }

    /// <summary>Yamato Horizon L0 clock: a light time on the left edge, a datum line with a 3 px accent tick under it, the date below in Segoe and the numeric date in the mono voice.
    /// No card: the shadow keeps it readable over any scene.</summary>
    void Horizon(in Draw d, DateTime t, string s, string date)
    {
        Canvas c = d.C; float W = d.W, H = d.H; bool lt = d.Light;
        uint fg = lt ? Theme.InkLightBg : 0xFAFFFFFFu, soft = Col.A(fg, .86f), muted = Col.A(fg, .58f), sh = lt ? 0x40FFFFFFu : 0x44000000u;
        float ds = Math.Clamp(H * .125f, 12f, MathF.Max(22f, H * .055f)), pad = 2f;
        float dateY = H - 3f, lineY = dateY - ds * 1.45f, base_ = lineY - ds * .8f;
        float size = Fit(c, s, 0, W - pad * 2, MathF.Max(10, base_ - 2), -.02f), tw = c.MeasureT(s, size, 0, -size * .02f);
        float lw = Math.Clamp(tw, W * .3f, W - pad * 2);
        c.TextT(s, pad, base_ + 3, size, sh, 0, 0, -size * .02f);
        c.TextT(s, pad, base_, size, fg, 0, 0, -size * .02f);
        c.Rect(pad, lineY, lw, 1, 0, Col.A(fg, .24f));
        c.Rect(pad, lineY - 1, 3f * 14, Theme.DatumTick, 1.5f, lt ? Col.Mix(d.A, 0xFF101114, .35f) : Theme.AccentCyan);
        float z = Whole(c, date, ds, 1, W - pad * 2); c.Text(date, pad, dateY, z, sh, 1); c.Text(date, pad, dateY - 1.2f, z, soft, 1);
        float room = lw - c.Measure(date, ds, 1) - ds;   // a small clock: the numeric date without the year, or none, but never a cut one
        foreach (string f in Numeric) { string n = t.ToString(f); if (c.Measure(n, ds * .86f, Theme.MonoW) > room) continue; c.Text(n, pad + lw, dateY - 1.2f, ds * .86f, muted, Theme.MonoW, 2); break; }
    }

    static readonly string[] Numeric = { "dd.MM.yyyy", "dd.MM" };
    static readonly string[] HU = { "дванадцята", "перша", "друга", "третя", "четверта", "п’ята", "шоста", "сьома", "восьма", "дев’ята", "десята", "одинадцята" }, HA = { "дванадцяту", "першу", "другу", "третю", "четверту", "п’яту", "шосту", "сьому", "восьму", "дев’яту", "десяту", "одинадцяту" };
    static readonly string[] HE = { "twelve", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven" };
    /// <summary>the time in words, to five minutes: "пів на шосту", "за чверть п’ята"; the last words are the hour</summary>
    public static (string lead, string hour) Words(bool en, DateTime t)
    {
        int m = (t.Minute + 2) / 5 * 5, h = t.Hour % 12; if (m == 60) { m = 0; h = (h + 1) % 12; } int nx = (h + 1) % 12;
        if (en)
        {
            string[] me = { "", "five past", "ten past", "quarter past", "twenty past", "twenty-five past", "half past", "twenty-five to", "twenty to", "quarter to", "ten to", "five to" };
            return m == 0 ? ("", HE[h] + " o’clock") : (me[m / 5], m <= 30 ? HE[h] : HE[nx]);
        }
        string[] mu = { "", "п’ять на", "десять на", "чверть на", "двадцять на", "двадцять п’ять на", "пів на", "за двадцять п’ять", "за двадцять", "за чверть", "за десять", "за п’ять" };
        return m == 0 ? ("рівно", HU[h]) : (mu[m / 5], m <= 30 ? HA[nx] : HU[nx]);
    }
    /// <summary>seven segments: a b c d e f g</summary>
    static readonly int[] seg = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };
    static void Seg(Canvas c, char ch, float x, float y, float w, float h, uint on, uint off)
    {
        float t = h * .12f, g = t * .35f; int m = ch is >= '0' and <= '9' ? seg[ch - '0'] : 0;
        void S(int bit, float sx, float sy, float sw, float sh) { uint col = (m & bit) != 0 ? on : off; if (col != 0) c.Rect(sx, sy, sw, sh, t / 2, col); }
        S(1, x + t * .5f + g, y, w - t - g * 2, t); S(64, x + t * .5f + g, y + h / 2 - t / 2, w - t - g * 2, t); S(8, x + t * .5f + g, y + h - t, w - t - g * 2, t);
        S(32, x, y + t * .5f + g, t, h / 2 - t * .5f - g * 2); S(2, x + w - t, y + t * .5f + g, t, h / 2 - t * .5f - g * 2);
        S(16, x, y + h / 2 + g, t, h / 2 - t * .5f - g * 2); S(4, x + w - t, y + h / 2 + g, t, h / 2 - t * .5f - g * 2);
    }
    void Designs(in Draw d, int look, DateTime t, string s, string date)
    {
        Canvas c = d.C; Config cf = d.App.C; float W = d.W, H = d.H, x = W / 2; bool tall = d.Bh > 1, lt = d.Light;
        uint fg = lt ? 0xF2141519 : 0xF8FFFFFF, soft = lt ? 0xB8141519 : 0xE0FFFFFF, sh = lt ? 0x36FFFFFFu : 0x3A000000u, acc = lt ? Col.Mix(d.A, 0xFF101114, .35f) : Col.Mix(d.A, Col.White, .35f);
        float ds = MathF.Max(13, MathF.Min(H * (tall ? .075f : .13f), d.Bh > 2 ? 40 : 28));
        void Date(float y, int w = 2, float track = 0, bool caps = false) { string q = caps ? date.ToUpperInvariant() : date; float z = Whole(c, q, ds, w, W, track); track *= z / ds; c.Text(q, x, y + 1.5f, z, sh, w, 1, W, track); c.Text(q, x, y, z, soft, w, 1, W, track); }
        int col = s.IndexOf(':'); string hh = s.Substring(0, col), mm = s.Substring(col + 1, 2);
        if (cf.Sec && look is 3 or 9) date += "   ·   " + t.ToString("ss") + (cf.En ? " s" : " с");
        switch (look)
        {
            case 1:   // LIQUID GLASS: heavy numbers made of glass over the wallpaper, the date above them (like the lock screen of iOS 26)
            {
                float size = Fit(c, s, 3, W * .94f, H * (tall ? .6f : .7f) - ds * 1.4f, -.03f), cap = size * c.Font.Face(3).CapH, y = (H + cap + ds * 1.5f) / 2, dy = y - cap - ds * .95f;
                Date(dy);
                c.TextT(s, x, y + size * .03f, size, lt ? 0x14000000u : 0x22000000u, 3, 1, -size * .03f);
                c.GlassOn(size * .055f, lt ? .1f : -.1f, lt ? 0 : .17f); c.TextT(s, x, y, size, Col.A(d.A, lt ? .03f : .06f), 3, 1, -size * .03f, 0xFFFFFFFF); c.GlassOff();
                return;
            }
            case 2:   // THIN: a large light time, small spaced capitals above it
            {
                float size = Fit(c, s, 0, W * .94f, H * (tall ? .62f : .74f) - ds * 1.3f, -.01f), cap = size * c.Font.Face(0).CapH, y = (H + cap + ds * 1.6f) / 2;
                Date(y - cap - ds * 1.1f, 1, ds * .16f, true); c.TextT(s, x, y + 2, size, sh, 0, 1, -size * .01f); c.TextT(s, x, y, size, fg, 0, 1, -size * .01f); return;
            }
            case 3:   // STACKED: the hours over the minutes (tall), else side by side; the minutes in the accent
            {
                if (tall)
                {
                    float size = Fit(c, "00", 3, W * .9f, (H - ds * 2.2f) * .46f, -.04f), cap = size * c.Font.Face(3).CapH, gap = cap * .14f, y1 = (H - cap * 2 - gap - ds * 2) / 2 + cap;
                    c.TextT(hh, x, y1, size, fg, 3, 1, -size * .04f); c.TextT(mm, x, y1 + cap + gap, size, acc, 3, 1, -size * .04f); Date(y1 + cap + gap + ds * 1.8f); return;
                }
                string q = hh + " " + mm; float sz = Fit(c, q, 3, W * .92f, H * .7f - ds * 1.4f, -.04f), cp = sz * c.Font.Face(3).CapH, yy = (H + cp - ds * 1.6f) / 2, x0 = x - c.MeasureT(q, sz, 3, -sz * .04f) / 2;
                float hw = c.TextT(hh, x0, yy, sz, fg, 3, 0, -sz * .04f); c.TextT(mm, x0 + hw + c.Measure(" ", sz, 3), yy, sz, acc, 3, 0, -sz * .04f); Date(yy + ds * 1.7f); return;
            }
            case 4:   // FLIP: dark cards that fold in the middle
            {
                string[] parts = s.Split(':'); int n = parts.Length; float gap = W * .03f, cw = MathF.Min((W * .94f - gap * (n - 1)) / n, (H - (tall ? ds * 2.4f : ds * 2)) * 1.25f), ch = cw * .8f;
                float x0 = x - (cw * n + gap * (n - 1)) / 2, y0 = (H - ch - ds * 1.8f) / 2, r = ch * .12f; uint card = d.Style == 3 ? 0xFF111112 : Col.Mix(0xFF1C1D22, d.A, .07f);
                for (int i = 0; i < n; i++)
                {
                    float cx = x0 + i * (cw + gap); c.Shadow(cx, y0 + ch * .05f, cw, ch, r, ch * .12f, 0x60000000);
                    c.Grad(cx, y0, cw, ch / 2, r, Col.Mix(card, Col.White, .07f), card, 90); c.Grad(cx, y0 + ch / 2, cw, ch / 2, r, Col.Mix(card, 0xFF000000, .1f), Col.Mix(card, 0xFF000000, .3f), 90);
                    c.Rect(cx, y0 + ch / 2 - ch * .012f, cw, ch * .024f, 0, 0xC0000000); c.Dot(cx + 1, y0 + ch / 2, ch * .03f, 0xFF0A0A0C); c.Dot(cx + cw - 1, y0 + ch / 2, ch * .03f, 0xFF0A0A0C);
                    float fs = Fit(c, "00", 2, cw * .84f, ch * .62f); c.TextT(parts[i], cx + cw / 2, y0 + ch / 2 + fs * c.Font.Face(2).CapH / 2, fs, 0xFFF3F3F0, 2, 1, -fs * .02f);
                }
                Date(y0 + ch + ds * 1.6f); return;
            }
            case 5:   // NEON: the time glows in the accent
            {
                float size = Fit(c, s, 1, W * .9f, H * (tall ? .6f : .7f) - ds * 1.5f), cap = size * c.Font.Face(1).CapH, y = (H + cap - ds * 1.8f) / 2; uint glow = Col.Mix(d.A, Col.White, .15f);
                for (int k = 0; k < 2; k++) { float rr = size * (k == 0 ? .05f : .022f); for (int i = 0; i < 10; i++) { float a = i * MathF.Tau / 10; c.TextT(s, x + MathF.Cos(a) * rr, y + MathF.Sin(a) * rr, size, Col.A(glow, k == 0 ? .07f : .13f), 1, 1); } }
                c.TextT(s, x, y, size, Col.Mix(d.A, Col.White, .78f), 1, 1); float z = Whole(c, date, ds, 1, W, ds * .06f); c.Text(date, x, y + ds * 1.9f, z, Col.A(Col.Mix(d.A, Col.White, .6f), .95f), 1, 1, W, z * .06f); return;
            }
            case 6:   // LCD: seven segments, the unlit ones faintly there
            {
                float dh = MathF.Min(H * (tall ? .5f : .62f) - ds, W * .9f / (s.Length * .62f)), dw = dh * .52f, gp = dh * .14f, cw2 = dh * .22f; uint on = Col.Mix(d.A, Col.White, .62f), off = Col.A(on, lt ? .1f : .07f);
                float tw = 0; foreach (char ch in s) tw += ch == ':' ? cw2 : dw + gp; tw -= gp; float px = x - tw / 2, y0 = (H - dh - ds * 2) / 2;
                foreach (char ch in s) { if (ch == ':') { c.Dot(px + cw2 / 2 - gp / 2, y0 + dh * .3f, dh * .055f, on); c.Dot(px + cw2 / 2 - gp / 2, y0 + dh * .7f, dh * .055f, on); px += cw2; continue; } Seg(c, ch, px, y0, dw, dh, on, off); px += dw + gp; }
                string q = date.ToUpperInvariant(); float z = Whole(c, q, ds * .9f, 2, W, ds * .12f); c.Text(q, x, y0 + dh + ds * 1.8f, z, Col.A(on, .85f), 2, 1, W, z * .133f); return;
            }
            case 7:   // DOTS: a dot matrix, the dark dots faintly there
            {
                float h = MathF.Min(H * (tall ? .5f : .6f) - ds, W * .92f / MathF.Max(1, Look.DotsW(s, 1))), top = (H - h - ds * 2.2f) / 2;
                Look.Dots(c, s, x, top, h, fg, 1, Col.A(fg, .08f)); string q = date.ToUpperInvariant(); float z = Whole(c, q, ds * .9f, 1, W, ds * .16f); c.Text(q, x, top + h + ds * 2f, z, soft, 1, 1, W, z * .177f); return;
            }
            case 8:   // SIDE: the time and the date at the left edge, like the lock screen of Windows
            {
                float px = d.W * .04f, size = Fit(c, s, 2, W * .7f, H * (tall ? .5f : .6f) - ds), cap = size * c.Font.Face(2).CapH, y = (H + cap - ds * 1.9f) / 2;
                c.TextT(s, px, y + 3, size, sh, 2, 0, -size * .02f); c.TextT(s, px, y, size, fg, 2, 0, -size * .02f);
                float left = px + size * .04f, z = Whole(c, date, ds * 1.05f, 1, W - left - 2); c.Text(date, left + 1, y + ds * 1.9f + 1.5f, z, sh, 1); c.Text(date, left, y + ds * 1.9f, z, soft, 1); return;
            }
            case 9:   // IN WORDS: "за чверть п’ята", the hour in the accent
            {
                var (lead, hour) = Words(cf.En, t); string all = lead == "" ? hour : lead + " " + hour; all = char.ToUpperInvariant(all[0]) + all.Substring(1);
                float size = H * .5f; List<string> lines = null;
                for (; size > 12; size *= .94f) { lines = Note.Wrap(c, all, size, W * .92f); float lh = size * 1.08f; bool ok = lines.Count * lh <= H * .86f - ds * 1.4f; foreach (string l in lines) if (c.Measure(l, size, 2) > W * .94f) ok = false; if (ok) break; }
                float lh2 = size * 1.08f, cap = size * c.Font.Face(2).CapH, y = (H - lines.Count * lh2 - ds * 1.4f) / 2 + cap + (lh2 - cap) * .3f; string hw = hour.Split(' ')[0];
                foreach (string l in lines)
                {
                    int at = l.LastIndexOf(hw, StringComparison.OrdinalIgnoreCase); float lw = c.Measure(l, size, 2), lx = x - lw / 2;
                    c.Text(l, x, y + 2, size, sh, 2, 1); if (at >= 0 && l == lines[^1]) { c.Text(l.Substring(0, at), lx, y, size, fg, 2); c.Text(l.Substring(at), lx + c.Measure(l.Substring(0, at), size, 2), y, size, acc, 2); } else c.Text(l, x, y, size, fg, 2, 1);
                    y += lh2;
                }
                Date(y - lh2 + ds * 1.8f); return;
            }
        }
    }
}
