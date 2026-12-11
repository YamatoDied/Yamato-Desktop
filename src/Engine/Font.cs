using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;

namespace Yamato;

/// <summary>Turns outlines into a grey picture: every line adds its signed area to the pixels it crosses, one sum along the row gives the coverage.</summary>
sealed class Raster
{
    float[] a = new float[4096]; int w, h;
    public void Begin(int width, int height) { w = width + 2; h = height; int n = w * h + 4; if (a.Length < n) a = new float[n]; else Array.Clear(a, 0, n); }
    public void Line(float ax, float ay, float bx, float by)
    {
        if (ay == by) return;
        float dir = 1; if (ay > by) { dir = -1; (ax, bx) = (bx, ax); (ay, by) = (by, ay); }
        float k = (bx - ax) / (by - ay), x = ax; if (ay < 0) x -= ay * k;
        for (int y = Math.Max(0, (int)ay), end = Math.Min(h, (int)MathF.Ceiling(by)); y < end; y++)
        {
            int row = y * w; float dy = Math.Min(y + 1, by) - Math.Max(y, ay), xn = x + k * dy, d = dy * dir;
            float x0 = Math.Clamp(Math.Min(x, xn), 0, w - 2), x1 = Math.Clamp(Math.Max(x, xn), 0, w - 2), f0 = MathF.Floor(x0), c1 = MathF.Ceiling(x1); int i0 = (int)f0, i1 = (int)c1;
            if (i1 <= i0 + 1) { float m = .5f * (x0 + x1) - f0; a[row + i0] += d - d * m; a[row + i0 + 1] += d * m; }
            else
            {
                float s = 1 / (x1 - x0), xf = x0 - f0, a0 = .5f * s * (1 - xf) * (1 - xf), xe = x1 - c1 + 1, am = .5f * s * xe * xe;
                a[row + i0] += d * a0;
                if (i1 == i0 + 2) a[row + i0 + 1] += d * (1 - a0 - am);
                else
                {
                    float a1 = s * (1.5f - xf); a[row + i0 + 1] += d * (a1 - a0);
                    for (int i = i0 + 2; i < i1 - 1; i++) a[row + i] += d * s;
                    a[row + i1 - 1] += d * (1 - (a1 + (i1 - i0 - 3) * s) - am);
                }
                a[row + i1] += d * am;
            }
            x = xn;
        }
    }
    public void Quad(float ax, float ay, float cx, float cy, float bx, float by)
    {
        float dd = MathF.Abs(ax - 2 * cx + bx) + MathF.Abs(ay - 2 * cy + by); int n = 1 + (int)MathF.Min(24, MathF.Sqrt(dd * 2)); float px = ax, py = ay;
        for (int i = 1; i <= n; i++) { float t = (float)i / n, u = 1 - t, x = u * u * ax + 2 * u * t * cx + t * t * bx, y = u * u * ay + 2 * u * t * cy + t * t * by; Line(px, py, x, y); px = x; py = y; }
    }
    public void Cubic(float ax, float ay, float cx, float cy, float ex, float ey, float bx, float by)
    {
        int n = 2 + (int)MathF.Min(40, MathF.Sqrt(MathF.Abs(ax - cx) + MathF.Abs(ay - cy) + MathF.Abs(cx - ex) + MathF.Abs(cy - ey) + MathF.Abs(ex - bx) + MathF.Abs(ey - by)) * 1.5f); float px = ax, py = ay;
        for (int i = 1; i <= n; i++)
        {
            float t = (float)i / n, u = 1 - t, b0 = u * u * u, b1 = 3 * u * u * t, b2 = 3 * u * t * t, b3 = t * t * t;
            float x = b0 * ax + b1 * cx + b2 * ex + b3 * bx, y = b0 * ay + b1 * cy + b2 * ey + b3 * by; Line(px, py, x, y); px = x; py = y;
        }
    }
    public byte[] End(int width, int height)
    {
        byte[] o = new byte[width * height];
        for (int y = 0; y < height; y++) { float s = 0; for (int x = 0; x < width; x++) { s += a[y * w + x]; o[y * width + x] = (byte)(MathF.Min(1, MathF.Abs(s)) * 255 + .5f); } }
        return o;
    }
}

/// <summary>A TrueType font file. It is mapped, not read: only the pages with used letters take memory.</summary>
sealed unsafe class FontFile : IDisposable
{
    readonly byte* p; readonly long size; readonly MemoryMappedFile mm; readonly MemoryMappedViewAccessor va;
    int glyf, loca, hmtx, cmap, locaLong, nHm, nGlyphs; readonly Dictionary<int, int> gids = new();
    public float Upm, Ascent, Descent, CapH; public bool Ok;
    bool disposed;

    public FontFile(string path)
    {
        try
        {
            size = new FileInfo(path).Length; if (size < 100) return;
            mm = MemoryMappedFile.CreateFromFile(path, FileMode.Open, null, 0, MemoryMappedFileAccess.Read); va = mm.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
            byte* q = null; va.SafeMemoryMappedViewHandle.AcquirePointer(ref q); p = q;
            int off = U32(0) == 0x74746366 ? U32(12) : 0;   // 'ttcf': a collection, take the first font
            int head = 0, hhea = 0, maxp = 0, os2 = 0, n = U16(off + 4);
            for (int i = 0; i < n; i++)
            {
                int r = off + 12 + i * 16, t = U32(r), at = U32(r + 8);
                switch (t) { case 0x68656164: head = at; break; case 0x68686561: hhea = at; break; case 0x6D617870: maxp = at; break; case 0x676C7966: glyf = at; break; case 0x6C6F6361: loca = at; break; case 0x686D7478: hmtx = at; break; case 0x636D6170: cmap = at; break; case 0x4F532F32: os2 = at; break; }
            }
            if (glyf == 0 || loca == 0 || head == 0 || hhea == 0 || cmap == 0) return;   // outlines in the CFF form (some .otf) are not read
            Upm = U16(head + 18); locaLong = U16(head + 50); Ascent = S16(hhea + 4) / Upm; Descent = -S16(hhea + 6) / Upm; nHm = U16(hhea + 34); nGlyphs = U16(maxp + 4);
            CapH = os2 != 0 && U16(os2) >= 2 ? S16(os2 + 88) / Upm : .7f; if (CapH < .3f || CapH > 1) CapH = .7f;
            int best = 0, rank = -1;
            for (int i = 0, c = U16(cmap + 2); i < c; i++)
            {
                int pl = U16(cmap + 4 + i * 8), en = U16(cmap + 6 + i * 8), at = cmap + U32(cmap + 8 + i * 8), f = U16(at), k = f == 12 ? 2 : f == 4 && (pl == 3 && en == 1 || pl == 0) ? 1 : -1;
                if (k > rank) { rank = k; best = at; }
            }
            cmap = best; Ok = rank > 0;
        }
        catch (Exception) { Ok = false; }
    }
    public void Dispose()
    {
        if (disposed) return; disposed = true;
        try { if (p != null) va?.SafeMemoryMappedViewHandle.ReleasePointer(); } catch (Exception) { }
        va?.Dispose(); mm?.Dispose();
    }
    byte U8(ref int o) { if (o < 0 || o >= size) throw new InvalidDataException(); return p[o++]; }
    int U16(int o) { if (o < 0 || o + 2 > size) throw new InvalidDataException(); return p[o] << 8 | p[o + 1]; }
    int S16(int o) => (short)U16(o);
    int U32(int o) => U16(o) << 16 | U16(o + 2);

    public int Gid(int ch)
    {
        if (gids.TryGetValue(ch, out int g)) return g;
        try { g = Find(ch); } catch (InvalidDataException) { g = 0; }
        gids[ch] = g; return g;
    }
    int Find(int ch)
    {
        if (U16(cmap) == 12)
        {
            int lo = 0, hi = U32(cmap + 12) - 1;
            while (lo <= hi) { int m = (lo + hi) / 2, r = cmap + 16 + m * 12; if (ch < U32(r)) hi = m - 1; else if (ch > U32(r + 4)) lo = m + 1; else return U32(r + 8) + ch - U32(r); }
            return 0;
        }
        if (ch > 0xFFFF) return 0;
        int n = U16(cmap + 6) / 2, end = cmap + 14;
        for (int i = 0; i < n; i++)
        {
            if (U16(end + i * 2) < ch) continue;
            int st = U16(end + 2 + n * 2 + i * 2); if (st > ch) return 0;
            int dl = U16(end + 2 + n * 4 + i * 2), ra = end + 2 + n * 6 + i * 2, ro = U16(ra);
            if (ro == 0) return (ch + dl) & 0xFFFF;
            int g = U16(ra + ro + (ch - st) * 2); return g == 0 ? 0 : (g + dl) & 0xFFFF;
        }
        return 0;
    }
    public float Advance(int gid) { try { return U16(hmtx + Math.Min(gid, nHm - 1) * 4) / Upm; } catch (InvalidDataException) { return .5f; } }

    /// <summary>the outline as x, y, on-curve triples; a contour ends where the fourth value is 1</summary>
    public void Outline(int gid, List<(float x, float y, bool on, bool end)> o, float a = 1, float b = 0, float c = 0, float d = 1, float e = 0, float f = 0, int depth = 0)
    {
        if (gid < 0 || gid >= nGlyphs || depth > 5) return;
        int s = locaLong != 0 ? U32(loca + gid * 4) : U16(loca + gid * 2) * 2, t = locaLong != 0 ? U32(loca + gid * 4 + 4) : U16(loca + gid * 2 + 2) * 2; if (t <= s) return;
        int g = glyf + s, nc = S16(g), q = g + 10;
        if (nc < 0)
        {
            for (int fl = 0x20; (fl & 0x20) != 0;)
            {
                fl = U16(q); int id = U16(q + 2); q += 4; float dx, dy, m00 = 1, m01 = 0, m10 = 0, m11 = 1;
                if ((fl & 1) != 0) { dx = S16(q); dy = S16(q + 2); q += 4; } else { dx = (sbyte)p[q]; dy = (sbyte)p[q + 1]; q += 2; }
                if ((fl & 2) == 0) dx = dy = 0;
                float F2() { float v = S16(q) / 16384f; q += 2; return v; }
                if ((fl & 8) != 0) m00 = m11 = F2(); else if ((fl & 0x40) != 0) { m00 = F2(); m11 = F2(); } else if ((fl & 0x80) != 0) { m00 = F2(); m01 = F2(); m10 = F2(); m11 = F2(); }
                Outline(id, o, a * m00 + c * m01, b * m00 + d * m01, a * m10 + c * m11, b * m10 + d * m11, a * dx + c * dy + e, b * dx + d * dy + f, depth + 1);
            }
            return;
        }
        int np = 0; Span<int> ends = nc <= 256 ? stackalloc int[nc] : new int[nc];
        for (int i = 0; i < nc; i++) { ends[i] = U16(q); q += 2; np = ends[i] + 1; }
        q += 2 + U16(q); if (np > 8000) return;
        byte[] flg = new byte[np]; int[] xs = new int[np];
        for (int i = 0; i < np;) { byte v = U8(ref q); flg[i++] = v; if ((v & 8) != 0) for (int r = U8(ref q); r > 0 && i < np; r--) flg[i++] = v; }
        for (int i = 0, x = 0; i < np; i++) { if ((flg[i] & 2) != 0) { int v = U8(ref q); x += (flg[i] & 16) != 0 ? v : -v; } else if ((flg[i] & 16) == 0) { x += S16(q); q += 2; } xs[i] = x; }
        for (int i = 0, y = 0, k = 0; i < np; i++)
        {
            if ((flg[i] & 4) != 0) { int v = U8(ref q); y += (flg[i] & 32) != 0 ? v : -v; } else if ((flg[i] & 32) == 0) { y += S16(q); q += 2; }
            bool last = k < nc && ends[k] == i; if (last) k++;
            o.Add((a * xs[i] + c * y + e, b * xs[i] + d * y + f, (flg[i] & 1) != 0, last));
        }
    }
}

struct Glyph { public short X, Y, W, H, Ox, Oy; public float Adv; }

/// <summary>All letters and icons that are on the screen live in one grey texture.</summary>
sealed unsafe class Atlas
{
    public const int S = 2048, SH = 1024; public uint Tex; public int Gen;   // Gen changes when the texture was emptied: everything drawn before must be drawn again
    readonly Dictionary<(int, int, int, int), Glyph> map = new(); readonly Dictionary<(string, int), Glyph> icons = new();
    readonly Raster ras = new(); readonly List<(float x, float y, bool on, bool end)> pts = new(); int px, py, rowH;
    readonly List<FontFile> fonts = new(); readonly int[] faces = new int[6]; readonly List<string> spare = new(); int spareAt;
    public FontFile Face(int weight) => fonts[faces[Math.Clamp(weight, 0, 5)]];

    /// <summary>The monospace voice of 2.1 (telemetry, keycaps, timecodes): weight slot 4 = regular, 5 = bold. Cascadia Mono, then Consolas; if neither exists the slots fall back to Segoe UI.</summary>
    public const int Mono = 4, MonoBold = 5;
    public static string[] FindMono(string fontsDir)
    {
        string Pick(params string[] n) { foreach (string s in n) { string p = Path.Combine(fontsDir, s); if (File.Exists(p)) return p; } return null; }
        return new[] { Pick("CascadiaMono.ttf", "CascadiaMonoPL.ttf", "consola.ttf"), Pick("CascadiaMono-Bold.ttf", "consolab.ttf", "CascadiaMono.ttf", "consola.ttf") };
    }

    public Atlas(string[] weights, IEnumerable<string> fallback, string[] mono = null)   // light, regular, semibold, bold; optional mono regular, mono bold
    {
        for (int i = 0; i < 4; i++)
        {
            var f = weights[i] != null && File.Exists(weights[i]) ? new FontFile(weights[i]) : null;
            if (f != null && f.Ok) { fonts.Add(f); faces[i] = fonts.Count - 1; } else faces[i] = -1;
        }
        spare.AddRange(fallback);
        while (fonts.Count == 0 && spareAt < spare.Count) { var f = new FontFile(spare[spareAt++]); if (f.Ok) fonts.Add(f); }
        if (fonts.Count == 0) throw new Exception("no usable font found");
        for (int i = 0; i < 4; i++) if (faces[i] < 0) { faces[i] = 0; for (int j = 1; j < 4; j++) { if (i - j >= 0 && faces[i - j] > 0) { faces[i] = faces[i - j]; break; } } }
        for (int m = 0; m < 2; m++)   // mono slots: a missing file reuses Segoe UI regular / bold, never a crash
        {
            string p = mono != null && m < mono.Length ? mono[m] : null; FontFile f = null;
            if (p != null && File.Exists(p)) { try { f = new FontFile(p); } catch (Exception) { f = null; } }
            if (f != null && f.Ok) { fonts.Add(f); faces[4 + m] = fonts.Count - 1; } else faces[4 + m] = faces[m == 0 ? 1 : 3];
        }
    }
    public void Init()
    {
        Tex = GL.Texture(GL.LINEAR); byte[] z = new byte[S * SH]; GL.PixelStorei(GL.UNPACK_ALIGNMENT, 1);
        fixed (byte* p = z) GL.TexImage2D(GL.TEXTURE_2D, 0, (int)GL.R8, S, SH, 0, GL.RED, GL.UBYTE, p);
    }
    (int font, int gid) Pick(int ch, int weight)
    {
        int f = faces[weight], g = fonts[f].Gid(ch); if (g != 0) return (f, g);
        for (int i = 0; i < fonts.Count; i++) if ((g = fonts[i].Gid(ch)) != 0) return (i, g);
        while (spareAt < spare.Count)
        {
            string s = spare[spareAt++]; if (!File.Exists(s)) continue;
            var n = new FontFile(s); if (!n.Ok) continue;
            fonts.Add(n); if ((g = n.Gid(ch)) != 0) return (fonts.Count - 1, g);
        }
        return (f, -1);   // nobody knows this letter: it is left out
    }
    public float Advance(int ch, int weight, float size) { var (f, g) = Pick(ch, weight); return g < 0 ? 0 : fonts[f].Advance(g) * size; }
    /// <summary>frac: the part of a pixel the letter starts at, in quarters</summary>
    public Glyph Get(int ch, int weight, float size, int frac)
    {
        int sz = (int)MathF.Round(size * 4); if (map.TryGetValue((ch, weight, sz, frac), out Glyph r)) return r;
        var (f, g) = Pick(ch, weight); size = sz / 4f;
        if (g >= 0)
        {
            r.Adv = fonts[f].Advance(g) * size; pts.Clear();
            try { fonts[f].Outline(g, pts); } catch (Exception) { pts.Clear(); }
            if (pts.Count > 2)
            {
                float k = size / fonts[f].Upm, x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
                foreach (var q in pts) { x0 = Math.Min(x0, q.x); x1 = Math.Max(x1, q.x); y0 = Math.Min(y0, q.y); y1 = Math.Max(y1, q.y); }
                float fx = frac / 4f; int ox = (int)MathF.Floor(x0 * k + fx) - 1, oy = (int)MathF.Floor(-y1 * k) - 1, w = (int)MathF.Ceiling(x1 * k + fx) + 1 - ox, h = (int)MathF.Ceiling(-y0 * k) + 1 - oy;
                ras.Begin(w, h);
                for (int i = 0; i < pts.Count;) { int e = i; while (e < pts.Count - 1 && !pts[e].end) e++; Contour(i, e, k, fx - ox, -oy); i = e + 1; }
                Put(ref r, ras.End(w, h), w, h); r.Ox = (short)ox; r.Oy = (short)oy;
            }
        }
        map[(ch, weight, sz, frac)] = r; return r;
    }
    void Contour(int s, int e, float k, float dx, float dy)
    {
        int n = e - s + 1; if (n < 2) return;
        (float x, float y, bool on) P(int i) { var q = pts[s + i % n]; return (q.x * k + dx, -q.y * k + dy, q.on); }
        int st = 0; while (st < n && !P(st).on) st++;
        float sx, sy; if (st == n) { st = 0; var a = P(0); var b = P(n - 1); sx = (a.x + b.x) / 2; sy = (a.y + b.y) / 2; st = -1; } else { var a = P(st); sx = a.x; sy = a.y; }
        float cx = sx, cy = sy, qx = 0, qy = 0; bool have = false;
        for (int i = 1; i <= n; i++)
        {
            var q = P(st + i);
            if (q.on) { if (have) ras.Quad(cx, cy, qx, qy, q.x, q.y); else ras.Line(cx, cy, q.x, q.y); cx = q.x; cy = q.y; have = false; }
            else { if (have) { float mx = (qx + q.x) / 2, my = (qy + q.y) / 2; ras.Quad(cx, cy, qx, qy, mx, my); cx = mx; cy = my; } qx = q.x; qy = q.y; have = true; }
        }
        if (have) ras.Quad(cx, cy, qx, qy, sx, sy); else ras.Line(cx, cy, sx, sy);
    }
    /// <summary>an icon: an SVG path (M L H V C Q A Z, both cases) drawn in a 24 x 24 box</summary>
    public Glyph Icon(string d, int size)
    {
        if (icons.TryGetValue((d, size), out Glyph r)) return r;
        ras.Begin(size, size); SvgPath.Draw(d, size / 24f, ras); Put(ref r, ras.End(size, size), size, size);
        icons[(d, size)] = r; return r;
    }
    void Put(ref Glyph g, byte[] pix, int w, int h)
    {
        if (w > S - 2 || h > SH - 2) return;
        if (px + w + 1 > S) { px = 0; py += rowH + 1; rowH = 0; }
        if (py + h + 1 > SH) { map.Clear(); icons.Clear(); px = py = rowH = 0; Gen++; }
        g.X = (short)px; g.Y = (short)py; g.W = (short)w; g.H = (short)h;
        GL.Bind(0, Tex); GL.PixelStorei(GL.UNPACK_ALIGNMENT, 1);
        fixed (byte* p = pix) GL.TexSubImage2D(GL.TEXTURE_2D, 0, px, py, w, h, GL.RED, GL.UBYTE, p);
        px += w + 1; rowH = Math.Max(rowH, h);
    }
}

static class SvgPath
{
    public static void Draw(string d, float k, Raster r)
    {
        int i = 0; char c = 'M'; float x = 0, y = 0, sx = 0, sy = 0, lx = 0, ly = 0;
        float N()
        {
            while (i < d.Length && (d[i] == ' ' || d[i] == ',')) i++;
            int s = i; if (i < d.Length && (d[i] == '-' || d[i] == '+')) i++;
            bool dot = false; while (i < d.Length && (char.IsDigit(d[i]) || d[i] == '.' && !dot)) { if (d[i] == '.') dot = true; i++; }
            return float.Parse(d.AsSpan(s, i - s), NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        while (true)
        {
            while (i < d.Length && (d[i] == ' ' || d[i] == ',')) i++;
            if (i >= d.Length) break;
            if (char.IsLetter(d[i])) c = d[i++];
            bool rel = char.IsLower(c); float bx = rel ? x : 0, by = rel ? y : 0;
            switch (char.ToUpperInvariant(c))
            {
                case 'M': if (x != sx || y != sy) r.Line(x * k, y * k, sx * k, sy * k); x = sx = bx + N(); y = sy = by + N(); c = rel ? 'l' : 'L'; break;
                case 'L': { float a = bx + N(), b = by + N(); r.Line(x * k, y * k, a * k, b * k); x = a; y = b; break; }
                case 'H': { float a = bx + N(); r.Line(x * k, y * k, a * k, y * k); x = a; break; }
                case 'V': { float b = by + N(); r.Line(x * k, y * k, x * k, b * k); y = b; break; }
                case 'Q': { float q = bx + N(), w = by + N(), a = bx + N(), b = by + N(); r.Quad(x * k, y * k, q * k, w * k, a * k, b * k); x = a; y = b; break; }
                case 'C': { float q = bx + N(), w = by + N(), e = bx + N(), f = by + N(), a = bx + N(), b = by + N(); r.Cubic(x * k, y * k, q * k, w * k, e * k, f * k, a * k, b * k); x = a; y = b; lx = e; ly = f; break; }
                case 'S': { float q = 2 * x - lx, w = 2 * y - ly, e = bx + N(), f = by + N(), a = bx + N(), b = by + N(); r.Cubic(x * k, y * k, q * k, w * k, e * k, f * k, a * k, b * k); x = a; y = b; lx = e; ly = f; break; }
                case 'A': { float rx = N(), ry = N(), rot = N(); bool big = N() != 0, sw = N() != 0; float a = bx + N(), b = by + N(); Arc(r, k, x, y, rx, ry, big, sw, a, b); x = a; y = b; break; }
                case 'Z': r.Line(x * k, y * k, sx * k, sy * k); x = sx; y = sy; break;
                default: return;
            }
        }
        r.Line(x * k, y * k, sx * k, sy * k);
    }
    static void Arc(Raster r, float k, float x0, float y0, float rx, float ry, bool big, bool sweep, float x1, float y1)   // no rotation: the icons do not need it
    {
        float dx = (x0 - x1) / 2, dy = (y0 - y1) / 2, l = dx * dx / (rx * rx) + dy * dy / (ry * ry); if (l > 1) { l = MathF.Sqrt(l); rx *= l; ry *= l; }
        float q = rx * rx * dy * dy + ry * ry * dx * dx, s = q <= 0 ? 0 : MathF.Sqrt(MathF.Max(0, (rx * rx * ry * ry - q) / q)); if (big == sweep) s = -s;
        float cx = s * rx * dy / ry, cy = -s * ry * dx / rx, a0 = MathF.Atan2((dy - cy) / ry, (dx - cx) / rx), a1 = MathF.Atan2((-dy - cy) / ry, (-dx - cx) / rx), da = a1 - a0;
        if (sweep && da < 0) da += MathF.Tau; else if (!sweep && da > 0) da -= MathF.Tau;
        cx += (x0 + x1) / 2; cy += (y0 + y1) / 2; int n = 4 + (int)(MathF.Abs(da) * MathF.Sqrt(Math.Max(rx, ry) * k) * 1.6f); float px = x0, py = y0;
        for (int i = 1; i <= n; i++) { float t = a0 + da * i / n, x = cx + rx * MathF.Cos(t), y = cy + ry * MathF.Sin(t); r.Line(px * k, py * k, x * k, y * k); px = x; py = y; }
    }
}
