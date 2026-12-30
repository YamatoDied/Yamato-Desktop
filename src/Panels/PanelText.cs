using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>The text field of the settings: one line that moves along with the cursor, or a page of lines (the note) that scrolls. A click puts the cursor between two letters.</summary>
sealed partial class Panel
{
    readonly List<(int at, string s)> lines = new(); string linesOf; float linesW, linesK; bool linesCode;   // the text cut into lines, every line knows its first letter
    float fieldX, fieldY, fieldShift; int fieldTop, fieldRows = 1, fieldCaret = -1, fieldLen; bool fieldMany;
    const float FieldSize = 15, FieldLine = 22;

    void Field(float y, float h, string hint) => FieldAt(X0, y, WW, h, hint);
    void FieldAt(float fx, float y, float fw, float h, string hint)
    {
        bool many = h > 70, editing = !searchFocus && focusId is "" or "text"; float w = fw - 36, x = fx + 18, by = many ? y + 30 : y + h / 2 + 6;
        ui.Button(c, "text", fx, y, fw, h, null); c.Rect(fx, y, fw, h, Theme.RadiusRow, Theme.BgElevated); c.Line(fx, y, fw, h, Theme.RadiusRow, 1.5f, editing ? Theme.BorderFocus : Theme.BorderSubtle);
        if (text == "") c.Text(hint, x, by, FieldSize, Theme.InkMuted, 1, 0, w);
        caret = Math.Clamp(caret, 0, text.Length); Break(many ? w : 1e9f); int row = LineOf(caret); float cx = c.Measure(text[lines[row].at..caret], FieldSize);
        bool moved = caret != fieldCaret || text.Length != fieldLen; fieldCaret = caret; fieldLen = text.Length; fieldMany = many; fieldRows = many ? Math.Max(1, (int)((h - 20) / FieldLine)) : 1;
        if (many) { if (moved) fieldTop = Math.Clamp(fieldTop, row - fieldRows + 1, row); fieldTop = Math.Clamp(fieldTop, 0, Math.Max(0, lines.Count - fieldRows)); fieldShift = 0; }
        else { fieldTop = 0; fieldShift = Math.Clamp(Math.Clamp(fieldShift, cx - w, cx), 0, MathF.Max(0, c.Measure(text, FieldSize) - w)); }
        fieldX = x + c.Dx - fieldShift; fieldY = y + (many ? 14 : 0) + c.Dy;

        var clip = (c.HasClip, c.ClipL, c.ClipT, c.ClipR, c.ClipB); float l = x - 4 + c.Dx, t = y + c.Dy, r = x + w + 4 + c.Dx, b = t + h;
        if (clip.HasClip) { l = MathF.Max(l, clip.ClipL); t = MathF.Max(t, clip.ClipT); r = MathF.Min(r, clip.ClipR); b = MathF.Min(b, clip.ClipB); }
        c.Clip(l - c.Dx, t - c.Dy, MathF.Max(0, r - l), MathF.Max(0, b - t));
        for (int i = 0; i < fieldRows && fieldTop + i < lines.Count; i++) c.Text(lines[fieldTop + i].s, x - fieldShift, by + i * FieldLine, FieldSize, Theme.InkPrimary, 1);
        if (editing) { app.Animate(.6); if ((app.Now - blink) % 1.1 < .6 && row >= fieldTop && row < fieldTop + fieldRows) c.Rect(x - fieldShift + cx, by + (row - fieldTop) * FieldLine - 14, 1.6f, 18, .8f, Theme.AccentCyan); }
        if (clip.HasClip) c.Clip(clip.ClipL - c.Dx, clip.ClipT - c.Dy, clip.ClipR - clip.ClipL, clip.ClipB - clip.ClipT); else c.NoClip();
        if (many && lines.Count > fieldRows) { float bh = h - 20, th = MathF.Max(24, bh * fieldRows / lines.Count); c.Rect(fx + fw - 9, y + 10 + (bh - th) * fieldTop / (lines.Count - fieldRows), 4, th, 2, Theme.BorderSubtle); }
    }
    /// <summary>cuts the text into lines of this width, at a space where there is one</summary>
    void Break(float w)
    {
        if (ReferenceEquals(linesOf, text) && linesW == w && linesCode == c.Code && linesK == c.K) return; linesOf = text; linesW = w; linesCode = c.Code; linesK = c.K; lines.Clear();
        if (w >= 1e9f) { lines.Add((0, text)); return; }
        int s = 0, space = -1; float now = 0, toSpace = 0;   // the width of the line so far, and up to its last space
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n') { lines.Add((s, text[s..i])); s = i + 1; space = -1; now = 0; continue; }
            int n = Hop(text, i, 1) - i; float a = c.Measure(text.Substring(i, n), FieldSize); now += a;
            if (text[i] == ' ') { space = i; toSpace = now; }
            else if (now > w && i > s)
            {
                if (space > s) { lines.Add((s, text[s..space])); s = space + 1; now -= toSpace; } else { lines.Add((s, text[s..i])); s = i; now = a; }
                space = -1;
            }
            i += n - 1;
        }
        lines.Add((s, text[s..]));
    }
    /// <summary>the text may have changed since the last picture: two keys can come between two frames</summary>
    void Fresh() { if (lines.Count > 0 && !ReferenceEquals(linesOf, text)) Break(linesW); }
    int LineOf(int at) { for (int i = 0; i < lines.Count; i++) if (at <= lines[i].at + lines[i].s.Length) return i; return Math.Max(0, lines.Count - 1); }
    /// <summary>one letter further or back; the two halves of an emoji stay together (half of one cannot be saved)</summary>
    static int Hop(string s, int at, int d) => d > 0
        ? at >= s.Length ? s.Length : at + (char.IsHighSurrogate(s[at]) && at + 1 < s.Length && char.IsLowSurrogate(s[at + 1]) ? 2 : 1)
        : at <= 0 ? 0 : at - (at > 1 && char.IsLowSurrogate(s[at - 1]) && char.IsHighSurrogate(s[at - 2]) ? 2 : 1);
    /// <summary>the gap between two letters of s nearest to x (from its beginning)</summary>
    int Nearest(string s, float x)
    {
        float w = 0; for (int i = 0; i < s.Length;) { int n = Hop(s, i, 1); float a = c.Measure(s[i..n], FieldSize); if (x < w + a / 2) return i; w += a; i = n; }
        return s.Length;
    }
    int CaretAt(float mx, float my)
    {
        if (c?.Font == null || lines.Count == 0) return caret; Fresh(); var (at, s) = lines[fieldMany ? Math.Clamp(fieldTop + (int)MathF.Floor((my - fieldY) / FieldLine), 0, lines.Count - 1) : 0];
        return Math.Min(text.Length, at + Nearest(s, mx - fieldX));
    }
    /// <summary>the cursor a line up or down, as near as it can be to where it stood</summary>
    void CaretLine(int d)
    {
        if (!fieldMany || c?.Font == null || lines.Count == 0) return; Fresh(); int row = LineOf(caret), to = row + d; if (to < 0) { caret = 0; return; } if (to >= lines.Count) { caret = text.Length; return; }
        caret = lines[to].at + Nearest(lines[to].s, c.Measure(text[lines[row].at..Math.Min(caret, text.Length)], FieldSize));
    }
    /// <summary>Home and End: of the line in the note, of the whole text elsewhere</summary>
    void CaretEdge(bool end) { if (!fieldMany || lines.Count == 0) { caret = end ? text.Length : 0; return; } Fresh(); var (at, s) = lines[LineOf(caret)]; caret = end ? at + s.Length : at; }

    void Put(string s)
    {
        if (page != "note") s = s.Replace('\n', ' '); int room = Math.Max(0, (page == "note" ? 4000 : 500) - text.Length); if (s.Length > room) s = s[..(room > 0 && char.IsHighSurrogate(s[room - 1]) && room > 1 ? room - 1 : room)];
        if (s == "") return; text = text.Insert(caret, s); caret += s.Length; Typed();
    }
    void Typed() { if (page == "note") { C.Note = text; app.Save(); } if (page == "prof" && desk.Prof.Find(sel) is Prof p && text.Trim() != "") { p.Name = text.Trim(); app.Save(); } }
}
