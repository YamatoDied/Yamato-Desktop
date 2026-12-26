#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Yamato;

/// <summary>Privacy-safe crash and system diagnostic snapshot (excludes notes, tasks, cities, file paths, and app history).</summary>
static class Diagnostics
{
    static readonly Regex WinUserPath = new(@"(?i)\b([A-Z]:\\Users\\)[^\\/\r\n""']+", RegexOptions.Compiled);
    static readonly Regex UnixHomePath = new(@"(/home/)[^/\r\n""']+", RegexOptions.Compiled);

    /// <summary>Redacts local usernames, machine names, and user profile paths from text.</summary>
    public static string Scrub(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        string s = text;
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrEmpty(local)) s = s.Replace(local, "%LOCALAPPDATA%", StringComparison.OrdinalIgnoreCase);
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(profile)) s = s.Replace(profile, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
        s = WinUserPath.Replace(s, "$1<USER>");
        s = UnixHomePath.Replace(s, "$1<USER>");
        string user = Environment.UserName;
        if (!string.IsNullOrEmpty(user) && user.Length >= 2 && !string.Equals(user, "Yamato", StringComparison.OrdinalIgnoreCase))
            s = Regex.Replace(s, $@"(?<![A-Za-z0-9_]){Regex.Escape(user)}(?![A-Za-z0-9_])", "<USER>", RegexOptions.IgnoreCase);
        string machine = Environment.MachineName;
        if (!string.IsNullOrEmpty(machine) && machine.Length >= 2 && !string.Equals(machine, "Yamato", StringComparison.OrdinalIgnoreCase))
            s = Regex.Replace(s, $@"(?<![A-Za-z0-9_]){Regex.Escape(machine)}(?![A-Za-z0-9_])", "<HOST>", RegexOptions.IgnoreCase);
        return s;
    }

    /// <summary>Builds a plain-text technical snapshot without personal user data.</summary>
    public static string BuildSnapshot(App? app, Exception? crash = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Yamato Desktop {AppInfo.Full} — Privacy-Safe Diagnostic Report");
        sb.AppendLine($"UTC: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z");
        sb.AppendLine($"OS: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})");
        sb.AppendLine($"Runtime: {RuntimeInformation.FrameworkDescription}");
        if (OperatingSystem.IsWindows()) sb.AppendLine($"WindowsBuild: {W32.Build}");

        if (app != null)
        {
            Config c = app.C;
            sb.AppendLine();
            sb.AppendLine("[Runtime]");
            sb.AppendLine($"SafeMode: {app.SafeMode} (AutoSafe: {app.AutoSafe})");
            sb.AppendLine($"Battery: {app.Battery}, GameInFront: {app.Game}, Paused: {app.P.Paused}");
            sb.AppendLine($"UptimeSec: {app.Now:0.0}");
            try
            {
                using var proc = Process.GetCurrentProcess();
                sb.AppendLine($"MemoryMB: private={proc.PrivateMemorySize64 >> 20}, workingSet={proc.WorkingSet64 >> 20}, threads={proc.Threads.Count}");
            }
            catch (Exception err) { Log.Once("diag: process memory", err); }

            sb.AppendLine();
            sb.AppendLine("[ConfigFlags]");
            sb.AppendLine($"Style: {c.Style}, Skin: {c.Skin}, Scene: {(Array.Exists(Scenes.All, d => d.Key == c.Scene) ? c.Scene : "<custom>")}, Fps: {c.Fps}, LiteGlass: {c.LiteGlass}, ReducedMotion: {c.ReducedMotion}, Eco: {c.Eco}");
            sb.AppendLine($"Shell: WinKeyOptIn={c.WinKeyOptIn}, AltSpaceOptIn={c.AltSpaceOptIn}, CornerTrigger={c.CornerTrigger}, PaletteConfigured={c.PaletteHotkey.Length > 0}");
            sb.AppendLine($"Privacy: IpGeoConsent={c.IpGeoConsent}, Onboarded={c.Onboarded}");
            var wkeys = new List<string>(c.Places.Count);
            foreach (Place pl in c.Places) wkeys.Add(pl.Key == "stack" || Widget.Get(pl.Key) != null ? pl.Key : "<other>");
            sb.AppendLine($"Widgets ({wkeys.Count}): {string.Join(", ", wkeys)}");

            sb.AppendLine();
            sb.AppendLine($"[Monitors ({app.Views.Count})]");
            for (int i = 0; i < app.Views.Count; i++)
            {
                View v = app.Views[i];
                sb.AppendLine($"#{i}: {v.W}x{v.H}@{v.Hz}Hz scale={v.Scale:0.00} main={v.Main} covered={v.Covered} Q={v.Q:0.00} gpu={v.GpuMs:0.00}ms frames={v.Frames}");
            }
        }

        if (crash != null)
        {
            sb.AppendLine();
            sb.AppendLine("[Crash]");
            // Messages and source paths may include user content. Only include method identities and error codes.
            int depth = 0;
            for (Exception? e = crash; e != null && depth++ < 5; e = e.InnerException)
            {
                sb.AppendLine($"{e.GetType().FullName} 0x{e.HResult:X8}");
                foreach (var frame in new StackTrace(e, false).GetFrames())
                {
                    var method = FrameName(frame);
                    if (method != "") sb.AppendLine(method);
                }
            }
        }
        return sb.ToString();
    }

    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Best effort method names. Missing metadata is acceptable.")]
    static string FrameName(StackFrame frame)
    {
        var m = frame.GetMethod();
        return m?.DeclaringType?.Namespace == "Yamato" ? $"{m.DeclaringType.Name}.{m.Name}" : "";
    }

    /// <summary>Writes a scrubbed report and retains at most 5 rotated files per prefix.</summary>
    public static string WriteReport(string dir, string prefix, App? app, Exception? crash = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dir)) dir = Path.GetTempPath();
            Directory.CreateDirectory(dir);
            string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
            string path = Path.Combine(dir, $"{prefix}-{stamp}.txt");
            int seq = 0;
            while (File.Exists(path) && seq < 100) path = Path.Combine(dir, $"{prefix}-{stamp}-{++seq}.txt");
            string content = BuildSnapshot(app, crash);
            File.WriteAllText(path, content, Encoding.UTF8);
            if (prefix == "crash") File.WriteAllText(Path.Combine(dir, "crash-latest.txt"), content, Encoding.UTF8);

            var files = new List<string>(Directory.GetFiles(dir, prefix + "-*.txt"));
            files.RemoveAll(f => Path.GetFileName(f).Equals(prefix + "-latest.txt", StringComparison.OrdinalIgnoreCase));
            files.Sort(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Count - 5; i++)
            {
                try { File.Delete(files[i]); } catch (Exception) { }
            }
            return path;
        }
        catch (Exception) { return ""; }
    }
}
