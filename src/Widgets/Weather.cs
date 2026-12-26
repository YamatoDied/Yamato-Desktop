using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json.Nodes;

namespace Yamato;

/// <summary>A city returned by Open-Meteo Geocoding API on explicit user search.</summary>
sealed class GeoCity
{
    public string Name = "", Region = "", Country = "";
    public double Lat, Lon;
    public string Label => string.Join(", ", Array.FindAll(new[] { Name, Region, Country }, s => !string.IsNullOrWhiteSpace(s)));
}

/// <summary>the weather as Open-Meteo gave it (the same source as the web version)</summary>
sealed class Wx
{
    public float T, Feels, Wind; public int Hum, Code; public bool Day = true, F; public string City = "";
    public readonly List<(int h, float t, int c, bool day)> Hours = new();
    public readonly List<(DateTime d, float hi, float lo, int c)> Days = new();

    static readonly HttpClient http = MakeHttp();
    static HttpClient MakeHttp() { var h = new HttpClient { Timeout = TimeSpan.FromSeconds(12) }; h.DefaultRequestHeaders.UserAgent.ParseAdd("YamatoDesktop/" + AppInfo.Short); return h; }
    static string Get(string url)
    {
        using var resp = http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
        resp.EnsureSuccessStatusCode();
        if (resp.Content.Headers.ContentLength > 262144) throw new Exception("response too large");
        string s = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        if (s.Length > 262144) throw new Exception("response too large");
        return s;
    }
    static float F1(JsonNode n) { try { return n == null ? 0 : (float)(double)n; } catch (Exception) { return 0; } }
    static int I1(JsonNode n) { try { return n == null ? 0 : (int)(double)n; } catch (Exception) { return 0; } }

    /// <summary>parses Open-Meteo Geocoding API response without reflection (trim-safe)</summary>
    public static List<GeoCity> ParseGeo(string json)
    {
        var list = new List<GeoCity>();
        if (string.IsNullOrWhiteSpace(json)) return list;
        try
        {
            var j = JsonNode.Parse(json) as JsonObject;
            if (j?["results"] is not JsonArray arr) return list;
            foreach (JsonNode n in arr)
            {
                if (n is not JsonObject r) continue;
                string name = (string)r["name"] ?? "";
                if (string.IsNullOrWhiteSpace(name) || r["latitude"] == null || r["longitude"] == null) continue;
                double lat = (double)r["latitude"], lon = (double)r["longitude"];
                string region = (string)r["admin1"] ?? "", country = (string)r["country"] ?? "";
                if (string.Equals(region, name, StringComparison.OrdinalIgnoreCase)) region = "";
                list.Add(new GeoCity { Name = name, Region = region, Country = country, Lat = lat, Lon = lon });
            }
        }
        catch (Exception err) { Log.Once("weather: geocode parse", err); }
        return list;
    }

    /// <summary>explicit city search requested by the user</summary>
    public static List<GeoCity> SearchCity(string query, bool en, out string error)
    {
        error = "";
        string q = (query ?? "").Trim();
        if (q.Length < 2) return new List<GeoCity>();
        try
        {
            string url = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(q)}&count=6&language={(en ? "en" : "uk")}&format=json";
            return ParseGeo(Get(url));
        }
        catch (Exception e)
        {
            error = e.Message;
            Log.Add("weather geo: " + e.Message);
            return new List<GeoCity>();
        }
    }

    /// <summary>a rough place by the IP address (often the provider's city; a place set by the user always wins). Called from the data thread</summary>
    public static (double lat, double lon, string city) Locate()
    {
        try { var j = JsonNode.Parse(Get("https://ipwho.is/")); if (j["success"] == null || (bool)j["success"]) return ((double)j["latitude"], (double)j["longitude"], (string)j["city"] ?? ""); } catch (Exception e) { Log.Add("weather place (ipwho.is): " + e.Message); }
        try { var j = JsonNode.Parse(Get("https://ipapi.co/json/")); return ((double)j["latitude"], (double)j["longitude"], (string)j["city"] ?? ""); } catch (Exception e) { Log.Add("weather place (ipapi.co): " + e.Message); }
        return (double.NaN, double.NaN, "");
    }

    /// <summary>the weather now, the next hours and 7 days. Called from the data thread</summary>
    public static Wx Fetch(double lat, double lon, string city, bool fahrenheit)
    {
        if (double.IsNaN(lat) || double.IsNaN(lon)) throw new ArgumentException("invalid coordinates");
        string N(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        var j = JsonNode.Parse(Get($"https://api.open-meteo.com/v1/forecast?latitude={N(lat)}&longitude={N(lon)}&current=temperature_2m,apparent_temperature,relative_humidity_2m,weather_code,wind_speed_10m,is_day" +
            "&hourly=temperature_2m,weather_code,is_day&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=7" + (fahrenheit ? "&temperature_unit=fahrenheit" : ""))) as JsonObject;
        var c = j?["current"] as JsonObject ?? throw new Exception("missing current weather");
        var w = new Wx { T = F1(c["temperature_2m"]), Feels = F1(c["apparent_temperature"]), Hum = I1(c["relative_humidity_2m"]), Code = I1(c["weather_code"]), Wind = F1(c["wind_speed_10m"]), Day = I1(c["is_day"]) != 0, City = city ?? "", F = fahrenheit };
        string now = ((string)c["time"] ?? "").PadRight(13).Substring(0, 13);
        if (j["hourly"] is JsonObject h && h["time"] is JsonArray ht && h["temperature_2m"] is JsonArray htt && h["weather_code"] is JsonArray htc && h["is_day"] is JsonArray htd)
        {
            int at = 0; for (int i = 0; i < ht.Count; i++) if (((string)ht[i] ?? "").StartsWith(now)) { at = i; break; }
            int hc = Math.Min(ht.Count, Math.Min(htt.Count, Math.Min(htc.Count, htd.Count)));
            for (int i = at + 1; i < hc && w.Hours.Count < 12; i++) { string s = (string)ht[i] ?? ""; int hr = s.Length >= 13 && int.TryParse(s.Substring(11, 2), CultureInfo.InvariantCulture, out int pv) ? pv : 0; w.Hours.Add((hr, F1(htt[i]), I1(htc[i]), I1(htd[i]) != 0)); }
        }
        if (j["daily"] is JsonObject d && d["time"] is JsonArray dt && d["temperature_2m_max"] is JsonArray dhi && d["temperature_2m_min"] is JsonArray dlo && d["weather_code"] is JsonArray dc)
        {
            int dcLim = Math.Min(dt.Count, Math.Min(dhi.Count, Math.Min(dlo.Count, dc.Count)));
            for (int i = 0; i < dcLim; i++) if (DateTime.TryParse((string)dt[i], CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day)) w.Days.Add((day, F1(dhi[i]), F1(dlo[i]), I1(dc[i])));
        }
        return w;
    }

    /// <summary>the WMO code as a kind: 0 clear, 1 partly cloudy, 2 cloudy, 3 fog, 4 rain, 5 snow, 6 storm</summary>
    public static int Kind(int code) => code switch { 0 => 0, 1 or 2 => 1, 3 => 2, 45 or 48 => 3, >= 71 and <= 77 or 85 or 86 => 5, >= 95 => 6, >= 51 => 4, _ => 2 };
    public static string Name(int code, bool en)
    {
        string[] uk = { "Ясно", "Мінлива хмарність", "Хмарно", "Туман", "Дощ", "Сніг", "Гроза" }, ee = { "Clear", "Partly cloudy", "Cloudy", "Fog", "Rain", "Snow", "Thunderstorm" };
        int k = Kind(code); if (code is >= 51 and <= 57) return en ? "Drizzle" : "Мряка"; if (code is >= 80 and <= 82) return en ? "Showers" : "Злива"; if (code == 1) return en ? "Mostly clear" : "Переважно ясно";
        return en ? ee[k] : uk[k];
    }
}

/// <summary>the weather widget: now, the next hours, the week</summary>
sealed class Weather : Widget
{
    public Weather() { Key = "wx"; Ua = "Погода"; En = "Weather"; Icon = Cloud; Sizes = new[] { (2, 1), (1, 1), (2, 2) }; }

    const string Cloud = "M19.35 10.04A7.49 7.49 0 0 0 12 4C9.11 4 6.6 5.64 5.35 8.04A5.994 5.994 0 0 0 0 14c0 3.31 2.69 6 6 6h13c2.76 0 5-2.24 5-5 0-2.64-2.05-4.78-4.65-4.96z";
    const string Moon = "M12 3a9 9 0 1 0 9 9c0-.46-.04-.92-.1-1.36a5.389 5.389 0 0 1-4.4 2.26 5.403 5.403 0 0 1-3.14-9.8c-.44-.06-.9-.1-1.36-.1z";
    /// <summary>an hour that cannot be taken for a day of the month: 15:00 or 3pm</summary>
    internal static string Hour(int h, bool h12) => h12 ? (h + 11) % 12 + 1 + (h < 12 ? "am" : "pm") : h.ToString("00") + ":00";
    static string Deg(float t) => ((int)MathF.Round(t)).ToString() + "°";

    /// <summary>a weather picture in a square of this size, drawn from shapes (crisp at every size)</summary>
    public static void Glyph(Canvas c, int code, bool day, float x, float y, float sz)
    {
        int k = Wx.Kind(code); float u = sz / 24;
        void Sun(float cx, float cy, float r)
        {
            for (int i = 0; i < 8; i++) { float a = i * MathF.Tau / 8, s = MathF.Sin(a), o = MathF.Cos(a); c.Hand(cx + s * r * 1.45f, cy + o * r * 1.45f, cx + s * r * 1.95f, cy + o * r * 1.95f, r * .26f, 0xFFFFC857); }
            c.Dot(cx, cy, r * 1.12f, 0x30FFC857); c.Dot(cx, cy, r, 0xFFFFC24A); c.Dot(cx - r * .18f, cy - r * .2f, r * .62f, 0xFFFFDA7A);
        }
        void Sky(float cx, float cy, float r) { if (day) Sun(cx, cy, r); else c.Icon(Moon, cx - r * 1.5f, cy - r * 1.5f, r * 3, 0xFFE6EAF7); }
        void Cl(float ox, float oy, float s, uint col) => c.Icon(Cloud, x + ox * u, y + oy * u, s * u, col);
        switch (k)
        {
            case 0: Sky(x + 12 * u, y + 12 * u, 5.2f * u); break;
            case 1: Sky(x + 15.5f * u, y + 8.5f * u, 4.2f * u); Cl(1, 7, 19, 0xF4FFFFFF); break;
            case 3: Cl(2, 1, 20, 0xC8E4E9F2); c.Rect(x + 3 * u, y + 17.5f * u, 18 * u, 1.8f * u, .9f * u, 0xA0E4E9F2); c.Rect(x + 5 * u, y + 21 * u, 14 * u, 1.8f * u, .9f * u, 0x80E4E9F2); break;
            case 4: case 5: case 6:
                Cl(4, -1, 16, 0x70C9D2E3); Cl(1, 1.5f, 21, k == 6 ? 0xFFB8C0D0 : 0xF4FFFFFF);
                if (k == 4) for (int i = 0; i < 3; i++) { float bx = x + (7 + i * 5) * u, by = y + 19.5f * u; c.Hand(bx, by, bx - 1.4f * u, by + 3.6f * u, 1.5f * u, 0xFF7CC4FF); }
                else if (k == 5) for (int i = 0; i < 3; i++) c.Dot(x + (7 + i * 5) * u, y + (21 + (i % 2) * 1.4f) * u, 1.25f * u, 0xFFF4F8FF);
                else c.Icon(Ico.Bolt, x + 8 * u, y + 13 * u, 9 * u, 0xFFFFD24A);
                break;
            default: Cl(4, 0, 17, 0x80C9D2E3); Cl(0, 4, 21, 0xF0F4F6FA); break;
        }
    }

    public override (float w, float h) PeekSize(in Draw d) => d.Data.Wx == null ? (0, 0) : (460, 514);
    /// <summary>more: how it feels, the wind and the humidity, 12 hours and the whole week</summary>
    public override void Peek(in Draw d)
    {
        Canvas c = d.C; float s = d.S, p = 22 * s; bool en = d.App.C.En; Wx w = d.Data.Wx; if (w == null) return;
        c.Text(w.City != "" ? w.City : d.T("Тут", "Here"), p, p + 16 * s, 16 * s, Theme.InkPrimary, 2, 0, d.W - p * 2 - 70 * s); c.TextT(Deg(w.T), p - 2 * s, p + 76 * s, 54 * s, Theme.InkPrimary, 0, 0, -1.5f * s);
        Glyph(c, w.Code, w.Day, d.W - p - 58 * s, p - 2 * s, 58 * s); float tx = p + 132 * s, tw = d.W - tx - p - 64 * s;
        c.Text(Wx.Name(w.Code, en), tx, p + 52 * s, 15 * s, Theme.InkPrimary, 2, 0, tw); c.Text(d.T("Відчувається як ", "Feels like ") + Deg(w.Feels), tx, p + 72 * s, 12.5f * s, Theme.InkSecondary, 1, 0, tw);
        string wind = en ? $"wind {w.Wind:0} km/h" : $"вітер {w.Wind:0} км/год"; c.Text(d.T("Вологість ", "Humidity ") + w.Hum + "% · " + wind, p, p + 106 * s, 12.5f * s, Theme.InkSecondary, 1, 0, d.W - p * 2);
        float y = p + 122 * s; c.Rect(p, y, d.W - p * 2, 1, 0, Theme.BorderSubtle);
        int n = Math.Min(12, w.Hours.Count); float cw = (d.W - p * 2) / 6;
        for (int i = 0; i < n; i++)
        {
            var h = w.Hours[i]; float cx = p + cw * (i % 6 + .5f), ry = y + 6 * s + i / 6 * 84 * s; string hr = Hour(h.h, d.App.C.H12);
            c.TextT(hr, cx, ry + 18 * s, 12 * s, Theme.InkSecondary, 1, 1); Glyph(c, h.c, h.day, cx - 12 * s, ry + 28 * s, 24 * s); c.TextT(Deg(h.t), cx, ry + 74 * s, 14 * s, Theme.InkPrimary, 2, 1);
        }
        y += 10 * s + (n > 6 ? 168 : 84) * s; c.Rect(p, y, d.W - p * 2, 1, 0, Theme.BorderSubtle);
        int m = Math.Min(w.Days.Count, 7); float footH = 44 * s;
        if (m > 0)
        {
            float lo = 999, hi = -999; for (int i = 0; i < m; i++) { lo = MathF.Min(lo, w.Days[i].lo); hi = MathF.Max(hi, w.Days[i].hi); }
            float rh = (d.H - y - p * .5f - footH) / m, bx = p + 150 * s, bw = d.W - bx - p - 44 * s;
            for (int i = 0; i < m; i++)
            {
                var q = w.Days[i]; float cy = y + rh * (i + .5f) + 2 * s; string name = i == 0 ? d.T("Сьогодні", "Today") : Day(en, q.d);
                c.Text(name, p, cy + 5 * s, 13.5f * s, i == 0 ? Theme.InkPrimary : Theme.InkSecondary, i == 0 ? 2 : 1, 0, 96 * s); Glyph(c, q.c, true, p + 100 * s, cy - 11 * s, 22 * s);
                c.TextT(Deg(q.lo), bx - 8 * s, cy + 5 * s, 13 * s, Theme.InkMuted, 1, 2); c.TextT(Deg(q.hi), d.W - p, cy + 5 * s, 14 * s, Theme.InkPrimary, 2, 2);
                float a = (q.lo - lo) / MathF.Max(1, hi - lo), b = (q.hi - lo) / MathF.Max(1, hi - lo); c.Rect(bx, cy - 2.5f * s, bw, 5 * s, 2.5f * s, Theme.BgSurfacePressed);
                c.Grad(bx + bw * a, cy - 2.5f * s, MathF.Max(5 * s, bw * (b - a)), 5 * s, 2.5f * s, 0xFF7CC4FF, 0xFFFFC24A, 0);
            }
        }
        float fy = d.H - p - 24 * s; c.Rect(p, fy - 12 * s, d.W - p * 2, 1, 0, Theme.BorderSubtle);
        string upd = d.Data.WxUpdated != default ? d.T("Оновлено ", "Updated ") + d.Data.WxUpdated.ToString("HH:mm") : d.T("Погода Open-Meteo", "Open-Meteo weather");
        c.Text(upd, p, fy + 10 * s, 12 * s, Theme.InkMuted, 1, 0, d.W - p * 2 - 140 * s);
        string chg = d.T("Змінити місто", "Change city"); float cw2 = MathF.Min(150 * s, c.Measure(chg, 12.5f * s, 2) + 24 * s), cx2 = d.W - p - cw2;
        App app = d.App;
        float chH = d.Ui.Button(c, "pkcity", cx2, fy - 4 * s, cw2, 26 * s, () => app.Desk.Panel.Show("wid:wx"));
        c.Rect(cx2, fy - 4 * s, cw2, 26 * s, 13 * s, Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, chH));
        c.Text(chg, cx2 + cw2 / 2, fy + 13.5f * s, 12.5f * s, Theme.AccentCyan, 2, 1, cw2 - 12 * s);
    }
    public override void Draw(in Draw d)
    {
        Canvas c = d.C; float p = Pad(d), s = d.S; bool en = d.App.C.En; Wx w = d.Data.Wx;
        if (w == null)
        {
            Data dt = d.Data; App app = d.App;
            if (double.IsNaN(app.C.WLat) && !app.C.IpGeoConsent)
                d.Empty("wxpick", Cloud, d.T("Місто не вибрано", "No city selected"), d.T("Вибрати місто", "Choose city"), () => app.Desk.Panel.Show("wid:wx"));
            else if (dt.WxFail)
                d.Error("wxagain", d.T("Погода недоступна", "Weather unavailable"), d.T("Перевір з’єднання або місто", "Check connection or city"), d.T("Спробувати ще", "Try again"), dt.WxAgain);
            else
                d.Empty("wxwait", Cloud, d.T("Оновлюю прогноз…", "Loading forecast…"), "", null);
            return;
        }
        string city = w.City != "" ? w.City : d.T("Тут", "Here"), cond = Wx.Name(w.Code, en); var t = w.Days.Count > 0 ? w.Days[0] : (DateTime.Today, w.T, w.T, w.Code); string hl = d.T("Макс. ", "H ") + Deg(t.Item2) + "  " + d.T("Мін. ", "L ") + Deg(t.Item3);
        if (d.Bw == 1)
        {
            c.Text(city, p, p + 13 * s, 14 * s, Theme.InkPrimary, 2, 0, d.W - p * 2 - 40 * s); Glyph(c, w.Code, w.Day, d.W - p - 34 * s, p - 4 * s, 34 * s);
            c.TextT(Deg(w.T), p - 2 * s, p + 82 * s, 52 * s, Theme.InkPrimary, 0, 0, -1.5f * s); c.Text(cond, p, d.H - p - 20 * s, 13 * s, Theme.InkSecondary, 1, 0, d.W - p * 2); c.Text(hl, p, d.H - p - 2 * s, 12 * s, Theme.InkMuted, 1, 0, d.W - p * 2); return;
        }
        // the head: the place, the temperature, the picture, the hours
        float hh = d.Bh == 1 ? d.H : 172 * s;
        c.Text(city, p, p + 14 * s, 15 * s, Theme.InkPrimary, 2, 0, 106 * s); c.TextT(Deg(w.T), p - 2 * s, p + 84 * s, 54 * s, Theme.InkPrimary, 0, 0, -1.5f * s);
        Glyph(c, w.Code, w.Day, p + 114 * s, p - 4 * s, 38 * s);
        c.Text(cond, p, hh - p - 20 * s, 13 * s, Theme.InkSecondary, 1, 0, 160 * s); c.Text(hl, p, hh - p - 2 * s, 12 * s, Theme.InkMuted, 1, 0, 160 * s);
        int n = Math.Min(w.Hours.Count, 4); float x0 = 178 * s, cw = (d.W - x0 - p) / Math.Max(1, n), fs = 12.5f * s; fs *= MathF.Min(1, (cw - 6 * s) / MathF.Max(1, c.Measure(Hour(20, d.App.C.H12), fs, 1)));
        c.Rect(x0 - 12 * s, p + 4 * s, 1, hh - p * 2 - 8 * s, 0, Theme.BorderSubtle);
        for (int i = 0; i < n; i++)
        {
            var h = w.Hours[i]; float cx = x0 + cw * (i + .5f); string hr = Hour(h.h, d.App.C.H12);
            c.TextT(hr, cx, p + 18 * s, fs, Theme.InkSecondary, 1, 1); Glyph(c, h.c, h.day, cx - 13 * s, hh / 2 - 15 * s, 26 * s); c.TextT(Deg(h.t), cx, hh - p - 4 * s, 15 * s, Theme.InkPrimary, 2, 1);
        }
        if (d.Bh == 1) return;
        // the week: one row a day, the bar shows the day's range against the whole week
        c.Rect(p, hh, d.W - p * 2, 1, 0, Theme.BorderSubtle); int m = Math.Min(w.Days.Count, 5); if (m == 0) return;
        float lo = 999, hi = -999; for (int i = 0; i < m; i++) { lo = MathF.Min(lo, w.Days[i].lo); hi = MathF.Max(hi, w.Days[i].hi); }
        float rh = (d.H - hh - p * .6f) / m, bx = p + 150 * s, bw = d.W - bx - p - 44 * s;
        for (int i = 0; i < m; i++)
        {
            var q = w.Days[i]; float cy = hh + rh * (i + .5f) + 2 * s; string name = i == 0 ? d.T("Сьогодні", "Today") : Short(en, ((int)q.d.DayOfWeek + 6) % 7);
            c.Text(name, p, cy + 5 * s, 14 * s, i == 0 ? Theme.InkPrimary : Theme.InkSecondary, i == 0 ? 2 : 1, 0, 70 * s); Glyph(c, q.c, true, p + 76 * s, cy - 12 * s, 24 * s);
            c.TextT(Deg(q.lo), bx - 8 * s, cy + 5 * s, 13 * s, Theme.InkMuted, 1, 2); c.TextT(Deg(q.hi), d.W - p, cy + 5 * s, 14 * s, Theme.InkPrimary, 2, 2);
            float a = (q.lo - lo) / MathF.Max(1, hi - lo), b = (q.hi - lo) / MathF.Max(1, hi - lo); c.Rect(bx, cy - 2.5f * s, bw, 5 * s, 2.5f * s, Theme.BgSurfacePressed);
            c.Grad(bx + bw * a, cy - 2.5f * s, MathF.Max(5 * s, bw * (b - a)), 5 * s, 2.5f * s, 0xFF7CC4FF, 0xFFFFC24A, 0);
        }
    }
}
