using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>One limit of an AI service (5 hours, a week ...) and how much of it is used. An AI may have several: the user picks which ones are shown. No service tells this to other programs, so the user sets it himself;
/// Yamato counts the time down and frees the limit when it is over.</summary>
sealed class Ai
{
    public string Id = ""; public int Used, Hours = 5; public long Reset;   // Used: percent; Hours: which limit it is, one of Windows; Reset: when it is free again (unix seconds), 0 = the time does not run
    public sealed record Kind(string Id, string Name, string Url, string Site, uint Col, int Hours);
    public static readonly Kind[] Known =
    {
        new("gpt", "ChatGPT", "https://chatgpt.com/", "chatgpt.com", 0xFF19C39C, 5),
        new("claude", "Claude", "https://claude.ai/new", "claude.ai", 0xFFE08A64, 5),
        new("gemini", "Gemini", "https://gemini.google.com/app", "gemini.google.com", 0xFF5C9DFF, 24),
        new("copilot", "Copilot", "https://copilot.com/", "copilot.com", 0xFF4CC2E8, 24),
        new("grok", "Grok", "https://grok.com/", "grok.com", 0xFFC9D1DE, 24),
        new("deepseek", "DeepSeek", "https://chat.deepseek.com/", "deepseek.com", 0xFF6A82FF, 24),
        new("pplx", "Perplexity", "https://www.perplexity.ai/", "perplexity.ai", 0xFF35B8C6, 24),
    };
    public static readonly (int h, string ua, string en, string sua, string sen)[] Windows = { (3, "3 год", "3 h", "3г", "3h"), (5, "5 год", "5 h", "5г", "5h"), (24, "доба", "day", "1д", "1d"), (168, "тиждень", "week", "7д", "7d"), (720, "місяць", "month", "30д", "30d") };
    public string Key => Id + "-" + Hours;
    /// <summary>the name of the limit: "тиждень", in a small widget "7д"</summary>
    public string Window(bool en, bool small) { foreach (var w in Windows) if (w.h == Hours) return small ? en ? w.sen : w.sua : en ? w.en : w.ua; return Hours + (en ? " h" : " год"); }
    /// <summary>the limit appears next to the others of its AI, the short ones first; a second time = it goes away</summary>
    public static void Toggle(List<Ai> l, string id, int hours)
    {
        if (l.RemoveAll(a => a.Id == id && a.Hours == hours) > 0) return; int at = l.FindIndex(a => a.Id == id && a.Hours > hours); if (at < 0) at = l.FindLastIndex(a => a.Id == id) + 1; if (at == 0 && !l.Exists(a => a.Id == id)) at = l.Count;
        l.Insert(at, new Ai { Id = id, Hours = hours });
    }
    /// <summary>the AIs of the list in their order, each once</summary>
    public static List<string> Names(List<Ai> l) { var o = new List<string>(); foreach (Ai a in l) if (!o.Contains(a.Id)) o.Add(a.Id); return o; }
    /// <summary>the AI number a goes to the place b with all its limits</summary>
    public static void Move(List<Ai> l, int a, int b)
    {
        var names = Names(l); string t = names[a]; names.RemoveAt(a); names.Insert(b, t);
        var was = l.ToArray(); l.Clear(); foreach (string id in names) foreach (Ai x in was) if (x.Id == id) l.Add(x);
    }
    public static Kind Find(string id) => Array.Find(Known, k => k.Id == id);
    public Kind Of => Find(Id);
    static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    /// <summary>the time is over: the whole limit is there again</summary>
    public Ai Fresh() { if (Reset != 0 && Now >= Reset) { Used = 0; Reset = 0; } return this; }
    /// <summary>the user typed how much is used: the time starts to run with the first percent</summary>
    public void Use(int used) { Fresh(); Used = Math.Clamp(used, 0, 100); if (Used == 0) Reset = 0; else if (Reset == 0) Reset = Now + Hours * 3600L; }
    public int Minutes { get => Reset == 0 ? 0 : (int)Math.Max(1, (Reset - Now + 59) / 60); set => Reset = value <= 0 ? 0 : Now + value * 60L; }
    public static string Left(bool en, int min) => min >= 2880 ? min / 1440 + (en ? " d " : " дн ") + min / 60 % 24 + (en ? " h" : " год") : min >= 60 ? min / 60 + (en ? " h " : " год ") + (min % 60).ToString("00") + (en ? " min" : " хв") : min + (en ? " min" : " хв");
    /// <summary>a chat goes only to these places by itself: the service and the pages where one signs in. Other links open in the browser</summary>
    public static bool SignIn(string host) => host is "accounts.google.com" or "accounts.youtube.com" or "appleid.apple.com" or "login.microsoftonline.com" or "login.live.com" or "auth.openai.com" or "accounts.x.ai";
    public static bool Same(string host, string site) => host == site || host.EndsWith("." + site, StringComparison.Ordinal);
}

sealed class AiW : Widget
{
    public AiW() { Key = "ai"; Ua = "Ліміти ШІ"; En = "AI limits"; Icon = Ico.Chat; Sizes = new[] { (1, 1), (2, 1), (2, 2) }; }
    static uint Level(int used) => used >= 90 ? Theme.StatusError : used >= 65 ? Theme.StatusWarn : Theme.StatusOk;
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; App app = d.App; var l = app.C.Ais; float s = d.S, p = Pad(d), top = 0; bool small = d.Bw == 1;
        if (l.Count == 0) { d.Empty("aiadd", Icon, d.T("Ліміти твоїх ШІ й швидкий чат", "The limits of your AIs and a quick chat"), d.T("Вибрати ШІ", "Choose AIs"), () => app.Desk.Panel.Show("wid:ai")); return; }
        if (d.Bh > 1)
        {
            uint hc = Col.Mix(d.A, Theme.InkPrimary, .45f); c.Icon(Icon, p, p + 1 * s, 16 * s, hc); c.Text(d.T("Ліміти ШІ", "AI limits"), p + 23 * s, p + 13 * s, 14 * s, hc, 2);
            d.Btn("aiset", Ico.Gear, d.W - p - 11 * s, p + 9 * s, 14 * s, () => app.Desk.Panel.Show("wid:ai")); top = 32 * s;
        }
        int rows = Math.Min(l.Count, d.Bh == 1 ? 4 : 8); float rh = MathF.Min(54 * s, (d.H - p * 2 - top) / rows), y0 = d.Bh > 1 ? p + top : (d.H - rh * rows) / 2;
        for (int i = 0; i < rows; i++)
        {
            Ai a = l[i].Fresh(); Ai.Kind k = a.Of; float y = y0 + rh * (i + .5f), pw = (small ? 40 : 52) * s, x = small ? p : p + 38 * s, w = d.W - x - p - pw; uint q = Level(a.Used);
            float h = d.Ui.Button(c, "ai" + a.Key, p - 6 * s, y - rh / 2 + 1 * s, d.W - p * 2 - pw + 6 * s, rh - 2 * s, () => app.P.Chat(app.C.En, k)), t = d.Ui.Button(c, "aip" + a.Key, d.W - p - pw + 2 * s, y - rh / 2 + 1 * s, pw + 4 * s, rh - 2 * s, () => app.Desk.Panel.TypeAi(a));
            if (h > 0) c.Rect(p - 6 * s, y - rh / 2 + 1 * s, d.W - p * 2 - pw + 6 * s, rh - 2 * s, 10 * s, Col.A(Theme.BgSurfaceHover, h * .7f));
            if (t > 0) c.Rect(d.W - p - pw + 2 * s, y - rh / 2 + 1 * s, pw + 4 * s, rh - 2 * s, 10 * s, Col.A(Theme.BgSurfaceHover, t * .9f));
            if (!small) { c.Dot(p + 13 * s, y, 13 * s, Col.A(k.Col, .22f)); c.Text(k.Name[..1], p + 13 * s, y + 5 * s, 14 * s, Col.Mix(k.Col, Theme.InkPrimary, .35f), 2, 1); }
            string left = small || a.Reset == 0 ? "" : Ai.Left(app.C.En, a.Minutes); float lw = left == "" ? 0 : c.MeasureT(left, 11.5f * s, 1) + 8 * s;
            float nf = (small ? 12.5f : 14) * s, tf = (small ? 10.5f : 11.5f) * s, nw = MathF.Min(c.Measure(k.Name, nf, 2), w - lw); string win = a.Window(app.C.En, small);
            c.Text(k.Name, x, y - 2 * s, nf, Theme.InkPrimary, 2, 0, w - lw); if (nw + 6 * s + c.Measure(win, tf, 2) <= w - lw) c.Text(win, x + nw + 6 * s, y - 2 * s, tf, Col.Mix(k.Col, Theme.InkPrimary, .3f), 2); if (left != "") c.TextT(left, x + w, y - 2 * s, 11.5f * s, Theme.InkMuted, 1, 2);
            c.Rect(x, y + 6 * s, w, 5 * s, 2.5f * s, Theme.BgSurfacePressed); if (a.Used > 0) c.Rect(x, y + 6 * s, MathF.Max(5 * s, w * a.Used / 100), 5 * s, 2.5f * s, q);
            c.TextT(a.Used + "%", d.W - p, y + 6 * s, (small ? 13.5f : 15) * s, a.Used >= 90 ? Theme.StatusError : Theme.InkPrimary, 2, 2);
        }
    }
}
