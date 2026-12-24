using System;

namespace Yamato;

sealed partial class Panel
{
    static bool OldWindows => OperatingSystem.IsWindows() && !W32.Win11;   // the power modes of Windows 11 are not there on 10
    string PowerResult(StepStatus status) => status switch
    {
        StepStatus.Available => T("Доступно", "Available"),
        StepStatus.Done => T("Підтверджено", "Confirmed"),
        StepStatus.Already => T("Уже налаштовано", "Already set"),
        StepStatus.Restored => T("Повернуто", "Restored"),
        StepStatus.Changed => T("Змінено вручну, залишено як є", "Manual change kept"),
        StepStatus.Renderer => T("Призначте Yamato вбудовану графіку у Windows", "Assign Yamato to the integrated GPU in Windows"),
        StepStatus.Display => T("Потрібен лише вбудований екран", "Use the internal display only"),
        StepStatus.GHelper => T("Запустіть G-Helper", "Start G-Helper"),
        StepStatus.Rtss => T("Запустіть RTSS зі стандартної папки", "Start RTSS from its default folder"),
        StepStatus.Hotkeys => T("Перевірте стандартні клавіші G-Helper", "Check default G-Helper hotkeys"),
        StepStatus.Unsafe => T("Перевірте режим GPU й відкриті програми", "Check GPU mode and running apps"),
        StepStatus.Unknown => T("Не підтверджено. Перевірте вручну", "Not confirmed. Check manually"),
        StepStatus.Pending => T("Є попередні налаштування", "Restore available"),
        StepStatus.Blocked => T("Системні дії недоступні", "System actions unavailable"),
        StepStatus.Unavailable => T("Режим або пристрій недоступний", "Mode or device unavailable"),
        _ => T("Не вдалося застосувати", "Application failed")
    };

    float SaverPage()
    {
        var s = app.Saver;
        bool win = OperatingSystem.IsWindows();
        bool edit = s.CanConfigure;
        bool external = win && edit && !s.InvalidJournal && !app.SafeMode && !C.NewerFormat && !C.ReadFailedWithoutBackup;
        bool selected = LaptopSaver.Selected(C);
        bool revert = s.Active || s.Recovery;
        float y = 70 - scroll;
        uint ink = s.Warning ? Theme.StatusWarn : revert ? Theme.StatusOk : Theme.AccentCyan;
        c.Rect(X0, y, WW, 88, 14, Theme.BgElevated);
        c.Grad(X0, y, WW, 88, 14, Col.A(ink, .15f), Col.A(ink, .01f), 0);
        c.Icon(Ico.Battery, X0 + 16, y + 25, 36, ink);
        string title = s.Probing ? T("Перевірка сумісності…", "Checking support…") : s.Busy ? T("Застосування…", "Working…") :
            s.InvalidJournal ? T("Не вдалося прочитати резерв", "Cannot read restore data") :
            s.Recovery ? T("Доступне відновлення", "Restore available") :
            s.Warning ? T("Перевірте результат", "Review results") :
            s.Active ? T("Економія ввімкнена", "Power saver on") :
            T("Одне натискання", "One click");
        c.Text(title, X0 + 68, y + 37, 18, Theme.InkPrimary, 3, 0, WW - 280);
        c.Text(revert ? T("Щоб змінити дії, спершу відновіть налаштування.", "Restore first to edit actions.") :
            !selected ? T("Виберіть хоча б одну дію.", "Choose at least one action.") :
            T("Також в огляді та швидкій панелі.", "Also in Overview and Quick Panel."),
            X0 + 68, y + 62, 13, Theme.InkSecondary, 1, 0, WW - 276);
        Theme.Button(c, ui, "saverAction", X0 + WW - 188, y + 23, 170, 42,
            revert ? T("Відновити", "Restore") : T("Увімкнути", "Enable"),
            app.ToggleSaver, revert ? Ico.Undo : Ico.Bolt, primary: true,
            enabled: !s.Busy && !app.SafeMode && !app.Report && (selected || revert));
        y += 102;
        if (s.Results.Count > 0)
        {
            foreach (var (step, result) in s.Results)
            {
                string name = step switch
                {
                    PowerStep.AC => T("Windows від мережі", "Windows plugged in"),
                    PowerStep.DC => T("Windows на батареї", "Windows on battery"),
                    PowerStep.Refresh => T("Частота екрана", "Display refresh rate"),
                    PowerStep.Silent => "ASUS Silent", PowerStep.Gpu => "ASUS GPU Eco", _ => "RTSS"
                };
                c.Text(name, X0 + 6, y + 18, 13, Theme.InkSecondary, 2);
                bool ok = result is StepStatus.Available or StepStatus.Done or StepStatus.Already or StepStatus.Restored;
                c.Text(PowerResult(result), X0 + WW - 6, y + 18, 13, ok ? Theme.StatusOk : Theme.StatusWarn, 2, 2, WW - 212);
                y += 28;
            }
            y += 8;
        }
        void Limit(string id, string label, int cap, Action<int> setter, bool available, ref float row)
        {
            void Set(int n) { if (cap == n) return; desk.Remember("Налаштування економії", "Power saver settings"); setter(n); app.Save(); }
            float start = row;
            Theme.Pick(c, ui, id, X0, row, WW, label, new (string, bool, Action)[] {
                (T("Вимк.", "Off"), cap == 0, () => Set(0)), ("60", cap == 60, () => Set(60)),
                ("45", cap == 45, () => Set(45)), ("30", cap == 30, () => Set(30)) }, ref row, enabled: available);
            HighlightIf(id, start, row - start - 8);
        }
        void Option(string id, string label, string hint, bool on, Action action, bool available, ref float row)
        {
            float start = row;
            Theme.Switch(c, ui, id, X0, row, WW, label, hint, on,
                () => { desk.Remember("Налаштування економії", "Power saver settings"); action(); app.Save(); }, ref row, enabled: available);
            HighlightIf(id, start, row - start - 8);
        }
        if (win)
        {
            Head(T("ДИСПЛЕЙ", "DISPLAY"), ref y);
            Option("save60", T("Вбудований екран · 60 Гц", "Built-in display · 60 Hz"),
                T("«Відновити» поверне попередню частоту. Роздільна здатність не зміниться.",
                  "Restore brings back the previous refresh rate at the same resolution."),
                C.Saver60Hz, () => C.Saver60Hz = !C.Saver60Hz, external, ref y);
        }
        Head(T("РОБОЧИЙ СТІЛ", "DESKTOP"), ref y);
        Limit("saveFps", T("Ліміт FPS для фону Yamato", "Yamato wallpaper FPS cap"), C.SaverFps, n => C.SaverFps = n, edit, ref y);
        Option("saveLite", T("Полегшена графіка", "Lightweight graphics"),
            T("Вимкнути розмиття, світіння сцен та аналіз аудіо", "Disable blur, scene bloom and audio analysis"),
            C.SaverLite, () => C.SaverLite = !C.SaverLite, edit, ref y);
        if (!win) return y + 22;
        y += 8;
        Head(T("НОУТБУК ТА ІГРИ", "LAPTOP AND GAMES"), ref y);
        if (external)
        {
            float h = ui.Button(c, "saverCheck", X0 + WW - 225, y - 33, 225, 27, () => { s.CheckSupport(); scrollTo = 0; });
            c.Text(T("Перевірити сумісність", "Check compatibility"), X0 + WW - 4, y - 13, 13, h > 0 ? Theme.InkPrimary : Theme.AccentCyan, 2, 2);
        }
        Option("saveWin", T("Енергоефективність Windows 11", "Windows 11 power efficiency"),
            OldWindows ? T("Потрібна Windows 11", "Needs Windows 11") : T("Найкраща енергоефективність від мережі та від батареї", "Best power efficiency on AC and battery"),
            C.SaverWindows && !OldWindows, () => C.SaverWindows = !C.SaverWindows, external && !OldWindows, ref y);
        Option("saveSilent", "ASUS Silent",
            T("Тихий профіль через запущений G-Helper", "Silent mode via a running G-Helper"),
            C.SaverSilent, () => C.SaverSilent = !C.SaverSilent, external, ref y);
        Option("saveGpu", T("ASUS GPU Eco  ·  лише вбудована графіка", "ASUS GPU Eco  ·  integrated only"),
            T("G-Helper у Standard. Закрийте ігри та від’єднайте зовнішні екрани.", "G-Helper in Standard. Close games and disconnect external displays."),
            C.SaverGpu, () => C.SaverGpu = !C.SaverGpu, external, ref y);
        Limit("saveGames", T("Окремий ліміт ігор · RTSS", "Separate game cap · RTSS"), C.GameLimit, n => C.GameLimit = n, external, ref y);
        y += 8;
        string[] notes = {
            T("Для ігор потрібен запущений RTSS. Індивідуальні профілі можуть мати інший ліміт.", "RTSS must be running. Per-game profiles may override its global limit."),
            T("Якщо Yamato працює на дискретній карті, у «Графіці Windows» виберіть енергозбереження для YamatoCore.exe і перезапустіть його.", "If Yamato runs on the discrete GPU, select Power saving for YamatoCore.exe in Windows Graphics and restart it."),
            T("Для ASUS потрібні стандартні клавіші G-Helper та вимкнене завершення програм GPU.", "Use default G-Helper keys with automatic GPU app termination disabled."),
            T("Системні зміни можуть діяти й після виходу. Натисніть «Відновити», щоб їх скасувати.", "System changes may persist after exit. Press Restore to undo them.")
        };
        foreach (string note in notes)
        {
            foreach (string line in Note.Wrap(c, note, 13, WW - 12))
            { c.Text(line, X0 + 6, y + 16, 13, Theme.InkSecondary, 1); y += 20; }
            y += 5;
        }
        Theme.Button(c, ui, "saverSettings", X0, y + 8, 285, 40, T("Живлення та батарея Windows", "Windows power & battery"),
            () => app.P.OpenUrl("ms-settings:powersleep"), Ico.Bolt);
        Theme.Button(c, ui, "saverGraphics", X0 + 297, y + 8, 225, 40, T("Графіка Windows", "Windows Graphics"),
            () => app.P.OpenUrl("ms-settings:display-advancedgraphics"), Ico.Screen);
        return y + 60;
    }
}
