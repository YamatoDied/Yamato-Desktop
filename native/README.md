# Yamato Core: нативне ядро без браузера

Живі шпалери і скляні віджети, намальовані напряму через OpenGL 3.3. Усі 21 вбудована сцена розташована в `native/scenes/*.glsl` (вшиті у виконуваний файл): HDR-буфер, bloom-сяйво, тонова крива і дизеринг (`common.glsl` — спільні помічники).

Самодостатній файл: браузер, WebView2 та встановлений .NET Runtime користувачу не потрібні.

## Збірка (Staging)
- **Windows**: `build-native.bat` або `native\build.bat [setup|--skip-tests]` → `native\out\staging\win-x64\YamatoCore.exe` (та `native\out\staging\YamatoDesktop-2.0-Setup.exe` з `SHA256SUMS.txt` при `setup`). Активний процес Yamato скрипт не зупиняє.
- **Linux**: `native/build.sh [x64|arm64] [--skip-tests]` → `native/out/staging/linux-$ARCH/YamatoCore`, `SHA256SUMS-linux-$ARCH.txt`, а якщо є `appimagetool` — також `native/out/staging/YamatoCore-2.0-linux-$ARCH.AppImage`.
- **Встановлення / видалення на Linux (без root):**
  - `native/install-linux.sh [--bin <path>] [--autostart]` → встановлює `~/.local/bin/yamato-core`, `.desktop` і (опційно) XDG-автозапуск.
  - `native/uninstall-linux.sh [--purge]` → коректно зупиняє запущений процес і видаляє бінарник/ярлики (налаштування в `~/.local/share/YamatoDesktop` зберігаються без `--purge`).
- Потрібен `.NET 10 SDK` лише на машині збірки.

## Запуск та CLI-команди
- `YamatoCore` — шпалери й віджети на всіх моніторах. Повторний запуск не створює дубль, а передає команду активному екземпляру (`--next` наступні шпалери, `--edit` режим редагування, `--clean` приховати/показати віджети, `--quit` вихід, без аргументів — відкрити налаштування).
- `--safe` — безпечний режим (`30 FPS`, без глобальних хуків і розмиття GPU, без Dock/Top Bar). Після ≥ 2 аварійних запусків поспіль (`boot.lock`) вмикається автоматично.
- Windows 10/11: OpenGL рендерить у текстуру D3D11 (`WGL_NV_DX_interop`) і показує через `DXGI` / DirectComposition (`WinPresent.cs`) під іконками `Progman`/`WorkerW`.
- Налаштування: на Windows значок у треї або Command Center (`Quick Panel` / `Ctrl+Alt+Y` для `Command Palette`); на Linux правий клік по порожньому столу або повторний запуск `YamatoCore`.
- Дані зберігаються у `core.json` (схема v5 із бекапом `.bak`), журнал — у `core.log`.
  - Windows: `%LOCALAPPDATA%\YamatoDesktop`
  - Linux: `${XDG_DATA_HOME:-~/.local/share}/YamatoDesktop`

## Автоматичні тести (без втручання у живе середовище)
- `--text` — L1 тести Linux-парсерів (`/proc`, `playerctl`, `busctl`, `upower`, `xprop`) та логіки X11/Wayland/XDG (**17/17 OK**).
- `--test-config`, `--test-desk`, `--test-shell`, `--test-panel`, `--test-rel` — L1 тести міграції конфіга, сітки/стеків, Command Center, Налаштувань/Onboarding і надійності/приватності (загалом **84/84 OK**).
- `--shot <папка> [--scene ключ] [--day 0..1] [--time с]` — рендер усіх 21 сцен 1920×1080 у PNG з часом GPU.
- `--desk <папка> [--scene ключ] [--lite]` — стіл з усіма 14 віджетами, смарт-стопками та сторінками налаштувань; контроль колізій і меж сітки.
- `--bench [<папка>] [--lite]` — профілювання продуктивності та 400-кадровий тест стабільності пам’яті.
- `--sys` — опитування реальних датчиків ОС (CPU/GPU/RAM/Диск, температури, плеєр, батареї, звук, активне вікно).
- `--for <секунди>` — обмежений за часом живий запуск із звітом у `core.log`.

## Платформи і детальна матриця Linux
Детальну таблицю сумісності композиторів (KDE Plasma, Hyprland, Sway, GNOME через XWayland, XFCE/Cinnamon X11), залежностей та покрокову інструкцію живої L4-перевірки на реальному Linux див. у [docs/LINUX_COMPATIBILITY_2.0.md](../docs/LINUX_COMPATIBILITY_2.0.md).

Вибір графічного бекенду на Linux вручну: `YAMATO_BACKEND=x11` або `YAMATO_BACKEND=wayland`.
