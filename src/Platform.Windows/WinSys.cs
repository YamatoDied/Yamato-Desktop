using System;
using System.Collections.Generic;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace Yamato;

/// <summary>Windows: load, player, batteries and sound. Nothing here needs admin rights.</summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
sealed unsafe class WinSys : Sys
{
    [StructLayout(LayoutKind.Sequential)] struct MEM { public uint Len, Pct; public ulong All, Free, a, b, c, d, e; }
    [StructLayout(LayoutKind.Sequential)] struct POWER { public byte Ac, Flag, Pct, Saver; public int Left, Full; }
    [StructLayout(LayoutKind.Sequential)] struct ITEM { public char* Name; public uint Status; public double V; }
    [StructLayout(LayoutKind.Sequential)] struct ADAPT { public uint H, Lo; public int Hi; public uint Src; public int Pres; }
    [StructLayout(LayoutKind.Sequential)] struct ENUMA { public uint N; public ADAPT* P; }
    [StructLayout(LayoutKind.Sequential)] struct INFOA { public uint H; public int Type; public void* P; public uint Size; }
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long i, out long k, out long u);
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m);
    [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out POWER p);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool GetDiskFreeSpaceExW(string d, out ulong a, out ulong all, out ulong free);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhOpenQueryW(nint a, nint u, out nint q);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhAddEnglishCounterW(nint q, string p, nint u, out nint c);
    [DllImport("pdh.dll")] static extern int PdhCollectQueryData(nint q);
    [DllImport("pdh.dll")] static extern int PdhGetFormattedCounterArrayW(nint c, uint f, ref uint size, out uint n, void* buf);
    [DllImport("pdh.dll")] static extern int PdhCloseQuery(nint q);
    [DllImport("gdi32.dll")] static extern int D3DKMTEnumAdapters2(ref ENUMA a);
    [DllImport("gdi32.dll")] static extern int D3DKMTQueryAdapterInfo(ref INFOA a);
    [DllImport("gdi32.dll")] static extern int D3DKMTCloseAdapter(ref uint h);
    [DllImport("user32.dll")] static extern bool MessageBeep(uint t);
    [StructLayout(LayoutKind.Sequential)] struct LII { public uint Size, Time; }
    [StructLayout(LayoutKind.Sequential)] struct PERFINFO
    {
        public uint Cb;
        public nuint CommitTotal, CommitLimit, CommitPeak, PhysicalTotal, PhysicalAvailable, SystemCache, KernelTotal, KernelPaged, KernelNonpaged, PageSize;
        public uint HandleCount, ProcessCount, ThreadCount;
    }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LII i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(nint h, char* s, int n);
    [DllImport("powrprof.dll")] static extern int CallNtPowerInformation(int level, nint i, int il, out uint o, int ol);
    [DllImport("powrprof.dll")] static extern int CallNtPowerInformation(int level, nint i, int il, byte* o, int ol);
    [DllImport("ntdll.dll")] static extern int NtQuerySystemInformation(int cls, byte* buf, int len, out int ret);
    [DllImport("psapi.dll")] static extern bool GetPerformanceInfo(out PERFINFO p, uint cb);
    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(Guid* iid, nint* f);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(nint p, int f, char* s, int* n);

    long i0, k0, u0; nint query, cGpu, cHeat, cMem, cSharedMem, cDiskBusy, cDiskRead, cDiskWrite;
    readonly Dictionary<string, double> heat0 = new(); readonly HashSet<string> heatOk = new(); int tick; byte[] pdhBuf;
    bool hwInit; string hwCpuName = "", hwGpuName = ""; double hwVramAll;
    byte[] perfBuf, pwrBuf, procBuf; long[] prevCoreIdle, prevCoreKern, prevCoreUser; float[] coreLoads; bool hasCorePrev;
    long netRx0, netTx0, netAt0, procWall0; Dictionary<int, long> prevProcCpu = new();
    public override void Begin() { Com.CoInitializeEx(0, 0); }
    public override void Dispose() { if (query != 0) { PdhCloseQuery(query); query = 0; } lock (gate) { Com.Free(ref man); } }
    public override void Beep() => MessageBeep(0x40);

    /* the activity: the same rules as the web host (TaskWins.Front), so the programs get the same ids */
    public override int Idle() { var i = new LII { Size = 8 }; return GetLastInputInfo(ref i) ? (int)(((uint)Environment.TickCount - i.Time) / 1000) : 0; }
    public override bool ScreenHeld() => CallNtPowerInformation(16, 0, 0, out uint e, 4) == 0 && (e & 2) != 0;   // SystemExecutionState: ES_DISPLAY_REQUIRED
    readonly Dictionary<string, string> names = new();
    public override string[] Front()
    {
        string[] desk = { "", "", "" };
        nint h = W32.GetForegroundWindow(); if (h == 0) return desk; nint o = W32.GetAncestor(h, 3); if (o != 0) h = o;
        string c = W32.Class(h); W32.GetWindowThreadProcessId(h, out uint pid);
        if (c is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" || pid == Environment.ProcessId) return desk;
        string exe = ""; nint p = W32.OpenProcess(0x1000, false, pid);
        if (p != 0) try { char* s = stackalloc char[1024]; int n = 1024; if (QueryFullProcessImageNameW(p, 0, s, &n)) exe = new string(s, 0, n); } finally { W32.CloseHandle(p); }
        string fn = System.IO.Path.GetFileName(exe).ToLowerInvariant();
        if (fn is "lockapp.exe" or "logonui.exe") return null;
        if (fn is "" or "searchhost.exe" or "startmenuexperiencehost.exe" or "shellexperiencehost.exe" || fn == "explorer.exe" && c != "CabinetWClass") return desk;   // the Start menu, the search, Alt+Tab
        string name;
        if (fn == "applicationframehost.exe") { char* t = stackalloc char[200]; int n = GetWindowTextW(h, t, 200); name = n > 0 ? new string(t, 0, n) : "Windows"; }   // a Store program: its window says its name
        else if (!names.TryGetValue(exe, out name))
        {
            try { var v = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe); string d = (v.FileDescription ?? "").Trim(); name = d.Length > 0 && d.Length < 40 ? d : System.IO.Path.GetFileNameWithoutExtension(exe); } catch (Exception) { name = System.IO.Path.GetFileNameWithoutExtension(exe); }
            name = System.Text.RegularExpressions.Regex.Replace(name, @"([-_ ]?(Win64|Win32|x64|x86|Shipping))+$|(?<=\w)Client(?=$|[-_ ])", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();   // games: "FortniteClient-Win64-Shipping" -> "Fortnite"
            if (name == "") name = System.IO.Path.GetFileNameWithoutExtension(exe); names[exe] = name;
        }
        return new[] { name, exe, fn };
    }

    List<(string n, double v)> Read(nint c)
    {
        var l = new List<(string, double)>(); if (c == 0) return l; uint size = 0, n; PdhGetFormattedCounterArrayW(c, 0x200, ref size, out n, null); if (size == 0 || size > 4000000) return l;
        if (pdhBuf == null || pdhBuf.Length < size) pdhBuf = new byte[Math.Max((int)size, 4096)];
        uint cap = (uint)pdhBuf.Length;
        fixed (byte* p = pdhBuf) if (PdhGetFormattedCounterArrayW(c, 0x200, ref cap, out n, p) == 0) for (ITEM* i = (ITEM*)p; n > 0; n--, i++) if (i->Status is 0 or 1) l.Add((new string(i->Name), i->V));
        return l;
    }
    void InitHwInfo(Data d)
    {
        hwInit = true;
        try
        {
            string raw = Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", "") as string ?? "";
            hwCpuName = Regex.Replace(raw.Trim(), @"\s+", " ");
        }
        catch (Exception err) { Log.Once("sys: cpu name", err); }
        try
        {
            Guid f1 = new("770aae78-f26f-4dba-a829-253c83d1b387");
            nint fac = 0;
            if (CreateDXGIFactory1(&f1, &fac) >= 0 && fac != 0)
            {
                try
                {
                    byte* desc = stackalloc byte[320];
                    double bestVram = -1;
                    for (uint idx = 0; ; idx++)
                    {
                        nint ad = 0;
                        if (((delegate* unmanaged<nint, uint, nint*, int>)Com.Fn(fac, 12))(fac, idx, &ad) < 0 || ad == 0) break;
                        if (((delegate* unmanaged<nint, byte*, int>)Com.Fn(ad, 10))(ad, desc) >= 0)
                        {
                            uint flags = *(uint*)(desc + 304);
                            if ((flags & 2) == 0)
                            {
                                double vr = (double)(*(nuint*)(desc + 272)) / 1073741824.0;
                                string gn = new string((char*)desc).Trim();
                                if (vr > bestVram && !string.IsNullOrEmpty(gn)) { bestVram = vr; hwGpuName = gn; hwVramAll = vr; }
                            }
                        }
                        Com.Free(ref ad);
                    }
                }
                finally { Com.Free(ref fac); }
            }
        }
        catch (Exception err) { Log.Once("sys: gpu adapters", err); }
        d.CpuName = hwCpuName;
        d.GpuName = hwGpuName;
        if (hwVramAll > 0) d.VramAll = hwVramAll;
    }

    void ReadCores(Data d)
    {
        int cnt = Environment.ProcessorCount;
        d.CoreCount = cnt;
        if (coreLoads == null || coreLoads.Length != cnt)
        {
            perfBuf = new byte[cnt * 48];
            pwrBuf = new byte[cnt * 24];
            prevCoreIdle = new long[cnt]; prevCoreKern = new long[cnt]; prevCoreUser = new long[cnt];
            coreLoads = new float[cnt];
            hasCorePrev = false;
        }
        fixed (byte* pb = perfBuf)
        {
            if (NtQuerySystemInformation(8, pb, perfBuf.Length, out _) == 0)
            {
                for (int c = 0; c < cnt; c++)
                {
                    long idle = *(long*)(pb + c * 48);
                    long kern = *(long*)(pb + c * 48 + 8);
                    long user = *(long*)(pb + c * 48 + 16);
                    if (hasCorePrev)
                    {
                        long dIdle = Math.Max(0, idle - prevCoreIdle[c]);
                        long dKern = Math.Max(0, kern - prevCoreKern[c]);
                        long dUser = Math.Max(0, user - prevCoreUser[c]);
                        long total = dKern + dUser;
                        coreLoads[c] = total > 0 ? Math.Clamp((float)(total - dIdle) / total, 0f, 1f) : 0f;
                    }
                    prevCoreIdle[c] = idle; prevCoreKern[c] = kern; prevCoreUser[c] = user;
                }
                hasCorePrev = true;
            }
        }
        d.CoreLoad = coreLoads;
        fixed (byte* pw = pwrBuf)
        {
            if (CallNtPowerInformation(11, 0, 0, pw, pwrBuf.Length) == 0)
            {
                d.CpuMaxMhz = (int)*(uint*)(pw + 4);
                long sumMhz = 0;
                for (int c = 0; c < cnt; c++) sumMhz += *(uint*)(pw + c * 24 + 8);
                d.CpuMhz = cnt > 0 ? (int)(sumMhz / cnt) : 0;
            }
        }
    }

    void ReadNetwork(Data d)
    {
        try
        {
            long rx = 0, tx = 0;
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                IPInterfaceStatistics st = ni.GetIPStatistics();
                rx += st.BytesReceived; tx += st.BytesSent;
            }
            long now = Environment.TickCount64;
            if (netAt0 > 0 && now > netAt0)
            {
                double dt = (now - netAt0) / 1000.0;
                d.NetDownMBs = rx >= netRx0 ? (float)((rx - netRx0) / dt / 1048576.0) : 0f;
                d.NetUpMBs = tx >= netTx0 ? (float)((tx - netTx0) / dt / 1048576.0) : 0f;
            }
            netRx0 = rx; netTx0 = tx; netAt0 = now;
        }
        catch (Exception err) { Log.Once("sys: network", err); }
    }

    void ReadDrives(Data d)
    {
        try
        {
            var list = new List<DriveStat>();
            foreach (DriveInfo di in DriveInfo.GetDrives())
            {
                if (!di.IsReady || di.DriveType != DriveType.Fixed || di.TotalSize <= 0) continue;
                double tot = di.TotalSize / 1073741824.0;
                double used = (di.TotalSize - di.AvailableFreeSpace) / 1073741824.0;
                list.Add(new DriveStat { Root = di.Name.TrimEnd('\\'), Label = di.VolumeLabel ?? "", UsedGb = (float)used, TotalGb = (float)tot });
            }
            d.Drives = list;
        }
        catch (Exception err) { Log.Once("sys: drives", err); }
    }

    void ReadProcs(Data d, long wallDelta100ns)
    {
        try
        {
            procBuf ??= new byte[262144];
            int hr = unchecked((int)0xC0000004);
            for (int attempt = 0; attempt < 4; attempt++)
            {
                fixed (byte* pb = procBuf) hr = NtQuerySystemInformation(5, pb, procBuf.Length, out int need);
                if (hr == 0) break;
                if (hr == unchecked((int)0xC0000004) && procBuf.Length < 4 * 1024 * 1024) procBuf = new byte[Math.Min(4 * 1024 * 1024, procBuf.Length * 2)];
                else return;
            }
            if (hr != 0) return;
            var nextPrev = new Dictionary<int, long>(256);
            var all = new List<ProcStat>(128);
            fixed (byte* pb = procBuf)
            {
                int off = 0;
                while (off >= 0 && off + 160 <= procBuf.Length)
                {
                    byte* cur = pb + off;
                    uint next = *(uint*)cur;
                    int pid = (int)*(nint*)(cur + 80);
                    long t100 = *(long*)(cur + 40) + *(long*)(cur + 48);
                    nuint ws = *(nuint*)(cur + 144);
                    ushort nameBytes = *(ushort*)(cur + 56);
                    char* namePtr = *(char**)(cur + 64);
                    if (pid > 0)
                    {
                        nextPrev[pid] = t100;
                        string name = pid == 4 ? "System" : (nameBytes > 0 && namePtr != null ? new string(namePtr, 0, Math.Min(nameBytes / 2, 128)) : "PID " + pid);
                        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4);
                        float pct = prevProcCpu.TryGetValue(pid, out long prevT) && wallDelta100ns > 0 && t100 >= prevT
                            ? Math.Clamp((float)((t100 - prevT) / (double)wallDelta100ns * 100.0), 0f, 100f)
                            : 0f;
                        all.Add(new ProcStat { Pid = pid, Name = name, CpuPct = pct, RamMb = (float)(ws / 1048576.0) });
                    }
                    if (next == 0 || off + next > (uint)procBuf.Length) break;
                    off += (int)next;
                }
            }
            prevProcCpu = nextPrev;
            var byCpu = new List<ProcStat>(all);
            byCpu.Sort((a, b) => b.CpuPct.CompareTo(a.CpuPct));
            if (byCpu.Count > 5) byCpu.RemoveRange(5, byCpu.Count - 5);
            var byRam = new List<ProcStat>(all);
            byRam.Sort((a, b) => b.RamMb.CompareTo(a.RamMb));
            if (byRam.Count > 5) byRam.RemoveRange(5, byRam.Count - 5);
            d.TopCpu = byCpu;
            d.TopRam = byRam;
        }
        catch (Exception err) { Log.Once("sys: processes", err); }
    }

    public override void Load(Data d)
    {
        if (!hwInit) InitHwInfo(d);
        d.UptimeSec = Environment.TickCount64 / 1000;
        long curWall = 0;
        if (GetSystemTimes(out long i, out long k, out long u))
        {
            long all = k - k0 + u - u0;
            if (k0 != 0 && all > 0) d.Cpu = Math.Clamp(1 - (float)(i - i0) / all, 0, 1);
            i0 = i; k0 = k; u0 = u;
            curWall = k + u;
        }
        var m = new MEM { Len = (uint)sizeof(MEM) };
        if (GlobalMemoryStatusEx(ref m))
        {
            d.RamAll = m.All / 1073741824.0; d.RamAvailGb = m.Free / 1073741824.0;
            d.RamGb = (m.All - m.Free) / 1073741824.0; d.Ram = (float)(d.RamGb / d.RamAll);
        }
        var pi = new PERFINFO { Cb = (uint)sizeof(PERFINFO) };
        if (GetPerformanceInfo(out pi, pi.Cb) && pi.PageSize > 0)
        {
            d.RamCommitGb = (double)pi.CommitTotal * pi.PageSize / 1073741824.0;
            d.RamCommitAll = (double)pi.CommitLimit * pi.PageSize / 1073741824.0;
            d.ProcCount = (int)pi.ProcessCount;
            d.ThreadCount = (int)pi.ThreadCount;
        }
        if (tick % 10 == 0 && GetDiskFreeSpaceExW(Environment.SystemDirectory.Substring(0, 3), out _, out ulong da, out ulong df))
        {
            d.DiskAll = da / 1073741824.0; d.DiskGb = (da - df) / 1073741824.0; d.Disk = (float)(d.DiskGb / d.DiskAll);
            ReadDrives(d);
        }
        ReadCores(d);
        ReadNetwork(d);
        if (query == 0 && PdhOpenQueryW(0, 0, out query) == 0)
        {
            PdhAddEnglishCounterW(query, @"\GPU Engine(*)\Utilization Percentage", 0, out cGpu);
            PdhAddEnglishCounterW(query, @"\Thermal Zone Information(*)\High Precision Temperature", 0, out cHeat);
            PdhAddEnglishCounterW(query, @"\GPU Adapter Memory(*)\Dedicated Usage", 0, out cMem);
            PdhAddEnglishCounterW(query, @"\GPU Adapter Memory(*)\Shared Usage", 0, out cSharedMem);
            PdhAddEnglishCounterW(query, @"\PhysicalDisk(_Total)\% Disk Time", 0, out cDiskBusy);
            PdhAddEnglishCounterW(query, @"\PhysicalDisk(_Total)\Disk Read Bytes/sec", 0, out cDiskRead);
            PdhAddEnglishCounterW(query, @"\PhysicalDisk(_Total)\Disk Write Bytes/sec", 0, out cDiskWrite);
        }
        if (query != 0 && tick % 2 == 0 && PdhCollectQueryData(query) == 0 && tick > 0)
        {
            var e = new Dictionary<string, double>();
            double g3d = 0, gVid = 0, gCopy = 0;
            foreach (var (n, v) in Read(cGpu))
            {
                int at = n.IndexOf("luid", StringComparison.Ordinal); string key = at < 0 ? n : n.Substring(at);
                e.TryGetValue(key, out double s); e[key] = s + v;
                if (n.Contains("engtype_3D", StringComparison.OrdinalIgnoreCase)) g3d += v;
                else if (n.Contains("engtype_VideoDecode", StringComparison.OrdinalIgnoreCase)) gVid += v;
                else if (n.Contains("engtype_Copy", StringComparison.OrdinalIgnoreCase)) gCopy += v;
            }
            double top = 0; foreach (double v in e.Values) top = Math.Max(top, v);
            if (e.Count > 0)
            {
                d.Gpu = (float)Math.Min(1, top / 100);
                d.Gpu3d = (float)Math.Clamp(g3d / 100, 0, 1);
                d.GpuVideo = (float)Math.Clamp(gVid / 100, 0, 1);
                d.GpuCopy = (float)Math.Clamp(gCopy / 100, 0, 1);
            }
            double dedMax = 0; foreach (var (_, v) in Read(cMem)) dedMax = Math.Max(dedMax, v);
            d.VramGb = dedMax / 1073741824.0;
            double shrMax = 0; foreach (var (_, v) in Read(cSharedMem)) shrMax = Math.Max(shrMax, v);
            d.SharedGpuGb = shrMax / 1073741824.0;
            double db = -1; foreach (var (_, v) in Read(cDiskBusy)) db = Math.Max(db, v);
            if (db >= 0) d.DiskBusy = (float)Math.Clamp(db / 100.0, 0, 1);
            double dr = 0; foreach (var (_, v) in Read(cDiskRead)) dr += v;
            d.DiskReadMBs = (float)(dr / 1048576.0);
            double dw = 0; foreach (var (_, v) in Read(cDiskWrite)) dw += v;
            d.DiskWriteMBs = (float)(dw / 1048576.0);
            double t = 0; foreach (var (n, v) in Read(cHeat)) { heat0.TryAdd(n, v); if (heat0[n] != v) heatOk.Add(n); double c = v / 10 - 273.15; if (heatOk.Contains(n) && c > 15 && c < 116) t = Math.Max(t, c); }   // a zone that never changes is made up
            d.CpuT = (int)Math.Round(t); d.GpuT = GpuHeat();
        }
        if (d.PcDetailNeed && tick % 2 == 0)
        {
            long pDelta = procWall0 > 0 && curWall > procWall0 ? curWall - procWall0 : 0;
            procWall0 = curWall;
            ReadProcs(d, pDelta);
        }
        tick++;
    }
    int GpuHeat()   // a laptop card whose memory is empty sleeps: asking it would wake it up
    {
        var used = new HashSet<string>(); foreach (var (n, v) in Read(cMem)) if (v > 1e6) used.Add(n.ToLowerInvariant());
        ADAPT* a = stackalloc ADAPT[32]; var e = new ENUMA { N = 32, P = a }; if (D3DKMTEnumAdapters2(ref e) != 0) return 0; int best = 0; byte* p = stackalloc byte[64];
        for (int i = 0; i < e.N; i++)
        {
            if (used.Contains($"luid_0x{a[i].Hi:x8}_0x{a[i].Lo:x8}_phys_0")) { new Span<byte>(p, 64).Clear(); var q = new INFOA { H = a[i].H, Type = 62, P = p, Size = 64 }; if (D3DKMTQueryAdapterInfo(ref q) == 0) best = Math.Max(best, (int)(*(uint*)(p + 56) / 10)); }
            D3DKMTCloseAdapter(ref a[i].H);
        }
        return best is > 10 and < 120 ? best : 0;
    }

    /* ------------------------------------------------ the player (the same list as in the volume panel of Windows) ------------------------------------------------ */
    [DllImport("combase.dll")] static extern int RoGetActivationFactory(nint cls, Guid* iid, nint* o);
    [DllImport("combase.dll", CharSet = CharSet.Unicode)] static extern int WindowsCreateString(string s, int n, out nint h);
    [DllImport("combase.dll")] static extern int WindowsDeleteString(nint h);
    [DllImport("combase.dll")] static extern char* WindowsGetStringRawBuffer(nint h, uint* n);
    [DllImport("shcore.dll")] static extern int CreateStreamOverRandomAccessStream(nint s, Guid* iid, nint* o);
    nint man; readonly object gate = new();
    static nint Get(nint o, int slot) { nint r = 0; return ((delegate* unmanaged<nint, nint*, int>)Com.Fn(o, slot))(o, &r) >= 0 ? r : 0; }
    static string Str(nint o, int slot) { nint h = Get(o, slot); if (h == 0) return ""; uint n; char* p = WindowsGetStringRawBuffer(h, &n); string s = new(p, 0, (int)n); WindowsDeleteString(h); return s; }
    static nint Await(nint op, bool result = true)
    {
        if (op == 0) return 0; nint info = Com.Query(op, "00000036-0000-0000-c000-000000000046"), r = 0; int st = 0;
        for (int i = 0; info != 0 && i < 300; i++) { ((delegate* unmanaged<nint, int*, int>)Com.Fn(info, 7))(info, &st); if (st != 0) break; Thread.Sleep(5); }
        if (st == 1 && result) r = Get(op, 8); Com.Free(ref info); Com.Free(ref op); return r;
    }
    nint Session()
    {
        if (man == 0)
        {
            const string C = "Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager"; WindowsCreateString(C, C.Length, out nint h); Guid g = new("2050c4ee-11a0-57de-aed7-c97c70338245"); nint f; int hr = RoGetActivationFactory(h, &g, &f); WindowsDeleteString(h); if (hr < 0) return 0;
            man = Await(Get(f, 6)); Com.Free(ref f); if (man == 0) return 0;
        }
        return Get(man, 6);
    }
    public override void Media(Data d)
    {
        lock (gate)
        {
            nint s = Session(); if (s == 0) { d.Title = d.Artist = d.Source = ""; d.Playing = false; d.SetArt("", () => null); return; }
            d.Source = Str(s, 6);   // SourceAppUserModelId: "Spotify.exe", "chrome", "SpotifyAB.SpotifyMusic_...!Spotify"
            nint p = Await(Get(s, 7)), t = Get(s, 8), b = Get(s, 9);
            try
            {
                if (p != 0)
                {
                    string title = Str(p, 6), artist = Str(p, 9); if (artist == "") artist = Str(p, 8); d.Title = title; d.Artist = artist; nint q = p;
                    d.SetArt(title + "|" + artist, () => { for (int i = 0; i < 4; i++) { byte[] a = Cover(q); if (a != null) return a; Thread.Sleep(150); } return null; });
                }
                if (b != 0) { int st; ((delegate* unmanaged<nint, int*, int>)Com.Fn(b, 7))(b, &st); d.Playing = st == 4; }
                if (t != 0)
                {
                    long st, en, ps, up; ((delegate* unmanaged<nint, long*, int>)Com.Fn(t, 6))(t, &st); ((delegate* unmanaged<nint, long*, int>)Com.Fn(t, 7))(t, &en); ((delegate* unmanaged<nint, long*, int>)Com.Fn(t, 10))(t, &ps); ((delegate* unmanaged<nint, long*, int>)Com.Fn(t, 11))(t, &up);
                    double age = d.Playing && up > 0 ? (DateTime.UtcNow.ToFileTimeUtc() - up) / 1e7 : 0; if (age < 0 || age > 36000) age = 0; d.Len = (en - st) / 1e7; d.Pos = (ps - st) / 1e7 + age; d.PosAt = Environment.TickCount64;
                }
            }
            finally { Com.Free(ref p); Com.Free(ref t); Com.Free(ref b); Com.Free(ref s); }
        }
    }
    static byte[] Cover(nint props)
    {
        nint r = Get(props, 15), st = 0; if (r == 0) return null; nint ra = Await(Get(r, 6)); Com.Free(ref r); if (ra == 0) return null;
        try
        {
            Guid g = new("0000000c-0000-0000-c000-000000000046"); if (CreateStreamOverRandomAccessStream(ra, &g, &st) < 0) return null;
            var o = new System.IO.MemoryStream(); byte[] b = new byte[32768]; while (o.Length < 8000000) { uint n = 0; fixed (byte* p = b) if (((delegate* unmanaged<nint, byte*, uint, uint*, int>)Com.Fn(st, 3))(st, p, 32768, &n) < 0 || n == 0) break; o.Write(b, 0, (int)n); }
            return o.Length > 0 ? o.ToArray() : null;
        }
        finally { Com.Free(ref st); Com.Free(ref ra); }
    }
    public override void Cmd(string c) { Com.CoInitializeEx(0, 0); lock (gate) { nint s = Session(); if (s == 0) return; Await(Get(s, c == "next" ? 16 : c == "prev" ? 17 : 20), false); Com.Free(ref s); } }
    public override void Seek(double sec) { Com.CoInitializeEx(0, 0); lock (gate) { nint s = Session(), op = 0; if (s == 0) return; ((delegate* unmanaged<nint, long, nint*, int>)Com.Fn(s, 24))(s, (long)(sec * 1e7), &op); Await(op, false); Com.Free(ref s); } }

    /* ------------------------------------------------ batteries: the laptop and what Windows knows about Bluetooth devices ------------------------------------------------ */
    [StructLayout(LayoutKind.Sequential)] struct PKEY { public Guid F; public uint P; }
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_List_SizeW(out int n, string f, int fl);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_ListW(string f, char* b, int n, int fl);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out int i, string id, int fl);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_DevNode_PropertyW(int i, PKEY* k, int* t, byte* b, int* n, int fl);
    static readonly PKEY Level = new() { F = new("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), P = 2 }, Linked = new() { F = new("83DA6326-97A6-4088-9453-A1923F573B29"), P = 15 }, Friendly = new() { F = new("A45C254E-DF1C-4EFD-8020-67D146A850E0"), P = 14 }, Desc = new() { F = new("A45C254E-DF1C-4EFD-8020-67D146A850E0"), P = 2 };
    static readonly Regex Addr = new("(?<![0-9A-F])([0-9A-F]{12})(?![0-9A-F])", RegexOptions.IgnoreCase), Tail = new(@"\s+(Hands-?Free( AG| HF| Audio)?|Avrcp Transport|A2DP( SNK| SRC)?|Stereo|Headset( Gateway)?|LE)$", RegexOptions.IgnoreCase);
    static string[] Ids(string e) { if (CM_Get_Device_ID_List_SizeW(out int n, e, 0x101) != 0 || n < 2 || n > 2000000) return Array.Empty<string>(); char[] b = new char[n]; fixed (char* p = b) if (CM_Get_Device_ID_ListW(e, p, n, 0x101) != 0) return Array.Empty<string>(); return new string(b).Split('\0', StringSplitOptions.RemoveEmptyEntries); }
    static byte[] Prop(int inst, PKEY k, int type) { int t, n = 1024; byte* b = stackalloc byte[1024]; return CM_Get_DevNode_PropertyW(inst, &k, &t, b, &n, 0) == 0 && t == type ? new Span<byte>(b, n).ToArray() : null; }
    static string Name(int inst) { byte[] b = Prop(inst, Friendly, 0x12) ?? Prop(inst, Desc, 0x12); string s = b == null ? "" : Encoding.Unicode.GetString(b).TrimEnd('\0').Trim(); for (int i = 0; i < 3; i++) { string t = Tail.Replace(s, ""); if (t == s || t == "") break; s = t; } return s; }
    public override List<Dev> Batteries()
    {
        var l = new List<Dev>(); if (GetSystemPowerStatus(out POWER w) && (w.Flag & 128) == 0 && w.Pct <= 100) l.Add(new Dev { N = Environment.MachineName, Icon = Ico.Laptop, P = w.Pct, Ch = w.Ac == 1 });
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string e in new[] { "BTHENUM", "BTHLE" }) foreach (string id in Ids(e)) { int at = id.IndexOf("\\DEV_", StringComparison.OrdinalIgnoreCase); if (at < 0 || CM_Locate_DevNodeW(out int i, id, 0) != 0) continue; Match m = Addr.Match(id, at + 5); if (m.Success) names[m.Value] = Name(i); }
        foreach (string e in new[] { "BTHENUM", "BTHLEDEVICE", "BTHLE", "HID" }) foreach (string id in Ids(e))
        {
            if (e == "HID" && !id.StartsWith("HID\\{0000", StringComparison.OrdinalIgnoreCase) || CM_Locate_DevNodeW(out int i, id, 0) != 0) continue;
            byte[] b = Prop(i, Level, 3); if (b == null || b.Length < 1 || b[0] > 100) continue; byte[] c = Prop(i, Linked, 0x11); if (c != null && c.Length > 0 && c[0] == 0) continue;   // paired, but not connected: an old level
            string n = null; foreach (Match m in Addr.Matches(id)) if (names.TryGetValue(m.Value, out n)) break; n ??= Name(i);
            if (n == "" || n.StartsWith("Bluetooth") || n.StartsWith("Generic") || n.StartsWith("Microsoft") || l.Exists(x => string.Equals(x.N, n, StringComparison.OrdinalIgnoreCase))) continue; l.Add(new Dev { N = n, P = b[0], Icon = Ico.Of(n) });
        }
        return l;
    }

    /* ------------------------------------------------ what the speakers play (never the microphone) ------------------------------------------------ */
    protected override void Listen(Spectrum s)
    {
        Com.CoInitializeEx(0, 0); nint en = Com.New("BCDE0395-E52F-467C-8E3D-C4579291692E", "A95664D2-9614-4F35-A746-DE8DB63617E6"), dev = 0, ac = 0, cc = 0, fmt = 0; if (en == 0) return; bool on = false;
        string Id(nint x) { char* p = null; ((delegate* unmanaged<nint, char**, int>)Com.Fn(x, 5))(x, &p); string r = p == null ? "" : new string(p); Marshal.FreeCoTaskMem((nint)p); return r; }
        nint Def() { nint x = 0; ((delegate* unmanaged<nint, int, int, nint*, int>)Com.Fn(en, 4))(en, 0, 1, &x); return x; }
        try
        {
            dev = Def(); if (dev == 0) return; string id = Id(dev); Guid g = new("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"); Com.Ok(((delegate* unmanaged<nint, Guid*, int, nint, nint*, int>)Com.Fn(dev, 3))(dev, &g, 23, 0, &ac), "audio"); Com.Ok(((delegate* unmanaged<nint, nint*, int>)Com.Fn(ac, 8))(ac, &fmt), "format");
            byte* f = (byte*)fmt; int tag = *(ushort*)f, ch = *(ushort*)(f + 2), rate = *(int*)(f + 4), align = *(ushort*)(f + 12), bits = *(ushort*)(f + 14); if (tag == 0xFFFE) tag = *(int*)(f + 24); if (!(tag == 3 && bits == 32 || tag == 1 && bits is 16 or 24 or 32)) return;
            Com.Ok(((delegate* unmanaged<nint, int, int, long, long, nint, nint, int>)Com.Fn(ac, 3))(ac, 0, 0x20000, 10000000, 0, fmt, 0), "loopback"); g = new("C8ADBD64-E71E-48a0-A4DE-185C395CD317"); Com.Ok(((delegate* unmanaged<nint, Guid*, nint*, int>)Com.Fn(ac, 14))(ac, &g, &cc), "capture");
            Com.Ok(((delegate* unmanaged<nint, int>)Com.Fn(ac, 10))(ac), "start"); on = true; s.Rate = rate; long check = Environment.TickCount64, data = check;
            while (!s.Stop)
            {
                Thread.Sleep(12); uint n;
                while (((delegate* unmanaged<nint, uint*, int>)Com.Fn(cc, 5))(cc, &n) is int hr && hr == 0 && n > 0)
                {
                    byte* p; uint fr, fl; if (((delegate* unmanaged<nint, byte**, uint*, uint*, ulong*, ulong*, int>)Com.Fn(cc, 3))(cc, &p, &fr, &fl, null, null) != 0) return;
                    for (uint i = 0; i < fr; i++) { float v = 0; if ((fl & 2) == 0) { byte* q = p + i * align; for (int c = 0; c < ch; c++, q += bits / 8) v += bits == 16 ? *(short*)q / 32768f : bits == 24 ? (q[0] << 8 | q[1] << 16 | q[2] << 24) / 2147483648f : tag == 3 ? *(float*)q : *(int*)q / 2147483648f; } s.Push(v / ch); }
                    ((delegate* unmanaged<nint, uint, int>)Com.Fn(cc, 4))(cc, fr); data = Environment.TickCount64;
                }
                long now = Environment.TickCount64; if (now - data > 150) { data = now; for (int i = 0; i < rate / 60; i++) s.Push(0); }
                if (now - check > 3000) { check = now; nint d2 = Def(); if (d2 == 0) return; bool same = Id(d2) == id; Com.Free(ref d2); if (!same) return; }   // another output was chosen
            }
        }
        finally { if (on) ((delegate* unmanaged<nint, int>)Com.Fn(ac, 11))(ac); Com.Free(ref cc); Com.Free(ref ac); Com.Free(ref dev); Com.Free(ref en); Marshal.FreeCoTaskMem(fmt); }
    }
}
