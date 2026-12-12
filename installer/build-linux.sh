#!/bin/sh
# Yamato Desktop (Native Core) for Linux: self-contained single-file binary (+ AppImage if appimagetool is installed).
# Needs the .NET 10 SDK on the build machine only.
# Usage: installer/build-linux.sh [x64|arm64] [--skip-tests]
set -e
cd "$(dirname "$0")/.."

ARCH="x64"
SKIP_TESTS="0"
for arg in "$@"; do
  case "$arg" in
    x64|arm64) ARCH="$arg" ;;
    --skip-tests) SKIP_TESTS="1" ;;
    *) echo "Unknown option: $arg" >&2; echo "Usage: $0 [x64|arm64] [--skip-tests]" >&2; exit 2 ;;
  esac
done

OUT="out/linux-$ARCH"
mkdir -p "$OUT"
echo "Publishing YamatoCore (linux-$ARCH) -> $OUT ..."
dotnet publish YamatoCore.csproj -c Release -r "linux-$ARCH" --self-contained -p:PublishSingleFile=true -o "$OUT" --nologo -v q
chmod +x "$OUT/YamatoCore"

if [ "$SKIP_TESTS" = "0" ]; then
  # The L1 suites (and --desk) live only in the test build (same sources, -p:YamatoTests=true, its own obj/bin): the binary for users does not carry them
  TOUT="$OUT-tests"
  echo "Publishing the test build -> $TOUT ..."
  dotnet publish YamatoCore.csproj -c Release -r "linux-$ARCH" --self-contained -p:PublishSingleFile=true -p:YamatoTests=true \
    -p:BaseIntermediateOutputPath="${TMPDIR:-/tmp}/YamatoDesktop/obj-tests/" -p:BaseOutputPath="${TMPDIR:-/tmp}/YamatoDesktop/bin-tests/" \
    -o "$TOUT" --nologo -v q
  chmod +x "$TOUT/YamatoCore"
  echo "Running L1 headless tests:"
  "$TOUT/YamatoCore" --text
  "$TOUT/YamatoCore" --test-config
  "$TOUT/YamatoCore" --test-desk
  "$TOUT/YamatoCore" --test-shell
  "$TOUT/YamatoCore" --test-panel
  "$TOUT/YamatoCore" --test-rel
  # the binary for users must refuse the suites (exit 2), not run them
  RC=0; "$OUT/YamatoCore" --test-rel > /dev/null || RC=$?
  if [ "$RC" -ne 2 ]; then echo "CHECK FAILED: $OUT/YamatoCore still carries the self-tests (exit $RC)" >&2; exit 1; fi
  if [ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]; then
    echo "Running L2 offscreen shader check (--shot):"
    # to a file first: a pipe into tail would hide a failed exit code from set -e
    "$OUT/YamatoCore" --shot "/tmp/yamato-core-test" > "/tmp/yamato-core-test.txt" || { cat "/tmp/yamato-core-test.txt"; echo "TEST FAILED: --shot" >&2; exit 1; }
    tail -n 1 "/tmp/yamato-core-test.txt"
  else
    echo "No DISPLAY/WAYLAND_DISPLAY detected: skipping --shot (requires X11/Wayland EGL context)."
  fi
fi

APPIMAGE=""
if command -v appimagetool >/dev/null 2>&1; then
  APP="out/YamatoCore-$ARCH.AppDir"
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
  if [ -f "installer/icon.png" ]; then
    cp "installer/icon.png" "$APP/yamato-desktop.png"
  else
    echo "Warning: installer/icon.png not found; AppImage built without custom PNG icon."
  fi
  APP_ARCH="x86_64"
  if [ "$ARCH" = "arm64" ]; then APP_ARCH="aarch64"; fi
  VER="$(sed -n 's:.*<Version>\([0-9]*\.[0-9]*\).*</Version>.*:\1:p' YamatoCore.csproj | head -n 1)"
  APPIMAGE="YamatoCore-${VER:-dev}-linux-$ARCH.AppImage"
  ARCH="$APP_ARCH" appimagetool "$APP" "out/$APPIMAGE"
  echo "AppImage: out/$APPIMAGE"
else
  echo "(appimagetool not found: built single-file binary $OUT/YamatoCore)"
fi

SUMFILE="out/SHA256SUMS-linux-$ARCH.txt"
hash_file() {
  if command -v sha256sum >/dev/null 2>&1; then
    sha256sum "$1"
  elif command -v shasum >/dev/null 2>&1; then
    shasum -a 256 "$1"
  fi
}

: > "$SUMFILE"
if hash_file "$OUT/YamatoCore" >/dev/null 2>&1; then
  (cd "out" && {
    hash_file "linux-$ARCH/YamatoCore"
    if [ -n "$APPIMAGE" ] && [ -f "$APPIMAGE" ]; then
      hash_file "$APPIMAGE"
    fi
  }) > "$SUMFILE"
  echo "Checksums: $SUMFILE"
fi
