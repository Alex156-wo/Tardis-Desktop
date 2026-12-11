# TARDIS Desktop

[![Desktop builds](https://github.com/Alex156-wo/Tardis-Desktop/actions/workflows/desktop-preview.yml/badge.svg)](https://github.com/Alex156-wo/Tardis-Desktop/actions/workflows/desktop-preview.yml)

A lightweight, offline, interactive sci-fi desktop wallpaper for Windows and macOS. A drifting, translucent TARDIS and a perspective starfield respond to your mouse. No login, AI API, or internet required by the wallpaper.

**Status: v0.7.4 experimental prototype.** Native desktop behavior has not yet been tested on physical Windows and Mac devices.

## Download / 下载

Open [GitHub Actions](https://github.com/Alex156-wo/Tardis-Desktop/actions/workflows/desktop-preview.yml), choose a successful run, and download the corresponding artifact. GitHub may require sign-in for artifact downloads. Unzip the archive (and the inner ZIP if present), then run the app. For an immediate visual preview, open [desktop/scene/index.html](desktop/scene/index.html) locally in a browser.

- Windows x64: run TardisDesktop.exe from its extracted folder; requires WebView2 Runtime.
- macOS 12+: universal Apple Silicon / Intel app; ad-hoc signed, not notarized. Use normal per-app approval if required. 

No Vercel or web hosting is needed. The desktop software is independent of the [original TARDIS Talk web project](https://github.com/Alex156-wo/Tardis).

## Controls

Use the system tray / menu bar for performance profiles, fullscreen auto-pause, optional launch at login, time jumps and HUD visibility. Balanced retains the V0.2 visual design. macOS login toggle requires macOS 13 or later.

## Local universe / 离线宇宙

Open Archive from the system menu to view travel records, original fictional messages, and your collection in a translucent glass interface, with interactive relic and transmission details. Occasionally a gold diamond appears in the stars: hover near it to capture stardust. Autonomous journeys continue via bounded offline catch-up. No mandatory tasks or streak penalties.

## Cosmic ecology

Subtle shooting stars, rare meteor showers (maximum three per local calendar week), private daily wishes, navigable star map and illustrated postcards. HTML preview includes a non-persistent shower/wish demo. No online services.

## Character companionship

English-language workday and day-off events, optional weekly schedule and a temporary day-mode override. Gold shooting stars announce sealed signals; open and keep a letter or gift only if you want it. No commute, quest chains, or automatic gift collection. Separate HTML demo.

## Navigation

24 destinations, five recent journeys, independent local souvenirs and messages, and a denser meteor shower. Offline English typography and legacy letter migration. Click to call, hold to stabilise, and double-click to reserve the next materialisation point. Native desktop gestures can be disabled from the menu.

## Build and limitations

See [desktop development guide](desktop/README.md).

## Fan project notice / 同人声明

Unofficial, free, non-commercial fan project. Not affiliated with, endorsed by, or licensed by BBC or BBC Studios. Doctor Who and related franchise rights belong to their respective rights holders. The prototype uses locally generated geometry and particles, not imported film footage or original audio. Public visibility does not grant a license to third-party franchise material.
