using System;

namespace Yamato;

/// <summary>Compact 2-step first-run Onboarding flow (`940x640 dp`, Yamato Graphite L2).</summary>
sealed partial class Panel
{
    int onbStep = 1, onbPreset;
    bool onbStandalone;

    public int OnboardStep => onbStep;
    public int OnboardPreset => onbPreset;
    internal void SetOnboardPreset(int p) => onbPreset = Math.Clamp(p, 0, 2);

    static readonly (string city, double lat, double lon)[] QuickCities =
    {
        ("Київ", 50.4501, 30.5234),
        ("Львів", 49.8397, 24.0297),
        ("Одеса", 46.4825, 30.7233),
        ("London", 51.5072, -0.1276),
    };

    public void StartOnboarding(bool standalone = false)
    {
        onbStandalone = standalone;
        onbStep = 1;
        onbPreset = 0;
        page = "onboard";
        scroll = scrollTo = 0;
        text = ""; caret = 0;
        searchText = ""; searchCaret = 0; searchFocus = false;
        wxCities = new(); wxErr = ""; wxSearching = false;
        if (standalone && C.Fresh) C.En = Config.DetectDefaultEn();
        if (View != null) View.Dirty = true;
    }

    public void NextOnboardStep()
    {
        onbStep = 2;
        text = ""; caret = 0;
        wxCities = new(); wxErr = ""; wxSearching = false;
        if (View != null) View.Dirty = true;
    }

    public void CompleteOnboarding()
    {
        ApplyPreset(onbPreset);
        C.Onboarded = true;
        ApplyHotkeys();
        app.Save();
        if (onbStandalone) Close(); else Go("home");
    }

    public void SkipOnboarding()
    {
        C.Onboarded = true;
        app.Save();
        if (onbStandalone) Close(); else Go("home");
    }

    void DrawOnboarding()
    {
        c.Rect(0, 0, PW, PH, Theme.RadiusPanel, Theme.BgBase);
        c.Line(0, 0, PW, PH, Theme.RadiusPanel, 1, Theme.BorderHairline);

        const float CX = 90, CW = PW - 180;

        // Top Bar: Brand + Step Indicator + Close
        c.Text("Yamato", CX, 46, 22, Theme.InkPrimary, 3);
        c.Text("2.0", CX + c.Measure("Yamato ", 22, 3), 46, 16, Theme.AccentCyan, 2);

        DrawStepPill(CX + 230, 22, 150, 32, "1", T("Мова", "Language"), onbStep == 1, () => { onbStep = 1; View.Dirty = true; });
        c.Rect(CX + 388, 37, 24, 2, 1, Theme.BorderSubtle);
        DrawStepPill(CX + 420, 22, 196, 32, "2", T("Стіл і приватність", "Desktop & privacy"), onbStep == 2, () => NextOnboardStep());

        float q = ui.Button(c, "onbclose", PW - 52, 20, 34, 34, SkipOnboarding);
        c.Dot(PW - 35, 37, 17, Col.Mix(Theme.BgSurfaceSubtle, Theme.BgSurfaceHover, q));
        c.Icon(Ico.Close, PW - 44, 28, 18, Theme.InkPrimary);
        c.Rect(CX, 70, CW, 1, .5f, Theme.BorderHairline);

        if (onbStep == 1) DrawOnboardStep1(CX, CW);
        else DrawOnboardStep2(CX, CW);
    }

    void DrawStepPill(float x, float y, float w, float h, string num, string label, bool active, Action click)
    {
        float hv = ui.Button(c, "onbst" + num, x, y, w, h, click);
        c.Rect(x, y, w, h, Theme.RadiusRow, active ? Theme.AccentCyanSoft : Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, hv * .6f));
        c.Line(x, y, w, h, Theme.RadiusRow, 1, active ? Theme.AccentCyan : Theme.BorderHairline);
        c.Dot(x + 18, y + 16, 10, active ? Theme.AccentCyan : Theme.BgSurfacePressed);
        c.Text(num, x + 18, y + 20, 11.5f, active ? Theme.InkOnAccent : Theme.InkPrimary, 3, 1);
        c.Text(label, x + 36, y + 21, 13, active ? Theme.InkPrimary : Theme.InkSecondary, active ? 2 : 1, 0, w - 44);
    }

    void DrawOnboardStep1(float cx, float cw)
    {
        c.Text(T("Нативний робочий стіл без браузера й облікових записів", "Native desktop without a browser or user accounts"), cx, 134, 24, Theme.InkPrimary, 3, 0, cw);
        c.Text(T("Крок 1 із 2 · Оберіть мову інтерфейсу. Налаштування за замовчуванням не змінюють вашу систему.", OperatingSystem.IsWindows() ? "Step 1 of 2 · Choose your interface language. Defaults keep your Windows environment untouched." : "Step 1 of 2 · Choose your interface language. Defaults keep your desktop session untouched."), cx, 166, 14, Theme.InkSecondary, 1, 0, cw);

        float kw = (cw - 20) / 2, ky = 204, kh = 144;
        void LangCard(string id, string title, string sub, string badge, bool on, float x, Action click)
        {
            float hv = ui.Button(c, id, x, ky, kw, kh, click);
            c.Rect(x, ky, kw, kh, Theme.RadiusPanel, on ? Theme.AccentCyanSoft : Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, hv * .6f));
            c.Line(x, ky, kw, kh, Theme.RadiusPanel, on ? 2f : 1f, on ? Theme.AccentCyan : Theme.BorderHairline);
            c.Rect(x + 22, ky + 22, 46, 26, 8, on ? Theme.AccentCyan : Theme.BgSurfaceSubtle);
            c.Text(badge, x + 45, ky + 39, 12.5f, on ? Theme.InkOnAccent : Theme.InkPrimary, 3, 1);
            c.Text(title, x + 22, ky + 82, 20, Theme.InkPrimary, 3, 0, kw - 44);
            c.Text(sub, x + 22, ky + 108, 13, Theme.InkSecondary, 1, 0, kw - 44);
        }

        LangCard("onbuk", "Українська", "Інтерфейс, віджети, пошук і погода", "UA", !C.En, cx, () => { C.En = false; app.Save(); });
        LangCard("onben", "English", "Interface, widgets, search & weather", "EN", C.En, cx + kw + 20, () => { C.En = true; app.Save(); });

        // Safe behavior assurance card
        float ay = 376;
        c.Rect(cx, ay, cw, 130, Theme.RadiusPanel, Theme.BgElevated);
        c.Line(cx, ay, cw, 130, Theme.RadiusPanel, 1, Theme.BorderHairline);
        c.Text(T("ПРИНЦИПИ ПЕРШОГО СТАРТУ YAMATO 2.0", "YAMATO 2.0 FIRST-RUN GUARANTEES"), cx + 22, ay + 28, 11, Theme.InkMuted, 2, 0, cw - 44, 1.0f);
        var pills = OperatingSystem.IsWindows() ? new (string ico, string txt)[]
        {
            (Ico.Check, T("Windows Taskbar та іконки столу лишаються видимими", "Windows Taskbar & desktop icons remain visible")),
            (Ico.Win, T("Клавіша Win завжди відкриває стандартний «Пуск»", "Win key continues opening standard Windows Start")),
            (Ico.Search, T("Command Palette: Ctrl+Alt+Y · Quick Panel у системному треї", "Command Palette: Ctrl+Alt+Y · Quick Panel in system tray")),
        } : new (string ico, string txt)[]
        {
            (Ico.Check, T("Панель робочого середовища, док та іконки лишаються незмінними", "Desktop panel, dock & icons remain untouched")),
            (Ico.Win, T("Wayland layer-shell або X11/XWayland без потреби у правах root", "Wayland layer-shell or X11/XWayland without root privileges")),
            (Ico.Search, T("Налаштування: правий клік по столу або повторний запуск YamatoCore", "Settings: right-click empty desktop or re-run YamatoCore")),
        };
        for (int i = 0; i < pills.Length; i++)
        {
            float py = ay + 48 + i * 26;
            c.Icon(pills[i].ico, cx + 22, py - 12, 15, Theme.AccentCyan);
            c.Text(pills[i].txt, cx + 46, py, 13, Theme.InkPrimary, 1, 0, cw - 68);
        }

        c.Rect(cx, PH - 84, cw, 1, .5f, Theme.BorderHairline);
        Theme.Button(c, ui, "onbskip", cx, PH - 66, 150, 42, T("Пропустити", "Skip setup"), SkipOnboarding);
        Theme.Button(c, ui, "onbnext", cx + cw - 170, PH - 66, 170, 42, T("Далі →", "Next →"), NextOnboardStep, primary: true);
    }

    void DrawOnboardStep2(float cx, float cw)
    {
        c.Text(T("Стартовий вигляд та приватність погоди", "Starting layout & weather privacy"), cx, 112, 22, Theme.InkPrimary, 3, 0, cw);
        c.Text(OperatingSystem.IsWindows()
            ? T("Крок 2 із 2 · Пресет можна змінити у будь-який момент у Налаштуваннях або Quick Panel.", "Step 2 of 2 · You can change any preset anytime from Settings or Quick Panel.")
            : T("Крок 2 із 2 · Пресет можна змінити у будь-який момент у Налаштуваннях.", "Step 2 of 2 · You can change any preset anytime from Settings."), cx, 138, 13, Theme.InkSecondary, 1, 0, cw);

        // 3 Preset cards
        var presets = new (string t, string s)[]
        {
            (T("Баланс", "Balance"), T("Скло · Годинник, Плеєр, ПК, Погода", "Glass · Clock, Media, PC, Weather")),
            (T("Продуктивність", "Productivity"), T("Aurora · Задачі, Нагадування, Таймер", "Aurora · Tasks, Reminders, Timer")),
            (T("Чистий стіл", "Clean desktop"), T("Лише сцена та мінімальний годинник", "Clean scene & minimal clock")),
        };
        float pw = (cw - 24) / 3, py = 158, ph = 84;
        for (int i = 0; i < 3; i++)
        {
            int idx = i; bool on = onbPreset == i;
            float px = cx + i * (pw + 12);
            float hv = ui.Button(c, "onbpr" + i, px, py, pw, ph, () => { onbPreset = idx; View.Dirty = true; });
            c.Rect(px, py, pw, ph, Theme.RadiusRow, on ? Theme.AccentCyanSoft : Col.Mix(Theme.BgElevated, Theme.BgSurfaceHover, hv * .6f));
            c.Line(px, py, pw, ph, Theme.RadiusRow, on ? 1.8f : 1, on ? Theme.AccentCyan : Theme.BorderHairline);
            c.Text(presets[i].t, px + 14, py + 31, 14.5f, Theme.InkPrimary, 2, 0, pw - 28);
            c.Text(presets[i].s, px + 14, py + 54, 11.5f, on ? Theme.AccentCyan : Theme.InkSecondary, 1, 0, pw - 28);
        }

        // Lite Glass quick card
        float ly = 254;
        Theme.Switch(c, ui, "onblite", cx, ly, cw, T("Легке скло (Lite Glass)", "Lite Glass mode"), T("вимкнено розмиття позаду віджетів для максимальної швидкості на ноутбуках", "disables backdrop blur for maximum speed on integrated GPUs"), C.LiteGlass, () => { C.LiteGlass = !C.LiteGlass; app.Save(); }, ref ly);

        // Privacy & Weather Card
        float wy = ly + 6, wh = MathF.Min(182, PH - 96 - wy);
        c.Rect(cx, wy, cw, wh, Theme.RadiusPanel, Theme.BgElevated);
        c.Line(cx, wy, cw, wh, Theme.RadiusPanel, 1, Theme.BorderHairline);
        c.Icon(Ico.Lock, cx + 18, wy + 16, 18, Theme.AccentCyan);
        c.Text(T("Погода й приватність (IP-геолокація вимкнена за замовчуванням)", "Weather & privacy (IP geolocation off by default)"), cx + 44, wy + 30, 14, Theme.InkPrimary, 2, 0, cw - 200);

        string statusCity = C.WCity != "" ? T("Місто: ", "City: ") + C.WCity : T("Не вказано", "Not set");
        c.Text(statusCity, cx + cw - 18, wy + 30, 12.5f, C.WCity != "" ? Theme.AccentCyan : Theme.InkMuted, 2, 2, 160);

        // Quick city chips (zero network latency)
        float qx = cx + 18, qy = wy + 46;
        for (int i = 0; i < QuickCities.Length; i++)
        {
            var qc = QuickCities[i];
            bool picked = string.Equals(C.WCity, qc.city, StringComparison.OrdinalIgnoreCase);
            qx += Chip("onbqc" + i, qc.city, picked ? Ico.Check : null, qx, qy, picked, () =>
            {
                C.WCity = qc.city; C.WLat = qc.lat; C.WLon = qc.lon;
                desk.Data.Wx = null; app.Save(); desk.Data.WxAgain();
            }) + 8;
        }
        if (C.WCity != "")
            Chip("onbwxclr", T("Скинути", "Clear"), null, cx + cw - 108, qy, false, () => { C.WCity = ""; C.WLat = C.WLon = double.NaN; desk.Data.Wx = null; app.Save(); });

        // Manual search field + Search CTA
        float fy = qy + 42;
        FieldAt(cx + 18, fy, cw - 144, 42, T("Або знайти інше місто, напр. Харків чи Warsaw", "Or search another city, e.g. Lviv or Berlin"));
        Theme.Button(c, ui, "onbwxgo", cx + cw - 118, fy, 100, 42, T("Пошук", "Search"), SearchCity, Ico.Search, primary: true);

        float ry = fy + 50;
        if (wxSearching) c.Text(T("Шукаю місто через Open-Meteo…", "Searching cities via Open-Meteo…"), cx + 20, ry + 14, 12, Theme.InkSecondary, 1, 0, cw - 40);
        else if (!string.IsNullOrEmpty(wxErr)) c.Text(wxErr, cx + 20, ry + 14, 12, Theme.StatusError, 1, 0, cw - 40);
        else if (wxCities.Count > 0)
        {
            float rx = cx + 18;
            for (int i = 0; i < wxCities.Count && i < 3; i++)
            {
                GeoCity gc = wxCities[i];
                float w = Chip("onbwxh" + i, gc.Name, Ico.Plus, rx, ry - 4, false, () =>
                {
                    C.WCity = gc.Name; C.WLat = gc.Lat; C.WLon = gc.Lon;
                    wxCities = new(); text = ""; caret = 0; wxErr = "";
                    desk.Data.Wx = null; app.Save(); desk.Data.WxAgain();
                });
                rx += w + 8;
            }
        }
        else
        {
            c.Text(T("За замовчуванням Yamato не визначає локацію по IP (увімкніть за бажанням):", "By default Yamato does not read your location from IP (optional opt-in):"), cx + 20, ry + 14, 12, Theme.InkMuted, 1, 0, cw - 160);
            string ipLbl = C.IpGeoConsent ? T("IP-гео: Увімкн.", "IP-geo: On") : T("IP-гео: Вимкн.", "IP-geo: Off");
            Chip("onbip", ipLbl, null, cx + cw - 146, ry - 4, C.IpGeoConsent, () => { C.IpGeoConsent = !C.IpGeoConsent; app.Save(); });
        }

        // Bottom Navigation
        c.Rect(cx, PH - 84, cw, 1, .5f, Theme.BorderHairline);
        Theme.Button(c, ui, "onbback", cx, PH - 66, 140, 42, T("← Назад", "← Back"), () => { onbStep = 1; View.Dirty = true; });
        Theme.Button(c, ui, "onbgo", cx + cw - 200, PH - 66, 200, 42, T("Почати роботу", "Get started"), CompleteOnboarding, Ico.Check, primary: true);
    }
}
