#nullable enable
using System;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Yamato;

/// <summary>Updates from the project's GitHub Releases. The question whether there is a new version is asked by the user (Settings → System, --update-check)
/// or by the program itself (Desk.WatchNews, a switch in the same place); it carries nothing but the program's User-Agent. Only a click downloads. The installer is downloaded next to SHA256SUMS.txt of the
/// same release and is used only if its SHA-256 matches. The check protects against a broken or swapped download, not against a compromised
/// release: that needs a signed installer (docs/RELEASE_CHECKLIST.md).</summary>
static class Updates
{
    public const string Repo = "YamatoDied/Yamato-Desktop";
    public const string Page = "https://github.com/" + Repo + "/releases";
    const long MaxSetup = 200L << 20, MaxSums = 64 << 10;

    public sealed class Release
    {
        public string Tag = "", Page = Updates.Page;
        public Version Ver = new(0, 0, 0);
        public string? SetupName, SetupUrl, SumsUrl;
    }

    /// <summary>"v2.1.0" / "2.1" / "v2.2.0-rc1" → 2.1.0 / 2.1.0 / 2.2.0 (a suffix is cut off); null if it is not a version</summary>
    public static Version? ParseTag(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        string s = tag.Trim().TrimStart('v', 'V'); int cut = s.IndexOfAny(new[] { '-', '+', ' ' }); if (cut >= 0) s = s[..cut];
        if (!Version.TryParse(s, out Version? v)) return null;
        return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
    }

    /// <summary>The program's own version (major.minor.patch)</summary>
    public static Version Local => ParseTag(AppInfo.Full) ?? new Version(0, 0, 0);

    /// <summary>The answer of api.github.com/repos/…/releases/latest → the release, with its Windows installer and its SHA256SUMS.txt if present.
    /// Drafts and pre-releases are skipped (the latest endpoint does not return them, the check is for safety).</summary>
    public static Release? Parse(string json)
    {
        try
        {
            using var d = JsonDocument.Parse(json); JsonElement r = d.RootElement;
            if (r.ValueKind != JsonValueKind.Object) return null;
            if (Bool(r, "draft") || Bool(r, "prerelease")) return null;
            string tag = Str(r, "tag_name"); Version? v = ParseTag(tag); if (v == null) return null;
            var rel = new Release { Tag = tag, Ver = v };
            string page = Str(r, "html_url"); if (page.StartsWith("https://github.com/" + Repo + "/", StringComparison.OrdinalIgnoreCase)) rel.Page = page;
            if (r.TryGetProperty("assets", out JsonElement a) && a.ValueKind == JsonValueKind.Array)
                foreach (JsonElement x in a.EnumerateArray())
                {
                    string n = Str(x, "name"), u = Str(x, "browser_download_url");
                    if (!u.StartsWith("https://github.com/" + Repo + "/releases/download/", StringComparison.OrdinalIgnoreCase)) continue;   // only files of this project's releases
                    if (n.StartsWith("YamatoDesktop-", StringComparison.OrdinalIgnoreCase) && n.EndsWith("-Setup.exe", StringComparison.OrdinalIgnoreCase)) { rel.SetupName = n; rel.SetupUrl = u; }
                    else if (n.Equals("SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase)) rel.SumsUrl = u;
                }
            return rel;
        }
        catch (JsonException) { return null; }
        static string Str(JsonElement e, string k) => e.TryGetProperty(k, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
        static bool Bool(JsonElement e, string k) => e.TryGetProperty(k, out JsonElement v) && v.ValueKind == JsonValueKind.True;
    }

    /// <summary>The hash of one file from a "hash  name" list (the sha256sum format; "*name" binary mode too); null if it is not listed</summary>
    public static string? HashFor(string sums, string name)
    {
        foreach (string raw in sums.Split('\n'))
        {
            string l = raw.Trim(); int sp = l.IndexOf(' '); if (sp != 64) continue;
            string h = l[..64], n = l[64..].Trim().TrimStart('*');
            if (n.Equals(name, StringComparison.OrdinalIgnoreCase) && IsHex(h)) return h.ToLowerInvariant();
        }
        return null;
        static bool IsHex(string s) { foreach (char ch in s) if (!Uri.IsHexDigit(ch)) return false; return true; }
    }

    public static string Sha256(string file) { using var f = File.OpenRead(file); return Convert.ToHexString(SHA256.HashData(f)).ToLowerInvariant(); }

    static readonly Lazy<HttpClient> http = new(() =>
    {
        var h = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd("YamatoDesktop/" + AppInfo.Short);
        h.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return h;
    });

    /// <summary>The latest release (network). null and the reason in error if it could not be read.</summary>
    public static Release? Latest(out string error)
    {
        error = "";
        try
        {
            using var resp = http.Value.GetAsync("https://api.github.com/repos/" + Repo + "/releases/latest", HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) { error = "no published release yet"; return null; }
            if ((int)resp.StatusCode is 403 or 429 && resp.Headers.TryGetValues("X-RateLimit-Remaining", out var left) && string.Join("", left) == "0")
            {
                string at = resp.Headers.TryGetValues("X-RateLimit-Reset", out var rs) && long.TryParse(string.Join("", rs), out long unix) ? DateTimeOffset.FromUnixTimeSeconds(unix).ToLocalTime().ToString("HH:mm") : "";
                error = "GitHub request limit reached for this network, try again" + (at != "" ? " after " + at : " later"); return null;
            }
            if (!resp.IsSuccessStatusCode) { error = "HTTP " + (int)resp.StatusCode; return null; }
            string json = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            Release? r = Parse(json); if (r == null) error = "unexpected answer";
            return r;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException) { error = e.Message; return null; }
    }

    /// <summary>Downloads the installer of the release into dir and checks it against the release's SHA256SUMS.txt (network).
    /// Returns the path of a verified installer; on any mismatch the file is deleted and null is returned with the reason.</summary>
    public static string? Fetch(Release r, string dir, out string error)
    {
        error = "";
        if (r.SetupUrl == null || r.SetupName == null) { error = "the release has no Windows installer"; return null; }
        if (r.SumsUrl == null) { error = "the release has no SHA256SUMS.txt: not installing an unverified file"; return null; }
        string file = Path.Combine(dir, Path.GetFileName(r.SetupName)), part = file + ".part";
        try
        {
            Directory.CreateDirectory(dir);
            string sums = Text(r.SumsUrl, MaxSums);
            string? want = HashFor(sums, r.SetupName);
            if (want == null) { error = r.SetupName + " is not listed in SHA256SUMS.txt"; return null; }
            using (var resp = http.Value.GetAsync(r.SetupUrl, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult())
            {
                resp.EnsureSuccessStatusCode();
                if (resp.Content.Headers.ContentLength is long len && len > MaxSetup) { error = "the installer is too large"; return null; }
                using Stream src = resp.Content.ReadAsStream(); using var dst = File.Create(part);
                byte[] buf = new byte[81920]; long total = 0; int n;
                while ((n = src.Read(buf, 0, buf.Length)) > 0) { total += n; if (total > MaxSetup) { error = "the installer is too large"; break; } dst.Write(buf, 0, n); }
            }
            if (error != "") { File.Delete(part); return null; }
            string got = Sha256(part);
            if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(got), Convert.FromHexString(want))) { File.Delete(part); error = "SHA-256 mismatch: the download was deleted"; return null; }
            File.Move(part, file, true);
            return file;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException)
        {
            error = e.Message; try { File.Delete(part); } catch (Exception) { }   // best-effort cleanup
            return null;
        }
    }

    static string Text(string url, long max)
    {
        using var resp = http.Value.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
        resp.EnsureSuccessStatusCode();
        using Stream s = resp.Content.ReadAsStream(); using var m = new MemoryStream();
        byte[] buf = new byte[8192]; int n;
        while ((n = s.Read(buf, 0, buf.Length)) > 0) { if (m.Length + n > max) throw new IOException("SHA256SUMS.txt is too large"); m.Write(buf, 0, n); }
        return System.Text.Encoding.UTF8.GetString(m.ToArray());
    }

    /// <summary>--update-check: prints the verdict; exit 0 if the check worked (whether or not there is something newer), 1 if not</summary>
    public static int Cli()
    {
        Console.WriteLine($"Yamato Desktop {AppInfo.Full}: asking {Page}/latest");
        Release? r = Latest(out string err);
        if (r == null) { Console.WriteLine("update check failed: " + err); return 1; }
        if (r.Ver <= Local) { Console.WriteLine($"up to date (latest release {r.Tag})"); return 0; }
        Console.WriteLine($"newer release: {r.Tag}  {r.Page}");
        Console.WriteLine(r.SetupName == null ? "  no Windows installer in it" : $"  {r.SetupName}" + (r.SumsUrl != null ? " + SHA256SUMS.txt" : " (no SHA256SUMS.txt: the app will not install it)"));
        return 0;
    }

    /// <summary>State of the Settings row, written by the worker thread and read by the panel</summary>
    public sealed class Job
    {
        public volatile int Stage;   // 0 idle, 1 checking, 2 up to date, 3 newer found, 4 downloading, 5 ready to install, 9 error
        public volatile string Note = "";
        public Release? Found; public string? Setup;
        public bool Busy => Stage is 1 or 4;
        /// <summary>the version that can be installed, whatever the row is doing now; null = none is known</summary>
        public Release? New => Found is Release r && r.Ver > Local ? r : null;
        volatile bool asking; public volatile bool Missed;   // Missed: the last quiet question got no answer
        /// <summary>the question the program asks by itself: nothing is shown while it waits, nor when no answer comes</summary>
        public void Ask()
        {
            if (Busy || asking || Stage == 5) return; asking = true;
            new Thread(() => { Release? r = Latest(out _); if (r != null) Take(r); else Missed = true; asking = false; }) { IsBackground = true, Name = "update-ask" }.Start();
        }
        internal void Take(Release r) { if (Busy || Stage == 5) return; Found = r; Stage = r.Ver > Local ? 3 : 2; }

        public void Check(Action dirty)
        {
            if (Busy) return; Stage = 1; Note = ""; dirty();
            new Thread(() =>
            {
                Release? r = Latest(out string err);
                if (r == null) { Note = err; Stage = 9; }
                else { Found = r; Stage = r.Ver > Local ? 3 : 2; }
                dirty();
            }) { IsBackground = true, Name = "update-check" }.Start();
        }

        public void Download(string dir, Action dirty)
        {
            Release? r = Found; if (Busy || r == null) return; Stage = 4; Note = ""; dirty();
            new Thread(() =>
            {
                string? f = Fetch(r, dir, out string err);
                if (f == null) { Note = err; Stage = 9; } else { Setup = f; Stage = 5; }
                dirty();
            }) { IsBackground = true, Name = "update-fetch" }.Start();
        }
    }
}
