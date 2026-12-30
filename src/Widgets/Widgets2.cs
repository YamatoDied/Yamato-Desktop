using System;
using System.Collections.Generic;
using System.Globalization;

namespace Yamato;

/// <summary>a reminder: its text, its day ("yyyy-MM-dd" or "" = no day) and whether it is done</summary>
sealed class Rem { public string T = "", D = ""; public bool Done; }

/// <summary>Reminders: the next ones first, a tick marks one done; "+" opens the page where new ones are written</summary>
sealed class Rems : Widget
{
    public Rems() { Key = "rem"; Ua = "Нагадування"; En = "Reminders"; Icon = Ico.Bell; Sizes = new[] { (2, 1), (1, 1), (2, 2) }; }
    public override bool Live(Config c, Data d, int s) => s == 0 && DateTime.Now.Minute == 0 && DateTime.Now.Hour == 0;
    public static string Today => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string Plus(int days) => DateTime.Now.AddDays(days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public const int Max = 40;
    /// <summary>the open ones by day (no day last), then the done ones; inside a day as the user has put them</summary>
    public static List<Rem> Order(Config c)
    {
        var l = new List<Rem>(c.Rems); l.Sort((a, b) => a.Done != b.Done ? (a.Done ? 1 : -1) : a.D == b.D ? c.Rems.IndexOf(a) - c.Rems.IndexOf(b) : a.D == "" ? 1 : b.D == "" ? -1 : string.CompareOrdinal(a.D, b.D)); return l;
    }
    /// <summary>the reminder shown at the place a goes to the place b</summary>
    public static void Move(Config c, int a, int b) { var o = Order(c); int to = c.Rems.IndexOf(o[b]); c.Rems.Remove(o[a]); c.Rems.Insert(to, o[a]); }
    /// <summary>"Сьогодні", "Завтра", "5 груд." ...; late = the day has gone</summary>
    public static string When(bool en, string d, out bool late)
    {
        late = false; if (d == "" || !DateTime.TryParseExact(d, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime t)) return "";
        int n = (int)(t.Date - DateTime.Now.Date).TotalDays; late = n < 0;
        if (n == 0) return en ? "Today" : "Сьогодні"; if (n == 1) return en ? "Tomorrow" : "Завтра"; if (n == -1) return en ? "Yesterday" : "Вчора";
        string m = Month(en, t); return en ? m.Substring(0, 3) + " " + t.Day : t.Day + " " + m.Substring(0, m[3] is 'е' or 'и' ? 3 : 4).ToLowerInvariant() + ".";   // січ., лют., бер., but квіт., трав., груд.
    }
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; Config f = d.App.C; App app = d.App; float p = Pad(d), s = d.S, y = p + 34 * s, rh = (d.Bw == 1 ? 38 : 28) * s; bool en = f.En;
        int open = 0; foreach (Rem r in f.Rems) if (!r.Done) open++;
        string head = d.T("Нагадування", "Reminders");
        if (d.Bw == 1) { c.Icon(Ico.Bell, p - 1 * s, p - 1 * s, 19 * s, Col.Mix(d.A, Theme.InkPrimary, .4f)); if (open > 0) c.TextT(open.ToString(), p + 24 * s, p + 14 * s, 16 * s, Theme.InkPrimary, 2); }
        else c.Text(head, p, p + 14 * s, 16 * s, Theme.InkPrimary, 2, 0, d.W - p * 2 - 40 * s);
        if (open > 0 && d.Bw > 1) c.TextT(open.ToString(), p + c.Measure(head, 16 * s, 2) + 9 * s, p + 14 * s, 15 * s, Col.Mix(d.A, Theme.InkPrimary, .4f), 2);
        d.Btn("radd", Ico.Plus, d.W - p - 9 * s, p + 8 * s, 14 * s, () => app.Desk.Panel.Show("rem"));
        if (open == 0) { d.Empty("raddc", Ico.Bell, f.Rems.Count > 0 ? d.T("Усе зроблено", "All done") : d.T("Нагадувань немає", "No reminders"), d.T("Нове нагадування", "New reminder"), () => app.Desk.Panel.Show("rem"), true); return; }
        int n = (int)((d.H - y - p * .5f) / rh), row = 0;
        foreach (Rem r in Order(f))
        {
            if (r.Done || row >= n) break; Rem it = r; float ry = y + row * rh, cy = ry + rh / 2, cr = 8 * s; row++;
            float h = d.Ui.Button(c, "rk" + row, p - 6, ry, d.W - p * 2 + 12, rh, () => { it.Done = true; app.Save(); });
            c.Line(p, cy - cr, cr * 2, cr * 2, cr, 1.8f * s, Col.A(Col.Mix(d.A, Theme.InkPrimary, .3f), .6f + h * .4f)); if (h > .05f) c.Dot(p + cr, cy, cr * .45f * h, Col.Mix(d.A, Theme.InkPrimary, .3f));
            string w = When(en, r.D, out bool late); float ww = w == "" ? 0 : c.Measure(w, 12 * s, 2) + 8 * s, tx = p + cr * 2 + 10 * s;
            if (d.Bw == 1)
            {   // narrow: the day goes under the text
                if (w != "") { c.Text(r.T, tx, cy - 1 * s, 13.5f * s, Theme.InkPrimary, 1, 0, d.W - tx - p); c.Text(w, tx, cy + 12 * s, 11 * s, late ? Theme.StatusError : Col.Mix(d.A, Theme.InkPrimary, .5f), 2); }
                else c.Text(r.T, tx, cy + 5 * s, 13.5f * s, Theme.InkPrimary, 1, 0, d.W - tx - p);
                continue;
            }
            c.Text(r.T, tx, cy + 5 * s, 14 * s, Theme.InkPrimary, 1, 0, d.W - tx - p - ww);
            if (w != "") c.Text(w, d.W - p, cy + 5 * s, 12 * s, late ? Theme.StatusError : Col.Mix(d.A, Theme.InkPrimary, .5f), 2, 2);
        }
    }
}

/// <summary>How much of the day, the week, the month and the year has gone</summary>
sealed class Prog : Widget
{
    public Prog() { Key = "prog"; Ua = "Прогрес"; En = "Progress"; Icon = Ico.Dot; Sizes = new[] { (1, 1), (2, 1) }; }
    public override bool Live(Config c, Data d, int s) => s == 0;
    public static float[] Now()
    {
        DateTime t = DateTime.Now; double day = t.TimeOfDay.TotalHours / 24; int wd = ((int)t.DayOfWeek + 6) % 7;
        return new[] { (float)day, (float)((wd + day) / 7), (float)((t.Day - 1 + day) / DateTime.DaysInMonth(t.Year, t.Month)), (float)((t.DayOfYear - 1 + day) / (DateTime.IsLeapYear(t.Year) ? 366 : 365)) };
    }
    /// <summary>what is left of the day, the week, the month and the year, in words</summary>
    internal static string[] Left(DateTime t, bool en)
    {
        int min = 1440 - (int)t.TimeOfDay.TotalMinutes, h = min / 60;
        string Days(int n) => n == 0 ? en ? "last day" : "останній день" : en ? n + (n == 1 ? " day left" : " days left") : "ще " + n + (n % 10 == 1 && n % 100 != 11 ? " день" : n % 10 is >= 2 and <= 4 && n % 100 is < 12 or > 14 ? " дні" : " днів");
        return new[] { en ? (h > 0 ? h + " h left" : min + " min left") : "ще " + (h > 0 ? h + " год" : min + " хв"), Days(6 - ((int)t.DayOfWeek + 6) % 7), Days(DateTime.DaysInMonth(t.Year, t.Month) - t.Day), Days((DateTime.IsLeapYear(t.Year) ? 366 : 365) - t.DayOfYear) };
    }
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; float s = d.S; float[] v = Now(); uint g = Theme.StatusOk, o = Theme.StatusWarn; string[] left = Left(DateTime.Now, d.App.C.En);
        var all = new (string n, uint a, uint b)[] { (d.T("День", "Day"), d.A, Col.Mix(d.A, Theme.InkPrimary, .35f)), (d.T("Тиждень", "Week"), d.B, Col.Mix(d.B, Theme.InkPrimary, .35f)), (d.T("Місяць", "Month"), g, Col.Mix(g, Theme.InkPrimary, .35f)), (d.T("Рік", "Year"), o, Col.Mix(o, Theme.InkPrimary, .35f)) };
        string P(float x) => (int)(x * 100) + "%";
        if (d.Bw == 1)
        {
            float p = Pad(d), top = p * .9f, rh = (d.H - top * 2) / 4, bw = d.W - p * 2, bh = 6 * s;
            for (int i = 0; i < 4; i++)
            {
                float y = top + rh * i + rh / 2; c.Text(all[i].n, p, y + 1 * s, 13 * s, Theme.InkSecondary, 1, 0, bw - 44 * s); c.TextT(P(v[i]), d.W - p, y + 1 * s, 13.5f * s, Theme.InkPrimary, 2, 2);
                c.Rect(p, y + 7 * s, bw, bh, bh / 2, Theme.BgSurfacePressed); c.Grad(p, y + 7 * s, MathF.Max(bh, bw * v[i]), bh, bh / 2, all[i].a, all[i].b, 0);
            }
            return;
        }
        for (int i = 0; i < 4; i++)
        {
            float cx = d.W * (i + .5f) / 4 + (1.5f - i) * 4 * s, cy = d.H / 2 - 20 * s, w = d.W / 4 - 8 * s; d.Ring(cx, cy, 34 * s, 7 * s, v[i], all[i].a, all[i].b);
            c.TextT(P(v[i]), cx, cy + 6 * s, 16.5f * s, Theme.InkPrimary, 2, 1); c.Text(all[i].n, cx, cy + 57 * s, 13.5f * s, Theme.InkPrimary, 2, 1, w); c.Text(left[i], cx, cy + 74 * s, 12 * s, Theme.InkSecondary, 1, 1, w);
        }
    }
}

/// <summary>A calculator played with the mouse: the sum stays on top, the result shows while it is typed</summary>
sealed class Calc : Widget
{
    public Calc() { Key = "calc"; Ua = "Калькулятор"; En = "Calculator"; Icon = Ico.Grid; Sizes = new[] { (2, 2) }; }
    public override bool Live(Config c, Data d, int s) => false;
    static string sum = "", last = ""; static bool fresh, err;   // fresh: the line holds a result, a digit starts anew; err: last eval invalid
    static readonly string[] K = { "AC", "<", "%", "÷", "7", "8", "9", "×", "4", "5", "6", "−", "1", "2", "3", "+", "0", ",", "=" };
    static bool Op(string k) => k is "÷" or "×" or "−" or "+";

    /// <summary>reads a sum with + − × ÷ %, brackets and a comma; NaN if it is not a whole sum</summary>
    public static double Eval(string s)
    {
        int i = 0; s = s.Replace(" ", "").Replace(',', '.');
        double Num()
        {
            int a = i;
            while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
            if (i < s.Length && s[i] is 'e' or 'E')
            {
                i++;
                if (i < s.Length && s[i] is '+' or '-') i++;
                while (i < s.Length && char.IsDigit(s[i])) i++;
            }
            return a == i || !double.TryParse(s.AsSpan(a, i - a), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? double.NaN : v;
        }
        double Atom()
        {
            if (i < s.Length && (s[i] == '-' || s[i] == '−')) { i++; return -Atom(); }
            double v; if (i < s.Length && s[i] == '(') { i++; v = Sum(); if (i >= s.Length || s[i] != ')') return double.NaN; i++; } else v = Num();
            while (i < s.Length && s[i] == '%') { i++; v /= 100; }
            return v;
        }
        double Pow() { double v = Atom(); if (i < s.Length && s[i] == '^') { i++; return Math.Pow(v, Pow()); } return v; }
        double Mul() { double v = Pow(); while (i < s.Length && (s[i] is '×' or '*' or '÷' or '/')) { char o = s[i++]; double b = Pow(); v = o is '×' or '*' ? v * b : v / b; } return v; }
        double Sum() { double v = Mul(); while (i < s.Length && (s[i] is '+' or '−' or '-')) { char o = s[i++]; double b = Mul(); v = o == '+' ? v + b : v - b; } return v; }
        if (s.Length is 0 or > 512) return double.NaN; double r = Sum(); return i == s.Length ? r : double.NaN;
    }
    /// <summary>1 234,5 : spaces between thousands, a comma</summary>
    public static string Nice(double v)
    {
        if (double.IsNaN(v) || double.IsInfinity(v)) return "";
        if (Math.Abs(v) >= 1e15 || v != 0 && Math.Abs(v) < 1e-6) return v.ToString("R", CultureInfo.InvariantCulture).Replace('.', ',');
        string t = v.ToString("0.##########", CultureInfo.InvariantCulture); int dot = t.IndexOf('.'); string a = dot < 0 ? t : t.Substring(0, dot), b = dot < 0 ? "" : "," + t.Substring(dot + 1); bool neg = a.StartsWith('-'); if (neg) a = a.Substring(1);
        for (int k = a.Length - 3; k > 0; k -= 3) a = a.Insert(k, " "); return (neg ? "−" : "") + a + b;
    }
    public static void Press(string k)
    {
        if (k == "AC") { sum = ""; fresh = false; err = false; last = ""; return; }
        if (k == "<") { sum = fresh || err ? "" : sum.TrimEnd().Length > 0 ? sum.TrimEnd()[..^1].TrimEnd() : ""; fresh = false; err = false; return; }
        if (k == "=") { if (fresh || sum.Trim() == "") return; string r = Nice(Eval(sum)); if (r == "") { last = sum.Trim() + " ="; sum = ""; err = true; fresh = true; return; } last = sum.Trim() + " ="; sum = r; err = false; fresh = true; return; }
        if (Op(k)) { err = false; sum = sum.TrimEnd(); if (sum.Length > 0 && Op(sum[^1].ToString())) sum = sum[..^1].TrimEnd(); if (sum == "" && k != "−") return; sum += sum == "" ? k : " " + k + " "; fresh = false; return; }
        if ((fresh || err) && k != "%") { sum = ""; last = ""; } fresh = false; err = false; if (sum.Length < 40) sum += k;
    }
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; float p = Pad(d) * .8f, s = d.S, top = p + 84 * s; App app = d.App;
        string r = fresh || err ? "" : Nice(Eval(sum)); bool showR = r != "" && r != sum.Trim();
        c.Text(fresh || err ? last : sum == "" ? "" : sum, d.W - p - 4 * s, p + 22 * s, 14 * s, Theme.InkMuted, 1, 2, d.W - p * 2);
        string big = err ? d.T("Помилка", "Error") : fresh ? sum : showR ? r : sum == "" ? "0" : sum;
        float fs = 38 * s; while (fs > 16 * s && c.MeasureT(big, fs, 2) > d.W - p * 2 - 8 * s) fs -= 2 * s;
        c.TextT(big, d.W - p - 4 * s, p + 66 * s, fs, err ? Theme.StatusError : showR && !fresh ? Theme.InkSecondary : Theme.InkPrimary, 2, 2);
        float gw = (d.W - p * 2) / 4, gh = (d.H - top - p) / 5, gap = 6 * s;
        for (int i = 0; i < K.Length; i++)
        {
            // four rows of four, then "0" two keys wide, "," and "="
            string k = K[i]; int col = i < 16 ? i % 4 : i == 16 ? 0 : i - 15, rw = i < 16 ? i / 4 : 4; float w = (i == 16 ? gw * 2 : gw) - gap, x = p + col * gw + gap / 2, y = top + rw * gh + gap / 2, h = gh - gap;
            float hv = d.Ui.Button(c, "ck" + i, x, y, w, h, () => { Press(k); app.Changed(); });
            bool op = Op(k), eq = k == "=", fn = k is "AC" or "<" or "%";
            uint bg = eq ? Col.Mix(d.A, Theme.InkPrimary, .1f + hv * .15f) : op ? Col.A(Col.Mix(d.A, Theme.InkPrimary, .35f), .32f + hv * .2f) : Col.Mix(fn ? Theme.BgSurfacePressed : Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, hv);
            c.Rect(x, y, w, h, MathF.Min(h, w) * .36f, bg);
            uint fg = eq ? Theme.InkOn(bg) : Theme.InkPrimary;
            if (k == "<") { float z = MathF.Min(h * .5f, 20 * s); c.Icon(Ico.Back, x + w / 2 - z / 2, y + h / 2 - z / 2, z, fg); }
            else c.TextT(k, x + w / 2, y + h / 2 + (k.Length > 1 ? 5 : 7.5f) * s, (k.Length > 1 ? 15 : op || eq ? 22 : k == "," ? 26 : 20) * s, fg, op || eq ? 2 : 1, 1);
        }
    }
}
