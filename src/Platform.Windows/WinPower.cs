using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using System.Threading;
using Microsoft.Win32;

namespace Yamato;

[SupportedOSPlatform("windows")]
sealed class WinPower : IPowerDevice
{
    readonly bool usingDiscrete;
    public WinPower(string renderer = "")
    {
        usingDiscrete = renderer.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase)
            || renderer.Contains("Radeon RX", StringComparison.OrdinalIgnoreCase)
            || renderer.Contains("Arc(TM) A", StringComparison.OrdinalIgnoreCase);
    }

    [DllImport("powrprof.dll")] static extern uint PowerGetUserConfiguredACPowerMode(out Guid mode);
    [DllImport("powrprof.dll")] static extern uint PowerGetUserConfiguredDCPowerMode(out Guid mode);
    [DllImport("powrprof.dll")] static extern uint PowerSetUserConfiguredACPowerMode(in Guid mode);
    [DllImport("powrprof.dll")] static extern uint PowerSetUserConfiguredDCPowerMode(in Guid mode);

    public StepStatus Read(PowerStep step, out string value)
    {
        value = "";
        try
        {
            if (step == PowerStep.Refresh) return DisplayRate(null, out value);
            if (step == PowerStep.Games) return Rtss(null, out value);
            if (step is PowerStep.Gpu or PowerStep.Silent) return GHelper(step, out value);
            Guid mode;
            uint result = step == PowerStep.AC ? PowerGetUserConfiguredACPowerMode(out mode) : PowerGetUserConfiguredDCPowerMode(out mode);
            if (result != 0) return StepStatus.Unavailable;
            value = mode.ToString();
            return LaptopSaver.Valid(step, value) ? StepStatus.Done : StepStatus.Unavailable;
        }
        catch (EntryPointNotFoundException) { return StepStatus.Unavailable; }
        catch (Exception ex) { Log.Once("power detect", ex); return StepStatus.Unavailable; }
    }

    public StepStatus Write(PowerStep step, string value)
    {
        if (!LaptopSaver.Valid(step, value)) return StepStatus.Blocked;
        if (step == PowerStep.Refresh) return DisplayRate(uint.Parse(value), out _);
        if (step == PowerStep.Games) return Rtss(int.Parse(value), out _);
        if (step is PowerStep.Gpu or PowerStep.Silent)
        {
            var status = GHelper(step, out string existing);
            if (status != StepStatus.Done || existing == value) return status;
            if (step == PowerStep.Gpu && value == "0")
            {
                var safety = GpuSafety();
                if (safety != StepStatus.Done) return safety;
            }
            int fn = step == PowerStep.Gpu ? value == "0" ? 14 : 15 :
                value switch { "0" => 17, "1" => 18, "2" => 16, "3" => 19, "4" => 20, _ => 0 };
            if (fn == 0 || !RequestMode(fn)) return StepStatus.Hotkeys;
            // G-Helper debounces its settings file. A delivered shortcut alone is not a confirmed switch.
            for (int i = 0; i < 24; i++)
            {
                Thread.Sleep(250);
                if (Read(step, out string actual) == StepStatus.Done && actual == value) return StepStatus.Done;
            }
            return StepStatus.Unknown;
        }
        Guid target = Guid.Parse(value);
        uint rc = step == PowerStep.AC ? PowerSetUserConfiguredACPowerMode(in target) : PowerSetUserConfiguredDCPowerMode(in target);
        return rc == 0 ? StepStatus.Done : StepStatus.Failed;
    }

    static bool Running(string name, string product = null)
    {
        Process[] procs = Process.GetProcessesByName(name);
        try
        {
            foreach (var process in procs)
            {
                if (product == null) return true;
                using var current = Process.GetCurrentProcess();
                if (process.SessionId != current.SessionId) continue;
                if (string.Equals(process.MainModule?.FileVersionInfo.ProductName, product, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
        finally { foreach (var proc in procs) proc.Dispose(); }
    }

    static StepStatus GHelper(PowerStep step, out string value)
    {
        value = "";
        const string bios = @"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS";
        if (Registry.GetValue(bios, "SystemManufacturer", "") is not string vendor ||
            !vendor.Contains("ASUS", StringComparison.OrdinalIgnoreCase)) return StepStatus.Unavailable;
        if (!Running("GHelper", "GHelper")) return StepStatus.GHelper;
        string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GHelper", "config.json");
        if (!File.Exists(file)) return StepStatus.GHelper;
        var config = JsonNode.Parse(File.ReadAllText(file)) as JsonObject;
        if (config == null) return StepStatus.GHelper;
        int Get(string key, int fallback = 0) => config[key] == null ? fallback : (int)config[key];
        // Support only the documented defaults. Never guess a remapped key or edit third-party config.
        if (Get("skip_hotkeys") != 0 || config["modifier_keybind_alt"] != null) return StepStatus.Hotkeys;
        int[] keys = { 17, 18, 16, 19, 20 };
        for (int i = 0; i < keys.Length; i++)
            if (Get("keybind_profile_" + i, 0x6F + keys[i]) != 0x6F + keys[i]) return StepStatus.Hotkeys;
        bool gpu = step == PowerStep.Gpu;
        if (gpu && (Get("gpu_auto") != 0 || Get("kill_gpu_apps") != 0)) return StepStatus.Unsafe;
        value = Get(gpu ? "gpu_mode" : "performance_mode", -1).ToString();
        return LaptopSaver.Valid(step, value) ? StepStatus.Done : StepStatus.Unavailable;
    }

    // Query every active path, including clones. A single logical display can still be an HDMI monitor.
    [StructLayout(LayoutKind.Explicit, Size = 72)]
    struct DisplayPath
    {
        [FieldOffset(0)] public long Adapter;
        [FieldOffset(8)] public uint Source;
        [FieldOffset(36)] public uint Technology;
        public readonly bool Internal => Technology is 0x80000000 or 6 or 11 or 13;
    }
    [StructLayout(LayoutKind.Explicit, Size = 64)]
    struct DisplayMode { [FieldOffset(0)] public uint Type; }
    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags, ref uint count,
        [Out] DisplayPath[] paths, ref uint modeCount, [Out] DisplayMode[] modes, nint topology);
    static DisplayPath[] ActivePaths()
    {
        const uint active = 2;
        if (GetDisplayConfigBufferSizes(active, out uint paths, out uint modes) != 0 || paths is 0 or > 256 || modes is 0 or > 512) return [];
        var path = new DisplayPath[paths];
        if (QueryDisplayConfig(active, ref paths, path, ref modes, new DisplayMode[modes], 0) != 0) return [];
        Array.Resize(ref path, (int)paths);
        return path;
    }

    // DISPLAYCONFIG_SOURCE_DEVICE_NAME has a 20-byte header, then 32 WCHARs.
    [StructLayout(LayoutKind.Sequential, Pack = 4, CharSet = CharSet.Unicode)]
    unsafe struct SourceName
    {
        public uint Type, Size;
        public long Adapter;
        public uint Source;
        public fixed char Device[32];
    }
    [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(ref SourceName name);
    [DllImport("user32.dll", ExactSpelling = true)]
    static extern unsafe int ChangeDisplaySettingsExW(char* name, ref W32.DEVMODE mode, nint window, uint flags, nint param);

    // Only one identifiable laptop panel, never an external display or a cloned source.
    // With no target this is a read-only probe. Restore re-enumerates the current resolution.
    static unsafe StepStatus DisplayRate(uint? target, out string value, bool check = false)
    {
        value = "";
        var paths = ActivePaths();
        int index = Array.FindIndex(paths, p => p.Internal);
        if (index < 0) return StepStatus.Unavailable;
        var panel = paths[index];
        for (int i = 0; i < paths.Length; i++)
            if (i != index && (paths[i].Internal || paths[i].Adapter == panel.Adapter && paths[i].Source == panel.Source))
                return StepStatus.Display;
        var name = new SourceName { Type = 1, Size = (uint)sizeof(SourceName), Adapter = panel.Adapter, Source = panel.Source };
        if (DisplayConfigGetDeviceInfo(ref name) != 0 || name.Device[0] == 0) return StepStatus.Unavailable;
        var current = new W32.DEVMODE { Size = (ushort)sizeof(W32.DEVMODE) };
        if (!W32.EnumDisplaySettingsW(name.Device, -1, ref current) || current.Hz is < 2 or > 1000) return StepStatus.Unavailable;
        value = current.Hz.ToString();
        if (target == null && !check) return StepStatus.Done;
        uint hz = target ?? 60;
        if (current.Hz == hz) return StepStatus.Done;
        if (hz == 60 && current.Hz < 60) return StepStatus.Already;
        if (hz != 60 && current.Hz != 60) return StepStatus.Changed;
        for (int i = 0; ; i++)
        {
            var mode = new W32.DEVMODE { Size = (ushort)sizeof(W32.DEVMODE) };
            if (!W32.EnumDisplaySettingsW(name.Device, i, ref mode)) return StepStatus.Unavailable;
            if (mode.Hz != hz || mode.W != current.W || mode.H != current.H || mode.Bpp != current.Bpp
                || (mode.Flags & 2) != (current.Flags & 2)) continue;
            // DM_DISPLAYFREQUENCY only. Test before applying and leave the user's registry defaults intact.
            current.Fields = 0x400000;
            current.Hz = hz;
            if (ChangeDisplaySettingsExW(name.Device, ref current, 0, 2 /* CDS_TEST */, 0) != 0) return StepStatus.Unavailable;
            if (check) return StepStatus.Done;
            return ChangeDisplaySettingsExW(name.Device, ref current, 0, 0, 0) == 0 ? StepStatus.Done : StepStatus.Failed;
        }
    }

    StepStatus GpuSafety()
    {
        var path = ActivePaths();
        if (path.Length != 1 || !path[0].Internal) return StepStatus.Display;
        if (usingDiscrete) return StepStatus.Renderer;
        // G-Helper may close these applications during Eco. Refuse the operation while any are running.
        return Running("EADesktop") || Running("EpicGamesLauncher") || Running("ASUSSmartDisplayControl")
            ? StepStatus.Unsafe : StepStatus.Done;
    }

    // 64-bit Windows INPUT / KEYBDINPUT. Only the documented direct G-Helper shortcuts are sent.
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    struct KeyInput
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public ushort Key;
        [FieldOffset(12)] public uint Flags;
    }
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern uint SendInput(uint count, KeyInput[] inputs, int size);
    static bool RequestMode(int fn)
    {
        if (IntPtr.Size != 8 || fn is < 14 or > 20) return false;
        foreach (int key in new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C, 0x6F + fn })
            if (GetAsyncKeyState(key) < 0) return false;
        int[] keys = { 0x11, 0x10, 0x12, 0x6F + fn };
        var input = new KeyInput[8];
        for (int i = 0; i < keys.Length; i++)
        {
            input[i] = new KeyInput { Type = 1, Key = (ushort)keys[i] };
            input[7 - i] = new KeyInput { Type = 1, Key = (ushort)keys[i], Flags = 2 };
        }
        uint sent = SendInput(8, input, 40);
        if (sent > 0 && sent < 8)
        {
            int held = Math.Min((int)sent, 8 - (int)sent);
            SendInput((uint)held, input[(8 - held)..], 40);
        }
        return sent == 8;
    }

    // Public profile API from the installed RTSS SDK. Only its global FramerateLimit is ever written.
    // Never load a DLL from the working directory, user config, a process path or the search path.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Profile([MarshalAs(UnmanagedType.LPStr)] string name);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Property([MarshalAs(UnmanagedType.LPStr)] string name, ref int value, uint size);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Update();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern nint LoadLibraryExW(string path, nint file, uint flags);
    static StepStatus Rtss(int? requested, out string value)
    {
        value = "";
        string root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        if (string.IsNullOrEmpty(root) || !Environment.Is64BitProcess || !Running("RTSS")) return StepStatus.Rtss;
        string path = Path.Combine(root, "RivaTuner Statistics Server", "RTSSHooks64.dll");
        if (!File.Exists(path)) return StepStatus.Rtss;
        nint dll = LoadLibraryExW(path, 0, 0x100 | 0x800);
        if (dll == 0) return StepStatus.Rtss;
        try
        {
            var load = Marshal.GetDelegateForFunctionPointer<Profile>(NativeLibrary.GetExport(dll, "LoadProfile"));
            var get = Marshal.GetDelegateForFunctionPointer<Property>(NativeLibrary.GetExport(dll, "GetProfileProperty"));
            load("");
            int limit = 0;
            if (get("FramerateLimit", ref limit, 4) == 0 || limit is < 0 or > 1000) return StepStatus.Unavailable;
            value = limit.ToString();
            if (requested == null) return StepStatus.Done;
            var set = Marshal.GetDelegateForFunctionPointer<Property>(NativeLibrary.GetExport(dll, "SetProfileProperty"));
            var save = Marshal.GetDelegateForFunctionPointer<Profile>(NativeLibrary.GetExport(dll, "SaveProfile"));
            var update = Marshal.GetDelegateForFunctionPointer<Update>(NativeLibrary.GetExport(dll, "UpdateProfiles"));
            limit = requested.Value;
            if (set("FramerateLimit", ref limit, 4) == 0) return StepStatus.Failed;
            save(""); update();
            return StepStatus.Done;
        }
        finally { NativeLibrary.Free(dll); }
    }

    public StepStatus Check(PowerStep step)
    {
        if (step == PowerStep.Refresh)
        {
            try { return DisplayRate(null, out _, check: true); }
            catch (Exception ex) { Log.Once("display probe", ex); return StepStatus.Unavailable; }
        }
        var result = Read(step, out _);
        if (step == PowerStep.Gpu && result == StepStatus.Done) return GpuSafety();
        return result;
    }

    internal static int Probe()
    {
        var device = new WinPower();
        foreach (var step in Enum.GetValues<PowerStep>())
        {
            var result = device.Check(step);
            string detail = step == PowerStep.Refresh && device.Read(step, out string hz) == StepStatus.Done
                ? $" (internal panel, current {hz} Hz, target 60 Hz)" : "";
            Console.WriteLine($"{step}: {(result == StepStatus.Done ? StepStatus.Available : result)}{detail}");
        }
        return 0;
    }
}
