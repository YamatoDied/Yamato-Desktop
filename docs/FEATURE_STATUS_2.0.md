# Yamato Desktop 2.0 — Матриця статусів функцій (`FEATURE_STATUS_2.0`)

**Оновлено:** 2026-12-09 (після завершення Stage 9: стабілізація Linux-коду/скриптів, офлайн `linux-x64` L0 + 84/84 L1, перезбірка Windows RC1)  
**Канонічна збірка:** `native/YamatoCore.csproj` (`.NET 10`, `Version = 2.0.0`, `PublishSingleFile = true`, `win-x64`)

> **Умовні позначення рівнів перевірки (за Blueprint §12):**
> - **L0 (Build / Static):** компіляція `dotnet publish` / `Release` без помилок і без попереджень поза `CA1416`.
> - **L1 (Unit / Logic):** модульні автотести (`--text`, `--test-config`, `--test-desk`, `--test-shell`, `--test-panel`, `--test-rel`).
> - **L2 (Offscreen Render):** `--shot`, `--desk`, `--desk --lite`, `--bench`, `--bench --lite` + візуальний аудит PNG.
> - **L3 (System API):** `--sys` із реальними Win32/PDH/WMI/WinRT/Open-Meteo викликами.
> - **L4 (Live Desktop):** реальний запуск на Windows Desktop (`--for`, `--guard`, `boot.lock`, трей/хуки).
> - **L5 (Installer):** інсталятор `YamatoDesktop-2.0-Setup.exe` (clean install, upgrade 1.4/1.5 → 2.0, uninstall).

---

## 1. Нативне ядро, Windows Shell, продуктивність і реліз

| Функція | Де в коді | Статус | Що перевірено | Що НЕ перевірено / обмеження |
|---|---|---|---|---|
| **Канонічна staging-збірка без блокування (`build.bat`)** | `native/build.bat`, `build-native.bat`, `native/YamatoCore.csproj`, `native/app.manifest` | **L0–L3 PASS** | `PublishSingleFile=true`, `Version 2.0.0.0`, 0 `IL2026`/`CS0649`/`CS0414`, генерується `SHA256SUMS.txt`. | Linux single-file publish і підпис Authenticode (немає сертифіката підпису). |
| **Інсталятор Inno Setup 6 (`YamatoDesktop-2.0-Setup.exe`)** | `extras/Build-Installer.iss` | **L5 (перевірка на Stage 8)** | Встановлює `YamatoCore.exe` + `README.txt` + `LICENSE` без браузера, прибирає файли 1.4/1.5, зберігає `%LOCALAPPDATA%\YamatoDesktop`. | Перевіряється в ізольованому середовищі Stage 8 на одному ПК (Windows 11). |
| **Вікно під іконками Windows (`Progman`/`WorkerW` + DXGI)** | `Win.cs`, `WinPresent.cs` | **L2 + L4** | DXGI flip + DirectComposition, детекція `Dx.DeviceLost` і rate-limited відновлення; `--for` перевіряє `screen check`. | Windows 10 (різні білди), реальний TDR reset драйвера, системи без `WGL_NV_DX_interop`. |
| **Життєвий цикл OS (Sleep/Wake, `Win+L`, зміна монітора/DPI)** | `Platform.cs`, `WinInput.cs`, `App.cs`, `Data.cs` | **L1 + реалізовано** | `MonitorSig`, `EffectiveFps`, пауза `Data.SetPaused`, `WM_POWERBROADCAST`, `WM_WTSSESSION_CHANGE`, `WM_DISPLAYCHANGE`, `Dispose()`. | Живі OS цикли Sleep/Wake, Lock/Unlock, hot-plug фізичного кабелю монітора. |
| **Safe Mode (`--safe` + `boot.lock`) та `--guard`** | `Program.cs`, `App.cs`, `WinTasks.cs` | **L1 + L4** | Авто-увімкнення SafeMode після ≥2 падінь; `--guard 0` та `--guard <pid>`; відновлення taskbar/icons/AppBars при `UnhandledException`. | Живе тестування після `End task` при увімкненому `HideBar = true`. |
| **Приватна діагностика та краш-репорти** | `Diagnostics.cs`, `Program.cs`, `PanelHome.cs` | **L1 + L2** | `--test-rel` гарантує маскування шляхів/юзера/хоста (із захистом `Yamato`), ZERO-PII у `BuildSnapshot` та ротацію 5 файлів. | — |
| **21 GPU-сцена GLSL + власні фото/відео** | `native/scenes/*.glsl`, `Scene.cs`, `Picture.cs`, `Decoder.cs` | **L2 + L4 частково** | 21/21 сцена `--shot` (`error 0`), слайдери `Speed`/`Bright`/`Sat`/`Dim` + `Own` `Fill`/`Fit`/`Stretch`. | Тривалий тест власних важких `.mp4`/`.mkv` файлів (4K 60fps). |

---

## 2. Design System, Desktop Canvas та 14 віджетів

| Функція | Де в коді | Статус | Що перевірено | Що НЕ перевірено / обмеження |
|---|---|---|---|---|
| **Yamato Graphite + `Lite Glass` + `Reduced Motion`** | `Theme.cs`, `Look.cs` | **L1 + L2** | Семантичні токени `Bg*`/`Ink*`/`Accent*`/`SurfaceL1..L3`; пресети сумісності `iOS`/`Pixel`/`Nothing`; `--desk --lite` та `--bench --lite`. | Контраст у реальному 24-годинному циклі на різнокольорових відео-шпалерах. |
| **Desktop Canvas: Normal / Edit Mode (`Ctrl+Alt+E`), Clean Desktop** | `Desk.cs` | **L1 + L2 (`--test-desk`)** | `GridOf` (нижня межа `26` без Dock), захист від перетягування поза Edit Mode, `CleanDesktop` не стирає `Places`, `Toast` undo. | Живе перетягування мишею по сітці на мульти-DPI моніторах. |
| **Смарт-стопки (`Smart Stacks`)** | `Desk.cs` | **L1 + L2 (`--test-desk`)** | Пріоритети (`timer > rem > now > morning wx`), 15-с cooldown, `SmartHold` при колесі, `Add`/`Out`/`Joiners`. | Жива прокрутка колесом на реальному столі. |
| **14 віджетів (`clock`..`calc`) та стани Empty/Offline** | `Widgets.cs`, `Widgets2.cs`, `Weather.cs` | **L1 + L2 + L3** | Усі 14 віджетів (включно з `empty.png` і `stage4-empty-en.png`), Open-Meteo `SearchCity` та `--sys` (`Load`, `Media`, `Batteries`, `Wx`, `Front`). | Жива робота Bluetooth-батарей через `cfgmgr32` з підключеною гарнітурою/мишею; активне відтворення Spotify/YouTube у живому `now`. |

---

## 3. Command Center, Settings, Onboarding та Профілі

| Функція | Де в коді | Статус | Що перевірено | Що НЕ перевірено / обмеження |
|---|---|---|---|---|
| **Quick Panel (380×560 dp, незалежно від Dock/Bar)** | `QuickPanel.cs`, `Shell.cs` | **L1 + L2 (`--test-shell`)** | Відкриття з трею (`--safe` fallback → `Panel`), 2×2 профілі + дії столу, SMTC, гучність, аудіовиходи `T.Outs`, opt-in кутовий тригер. | Живе перемикання фізичного аудіовиходу (`T.Outs` COM `IPolicyConfig`), жива іконка трею на кількох DPI. |
| **Command Palette (`Ctrl+Alt+Y`, 580×470 dp)** | `CommandPalette.cs`, `Shell.cs`, `WinInput.cs` | **L1 + L2 (`--test-shell`)** | Порожній вигляд 4+4, живий калькулятор `= 84,15`, пошук програм/файлів/налаштувань, навігація `↑`/`↓`/`Tab`/`Home`/`Enter`/`Esc`, click-outside. | Живі конфлікти `Ctrl+Alt+Y` із третіми програмами та реальний пошук по великому диску. |
| **Безпечні налаштування оболонки й клавіш** | `Config.cs`, `WinInput.cs`, `PanelHome.cs` | **L1 + L2** | `DockOn=false`, `BarOn=false`, `WinKeyOptIn=false`, `AltSpaceOptIn=false`, `CornerTrigger=false`, `IpGeoConsent=false`, перевірка конфліктів хоткеїв. | Інтерактивний тест opt-in `Alt+Space` та `Win` поруч із повноекранними іграми. |
| **Settings Window (`940×640 dp`) + Onboarding + Профілі** | `Panel.cs`, `PanelHome.cs`, `Onboarding.cs`, `Profiles.cs` | **L1 + L2 (`--test-panel`)** | Сторінка `Home` (3 пресети), пошук по 34 пунктах, `Простий / Експерт`, 2-кроковий Onboarding, `AutoHold`, `Duplicate`, журнал `History`, `ResetDefaults`. | Інтерактивне введення кирилиці та скрол мишею в живому вікні Settings. |

---

## 4. Свідомо поза 2.0 RC1 (P2 або Stage 9)

- **Stage 9 (Linux — L0 + L1 PASS; живий L4 очікується):** `X11.cs`, `Wayland.cs`, `Unix.cs`, `LinuxSys.cs`, `Program.cs`, UI-індикація обмежень у `PanelHome.cs`/`Onboarding.cs`, staging-скрипти (`native/build.sh`, `native/install-linux.sh`, `native/uninstall-linux.sh`) та [LINUX_COMPATIBILITY_2.0.md](LINUX_COMPATIBILITY_2.0.md). Офлайн `linux-x64` single-file ELF (`17 619 246` Б) збирається з 0 помилок і 0 не-`CA1416` попереджень, `--text` **17/17 OK** (загалом **84/84 L1 OK**). Реальна Linux X11/Wayland перевірка (L2–L5) очікує Linux-машину або VM (на білд-хості Windows немає WSL/Docker).
- **Автооновлення (`Updater`):** відкладено до повного закриття L4/L5 і верифікації SHA-256 (безпекові інструкції Stage 1/2).
- **Архівні/відкладені функції веб-версії 1.x (P2):** імпорт Wallpaper Engine, YouTube-шпалери (`yt-dlp`), AI-асистент / «Опиши шпалеру», майстерня віджетів, сніг на робочому столі, USB-заряд Android через ADB.
