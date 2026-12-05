using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace Yamato;

/// <summary>the music for the living wallpapers: the targets come from the sound thread, the shown values follow (fast up, slow down)</summary>
static class Music
{
    public static readonly float[] Bars = new float[16], To = new float[16]; public static float Lv, B, M, H; public static volatile bool On;
    public static void Step(float dt)
    {
        float K(float cur, float to) => cur + (to - cur) * MathF.Min(1, dt * (to > cur ? 18 : 5));
        float l = 0, b = 0, m = 0, h = 0;
        for (int i = 0; i < 16; i++) { float v = On ? To[i] : 0; Bars[i] = K(Bars[i], v); l += v / 16; if (i < 4) b += v / 4; else if (i < 10) m += v / 6; else h += v / 6; }
        Lv = K(Lv, l); B = K(B, b); M = K(M, m); H = K(H, h);
    }
}

/// <summary>how the user tuned a scene (the same settings as on the web page: state.gt)</summary>
struct Tune { public float Speed, Zoom, Sat, Bright, Tint; public uint C1, C2; public static Tune Def => new() { Speed = 1, Zoom = 1, Sat = 1, Bright = 1, C1 = Col.White, C2 = Col.White }; }

/// <summary>The living wallpapers: the fragment shaders of app/gl2.js, run by the graphics driver without a browser.</summary>
static unsafe class Scenes
{
    public sealed class Def { public string Key, Id, Ua, En; public float Q = .6f; public uint Accent, Accent2; }
    public static readonly Def[] All =
    {
        new() { Key = "glass", Id = "g2glass", Ua = "Кольорове скло", En = "Colour glass", Q = .5f, Accent = 0xFFFF6FA6, Accent2 = 0xFF6FA8FF },
        new() { Key = "aurora", Id = "g2aurora", Ua = "Сяйво над фіордом", En = "Aurora fjord", Q = .5f, Accent = 0xFF4DFFB0, Accent2 = 0xFFB58CFF },
        new() { Key = "silk", Id = "g2silk", Ua = "Шовк", En = "Silk", Accent = 0xFFFF5A8A, Accent2 = 0xFFFFC2A8 },
        new() { Key = "waves", Id = "g2waves", Ua = "Хвилі", En = "Waves", Accent = 0xFF8A78FF, Accent2 = 0xFFFF7A9A },
        new() { Key = "ocean", Id = "g2ocean", Ua = "Океан наживо", En = "Live ocean", Accent = 0xFFFFB070, Accent2 = 0xFF7FC4FF },
        new() { Key = "dunes", Id = "g2dune", Ua = "Дюни", En = "Dunes", Accent = 0xFFFFB46A, Accent2 = 0xFF7AB0FF },
        new() { Key = "nebula", Id = "g2nebula", Ua = "Глибока туманність", En = "Deep nebula", Q = .48f, Accent = 0xFF9A7BFF, Accent2 = 0xFFFF9A7A },
        new() { Key = "blackhole", Id = "g2bh", Ua = "Чорна діра", En = "Black hole", Q = .52f, Accent = 0xFFFF9A3D, Accent2 = 0xFFFFD9A0 },
        new() { Key = "liquid", Id = "g2liquid", Ua = "Рідкий хром", En = "Liquid chrome", Q = .42f, Accent = 0xFFC79BFF, Accent2 = 0xFF7FD6FF },
        new() { Key = "rain", Id = "g2rain", Ua = "Дощ на склі", En = "Rain on glass", Q = .42f, Accent = 0xFFFFA050, Accent2 = 0xFF7AA8FF },
        new() { Key = "bokeh", Id = "g2bokeh", Ua = "Боке", En = "Bokeh", Q = .36f, Accent = 0xFFFFB070, Accent2 = 0xFFC58BFF },
        new() { Key = "synth", Id = "g2synth", Ua = "Нічна траса", En = "Night drive", Accent = 0xFFFF4FB8, Accent2 = 0xFFFFCF5A },
        new() { Key = "lava", Id = "g2lava", Ua = "Лава-лампа", En = "Lava lamp", Accent = 0xFFFF5A6A, Accent2 = 0xFFFFB03A },
        new() { Key = "dots", Id = "g2dots", Ua = "Крапки під музику", En = "Dot pulse", Q = 1, Accent = 0xFFFF2B2B, Accent2 = 0xFFFFFFFF },
    };
    public static Def Find(string key) { foreach (Def d in All) if (d.Key == key || d.Id == key) return d; return All[0]; }

    static readonly Dictionary<string, string> src = new(); static string head = "", grade = "", gradeMain = "";
    sealed class Prog { public uint P; public int R, T, M, D, A, G1, G2, GQ; }
    static readonly Dictionary<string, Prog> progs = new(); static uint spec, noise, vao; static readonly byte[] specB = new byte[16];
    public const string VS = "#version 330 core\nvoid main(){ vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2); gl_Position = vec4(p*2.0 - 1.0, 0.0, 1.0); }";

    public static void Read(string js)
    {
        string Cut(string from) { int i = js.IndexOf(from + "`", StringComparison.Ordinal); if (i < 0) return ""; i += from.Length + 1; return js.Substring(i, js.IndexOf('`', i) - i); }
        head = Cut("const HEAD = "); grade = Cut("const GRADE = "); gradeMain = Cut("const GRADE_MAIN = ");
        foreach (Match m in Regex.Matches(js, @"SH\.(\w+) = `([^`]*)`")) src[m.Groups[1].Value] = m.Groups[2].Value;
        foreach (Match m in Regex.Matches(js, @"SH\.(\w+) = SH\.\w+\.replace\('([^']+)', '([^']+)'\)")) src[m.Groups[1].Value] = src[m.Groups[1].Value].Replace(m.Groups[2].Value, m.Groups[3].Value);
    }
    public static IEnumerable<string> Keys => src.Keys;
    public static void Init()
    {
        using (Stream s = typeof(Scenes).Assembly.GetManifestResourceStream("gl2.js")) using (StreamReader r = new(s)) Read(r.ReadToEnd());
        uint v; GL.GenVertexArrays(1, &v); vao = v;
        spec = GL.Texture(GL.LINEAR); GL.PixelStorei(GL.UNPACK_ALIGNMENT, 1); fixed (byte* p = specB) GL.TexImage2D(GL.TEXTURE_2D, 0, (int)GL.R8, 16, 1, 0, GL.RED, GL.UBYTE, p);
        // the same noise as on the page: every texel holds the random values of its own corner and of the three next to it
        const int n = 256; byte[] c = new byte[n * n], o = new byte[n * n * 4]; uint q = 20260; int k = 0;
        for (int i = 0; i < c.Length; i++) { q = unchecked((uint)((ulong)q * 1664525 + 1013904223)); c[i] = (byte)(q >> 24); }
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int x1 = (x + 1) % n, y1 = (y + 1) % n; o[k++] = c[y * n + x]; o[k++] = c[y * n + x1]; o[k++] = c[y1 * n + x]; o[k++] = c[y1 * n + x1]; }
        noise = GL.Texture(GL.NEAREST, GL.REPEAT); fixed (byte* p = o) GL.TexImage2D(GL.TEXTURE_2D, 0, (int)GL.RGBA8, n, n, 0, GL.RGBA, GL.UBYTE, p);
    }
    static Prog Get(string key)
    {
        if (progs.TryGetValue(key, out Prog r)) return r;
        if (!src.TryGetValue(key, out string s)) throw new Exception("no such scene: " + key);
        s = grade + Regex.Replace(s.Replace("gl_FragCoord", "ydFC"), @"void\s+main\s*\(\s*\)", "void sceneMain()") + gradeMain;
        s = "#version 330 core\nout vec4 ydOut;\n" + (head + s).Replace("gl_FragColor", "ydOut").Replace("texture2D(", "texture(");
        r = new Prog { P = GL.Program(VS, s) }; GL.UseProgram(r.P); int L(string n) => GL.Loc(r.P, n);
        r.R = L("R"); r.T = L("T"); r.M = L("M"); r.D = L("D"); r.A = L("A"); r.G1 = L("G1"); r.G2 = L("G2"); r.GQ = L("GQ"); GL.Uniform1i(L("S"), 0); GL.Uniform1i(L("N"), 1);
        return progs[key] = r;
    }
    /// <summary>the scenes that are not shown any more give their program back</summary>
    public static void Keep(HashSet<string> used) { foreach (string k in new List<string>(progs.Keys)) if (!used.Contains(k)) { GL.DeleteProgram(progs[k].P); progs.Remove(k); } }

    public static void Draw(string key, int w, int h, double time, float mx, float my, float day, in Tune t)
    {
        Prog p = Get(key); GL.UseProgram(p.P); GL.BindVertexArray(vao);
        for (int i = 0; i < 16; i++) specB[i] = (byte)(Math.Clamp(Music.Bars[i], 0, 1) * 255);
        GL.Bind(0, spec); GL.PixelStorei(GL.UNPACK_ALIGNMENT, 1); fixed (byte* b = specB) GL.TexSubImage2D(GL.TEXTURE_2D, 0, 0, 0, 16, 1, GL.RED, GL.UBYTE, b);
        GL.Bind(1, noise); GL.Uniform2f(p.R, w, h); GL.Uniform1f(p.T, (float)(time % 14400 * t.Speed)); GL.Uniform2f(p.M, mx, my); GL.Uniform1f(p.D, day); GL.Uniform4f(p.A, Music.Lv, Music.B, Music.M, Music.H);
        void C(int l, uint c) => GL.Uniform3f(l, (c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);
        C(p.G1, t.C1); C(p.G2, t.C2); GL.Uniform4f(p.GQ, t.Tint, t.Sat, t.Bright, t.Zoom); GL.DrawArrays(GL.TRIANGLES, 0, 3);
    }
    public static void FullScreen() { GL.BindVertexArray(vao); GL.DrawArrays(GL.TRIANGLES, 0, 3); }
}

/// <summary>copies a picture to the screen and makes the blurred copy for the glass</summary>
static unsafe class Post
{
    static uint copy, down, up, pic; static int cK, cD, dO, uO, pC, pF, pB;
    public static void Init()
    {
        const string H = "#version 330 core\nout vec4 o; uniform sampler2D S; uniform vec4 O;\n";
        copy = GL.Program(Scenes.VS, H + "uniform float D; void main(){ o = vec4(texture(S, gl_FragCoord.xy*O.xy).rgb*(1.0 - D), 1.0); }"); cK = GL.Loc(copy, "O"); cD = GL.Loc(copy, "D");
        // dual filter blur: a few cheap passes over small pictures give a wide soft blur
        down = GL.Program(Scenes.VS, H + "void main(){ vec2 u = gl_FragCoord.xy*O.xy, d = O.zw; o = (texture(S, u)*4.0 + texture(S, u - d) + texture(S, u + d) + texture(S, u + vec2(d.x, -d.y)) + texture(S, u - vec2(d.x, -d.y)))/8.0; }"); dO = GL.Loc(down, "O");
        up = GL.Program(Scenes.VS, H + "void main(){ vec2 u = gl_FragCoord.xy*O.xy, d = O.zw; o = (texture(S, u + vec2(-d.x*2.0, 0)) + texture(S, u + vec2(-d.x, d.y))*2.0 + texture(S, u + vec2(0, d.y*2.0)) + texture(S, u + d)*2.0 + texture(S, u + vec2(d.x*2.0, 0)) + texture(S, u + vec2(d.x, -d.y))*2.0 + texture(S, u + vec2(0, -d.y*2.0)) + texture(S, u - d)*2.0)/12.0; }"); uO = GL.Loc(up, "O");
        // an own picture or a frame of a video: C = the part of it that is shown, F = 1 flips it (pictures start at the top), B = colour behind it
        pic = GL.Program(Scenes.VS, H + "uniform vec4 C; uniform float F, B; void main(){ vec2 u = gl_FragCoord.xy*O.xy; if (F > .5) u.y = 1.0 - u.y; u = C.xy + u*C.zw; vec2 e = step(abs(u - .5), vec2(.5)); o = vec4(texture(S, u).rgb*e.x*e.y*B, 1.0); }"); pC = GL.Loc(pic, "C"); pF = GL.Loc(pic, "F"); pB = GL.Loc(pic, "B");
    }
    public static void Copy(uint tex, int w, int h, float dark = 0) { GL.UseProgram(copy); GL.Uniform4f(cK, 1f / w, 1f / h, 0, 0); GL.Uniform1f(cD, dark); GL.Bind(0, tex); Scenes.FullScreen(); }
    /// <summary>fit: 0 fill the screen, 1 show the whole picture, 2 stretch</summary>
    public static void Picture(uint tex, int tw, int th, int w, int h, int fit, bool flip, float bright)
    {
        GL.UseProgram(pic); float a = (float)tw / th / ((float)w / h), x = 1, y = 1; if (fit == 0) { if (a > 1) x = 1 / a; else y = a; } else if (fit == 1) { if (a > 1) y = a; else x = 1 / a; }
        GL.Uniform4f(GL.Loc(pic, "O"), 1f / w, 1f / h, 0, 0); GL.Uniform4f(pC, .5f - x / 2, .5f - y / 2, x, y); GL.Uniform1f(pF, flip ? 1 : 0); GL.Uniform1f(pB, bright); GL.Bind(0, tex); Scenes.FullScreen();
    }
    public static void Blur(Target from, Target[] t, int w, int h)
    {
        uint src = from.Tex; int sw = from.W, sh = from.H;
        GL.UseProgram(down);
        for (int i = 0; i < t.Length; i++) { t[i].Fit(Math.Max(8, w >> (i + 2)), Math.Max(8, h >> (i + 2))); t[i].Use(); GL.Uniform4f(dO, 1f / t[i].W, 1f / t[i].H, 1f / t[i].W / 2, 1f / t[i].H / 2); GL.Bind(0, src); Scenes.FullScreen(); src = t[i].Tex; }
        GL.UseProgram(up);
        for (int i = t.Length - 2; i >= 1; i--) { t[i].Use(); GL.Uniform4f(uO, 1f / t[i].W, 1f / t[i].H, .5f / t[i + 1].W, .5f / t[i + 1].H); GL.Bind(0, src); Scenes.FullScreen(); src = t[i].Tex; }
    }
}
