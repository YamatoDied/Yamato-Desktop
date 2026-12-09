#!/bin/sh
# User-space installer for Yamato Desktop 2.0 (Native Core) on Linux (no root required).
# Usage: native/install-linux.sh [--bin <path/to/YamatoCore>] [--autostart]
set -e

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
BIN_SRC=""
AUTOSTART="0"

while [ $# -gt 0 ]; do
  case "$1" in
    --bin)
      if [ $# -lt 2 ]; then echo "Missing path after --bin" >&2; exit 2; fi
      BIN_SRC="$2"; shift 2 ;;
    --autostart)
      AUTOSTART="1"; shift ;;
    -h|--help)
      echo "Usage: $0 [--bin <path/to/YamatoCore>] [--autostart]"
      exit 0 ;;
    *)
      echo "Unknown option: $1" >&2; exit 2 ;;
  esac
done

if [ -z "$BIN_SRC" ]; then
  UNAME_ARCH="$(uname -m 2>/dev/null || echo x86_64)"
  case "$UNAME_ARCH" in
    aarch64|arm64) ARCH="arm64" ;;
    *) ARCH="x64" ;;
  esac
  if [ -f "$SCRIPT_DIR/out/staging/linux-$ARCH/YamatoCore" ]; then
    BIN_SRC="$SCRIPT_DIR/out/staging/linux-$ARCH/YamatoCore"
  elif [ -f "$SCRIPT_DIR/out/linux-$ARCH/YamatoCore" ]; then
    BIN_SRC="$SCRIPT_DIR/out/linux-$ARCH/YamatoCore"
  fi
fi

if [ -z "$BIN_SRC" ] || [ ! -f "$BIN_SRC" ]; then
  echo "YamatoCore binary not found. Build it first with native/build.sh or pass --bin <path>." >&2
  exit 1
fi

BIN_DIR="$HOME/.local/bin"
DATA_HOME="${XDG_DATA_HOME:-$HOME/.local/share}"
CONFIG_HOME="${XDG_CONFIG_HOME:-$HOME/.config}"
APP_DIR="$DATA_HOME/applications"
ICON_DIR="$DATA_HOME/icons/hicolor/256x256/apps"
BIN_DST="$BIN_DIR/yamato-core"
ESCAPED_BIN="$(printf '%s' "$BIN_DST" | sed 's/\\/\\\\/g; s/"/\\"/g')"

mkdir -p "$BIN_DIR" "$APP_DIR" "$ICON_DIR"
cp "$BIN_SRC" "$BIN_DST"
chmod 755 "$BIN_DST"

if [ -f "$ROOT_DIR/extras/icon.png" ]; then
  cp "$ROOT_DIR/extras/icon.png" "$ICON_DIR/yamato-desktop.png"
fi

cat > "$APP_DIR/yamato-desktop.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=Yamato Desktop
Comment=Native live wallpapers and glass widgets
Exec="$ESCAPED_BIN"
Icon=yamato-desktop
Terminal=false
Categories=Utility;
EOF

if [ "$AUTOSTART" = "1" ]; then
  AUTO_DIR="$CONFIG_HOME/autostart"
  mkdir -p "$AUTO_DIR"
  cat > "$AUTO_DIR/yamato-core.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=Yamato Desktop
Comment=Native live wallpapers and glass widgets
Exec="$ESCAPED_BIN"
Icon=yamato-desktop
Terminal=false
X-GNOME-Autostart-enabled=true
EOF
fi

echo "Installed binary:  $BIN_DST"
echo "Desktop entry:     $APP_DIR/yamato-desktop.desktop"
[ "$AUTOSTART" = "1" ] && echo "Autostart entry:   $CONFIG_HOME/autostart/yamato-core.desktop"
echo ""
echo "Next steps:"
echo "  Run normally:          $BIN_DST"
echo "  Run in Safe Mode:      $BIN_DST --safe"
echo "  Timed L4 test (8s):    $BIN_DST --for 8"
echo "  Force X11/Wayland:     YAMATO_BACKEND=x11 $BIN_DST  (or wayland)"
echo "  Uninstall cleanly:     $SCRIPT_DIR/uninstall-linux.sh"
