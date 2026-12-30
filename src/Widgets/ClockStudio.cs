using System;
using System.Globalization;

namespace Yamato;

sealed partial class Clock
{
    // All dimensions are derived from the actual widget. The preview uses this same
    // drawing code at a reduced canvas scale, including tabular digits and tick marks.
    static void Studio(in Draw d, int look, DateTime time, string value, string date)
    {
        var c = d.C;
        var config = d.App.C;
        float w = d.W, h = d.H, cx = w / 2, cy = h / 2, u = Math.Min(h, w * .52f);
        uint ink = d.Light ? 0xFF131E2Fu : 0xFFFAFBFFu;
        uint shadow = d.Light ? 0x45FFFFFFu : 0x54040712u;
        uint tint = d.Light ? Col.Mix(d.A, 0xFF07121C, .60f) : Col.Mix(d.A, Col.White, .35f);
        uint pastel = Col.Mix(d.A, Col.White, .53f);
        string hour = value[..value.IndexOf(':')].PadLeft(2, '0'), minute = time.ToString("mm");
        string second = time.ToString("ss");
        string meridiem = config.H12 ? (time.Hour < 12 ? " AM" : " PM") : "";
        var culture = CultureInfo.GetCultureInfo(config.En ? "en-US" : "uk-UA");
        string day = time.ToString("ddd", culture).TrimEnd('.').ToUpperInvariant();
        string month = time.ToString("MMM", culture).TrimEnd('.').ToUpperInvariant();
        float mins = time.Minute + (config.Sec ? time.Second / 60f : 0);
        float hourTurn = (time.Hour % 12 + mins / 60f) / 12;
        float minuteTurn = mins / 60;
        void Digits(string s, float x, float y, float width, float height, int weight, uint color, float track = -.025f)
        {
            float fs = Fit(c, s, weight, width, height, track), baseline = y + fs * c.Font.Face(weight).CapH / 2;
            c.TextT(s, x, baseline + u * .014f, fs, shadow, weight, 1, track * fs);
            c.TextT(s, x, baseline, fs, color, weight, 1, track * fs);
        }
        void Caption(string s, float x, float y, float size, float width, uint color)
        {
            float track = size * .10f;
            float need = c.Measure(s, size, 2, track); if (need > width) size *= width / need * .985f;   // a little less than the room: a size that fits it exactly was cut by the rounding of the letters
            c.Text(s, x, y + size * .44f, size, shadow, 2, 1, width, size * .10f);
            c.Text(s, x, y + size * .36f, size, color, 2, 1, width, size * .10f);
        }
        switch (look)
        {
            case 10:
            case 11:
            {
                bool orbit = look == 10;
                float r = .465f * u, x = orbit ? cx : cx - Math.Min(w * .255f, u * .87f);
                if (orbit) r = .49f * u;
                c.Shadow(x-r, cy-r, 2*r, 2*r, r, .08f*u, 0x3A020614);
                c.Dot(x, cy, r, orbit ? 0xBE081222 : 0xFFF9F3E5);
                void Tick(float turn, float a, float b, float thickness, uint color)
                {
                    float dx = MathF.Sin(turn * MathF.Tau)*r, dy = -MathF.Cos(turn * MathF.Tau)*r;
                    c.Hand(x+a*dx, cy+a*dy, x+b*dx, cy+b*dy, thickness*r, color);
                }
                if (orbit)
                {
                    void Track(float radius, float turn, uint color)
                    {
                        float rad = r * radius;
                        c.Ring(x, cy, rad, r*.04f, 0, 1, 0x2EFFFFFF, 0x2EFFFFFF);
                        c.Ring(x, cy, rad, r*.04f, 0, turn, Col.A(color,.46f), color);
                        float a = MathF.Tau * turn;
                        c.Dot(x + (rad-.02f*r)*MathF.Sin(a), cy - (rad-.02f*r)*MathF.Cos(a), .047f*r, color);
                    }
                    Track(.97f, minuteTurn, pastel);
                    Track(.845f, hourTurn, Col.Mix(d.B, Col.White, .45f));
                    if (config.Sec) Track(.72f, time.Second / 60f, Col.White);
                    Digits(hour + ":" + minute, x, cy, r*1.16f, r*.39f, 3, Col.White);
                    Caption(day + " " + time.Day, x, cy - r*.33f, r*.139f, r*.89f, pastel);
                    Caption((config.Sec ? second : month) + meridiem, x, cy + r*.33f, r*.134f, r*.93f, Col.White);
                }
                else
                {
                    const uint navy = 0xFF142431, red = 0xFFF05037;
                    for (int i = 0; i < 60; i++)
                    {
                        bool big = i % 5 == 0;
                        Tick(i/60f, big ? .74f : .86f, .90f, big ? .035f : .011f, i == 0 ? red : big ? navy : 0x80556773);
                    }
                    Tick(hourTurn, -.08f, .47f, .086f, navy);
                    Tick(minuteTurn, -.1f, .69f, .046f, navy);
                    if (config.Sec) Tick(time.Second/60f, -.19f, .8f, .017f, red);
                    c.Dot(x, cy, .063f*r, red);
                    float start = x+r+.10f*u, width = Math.Min(w-start, u*1.77f), mid = start+width/2;
                    Caption(day + "  /  " + time.Day + " " + month, mid, cy-.24f*u, .11f*u, width, ink);
                    Digits(hour + ":" + minute, mid, cy, width, .31f*u, 3, ink);
                    Caption(time.Year + meridiem, mid, cy+.24f*u, .104f*u, width, tint);
                }
                return;
            }
            case 12:
            {
                float width = Math.Min(w*.96f, u*3.45f), left = cx-width/2;
                c.Rect(left+width*.71f, cy-u*.30f, u*.014f, u*.6f, u*.007f, tint);
                Digits(value, left+width*.33f, cy, width*.63f, u*.59f, 3, ink, -.05f);
                float x = left+width*.86f;
                Caption(day+meridiem, x, cy-u*.185f, u*.14f, width*.23f, tint);
                Digits(time.ToString("dd"), x, cy+.035f*u, width*.23f, u*.21f, 1, ink);
                Caption(month, x, cy+u*.242f, .095f*u, width*.2f, ink);
                return;
            }
            case 13:
            {
                string digits = hour + minute + (config.Sec ? second : "");
                float tile = Math.Min(w / (digits.Length*1.12f+.28f), u*.46f), ht = tile*1.38f;
                float x = cx - tile * (digits.Length * 1.09f + .2f*(digits.Length/2-1) - .09f) / 2;
                for (int i = 0; i < digits.Length; i++)
                {
                    if (i > 0 && i % 2 == 0) x += tile*.20f;
                    float y = cy-ht*.62f;
                    c.Grad(x,y,tile,ht,tile*.105f,0xFF29323E,0xFF0C121E,90);
                    c.Line(x,y,tile,ht,tile*.105f,1,0x55FFFFFF);
                    Digits(digits[i].ToString(),x+tile*.50f,y+ht*.5f,tile*.84f,ht*.71f,3,i < 2 ? pastel : Col.White);
                    c.Rect(x,y+ht*.5f,tile,tile*.026f,0,0xCC071019);
                    x += tile*1.09f;
                }
                Caption(date.ToUpperInvariant(), cx, cy+ht*.61f, tile*.254f, w*.89f, ink);
                return;
            }
            case 14:
            {
                float width = w*.95f;
                Digits(value, cx, cy-u*.052f, width, u*.58f, 3, ink, -.043f);
                float y = cy+u*.353f;
                Caption(date.ToUpperInvariant(),cx,y,u*.099f,width*.64f,ink);
                c.Rect(cx-width*.46f,y,width*.11f,u*.008f,1,tint);
                c.Rect(cx+width*.35f,y,width*.11f,u*.008f,1,tint);
                return;
            }
            case 15:
            {
                float x = cx-.18f*u;
                Digits(hour,x,cy-.225f*u,u*.8f,u*.424f,3,ink,-.047f);
                Digits(minute,x,cy+.225f*u,u*.8f,u*.424f,3,tint,-.047f);
                x = cx+.51f*u;
                c.Rect(x-.18f*u,cy-.41f*u,.012f*u,.82f*u,1,Col.A(ink,.53f));
                Caption(day,x,cy-.25f*u,.10f*u,.288f*u,ink);
                Digits(time.ToString("dd"),x,cy-.095f*u,.27f*u,.145f*u,2,ink);
                Caption(month,x,cy+.067f*u,.08f*u,.29f*u,ink);
                Caption((config.Sec ? second : "")+meridiem,x,cy+.31f*u,.10f*u,.29f*u,tint);
                return;
            }
            case 16:
            {
                float r=.46f*u;
                c.Dot(cx-.43f*u,cy,r,0xED0F1627);
                c.Dot(cx+.43f*u,cy,r,pastel);
                Digits(hour,cx-.45f*u,cy,.63f*u,.35f*u,3,Col.White);
                Digits(minute,cx+.45f*u,cy,.63f*u,.35f*u,3,0xFF0B1421);
                Caption(day+meridiem,cx-.45f*u,cy-.264f*u,.081f*u,.49f*u,pastel);
                if (config.Sec) c.Ring(cx+.43f*u,cy,r*.94f,.013f*u,0,time.Second/60f,0xFF182240,0xFF182240);
                return;
            }
            case 18:   // TERMINAL: a command, its answer in large mono digits, a thin calm cursor (it does not blink), the date as a comment
            {
                const int mono = Theme.MonoW, bold = Theme.MonoBoldW;
                float fs = MathF.Min(w * .90f / (c.MeasureT(Wide(value), 100, bold) / 100 + .16f), h * .60f), cap = fs * c.Font.Face(bold).CapH;
                float tw = c.MeasureT(Wide(value), fs, bold), cur = MathF.Max(2, fs * .055f), small = Math.Clamp(fs * .165f, 11, 26), left = cx - (tw + fs * .08f + cur) / 2, y = cy + cap * .5f + small * .10f;
                uint soft = Col.A(ink, .72f);
                void Line(string s, float x, float yy, uint color, int weight) { c.Text(s, x + 1, yy + 1.5f, small, shadow, weight); c.Text(s, x, yy, small, color, weight); }
                float top = y - cap - small * .85f, px = left + c.Measure("yamato", small, bold);
                Line("yamato", left, top, tint, bold); Line(":~$ ", px, top, soft, mono); Line("date +%T", px + c.Measure(":~$ ", small, mono), top, ink, mono);
                c.TextT(value, left, y + u * .012f, fs, shadow, bold); c.TextT(value, left, y, fs, ink, bold);
                c.Rect(left + tw + fs * .08f, y - cap, cur, cap, 0, Col.A(tint, .6f));
                Line("# " + date.ToLower(culture), left, y + small * 1.75f, soft, mono);
                return;
            }
            case 19:   // CHARACTERS: large digits put together from small signs, like the eye of code. Every sign turns into another one in its own time, a few in a second
            {
                const string signs = "01#%&$@80XWM{}=+"; const int bold = Theme.MonoBoldW;
                int cols = 0; foreach (char ch in value) cols += ch is >= '0' and <= '9' ? 12 : 4; cols -= 2;
                float one = c.Measure("0", 100, bold) / 100, ds = Math.Clamp(h * .075f, 11, 30), size = MathF.Min(w * .96f / (cols * one), (h - ds * 2.3f) / (7 * one * 2 * .92f));
                float cw = size * one, ch2 = cw * 2 * .92f, x0 = cx - cols * cw / 2, y0 = (h - 7 * ch2 - ds * 1.9f) / 2; uint seed = (uint)(time.Hour * 60 + time.Minute); bool still = config.ReducedMotion || Force >= 0; long now = time.Ticks / TimeSpan.TicksPerSecond;
                for (int pass = 0; pass < 2; pass++)   // first a dark ground with a breath of light in the shape of the digits, then the signs
                for (int row = 0; row < 7; row++)
                {
                    float x = x0, yy = y0 + (row + .5f) * ch2 + size * .35f; uint place = (uint)row * 977;
                    foreach (char ch in value)
                    {
                        place += 131; bool digit = ch is >= '0' and <= '9'; int wide = digit ? 10 : 2;
                        for (int k = 0; k < wide; k++)
                        {
                            bool on = digit ? Look.Lit(ch, k / 2, row) : ch == ':' && row is 2 or 4; if (!on) continue;
                            uint own = unchecked((place + (uint)k * 7919) * 2654435761u); own ^= own >> 15; long turn = 12 + own % 9; uint q = unchecked(own + (still ? seed : (uint)((now + own % 180) / turn)) * 2246822519u); q ^= q >> 13; q = unchecked(q * 3266489917u); q ^= q >> 16; string sign = signs[(int)(q % (uint)signs.Length)].ToString();
                            float gx = x + k * cw; if (pass == 0) { if (k % 2 == 0) { c.Rect(gx - cw * .3f, y0 + row * ch2 - cw * .3f, cw * 2.6f, ch2 + cw * .6f, cw * .5f, 0xC4000000u); } continue; }
                            c.Rect(gx, y0 + row * ch2, cw, ch2, 0, Col.A(ink, .15f)); c.Text(sign, gx + 1, yy + 1.5f, size, shadow, bold); c.Text(sign, gx, yy, size, (q >> 8) % 7 == 0 ? tint : Col.A(ink, .78f + (q >> 16) % 5 * .055f), bold);
                        }
                        x += (wide + 2) * cw;
                    }
                }
                float by = y0 + 7 * ch2 + ds * 1.5f; string line = "// " + date.ToLower(culture); c.Text(line, cx + 1, by + 1.5f, ds, shadow, Theme.MonoW, 1, w); c.Text(line, cx, by, ds, Col.A(ink, .8f), Theme.MonoW, 1, w);
                return;
            }
            default:
                Digits(value,cx,cy-.056f*u,w*.92f,.43f*u,0,ink,.082f);
                Caption(date.ToUpperInvariant(),cx,cy+.287f*u,.099f*u,w*.82f,ink);
                c.Dot(cx,cy-.388f*u,.024f*u,tint);
                return;
        }
    }
}
