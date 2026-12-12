# Yamato Desktop 2.0 — Тест-план і чеклист верифікації (`TEST_PLAN_2.0`)

**Статус документа:** Stage 8 завершено (L0–L3 автоматизовані та пройдено, контрольовані живі L4 запуски та L5 інсталятор верифіковано; інтерактивний апаратний L4 чеклист — у розділі 3).

---

## 1. Матриця рівнів тестування (L0–L5)

| Рівень | Опис | Покриття в репозиторії | Статус після Stage 7 |
|---|---|---|---|
| **L0** | Статичний аналіз та збірка | `Build.bat` (`dotnet publish YamatoCore.csproj -c Release -r win-x64 -p:PublishSingleFile=true`, корінь `YamatoCore.exe`) | **PASS** (`0` помилок, `0` поза `CA1416`, `IL2026`/`CS0649`/`CS0414` = `0`) |
| **L1** | Модульні / логічні headless тести | `--text`, `--test-config`, `--test-desk`, `--test-shell`, `--test-panel`, `--test-rel` | **PASS** (77 перевірок сумарно, усі `OK`) |
| **L2** | Offscreen OpenGL 3.3 рендер і макети | `--shot`, `--desk`, `--desk --lite`, `--bench`, `--bench --lite` + візуальний аудит PNG | **PASS** (`error 0`, `layout problems 0`, стабільний 400-frame soak) |
| **L3** | Інтеграція з реальним системним API Windows | `--sys` (PDH, WMI/D3DKMT, SMTC, cfgmgr32, Open-Meteo, WASAPI loopback, Active Window) | **PASS** (`exit 0`, `OK`) |
| **L4** | Живий Windows Desktop | `--safe --for`, `--for`, `single-instance + --quit`, `boot.lock` auto-SafeMode, `--guard 0/<pid>` | **Частково PASS** (автоматизований L4 пройдено на Win11 Build 26200 + RTX 3050; інтерактивні миша/гра/BT/sleep — у §3) |
| **L5** | Релізна перевірка пакета | `YamatoDesktop-2.0-Setup.exe`: clean install, upgrade поверх 1.4/1.5, uninstall | **PASS (Win 11)** (у `%TEMP%\yamato-l5-install`, збереження `%LOCALAPPDATA%\YamatoDesktop`, чистота реєстру) |

---

## 2. Автоматичний регресійний прогін (безпечний, ізольований через `%TEMP%`)

Канонічна збірка і L1 тести запускаються однією командою (не чіпає `%LOCALAPPDATA%\YamatoDesktop\core.log` і запущені процеси):
```cmd
Build.bat
```
До складу `Build.bat` входять (набори 1–6 — на тестовій збірці `%TEMP%\YamatoDesktop\publish-tests\YamatoCore.exe`, `-p:YamatoTests=true`; у `YamatoCore.exe` для користувачів їх немає, і `Build.bat` це перевіряє):
1. `--text` — 10 перевірок Linux-парсерів (`/proc/stat`, `/proc/meminfo`, `playerctl`, `busctl`, `upower`, `xprop`).
2. `--test-config` — 11 перевірок міграцій (`state.json` / `v2` / `v3` / `v4` → `v5`), відновлення з `core.json.bak` та карантину битого конфігу.
3. `--test-desk` — 19 перевірок `GridOf` без Dock, Normal/Edit mode, Clean Desktop, пріоритетів і cooldown Smart Stacks, гео-пошуку Open-Meteo.
4. `--test-shell` — 14 перевірок Command Center (`QuickPanel` 380×560, `CommandPalette` 580×470, калькулятор, SafeMode, `AutoHold`, opt-in `CornerTrigger`).
5. `--test-panel` — 13 перевірок Settings (`Home`, пошук, пресети 0..2), 2-крокового Onboarding, `IpGeoConsent = false`, `Profiles.Duplicate`/`History`, `Config.ResetDefaults`.
6. `--test-rel` — 10 перевірок надійності Stage 7 (`Platform.MonitorSig`, `App.EvalBootLock`, `App.EffectiveFps`, мульти-DPI макети 100%–200% / 1080p–4K–UW, `Diagnostics.Scrub` Windows/Linux, ZERO-PII у `Diagnostics.BuildSnapshot`, ротація краш-репортів max 5, пауза `Data`, `Win.ParseHotkey`, pause/reset сигнали).
7. `--shot "%TEMP%\yamato-core-test"` — 21 offscreen OpenGL сцена (`error 0`), на `YamatoCore.exe` для користувачів.
У 2.1 додано: `--test-rel` № 11 `Log.Once` і № 12 `Updates` (теги, відповідь GitHub, чужі посилання й pre-release відкидаються, рядки `SHA256SUMS`, SHA-256) — разом **92** перевірки L1. Ті самі перевірки в CI: [.github/workflows/ci.yml](../.github/workflows/ci.yml).

Додаткові перевірки L2/L3 (запускаються вручну з `%TEMP%`):
```cmd
YamatoCore.exe --sys
%TEMP%\YamatoDesktop\publish-tests\YamatoCore.exe --desk %TEMP%\yamato-desk
%TEMP%\YamatoDesktop\publish-tests\YamatoCore.exe --desk %TEMP%\yamato-desk-lite --lite
YamatoCore.exe --bench %TEMP%\yamato-bench
YamatoCore.exe --bench %TEMP%\yamato-bench-lite --lite
```

---

## 3. Чеклист живої перевірки L4 (виконувати лише на контрольній/дозволеній сесії Windows)

> **Правило безпеки:** Перед тестуванням завершіть робочий процес Yamato або запустіть staging-бінарник під окремим тестовим профілем/вікном, не застосовуючи `--for` без дозволу власника.

1. **Windows Shell і дефолтні гарантії (P0):**
   - [ ] Натискання `Win` відкриває стандартне меню **Пуск Windows**.
   - [ ] Стандартна панель завдань Windows та іконки робочого столу залишаються видимими.
   - [ ] Увімкнути `Dock` + `Hide Windows taskbar` → аварійно зняти `YamatoCore.exe` через Task Manager (`End task`) → переконатися, що `--guard <pid>` повернув панель завдань, іконки й очистив `SHAppBarMessage`.
   - [ ] Перевірити `YamatoCore.exe --safe` та тригери `boot.lock` (≥ 2 переривань при старті → автоматичний `Safe Mode`).
2. **Перший запуск, Onboarding і налаштування (P0):**
   - [ ] Запустити на порожньому `%LOCALAPPDATA%\YamatoDesktop` → відкрився 2-кроковий Onboarding; на Кроці 2 `IP-гео` вимкнене.
   - [ ] Перемкнути пресет (`Баланс` / `Продуктивність` / `Чистий стіл`), скористатися пошуком по налаштуваннях, ввести кирилицю в нотатках/пошуку, натиснути `Зберегти діагностику` й перевірити відсутність приватних даних у створеному `.txt`.
3. **Command Center та введення (P0):**
   - [ ] `Ctrl+Alt+Y` відкриває Command Palette; перевірити `Alt+Space` (вимкнений за замовчуванням) та індикацію конфлікту хоткея у Settings.
   - [ ] Лівий клік іконки в треї відкриває Quick Panel; перемикання аудіовиходу (`T.Outs`) та медіа-кнопки працюють через WinRT SMTC.
   - [ ] Керування віджетами: клік по стеку, правий клік, перетягування лише після `Ctrl+Alt+E` (Edit Mode).
4. **Життєвий цикл, ігри й мульти-моніторність (P0/P1):**
   - [ ] Повноекранна / borderless гра: жоден хук Yamato не перехоплює клавіші гри; на сусідньому моніторі спрацьовує обмеження `30 FPS`.
   - [ ] `Win+L` (Lock / Unlock) та Sleep/Wake Windows: у `core.log` фіксуються `session locked` / `system suspend`, після повернення сцена, іконки й монітори чисто відновлюються.
   - [ ] Підключення/відключення другого монітора та зміна DPI (100% ↔ 150%) / основного монітора: віджети й `QuickPanel` перебудовуються без артефактів.
   - [ ] Відеошпалери (`.mp4`) + WASAPI музика + реальний заряд Bluetooth-пристроїв на робочій батареї.
