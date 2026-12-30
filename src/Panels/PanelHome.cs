using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Settings Home, Controls & Command Center, Profiles, and System pages (`Panel` partial).</summary>
sealed partial class Panel
{
    public void ApplyHotkeys()
    {
        app.P.SetHotkeys(C.WinKeyOptIn, C.AltSpaceOptIn, C.PaletteHotkey, C.QuickPanelHotkey, C.EditHotkey);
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
        else if (app.P.LayerError == "animations")
            y += DrawBanner(y, Theme.StatusWarn, T("Шпалери не видно: у Windows вимкнено «Показувати анімацію»", "Wallpaper hidden: “Show animations in Windows” is off"), T("Увімкнути", "Turn on"), () => app.P.OpenUrl(W32.Win11 ? "ms-settings:easeofaccess-visualeffects" : "ms-settings:easeofaccess-display"));
        else if (app.P.LayerError != "")
            y += DrawBanner(y, Theme.StatusWarn, T("Шпалери не видно: Провідник ще не дав місця за іконками. Пробую знову.", "Wallpaper hidden: Explorer gave no place behind the icons yet. Trying again."), "", null);
        else if (app.SafeMode)
            y += DrawBanner(y, Theme.StatusWarn, T("Активний Safe Mode (30 FPS, без хуків і розмиття)", "Safe Mode active (30 FPS, hooks and blur disabled)"), "", null);
        else if (C.ReadFailedWithoutBackup)
            y += DrawBanner(y, Theme.StatusError, T("Не вдалося прочитати core.json (збереження призупинено)", "Failed to read core.json (saving paused to protect data)"), T("Скинути", "Reset"), () => { C.ResetDefaults(); ApplyPreset(0); ApplyHotkeys(); });
        else if (C.ConfigRecoveredFromBackup)
            y += DrawBanner(y, Theme.StatusWarn, T("Конфігурацію відновлено з резервної копії core.json.bak", "Configuration recovered from backup core.json.bak"), "OK", () => { C.ConfigRecoveredFromBackup = false; app.Save(); });
        else if (Upd.New is Updates.Release fresh)
            y += DrawBanner(y, Theme.AccentCyan, T("Доступне оновлення ", "Update available: ") + fresh.Ver, T("Оновити", "Update"), () => ShowUpdate(true), Ico.Load);

        thumbWant = false;
        OverviewHero(y, ref made);
        y += 208;
        for (int i = 0; i < 3; i++)
        {
            int mode = i;
            float w = (WW - 20) / 3, x = X0 + i * (w + 10);
            bool selected = mode == C.PowerMode;
            float hover = ui.Button(c, "hmMode" + i, x, y, w, 56, () => ChooseMode(mode));
            c.Rect(x, y, w, 56, 12, selected ? Theme.AccentCyanSoft : Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, hover));
            c.Line(x, y, w, 56, 12, 1, selected ? Theme.AccentCyan : Theme.BorderHairline);
            c.Icon(i == 0 ? Ico.Layers : i == 1 ? Ico.Sliders : Ico.Battery, x + 14, y + 17, 22, selected ? Theme.AccentCyan : Theme.InkSecondary);
            c.Text(C.ModeName(i), x + 48, y + 23, 14, Theme.InkPrimary, 2);
            string label = i == 0 ? T("Частота екрана", "Display refresh") : i == 1 ? "60 FPS  ·  Glass" : "30 FPS  ·  Lite";
            c.Text(label, x + 48, y + 42, 12, Theme.InkSecondary, 1, 0, w - 64);
            if (selected) c.Icon(Ico.Check, x + w - 29, y + 11, 16, Theme.AccentCyan);
        }
        y += 74;
        Head(T("ПРЕСЕТИ", "PRESETS"), ref y);
        float more = ui.Button(c, "hmAll", X0 + WW - 168, y - 34, 168, 28, () => Go("presets"));
        c.Text(T("Усі пресети", "All presets") + " (" + Profiles.Sets.Length + ") →", X0 + WW - 2, y - 14, 13, more > 0 ? Theme.InkPrimary : Theme.AccentCyan, 2, 2);
        y = PresetCards(y, ref made, compact: true);
        // the quick actions are the same commands as the Quick Panel and the tray (Commands.cs); everything else lives on its own page
        Head(T("ШВИДКІ ДІЇ", "QUICK ACTIONS"), ref y);
        float ax = X0;
        foreach (string id in new[] { "clean", "next", "pausebg" })
        {
            CommandDef d = Commands.Get(id); string cid = id;
            ax += Chip("hmc" + id, Commands.Short(desk, d), Commands.IconOf(desk, d), ax, y, Commands.IsOn(desk, id), () => desk.Command(cid)) + 8;
        }
        var saver = app.Saver;
        bool restore = saver.Active || saver.Recovery;
        string action = saver.Busy ? T("Зачекайте…", "Working…") : restore ? T("Відновити", "Restore") : T("Економія", "Power saver");
        ax += Chip("homeSaver", action, saver.Warning ? Ico.Warn : Ico.Battery, ax, y, restore, () =>
        {
            if (app.SafeMode || app.Report || !restore && !LaptopSaver.Selected(C)) Go("saver");
            else app.ToggleSaver();
        }) + 8;
        Chip("homeSaverSetup", T("Дії", "Actions"), Ico.Sliders, ax, y, false, () => Go("saver"));
        y += 6;
        return y + 46;
    }

    float DrawBanner(float y, uint col, string msg, string btnText, Action onClick, string ico = null)
    {
        c.Rect(X0, y, WW, 44, Theme.RadiusRow, Col.A(col, .16f));
        c.Line(X0, y, WW, 44, Theme.RadiusRow, 1, Col.A(col, .55f));
        c.Icon(ico ?? Ico.Warn, X0 + 14, y + 13, 18, col);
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
        PickBlock("palhk", T("Пошук", "Search"), T("програми, проєкти, файли, вікна, калькулятор", "apps, projects, files, windows, calculator"), new (string, bool, Action)[]
        {
            ("Alt+Space", C.PaletteHotkey == "Alt+Space", () => SetPalHk("Alt+Space")),
            ("Ctrl+Alt+Y", C.PaletteHotkey == "Ctrl+Alt+Y", () => SetPalHk("Ctrl+Alt+Y")),
            ("Ctrl+Shift+Space", C.PaletteHotkey == "Ctrl+Shift+Space", () => SetPalHk("Ctrl+Shift+Space")),
            ("Ctrl+Alt+K", C.PaletteHotkey == "Ctrl+Alt+K", () => SetPalHk("Ctrl+Alt+K")),
            (T("Вимкнено", "Off"), C.PaletteHotkey == "", () => SetPalHk("")),
        }, ref y);
        if (app.P.PaletteError != "")
        {
            c.Text(C.PaletteHotkey == "Alt+Space" ? T("Alt+Space зайняла інша програма. Поки що пошук відкриває Ctrl+Alt+Y.", "Alt+Space is taken by another app. For now Ctrl+Alt+Y opens the search.") : T("Конфлікт хоткея Palette: комбінація зайнята іншою програмою — виберіть іншу.", "Palette hotkey conflict: already taken by another app — pick another."), X0 + 4, y + 10, 12, Theme.StatusError, 1, 0, WW - 8);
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

        void SetEdHk(string hk) { C.EditHotkey = hk; ApplyHotkeys(); }
        PickBlock("edhk", T("Редагування столу", "Edit desktop"), T("показує кнопки й сітку для всіх віджетів", "shows the buttons and the grid of all widgets"), new (string, bool, Action)[]
        {
            ("Ctrl+Alt+E", C.EditHotkey == "Ctrl+Alt+E", () => SetEdHk("Ctrl+Alt+E")),
            ("Ctrl+Shift+E", C.EditHotkey == "Ctrl+Shift+E", () => SetEdHk("Ctrl+Shift+E")),
            ("Ctrl+Alt+W", C.EditHotkey == "Ctrl+Alt+W", () => SetEdHk("Ctrl+Alt+W")),
            ("Ctrl+F2", C.EditHotkey == "Ctrl+F2", () => SetEdHk("Ctrl+F2")),
            (T("Вимкнено", "Off"), C.EditHotkey == "", () => SetEdHk("")),
        }, ref y);
        if (app.P.EditError != "")
        {
            c.Text(T("Цю комбінацію зайняла інша програма. Виберіть іншу.", "Another app holds this combination. Pick another one."), X0 + 4, y + 10, 12, Theme.StatusError, 1, 0, WW - 8);
            y += 24;
        }

        Switch("corner", T("Кутовий тригер Quick Panel", "Bottom-right corner trigger"), T("вимкнено за замовчуванням; відкриває панель при наведенні в правий нижній кут", "off by default; opens panel on dwell in bottom-right corner"), C.CornerTrigger, () => { C.CornerTrigger = !C.CornerTrigger; S(); }, ref y);

        if (More("ctrl", ref y))
            Switch("altsp", T("Перехоплювати Alt+Space, навіть якщо її тримає інша програма", "Capture Alt+Space even when another app holds it"), T("опційно (вимкнено за замовчуванням; може заважати системному меню вікон)", "opt-in (off by default; overrides window system menu shortcut)"), C.AltSpaceOptIn, () => { C.AltSpaceOptIn = !C.AltSpaceOptIn; ApplyHotkeys(); }, ref y);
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

        const float rh = 76; Rows((a, b) => { Prof t = C.Profs[a]; C.Profs.RemoveAt(a); C.Profs.Insert(b, t); });
        void Row(int i, float at)
        {
            Prof q = C.Profs[i]; bool on = q.Id == C.ProfCur, open = sel == q.Id, up = dragAt == i; float gx = C.Profs.Count > 1 ? 22 : 0;
            float h = ui.Button(c, "pf" + q.Id, X0 + gx, at, WW - 58 - gx, rh, () => { pf.Go(q); View.Dirty = true; });
            if (up) c.Shadow(X0, at + 8, WW, rh, Theme.RadiusPanel, 20, 0x60000000);
            if (up || on) c.Rect(X0, at, WW, rh, Theme.RadiusPanel, Theme.BgElevated);   // the soft accent of the row in use lies on it
            c.Rect(X0, at, WW, rh, Theme.RadiusPanel, on ? Theme.AccentCyanSoft : Theme.BgElevated); if (!on && (up || h > 0)) c.Rect(X0, at, WW, rh, Theme.RadiusPanel, Col.A(Theme.BgSurfaceHover, up ? .7f : h * .7f));
            c.Line(X0, at, WW, rh, Theme.RadiusPanel, on || up ? 1.5f : 1, up ? Theme.BorderFocus : on ? Theme.AccentCyan : Theme.BorderHairline);
            Grip(i, X0 + 2, at, rh);
            Pic(q.Scene, X0 + gx + 12, at + 11, 96, 54, Theme.RadiusCard, ref made);
            c.Dot(X0 + gx + 100, at + 60, 13, Theme.BgVoid); c.Icon(Profiles.IcoOf(q.Ico), X0 + gx + 92, at + 52, 16, on ? Theme.AccentCyan : Theme.InkPrimary);
            c.Text(q.Name, X0 + gx + 128, at + 33, 15.5f, Theme.InkPrimary, 2, 0, WW - 200 - gx);
            c.Text(pf.Note(q) + (q.Lock ? T(" · зафіксовано", " · locked") : ""), X0 + gx + 128, at + 55, 12.5f, on ? Theme.AccentCyan : Theme.InkSecondary, 1, 0, WW - 200 - gx);
            float e = ui.Button(c, "pe" + q.Id, X0 + WW - 50, at + 20, 36, 36, () => { sel = open ? "" : q.Id; text = q.Name; caret = text.Length; sure = false; });
            c.Dot(X0 + WW - 32, at + 38, 18, Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, open ? .7f : e));
            c.Icon(open ? Ico.Close : Ico.Pen, X0 + WW - 41, at + 29, 18, Theme.InkPrimary);
        }
        for (int n = 0; n < C.Profs.Count; n++)
        {
            Prof p = C.Profs[n], q = p;
            if (Stand(p.Id, y, rh, 0, C.Profs.Count - 1, out float at)) Row(n, at);
            y += rh + 8;
            if (sel != p.Id || dragAt == n) continue;

            Field(y, 48, T("Назва столу", "Desktop name")); y += 58;
            Switch("pg" + p.Id, T("Вмикати разом із грою", "Switch on with a game"), T("коли гру закрито, повернеться попередній стіл", "the previous desktop comes back when the game exits"), p.Game, () => { q.Game = !q.Game; S(); }, ref y);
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
        if (Lifted(out int hand, out float hy)) Row(hand, hy);

        HighlightIf("pnew", y, 46);
        float nh = ui.Button(c, "pnew", X0, y, WW, 46, () => { Prof n = pf.Add(); sel = n.Id; text = n.Name; caret = text.Length; View.Dirty = true; });
        c.Rect(X0, y, WW, 46, Theme.RadiusRow, Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, nh));
        c.Line(X0, y, WW, 46, Theme.RadiusRow, 1, nh > 0 ? Theme.BorderSubtle : Theme.BorderHairline);
        c.Icon(Ico.Plus, X0 + 16, y + 13, 20, Theme.AccentCyan);
        c.Text(T("Зберегти копію поточного столу", "Save a copy of this desktop"), X0 + 46, y + 28, 14.5f, Theme.InkPrimary, 2); y += 60;

        Theme.Button(c, ui, "toPresets", X0, y, WW, 40, T("Переглянути пресети", "Explore presets"), () => Go("presets"), Ico.Layers);
        y += 58;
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
        Switch("history", T("Пам’ятати, що я відкриваю", "Remember what I open"),
            T("Для «Нещодавнього» в пошуку. Лише з Yamato, хеші шляхів за 30 днів.", "For Recent in the search. Yamato only, path hashes for 30 days."),
            C.RememberApps, () => { C.RememberApps = !C.RememberApps; app.Save(); }, ref y);
        Switch("track", T("Активність за добу", "Daily activity"),
            T("Назви програм і час лише за наявності віджета", "App names and time only while the widget is in use"),
            C.TrackActivity, () => { C.TrackActivity = !C.TrackActivity; app.Save(); }, ref y);
        Switch("fileindex", T("Пошук у моїх папках", "Search my folders"),
            T("До 30 000 назв і шляхів у пам’яті. Вимкнення очищає індекс.", "Up to 30,000 names and paths in memory. Turn off to clear."),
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
        float y = 70 - scroll;
        if (C.NewerFormat)
            y += DrawBanner(y, Theme.StatusWarn, T("Новіший формат налаштувань. Зміни не збережуться.", "Newer settings format. Changes will not be saved."), "", null);
        else if (C.WriteFailed)
            y += DrawBanner(y, Theme.StatusError, T("Зміни не збережено. Повторюємо запис.", "Changes not saved. Retrying."), T("Повторити", "Retry"), app.Save);
        else if (app.SafeMode)
            y += DrawBanner(y, Theme.StatusWarn, T("Safe Mode активний: хуки вимкнені, розмиття вимкнене, ліміт 30 FPS", "Safe Mode active: hooks off, blur off, 30 FPS cap"), "", null);

        // sections: a new version if there is one, language, startup, performance, monitors (only with more than one), updates, diagnostics, the danger zone
        bool news = Upd.New != null; if (news) { Head(T("ОНОВЛЕННЯ", "UPDATE"), ref y); UpdateRow(ref y); }
        Head(T("МОВА", "LANGUAGE"), ref y);
        Pick("lang", T("Мова інтерфейсу", "Interface language"), new (string, bool, Action)[] { ("Українська", !C.En, () => { C.En = false; app.Save(); }), ("English", C.En, () => { C.En = true; app.Save(); }) }, ref y);
        Head(T("ЗАПУСК", "STARTUP"), ref y);
        bool win = OperatingSystem.IsWindows();
        Switch("auto", win ? T("Запускати разом із Windows", "Start with Windows") : T("Запускати разом із системою", "Start with the system"),
            win ? T("після входу; панель задач і клавіша Win лишаються як були", "after sign-in; the taskbar and the Win key stay as they were") : T("XDG autostart (~/.config/autostart/yamato-core.desktop)", "XDG autostart (~/.config/autostart/yamato-core.desktop)"),
            app.P.Autostart, () => { app.P.Autostart = !app.P.Autostart; View.Dirty = true; }, ref y);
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

        if (!news) UpdateRow(ref y);
        Switch("upauto", T("Повідомляти про нові версії", "Tell me about new versions"), T("питає GitHub після запуску й двічі на день, без даних про тебе", "asks GitHub after the start and twice a day, with no data about you"), C.UpdateCheck, () => { C.UpdateCheck = !C.UpdateCheck; app.Save(); }, ref y);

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
        c.Text(T("Задачі, нагадування й нотатка лишаються після скидання", "Tasks, reminders and the note stay after a reset"), X0 + 4, y + 72, 12, Theme.InkMuted, 1, 0, WW - 8);
        return y + 96;
    }

    /// <summary>the page of the system at the row of the updates; start: the download begins at once (the user has pressed "Update")</summary>
    internal void ShowUpdate(bool start) { Show("sys"); highlightKey = "upd"; highlightUntil = app.Now + 3.5; scrolledToHit = false; if (start && Upd.Stage == 3) UpdateStep(); }
    static bool CanFetch(Updates.Release r) => OperatingSystem.IsWindows() && r?.SetupUrl != null;
    /// <summary>what the button of the row does now: asks, downloads or installs</summary>
    internal void UpdateStep()
    {
        void Dirty() { if (View != null) View.Dirty = true; }
        var u = Upd; int st = u.Stage; Updates.Release r = u.Found; if (u.Busy) return;
        if (st == 3 && CanFetch(r)) u.Download(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "YamatoDesktop-update"), Dirty);
        else if (st == 3 && r != null) app.P.OpenUrl(r.Page);
        else if (st == 5 && u.Setup != null)
        {   // the installer closes nobody and refuses to work over a running Yamato, so Yamato leaves by itself; the last page of the installer starts it again
            if (app.P.Install(u.Setup)) { desk.Command("quit"); return; }
            u.Note = T("інсталятор не відкрився", "the installer did not open"); u.Stage = 9; Dirty();
        }
        else u.Check(Dirty);
    }
    /// <summary>GitHub Releases + SHA-256 of the release's SHA256SUMS.txt (src/System/Update.cs)</summary>
    void UpdateRow(ref float y)
    {
        float uy0 = y; var u = Upd; int st = u.Stage; Updates.Release fr = u.Found; bool canFetch = CanFetch(fr), news = u.New != null;
        string ubtn = st switch
        {
            1 => T("Перевіряю…", "Checking…"),
            3 => canFetch ? T("Завантажити ", "Download ") + fr.Tag : T("Сторінка релізу", "Release page"),
            4 => T("Завантажую…", "Downloading…"),
            5 => T("Встановити", "Install"),
            _ => T("Перевірити оновлення", "Check for updates"),
        };
        float ubw = MathF.Max(148, news ? Theme.ButtonWidth(c, ubtn, Ico.Load) : c.Measure(ubtn, 13, 2) + 28), end = X0 + WW - ubw - 12, h = news ? 64 : 54;
        c.Rect(X0, y, WW, h, Theme.RadiusRow, news ? Theme.AccentCyanSoft : Theme.BgElevated); if (news) c.Line(X0, y, WW, h, Theme.RadiusRow, 1, Theme.AccentCyan);
        if (news) { string what = T("Що нового", "What is new"); float nw = Theme.ButtonWidth(c, what); end -= nw + 8; Theme.Button(c, ui, "sysnews", end, y + 13, nw, 38, what, () => app.P.OpenUrl(fr.Page)); }
        c.Text(news ? T("Доступне оновлення ", "Update available: ") + fr.Ver : T("Оновлення · версія ", "Updates · version ") + AppInfo.Full, X0 + 16, y + (news ? 28 : 23), 14, Theme.InkPrimary, news ? 2 : 1, 0, end - X0 - 28);
        string usub = st switch
        {
            1 => T("Запит до GitHub Releases…", "Asking GitHub Releases…"),
            2 => T("У вас найновіша версія (", "You have the latest version (") + fr?.Tag + ")",
            3 => T("Зараз стоїть ", "You have ") + AppInfo.Full + T(". Налаштування лишаться", ". Your settings stay"),
            4 => T("Завантаження й перевірка SHA-256…", "Downloading and checking SHA-256…"),
            5 => T("Yamato закриється, відкриється інсталятор", "Yamato closes, the installer opens"),
            9 => T("Не вдалося: ", "Failed: ") + u.Note,
            _ => T("Один запит до GitHub Releases", "One request to GitHub Releases"),
        };
        c.Text(usub, X0 + 16, y + (news ? 47 : 42), 12, st == 5 || news && st == 4 ? Theme.AccentCyan : st == 9 ? Theme.StatusWarn : Theme.InkSecondary, 1, 0, end - X0 - 28);
        if (news) Theme.Button(c, ui, "sysupd", X0 + WW - ubw - 12, y + 13, ubw, 38, ubtn, UpdateStep, u.Busy ? null : Ico.Load, primary: true, enabled: !u.Busy);
        else Chip("sysupd", ubtn, null, X0 + WW - ubw - 12, y + 11, false, UpdateStep);
        HighlightIf("upd", uy0, h);
        y += h + 8;
    }
}
