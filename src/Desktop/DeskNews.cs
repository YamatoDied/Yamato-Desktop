using System;

namespace Yamato;

/// <summary>A new version of Yamato. The program asks GitHub Releases by itself soon after the start and twice a day (a switch in Settings → System).
/// When there is one, it is said once by a notice of the system, stays as a plate on the desktop until the user answers, and is marked in the settings
/// as long as it is not installed. Nothing is downloaded before a click.</summary>
sealed partial class Desk
{
    const double NewsFirst = 40, NewsEvery = 12 * 3600, NewsAgain = 1800;   // seconds: after the start, after an answer, after no answer
    double newsAt = NewsFirst, newsT = -10; string newsTag = ""; int newsStage;
    /// <summary>may the program ask by itself: never in tests and pictures, in the safe mode and before the user has seen the welcome window with its settings</summary>
    internal bool NewsAsk => C.UpdateCheck && C.Onboarded && !App.NoSave && !App.Report && !App.SafeMode;
    /// <summary>the version the plate speaks about; null = nothing to say, or the user has answered already</summary>
    internal Updates.Release News => C.UpdateCheck && Panel.Upd.New is Updates.Release r && r.Tag != C.UpdateSeen ? r : null;

    internal void WatchNews()
    {
        Updates.Job job = Panel.Upd;
        if (App.Now >= newsAt) { newsAt = App.Now + (NewsAsk ? NewsEvery : 60); if (NewsAsk) job.Ask(); }
        if (job.Missed) { job.Missed = false; newsAt = App.Now + NewsAgain; }
        Updates.Release r = News; string tag = r?.Tag ?? "";
        if (tag != newsTag || job.Stage != newsStage) { if (tag != newsTag) newsT = App.Now; newsTag = tag; newsStage = job.Stage; App.Animate(.4); App.Changed(); }
        if (r == null || C.UpdateTold == tag || App.P.FullFront()) return;   // a game or a film is not disturbed: the notice waits for its end
        C.UpdateTold = tag; App.Save();
        App.P.Notice(C.T("Доступне оновлення ", "Update available: ") + r.Ver, C.T("Натисни, щоб подивитися й оновити Yamato", "Click to see it and to update Yamato"), "news");
    }
    /// <summary>the user has answered: the plate does not come back for this version, the mark in the settings stays</summary>
    internal void NewsSeen(bool update)
    {
        if (Panel.Upd.New is Updates.Release r) { C.UpdateSeen = r.Tag; App.Save(); }
        if (update) Panel.ShowUpdate(true);
        App.Animate(.3); App.Changed();
    }
    /// <summary>the plate in a corner of the main screen: at the right above the taskbar, or in the first corner where it covers no widget</summary>
    void NewsPlate(View v, Canvas c, in Grid g)
    {
        if (News is not Updates.Release r || Panel.View != null || editMode || CanUndo || drag != null || resizing != null || v != (App.Views.Find(q => q.Main) ?? App.Views[0])) return;
        float k = C.ReducedMotion ? 1 : (float)Math.Clamp((App.Now - newsT) / .25, 0, 1), e = 1 - (1 - k) * (1 - k); if (k < 1) v.Slide = true;
        c.Alpha = e; c.Magnify(UiZoom);
        float left = v.WW > 0 ? (v.WX - v.X) / v.Scale : 0, right = v.WW > 0 ? left + v.WW / v.Scale : v.LW, top = v.WH > 0 ? (v.WY - v.Y) / v.Scale : 0, low = (v.WH > 0 ? top + v.WH / v.Scale : v.LH) - BottomOf(false);
        const float h = 128, p = 14; float w = MathF.Min(348, (right - left) / UiZoom - 32), bw = (w - p * 2 - 8) / 2, x = 0, y = 0, least = float.MaxValue;
        for (int i = 0; i < 4 && least > 0; i++)
        {
            float W = w * UiZoom, H = h * UiZoom, cx = (i & 1) == 0 ? right - W - 18 : left + 18, cy = i < 2 ? low - H - 18 : top + 18, over = 0;
            foreach (Place o in C.Places) { if (ViewOf(o) != v) continue; Area a = AreaOf(g, o); over += MathF.Max(0, MathF.Min(cx + W, a.L + a.W) - MathF.Max(cx, a.L)) * MathF.Max(0, MathF.Min(cy + H, a.T + a.H) - MathF.Max(cy, a.T)); }
            if (over < least - 1) { least = over; x = MathF.Round(cx / UiZoom); y = MathF.Round((cy + (i < 2 ? 12 : -12) * (1 - e)) / UiZoom); }
        }
        BarSurface(c, x, y, w, h, Theme.RadiusOverlay); ui.Button(c, "news_bar", x, y, w, h, null);
        c.Dot(x + p + 20, y + 36, 20, Theme.AccentCyanSoft); c.Icon(Ico.Load, x + p + 10, y + 26, 20, Theme.AccentCyan);
        c.Text(C.T("Доступне оновлення ", "Update available: ") + r.Ver, x + p + 52, y + 32, 15.5f, Theme.InkPrimary, 2, 0, w - p * 2 - 54);
        c.Text(C.T("Зараз стоїть ", "You have ") + AppInfo.Full, x + p + 52, y + 51, 12.5f, Theme.InkSecondary, 1, 0, w - p * 2 - 54);
        Theme.Button(c, ui, "news_later", x + p, y + h - 50, bw, 38, C.T("Пізніше", "Later"), () => NewsSeen(false));
        Theme.Button(c, ui, "news_go", x + p + bw + 8, y + h - 50, bw, 38, C.T("Оновити", "Update"), () => NewsSeen(true), Ico.Load, primary: true);
        Take(c, x, y, w, h); c.Magnify(1); c.Alpha = 1;
    }
}
