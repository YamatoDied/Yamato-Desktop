# Yamato Desktop 2.0

<div align="center">

**Нативний інтерактивний робочий стіл для Windows 10 / 11: живі GPU-шпалери, скляні віджети та Command Center під іконками робочого столу — без браузера й WebView2.**

[![Version](https://img.shields.io/badge/version-2.0.0--rc1-22D3EE.svg?style=for-the-badge)](RELEASE-2.0.md)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D6.svg?style=for-the-badge&logo=windows)](RELEASE-2.0.md)
[![Runtime](https://img.shields.io/badge/.NET%2010-OpenGL%203.3%20%2B%20DXGI-8B5CF6.svg?style=for-the-badge)](native/YamatoCore.csproj)
[![License](https://img.shields.io/badge/license-GPL--3.0-2ea44f.svg?style=for-the-badge)](LICENSE)

[**Нотатки до релізу (2.0 RC1)**](RELEASE-2.0.md) • [Можливості](#-можливості) • [Швидкодія](#-швидкодія) • [Збірка з вихідного коду](#-збірка-з-вихідного-коду) • [Приватність і безпека Shell](#-приватність-і-безпека-windows-shell) • [English](README.md)

</div>

---

## Що таке Yamato Desktop 2.0

**Yamato Desktop 2.0** — це нативна програма для Windows 10 / 11, яка працює безпосередньо на `OpenGL 3.3` + `DXGI / DirectComposition` за вашими стандартними іконками столу (`Progman` / `WorkerW`) та надає незалежний **Command Center** (`Quick Panel` і `Command Palette`).

На відміну від Yamato 1.x (`.NET Framework` + WebView2/Edge), версія 2.0 збирається у єдиний самодостатній файл **`YamatoCore.exe`** (~15 МБ) і **не потребує Edge, Chrome, WebView2 чи окремого .NET на ПК користувача**.

---

## Можливості

### Живий робочий стіл і шпалери
- **21 вбудована GPU-сцена GLSL** у ресурсах `YamatoCore.exe` (`glass`, `aurora`, `silk`, `waves`, `ocean`, `dunes`, `nebula`, `blackhole`, `blaze`, `liquid`, `rain`, `bokeh`, `synth`, `lava`, `dots`, `mesh`, `eq`, `ridges`, `clouds`, `warp`, `crystal`).
- **Власне фото або відео** (`Заповнити`, `Вмістити`, `Розтягнути` через Windows Media Foundation / WIC), налаштування швидкості, яскравості, насиченості, затемнення та незалежні шпалери на кількох моніторах.
- **Аудіо-спектр (`Viz`) і реакція шпалер на музику** через WASAPI loopback (слухає виключно звук динаміків/навушників, ніколи мікрофон).

### Віджети та дизайн-система (`Yamato Graphite`)
- Основний стиль **Yamato Graphite** (`#0D1118` / `#10151F`, ціанові й фіолетові акценти, **`Lite Glass`** без GPU-розмиття для ноутбуків і вбудованої графіки, **`Reduced Motion`**), а також пресети сумісності (`iOS`, `Pixel`, `Nothing`).
- **14 віджетів**: Великий годинник (10 дизайнів + час словами українською/англійською), Стрілковий годинник, Календар, Плеєр (Windows SMTC з обкладинкою та керуванням), Комп’ютер (CPU/GPU/RAM/Диск і температури), Батареї (ноутбук + Bluetooth через `cfgmgr32`), Погода (Open-Meteo), Таймер, Задачі, Нагадування, Нотатка, Калькулятор, Активність програм, Прогрес дня/року.
- **Смарт-стопки (Smart Stacks)** з 15-с cooldown проти частого стрибання, окремий **Режим редагування (`Ctrl+Alt+E`)**, режим **Чистий стіл** (тимчасово приховує віджети без втрати розкладки) та кнопка скасування дій (Undo).

### Незалежний Command Center
- **Command Palette (`Ctrl+Alt+Y`)**: миттєвий пошук програм (з урахуванням частоти використання), локальних файлів, налаштувань, швидких команд і вбудований калькулятор із перевіркою конфліктів хоткея.
- **Quick Panel** (клік по іконці в системному треї або власний хоткей): 2×2 контекстні профілі, швидкі дії столу, міні-картка медіа SMTC, гучність і перемикач аудіовиходу (`T.Outs`).
- **Контекстні профілі**: автоперемикання для повноекранних ігор або конкретних `.exe` із затримкою 3 с / 12 с, кнопка `AutoHold`, дублювання профілів і журнал перемикань.

### Налаштування, Onboarding і надійність
- **Вікно налаштувань (`940×640 dp`)**: сторінка «Головна» з 3 швидкими пресетами (*Баланс*, *Продуктивність*, *Чистий стіл*), пошук по всіх налаштуваннях, перемикач **`Простий / Експерт`**.
- **2-кроковий Onboarding**: без реєстрації та акаунтів — Крок 1 (мова UA/EN і гарантії системи), Крок 2 (пресет, `Lite Glass`, ручний вибір міста погоди).
- **Надійність**: `Safe Mode` (`--safe` та автозапуск після ≥ 2 аварійних стартів через `boot.lock`), відновлення `--guard`, автоматична пауза при сні чи `Win+L`, відновлення після скидання драйвера GPU (`Dx.DeviceLost`), експорт **діагностики без приватних даних**.

---

## Приватність і безпека Windows Shell

У Yamato 2.0 поведінка Windows за замовчуванням не змінюється:
- **Стандартна панель завдань (Windows Taskbar)** та іконки столу лишаються видимими (`Dock` і `Top Bar` вимкнені за замовчуванням).
- **Клавіша `Win`** завжди відкриває стандартне меню «Пуск» (`WinKeyOptIn = false`).
- **`Alt+Space`** не перехоплюється за замовчуванням (`AltSpaceOptIn = false`; стандартна комбінація для Command Palette — `Ctrl+Alt+Y`).
- **IP-геолокація вимкнена за замовчуванням** (`IpGeoConsent = false`) — для погоди використовується ручний вибір міста.
- **Повноекранний бар’єр (`FullInFront()`)**: у повноекранних іграх і відео жодні хоткеї Yamato не спрацьовують, а фонові монітори обмежуються до `30 FPS`.
- **Чисті звіти без приватних даних**: експорт діагностики та краш-репорти маскують локальні шляхи/імена користувача і виключають нотатки, задачі, нагадування, місто, власні файли та закріплені програми.

Зовнішні запити виконуються лише при пошуку/оновленні погоди (`geocoding-api.open-meteo.com`, `api.open-meteo.com`) або при явному ввімкненні IP-локації (`ipwho.is`).

---

## Швидкодія

Результати автоматичного профілювання (`YamatoCore.exe --bench`) на **Windows 11 · Intel(R) Iris(R) Xe Graphics @ 1080p** (детальний звіт — у [docs/PERFORMANCE_REPORT_2.0.md](docs/PERFORMANCE_REPORT_2.0.md)):

| Сценарій | Full Graphite (avg / p95) | Lite Glass (avg / p95) |
|---|---:|---:|
| Чистий стіл (1080p, годинник) | 15.10 / 18.98 ms | 14.32 / 17.27 ms |
| Типовий стіл (1080p, 5 віджетів) | 13.80 / 16.48 ms | **4.94 / 5.58 ms** |
| Control Center (QuickPanel + стіл) | 11.04 / 12.61 ms | **5.43 / 6.12 ms** |
| Два монітори (1080p@60 + 1080p@144) | 17.47 / 18.89 ms | **9.02 / 10.05 ms** |
| 4K HiDPI (3840×2160 @ 200% DPI) | 18.68 / 19.92 ms | **8.70 / 9.17 ms** |
| Прогін 400 кадрів (приріст f200→f400) | **-3 / -3 МБ (h0)** | **-3 / -4 МБ (h0)** |

Коли монітор перекритий вікном або ОС переходить у Сон / `Win+L`, рендер і опитування датчиків автоматично зупиняються (`0 FPS`).

---

## Збірка з вихідного коду

**Вимоги (Windows x64):** [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (та опційно [Inno Setup 6](https://jrsoftware.org/isinfo.php) для інсталятора).

```cmd
:: Канонічна staging-збірка + headless-тести (не чіпає запущений Yamato):
build-native.bat

:: Збірка YamatoCore.exe + staging-інсталятора YamatoDesktop-2.0-Setup.exe + SHA256SUMS.txt:
build-native.bat setup

:: Швидка збірка без запуску тестів:
native\build.bat --skip-tests
```

Артефакти збірки потрапляють у `native\out\staging\`:
- `win-x64\YamatoCore.exe` (один self-contained exe під Windows x64)
- `YamatoDesktop-2.0-Setup.exe` (при запуску з параметром `setup`)
- `SHA256SUMS.txt`

Діагностичні прапорці запуску: `--safe`, `--sys`, `--text`, `--test-config`, `--test-desk`, `--test-shell`, `--test-panel`, `--test-rel`, `--shot <dir>`, `--desk <dir> [--lite]`, `--bench <dir> [--lite]`.

---

## Статус Linux (Stage 9 — крос-компільовано й перевірено на L1; живий L4 очікує Linux-сесію)

- **Посилено код Linux-бекенду:** `X11.cs` (`MonitorSig`, `FullFront()`, `Xft.dpi`/`GDK_SCALE`, `Dispose`), `Wayland.cs` (`MonitorSig`, очищення EGL/xkb), `Unix.cs` (`Tab`/`PgUp`/`PgDn`, IPC `--edit`/`--clean`/`--next`/`--quit`, екранований XDG autostart), `LinuxSys.cs` та чесне відображення обмежень Linux в `Onboarding` і `Налаштування → Керування`.
- **Пакування і скрипти:** `native/build.sh` (staging + `SHA256SUMS` + AppImage), `native/install-linux.sh` і `native/uninstall-linux.sh` (встановлення у `~/.local/bin` без root та збереженням конфігу при видаленні).
- **Перевірено офлайн (без WSL/Docker на поточному Windows-хості):** self-contained single-file збірка під `linux-x64` проходить із `0` помилок (`17 619 246` Б ELF), модульний тест `--text` проходить **17/17 OK** (у складі **84/84** перевірок L1). **Живий запуск на реальних X11/Wayland сесіях (L4) ще потребує реальної Linux-машини або VM.**

Детальну матрицю композиторів, залежності й покрокові команди тестування на Linux див. у [docs/LINUX_COMPATIBILITY_2.0.md](docs/LINUX_COMPATIBILITY_2.0.md).

---

## Документація та ліцензія

- [RELEASE-2.0.md](RELEASE-2.0.md) — нотатки релізу 2.0 RC1, перевірені тести L1–L5 і SHA-256 хеші
- [docs/FEATURE_STATUS_2.0.md](docs/FEATURE_STATUS_2.0.md) — фактична матриця функцій
- [docs/LINUX_COMPATIBILITY_2.0.md](docs/LINUX_COMPATIBILITY_2.0.md) — матриця сумісності Linux, залежності та інструкція перевірки
- [docs/TEST_PLAN_2.0.md](docs/TEST_PLAN_2.0.md) — автотести й чеклист перевірки
- [docs/KNOWN_ISSUES_2.0.md](docs/KNOWN_ISSUES_2.0.md) — чесний список обмежень
- Файли старої веб-версії 1.x (`YamatoHost.cs`, `app/`, `Build.bat`) збережено лише як архів у репозиторії й **не входять** у реліз 2.0. Під час встановлення 2.0 поверх 1.4/1.5 налаштування мігруються автоматично (`state.json` → `core.json` у `%LOCALAPPDATA%\YamatoDesktop`).

Ліцензія: [GNU GPL v3.0](LICENSE). Автор: **YamatoDied**.
