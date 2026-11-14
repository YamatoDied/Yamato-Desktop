#!/usr/bin/env bash
# Yamato Desktop installer for Linux (Arch/Manjaro, Debian/Ubuntu/Mint, Fedora, openSUSE; other distros: python part only).
#   install.sh          asks before using sudo for system libraries
#   install.sh --yes    installs system libraries without asking
#   install.sh --no-sudo  python part only (venv + PySide6 + yt-dlp), prints the system command instead
# Safe to run again. Nothing outside your home folder changes except the packages you agree to.
HERE="$(cd "$(dirname "$(readlink -f "$0")")" && pwd)"
ROOT="$(dirname "$HERE")"
DATA="${XDG_DATA_HOME:-$HOME/.local/share}/YamatoDesktop"
YES=0; NOSUDO=0
for a in "$@"; do case "$a" in --yes|-y) YES=1 ;; --no-sudo) NOSUDO=1 ;; esac; done
mkdir -p "$DATA"
ok()   { echo "  [ok] $*"; }
warn() { echo "  [!!] $*"; }

. /etc/os-release 2>/dev/null
IDS=" ${ID:-unknown} ${ID_LIKE:-} "
case "$IDS" in
  *" arch "*|*" manjaro "*)        PM=pacman; PKGS="python python-pip xcb-util-cursor xcb-util-wm xcb-util-image xcb-util-keysyms xcb-util-renderutil libxkbcommon-x11 nss wmctrl ffmpeg" ;;
  *" debian "*|*" ubuntu "*)       PM=apt;    PKGS="python3 python3-venv python3-pip libxcb-cursor0 libxcb-icccm4 libxcb-image0 libxcb-keysyms1 libxcb-render-util0 libxcb-xinerama0 libxkbcommon-x11-0 libnss3 wmctrl ffmpeg" ;;
  *" fedora "*|*" rhel "*)         PM=dnf;    PKGS="python3 python3-pip xcb-util-cursor xcb-util-wm xcb-util-image xcb-util-keysyms xcb-util-renderutil libxkbcommon-x11 nss wmctrl ffmpeg-free" ;;
  *" suse "*|*" opensuse"*)        PM=zypper; PKGS="python3 python3-pip libxcb-cursor0 libxcb-icccm4 libxcb-image0 libxcb-keysyms1 libxcb-render-util0 libxkbcommon-x11-0 mozilla-nss wmctrl ffmpeg" ;;
  *)                               PM="";     PKGS="" ;;
esac
echo "Yamato Desktop installer. System: ${PRETTY_NAME:-unknown}, package manager: ${PM:-none known}"

# ---- 1) system libraries (Qt needs them; PySide6 from pip does not bring them) ----
install_cmd() {
  case "$PM" in
    pacman) echo "sudo pacman -S --needed --noconfirm $1" ;;
    apt)    echo "sudo apt-get install -y $1" ;;
    dnf)    echo "sudo dnf install -y $1" ;;
    zypper) echo "sudo zypper --non-interactive install $1" ;;
  esac
}
if [ -n "$PM" ]; then
  echo "1) System libraries: $PKGS"
  GO=0
  if [ $NOSUDO -eq 1 ]; then GO=0
  elif [ $YES -eq 1 ]; then GO=1
  elif [ -t 0 ]; then read -r -p "   Install them now with sudo? [Y/n] " ans; [ -z "$ans" ] || [[ "$ans" =~ ^[Yy] ]] && GO=1
  fi
  if [ $GO -eq 1 ]; then
    if $(install_cmd "$PKGS"); then ok "system libraries installed"
    else
      warn "bulk install failed (a package name may differ on this release), trying one by one"
      for p in $PKGS; do $(install_cmd "$p") >/dev/null 2>&1 && ok "$p" || warn "$p not installed (skipped)"; done
    fi
  else
    warn "skipped. Run this yourself if the window does not start:"; echo "     $(install_cmd "$PKGS")"
  fi
else
  warn "unknown distribution: install by hand (names differ): python3 with venv, xcb-util-cursor, libxkbcommon-x11, nss, wmctrl (optional), ffmpeg (optional)"
fi

# ---- 2) python venv with PySide6 ----
echo "2) Python part"
if ! command -v python3 >/dev/null 2>&1; then warn "python3 not found, cannot continue"; exit 1; fi
PYV="$(python3 -c 'import sys; print("%d.%d" % sys.version_info[:2])')"
ok "python $PYV"
# --system-site-packages: if pip has no PySide6 wheel for this very new Python, a distro package (pyside6) is picked up instead
if [ ! -x "$DATA/venv/bin/python" ]; then
  python3 -m venv --system-site-packages "$DATA/venv" || { warn "venv failed (Debian/Ubuntu: sudo apt install python3-venv)"; }
fi
if [ -x "$DATA/venv/bin/python" ]; then
  "$DATA/venv/bin/python" -m pip install --upgrade pip >/dev/null 2>&1
  if "$DATA/venv/bin/python" -c "import PySide6.QtWebEngineWidgets" 2>/dev/null; then ok "PySide6 already works"
  elif "$DATA/venv/bin/python" -m pip install PySide6-Essentials PySide6-Addons; then ok "PySide6 installed"
  else
    warn "pip could not install PySide6 (usually: Python $PYV is too new for the wheels)."
    [ "$PM" = pacman ] && echo "     Arch/Manjaro: sudo pacman -S pyside6 qt6-webengine   (the venv sees system packages)"
    echo "     The program still works in browser mode:  $HERE/yamato-desktop --browser"
  fi
  "$DATA/venv/bin/python" -m pip install yt-dlp >/dev/null 2>&1 && ok "yt-dlp (YouTube link as wallpaper)" || warn "yt-dlp not installed (only the YouTube wallpaper needs it)"
fi

# ---- 3) launcher, menu entry, icon ----
echo "3) Menu entry"
chmod +x "$HERE/yamato-desktop" "$HERE/install.sh" 2>/dev/null
ICON="$ROOT/extras/icon.png"; [ -f "$ICON" ] || ICON="$ROOT/extras/icon.ico"
ICDIR="${XDG_DATA_HOME:-$HOME/.local/share}/icons/hicolor/256x256/apps"
if [ -f "$ROOT/extras/icon.png" ]; then mkdir -p "$ICDIR" && cp -f "$ROOT/extras/icon.png" "$ICDIR/yamato-desktop.png" && ICON=yamato-desktop; fi
APPS="${XDG_DATA_HOME:-$HOME/.local/share}/applications"; mkdir -p "$APPS"
cat > "$APPS/yamato-desktop.desktop" <<DESK
[Desktop Entry]
Type=Application
Name=Yamato Desktop
Comment=Animated desktop wallpaper
Exec="$HERE/yamato-desktop"
Icon=$ICON
Terminal=false
Categories=Utility;
StartupWMClass=yamato-desktop
DESK
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database "$APPS" >/dev/null 2>&1
command -v gtk-update-icon-cache >/dev/null 2>&1 && gtk-update-icon-cache -q -t "${XDG_DATA_HOME:-$HOME/.local/share}/icons/hicolor" >/dev/null 2>&1
ok "menu entry: $APPS/yamato-desktop.desktop"

echo
echo "Done. Start:  $HERE/yamato-desktop        (no Qt?  $HERE/yamato-desktop --browser)"
echo "Problems?     $HERE/yamato-desktop --diag   (prints a report and the exact fix command)"
