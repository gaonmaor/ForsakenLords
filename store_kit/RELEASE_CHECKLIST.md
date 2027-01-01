# Forsaken Lords — Store Release Checklist (itch.io, Google Play & Steam)

> Keep this checklist green before shipping any public store build. Never commit keystores, passwords, or API keys.

## 1. Automated Pre-Flight Gates (`v3.0.0` — LIVE on itch.io!)
- [x] `dotnet build ForsakenLords.csproj -c Release` → `0 Warning(s), 0 Error(s)`
- [x] `dotnet build ForsakenLords.csproj -c Debug` → `0 Warning(s), 0 Error(s)`
- [x] `dotnet run --project Tests\ForsakenLords.Tests.csproj -c Release` → **`740 passed, 0 failed`**
- [x] `CampaignPlaytestJudge` → **`94 / 100`**, **`48/48` wins** across all 16 missions & 3 difficulties (`Story=100`, `Feat=100`, `Diff=93`, `Fun=85`, `Tutorial=True 5/5`, `Survival=W7 5800`, `Archive 430.0 KB / 10 MB`, `94.5%` saved)
- [x] `godot --path . --disable-vsync -- --judge` → **`99 / 100` S-Tier (Genre Benchmark)**, `0` clips / `0` overlaps / `0` hidden footers / `0` bad HScrolls / `0` text overflows / `0` collapsed labels across **`95` screen states / `137` captures** (`129 FPS`, Boot `0.8 ms`, `Min Height 44 px`, `Animation 15/15`, `Economy & Tech 15/15 (12v12)`, `Combat & Asymmetry 15/15 (43 units)`, `Touch & Desktop HUD 15/15`, `Frame Pacing 10/10`, `STDERR_BYTES=0`)
- [x] Visually inspected `14`, `37`, `69`, `70`, `71`, `102`, `114`, `117` via `read_file`
- [x] Refreshed `store_kit/screenshots/` (`14`, `37`, `69`, `70`, `71`, `102`, `114`, `117`)
- [x] Verified `ForsakenLords.csproj` main `<TargetFramework>net8.0</TargetFramework>` and `TwoDogWeb` conditional `<TargetFramework>net10.0</TargetFramework>`

## 2. itch.io (Web HTML5, Windows Win64, Android APK)
- [x] `build_windows_release.ps1` → `dist\ForsakenLords_v3.0.0_Win64.zip` (`136.39 MiB`, live build `#3031470`)
- [x] `setup_and_build_apk.ps1 -SideloadRelease` → `dist\ForsakenLords_v3.0.0.apk` (`132.51 MiB`, live build `#3031472`)
- [x] `build_web_release.ps1` → `dist\ForsakenLords_v3.0.0_Web_HTML5.zip` (`152.72 MiB`, `636` POSIX files, `0` backslashes, `CSPROJ_DIFF=EMPTY`, live build `#3031489`, `89.61%` delta savings)
- [x] `butler status gaonmaor/forsaken-lords` shows `√` on `windows`, `android`, `html5` (`3.0.0` — live `2027-01-02 00:26 +02:00`: `windows #3031470`, `android #3031472`, `html5 #3031489`)
- [x] Refresh `store_kit/screenshots/` & `store_kit/ITCH_STORE_PAGE.md` (zero third-party franchise terms)

## 3. Google Play Prep (AAB Release Signing)
- [ ] Create a **private upload keystore** outside the repo (never commit `.keystore`/`.jks`/passwords)
- [ ] Configure Godot Android export preset with `export_format = AAB`, release keystore, and incrementing `version/code` (`2000+`)
- [ ] Verify permissions (`VIBRATE` only — zero location, camera, contacts, or tracking SDKs)
- [ ] Offline-first check: confirm single-player Campaign, Skirmish, Survival 2.0, Map Editor, Replay Theater, and Save/Load work with airplane mode enabled
- [ ] Store listing assets ready: `512×512` icon, `1024×500` feature graphic, landscape & portrait screenshots from `store_kit/screenshots/`, privacy policy URL stating zero personal data collection

## 4. Steam Prep (Windows Desktop)
- [ ] Package `dist\win\ForsakenLords\` via SteamPipe depot (exclude `Tests/`, `judge_output/`, `store_kit/`, `*.md`, `*.ps1`)
- [ ] Verify `1280×720`, `1920×1080`, `2560×1440`, and `3840×2160` crisp Desktop HUD scaling (`UiLayoutTier.Desktop`, right-aligned capped Action dock, `244×172` minimap at `>= 1760px`)
- [ ] Confirm clean `EXIT GAME` button on Title & Pause modals returns exit code `0`
- [x] Trailer director synced to `487 VOICES` and `v3.0.0` (`store_kit/video/`)
