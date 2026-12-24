using System;
using System.Text.RegularExpressions;

namespace Yamato;

/// <summary>A wallpaper somebody else draws (the web view of the system): the platform gives the frames, the drawing takes the newest one. Everything here is called from the drawing thread.</summary>
abstract class LiveFilm : IDisposable
{
    public int W, H;
    /// <summary>set only when it can never play: what went wrong ("blocked", "gone", "no webview" ...). A lost network is not an error, it tries again</summary>
    public volatile string Error;
    public volatile string Title = "";
    public abstract bool HasNew { get; }
    public abstract uint Tex { get; }
    /// <summary>the newest frame becomes Tex</summary>
    public abstract bool Take();
    /// <summary>asked twice a second: is somebody looking at it</summary>
    public abstract void Pause(bool on);
    /// <summary>volume 0..100 (0 = silent), the captions and their language</summary>
    public virtual void Sound(int volume, bool captions, bool english) { }
    public abstract void Dispose();
}

/// <summary>Links to YouTube videos: the only thing kept in the settings is the link, the video itself is never saved.</summary>
static class Tube
{
    static readonly Regex link = new(@"^(?:https?://)?(?:[\w-]+\.)*(?:youtube\.com|youtube-nocookie\.com)/(?:watch/?\?(?:[^#\s]*&)?v=|shorts/|embed/|live/|v/)([A-Za-z0-9_-]{11})(?![\w-])|^(?:https?://)?(?:www\.)?youtu\.be/([A-Za-z0-9_-]{11})(?![\w-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>the 11 signs that name the video, "" when this is not a link to one</summary>
    public static string IdOf(string s)
    {
        if (string.IsNullOrWhiteSpace(s) || s.Length > 2048) return "";
        Match m = link.Match(s.Trim()); return !m.Success ? "" : m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
    }
    public static bool Is(string s) => IdOf(s) != "";
    public static bool ValidId(string id) => id != null && id.Length == 11 && Regex.IsMatch(id, @"^[\w-]{11}$", RegexOptions.CultureInvariant | RegexOptions.ECMAScript);
    public static string Url(string id) => "https://www.youtube.com/watch?v=" + id;
    /// <summary>where the window for choosing a video may go by itself; any other address opens in the user's own browser</summary>
    public static bool Allowed(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri u) || u.Scheme != "https") return false;
        string h = u.Host.ToLowerInvariant();
        foreach (string d in new[] { "youtube.com", "youtube-nocookie.com", "youtu.be", "google.com" }) if (h == d || h.EndsWith("." + d, StringComparison.Ordinal)) return true;
        return Regex.IsMatch(h, @"^(accounts|consent|www)\.google(\.[a-z]{2,3}){1,2}$", RegexOptions.CultureInvariant);
    }
    /// <summary>"(3) Name - YouTube" → "Name"</summary>
    public static string Clean(string title)
    {
        string t = Regex.Replace(title ?? "", @"^\(\d+\+?\)\s*", "").Trim(); if (t.EndsWith(" - YouTube", StringComparison.Ordinal)) t = t[..^10].Trim();
        return t is "YouTube" or "about:blank" ? "" : t.Length > 120 ? t[..120] : t;
    }
    /// <summary>the words of an error for the user</summary>
    public static string Why(string error, bool en) => error switch
    {
        "blocked" => en ? "YouTube does not show this video here: its author forbids it, or it is private or gone. Choose another one." : "YouTube не дає показати це відео: автор заборонив, або воно закрите чи видалене. Оберіть інше.",
        "gone" => en ? "This video does not exist or is private." : "Такого відео немає або воно приватне.",
        "no webview" => en ? "Microsoft Edge WebView2 is missing: YouTube needs it." : "Немає Microsoft Edge WebView2: без нього YouTube не працює.",
        "no capture" => en ? "This graphics card or Windows cannot show the video as a wallpaper." : "Ця відеокарта або версія Windows не може показати відео шпалерами.",
        _ => en ? "The video cannot be played. Choose another one." : "Не вдалося відтворити відео. Оберіть інше."
    };
    /// <summary>the number the YouTube player gives: https://developers.google.com/youtube/iframe_api_reference#onError</summary>
    public static string FromPlayer(string code) => code switch { "100" or "2" => "gone", "101" or "150" or "153" => "blocked", _ => "player " + code };
}
