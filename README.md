# Yamato Desktop 2.2

**2.2 · local build.** System settings expose separate switches for file search, activity and app ranking, plus history removal. Ranking is off by default. If enabled, path hashes, counts and last launch times are retained for 30 days. The activity widget tracks app names for a day. The file index stays in memory.

<div align="center">

**A native interactive desktop for Windows 10 / 11: GPU wallpapers, glassy widgets and a keyboard-first Command Center under your desktop icons — with zero browser dependencies.**

[![Version](https://img.shields.io/badge/version-2.2.0-22D3EE.svg?style=for-the-badge)](docs/RELEASE-2.2.md)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D6.svg?style=for-the-badge&logo=windows)](docs/RELEASE-2.2.md)
[![Runtime](https://img.shields.io/badge/.NET%2010-OpenGL%203.3%20%2B%20DXGI-8B5CF6.svg?style=for-the-badge)](YamatoCore.csproj)
[![License](https://img.shields.io/badge/license-GPL--3.0-2ea44f.svg?style=for-the-badge)](LICENSE)

[**Release Notes (2.2)**](docs/RELEASE-2.2.md) • [Folder Layout](#folder-layout) • [Features](#features) • [Performance](#performance) • [Build & Install](#build-from-source) • [Українською](README.uk.md)

</div>

---

## What Yamato Desktop 2.2 Is

Yamato Desktop renders live GPU wallpapers and interactive desktop widgets **behind your Windows desktop icons** (`Progman` / `WorkerW` via `OpenGL 3.3` + `DXGI` / DirectComposition), alongside an independent **Command Center** (`Quick Panel` and `Command Palette`).

**2.2** adds a workspace preview, three graphics presets and rules for schedules, power, displays, media, games and apps. Configure the **Power saver** button in Settings, check compatibility, then enable it from Overview or Quick Panel. The defaults only affect Yamato. Optional Windows 11 efficiency, ASUS via G-Helper and RTSS actions persist after exit until restored. [Release notes](docs/RELEASE-2.2.md) · [Validation and limitations](docs/validation-2.2/README.md).

Version **2.1** introduced the **Yamato Horizon** composition (a large clock anchored bottom-left, a structural widget rail top-right), a reworked Quick Panel and Command Palette, and real previews of your own photos and videos in Settings.

Unlike Yamato 1.x (`.NET Framework` + WebView2/Edge host), the native core runs as a single self-contained binary **`YamatoCore.exe`** (~12 MB). No Edge, Chrome, WebView2, Electron or system .NET installation is needed.

---

## Folder Layout

```text
YamatoDesktop/
├── src/                  Native .NET 10 C# core grouped by domain:
│   ├── Core/             Entry point, config v8, profiles, diagnostics, test runner
│   ├── Engine/           OpenGL 3.3, Canvas, Font, Media decoder, GPU shaders (Scene.cs)
│   ├── Desktop/          Grid canvas, Edit Mode, Smart Stacks, Yamato Graphite Theme
│   ├── Widgets/          14 widgets (including Pro PC monitoring & Open-Meteo weather)
│   ├── Panels/           1-min Onboarding, Settings UI, Quick Panel & Command Palette
│   ├── System/           Background telemetry, app usage, file search, platform contract
│   ├── Platform.Windows/ Win32 / DXGI / DirectComposition / IUIAutomation / PDH / SMTC
│   └── Platform.Linux/   Unix, X11/GLX, Wayland/EGL, /proc/MPRIS/UPower readers
├── wallpapers/           All 21 built-in GLSL scenes + shared shader headers
├── installer/            Windows Inno Setup 6 script, icons & Linux build/install scripts
├── docs/                 Status, benchmarks, test plan, release notes & docs/specs/
├── YamatoCore.exe        Ready-to-run native binary (built by Build.bat)
├── YamatoDesktop-2.2-Setup.exe  Windows installer (built by Build.bat)
├── YamatoCore.csproj     Single native .NET 10 project
└── Build.bat             Canonical build, test & installer script
```

---

## Features

### Living Desktop & Wallpapers Folder
- **21 built-in GLSL scenes** in [wallpapers/](wallpapers/) (`glass`, `aurora`, `silk`, `waves`, `ocean`, `dunes`, `nebula`, `blackhole`, `blaze`, `liquid`, `rain`, `bokeh`, `synth`, `lava`, `dots`, `mesh`, `eq`, `ridges`, `clouds`, `warp`, `crystal`)
- **Simple user `wallpapers/` folder (`%LOCALAPPDATA%\YamatoDesktop\wallpapers\` or portable `wallpapers\` next to `YamatoCore.exe`):** drop any `.png`, `.jpg`, `.webp`, `.bmp`, `.mp4`, `.mkv`, `.webm`, `.mov`, or custom `.glsl` file and click **Refresh** in *Settings → Wallpapers*, or pick via browser dialog (`Fill`, `Fit`, `Stretch` via Media Foundation / WIC)
- **WASAPI speaker audio reaction & spectrum visualizer (`Viz`)** — reacts to system audio output only (never microphone)

### Widgets, Pro PC Telemetry & `Yamato Graphite`
- **Yamato Graphite** design system (`#0D1118` / `#10151F`, `#22D3EE` / `#8B5CF6` cyan/violet accents, **`Lite Glass`** without GPU blur for laptops/iGPUs, `Reduced Motion`) with a monospace voice for telemetry and keycaps (`Cascadia Mono` / `Consolas`). The web version's iOS / Pixel / Nothing styles are retired in 2.1 (config v6; `core.backup-v5.json` is kept before the migration)
- **Yamato Horizon composition**: a frameless clock anchor bottom-left, the other widgets on a structural rail; widgets move only in Edit Mode
- **14 widgets** with dedicated card settings (`⚙`), size badges, Smart Stacks, **Edit Mode (`F2` / `Ctrl+Alt+E`)**, live resize indicator, **Clean Desktop** hide toggle, and undo toast
- **Pro PC Monitor (`Pc`, zero-admin telemetry)**: 5 responsive sizes (`1×1`..`4×2`) + `520×480` Peek dashboard powered directly by native Windows APIs (`NtQuerySystemInformation`, `CallNtPowerInformation`, `GetPerformanceInfo`, DXGI VRAM, PDH GPU 3D/Video/Copy & PhysicalDisk I/O, `NetworkInterface`, `DriveInfo`) — showing per-core CPU bars & MHz, 60-sample rolling sparklines, VRAM/engines, Disk R/W MB/s & drives, Network ↓/↑ MB/s, and Top-5 CPU/RAM processes

### Independent Command Center
- **Command Palette (`Ctrl+Alt+Y`, `620×480 dp`)**: *All / Commands / Apps / Files* tabs, search apps (ranked by usage), files, settings and quick actions, `=` calculator (`+`, `-`, `*`, `/`, `%`, `^`), `+` quick task, clipboard paste (`Ctrl+V`), conflict detection and optional (`opt-in`) `Alt+Space`. Tasks, reminders and the note open from here
- **Quick Panel** (`400×590 dp`, system tray click or customizable hotkey): live header, 5-slot profile rail (`AutoHold`), desktop actions, PC state, glass quality, active SMTC media card, master volume & audio output device picker
- **Contextual Profiles**: automatic switching by fullscreen game or active `.exe` with 3 s / 12 s anti-flicker guard, `AutoHold` lock, profile duplication, and switch history log

### 1-Minute Onboarding, Settings & Recovery
- **Settings (`940×640 dp`)**: Home overview with 4 quick presets (*Balance*, *Productivity*, *Minimal*, *Gaming + Monitor*), live inline Settings search with auto-scroll & focus highlight, **Simple / Expert** mode switch, real thumbnails of every scene and of your own photos/videos in *Wallpapers*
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

Manual update checks and downloads contact GitHub Releases. Other network requests occur when you use Weather city search/forecast (`geocoding-api.open-meteo.com`, `api.open-meteo.com`) or explicitly opt into IP location (`ipwho.is`, falling back to `ipapi.co`). The `--sys` diagnostic never locates by IP and touches the network only with `--net` (a forecast for a fixed city).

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
:: Build YamatoCore.exe + YamatoDesktop-2.2-Setup.exe right in root + run all L1/L2 tests:
Build.bat

:: Build YamatoCore.exe only (skip installer / tests):
Build.bat --skip-tests --no-setup
```

Build outputs are written directly to the root folder (`YamatoDesktop\`):
- `YamatoCore.exe` (self-contained single-file Windows x64 executable)
- `YamatoDesktop-2.2-Setup.exe` (when Inno Setup 6 is installed)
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
