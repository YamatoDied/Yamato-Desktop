# Yamato Desktop на Linux

## Швидкий старт (Manjaro / Arch, Debian, Ubuntu, Mint, Fedora, openSUSE)
1. `bash linux/install.sh` (сам визначає дистрибутив, питає дозвіл на sudo для системних бібліотек; `--yes` без питань, `--no-sudo` без sudo).
2. `linux/yamato-desktop` або «Yamato Desktop» у меню програм.
3. Не запустилось? `linux/yamato-desktop --diag` друкує звіт (дистрибутив, сеанс, Qt, бібліотеки) і готову команду для твого дистрибутива. Кожен запуск пишеться в `~/.local/share/YamatoDesktop/yd-launch.log`.

**Режим через браузер** (без Qt): `linux/yamato-desktop --browser` (повний екран: `--kiosk`). Стартує той самий хост і відкриває сторінку у Firefox / Chromium. Це ж автоматичний запасний варіант: якщо Qt-вікно не стартувало, програма сама перейде в цей режим і покаже причину (вимкнути: `YD_NO_FALLBACK=1`). Мінус: це звичайне вікно браузера, а не шар під усіма вікнами.

Manjaro, якщо вікно не стартує: `sudo pacman -S --needed xcb-util-cursor xcb-util-wm xcb-util-image xcb-util-keysyms xcb-util-renderutil libxkbcommon-x11 nss wmctrl ffmpeg`. Якщо pip не ставить PySide6 (надто новий Python): `sudo pacman -S pyside6 qt6-webengine`.

# Подробиці (KDE Plasma)

Сторінка (`app/`) та сама, що й на Windows. Замість `YamatoHost.cs` тут два файли:
- `yd_host.py`: локальний сервер (стан, фони, система, батарея ноутбука, автозапуск). Лише стандартна бібліотека Python.
- `yd_window.py`: безрамкове вікно під усіма іншими на кожному екрані + іконка в треї. Рушій Qt6 WebEngine (Chromium).

## Запуск
1. `bash linux/install.sh` (один раз, потрібен інтернет: ставить PySide6 у свій venv, нічого системного не чіпає).
2. `linux/yamato-desktop`
3. Бажано `wmctrl` (Debian/Ubuntu: `sudo apt install wmctrl`): вікно буде на всіх робочих столах і без запису в панелі завдань.

Дані: `~/.local/share/YamatoDesktop` (state.json, backups, media, yd-diag.log).

## Стабільність: збій GPU і «під усіма вікнами»
- Якщо вікно падає (драйвер, GPU), лаунчер сам запускає його знову з паузою 1, 2, 4, 8, 16, 30 с, а не в нескінченному циклі.
- Після 2 збоїв за 10 хвилин вмикається **безпечний режим** (без GPU, програмна графіка). Після 6 збоїв відкривається режим браузера.
- Вручну: `yamato-desktop --safe on|off|status`, пункт «Safe mode (no GPU)» у треї, або `YD_SAFE=1 yamato-desktop` лише на один запуск (`YD_SAFE=0` вимикає примусово). Усе записується в `yd-launch.log` і `yd-diag.log`.
- Тип вікна: на GNOME, XFCE, Cinnamon та ін. вікно просить у віконного менеджера тип «робочий стіл» (`_NET_WM_WINDOW_TYPE_DESKTOP`), на KDE лишається підказка «знизу», яка там і так працює. Змінити: `YD_WINTYPE=desktop|normal`. У режимі правки / чату вікно тимчасово стає звичайним.

## Wayland
За замовчуванням працює через XWayland (там діє «під усіма вікнами»). Спробувати рідний Wayland: `YD_PLATFORM=wayland linux/yamato-desktop` (без шару під вікнами, лише для тесту).
Якщо вікно лягає НАД програмами: Параметри системи → Правила вікон → нове правило для класу `yamato-desktop`: «Тримати під іншими» = Примусово, «Пропускати панель завдань» = Примусово.

## Що вже є / чого ще немає
Є: сторінка, збереження стану (.bak, 12 копій, захист від старих записів), власні фони (картинки/відео), системна панель (CPU, RAM, диск, мережа, GPU через nvidia-smi), батарея ноутбука + гаджети через UPower (миша, навушники...), автозапуск, перезапуск і вихід із трея, кілька моніторів.
Нове в частині 2:
- **ШІ**: хмарні провайдери + Ollama / LM Studio. Ключі не потрапляють на сторінку. Зберігаються у `~/.local/share/YamatoDesktop/ai_keys.json` з правами 0600 (на Windows там DPAPI, на Linux такого немає, тож файл читає лише твій користувач).
- **Медіаплеєр**: через MPRIS (Spotify, VLC, mpv, Firefox, Chromium, Elisa...). Назва, обкладинка, перемотування, гучність програми, клавіші play/next/prev. Потрібен `busctl` (є в systemd).
- **Звуковий спектр**: з монітора виводу через `parec` (PulseAudio / PipeWire). Це те, що йде в колонки, НЕ мікрофон; нічого не записується.
Нове в частині 3 (Linux тепер має все, що й Windows-хост, крім заряду Bluetooth-геймпадів Xbox):
- **Гарячі клавіші** (Ctrl+Alt+E / A / M / D / R, змінюються в Edit → Розкладка): глобальні, через `XGrabKey` (лише libX11 через ctypes). Працюють на X11 і для XWayland-вікна. У чистому Wayland-сеансі комбінацію «бачить» тільки XWayland, це обмеження Wayland. Комбінацію, зайняту іншою програмою, хост відхиляє (статус «зайнято»).
- **Edit / чат ШІ**: вікно шпалер на час режиму виходить НАД програмами, потім знову під них. Пункти Edit і AI chat є й у треї.
- **Екран закрито вікном (режим MEGA) і AFK**: хост дивиться на вікна через EWMH (`_NET_CLIENT_LIST`), AFK через libXss (якщо є).
- **Імпорт Wallpaper Engine**: сканує Steam (`~/.steam/steam`, `~/.local/share/Steam`, Flatpak, Snap, усі бібліотеки з `libraryfolders.vdf`; свої теки: `YD_STEAM_DIRS=/a:/b`). Імена файлів із `project.json` шукаються без урахування регістру (шпалери робили на Windows).
- **Оновлення з GitHub**: бере архів, у якому є тека `linux`, ставить файли поверх (копія старих у `~/.local/share/YamatoDesktop/update/backup`) і сама перезапускається.
- **YouTube як шпалери**: Edit → Стиль → Власні шпалери → «Відео з YouTube». Вставляєш посилання, хост завантажує відео через `yt-dlp` (ставить `install.sh` у свій venv) у теку media, сторінка грає його як власний файл. З `ffmpeg` якість до 1080p/1440p (webm), без нього лише готові файли до 720p. Лише одне відео за раз, плейлисти ігноруються, ліміт 1,5 ГБ.
- **Звук шпалер**: один перемикач і гучність для власного відео, YouTube та шпалер Wallpaper Engine (відео й веб). За замовчуванням вимкнено.
- Мікрофон для голосового вводу ШІ дозволений лише для самої сторінки (127.0.0.1).
Ще немає: заряд Bluetooth-геймпадів Xbox (404, сторінка це переносить).

## Перевірка
`python3 extras/tests/test_linux_host.py` (сервер), `python3 extras/tests/test_linux_stage3.py` (ШІ, медіа, спектр, UPower) і `python3 extras/tests/test_linux_stage4.py` (Wallpaper Engine, оновлення, YouTube, гарячі клавіші та вікна на справжньому X11 в Xvfb), `python3 extras/tests/test_linux_sound.py` (звук, картка YouTube) і `python3 extras/tests/test_linux_page.py` (справжня сторінка в headless Chromium, потрібен playwright).
Вікно, шар «під вікнами» та XWayland у цій збірці автоматично НЕ перевірені: їх перевіряєш ти на KDE.
