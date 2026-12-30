# Yamato Desktop 2.7

**New in 2.7.** Tasks and reminders can be edited, dragged, starred and brought back after a deletion. When a new version is out, a plate on the desktop and the settings tell you. [What is new](docs/RELEASE-2.7.md).

**Since 2.6.** 47 dark wallpapers with an eye made of lines of code: 22 from Naruto and Boruto, 16 from other anime (Denji, Makima, Gojo, Kaneki, Lelouch and more) and 9 others. Each one follows the cursor, blinks, looks around, and its pupil shrinks when you click on it. Hold the button and the iris spins. Glass widgets like on an iPhone, and a Code style that makes them look like a terminal. A right click on a widget now holds its settings. 34 presets, 8 redrawn wallpapers and two more clock faces. [What is new](docs/RELEASE-2.6.md).

**History and ranking.** System settings expose separate switches for file search, activity and app ranking, plus history removal. Ranking is off by default. If enabled, path hashes, counts and last launch times are retained for 30 days. The activity widget tracks app names for a day. The file index stays in memory.

<div align="center">

**A native interactive desktop for Windows 10 / 11: GPU wallpapers, glassy widgets and a keyboard-first Command Center under your desktop icons — one native program, not a web page.**

[![Version](https://img.shields.io/badge/version-2.7.0-22D3EE.svg?style=for-the-badge)](docs/RELEASE-2.7.md)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D6.svg?style=for-the-badge&logo=windows)](docs/RELEASE-2.7.md)
[![Runtime](https://img.shields.io/badge/.NET%2010-OpenGL%203.3%20%2B%20DXGI-8B5CF6.svg?style=for-the-badge)](YamatoCore.csproj)
[![License](https://img.shields.io/badge/license-GPL--3.0-2ea44f.svg?style=for-the-badge)](LICENSE)

[**Release Notes (2.7)**](docs/RELEASE-2.7.md) • [Folder Layout](#folder-layout) • [Features](#features) • [Performance](#performance) • [Build & Install](#build-from-source) • [Українською](README.uk.md)

</div>

---

<div align="center">

| Any YouTube video as the wallpaper | A search for everything |
|---|---|
| ![Yamato Desktop with a YouTube video behind the clock and the PC monitor](docs/images-2.4/youtube.jpg) | ![The search with programs and open windows](docs/images-2.4/search.jpg) |
| ![Preset with a torii at sunset, a dial and a calendar](docs/images-2.4/kyoto.jpg) | ![Preset with a black hole and the big PC monitor](docs/images-2.4/monitor.jpg) |

<sub>Video in the first picture: Big Buck Bunny, © Blender Foundation, CC BY 3.0. Names and numbers in the others are made up.</sub>

</div>

---

## What Yamato Desktop 2.7 Is

Yamato Desktop renders live GPU wallpapers and interactive desktop widgets **behind your Windows desktop icons** (`Progman` / `WorkerW` via `OpenGL 3.3` + `DXGI` / DirectComposition), alongside an independent **Command Center** (`Quick Panel` and `Command Palette`).

Open **Presets** in the sidebar, preview a card, browse with ← → and select Apply preset. Return to an earlier layout through My desktops. [Presets and clocks](docs/RELEASE-2.3.md) · [Power saver and automation](docs/RELEASE-2.2.md) · [Validation](docs/validation-2.3/README.md).

Version **2.1** introduced the **Yamato Horizon** composition (a large clock anchored bottom-left, a structural widget rail top-right), a reworked Quick Panel and Command Palette, and real previews of your own photos and videos in Settings.

Unlike Yamato 1.x (`.NET Framework` + WebView2/Edge host), the native core runs as a single self-contained binary **`YamatoCore.exe`** (~12 MB). No Edge, Chrome, Electron or system .NET installation is needed. Only a YouTube wallpaper and the AI chat use the WebView2 that is part of Windows 11; nothing of it is loaded until you open one of them.

---

## Folder Layout

```text
YamatoDesktop/
├── src/                  Native .NET 10 C# core grouped by domain:
│   ├── Core/             Entry point, config v8, profiles, diagnostics, test runner
│   ├── Engine/           OpenGL 3.3, Canvas, Font, Media decoder, GPU shaders (Scene.cs)
│   ├── Desktop/          Grid canvas, Edit Mode, Smart Stacks, Yamato Graphite Theme
│   ├── Widgets/          15 widgets (including Pro PC monitoring & Open-Meteo weather)
│   ├── Panels/           1-min Onboarding, Settings UI, Quick Panel & Command Palette
│   ├── System/           Background telemetry, app usage, file search, platform contract
│   ├── Platform.Windows/ Win32 / DXGI / DirectComposition / IUIAutomation / PDH / SMTC
│   └── Platform.Linux/   Unix, X11/GLX, Wayland/EGL, /proc/MPRIS/UPower readers
├── wallpapers/           All 105 built-in GLSL scenes + shared shader headers
├── installer/            Windows Inno Setup 6 script, icons & Linux build/install scripts
├── docs/                 Status, benchmarks, test plan, release notes & docs/specs/
├── YamatoCore.exe        Ready-to-run native binary (built by Build.bat)
├── YamatoDesktop-2.7-Setup.exe  Windows installer (built by Build.bat)
├── YamatoCore.csproj     Single native .NET 10 project
└── Build.bat             Canonical build, test & installer script
```

---

## Features

### Living Desktop & Wallpapers Folder
- **105 live scenes** in the [GLSL collection](wallpapers/). Browse nature, city, space, design and eyes, filter by colour or build a favourites list. 47 of them are different eyes made of lines of code that follow the cursor.
- **Simple user `wallpapers/` folder (`%LOCALAPPDATA%\YamatoDesktop\wallpapers\` or portable `wallpapers\` next to `YamatoCore.exe`):** drop any `.png`, `.jpg`, `.webp`, `.bmp`, `.mp4`, `.mkv`, `.webm`, `.mov`, or custom `.glsl` file and click **Refresh** in *Settings → Wallpapers*, or pick via browser dialog (`Fill`, `Fit`, `Stretch` via Media Foundation / WIC)
- **YouTube video as the wallpaper:** *Settings → Wallpapers → Find a video* or *Paste a link*, or type `youtube rain` in the search. The official embedded player starts without sound and captions; both can be turned on in the same place. The video is not saved to disk, so an advertisement can appear.
- **WASAPI speaker audio reaction & spectrum visualizer (`Viz`)** — reacts to system audio output only (never microphone)

### Widgets, Pro PC Telemetry & `Yamato Graphite`
- **Yamato Graphite** design system (`#0D1118` / `#10151F`, `#22D3EE` / `#8B5CF6` cyan/violet accents, **`Lite Glass`** without GPU blur for laptops/iGPUs, `Reduced Motion`) with a monospace voice for telemetry and keycaps (`Cascadia Mono` / `Consolas`). The web version's iOS / Pixel / Nothing styles are retired in 2.1 (config v6; `core.backup-v5.json` is kept before the migration)
- **Glass style** (*Settings → Widgets → How they look*): clear cards that bend the wallpaper under them. One widget can have a style of its own (right click on it).
- **Code style** (same place): black cards with a thin frame, mono letters and square corners for the widgets. The accent comes from the wallpaper. Windows, menus and search have a style of their own in *Settings → Appearance*.
- **34 presets** with distinct layouts: anime eyes, space, nature, work, quiet time and games. **View desktop** at the top of Settings folds the window into a small bar. Choose one of 20 faces, adjust the size, position and time format in Clock.
- **15 widgets** support direct dragging. Drag the bottom-right corner to pick a size or to make the whole widget bigger, with its text and buttons. The buttons and the highlight show while the settings window is open; "With Ctrl", "Only while editing" or "Always" can be chosen in *Settings → Widgets*. Locked widgets stay in place. With two or more screens, the screen icon above a widget moves it to the next one, and a right click can put it on all of them. `F2` or `Ctrl+Alt+E` shows the grid and resize handles.
- **Three sizes**: all widgets (80–200 %), the windows, menus and buttons of the program (80–175 %), and one widget (75–250 %).
- **AI limits**: pick ChatGPT, Claude, Gemini, Copilot, Grok, DeepSeek or Perplexity and which limits to show (3 h, 5 h, day, week, month, or several at once). You type how much is used, because the services do not share it with other programs. Yamato counts down to the reset. A click on a name opens the official site in a small window.
- **Undo** reverts the last change. **Save** keeps the change and closes the bar. Automatic saving remains enabled.
- **Power saver → Built-in display · 60 Hz** on Windows. Selected by default on compatible laptops. Press Enable to lower the refresh rate at the current resolution. Restore brings back the previous rate unless it changed manually. Wallpaper and game FPS limits are independent.
- **Pro PC Monitor (`Pc`, zero-admin telemetry)**: 5 responsive sizes (`1×1`..`4×2`) + `520×480` Peek dashboard powered directly by native Windows APIs (`NtQuerySystemInformation`, `CallNtPowerInformation`, `GetPerformanceInfo`, DXGI VRAM, PDH GPU 3D/Video/Copy & PhysicalDisk I/O, `NetworkInterface`, `DriveInfo`) — showing per-core CPU bars & MHz, 60-sample rolling sparklines, VRAM/engines, Disk R/W MB/s & drives, Network ↓/↑ MB/s, and Top-5 CPU/RAM processes

### Independent Command Center
- **Command Palette (`Ctrl+Alt+Y`, `620×480 dp`)**: *All / Commands / Apps / Files* tabs, search apps, open windows, projects, files, settings and quick actions, also typed in the wrong keyboard layout or by first letters (`vsc`), `Ctrl+Enter` for a terminal in a project or the folder of a file, web search as the last row, `=` calculator (`+`, `-`, `*`, `/`, `%`, `^`), `+` quick task, clipboard paste (`Ctrl+V`), conflict detection and `Alt+Space` as a choice in Controls. Tasks, reminders and the note open from here
- **Quick Panel** (`400×590 dp`, system tray click or customizable hotkey): live header, 5-slot profile rail (`AutoHold`), desktop actions, PC state, glass quality, active SMTC media card, master volume & audio output device picker
- **Contextual Profiles**: automatic switching by fullscreen game or active `.exe` with 3 s / 12 s anti-flicker guard, `AutoHold` lock, profile duplication, and switch history log

### 1-Minute Onboarding, Settings & Recovery
- **Settings** lets you search presets by name, preview them before applying and keep your versions in My desktops. Open Wallpapers → Adjust wallpaper for rotation and dimming.
- **2-step Onboarding**: instant top `UA | EN` toggle + 4 visual 1-click presets on Step 1; 4 live shader previews + custom file / `wallpapers/` folder + 8 localized quick cities + weather search (`IpGeoConsent = false`) + Autostart & `Lite Glass` on Step 2
- **Reliability**: `Safe Mode` (`--safe` or automatic after ≥ 2 startup crashes via `boot.lock`), `--guard` Windows Shell cleanup, automatic pause on OS Sleep / Lock (`Win+L`), DXGI device-lost recovery, and privacy-safe diagnostic export

---

## Privacy and Windows Shell Safety

Yamato leaves standard Windows behaviour intact:
- **Standard Windows Taskbar** and desktop icons remain visible (Dock and Top Bar have been removed cleanly).
- **`Win` key** opens standard Windows Start (`WinKeyOptIn = false` by default).
- **`Alt+Space`** is untouched by default (`AltSpaceOptIn = false`; default Command Palette hotkey is `Ctrl+Alt+Y`).
- **IP geolocation is disabled by default** (`IpGeoConsent = false`) — Weather uses manual city search/selection unless you opt in.
- **Zero hotkey hooks in fullscreen apps/games** (`FullInFront()` bypass + automatic 30 FPS cap on background monitors).
- **Diagnostics without PII**: Crash and system reports redact user/machine paths and exclude notes, tasks, reminders, weather city, media paths, and pinned apps.

The "Search Google" row hands your text to the browser only when you choose it. After the start and twice a day the program asks GitHub Releases whether there is a new version; the request carries only the name and the version of Yamato. *Settings → System → Tell me about new versions* turns it off. Nothing is downloaded before you click. Other network requests occur when you use Weather city search/forecast (`geocoding-api.open-meteo.com`, `api.open-meteo.com`) choose a YouTube video (`youtube.com`, `youtube-nocookie.com` and the Google addresses they use; cookies stay in `%LOCALAPPDATA%\YamatoDesktop\web`), open an AI chat (the site of that service and its sign-in pages, cookies in the same folder), or explicitly opt into IP location (`ipwho.is`, falling back to `ipapi.co`). The `--sys` diagnostic never locates by IP and touches the network only with `--net` (a forecast for a fixed city).

---

## Performance

Offscreen OpenGL 3.3 benchmark (`YamatoCore.exe --bench`, full numbers and hardware profiles in [docs/PERFORMANCE_REPORT_2.0.md](docs/PERFORMANCE_REPORT_2.0.md)). The table was measured on 2.0; 2.1 averages **1.15 ms** (`Full`) / **0.99 ms** (`Lite`) per 1080p frame on the RTX 3050, Iris Xe not yet re-measured:

| Scenario | Iris Xe (`Full` / `Lite`) | RTX 3050 Laptop (`Full` / `Lite`) |
|---|---:|---:|
| Clean desktop (1080p, clock) | 15.10 / 14.32 ms | **0.97 / 0.77 ms** |
| Typical desktop (1080p, 5 widgets) | 13.80 / 4.94 ms | **1.06 / 0.87 ms** |
| Control Center (QuickPanel + desktop) | 11.04 / 5.43 ms | **1.34 / 1.34 ms** |
| Dual monitor (1080p@60 + 1080p@144) | 17.47 / 9.02 ms | **1.53 / 1.34 ms** |
| 4K HiDPI (3840×2160 @ 200% DPI) | 18.68 / 8.70 ms | **1.48 / 1.26 ms** |
| 400-frame stability soak (`f200→f400`, `glErr 0`) | `-3 / -3` MB (h0) | **`-11 / -1` MB (`h0`)** |

When windows cover a monitor or Windows enters Sleep / Lock, Yamato suspends rendering and background polling cleanly (`0 FPS`).

---

## Build from Source

**Prerequisites (Windows x64):** [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (plus optional [Inno Setup 6](https://jrsoftware.org/isinfo.php) to compile the installer).

```cmd
:: Build YamatoCore.exe + YamatoDesktop-2.7-Setup.exe right in root + run all L1/L2 tests:
Build.bat

:: Build YamatoCore.exe only (skip installer / tests):
Build.bat --skip-tests --no-setup
```

Build outputs are written directly to the root folder (`YamatoDesktop\`):
- `YamatoCore.exe` (self-contained single-file Windows x64 executable)
- `YamatoDesktop-2.7-Setup.exe` (when Inno Setup 6 is installed)
- `docs\SHA256SUMS.txt` (SHA-256 checksums in `sha256sum -c` format)

The version lives in one place, `<Version>` in [YamatoCore.csproj](YamatoCore.csproj) (plus `assemblyIdentity` in `app.manifest`); the installer and `build-linux.sh` read it from there.

CLI diagnostic flags: `--safe`, `--sys [--net]`, `--shot <dir>`, `--bench <dir> [--lite]`, `--update-check` (one request to GitHub Releases).
The self-test suites (`--text`, `--test-config`, `--test-desk`, `--test-shell`, `--test-panel`, `--test-rel`) and `--desk <dir> [--lite]` are only in the **test build** that `Build.bat` makes in `%TEMP%\YamatoDesktop\publish-tests` (`-p:YamatoTests=true`); the `YamatoCore.exe` people install does not carry them.
CI: [.github/workflows/ci.yml](.github/workflows/ci.yml) runs the same checks on Windows and on Ubuntu (Xvfb + Mesa). Release steps: [docs/RELEASE_CHECKLIST.md](docs/RELEASE_CHECKLIST.md).

---

## Linux Status (Stage 9 — Cross-Compiled & L1 Verified; Live Linux L4 Pending)

- **Hardened & tested offline:** `X11.cs` (`MonitorSig`, `FullFront()`, `Xft.dpi` / `GDK_SCALE`, `Dispose`), `Wayland.cs` (`MonitorSig`, EGL/xkb cleanup), `Unix.cs` (`Tab`/`PgUp`/`PgDn`/UTF-32 keymap, IPC socket & escaped XDG autostart), `LinuxSys.cs`, and honest Linux feature disclosures in `Controls` / `Onboarding`.
- **Packaging & scripts:** `installer/build-linux.sh`, `installer/install-linux.sh`, and `installer/uninstall-linux.sh` produce/install single-file Linux staging artifacts (and optional AppImage) into `out/`.
- **Verified offline (no WSL/Docker on this Windows build host):** `.NET 10` `linux-x64` self-contained single-file ELF compiles and publishes with `0` errors (`17 619 246 B`), and Linux logic tests pass `--text` (**17/17 OK**, part of **84/84** L1 checks). **Live X11/Wayland desktop (L4) testing is pending on a real Linux machine/VM.**

See [docs/LINUX_COMPATIBILITY_2.0.md](docs/LINUX_COMPATIBILITY_2.0.md) for the compositor compatibility matrix, dependencies, and real Linux verification steps.

---

## Project Documentation

- [docs/RELEASE-2.7.md](docs/RELEASE-2.7.md) — Release notes for 2.7
- [docs/RELEASE-2.4.md](docs/RELEASE-2.4.md) — Release notes for 2.4
- [docs/RELEASE-2.1.md](docs/RELEASE-2.1.md) — Release notes for 2.1
- [docs/RELEASE-2.0.md](docs/RELEASE-2.0.md) — Release notes for 2.0 RC1, verified L0–L5 checks
- [docs/FEATURE_STATUS_2.0.md](docs/FEATURE_STATUS_2.0.md) — Feature verification matrix
- [docs/PERFORMANCE_REPORT_2.0.md](docs/PERFORMANCE_REPORT_2.0.md) — Full Iris Xe & RTX 3050 benchmark tables
- [docs/LINUX_COMPATIBILITY_2.0.md](docs/LINUX_COMPATIBILITY_2.0.md) — Linux compositor matrix, dependencies & verification guide
- [docs/TEST_PLAN_2.0.md](docs/TEST_PLAN_2.0.md) — Automated L0–L3 tests & manual L4/L5 checklist
- [docs/KNOWN_ISSUES_2.0.md](docs/KNOWN_ISSUES_2.0.md) — Honest limitations & open hardware checks
- [docs/specs/](docs/specs/) — Architectural & design specifications (Stage 0–2)
- Legacy 1.x web-host (`app/`, `YamatoHost.cs`, `YamatoDesktop.exe`) has been **completely removed**. Installing over 1.4/1.5 upgrades cleanly while migrating `state.json` → `core.json` in `%LOCALAPPDATA%\YamatoDesktop`.

## License

Free and open source under the [GNU GPL v3.0](LICENSE). Created by **YamatoDied**.
