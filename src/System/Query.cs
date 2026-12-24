using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>What the user typed, matched against a name the way people type: the beginning, a word, several words in any order, the first letters ("vsc"),
/// the wrong keyboard layout ("сркщьу" = chrome) and the Ukrainian name of a well-known program ("хром").
/// Rank: 0 the name begins with it, 1 a word does, 2 inside / first letters / several words, 4..6 the same in the other layout, 9 no match.</summary>
sealed class Query
{
    const string Lat = "qwertyuiop[]asdfghjkl;'zxcvbnm,./";
    const string Ukr = "йцукенгшщзхїфівапролджєячсмитьбю.";
    static readonly Dictionary<char, char> toLat = new() { ['ы'] = 's', ['э'] = '\'', ['ъ'] = ']', ['ґ'] = '\\' }, toUkr = new();
    static readonly (string ua, string en)[] names =
    {
        ("хром", "chrome"), ("гугл хром", "google chrome"), ("гугл", "google"), ("стім", "steam"), ("стим", "steam"), ("діскорд", "discord"), ("дискорд", "discord"), ("телеграм", "telegram"), ("спотіфай", "spotify"),
        ("роблокс", "roblox"), ("майнкрафт", "minecraft"), ("блендер", "blender"), ("обс", "obs"), ("едж", "edge"), ("ютуб", "youtube"), ("аутлук", "outlook"),
        ("провідник", "file explorer"), ("калькулятор", "calculator"), ("налаштування", "settings"), ("диспетчер завдань", "task manager"), ("блокнот", "notepad"), ("термінал", "terminal"), ("ворд", "word"), ("ексель", "excel"), ("фотошоп", "photoshop"), ("фортнайт", "fortnite"), ("клод", "claude"), ("чатгпт", "chatgpt"), ("фігма", "figma")
    };
    static Query()
    {
        for (int i = 0; i < Lat.Length; i++) { if (char.IsLetter(Ukr[i])) toLat[Ukr[i]] = Lat[i]; toUkr[Lat[i]] = Ukr[i]; }
    }

    readonly string q, alt = "", brand = "";
    readonly string[] words, altWords = Array.Empty<string>();

    public Query(string text)
    {
        q = (text ?? "").Trim(); words = Split(q);
        if (q.Length < 2) return;   // one letter in the other layout would match almost anything
        alt = OtherLayout(q); altWords = Split(alt);
        if (q.Length < 3) return;
        foreach (var (ua, en) in names) if (ua.StartsWith(q, StringComparison.OrdinalIgnoreCase)) { brand = en; break; }
    }
    static string[] Split(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>the same keys in the other layout; "" when nothing would change</summary>
    public static string OtherLayout(string s)
    {
        bool cyr = false, lat = false;
        foreach (char ch in s) { char l = char.ToLowerInvariant(ch); if (l is >= 'a' and <= 'z') lat = true; else if (l is >= 'а' and <= 'я' or 'і' or 'ї' or 'є' or 'ґ' or 'ё') cyr = true; }
        if (cyr == lat) return "";   // both or neither: typed on purpose
        var map = cyr ? toLat : toUkr; var o = new char[s.Length];
        for (int i = 0; i < s.Length; i++) o[i] = map.TryGetValue(char.ToLowerInvariant(s[i]), out char c) ? c : s[i];
        return new string(o);
    }

    public bool Hit(string name, out int rank)
    {
        rank = 9; if (string.IsNullOrEmpty(name) || q.Length == 0) return false;
        if (One(name, q, words, out rank)) return true;
        if (brand != "" && One(name, brand, Array.Empty<string>(), out rank)) { rank = Math.Max(1, rank); return true; }
        if (alt != "" && One(name, alt, altWords, out rank)) { rank += 4; return true; }
        rank = 9; return false;
    }

    /// <summary>one slip of the finger: a letter missing, extra, wrong or two swapped ("chorme"), compared with the beginning of every word. Only for the short list of programs, when nothing else matched</summary>
    public bool Near(string name)
    {
        if (string.IsNullOrEmpty(name) || q.Length < 5 || words.Length != 1) return false;
        for (int i = 0; i < name.Length; i++)
            if (Start(name, i) && char.IsLetter(name[i])) for (int n = q.Length - 1; n <= q.Length + 1; n++) if (i + n <= name.Length && Slip(q, name.AsSpan(i, n))) return true;
        return false;
    }
    static bool Slip(string a, ReadOnlySpan<char> b)
    {
        static bool Same(char x, char y) => char.ToLowerInvariant(x) == char.ToLowerInvariant(y);
        int s = 0; while (s < a.Length && s < b.Length && Same(a[s], b[s])) s++;
        int e = 0; while (e < a.Length - s && e < b.Length - s && Same(a[a.Length - 1 - e], b[b.Length - 1 - e])) e++;
        int x = a.Length - s - e, y = b.Length - s - e;   // what is left between the equal beginning and the equal end
        return x <= 1 && y <= 1 || x == 2 && y == 2 && Same(a[s], b[s + 1]) && Same(a[s + 1], b[s]);
    }

    /// <summary>a word begins here: after a space or a sign, or a capital inside CamelCase ("YBrawlStudio")</summary>
    static bool Start(string s, int i) => i == 0 || char.IsLetterOrDigit(s[i]) && (!char.IsLetterOrDigit(s[i - 1]) || char.IsUpper(s[i]) && (char.IsLower(s[i - 1]) || i + 1 < s.Length && char.IsLower(s[i + 1])));
    static int Place(string name, string w)
    {
        int first = -1;
        for (int i = name.IndexOf(w, StringComparison.OrdinalIgnoreCase); i >= 0; i = i + 1 < name.Length ? name.IndexOf(w, i + 1, StringComparison.OrdinalIgnoreCase) : -1)
        {
            if (i == 0) return 0; if (Start(name, i)) return 1; first = 2;
        }
        return first;
    }
    static bool One(string name, string q, string[] words, out int rank)
    {
        rank = Place(name, q); if (rank >= 0) return true;
        rank = 9;
        if (words.Length > 1)
        {
            foreach (string w in words) if (Place(name, w) is not (0 or 1)) return false;
            rank = 2; return true;
        }
        if (q.Length is < 2 or > 6) return false;
        int n = 0;
        for (int i = 0; i < name.Length && n < q.Length; i++)
            if (Start(name, i) && char.IsLetterOrDigit(name[i])) { if (char.ToLowerInvariant(name[i]) != char.ToLowerInvariant(q[n])) return false; n++; }
        if (n < q.Length) return false;
        rank = 2; return true;
    }
}
