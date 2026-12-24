# Yamato Desktop 2.0 — Технічний аудит репозиторію (Етап 0)

**Дата аудиту:** 2026-12-08  
**Активна гілка:** `yamato-2.0`  
**Режим:** Read-only аналіз коду, збірки та безпечних headless-перевірок (без зміни коду продукту, без перезапуску активного Yamato та без змін робочого столу).

---

## 1. Стан Git та структура репозиторію

### 1.1. Гілка та незакомічені зміни
Команда `git status -sb` та `git branch -a`:
- Активна гілка: `yamato-2.0`.
- Інші локальні гілки: `main`, `release-1.5`, `backup/before-upgrade-2026-12-04`, `backup/stage-1-done`, `backup/stage-2-grid`.
- Останній коміт: `01b48de` (`native: fix the experimental dock default (comment swallowed code)`).
- Незакомічені зміни у робочому дереві (`git diff --stat`):
  - `.gitignore` — додано ігнорування `promo/*.mp4` та виправлено перенесення рядка `native/out/`.
  - `RELEASE-2.0.md` — дописано блок «Нативне ядро (Windows): виміри 2026-12-06».
  - `YamatoHost.cs` — `APP_VERSION` змінено з `"Release 1.5"` на `"Release 2.0"` (рядок 2738).
  - `app/update.js` — `UPD_VER` змінено з `'Release 1.5'` на `'Release 2.0'` (рядок 9).
  - `native/YamatoCore.csproj` — `<Version>` змінено з `3.0.0` на `2.0.0` (рядок 15).
- Невідстежувані файли (`??`): папка `promo/` (`promo/TIKTOK-2.0.md`, `promo/yamato-2.0-tiktok.mp4`).

### 1.2. Загальна структура проєкту
У репозиторії паралельно співіснують **три покоління / середовища виконання**:

| Каталог / файл | Призначення | Технологічний стек | Стан у 2.0 |
|---|---|---|---|
| `native/` (`native/src/*.cs`, `native/scenes/*.glsl`, `native/YamatoCore.csproj`) | **Нове нативне ядро `YamatoCore`** (без браузера) | .NET 10 (`net10.0`), C# latest + `unsafe`, OpenGL 3.3, WGL/D3D11/DXGI/DirectComposition (Windows), X11/GLX і Wayland/EGL (Linux) | **Основна цільова база Yamato 2.0**, активно розвивається |
| `YamatoHost.cs` + `app/` + `YamatoDesktop.exe` | **Попередня гібридна веб-версія** | .NET Framework 4 (`csc.exe`, C# 5) + Edge/Chrome WebView (`app/*.html|css|js`) + локальний HTTP-сервер | Помічена в `PLAN-2.0.md` як запасна до релізу; містить низку функцій, ще не перенесених у `native/` |
| `linux/` (`yd_host.py`, `yd_window.py`, `yd_*.py`) | **Попередній Linux-бекенд для веб-версії** | Python 3 + Qt6 WebEngine (`PySide6`) + X11/EWMH | Застарілий відносно змін 2.0 (`APP_VERSION = "Release 1.5"` у `linux/yd_host.py:11`), не оновлений до паритету |
| `extras/` (`Build-Installer.iss`, `tests/`, `old-panel/`, `YamatoDesktop-Release-1.4-Setup.exe`) | Інсталятор, тести веб/Linux-версії, старі панелі | Inno Setup 6, Python, Node.js/Puppeteer, Deno lint | Інсталятор і частина тестів орієнтовані на 1.4/1.5 веб-збірку |
| `docs/` | Скриншоти та промо-сторінка для GitHub Pages (`docs/index.html`) | Статичний HTML/JPG | Відображає стару версію / стилі |

---

## 2. Зіставлення збірки, інсталяції та оновлення (Legacy vs Native)

| Аспект | Стара веб-збірка (`Build.bat` / `Build-Installer.iss`) | Нативна збірка (`native/build.bat` / `native/YamatoCore.csproj`) | Виявлена розбіжність / проблема |
|---|---|---|---|
| **Точка входу збірки** | Кореневий `Build.bat` та `Build-Installer.bat` | `native/build.bat` (Windows), `native/build.sh` (Linux) | Кореневий `Build.bat` досі збирає стару веб-версію (`YamatoHost.cs` → `YamatoDesktop.exe`), примусово виконує `taskkill /f /t /im YamatoDesktop.exe` і запускає її. |
| **Компілятор і runtime** | `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` (C# 5, .NET Framework 4.0+) | `dotnet publish . -c Release -r win-x64 -p:PublishSingleFile=true` (.NET 10 SDK, self-contained, trimmed) | Різні інструменти та несумісні набори файлів; `YamatoCore.csproj` не має NuGet-залежностей, але потребує кешу runtime-пакетів `.NET 10`. |
| **Вихідний бінарник** | `YamatoDesktop.exe` у корені (377 344 Б у репо; 307 200 Б при локальній перевірці `csc.exe`) + папка `app/` | `native/out/win-x64/YamatoCore.exe` (15 353 248 Б ≈ 14.6 МБ, один файл, без потреби в `app/` у runtime, бо `app/gl2.js` та `native/scenes/*.glsl` вшиті як `EmbeddedResource`) | Немає єдиного canonical staging package; у корені лежить зібраний `YamatoDesktop.exe` (від 06.12.2026), а в `extras/` — бінарний інсталятор `YamatoDesktop-Release-1.4-Setup.exe`. |
| **Версія в метаданих** | `YamatoHost.cs:2738` і `app/update.js:9` — `"Release 2.0"`, але `extras/Build-Installer.iss:3-5` — `"Release 1.5"` (`1.5.0.0`) | `native/YamatoCore.csproj:15` — `<Version>2.0.0</Version>`, але `native/app.manifest:3` — `version="3.0.0.0"` | Розсинхрон версій: `Build-Installer.iss` має `1.5`, `app.manifest` має `3.0.0.0`, `YamatoCore.csproj` — `2.0.0`. |
| **Інсталятор** | `extras/Build-Installer.iss` (Inno Setup 6): перевіряє наявність Edge/Chrome (`BrowserFound()`), ставить `YamatoDesktop.exe`, `YamatoHost.cs`, `Build.bat`, `README.txt`, `app\*`, автозапуск `HKCU\...\Run\YamatoDesktop` | **Відсутній** | Немає жодного інсталятора для `YamatoCore.exe`. Інсталятор `Build-Installer.iss` встановлює застарілу веб-версію та вимагає браузер. |
| **Автооновлення** | `YamatoHost.cs` (`RunUpdate`, `UpdScript`, рядки 2930–3027) + `app/update.js`: перевіряє GitHub `/releases/latest`, SHA-256 (`digest`), розпаковує ZIP із `YamatoHost.cs` + `app/index.html`, запускає `Build.bat` | **Відсутнє** | Нативне ядро не має вбудованого механізму перевірки, завантаження, перевірки підпису/хешу та безпечного оновлення або rollback. |
| **Передача керування** | `POST /__quit` слухає веб-хост | `WinHand.TakeOver()` / `WinHand.GiveBack()` (`native/src/WinHand.cs`) | Нативне ядро вміє зупиняти `YamatoDesktop.exe`, забирати автозапуск і повертати HTML-версію через трей, але це тимчасовий перехідний міст. |

---

## 3. Карта модулів і залежностей `native/`

Усі 37 вихідних файлів у `native/src/` належать одному простору імен `Yamato` (`native/YamatoCore.csproj` збирає `src\**\*.cs`, `<ImplicitUsings>disable</ImplicitUsings>`, `<PublishTrimmed>true</PublishTrimmed>`, `<TrimMode>full</TrimMode>`).

### 3.1. Ядро життєвого циклу, конфігурації та платформної абстракції
- **`Program.cs`** (`Program`, `Log`, `Png`): CLI-маршрутизатор (`--text`, `--guard`, `--shot`, `--sys`, `--desk`, `--quit`, `--next`, `--for`), вибір бекенда `Platform.Pick()` (`Win`, `Wayland`, `X11`), запис у `%LOCALAPPDATA%\YamatoDesktop\core.log` або `~/.local/share/YamatoDesktop/core.log`, мінімальний кодер PNG (`Png.Save`).
- **`App.cs`** (`App`): головний цикл рендерингу й очікування (`App.Run()`), управління моніторами (`Monitors()`), ліміт FPS (`Fps`, режим економії `Battery && Eco`, режим гри `Game`), динамічна якість сцени через GPU timer query (`Quality()`), читання яскравості фону (`ReadLum()`), рендеринг оверлейних вікон (`FrameOver()`), відкладене збереження конфігурації (`saveAt`).
- **`Platform.cs`** (`Platform`, `View`, `Ev`): абстрактний інтерфейс ОС (`Start`, `Monitors`, `Open`, `OpenOver`, `Shape`, `Thumbs`, `Tasks`, `WinKey`, `Keys`, `TakeOver`, `GiveBack`, `ScreenPixel`).
- **`Config.cs`** (`Config`, `Place`, `Prof`, `Pin`): схема `core.json` (`Ver = 4`), міграція `ver < 3` / `ver < 4` (кроки сітки `Desk.K = 4`), одноразовий імпорт зі `state.json` та `dock.json` при `ver < 2` (`Import()`, `Dock()`), атомарний запис (`core.json.tmp` → `.bak` → `File.Move`).

### 3.2. Графічний конвеєр, сцени, медіа та UI-примітиви
- **`GL.cs`** (`GL`, `Target`): завантаження OpenGL 3.3 Core функцій (`wglGetProcAddress` / `glXGetProcAddressARB` / `eglGetProcAddress`), обгортка FBO/текстур (`Target`, включно з `RGBA16F` для HDR).
- **`Scene.cs`** (`Scenes`, `Post`, `Music`, `Tune`):
  - читає embedded `app/gl2.js` (`HEAD`, `GRADE`, `GRADE_MAIN`, `SH.*`) та `native/scenes/*.glsl` (`21` сцена + `common.glsl`; директива `#base` для варіантів на кшталт `blaze.glsl`);
  - виконує HDR bloom + tone mapping (`Post.Bloom`, `Post.Resolve`) і dual-filter розмиття для скла (`Post.Blur`);
  - передає аудіо-спектр у `Music.Bars`.
- **`Canvas.cs`** (`Canvas`, `Col`, `Inst`): батчевий 2D-рендерер на базі instanced OpenGL draw calls (прямокутники, градієнти, рамки, тіні, кільця, стрілки, скло з backdrop blur/glow, літери, SVG-іконки, зображення, табулярні цифри `TextT`).
- **`Font.cs`** (`Atlas`, `FontFile`, `Raster`, `SvgPath`): власний TrueType-парсер через `MemoryMappedFile`, растеризатор кривих без сторонніх бібліотек, атлас гліфів та SVG-шляхів іконок.
- **`Picture.cs`** (`Picture`, `Film`, `FfFilm`) та **`Decoder.cs`** (`Decoder`, `MfFilm`, `Com`): декодування картинок (WIC на Windows, `libgdk_pixbuf-2.0` на Linux) і відеошпалер NV12 → RGB шейдером (Media Foundation + DXGI Device Manager на Windows; `ffprobe`/`ffmpeg` pipe на Linux).
- **`Ui.cs`** (`Ui`, `Zone`, `Ico`): іммедіатний hit-test/hover/drag трекер зон UI та бібліотека SVG-іконок (`Ico`).

### 3.3. Робочий стіл, віджети, панелі та дані
- **`Desk.cs`** (`Desk`): сітка блоків (`K = 4` чверті блоку), розміщення без перекриттів (`Free`, `Near`, `Arrange`, `Push` при зміні розміру), drag & drop, undo-пігулка видалення (`Toast` на 6 с), картки розгортання (`PeekDraw`), контекстне меню віджета (`Menu`), смарт-стопки (`Stack`, `Smart`, `StackAdd`, `StackOut`, `StackWheel`), адаптивна яскравість тексту без картки (`Bright`).
- **`Look.cs`** (`Look`): 4 стилі карток (`Yamato`, `iOS`, `Pixel`, `Nothing`) та dot-matrix рендер цифр (`Look.Dots`).
- **`Widgets.cs`** (`Widget`, `Draw`, `Clock`, `Face`, `Cal`, `Now`, `Pc`, `Bat`, `Timer`, `Tasks`, `Note`): 9 віджетів + 10 дизайнів великого годинника (`Clock.LookUa`), базові хелпери порожніх станів `Draw.Empty` і кнопок.
- **`Widgets2.cs`** (`Rems`, `Rem`, `Prog`, `Calc`): віджети нагадувань (`rem`), прогресу (`prog`), калькулятора (`calc` з власним парсером виразів `Calc.Eval`).
- **`Weather.cs`** (`Wx`, `Weather`): геолокація по IP (`ipwho.is` → `ipapi.co`), прогноз через `api.open-meteo.com`, віджет `wx` (1×1, 2×1, 2×2 + `Peek`).
- **`Activity.cs`** (`Usage`, `Act`): запис часу в активному вікні 10-хвилинними UTC-слотами у `activity.txt` (сумісний формат із `YamatoHost.cs`), віджет `act` (1×1, 2×1, 2×2 + `Peek`).
- **`Viz.cs`** (`Viz`): екранний аудіо-спектр поверх шпалер (4 стилі: смужки, круглі, LED, хвиля).
- **`Profiles.cs`** (`Profiles`): 4 шаблони (`Робота`, `Ігри`, `Музика`, `Спокій`), власні профілі, автоматичне перемикання за грою (fullscreen) або exe активного вікна, затримка повернення 12 с / активації гри 3 с.
- **`Panel.cs`** (`Panel`): окреме вікно налаштувань (940×640 логічних px) з 11 сторінками (`wall`, `wid`, `clock`, `look`, `prof`, `dock`, `viz`, `sys`, `tasks`, `rem`, `note`).
- **`Shell.cs`** (`Shell`): Dock та Top Bar (окремі оверлейні вікна `WinOver`), спливаючі меню (прев'ю вікон, звук/мікшер, Wi-Fi, календар, центр керування, папки, інструменти Windows, живлення), лаунчер програм та глобальний пошук (`Alt+Space` / `Win`: програми, калькулятор, профілі, налаштування, шпалери, віджети, дії, файли).
- **`TaskSys.cs`** (`TaskSys`, `TWin`, `TGroup`, `TApp`, `TOut`, `TLang`, `TMix`, `TNet`), **`AppUse.cs`** (`AppUse`), **`Files.cs`** (`Files`): абстракція таскбара/програм/звуку, частотно-часове сортування запусків (`apps-use.txt`), індексація файлів у пам'яті з користувацьких папок.
- **`Data.cs`** (`Data`, `Sys`, `Spectrum`, `Dev`): фоновий потік `data` (опитує лише потрібні для активних віджетів джерела), FFT-аналізатор спектру (`Spectrum`), домінантні кольори обкладинки (`Data.Tones`), логіка таймера.

### 3.4. Платформні реалізації Windows та Linux
- **Windows:**
  - `Win.cs`: вікна у `Progman` / `WorkerW` (особлива логіка `W32.Build >= 26100` для Win 11 24H2+), WGL OpenGL 3.3 контекст, пошук перекритих моніторів (`Check()`).
  - `WinPresent.cs` (`Dx`): міст `WGL_NV_DX_interop` → `ID3D11Texture2D` → `IDXGISwapChain1` (flip model) + `DirectComposition` (прозорість для Dock/Bar).
  - `WinInput.cs`: низькорівневі хуки `WH_MOUSE_LL` (14) та `WH_KEYBOARD_LL` (13), невидиме курсорне вікно `pad`, фоновий потік `icons` (читання меж іконок `SysListView32` через `VirtualAllocEx` / `ReadProcessMemory`), трей, діалоги файлів/папок, автозапуск у реєстрі.
  - `WinOver.cs`: прозорі topmost no-activate вікна, `SHAppBarMessage`, `SetWindowRgn` (пропускання кліків поза елементами), `DwmRegisterThumbnail`, детектор fullscreen `Fulls()`.
  - `WinSys.cs`: CPU/RAM/Disk, PDH + `D3DKMTQueryAdapterInfo` для GPU/температур, WinRT SMTC через vtable, `cfgmgr32` для Bluetooth-батарей, WASAPI loopback для спектру, `GetLastInputInfo` + `CallNtPowerInformation` для активності.
  - `WinTasks.cs`: STA-потік `tasks`, вікна, UWP/Store AUMID, парсинг ярликів `.lnk` / `.url`, іконки (`SHGetImageList` / `ExtractIconEx`), WASAPI CoreAudio + мікшер + недокументований COM `IPolicyConfig`, `netsh wlan` для Wi-Fi, приховування taskbar/icons та аварійний `--guard <pid>`.
  - `WinHand.cs`: передача столу від/до `YamatoDesktop.exe`.
- **Linux:**
  - `Unix.cs` (`Lx`, `Unix`): спільні утиліти (`fc-match`, `xdg-open`, `zenity`/`kdialog`, UPower/sysfs батарея, Unix domain socket для single-instance).
  - `X11.cs` (`X11`): GLX + XRandR + `_NET_WM_WINDOW_TYPE_DESKTOP` + XInput/Xlib.
  - `Wayland.cs` (`Wayland`): ручний опис інтерфейсу `zwlr_layer_shell_v1` поверх `libwayland-client`, EGL, `libxkbcommon`.
  - `LinuxSys.cs` (`LinuxSys`): `/proc/stat`, `/proc/meminfo`, `hwmon` / `nvidia-smi`, `playerctl` / `busctl`, `upower -d`, `parec`, `xprop` / `xprintidle`.
- **Тестовий модуль:** `Test.cs` (`--text`, `--shot`, `--desk`, `--sys`, `FakeTasks`).

---

## 4. Конфлікти документації та застарілі артефакти

1. **Кореневі `README.md`, `README.uk.md`, `README.txt`:** описують **Release 1.4** (веб-версія, .NET Framework 4, WebView2, 216 сцен, `Ctrl+Alt+E/A`, ШІ-асистент, Wallpaper Engine import, YouTube-шпалери, Widget Workshop, інсталятор ~3 MB). Це **повністю суперечить** реальному курсу 2.0 (native-first `YamatoCore.exe` без браузера).
2. **`extras/VERSIONING.md` та `extras/INSTALLER-README.md`:** описують схему релізів 1.3/1.4 (`YamatoHost.cs` + `Build.bat` + `app/` у ZIP-архіві для самокомпіляції на ПК користувача) та посилаються на `1.4`.
3. **`PLAN-2.0.md` та `CLAUDE.md`:**
   - Фіксують історичні кроки розробки 04–06.12.2026 і містять формулювання на кшталт «Нативне ядро v3», тоді як у `YamatoCore.csproj` і `RELEASE-2.0.md` це версія **2.0** (`2.0.0`), а `native/app.manifest` досі містить `3.0.0.0`.
   - `CLAUDE.md` (рядки 1–80) детально описує веб-версію (`app/panel.js`, `app/island.html`, `app/dock3.js`, `app/wiz2.js`), а лише в кінці (рядки 81–133) переходить до `native/`. Новий розробник або AI легко сплутає вимоги веб-версії та нативного ядра.
   - `PLAN-2.0.md:45` вказує на рішення користувача від 2026-12-05 перейти **повністю** на нативне ядро без браузера, тоді як `YamatoHost.cs` і `app/update.js` у поточному робочому дереві мають незакомічену правку версії на `Release 2.0`.
4. **`native/README.md`:** найбільш актуальний для нативного ядра, але вказує розмір exe `≈13 МБ` (фактично `15.35 МБ` / ~14.6 MiB після додавання нових функцій) і називає тільки 15 сцен у `native/scenes/` (фактично вже **21 сцена** + `common.glsl`).
5. **`linux/README-LINUX.md`:** описує лише Python + Qt6 WebEngine версію (`linux/yd_*.py`), не згадуючи нативний `YamatoCore` (`X11.cs` / `Wayland.cs` / `native/build.sh`).
6. **Змішані залишки в репозиторії:**
   - `YamatoDesktop.exe` (377 KB) і `extras/YamatoDesktop-Release-1.4-Setup.exe` (2.8 MB) закомічені/лежать у репозиторії.
   - `extras/old-panel/` містить старі JS/CSS файли веб-панелі (`bar2.*`, `dock2.*`), які вже замінені навіть у веб-версії.

---

## 5. Найважливіші архітектурні ризики та системні проблеми

### 5.1. Життєвий цикл, інсталяція, оновлення та відновлення Windows Shell (P0)
1. **Роздвоєна збірка та неробочий для 2.0 інсталятор:** випадковий запуск `Build.bat` збирає і запускає застарілий `YamatoDesktop.exe`, а `extras/Build-Installer.iss` вимагає Edge/Chrome і пакує веб-версію.
2. **Ризик зависання прихованої панелі завдань / іконок:** `WinTasks.Hide()` (`native/src/WinTasks.cs:539-575`) ховає `Shell_TrayWnd`, `Shell_SecondaryTrayWnd` та `SysListView32` і покладається на дочірній `--guard <pid>` (перевіряє через 4 с після виходу PID, чи існує вікно `YamatoCoreWnd`). При `Crash`, оновленні або примусовому знятті разом із деревом процесів панель задач або `AppBar`-області (`SHAppBarMessage`) можуть лишитися у зламаному стані.
3. **Глобальні хуки клавіатури та миші (`WinInput.cs`):**
   - `WinInput.Key()` перехоплює клавішу `Win` (відправляє фіктивний `keybd_event(0xE8, ...)`) та `Alt+Space` безумовно, щойно активний `Dock` або `Bar` (`winKeyV != null`). У Blueprint §4.4 explicitly вимагається, щоб клавіша Windows за замовчуванням зберігала стандартну поведінку Windows Start, а перехоплення було явним opt-in.
   - `WinInput.Scan()` кожні 1,5 с відкриває процес `explorer.exe` (`OpenProcess(0x438)` + `VirtualAllocEx` + `WriteProcessMemory` + `ReadProcessMemory` на `SysListView32`). На Windows з посиленим EDR / антивірусом це може викликати хибні спрацьовування або помилки доступу.

### 5.2. Надійність COM/WinRT, Native Trimming і конфігурації (P0–P1)
4. **Трімінг (`PublishTrimmed=true`, `TrimMode=full`) та попередження `IL2026`:** у `Config.cs` (`DirsJson()` рядок 110, `Save()` рядки 184, 189) використання `JsonValue.Create` / `JsonArray.Add<T>` породжує попередження `IL2026`. Попри те що зараз аргументи є `string`, відсутність Source-Generated `JsonSerializerContext` створює ризик падіння при розширенні конфігу.
5. **Тиха втрата значень у `Config.Load()`:** слайдери у `Panel.VizPage()` (`native/src/Panel.cs:370-372`) дозволяють діапазони `VizCount` `16..160`, `VizGain` `30..250`, `VizAlpha` `20..100`, а `Config.Load()` (`native/src/Config.cs:63`) обрізає їх вужчими межами (`24..120`, `50..200`, `30..100`). Після перезапуску крайні налаштування користувача мовчки скидаються.
6. **Міграція зі `state.json` неповна:** `Config.Import()` (`native/src/Config.cs:136-167`) імпортує лише 14 сцен (`aurora`..`waves`, пропускаючи інші/нові), бере `Style` 0..3 (змішуючи 0 і 4), але не переносить профілі (`state.presets`), не переносить власну бібліотеку медіа та налаштування годинника `state.clk`.
7. **Хардкод vtable-індексів COM/WinRT:** `WinSys.cs` (SMTC + WASAPI), `WinTasks.cs` (`IShellItem`, `IPropertyStore`, `IPolicyConfig`), `WinPresent.cs` (`IDXGIFactory2`, `ID3D11Device`, `IDCompositionDevice`), `Decoder.cs` (WIC, Media Foundation) викликають методи за сирими числовими індексами vtable. Будь-яка невідповідність інтерфейсу або зміна в ОС призводить до access violation без зрозумілого винятку.
8. **Власні шпалери та мережа:**
   - `Weather.cs` (`Wx.Locate()`) автоматично звертається до `ipwho.is` / `ipapi.co` та `open-meteo.com`, щойно віджет `wx` є на столі й координати не задані — у нативному ядрі ще немає екрану згоди / прозорого пояснення мережевих запитів (як було у `app/consent.js`).
   - `Config.Own` зберігає лише один шлях до файлу і `Fit` (немає бібліотеки, зуму, точки фокусу, швидкості відео, режиму `once` чи денного/нічного перемикання сцен, які були у веб-версії).

### 5.3. Тестовість, логування та Linux-платформа (P1)
9. **`--sys` падає при відсутності foreground-вікна:** під час нашого запуску `YamatoCore.exe --sys` повернув код `1` (`FAIL: no program in front`), оскільки `WinSys.Front()` повернув `null` (`GetForegroundWindow() == 0` або захищене/системне вікно).
10. **Змішування логів тестів і продакшену:** `Test.Desktop()` (`--desk`) викликає `app.Start(true)`, що відкриває та дописує в робочий `%LOCALAPPDATA%\YamatoDesktop\core.log`, а також консольний вивід `WinExe` потребує явного перенаправлення (без консолі stdout не видно в cmd/PowerShell) і дає кодування OEM/mojibake для кирилиці при перехопленні `Console.Error`.
11. **Монолітність `Shell.cs` (920 рядків) та `Panel.cs` (438 рядків):** вся верстка й бізнес-логіка інтерфейсу написані імперативними координатами без централізованої дизайн-системи (токени кольорів, типографіки й відступів розкидані по `Look.cs`, `Panel.cs`, `Shell.cs`, `Widgets.cs`).
12. **Linux-підтримка не перевірена у виконанні:** `X11.cs`, `Wayland.cs` (ручний `wl_proxy_marshal_array_flags` + опис `zwlr_layer_shell_v1`) та `LinuxSys.cs` **жодного разу не запускалися** на реальному Linux-дистрибутиві (лише компіляція `linux-x64` і парсер `--text`). Док, верхня панель, пошук, трей і відстеження активного вікна на Wayland у нативному ядрі відсутні.
13. **Вартість пам'яті та GPU на мультимоніторі:** на відміну від `--desk` (223 МБ private на 1 віртуальному View), реальний запис у `core.log` від 2026-12-06 (2 монітори `DISPLAY9` + `DISPLAY1`, 84.6 с) показує **370–387 МБ private / 165–178 МБ working set**, а `WinSys.Load()` і `WinInput.Scan()` постійно опитують PDH/`D3DKMT` і `explorer.exe`.
