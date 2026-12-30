using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Yamato;

/// <summary>a colour as 0xAARRGGBB</summary>
static class Col
{
    public const uint White = 0xFFFFFFFF;
    public static uint A(uint c, float a) => (c & 0xFFFFFF) | (uint)(Math.Clamp(a, 0, 1) * (c >> 24) + .5f) << 24;
    public static uint Mix(uint a, uint b, float t)
    {
        t = Math.Clamp(t, 0, 1); uint r = 0;
        for (int s = 0; s < 32; s += 8) r |= (uint)(((a >> s) & 255) * (1 - t) + ((b >> s) & 255) * t + .5f) << s;
        return r;
    }
    public static uint Hex(string s, uint def = White) => s != null && s.Length == 7 && s[0] == '#' && uint.TryParse(s.AsSpan(1), System.Globalization.NumberStyles.HexNumber, null, out uint v) ? 0xFF000000 | v : def;
    /// <summary>hue 0..1</summary>
    public static uint Hsv(float h, float s, float v)
    {
        float F(float n) { float k = (n + h * 6) % 6; return v - v * s * MathF.Max(0, MathF.Min(MathF.Min(k, 4 - k), 1)); }
        return 0xFF000000 | (uint)(F(5) * 255) << 16 | (uint)(F(3) * 255) << 8 | (uint)(F(1) * 255);
    }
    public static float Lum(uint c) => (((c >> 16) & 255) * .2126f + ((c >> 8) & 255) * .7152f + (c & 255) * .0722f) / 255;
    /// <summary>OpenGL wants the bytes as R G B A</summary>
    public static uint Gl(uint c) => (c & 0xFF00FF00) | (c >> 16 & 255) | (c & 255) << 16;
}

[StructLayout(LayoutKind.Sequential)]
struct Inst { public float X, Y, W, H, V0, V1, V2, V3, L0, L1, L2, L3, K0, K1, K2, K3; public uint C1, C2; }

/// <summary>Everything drawn over the wallpaper: a list of rectangles, each with a kind (shape, letter, picture, ring, glass). One draw call for hundreds of them.
/// The coordinates are logical pixels; K turns them into real ones.</summary>
sealed unsafe class Canvas
{
    public Inst[] I = new Inst[512]; public int N; public float K = 1, Dx, Dy, Alpha = 1; float l0, l1, l2, l3; public Atlas Font;
    public bool HasClip; public float ClipL, ClipT, ClipR, ClipB;
    public struct Run { public uint Tex, Back; public int From; public float Bx, By, Bw, Bh; } public readonly List<Run> Runs = new();

    /// <summary>how much bigger the next things are drawn than usual (the size of the menus and buttons): their coordinates are then those of a smaller screen</summary>
    public float U = 1; public void Magnify(float u) { K = K / U * u; U = u; }
    /// <summary>the code style (Look.Code): every word is set in the mono font and every corner is nearly square, whoever draws it.
    /// The mono letters are wider, so the small ones are a tenth smaller: the words keep their places</summary>
    public bool Code; public const float CodeText = .9f, CodeCorner = 5; const float ShadeY = 1.1f;
    void Voice(ref float size, ref int weight) { if (!Code || weight >= Atlas.Mono) return; weight = weight < 2 ? Atlas.Mono : Atlas.MonoBold; if (size < 64) size *= CodeText; }
    /// <summary>circles stay round (dots, dials, round pictures), the rest gets the corner of a terminal window</summary>
    float Corner(float r, float w, float h) { if (!Code) return r; float m = MathF.Min(w, h); return MathF.Abs(w - h) < 1 && r * 2 >= m - .5f ? r : MathF.Min(r, m < 12 ? 1 : CodeCorner); }
    /// <summary>how dark the soft shadow under light letters and icons is (0 = none): on clear glass they lie straight on the wallpaper</summary>
    public float Shade;
    bool Shaded(uint c, out uint dark) { dark = 0; if (Shade <= 0 || tk != 1 || Dry || Col.Lum(c) < .45f) return false; dark = Col.A(0xFF03060Bu, Shade * (c >> 24) / 255f); return true; }
    public void Begin(Atlas f, float scale) { Font = f; N = 0; K = scale; U = 1; Dx = Dy = 0; Alpha = 1; Shade = 0; Code = Dry = false; behind = default; Thin = 1; Soft = 0; rl = rt = 1e9f; rr = rb = -1e9f; Runs.Clear(); NoClip(); }
    /// <summary>only measured, nothing is drawn: no letter is made and no GL is asked. Reach() tells how far everything goes</summary>
    public bool Dry; public int Cuts; float rl, rt, rr, rb;
    void Far(string s, float x, float y, float w, float size, int weight)
    {
        bool low = false; foreach (char ch in s) if (char.IsLower(ch) || ch is ',' or '/' or '(' or '_') { low = true; break; }
        rl = MathF.Min(rl, (x + Dx) * K); rr = MathF.Max(rr, (x + w + Dx) * K); rt = MathF.Min(rt, (y - size * Font.Face(weight).CapH + Dy) * K); rb = MathF.Max(rb, (y + size * (low ? .23f : .02f) + Dy) * K);
    }
    /// <summary>the box around all that was asked for since Begin, soft shadows left out. False = nothing</summary>
    public bool Reach(out float l, out float t, out float r, out float b)
    {
        l = rl; t = rt; r = rr; b = rb;
        for (int n = 0; n < N; n++) { ref Inst i = ref I[n]; if (i.K0 == 0 && i.V1 > 0) continue; l = MathF.Min(l, i.X); t = MathF.Min(t, i.Y); r = MathF.Max(r, i.X + i.W); b = MathF.Max(b, i.Y + i.H); }
        return r > l && b > t;
    }
    public void NoClip() { HasClip = false; l0 = l1 = -1e6f; l2 = l3 = 1e6f; }
    public void Clip(float x, float y, float w, float h) { HasClip = true; ClipL = x + Dx; ClipT = y + Dy; ClipR = ClipL + w; ClipB = ClipT + h; l0 = ClipL * K; l1 = ClipT * K; l2 = ClipR * K; l3 = ClipB * K; }

    ref Inst Add(float kind, float x, float y, float w, float h, uint c1, uint c2)
    {
        if (N == I.Length) Array.Resize(ref I, N * 2);
        ref Inst i = ref I[N++]; i = default; i.X = x; i.Y = y; i.W = w; i.H = h; i.K0 = kind; i.L0 = l0; i.L1 = l1; i.L2 = l2; i.L3 = l3;
        i.C1 = Col.Gl(Col.A(c1, Alpha)); i.C2 = Col.Gl(Col.A(c2, Alpha)); return ref i;
    }
    ref Inst Box(float kind, float x, float y, float w, float h, uint c1, uint c2) => ref Add(kind, (x + Dx) * K, (y + Dy) * K, w * K, h * K, c1, c2);

    public void Rect(float x, float y, float w, float h, float r, uint c) => Grad(x, y, w, h, r, c, c, 0);
    /// <summary>ang: 0 = left to right, 90 = top to bottom</summary>
    public void Grad(float x, float y, float w, float h, float r, uint a, uint b, float ang) { ref Inst i = ref Box(0, x, y, w, h, a, b); i.K1 = Corner(r, w, h) * K; i.V0 = ang * MathF.PI / 180; }
    public void Line(float x, float y, float w, float h, float r, float width, uint c) { ref Inst i = ref Box(0, x, y, w, h, c, c); i.K1 = Corner(r, w, h) * K; i.V2 = width * K; }
    public void Shadow(float x, float y, float w, float h, float r, float blur, uint c) { ref Inst i = ref Box(0, x, y, w, h, c, c); i.K1 = Corner(r, w, h) * K; i.V1 = blur * K; }
    /// <summary>from, sweep: parts of a circle (0..1), clockwise from the top</summary>
    public void Ring(float cx, float cy, float rad, float width, float from, float sweep, uint a, uint b)
    {
        if (sweep <= 0) return;
        ref Inst i = ref Box(3, cx - rad, cy - rad, rad * 2, rad * 2, a, b); i.V0 = from * MathF.Tau; i.V1 = MathF.Min(sweep, 1) * MathF.Tau; i.V2 = width * K;
    }
    public void Dot(float cx, float cy, float r, uint c) => Rect(cx - r, cy - r, r * 2, r * 2, r, c);
    /// <summary>the handle of a switch or a slider: round, square in the code style</summary>
    public void Knob(float cx, float cy, float r, uint c) { if (Code) Rect(cx - r, cy - r, r * 2, r * 2, 1, c); else Dot(cx, cy, r, c); }
    /// <summary>a clock hand: a thick line with round ends</summary>
    public void Hand(float x0, float y0, float x1, float y1, float width, uint c)
    {
        float px = (x0 + Dx) * K, py = (y0 + Dy) * K, qx = (x1 + Dx) * K, qy = (y1 + Dy) * K, w = width * K;
        ref Inst i = ref Add(5, MathF.Min(px, qx) - w, MathF.Min(py, qy) - w, MathF.Abs(px - qx) + w * 2, MathF.Abs(py - qy) + w * 2, c, c); i.V0 = px; i.V1 = py; i.V2 = qx; i.V3 = qy; i.K2 = w / 2;
    }
    /// <summary>glass: the blurred wallpaper, a dark tint, two coloured glows in the corners, a bright edge, optional RGBA tint</summary>
    public void Glass(float x, float y, float w, float h, float r, uint g1, uint g2, float dark, float light = 0, uint tint = 0)
    {
        float k0 = 4.0f + Math.Clamp(Alpha, 0f, 1f) * 0.48f;
        ref Inst i = ref Box(k0, x, y, w, h, g1, g2); i.K1 = Corner(r, w, h) * K; i.K2 = dark; i.K3 = light;
        if (tint != 0) { i.V0 = ((tint >> 16) & 255) / 255f; i.V1 = ((tint >> 8) & 255) / 255f; i.V2 = (tint & 255) / 255f; i.V3 = ((tint >> 24) & 255) / 255f; }
    }
    /// <summary>a widget drawn very small has a thinner glass edge, too (1 = as on the desktop)</summary>
    public float Thin = 1;
    /// <summary>how much the glass of a widget softens what is behind it (0 = clear): letters over the letters of an eye of code cannot be read</summary>
    public float Soft;
    Run behind;
    /// <summary>the glass drawn after this lies over a small picture of a whole wallpaper (in the settings) at x, y, w x h big. tex: that picture, 0 = the wallpaper of now; w = 0: over the wallpaper itself again</summary>
    public void Behind(float x, float y, float w, float h, uint tex = 0)
    {
        behind = new Run { Tex = Runs.Count > 0 ? Runs[^1].Tex : 0, Back = tex, Bx = (x + Dx) * K, By = (y + Dy) * K, Bw = w * K, Bh = h * K, From = N }; Runs.Add(behind);
    }
    /// <summary>clear glass: the sharp wallpaper shows through, softly blurred, bent at the edge like by a thick lens, with a thin bright rim and a breath of colour in it. dark: for a panel full of text; light: milk</summary>
    public void Lens(float x, float y, float w, float h, float r, float dark = 0, float light = .06f)
    {
        ref Inst i = ref Box(7, x, y, w, h, Col.White, Col.White); i.K1 = Corner(r, w, h) * K; i.K2 = dark; i.K3 = light; i.V0 = K * Thin;
    }
    public void Image(uint tex, float x, float y, float w, float h, float r, float u0 = 0, float v0 = 0, float u1 = 1, float v1 = 1)
    {
        if (tex == 0) return;
        Run run = behind; run.Tex = tex; run.From = N; Runs.Add(run);
        ref Inst i = ref Box(2, x, y, w, h, Col.White, Col.White); i.K1 = Corner(r, w, h) * K; i.V0 = u0; i.V1 = v0; i.V2 = u1 - u0; i.V3 = v1 - v0;
    }
    public void Icon(string path, float x, float y, float size, uint c)
    {
        if (Dry) { Rect(x, y, size, size, 0, c); return; }
        if (Shaded(c, out uint dark)) Icon(path, x, y + ShadeY, size, dark);
        int px = Math.Max(4, (int)MathF.Round(size * K)); Glyph g = Font.Icon(path, px); if (g.W == 0) return;
        ref Inst i = ref Add(1, MathF.Round((x + Dx) * K), MathF.Round((y + Dy) * K), g.W, g.H, c, c); i.V0 = g.X; i.V1 = g.Y; i.V2 = g.W; i.V3 = g.H;
    }

    public float Measure(string s, float size, int weight = 1, float track = 0)
    {
        Voice(ref size, ref weight); float w = 0; size *= K; foreach (Rune r in s.EnumerateRunes()) w += Font.Advance(r.Value, weight, size) + track * K;
        return (w - (s.Length > 0 ? track * K : 0)) / K;
    }
    /// <summary>"tabular" digits: every digit takes the width of the widest one, so a clock does not move when 1 turns into 8</summary>
    public float DigitW(float size, int weight) { Voice(ref size, ref weight); float m = 0; for (char ch = '0'; ch <= '9'; ch++) m = MathF.Max(m, Font.Advance(ch, weight, size * K) / K); return m; }
    public float MeasureT(string s, float size, int weight = 1, float track = 0)
    {
        if (string.IsNullOrEmpty(s)) return 0; Voice(ref size, ref weight);
        float dw = DigitW(size, weight), w = 0, sz = size * K; int n = 0;
        foreach (Rune r in s.EnumerateRunes()) { w += (r.Value >= '0' && r.Value <= '9' ? dw : Font.Advance(r.Value, weight, sz) / K) + track; n++; }
        return n > 0 ? w - track : 0;
    }
    public float TextT(string s, float x, float y, float size, uint c, int weight = 1, int align = 0, float track = 0, uint c2 = 0)
    {
        if (string.IsNullOrEmpty(s)) return 0; Voice(ref size, ref weight);
        float dw = DigitW(size, weight), w = MeasureT(s, size, weight, track), px = x - (align == 1 ? w / 2 : align == 2 ? w : 0), sz = size * K;
        if (Dry) { Far(s, px, y, w, size, weight); return w; }
        if (Shaded(c, out uint dark)) { TextT(s, px, y + ShadeY, size, dark, weight, 0, track); TextT(s, px, y - ShadeY * .5f, size, Col.A(dark, .4f), weight, 0, track); }
        int by = (int)MathF.Round((y + Dy) * K); uint col2 = c2 == 0 ? c : c2;
        foreach (Rune r in s.EnumerateRunes())
        {
            float adv = r.Value >= '0' && r.Value <= '9' ? dw : Font.Advance(r.Value, weight, sz) / K;
            float cx = (px + adv * .5f + Dx) * K - Font.Advance(r.Value, weight, sz) * .5f;
            float fl = MathF.Floor(cx), fr = cx - fl; int q = sz > 40 ? 0 : (int)(fr * 4);
            Glyph g = Font.Get(r.Value, weight, sz, q);
            if (g.W > 0) { ref Inst i = ref Add(tk, fl + g.Ox, by + g.Oy, g.W, g.H, c, col2); i.V0 = g.X; i.V1 = g.Y; i.V2 = g.W; i.V3 = g.H; if (tk == 6) { i.K1 = tr * K; i.K2 = td; i.K3 = tl; } }
            px += adv + track;
        }
        return w;
    }
    float tk = 1, tr, td, tl;
    /// <summary>the letters drawn after this are GLASS (until GlassOff): they bend and show the wallpaper behind them, with a lit rim. bevel: how wide the rounded edge is;
    /// dark / milk as in Glass(); the colour of Text() tints the glass (its alpha says how much), c2 = white with the alpha of the whole letter</summary>
    public void GlassOn(float bevel, float dark, float milk) { tk = 6; tr = bevel; td = dark; tl = milk; }
    public void GlassOff() => tk = 1;
    /// <summary>y is the line the letters stand on. align: 0 left, 1 centre, 2 right of x. max: the longest width, a longer text ends with "…"</summary>
    public float Text(string s, float x, float y, float size, uint c, int weight = 1, int align = 0, float max = 0, float track = 0, uint c2 = 0)
    {
        if (string.IsNullOrEmpty(s)) return 0; Voice(ref size, ref weight);
        float w = align != 0 || max > 0 ? Measure(s, size, weight, track) : 0;
        if (max > 0 && w > max)
        {
            Cuts++;   // the tests ask whether something important was cut
            float dots = Measure("…", size, weight), sum = 0; int cut = 0;
            foreach (Rune r in s.EnumerateRunes()) { sum += Font.Advance(r.Value, weight, size * K) / K + track; if (sum > max - dots) break; cut += r.Utf16SequenceLength; }
            s = s.Substring(0, cut).TrimEnd() + "…"; w = Measure(s, size, weight, track);
        }
        if (Dry) { if (align == 0 && max <= 0) w = Measure(s, size, weight, track); Far(s, x - (align == 1 ? w / 2 : align == 2 ? w : 0), y, w, size, weight); return w; }
        if (Shaded(c, out uint dark)) { float x0 = x - (align == 1 ? w / 2 : align == 2 ? w : 0); Text(s, x0, y + ShadeY, size, dark, weight, 0, 0, track); Text(s, x0, y - ShadeY * .5f, size, Col.A(dark, .4f), weight, 0, 0, track); }
        float sz = size * K, px = (x + Dx - (align == 1 ? w / 2 : align == 2 ? w : 0)) * K, start = px; int by = (int)MathF.Round((y + Dy) * K);
        foreach (Rune r in s.EnumerateRunes())
        {
            float fl = MathF.Floor(px), fr = px - fl; int q = sz > 40 ? 0 : (int)(fr * 4); Glyph g = Font.Get(r.Value, weight, sz, q);
            if (g.W > 0) { ref Inst i = ref Add(tk, fl + g.Ox, by + g.Oy, g.W, g.H, c, c2 == 0 ? c : c2); i.V0 = g.X; i.V1 = g.Y; i.V2 = g.W; i.V3 = g.H; if (tk == 6) { i.K1 = tr * K; i.K2 = td; i.K3 = tl; } }
            px += g.Adv + track * K;
        }
        return (px - start) / K;
    }

    /* ------------------------------------------------ the shader ------------------------------------------------ */
    static uint prog, vao, vbo; static int uR, uO; static int cap;
    const string VS = @"#version 330 core
in vec4 a; in vec4 b; in vec4 c; in vec4 d; in vec4 e; in vec4 f; uniform vec2 R;
out vec2 P; flat out vec4 Q, V, L, K, C1, C2;
void main(){
  vec2 u = vec2(gl_VertexID & 1, gl_VertexID >> 1); float pad = d.x < .5 ? b.y*1.5 + 1.0 : d.x > 3.5 && d.x < 4.5 || d.x > 6.5 ? 1.0 : 0.0;
  if (d.x > .5 && d.x < 1.5) pad = 0.0;
  P = a.xy - pad + u*(a.zw + pad*2.0); Q = a; V = b; L = c; K = d; C1 = e; C2 = f;
  gl_Position = vec4(P.x/R.x*2.0 - 1.0, 1.0 - P.y/R.y*2.0, 0.0, 1.0);
}";
    const string FS = @"#version 330 core
in vec2 P; flat in vec4 Q, V, L, K, C1, C2; out vec4 o; uniform vec2 R; uniform vec4 O; uniform sampler2D A, I, B, D;
float rr(vec2 p, vec2 h, float r){ vec2 q = abs(p) - h + r; return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r; }
void main(){
  if (P.x < L.x || P.y < L.y || P.x > L.z || P.y > L.w) discard;
  vec2 h = Q.zw*.5, p = P - Q.xy - h; int k = int(floor(K.x + 0.01)); float r = min(K.y, min(h.x, h.y));
  if (k == 1) { vec4 c = mix(C1, C2, (P.y - Q.y)/Q.w); float a = texelFetch(A, ivec2(V.xy + (P - Q.xy)), 0).r*c.a; o = vec4(c.rgb*a, a); return; }
  if (k == 6) {                                                                  // glass letters: the height is how far the letter goes on around a pixel
    ivec2 b0 = ivec2(V.xy), bs = ivec2(V.zw); vec2 lp = P - Q.xy; float a0 = texelFetch(A, b0 + ivec2(lp), 0).r; if (a0 < .004) discard;
    vec2 g = vec2(0.0); float m = 0.0, rb = max(K.y, 1.0);
    for (int i = 0; i < 16; i++) { float t = float(i)*.39269908; vec2 dir = vec2(cos(t), sin(t));
      for (int j = 1; j <= 3; j++) { ivec2 ip = ivec2(floor(lp + dir*rb*float(j)/3.0)); float cv = ip.x < 0 || ip.y < 0 || ip.x >= bs.x || ip.y >= bs.y ? 0.0 : texelFetch(A, b0 + ip, 0).r; g += dir*(1.0 - cv); m += 1.0 - cv; } }
    float e = clamp(m/48.0*2.4, 0.0, 1.0); vec2 n = length(g) > .001 ? normalize(g) : vec2(0.0, -1.0);   // e: 0 deep inside, 1 at the edge; n points out of the letter
    vec2 q = P - n*e*e*rb*1.6, bs2 = O.z > 0.0 ? O.zw : R, bq = q + O.xy, bu = vec2(bq.x/bs2.x, 1.0 - bq.y/bs2.y); vec3 c = mix(texture(D, bu).rgb, texture(B, bu).rgb, .25 + .5*e);   // clear in the middle, softer at the rim
    float l = dot(c, vec3(.2126, .7152, .0722)); c = mix(vec3(l), c, 1.3); c = mix(c*(1.0 - K.z), vec3(1.0), K.w) + C1.rgb*C1.a;
    float lit = pow(max(0.0, dot(n, vec2(-.447, -.894))), 2.0), far = max(0.0, dot(n, vec2(.447, .894)));
    c += vec3(1.0)*(.06 + .8*lit)*smoothstep(.3, 1.0, e); c *= 1.0 - .22*far*smoothstep(.4, 1.0, e); c += .04*(1.0 - e);
    float a = a0*C2.a; o = vec4(c*a, a); return; }
  if (k == 0) {
    float d = rr(p, h, r), a = V.y > 0.0 ? 1.0 - smoothstep(-V.y, V.y*1.5, d) : clamp(.5 - d, 0.0, 1.0); if (V.z > 0.0) a *= clamp(d + V.z + .5, 0.0, 1.0);
    vec2 g = vec2(cos(V.x), sin(V.x)); vec4 c = mix(C1, C2, clamp(dot(p/h, g)*.5/max(abs(g.x) + abs(g.y), .001) + .5, 0.0, 1.0)); a *= c.a; o = vec4(c.rgb*a, a); return; }
  if (k == 2) { float a = clamp(.5 - rr(p, h, r), 0.0, 1.0); vec4 c = texture(I, V.xy + (P - Q.xy)/Q.zw*V.zw); a *= C1.a; o = vec4(c.rgb*c.a*a, c.a*a); return; }
  if (k == 3) {
    float w = V.z*.5, rad = h.x - w, t = atan(p.x, -p.y); if (t < 0.0) t += 6.2831853; float u = mod(t - V.x + 6.2831853, 6.2831853), d;
    if (V.y > 6.28) d = abs(length(p) - rad) - w;
    else { float m = V.x + V.y*.5, x = abs(mod(t - m + 3.1415927 + 12.5663706, 6.2831853) - 3.1415927), hs = V.y*.5; float l = length(p);
      d = (x < hs ? abs(l - rad) : length(vec2(sin(x - hs)*l, cos(x - hs)*l - rad))) - w; if (u > V.y + (6.2831853 - V.y)*.5) u = 0.0; }
    vec4 c = mix(C1, C2, clamp(u/V.y, 0.0, 1.0)); float a = clamp(.5 - d, 0.0, 1.0)*c.a; o = vec4(c.rgb*a, a); return; }
  if (k == 5) { vec2 a = P - V.xy, b = V.zw - V.xy; float d = length(a - b*clamp(dot(a, b)/max(dot(b, b), .001), 0.0, 1.0)) - K.z, q = clamp(.5 - d, 0.0, 1.0)*C1.a; o = vec4(C1.rgb*q, q); return; }
  if (k == 7) {                                                                  // clear glass: a thick sheet with a round edge
    float d = rr(p, h, r); if (d > 1.0) discard; vec2 e = vec2(1.0, 0.0), n = normalize(vec2(rr(p + e.xy, h, r) - rr(p - e.xy, h, r), rr(p + e.yx, h, r) - rr(p - e.yx, h, r)) + 1e-5);
    float w = clamp(min(h.x, h.y)*.34, 6.0*V.x, 30.0*V.x), t = clamp(1.0 + d/w, 0.0, 1.0), bend = 1.0 - sqrt(max(0.0, 1.0 - t*t));   // t: 0 on the flat part, 1 at the edge; bend: the height of a quarter of a circle
    vec2 bs = O.z > 0.0 ? O.zw : R, iv = vec2(1.0/bs.x, -1.0/bs.y);
    vec2 u0 = vec2(0.0, 1.0) + (P + O.xy - n*bend*w*1.7)*iv, sp = n*bend*w*.16*iv;
    float calm = smoothstep(.0, .3, K.z);   // 0: a widget, as clear as the digits of the glass clock; 1: a panel full of small text, softer behind
    vec3 soft = texture(B, u0).rgb, c = mix(soft, vec3(texture(D, u0 + sp).r, texture(D, u0).g, texture(D, u0 - sp).b), mix(.84 + .12*t*t, .18 + .33*t*t, calm));   // the edge splits the light a little
    float l = dot(c, vec3(.2126, .7152, .0722)), sl = dot(soft, vec3(.2126, .7152, .0722)); c = mix(vec3(l), c, 1.28);
    c *= mix(1.0, mix(.78, .56, calm), smoothstep(.3, .95, sl)); c = c*(1.0 - K.z*.8) + vec3(.035, .045, .065)*K.z;   // white letters stay readable on a light wallpaper
    c += (1.0 - c)*K.w*(1.0 - .5*K.z);
    vec2 ld = normalize(vec2(-.6, -.8)); float f = dot(n, ld), rim = smoothstep(-1.7*V.x, -.5*V.x, d), glow = t*t*t;
    c += vec3(1.0)*(rim*(.2 + .62*pow(max(0.0, f), 2.0) + .4*pow(max(0.0, -f), 3.0)) + glow*(.05 + .22*max(0.0, f))); c *= 1.0 - .30*(1.0 - calm)*max(0.0, -f)*t*t*(1.0 - rim);
    c += fract(sin(dot(P, vec2(12.9898, 78.233)))*43758.5453)/255.0 - .002;
    float a = clamp(.5 - d, 0.0, 1.0)*C1.a; o = vec4(min(c, 1.0)*a, a); return; }
  float d = rr(p, h, r); if (d > 1.0) discard;                                   // glass
  vec2 e = vec2(1.0, 0.0), n = normalize(vec2(rr(p + e.xy, h, r) - rr(p - e.xy, h, r), rr(p + e.yx, h, r) - rr(p - e.yx, h, r)) + 1e-5);
  float lens = clamp(1.0 + d/(r*.7 + 1.0), 0.0, 1.0); vec2 q = P - n*lens*lens*r*.9;   // near the edge the glass bends what is behind it
  vec2 bs = O.z > 0.0 ? O.zw : R, bq = q + O.xy; vec3 c = texture(B, vec2(bq.x/bs.x, 1.0 - bq.y/bs.y)).rgb;   // O: overlay glass uses monitor background
  float lum = dot(c, vec3(.2126, .7152, .0722)); c = mix(vec3(lum), c, 1.15);
  c = mix(c*(1.0 - K.z), vec3(1.0), K.w); if (V.w > 0.0) c = mix(c, V.rgb, V.w); vec2 s = p/h; // K.z: dark glass, K.w: milk glass, V: optional tint
  c += C1.rgb*C1.a*exp(-dot(s - vec2(-.9, -1.0), s - vec2(-.9, -1.0))*.75); c += C2.rgb*C2.a*exp(-dot(s - vec2(1.0, 1.1), s - vec2(1.0, 1.1))*.75);
  float rim = smoothstep(-1.8, -.4, d); vec3 hi = vec3(1.0)*(.16 + .5*pow(abs(dot(n, normalize(vec2(-.5, -.85)))), 3.0)); c += hi*rim*(1.0 - K.w*.6); c += .05*lens*lens*max(0.0, -n.y);
  c += fract(sin(dot(P, vec2(12.9898, 78.233)))*43758.5453)/255.0 - .002;
  float ga = clamp((K.x - 4.0) / 0.48, 0.0, 1.0);
  float a = clamp(.5 - d, 0.0, 1.0) * ga; o = vec4(c*a, a);
}";
    public static void Init()
    {
        prog = GL.Program(VS, FS, "a", "b", "c", "d", "e", "f"); GL.UseProgram(prog); uR = GL.Loc(prog, "R"); uO = GL.Loc(prog, "O");
        GL.Uniform1i(GL.Loc(prog, "A"), 0); GL.Uniform1i(GL.Loc(prog, "I"), 1); GL.Uniform1i(GL.Loc(prog, "B"), 2); GL.Uniform1i(GL.Loc(prog, "D"), 3);
        uint v; GL.GenVertexArrays(1, &v); vao = v; GL.BindVertexArray(vao); GL.GenBuffers(1, &v); vbo = v; GL.BindBuffer(GL.ARRAY_BUFFER, vbo);
        for (uint i = 0; i < 6; i++)
        {
            GL.EnableVertexAttribArray(i); GL.VertexAttribDivisor(i, 1);
            if (i < 4) GL.VertexAttribPointer(i, 4, GL.FLOAT, 0, sizeof(Inst), (void*)(i * 16)); else GL.VertexAttribPointer(i, 4, GL.UBYTE, 1, sizeof(Inst), (void*)(64 + (i - 4) * 4));
        }
        cap = 0;
    }
    /// <summary>draws the list on the current target (w x h real pixels) over what is there. back: the blurred wallpaper for the glass;
    /// ox, oy, bw, bh: the target stands at ox, oy of a wallpaper bw x bh big (a window over everything), 0 = the wallpaper is the target</summary>
    public void Draw(int w, int h, uint back, float ox = 0, float oy = 0, float bw = 0, float bh = 0, uint sharp = 0)
    {
        if (N == 0) return;
        GL.UseProgram(prog); GL.Uniform2f(uR, w, h); GL.Uniform4f(uO, ox, oy, bw, bh); GL.BindVertexArray(vao); GL.BindBuffer(GL.ARRAY_BUFFER, vbo);
        GL.Bind(2, back); GL.Bind(3, sharp != 0 ? sharp : back); GL.Bind(0, Font.Tex); GL.Enable(GL.BLEND); GL.BlendFunc(GL.ONE, GL.ONE_MINUS_SRC_ALPHA);
        if (N > cap) cap = Math.Max(1024, N * 2);
        GL.BufferData(GL.ARRAY_BUFFER, cap * sizeof(Inst), null, GL.STREAM_DRAW); fixed (Inst* p = I) GL.BufferSubData(GL.ARRAY_BUFFER, 0, N * sizeof(Inst), p);
        int from = 0; bool moved = false;
        for (int i = 0; i <= Runs.Count; i++)
        {
            int to = i < Runs.Count ? Runs[i].From : N;
            if (to > from)
            {
                for (uint a = 0; a < 6; a++) { nint o = from * sizeof(Inst) + (a < 4 ? (nint)a * 16 : 64 + ((nint)a - 4) * 4); GL.VertexAttribPointer(a, 4, a < 4 ? GL.FLOAT : GL.UBYTE, (byte)(a < 4 ? 0 : 1), sizeof(Inst), (void*)o); }
                GL.DrawArraysInstanced(GL.TRIANGLE_STRIP, 0, 4, to - from);
            }
            if (i < Runs.Count)
            {
                Run r = Runs[i]; GL.Bind(1, r.Tex); from = to;
                if (r.Bw > 0 || moved)   // the glass of this part lies over a small picture of a wallpaper
                {
                    moved = r.Bw > 0; if (moved) GL.Uniform4f(uO, -r.Bx, -r.By, r.Bw, r.Bh); else GL.Uniform4f(uO, ox, oy, bw, bh);
                    GL.Bind(2, r.Back != 0 ? r.Back : back); GL.Bind(3, r.Back != 0 ? r.Back : sharp != 0 ? sharp : back);
                }
            }
        }
        GL.Disable(GL.BLEND);
    }
}
