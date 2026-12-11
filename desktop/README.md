# TARDIS Desktop · 0.7.4 prototype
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
- Travels every 15 minutes; up to 12 missed trips reconstructed after returning. Recent five travel logs and up to 300 fictional messages are saved locally. Manual time jumps are allowed and do not award random travel relics.
- A gold diamond occasionally appears among stars; hover near it for ~0.55 seconds to collect stardust. Every third capture adds a random relic; autonomous travel has a chance to discover one too. Six collectible types, no streaks or penalties.
- All messages and descriptions are original preset fan text, no live AI. Local storage persistence on actual desktop devices remains to be tested. No OS notifications.

## Cosmic ecology / 宇宙生态
- Large planet, comet, binary, rift and ship overlays removed; only subtle dust-scale shooting stars and a natural meteor shower remain. Individual shooting stars are occasional ambient effects, not shower events.
- Local Monday–Sunday week: three randomly selected distinct days with random thresholds between 08:00 and 21:00 local time. An active wallpaper can trigger once on each selected day after its threshold, never more than three per week. Missed days are not replayed. The schedule and consumed dates are persisted locally.
- Real showers unlock one private wish for that local day. Wishes are stored in the local archive; native windows submit through the wallpaper host. HTML preview button simulates a shower and a non-persistent wish, without consuming quota.
- Star map and illustrated postcards remain; former overlay encounter data is retained but no longer listed as active encounter categories. Native archive is a snapshot, reopen to refresh. Local storage and native interaction require hands-on verification.

## Character companionship
- English interface and new original character letters. Existing user-written wishes and previously received correspondence are retained. No commute events. Automatic workdays and days off have distinct schedules; today's override expires at midnight. Same-day work hours only.
- A gold shooting star announces a sealed signal. Open it to reveal the message and optional gift; choose Keep or Let it go. Pending signals are saved separately and do not award gifts or add saved letters/postcards until kept. Pending queue capped at 24; new signals defer when full. No retroactive automatic rewards.
- Native wallpaper remains click-through; open Archive / Incoming signals from the tray or menu bar to interact. The HTML preview can open the signal directly. Native archive snapshots can be refreshed. Demo does not change collection or saved letters.
- No phone, location, network or AI integration. Native runtime verification remains necessary.

## Navigation and presentation
- 24 destinations (five legacy coordinates plus 19 canon-inspired additions), independent local signals, postcards and optional gifts. Manual or random navigation; no task chains. Location signals capped at three per local day with a 30-minute cooldown. Only five recent jumps retained; visited coordinates and counts remain. Older counts reconstructed from available history.
- English migration for known generated legacy letters; private wishes preserved. Offline system sans and serif typography. More frequent ambient meteors and denser 60-second showers; weekly maximum remains three. TARDIS interaction is described below.

## TARDIS gestures
- Click the background once to call the TARDIS toward a small temporal beacon. She approaches over about three seconds, lingers and fades. A waiting signal may be announced again, never collected automatically.
- Hold a stationary background point for 720 ms to stabilise the beacon and brighten the roof lamp. A low-probability local letter, souvenir or postcard can arrive; at most two attempts per day, with 45-minute cooldown. All signals still require Keep.
- Double-click a background point within 400 ms to reserve the next normal materialisation there. The current box stays in place; at the next 27-second cycle boundary a time jump occurs and the box appears at the requested point. Last double-click wins. Positions near the edge are clamped to fit the box. No persistent gesture coordinates.
- Native desktop gestures use non-intercepting left-button polling, limited to desktop foreground/window checks; disable via the Desktop gestures menu. Icon hit testing is approximate, very short clicks may be missed, and native runtime testing is required. No mouse hooks, accessibility permissions, keyboard logging or network.

## Prototype behavior
- Perspective-projected dust with depth, parallax and damped cursor displacement.
- Procedural rotating police box fades in and out on a roughly 27-second cycle with flickering materialization and a fully absent interval.
- Subtle nebula and a minimal translucent status overlay; 24 destinations and locally written messages.
- Time jumps every 15 minutes; local storage attempts to restore the scene after restart. Native persistence still requires testing.
- Mouse position is read locally; native pointer interaction is limited to desktop/Finder foreground. Desktop icons remain intended to be usable. No clicks are intercepted.
- Eco (15 FPS, 45% dust, 1x DPR), Balanced (original appearance, 30 FPS), High (same dust, up to 60 FPS). Native menu choices persist; paused renderer cancels its animation loop.
- Fullscreen detection is a foreground-window bounds heuristic, enabled by default. Windows session lock and macOS display sleep pause rendering. The native menu supports disabling auto-pause.
- Optional launch at login uses HKCU Run on Windows and SMAppService on macOS 13+; default off. macOS 12 users may add the app to Login Items manually. Keep the app in its final location before enabling. macOS may require system approval.
- Resource and battery use not benchmarked.
- Not yet implemented: full occlusion detection, multi-display, advanced roleplay, installer/notarization. No changes to the original web app.
- Native shell attachment, persistence, performance and display scaling must be verified on actual Windows and macOS devices before release.
