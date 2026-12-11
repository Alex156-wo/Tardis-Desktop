# TARDIS Desktop · 0.1 prototype
Unofficial, free, non-commercial fan project; no affiliation with BBC/BBC Studios. Original franchise rights belong to their respective owners. All scene geometry and particles in this prototype are generated locally; no imported film or audio assets.

## Preview now
Open scene/index.html in a browser. Move the pointer over the stars. Hover the bottom center to reveal controls. This HTML is self-contained and has no network dependencies. Native hosts use their system web renderers; no AI, API key, login or network is required by the scene.

## Windows 10/11 x64
Build on Windows with .NET 8 SDK:
```powershell
dotnet publish desktop/windows/TardisDesktop.csproj -c Release -r win-x64 --self-contained true -o desktop/out/windows
```
Run TardisDesktop.exe from the complete output folder; Microsoft Edge WebView2 Runtime is required. Keep the scene folder beside it. Exit/pause/jump/hide HUD from the notification-area icon. The native shell attempts WorkerW attachment; if unavailable, a normal preview window is used. Do not run multiple wallpaper engines simultaneously. Primary monitor only. Explorer restart currently requires relaunch.

## macOS 12+ (Apple Silicon and Intel)
On a Mac with Xcode Command Line Tools:
```bash
bash desktop/macos/build.sh
```
Output: desktop/out/TARDIS-Desktop-macOS-universal.zip, containing a universal app. Unzip and launch. Use the menu-bar item to exit, pause, jump, or hide the HUD. Prototype is ad-hoc signed, not notarized; a downloaded app may require macOS's normal per-app approval in Privacy & Security. No security settings need to be disabled. Primary display only; behavior across Spaces/Stage Manager requires testing.

## Prototype behavior
- Perspective-projected dust with depth, parallax and damped cursor displacement.
- Procedural rotating police box fades in and out on a roughly 52-second cycle.
- Subtle nebula and a minimal translucent status overlay; 5 destinations and locally written messages.
- Time jumps every 15 minutes; local storage attempts to restore the scene after restart. Native persistence still requires testing.
- Mouse position is read locally; native pointer interaction is limited to desktop/Finder foreground. Desktop icons remain intended to be usable. No clicks are intercepted.
- Frame cap approximately 30 FPS, resolution capped at 1.5x; manual pause. Resource and battery use not benchmarked.
- Not yet implemented: automatic fullscreen/occlusion pause, auto-start, multi-display, screen-lock pause, inventory, advanced roleplay, installer/notarization. No changes to the original web app.
- Native shell attachment, persistence, performance and display scaling must be verified on actual Windows and macOS devices before release.
