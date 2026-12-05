using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>what a widget gets when it draws itself: W x H logical pixels, Bw x Bh blocks, S = size of a block against the usual one, A and B = the colours</summary>
struct Draw
{
    public Canvas C; public Ui Ui; public App App; public Data Data; public float W, H, S, Hover; public int Bw, Bh, Style; public uint A, B;
    public readonly string T(string uk, string en) => App.C.En ? en : uk;
    /// <summary>a round button with an icon</summary>
    public readonly void Btn(string id, string ico, float cx, float cy, float r, Action f, bool strong = false)
    {
        float h = Ui.Button(C, id, cx - r, cy - r, r * 2, r * 2, f); C.Dot(cx, cy, r, strong ? Col.Mix(0xF0FFFFFF, Col.White, h) : Col.A(Col.White, .1f + h * .16f)); float i = r * 1.05f; C.Icon(ico, cx - i / 2, cy - i / 2, i, strong ? 0xFF151821 : Col.White);
    }
    public readonly void Ring(float cx, float cy, float r, float w, float v, uint a, uint b) { C.Ring(cx, cy, r, w, 0, 1, 0x26FFFFFF, 0x26FFFFFF); C.Ring(cx, cy, r, w, 0, Math.Clamp(v, 0, 1), a, b); }
}

abstract class Widget
{
    public string Key, Ua, En; public (int w, int h)[] Sizes; public bool Card = true; public string Icon = Ico.Grid;
    public abstract void Draw(in Draw d);
    /// <summary>asked every second: does the picture change by itself?</summary>
    public virtual bool Live(Config c, Data d, int second) => second == 0;
    public virtual bool Wheel(Data d, int n) => false;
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
    protected static float Pad(in Draw d) => 18 * d.S;
}

sealed class Clock : Widget
{
    public Clock() { Key = "clock"; Ua = "Годинник"; En = "Clock"; Card = false; Sizes = new[] { (4, 1), (3, 1), (2, 1), (4, 2) }; }
    public override bool Live(Config c, Data d, int s) => c.Sec || s == 0;
    /// <summary>the size is worked out from the widest time of this shape ("12:34" -> "00:00"), so it does not grow and shrink with the time</summary>
    static string Wide(string s) => new string(Array.ConvertAll(s.ToCharArray(), ch => char.IsDigit(ch) ? '0' : ch));
    public override void Draw(in Draw d)
    {
        DateTime t = DateTime.Now; Config cf = d.App.C; string s = Time(cf, t); if (cf.Sec) s += t.Second.ToString(":00"); string date = DateText(cf.En, t); Canvas c = d.C; float x = d.W / 2;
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
            c.Text(date, x, dy + 1.5f, ds, 0x50000000, 2, 1, d.W); c.Text(date, x, dy, ds, 0xE8FFFFFF, 2, 1, d.W);
            c.TextT(s, x, y + 3, size, 0x38000000, 2, 1, -size * .02f); c.TextT(s, x, y, size, 0xFAFFFFFF, 2, 1, -size * .02f, Col.A(Col.Mix(d.A, Col.White, .55f), .92f));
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
            if (d.Style == 3) { if (h || d.Bw > 1) c.Dot(cx + s * (r - 4 * k), cy + o * (r - 4 * k), (h ? 2.6f : 1.2f) * k, h ? (i == 0 ? Look.Red : 0xE8FFFFFF) : 0x58FFFFFF); continue; }   // Nothing: dots instead of lines
            if (h || d.Bw > 1) c.Hand(cx + s * (r - (h ? 7 : 4) * k), cy + o * (r - (h ? 7 : 4) * k), cx + s * r, cy + o * r, (h ? 2.6f : 1.3f) * k, h ? 0xD8FFFFFF : 0x60FFFFFF);
            if (h && d.Bw > 1) c.Text((i == 0 ? 12 : i / 5).ToString(), cx + s * (r - 20 * k), cy + o * (r - 20 * k) + 5 * k, 14 * k, 0xE8FFFFFF, 2, 1);
        }
        void H(float turn, float len, float w, uint col, float back = 0) { float a = turn * MathF.Tau, s = MathF.Sin(a), o = -MathF.Cos(a); c.Hand(cx - s * back, cy - o * back, cx + s * len, cy + o * len, w, col); }
        float m = t.Minute + t.Second / 60f, hr = t.Hour % 12 + m / 60; H(hr / 12, r * .5f, 6.4f * k, Col.White); H(m / 60, r * .76f, 4.4f * k, Col.White); H(t.Second / 60f, r * .84f, 1.7f * k, d.A, r * .16f); c.Dot(cx, cy, 4.6f * k, d.A); c.Dot(cx, cy, 1.8f * k, 0xFF151821);
    }
}

sealed class Cal : Widget
{
    public Cal() { Key = "cal"; Ua = "Календар"; En = "Calendar"; Sizes = new[] { (1, 1), (2, 1), (2, 2) }; }
    public override bool Live(Config c, Data d, int s) => s == 0 && DateTime.Now.Minute == 0;
    public override void Draw(in Draw d)
    {
        DateTime t = DateTime.Now; bool en = d.App.C.En; float p = Pad(d), s = d.S; Canvas c = d.C;
        if (d.Bh == 1)
        {
            c.Text(Day(en, t), p, p + 13 * s, 14 * s, Col.Mix(d.A, Col.White, .35f), 2, 0, 136 * s);
            if (d.Style == 3) Look.Dots(c, t.Day.ToString(), p, p + 26 * s, 60 * s, Col.White); else c.Text(t.Day.ToString(), p - 3 * s, p + 84 * s, 74 * s, Col.White, d.Style == 1 ? 3 : d.Style == 2 ? 1 : 0);
            c.Text(Month(en, t), p, d.H - p - 2, 15 * s, 0xC8FFFFFF, 1);
            if (d.Bw > 1) Grid(d, t, 160 * s, p - 2 * s, d.W - 160 * s - p, d.H - p * 2 + 4 * s, false);
        }
        else { c.Text(Month(en, t), p + 4, p + 24 * s, 24 * s, Col.White, 2); c.Text(t.Year.ToString(), d.W - p - 4, p + 24 * s, 18 * s, 0x90FFFFFF, 1, 2); Grid(d, t, p, p + 44 * s, d.W - p * 2, d.H - p * 2 - 44 * s, true); }
    }
    static void Grid(in Draw d, DateTime t, float x, float y, float w, float h, bool big)
    {
        DateTime f = new(t.Year, t.Month, 1); int off = ((int)f.DayOfWeek + 6) % 7, n = DateTime.DaysInMonth(t.Year, t.Month), rows = (off + n + 6) / 7; float cw = w / 7, ch = h / (rows + 1), fs = MathF.Min(ch * .58f, big ? 19 * d.S : 12 * d.S);
        var marked = new HashSet<int>(); string ym = t.ToString("yyyy-MM-", System.Globalization.CultureInfo.InvariantCulture); foreach (Rem r in d.App.C.Rems) if (!r.Done && r.D.StartsWith(ym) && int.TryParse(r.D.AsSpan(8), out int dd)) marked.Add(dd);
        for (int i = 0; i < 7; i++) d.C.Text(Short(d.App.C.En, i), x + cw * (i + .5f), y + ch * .5f + fs * .34f, fs * .82f, i > 4 ? Col.A(Col.Mix(d.A, Col.White, .4f), .9f) : 0x88FFFFFF, 2, 1);
        for (int i = 0; i < n; i++)
        {
            int k = off + i; float cx = x + cw * (k % 7 + .5f), cy = y + ch * (k / 7 + 1.5f); bool now = i + 1 == t.Day;
            if (now) d.C.Dot(cx, cy, MathF.Min(cw, ch) * .5f, Col.Mix(d.A, Col.White, .12f));
            d.C.Text((i + 1).ToString(), cx, cy + fs * .36f, fs, now ? (Col.Lum(d.A) > .55f ? 0xFF11141C : Col.White) : k % 7 > 4 ? 0x90FFFFFF : 0xE8FFFFFF, now ? 3 : 1, 1);
            if (marked.Contains(i + 1)) d.C.Dot(cx, cy + MathF.Min(cw, ch) * .5f - 1.5f * d.S, 1.8f * d.S, now ? Col.White : Col.Mix(d.A, Col.White, .45f));   // a reminder on this day
        }
    }
}

sealed class Now : Widget
{
    public Now() { Key = "now"; Ua = "Плеєр"; En = "Player"; Sizes = new[] { (2, 1), (1, 1), (2, 2) }; }
    public override bool Live(Config c, Data d, int s) => d.Playing;
    public override void Draw(in Draw d)
    {
        // a player that is always a player: with nothing playing it keeps its buttons (play wakes the last program that played) and says what to do
        Canvas c = d.C; Data m = d.Data; float p = Pad(d), s = d.S; uint art = m.Art(); bool none = string.IsNullOrEmpty(m.Title);
        string title = none ? d.T("Нічого не грає", "Nothing is playing") : m.Title, artist = none ? d.T("Увімкни музику будь-де, кнопки тут", "Play music anywhere, control it here") : m.Artist;
        float prog = m.Len > 0 ? (float)(m.PosNow / m.Len) : 0; Data dt = m;
        void Cover(float x, float y, float sz, float r) { if (art != 0) c.Image(art, x, y, sz, sz, r); else { c.Grad(x, y, sz, sz, r, 0x50FFFFFF, 0x20FFFFFF, 90); c.Icon(Ico.Music, x + sz * .3f, y + sz * .3f, sz * .4f, 0xB0FFFFFF); } }
        void Bar(in Draw q, float x, float y, float w)
        {
            float h = q.Ui.Button(c, "nowbar", x, y - 8, w, 16, null, dt.Len > 0 ? (a, b) => dt.Seek(a * dt.Len) : null), t = 4 + h * 2; c.Rect(x, y - t / 2, w, t, t / 2, 0x30FFFFFF); c.Rect(x, y - t / 2, MathF.Max(t, w * prog), t, t / 2, 0xE8FFFFFF);
        }
        string play = m.Playing ? Ico.Pause : Ico.Play;
        if (d.Bw == 1)
        {
            if (art != 0) { c.Image(art, 0, 0, d.W, d.H, d.S * 172 * .17f); c.Grad(0, 0, d.W, d.H, d.S * 172 * .17f, 0x20000000, 0xD0000000, 90); }
            else c.Icon(Ico.Music, p, p, 22 * s, 0x90FFFFFF);
            d.Btn("nowp", play, d.W - p - 16 * s, p + 16 * s, 18 * s, () => dt.Cmd("play"), true); c.Text(title, p, d.H - p - 20 * s, 15 * s, Col.White, 2, 0, d.W - p * 2); c.Text(none ? d.T("Плеєр", "Player") : artist, p, d.H - p - 1 * s, 12.5f * s, 0xC0FFFFFF, 1, 0, d.W - p * 2);
            if (!none) Bar(d, p, d.H - p * .45f, d.W - p * 2);
            return;
        }
        if (d.Bh == 1)
        {
            float a = d.H - p * 2, x = p + a + 16 * s, w = d.W - x - p; Cover(p, p, a, 16 * s); c.Text(title, x, p + 20 * s, 17 * s, none ? 0xC8FFFFFF : Col.White, 2, 0, w); c.Text(artist, x, p + 41 * s, 13.5f * s, 0xB8FFFFFF, 1, 0, w); Bar(d, x, p + 64 * s, w);
            if (m.Len > 0) { c.Text(Span(m.PosNow), x, p + 82 * s, 11 * s, 0x90FFFFFF, 1); c.Text(Span(m.Len), x + w, p + 82 * s, 11 * s, 0x90FFFFFF, 1, 2); }
            float cx = x + w / 2, cy = d.H - p - 22 * s; d.Btn("nowa", Ico.Prev, cx - 52 * s, cy, 17 * s, () => dt.Cmd("prev")); d.Btn("nowp", play, cx, cy, 22 * s, () => dt.Cmd("play"), true); d.Btn("nown", Ico.Next, cx + 52 * s, cy, 17 * s, () => dt.Cmd("next"));
        }
        else
        {
            TaskSys ts = d.App.Desk.Shell.Tasks; bool vol = ts != null && ts.Vol >= 0;   // the system volume under the buttons, when the dock's sound data is there
            float a = d.H - p * 2 - (vol ? 160 : 128) * s, x = (d.W - a) / 2, y = p + a, w = d.W - p * 2; Cover(x, p, a, 20 * s); c.Text(title, d.W / 2, y + 30 * s, 19 * s, none ? 0xC8FFFFFF : Col.White, 2, 1, w); c.Text(artist, d.W / 2, y + 51 * s, 14 * s, 0xB8FFFFFF, 1, 1, w); Bar(d, p, y + 70 * s, w);
            if (m.Len > 0) { c.Text(Span(m.PosNow), p, y + 88 * s, 11.5f * s, 0x90FFFFFF, 1); c.Text(Span(m.Len), d.W - p, y + 88 * s, 11.5f * s, 0x90FFFFFF, 1, 2); }
            float cx = d.W / 2, cy = d.H - p - (vol ? 52 : 20) * s; d.Btn("nowa", Ico.Prev, cx - 60 * s, cy, 19 * s, () => dt.Cmd("prev")); d.Btn("nowp", play, cx, cy, 25 * s, () => dt.Cmd("play"), true); d.Btn("nown", Ico.Next, cx + 60 * s, cy, 19 * s, () => dt.Cmd("next"));
            if (vol)
            {
                float vy = d.H - p - 8 * s, vx = p + 26 * s, vw = w - 26 * s, v = ts.Mute ? 0 : Math.Clamp(ts.Vol, 0, 1); App app = d.App;
                c.Icon(ts.Mute || v == 0 ? Ico.Mute : Ico.Vol, p - 2 * s, vy - 9 * s, 18 * s, 0xB0FFFFFF);
                float h = d.Ui.Button(c, "nowvol", vx - 6 * s, vy - 10 * s, vw + 12 * s, 20 * s, null, (fx, fy) => { ts.SetVol(Math.Clamp((fx * (vw + 12 * s) - 6 * s) / vw, 0, 1)); if (ts.Mute) ts.SetMute(false); app.Changed(); }), t = 4 * s + h * 2 * s;
                c.Rect(vx, vy - t / 2, vw, t, t / 2, 0x30FFFFFF); c.Rect(vx, vy - t / 2, MathF.Max(t, vw * v), t, t / 2, Col.Mix(d.A, Col.White, .5f));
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
        Canvas c = d.C; Data m = d.Data; float p = Pad(d), s = d.S; uint a2 = Col.Mix(d.A, Col.White, .35f), b2 = Col.Mix(d.B, Col.White, .35f), g = 0xFF7CE7B4; string P(float v) => v < 0 ? "–" : ((int)(v * 100 + .5f)).ToString();
        var all = new (string n, float v, uint a, uint b)[] { (d.T("ЦП", "CPU"), m.Cpu, d.A, a2), (d.T("Відео", "GPU"), m.Gpu, d.B, b2), (d.Bw == 1 ? d.T("ОЗП", "RAM") : d.T("Пам’ять", "RAM"), m.Ram, g, 0xFFB9F5DA), (d.T("Диск", "Disk"), m.Disk, 0xFFFFC46B, 0xFFFFE2B4) };
        if (d.Bw == 1)
        {
            float cx = d.W / 2, cy = d.H / 2 - 6 * s; for (int i = 0; i < 3; i++) d.Ring(cx, cy, (58 - i * 15) * s, 10.5f * s, all[i].v, all[i].a, all[i].b);
            for (int i = 0; i < 3; i++)   // each ring says what it is: "ЦП 37" in the ring's colour, not a bare number
            {
                float x = d.W * (.19f + i * .31f), fs = 10.5f * s; string n = all[i].n, t = P(all[i].v); float wn = c.Measure(n, fs, 1), w = wn + 4 * s + c.Measure(t, fs, 2), x0 = x - w / 2;
                c.Text(n, x0, d.H - 9 * s, fs, Col.A(Col.Mix(all[i].a, Col.White, .45f), .95f), 1); c.Text(t, x0 + wn + 4 * s, d.H - 9 * s, fs, Col.White, 2);
            }
            return;
        }
        if (d.Bh == 1)
        {
            for (int i = 0; i < 4; i++) { float cx = d.W * (i + .5f) / 4 + (1.5f - i) * 4 * s, cy = d.H / 2 - 12 * s; d.Ring(cx, cy, 33 * s, 7 * s, all[i].v, all[i].a, all[i].b); c.Text(P(all[i].v), cx, cy + 7 * s, 19 * s, Col.White, 2, 1); c.Text(all[i].n, cx, cy + 56 * s, 12.5f * s, 0xB0FFFFFF, 1, 1); }
            return;
        }
        void Chart(in Draw q, float y, string n, float v, float[] hist, int at, uint col, string extra)
        {
            float w = q.W - p * 2, h = 74 * s; c.Text(n, p, y + 14 * s, 14 * s, 0xC0FFFFFF, 2); c.Text(P(v) + " %", q.W - p, y + 14 * s, 15 * s, Col.White, 2, 2); if (extra != "") c.Text(extra, q.W / 2 + 10 * s, y + 14 * s, 12.5f * s, 0x90FFFFFF, 1, 1);
            float bw = w / hist.Length; for (int i = 0; i < hist.Length; i++) { float k = MathF.Max(.03f, hist[(at + i) % hist.Length]) * h; c.Grad(p + i * bw, y + 24 * s + h - k, MathF.Max(1.5f, bw - 2 * s), k, 2 * s, Col.A(col, .35f + .65f * i / hist.Length), Col.A(col, .12f + .2f * i / hist.Length), 90); }
        }
        Chart(d, p, all[0].n, m.Cpu, m.CpuH, m.HistAt, a2, m.CpuT > 0 ? m.CpuT + "°" : ""); Chart(d, p + 112 * s, all[1].n, m.Gpu, m.GpuH, m.HistAt, b2, m.GpuT > 0 ? m.GpuT + "°" : "");
        void Bar(in Draw q, float y, string n, float v, string t, uint a, uint b) { float w = q.W - p * 2; c.Text(n, p, y, 13 * s, 0xC0FFFFFF, 2); c.Text(t, q.W - p, y, 13 * s, 0xE8FFFFFF, 1, 2); c.Rect(p, y + 8 * s, w, 7 * s, 3.5f * s, 0x26FFFFFF); c.Grad(p, y + 8 * s, MathF.Max(7 * s, w * Math.Clamp(v, 0, 1)), 7 * s, 3.5f * s, a, b, 0); }
        Bar(d, p + 240 * s, all[2].n, m.Ram, $"{m.RamGb:0.0} / {m.RamAll:0} GB".Replace(',', '.'), all[2].a, all[2].b); Bar(d, p + 280 * s, all[3].n, m.Disk, $"{m.DiskGb:0} / {m.DiskAll:0} GB", all[3].a, all[3].b);
    }
}

sealed class Bat : Widget
{
    public Bat() { Key = "bat"; Ua = "Батареї"; En = "Batteries"; Sizes = new[] { (1, 1), (2, 1), (2, 2) }; }
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; float p = Pad(d), s = d.S; var l = d.Data.Bats; uint Cl(int v, bool ch) => v < 0 ? 0xFF9AA4B8 : ch || v > 45 ? 0xFF5FE39A : v > 20 ? 0xFFFFC857 : 0xFFFF6B6B;
        if (l.Count == 0) { c.Icon(Ico.Bolt, d.W / 2 - 15 * s, d.H / 2 - 30 * s, 30 * s, 0x90FFFFFF); c.Text(d.T("Немає пристроїв", "No devices"), d.W / 2, d.H / 2 + 26 * s, 13.5f * s, 0xB0FFFFFF, 1, 1, d.W - p * 2); return; }
        if (d.Bw == 1)
        {
            int n = Math.Min(4, l.Count); bool one = n == 1; for (int i = 0; i < n; i++)
            {
                float cx = one ? d.W / 2 : d.W * (i % 2 == 0 ? .28f : .72f), cy = one ? d.H / 2 : n == 2 ? d.H / 2 : d.H * (i < 2 ? .28f : .72f), r = (one ? 52 : 31) * s; var b = l[i]; uint q = Cl(b.P, b.Ch); d.Ring(cx, cy, r, r * .2f, b.P / 100f, q, Col.Mix(q, Col.White, .3f));
                float k = one ? 30 * s : 18 * s; if (b.Ch) c.Icon(Ico.Bolt, cx - 6 * s, cy - r - 4 * s, 12 * s, Col.White); c.Icon(b.Icon, cx - k / 2, cy - k / 2 - (one ? 8 : 4) * s, k, 0xE8FFFFFF); c.Text(b.P < 0 ? "–" : b.P.ToString(), cx, cy + (one ? 25 : 14) * s, (one ? 18 : 11) * s, 0xE0FFFFFF, 2, 1);
            }
            return;
        }
        int rows = Math.Min(l.Count, d.Bh == 1 ? 3 : 7); float rh = MathF.Min(52 * s, (d.H - p * 2) / rows), y0 = (d.H - rh * rows) / 2;
        for (int i = 0; i < rows; i++)
        {
            var b = l[i]; float y = y0 + rh * (i + .5f), x = p + 34 * s, w = d.W - x - p - 50 * s; uint q = Cl(b.P, b.Ch); c.Icon(b.Icon, p, y - 10 * s, 20 * s, 0xD8FFFFFF); c.Text(b.N, x, y - 2 * s, 14 * s, Col.White, 1, 0, w); c.Rect(x, y + 6 * s, w, 5 * s, 2.5f * s, 0x26FFFFFF);
            if (b.P > 0) c.Rect(x, y + 6 * s, MathF.Max(5 * s, w * b.P / 100), 5 * s, 2.5f * s, q); c.Text(b.P < 0 ? "–" : b.P + "%", d.W - p, y + 6 * s, 15 * s, Col.White, 2, 2); if (b.Ch) c.Icon(Ico.Bolt, x + w - 12 * s, y - 14 * s, 12 * s, q);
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
        d.Ring(cx, cy, r, 7 * s, ring ? 1 : (float)(left / Math.Max(1, m.TimerAll)), ring ? 0xFFFF6B6B : d.A, ring ? 0xFFFFA08A : d.B); c.Text(ring ? d.T("Час!", "Time!") : Span(Math.Ceiling(left)), cx, cy + (d.Bw == 1 ? 2 : 9) * s, (left >= 3600 ? 20 : 26) * s, Col.White, 2, 1);
        float by = d.Bw == 1 ? cy + 22 * s : d.H - p - 22 * s, bx = d.Bw == 1 ? cx : cx + r + 46 * s; string go = m.TimerOn ? Ico.Pause : Ico.Play;
        if (d.Bw == 1) { d.Btn("tmgo", ring ? Ico.Check : go, bx - (m.TimerOn || left < m.TimerAll ? 15 * s : 0), by, 12 * s, m.TimerGo, true); if (m.TimerOn || left < m.TimerAll && !ring) d.Btn("tmre", Ico.Reset, bx + 15 * s, by, 12 * s, m.TimerReset); return; }
        d.Btn("tmgo", ring ? Ico.Check : go, bx, by, 21 * s, m.TimerGo, true); d.Btn("tmre", Ico.Reset, bx + 50 * s, by, 17 * s, m.TimerReset);
        int[] q = { 5, 10, 15, 25, 45, 60 }; float x0 = cx + r + 24 * s, cw = (d.W - x0 - p + 6 * s) / 3;
        for (int i = 0; i < 6; i++) { int v = q[i]; float x = x0 + i % 3 * cw, y = p + i / 3 * 34 * s, w = cw - 6 * s, h = d.Ui.Button(c, "tq" + v, x, y, w, 28 * s, () => m.TimerSet(v * 60)); bool on = (int)m.TimerAll == v * 60; c.Rect(x, y, w, 28 * s, 14 * s, on ? Col.A(d.A, .85f) : Col.A(Col.White, .1f + h * .14f)); c.Text(v.ToString(), x + w / 2, y + 19 * s, 14 * s, Col.White, 2, 1); }
    }
}

sealed class Tasks : Widget
{
    public Tasks() { Key = "tasks"; Ua = "Задачі"; En = "Tasks"; Sizes = new[] { (2, 1), (1, 1), (2, 2) }; }
    public override bool Live(Config c, Data d, int s) => false;
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; Config f = d.App.C; App app = d.App; float p = Pad(d), s = d.S, y = p + 34 * s, rh = 28 * s; int left = 0; foreach (bool b in f.Done) if (!b) left++;
        c.Text(d.T("Задачі", "Tasks"), p, p + 14 * s, 16 * s, Col.White, 2); if (f.Tasks.Count > 0) c.Text(left.ToString(), p + c.Measure(d.T("Задачі", "Tasks"), 16 * s, 2) + 9 * s, p + 14 * s, 15 * s, Col.Mix(d.A, Col.White, .4f), 2);
        d.Btn("tadd", Ico.Plus, d.W - p - 9 * s, p + 8 * s, 14 * s, () => app.Desk.Panel.Show("tasks"));
        if (f.Tasks.Count == 0) { c.Text(d.T("Немає задач", "No tasks"), d.W / 2, d.H / 2 + 14 * s, 13.5f * s, 0x90FFFFFF, 1, 1); return; }
        int n = (int)((d.H - y - p * .5f) / rh); var order = new List<int>(); for (int k = 0; k < 2; k++) for (int i = 0; i < f.Tasks.Count; i++) if (f.Done[i] == (k == 1)) order.Add(i);
        for (int r = 0; r < order.Count && r < n; r++)
        {
            int i = order[r]; float ry = y + r * rh, cy = ry + rh / 2, h = d.Ui.Button(c, "tk" + i, p - 6, ry, d.W - p * 2 + 12, rh, () => { if (i < f.Done.Count) { f.Done[i] = !f.Done[i]; app.Save(); } }); bool on = f.Done[i]; float cr = 8.5f * s;
            if (on) { c.Dot(p + cr, cy, cr, d.A); c.Icon(Ico.Check, p + cr - 6 * s, cy - 6 * s, 12 * s, Col.Lum(d.A) > .55f ? 0xFF11141C : Col.White); } else c.Line(p, cy - cr, cr * 2, cr * 2, cr, 1.8f * s, Col.A(Col.White, .5f + h * .4f));
            c.Text(f.Tasks[i], p + cr * 2 + 10 * s, cy + 5 * s, 14 * s, on ? 0x80FFFFFF : 0xF0FFFFFF, 1, 0, d.W - p * 2 - cr * 2 - 10 * s);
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
        Canvas c = d.C; App app = d.App; float p = Pad(d), s = d.S, fs = 14.5f * s, lh = 21 * s, y = p + 14 * s; float h = d.Ui.Button(c, "note", 0, 0, d.W, d.H, () => app.Desk.Panel.Show("note"));
        if (app.C.Note.Trim() == "") { c.Icon(Ico.Pen, d.W / 2 - 13 * s, d.H / 2 - 28 * s, 26 * s, 0x90FFFFFF); c.Text(d.T("Натисни, щоб написати", "Click to write"), d.W / 2, d.H / 2 + 22 * s, 13.5f * s, Col.A(Col.White, .6f + h * .3f), 1, 1, d.W - p * 2); return; }
        foreach (string l in Wrap(c, app.C.Note, fs, d.W - p * 2)) { if (y > d.H - p * .7f) break; c.Text(l, p, y, fs, 0xF0FFFFFF, 1, 0, d.W - p * 2); y += lh; }
    }
}
