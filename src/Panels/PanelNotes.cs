using System;
using System.Collections.Generic;
using System.Globalization;

namespace Yamato;

/// <summary>Settings: the user's own notes. Tasks and reminders (added, edited in their row, put in order, deleted with a way back) and the note.</summary>
sealed partial class Panel
{
    void NoteTabs(ref float y)
    {
        float w = (WW - 16) / 3, y0 = y; void Tab(int i, string id, string name, string ico) => Theme.Button(c, ui, "ntab" + i, X0 + i * (w + 8), y0, w, 42, name, () => Go(id), ico, selected: page == id, focused: page == id);
        Tab(0, "tasks", T("Задачі", "Tasks"), Ico.Check); Tab(1, "rem", T("Нагадування", "Reminders"), Ico.Bell); Tab(2, "note", T("Нотатка", "Note"), Ico.Pen);
        HighlightIf(page, y0, 42); y += 54;
    }
    float NotePage() { float y = 70; NoteTabs(ref y); Field(y, PH - y - 28 - (desk.CanUndo || desk.CanRedo ? 76 : 0), T("Пиши тут. Текст зберігається сам.", "Write here. The text saves itself.")); return 0; }

    /* ------------------------------------------------ the row that is being edited ------------------------------------------------ */
    object editing; string kept = "", editDay = "";   // the one text field goes into the row; what was in the field above waits in kept
    float downX;   // where the mouse went down: the cursor of the row begins there
    void StartEdit(object it, string words)
    {
        EndEdit(true); bool mouse = focusId == ""; kept = text; text = words; editing = it; editDay = it is Rem r ? r.D : ""; focusId = ""; searchFocus = false;
        caret = mouse && c?.Font != null ? Nearest(words, downX - 216 - RowText) : words.Length;
    }
    void EndEdit(bool keep)
    {
        object it = editing; if (it == null) return; string now = text.Trim(); editing = null; text = kept; kept = ""; caret = text.Length; if (calFor == "edit") calFor = "";
        if (!keep) return;
        if (it is Todo t && now != "" && now != t.T) { t.T = now; app.Save(); }
        if (it is Rem r && (now != "" && now != r.T || editDay != r.D)) { if (now != "") r.T = now; if (r.D != editDay) { r.D = editDay; showKey = r; } app.Save(); }
    }

    /* ------------------------------------------------ what both lists are made of ------------------------------------------------ */
    const float RowText = X0 + 78;   // where the words of a row begin
    /// <summary>the field for a new line and its button. While a row is edited the field only shows what waits in it</summary>
    void AddLine(string id, string hint, Action add, ref float y)
    {
        string name = T("Додати", "Add"), now = editing == null ? text : kept; float bw = Theme.ButtonWidth(c, name, Ico.Plus) + 12, fw = WW - bw - 8;
        if (editing == null) FieldAt(X0, y, fw, 48, hint);
        else
        {
            float h = ui.Button(c, id + "field", X0, y, fw, 48, () => EndEdit(true)); c.Rect(X0, y, fw, 48, Theme.RadiusRow, Theme.BgElevated); c.Line(X0, y, fw, 48, Theme.RadiusRow, 1, Col.Mix(Theme.BorderHairline, Theme.BorderSubtle, h));
            c.Text(now == "" ? hint : now, X0 + 18, y + 30, FieldSize, Theme.InkMuted, 1, 0, fw - 36);
        }
        Theme.Button(c, ui, id, X0 + WW - bw, y, bw, 48, name, add, Ico.Plus, primary: true, enabled: now.Trim() != ""); y += 58;
    }
    /// <summary>how many are left, "clear completed" and, if the list has settings, the button that shows them</summary>
    void ListLine(string id, string say, bool done, Action clear, string settings, ref float y)
    {
        float x = X0 + WW;
        if (settings != null) { x -= 40; bool on = more.Contains(settings); Theme.Button(c, ui, id + "set", x, y, 40, 34, "", () => { if (!more.Remove(settings)) more.Add(settings); }, Ico.Gear, selected: on); x -= 8; }
        if (done) { string t = T("Прибрати зроблені", "Clear completed"); float w = Theme.ButtonWidth(c, t); x -= w; Theme.Button(c, ui, id + "clear", x, y, w, 34, t, clear); x -= 12; }
        c.Text(say, X0 + 4, y + 22, 13, Theme.InkSecondary, 1, 0, x - X0 - 8); y += 42;
    }
    /// <summary>one row: the handle, the circle, the words (a click on them edits them), the day, the star, the bin</summary>
    void ListRow(int i, object it, string id, string words, bool done, bool star, string when, bool late, float y, Action tick, Action mark, Action drop)
    {
        if (y > PH || y < 20) return; bool edit = editing == it, up = dragAt == i; float right = X0 + WW - 44, end = mark != null ? right - 38 : right; string n = i.ToString();
        float hot = up || edit ? 1 : MathF.Max(MathF.Max(ui.Lit(id + n), ui.Lit(id + "e" + n)), MathF.Max(ui.Lit(id + "s" + n), ui.Lit(id + "d" + n)));
        if (up) c.Shadow(X0, y + 7, WW, 44, Theme.RadiusRow, 18, 0x60000000);
        c.Rect(X0, y, WW, 44, Theme.RadiusRow, Theme.BgElevated); if (hot > 0) c.Rect(X0, y, WW, 44, Theme.RadiusRow, Col.A(Theme.BgSurfaceHover, hot * .7f)); if (up) c.Line(X0, y, WW, 44, Theme.RadiusRow, 1.5f, Theme.BorderFocus);
        Grip(i, X0 + 2, y, 44);
        float t = ui.Button(c, id + n, X0 + 30, y, 38, 44, tick), cx = X0 + 49, cy = y + 22;
        if (done) { c.Dot(cx, cy, 10, Theme.AccentCyan); c.Icon(Ico.Check, cx - 7, cy - 7, 14, Theme.InkOnAccent); }
        else { c.Line(cx - 10, cy - 10, 20, 20, 10, 2, Col.Mix(star ? Theme.StatusWarn : Theme.BorderSubtle, Theme.AccentCyan, t)); if (t > .05f) c.Icon(Ico.Check, cx - 6, cy - 6, 12, Col.A(Theme.AccentCyan, t * .8f)); }
        void Small(string zone, float x, string ico, uint cold, uint warm, Action f) { float q = ui.Button(c, zone, x, y + 4, 36, 36, f); if (q > 0) c.Rect(x, y + 4, 36, 36, Theme.RadiusCard, Col.A(Theme.BgSurfacePressed, q)); c.Icon(ico, x + 9, y + 13, 18, Col.Mix(cold, warm, q)); }
        if (edit)
        {
            FieldAt(RowText - 18, y + 2, right - 42 - RowText + 18, 40, words);
            Small(id + "ok", right - 38, Ico.Check, Theme.AccentCyan, Theme.InkPrimary, () => EndEdit(true)); Small(id + "no", right, Ico.Close, Theme.InkMuted, Theme.InkPrimary, () => EndEdit(false)); return;
        }
        Small(id + "d" + n, right, Ico.Trash, Theme.InkMuted, Theme.StatusError, drop);
        if (mark != null) Small(id + "s" + n, end, Ico.Star, star ? Theme.StatusWarn : Col.A(Theme.InkMuted, .4f), Theme.StatusWarn, mark);
        float h = ui.Button(c, id + "e" + n, X0 + 68, y, end - X0 - 72, 44, () => StartEdit(it, words)), room = end - 34 - RowText;
        c.Icon(Ico.Pen, end - 26, y + 14, 16, Col.A(Theme.InkSecondary, .25f + h * .75f));
        if (when != "") { float ww = c.Measure(when, 13, 2); c.Text(when, end - 36, y + 27, 13, late && !done ? Theme.StatusError : Theme.InkSecondary, 2, 2); room -= ww + 12; }
        c.Text(words, RowText, y + 28, FieldSize, done ? Theme.InkMuted : Theme.InkPrimary, star && !done ? 2 : 1, 0, room);
    }
    static string Cut(string s) => s.Length > 34 ? s[..(char.IsHighSurrogate(s[32]) ? 32 : 33)].TrimEnd() + "…" : s;

    /* ------------------------------------------------ tasks ------------------------------------------------ */
    void AddTask()
    {
        EndEdit(true); if (text.Trim() == "") return; showKey = Tasks.Add(C, text); text = ""; caret = 0; app.Save();
    }
    float TaskPage()
    {
        float y = 70 - scroll; NoteTabs(ref y); AddLine("tnew", T("Нова задача", "New task"), AddTask, ref y);
        int done = C.Tasks.FindAll(t => t.Done).Count, left = C.Tasks.Count - done;
        ListLine("t", C.Tasks.Count == 0 ? T("Список порожній", "The list is empty") : left == 0 ? T("Усе зроблено", "All done") : T("Лишилося ", "Left: ") + left + (done > 0 ? T(" · зроблено ", " · done: ") + done : ""), done > 0,
            () => Drop(C.Tasks, t => t.Done, "Прибрано зроблених задач: " + done, "Completed tasks removed: " + done), "tasks", ref y);
        if (more.Contains("tasks"))
        {
            Pick("tplace", T("Нові задачі", "New tasks"), new (string, bool, Action)[] { (T("На початок", "To the top"), !C.TaskLast, () => { C.TaskLast = false; app.Save(); }), (T("У кінець", "To the end"), C.TaskLast, () => { C.TaskLast = true; app.Save(); }) }, ref y);
            void After(int v) { C.TaskDone = v; app.Save(); }
            Pick("tafter", T("Зроблені задачі", "Completed tasks"), new (string, bool, Action)[] { (T("Унизу", "Below"), C.TaskDone == 0, () => After(0)), (T("На своєму місці", "Where they are"), C.TaskDone == 1, () => After(1)), (T("Ховати на столі", "Hide on the desktop"), C.TaskDone == 2, () => After(2)) }, ref y); y += 4;
        }
        Rows((a, b) => Tasks.Move(C, a, b)); var order = Tasks.Order(C, false); int split = C.TaskDone == 1 ? order.Count : left;   // the open ones and the done ones are put in order apart
        void Row(int i, float at)
        {
            Todo it = C.Tasks[order[i]];
            ListRow(i, it, "t", it.T, it.Done, it.Star, "", false, at, () => { it.Done = !it.Done; app.Save(); }, () => { it.Star = !it.Star; if (it.Star) { C.Tasks.Remove(it); C.Tasks.Insert(0, it); } app.Save(); },
                () => Drop(C.Tasks, t => t == it, "Видалено: " + Cut(it.T), "Deleted: " + Cut(it.T)));
        }
        for (int i = 0; i < order.Count; i++) { if (Stand(C.Tasks[order[i]], y, 44, i < split ? 0 : split, i < split ? split - 1 : order.Count - 1, out float at)) Row(i, at); y += 50; }
        if (Lifted(out int hand, out float hy)) Row(hand, hy);
        if (C.Tasks.Count == 0) { c.Rect(X0, y, WW, 110, Theme.RadiusRow, Theme.BgElevated); Theme.EmptyState(c, ui, "tsk_empty", X0, y, WW, 110, 1, Ico.Check, T("Задач ще немає. Напиши першу вгорі. Швидко додати задачу можна й у пошуку: «+ купити хліб»", "No tasks yet. Write the first one above. The search adds them, too: “+ buy bread”")); y += 116; }
        return y;
    }

    /* ------------------------------------------------ reminders ------------------------------------------------ */
    string remDay = "", calFor = ""; int calAt;   // the day of the next reminder; whose calendar is open ("new", "edit"); its month, year * 12 + month - 1
    void AddRem()
    {
        EndEdit(true); if (text.Trim() == "" || C.Rems.Count >= Rems.Max) return; var r = new Rem { T = text.Trim(), D = remDay }; C.Rems.Insert(0, r); showKey = r; text = ""; caret = 0; if (calFor == "new") calFor = ""; app.Save();
    }
    float RemPage()
    {
        float y = 70 - scroll; NoteTabs(ref y); AddLine("rnew", T("Нове нагадування", "New reminder"), AddRem, ref y);
        if (remDay != "" && string.CompareOrdinal(remDay, Rems.Today) < 0) remDay = "";
        DayPick("rday", "new", remDay, d => remDay = d, ref y);
        int done = C.Rems.FindAll(r => r.Done).Count, left = C.Rems.Count - done;
        ListLine("r", C.Rems.Count >= Rems.Max ? T("Місця більше немає: ", "The list is full: ") + Rems.Max : C.Rems.Count == 0 ? T("Нагадувань ще немає", "No reminders yet") : left == 0 ? T("Усе зроблено", "All done") : T("Лишилося ", "Left: ") + left + (done > 0 ? T(" · зроблено ", " · done: ") + done : ""), done > 0,
            () => Drop(C.Rems, r => r.Done, "Прибрано зроблених нагадувань: " + done, "Completed reminders removed: " + done), null, ref y);
        Rows((a, b) => Rems.Move(C, a, b)); var order = Rems.Order(C);
        void Row(int i, float at)
        {
            Rem it = order[i]; string when = Rems.When(C.En, it.D, out bool late);
            ListRow(i, it, "r", it.T, it.Done, false, when, late, at, () => { it.Done = !it.Done; app.Save(); }, null, () => Drop(C.Rems, r => r == it, "Видалено: " + Cut(it.T), "Deleted: " + Cut(it.T)));
        }
        for (int i = 0; i < order.Count; i++)
        {
            Rem it = order[i]; bool Near(int j) => order[j].Done == it.Done && order[j].D == it.D; int lo = i, hi = i; while (lo > 0 && Near(lo - 1)) lo--; while (hi < order.Count - 1 && Near(hi + 1)) hi++;   // the days come one after another by themselves, inside a day the user decides
            if (Stand(it, y, 44, lo, hi, out float at)) Row(i, at); y += 50;
            if (editing == it) DayPick("reday", "edit", editDay, d => editDay = d, ref y);
        }
        if (Lifted(out int hand, out float hy)) Row(hand, hy);
        if (C.Rems.Count == 0) { c.Rect(X0, y, WW, 110, Theme.RadiusRow, Theme.BgElevated); Theme.EmptyState(c, ui, "rem_empty", X0, y, WW, 110, 1, Ico.Bell, T("Дні з нагадуваннями видно в календарі на столі", "Days with reminders are marked in the calendar on the desktop")); y += 116; }
        return y;
    }
    /// <summary>the day of a reminder: the usual ones at once, any other from a small calendar</summary>
    void DayPick(string id, string who, string day, Action<string> set, ref float y)
    {
        string t0 = Rems.Today, t1 = Rems.Plus(1), t7 = Rems.Plus(7); bool other = day != "" && day != t0 && day != t1 && day != t7, open = calFor == who; void Set(string d) { set(d); if (calFor == who) calFor = ""; }
        Pick(id, T("Коли", "When"), new (string, bool, Action)[] { (T("Без дати", "No day"), !open && day == "", () => Set("")), (T("Сьогодні", "Today"), !open && day == t0, () => Set(t0)), (T("Завтра", "Tomorrow"), !open && day == t1, () => Set(t1)), (T("За тиждень", "In a week"), !open && day == t7, () => Set(t7)),
            (other ? Rems.When(C.En, day, out _) : T("Інший день", "Another day"), other || open, () => { if (open) { calFor = ""; return; } calFor = who; DateTime at = DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime p) ? p : DateTime.Now; calAt = at.Year * 12 + at.Month - 1; }) }, ref y);
        if (!open) return;
        var first = new DateTime(calAt / 12, calAt % 12 + 1, 1); int lead = ((int)first.DayOfWeek + 6) % 7, days = DateTime.DaysInMonth(first.Year, first.Month), weeks = (lead + days + 6) / 7; float cw = (WW - 24) / 7, ch = 32, h = 72 + weeks * ch + 8, x = X0 + 12;
        DateTime today = DateTime.Now.Date; c.Rect(X0, y, WW, h, Theme.RadiusRow, Theme.BgElevated); c.Text(Widget.Month(C.En, first) + " " + first.Year, X0 + WW / 2, y + 28, 15, Theme.InkPrimary, 2, 1);
        Theme.Button(c, ui, id + "prev", x, y + 8, 40, 32, "", () => calAt--, Ico.Left, enabled: first > today); Theme.Button(c, ui, id + "next", X0 + WW - 52, y + 8, 40, 32, "", () => calAt++, Ico.Right, enabled: calAt < (today.Year + 5) * 12);
        for (int i = 0; i < 7; i++) c.Text(Widget.Short(C.En, i), x + cw * (i + .5f), y + 62, 12, Theme.InkMuted, 2, 1);
        for (int i = 0; i < days; i++)
        {
            DateTime d = first.AddDays(i); string key = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); float dx = x + cw * ((lead + i) % 7), dy = y + 72 + (lead + i) / 7 * ch, mx = dx + cw / 2; bool past = d < today, on = key == day;
            float q = past ? 0 : ui.Button(c, id + "d" + d.Day, dx + 2, dy + 1, cw - 4, ch - 2, () => Set(key));
            if (on || q > 0) c.Rect(dx + 2, dy + 1, cw - 4, ch - 2, Theme.RadiusCard, on ? Theme.AccentCyan : Col.A(Theme.BgSurfaceHover, q)); if (d == today && !on) c.Line(dx + 2, dy + 1, cw - 4, ch - 2, Theme.RadiusCard, 1.2f, Theme.AccentCyan);
            c.TextT(d.Day.ToString(), mx, dy + 21, 14, on ? Theme.InkOnAccent : past ? Col.A(Theme.InkMuted, .55f) : Theme.InkPrimary, on || d == today ? 2 : 1, 1);
            if (C.Rems.Exists(r => !r.Done && r.D == key)) c.Dot(mx + 16, dy + 10, 2.5f, on ? Theme.InkOnAccent : Theme.AccentViolet);
        }
        y += h + 6;
    }
}
