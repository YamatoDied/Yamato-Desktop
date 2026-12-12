#nullable enable
using System;
using System.Collections.Generic;
using System.IO;

namespace Yamato;

/// <summary>how often and how lately each program was started from the dock, the list or the search: the list of programs puts what you really use first.
/// File apps-use.txt (path, count, last start in unix seconds), only on this PC.</summary>
static class AppUse
{
    static readonly Dictionary<string, (int n, long last)> d = new(StringComparer.OrdinalIgnoreCase); static string file = ""; public static int Ver;
    public static void Load(string dir)
    {
        d.Clear();
        file = Path.Combine(dir, "apps-use.txt");
        try { if (File.Exists(file)) foreach (string l in File.ReadAllLines(file)) { string[] p = l.Split('\t'); if (p.Length == 3 && int.TryParse(p[1], out int n) && long.TryParse(p[2], out long t)) d[p[0]] = (n, t); } } catch (Exception err) { Log.Once("appuse: load", err); }
    }
    public static void Bump(string path)
    {
        if (string.IsNullOrEmpty(path)) return;
        string clean = path.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
        d.TryGetValue(clean, out var v); d[clean] = (v.n + 1, DateTimeOffset.UtcNow.ToUnixTimeSeconds()); Ver++;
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
        if (string.IsNullOrEmpty(path) || !d.TryGetValue(path, out var v)) return 0;
        float days = (float)((DateTimeOffset.UtcNow.ToUnixTimeSeconds() - v.last) / 86400.0); return v.n * MathF.Exp(-Math.Max(0, days) / 21f) + .01f;
    }
}
