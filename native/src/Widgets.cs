using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>what a widget gets when it draws itself: W x H logical pixels, Bw x Bh blocks, S = size of a block against the usual one, A and B = the colours</summary>
struct Draw
{
    public Canvas C; public Ui Ui; public App App; public Data Data; public float W, H, S, Hover, R; public int Bw, Bh, Style; public uint A, B;
    public bool Light;   // a widget without a card stands on a light part of the wallpaper: dark letters
    public readonly string T(string uk, string en) => App.C.En ? en : uk;
    /// <summary>an empty widget: a calm icon, one line that says what is missing and (if there is something to do) one button that does it</summary>
    public readonly void Empty(string id, string ico, string text, string btn, Action f, bool head = false)
    {
        float s = S, cy = H / 2 + (head ? 12 * s : 0); bool small = Bh == 1 && Bw == 1, icon = !(head && small); float bh = 30 * s;
        var lines = Note.Wrap(C, text, 13 * s, W - 30 * s); if (lines.Count > 2) lines.RemoveRange(2, lines.Count - 2);
        float top = cy - ((icon ? 34 : 0) + 18 * lines.Count + (f != null ? 14 + 30 : 0)) * s / 2;
        if (icon) { C.Icon(ico, W / 2 - 13 * s, top, 26 * s, Theme.InkMuted); top += 34 * s; }
        foreach (string l in lines) { C.Text(l, W / 2, top + 13 * s, 13 * s, Theme.InkSecondary, 1, 1, W - 24 * s); top += 18 * s; }
        if (f == null || string.IsNullOrEmpty(btn)) return;
        float bw = MathF.Min(W - 28 * s, C.Measure(btn, 13 * s, 2) + 34 * s), bx = W / 2 - bw / 2, by = top + 12 * s, h = Ui.Button(C, id, bx, by, bw, bh, f);
        uint fill = Style == 0 ? (h > 0 ? Col.Mix(Theme.AccentCyan, Col.White, h * .15f) : Theme.AccentCyan) : Col.Mix(A, Col.White, .3f);
        C.Rect(bx, by, bw, bh, bh / 2, Style == 0 ? fill : Col.A(fill, .78f + h * .22f));
        C.Text(btn, W / 2, by + bh / 2 + 4.6f * s, 13 * s, Theme.InkOn(fill), 2, 1, bw - 16 * s);
    }
    public readonly void Error(string id, string title, string reason, string btn, Action f) => Theme.ErrorState(C, Ui, id, 0, 0, W, H, S, title, reason, btn, f);
    /// <summary>a round button with an icon</summary>
    public readonly void Btn(string id, string ico, float cx, float cy, float r, Action f, bool strong = false)
    {
        float h = Ui.Button(C, id, cx - r, cy - r, r * 2, r * 2, f); C.Dot(cx, cy, r, strong ? Col.Mix(0xF0FFFFFFu, Col.White, h) : Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, h)); float i = r * 1.05f; C.Icon(ico, cx - i / 2, cy - i / 2, i, strong ? Theme.InkOnAccent : Theme.InkPrimary);
    }
    public readonly void Ring(float cx, float cy, float r, float w, float v, uint a, uint b) { C.Ring(cx, cy, r, w, 0, 1, Theme.BgSurfacePressed, Theme.BgSurfacePressed); C.Ring(cx, cy, r, w, 0, Math.Clamp(v, 0, 1), a, b); }
}

abstract class Widget
{
    public string Key, Ua, En; public (int w, int h)[] Sizes; public bool Card = true; public string Icon = Ico.Grid;
    public abstract void Draw(in Draw d);
    /// <summary>asked every second: does the picture change by itself?</summary>
    public virtual bool Live(Config c, Data d, int second) => second == 0;
    public virtual bool Wheel(Data d, int n) => false;
    /// <summary>a click on the widget opens a bigger card next to it ("more"); its size at the usual block size, (0, 0) = none</summary>
    public virtual (float w, float h) PeekSize(in Draw d) => (0, 0);
    public virtual void Peek(in Draw d) { }
    public static readonly Widget[] All = { new Clock(), new Face(), new Cal(), new Now(), new Pc(), new Bat(), new Timer(), new Tasks(), new Note(), new Weather(), new Rems(), new Prog(), new Calc(), new Act() };
    public static Widget Get(string k) { foreach (Widget w in All) if (w.Key == k) return w; return null; }

    static readonly string[] MU = { "січня", "лютого", "березня", "квітня", "травня", "червня", "липня", "серпня", "вересня", "жовтня", "листопада", "грудня" }, MN = { "Січень", "Лютий", "Березень", "Квітень", "Травень", "Червень", "Липень", "Серпень", "Вересень", "Жовтень", "Листопад", "Грудень" };
    static readonly string[] ME = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" }, DU = { "Неділя", "Понеділок", "Вівторок", "Середа", "Четвер", "П’ятниця", "Субота" }, DE = { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
    static readonly string[] SU = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд" }, SE = { "Mo", "Tu", "We", "Th", "Fr", "Sa", "Su" };
    public static string Month(bool en, DateTime t) => en ? ME[t.Month - 1] : MN[t.Month - 1];
    public static string Day(bool en, DateTime t) => en ? DE[(int)t.DayOfWeek] : DU[(int)t.DayOfWeek];
    public static string Short(bool en, int i) => en ? SE[i] : SU[i];
    public static string DateText(bool en, DateTime t) => en ? $"{Day(en, t)}, {ME[t.Month - 1]} {t.Day}" : $"{Day(en, t)}, {t.Day} {MU[t.Month - 1]}";
    public static string Time(Config c, DateTime t) { int h = c.H12 ? (t.Hour + 11) % 12 + 1 : t.Hour; return (c.H12 ? h.ToString() : h.ToString("00")) + ":" + t.Minute.ToString("00"); }
    protected static string Span(double s) { int n = (int)Math.Max(0, s); return n >= 3600 ? $"{n / 3600}:{n / 60 % 60:00}:{n % 60:00}" : $"{n / 60}:{n % 60:00}"; }
    protected static float Pad(in Draw d) => (d.Bw == 1 && d.Bh == 1 ? Theme.Sp4 : Theme.Sp5) * d.S;
}

sealed class Clock : Widget
{
    public Clock() { Key = "clock"; Ua = "Годинник"; En = "Clock"; Card = false; Sizes = new[] { (4, 1), (3, 1), (2, 1), (4, 2) }; }
    public override bool Live(Config c, Data d, int s) => c.Sec || s == 0;
    /// <summary>the size is worked out from the widest time of this shape ("12:34" -> "00:00"), so it does not grow and shrink with the time</summary>
    static string Wide(string s) => new string(Array.ConvertAll(s.ToCharArray(), ch => char.IsDigit(ch) ? '0' : ch));
    /* ------------------------------------------------ the designs of the big clock (Config.ClockLook; 0 = as the widget style). Only append: the number is saved ------------------------------------------------ */
    public static readonly string[] LookUa = { "Як стиль віджетів", "Рідке скло", "Тонкий", "Стовпчиком", "Перекидний", "Неон", "Табло", "Крапки", "Збоку", "Словами" };
    public static readonly string[] LookEn = { "As the widget style", "Liquid glass", "Thin", "Stacked", "Flip", "Neon", "LCD", "Dots", "Side", "In words" };
    /// <summary>the order in the settings: the best looking first</summary>
    public static readonly int[] LookOrder = { 0, 1, 2, 3, 8, 4, 5, 7, 6, 9 };
    public static int Force = -1;   // the settings draw every design in a small preview
    /// <summary>the biggest size at which s fits w x h (cap height)</summary>
    static float Fit(Canvas c, string s, int weight, float w, float h, float track = 0) { float w1 = c.MeasureT(Wide(s), 100, weight, track * 100) / 100; return MathF.Min(w / MathF.Max(.01f, w1), h / MathF.Max(.3f, c.Font.Face(weight).CapH)); }
    public override void Draw(in Draw d)
    {
        DateTime t = DateTime.Now; Config cf = d.App.C; string s = Time(cf, t); if (cf.Sec) s += t.Second.ToString(":00"); string date = DateText(cf.En, t); Canvas c = d.C; float x = d.W / 2;
        int look = Force >= 0 ? Force : cf.ClockLook; if (look > 0 && look < LookUa.Length) { Designs(d, look, t, s, date); return; }
        uint fg = d.Light ? Theme.InkLightBg : Theme.InkPrimary, sh = d.Light ? 0x40FFFFFFu : 0x38000000u;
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
        float ds = MathF.Max(13, MathF.Min(H * (tall ? .075f : .13f), 28));
        void Date(float y, int w = 2, float track = 0, bool caps = false) { string q = caps ? date.ToUpperInvariant() : date; c.Text(q, x, y + 1.5f, ds, sh, w, 1, W, track); c.Text(q, x, y, ds, soft, w, 1, W, track); }
        int col = s.IndexOf(':'); string hh = s.Substring(0, col), mm = s.Substring(col + 1, 2);
        switch (look)
        {
            case 1:   // LIQUID GLASS: heavy numbers made of glass over the wallpaper, the date above them (like the lock screen of iOS 26)
            {
                float size = Fit(c, s, 3, W * .94f, H * (tall ? .6f : .7f) - ds * 1.4f, -.03f), cap = size * c.Font.Face(3).CapH, y = (H + cap + ds * 1.5f) / 2, dy = y - cap - ds * .95f;
                Date(dy);
                c.TextT(s, x, y + size * .03f, size, lt ? 0x14000000u : 0x22000000u, 3, 1, -size * .03f);
                c.GlassOn(size * .09f, lt ? .1f : -.06f, lt ? 0 : .025f); c.TextT(s, x, y, size, Col.A(d.A, lt ? .03f : .05f), 3, 1, -size * .03f, 0xFFFFFFFF); c.GlassOff();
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
                c.TextT(s, x, y, size, Col.Mix(d.A, Col.White, .78f), 1, 1); c.Text(date, x, y + ds * 1.9f, ds, Col.A(Col.Mix(d.A, Col.White, .6f), .95f), 1, 1, W, ds * .06f); return;
            }
            case 6:   // LCD: seven segments, the unlit ones faintly there
            {
                float dh = MathF.Min(H * (tall ? .5f : .62f) - ds, W * .9f / (s.Length * .62f)), dw = dh * .52f, gp = dh * .14f, cw2 = dh * .22f; uint on = Col.Mix(d.A, Col.White, .62f), off = Col.A(on, lt ? .1f : .07f);
                float tw = 0; foreach (char ch in s) tw += ch == ':' ? cw2 : dw + gp; tw -= gp; float px = x - tw / 2, y0 = (H - dh - ds * 2) / 2;
                foreach (char ch in s) { if (ch == ':') { c.Dot(px + cw2 / 2 - gp / 2, y0 + dh * .3f, dh * .055f, on); c.Dot(px + cw2 / 2 - gp / 2, y0 + dh * .7f, dh * .055f, on); px += cw2; continue; } Seg(c, ch, px, y0, dw, dh, on, off); px += dw + gp; }
                c.Text(date.ToUpperInvariant(), x, y0 + dh + ds * 1.8f, ds * .9f, Col.A(on, .85f), 2, 1, W, ds * .12f); return;
            }
            case 7:   // DOTS: a dot matrix, the dark dots faintly there
            {
                float h = MathF.Min(H * (tall ? .5f : .6f) - ds, W * .92f / MathF.Max(1, Look.DotsW(s, 1))), top = (H - h - ds * 2.2f) / 2;
                Look.Dots(c, s, x, top, h, fg, 1, Col.A(fg, .08f)); c.Text(date.ToUpperInvariant(), x, top + h + ds * 2f, ds * .9f, soft, 1, 1, W, ds * .16f); return;
            }
            case 8:   // SIDE: the time and the date at the left edge, like the lock screen of Windows
            {
                float px = d.W * .04f, size = Fit(c, s, 2, W * .7f, H * (tall ? .5f : .6f) - ds), cap = size * c.Font.Face(2).CapH, y = (H + cap - ds * 1.9f) / 2;
                c.TextT(s, px, y + 3, size, sh, 2, 0, -size * .02f); c.TextT(s, px, y, size, fg, 2, 0, -size * .02f);
                c.Text(date, px + size * .04f + 1, y + ds * 1.9f + 1.5f, ds * 1.05f, sh, 1); c.Text(date, px + size * .04f, y + ds * 1.9f, ds * 1.05f, soft, 1); return;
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

sealed class Face : Widget
{
    public Face() { Key = "face"; Ua = "Стрілковий годинник"; En = "Analog clock"; Sizes = new[] { (1, 1), (2, 2) }; }
    public override bool Live(Config c, Data d, int s) => true;
    public override void Draw(in Draw d)
    {
        DateTime t = DateTime.Now; float r = MathF.Min(d.W, d.H) / 2 * .86f, cx = d.W / 2, cy = d.H / 2, k = r / 74; Canvas c = d.C;
        for (int i = 0; i < 60; i++)
        {
            float a = i * MathF.Tau / 60, s = MathF.Sin(a), o = -MathF.Cos(a); bool h = i % 5 == 0;
            if (d.Style == 3) { if (h || d.Bw > 1) c.Dot(cx + s * (r - 4 * k), cy + o * (r - 4 * k), (h ? 2.6f : 1.2f) * k, h ? (i == 0 ? Look.Red : Theme.InkPrimary) : Theme.InkMuted); continue; }   // Nothing: dots instead of lines
            if (h || d.Bw > 1) c.Hand(cx + s * (r - (h ? 7 : 4) * k), cy + o * (r - (h ? 7 : 4) * k), cx + s * r, cy + o * r, (h ? 2.6f : 1.3f) * k, h ? Theme.InkPrimary : Theme.InkMuted);
            if (h && d.Bw > 1) c.TextT((i == 0 ? 12 : i / 5).ToString(), cx + s * (r - 20 * k), cy + o * (r - 20 * k) + 5 * k, 14 * k, Theme.InkPrimary, 2, 1);
        }
        void H(float turn, float len, float w, uint col, float back = 0) { float a = turn * MathF.Tau, s = MathF.Sin(a), o = -MathF.Cos(a); c.Hand(cx - s * back, cy - o * back, cx + s * len, cy + o * len, w, col); }
        float m = t.Minute + t.Second / 60f, hr = t.Hour % 12 + m / 60; H(hr / 12, r * .5f, 6.4f * k, Theme.InkPrimary); H(m / 60, r * .76f, 4.4f * k, Theme.InkPrimary); H(t.Second / 60f, r * .84f, 1.7f * k, d.A, r * .16f); c.Dot(cx, cy, 4.6f * k, d.A); c.Dot(cx, cy, 1.8f * k, Theme.BgBase);
    }
}

sealed class Cal : Widget
{
    public Cal() { Key = "cal"; Ua = "Календар"; En = "Calendar"; Icon = Ico.Cal; Sizes = new[] { (1, 1), (2, 1), (2, 2) }; }
    public override (float w, float h) PeekSize(in Draw d) => (340, 400);
    /// <summary>the month and the reminders that are ahead</summary>
    public override void Peek(in Draw d)
    {
        DateTime t = DateTime.Now; Canvas c = d.C; float s = d.S, p = 20 * s; bool en = d.App.C.En; App app = d.App;
        c.Text(Day(en, t), p, p + 14 * s, 13 * s, Col.Mix(d.A, Theme.InkPrimary, .4f), 2); c.TextT(t.Day + " " + Month(en, t).ToLowerInvariant(), p, p + 40 * s, 22 * s, Theme.InkPrimary, 2);
        Grid(d, t, p - 4 * s, p + 52 * s, d.W - p * 2 + 8 * s, 170 * s, false);
        float y = p + 236 * s; c.Rect(p, y - 8 * s, d.W - p * 2, 1, 0, Theme.BorderSubtle);
        var l = Rems.Order(app.C).FindAll(r => !r.Done); int n = 0;
        foreach (Rem r in l)
        {
            if (n == 3) break; string w = Rems.When(en, r.D, out bool late); float ww = w == "" ? 0 : c.Measure(w, 12 * s, 2) + 10 * s;
            c.Dot(p + 4 * s, y + 13 * s, 3 * s, late ? Theme.StatusError : Col.Mix(d.A, Theme.InkPrimary, .4f)); c.Text(r.T, p + 16 * s, y + 18 * s, 13.5f * s, Theme.InkPrimary, 1, 0, d.W - p * 2 - 16 * s - ww);
            if (w != "") c.Text(w, d.W - p, y + 18 * s, 12 * s, late ? Theme.StatusError : Theme.InkSecondary, 2, 2); y += 28 * s; n++;
        }
        if (n == 0) { c.Text(d.T("Нагадувань наперед немає", "Nothing ahead"), p, y + 18 * s, 13 * s, Theme.InkMuted, 1); y += 28 * s; }
        float bw = d.W - p * 2, by = d.H - p - 34 * s, h = d.Ui.Button(c, "pkrem", p, by, bw, 34 * s, () => app.Desk.Panel.Show("rem"));
        c.Rect(p, by, bw, 34 * s, 17 * s, Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, h)); c.Icon(Ico.Plus, d.W / 2 - c.Measure(d.T("Нагадування", "Reminder"), 13 * s, 2) / 2 - 20 * s, by + 9 * s, 16 * s, Theme.InkPrimary);
        c.Text(d.T("Нагадування", "Reminder"), d.W / 2 + 4 * s, by + 22 * s, 13 * s, Theme.InkPrimary, 2, 1);
    }
    public override bool Live(Config c, Data d, int s) => s == 0 && DateTime.Now.Minute == 0;
    public override void Draw(in Draw d)
    {
        DateTime t = DateTime.Now; bool en = d.App.C.En; float p = Pad(d), s = d.S; Canvas c = d.C;
        if (d.Bh == 1)
        {
            c.Text(Day(en, t), p, p + 13 * s, 14 * s, Col.Mix(d.A, Theme.InkPrimary, .35f), 2, 0, 136 * s);
            if (d.Style == 3) Look.Dots(c, t.Day.ToString(), p, p + 26 * s, 60 * s, Theme.InkPrimary); else c.TextT(t.Day.ToString(), p - 3 * s, p + 84 * s, 72 * s, Theme.InkPrimary, d.Style == 1 ? 3 : d.Style == 2 ? 1 : 0);
            c.Text(Month(en, t), p, d.H - p - 2, 15 * s, Theme.InkSecondary, 1);
            if (d.Bw > 1) Grid(d, t, 160 * s, p - 2 * s, d.W - 160 * s - p, d.H - p * 2 + 4 * s, false);
        }
        else { c.Text(Month(en, t), p + 4, p + 24 * s, 24 * s, Theme.InkPrimary, 2); c.TextT(t.Year.ToString(), d.W - p - 4, p + 24 * s, 18 * s, Theme.InkMuted, 1, 2); Grid(d, t, p, p + 44 * s, d.W - p * 2, d.H - p * 2 - 44 * s, true); }
    }
    static void Grid(in Draw d, DateTime t, float x, float y, float w, float h, bool big)
    {
        DateTime f = new(t.Year, t.Month, 1); int off = ((int)f.DayOfWeek + 6) % 7, n = DateTime.DaysInMonth(t.Year, t.Month), rows = (off + n + 6) / 7; float cw = w / 7, ch = h / (rows + 1), fs = MathF.Min(ch * .58f, big ? 19 * d.S : 12 * d.S);
        var marked = new HashSet<int>(); string ym = t.ToString("yyyy-MM-", System.Globalization.CultureInfo.InvariantCulture); foreach (Rem r in d.App.C.Rems) if (!r.Done && r.D.StartsWith(ym) && int.TryParse(r.D.AsSpan(8), out int dd)) marked.Add(dd);
        for (int i = 0; i < 7; i++) d.C.Text(Short(d.App.C.En, i), x + cw * (i + .5f), y + ch * .5f + fs * .34f, fs * .82f, i > 4 ? Col.A(Col.Mix(d.A, Theme.InkPrimary, .4f), .9f) : Theme.InkMuted, 2, 1);
        for (int i = 0; i < n; i++)
        {
            int k = off + i; float cx = x + cw * (k % 7 + .5f), cy = y + ch * (k / 7 + 1.5f); bool now = i + 1 == t.Day;
            if (now) d.C.Dot(cx, cy, MathF.Min(cw, ch) * .5f, Col.Mix(d.A, Col.White, .12f));
            d.C.TextT((i + 1).ToString(), cx, cy + fs * .36f, fs, now ? Theme.InkOn(d.A) : k % 7 > 4 ? Theme.InkMuted : Theme.InkPrimary, now ? 3 : 1, 1);
            if (marked.Contains(i + 1)) d.C.Dot(cx, cy + MathF.Min(cw, ch) * .5f - 1.5f * d.S, 1.8f * d.S, now ? Theme.InkPrimary : Col.Mix(d.A, Theme.InkPrimary, .45f));   // a reminder on this day
        }
    }
}

sealed class Now : Widget
{
    public Now() { Key = "now"; Ua = "Плеєр"; En = "Player"; Sizes = new[] { (2, 1), (1, 1), (2, 2) }; }
    public override bool Live(Config c, Data d, int s) => d.Playing;
    /// <summary>the program that plays comes to the front: its window if it has one (found by the exe name in the app id), else it is started by its app id</summary>
    public static void OpenSource(App app, Data m)
    {
        string src = m.Source; TaskSys t = app.Desk.Shell.Tasks; if (src == "" || t == null) return;
        string id = src.ToLowerInvariant(), exe = id.Contains('!') ? id.Substring(id.LastIndexOf('!') + 1) : id; if (!exe.EndsWith(".exe")) exe += ".exe";
        string bare = exe.Substring(0, exe.Length - 4);
        foreach (TWin w in t.Wins)
        {
            if (!t.Groups.TryGetValue(w.G, out TGroup g)) continue; string ge = System.IO.Path.GetFileName(g.Exe ?? "").ToLowerInvariant();
            if (g.Aum != "" && g.Aum.Equals(src, StringComparison.OrdinalIgnoreCase) || ge == exe || ge.Length > 4 && bare.Length > 2 && (ge.StartsWith(bare) || bare.StartsWith(ge.Substring(0, ge.Length - 4)))) { t.Do("show", w.H); return; }
        }
        t.Launch("shell:AppsFolder\\" + src);
    }
    public override (float w, float h) PeekSize(in Draw d)
    {
        TaskSys ts = d.App.Desk.Shell.Tasks; if (ts == null) return (0, 0);
        return (360, 120 + Math.Min(6, ts.Mix.Count) * 46 + Math.Min(4, ts.Outs.Count) * 34 + 14);
    }
    /// <summary>the volume mixer: all sound, then every program that makes sound with its own slider, then where the sound plays</summary>
    public override void Peek(in Draw d)
    {
        TaskSys ts = d.App.Desk.Shell.Tasks; if (ts == null) return; ts.ScanMix(); App app = d.App; Canvas c = d.C; float s = d.S, p = 20 * s, w = d.W - p * 2, W = d.W; Ui ui = d.Ui; uint acc = d.A;
        c.Text(d.T("Мікшер звуку", "Volume mixer"), p, p + 18 * s, 18 * s, Theme.InkPrimary, 2);
        void Line(string id, string name, float v, bool mute, Action<float> set, Action<bool> mu, float y, bool big)
        {
            float x = p + 30 * s, sw = W - x - p - 44 * s, vv = mute ? 0 : Math.Clamp(v, 0, 1);
            ui.Button(c, "mx" + id + "m", p - 4 * s, y - 2 * s, 28 * s, 28 * s, () => mu(!mute));
            c.Icon(mute || vv == 0 ? Ico.Mute : Ico.Vol, p, y + 2 * s, 20 * s, mute ? Theme.InkMuted : Theme.InkPrimary);
            c.Text(name, x, y + 6 * s, (big ? 14 : 13) * s, Theme.InkPrimary, big ? 2 : 1, 0, sw + 40 * s);
            float h = ui.Button(c, "mx" + id, x - 6 * s, y + 12 * s, sw + 12 * s, 20 * s, null, (fx, fy) => { set(Math.Clamp((fx * (sw + 12 * s) - 6 * s) / sw, 0, 1)); app.Changed(); }), t = 4 * s + h * 2 * s, cy = y + 22 * s;
            c.Rect(x, cy - t / 2, sw, t, t / 2, Theme.BgSurfacePressed); c.Rect(x, cy - t / 2, MathF.Max(t, sw * vv), t, t / 2, Col.Mix(acc, Theme.InkPrimary, .5f));
            c.TextT(((int)(vv * 100 + .5f)).ToString(), W - p, y + 26 * s, 12.5f * s, Theme.InkSecondary, 1, 2);
        }
        float yy = p + 34 * s;
        if (ts.Vol >= 0) Line("all", d.T("Усі звуки", "Everything"), ts.Vol, ts.Mute, v => { ts.SetVol(v); if (ts.Mute) ts.SetMute(false); }, m => ts.SetMute(m), yy, true);
        yy += 46 * s; var mix = ts.Mix; int n = Math.Min(6, mix.Count);
        for (int i = 0; i < n; i++)
        {
            TMix x = mix[i]; TMix xx = x; Line("a" + i, x.Sys ? d.T("Звуки Windows", "Windows sounds") : x.Name, x.Vol, x.Mute, v => ts.SetMix(xx.Id, v, false), m => ts.SetMix(xx.Id, xx.Vol, m), yy, false); yy += 46 * s;
        }
        if (n == 0) { c.Text(d.T("Зараз ніщо не грає", "Nothing makes sound now"), p, yy + 14 * s, 12.5f * s, Theme.InkMuted, 1); yy += 30 * s; }
        if (ts.Outs.Count > 1)
        {
            c.Text(d.T("Звук іде на", "Sound plays on"), p, yy + 14 * s, 12 * s, Theme.InkMuted, 1); yy += 22 * s;
            for (int i = 0; i < ts.Outs.Count && i < 4; i++)
            {
                TOut o = ts.Outs[i]; float h = d.Ui.Button(c, "mxo" + i, p, yy, w, 30 * s, () => ts.UseOut(o.Id));
                c.Rect(p, yy, w, 30 * s, 15 * s, o.Def ? Theme.AccentCyanSoft : Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, h)); c.Text(o.Name, p + 14 * s, yy + 20 * s, 12.5f * s, Theme.InkPrimary, o.Def ? 2 : 1, 0, w - 28 * s); yy += 34 * s;
            }
        }
    }
    public override void Draw(in Draw d)
    {
        // a player that is always a player: with nothing playing it keeps its buttons (play wakes the last program that played) and says what to do
        Canvas c = d.C; Data m = d.Data; float p = Pad(d), s = d.S; uint art = m.Art(); bool none = string.IsNullOrEmpty(m.Title);
        string title = none ? d.T("Нічого не грає", "Nothing is playing") : m.Title, artist = none ? d.T("Увімкни музику будь-де, кнопки тут", "Play music anywhere, control it here") : m.Artist;
        float prog = m.Len > 0 ? (float)(m.PosNow / m.Len) : 0; Data dt = m; App app = d.App; Ui wui = d.Ui;
        // the card takes the colours of the cover (not in the Nothing style: black and red only)
        uint ta = art != 0 && d.Style != 3 ? m.ArtA : 0, fill = ta != 0 ? Col.Mix(ta, Col.White, .55f) : Theme.InkPrimary;
        if (ta != 0 && d.Bw > 1) c.Grad(0, 0, d.W, d.H, d.R, Col.A(ta, .5f), Col.A(m.ArtB, .62f), 115);
        // a click on the cover brings the program that plays to the front
        void Cover(float x, float y, float sz, float r)
        {
            float h = !none && m.Source != "" ? wui.Button(c, "nowart", x, y, sz, sz, () => OpenSource(app, dt)) : 0;
            if (art != 0) { c.Shadow(x, y + 6 * s, sz, sz, r, 16 * s, 0x50000000); c.Image(art, x, y, sz, sz, r); if (h > 0) c.Line(x, y, sz, sz, r, 1.5f * s, Col.A(Col.White, h * .7f)); }
            else { c.Grad(x, y, sz, sz, r, Theme.BgSurfacePressed, Theme.BgSurfaceSubtle, 90); c.Icon(Ico.Music, x + sz * .3f, y + sz * .3f, sz * .4f, Theme.InkSecondary); }
        }
        void Bar(in Draw q, float x, float y, float w)
        {
            float h = q.Ui.Button(c, "nowbar", x, y - 8, w, 16, null, dt.Len > 0 ? (a, b) => dt.Seek(a * dt.Len) : null), t = 4 + h * 2; c.Rect(x, y - t / 2, w, t, t / 2, Theme.BgSurfacePressed); c.Rect(x, y - t / 2, MathF.Max(t, w * prog), t, t / 2, fill);
        }
        string play = m.Playing ? Ico.Pause : Ico.Play;
        if (d.Bw == 1)
        {
            if (art != 0) { if (!none && m.Source != "") d.Ui.Button(c, "nowart", 0, 0, d.W, d.H, () => OpenSource(app, dt)); c.Image(art, 0, 0, d.W, d.H, d.R); c.Grad(0, 0, d.W, d.H, d.R, 0x20000000, ta != 0 ? Col.A(m.ArtB, .9f) : 0xD0000000, 90); }
            else c.Icon(Ico.Music, p, p, 22 * s, Theme.InkMuted);
            d.Btn("nowp", play, d.W - p - 16 * s, p + 16 * s, 18 * s, () => dt.Cmd("play"), true); c.Text(title, p, d.H - p - 20 * s, 15 * s, Theme.InkPrimary, 2, 0, d.W - p * 2); c.Text(none ? d.T("Плеєр", "Player") : artist, p, d.H - p - 1 * s, 12.5f * s, Theme.InkSecondary, 1, 0, d.W - p * 2);
            if (!none) Bar(d, p, d.H - p * .45f, d.W - p * 2);
            return;
        }
        if (d.Bh == 1)
        {
            float a = d.H - p * 2, x = p + a + 16 * s, w = d.W - x - p; Cover(p, p, a, 16 * s); c.Text(title, x, p + 20 * s, 17 * s, none ? Theme.InkSecondary : Theme.InkPrimary, 2, 0, w); c.Text(artist, x, p + 41 * s, 13.5f * s, Theme.InkSecondary, 1, 0, w); Bar(d, x, p + 64 * s, w);
            if (m.Len > 0) { c.TextT(Span(m.PosNow), x, p + 82 * s, 11 * s, Theme.InkMuted, 1); c.TextT(Span(m.Len), x + w, p + 82 * s, 11 * s, Theme.InkMuted, 1, 2); }
            float cx = x + w / 2, cy = d.H - p - 22 * s; d.Btn("nowa", Ico.Prev, cx - 52 * s, cy, 17 * s, () => dt.Cmd("prev")); d.Btn("nowp", play, cx, cy, 22 * s, () => dt.Cmd("play"), true); d.Btn("nown", Ico.Next, cx + 52 * s, cy, 17 * s, () => dt.Cmd("next"));
        }
        else
        {
            TaskSys ts = d.App.Desk.Shell.Tasks; bool vol = ts != null && ts.Vol >= 0;   // the system volume under the buttons, when the dock's sound data is there
            float a = d.H - p * 2 - (vol ? 160 : 128) * s, x = (d.W - a) / 2, y = p + a, w = d.W - p * 2; Cover(x, p, a, 20 * s); c.Text(title, d.W / 2, y + 30 * s, 19 * s, none ? Theme.InkSecondary : Theme.InkPrimary, 2, 1, w); c.Text(artist, d.W / 2, y + 51 * s, 14 * s, Theme.InkSecondary, 1, 1, w); Bar(d, p, y + 70 * s, w);
            if (m.Len > 0) { c.TextT(Span(m.PosNow), p, y + 88 * s, 11.5f * s, Theme.InkMuted, 1); c.TextT(Span(m.Len), d.W - p, y + 88 * s, 11.5f * s, Theme.InkMuted, 1, 2); }
            float cx = d.W / 2, cy = d.H - p - (vol ? 52 : 20) * s; d.Btn("nowa", Ico.Prev, cx - 60 * s, cy, 19 * s, () => dt.Cmd("prev")); d.Btn("nowp", play, cx, cy, 25 * s, () => dt.Cmd("play"), true); d.Btn("nown", Ico.Next, cx + 60 * s, cy, 19 * s, () => dt.Cmd("next"));
            if (vol)
            {
                float vy = d.H - p - 8 * s, vx = p + 26 * s, vw = w - 26 * s, v = ts.Mute ? 0 : Math.Clamp(ts.Vol, 0, 1);
                c.Icon(ts.Mute || v == 0 ? Ico.Mute : Ico.Vol, p - 2 * s, vy - 9 * s, 18 * s, Theme.InkSecondary);
                float h = d.Ui.Button(c, "nowvol", vx - 6 * s, vy - 10 * s, vw + 12 * s, 20 * s, null, (fx, fy) => { ts.SetVol(Math.Clamp((fx * (vw + 12 * s) - 6 * s) / vw, 0, 1)); if (ts.Mute) ts.SetMute(false); app.Changed(); }), t = 4 * s + h * 2 * s;
                c.Rect(vx, vy - t / 2, vw, t, t / 2, Theme.BgSurfacePressed); c.Rect(vx, vy - t / 2, MathF.Max(t, vw * v), t, t / 2, Col.Mix(d.A, Theme.InkPrimary, .5f));
            }
        }
    }
}

sealed class Pc : Widget
{
    public Pc() { Key = "pc"; Ua = "Комп’ютер"; En = "Computer"; Sizes = new[] { (1, 1), (2, 1), (2, 2) }; }
    public override bool Live(Config c, Data d, int s) => true;
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; Data m = d.Data; float p = Pad(d), s = d.S;
        if (m.Cpu < 0 && m.RamAll <= 0) { d.Empty("pcload", Ico.Grid, d.T("Читаю датчики ПК…", "Reading PC sensors…"), "", null); return; }
        uint a2 = Col.Mix(d.A, Theme.InkPrimary, .35f), b2 = Col.Mix(d.B, Theme.InkPrimary, .35f), g = Theme.StatusOk; string Pct(float v) => v < 0 ? "–" : ((int)(v * 100 + .5f)) + "%";
        var all = new (string n, float v, uint a, uint b)[] { (d.T("ЦП", "CPU"), m.Cpu, d.A, a2), (d.Bw == 1 ? d.T("Відео", "GPU") : d.T("Відеокарта", "GPU"), m.Gpu, d.B, b2), (d.Bw == 1 ? d.T("ОЗП", "RAM") : d.T("Пам’ять", "RAM"), m.Ram, g, Col.Mix(g, Theme.InkPrimary, .35f)), (d.T("Диск", "Disk"), m.Disk, Theme.StatusWarn, Col.Mix(Theme.StatusWarn, Theme.InkPrimary, .35f)) };
        // small sizes: plain meters, no rings: a name, a big number and a bar; the colour says it at a glance
        uint Hot(float v, uint ok) => v > .85f ? Theme.StatusError : v > .65f ? Theme.StatusWarn : ok;
        if (d.Bw == 1 || d.Bh == 1)
        {
            int n = d.Bw == 1 ? 3 : 4; float top = p * .85f, rh = (d.H - top * 2) / n;
            for (int i = 0; i < n; i++)
            {
                float y0 = top + i * rh, v = Math.Clamp(all[i].v, 0, 1), bh = 7 * s; uint cc = Hot(v, all[i].a);
                if (d.Bw == 1)
                {
                    c.Text(all[i].n, p, y0 + rh * .42f, 12.5f * s, Theme.InkSecondary, 2, 0, d.W - p * 2 - 42 * s); c.TextT(Pct(all[i].v), d.W - p, y0 + rh * .42f, 15 * s, Theme.InkPrimary, 2, 2);
                    c.Rect(p, y0 + rh * .62f, d.W - p * 2, bh, bh / 2, Theme.BgSurfacePressed); if (v > 0) c.Grad(p, y0 + rh * .62f, MathF.Max(bh, (d.W - p * 2) * v), bh, bh / 2, cc, Col.Mix(cc, Theme.InkPrimary, .35f), 0);
                }
                else
                {
                    float lw = 84 * s, vw = 52 * s, bx = p + lw, bw = d.W - p * 2 - lw - vw, cy = y0 + rh / 2;
                    c.Text(all[i].n, p, cy + 4.5f * s, 13 * s, Theme.InkSecondary, 2, 0, lw - 6 * s); c.TextT(Pct(all[i].v), d.W - p, cy + 5 * s, 15 * s, Theme.InkPrimary, 2, 2);
                    c.Rect(bx, cy - bh / 2, bw, bh, bh / 2, Theme.BgSurfacePressed); if (v > 0) c.Grad(bx, cy - bh / 2, MathF.Max(bh, bw * v), bh, bh / 2, cc, Col.Mix(cc, Theme.InkPrimary, .35f), 0);
                }
            }
            return;
        }
        void Chart(in Draw q, float y, string n, float v, float[] hist, int at, uint col, string extra)
        {
            float w = q.W - p * 2, h = 74 * s; c.Text(n, p, y + 14 * s, 14 * s, Theme.InkSecondary, 2); c.TextT(Pct(v), q.W - p, y + 14 * s, 15 * s, Theme.InkPrimary, 2, 2); if (extra != "") c.TextT(extra, q.W / 2 + 10 * s, y + 14 * s, 12.5f * s, Theme.InkMuted, 1, 1);
            float bw = w / hist.Length; for (int i = 0; i < hist.Length; i++) { float k = MathF.Max(.03f, hist[(at + i) % hist.Length]) * h; c.Grad(p + i * bw, y + 24 * s + h - k, MathF.Max(1.5f, bw - 2 * s), k, 2 * s, Col.A(col, .35f + .65f * i / hist.Length), Col.A(col, .12f + .2f * i / hist.Length), 90); }
        }
        Chart(d, p, all[0].n, m.Cpu, m.CpuH, m.HistAt, a2, m.CpuT > 0 ? m.CpuT + "°" : ""); Chart(d, p + 112 * s, all[1].n, m.Gpu, m.GpuH, m.HistAt, b2, m.GpuT > 0 ? m.GpuT + "°" : "");
        void Bar(in Draw q, float y, string n, float v, string t, uint a, uint b) { float w = q.W - p * 2; c.Text(n, p, y, 13 * s, Theme.InkSecondary, 2); c.TextT(t, q.W - p, y, 13 * s, Theme.InkPrimary, 1, 2); c.Rect(p, y + 8 * s, w, 7 * s, 3.5f * s, Theme.BgSurfacePressed); c.Grad(p, y + 8 * s, MathF.Max(7 * s, w * Math.Clamp(v, 0, 1)), 7 * s, 3.5f * s, a, b, 0); }
        Bar(d, p + 240 * s, all[2].n, m.Ram, $"{m.RamGb:0.0} / {m.RamAll:0} GB".Replace(',', '.'), all[2].a, all[2].b); Bar(d, p + 280 * s, all[3].n, m.Disk, $"{m.DiskGb:0} / {m.DiskAll:0} GB", all[3].a, all[3].b);
    }
}

sealed class Bat : Widget
{
    public Bat() { Key = "bat"; Ua = "Батареї"; En = "Batteries"; Icon = Ico.Battery; Sizes = new[] { (1, 1), (2, 1), (2, 2) }; }
    static uint Level(int v, bool ch) => v < 0 ? Theme.InkMuted : ch || v > 45 ? Theme.StatusOk : v > 20 ? Theme.StatusWarn : Theme.StatusError;
    public override (float w, float h) PeekSize(in Draw d) => d.Data.Bats.Count == 0 ? (0, 0) : (340, 60 + Math.Min(8, d.Data.Bats.Count) * 52 + (d.App.Desk.Shell.Tasks != null ? 52 : 6));
    /// <summary>every device, with its level in words</summary>
    public override void Peek(in Draw d)
    {
        Canvas c = d.C; float s = d.S, p = 20 * s, y = p + 46 * s; var l = d.Data.Bats; c.Text(d.T("Батареї", "Batteries"), p, p + 18 * s, 18 * s, Theme.InkPrimary, 2);
        for (int i = 0; i < l.Count && i < 8; i++)
        {
            Dev b = l[i]; uint q = Level(b.P, b.Ch); float x = p + 44 * s, w = d.W - x - p - 56 * s;
            c.Dot(p + 16 * s, y + 18 * s, 17 * s, Col.A(q, .16f)); c.Icon(b.Icon, p + 5 * s, y + 7 * s, 22 * s, Col.Mix(q, Theme.InkPrimary, .55f));
            c.Text(b.N, x, y + 14 * s, 14.5f * s, Theme.InkPrimary, 2, 0, w + 40 * s);
            string st = b.Ch ? d.T("заряджається", "charging") : b.P < 0 ? d.T("рівень невідомий", "level unknown") : b.P <= 20 ? d.T("час зарядити", "charge it soon") : d.T("працює від батареї", "on battery");
            c.Text(st, x, y + 33 * s, 12 * s, Theme.InkMuted, 1, 0, w);
            c.TextT(b.P < 0 ? "–" : b.P + "%", d.W - p, y + 24 * s, 18 * s, Theme.InkPrimary, 2, 2);
            c.Rect(x, y + 42 * s, d.W - x - p, 4 * s, 2 * s, Theme.BgSurfacePressed); if (b.P > 0) c.Rect(x, y + 42 * s, MathF.Max(4 * s, (d.W - x - p) * b.P / 100), 4 * s, 2 * s, q);
            y += 52 * s;
        }
        TaskSys ts = d.App.Desk.Shell.Tasks; if (ts == null) return;
        float bw = d.W - p * 2, h = d.Ui.Button(c, "pkbt", p, y + 6 * s, bw, 34 * s, () => ts.Open("bt"));
        c.Rect(p, y + 6 * s, bw, 34 * s, 17 * s, Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, h)); c.Text(d.T("Налаштування Bluetooth", "Bluetooth settings"), d.W / 2, y + 28 * s, 13 * s, Theme.InkPrimary, 2, 1);
    }
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; float p = Pad(d), s = d.S; var l = d.Data.Bats;
        if (l.Count == 0) { TaskSys ts = d.App.Desk.Shell.Tasks; d.Empty("batbt", Ico.Battery, d.T("Немає пристроїв з батареєю", "No devices with a battery"), d.T("Підключити Bluetooth", "Connect Bluetooth"), ts == null ? null : () => ts.Open("bt")); return; }
        if (d.Bw == 1)
        {
            int n = Math.Min(4, l.Count); bool one = n == 1; for (int i = 0; i < n; i++)
            {
                float cx = one ? d.W / 2 : d.W * (i % 2 == 0 ? .28f : .72f), cy = one ? d.H / 2 : n == 2 ? d.H / 2 : d.H * (i < 2 ? .28f : .72f), r = (one ? 52 : 31) * s; var b = l[i]; uint q = Level(b.P, b.Ch); d.Ring(cx, cy, r, r * .2f, b.P / 100f, q, Col.Mix(q, Theme.InkPrimary, .3f));
                float k = one ? 30 * s : 18 * s; if (b.Ch) c.Icon(Ico.Bolt, cx - 6 * s, cy - r - 4 * s, 12 * s, Theme.InkPrimary); c.Icon(b.Icon, cx - k / 2, cy - k / 2 - (one ? 8 : 4) * s, k, Theme.InkPrimary); c.TextT(b.P < 0 ? "–" : b.P.ToString(), cx, cy + (one ? 25 : 14) * s, (one ? 18 : 11) * s, Theme.InkPrimary, 2, 1);
            }
            return;
        }
        float top = 0;
        if (d.Bh > 1)   // the tall card: a heading (what it is, how many devices), the list right under it instead of floating in the middle
        {
            uint hc = Col.Mix(d.A, Theme.InkPrimary, .45f); c.Icon(Ico.Battery, p, p + 1 * s, 16 * s, hc); c.Text(d.T("Батареї", "Batteries"), p + 23 * s, p + 13 * s, 14 * s, hc, 2);
            c.TextT(l.Count.ToString(), d.W - p, p + 13 * s, 14 * s, Theme.InkMuted, 2, 2); top = 30 * s;
        }
        int rows = Math.Min(l.Count, d.Bh == 1 ? 3 : 7); float rh = MathF.Min(52 * s, (d.H - p * 2 - top) / rows), y0 = d.Bh > 1 ? p + top + 4 * s : (d.H - rh * rows) / 2;
        for (int i = 0; i < rows; i++)
        {
            var b = l[i]; float y = y0 + rh * (i + .5f), x = p + 34 * s, w = d.W - x - p - 50 * s; uint q = Level(b.P, b.Ch); c.Icon(b.Icon, p, y - 10 * s, 20 * s, Theme.InkPrimary); c.Text(b.N, x, y - 2 * s, 14 * s, Theme.InkPrimary, 1, 0, w); c.Rect(x, y + 6 * s, w, 5 * s, 2.5f * s, Theme.BgSurfacePressed);
            if (b.P > 0) c.Rect(x, y + 6 * s, MathF.Max(5 * s, w * b.P / 100), 5 * s, 2.5f * s, q); c.TextT(b.P < 0 ? "–" : b.P + "%", d.W - p, y + 6 * s, 15 * s, Theme.InkPrimary, 2, 2); if (b.Ch) c.Icon(Ico.Bolt, x + w - 12 * s, y - 14 * s, 12 * s, q);
        }
    }
}

sealed class Timer : Widget
{
    public Timer() { Key = "timer"; Ua = "Таймер"; En = "Timer"; Sizes = new[] { (1, 1), (2, 1) }; }
    public override bool Live(Config c, Data d, int s) => d.TimerOn || d.TimerRing;
    public override bool Wheel(Data d, int n) { if (d.TimerOn) return false; d.TimerSet(Math.Clamp(d.TimerAll + n * 60, 60, 5 * 3600)); return true; }
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; Data m = d.Data; float s = d.S, p = Pad(d), r = 56 * s, cx = d.Bw == 1 ? d.W / 2 : p + r + 4 * s, cy = d.Bw == 1 ? d.H / 2 - 8 * s : d.H / 2; double left = m.TimerLeft; bool ring = m.TimerRing;
        d.Ring(cx, cy, r, 7 * s, ring ? 1 : (float)(left / Math.Max(1, m.TimerAll)), ring ? Theme.StatusError : d.A, ring ? Col.Mix(Theme.StatusError, Theme.InkPrimary, .3f) : d.B); c.TextT(ring ? d.T("Час!", "Time!") : Span(Math.Ceiling(left)), cx, cy + (d.Bw == 1 ? 2 : 9) * s, (left >= 3600 ? 20 : 26) * s, Theme.InkPrimary, 2, 1);
        float by = d.Bw == 1 ? cy + 22 * s : d.H - p - 22 * s, bx = d.Bw == 1 ? cx : cx + r + 46 * s; string go = m.TimerOn ? Ico.Pause : Ico.Play;
        if (d.Bw == 1) { d.Btn("tmgo", ring ? Ico.Check : go, bx - (m.TimerOn || left < m.TimerAll ? 15 * s : 0), by, 12 * s, m.TimerGo, true); if (m.TimerOn || left < m.TimerAll && !ring) d.Btn("tmre", Ico.Reset, bx + 15 * s, by, 12 * s, m.TimerReset); return; }
        d.Btn("tmgo", ring ? Ico.Check : go, bx, by, 21 * s, m.TimerGo, true); d.Btn("tmre", Ico.Reset, bx + 50 * s, by, 17 * s, m.TimerReset);
        int[] q = { 5, 10, 15, 25, 45, 60 }; float x0 = cx + r + 24 * s, cw = (d.W - x0 - p + 6 * s) / 3;
        for (int i = 0; i < 6; i++) { int v = q[i]; float x = x0 + i % 3 * cw, y = p + i / 3 * 34 * s, w = cw - 6 * s, h = d.Ui.Button(c, "tq" + v, x, y, w, 28 * s, () => m.TimerSet(v * 60)); bool on = (int)m.TimerAll == v * 60; uint bg = on ? d.A : Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, h); c.Rect(x, y, w, 28 * s, 14 * s, bg); c.Text(v == 60 ? d.T("1 год", "1 h") : v + d.T(" хв", " min"), x + w / 2, y + 19 * s, 13 * s, on ? Theme.InkOn(bg) : Theme.InkPrimary, 2, 1, w - 4 * s); }
    }
}

sealed class Tasks : Widget
{
    public Tasks() { Key = "tasks"; Ua = "Задачі"; En = "Tasks"; Sizes = new[] { (2, 1), (1, 1), (2, 2) }; }
    public override bool Live(Config c, Data d, int s) => false;
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; Config f = d.App.C; App app = d.App; float p = Pad(d), s = d.S, y = p + 34 * s, rh = 28 * s; int left = 0; foreach (bool b in f.Done) if (!b) left++;
        c.Text(d.T("Задачі", "Tasks"), p, p + 14 * s, 16 * s, Theme.InkPrimary, 2); if (f.Tasks.Count > 0) c.TextT(left.ToString(), p + c.Measure(d.T("Задачі", "Tasks"), 16 * s, 2) + 9 * s, p + 14 * s, 15 * s, Col.Mix(d.A, Theme.InkPrimary, .4f), 2);
        d.Btn("tadd", Ico.Plus, d.W - p - 9 * s, p + 8 * s, 14 * s, () => app.Desk.Panel.Show("tasks"));
        if (f.Tasks.Count == 0) { d.Empty("taddc", Ico.Check, d.T("Список порожній", "The list is empty"), d.T("Додати задачу", "Add a task"), () => app.Desk.Panel.Show("tasks"), true); return; }
        int n = (int)((d.H - y - p * .5f) / rh); var order = new List<int>(); for (int k = 0; k < 2; k++) for (int i = 0; i < f.Tasks.Count; i++) if (f.Done[i] == (k == 1)) order.Add(i);
        for (int r = 0; r < order.Count && r < n; r++)
        {
            int i = order[r]; float ry = y + r * rh, cy = ry + rh / 2, h = d.Ui.Button(c, "tk" + i, p - 6, ry, d.W - p * 2 + 12, rh, () => { if (i < f.Done.Count) { f.Done[i] = !f.Done[i]; app.Save(); } }); bool on = f.Done[i]; float cr = 8.5f * s;
            if (on) { c.Dot(p + cr, cy, cr, d.A); c.Icon(Ico.Check, p + cr - 6 * s, cy - 6 * s, 12 * s, Theme.InkOn(d.A)); } else c.Line(p, cy - cr, cr * 2, cr * 2, cr, 1.8f * s, Col.A(Theme.InkSecondary, .5f + h * .4f));
            c.Text(f.Tasks[i], p + cr * 2 + 10 * s, cy + 5 * s, 14 * s, on ? Theme.InkMuted : Theme.InkPrimary, 1, 0, d.W - p * 2 - cr * 2 - 10 * s);
        }
    }
}

sealed class Note : Widget
{
    public Note() { Key = "note"; Ua = "Нотатка"; En = "Note"; Sizes = new[] { (2, 1), (1, 1), (2, 2) }; }
    public override bool Live(Config c, Data d, int s) => false;
    /// <summary>breaks a text into lines of this width</summary>
    public static List<string> Wrap(Canvas c, string t, float size, float w)
    {
        var o = new List<string>();
        foreach (string para in t.Replace("\r", "").Split('\n'))
        {
            string line = ""; foreach (string word in para.Split(' ')) { string n = line == "" ? word : line + " " + word; if (line != "" && c.Measure(n, size) > w) { o.Add(line); line = word; } else line = n; }
            o.Add(line);
        }
        return o;
    }
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; App app = d.App; float p = Pad(d), s = d.S; float h = d.Ui.Button(c, "note", 0, 0, d.W, d.H, () => app.Desk.Panel.Show("note"));
        if (app.C.Note.Trim() == "") { d.Empty("notew", Ico.Pen, d.T("Нотатка порожня", "The note is empty"), d.T("Написати", "Write"), () => app.Desk.Panel.Show("note"), true); return; }
        // a heading like the other widgets (what it is), then the text on faint ruled lines: as big as the card allows, short notes read from afar
        uint hc = Col.Mix(d.A, Theme.InkPrimary, .45f); c.Icon(Ico.Pen, p, p + 1 * s, 15 * s, hc); c.Text(d.T("Нотатка", "Note"), p + 21 * s, p + 13 * s, 14 * s, hc, 2);
        float top = p + 30 * s, room = d.H - top - p * .6f, w = d.W - p * 2; List<string> lines = null; float fs = 14 * s, lh = 0;
        foreach (float k in new[] { 22f, 19f, 16.5f, 14.5f, 13f })
        {
            fs = k * s; lh = fs * 1.45f; lines = Wrap(c, app.C.Note.Trim(), fs, w); if (lines.Count * lh <= room) break;
        }
        int n = Math.Max(1, (int)(room / lh)); float y = top;
        for (int i = 0; i < lines.Count && i < n; i++)
        {
            string l = lines[i]; if (i == n - 1 && lines.Count > n) l = l.TrimEnd() + "…";
            c.Text(l, p, y + fs, fs, Theme.InkPrimary, 1, 0, w); c.Rect(p, y + lh - 2 * s, w, 1, .5f, Col.A(Theme.BorderSubtle, 1f + h * .5f)); y += lh;
        }
        while (y + lh <= d.H - p * .6f) { c.Rect(p, y + lh - 2 * s, w, 1, .5f, Theme.BorderSubtle); y += lh; }   // the rest of the page is ruled too: a notepad, not an empty box
    }
}
