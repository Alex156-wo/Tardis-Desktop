#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
OUT="$PWD/../out"
APP="$OUT/TARDIS Desktop.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources/scene" "$OUT/obj"
cp Info.plist "$APP/Contents/Info.plist"
cp ../scene/index.html "$APP/Contents/Resources/scene/index.html"
for arch in arm64 x86_64; do
  xcrun swiftc -O -target "$arch-apple-macos12.0" -sdk "$(xcrun --sdk macosx --show-sdk-path)" main.swift -o "$OUT/obj/TardisDesktop-$arch" -framework AppKit -framework WebKit -framework CoreGraphics
done
lipo -create "$OUT/obj/TardisDesktop-arm64" "$OUT/obj/TardisDesktop-x86_64" -output "$APP/Contents/MacOS/TardisDesktop"
chmod +x "$APP/Contents/MacOS/TardisDesktop"
codesign --force --sign - "$APP"
ditto -c -k --sequesterRsrc --keepParent "$APP" "$OUT/TARDIS-Desktop-macOS-universal.zip"
