# Yamato Desktop 2.0 — Матриця статусів функцій (`FEATURE_STATUS_2.0`)

**Оновлено:** 2026-12-09 (чиста коренева структура `src/*`, `wallpapers/`, `installer/`, `docs/`, `Build.bat`, `YamatoCore.exe` + `YamatoDesktop-2.0-Setup.exe` прямо в корені)  
**Канонічна збірка:** `YamatoCore.csproj` (`.NET 10`, `Version = 2.0.0`, `PublishSingleFile = true`, `win-x64`, чиста нативна кодова база без HTML-версії)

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
| **Канонічна збірка (`Build.bat`)** | `Build.bat`, `YamatoCore.csproj`, `app.manifest` | **L0–L3 PASS** | `PublishSingleFile=true`, `Version 2.0.0.0`, 0 `IL2026`/`CS0649`/`CS0414`, створює `YamatoCore.exe`, `YamatoDesktop-2.0-Setup.exe` у корені та `docs\SHA256SUMS.txt` (`bin`/`obj` у `%TEMP%`). | Linux single-file publish і підпис Authenticode. |
| **Інсталятор Inno Setup 6 (`YamatoDesktop-2.0-Setup.exe`)** | `installer/Build-Installer.iss` | **L5 (staging built)** | Встановлює `YamatoCore.exe` + `README.txt` + `LICENSE` без браузера, прибирає файли 1.4/1.5, зберігає `%LOCALAPPDATA%\YamatoDesktop`. | Повторний інтерактивний L5 після перебудови папок очікує тесту користувача. |
| **Вікно під іконками Windows (`Progman`/`WorkerW` + DXGI)** | `Win.cs`, `WinPresent.cs` | **L2 + L4** | DXGI flip + DirectComposition, детекція `Dx.DeviceLost` і rate-limited відновлення; `--for` перевіряє `screen check`. | Windows 10 (різні білди), реальний TDR reset драйвера, системи без `WGL_NV_DX_interop`. |
| **Життєвий цикл OS (Sleep/Wake, `Win+L`, зміна монітора/DPI)** | `Platform.cs`, `WinInput.cs`, `App.cs`, `Data.cs` | **L1 + реалізовано** | `MonitorSig`, `EffectiveFps`, пауза `Data.SetPaused`, `WM_POWERBROADCAST`, `WM_WTSSESSION_CHANGE`, `WM_DISPLAYCHANGE`, `Dispose()`. | Живі OS цикли Sleep/Wake, Lock/Unlock, hot-plug фізичного кабелю монітора. |
| **Safe Mode (`--safe` + `boot.lock`) та `--guard`** | `Program.cs`, `App.cs`, `WinTasks.cs` | **L1 + L4** | Авто-увімкнення SafeMode після ≥2 падінь; `--guard 0` та `--guard <pid>`; відновлення taskbar/icons/AppBars при `UnhandledException`. | Живе тестування після `End task` при увімкненому `HideBar = true`. |
| **Віджети на кількох екранах (2.4)** | `DeskScreens.cs`, `Config.cs`, `PanelWidgets.cs` | **L1 + L2, частково L3** | Перенесення, обидва екрани, обмін екранів, від’єднання й повернення монітора, зміна роздільної здатності (`--test-desk`, 26 перевірок); меню, панель і налаштування з двома екранами (`--desk`); наживо старт без одного з екранів. | Справжня мишка між двома моніторами, від’єднання кабелю. |
| **Три масштаби, кнопки під мишкою (2.5)** | `DeskGrid.cs`, `DeskStacks.cs`, `DeskDraw.cs`, `Panel.cs`, `Config.cs` | **L1 + L2** | 1500 випадкових змін розміру без накладань і виходу за екран, скасування, введення числа, режими появи кнопок | Справжня мишка на кількох моніторах |
| **Ліміти ШІ та чат (2.5)** | `AiWidget.cs`, `PanelWidgets.cs`, `WebHost.cs` | **L1 + L2, чат L3** | Кілька лімітів одного ШІ, час до скидання, збереження; сайти семи сервісів відкриваються у вікні | Вхід у свій акаунт, розмова |
| **Списки: задачі, нагадування, столи, ШІ (2.7)** | `PanelNotes.cs`, `PanelRows.cs`, `PanelText.cs`, `Widgets.cs` (`Tasks`), `Widgets2.cs` (`Rems`) | **L1 + L2** | Додавання, редагування, перетягування, стрілки, зірка, видалення й повернення, календар, нотатка (`ListTests.cs` через справжнє малювання й зони натискання) | Справжня мишка й екран, Linux |
| **Сповіщення про нову версію (2.7)** | `Update.cs`, `DeskNews.cs`, `PanelHome.cs`, `WinInput.cs` (`Notice`) | **L1 + L2** | Один раз на версію, не поверх гри, «Пізніше», вимикач, безпечний режим, плашка у вільному куті двома мовами | Справжнє сповіщення Windows; повний шлях від виходу версії до встановлення; на Linux лише плашка |
| **Око з коду (2.6)** | `wallpapers/eye*.glsl`, `Scene.cs` (`Def.Follow`), `App.cs` (`Look`, `Follow`, `SceneScale`) | **L1 + L2** | Куди дивиться око, межі, нудьга без руху, два монітори, `Reduced Motion`, чіткість до 4K (`--test-shell`); 47 сцен у `--shot`; клік по оку, затиснута кнопка (зіниця вузька, райдужка крутиться), розділ «Очі» і повзунок «Зіниця на клік» (`EyeTap`) в `--desk` | Довга робота зі справжньою мишкою, два справжні монітори, AMD/Intel, Wayland |
| **Стиль «Скло» і вигляд віджетів (2.6)** | `Look.cs`, `Canvas.cs` (`Lens`, `Behind`), `PanelWidgets.cs` (`WidLook`), `DeskMenu.cs` | **L1 + L2** | Стиль для всіх і для одного віджета, сторінка «Вигляд віджетів» двома мовами, пресет «Скло», команда пошуку; знімки на дев’яти шпалерах | Читабельність на власних фото й відео, час кадру на вбудованій графіці |
| **Меню віджета, центр і краї (2.6)** | `DeskMenu.cs`, `DeskPlace.cs`, `DeskDraw.cs` | **L1 + L2** | Меню вище панелі задач, точний центр, відступ 6 px, дрібні кроки до всіх чотирьох країв, місце поруч із годинником (`DeskChecks.cs`), збереження прив’язок | Справжня мишка, два справжні монітори, інший масштаб Windows |
| **«Перегляд столу» (2.6)** | `Panel.cs` (`Shrink`, `DrawMini`) | **L1 + L2** | Смужка, повернення на ту саму сторінку, Esc, «Готово» (`--test-panel`); написи в трьох стилях двома мовами (`--desk`) | Справжнє вікно на двох моніторах, Linux |
| **Стиль «Код» і окремий стиль вікон (2.6)** | `Look.cs`, `Theme.cs`, `Canvas.cs`, `DeskDraw.cs`, `Panel.cs`, `Profiles.cs` | **L1 + L2** | Збереження, профілі, пресет, команда пошуку, «Скасувати»; стиль віджетів (`Style`) не змінює вікон (`Skin`) і навпаки; усі сторінки налаштувань двома мовами без обрізаних кнопок, центр керування, пошук, меню (`--desk`) | Світла тема панелі лише на двох сторінках, Linux |
| **Відео з YouTube шпалерами (2.4)** | `Tube.cs`, `WebHost.cs`, `WinTube.cs`, `PanelWall.cs`, `CommandPalette.cs` | **L1 + L2 + L3** | Розбір посилань, список відео, помилки (`--test-config`, `--test-desk`); `--tube` наживо: 60 кадрів/с, повтор, пауза, вікно пошуку, 0 процесів після виходу. | Лише Windows і WebView2. Windows 10, AMD/Intel, прямі ефіри, багатогодинна робота. |
| **Приватна діагностика та краш-репорти** | `Diagnostics.cs`, `Program.cs`, `PanelHome.cs` | **L1 + L2** | `--test-rel` гарантує маскування шляхів/юзера/хоста (із захистом `Yamato`), ZERO-PII у `BuildSnapshot` та ротацію 5 файлів. | — |
| **21 GPU-сцена GLSL у `wallpapers/` + папка користувача** | `wallpapers/*.glsl`, `src/Engine/Scene.cs`, `Picture.cs`, `Decoder.cs`, `Panel.cs` | **L2 + L4** | `Scenes.VerifyAll()` строго перевіряє 21/21 шейдер, автоматично створюється `%LOCALAPPDATA%\YamatoDesktop\wallpapers\` (+ portable `wallpapers/` поруч із exe) для `.png/.jpg/.webp/.mp4/.glsl`. | Тривалий тест важких власних 4K `.mp4`/`.mkv` файлів. |

---

## 2. Design System, Desktop Canvas та 14 віджетів

| Функція | Де в коді | Статус | Що перевірено | Що НЕ перевірено / обмеження |
|---|---|---|---|---|
| **Yamato Graphite + `Lite Glass` + `Reduced Motion`** | `Theme.cs`, `Look.cs` | **L1 + L2** | Семантичні токени `Bg*`/`Ink*`/`Accent*`/`SurfaceL1..L3`; пресети сумісності `iOS`/`Pixel`/`Nothing`; `--desk --lite` та `--bench --lite`. | Контраст у реальному 24-годинному циклі на різнокольорових відео-шпалерах. |
| **Desktop Canvas: Normal / Edit Mode (`Ctrl+Alt+E`), Clean Desktop** | `Desk.cs` | **L1 + L2 (`--test-desk`)** | `GridOf` (нижня межа `26` без Dock), захист від перетягування поза Edit Mode, `CleanDesktop` не стирає `Places`, `Toast` undo. | Живе перетягування мишею по сітці на мульти-DPI моніторах. |
| **Смарт-стопки (`Smart Stacks`)** | `Desk.cs` | **L1 + L2 (`--test-desk`)** | Пріоритети (`timer > rem > now > morning wx`), 15-с cooldown, `SmartHold` при колесі, `Add`/`Out`/`Joiners`. | Жива прокрутка колесом на реальному столі. |
| **14 віджетів (`clock`..`calc`) + Професійний моніторинг ПК (`Pc`)** | `Widgets.cs`, `Widgets2.cs`, `WinSys.cs`, `LinuxSys.cs`, `Data.cs`, `Weather.cs` | **L1 + L2 + L3** | Усі 14 віджетів, 5 адаптивних розмірів `Pc` (`1×1`..`4×2`) + `520×480` Peek, навантаження по ядрах, MHz, VRAM/GPU рушії, Disk R/W, Network ↓/↑, Top-5 процесів, `Calc ^` та `--sys`. | Жива робота Bluetooth-батарей через `cfgmgr32` з підключеною гарнітурою/мишею; активне відтворення Spotify/YouTube у живому `now`. |

---

## 3. Command Center, Settings, Onboarding та Профілі

| Функція | Де в коді | Статус | Що перевірено | Що НЕ перевірено / обмеження |
|---|---|---|---|---|
| **Quick Panel (380×560 dp, незалежно від Dock/Bar)** | `QuickPanel.cs`, `Shell.cs` | **L1 + L2 (`--test-shell`)** | Відкриття з трею (`--safe` fallback → `Panel`), 2×2 профілі + дії столу, SMTC, гучність, аудіовиходи `T.Outs`, opt-in кутовий тригер. | Живе перемикання фізичного аудіовиходу (`T.Outs` COM `IPolicyConfig`), жива іконка трею на кількох DPI. |
| **Command Palette (`Ctrl+Alt+Y`, 580×470 dp)** | `CommandPalette.cs`, `Shell.cs`, `WinInput.cs` | **L1 + L2 (`--test-shell`)** | Порожній вигляд 4+4, живий калькулятор `= 84,15`, пошук програм/файлів/налаштувань, навігація `↑`/`↓`/`Tab`/`Home`/`Enter`/`Esc`, click-outside. | Живі конфлікти `Ctrl+Alt+Y` із третіми програмами та реальний пошук по великому диску. |
| **Безпечні налаштування оболонки й клавіш** | `Config.cs`, `WinInput.cs`, `PanelHome.cs` | **L1 + L2** | `DockOn=false`, `BarOn=false`, `WinKeyOptIn=false`, `AltSpaceOptIn=false`, `CornerTrigger=false`, `IpGeoConsent=false`, перевірка конфліктів хоткеїв. | Інтерактивний тест opt-in `Alt+Space` та `Win` поруч із повноекранними іграми. |
| **Settings Window (`940×640 dp`) + 1-хв Onboarding + Профілі** | `Panel.cs`, `PanelHome.cs`, `Onboarding.cs`, `Profiles.cs` | **L1 + L2 (`--test-panel`)** | Сторінка `Home` (4 пресети включно з `Gaming + Monitor`), пошук з автоскролом, кнопка `⚙` і бейджі розміру на кожному віджеті, швидкий 2-кроковий Onboarding (`UA\|EN`, пресети, шпалери, 8 міст). | Інтерактивне введення кирилиці та скрол мишею в живому вікні Settings. |

---

## 4. Свідомо поза 2.0 RC1 (P2 або Stage 9)

- **Linux-бекенд у ядрі (`X11.cs`, `Wayland.cs`, `Unix.cs`, `LinuxSys.cs`):** модульні тести `--text` проходять; живий запуск X11/Wayland очікує Linux-сесію. Окрему застарілу папку `linux/` та старий веб-інтерфейс `app/`/`YamatoHost.cs` видалено з репозиторію.
- **Автооновлення (`Updater`):** відкладено до повного закриття L4/L5 і верифікації SHA-256 (безпекові інструкції Stage 1/2).
- **Архівні/відкладені функції веб-версії 1.x (P2):** імпорт Wallpaper Engine, YouTube-шпалери (`yt-dlp`), AI-асистент / «Опиши шпалеру», майстерня віджетів, сніг на робочому столі, USB-заряд Android через ADB.
