using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Settings Home, Controls & Command Center, Profiles, and System pages (`Panel` partial).</summary>
sealed partial class Panel
{
    public void ApplyHotkeys()
    {
        app.P.SetHotkeys(C.WinKeyOptIn, C.AltSpaceOptIn, C.PaletteHotkey, C.QuickPanelHotkey);
        app.Save();
    }

    /// <summary>a ready set put straight onto the desktop of now (the first run, the reset): 0 Everyday, 1 Focus, 2 Minimal, 3 Games ... (Profiles.Sets)</summary>
    public void ApplyPreset(int preset)
    {
        desk.Prof.Put(Profiles.Sets[Math.Clamp(preset, 0, Profiles.Sets.Length - 1)]);
        if (View != null) View.Dirty = true;
    }
    float HomePage()
    {
        float y = 70 - scroll; bool made = false;

        if (C.NewerFormat)
            y += DrawBanner(y, Theme.StatusWarn, T("Новіший формат налаштувань. Зміни не збережуться.", "Newer settings format. Changes will not be saved."), "", null);
        else if (C.WriteFailed)
            y += DrawBanner(y, Theme.StatusError, T("Зміни не збережено. Повторюємо запис.", "Changes not saved. Retrying."), T("Повторити", "Retry"), app.Save);
        else if (app.SafeMode)
            y += DrawBanner(y, Theme.StatusWarn, T("Активний Safe Mode (30 FPS, без хуків і розмиття)", "Safe Mode active (30 FPS, hooks and blur disabled)"), "", null);
        else if (C.ReadFailedWithoutBackup)
            y += DrawBanner(y, Theme.StatusError, T("Не вдалося прочитати core.json (збереження призупинено)", "Failed to read core.json (saving paused to protect data)"), T("Скинути", "Reset"), () => { C.ResetDefaults(); ApplyPreset(0); ApplyHotkeys(); });
        else if (C.ConfigRecoveredFromBackup)
            y += DrawBanner(y, Theme.StatusWarn, T("Конфігурацію відновлено з резервної копії core.json.bak", "Configuration recovered from backup core.json.bak"), "OK", () => { C.ConfigRecoveredFromBackup = false; app.Save(); });

        // Status Hero Card (concept-settings.svg)
        const float hh = 104;
        c.Rect(X0, y, WW, hh, Theme.RadiusRow, Theme.BgElevated);
        c.Line(X0, y, WW, hh, Theme.RadiusRow, 1, Theme.BorderHairline);
        Pic(C.Scene, X0 + 14, y + 14, 136, 76, Theme.RadiusCard, ref made);
        c.Line(X0 + 14, y + 14, 136, 76, Theme.RadiusCard, 1, Col.A(Theme.AccentCyan, .4f));

        string editTxt = T("Редагувати стіл", "Edit desktop");
        float ebw = MathF.Max(144, c.Measure(editTxt, 13.5f, 2) + 54);
        float tx = X0 + 166, tw = WW - 166 - ebw - 24;
        c.Text(T("Стіл активний", "Desktop active") + " · " + desk.Prof.StatusText(), tx, y + 40, 15.5f, Theme.InkPrimary, 2, 0, tw);
        View m0 = app.Views[0];
        string gpu = m0.GpuMs > 0 ? $" · GPU {m0.GpuMs:0.0} ms" : "";
        string mons = app.Views.Count + " " + (C.En ? (app.Views.Count == 1 ? "monitor" : "monitors") : (app.Views.Count == 1 ? "монітор" : "монітори"));
        c.Text($"{mons} · {m0.Hz} Hz{gpu} · " + AppInfo.Short, tx, y + 63, 12.5f, Theme.InkSecondary, 1, 0, tw);
        Theme.Button(c, ui, "hmedit", X0 + WW - ebw - 14, y + 33, ebw, 38, editTxt, () => { Close(); desk.Command("edit"); }, Ico.Pen, primary: true);
        y += hh + 18;

        // the ready sets: one click switches the whole desktop (and the desktop of now stays, "Undo" brings it back at once)
        Head(T("НАБОРИ", "SETS"), ref y);
        y = SetGrid(y, "hmset", ref made);
        // the quick actions are the same commands as the Quick Panel and the tray (Commands.cs); everything else lives on its own page
        Head(T("ШВИДКІ ДІЇ", "QUICK ACTIONS"), ref y);
        float ax = X0;
        foreach (string id in new[] { "clean", "next", "pausebg" })
        {
            CommandDef d = Commands.Get(id); string cid = id;
            ax += Chip("hmc" + id, Commands.Short(desk, d), Commands.IconOf(desk, d), ax, y, Commands.IsOn(desk, id), () => desk.Command(cid)) + 8;
        }
        string onbTxt = T("Знайомство (Onboarding)", "Run onboarding");
        HighlightIf("onb", y, 32);
        Chip("onb", onbTxt, Ico.Bolt, ax, y, false, () => StartOnboarding(false));
        y += 6;
        return y + 46;
    }

    /// <summary>the six ready sets as cards (scene picture, name, what is in it); the one on now is marked. A click: Profiles.ApplySet</summary>
    float SetGrid(float y, string idp, ref bool made)
    {
        var sets = Profiles.Sets; float tw = (WW - 24) / 3, th = 142; string cur = desk.Prof.Cur?.Tp ?? "";
        for (int i = 0; i < sets.Length; i++)
        {
            var s = sets[i]; string id = s.Id; bool on = cur == id; float x = X0 + i % 3 * (tw + 12), ty = y + i / 3 * (th + 12);
            float h = ui.Button(c, idp + id, x, ty, tw, th, () => { desk.Prof.ApplySet(id); if (View != null) View.Dirty = true; });
            c.Rect(x, ty, tw, th, Theme.RadiusPanel, on ? Theme.AccentCyanSoft : Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, h * .6f));
            c.Line(x, ty, tw, th, Theme.RadiusPanel, on ? 1.5f : 1, on ? Theme.AccentCyan : h > 0 ? Theme.BorderSubtle : Theme.BorderHairline);
            Pic(s.Scene, x + 10, ty + 10, tw - 20, 58, Theme.RadiusCard, ref made);
            c.Dot(x + 28, ty + 60, 14, Theme.BgVoid); c.Icon(Profiles.IcoOf(s.Ico), x + 20, ty + 52, 16, on ? Theme.AccentCyan : Theme.InkPrimary);
            if (on) c.Icon(Ico.Check, x + tw - 32, ty + 16, 16, Theme.AccentCyan);
            c.Text(C.En ? s.En : s.Ua, x + 12, ty + 92, 14.5f, Theme.InkPrimary, 2, 0, tw - 24);
            float ly = ty + 112; int n = 0; foreach (string l in Note.Wrap(c, C.En ? s.SubEn : s.SubUa, 11.5f, tw - 24)) { if (n++ == 2) break; c.Text(l, x + 12, ly, 11.5f, on ? Theme.AccentCyan : Theme.InkSecondary, 1, 0, tw - 24); ly += 15; }
        }
        return y + (sets.Length + 2) / 3 * (th + 12) + 6;
    }
    float DrawBanner(float y, uint col, string msg, string btnText, Action onClick)
    {
        c.Rect(X0, y, WW, 44, Theme.RadiusRow, Col.A(col, .16f));
        c.Line(X0, y, WW, 44, Theme.RadiusRow, 1, Col.A(col, .55f));
        c.Icon(Ico.Warn, X0 + 14, y + 13, 18, col);
        float rightReserve = btnText != "" ? 120 : 20;
        c.Text(msg, X0 + 42, y + 27, 13, Theme.InkPrimary, 1, 0, WW - 48 - rightReserve);
        if (btnText != "" && onClick != null)
            Theme.Button(c, ui, "hmbn", X0 + WW - 108, y + 7, 96, 30, btnText, onClick);
        return 54;
    }

    void PickBlock(string id, string title, string sub, (string n, bool on, Action f)[] items, ref float y)
    {
        float y0 = y, bh = 84;
        c.Rect(X0, y, WW, bh, Theme.RadiusRow, Theme.BgElevated);
        c.Text(title, X0 + 16, y + 24, 14, Theme.InkPrimary, 2, 0, WW - 370);
        if (sub != "") c.Text(sub, X0 + WW - 16, y + 24, 12, Theme.InkSecondary, 1, 2, 340);
        float px = X0 + 16;
        for (int i = 0; i < items.Length; i++)
        {
            var it = items[i];
            px += Chip(id + "_" + i, it.n, null, px, y + 40, it.on, it.f) + 8;
        }
        HighlightIf(id, y0, bh);
        y += bh + 8;
    }

    float ControlsPage()
    {
        float y = 70 - scroll; void S() { app.Save(); View.Dirty = true; }

        if (!OperatingSystem.IsWindows())
        {
            y += DrawBanner(y, Theme.AccentCyan, T("Linux-режим: глобальні хоткеї й системний трей доступні лише у Windows.", "Linux mode: global hotkeys and the system tray are Windows-only."), "", null);
            const float ch = 122;
            c.Rect(X0, y, WW, ch, Theme.RadiusRow, Theme.BgElevated);
            c.Line(X0, y, WW, ch, Theme.RadiusRow, 1, Theme.BorderHairline);
            c.Text(T("КЕРУВАННЯ НА LINUX (X11 / WAYLAND)", "LINUX CONTROLS (X11 / WAYLAND)"), X0 + 18, y + 26, 11, Theme.AccentCyan, 2, 0, WW - 36, 0.8f);
            c.Text(T("• Правий клік по порожньому робочому столу або повторний запуск YamatoCore відкриває Налаштування.", "• Right-click empty desktop or re-run YamatoCore to open Settings."), X0 + 18, y + 52, 13, Theme.InkPrimary, 1, 0, WW - 36);
            c.Text(T("• CLI-керування активною копією: --next (шпалери), --edit (режим редагування), --clean, --quit.", "• Single-instance CLI: --next (wallpaper), --edit (edit mode), --clean, --quit."), X0 + 18, y + 76, 13, Theme.InkPrimary, 1, 0, WW - 36);
            c.Text(T("• Примусовий вибір графічного бекенду: YAMATO_BACKEND=wayland або x11.", "• Force graphics backend manually: YAMATO_BACKEND=wayland or x11."), X0 + 18, y + 100, 13, Theme.InkSecondary, 1, 0, WW - 36);
            return y + ch + 16;
        }

        Head(T("Command Center і гарячі клавіші", "Command Center & hotkeys"), ref y);

        void SetPalHk(string hk) { C.PaletteHotkey = hk; ApplyHotkeys(); }
        PickBlock("palhk", "Command Palette", T("пошук, команди, програми і калькулятор", "search, commands, apps & calculator"), new (string, bool, Action)[]
        {
            ("Ctrl+Alt+Y", C.PaletteHotkey == "Ctrl+Alt+Y", () => SetPalHk("Ctrl+Alt+Y")),
            ("Ctrl+Shift+Space", C.PaletteHotkey == "Ctrl+Shift+Space", () => SetPalHk("Ctrl+Shift+Space")),
            ("Ctrl+Alt+K", C.PaletteHotkey == "Ctrl+Alt+K", () => SetPalHk("Ctrl+Alt+K")),
            (T("Вимкнено", "Off"), C.PaletteHotkey == "", () => SetPalHk("")),
        }, ref y);
        if (app.P.PaletteError != "")
        {
            c.Text(T("Конфлікт хоткея Palette: комбінація зайнята іншою програмою — виберіть іншу.", "Palette hotkey conflict: already taken by another app — pick another."), X0 + 4, y + 10, 12, Theme.StatusError, 1, 0, WW - 8);
            y += 24;
        }

        void SetQpHk(string hk) { C.QuickPanelHotkey = hk; ApplyHotkeys(); }
        PickBlock("qphk", "Quick Panel", T("основний доступ — системний трей", "primary access — system tray"), new (string, bool, Action)[]
        {
            (T("Лише трей", "Tray only"), C.QuickPanelHotkey == "", () => SetQpHk("")),
            ("Ctrl+Alt+Q", C.QuickPanelHotkey == "Ctrl+Alt+Q", () => SetQpHk("Ctrl+Alt+Q")),
            ("Ctrl+Shift+Y", C.QuickPanelHotkey == "Ctrl+Shift+Y", () => SetQpHk("Ctrl+Shift+Y")),
        }, ref y);
        if (app.P.QuickPanelError != "")
        {
            c.Text(T("Конфлікт хоткея Quick Panel: комбінація зайнята іншою програмою.", "Quick Panel hotkey conflict: already taken by another app."), X0 + 4, y + 10, 12, Theme.StatusError, 1, 0, WW - 8);
            y += 24;
        }

        Switch("corner", T("Кутовий тригер Quick Panel", "Bottom-right corner trigger"), T("вимкнено за замовчуванням; відкриває панель при наведенні в правий нижній кут", "off by default; opens panel on dwell in bottom-right corner"), C.CornerTrigger, () => { C.CornerTrigger = !C.CornerTrigger; S(); }, ref y);

        if (More("ctrl", ref y))
            Switch("altsp", T("Перехоплювати Alt+Space для Command Palette", "Capture Alt+Space for Command Palette"), T("опційно (вимкнено за замовчуванням; може заважати системному меню вікон)", "opt-in (off by default; overrides window system menu shortcut)"), C.AltSpaceOptIn, () => { C.AltSpaceOptIn = !C.AltSpaceOptIn; ApplyHotkeys(); }, ref y);
        if (more.Contains("ctrl"))
            Switch("wink", T("Перехоплювати клавішу Win замість меню «Пуск»", "Intercept Win key instead of Windows Start"), T("УВАГА: за замовчуванням клавіша Win завжди належить Windows Start", "CAUTION: Win key opens Windows Start by default"), C.WinKeyOptIn, () => { C.WinKeyOptIn = !C.WinKeyOptIn; ApplyHotkeys(); }, ref y);

        return y;
    }

    float ProfPage()
    {
        float y = 70 - scroll; Profiles pf = desk.Prof; thumbWant = false; bool made = false; void S() { app.Save(); View.Dirty = true; }

        // Status + AutoHold header card
        c.Rect(X0, y, WW, 54, Theme.RadiusRow, Theme.BgElevated);
        c.Line(X0, y, WW, 54, Theme.RadiusRow, 1, pf.AutoHold ? Theme.AccentViolet : Theme.BorderHairline);
        c.Text(pf.StatusText(), X0 + 16, y + 23, 14, Theme.InkPrimary, 2, 0, WW - 220);
        c.Text(pf.AutoHold ? T("Автоперемикання тимчасово зупинено", "Auto-switching paused manually") : T("Автоправила активні при збігу гри чи програми", "Auto rules trigger on configured apps/games"), X0 + 16, y + 42, 12, pf.AutoHold ? Theme.AccentViolet : Theme.InkSecondary, 1, 0, WW - 220);
        string holdLbl = pf.AutoHold ? T("Зняти паузу", "Resume auto") : T("Утримати", "Hold current");
        float hw = c.Measure(holdLbl, 13, 2) + 46;
        Chip("pfhold", holdLbl, Ico.Lock, X0 + WW - hw - 10, y + 11, pf.AutoHold, () => pf.ToggleAutoHold());
        y += 66;

        foreach (Prof p in C.Profs.ToArray())
        {
            bool on = p.Id == C.ProfCur, open = sel == p.Id; const float rh = 76; Prof q = p;
            float h = ui.Button(c, "pf" + p.Id, X0, y, WW - 58, rh, () => { pf.Go(q); View.Dirty = true; });
            c.Rect(X0, y, WW, rh, Theme.RadiusPanel, on ? Theme.AccentCyanSoft : Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, h * .6f));
            c.Line(X0, y, WW, rh, Theme.RadiusPanel, on ? 1.5f : 1, on ? Theme.AccentCyan : Theme.BorderHairline);
            Pic(p.Scene, X0 + 12, y + 11, 96, 54, Theme.RadiusCard, ref made);
            c.Dot(X0 + 100, y + 60, 13, Theme.BgVoid); c.Icon(Profiles.IcoOf(p.Ico), X0 + 92, y + 52, 16, on ? Theme.AccentCyan : Theme.InkPrimary);
            c.Text(p.Name, X0 + 128, y + 33, 15.5f, Theme.InkPrimary, 2, 0, WW - 200);
            c.Text(pf.Note(p) + (p.Lock ? T(" · зафіксовано", " · locked") : ""), X0 + 128, y + 55, 12.5f, on ? Theme.AccentCyan : Theme.InkSecondary, 1, 0, WW - 200);
            float e = ui.Button(c, "pe" + p.Id, X0 + WW - 50, y + 20, 36, 36, () => { sel = open ? "" : q.Id; text = q.Name; caret = text.Length; sure = false; });
            c.Dot(X0 + WW - 32, y + 38, 18, Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, open ? .7f : e));
            c.Icon(open ? Ico.Close : Ico.Pen, X0 + WW - 41, y + 29, 18, Theme.InkPrimary);
            y += rh + 8;
            if (!open) continue;

            Field(y, 48, T("Назва набору", "Set name")); y += 58;
            Switch("pg" + p.Id, T("Вмикати разом із грою", "Switch on with a game"), T("коли гру закрито, повернеться попередній набір", "the previous set comes back when the game exits"), p.Game, () => { q.Game = !q.Game; S(); }, ref y);
            Switch("pl" + p.Id, T("Не змінювати вміст", "Keep layout locked"), T("завжди вмикається таким, яким його збережено", "always restores exact saved widgets & scene"), p.Lock, () => { q.Lock = !q.Lock; if (q.Lock && q.Id == C.ProfCur) pf.Snap(q); S(); }, ref y);
            c.Text(T("Вмикати разом із програмою", "Trigger with applications"), X0 + 4, y + 18, 13.5f, Theme.InkSecondary, 2); y += 30;
            float x = X0;
            void Flow(float w) { x += w + 8; }
            foreach (var a in p.Apps.ToArray()) { var ap = a; float w = c.Measure(a.name + "  ×", 13, 2) + 28; if (x + w > X0 + WW) { x = X0; y += 40; } Flow(Chip("pa" + a.exe, a.name + "  ×", null, x, y, true, () => { q.Apps.Remove(ap); S(); })); }
            var cand = new List<(string exe, string name)>();
            if (desk.Shell.Tasks?.Groups is Dictionary<string, TGroup> gs) foreach (TGroup g in gs.Values) { string ex = System.IO.Path.GetFileName(g.Exe).ToLowerInvariant(); if (ex.EndsWith(".exe") && g.Name != "" && ex != "explorer.exe" && !cand.Exists(z => z.exe == ex)) cand.Add((ex, g.Name)); }
            foreach (var s in pf.Seen) if (!cand.Exists(z => z.exe == s.exe)) cand.Add(s);
            cand.RemoveAll(z => p.Apps.Exists(a => a.exe == z.exe)); if (cand.Count > 10) cand.RemoveRange(10, cand.Count - 10);
            foreach (var a in cand) { var ap = (a.exe, a.name.Length > 32 ? a.name.Substring(0, 32) : a.name); float w = c.Measure(ap.Item2, 13, 2) + 46; if (x + w > X0 + WW) { x = X0; y += 40; } Flow(Chip("pc" + a.exe, ap.Item2, Ico.Plus, x, y, false, () => { if (q.Apps.Count < 8) q.Apps.Add(ap); S(); })); }
            if (p.Apps.Count + cand.Count == 0) c.Text(T("Відкрийте програму, щоб прив’язати її сюди.", "Open any app to bind it here."), X0 + 4, y + 20, 13, Theme.InkMuted, 1);
            y += 46;
            x = X0;
            Flow(Chip("ps" + p.Id, T("Зберегти цей стіл", "Save current desktop"), Ico.Check, x, y, false, () => { pf.Snap(q); if (q.Id != C.ProfCur) { C.ProfCur = q.Id; C.ProfBack = ""; } S(); }));
            Flow(Chip("pdup" + p.Id, T("Дублювати", "Duplicate"), Ico.Layers, x, y, false, () => { Prof cp = pf.Duplicate(q); if (cp != null) { sel = cp.Id; text = cp.Name; caret = text.Length; sure = false; View.Dirty = true; } }));
            Chip("pd" + p.Id, sure ? T("Точно видалити?", "Really delete?") : T("Видалити", "Delete"), Ico.Trash, x, y, sure, () => { if (!sure) { sure = true; return; } sure = false; sel = ""; pf.Remove(q); S(); });
            y += 50;
        }

        HighlightIf("pnew", y, 46);
        float nh = ui.Button(c, "pnew", X0, y, WW, 46, () => { Prof n = pf.Add(); sel = n.Id; text = n.Name; caret = text.Length; View.Dirty = true; });
        c.Rect(X0, y, WW, 46, Theme.RadiusRow, Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, nh));
        c.Line(X0, y, WW, 46, Theme.RadiusRow, 1, nh > 0 ? Theme.BorderSubtle : Theme.BorderHairline);
        c.Icon(Ico.Plus, X0 + 16, y + 13, 20, Theme.AccentCyan);
        c.Text(T("Зберегти поточний стіл як новий набір", "Save the current desktop as a new set"), X0 + 46, y + 28, 14.5f, Theme.InkPrimary, 2); y += 60;

        Head(T("Готові набори", "Ready sets"), ref y);
        y = SetGrid(y, "pt", ref made);
        Head(T("Журнал останніх перемикань", "Recent switch log"), ref y);
        if (pf.History.Count == 0)
        {
            c.Text(T("Перемикань у цій сесії ще не було.", "No set switches in this session yet."), X0 + 4, y + 14, 12.5f, Theme.InkMuted, 1, 0, WW - 8);
            return y + 32;
        }
        for (int i = 0; i < pf.History.Count && i < 5; i++)
        {
            var ev = pf.History[i];
            c.Rect(X0, y, WW, 36, Theme.RadiusCard, Theme.BgSurfaceCard);
            c.Text(ev.Time, X0 + 14, y + 23, 12, Theme.InkMuted, 1, 0, 70);
            c.Text(ev.ProfileName, X0 + 88, y + 23, 13, Theme.InkPrimary, 2, 0, WW - 260);
            c.Text(ev.Reason, X0 + WW - 14, y + 23, 12, ev.Auto ? Theme.AccentCyan : Theme.InkSecondary, 1, 2, 170);
            y += 42;
        }
        return y;
    }

    bool clearSure;
    string clearResult = "";
    void Privacy(ref float y)
    {
        Head(T("ПРИВАТНІСТЬ", "PRIVACY"), ref y);
        Switch("history", T("Враховувати запуски програм", "Rank apps by launches"),
            T("Лише з Yamato. Локальні хеші шляхів за 30 днів.", "Yamato launches only. Local path hashes for 30 days."),
            C.RememberApps, () => { C.RememberApps = !C.RememberApps; app.Save(); }, ref y);
        Switch("track", T("Активність за добу", "Daily activity"),
            T("Назви програм і час лише за наявності віджета", "App names and time only while the widget is in use"),
            C.TrackActivity, () => { C.TrackActivity = !C.TrackActivity; app.Save(); }, ref y);
        Switch("fileindex", T("Пошук у моїх папках", "Search my folders"),
            T("До 25 000 назв і шляхів у пам’яті. Вимкнення очищає індекс.", "Up to 25,000 names and paths in memory. Turn off to clear."),
            C.SearchFiles, () => { C.SearchFiles = !C.SearchFiles; if (!C.SearchFiles) Files.Clear(); app.Save(); }, ref y);
        Theme.Button(c, ui, "privacyclear", X0, y, 248, 36,
            clearSure ? T("Видалити обидві історії?", "Delete both histories?") : T("Очистити локальну історію", "Clear local history"), () =>
            {
                if (!clearSure) { clearSure = true; return; }
                clearSure = false;
                bool cleared = AppUse.Clear() & Usage.Clear();
                clearResult = cleared ? T("Історію очищено", "History cleared") : T("Не всі файли вдалося очистити", "Some files could not be cleared");
                app.Changed();
            }, Ico.Trash);
        if (clearSure) Theme.Button(c, ui, "keepHistory", X0 + 262, y, 134, 36, T("Скасувати", "Cancel"), () => clearSure = false);
        else c.Text(clearResult, X0 + 262, y + 23, 13, Theme.InkSecondary, 1, 0, WW - 270);
        y += 56;
    }

    float SysPage()
    {
        float y = 70 - scroll; void F(int n) { C.Fps = n; app.Save(); }
        if (C.NewerFormat)
            y += DrawBanner(y, Theme.StatusWarn, T("Новіший формат налаштувань. Зміни не збережуться.", "Newer settings format. Changes will not be saved."), "", null);
        else if (C.WriteFailed)
            y += DrawBanner(y, Theme.StatusError, T("Зміни не збережено. Повторюємо запис.", "Changes not saved. Retrying."), T("Повторити", "Retry"), app.Save);
        else if (app.SafeMode)
            y += DrawBanner(y, Theme.StatusWarn, T("Safe Mode активний: хуки вимкнені, розмиття вимкнене, ліміт 30 FPS", "Safe Mode active: hooks off, blur off, 30 FPS cap"), "", null);

        // sections: language, startup, performance, monitors (only with more than one), updates, diagnostics, the danger zone
        Head(T("МОВА", "LANGUAGE"), ref y);
        Pick("lang", T("Мова інтерфейсу", "Interface language"), new (string, bool, Action)[] { ("Українська", !C.En, () => { C.En = false; app.Save(); }), ("English", C.En, () => { C.En = true; app.Save(); }) }, ref y);
        Head(T("ЗАПУСК", "STARTUP"), ref y);
        bool win = OperatingSystem.IsWindows();
        Switch("auto", win ? T("Запускати разом із Windows", "Start with Windows") : T("Запускати разом із системою", "Start with the system"),
            win ? T("після входу; панель задач і клавіша Win лишаються як були", "after sign-in; the taskbar and the Win key stay as they were") : T("XDG autostart (~/.config/autostart/yamato-core.desktop)", "XDG autostart (~/.config/autostart/yamato-core.desktop)"),
            app.P.Autostart, () => { app.P.Autostart = !app.P.Autostart; View.Dirty = true; }, ref y);
        Head(T("ПРОДУКТИВНІСТЬ", "PERFORMANCE"), ref y);
        Switch("lite", T("Легке скло (Lite Glass)", "Lite Glass mode"), T("без GPU-розмиття; знижує навантаження на вбудовану графіку", "skips GPU blur; lowers load on integrated graphics"), C.LiteGlass, () => { C.LiteGlass = !C.LiteGlass; app.Save(); }, ref y);
        Switch("rmot", T("Зменшення руху (Reduced Motion)", "Reduced Motion"), T("миттєві переходи без плавних зсувів", "instant UI transitions without slide animations"), C.ReducedMotion, () => { C.ReducedMotion = !C.ReducedMotion; app.Save(); }, ref y);
        Switch("eco", T("Економія на батареї", "Save the battery"), T("До 30 кадрів/с, до 60 під час взаємодії. Без аналізу аудіо", "Up to 30 FPS, 60 during interaction. Audio analysis off"), C.Eco, () => { C.Eco = !C.Eco; app.Save(); }, ref y);
        Pick("fps", T("Кадрів на секунду", "Frames per second"), new (string, bool, Action)[] { ("30", C.Fps == 30, () => F(30)), ("60", C.Fps == 60, () => F(60)), ("120", C.Fps == 120, () => F(120)), (T("Як екран", "Display Hz"), C.Fps == 240, () => F(240)) }, ref y);
        Privacy(ref y);
        if (app.Views.Count > 1)
        {
            Head(T("МОНІТОРИ", "MONITORS"), ref y);
            Switch("sync", T("Однакові шпалери на всіх моніторах", "Same wallpaper on all monitors"), "", C.Sync, () => { C.Sync = !C.Sync; app.Save(); }, ref y);
            if (!C.Sync) for (int i = 1; i < app.Views.Count; i++)
            {
                string id = app.Views[i].Id; int at = Array.FindIndex(Scenes.All, d => d.Key == app.SceneOf(app.Views[i])); void GoMon(int n) { C.MonScene[id] = Scenes.All[(n + Scenes.All.Length) % Scenes.All.Length].Key; app.Save(); }
                Pick("ms" + i, T("Монітор ", "Monitor ") + (i + 1), new (string, bool, Action)[] { ("<", false, () => GoMon(at - 1)), (at < 0 ? T("Своє", "Own") : C.En ? Scenes.All[at].En : Scenes.All[at].Ua, true, () => GoMon(at + 1)), (">", false, () => GoMon(at + 1)) }, ref y);
            }
        }

        Head(T("ДІАГНОСТИКА Й ОНОВЛЕННЯ", "DIAGNOSTICS & UPDATES"), ref y);
        float dy0 = y;
        string diagBtn = T("Зберегти діагностику", "Export diagnostics");
        float dbw = MathF.Max(148, c.Measure(diagBtn, 13, 2) + 28);
        c.Rect(X0, y, WW, 54, Theme.RadiusRow, Theme.BgElevated);
        c.Text(T("Діагностика системи (без приватних даних)", "Privacy-safe system diagnostics"), X0 + 16, y + 23, 14, Theme.InkPrimary, 1, 0, WW - dbw - 36);
        string diagSub = diagSaved != ""
            ? T("Збережено без приватних даних: ", "Saved without private data: ") + diagSaved
            : T("Технічний знімок без нотаток, задач, міста й шляхів користувача", "Technical snapshot without notes, tasks, city, or user paths");
        c.Text(diagSub, X0 + 16, y + 42, 12, diagSaved != "" ? Theme.AccentCyan : Theme.InkSecondary, 1, 0, WW - dbw - 36);
        Chip("sysdiag", diagBtn, null, X0 + WW - dbw - 12, y + 11, false, () =>
        {
            string outDir = string.IsNullOrEmpty(app.LogDir) ? app.P.DataDir : app.LogDir;
            string p = Diagnostics.WriteReport(outDir, "diag", app);
            diagSaved = p != "" ? System.IO.Path.GetFileName(p) : "error";
            View.Dirty = true;
        });
        HighlightIf("diag", dy0, 54);
        y += 62;

        // Updates: only on this click (no background check), GitHub Releases + SHA-256 of the release's SHA256SUMS.txt (src/System/Update.cs)
        float uy0 = y; var u = upd; int st = u.Stage; Updates.Release fr = u.Found;
        bool canFetch = OperatingSystem.IsWindows() && fr?.SetupUrl != null;
        string ubtn = st switch
        {
            1 => T("Перевіряю…", "Checking…"),
            3 => canFetch ? T("Завантажити ", "Download ") + fr.Tag : T("Сторінка релізу", "Release page"),
            4 => T("Завантажую…", "Downloading…"),
            5 => T("Встановити", "Install"),
            _ => T("Перевірити оновлення", "Check for updates"),
        };
        float ubw = MathF.Max(148, c.Measure(ubtn, 13, 2) + 28);
        c.Rect(X0, y, WW, 54, Theme.RadiusRow, Theme.BgElevated);
        c.Text(T("Оновлення · версія ", "Updates · version ") + AppInfo.Full, X0 + 16, y + 23, 14, Theme.InkPrimary, 1, 0, WW - ubw - 36);
        string usub = st switch
        {
            1 => T("Запит до GitHub Releases…", "Asking GitHub Releases…"),
            2 => T("У вас найновіша версія (", "You have the latest version (") + fr?.Tag + ")",
            3 => T("Доступна нова версія ", "A new version is available: ") + fr?.Tag,
            4 => T("Завантаження й перевірка SHA-256…", "Downloading and checking SHA-256…"),
            5 => T("SHA-256 збігається: ", "SHA-256 matches: ") + System.IO.Path.GetFileName(u.Setup),
            9 => T("Не вдалося: ", "Failed: ") + u.Note,
            _ => T("Лише за натисканням: один запит до GitHub Releases", "Only on click: one request to GitHub Releases"),
        };
        c.Text(usub, X0 + 16, y + 42, 12, st is 3 or 5 ? Theme.AccentCyan : st == 9 ? Theme.StatusWarn : Theme.InkSecondary, 1, 0, WW - ubw - 36);
        Chip("sysupd", ubtn, null, X0 + WW - ubw - 12, y + 11, false, () =>
        {
            void Dirty() { if (View != null) View.Dirty = true; }
            if (u.Busy) return;
            if (st == 3 && canFetch) u.Download(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "YamatoDesktop-update"), Dirty);
            else if (st == 3 && fr != null) app.P.OpenUrl(fr.Page);
            else if (st == 5 && u.Setup != null) app.P.OpenUrl(u.Setup);   // the installer closes the running Yamato itself (--quit, then taskkill)
            else u.Check(Dirty);
        });
        HighlightIf("upd", uy0, 54);
        y += 62;

        string bak = C.BackupInfo();
        if (bak != "") c.Text(T("Остання резервна копія: core.json.bak (", "Latest backup: core.json.bak (") + bak + ")", X0 + 4, y + 12, 12.5f, Theme.InkMuted, 1, 0, WW - 8);
        else c.Text(T("Налаштування: core.json, схема v", "Settings: core.json, schema v") + Config.Ver, X0 + 4, y + 12, 12.5f, Theme.InkMuted, 1, 0, WW - 8);
        c.Text(GL.Str(GL.RENDERER).Split('/')[0], X0 + WW - 4, y + 12, 12, Theme.InkMuted, 1, 2, WW / 2);
        y += 30;

        // the danger zone: each button asks once more before it acts; the reset can still be taken back with "Undo" (desktop and sets)
        Head(T("НЕБЕЗПЕЧНА ЗОНА", "DANGER ZONE"), ref y);
        string rstT = resetSure ? T("Точно скинути?", "Confirm reset?") : T("Скинути налаштування", "Reset settings"), quitT = quitSure ? T("Точно вимкнути?", "Really turn off?") : T("Вимкнути Yamato", "Turn Yamato off");
        float rbw = Theme.ButtonWidth(c, rstT, Ico.Reset), qbw = Theme.ButtonWidth(c, quitT, Ico.Close);
        HighlightIf("rst", y + 6, 42);
        Theme.Button(c, ui, "sysrst", X0, y + 6, rbw, 42, rstT, () =>
        {
            if (!resetSure) { resetSure = true; return; }
            resetSure = false; desk.Remember("Налаштування скинуто", "Settings reset"); C.ResetDefaults(); ApplyPreset(0); ApplyHotkeys();
        }, Ico.Reset, danger: resetSure);
        Theme.Button(c, ui, "quit", X0 + rbw + 12, y + 6, qbw, 42, quitT, () => { if (!quitSure) { quitSure = true; return; } app.P.Quit = true; }, Ico.Close, danger: true);
        c.Text(T("Задачі, нагадування й нотатка лишаються після скидання", "Tasks, reminders and the note stay after a reset"), X0 + 4, y + 72, 12, Theme.InkMuted, 1, 0, WW - 8);        return y + 96;
    }
}
