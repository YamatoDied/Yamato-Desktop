#nullable enable
using System;
using System.Collections.Generic;
using System.IO;

namespace Yamato;

/// <summary>how often and how lately each program was started from the dock, the list or the search: the list of programs puts what you really use first.
/// File apps-use.txt (SHA-256 path digest, count, last start in unix seconds), only on this PC.</summary>
static class AppUse
{
    static readonly Dictionary<string, (int n, long last)> d = new(StringComparer.OrdinalIgnoreCase); static string file = ""; public static int Ver; public static bool Any => d.Count > 0;
    static string Key(string path) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes(path.ToUpperInvariant())));
    static long Cutoff => DateTimeOffset.UtcNow.AddDays(-30).ToUnixTimeSeconds();
    public static bool Clear()
    {
        lock (d) d.Clear(); Ver++;
        try { if (file != "") { File.Delete(file); File.Delete(file + ".tmp"); } return true; }
        catch (Exception err) { Log.Once("appuse: clear", err); return false; }
    }
    public static void Load(string dir)
    {
        d.Clear();
        file = Path.Combine(dir, "apps-use.txt");
        if (!File.Exists(file)) return;
        try
        {
            long cutoff = Cutoff;
            foreach (string line in File.ReadAllLines(file))
            {
                string[] p = line.Split('\t');
                if (p.Length != 3 || !int.TryParse(p[1], out int n) || !long.TryParse(p[2], out long t) || t < cutoff) continue;
                string key = p[0].Length == 64 && Array.TrueForAll(p[0].ToCharArray(), Uri.IsHexDigit) ? p[0] : Key(p[0]);
                d[key] = (n, t);
            }
            Save();
        }
        catch (Exception err) { Log.Once("appuse: load", err); }
    }
    public static void Bump(string path)
    {
        if (string.IsNullOrEmpty(path)) return;
        string clean = Key(path);
        lock (d) { d.TryGetValue(clean, out var v); d[clean] = (v.n + 1, DateTimeOffset.UtcNow.ToUnixTimeSeconds()); } Ver++;
        Save();
    }
    static void Save()
    {
        long cutoff = Cutoff;
        lock (d) foreach (string key in new List<string>(d.Keys)) if (d[key].last < cutoff) d.Remove(key);
        try
        {
            if (file != "")
            {
                var l = new List<string>(d.Count);
                foreach (var kv in d) l.Add(kv.Key + "\t" + kv.Value.n + "\t" + kv.Value.last);
                File.WriteAllLines(file + ".tmp", l);
                File.Move(file + ".tmp", file, true);
            }
        }
        catch (Exception err) { Log.Once("appuse: save", err); }
    }
    /// <summary>0 = never started; more = more often, and a start last week counts more than one last year</summary>
    public static float Score(string path)
    {
        if (string.IsNullOrEmpty(path)) return 0; string key = Key(path); (int n, long last) v; lock (d) if (!d.TryGetValue(key, out v) || v.last < Cutoff) return 0;
        float days = (float)((DateTimeOffset.UtcNow.ToUnixTimeSeconds() - v.last) / 86400.0); return v.n * MathF.Exp(-Math.Max(0, days) / 21f) + .01f;
    }
}
