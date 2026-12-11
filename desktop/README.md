# TARDIS Desktop · 0.7.1 prototype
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

## Local universe / 离线宇宙
- Archive opens from native tray/menu; browser preview has an Archive button at bottom center. The browser archive and native archive windows use the same translucent glass component system, interactive tabs, relic detail cards and transmission detail views. Native archive windows show a snapshot from the live wallpaper, over a local animated starfield; reopen to refresh. They do not take over desktop mouse input or write archive data.
- Travels every 15 minutes; up to 12 missed trips reconstructed after returning. Recent 80 travel logs and up to 300 fictional messages are saved locally. Manual time jumps are allowed and do not award random travel relics.
- A gold diamond occasionally appears among stars; hover near it for ~0.55 seconds to collect stardust. Every third capture adds a random relic; autonomous travel has a chance to discover one too. Six collectible types, no streaks or penalties.
- All messages and descriptions are original preset fan text, no live AI. Local storage persistence on actual desktop devices remains to be tested. No OS notifications.

## Cosmic ecology / 宇宙生态
- Large planet, comet, binary, rift and ship overlays removed; only subtle dust-scale shooting stars and a natural meteor shower remain. Individual shooting stars are occasional ambient effects, not shower events.
- Local Monday–Sunday week: three randomly selected distinct days with random thresholds between 08:00 and 21:00 local time. An active wallpaper can trigger once on each selected day after its threshold, never more than three per week. Missed days are not replayed. The schedule and consumed dates are persisted locally.
- Real showers unlock one private wish for that local day. Wishes are stored in the local archive; native windows submit through the wallpaper host. HTML preview button simulates a shower and a non-persistent wish, without consuming quota.
- Star map and illustrated postcards remain; former overlay encounter data is retained but no longer listed as active encounter categories. Native archive is a snapshot, reopen to refresh. Local storage and native interaction require hands-on verification.

## Character companionship / 角色陪伴
- The sequential mystery system is removed, including its progression and quests. Previously collected relics remain in the collection. Existing wishes, travel logs, mail and postcards are retained.
- Independent original character messages and automatic gifts, startup greeting once per local date, morning/evening greetings, optional workday schedule with start/end/lunch and commute duration. Random commute/work/rest events occur in bounded local time windows, with no catch-up for missed windows. Default work schedule is disabled until enabled. Same-day work shifts only.
- Calendar events run independently of visual rendering pause, subject to the OS/browser timer scheduling; the app must be running, and no phone or real-location access is used. No system notifications. Native archive saves settings and can manually refresh mail through the main host. Browser preview can simulate any category without modifying real state.
- Local messages are original fan text; no network or live AI. Gifts automatically enter collection, with no task required. All settings and data remain on device.

## Prototype behavior
- Perspective-projected dust with depth, parallax and damped cursor displacement.
- Procedural rotating police box fades in and out on a roughly 27-second cycle with flickering materialization and a fully absent interval.
- Subtle nebula and a minimal translucent status overlay; 5 destinations and locally written messages.
- Time jumps every 15 minutes; local storage attempts to restore the scene after restart. Native persistence still requires testing.
- Mouse position is read locally; native pointer interaction is limited to desktop/Finder foreground. Desktop icons remain intended to be usable. No clicks are intercepted.
- Eco (15 FPS, 45% dust, 1x DPR), Balanced (original appearance, 30 FPS), High (same dust, up to 60 FPS). Native menu choices persist; paused renderer cancels its animation loop.
- Fullscreen detection is a foreground-window bounds heuristic, enabled by default. Windows session lock and macOS display sleep pause rendering. The native menu supports disabling auto-pause.
- Optional launch at login uses HKCU Run on Windows and SMAppService on macOS 13+; default off. macOS 12 users may add the app to Login Items manually. Keep the app in its final location before enabling. macOS may require system approval.
- Resource and battery use not benchmarked.
- Not yet implemented: full occlusion detection, multi-display, advanced roleplay, installer/notarization. No changes to the original web app.
- Native shell attachment, persistence, performance and display scaling must be verified on actual Windows and macOS devices before release.
