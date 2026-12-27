# Forsaken Lords — Store Release Checklist (itch.io, Google Play & Steam)

> Keep this checklist green before shipping any public store build. Never commit keystores, passwords, or API keys.

## 1. Automated Pre-Flight Gates (`v1.57.0`)
- [x] `dotnet build ForsakenLords.csproj -c Release` → `0 Warning(s), 0 Error(s)`
- [x] `dotnet build ForsakenLords.csproj -c Debug` → `0 Warning(s), 0 Error(s)`
- [x] `dotnet run --project Tests\ForsakenLords.Tests.csproj -c Release` → **`443 passed, 0 failed`**
- [x] `CampaignPlaytestJudge` → **`86 / 100`**, **`16/16` Story wins**, **`0` trapped ground units/heroes** across all `48` campaign starts
- [x] `godot --path . -- --judge` → **`100 / 100` S-Tier**, `0` clips / `0` overlaps / `0` hidden footers / `0` bad HScrolls / `0` text overflows across **`80` screen states / `119` captures**
- [x] Visually inspected updated screenshots (`40`, `41`, `48`, `51`, `62`, `107`, `108`, `114`, `115`, `118`) via `read_file`
- [x] Verified `ForsakenLords.csproj` main `<TargetFramework>net8.0</TargetFramework>` and `TwoDogWeb` conditional `<TargetFramework>net10.0</TargetFramework>`

## 2. itch.io (Web HTML5, Windows Win64, Android APK)
- [ ] `build_windows_release.ps1` → `dist\ForsakenLords_v1.57.0_Win64.zip` *(building)*
- [ ] `setup_and_build_apk.ps1` → `dist\ForsakenLords_v1.57.0.apk` *(building)*
- [ ] `build_web_release.ps1` → `dist\ForsakenLords_v1.57.0_Web_HTML5.zip` (`< 1000` ZIP entries, single-threaded WASM, `>= 456` voice MP3s, `SharedArrayBuffer` unchecked) *(building)*
- [ ] `publish_to_itch.ps1` → `butler status gaonmaor/forsaken-lords` shows `√` on `windows`, `android`, `html5`
- [x] Refresh `store_kit/screenshots/` & `store_kit/ITCH_STORE_PAGE.md`

## 3. Google Play Prep (AAB Release Signing)
- [ ] Create a **private upload keystore** outside the repo (never commit `.keystore`/`.jks`/passwords)
- [ ] Configure Godot Android export preset with `export_format = AAB`, release keystore, and incrementing `version/code` (`1570+`)
- [ ] Verify permissions (`VIBRATE` only — zero location, camera, contacts, or tracking SDKs)
- [ ] Offline-first check: confirm single-player Campaign, Skirmish, Survival 2.0, Map Editor, Replay Theater, and Save/Load work with airplane mode enabled
- [ ] Store listing assets ready: `512×512` icon, `1024×500` feature graphic, landscape & portrait screenshots from `store_kit/screenshots/`, privacy policy URL stating zero personal data collection

## 4. Steam Prep (Windows Desktop)
- [ ] Package `dist\win\ForsakenLords\` via SteamPipe depot (exclude `Tests/`, `judge_output/`, `store_kit/`, `*.md`, `*.ps1`)
- [ ] Verify `1280×720`, `1920×1080`, `2560×1440`, and `3840×2160` crisp Desktop HUD scaling (`UiLayoutTier.Desktop`, right-aligned capped Action dock, `244×172` minimap at `>= 1760px`)
- [ ] Confirm clean `EXIT GAME` button on Title & Pause modals returns exit code `0`
- [x] Rendered refreshed `store_kit/video/ForsakenLords_v1.57.0_Trailer_720p30.mp4` (`7.42 MB`, 30.5s) and 77 refreshed `v1.57.0` screenshots
