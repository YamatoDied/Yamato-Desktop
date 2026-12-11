#!/bin/sh
# User-space uninstaller for Yamato Desktop 2.0 (Native Core) on Linux.
# Preserves user config/widgets in ${XDG_DATA_HOME:-$HOME/.local/share}/YamatoDesktop unless --purge is passed.
# Usage: installer/uninstall-linux.sh [--purge]
set -e

PURGE="0"
for arg in "$@"; do
  case "$arg" in
    --purge) PURGE="1" ;;
    -h|--help)
      echo "Usage: $0 [--purge]"
      exit 0 ;;
    *)
      echo "Unknown option: $arg" >&2; exit 2 ;;
  esac
done

BIN_DST="$HOME/.local/bin/yamato-core"
DATA_HOME="${XDG_DATA_HOME:-$HOME/.local/share}"
CONFIG_HOME="${XDG_CONFIG_HOME:-$HOME/.config}"
USER_DATA="$DATA_HOME/YamatoDesktop"

if [ -x "$BIN_DST" ]; then
  "$BIN_DST" --quit >/dev/null 2>&1 || true
elif command -v yamato-core >/dev/null 2>&1; then
  yamato-core --quit >/dev/null 2>&1 || true
fi

rm -f \
  "$BIN_DST" \
  "$DATA_HOME/applications/yamato-desktop.desktop" \
  "$CONFIG_HOME/autostart/yamato-core.desktop" \
  "$DATA_HOME/icons/hicolor/256x256/apps/yamato-desktop.png"

if [ "$PURGE" = "1" ]; then
  rm -rf "$USER_DATA"
  echo "Uninstalled Yamato Desktop and purged user data ($USER_DATA)."
else
  echo "Uninstalled Yamato Desktop."
  echo "User settings/data preserved at: $USER_DATA (pass --purge to remove)."
fi
