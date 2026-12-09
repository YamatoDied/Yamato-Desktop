# Yamato Desktop 2.0 — Відомі обмеження та відкриті питання (`KNOWN_ISSUES_2.0`)

**Станом на:** завершення Stage 9 (Linux stabilization — офлайн L0/L1, скрипти, матриця сумісності + перезбірка Windows 2.0 RC1, 2026-12-09), гілка `yamato-2.0`.

---

## 1. Обмеження, що потребують ручної інтерактивної / апаратної перевірки (L4)
Хоча на Stage 8 пройдено контрольовані живі запуски `--safe --for`, `--for`, `single-instance + --quit`, `boot.lock` auto-SafeMode та `--guard` на Windows 11 Build 26200, частина тривалих або фізично-інтерактивних сценаріїв потребує тестування за живої участі користувача:
1. **Фізична взаємодія мишею/клавіатурою:** ручне перетягування віджетів у Edit Mode на різних моніторах і масштабах DPI, прокрутка Smart Stacks колесом миші, живе введення кирилиці в `CommandPalette` / `Panel`, тестування глобального `Ctrl+Alt+Y` та opt-in `Alt+Space`/`Win` поруч із різними іграми.
2. **Апаратні та OS-події:** реальний цикл Sleep/Wake ноутбука/ПК, гаряче підключення/відключення кабелю монітора та зміна основного монітора в Windows, реальний TDR-скидання відеодрайвера (`Dx.DeviceLost`).
3. **Периферія та медіа:** живий заряд Bluetooth-пристроїв (`cfgmgr32`) з підключеною гарнітурою/мишею, перемикання аудіовиходу (`T.Outs` через COM `IPolicyConfig`), тривалий прогін важких відеошпалер (`.mp4`/`.mkv`) через Media Foundation.
4. **Аварійне завершення Task Manager (`End task`)** при увімкненому `HideBar = true` (хоча сам `--guard 0` і `--guard <pid>` та `RestoreAll()` перевірені на Stage 8).
5. **Чистий install/upgrade на Windows 10** (L5 перевірено на Windows 11 Build 26200).

---

## 2. Особливості реалізації та платформи
1. **Шейдерний бюджет на інтегрованій графіці (`Intel(R) Iris(R) Xe Graphics`):**
   - Важкі HDR/шейдерні сцени (`rain` ~14.56 ms, `bokeh` ~13.11 ms, `aurora`) потребують динамічного масштабування якості (`View.Q`: `1.00 -> 0.85 -> 0.72`). Для вбудованої графіки і ноутбуків рекомендований режим **`Lite Glass`**, де час кадру типового 1080p столу становить `4.94 ms` проти `13.80 ms` у `Full Graphite`.
2. **Автооновлення та підпис:**
   - Внутрішній `Updater` свідомо не додано до 2.0 RC1; оновлення розповсюджується через `YamatoDesktop-2.0-Setup.exe` із перевіркою [SHA256SUMS.txt](../native/out/staging/SHA256SUMS.txt). Бінарники не мають комерційного Authenticode-підпису, тому Windows SmartScreen при завантаженні з мережі може показувати стандартне попередження для невідомого видавця.
3. **Архівні функції веб-версії 1.x (P2 — не входять до 2.0):**
   - Wallpaper Engine import, YouTube-шпалери (`yt-dlp`), AI-асистент / «Опиши шпалеру», майстерня віджетів, сніг на столі та USB-батарея телефону через ADB не переносились у нативне ядро.
4. **Попередження `CA1416` при збірці:**
   - Інформаційні попередження `CA1416` (Windows-only API у багатоплатформному `.csproj`) захищені гілкуванням `Platform.Pick()` та `OperatingSystem.IsWindows()`; помилок компіляції та `IL2026`/`CS0649`/`CS0414` немає.

---

## 3. Linux (Stage 9)
- Код [Unix.cs](../native/src/Unix.cs), [X11.cs](../native/src/X11.cs), [Wayland.cs](../native/src/Wayland.cs), [LinuxSys.cs](../native/src/LinuxSys.cs), [Program.cs](../native/src/Program.cs), чесні індикації в [PanelHome.cs](../native/src/PanelHome.cs) / [Onboarding.cs](../native/src/Onboarding.cs) та скрипти [build.sh](../native/build.sh), [install-linux.sh](../native/install-linux.sh), [uninstall-linux.sh](../native/uninstall-linux.sh) посилено на **Stage 9**.
- Підтверджено офлайн: `dotnet build` / `dotnet publish -r linux-x64 --self-contained -p:PublishSingleFile=true` (**0 помилок**, **0 попереджень поза `CA1416`**, ELF `17 619 246` Б) і L1 `--text` (**17/17 OK**).
- **Залишається відкритим (L2–L5 на Linux):** через відсутність WSL і Docker на поточному Windows-хості реальні X11 та Wayland сесії (KDE Plasma, Hyprland, Sway, GNOME через XWayland) ще не запускалися. Док, Top Bar, системний трей і глобальні хоткеї у версії 2.0 реалізовані лише для Windows. Покрокова матриця та інструкція перевірки викладені у [LINUX_COMPATIBILITY_2.0.md](LINUX_COMPATIBILITY_2.0.md).
