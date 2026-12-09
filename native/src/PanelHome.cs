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

    public void ApplyPreset(int preset)
    {
        C.Own = ""; C.Fit = 0; C.Style = 0; C.CleanDesktop = false;
        C.Places.Clear();
        switch (preset)
        {
            case 1:
                C.Scene = "aurora"; C.Dim = 15; C.Palette = "mono";
                C.Places.AddRange(desk.Lay(new[] { ("clock", 4, 1), ("tasks", 2, 1), ("rem", 2, 1), ("timer", 1, 1), ("act", 1, 1) }));
                break;
            case 2:
                C.Scene = "glass"; C.Dim = 0; C.Palette = "scene";
                C.Places.AddRange(desk.Lay(new[] { ("clock", 4, 1) }));
                break;
            default:
                C.Scene = "glass"; C.Dim = 0; C.Palette = "scene";
                C.Places.AddRange(desk.Lay(new[] { ("clock", 4, 1), ("now", 2, 1), ("pc", 1, 1), ("cal", 1, 1), ("wx", 1, 1) }));
                break;
        }
        desk.Arrange();
        app.Save();
        app.Animate(.5);
        if (View != null) View.Dirty = true;
    }

    int CurrentPreset()
    {
        if (C.Scene == "aurora" && C.Dim == 15 && C.Places.Exists(p => p.Key == "tasks")) return 1;
        if (C.Scene == "glass" && C.Places.Count == 1 && C.Places[0].Key == "clock") return 2;
        if (C.Scene == "glass" && C.Places.Exists(p => p.Key == "now") && C.Places.Exists(p => p.Key == "wx")) return 0;
        return -1;
    }

    float HomePage()
    {
        float y = 70 - scroll; bool made = false;

        if (app.SafeMode)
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
        c.Text($"{mons} · {m0.Hz} Hz{gpu} · v5 OK", tx, y + 63, 12.5f, Theme.InkSecondary, 1, 0, tw);
        Theme.Button(c, ui, "hmedit", X0 + WW - ebw - 14, y + 33, ebw, 38, editTxt, () => { Close(); desk.Command("edit"); }, Ico.Pen, primary: true);
        y += hh + 18;

        // 3 Quick Presets
        Head(T("ШВИДКІ ПРЕСЕТИ YAMATO", "QUICK YAMATO PRESETS"), ref y);
        int curPre = CurrentPreset();
        var presets = new (string title, string sub)[]
        {
            (T("Баланс", "Balance"), T("Скло · 5 віджетів", "Glass · 5 widgets")),
            (T("Продуктивність", "Productivity"), T("Фокус · Задачі · Таймер", "Focus · Tasks · Timer")),
            (T("Чистий стіл", "Clean desktop"), T("Лише сцена й годинник", "Scene & clock only")),
        };
        float pw = (WW - 26) / 3, ph = 72;
        for (int i = 0; i < 3; i++)
        {
            int idx = i; bool on = curPre == i;
            float px = X0 + i * (pw + 13);
            float hv = ui.Button(c, "hmpre" + i, px, y, pw, ph, () => ApplyPreset(idx));
            c.Rect(px, y, pw, ph, Theme.RadiusRow, on ? Theme.AccentCyanSoft : Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, hv * .6f));
            c.Line(px, y, pw, ph, Theme.RadiusRow, on ? 1.5f : 1, on ? Theme.AccentCyan : Theme.BorderHairline);
            c.Text(presets[i].title, px + 16, y + 31, 14.5f, Theme.InkPrimary, 2, 0, pw - 32);
            c.Text(presets[i].sub, px + 16, y + 52, 12, on ? Theme.AccentCyan : Theme.InkSecondary, 1, 0, pw - 32);
        }
        y += ph + 18;

        // Core toggles
        Head(T("ОСНОВНІ ПАРАМЕТРИ", "CORE SETTINGS"), ref y);
        bool win = OperatingSystem.IsWindows();
        Switch("auto",
            win ? T("Запускати разом із Windows", "Start with Windows") : T("Запускати разом із системою", "Start with system"),
            win ? T("без браузера; Windows Taskbar і клавіша Win лишаються незмінними", "no browser; Windows Taskbar & Win key stay default") : T("без браузера; XDG autostart (~/.config/autostart/yamato-core.desktop)", "no browser; XDG autostart (~/.config/autostart/yamato-core.desktop)"),
            app.P.Autostart, () => { app.P.Autostart = !app.P.Autostart; View.Dirty = true; }, ref y);
        Switch("lite", T("Легке скло (Lite Glass)", "Lite Glass mode"), T("матова прозорість без GPU-розмиття для слабших відеокарт і економії", "matte translucency without GPU blur for laptops and battery"), C.LiteGlass, () => { C.LiteGlass = !C.LiteGlass; app.Save(); }, ref y);
        Switch("rmot", T("Зменшення руху (Reduced Motion)", "Reduced Motion"), T("спрощені й миттєві переходи панелей та віджетів", "faster transitions for panels and widgets"), C.ReducedMotion, () => { C.ReducedMotion = !C.ReducedMotion; app.Save(); }, ref y);

        // Weather privacy quick row
        float wy0 = y;
        c.Rect(X0, y, WW, 54, Theme.RadiusRow, Theme.BgElevated);
        c.Text(T("Приватність погоди (ручний вибір міста)", "Weather privacy (manual city selection)"), X0 + 16, y + 23, 14, Theme.InkPrimary, 1, 0, WW - 120);
        string city = C.WCity != "" ? C.WCity : T("Місто не вибрано", "No city chosen");
        string geo = C.IpGeoConsent ? T("IP-геолокація увімкнена", "IP geolocation enabled") : T("IP-геолокація вимкнена за замовчуванням", "IP geolocation disabled by default");
        c.Text($"{city} · {geo}", X0 + 16, y + 42, 12, Theme.InkSecondary, 1, 0, WW - 120);
        float wbw = c.Measure(T("Змінити", "Change"), 13, 2) + 28;
        Chip("hmwx", T("Змінити", "Change"), null, X0 + WW - wbw - 12, y + 11, false, () => Go("wid:wx"));
        HighlightIf("wxip", wy0, 54);
        y += 66;

        // Footer bar: backup info + onboarding + safe reset
        string bak = C.BackupInfo();
        string bakTxt = bak != "" ? T("Резервна копія: core.json.bak (", "Backup: core.json.bak (") + bak + ")" : T("Локальне збереження core.json (схема v5)", "Local storage core.json (schema v5)");
        c.Text(bakTxt, X0 + 2, y + 20, 12, Theme.InkMuted, 1, 0, WW - 330);
        float rx = X0 + WW;
        float rsw = c.Measure(resetSure ? T("Точно скинути?", "Confirm reset?") : T("Скинути до стандартних", "Reset defaults"), 13, 2) + 32;
        rx -= rsw;
        HighlightIf("rst", y, 32);
        Chip("rst", resetSure ? T("Точно скинути?", "Confirm reset?") : T("Скинути до стандартних", "Reset defaults"), null, rx, y, resetSure, () =>
        {
            if (!resetSure) { resetSure = true; return; }
            resetSure = false; C.ResetDefaults(); ApplyPreset(0); ApplyHotkeys();
        });
        string onbTxt = T("Знайомство (Onboarding)", "Run onboarding");
        float ow = c.Measure(onbTxt, 13, 2) + 32;
        HighlightIf("onb", y, 32);
        Chip("onb", onbTxt, null, rx - ow - 8, y, false, () => StartOnboarding(false));

        return y + 46;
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
        float y = 70 - scroll; Shell sh = desk.Shell; TaskSys t = sh.Tasks; void S() { app.Save(); View.Dirty = true; }

        if (!OperatingSystem.IsWindows())
        {
            y += DrawBanner(y, Theme.AccentCyan, T("Linux-режим 2.0: глобальні хоткеї, трей, Док і Верхня панель доступні лише у Windows.", "Linux 2.0 mode: global hotkeys, system tray, Dock, and Top Bar are Windows-only."), "", null);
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

        if (!C.SimpleMode || C.AltSpaceOptIn)
            Switch("altsp", T("Перехоплювати Alt+Space для Command Palette", "Capture Alt+Space for Command Palette"), T("опційно (вимкнено за замовчуванням; може заважати системному меню вікон)", "opt-in (off by default; overrides window system menu shortcut)"), C.AltSpaceOptIn, () => { C.AltSpaceOptIn = !C.AltSpaceOptIn; ApplyHotkeys(); }, ref y);
        if (!C.SimpleMode || C.WinKeyOptIn)
            Switch("wink", T("Перехоплювати клавішу Win замість меню «Пуск»", "Intercept Win key instead of Windows Start"), T("УВАГА: за замовчуванням клавіша Win завжди належить Windows Start", "CAUTION: Win key opens Windows Start by default"), C.WinKeyOptIn, () => { C.WinKeyOptIn = !C.WinKeyOptIn; ApplyHotkeys(); }, ref y);

        Head(T("Додаткові панелі (вимкнено за замовчуванням)", "Optional panels (off by default)"), ref y);
        if (t == null && OperatingSystem.IsWindows()) { sh.Sync(); t = sh.Tasks; }
        if (t == null)
        {
            c.Text(T("Док і верхній бар наразі доступні лише у Windows-сесії.", "Dock and Top Bar require Windows desktop shell integration."), X0 + 2, y + 16, 13.5f, Theme.InkSecondary, 1, 0, WW);
            return y + 40;
        }

        Switch("don", T("Док-панель (опційно)", "Dock (optional)"), T("програми й відкриті вікна внизу екрана; вимкнена за замовчуванням", "apps and windows at screen bottom; disabled by default"), C.DockOn, () => { C.DockOn = !C.DockOn; desk.Arrange(); S(); }, ref y);
        if (!C.SimpleMode || C.BarOn)
            Switch("bon", T("Верхня панель (експериментально)", "Top bar (experimental)"), T("верхня смужка з меню та годинником; за замовчуванням вимкнена", "top bar with menus & clock; disabled by default"), C.BarOn, () => { C.BarOn = !C.BarOn; S(); }, ref y);

        if (C.DockOn)
        {
            Switch("dauto", T("Ховати док", "Hide the dock"), T("з’являється, коли курсор біля нижнього краю", "shows when mouse reaches bottom edge"), C.DockAuto, () => { C.DockAuto = !C.DockAuto; S(); }, ref y);
            Switch("dwins", T("Відкриті програми в доку", "Open windows in the dock"), "", C.DockWins, () => { C.DockWins = !C.DockWins; S(); }, ref y);
            Switch("dmag", T("Збільшувати іконки під мишкою", "Magnify icons under cursor"), "", C.DockMag, () => { C.DockMag = !C.DockMag; S(); }, ref y);
            Slide("dsz", T("Розмір іконок", "Icon size"), (C.DockSize - 32) / 40f, C.DockSize + " px", v => C.DockSize = 32 + (int)MathF.Round(v * 20) * 2, ref y);
            void Lk(int n) { C.DockLook = n; S(); }
            Pick("dlk", T("Фон доку", "Dock background"), new (string, bool, Action)[] { (T("Як шпалери", "Wallpaper"), C.DockLook == 0, () => Lk(0)), (T("Кольори віджетів", "Widget colours"), C.DockLook == 1, () => Lk(1)), (T("Темний", "Dark"), C.DockLook == 2, () => Lk(2)), (T("Без фону", "Transparent"), C.DockLook == 3, () => Lk(3)) }, ref y);
            if (C.DockLook != 3) Slide("dclr", T("Прозорість", "Opacity"), C.DockClear / 100f, C.DockClear + "%", v => C.DockClear = (int)MathF.Round(v * 20) * 5, ref y);
            if (!C.SimpleMode || C.HideBar)
                Switch("dhb", T("Сховати панель завдань Windows (ризиковано)", "Hide Windows taskbar (risky)"), T("відновлюється процесом --guard; рекомендуємо лишати вимкненим", "restored by --guard on exit/crash; keep off unless needed"), C.HideBar, () => { C.HideBar = !C.HideBar; S(); }, ref y);
        }
        if (!C.SimpleMode || C.HideIcons)
            Switch("dhi", T("Сховати іконки робочого столу", "Hide desktop icons"), "", C.HideIcons, () => { C.HideIcons = !C.HideIcons; S(); }, ref y);

        if (!C.DockOn) return y;
        Head(T("Закріплено в доку", "Pinned in dock"), ref y);
        for (int i = 0; i < C.Pins.Count; i++)
        {
            Pin p = C.Pins[i]; if (p.Id == "@run" || !p.Sys && p.Path == "") continue; string id = p.Id;
            c.Rect(X0, y, WW, 40, Theme.RadiusCard, Theme.BgElevated); c.Text(p.Sys ? Shell.SysName(C, id) : p.Name, X0 + 16, y + 25, 14, Theme.InkPrimary, 1, 0, WW - 80);
            float q = ui.Button(c, "dp" + i, X0 + WW - 42, y + 3, 34, 34, () => { sh.Unpin(id); View.Dirty = true; }); c.Icon(Ico.Trash, X0 + WW - 34, y + 11, 18, Col.Mix(Theme.InkMuted, Theme.StatusError, q)); y += 46;
        }
        foreach (string s in new[] { "@add", "@hide", "@desk", "@dirs", "@tools", "@set" }) if (!sh.Pinned(s)) { string id = s; float q = ui.Button(c, "ds" + s, X0, y, WW, 40, () => { sh.PinSys(id); View.Dirty = true; }); c.Rect(X0, y, WW, 40, Theme.RadiusCard, Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, q)); c.Icon(Ico.Plus, X0 + 14, y + 11, 18, Theme.InkSecondary); c.Text(Shell.SysName(C, id), X0 + 42, y + 25, 14, Theme.InkPrimary, 1); y += 46; }
        y += 8; Head(T("Додати програму", "Add application"), ref y); Field(y, 48, T("Назва програми, далі Enter", "App name, then Enter")); y += 58;
        if (t.Apps.Count == 0 && !askedApps) { askedApps = true; t.Ask("apps"); }
        found.Clear(); string f = text.Trim();
        if (f != "") foreach (TApp a in t.Apps) if (a.Name.Contains(f, StringComparison.OrdinalIgnoreCase) && !sh.Pinned(a.Id)) { found.Add(a); if (found.Count == 8) break; }
        foreach (TApp a in found)
        {
            TApp ap = a; float q = ui.Button(c, "da" + a.Id, X0, y, WW, 40, () => { sh.PinApp(ap); text = ""; caret = 0; View.Dirty = true; });
            c.Rect(X0, y, WW, 40, Theme.RadiusCard, Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, q)); c.Text(a.Name, X0 + 16, y + 25, 14, Theme.InkPrimary, 1, 0, WW - 70); c.Icon(Ico.Plus, X0 + WW - 34, y + 11, 18, Theme.AccentCyan); y += 46;
        }
        if (f != "" && found.Count == 0) { c.Text(t.Apps.Count == 0 ? T("Список програм читається…", "Reading installed apps…") : T("Нічого не знайдено", "Nothing found"), X0 + 4, y + 16, 13, Theme.InkMuted, 1); y += 30; }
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

            Field(y, 48, T("Назва профілю", "Profile name")); y += 58;
            Switch("pg" + p.Id, T("Вмикати разом із грою", "Switch on with a game"), T("коли гру закрито, повернеться попередній профіль", "returns to previous profile when game exits"), p.Game, () => { q.Game = !q.Game; S(); }, ref y);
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

        float nh = ui.Button(c, "pnew", X0, y, WW, 46, () => { Prof n = pf.Add(); sel = n.Id; text = n.Name; caret = text.Length; View.Dirty = true; });
        c.Rect(X0, y, WW, 46, Theme.RadiusRow, Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, nh));
        c.Line(X0, y, WW, 46, Theme.RadiusRow, 1, nh > 0 ? Theme.BorderSubtle : Theme.BorderHairline);
        c.Icon(Ico.Plus, X0 + 16, y + 13, 20, Theme.AccentCyan);
        c.Text(T("Зберегти поточний стіл як новий профіль", "Save current desktop as new profile"), X0 + 46, y + 28, 14.5f, Theme.InkPrimary, 2); y += 60;

        var tpl = Array.FindAll(Profiles.Tpl, t => !C.Profs.Exists(p => p.Tp == t.id));
        if (tpl.Length > 0)
        {
            Head(T("Готові шаблони профілів", "Ready profile templates"), ref y);
            float tw = (WW - 12) / 2;
            for (int i = 0; i < tpl.Length; i++)
            {
                var t = tpl[i]; string id = t.id; float x = X0 + i % 2 * (tw + 12), ty = y + i / 2 * 92;
                float h = ui.Button(c, "pt" + id, x, ty, tw, 82, () => { pf.FromTpl(id); View.Dirty = true; });
                c.Rect(x, ty, tw, 82, Theme.RadiusPanel, Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, h * .6f));
                c.Line(x, ty, tw, 82, Theme.RadiusPanel, 1, h > 0 ? Theme.BorderSubtle : Theme.BorderHairline);
                Pic(t.scene, x + 10, ty + 10, 110, 62, Theme.RadiusCard, ref made); c.Dot(x + 112, ty + 66, 13, Theme.BgVoid); c.Icon(Profiles.IcoOf(t.ico), x + 104, ty + 58, 16, Theme.InkPrimary);
                c.Text(C.En ? t.en : t.ua, x + 134, ty + 32, 15, Theme.InkPrimary, 2); var nt = tplNote[id]; float ly = ty + 51;
                foreach (string l in Note.Wrap(c, C.En ? nt.en : nt.ua, 12, tw - 146)) { if (ly > ty + 72) break; c.Text(l, x + 134, ly, 12, Theme.InkSecondary, 1); ly += 16; }
            }
            y += (tpl.Length + 1) / 2 * 92 + 8;
        }

        Head(T("Журнал останніх перемикань", "Recent switch log"), ref y);
        if (pf.History.Count == 0)
        {
            c.Text(T("Перемикань у цій сесії ще не було.", "No profile switches in this session yet."), X0 + 4, y + 14, 12.5f, Theme.InkMuted, 1, 0, WW - 8);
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

    float SysPage()
    {
        float y = 70 - scroll; void F(int n) { C.Fps = n; app.Save(); }
        if (app.SafeMode)
            y += DrawBanner(y, Theme.StatusWarn, T("Safe Mode активний: хуки вимкнені, розмиття вимкнене, ліміт 30 FPS", "Safe Mode active: hooks off, blur off, 30 FPS cap"), "", null);

        Pick("lang", T("Мова", "Language"), new (string, bool, Action)[] { ("Українська", !C.En, () => { C.En = false; app.Save(); }), ("English", C.En, () => { C.En = true; app.Save(); }) }, ref y);
        Switch("lite", T("Легке скло (Lite Glass)", "Lite Glass mode"), T("без GPU-розмиття; знижує навантаження на вбудовану графіку", "skips GPU blur; lowers load on integrated graphics"), C.LiteGlass, () => { C.LiteGlass = !C.LiteGlass; app.Save(); }, ref y);
        Switch("rmot", T("Зменшення руху (Reduced Motion)", "Reduced Motion"), T("миттєві переходи без плавних зсувів", "instant UI transitions without slide animations"), C.ReducedMotion, () => { C.ReducedMotion = !C.ReducedMotion; app.Save(); }, ref y);
        Switch("eco", T("Економія на батареї", "Save the battery"), T("30 кадрів і без музики, коли ноутбук не заряджається", "30 frames and no music while unplugged"), C.Eco, () => { C.Eco = !C.Eco; app.Save(); }, ref y);
        Switch("auto", T("Запускати разом із системою", OperatingSystem.IsWindows() ? "Start with Windows" : "Start with system"), "", app.P.Autostart, () => { app.P.Autostart = !app.P.Autostart; View.Dirty = true; }, ref y);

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

        if (!C.SimpleMode)
        {
            Pick("fps", T("Кадрів на секунду", "Frames per second"), new (string, bool, Action)[] { ("30", C.Fps == 30, () => F(30)), ("60", C.Fps == 60, () => F(60)), ("120", C.Fps == 120, () => F(120)), (T("Як екран", "Display Hz"), C.Fps == 240, () => F(240)) }, ref y);
            if (app.Views.Count > 1)
            {
                Switch("sync", T("Однакові шпалери на всіх моніторах", "Same wallpaper on all monitors"), "", C.Sync, () => { C.Sync = !C.Sync; app.Save(); }, ref y);
                if (!C.Sync) for (int i = 1; i < app.Views.Count; i++)
                {
                    string id = app.Views[i].Id; int at = Array.FindIndex(Scenes.All, d => d.Key == app.SceneOf(app.Views[i])); void GoMon(int n) { C.MonScene[id] = Scenes.All[(n + Scenes.All.Length) % Scenes.All.Length].Key; app.Save(); }
                    Pick("ms" + i, T("Монітор ", "Monitor ") + (i + 1), new (string, bool, Action)[] { ("<", false, () => GoMon(at - 1)), (at < 0 ? T("Своє", "Own") : C.En ? Scenes.All[at].En : Scenes.All[at].Ua, true, () => GoMon(at + 1)), (">", false, () => GoMon(at + 1)) }, ref y);
                }
            }
            string bak = C.BackupInfo();
            if (bak != "") c.Text(T("Остання резервна копія: core.json.bak (", "Latest backup: core.json.bak (") + bak + ")", X0 + 4, y + 16, 12.5f, Theme.InkMuted, 1, 0, WW - 8);
            else c.Text(T("Конфігурація v5 · безпечні значення", "Schema v5 · safe defaults"), X0 + 4, y + 16, 12.5f, Theme.InkMuted, 1, 0, WW - 8);
            y += 30;
            if (!string.IsNullOrEmpty(C.Html))
            {
                Theme.Button(c, ui, "backweb", X0, y, 224, 38, T("Повернути HTML-версію", "Switch back to HTML app"), () => desk.Command("web"));
                y += 46;
            }
        }

        Theme.Button(c, ui, "quit", X0, y + 6, 220, 42, T("Вимкнути Yamato Core", "Turn Yamato Core off"), () => app.P.Quit = true, null, danger: true);
        if (!C.SimpleMode)
        {
            HighlightIf("rst", y + 6, 42);
            Theme.Button(c, ui, "sysrst", X0 + 232, y + 6, 210, 42, resetSure ? T("Точно скинути?", "Confirm reset?") : T("Скинути налаштування", "Reset defaults"), () =>
            {
                if (!resetSure) { resetSure = true; return; }
                resetSure = false; C.ResetDefaults(); ApplyPreset(0); ApplyHotkeys();
            });
            c.Text(GL.Str(GL.RENDERER).Split('/')[0], X0 + 456, y + 31, 12, Theme.InkMuted, 1, 0, WW - 460);
        }
        else c.Text(GL.Str(GL.RENDERER).Split('/')[0], X0 + 240, y + 31, 12.5f, Theme.InkMuted, 1, 0, WW - 244);
        return y + 60;
    }
}
