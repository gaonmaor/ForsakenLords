# Forsaken Lords `v0.1.0` — *Touch-First Autonomous Fantasy RTS*

By **Wonky Wolf Games** — built in **Godot 4.7.2 (.NET 8 / C#)** for **Tablets, Phones (Landscape), PC (Win64), and Web (WebAssembly HTML5)**.

A dark-fantasy RTS inspired by **Warcraft III** and **Battle Realms**, engineered from the ground up for touch screens: command by **intent, duties, and squad zones** rather than 200 APM box-selection.

---

## Milestone 1 Features (`v0.1.0`)

- **Wonky Wolf Games Opening Splash:** Exact animated howling wolf & bouncing carrot-nose snowman intro with iconic procedural audio, Title logo branding, and **`REPLAY INTRO`** + **`EXIT GAME`** buttons + in-match **Pause Menu** (`MENU` / `Esc` / Android Back).
- **Touch-First Landscape Camera & Minimap:** 1-finger pan with gentle inertia, 2-finger pinch-zoom, tap-to-jump interactive minimap, Quick-Snap pills (`CAMP`, `LT 1`, `LT 2`, `ALERT`), and Command Time (`||`, `0.35×`, `1×`, `1.5×`).
- **Queued Peasant Training + Auto-Train Toggle:** Train Peasants in a Keep queue (up to 5, 50 Ore, respects Pop Cap) or toggle `AUTO` on the Keep for hands-free growth.
- **Autonomous Worker Duties:** Balance Peasants across **Timber**, **Ore**, and **Build/Repair** pools. Workers chop dynamic forest lanes (`Forest → Dirt`), mine Ore, build blueprints, repair structures, and flee raids briefly.
- **Battle Realms Unit Evolution:** Dispatch Peasants directly into constructed Barracks, Archery Range, or Arcane Sanctum to transform into **Footmen**, **Archers**, or **Acolytes**.
- **Organic Lieutenant Squads:** Promote any warrior to a **Lieutenant** (`40 Ore`, aura buff, max 6 members) with `GuardCamp`, `HoldZone`, `HuntArea`, and `AttackTarget` orders, formation screening, Acolyte healing, Archer kiting, and tactical retreat.
- **Living Animations & Shader Pipeline:** Running dust puffs, gather/build chip sparks, animated rally-point banners, pulsing selection rings, slash arcs, glowing projectile trails, particles, and `fantasy_sprite.gdshader` + `SpriteVault` ready for hand-painted sprites.

---

## Quick Start & Multi-Platform Builds

- **Play on Windows (Dev):** Run [`run.bat`](run.bat) (or `run.bat editor` to open in Godot 4.7.2).
- **Run Pure C# Core Tests:**
  ```powershell
  & "$env:LOCALAPPDATA\dotnet-sdk-build\dotnet.exe" run --project Tests/ForsakenLords.Tests.csproj
  ```
- **Build Standalone Windows Release ZIP:** Run [`build_windows_release.bat`](build_windows_release.bat) → `dist\ForsakenLords_v0.1.0_Win64.zip`.
- **Build Android Release APK (ARM64):** Run [`build_android_apk.bat`](build_android_apk.bat) → `dist\ForsakenLords_v0.1.0.apk`.
- **Build WebAssembly HTML5 ZIP:** Run [`build_web_release.bat`](build_web_release.bat) → `dist\ForsakenLords_v0.1.0_Web_HTML5.zip`.
- **Build All Platforms (+ Google Drive Upload):** Run [`build_all_releases.bat`](build_all_releases.bat) (pass `--release` to sync all artifacts to `Games/ForsakenLords` on Google Drive).
- **Push to GitHub:** Run [`push_to_github.bat`](push_to_github.bat) → `https://github.com/gaonmaor/ForsakenLords`.
- **See Full Roadmap:** [`DESIGN_PLAN.md`](DESIGN_PLAN.md)
