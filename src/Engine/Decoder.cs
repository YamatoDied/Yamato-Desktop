using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Yamato;

/// <summary>COM objects of Windows, called by the number of the function in their table (no interop classes, so the program can be trimmed)</summary>
static unsafe class Com
{
    [DllImport("ole32.dll")] public static extern int CoInitializeEx(nint r, uint f);
    [DllImport("ole32.dll")] static extern int CoCreateInstance(Guid* c, nint o, uint ctx, Guid* i, nint* p);
    public static void* Fn(nint o, int i) => (*(void***)o)[i];
    public static void Free(ref nint o) { if (o != 0) { nint p = o; o = 0; ((delegate* unmanaged<nint, uint>)Fn(p, 2))(p); } }
    public static nint New(string cls, string iid, uint ctx = 23) { Guid c = new(cls), i = new(iid); nint p; return CoCreateInstance(&c, 0, ctx, &i, &p) >= 0 ? p : 0; }
    public static nint Query(nint o, string iid) { Guid i = new(iid); nint p; return ((delegate* unmanaged<nint, Guid*, nint*, int>)Fn(o, 0))(o, &i, &p) >= 0 ? p : 0; }
    public static void Ok(int hr, string what) { if (hr < 0) throw new Exception(what + " 0x" + hr.ToString("X8")); }
}

/// <summary>pictures (png, jpg, webp, bmp, gif, heic ...) through the decoders the system has: Windows Imaging, gdk-pixbuf on Linux</summary>
static unsafe class Decoder
{
    public static Pix File(string path, int max) => OperatingSystem.IsWindows() ? Wic(path, null, max) : Gdk(path, max);
    public static Pix Bytes(byte[] b, int max)
    {
        if (OperatingSystem.IsWindows()) return Wic(null, b, max);
        string t = Path.GetTempFileName(); try { System.IO.File.WriteAllBytes(t, b); return Gdk(t, max); } finally { System.IO.File.Delete(t); }
    }
    static Pix Wic(string path, byte[] data, int max)
    {
        Com.CoInitializeEx(0, 0); nint fac = Com.New("cacaf262-9370-4615-a13b-9f5539da4c0a", "ec5ec8a9-c395-4314-9c77-54d7a935ff70"), dec = 0, frame = 0, scale = 0, conv = 0, st = 0; if (fac == 0) throw new Exception("no Windows Imaging");
        try
        {
            fixed (byte* mem = data)
            {
                if (path != null) fixed (char* p = path) Com.Ok(((delegate* unmanaged<nint, char*, Guid*, uint, int, nint*, int>)Com.Fn(fac, 3))(fac, p, null, 0x80000000, 1, &dec), "open picture");
                else
                {
                    Com.Ok(((delegate* unmanaged<nint, nint*, int>)Com.Fn(fac, 14))(fac, &st), "stream"); Com.Ok(((delegate* unmanaged<nint, byte*, uint, int>)Com.Fn(st, 16))(st, mem, (uint)data.Length), "stream");
                    Com.Ok(((delegate* unmanaged<nint, nint, Guid*, int, nint*, int>)Com.Fn(fac, 4))(fac, st, null, 1, &dec), "open picture");
                }
                Com.Ok(((delegate* unmanaged<nint, uint, nint*, int>)Com.Fn(dec, 13))(dec, 0, &frame), "frame");
                uint w, h; Com.Ok(((delegate* unmanaged<nint, uint*, uint*, int>)Com.Fn(frame, 3))(frame, &w, &h), "size"); nint src = frame; if (w == 0 || h == 0) throw new Exception("empty picture");
                double k = Math.Min(1, max / (double)Math.Max(w, h));
                if (k < 1) { w = Math.Max(1, (uint)(w * k)); h = Math.Max(1, (uint)(h * k)); Com.Ok(((delegate* unmanaged<nint, nint*, int>)Com.Fn(fac, 11))(fac, &scale), "scaler"); Com.Ok(((delegate* unmanaged<nint, nint, uint, uint, int, int>)Com.Fn(scale, 8))(scale, src, w, h, 3), "scale"); src = scale; }
                Guid fmt = new("f5c7ad2d-6a8d-43dd-a7a8-a29935261ae9"); Com.Ok(((delegate* unmanaged<nint, nint*, int>)Com.Fn(fac, 10))(fac, &conv), "converter");
                Com.Ok(((delegate* unmanaged<nint, nint, Guid*, int, nint, double, int, int>)Com.Fn(conv, 8))(conv, src, &fmt, 0, 0, 0, 0), "convert");
                var o = new Pix { W = (int)w, H = (int)h, D = new byte[w * h * 4] };
                fixed (byte* d = o.D) Com.Ok(((delegate* unmanaged<nint, nint, uint, uint, byte*, int>)Com.Fn(conv, 7))(conv, 0, w * 4, (uint)o.D.Length, d), "pixels");
                return o;
            }
        }
        finally { Com.Free(ref conv); Com.Free(ref scale); Com.Free(ref frame); Com.Free(ref dec); Com.Free(ref st); Com.Free(ref fac); }
    }
    const string GP = "libgdk_pixbuf-2.0.so.0";
    [DllImport(GP)] static extern nint gdk_pixbuf_new_from_file_at_scale([MarshalAs(UnmanagedType.LPUTF8Str)] string f, int w, int h, int keep, nint* err);
    [DllImport(GP)] static extern nint gdk_pixbuf_apply_embedded_orientation(nint p);
    [DllImport(GP)] static extern int gdk_pixbuf_get_width(nint p);
    [DllImport(GP)] static extern int gdk_pixbuf_get_height(nint p);
    [DllImport(GP)] static extern int gdk_pixbuf_get_rowstride(nint p);
    [DllImport(GP)] static extern int gdk_pixbuf_get_n_channels(nint p);
    [DllImport(GP)] static extern byte* gdk_pixbuf_get_pixels(nint p);
    [DllImport(GP)] static extern nint gdk_pixbuf_get_file_info([MarshalAs(UnmanagedType.LPUTF8Str)] string f, int* w, int* h);
    [DllImport("libgobject-2.0.so.0")] static extern void g_object_unref(nint p);
    static Pix Gdk(string f, int max)
    {
        int fw, fh; nint err = 0; if (gdk_pixbuf_get_file_info(f, &fw, &fh) == 0) throw new Exception("not a picture");
        nint p = gdk_pixbuf_new_from_file_at_scale(f, Math.Min(max, fw), Math.Min(max, fh), 1, &err); if (p == 0) throw new Exception("picture not read");
        nint q = gdk_pixbuf_apply_embedded_orientation(p); if (q != 0) { g_object_unref(p); p = q; }
        int w = gdk_pixbuf_get_width(p), h = gdk_pixbuf_get_height(p), s = gdk_pixbuf_get_rowstride(p), n = gdk_pixbuf_get_n_channels(p); byte* d = gdk_pixbuf_get_pixels(p); var o = new Pix { W = w, H = h, D = new byte[w * h * 4] };
        for (int y = 0, k = 0; y < h; y++) for (int x = 0; x < w; x++, k += 4) { byte* c = d + y * s + x * n; o.D[k] = c[0]; o.D[k + 1] = c[1]; o.D[k + 2] = c[2]; o.D[k + 3] = n == 4 ? c[3] : (byte)255; }
        g_object_unref(p); return o;
    }
}

/// <summary>Windows: films through Media Foundation, decoded by the graphics card when it can</summary>
sealed unsafe class MfFilm : Film
{
    readonly string path; public MfFilm(string p) { path = p; }
    [DllImport("mfplat.dll")] static extern int MFStartup(int v, int f);
    [DllImport("mfplat.dll")] static extern int MFShutdown();
    [DllImport("mfplat.dll")] static extern int MFCreateAttributes(nint* a, int n);
    [DllImport("mfplat.dll")] static extern int MFCreateMediaType(nint* a);
    [DllImport("mfplat.dll")] static extern int MFCreateDXGIDeviceManager(uint* t, nint* m);
    [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] static extern int MFCreateSourceReaderFromURL(string u, nint a, nint* r);
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(nint ad, int type, nint sw, uint fl, nint lv, uint n, uint sdk, nint* dev, nint lvl, nint ctx);
    static void Set(nint a, string key, uint v) { Guid k = new(key); ((delegate* unmanaged<nint, Guid*, uint, int>)Com.Fn(a, 21))(a, &k, v); }
    static void Set(nint a, string key, string v) { Guid k = new(key), g = new(v); ((delegate* unmanaged<nint, Guid*, Guid*, int>)Com.Fn(a, 24))(a, &k, &g); }
    static ulong Get(nint a, string key) { Guid k = new(key); ulong v = 0; ((delegate* unmanaged<nint, Guid*, ulong*, int>)Com.Fn(a, 8))(a, &k, &v); return v; }
    protected override void Work()
    {
        Com.CoInitializeEx(0, 0); Com.Ok(MFStartup(0x20070, 1), "Media Foundation"); const uint V = 0xFFFFFFFC; const string SUB = "f7e34c9a-42e8-4714-b74b-cb29d72c35e5", SIZE = "1652c33d-d6b2-4012-b834-72030849a37d";
        nint at = 0, rd = 0, ty = 0, dev = 0, man = 0; uint tok;
        try
        {
            MFCreateAttributes(&at, 4); Set(at, "a634a91c-822b-41b9-a494-4de4643612b0", 1); Set(at, "0f81da2c-b537-4672-a8b2-a681b17307a3", 1);
            if (D3D11CreateDevice(0, 1, 0, 0x820, 0, 0, 7, &dev, 0, 0) >= 0 && MFCreateDXGIDeviceManager(&tok, &man) >= 0)
            {
                nint mt = Com.Query(dev, "9b7e4e00-342c-4106-a19f-4f2704f689f0"); if (mt != 0) { ((delegate* unmanaged<nint, int, int>)Com.Fn(mt, 5))(mt, 1); Com.Free(ref mt); }
                ((delegate* unmanaged<nint, nint, uint, int>)Com.Fn(man, 7))(man, dev, tok); Guid k = new("ec822da2-e1e9-4b29-a0d8-563c719f5269"); ((delegate* unmanaged<nint, Guid*, nint, int>)Com.Fn(at, 27))(at, &k, man);
            }
            Com.Ok(MFCreateSourceReaderFromURL(path, at, &rd), "open video");
            ((delegate* unmanaged<nint, uint, int, int>)Com.Fn(rd, 4))(rd, 0xFFFFFFFE, 0); ((delegate* unmanaged<nint, uint, int, int>)Com.Fn(rd, 4))(rd, V, 1);
            MFCreateMediaType(&ty); Set(ty, "48eba18e-f8c9-4687-bf11-0a74c9f96a8f", "73646976-0000-0010-8000-00aa00389b71"); Set(ty, SUB, "3231564e-0000-0010-8000-00aa00389b71");
            Com.Ok(((delegate* unmanaged<nint, uint, nint, nint, int>)Com.Fn(rd, 7))(rd, V, 0, ty), "this video cannot be decoded"); Com.Free(ref ty);
            int w = 0, h = 0, fh = 0; double start = Time, first = 0; bool began = false; byte[] buf = null; int empty = 0; long* pv = stackalloc long[3]; int* area = stackalloc int[4];
            while (!Stop)
            {
                uint fl; long ts; nint sm = 0, mb = 0; int hr = ((delegate* unmanaged<nint, uint, uint, nint, uint*, long*, nint*, int>)Com.Fn(rd, 9))(rd, V, 0, 0, &fl, &ts, &sm); Com.Ok(hr, "read video");
                if ((fl & 2) != 0)
                {
                    if (!began) throw new Exception("the video is empty");
                    Guid z = default; pv[0] = 20; pv[1] = 0; pv[2] = 0; Com.Ok(((delegate* unmanaged<nint, Guid*, long*, int>)Com.Fn(rd, 8))(rd, &z, pv), "rewind"); began = false; Com.Free(ref sm); if (++empty > 50) return; continue;
                }
                if (sm == 0) continue;
                if (w == 0 || (fl & 0x20) != 0)
                {
                    nint ct; Com.Ok(((delegate* unmanaged<nint, uint, nint*, int>)Com.Fn(rd, 6))(rd, V, &ct), "type"); ulong s = Get(ct, SIZE); w = (int)(s >> 32); fh = h = (int)(s & 0xFFFFFFFF);
                    area[3] = 0; uint got; Guid ap = new("d7388766-18fe-48c6-a177-ee894867c8c4"); if (((delegate* unmanaged<nint, Guid*, int*, uint, uint*, int>)Com.Fn(ct, 15))(ct, &ap, area, 16, &got) >= 0 && area[3] > 0 && area[3] <= fh) h = area[3];
                    Com.Free(ref ct); w &= ~1; h &= ~1; buf = null;
                }
                if (Shift) { Shift = false; began = false; }
                if (!began) { began = true; first = ts / 1e7; start = Time; }
                Com.Ok(((delegate* unmanaged<nint, nint*, int>)Com.Fn(sm, 41))(sm, &mb), "buffer"); byte* p; uint mx, cur; Com.Ok(((delegate* unmanaged<nint, byte**, uint*, uint*, int>)Com.Fn(mb, 3))(mb, &p, &mx, &cur), "lock");
                int stride = (int)(cur * 2L / 3 / fh); if (stride < w) stride = w;
                long needBytes = (long)(fh + h / 2) * stride;
                if (cur < needBytes) { ((delegate* unmanaged<nint, int>)Com.Fn(mb, 4))(mb); Com.Free(ref mb); Com.Free(ref sm); continue; }
                buf ??= new byte[w * h * 3 / 2]; if (buf.Length != w * h * 3 / 2) buf = new byte[w * h * 3 / 2]; Spare ??= new byte[buf.Length];
                fixed (byte* d = buf)
                {
                    for (int y = 0; y < h; y++) Buffer.MemoryCopy(p + (long)y * stride, d + (long)y * w, w, w);
                    for (int y = 0; y < h / 2; y++) Buffer.MemoryCopy(p + (long)(fh + y) * stride, d + (long)(h + y) * w, w, w);
                }
                ((delegate* unmanaged<nint, int>)Com.Fn(mb, 4))(mb); Com.Free(ref mb); Com.Free(ref sm);
                if (!Wait(start + ts / 1e7 - first)) break;
                W = w; H = h; Put(ref buf); empty = 0;
            }
        }
        finally { Com.Free(ref ty); Com.Free(ref rd); Com.Free(ref man); Com.Free(ref dev); Com.Free(ref at); try { MFShutdown(); } catch (Exception) { } }
    }
}
