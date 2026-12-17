# Yamato Desktop 2.2

**2.2 · локальна збірка.** У системних налаштуваннях можна окремо вимкнути пошук файлів, облік активності та ранжування програм і видалити історію. Ранжування початково вимкнено. За згодою зберігаються хеші шляхів, кількість і час запусків за останні 30 днів. Активність віджета містить імена програм за добу. Індекс файлів існує лише в пам’яті.

<div align="center">

**Нативний інтерактивний робочий стіл для Windows 10 / 11: живі GPU-шпалери, скляні віджети та Command Center під іконками робочого столу — без браузера й WebView2.**

[![Version](https://img.shields.io/badge/version-2.2.0-22D3EE.svg?style=for-the-badge)](docs/RELEASE-2.2.md)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D6.svg?style=for-the-badge&logo=windows)](docs/RELEASE-2.2.md)
[![Runtime](https://img.shields.io/badge/.NET%2010-OpenGL%203.3%20%2B%20DXGI-8B5CF6.svg?style=for-the-badge)](YamatoCore.csproj)
[![License](https://img.shields.io/badge/license-GPL--3.0-2ea44f.svg?style=for-the-badge)](LICENSE)

[**Нотатки до релізу (2.2)**](docs/RELEASE-2.2.md) • [Структура папок](#структура-папок) • [Можливості](#можливості) • [Швидкодія](#швидкодія) • [Збірка з вихідного коду](#збірка-з-вихідного-коду) • [English](README.md)

</div>

---

## Що таке Yamato Desktop 2.2

**Yamato Desktop** — це нативна програма для Windows 10 / 11, яка працює безпосередньо на `OpenGL 3.3` + `DXGI / DirectComposition` за вашими стандартними іконками столу (`Progman` / `WorkerW`) та надає незалежний **Command Center** (`Quick Panel` і `Command Palette`).

Версія **2.1** приносить композицію **Yamato Horizon** (великий годинник-якір унизу ліворуч, структурна колонка віджетів праворуч угорі), оновлені Quick Panel і Command Palette та реальні прев’ю власних фото й відео в налаштуваннях.

На відміну від Yamato 1.x (`.NET Framework` + WebView2/Edge), нативне ядро збирається у єдиний самодостатній файл **`YamatoCore.exe`** (~12 МБ) і **не потребує Edge, Chrome, WebView2 чи окремого .NET на ПК користувача**.

---

## Структура папок

```text
YamatoDesktop/
├── src/                  Нативне ядро .NET 10, згруповане за призначенням:
│   ├── Core/             Запуск, конфіг v8, профілі, діагностика, автотести
│   ├── Engine/           OpenGL 3.3, Canvas, Font, відеодекодер, GPU-сцени (Scene.cs)
│   ├── Desktop/          Сітка столу, Edit Mode, смарт-стопки, дизайн-система Yamato Graphite
│   ├── Widgets/          Усі 14 віджетів (включно з детальним моніторингом ПК та погодою)
│   ├── Panels/           1-хв Onboarding, Налаштування, Quick Panel і Command Palette
│   ├── System/           Фонова телеметрія, пошук файлів, статистика програм, контракти ОС
│   ├── Platform.Windows/ Win32 / DXGI / DirectComposition / IUIAutomation / PDH / SMTC
│   └── Platform.Linux/   Unix, X11/GLX, Wayland/EGL, парсери /proc / MPRIS / UPower
├── wallpapers/           21 вбудована GPU-сцена .glsl + спільні шейдерні модулі
├── installer/            Скрипт інсталятора Inno Setup 6, іконки та Linux-скрипти збірки
├── docs/                 Статус, бенчмарки, тест-план, нотатки релізу і docs/specs/
├── YamatoCore.exe        Готовий запускний файл (збирається Build.bat)
├── YamatoDesktop-2.2-Setup.exe  Інсталятор Windows (збирається Build.bat)
├── YamatoCore.csproj     Єдиний нативний проєкт .NET 10
└── Build.bat             Єдина команда збірки, тестів і створення інсталятора
```

---

## Можливості

### Живий робочий стіл і папка шпалер
- **21 вбудована GPU-сцена GLSL** у [wallpapers/](wallpapers/) (`glass`, `aurora`, `silk`, `waves`, `ocean`, `dunes`, `nebula`, `blackhole`, `blaze`, `liquid`, `rain`, `bokeh`, `synth`, `lava`, `dots`, `mesh`, `eq`, `ridges`, `clouds`, `warp`, `crystal`).
- **Проста папка шпалер (`%LOCALAPPDATA%\YamatoDesktop\wallpapers\` або portable `wallpapers\` поруч із `YamatoCore.exe`):** покладіть `.png`, `.jpg`, `.webp`, `.bmp`, `.mp4`, `.mkv`, `.webm`, `.mov` або свій `.glsl`-шейдер у цю папку — і вони з’являться в *Налаштування → Шпалери* (кнопка **Оновити** або **Обрати…** з режимами `Заповнити`/`Вмістити`/`Розтягнути`).
- **Аудіо-спектр (`Viz`) і реакція шпалер на музику** через WASAPI loopback (слухає виключно звук динаміків/навушників, ніколи мікрофон).

### Віджети, детальний моніторинг ПК і `Yamato Graphite`
- Основний стиль **Yamato Graphite** (`#0D1118` / `#10151F`, `#22D3EE` / `#8B5CF6` акценти, **`Lite Glass`** без GPU-розмиття для ноутбуків і вбудованої графіки, **`Reduced Motion`**), моноширинний шрифт для телеметрії й клавіш (`Cascadia Mono` / `Consolas`). Стилі iOS / Pixel / Nothing з веб-версії у 2.1 прибрано (конфіг v6, перед міграцією зберігається `core.backup-v5.json`).
- **Композиція Yamato Horizon**: годинник-якір унизу ліворуч без рамки, решта віджетів — у структурній колонці; віджети пересуваються лише в режимі редагування.
- **14 віджетів**: зрозуміле керування через картки з кнопкою `⚙` і бейджем розміру, **Режим редагування (`F2` / `Ctrl+Alt+E`)** із кнопками `⚙` / `✕` та живим індикатором розміру, **Чистий стіл**, смарт-стопки та Undo-сповіщення.
- **Професійний моніторинг ПК (`Pc`, без прав адміністратора)**: 5 адаптивних розмірів (`1×1`..`4×2`) + панель деталей `520×480 dp` на базі нативних Windows API (`NtQuerySystemInformation`, `CallNtPowerInformation`, `GetPerformanceInfo`, DXGI VRAM, PDH GPU 3D/Video/Copy і `PhysicalDisk`, `NetworkInterface`, `DriveInfo`) — навантаження по кожному ядру CPU та частота MHz, 60-точкові графіки, VRAM, читання/запис диска MB/с та логічні диски, мережа ↓/↑ MB/с і **Топ-5 процесів за CPU / RAM**.

### Незалежний Command Center
- **Command Palette (`Ctrl+Alt+Y`, `620×480 dp`)**: вкладки *Усе / Команди / Програми / Файли*, миттєвий пошук програм (з урахуванням частоти використання), локальних файлів, налаштувань і швидких команд, калькулятор із префіксом `=` (`+`, `-`, `*`, `/`, `%`, `^`), швидка задача з префіксом `+`, вставка `Ctrl+V` та перевірка конфліктів хоткея. Задачі, нагадування й нотатка відкриваються саме звідси.
- **Quick Panel** (`400×590 dp`, клік по іконці в треї або власний хоткей): живий заголовок, ряд із 5 профілів, швидкі дії столу, стан ПК, якість скла, міні-картка медіа SMTC, гучність і перемикач аудіовиходу (`T.Outs`).
- **Контекстні профілі**: автоперемикання для повноекранних ігор або конкретних `.exe` із затримкою 3 с / 12 с, кнопка `AutoHold`, дублювання профілів і журнал перемикань.

### Налаштування, 1-хвилинний Onboarding і надійність
- **Вікно налаштувань (`940×640 dp`)**: сторінка «Головна» з 4 швидкими пресетами (*Баланс*, *Продуктивність*, *Мінімал*, *Ігри + Моніторинг*), пошук із автоскролом та підсвіткою, перемикач **`Простий / Експерт`**, реальні мініатюри всіх сцен і власних фото/відео в розділі «Шпалери».
- **2-кроковий Onboarding за 1 хвилину**: Крок 1 — миттєвий перемикач `UA | EN` у заголовку + 4 візуальні пресети в 1 клік; Крок 2 — 4 живі прев’ю шпалер + своє фото/відео або папка `wallpapers/`, 8 швидких міст + пошук погоди (`IpGeoConsent = false`), перемикачі автозапуску та `Lite Glass`.
- **Надійність**: `Safe Mode` (`--safe` та автозапуск після ≥ 2 аварійних стартів через `boot.lock`), очищення `--guard`, автоматична пауза при сні чи `Win+L`, відновлення після скидання драйвера GPU (`Dx.DeviceLost`), експорт **діагностики без приватних даних**.

---

## Приватність і безпека Windows Shell

У Yamato стандартна поведінка Windows лишається незмінною:
- **Стандартна панель завдань (Windows Taskbar)** та іконки столу лишаються видимими (Dock і Top Bar видалено).
- **Клавіша `Win`** відкриває стандартне меню «Пуск» (`WinKeyOptIn = false`).
- **`Alt+Space`** не перехоплюється за замовчуванням (`AltSpaceOptIn = false`; стандартна комбінація для Command Palette — `Ctrl+Alt+Y`).
- **IP-геолокація вимкнена за замовчуванням** (`IpGeoConsent = false`) — для погоди використовується ручний вибір міста.
- **Повноекранний бар’єр (`FullInFront()`)**: у повноекранних іграх і відео жодні хоткеї Yamato не спрацьовують, а фонові монітори обмежуються до `30 FPS`.
- **Чисті звіти без приватних даних**: експорт діагностики та краш-репорти маскують локальні шляхи/імена користувача і виключають нотатки, задачі, нагадування, місто, власні файли та закріплені програми.

За запитом користувача перевірка оновлень і завантаження звертаються до GitHub Releases. Інші зовнішні запити виконуються при пошуку/оновленні погоди (`geocoding-api.open-meteo.com`, `api.open-meteo.com`) або при явному ввімкненні IP-локації (`ipwho.is`, резервно `ipapi.co`). Діагностика `--sys` не визначає місце за IP взагалі, а до мережі звертається лише з прапорцем `--net` (прогноз для фіксованого міста).

---

## Швидкодія

Результати автоматичного профілювання (`YamatoCore.exe --bench`, детальний звіт — у [docs/PERFORMANCE_REPORT_2.0.md](docs/PERFORMANCE_REPORT_2.0.md)). Таблицю виміряно на 2.0; для 2.1 на RTX 3050 середній час кадру 1080p — **1,15 ms** (`Full`) / **0,99 ms** (`Lite`), повторний вимір на Iris Xe ще не проводився.

| Сценарій | Iris Xe (`Full` / `Lite`) | RTX 3050 Laptop (`Full` / `Lite`) |
|---|---:|---:|
| Чистий стіл (1080p, годинник) | 15.10 / 14.32 ms | **0,97 / 0,77 ms** |
| Типовий стіл (1080p, 5 віджетів) | 13.80 / 4.94 ms | **1,06 / 0,87 ms** |
| Control Center (QuickPanel + стіл) | 11.04 / 5.43 ms | **1,34 / 1,34 ms** |
| Два монітори (1080p@60 + 1080p@144) | 17.47 / 9.02 ms | **1,53 / 1,34 ms** |
| 4K HiDPI (3840×2160 @ 200% DPI) | 18.68 / 8.70 ms | **1,48 / 1,26 ms** |
| Прогін 400 кадрів (`f200→f400`, `glErr 0`) | `-3 / -3` МБ (h0) | **`-11 / -1` МБ (`h0`)** |

Коли монітор перекритий вікном або ОС переходить у Сон / `Win+L`, рендер і опитування датчиків автоматично зупиняються (`0 FPS`).

---

## Збірка з вихідного коду

**Вимоги (Windows x64):** [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (та опційно [Inno Setup 6](https://jrsoftware.org/isinfo.php) для інсталятора).

```cmd
:: Збірка YamatoCore.exe + YamatoDesktop-2.2-Setup.exe прямо в корінь + автотести:
Build.bat

:: Швидка збірка лише YamatoCore.exe без тестів і інсталятора:
Build.bat --skip-tests --no-setup
```

Готові файли з’являються прямо в корені (`YamatoDesktop\`):
- `YamatoCore.exe` (один self-contained exe під Windows x64)
- `YamatoDesktop-2.2-Setup.exe` (якщо встановлено Inno Setup 6)
- `docs\SHA256SUMS.txt` (SHA-256 суми у форматі `sha256sum -c`)

Версія задається в одному місці — `<Version>` у [YamatoCore.csproj](YamatoCore.csproj) (плюс `assemblyIdentity` в `app.manifest`); інсталятор і `build-linux.sh` беруть її звідти.

Діагностичні прапорці запуску: `--safe`, `--sys [--net]`, `--shot <dir>`, `--bench <dir> [--lite]`, `--update-check` (один запит до GitHub Releases).
Набори самотестів (`--text`, `--test-config`, `--test-desk`, `--test-shell`, `--test-panel`, `--test-rel`) і `--desk <dir> [--lite]` є лише в **тестовій збірці**, яку `Build.bat` робить у `%TEMP%\YamatoDesktop\publish-tests` (`-p:YamatoTests=true`); у `YamatoCore.exe` для користувачів їх немає.
CI: [.github/workflows/ci.yml](.github/workflows/ci.yml) запускає ті самі перевірки на Windows і на Ubuntu (Xvfb + Mesa). Кроки релізу: [docs/RELEASE_CHECKLIST.md](docs/RELEASE_CHECKLIST.md).

---

## Статус Linux (Stage 9 — крос-компільовано й перевірено на L1; живий L4 очікує Linux-сесію)

- **Посилено код Linux-бекенду:** `X11.cs` (`MonitorSig`, `FullFront()`, `Xft.dpi`/`GDK_SCALE`, `Dispose`), `Wayland.cs` (`MonitorSig`, очищення EGL/xkb), `Unix.cs` (`Tab`/`PgUp`/`PgDn`, IPC `--edit`/`--clean`/`--next`/`--quit`, екранований XDG autostart), `LinuxSys.cs` та чесне відображення обмежень Linux в `Onboarding` і `Налаштування → Керування`.
- **Пакування і скрипти:** `installer/build-linux.sh` (`out/` + `SHA256SUMS` + AppImage), `installer/install-linux.sh` і `installer/uninstall-linux.sh` (встановлення у `~/.local/bin` без root та збереженням конфігу при видаленні).
- **Перевірено офлайн (без WSL/Docker на поточному Windows-хості):** self-contained single-file збірка під `linux-x64` проходить із `0` помилок (`17 619 246` Б ELF), модульний тест `--text` проходить **17/17 OK** (у складі **84/84** перевірок L1). **Живий запуск на реальних X11/Wayland сесіях (L4) ще потребує реальної Linux-машини або VM.**

Детальну матрицю композиторів, залежності й покрокові команди тестування на Linux див. у [docs/LINUX_COMPATIBILITY_2.0.md](docs/LINUX_COMPATIBILITY_2.0.md).

---

## Документація та ліцензія

- [docs/RELEASE-2.1.md](docs/RELEASE-2.1.md) — нотатки релізу 2.1
- [docs/RELEASE-2.0.md](docs/RELEASE-2.0.md) — нотатки релізу 2.0 RC1, перевірені тести L0–L5
- [docs/FEATURE_STATUS_2.0.md](docs/FEATURE_STATUS_2.0.md) — фактична матриця функцій
- [docs/PERFORMANCE_REPORT_2.0.md](docs/PERFORMANCE_REPORT_2.0.md) — повна таблиця бенчмарків (Iris Xe і RTX 3050)
- [docs/LINUX_COMPATIBILITY_2.0.md](docs/LINUX_COMPATIBILITY_2.0.md) — матриця сумісності Linux, залежності та інструкція перевірки
- [docs/TEST_PLAN_2.0.md](docs/TEST_PLAN_2.0.md) — автотести й чеклист перевірки
- [docs/KNOWN_ISSUES_2.0.md](docs/KNOWN_ISSUES_2.0.md) — чесний список обмежень
- [docs/specs/](docs/specs/) — архітектурні та дизайн-специфікації етапів 0–2
- Старі веб-файли 1.x (`app/`, `YamatoHost.cs`, `YamatoDesktop.exe`) та окремі скриптові обгортки **повністю видалено** — репозиторій містить лише чисте нативне ядро. Під час встановлення поверх 1.4/1.5 налаштування мігруються автоматично (`state.json` → `core.json` у `%LOCALAPPDATA%\YamatoDesktop`).

Ліцензія: [GNU GPL v3.0](LICENSE). Автор: **YamatoDied**.
