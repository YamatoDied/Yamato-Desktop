using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Yamato;

/// <summary>OpenGL 3.3 core, only what the program uses. The functions are loaded by name from the driver (Windows: opengl32, Linux: libGL / libEGL).</summary>
static unsafe class GL
{
    public const uint FRAGMENT_SHADER = 0x8B30, VERTEX_SHADER = 0x8B31, COMPILE_STATUS = 0x8B81, LINK_STATUS = 0x8B82, INFO_LOG_LENGTH = 0x8B84;
    public const uint TEXTURE_2D = 0x0DE1, TEXTURE0 = 0x84C0, MIN_FILTER = 0x2801, MAG_FILTER = 0x2800, WRAP_S = 0x2802, WRAP_T = 0x2803;
    public const int NEAREST = 0x2600, LINEAR = 0x2601, LINEAR_MIPMAP_LINEAR = 0x2703, CLAMP = 0x812F, REPEAT = 0x2901;
    public const uint RGBA16F = 0x881A;
    public const uint RGBA = 0x1908, BGRA = 0x80E1, RED = 0x1903, RG = 0x8227, RGBA8 = 0x8058, R8 = 0x8229, RG8 = 0x822B, UBYTE = 0x1401, FLOAT = 0x1406;
    public const uint FRAMEBUFFER = 0x8D40, COLOR0 = 0x8CE0, FB_COMPLETE = 0x8CD5, ARRAY_BUFFER = 0x8892, STREAM_DRAW = 0x88E0, STATIC_DRAW = 0x88E4;
    public const uint TRIANGLES = 4, TRIANGLE_STRIP = 5, BLEND = 0x0BE2, ONE = 1, ONE_MINUS_SRC_ALPHA = 0x0303, COLOR_BIT = 0x4000, TIME_ELAPSED = 0x88BF, QUERY_RESULT = 0x8866, QUERY_AVAILABLE = 0x8867;
    public const uint UNPACK_ALIGNMENT = 0x0CF5, UNPACK_ROW_LENGTH = 0x0CF2, VENDOR = 0x1F00, RENDERER = 0x1F01, VERSION = 0x1F02, SCISSOR = 0x0C11;

    public static delegate* unmanaged<uint, uint> CreateShader;
    public static delegate* unmanaged<uint, int, byte**, int*, void> ShaderSource;
    public static delegate* unmanaged<uint, void> CompileShader, DeleteShader, LinkProgram, UseProgram, DeleteProgram, ActiveTexture, GenerateMipmap, BindVertexArray, EnableVertexAttribArray, Enable, Disable, Clear, EndQuery;
    public static delegate* unmanaged<uint, uint, int*, void> GetShaderiv, GetProgramiv, GetQueryObjectiv;
    public static delegate* unmanaged<uint, int, int*, byte*, void> GetShaderInfoLog, GetProgramInfoLog;
    public static delegate* unmanaged<uint> CreateProgram;
    public static delegate* unmanaged<uint, uint, void> AttachShader, BindTexture, BindFramebuffer, BindBuffer, BlendFunc, BeginQuery, VertexAttribDivisor;
    public static delegate* unmanaged<uint, byte*, int> GetUniformLocation;
    public static delegate* unmanaged<uint, uint, byte*, void> BindAttribLocation;
    public static delegate* unmanaged<int, int, void> Uniform1i;
    public static delegate* unmanaged<int, float, void> Uniform1f;
    public static delegate* unmanaged<int, float, float, void> Uniform2f;
    public static delegate* unmanaged<int, float, float, float, void> Uniform3f;
    public static delegate* unmanaged<int, float, float, float, float, void> Uniform4f;
    public static delegate* unmanaged<int, uint*, void> GenTextures, DeleteTextures, GenFramebuffers, DeleteFramebuffers, GenBuffers, DeleteBuffers, GenVertexArrays, DeleteVertexArrays, GenQueries, DeleteQueries;
    public static delegate* unmanaged<uint, uint, int, void> TexParameteri;
    public static delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void> TexImage2D;
    public static delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void> TexSubImage2D;
    public static delegate* unmanaged<uint, uint, uint, uint, int, void> FramebufferTexture2D;
    public static delegate* unmanaged<uint, uint> CheckFramebufferStatus;
    public static delegate* unmanaged<uint, nint, void*, uint, void> BufferData;
    public static delegate* unmanaged<uint, nint, nint, void*, void> BufferSubData;
    public static delegate* unmanaged<uint, int, uint, byte, int, void*, void> VertexAttribPointer;
    public static delegate* unmanaged<uint, int, int, void> DrawArrays;
    public static delegate* unmanaged<uint, int, int, int, void> DrawArraysInstanced;
    public static delegate* unmanaged<int, int, int, int, void> Viewport, Scissor;
    public static delegate* unmanaged<float, float, float, float, void> ClearColor;
    public static delegate* unmanaged<uint, int, void> PixelStorei;
    public static delegate* unmanaged<int, int, int, int, uint, uint, void*, void> ReadPixels;
    public static delegate* unmanaged<uint, byte*> GetString;
    public static delegate* unmanaged<uint> GetError;
    public static delegate* unmanaged<void> Finish, Flush;
    public static delegate* unmanaged<int, int, int, int, int, int, int, int, uint, uint, void> BlitFramebuffer;
    public const uint READ_FRAMEBUFFER = 0x8CA8, DRAW_FRAMEBUFFER = 0x8CA9;

    public static string Load(Func<string, nint> get)
    {
        string miss = "";
        void* F(string n) { nint p = get(n); if (p == 0) miss += n + " "; return (void*)p; }
        CreateShader = (delegate* unmanaged<uint, uint>)F("glCreateShader");
        ShaderSource = (delegate* unmanaged<uint, int, byte**, int*, void>)F("glShaderSource");
        CompileShader = (delegate* unmanaged<uint, void>)F("glCompileShader"); DeleteShader = (delegate* unmanaged<uint, void>)F("glDeleteShader");
        LinkProgram = (delegate* unmanaged<uint, void>)F("glLinkProgram"); UseProgram = (delegate* unmanaged<uint, void>)F("glUseProgram"); DeleteProgram = (delegate* unmanaged<uint, void>)F("glDeleteProgram");
        ActiveTexture = (delegate* unmanaged<uint, void>)F("glActiveTexture"); GenerateMipmap = (delegate* unmanaged<uint, void>)F("glGenerateMipmap");
        BindVertexArray = (delegate* unmanaged<uint, void>)F("glBindVertexArray"); EnableVertexAttribArray = (delegate* unmanaged<uint, void>)F("glEnableVertexAttribArray");
        Enable = (delegate* unmanaged<uint, void>)F("glEnable"); Disable = (delegate* unmanaged<uint, void>)F("glDisable"); Clear = (delegate* unmanaged<uint, void>)F("glClear"); EndQuery = (delegate* unmanaged<uint, void>)F("glEndQuery");
        GetShaderiv = (delegate* unmanaged<uint, uint, int*, void>)F("glGetShaderiv"); GetProgramiv = (delegate* unmanaged<uint, uint, int*, void>)F("glGetProgramiv"); GetQueryObjectiv = (delegate* unmanaged<uint, uint, int*, void>)F("glGetQueryObjectiv");
        GetShaderInfoLog = (delegate* unmanaged<uint, int, int*, byte*, void>)F("glGetShaderInfoLog"); GetProgramInfoLog = (delegate* unmanaged<uint, int, int*, byte*, void>)F("glGetProgramInfoLog");
        CreateProgram = (delegate* unmanaged<uint>)F("glCreateProgram");
        AttachShader = (delegate* unmanaged<uint, uint, void>)F("glAttachShader"); BindTexture = (delegate* unmanaged<uint, uint, void>)F("glBindTexture"); BindFramebuffer = (delegate* unmanaged<uint, uint, void>)F("glBindFramebuffer");
        BindBuffer = (delegate* unmanaged<uint, uint, void>)F("glBindBuffer"); BlendFunc = (delegate* unmanaged<uint, uint, void>)F("glBlendFunc"); BeginQuery = (delegate* unmanaged<uint, uint, void>)F("glBeginQuery"); VertexAttribDivisor = (delegate* unmanaged<uint, uint, void>)F("glVertexAttribDivisor");
        GetUniformLocation = (delegate* unmanaged<uint, byte*, int>)F("glGetUniformLocation"); BindAttribLocation = (delegate* unmanaged<uint, uint, byte*, void>)F("glBindAttribLocation");
        Uniform1i = (delegate* unmanaged<int, int, void>)F("glUniform1i"); Uniform1f = (delegate* unmanaged<int, float, void>)F("glUniform1f"); Uniform2f = (delegate* unmanaged<int, float, float, void>)F("glUniform2f");
        Uniform3f = (delegate* unmanaged<int, float, float, float, void>)F("glUniform3f"); Uniform4f = (delegate* unmanaged<int, float, float, float, float, void>)F("glUniform4f");
        GenTextures = (delegate* unmanaged<int, uint*, void>)F("glGenTextures"); DeleteTextures = (delegate* unmanaged<int, uint*, void>)F("glDeleteTextures"); GenFramebuffers = (delegate* unmanaged<int, uint*, void>)F("glGenFramebuffers");
        DeleteFramebuffers = (delegate* unmanaged<int, uint*, void>)F("glDeleteFramebuffers"); GenBuffers = (delegate* unmanaged<int, uint*, void>)F("glGenBuffers"); DeleteBuffers = (delegate* unmanaged<int, uint*, void>)F("glDeleteBuffers"); GenVertexArrays = (delegate* unmanaged<int, uint*, void>)F("glGenVertexArrays"); DeleteVertexArrays = (delegate* unmanaged<int, uint*, void>)F("glDeleteVertexArrays"); GenQueries = (delegate* unmanaged<int, uint*, void>)F("glGenQueries"); DeleteQueries = (delegate* unmanaged<int, uint*, void>)F("glDeleteQueries");
        TexParameteri = (delegate* unmanaged<uint, uint, int, void>)F("glTexParameteri");
        TexImage2D = (delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void>)F("glTexImage2D"); TexSubImage2D = (delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void>)F("glTexSubImage2D");
        FramebufferTexture2D = (delegate* unmanaged<uint, uint, uint, uint, int, void>)F("glFramebufferTexture2D"); CheckFramebufferStatus = (delegate* unmanaged<uint, uint>)F("glCheckFramebufferStatus");
        BufferData = (delegate* unmanaged<uint, nint, void*, uint, void>)F("glBufferData"); BufferSubData = (delegate* unmanaged<uint, nint, nint, void*, void>)F("glBufferSubData");
        VertexAttribPointer = (delegate* unmanaged<uint, int, uint, byte, int, void*, void>)F("glVertexAttribPointer");
        DrawArrays = (delegate* unmanaged<uint, int, int, void>)F("glDrawArrays"); DrawArraysInstanced = (delegate* unmanaged<uint, int, int, int, void>)F("glDrawArraysInstanced");
        Viewport = (delegate* unmanaged<int, int, int, int, void>)F("glViewport"); Scissor = (delegate* unmanaged<int, int, int, int, void>)F("glScissor"); ClearColor = (delegate* unmanaged<float, float, float, float, void>)F("glClearColor");
        PixelStorei = (delegate* unmanaged<uint, int, void>)F("glPixelStorei"); ReadPixels = (delegate* unmanaged<int, int, int, int, uint, uint, void*, void>)F("glReadPixels");
        GetString = (delegate* unmanaged<uint, byte*>)F("glGetString"); GetError = (delegate* unmanaged<uint>)F("glGetError"); Finish = (delegate* unmanaged<void>)F("glFinish"); Flush = (delegate* unmanaged<void>)F("glFlush");
        BlitFramebuffer = (delegate* unmanaged<int, int, int, int, int, int, int, int, uint, uint, void>)F("glBlitFramebuffer");
        return miss;
    }

    public static string Str(uint what) { byte* p = GetString(what); return p == null ? "?" : Marshal.PtrToStringUTF8((nint)p); }

    static uint Shader(uint type, string src)
    {
        uint s = CreateShader(type); byte[] b = Encoding.UTF8.GetBytes(src); int len = b.Length, ok, n;
        fixed (byte* p = b) { byte* q = p; ShaderSource(s, 1, &q, &len); }
        CompileShader(s); GetShaderiv(s, COMPILE_STATUS, &ok);
        if (ok != 0) return s;
        GetShaderiv(s, INFO_LOG_LENGTH, &n); byte[] log = new byte[Math.Max(1, n)]; fixed (byte* p = log) GetShaderInfoLog(s, n, &n, p);
        DeleteShader(s); throw new Exception(Encoding.UTF8.GetString(log).Trim('\0', '\n'));
    }
    /// <summary>attributes get the numbers 0, 1, 2 ... in the order they are given</summary>
    public static uint Program(string vert, string frag, params string[] attrs)
    {
        uint v = Shader(VERTEX_SHADER, vert), f;
        try { f = Shader(FRAGMENT_SHADER, frag); }
        catch { DeleteShader(v); throw; }
        uint p = CreateProgram(); int ok, n;
        AttachShader(p, v); AttachShader(p, f);
        for (uint i = 0; i < attrs.Length; i++) fixed (byte* a = Encoding.UTF8.GetBytes(attrs[i] + "\0")) BindAttribLocation(p, i, a);
        LinkProgram(p); DeleteShader(v); DeleteShader(f); GetProgramiv(p, LINK_STATUS, &ok);
        if (ok != 0) return p;
        GetProgramiv(p, INFO_LOG_LENGTH, &n); byte[] log = new byte[Math.Max(1, n)]; fixed (byte* q = log) GetProgramInfoLog(p, n, &n, q);
        DeleteProgram(p); throw new Exception(Encoding.UTF8.GetString(log).Trim('\0', '\n'));
    }
    public static int Loc(uint prog, string name) { fixed (byte* p = Encoding.UTF8.GetBytes(name + "\0")) return GetUniformLocation(prog, p); }
    public static uint Texture(int filter, int wrap = CLAMP)
    {
        uint t; GenTextures(1, &t); BindTexture(TEXTURE_2D, t);
        TexParameteri(TEXTURE_2D, MIN_FILTER, filter); TexParameteri(TEXTURE_2D, MAG_FILTER, filter == LINEAR_MIPMAP_LINEAR ? LINEAR : filter); TexParameteri(TEXTURE_2D, WRAP_S, wrap); TexParameteri(TEXTURE_2D, WRAP_T, wrap);
        return t;
    }
    public static void Bind(int unit, uint tex) { ActiveTexture(TEXTURE0 + (uint)unit); BindTexture(TEXTURE_2D, tex); }
    public static void Drop(ref uint tex) { if (tex == 0) return; uint t = tex; DeleteTextures(1, &t); tex = 0; }
    public static void DropQuery(ref uint q) { if (q == 0 || DeleteQueries == null) return; uint t = q; DeleteQueries(1, &t); q = 0; }
}

/// <summary>a picture the program draws into (a texture with a framebuffer)</summary>
sealed unsafe class Target
{
    public uint Tex, Fb; public int W, H; readonly bool hdr;
    public Target(bool hdr = false) { this.hdr = hdr; }   // hdr: half floats, light may be brighter than white
    public void Fit(int w, int h)
    {
        if (w == W && h == H) return;
        if (Tex == 0) { Tex = GL.Texture(GL.LINEAR); uint f; GL.GenFramebuffers(1, &f); Fb = f; }
        W = w; H = h; GL.Bind(0, Tex);
        GL.TexImage2D(GL.TEXTURE_2D, 0, (int)(hdr ? GL.RGBA16F : GL.RGBA8), w, h, 0, GL.RGBA, hdr ? GL.FLOAT : GL.UBYTE, null);
        GL.BindFramebuffer(GL.FRAMEBUFFER, Fb); GL.FramebufferTexture2D(GL.FRAMEBUFFER, GL.COLOR0, GL.TEXTURE_2D, Tex, 0);
    }
    public void Use() { GL.BindFramebuffer(GL.FRAMEBUFFER, Fb); GL.Viewport(0, 0, W, H); }
    public void Free() { GL.Drop(ref Tex); if (Fb != 0) { uint f = Fb; GL.DeleteFramebuffers(1, &f); Fb = 0; } W = H = 0; }
}
