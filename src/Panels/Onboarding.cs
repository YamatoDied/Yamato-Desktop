using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>1-minute beginner-friendly 2-step first-run Onboarding flow (940x640 dp, Yamato Graphite L2).</summary>
sealed partial class Panel
{
    int onbStep = 1, onbPreset;
    bool onbStandalone, onbWallPicked;

    static readonly string[] onbWalls = { "glass", "aurora", "waves", "rain" };

    public int OnboardStep => onbStep;
    public int OnboardPreset => onbPreset;
    internal void SetOnboardPreset(int p) => onbPreset = Math.Clamp(p, 0, 3);

    static readonly (string uk, string en, double lat, double lon)[] onbQuickCities =
    {
        ("Київ", "Kyiv", 50.4501, 30.5234),
        ("Львів", "Lviv", 49.8397, 24.0297),
        ("Одеса", "Odesa", 46.4825, 30.7233),
        ("Харків", "Kharkiv", 49.9935, 36.2304),
        ("Дніпро", "Dnipro", 48.4647, 35.0462),
        ("Варшава", "Warsaw", 52.2297, 21.0122),
        ("Берлін", "Berlin", 52.5200, 13.4050),
        ("Лондон", "London", 51.5072, -0.1276),
    };

    public void StartOnboarding(bool standalone = false)
    {
        onbStandalone = standalone;
        onbStep = 1;
        onbPreset = 0;
        onbWallPicked = false;
        page = "onboard";
        scroll = scrollTo = 0;
        text = ""; caret = 0;
        wxCities = new(); wxErr = ""; wxSearching = false;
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
        if (!onbWallPicked) ApplyPreset(onbPreset);
        else
        {
            string sc = C.Scene, own = C.Own; int fit = C.Fit, dim = C.Dim;
            ApplyPreset(onbPreset);
            C.Scene = sc; C.Own = own; C.Fit = fit; C.Dim = dim;
            desk.Arrange(); app.Save();
        }
        C.Onboarded = true;
        ApplyHotkeys();
        desk.ShowTip(T("Порада: Ctrl+Alt+E — редагувати стіл · " + C.PaletteHotkey + " — командна палітра", "Tip: Ctrl+Alt+E — edit the desktop · " + C.PaletteHotkey + " — Command Palette"), 7.5);
        if (onbStandalone) Close();
        else Go("home");
    }

    public void SkipOnboarding()
    {
        C.Onboarded = true;
        app.Save();
        desk.ShowTip(T("Порада: Ctrl+Alt+E — редагувати стіл · " + C.PaletteHotkey + " — командна палітра", "Tip: Ctrl+Alt+E — edit the desktop · " + C.PaletteHotkey + " — Command Palette"), 6);
        if (onbStandalone) Close();
        else Go("home");
    }

    void DrawOnboarding()
    {
        const float CX = 56, CW = PW - 112;

        // Top header bar with step pills + instant UA/EN switch + close
        c.Text("Yamato", CX, 44, 21, Theme.InkPrimary, 3);
        c.Text(AppInfo.Short, CX +c.Measure("Yamato ", 21, 3), 44, 15, Theme.AccentCyan, 2);

        DrawStepPill(CX + 168, 20, 168, 32, "1", T("Мова і набір", "Language & set"), onbStep == 1, () => { onbStep = 1; if (View != null) View.Dirty = true; });
        c.Rect(CX + 342, 35, 18, 2, 1, Theme.BorderSubtle);
        DrawStepPill(CX + 366, 20, 184, 32, "2", T("Шпалери і запуск", "Wallpapers & launch"), onbStep == 2, NextOnboardStep);

        // Quick UA | EN pills right in the header for instant accessibility
        LangPill("onbua", "UA", !C.En, CX + CW - 144, 20, () => { C.En = false; app.Save(); });
        LangPill("onben", "EN", C.En, CX + CW - 94, 20, () => { C.En = true; app.Save(); });

        float q = ui.Button(c, "onbclose", PW - 52, 20, 34, 34, SkipOnboarding);
        c.Rect(PW - 52, 20, 34, 34, 9, Col.A(Col.White, q > 0 ? .08f : .03f));
        c.Icon(Ico.Close, PW - 44, 28, 18, q > 0 ? Theme.InkPrimary : Theme.InkSecondary);
        c.Rect(CX, 66, CW, 1, .5f, Theme.BorderHairline);

        if (onbStep == 1) DrawOnboardStep1(CX, CW);
        else DrawOnboardStep2(CX, CW);
    }

    void LangPill(string id, string code, bool on, float x, float y, Action click)
    {
        float hv = ui.Button(c, id, x, y, 44, 30, click);
        c.Rect(x, y, 44, 30, 8, on ? Theme.AccentCyanSoft : Col.A(Col.White, hv > 0 ? .06f : .025f));
        c.Line(x, y, 44, 30, 8, on ? 1.3f : 1f, on ? Theme.AccentCyan : Theme.BorderSubtle);
        c.Text(code, x + 22, y + 20, 12, on ? Theme.AccentCyan : Theme.InkSecondary, 3, 1, 36);
    }

    void DrawStepPill(float x, float y, float w, float h, string num, string label, bool active, Action click)
    {
        float hv = ui.Button(c, "onbst" + num, x, y, w, h, click);
        c.Rect(x, y, w, h, h / 2, active ? Theme.AccentCyanSoft : Col.A(Col.White, hv > 0 ? .05f : .02f));
        c.Line(x, y, w, h, h / 2, active ? 1.2f : 1f, active ? Theme.AccentCyan : Theme.BorderHairline);
        c.Rect(x + 8, y + 7, 18, 18, 9, active ? Theme.AccentCyan : Col.A(Col.White, .10f));
        c.Text(num, x + 17, y + 20.5f, 11, active ? Theme.InkOn(Theme.AccentCyan) : Theme.InkSecondary, 3, 1, 16);
        c.Text(label, x + 32, y + 21, 12.5f, active ? Theme.InkPrimary : Theme.InkSecondary, active ? 2 : 1, 0, w - 42);
    }

    void DrawOnboardStep1(float cx, float cw)
    {
        c.Text(T("Налаштуй робочий стіл за 1 хвилину", "Set up your desktop in 1 minute"), cx, 106, 22, Theme.InkPrimary, 3, 0, cw);
        c.Text(T("Крок 1 із 2 · Оберіть стартовий режим одним кліком — пізніше усе легко змінити", "Step 1 of 2 · Pick a starting mode in 1 click — you can customize anything later"), cx, 130, 13, Theme.InkSecondary, 1, 0, cw);

        var cards = new (string title, string sub, string tag, uint accent, int[] blocks)[]
        {
            (T("Баланс", "Balance"), T("Скло · Годинник, Музика, ПК, Погода", "Glass · Clock, Music, PC, Weather"), T("Рекомендовано", "Recommended"), Theme.AccentCyan, new[] { 4, 2, 1, 1 }),
            (T("Робота і фокус", "Work & Focus"), T("Aurora · Задачі, Нагадування, Таймер", "Aurora · Tasks, Reminders, Timer"), T("Продуктивність", "Focus"), 0xFF38D39F, new[] { 4, 2, 2, 1 }),
            (T("Мінімал", "Minimal"), T("Чиста сцена й великий годинник", "Clean scene & large clock only"), T("Легкість", "Clean"), 0xFFE8ECF5, new[] { 4, 0, 0, 0 }),
            (T("Ігри + Моніторинг", "Gaming + Monitor"), T("ПК 3×2 (CPU/GPU/VRAM) + Музика", "PC 3×2 (CPU/GPU/VRAM) + Music"), T("Максимум даних", "Telemetry"), Theme.AccentViolet, new[] { 4, 3, 2, 0 }),
        };

        float cardW = (cw - 14) / 2, cardH = 122, cy0 = 152;
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            float px = cx + (i % 2) * (cardW + 14);
            float py = cy0 + (i / 2) * (cardH + 14);
            bool on = onbPreset == idx;
            float hv = ui.Button(c, "onbpr" + idx, px, py, cardW, cardH, () =>
            {
                onbPreset = idx;
                onbWallPicked = false;
                ApplyPreset(idx);
                if (View != null) View.Dirty = true;
            });
            c.Rect(px, py, cardW, cardH, Theme.RadiusPanel, on ? Theme.AccentCyanSoft : Col.A(Col.White, hv > 0 ? .05f : .025f));
            c.Line(px, py, cardW, cardH, Theme.RadiusPanel, on ? 1.8f : 1f, on ? Theme.AccentCyan : Theme.BorderSubtle);

            // Mini desktop wireframe preview on the left of each preset card
            float mx = px + 16, my = py + 18, mw = 104, mh = 66;
            // the Horizon composition in miniature: the clock anchored bottom-left on its datum line, the structural rail growing from the top-right corner
            c.Rect(mx, my, mw, mh, Theme.RadiusSlab, Col.A(cards[idx].accent, .09f));
            c.Line(mx, my, mw, mh, Theme.RadiusSlab, 1f, Col.A(cards[idx].accent, .36f));
            c.Rect(mx + 8, my + mh - 20, 40, 8, 2, Col.A(Col.White, .30f));
            c.Rect(mx + 8, my + mh - 10, 40, 1, 0, Col.A(Col.White, .22f)); c.Rect(mx + 8, my + mh - 11, 12, Theme.DatumTick, 1.5f, Theme.AccentCyan);
            float ry0 = my + 7, rw0 = cards[idx].blocks[1] >= 3 ? 40 : 28;
            for (int ri = 1; ri < 4; ri++)
            {
                int bv = cards[idx].blocks[ri]; if (bv == 0) continue;
                float rh = bv >= 3 ? 26 : bv == 2 ? 14 : 10;
                c.Rect(mx + mw - 8 - rw0, ry0, rw0, rh, 3, Col.A(ri == 1 ? cards[idx].accent : Col.White, ri == 1 ? .44f : .18f)); ry0 += rh + 4;
            }

            float tx = mx + mw + 16, tw = cardW - mw - 46;
            c.Text(cards[idx].tag.ToUpperInvariant(), tx, py + 24, 10, on ? Theme.AccentCyan : Theme.InkMuted, 2, 0, tw - 24, 0.8f);
            if (on) c.Icon(Ico.Check, px + cardW - 30, py + 16, 16, Theme.AccentCyan);
            c.Text(C.En ? Profiles.Sets[idx].En : Profiles.Sets[idx].Ua, tx, py + 48, 16.5f, Theme.InkPrimary, 3, 0, tw);
            c.Text(C.En ? Profiles.Sets[idx].SubEn : Profiles.Sets[idx].SubUa, tx, py + 72, 12, Theme.InkSecondary, 1, 0, tw);
            c.Text(idx == 3 ? T("Багато даних про CPU/GPU/RAM", "Rich CPU/GPU/RAM live charts") : idx == 0 ? T("Готовий баланс стилю і користі", "Balanced look & daily utility") : idx == 1 ? T("Нічого зайвого для задач", "Focused daily workspace") : T("Максимум простору шпалер", "Maximum wallpaper space"), tx, py + 98, 11.5f, Theme.InkMuted, 1, 0, tw);
        }

        // Compact trust & simplicity strip
        float ay = 430;
        c.Rect(cx, ay, cw, 114, Theme.RadiusPanel, Theme.BgElevated);
        c.Line(cx, ay, cw, 114, Theme.RadiusPanel, 1f, Theme.BorderHairline);
        c.Text(T("БЕЗПЕЧНО ДЛЯ СИСТЕМИ ТА ЗРОЗУМІЛО З ПЕРШОЇ СЕКУНДИ", "SYSTEM-SAFE DEFAULTS · READY IN SECONDS"), cx + 18, ay + 24, 10.5f, Theme.InkMuted, 2, 0, cw - 36, 0.9f);
        var guarantees = new (string ico, string title, string sub)[]
        {
            (Ico.Win, T("Windows як завжди", "Windows untouched"), T("Панель задач і клавіша Win працюють штатно", "Taskbar and Win key keep standard behavior")),
            (Ico.Lock, T("Повна приватність", "Private by default"), T("Без акаунтів · IP-гео вимкнена", "No accounts · IP geo off by default")),
            (Ico.Folder, T("Прості шпалери", "Easy wallpapers"), T("Окрема папка для фото/відео + 21 GPU-сцена", "Dedicated folder for photos/videos + 21 GPU scenes")),
        };
        float gw = (cw - 36) / 3;
        for (int i = 0; i < 3; i++)
        {
            float gx = cx + 18 + i * gw;
            c.Icon(guarantees[i].ico, gx, ay + 40, 16, Theme.AccentCyan);
            c.Text(guarantees[i].title, gx + 22, ay + 53, 13, Theme.InkPrimary, 2, 0, gw - 30);
            c.Text(guarantees[i].sub, gx, ay + 75, 11.5f, Theme.InkMuted, 1, 0, gw - 12);
        }

        c.Rect(cx, PH - 78, cw, 1, .5f, Theme.BorderHairline);
        Theme.Button(c, ui, "onbskip", cx, PH - 60, 150, 40, T("Пропустити", "Skip setup"), SkipOnboarding);
        Theme.Button(c, ui, "onbnext", cx + cw - 210, PH - 60, 210, 40, T("Далі: Шпалери і запуск →", "Next: Wallpapers →"), NextOnboardStep, primary: true);
    }

    void DrawOnboardStep2(float cx, float cw)
    {
        c.Text(T("Шпалери, погода та запуск", "Wallpapers, weather & startup"), cx, 102, 20, Theme.InkPrimary, 3, 0, cw);
        c.Text(T("Крок 2 із 2 · Оберіть живі шпалери або файл із ПК, місто погоди й автозапуск", "Step 2 of 2 · Pick live wallpapers or your file, weather city, and autostart"), cx, 125, 12.5f, Theme.InkSecondary, 1, 0, cw);

        // Section A: Wallpapers (4 live thumbnails + Pick Own + Open Wallpapers Folder)
        float secY = 144;
        c.Text(T("ЖИВІ ШПАЛЕРИ ТА ПАПКА КОРИСТУВАЧА", "LIVE WALLPAPERS & YOUR FOLDER"), cx, secY + 14, 10.5f, Theme.InkMuted, 2, 0, 320, 0.9f);
        if (C.Scene == "own" && C.Own != "")
            c.Text(T("✓ Свій файл активний", "✓ Custom file active"), cx + 286, secY + 14, 11.5f, Theme.AccentCyan, 2, 0, 190);

        string ownLbl = T("Своє фото / відео…", "Own photo / video…");
        string dirLbl = T("Папка шпалер", "Wallpapers folder");
        float dirW = c.Measure(dirLbl, 13, 2) + 46;
        float ownW = c.Measure(ownLbl, 13, 2) + 46;
        Chip("onbown", ownLbl, Ico.Picture, cx + cw - dirW - ownW - 8, secY - 4, C.Scene == "own", PickOwn);
        Chip("onbdir", dirLbl, Ico.Folder, cx + cw - dirW, secY - 4, false, () =>
        {
            string dir = Scenes.WallpapersDir(app.P.DataDir);
            Scenes.EnsureWallpapersDir(app.P.DataDir);
            app.P.OpenUrl(dir);
        });

        float tw = (cw - 36) / 4, th = 72, ty = secY + 28;
        for (int i = 0; i < onbWalls.Length; i++)
        {
            string k = onbWalls[i];
            Scenes.Def def = Scenes.Find(k);
            float tx = cx + i * (tw + 12);
            bool on = C.Scene == k && C.Own == "";
            float hv = ui.Button(c, "onbw" + k, tx, ty, tw, th, () =>
            {
                C.Own = "";
                C.Scene = k;
                onbWallPicked = true;
                app.Save();
                app.Animate(.4);
                if (View != null) View.Dirty = true;
            });

            if (thumbs.TryGetValue(k, out Target t))
                c.Image(t.Tex, tx, ty, tw, th, Theme.RadiusCard, 0, 1, 1, 0);
            else
            {
                c.Rect(tx, ty, tw, th, Theme.RadiusCard, Col.A(def.Accent != 0 ? def.Accent : Theme.AccentCyan, .24f));
                if (View != null)
                {
                    var nt = new Target();
                    try { Scenes.Render(k, nt, 240, 136, 40, .5f, .5f, .8f, Tune.Def); }
                    catch (Exception e) { Log.Add(k + ": " + e.Message); }
                    thumbs[k] = nt;
                    View.Dirty = true;
                }
            }
            c.Rect(tx, ty + th - 26, tw, 26, Theme.RadiusCard, 0xAF0A0E16u);
            c.Line(tx, ty, tw, th, Theme.RadiusCard, on ? 2f : hv > 0 ? 1.4f : 1f, on ? Theme.AccentCyan : hv > 0 ? Theme.BorderFocus : Theme.BorderSubtle);
            c.Text(C.En ? def.En : def.Ua, tx + 10, ty + th - 8, 12, on ? Theme.AccentCyan : Theme.InkPrimary, on ? 3 : 2, 0, tw - 34);
            if (on) c.Icon(Ico.Check, tx + tw - 22, ty + 8, 14, Theme.AccentCyan);
        }

        // Section B: Weather + Privacy (8 localized quick cities + manual search + IP geo OFF default)
        float wy = 252, wh = 228;
        c.Rect(cx, wy, cw, wh, Theme.RadiusPanel, Theme.BgElevated);
        c.Line(cx, wy, cw, wh, Theme.RadiusPanel, 1f, Theme.BorderHairline);
        c.Icon(Ico.Lock, cx + 16, wy + 13, 16, Theme.AccentCyan);
        c.Text(T("Погода й приватність (IP-геолокація вимкнена за замовчуванням)", "Weather & privacy (IP geolocation off by default)"), cx + 40, wy + 25, 13.5f, Theme.InkPrimary, 2, 0, cw - 200);
        string statusCity = C.WCity != "" ? T("Обрано: ", "Selected: ") + C.WCity : T("Місто не вибрано", "No city chosen");
        c.Text(statusCity, cx + cw - 16, wy + 25, 12, C.WCity != "" ? Theme.AccentCyan : Theme.InkMuted, 2, 2, 165);

        float qx = cx + 16, qy = wy + 40;
        string clrLbl = T("Скинути", "Clear");
        float clrW = c.Measure(clrLbl, 12, 2) + 28;
        float maxQx = cx + cw - clrW - 22;
        Chip("onbwxclr", clrLbl, null, cx + cw - clrW - 14, qy, false, () =>
        {
            C.WCity = ""; C.WLat = C.WLon = double.NaN;
            desk.Data.Wx = null; app.Save();
        });
        for (int i = 0; i < onbQuickCities.Length; i++)
        {
            var qc = onbQuickCities[i];
            string cityLabel = C.En ? qc.en : qc.uk;
            bool picked = C.WCity == cityLabel || C.WCity == qc.uk || C.WCity == qc.en;
            float cwEst = c.Measure(cityLabel, 13, 2) + (picked ? 44 : 28) + 6;
            if (qx + cwEst > maxQx) { qx = cx + 16; qy += 32; }
            qx += Chip("onbqc" + i, cityLabel, picked ? Ico.Check : null, qx, qy, picked, () =>
            {
                C.WLat = qc.lat; C.WLon = qc.lon; C.WCity = cityLabel;
                desk.Data.Wx = null; app.Save(); desk.Data.WxAgain();
            });
        }

        float fy = wy + 106;
        FieldAt(cx + 16, fy, cw - 138, 38, T("Або знайти інше місто, напр. Тернопіль або Prague", "Or search another city, e.g. Poltava or Prague"));
        Theme.Button(c, ui, "onbwxgo", cx + cw - 112, fy, 96, 38, T("Пошук", "Search"), SearchCity, Ico.Search, primary: true);

        float ry = fy + 48;
        if (wxSearching) c.Text(T("Шукаю місто через Open-Meteo…", "Searching cities via Open-Meteo…"), cx + 18, ry + 11, 12, Theme.InkSecondary, 1, 0, cw - 36);
        else if (!string.IsNullOrEmpty(wxErr)) c.Text(wxErr, cx + 18, ry + 11, 12, Theme.StatusError, 1, 0, cw - 36);
        else if (wxCities.Count > 0)
        {
            float rx = cx + 16;
            for (int i = 0; i < wxCities.Count && i < 3; i++)
            {
                GeoCity gc = wxCities[i];
                float w = Chip("onbwxh" + i, gc.Name, Ico.Plus, rx, ry - 4, false, () =>
                {
                    C.WLat = gc.Lat; C.WLon = gc.Lon; C.WCity = gc.Name;
                    wxCities = new(); text = ""; caret = 0; wxErr = "";
                    desk.Data.Wx = null; app.Save(); desk.Data.WxAgain();
                });
                rx += w;
                if (rx > cx + cw - 120) break;
            }
        }
        else c.Text(T("Оберіть місто вище або знайдіть потрібне за назвою", "Pick a city above or search any location by name"), cx + 18, ry + 11, 11.5f, Theme.InkMuted, 1, 0, cw - 36);

        c.Text(T("Автовизначення за IP вимкнено для приватності (опційно праворуч):", "IP auto-location stays off for privacy (optional opt-in on the right):"), cx + 18, wy + wh - 15, 11.5f, Theme.InkMuted, 1, 0, cw - 170);
        string ipLbl = C.IpGeoConsent ? T("IP-гео: увімк.", "IP geo: ON") : T("IP-гео: вимк.", "IP geo: OFF");
        Chip("onbip", ipLbl, null, cx + cw - 144, wy + wh - 33, C.IpGeoConsent, () => { C.IpGeoConsent = !C.IpGeoConsent; app.Save(); });

        // Section C: 2 clean side-by-side toggles (Autostart + Lite Glass)
        float swW = (cw - 14) / 2, sy1 = 490, sy2 = 490;
        Theme.Switch(c, ui, "onbauto", cx, 490, swW,
            T("Запускати разом із Windows", OperatingSystem.IsWindows() ? "Start with Windows" : "Start with system"),
            T("фоновий старт після входу в систему", "launch cleanly after sign-in"),
            app.P.Autostart, () => { app.P.Autostart = !app.P.Autostart; if (View != null) View.Dirty = true; }, ref sy1);
        Theme.Switch(c, ui, "onblite", cx + swW + 14, 490, swW,
            T("Легке скло (Lite Glass)", "Lite Glass mode"),
            T("без розмиття фону для макс. FPS", "skips backdrop blur for max speed"),
            C.LiteGlass, () => { C.LiteGlass = !C.LiteGlass; app.Save(); }, ref sy2);

        // Footer bar
        c.Rect(cx, PH - 78, cw, 1, .5f, Theme.BorderHairline);
        Theme.Button(c, ui, "onbback", cx, PH - 60, 140, 40, T("← Назад", "← Back"), () => { onbStep = 1; if (View != null) View.Dirty = true; });
        Theme.Button(c, ui, "onbgo", cx + cw - 206, PH - 60, 206, 40, T("Запустити Yamato", "Launch Yamato"), CompleteOnboarding, Ico.Check, primary: true);
    }
}
