#!/bin/sh
# Yamato Desktop 2.0 (Native Core) for Linux: self-contained single-file binary (+ AppImage if appimagetool is installed).
# Needs the .NET 10 SDK on the build machine only.
# Usage: native/build.sh [x64|arm64] [--skip-tests]
set -e
cd "$(dirname "$0")"

ARCH="x64"
SKIP_TESTS="0"
for arg in "$@"; do
  case "$arg" in
    x64|arm64) ARCH="$arg" ;;
    --skip-tests) SKIP_TESTS="1" ;;
    *) echo "Unknown option: $arg" >&2; echo "Usage: $0 [x64|arm64] [--skip-tests]" >&2; exit 2 ;;
  esac
done

OUT="out/staging/linux-$ARCH"
mkdir -p "$OUT"
echo "Publishing YamatoCore (linux-$ARCH) -> native/$OUT ..."
dotnet publish YamatoCore.csproj -c Release -r "linux-$ARCH" --self-contained -p:PublishSingleFile=true -o "$OUT" --nologo -v q
chmod +x "$OUT/YamatoCore"

if [ "$SKIP_TESTS" = "0" ]; then
  echo "Running L1 headless tests:"
  "$OUT/YamatoCore" --text
  "$OUT/YamatoCore" --test-config
  "$OUT/YamatoCore" --test-desk
  "$OUT/YamatoCore" --test-shell
  "$OUT/YamatoCore" --test-panel
  "$OUT/YamatoCore" --test-rel
  if [ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]; then
    echo "Running L2 offscreen shader check (--shot):"
    "$OUT/YamatoCore" --shot "/tmp/yamato-core-test" | tail -n 1
  else
    echo "No DISPLAY/WAYLAND_DISPLAY detected: skipping --shot (requires X11/Wayland EGL context)."
  fi
fi

APPIMAGE=""
if command -v appimagetool >/dev/null 2>&1; then
  APP="out/staging/YamatoCore-$ARCH.AppDir"
  rm -rf "$APP"
  mkdir -p "$APP/usr/bin"
  cp "$OUT/YamatoCore" "$APP/usr/bin/YamatoCore"
  chmod +x "$APP/usr/bin/YamatoCore"
  cat > "$APP/AppRun" <<'EOF'
#!/bin/sh
exec "$(dirname "$(readlink -f "$0")")/usr/bin/YamatoCore" "$@"
EOF
  chmod +x "$APP/AppRun"
  cat > "$APP/yamato-desktop.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=Yamato Desktop
Comment=Native live wallpapers and glass widgets
Exec=YamatoCore
Icon=yamato-desktop
Categories=Utility;
Terminal=false
EOF
  if [ -f "../extras/icon.png" ]; then
    cp "../extras/icon.png" "$APP/yamato-desktop.png"
  else
    echo "Warning: ../extras/icon.png not found; AppImage built without custom PNG icon."
  fi
  APP_ARCH="x86_64"
  if [ "$ARCH" = "arm64" ]; then APP_ARCH="aarch64"; fi
  APPIMAGE="YamatoCore-2.0-linux-$ARCH.AppImage"
  ARCH="$APP_ARCH" appimagetool "$APP" "out/staging/$APPIMAGE"
  echo "AppImage: native/out/staging/$APPIMAGE"
else
  echo "(appimagetool not found: built single-file binary native/$OUT/YamatoCore)"
fi

SUMFILE="out/staging/SHA256SUMS-linux-$ARCH.txt"
hash_file() {
  if command -v sha256sum >/dev/null 2>&1; then
    sha256sum "$1"
  elif command -v shasum >/dev/null 2>&1; then
    shasum -a 256 "$1"
  fi
}

: > "$SUMFILE"
if hash_file "$OUT/YamatoCore" >/dev/null 2>&1; then
  (cd "out/staging" && {
    hash_file "linux-$ARCH/YamatoCore"
    if [ -n "$APPIMAGE" ] && [ -f "$APPIMAGE" ]; then
      hash_file "$APPIMAGE"
    fi
  }) > "$SUMFILE"
  echo "Checksums: native/$SUMFILE"
fi
