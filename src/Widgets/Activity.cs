using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Yamato;

/// <summary>The time spent in every program, for the widget "Activity". Counted only while a monitor shows the widget, kept for 24 hours in activity.txt
/// (names of programs only, never sent anywhere). The same file and the same 10-minute slots (UTC) as the web host (YamatoHost.cs: Usage), so both read it.</summary>
static class Usage
{
    sealed class Row { public string Id = "", Name = "", Path = "", Exe = ""; public readonly Dictionary<int, int> S = new(); }   // S: slot -> milliseconds
    public const int DAY = 144, AWAY = 180, FILM = 10800;   // seconds without keyboard and mouse: nobody is here; a film (the screen is kept on and something plays) is watched for longer
    static readonly object lk = new(); static readonly Dictionary<string, Row> rows = new();
    static string file; static bool loaded, dirty, fake; static long at, saved; public static string Cur = "";
    public static int Slot => (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 600);
    public static void Use(string dir) { lock (lk) { file = Path.Combine(dir, "activity.txt"); loaded = fake = false; rows.Clear(); } }

    /// <summary>the data thread, every few seconds while the widget is seen. f = name, path, exe of the program in front ("" = the desktop), null = nobody is here</summary>
    public static void Tick(string[] f)
    {
        lock (lk)
        {
            Load(); long now = Environment.TickCount64, dt = at == 0 ? 0 : now - at; at = now; Cur = "";
            if (f == null || dt <= 0 || dt > 15000) return;   // a longer step = the computer slept or the widget was away
            string id = f[0].Length == 0 ? "desk" : TaskSys.Hash("act:" + f[0]);
            if (!rows.TryGetValue(id, out Row r)) rows[id] = r = new Row { Id = id };
            r.Name = f[0]; r.Path = ""; r.Exe = f[2]; Cur = id; int s = Slot; r.S.TryGetValue(s, out int v); r.S[s] = v + (int)dt; dirty = true;
            if (now - saved > 60000) { Old(s - DAY); Save(); }
        }
    }
    /// <summary>the widget left the desktop: the next tick starts a new step</summary>
    public static void Pause() { lock (lk) { at = 0; Cur = ""; Save(); } }
    public static int Revision { get; private set; }
    public static bool Clear()
    {
        lock (lk)
        {
            Load(); rows.Clear(); at = 0; Cur = ""; dirty = true; Revision++; Save();
            return !dirty || fake;
        }
    }
    static void Old(int min) { foreach (string k in new List<string>(rows.Keys)) { Row r = rows[k]; foreach (int s in new List<int>(r.S.Keys)) if (s <= min) r.S.Remove(s); if (r.S.Count == 0) rows.Remove(k); } }
    static void Load()
    {
        if (loaded) return; loaded = true;
        try
        {
            if (file == null || !File.Exists(file)) return;
            foreach (string ln in File.ReadAllLines(file, Encoding.UTF8))
            {
                string[] p = ln.Split('\t'); if (p.Length < 5) continue; var r = new Row { Id = p[0], Name = p[1], Path = p[2], Exe = p[3] };
                foreach (string x in p[4].Split(' ')) { string[] kv = x.Split(':'); if (kv.Length == 2 && int.TryParse(kv[0], out int k) && int.TryParse(kv[1], out int v)) r.S[k] = v; }
                rows[r.Id] = r;
            }
            Old(Slot - DAY);
        }
        catch (Exception e) { Log.Add("activity: " + e.Message); }
    }
    static void Save()
    {
        saved = Environment.TickCount64; if (!dirty || file == null || fake) return;
        try
        {
            static string Clean(string x) => (x ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
            var l = new List<string>();
            foreach (Row r in rows.Values) { var s = new List<string>(); foreach (var kv in r.S) s.Add(kv.Key + ":" + kv.Value); l.Add(string.Join("\t", Clean(r.Id), Clean(r.Name), "", Clean(r.Exe), string.Join(" ", s))); }
            File.WriteAllLines(file + ".tmp", l, new UTF8Encoding(false)); File.Move(file + ".tmp", file, true); dirty = false;
        }
        catch (Exception e) { Log.Add("activity not saved: " + e.Message); }
    }

    /// <summary>what the widget shows: today (since the local midnight) per program, the 24 hours of today, the session (since the last break of 30 minutes)</summary>
    public sealed class Sum { public readonly List<(string id, string name, int sec)> Apps = new(); public int Today, Session; public readonly int[] Hours = new int[24]; public string Cur = ""; }
    public static Sum Read()
    {
        var o = new Sum();
        lock (lk)
        {
            Load(); int now = Slot, mid = (int)(new DateTimeOffset(DateTime.Today).ToUnixTimeSeconds() / 600); var bySlot = new Dictionary<int, int>();
            foreach (Row r in rows.Values)
            {
                int t = 0; foreach (var kv in r.S)
                {
                    bySlot.TryGetValue(kv.Key, out int b); bySlot[kv.Key] = b + kv.Value; if (kv.Key < mid || r.Id == "desk") continue;
                    t += kv.Value; int h = (kv.Key - mid) / 6; if (h >= 0 && h < 24) o.Hours[h] += kv.Value / 1000;
                }
                if (r.Id != "desk" && t >= 30000) o.Apps.Add((r.Id, r.Name, t / 1000));
                if (r.Id == Cur) o.Cur = r.Name;
            }
            o.Apps.Sort((a, b) => b.sec.CompareTo(a.sec)); foreach (var a in o.Apps) o.Today += a.sec;
            int gap = 0, ses = 0; for (int s = now; s > now - DAY; s--) { bySlot.TryGetValue(s, out int v); if (v < 60000) { if (++gap >= 3) break; } else { gap = 0; ses += v; } }   // three quiet slots in a row = a break
            o.Session = ses / 1000;
        }
        return o;
    }
    /// <summary>made-up hours for the pictures of the tests</summary>
    public static void Fake()
    {
        lock (lk)
        {
            loaded = fake = true; rows.Clear(); int mid = (int)(new DateTimeOffset(DateTime.Today).ToUnixTimeSeconds() / 600), now = Slot; var rnd = new Random(7);
            var l = new (string n, double share)[] { ("Google Chrome", .38), ("Visual Studio Code", .27), ("Telegram", .1), ("Fortnite", .14), ("Spotify", .06), ("Провідник", .05) };
            foreach (var (n, share) in l)
            {
                var r = new Row { Id = TaskSys.Hash("act:" + n), Name = n }; rows[r.Id] = r;
                for (int s = Math.Max(mid, now - 60); s <= now; s++) if (!(s > now - 30 && s < now - 24)) r.S[s] = (int)(600000 * share * (.6 + rnd.NextDouble() * .4));   // a break of an hour, then the session goes on
            }
            Cur = TaskSys.Hash("act:Google Chrome");
        }
    }
}

/// <summary>Activity: today's time in the programs, the session now, the hours of the day</summary>
sealed class Act : Widget
{
    public Act() { Key = "act"; Ua = "Активність"; En = "Activity"; Icon = Ico.Chart; Sizes = new[] { (1, 1), (2, 1), (2, 2) }; }
    public override bool Live(Config c, Data d, int s) => s == 0;
    public override (float w, float h) PeekSize(in Draw d) => sum.Today < 60 ? (0, 0) : (400, 470);
    /// <summary>more: the hours of the day and up to eight programs</summary>
    public override void Peek(in Draw d)
    {
        Canvas c = d.C; float s = d.S, p = 22 * s; bool en = d.App.C.En; Usage.Sum u = sum;
        c.Text(d.T("Сьогодні за комп’ютером", "Today at the computer"), p, p + 16 * s, 14 * s, Col.Mix(d.A, Theme.InkPrimary, .5f), 2, 0, d.W - p * 2);
        c.TextT(Dur(en, u.Today), p - 1 * s, p + 54 * s, 32 * s, Theme.InkPrimary, 2); c.Text(u.Session > 0 ? d.T("Сесія ", "Session ") + Dur(en, u.Session) : d.T("Перерва", "On a break"), d.W - p, p + 54 * s, 13 * s, Theme.InkSecondary, 1, 2);
        Hours(d, u, p, p + 74 * s, d.W - p * 2, 70 * s);
        List(d, u, p, p + 176 * s, d.W - p * 2, d.H - p * 1.5f - 176 * s, 8);
    }
    static int revision;
    static Usage.Sum sum = new(); static long readAt = -100000;
    /// <summary>"3 г 12 хв", "42 хв", "<1 хв"</summary>
    public static string Dur(bool en, int sec) { int m = sec / 60, h = m / 60; m %= 60; return h > 0 ? (en ? $"{h}h {m}m" : $"{h} г {m} хв") : m > 0 ? (en ? $"{m}m" : $"{m} хв") : (en ? "<1m" : "<1 хв"); }
    /// <summary>the first programs get the colours of the widget, the rest calm ones</summary>
    static uint ColOf(in Draw d, int i) => i switch { 0 => Col.Mix(d.A, Theme.InkPrimary, .15f), 1 => Col.Mix(d.B, Theme.InkPrimary, .15f), 2 => Theme.StatusOk, 3 => Theme.StatusWarn, 4 => 0xFF6BC5FF, _ => Theme.InkMuted };
    public override void Draw(in Draw d)
    {
        if (Usage.Revision != revision || Environment.TickCount64 - readAt > 20000 || d.App.NoSave) { revision = Usage.Revision; sum = Usage.Read(); readAt = Environment.TickCount64; }
        Canvas c = d.C; float p = Pad(d), s = d.S; bool en = d.App.C.En; Usage.Sum u = sum; uint soft = Col.A(Col.Mix(d.A, Theme.InkPrimary, .55f), .95f);
        if (u.Today < 60)
        {
            d.Empty("actempty", Ico.Chart, d.T("Рахую час у програмах", "Counting time in your apps"), "", null);
            if (d.Bw > 1) c.Text(d.T("Лише на цьому ПК, без назв вікон", "Only on this PC, no window titles"), d.W / 2, d.H - p - 4 * s, 11.5f * s, Theme.InkMuted, 1, 1, d.W - p * 2);
            return;
        }
        string ses = u.Session > 0 ? d.T("Сесія ", "Session ") + Dur(en, u.Session) : d.T("Перерва", "On a break");
        if (d.Bw == 1)
        {
            c.Text(d.T("Сьогодні", "Today"), p, p + 12 * s, 13 * s, soft, 2);
            float cx = d.W / 2, cy = d.H / 2 + 4 * s, r = 44 * s, w = 9 * s; Pie(d, u, cx, cy, r, w);
            int mins = u.Today / 60; bool hrs = mins >= 60; string t = hrs ? $"{mins / 60}:{mins % 60:00}" : mins.ToString();   // "7:25" over "год", "42" over "хв"
            c.TextT(t, cx, cy + 5 * s, 24 * s, Theme.InkPrimary, 2, 1); c.Text(hrs ? d.T("год", "hours") : d.T("хв", "min"), cx, cy + 20 * s, 10.5f * s, Theme.InkMuted, 1, 1);
            c.Text(ses, cx, d.H - 10 * s, 11.5f * s, Theme.InkSecondary, 1, 1, d.W - p * 2);
            return;
        }
        if (d.Bh == 1)
        {
            float lw = 150 * s;
            c.Text(d.T("Сьогодні", "Today"), p, p + 12 * s, 13 * s, soft, 2);
            string today = Dur(en, u.Today); float ts = 30 * s; ts *= MathF.Min(1, (lw - p - 6 * s) / c.MeasureT(today, ts, 2));   // the list stands right of it
            c.TextT(today, p - 1 * s, p + 58 * s, ts, Theme.InkPrimary, 2);
            c.Text(ses, p, p + 84 * s, 12.5f * s, Theme.InkSecondary, 1, 0, lw - p);
            if (u.Cur != "") c.Text(d.T("Зараз: ", "Now: ") + u.Cur, p, d.H - p + 2 * s, 11.5f * s, Theme.InkMuted, 1, 0, lw - p);
            List(d, u, lw, p - 2 * s, d.W - lw - p, d.H - p * 2 + 4 * s, 3);
            return;
        }
        c.Text(d.T("Активність", "Activity"), p, p + 14 * s, 16 * s, Theme.InkPrimary, 2);
        c.TextT(Dur(en, u.Today), d.W - p, p + 14 * s, 15 * s, soft, 2, 2);
        float hy = p + 32 * s, hh = 64 * s; Hours(d, u, p, hy, d.W - p * 2, hh);
        c.Text(ses + (u.Cur != "" ? " · " + u.Cur : ""), p, hy + hh + 34 * s, 12.5f * s, Theme.InkSecondary, 1, 0, d.W - p * 2);
        List(d, u, p, hy + hh + 44 * s, d.W - p * 2, d.H - (hy + hh + 44 * s) - p * .6f, 4);
    }
    /// <summary>a ring cut into the share of every program</summary>
    static void Pie(in Draw d, Usage.Sum u, float cx, float cy, float r, float w)
    {
        d.C.Ring(cx, cy, r, w, 0, 1, Theme.BgSurfacePressed, Theme.BgSurfacePressed); float from = 0, gap = u.Apps.Count > 1 ? .012f : 0;
        for (int i = 0; i < u.Apps.Count && i < 5; i++) { float k = (float)u.Apps[i].sec / u.Today; if (k - gap > .005f) d.C.Ring(cx, cy, r, w, from + gap / 2, k - gap, ColOf(d, i), ColOf(d, i)); from += k; }
    }
    /// <summary>rows: a dot, the name, the time, a thin bar against the first one</summary>
    static void List(in Draw d, Usage.Sum u, float x, float y, float w, float h, int most)
    {
        Canvas c = d.C; float s = d.S; int n = Math.Min(most, u.Apps.Count); if (n == 0) return; float rh = MathF.Min(h / n, 44 * s), top = u.Apps[0].sec;
        for (int i = 0; i < n; i++)
        {
            var a = u.Apps[i]; float ry = y + i * rh + (rh - 26 * s) / 2; string t = Dur(d.App.C.En, a.sec); float tw = c.MeasureT(t, 12 * s, 2);
            c.Dot(x + 4 * s, ry + 8 * s, 3.5f * s, ColOf(d, i));
            c.Text(a.name, x + 14 * s, ry + 12 * s, 13 * s, Theme.InkPrimary, 1, 0, w - 14 * s - tw - 8 * s); c.TextT(t, x + w, ry + 12 * s, 12 * s, Theme.InkSecondary, 2, 2);
            c.Rect(x + 14 * s, ry + 19 * s, w - 14 * s, 4 * s, 2 * s, Theme.BgSurfacePressed); c.Rect(x + 14 * s, ry + 19 * s, MathF.Max(4 * s, (w - 14 * s) * a.sec / top), 4 * s, 2 * s, ColOf(d, i));
        }
    }
    /// <summary>the 24 hours of today: a bar per hour, the hour now brighter</summary>
    static void Hours(in Draw d, Usage.Sum u, float x, float y, float w, float h)
    {
        Canvas c = d.C; float s = d.S, bw = w / 24, top = 600; int now = DateTime.Now.Hour; foreach (int v in u.Hours) top = MathF.Max(top, v);
        for (int i = 0; i < 24; i++)
        {
            float bx = x + i * bw + bw * .18f, ww = bw * .64f, k = u.Hours[i] / top, bh = MathF.Max(ww, h * k);
            uint col = i > now ? Theme.BgSurfaceSubtle : u.Hours[i] == 0 ? Theme.BgSurfacePressed : i == now ? Col.Mix(d.A, Theme.InkPrimary, .3f) : Col.A(Col.Mix(d.A, d.B, (float)i / 23), .75f);
            c.Rect(bx, y + h - bh, ww, bh, ww / 2, col);
        }
        for (int i = 0; i <= 18; i += 6) c.TextT(i.ToString("00") + ":00", x + i * bw + bw * .18f, y + h + 15 * s, 10.5f * s, Theme.InkMuted, 1);
    }
}
