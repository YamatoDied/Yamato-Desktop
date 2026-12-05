#!/bin/sh
# Yamato Core for Linux: one self-contained file (the user installs no .NET), and an AppImage when appimagetool is there.
# Needs the .NET 10 SDK on the building machine only. The first build downloads the Linux runtime pack from nuget.org (about 30 MB).
# Run on Linux (or WSL). Usage: native/build.sh [x64|arm64]
set -e
cd "$(dirname "$0")"
ARCH="${1:-x64}"
OUT="out/linux-$ARCH"
dotnet publish . -c Release -r "linux-$ARCH" -p:PublishSingleFile=true -o "$OUT" --nologo -v q
echo "Tests without a window:"
"$OUT/YamatoCore" --text
if [ -n "$DISPLAY$WAYLAND_DISPLAY" ]; then "$OUT/YamatoCore" --shot "/tmp/yamato-core-test" | tail -n 1; fi

# AppImage: an AppDir with the program, a .desktop file and the icon
if command -v appimagetool >/dev/null 2>&1; then
  APP="out/YamatoCore.AppDir"; rm -rf "$APP"; mkdir -p "$APP/usr/bin"
  cp "$OUT/YamatoCore" "$APP/usr/bin/"
  cat > "$APP/AppRun" <<'EOF'
#!/bin/sh
exec "$(dirname "$(readlink -f "$0")")/usr/bin/YamatoCore" "$@"
EOF
  chmod +x "$APP/AppRun"
  cat > "$APP/yamato-core.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=Yamato Core
Comment=Living wallpapers and widgets
Exec=YamatoCore
Icon=yamato-core
Categories=Utility;
EOF
  cp ../extras/icon.png "$APP/yamato-core.png"
  ARCH="$( [ "$1" = arm64 ] && echo aarch64 || echo x86_64 )" appimagetool "$APP" "out/YamatoCore-$ARCH.AppImage"
  echo "AppImage: native/out/YamatoCore-$ARCH.AppImage"
else
  echo "(no appimagetool: only the single file $OUT/YamatoCore)"
fi
