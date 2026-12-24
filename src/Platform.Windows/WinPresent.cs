using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Yamato;

/// <summary>
/// Windows 11 24H2 and newer: Progman has no redirection bitmap (WS_EX_NOREDIRECTIONBITMAP), so an OpenGL window inside it is never seen.
/// Only flip-model content (DXGI / DirectComposition) shows there. So OpenGL draws into a D3D11 texture (WGL_NV_DX_interop, all big drivers have it)
/// and a DXGI flip swap chain of the window shows it. One D3D11 device on the same graphics card as the OpenGL context.
/// </summary>
sealed unsafe class Dx
{
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(nint ad, int type, nint sw, uint fl, nint lv, uint n, uint sdk, nint* dev, int* lvl, nint* ctx);
    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(Guid* iid, nint* f);

    nint dev, ctx, fac, gl;   // gl: the interop handle of the device
    int lockFails;
    public bool DeviceLost { get; private set; }
    delegate* unmanaged<nint, nint> open; delegate* unmanaged<nint, int> close;
    delegate* unmanaged<nint, nint, uint, uint, uint, nint> reg; delegate* unmanaged<nint, nint, int> unreg;
    delegate* unmanaged<nint, int, nint*, int> lockObj, unlockObj;
    public bool Ok => gl != 0;
    public nint Dev => dev;
    public int Gen;                                       // grows with every new device: what was made with an old one is made again
    readonly List<Shared> shares = new();
    public void ClearDeviceLost() { DeviceLost = false; lockFails = 0; }

    public bool Start(Func<string, nint> get)
    {
        DeviceLost = false; lockFails = 0;
        open = (delegate* unmanaged<nint, nint>)get("wglDXOpenDeviceNV"); close = (delegate* unmanaged<nint, int>)get("wglDXCloseDeviceNV");
        reg = (delegate* unmanaged<nint, nint, uint, uint, uint, nint>)get("wglDXRegisterObjectNV"); unreg = (delegate* unmanaged<nint, nint, int>)get("wglDXUnregisterObjectNV");
        lockObj = (delegate* unmanaged<nint, int, nint*, int>)get("wglDXLockObjectsNV"); unlockObj = (delegate* unmanaged<nint, int, nint*, int>)get("wglDXUnlockObjectsNV");
        if (open == null || reg == null || lockObj == null || unlockObj == null) { Log.Add("the graphics driver has no WGL_NV_DX_interop: the wallpaper cannot show on Windows 11 24H2+"); return false; }
        Guid f1 = new("770aae78-f26f-4dba-a829-253c83d1b387"); nint fa; if (CreateDXGIFactory1(&f1, &fa) < 0) { Log.Add("no DXGI"); return false; } fac = fa;
        nint ad = Adapter(); int lvl; nint d, x;
        int hr = D3D11CreateDevice(ad, ad != 0 ? 0 : 1, 0, 0x20, 0, 0, 7, &d, &lvl, &x); Com.Free(ref ad); dev = d; ctx = x;
        if (hr < 0) { Log.Add("no Direct3D 11 device: 0x" + hr.ToString("X8")); Stop(); return false; }
        gl = open(dev); if (gl == 0) { Log.Add("wglDXOpenDeviceNV failed: error " + Marshal.GetLastPInvokeError()); Stop(); return false; }
        Gen++; return true;
    }
    /// <summary>the DXGI adapter of the card OpenGL draws on (a laptop has two)</summary>
    nint Adapter()
    {
        string ren = GL.Str(GL.RENDERER), ven = GL.Str(GL.VENDOR).ToUpperInvariant(); uint want = ven.Contains("NVIDIA") ? 0x10DEu : ven.Contains("AMD") || ven.Contains("ATI") ? 0x1002u : ven.Contains("INTEL") ? 0x8086u : 0;
        nint byVendor = 0, byName = 0; byte* d = stackalloc byte[600];
        for (uint i = 0; ; i++)
        {
            nint a; if (((delegate* unmanaged<nint, uint, nint*, int>)Com.Fn(fac, 12))(fac, i, &a) < 0) break;
            if (((delegate* unmanaged<nint, byte*, int>)Com.Fn(a, 10))(a, d) < 0) { Com.Free(ref a); continue; }
            string name = new string((char*)d).Trim(); uint vid = *(uint*)(d + 256);
            if (byName == 0 && name != "" && ren.StartsWith(name, StringComparison.OrdinalIgnoreCase)) { byName = a; Log.Add("Direct3D on " + name); continue; }
            if (byVendor == 0 && vid == want) { byVendor = a; continue; }
            Com.Free(ref a);
        }
        if (byName != 0) { Com.Free(ref byVendor); return byName; }
        return byVendor;
    }

    /// <summary>one monitor: the swap chain of its window and the texture OpenGL draws into</summary>
    public sealed class Chain { public nint Sc, Back, Tex, Obj, Comp, Target, Visual; public uint GlTex, Fb; public Target Out = new(); public int W, H; }
    [DllImport("dcomp.dll")] static extern int DCompositionCreateDevice(nint dxgi, Guid* iid, nint* dev);

    /// <summary>see: a window over everything with see-through parts (premultiplied alpha), shown through DirectComposition</summary>
    public Chain Make(nint hwnd, int w, int h, bool see = false)
    {
        var c = new Chain { W = w, H = h };
        uint* sd = stackalloc uint[12] { (uint)w, (uint)h, 87, 0, 1, 0, 0x20, 2, 0, see ? 3u : 4u, see ? 1u : 0u, 0 };   // BGRA, 1 sample, render target output, 2 buffers, stretch, flip (sequential for composition), alpha
        Guid f2 = new("50c83a1c-e072-4c48-87b0-3630fa36a6d0"); nint f = Com.Query(fac, f2.ToString()); if (f == 0) { Log.Add("no IDXGIFactory2"); return null; }
        nint sc; int hr;
        if (see) hr = ((delegate* unmanaged<nint, nint, uint*, nint, nint*, int>)Com.Fn(f, 24))(f, dev, sd, 0, &sc);   // CreateSwapChainForComposition
        else { hr = ((delegate* unmanaged<nint, nint, nint, uint*, nint, nint, nint*, int>)Com.Fn(f, 15))(f, dev, hwnd, sd, 0, 0, &sc); ((delegate* unmanaged<nint, nint, uint, int>)Com.Fn(f, 8))(f, hwnd, 2); }
        c.Sc = hr < 0 ? 0 : sc; Com.Free(ref f);
        if (hr < 0) { Log.Add("no swap chain: 0x" + hr.ToString("X8")); return null; }
        if (see && !Compose(c, hwnd)) { Free(c); return null; }
        Guid tx = new("6f15aaf2-d208-4e89-9ab4-489535d34f9c"); nint back; if (((delegate* unmanaged<nint, uint, Guid*, nint*, int>)Com.Fn(c.Sc, 9))(c.Sc, 0, &tx, &back) < 0) { Free(c); return null; } c.Back = back;
        uint* td = stackalloc uint[11] { (uint)w, (uint)h, 1, 1, 87, 1, 0, 0, 0x28, 0, 0 };   // render target + shader resource
        nint tex; hr = ((delegate* unmanaged<nint, uint*, nint, nint*, int>)Com.Fn(dev, 5))(dev, td, 0, &tex); if (hr < 0) { Log.Add("no texture: 0x" + hr.ToString("X8")); Free(c); return null; } c.Tex = tex;
        uint t; GL.GenTextures(1, &t); c.GlTex = t; c.Obj = reg(gl, c.Tex, t, GL.TEXTURE_2D, 2);
        if (c.Obj == 0) { Log.Add("wglDXRegisterObjectNV failed: error " + Marshal.GetLastPInvokeError()); Free(c); return null; }
        uint fb; GL.GenFramebuffers(1, &fb); c.Fb = fb; nint o = c.Obj; lockObj(gl, 1, &o);
        GL.BindFramebuffer(GL.FRAMEBUFFER, fb); GL.FramebufferTexture2D(GL.FRAMEBUFFER, GL.COLOR0, GL.TEXTURE_2D, t, 0); uint st = GL.CheckFramebufferStatus(GL.FRAMEBUFFER);
        GL.ClearColor(0, 0, 0, 1); GL.Clear(GL.COLOR_BIT); unlockObj(gl, 1, &o); GL.BindFramebuffer(GL.FRAMEBUFFER, 0);
        if (st != GL.FB_COMPLETE) { Log.Add("the shared texture cannot be drawn into: 0x" + st.ToString("X")); Free(c); return null; }
        c.Out.Fit(w, h); return c;
    }
    /// <summary>DirectComposition: the swap chain becomes the only picture of the window (a device, a target on the window, one visual)</summary>
    bool Compose(Chain c, nint hwnd)
    {
        nint dx = Com.Query(dev, "54ec77fa-1377-44e6-8c32-88fd5f44c84c"); if (dx == 0) { Log.Add("no IDXGIDevice"); return false; }
        Guid g = new("C37EA93A-E7AA-450D-B16F-9746CB0407F3"); nint d, t, v; int hr = DCompositionCreateDevice(dx, &g, &d); Com.Free(ref dx); if (hr < 0) { Log.Add("no DirectComposition: 0x" + hr.ToString("X8")); return false; } c.Comp = d;
        if (((delegate* unmanaged<nint, nint, int, nint*, int>)Com.Fn(d, 6))(d, hwnd, 1, &t) < 0) { Log.Add("no composition target"); return false; } c.Target = t;   // CreateTargetForHwnd, topmost
        if (((delegate* unmanaged<nint, nint*, int>)Com.Fn(d, 7))(d, &v) < 0) return false; c.Visual = v;                                                          // CreateVisual
        ((delegate* unmanaged<nint, nint, int>)Com.Fn(v, 15))(v, c.Sc); ((delegate* unmanaged<nint, nint, int>)Com.Fn(t, 3))(t, v);                              // SetContent, SetRoot
        return ((delegate* unmanaged<nint, int>)Com.Fn(d, 3))(d) >= 0;                                                                                             // Commit
    }
    /// <summary>the frame OpenGL drew into Out goes to the screen (turned over: Direct3D counts rows from the top)</summary>
    public void Show(Chain c)
    {
        if (!Ok || c == null || c.Obj == 0) return;
        nint o = c.Obj;
        if (lockObj(gl, 1, &o) == 0)
        {
            if (++lockFails >= 3 && !DeviceLost) { DeviceLost = true; Log.Add("wglDXLockObjectsNV lost"); }
            return;
        }
        lockFails = 0;
        GL.BindFramebuffer(GL.READ_FRAMEBUFFER, c.Out.Fb); GL.BindFramebuffer(GL.DRAW_FRAMEBUFFER, c.Fb);
        GL.BlitFramebuffer(0, 0, c.W, c.H, 0, c.H, c.W, 0, GL.COLOR_BIT, (uint)GL.NEAREST);
        GL.BindFramebuffer(GL.FRAMEBUFFER, 0); unlockObj(gl, 1, &o);
        ((delegate* unmanaged<nint, nint, nint, void>)Com.Fn(ctx, 47))(ctx, c.Back, c.Tex);
        int hr = ((delegate* unmanaged<nint, uint, uint, int>)Com.Fn(c.Sc, 8))(c.Sc, 0, 0);
        if (hr is unchecked((int)0x887A0005) or unchecked((int)0x887A0006) or unchecked((int)0x887A0007) or unchecked((int)0x887A0020) && !DeviceLost)
        {
            DeviceLost = true;
            Log.Add("DXGI device lost: 0x" + hr.ToString("X8"));
        }
    }
    public void Free(Chain c)
    {
        if (c == null) return;
        if (c.Obj != 0 && gl != 0 && unreg != null) { unreg(gl, c.Obj); c.Obj = 0; }
        if (c.GlTex != 0) GL.Drop(ref c.GlTex); if (c.Fb != 0) { uint f = c.Fb; GL.DeleteFramebuffers(1, &f); c.Fb = 0; } c.Out.Free();
        Com.Free(ref c.Tex); Com.Free(ref c.Back); Com.Free(ref c.Visual); Com.Free(ref c.Target); Com.Free(ref c.Comp); Com.Free(ref c.Sc);
    }
    /* ------------------------------------------------ the other way: a Direct3D picture (the captured web view) goes to OpenGL ------------------------------------------------ */
    public sealed class Shared { public nint Tex, Obj; public uint GlTex, Fb; public int W, H; }
    /// <summary>Windows fills the captured frames from its own thread on the same device</summary>
    public void Shareable() { nint m = Com.Query(ctx, "9B7E4E00-342C-4106-A19F-4F2704F689F0"); if (m != 0) { ((delegate* unmanaged<nint, int, int>)Com.Fn(m, 5))(m, 1); Com.Free(ref m); } }
    public Shared Share(int w, int h)
    {
        if (!Ok) return null; var s = new Shared { W = w, H = h }; uint* td = stackalloc uint[11] { (uint)w, (uint)h, 1, 1, 87, 1, 0, 0, 0x28, 0, 0 };
        nint tex; int hr = ((delegate* unmanaged<nint, uint*, nint, nint*, int>)Com.Fn(dev, 5))(dev, td, 0, &tex); if (hr < 0) { Log.Add("no texture: 0x" + hr.ToString("X8")); return null; } s.Tex = tex;
        uint t; GL.GenTextures(1, &t); s.GlTex = t; s.Obj = reg(gl, tex, t, GL.TEXTURE_2D, 0); shares.Add(s);
        if (s.Obj == 0) { Log.Add("wglDXRegisterObjectNV failed: error " + Marshal.GetLastPInvokeError()); Free(s); return null; }
        uint fb; GL.GenFramebuffers(1, &fb); s.Fb = fb; return s;
    }
    /// <summary>src (the same size and format) goes to the picture; the first row stays the top one</summary>
    public bool Take(Shared s, nint src, Target to)
    {
        if (!Ok || s == null || s.Obj == 0) return false;
        ((delegate* unmanaged<nint, nint, nint, void>)Com.Fn(ctx, 47))(ctx, s.Tex, src); to.Fit(s.W, s.H);
        nint o = s.Obj; if (lockObj(gl, 1, &o) == 0) return false;
        GL.BindFramebuffer(GL.READ_FRAMEBUFFER, s.Fb); GL.FramebufferTexture2D(GL.READ_FRAMEBUFFER, GL.COLOR0, GL.TEXTURE_2D, s.GlTex, 0); GL.BindFramebuffer(GL.DRAW_FRAMEBUFFER, to.Fb);
        GL.BlitFramebuffer(0, 0, s.W, s.H, 0, 0, s.W, s.H, GL.COLOR_BIT, (uint)GL.NEAREST);
        GL.BindFramebuffer(GL.FRAMEBUFFER, 0); unlockObj(gl, 1, &o); return true;
    }
    public void Free(Shared s)
    {
        if (s == null || !shares.Remove(s)) return;
        if (s.Obj != 0 && gl != 0 && unreg != null) unreg(gl, s.Obj); s.Obj = 0;
        if (s.GlTex != 0) GL.Drop(ref s.GlTex); if (s.Fb != 0) { uint f = s.Fb; GL.DeleteFramebuffers(1, &f); s.Fb = 0; } Com.Free(ref s.Tex);
    }
    public void Stop() { DeviceLost = false; lockFails = 0; foreach (Shared s in shares.ToArray()) Free(s); if (gl != 0 && close != null) close(gl); gl = 0; Com.Free(ref ctx); Com.Free(ref dev); Com.Free(ref fac); }
}
