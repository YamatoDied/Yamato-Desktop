using System;
using System.Collections.Generic;
using System.Threading;

namespace Yamato;

/// <summary>Settings: the pages of tasks, reminders and the note.</summary>
sealed partial class Panel
{
    float TaskPage()
    {
        float y = 70 - scroll; Field(y, 48, T("Нова задача, далі Enter", "New task, then Enter")); y += 62;
        for (int i = 0; i < C.Tasks.Count; i++)
        {
            int n = i; bool on = C.Done[i]; float h = ui.Button(c, "t" + i, X0, y, WW - 52, 44, () => { C.Done[n] = !C.Done[n]; app.Save(); }); c.Rect(X0, y, WW, 44, Theme.RadiusRow, Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, h * .6f));
            if (on) { c.Dot(X0 + 26, y + 22, 10, Theme.AccentCyan); c.Icon(Ico.Check, X0 + 19, y + 15, 14, Theme.InkOnAccent); } else c.Line(X0 + 16, y + 12, 20, 20, 10, 2, Theme.BorderSubtle);
            c.Text(C.Tasks[i], X0 + 50, y + 27, 15, on ? Theme.InkMuted : Theme.InkPrimary, 1, 0, WW - 110);
            float q = ui.Button(c, "td" + i, X0 + WW - 44, y + 4, 36, 36, () => { C.Tasks.RemoveAt(n); C.Done.RemoveAt(n); app.Save(); }); c.Icon(Ico.Trash, X0 + WW - 35, y + 13, 18, Col.Mix(Theme.InkMuted, Theme.StatusError, q)); y += 50;
        }
        if (C.Tasks.Count == 0) { c.Rect(X0, y, WW, 110, Theme.RadiusRow, Theme.BgElevated); Theme.EmptyState(c, ui, "tsk_empty", X0, y, WW, 110, 1, Ico.Check, T("Задач ще немає. Введіть задачу вгорі та натисніть Enter", "No tasks yet. Type a task above and press Enter")); y += 116; }
        return y;
    }
    float RemPage()
    {
        float y = 70 - scroll; Field(y, 48, T("Нове нагадування, далі Enter", "New reminder, then Enter")); y += 58;
        string t0 = Rems.Today, t1 = Rems.Plus(1), t7 = Rems.Plus(7);
        Pick("rday", T("Коли", "When"), new (string, bool, Action)[] { (T("Без дати", "No day"), remDay == "", () => remDay = ""), (T("Сьогодні", "Today"), remDay == t0, () => remDay = t0), (T("Завтра", "Tomorrow"), remDay == t1, () => remDay = t1), (T("За тиждень", "In a week"), remDay == t7, () => remDay = t7) }, ref y);
        if (remDay != "" && remDay != t0 && remDay != t1 && remDay != t7) remDay = "";
        y += 4; bool any = false;
        foreach (Rem r in Rems.Order(C))
        {
            Rem it = r; string key = C.Rems.IndexOf(r).ToString(); any = true;
            float h = ui.Button(c, "r" + key, X0, y, WW - 52, 44, () => { it.Done = !it.Done; app.Save(); }); c.Rect(X0, y, WW, 44, Theme.RadiusRow, Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, h * .6f));
            if (r.Done) { c.Dot(X0 + 26, y + 22, 10, Theme.AccentCyan); c.Icon(Ico.Check, X0 + 19, y + 15, 14, Theme.InkOnAccent); } else c.Line(X0 + 16, y + 12, 20, 20, 10, 2, Theme.BorderSubtle);
            string w = Rems.When(C.En, r.D, out bool late); float ww = w == "" ? 0 : c.Measure(w, 13, 2) + 16;
            c.Text(r.T, X0 + 50, y + 27, 15, r.Done ? Theme.InkMuted : Theme.InkPrimary, 1, 0, WW - 110 - ww); if (w != "") c.Text(w, X0 + WW - 56, y + 27, 13, late && !r.Done ? Theme.StatusError : Theme.InkSecondary, 2, 2);
            float q = ui.Button(c, "rd" + key, X0 + WW - 44, y + 4, 36, 36, () => { C.Rems.Remove(it); app.Save(); }); c.Icon(Ico.Trash, X0 + WW - 35, y + 13, 18, Col.Mix(Theme.InkMuted, Theme.StatusError, q)); y += 50;
        }
        if (!any) { c.Rect(X0, y, WW, 110, Theme.RadiusRow, Theme.BgElevated); Theme.EmptyState(c, ui, "rem_empty", X0, y, WW, 110, 1, Ico.Bell, T("Нагадувань ще немає. Дні з нагадуваннями видно в календарі", "No reminders yet. Days with reminders are marked in the calendar")); y += 116; }
        else if (C.Rems.Exists(r => r.Done)) { Theme.Button(c, ui, "rclear", X0, y + 4, 210, 38, T("Прибрати зроблені", "Clear completed"), () => { C.Rems.RemoveAll(r => r.Done); app.Save(); }); y += 50; }
        return y;
    }
    float NotePage() { Field(70, PH - 70 - 28, T("Пиши тут. Текст зберігається сам.", "Write here. The text saves itself.")); return 0; }
}
