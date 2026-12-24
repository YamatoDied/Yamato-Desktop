# Yamato Desktop 2.0 RC1 — Release Notes (`STAGING ONLY — NOT PUBLISHED`)

> **Статус реліз-кандидата:** локальний staging прямо в корені репозиторію (`YamatoCore.exe`, `YamatoDesktop-2.0-Setup.exe`), НЕ опубліковано на GitHub (`git push` і створення релізних тегів не виконувалися).  
> **Дата збірки:** 2026-12-09 · **Гілка:** `yamato-2.0`

---

## 1. Артефакти та SHA-256 (корінь проєкту і `docs/`)
Актуальні фінальні розміри та SHA-256 хеші фіксуються автоматично в [SHA256SUMS.txt](SHA256SUMS.txt) під час `Build.bat` та у [CURRENT_STATUS_2.0.md](CURRENT_STATUS_2.0.md).

> **Linux (`linux-x64`):** інсталяційні/збиральні скрипти перенесено в `installer/build-linux.sh`, `installer/install-linux.sh`, `installer/uninstall-linux.sh` (вихід у `out/linux-x64/`). Живий запуск на реальній ОС Linux очікує Linux-сесію.

**Системні вимоги (Windows):** Windows 10 (1903+) або Windows 11 x64. Браузер (Edge/Chrome/WebView2) та окремий .NET Runtime **не потрібні**.

---

## 2. Що входить у Yamato Desktop 2.0 RC1

### Нативне ядро й рендер
- Єдиний self-contained виконуваний файл `YamatoCore.exe` (`.NET 10` + `OpenGL 3.3` + `DXGI` / DirectComposition позаду іконок Windows `Progman` / `WorkerW`).
- **21 вбудована GPU-сцена GLSL** + підтримка власного фото/відео (`Fill`, `Fit`, `Stretch`, Media Foundation / WIC) і WASAPI loopback аудіо-реактивності / спектра (`Viz`).
- **Адаптивний Frame Pacing і енергозбереження:** `0 FPS` при перекритому моніторі / системному сні / `Win+L`, `30 FPS` під батареєю чи на фоновому моніторі під час повноекранної гри (`FullInFront()`), прибраний зайвий HDR/Blur рендер вікна налаштувань.

### Дизайн-система, віджети і Command Center
- **Yamato Graphite** (`Theme.cs`): матеріали L0/L1/L2, **`Lite Glass`** (без GPU-розмиття) і **`Reduced Motion`**, плюс пресети сумісності `iOS`, `Pixel`, `Nothing`.
- **14 віджетів і Smart Stacks**: Годинник (10 стилів + вербальний час), Стрілковий годинник, Календар, Плеєр (Windows SMTC), Комп’ютер, Батареї (+ Bluetooth `cfgmgr32`), Погода (Open-Meteo), Таймер, Задачі, Нагадування, Нотатка, Калькулятор, Активність, Прогрес; явний **Режим редагування (`Ctrl+Alt+E`)**, **Чистий стіл** і Undo Toast.
- **Command Center (незалежний від Dock/Bar):**
  - **Quick Panel** (`380×560 dp`) із системного трею (профілі `AutoHold`, дії столу, SMTC, гучність, вибір аудіовиходу `T.Outs`).
  - **Command Palette (`Ctrl+Alt+Y`, `580×470 dp`)** із пошуком програм/файлів/налаштувань/дій і калькулятором.
- **Налаштування, Onboarding і Профілі:**
  - Оновлене вікно налаштувань (`940×640 dp`) зі сторінкою `Головна`, 3 швидкими пресетами (*Баланс*, *Продуктивність*, *Чистий стіл*), пошуком по налаштуваннях, режимом `Простий / Експерт`.
  - Короткий **2-кроковий Onboarding** без реєстрації (UA/EN, стартовий пресет, ручний вибір міста погоди).
  - Контекстні профілі (`AutoHold`, дублювання, журнал перемикань).

### Безпека Windows Shell, приватність та відновлення
- За замовчуванням **Windows Taskbar та іконки видимі**, клавіша **`Win` завжди відкриває Windows Start**, **`Alt+Space` вимкнено**, `Dock`/`Top Bar`/`CornerTrigger` вимкнені, **`IpGeoConsent = false`** (IP-геолокація вимкнена).
- **Safe Mode (`--safe` та автозапуск через `boot.lock` після ≥ 2 падінь)** і **`--guard`** (відновлення Taskbar, іконок і AppBar, плюс швидкий шлях `--guard 0` для інсталятора).
- **Експорт приватної діагностики** (`Налаштування → Система`) та краш-репорти без нотаток, задач, нагадувань, міста й локальних шляхів користувача.
- **Міграція конфігурації:** послідовне оновлення `state.json` / `v2` / `v3` / `v4` → `v5` (`core.json`) із попередніми бекапами і карантином пошкодженого JSON.

---

## 3. Верифіковані результати перевірок (L0–L5)

- **L0–L1 (`cmd /c "native\build.bat setup"` після Stage 9):** `exit 0`, **0 помилок**, **0 попереджень поза `CA1416`**. Усі **84 перевірки `OK`**: `--text` (17/17), `--test-config` (11/11), `--test-desk` (19/19), `--test-shell` (14/14), `--test-panel` (13/13), `--test-rel` (10/10).
- **L2–L3:** `--shot` 21/21 `error 0` (`OK`); `--sys` `exit 0` (`OK`); `--desk` `gl error 0, layout problems 0`; `--desk --lite` та `--bench` / `--bench --lite` на `Intel(R) Iris(R) Xe Graphics` (Stage 7: Typical 1080p `13.80 ms` Graphite vs `4.94 ms` Lite; 400-frame soak steady delta `-3/-3 MB` та `-3/-4 MB` без витоків).
- **L4 контрольовані живі тести (Stage 8, Windows 11 Build 26200, `NVIDIA GeForce RTX 3050 Laptop GPU`, 2 монітори `180 Hz` + `144 Hz`):**
  - `--safe --for 6`: `exit 0`, 174 кадри (`private 335 MB / working set 156 MB`), `boot.lock` видалено.
  - `--for 8`: `exit 0`, відкритий монітор `1406` кадрів (`gpu 1.33 ms`, `quality 1.00`, `private 387 MB`), перекритий монітор `1` кадр (`gpu 0.00 ms`).
  - `single-instance` + `--quit`: 1-й процес завершився чисто (`ExitCode = 0`).
  - `boot.lock = "2"` → автоматичне перемикання в `Safe Mode` і `screen check: 9 of 9 points match` (`\\.\DISPLAY5`).
  - `--guard 0` (`exit 0`, `1037 ms`, очищено `AppBars`) і `--guard <pid>` (`exit 0`).
- **L5 інсталятор (`YamatoDesktop-2.0-Setup.exe`, ізольована перевірка в `%TEMP%\yamato-l5-install`):**
  - **Clean install:** `exit 0`, встановлено лише `YamatoCore.exe`, `README.txt`, `LICENSE`, `unins000.exe`, `unins000.dat`; встановлений `YamatoCore.exe` пройшов `--text`, `--test-config`, `--test-rel`.
  - **Upgrade поверх імітованої 1.4/1.5:** `exit 0`, legacy-файли та `app/` видалено, дані в `%LOCALAPPDATA%\YamatoDesktop` збережено.
  - **Clean uninstall:** `exit 0`, папка видалена повністю, `%LOCALAPPDATA%\YamatoDesktop\core.json` і `state.json` не змінено, записів автозапуску і фонових процесів немає.

---

## 4. Залишається поза цим RC / відкриті перевірки

- **Інтерактивні / апаратні сценарії людини (ручний чеклист у [docs/TEST_PLAN_2.0.md](docs/TEST_PLAN_2.0.md)):** живе перетягування віджетів мишею, аудіо-перемикач `T.Outs` на реальних колонках/навушниках, повноекранна 3D-гра під час геймплею, апаратний цикл OS Sleep/Wake і гаряче перепідключення монітора, Bluetooth-заряд реальної гарнітури, тривалий тест 4K відеошпалер.
- **Linux (Stage 9):** офлайн `linux-x64` L0 + L1 (`--text` 17/17) пройдені; **реальні X11/Wayland сесії (L2–L5) не тестувалися** через відсутність WSL/Docker на Windows-хості (див. матрицю та інструкцію у [docs/LINUX_COMPATIBILITY_2.0.md](docs/LINUX_COMPATIBILITY_2.0.md)).
- **Автооновлення (`Updater`):** у 2.0 RC1 навмисно відсутнє (планується окремим кроком після фінальної публікації).
- **Не реалізовані в нативі функції 1.x (P2):** Wallpaper Engine import, YouTube-шпалери (`yt-dlp`), AI-асистент, майстерня віджетів, сніг на столі, USB-заряд Android.
