# Yamato Desktop 2.0 — Матриця сумісності Linux (`LINUX_COMPATIBILITY_2.0`)

**Оновлено:** 2026-12-09 (після Stage 9)  
**Гілка:** `yamato-2.0`

> [!IMPORTANT]
> **Чесний статус верифікації (згідно з правилами L0–L5 проєкту):**
> - **Перевірено на поточному Windows-хості:**
>   - **L0 (`linux-x64` офлайн крос-компіляція та single-file публікація):** `dotnet build` і `dotnet publish -r linux-x64 --self-contained -p:PublishSingleFile=true` — **0 помилок**, **0 попереджень поза `CA1416`**, валідний ELF-бінарник (`17 619 246` Б, SHA-256 `fa2c3fb09d166a756fbc298ee6361ce71db496fe8c63f7809e8576aa6f0d1e0b`).
>   - **L1 (модульні автотести Linux-логіки `--text`):** **17/17 OK** (`/proc/stat`, `/proc/meminfo`, `playerctl`, `busctl --json`, `upower -d`, `xprop`, `Unix.MapKey`, `Unix.IsAllowedIpcCommand`, `Unix.BuildAutostartDesktop`, `X11.ParseDpiScale`, `Program.PickLinuxBackend`, `LinuxSys.ShouldUseX11Front`, `Platform.MonitorSig`) + усі кросплатформні L1-набори (`--test-config` 11/11, `--test-desk` 19/19, `--test-shell` 14/14, `--test-panel` 13/13, `--test-rel` 10/10 — загалом **84/84 OK**).
> - **НЕ перевірено на цьому хості (відкрито до реальної Linux-машини або VM):**
>   - На білд-хості Windows відсутні WSL і Docker, тому **L2 (`--shot`/`--desk` на реальному EGL/GLX Linux-контексті), L3 (`--sys` у реальній Linux-сесії), L4 (живий робочий стіл X11/Wayland) та L5 (AppImage / `install-linux.sh`) очікують перевірки на реальній Linux-ОС.**

---

## 1. Матриця композиторів та робочих середовищ (DE / WM)

| Середовище / Композитор | Графічний бекенд | Протокол фонового вікна | Очікувана поведінка (за кодом `Program.cs`, `Wayland.cs`, `X11.cs`) | Статус верифікації |
|---|---|---|---|---|
| **KDE Plasma 6 / 5 (Wayland)** | `Wayland.cs` (EGL) | `zwlr_layer_shell_v1` (рівень `background`, `exclusive_zone = -1`) | Нативний рендер EGL під робочим столом; підтримка масштабу виходів (`wl_output`); діалог файлів через `kdialog`. | **Compiled + L1 (`PickLinuxBackend`)**; реальний L4 очікується |
| **Hyprland / Sway / river / Wayfire / COSMIC** | `Wayland.cs` (EGL) | `zwlr_layer_shell_v1` (рівень `background`) | Прямий layer-shell по кожному `wl_output`; автоматичне виявлення перекриття, коли композитор понад 1 с не віддає `wl_surface.frame`. | **Compiled + L1 (`PickLinuxBackend`)**; реальний L4 очікується |
| **GNOME (Wayland-сесія)** | `X11.cs` через **XWayland** | `_NET_WM_WINDOW_TYPE_DESKTOP` | GNOME Shell (Mutter) не реалізує `zwlr_layer_shell_v1`. `Wayland.Usable()` повертає `false`, тому `PickLinuxBackend()` автоматично обирає `X11.cs` (через `DISPLAY` XWayland) замість падіння. Залежить від політики вікон XWayland у GNOME Shell. | **Compiled + L1 (`PickLinuxBackend`)**; реальний L4 очікується |
| **KDE Plasma / XFCE / Cinnamon / MATE / i3 / Openbox (X11)** | `X11.cs` (GLX) | `_NET_WM_WINDOW_TYPE_DESKTOP` + `_NET_WM_STATE_BELOW/STICKY/SKIP_TASKBAR/SKIP_PAGER` | Мульти-моніторність і частота кадрів через `XRandR`; DPI з `Xft.dpi` або `GDK_SCALE`; виявлення перекриття й повноекранних вікон (`FullFront()` через `_NET_WM_STATE_FULLSCREEN`). | **Compiled + L1 (`ParseDpiScale`, `MonitorSig`, `XFront`)**; реальний L4 очікується |

Примусовий вибір бекенду вручну:
- `YAMATO_BACKEND=wayland ./YamatoCore`
- `YAMATO_BACKEND=x11 ./YamatoCore`

---

## 2. Таблиця паритету функцій (Windows 2.0 vs Linux X11 vs Linux Wayland)

| Можливість | Windows 10/11 | Linux X11 (`X11.cs`) | Linux Wayland (`Wayland.cs`) | Примітки |
|---|---|---|---|---|
| **21 GLSL GPU-сцена + власні фото (`gdk-pixbuf`)** | L2 + L4 | Compiled + L1 (потребує L4) | Compiled + L1 (потребує L4) | Потребує OpenGL 3.3 і `libgdk_pixbuf-2.0.so.0` |
| **Власні відеошпалери** | Media Foundation (L2) | Через `ffmpeg` (`Video.cs`) | Через `ffmpeg` (`Video.cs`) | Потрібен `ffmpeg` у `$PATH` |
| **Аудіо-спектр (`Viz`)** | WASAPI loopback (L3) | `parec -d @DEFAULT_MONITOR@` | `parec -d @DEFAULT_MONITOR@` | Лише монітор виходу звуку (PipeWire/PulseAudio), без мікрофона |
| **Плеєр і обкладинка (`now`)** | WinRT SMTC (L3) | MPRIS (`playerctl` / `busctl`) | MPRIS (`playerctl` / `busctl`) | Перевірено парсинг на реальних зразках (`--text` 17/17) |
| **Системне навантаження, температури, батареї** | PDH/WMI/`cfgmgr32` (L3) | `/proc`, `hwmon`, `nvidia-smi`, `upower -d` | `/proc`, `hwmon`, `nvidia-smi`, `upower -d` | Без root; ноутбук не пробуджує сплячу dGPU |
| **Смарт-стопки, Edit Mode, Clean Desktop, 14 віджетів** | L1 + L2 + L4 | Спільний рушій (`Desk.cs`), Edit/Clean через CLI або правий клік | Спільний рушій (`Desk.cs`), Edit/Clean через CLI або правий клік | Глобальні хуки не потрібні |
| **Вікно налаштувань і 2-кроковий Onboarding** | L1 + L2 | Правий клік по порожньому столу або повторний запуск `YamatoCore` | Правий клік по порожньому столу або `YamatoCore` | На Wayland панель відкривається по центру (layer `overlay`) |
| **Активне вікно / трекінг часу (`act`, авто-профілі)** | Win32 foreground hook (L3) | `xprop` + `xprintidle` | **Недоступно** | Wayland навмисно не відкриває фокус стороннім програмам (`ShouldUseX11Front` пропускає `xprop` у Wayland-сесії) |
| **Глобальні хоткеї (`Ctrl+Alt+Y`), трей, Quick Panel, Command Palette, Dock, Top Bar** | L1 + L2 (Dock/Bar вимкнені за замовчуванням) | **Тільки Windows у 2.0** | **Тільки Windows у 2.0** | На Linux у `Panel → Controls` чесно показується банер і інструкція CLI/правого кліку |
| **Автозапуск із системою** | Реєстр `HKCU\...\Run` | XDG `~/.config/autostart/yamato-core.desktop` | XDG `~/.config/autostart/yamato-core.desktop` | Екранування шляху перевірено в `--text` |

---

## 3. Залежності Linux для запуску та збірки

### Обов’язкові системні бібліотеки (runtime)
- `libGL.so.1` (або `libOpenGL.so.0` + `libEGL.so.1` на Wayland), підтримка **OpenGL 3.3 Core**
- Для X11: `libX11.so.6`, `libXrandr.so.2`
- Для Wayland: `libwayland-client.so.0`, `libwayland-egl.so.1`, `libwayland-cursor.so.0`
- Клавіатура й шрифти/зображення: `libxkbcommon.so.0`, `libgdk_pixbuf-2.0.so.0`, `libgobject-2.0.so.0`, `fontconfig` (`fc-match`) + TrueType-шрифт (`fonts-dejavu` або `fonts-noto`)

### Опційні утиліти для повної функціональності віджетів
- `playerctl` (або `systemd` `busctl`) — віджет «Плеєр» (MPRIS)
- `pulseaudio-utils` (`parec`) / `pipewire-pulse` — аудіо-реактивність і спектр (`Viz`)
- `upower` — батареї бездротових мишей/навушників (`upower -d`)
- `ffmpeg` — відтворення відеошпалер (`.mp4`/`.webm`/`.mkv`)
- `zenity` або `kdialog` — діалог вибору власного фото/відео
- `wl-clipboard` (`wl-paste`) або `xclip` / `xsel` — вставка тексту (`Ctrl+V`)
- `xprop` та `xprintidle` (лише на X11) — віджет активності й авто-профілі

### Для збірки з вихідного коду
- `.NET 10 SDK`
- Опційно `appimagetool` для пакування `YamatoCore-2.0-linux-x64.AppImage`

---

## 4. Покрокова інструкція верифікації на реальному Linux (L2–L5)

Запустіть ці команди у реальній X11 або Wayland-сесії Linux з кореня репозиторію:

```sh
# 1. Нормалізація прав виконання та staging-збірка + усі L1/L2 headless-тести:
chmod +x native/build.sh native/install-linux.sh native/uninstall-linux.sh
native/build.sh x64

# 2. Перевірка системних датчиків, MPRIS, UPower, аудіо-монітора і Open-Meteo (L3):
./native/out/staging/linux-x64/YamatoCore --sys

# 3. Перевірка рендеру всього столу, 14 віджетів і сторінок налаштувань без вікна (L2):
./native/out/staging/linux-x64/YamatoCore --desk /tmp/yamato-linux-desk

# 4. Безпечний тимчасовий запуск на реальному столі у Safe Mode на 6 секунд (L4):
./native/out/staging/linux-x64/YamatoCore --safe --for 6

# 5. Повний живий запуск на 10 секунд (перевірити FPS, GPU ms, правий клік по порожньому столу):
./native/out/staging/linux-x64/YamatoCore --for 10

# 6. Перевірка єдиної копії та IPC-команд (поки перший екземпляр працює у фоні):
./native/out/staging/linux-x64/YamatoCore --next
./native/out/staging/linux-x64/YamatoCore --edit
./native/out/staging/linux-x64/YamatoCore --clean
./native/out/staging/linux-x64/YamatoCore --quit

# 7. Тест user-space інсталяції та чистого видалення (L5, без root, зберігає конфіг):
native/install-linux.sh
yamato-core --for 6
native/uninstall-linux.sh
```

Після проходження кроків 1–7 перевірте `~/.local/share/YamatoDesktop/core.log` та зафіксуйте фактичні результати в матриці сумісності вище.
