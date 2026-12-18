using System;
using System.Diagnostics;

namespace Yamato;

sealed partial class Panel
{
    double nextSample, lastSample, cpuMilliseconds;
    string processRam = "–", processCpu = "–";

    void ReadProcess()
    {
        if (app.Now < nextSample) return;
        nextSample = app.Now + 1;
        try
        {
            using var process = Process.GetCurrentProcess();
            double ms = process.TotalProcessorTime.TotalMilliseconds;
            if (lastSample > 0)
                processCpu = Math.Clamp((ms - cpuMilliseconds) / ((app.Now - lastSample) * 10 * Environment.ProcessorCount), 0, 100).ToString("0.0") + "%";
            processRam = (process.WorkingSet64 >> 20) + " MiB";
            cpuMilliseconds = ms; lastSample = app.Now;
        }
        catch (Exception e) { Log.Once("process sample", e); }
    }

    void ChooseMode(int mode)
    {
        if (C.PowerMode == mode) return;
        desk.Remember("Режим графіки", "Graphics mode");
        C.SetPower(mode); app.Save();
    }

    float PowerPage()
    {
        float y = 70 - scroll;
        void F(int n) { C.Fps = n; app.Save(); }
        ReadProcess();
        var mon = app.Views[0];
        void Metric(int i, string label, string value)
        {
            float w = (WW - 24) / 3, x = X0 + i * (w + 12);
            c.Rect(x, y, w, 90, 14, Theme.BgElevated);
            c.Line(x, y, w, 90, 14, 1, Theme.BorderHairline);
            c.Text(label, x + 16, y + 26, 12, Theme.InkSecondary, 2);
            c.Text(value, x + 16, y + 64, 24, Theme.InkPrimary, 3, 0, w - 32);
        }
        Metric(0, "Yamato  /  CPU", processCpu);
        Metric(1, "Yamato  /  RAM", processRam);
        Metric(2, T("Кадр сцени  /  GPU", "Scene frame  /  GPU"), mon.GpuMs > 0 ? $"{mon.GpuMs:0.00} ms" : "–");
        y += 110;
        Pick("mode", T("Режим графіки", "Graphics mode"), new (string, bool, Action)[] {
            (C.ModeName(0), C.PowerMode == 0, () => ChooseMode(0)),
            (C.ModeName(1), C.PowerMode == 1, () => ChooseMode(1)),
            (C.ModeName(2), C.PowerMode == 2, () => ChooseMode(2)) }, ref y);
        c.Text(T("Якість до 240 FPS   ·   Баланс 60 FPS   ·   Еко 30 FPS без розмиття й світіння сцени",
                 "Quality up to 240 FPS   ·   Balanced 60 FPS   ·   Eco 30 FPS without blur or scene bloom"),
                 X0 + 4, y + 16, 13, Theme.InkSecondary, 1, 0, WW - 8);
        y += 42;
        string state = app.SafeMode ? "Safe Mode" : app.BgPaused ? T("Фон призупинено", "Wallpaper paused") :
            mon.Covered ? T("Екран перекрито", "Display covered") : app.Game ? T("Повноекранний режим", "Fullscreen") :
            app.Battery && C.Eco ? T("Від батареї", "On battery") : C.ModeName(C.PowerMode);
        c.Text(state + "   ·   " + T("Ліміт фону", "Wallpaper limit") + "   " + app.EffectiveFps(mon, false) + " FPS",
            X0 + 4, y + 16, 13, Theme.AccentCyan, 2, 0, WW - 8);
        y += 40;
        Head(T("ПРОДУКТИВНІСТЬ", "PERFORMANCE"), ref y);
        Switch("lite", T("Легке скло (Lite Glass)", "Lite Glass mode"), T("Зменшує навантаження на графіку без розмиття", "Skip blur to reduce the load on integrated graphics"), C.LiteGlass, () => { C.LiteGlass = !C.LiteGlass; app.Save(); }, ref y);
        Switch("rmot", T("Зменшення руху (Reduced Motion)", "Reduced Motion"), T("миттєві переходи без плавних зсувів", "instant UI transitions without slide animations"), C.ReducedMotion, () => { C.ReducedMotion = !C.ReducedMotion; app.Save(); }, ref y);
        Switch("eco", T("Економія на батареї", "Save the battery"), T("До 30 кадрів/с, до 60 під час взаємодії. Без аналізу аудіо", "Up to 30 FPS, 60 during interaction. Audio analysis off"), C.Eco, () => { C.Eco = !C.Eco; app.Save(); }, ref y);
        Pick("fps", T("Кадрів на секунду", "Frames per second"), new (string, bool, Action)[] { ("30", C.Fps == 30, () => F(30)), ("45", C.Fps == 45, () => F(45)), ("60", C.Fps == 60, () => F(60)), ("120", C.Fps == 120, () => F(120)), (T("Як екран", "Display Hz"), C.Fps == 240, () => F(240)) }, ref y);
        return y;
    }

    string ruleId = "";
    float RulesPage()
    {
        float y = 70 - scroll;
        var pf = desk.Prof;
        HighlightIf("rules", y, 52);
        Switch("rules", T("Автоматичне перемикання", "Automatic switching"),
            T("Пауза діє до кінця сеансу. Повернення через 12 с без збігу.", "Pause lasts for this session. Restore after 12s without a match."),
            !pf.AutoHold, pf.ToggleAutoHold, ref y);
        if (C.Profs.Count == 0)
        {
            y += 26;
            c.Text(T("Спочатку збережіть робочий стіл", "Save a workspace first"), X0, y + 22, 19, Theme.InkPrimary, 2);
            c.Text(T("Набір зберігає фон, віджети та режим графіки.", "A set keeps your wallpaper, widgets and graphics mode."),
                X0, y + 52, 14, Theme.InkSecondary, 1);
            Theme.Button(c, ui, "ruleCreate", X0, y + 76, 218, 40, T("Створити набір", "Create a set"), () => ruleId = pf.Add().Id, Ico.Plus, primary: true);
            return y + 140;
        }
        y += 14;
        Head(T("ЯКИЙ НАБІР УВІМКНУТИ", "WORKSPACE TO ACTIVATE"), ref y);
        Prof p = pf.Find(ruleId) ?? pf.Cur ?? C.Profs[0];
        float x = X0;
        foreach (var item in C.Profs)
        {
            var profile = item;
            float w = Math.Clamp(c.Measure(item.Name, 13, 2) + 50, 110, 200);
            if (x + w > X0 + WW) { y += 42; x = X0; }
            float h = ui.Button(c, "selectRule" + item.Id, x, y, w, 34, () => ruleId = profile.Id);
            c.Rect(x, y, w, 34, 10, p == item ? Theme.AccentCyanSoft : h > 0 ? Theme.BgSurfaceHover : Theme.BgElevated);
            c.Icon(Profiles.IcoOf(item.Ico), x + 10, y + 9, 16, p == item ? Theme.AccentCyan : Theme.InkMuted);
            c.Text(item.Name, x + 34, y + 22, 13, p == item ? Theme.AccentCyan : Theme.InkPrimary, 2, 0, w - 44);
            x += w + 8;
        }
        y += 54;
        Head(T("КОЛИ ВМИКАТИ", "TRIGGER"), ref y);
        for (int i = 0; i <= 6; i++)
        {
            int trigger = i;
            float w = (WW - 24) / 4, left = X0 + (i % 4) * (w + 8), top = y + i / 4 * 44;
            Theme.Button(c, ui, "trigger" + i, left, top, w, 36, pf.RuleName(i),
                () => { p.Trigger = trigger; app.Save(); }, primary: p.Trigger == i);
        }
        y += 94;
        if (p.Trigger == 1)
        {
            Pick("days", T("Дні", "Days"), new (string, bool, Action)[] {
                (T("Щодня", "Daily"), p.Days == 0, () => { p.Days = 0; app.Save(); }),
                (T("Будні", "Weekdays"), p.Days == 1, () => { p.Days = 1; app.Save(); }),
                (T("Вихідні", "Weekends"), p.Days == 2, () => { p.Days = 2; app.Save(); }) }, ref y);
            for (int i = 0; i < 2; i++)
            {
                bool start = i == 0;
                float left = X0 + i * (WW + 12) / 2;
                void Adjust(int delta)
                {
                    if (start) p.StartHour = (p.StartHour + delta + 24) % 24;
                    else p.EndHour = (p.EndHour + delta + 24) % 24;
                    app.Save();
                }
                c.Text(start ? T("Початок", "Start") : T("Кінець", "End"), left + 14, y + 25, 14, Theme.InkPrimary, 2);
                Theme.Button(c, ui, "hourDown" + i, left + 124, y, 40, 38, "−", () => Adjust(-1));
                c.Text((start ? p.StartHour : p.EndHour).ToString("00") + ":00", left + 212, y + 25, 16, Theme.AccentCyan, Theme.MonoBoldW, 1);
                Theme.Button(c, ui, "hourUp" + i, left + 260, y, 40, 38, "+", () => Adjust(1));
            }
            y += 52;
        }
        Pick("priority", T("Пріоритет", "Priority"), new (string, bool, Action)[] {
            (T("Низький", "Low"), p.Priority == 0, () => { p.Priority = 0; app.Save(); }),
            (T("Звичайний", "Normal"), p.Priority == 1, () => { p.Priority = 1; app.Save(); }),
            (T("Високий", "High"), p.Priority == 2, () => { p.Priority = 2; app.Save(); }) }, ref y);
        c.Text(T("За однакового пріоритету першими діють програми, потім ігри, далі інші умови.",
                 "Ties favour apps, then games, then other triggers in set order."), X0 + 4, y + 16, 13, Theme.InkSecondary, 1, 0, WW - 8);
        y += 32;
        Theme.Button(c, ui, "appRules", X0, y, 260, 38, T("Програми та ігри", "Applications and games"), () =>
        {
            Go("prof"); sel = p.Id; text = p.Name; caret = text.Length;
            scrollTo = C.Profs.IndexOf(p) * 84 + 52;
        }, Ico.Pad);
        y += 60;
        Head(T("ОСТАННІ ПЕРЕМИКАННЯ", "RECENT SWITCHES"), ref y);
        if (pf.History.Count == 0) c.Text(T("У цьому сеансі перемикань ще не було", "No switches this session"), X0, y + 18, 13, Theme.InkMuted);
        foreach (var ev in pf.History)
        {
            c.Text(ev.Time, X0 + 4, y + 16, 12, Theme.InkMuted, Theme.MonoW);
            c.Text(ev.ProfileName, X0 + 100, y + 16, 13, Theme.InkPrimary, 2, 0, 225);
            c.Text(ev.Reason, X0 + 340, y + 16, 13, Theme.InkSecondary, 1, 0, WW - 350);
            y += 30;
        }
        return y + 30;
    }

    void OverviewHero(float y, ref bool made)
    {
        var main = app.Views[0];
        const float height = 192, width = 306, inset = 10;
        float x = X0 + inset, top = y + inset, h = height - inset * 2;
        c.Rect(X0, y, WW, height, 18, Theme.BgElevated);
        c.Grad(X0, y, WW, height, 18, Col.A(Theme.AccentCyan, .13f), Col.A(Theme.AccentViolet, .03f), 12);
        c.Line(X0, y, WW, height, 18, 1, Theme.BorderHairline);
        float hover = ui.Button(c, "heroWall", x, top, width, h, () => Go("wall"));
        if (main.Scene.Tex != 0 && !app.NoSave) c.Image(main.Scene.Tex, x, top, width, h, 12, 0, 1, 1, 0);
        else Pic(C.Scene, x, top, width, h, 12, ref made);
        c.Rect(x, top, width, h, 12, Col.A(0xFF020617, .08f + C.Dim / 100f));
        var grid = Desk.GridOf(main);
        if (!C.CleanDesktop && main.LW > 0 && main.LH > 0) foreach (var p in C.Places)
        {
            if (p.Mon != "" && p.Mon != main.Id && app.Views.Exists(v => v.Id == p.Mon)) continue;
            float bx = x + grid.Px(p.X) / main.LW * width, by = top + grid.Py(p.Y) / main.LH * h;
            float bw = ((grid.S + Desk.Gap) * p.W - Desk.Gap) / main.LW * width;
            float bh = ((grid.S + Desk.Gap) * p.H - Desk.Gap) / main.LH * h;
            if (bx < x || by < top || bx + bw > x + width || by + bh > top + h || bw < 5 || bh < 5) continue;
            if (p.Shown == "clock")
            {
                c.Text(Widget.Time(C, DateTime.Now), bx + 3, by + bh - 3, Math.Clamp(bw / 3, 11, 26), Col.White, 3, 0, bw);
                continue;
            }
            c.Rect(bx, by, bw, bh, 5, 0xB0111826);
            c.Line(bx, by, bw, bh, 5, 1, 0x50FFFFFF);
            float size = MathF.Min(15, MathF.Min(bh, bw) - 3);
            c.Icon(Widget.Get(p.Shown)?.Icon ?? Ico.Grid, bx + (bw - size) / 2, by + (bh - size) / 2, size, Col.White);
        }
        c.Line(x, top, width, h, 12, 1.5f, hover > 0 ? Theme.AccentCyan : 0x35FFFFFF);
        float left = x + width + 23, limit = WW - width - 60;
        c.Dot(left + 4, y + 29, 4, Theme.StatusOk);
        c.Text(desk.Prof.LastAuto ? T("АВТОМАТИЧНО", "AUTOMATIC") : T("ПОТОЧНИЙ НАБІР", "CURRENT SET"),
            left + 16, y + 33, 11, Theme.AccentCyan, 2, 0, limit - 18, .9f);
        c.Text(desk.Prof.Cur?.Name ?? T("Мій стіл", "My desktop"), left, y + 68, 25, Theme.InkPrimary, 3, 0, limit);
        string display = $"{main.W} × {main.H}    ·    {main.Hz} Hz";
        c.Text(display, left, y + 93, 13, Theme.InkSecondary, Theme.MonoW, 0, limit);
        c.Text(T("Віджети", "Widgets") + "  " + C.Places.Count + "     /     " + T("Екрани", "Displays") + "  " + app.Views.Count,
            left, y + 115, 13, Theme.InkSecondary, 1, 0, limit);
        Theme.Button(c, ui, "hmedit", left, y + 135, 184, 38, T("Редагувати стіл", "Edit desktop"), () => { Close(); desk.Command("edit"); }, Ico.Pen, primary: true);
        Theme.Button(c, ui, "onb", left + 194, y + 135, 110, 38, T("Майстер", "Setup"), () => StartOnboarding(false));
    }
}
