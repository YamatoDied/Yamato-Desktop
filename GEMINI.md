# Yamato Desktop 2.0 — Інструкція агенту проєкту

Ти працюєш над нативним репозиторієм **Yamato Desktop 2.0** (`.NET 10` + `OpenGL 3.3` + `DXGI`, без браузера).  
Відповідай українською, коротко, точно й по суті.

## Структура проєкту
- `src/` — нативний код ядра, розкладений по логічних групах:
  - `Core/` (`App.cs`, `Program.cs`, `Config.cs`, `Profiles.cs`, `Diagnostics.cs`, `Test.cs`)
  - `Engine/` (`GL.cs`, `Canvas.cs`, `Font.cs`, `Picture.cs`, `Decoder.cs`, `Scene.cs`, `Viz.cs`)
  - `Desktop/` (`Desk.cs`, `Look.cs`, `Theme.cs`, `Ui.cs`)
  - `Widgets/` (`Widgets.cs`, `Widgets2.cs`, `Weather.cs`, `Activity.cs`)
  - `Panels/` (`Onboarding.cs`, `Panel.cs`, `PanelHome.cs`, `QuickPanel.cs`, `CommandPalette.cs`, `Shell.cs`)
  - `System/` (`Data.cs`, `Files.cs`, `AppUse.cs`, `TaskSys.cs`, `Platform.cs`)
  - `Platform.Windows/` (`Win*.cs`) та `Platform.Linux/` (`Unix.cs`, `X11.cs`, `Wayland.cs`, `LinuxSys.cs`)
- `wallpapers/` — 21 вбудована GPU-сцена `.glsl` (`_header.glsl`, `_grade.glsl`, `common.glsl`)
- `installer/` — Inno Setup 6 (`Build-Installer.iss`, іконки) та Linux-скрипти (`build-linux.sh`, `install-linux.sh`, `uninstall-linux.sh`)
- `docs/` — звіти й статус (`CURRENT_STATUS_2.0.md`, `FEATURE_STATUS_2.0.md`, `PERFORMANCE_REPORT_2.0.md`, `TEST_PLAN_2.0.md`) + `docs/specs/` (архівні специфікації Stage 0–2)
- `Build.bat` / `YamatoCore.csproj` → збірка напряму в корінь: `YamatoCore.exe`, `YamatoDesktop-<X.Y>-Setup.exe` та `docs\SHA256SUMS.txt` (`bin/`/`obj/` у `%TEMP%\YamatoDesktop\`)

## Автоматичне продовження за командою «Робимо далі»
1. Обов’язково прочитай `docs/CURRENT_STATUS_2.0.md` та перевір `git status -sb`.
2. Візьми в роботу **наступний невиконаний крок** із секції `Наступний крок` у `docs/CURRENT_STATUS_2.0.md`.
3. Перед редагуванням коду перевір лише ті файли, які змінюєш, а після змін обов’язково запусти `Build.bat` і безпечні перевірки (`--text`, `--shot`, `--desk`, `--sys`, тести).
4. Після завершення кроку онови `docs/CURRENT_STATUS_2.0.md`.
5. Якщо завершено цілий великий етап — зупинись після оновлення `docs/CURRENT_STATUS_2.0.md` і запитай підтвердження власника.

## Обов’язкові правила безпеки та якості
- **Не чіпай живе середовище користувача:** не завершуй і не перезапускай активний процес Yamato без дозволу, не запускай віконний `--for` без потреби, тести проводь через `%TEMP%` або `out\`.
- **Не публікуй і не пуш:** не роби `git push`, не публікуй релізи й не змінюй релізні теги без прямого дозволу.
- **Чесні статуси L0–L5:** `--desk` / `--shot` / `FakeTasks` — це лише L1/L2, а не доказ реальної Windows/Linux-інтеграції. Ніколи не вигадуй результати тестів.
- **Не завантажуй сторонні SDK/бібліотеки/рантайми** з мережі без попереднього погодження.
- **Зберігай робочий код:** не переписуй стабільні модулі (`GL.cs`, `Font.cs`, `Scene.cs`, `WinPresent.cs`, `Decoder.cs`) без потреби.
