# Yamato Desktop 2.0 — Baseline збірки, тестів та продуктивності (`TEST_BASELINE_2.0`)

**Дата вимірів:** 2026-12-08  
**Середовище:** Windows 11 (Build `26200` / 24H2+), GPU `NVIDIA GeForce RTX 3050 Laptop GPU` (драйвер OpenGL `3.3.0 NVIDIA 621.40`), `.NET SDK 10.0.301`, `Python 3.12.10`.  
**Умови безпеки:** активний робочий стіл користувача не змінювався, процес Yamato не запускався у віконному режимі (`--for` не запускався під час аудиту — наведено лише історичні факти з `core.log`), збірки виконувалися у тимчасову папку `%TEMP%` з подальшим очищенням.

---

## 1. Інструментарій та збірка (Build Baseline)

| Перевірка | Команда | Результат | Час | Артефакт / деталі |
|---|---|---|---|---|
| **Нативна збірка + self-contained publish (Windows x64, офлайн з кешу)** | `dotnet publish native\YamatoCore.csproj -c Release -r win-x64 -p:PublishSingleFile=true -o %TEMP%\yamato-audit-bin --source "$env:USERPROFILE\.nuget\packages" --nologo -v minimal` | **PASS (exit 0)** | **16.53 с** | `YamatoCore.exe` — **15 353 248 Б (~14.64 MiB)**; `0` помилок, попередження компілятора/трімера (`CS0649`, `CS0414`, `IL2026`, `CA1416`). |
| **Нативна компіляція під Linux x64 (офлайн, без publish)** | `dotnet build native\YamatoCore.csproj -c Release -r linux-x64 --source "$env:USERPROFILE\.nuget\packages" --nologo -v quiet` *(після чого відновлено `win-x64` restore)* | **PASS (exit 0)** | **7.30 с** | `0` помилок, **30 попереджень** (`CS0649 Tune.Tint`, `CS0414 Panel.fx/fw`, `Wayland.outsChanged`, `IL2026` у `Config.cs`, `CA1416` у `WinHand/WinInput/WinTasks`). Повний `linux-x64` single-file publish та запуск на Linux не виконувалися. |
| **Перевірка збірки застарілої веб-версії (`YamatoHost.cs`)** | `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /optimize+ /out:%TEMP%\yamato-legacy-check.exe /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Security.dll YamatoHost.cs` | **PASS (exit 0)** | < 2 с | `yamato-legacy-check.exe` — **307 200 Б**. |
| **Наявний артефакт у репозиторії** | `Get-Item native\out\win-x64\YamatoCore.exe` | Наявний | — | `15 353 248 Б`, зібраний `06.12.2026 19:00:22`. |

**Зауваження щодо збірки:**
- Перший запуск `dotnet publish ... --no-restore` завершився помилкою `NETSDK1047` (`native\obj\project.assets.json` не містив target `net10.0/win-x64`, бо до цього збирався `linux-x64`). Потрібний явний restore під цільовий RID (`-r win-x64`).

---

## 2. Безпечні автоматичні тести нативного ядра

> **Примітка:** `YamatoCore.csproj` має `<OutputType>WinExe</OutputType>`, тому при прямому запуску в PowerShell stdout не прикріплюється до консолі; для зчитування результатів потік виводу перенаправлявся у файл.

### 2.1. `--text` (L1 — парсери Linux-команд на фіксованих прикладах)
- **Команда:** `YamatoCore.exe --text`
- **Результат:** **PASS (exit 0)** — **10/10 перевірок OK**:
  - `/proc/stat` (2 перевірки)
  - `/proc/meminfo` (1 перевірка)
  - `playerctl` (2 перевірки)
  - `busctl --json` (2 перевірки)
  - `upower -d` (1 перевірка)
  - `xprop` (2 перевірки)

### 2.2. `--shot` (L2 — offscreen OpenGL-рендеринг сцен 1920×1080)
- **Команда:** `YamatoCore.exe --shot %TEMP%\yamato-audit-shot`
- **Результат:** **PASS (exit 0, 4.32 с)** — усі **21 native-сцени** відрендерені без помилок GL (`error 0`, збережено 21 PNG):

| Сцена | GPU час (ms) | Сцена | GPU час (ms) | Сцена | GPU час (ms) |
|---|---:|---|---:|---|---:|
| `eq` | 0.45 | `lava` | 0.78 | `dunes` | 1.21 |
| `dots` | 0.46 | `waves` | 0.79 | `ridges` | 1.53 |
| `silk` | 0.68 | `ocean` | 0.81 | `aurora` | 2.02 |
| `mesh` | 0.70 | `warp` | 0.92 | `rain` | 2.22 |
| `synth` | 0.71 | `crystal` | 1.02 | `blaze` | 2.62 |
| `clouds` | 0.73 | `liquid` | 1.07 | `blackhole` | 2.63 |
| — | — | `glass` | 1.10 | `nebula` | 2.71 |
| — | — | — | — | `bokeh` | 3.96 |

*(Діапазон на RTX 3050 Laptop @ 1080p: **0.45 – 3.96 мс**, у середньому ~1.37 мс. Примітка: у `Test.Scenes` після кожної сцени викликається `GL.Finish()` та вимірюється 20 кадрів поспіль.)*

### 2.3. `--desk` (L1/L2 — offscreen макет, фейкові дані та перевірка меж/перекриттів)
- **Команда:** `YamatoCore.exe --desk %TEMP%\yamato-audit-desk`
- **Результат:** **PASS (exit 0, 11.02 с)** — **54 PNG**, `gl error 0`, `layout problems 0`, **11/11 логічних перевірок `ok`**:
  - `dot numbers`, `the time in words`
  - `stack sizes` (4×), `stack: has / joiners`, `stack: add`, `stack: take out`
  - `profile from a template`, `profile: back to my desktop`
- **Споживання пам’яті в `--desk` (1 віртуальний монітор 1080p, без реальних DXGI swapchain/DComp/WinTasks):**
  - `start`: **7 МБ private / 20 МБ working set**
  - `started`: **66 МБ private / 73 МБ working set**
  - `desktop`: **223 МБ private / 156 МБ working set**
  - `panel` (1410×960): **269 МБ private / 140 МБ working set**
- **Побічний ефект:** `--desk` відкриває робочу директорію користувача `%LOCALAPPDATA%\YamatoDesktop` і дописує службові рядки у `core.log`.
- **Що `--desk` НЕ перевіряє:** реальні вікна, мишу, глобальні хуки (`Win`/`Alt+Space`), системний трей, автозапуск, завантаження реальних відео/картинок, Bluetooth, багатомоніторний DXGI-міст.

### 2.4. `--sys` (L3 — реальні системні датчики та WinRT/WMI/API)
- **Команда:** `YamatoCore.exe --sys`
- **Результат:** **FAIL (exit 1, 8.10 с)** — `1 FAILED`:
  - `load`: CPU `11%`, GPU `7%`, RAM `11.7 / 16 GB`, Disk `449 / 476 GB`, CPU `59°`, GPU `55°` — **OK**
  - `player` (WinRT SMTC): `23 ms` / `0 ms` (`playing False, title 0 letters`) — **OK**
  - `batteries` (`cfgmgr32` + `GetSystemPowerStatus`): `8 ms`, ноутбук `100% charging` (Bluetooth-пристроїв не виявлено) — **OK**
  - `weather` (`ipwho.is` + `api.open-meteo.com`): `760 ms`, `-0°, code 3, 12 hours, 7 days` — **OK**
  - `sound` (WASAPI loopback): `silence` (без активного звуку) — **OK (інформаційно)**
  - `in front`: `1 ms`, `cannot tell, idle 225 s, screen kept on False` → **`FAIL: no program in front`** (метод `WinSys.Front()` повернув `null` через відсутність активного foreground-вікна або захищений контекст, що `Test.SysRun` трактує як помилку).

---

## 3. Історичний live-baseline з `core.log` (не запускався під час аудиту)

Згідно з останніми реальними записами у `%LOCALAPPDATA%\YamatoDesktop\core.log` від `2026-12-06 20:22:55 – 20:25:09` (84.6-секундний запуск на 2 моніторах `\\.\DISPLAY9` 1920×1080@180Hz + `\\.\DISPLAY1` 1920×1080@144Hz):
- **Пам’ять на 2 реальних моніторах (DXGI + D3D11 + OpenGL):** **370 – 387 МБ private / 165 – 178 МБ working set**, `35–43` потоків.
- **Продуктивність рендеру:** на відкритому `\\.\DISPLAY1` — `12 043` кадрів за `84.6 s` (~142 FPS), `gpu 0.89 – 1.86 ms`, динамічна якість `0.85 – 1.00`; на перекритому `\\.\DISPLAY9` (`covered by CastleWnd`) — лише `1` кадр (`gpu 0.00 ms`).
- **Видимість під іконками (Win 11 Build 26200):** `screen check: 9 of 9 points match` на `\\.\DISPLAY1`.
- **Події миші на віджетах у цьому записі:** `moves 0, presses 0, releases 0, right clicks 0, wheel 0, leaves 0` (жива взаємодія мишею не перевірялася).

---

## 4. Застарілі / заблоковані тести з `extras/tests/`

| Набір тестів | Команда | Статус при перевірці | Причина / примітка |
|---|---|---|---|
| **Linux HTTP-хост (`yd_host.py`)** | `py -I extras/tests/test_linux_host.py` | **27/28 OK, 1 FAIL (exit 1)** | Упала лише перевірка `sysinfo shape` (очікувано на Windows, бо `yd_host.py` читає `/proc/meminfo`). Усі тести маршрутів `/__state`, `/__bg`, `/media`, безпеки Host/`X-YD` пройшли. |
| **Лінтер веб-версії (`lint.py`)** | `py -I extras/tests/lint.py` | **Не виконано (Blocked)** | У середовищі не встановлено `deno.exe` (ні в `PATH`, ні в `DENO`). |
| **JS/Puppeteer-тести (`run-all.js` та ін.)** | `node extras/tests/run-all.js` | **Не виконано (Blocked)** | У середовищі не встановлено `node` (`Node.js`); тестують стару веб-версію `app/`. |
| **Linux-тести етапів 3–5 (`test_linux_stage*.py`, `test_linux_sound.py`, `test_linux_page.py`)** | `python3 extras/tests/...` | **Не виконано (Blocked)** | Потребують Linux-середовища (`Xvfb`, `ffmpeg`, `playwright`, `0600` POSIX-прав) і стосуються Python/Qt6-версії `linux/`, а не `native/`. |

---

## 5. Перелік сценаріїв, які НЕМОЖЛИВО перевірити без реальної інтерактивної сесії (L4/L5)

Наступні критичні перевірки не можуть бути замінені `--desk` або `--shot` і вимагають тестування на живому робочому столі Windows (і окремо Linux):
1. **Windows Shell / Recovery (P0):** увімкнення/вимкнення Dock, приховування taskbar та іконок, аварійне зняття процесу + відновлення через `--guard`, повторний запуск Explorer (`TaskbarCreated`), коректне зняття `SHAppBarMessage`.
2. **Ввід мишею та клавіатурою (P0):** перетягування/ресайз віджетів, правий клік, коліщатко в смарт-стопках, глобальний хук `Win` / `Alt+Space`, конфлікти гарячих клавіш, введення кирилиці у пошуку й нотатках, `CursorPad` на кількох моніторах із різним DPI.
3. **Повноекранні ігри та мультимедіа (P0):** профілі автоперемикання (вкл через 3 с, повернення через 12 с), відсутність перехоплення `Win`/`Alt+Space` у borderless/fullscreen грі, реальне профілювання CPU/GPU/input latency під грою.
4. **Довгі сценарії та зміни середовища (P0/P1):** sleep/wake, Lock/Unlock Windows, підключення/відключення монітора, зміна основного монітора та масштабу DPI (100–200%), відеошпалери на 2+ моніторах, реальний Bluetooth-заряд пристроїв, реальне аудіо через WASAPI loopback.
5. **Інсталяція / Оновлення / Видалення (L5):** чистий install на Windows 10 і Windows 11, upgrade поверх веб-версії 1.4/1.5 зі збереженням `state.json` → `core.json`, uninstall без залишків прихованого taskbar.
6. **Реальний Linux (Етап 9):** X11 (KDE/GNOME/XFCE) та Wayland з `wlr-layer-shell` (KDE/Hyprland/Sway) і XWayland fallback (GNOME).
