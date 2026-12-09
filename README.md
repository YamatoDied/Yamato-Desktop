# Yamato Desktop 2.0

<div align="center">

**A native interactive desktop for Windows 10 / 11: GPU wallpapers, glassy widgets and a keyboard-first Command Center under your desktop icons — with zero browser dependencies.**

[![Version](https://img.shields.io/badge/version-2.0.0--rc1-22D3EE.svg?style=for-the-badge)](RELEASE-2.0.md)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D6.svg?style=for-the-badge&logo=windows)](RELEASE-2.0.md)
[![Runtime](https://img.shields.io/badge/.NET%2010-OpenGL%203.3%20%2B%20DXGI-8B5CF6.svg?style=for-the-badge)](native/YamatoCore.csproj)
[![License](https://img.shields.io/badge/license-GPL--3.0-2ea44f.svg?style=for-the-badge)](LICENSE)

[**Release Notes (2.0 RC1)**](RELEASE-2.0.md) • [Features](#features) • [Performance](#performance) • [Build & Install](#build-from-source) • [Privacy & Shell Safety](#privacy-and-windows-shell-safety) • [Українською](README.uk.md)

</div>

---

## What Yamato Desktop 2.0 Is

Yamato Desktop renders live GPU wallpapers and interactive desktop widgets **behind your Windows desktop icons** (`Progman` / `WorkerW` via `OpenGL 3.3` + `DXGI` / DirectComposition), alongside an independent **Command Center** (`Quick Panel` and `Command Palette`).

Unlike Yamato 1.x (`.NET Framework` + WebView2/Edge host), Yamato 2.0 runs as a single self-contained native binary **`YamatoCore.exe`** (~15 MB). No Edge, Chrome, WebView2, Electron or system .NET installation is needed.

---

## Features

### Living Desktop & Wallpapers
- **21 built-in GLSL scenes** embedded directly in `YamatoCore.exe` (`glass`, `aurora`, `silk`, `waves`, `ocean`, `dunes`, `nebula`, `blackhole`, `blaze`, `liquid`, `rain`, `bokeh`, `synth`, `lava`, `dots`, `mesh`, `eq`, `ridges`, `clouds`, `warp`, `crystal`)
- **Own picture or video** (`Fill`, `Fit`, `Stretch` via Windows Media Foundation / WIC), per-scene Speed / Brightness / Saturation / Dim controls, optional multi-monitor independent scenes
- **WASAPI speaker audio reaction & spectrum visualizer (`Viz`)** — reacts to system audio output only (never microphone)

### Widgets & Canvas (`Yamato Graphite`)
- **Yamato Graphite** design system (`#0D1118` / `#10151F`, cyan/violet accents, `Lite Glass` without GPU blur for laptops/iGPUs, `Reduced Motion`), plus compatibility presets (`iOS`, `Pixel`, `Nothing`)
- **14 widgets**: Big Clock (10 designs + Ukrainian/English words), Analog Clock, Calendar, Media Player (Windows SMTC cover & controls), PC Monitor (CPU/GPU/RAM/Disk & temps), Batteries (laptop + Bluetooth via `cfgmgr32`), Weather (Open-Meteo), Focus Timer, Tasks, Reminders, Sticky Note, Calculator, App Activity, Day/Year Progress
- **Smart Stacks** with wheel scrolling, explicit **Edit Mode (`Ctrl+Alt+E`)**, **Clean Desktop** hide toggle without losing layout, and undo toast

### Independent Command Center
- **Command Palette (`Ctrl+Alt+Y`)**: search apps (ranked by usage), files, settings, quick actions and live inline calculator, with conflict detection and optional (`opt-in`) `Alt+Space`
- **Quick Panel** (system tray click or customizable hotkey): switch contextual profiles (`AutoHold`), desktop actions, active SMTC media card, master volume & audio output device picker
- **Contextual Profiles**: automatic switching by fullscreen game or active `.exe` with 3 s / 12 s anti-flicker guard, `AutoHold` lock, profile duplication, and switch history log

### Settings, Onboarding & Recovery
- **Settings (`940×640 dp`)**: Home overview with 3 quick presets (*Balance*, *Productivity*, *Clean desktop*), live inline Settings search (UA/EN/hotkeys), **Simple / Expert** mode switch
- **2-step Onboarding**: automatic language detection (Ukrainian / English), safe shell guarantees, starting preset + `Lite Glass` toggle, and manual weather city picker (zero accounts, no telemetry)
- **Reliability**: `Safe Mode` (`--safe` or automatic after ≥ 2 startup crashes via `boot.lock`), `--guard` Windows Shell recovery, automatic pause on OS Sleep / Lock (`Win+L`), DXGI device-lost recovery, and privacy-safe diagnostic export

---

## Privacy and Windows Shell Safety

Yamato 2.0 leaves standard Windows behaviour intact by default:
- **Standard Windows Taskbar** and desktop icons remain visible (`Dock` and `Top Bar` are disabled by default).
- **`Win` key** always opens standard Windows Start (`WinKeyOptIn = false` by default).
- **`Alt+Space`** is untouched by default (`AltSpaceOptIn = false`; default Command Palette hotkey is `Ctrl+Alt+Y`).
- **IP geolocation is disabled by default** (`IpGeoConsent = false`) — Weather uses manual city search/selection unless you opt in.
- **Zero hotkey hooks in fullscreen apps/games** (`FullInFront()` bypass + automatic 30 FPS cap on background monitors).
- **Diagnostics without PII**: Crash and system reports redact user/machine paths and exclude notes, tasks, reminders, weather city, media paths, and pinned apps.

Network requests occur only when you use Weather city search/forecast (`geocoding-api.open-meteo.com`, `api.open-meteo.com`) or explicitly opt into IP location (`ipwho.is`).

---

## Performance

Offscreen OpenGL 3.3 benchmark (`YamatoCore.exe --bench`) measured on **Windows 11 · Intel(R) Iris(R) Xe Graphics @ 1080p** (full methodology and numbers in [docs/PERFORMANCE_REPORT_2.0.md](docs/PERFORMANCE_REPORT_2.0.md)):

| Scenario | Full Graphite (avg / p95) | Lite Glass (avg / p95) |
|---|---:|---:|
| Clean desktop (1080p, clock) | 15.10 / 18.98 ms | 14.32 / 17.27 ms |
| Typical desktop (1080p, 5 widgets) | 13.80 / 16.48 ms | **4.94 / 5.58 ms** |
| Control Center (QuickPanel + desktop) | 11.04 / 12.61 ms | **5.43 / 6.12 ms** |
| Dual monitor (1080p@60 + 1080p@144) | 17.47 / 18.89 ms | **9.02 / 10.05 ms** |
| 4K HiDPI (3840×2160 @ 200% DPI) | 18.68 / 19.92 ms | **8.70 / 9.17 ms** |
| 400-frame stability soak (f200→f400 delta) | **-3 / -3 MB (h0)** | **-3 / -4 MB (h0)** |

When windows cover a monitor or Windows enters Sleep / Lock, Yamato suspends rendering and background polling cleanly (`0 FPS`).

---

## Build from Source

**Prerequisites (Windows x64):** [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (plus optional [Inno Setup 6](https://jrsoftware.org/isinfo.php) to compile the installer).

```cmd
:: Canonical staging build + headless verification tests (does not touch running Yamato):
build-native.bat

:: Build YamatoCore.exe + staging installer (YamatoDesktop-2.0-Setup.exe) + SHA256SUMS.txt:
build-native.bat setup

:: Build without running headless tests:
native\build.bat --skip-tests
```

Staging outputs are written to `native\out\staging\`:
- `win-x64\YamatoCore.exe` (self-contained single-file Windows x64 executable)
- `YamatoDesktop-2.0-Setup.exe` (when built with `setup`)
- `SHA256SUMS.txt`

CLI diagnostic/test flags: `--safe`, `--sys`, `--text`, `--test-config`, `--test-desk`, `--test-shell`, `--test-panel`, `--test-rel`, `--shot <dir>`, `--desk <dir> [--lite]`, `--bench <dir> [--lite]`.

---

## Linux Status (Stage 9 — Cross-Compiled & L1 Verified; Live Linux L4 Pending)

- **Hardened & tested offline:** `X11.cs` (`MonitorSig`, `FullFront()`, `Xft.dpi` / `GDK_SCALE`, `Dispose`), `Wayland.cs` (`MonitorSig`, EGL/xkb cleanup), `Unix.cs` (`Tab`/`PgUp`/`PgDn`/UTF-32 keymap, IPC socket & escaped XDG autostart), `LinuxSys.cs`, and honest Linux feature disclosures in `Controls` / `Onboarding`.
- **Packaging & scripts:** `native/build.sh`, `native/install-linux.sh`, and `native/uninstall-linux.sh` produce/install single-file Linux staging artifacts (and optional AppImage).
- **Verified offline (no WSL/Docker on this Windows build host):** `.NET 10` `linux-x64` self-contained single-file ELF compiles and publishes with `0` errors (`17 619 246 B`), and Linux logic tests pass `--text` (**17/17 OK**, part of **84/84** L1 checks). **Live X11/Wayland desktop (L4) testing is pending on a real Linux machine/VM.**

See [docs/LINUX_COMPATIBILITY_2.0.md](docs/LINUX_COMPATIBILITY_2.0.md) for the compositor compatibility matrix, dependencies, and real Linux verification steps.

---

## Project Documentation & Legacy Files

- [RELEASE-2.0.md](RELEASE-2.0.md) — Release candidate notes, verified L1–L5 checks & SHA-256 sums
- [docs/FEATURE_STATUS_2.0.md](docs/FEATURE_STATUS_2.0.md) — Feature verification matrix
- [docs/LINUX_COMPATIBILITY_2.0.md](docs/LINUX_COMPATIBILITY_2.0.md) — Linux compositor matrix, dependencies & verification guide
- [docs/TEST_PLAN_2.0.md](docs/TEST_PLAN_2.0.md) — Automated L0–L3 tests & manual L4/L5 checklist
- [docs/KNOWN_ISSUES_2.0.md](docs/KNOWN_ISSUES_2.0.md) — Honest limitations & open hardware checks
- Legacy 1.x web-host files (`YamatoHost.cs`, `app/`, `Build.bat`) remain in the repo solely as archive reference and are **not** included in Yamato 2.0 staging builds or installers. Installing 2.0 cleanly upgrades 1.4/1.5 while migrating `state.json` → `core.json` in `%LOCALAPPDATA%\YamatoDesktop`.

## License

Free and open source under the [GNU GPL v3.0](LICENSE). Created by **YamatoDied**.
