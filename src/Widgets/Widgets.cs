using System;
using System.Collections.Generic;
using System.Globalization;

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
    /// <summary>in the order of the settings and of the menu "add": what people look for first</summary>
    public static readonly Widget[] All = { new Clock(), new Face(), new Now(), new Pc(), new Bat(), new Weather(), new Note(), new Cal(), new Tasks(), new Rems(), new Timer(), new Act(), new AiW(), new Calc(), new Prog() };
    public static Widget Get(string k) { foreach (Widget w in All) if (w.Key == k) return w; return null; }

    protected static readonly string[] MU = { "січня", "лютого", "березня", "квітня", "травня", "червня", "липня", "серпня", "вересня", "жовтня", "листопада", "грудня" }, MN = { "Січень", "Лютий", "Березень", "Квітень", "Травень", "Червень", "Липень", "Серпень", "Вересень", "Жовтень", "Листопад", "Грудень" };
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

sealed class Face : Widget
{
    public Face() { Key = "face"; Ua = "Аналоговий годинник"; En = "Analog clock"; Sizes = new[] { (1, 1), (2, 2) }; }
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
        c.Text(Day(en, t), p, p + 14 * s, 13 * s, Col.Mix(d.A, Theme.InkPrimary, .4f), 2); c.TextT(t.Day + " " + (en ? Month(true, t).ToLowerInvariant() : MU[t.Month - 1]), p, p + 40 * s, 22 * s, Theme.InkPrimary, 2);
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

/// <summary>a task: its words, whether it is done and whether it is an important one (a star)</summary>
sealed class Todo { public string T = ""; public bool Done, Star; }

sealed class Tasks : Widget
{
    /// <summary>a new task: at the top of the list or at its end, as the user has set it</summary>
    public static Todo Add(Config c, string words) { var t = new Todo { T = words.Trim() }; c.Tasks.Insert(c.TaskLast ? c.Tasks.Count : 0, t); return t; }
    /// <summary>the numbers of the tasks in the order they are shown: the done ones below, in their own places or, on the desktop only, not at all (Config.TaskDone)</summary>
    public static List<int> Order(Config c, bool desktop = true)
    {
        var l = new List<int>(); for (int i = 0; i < c.Tasks.Count; i++) if (c.TaskDone == 1 || !c.Tasks[i].Done) l.Add(i);
        if (c.TaskDone == 0 || c.TaskDone == 2 && !desktop) for (int i = 0; i < c.Tasks.Count; i++) if (c.Tasks[i].Done) l.Add(i);
        return l;
    }
    /// <summary>the task shown at the place a goes to the place b (both as in the settings: with every done one)</summary>
    public static void Move(Config c, int a, int b) { var o = Order(c, false); Todo t = c.Tasks[o[a]]; c.Tasks.RemoveAt(o[a]); c.Tasks.Insert(o[b], t); }    public Tasks() { Key = "tasks"; Ua = "Задачі"; En = "Tasks"; Sizes = new[] { (2, 1), (1, 1), (2, 2) }; }
    public override bool Live(Config c, Data d, int s) => false;
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; Config f = d.App.C; App app = d.App; float p = Pad(d), s = d.S, y = p + 34 * s, rh = 28 * s; int left = 0; foreach (Todo t in f.Tasks) if (!t.Done) left++;
        c.Text(d.T("Задачі", "Tasks"), p, p + 14 * s, 16 * s, Theme.InkPrimary, 2); if (f.Tasks.Count > 0) c.TextT(left.ToString(), p + c.Measure(d.T("Задачі", "Tasks"), 16 * s, 2) + 9 * s, p + 14 * s, 15 * s, Col.Mix(d.A, Theme.InkPrimary, .4f), 2);
        d.Btn("tadd", Ico.Plus, d.W - p - 9 * s, p + 8 * s, 14 * s, () => app.Desk.Panel.Show("tasks"));
        var order = Order(f); if (order.Count == 0) { d.Empty("taddc", Ico.Check, f.Tasks.Count > 0 ? d.T("Усе зроблено", "All done") : d.T("Список порожній", "The list is empty"), d.T("Додати задачу", "Add a task"), () => app.Desk.Panel.Show("tasks"), true); return; }
        int n = (int)((d.H - y - p * .5f) / rh);
        for (int r = 0; r < order.Count && r < n; r++)
        {
            int i = order[r]; Todo it = f.Tasks[i]; float ry = y + r * rh, cy = ry + rh / 2, h = d.Ui.Button(c, "tk" + i, p - 6, ry, d.W - p * 2 + 12, rh, () => { it.Done = !it.Done; app.Save(); }); bool on = it.Done, star = it.Star && !on; float cr = 8.5f * s;
            if (on) { c.Dot(p + cr, cy, cr, d.A); c.Icon(Ico.Check, p + cr - 6 * s, cy - 6 * s, 12 * s, Theme.InkOn(d.A)); } else c.Line(p, cy - cr, cr * 2, cr * 2, cr, 1.8f * s, star ? Theme.StatusWarn : Col.A(Theme.InkSecondary, .5f + h * .4f));
            c.Text(it.T, p + cr * 2 + 10 * s, cy + 5 * s, 14 * s, on ? Theme.InkMuted : Theme.InkPrimary, star ? 2 : 1, 0, d.W - p * 2 - cr * 2 - 10 * s);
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
