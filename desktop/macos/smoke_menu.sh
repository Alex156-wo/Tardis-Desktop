#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
test "$(uname -s)" = Darwin || { echo 'Menu smoke requires a macOS host with an active Aqua/WindowServer session.' >&2; exit 1; }
temp="$(mktemp -d)"
trap 'rm -rf "$temp"' EXIT
app="$temp/TARDIS Menu Smoke.app"
exe="$app/Contents/MacOS/TardisDesktop"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources/scene"
cp Info.plist "$app/Contents/Info.plist"
/usr/libexec/PlistBuddy -c 'Set :CFBundleIdentifier org.tardisdesktop.menusmoketest' "$app/Contents/Info.plist"
cp ../scene/index.html "$app/Contents/Resources/scene/index.html"
xcrun swiftc -target "$(uname -m)-apple-macos12.0" -D TARDIS_MENU_SMOKE \
    -sdk "$(xcrun --sdk macosx --show-sdk-path)" main.swift -o "$exe" \
    -framework AppKit -framework WebKit -framework CoreGraphics
if [[ "${1:-}" == '--compile-only' ]]; then exit 0; fi
# Separate WK ephemeral store and app bundle; perform no real desktop clicks/panel actions.
"$exe" --smoke-menu-lifecycle > "$temp/smoke.log" 2>&1 &
child=$!
( sleep 30; kill -TERM "$child" 2>/dev/null || : ) &
watchdog=$!
status=0
wait "$child" || status=$?
kill "$watchdog" 2>/dev/null || :
cat "$temp/smoke.log"
test "$status" = 0
grep -qx 'TARDIS_MENU_SMOKE_PASS stop/start/quit' "$temp/smoke.log"
