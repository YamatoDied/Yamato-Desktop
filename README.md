# Yamato Desktop

<div align="center">

**A living desktop for Windows 10 / 11 (and Linux, beta): animated wallpapers, glassy widgets, a media hub and notes, right under your desktop icons.**

[![Release](https://img.shields.io/github/v/release/YamatoDied/Yamato-Desktop?style=for-the-badge&label=release)](https://github.com/YamatoDied/Yamato-Desktop/releases/latest)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6.svg?style=for-the-badge&logo=windows)](https://github.com/YamatoDied/Yamato-Desktop/releases/latest)
[![Size](https://img.shields.io/badge/installer-~3%20MB-8a5cf6.svg?style=for-the-badge)](https://github.com/YamatoDied/Yamato-Desktop/releases/latest)
[![License](https://img.shields.io/badge/license-GPL--3.0-2ea44f.svg?style=for-the-badge)](LICENSE)
[![Donate](https://img.shields.io/badge/support-donatik-ff7eb6.svg?style=for-the-badge)](https://yamatodied.donatik.ua)

[**Download**](https://github.com/YamatoDied/Yamato-Desktop/releases/latest) • [Features](#features) • [Install](#install) • [Linux](#linux-beta) • [Privacy](#privacy) • [Українською](README.uk.md)

</div>

![Yamato Desktop: aurora wallpaper with snow piling up on the widgets](docs/screenshot-snow.jpg)

---

## What it is

Yamato Desktop puts an interactive page **under your desktop icons** (the same layer Windows uses for the wallpaper). Your icons stay where they are, and behind them you get live wallpapers and widgets you can actually click.

It is a small native host written in C# (.NET Framework, already part of Windows) plus a WebView2 page. No Electron, no heavy runtime: the installer is about 3 MB.

## Features

**Wallpapers**
- 216 built-in live wallpapers and 48 colour palettes; only a handful redraw every frame, the rest are almost free for your GPU
- Your own photo, GIF or video as the wallpaper
- **Wallpaper Engine wallpapers**: finds your Steam library (video and web wallpapers work, with their settings and audio spectrum)
- **YouTube video as a wallpaper**: paste a link, pick the quality
- Snow on the desktop, with drifts that pile up on top of the widgets

**Widgets**
- Digital and analog clocks (28 + 12 designs), date, year progress
- Notes with formatting, tasks with repeats, timer, calculator, weather, battery (incl. Bluetooth devices and phones over USB), CPU / GPU / RAM / disk
- **Media hub**: what is playing on Windows (Spotify, YouTube, any app) with cover art and controls, plus your own playlists
- **Widget workshop**: build your own widgets from blocks or code, with templates; imported widgets start with no permissions

**Comfort**
- Quick start on first launch: a few questions and a ready layout
- "Lost?" button: search every setting in plain words
- Multi-monitor support, per-monitor pause, automatic pause under full-screen apps and games
- Ukrainian and English interface
- Optional AI assistant (local Ollama, or your own Gemini / Groq / OpenAI key)

![Clock, notes, media player, progress and system widgets on a live aurora wallpaper](docs/screenshot-aurora.jpg)

## Install

1. Download **`YamatoDesktop-Release-1.4-Setup.exe`** from the [latest release](https://github.com/YamatoDied/Yamato-Desktop/releases/latest) and run it. No admin rights needed.
2. Or download **`YD_Release_1.4.zip`**, unzip it anywhere and double-click **`Build.bat`**: Windows' own compiler builds the exe in a few seconds.

Updates arrive inside the app (Edit → Layout → Update); every update is checked with SHA-256 before it is installed.

**Requirements:** Windows 10 (1903+) or 11, Microsoft Edge WebView2 (preinstalled on Windows 11), .NET Framework 4 (part of Windows).

**Hotkeys:** `Ctrl + Alt + E` edit mode · `Ctrl + Alt + A` AI assistant · `Ctrl + Z` undo · `Shift + drag` snap to grid.

## Linux (beta, testers wanted)

The same page runs on Linux with a small Python host and a Qt6 WebEngine window that sits under your other windows. The host supports media (MPRIS), audio spectrum (PipeWire / PulseAudio), battery (UPower), global hotkeys, Wallpaper Engine import and YouTube wallpapers.

**Honest status:** the host has automated tests (including a real X11 session in Xvfb), but the app has **not been tried on a real Linux desktop yet**. If you run it, please [open an issue](https://github.com/YamatoDied/Yamato-Desktop/issues) with your distro, desktop (KDE / GNOME / ...) and what worked or broke: it helps a lot.

```bash
# unzip YD_Release_1.4.zip, then:
bash linux/install.sh      # detects Arch/Manjaro, Debian/Ubuntu/Mint, Fedora, openSUSE
linux/yamato-desktop       # or "Yamato Desktop" in your app menu
```

It was written with **KDE Plasma (X11 / XWayland)** in mind; GNOME, XFCE and Cinnamon should work too. If the window does not start, `linux/yamato-desktop --diag` prints what is missing, and `--browser` runs it in Firefox / Chromium instead. Details: [`linux/README-LINUX.md`](linux/README-LINUX.md) (Ukrainian).

## Privacy

Nothing is sent anywhere unless you turn the matching feature on, and the first screen lists every address the app may contact:
GitHub (updates; yt-dlp and FFmpeg for YouTube wallpapers), YouTube / Spotify / SoundCloud (titles and covers in the media hub), Open-Meteo and ipapi.co (weather), dl.google.com (Android platform-tools, only for phone battery over USB).

The local web server listens on `127.0.0.1` only and rejects requests from web pages. Third-party web wallpapers run in an isolated frame with no access to the app.

## Build from source

```cmd
Build.bat          :: builds YamatoDesktop.exe and starts it
Build.bat setup    :: also builds the installer (Inno Setup 6)
```

No Visual Studio needed. Developer notes are in [`DEV-NOTES.md`](DEV-NOTES.md) (Ukrainian), version rules in [`extras/VERSIONING.md`](extras/VERSIONING.md).

## License and how it was made

Free and open source under the [GNU GPL v3.0](LICENSE): you can use, study, change and share it, and anything built from this code must stay open under the same license.

Made by **YamatoDied**. Honest disclosure: the code was written with AI assistance (AI vibe-coded); the idea, design, testing and direction are mine.

## Feedback and support

Found a bug or have an idea? [Open an issue](https://github.com/YamatoDied/Yamato-Desktop/issues). Tested so far on a small number of PCs, so reports from other setups help a lot.

Yamato Desktop is free. If you like it, you can support the author here: **[yamatodied.donatik.ua](https://yamatodied.donatik.ua)** (the same link is in the app, Edit → About).

<div align="center">
Made in Ukraine by YamatoDied
</div>
