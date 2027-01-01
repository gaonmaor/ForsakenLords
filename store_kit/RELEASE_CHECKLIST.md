# Forsaken Lords — Store Release Checklist (itch.io, Google Play & Steam)

> Keep this checklist green before shipping any public store build. Never commit keystores, passwords, or API keys.

## 1. Automated Pre-Flight Gates (`v2.9.0` — LIVE on itch.io!)
- [x] `dotnet build ForsakenLords.csproj -c Release` → `0 Warning(s), 0 Error(s)`
- [x] `dotnet build ForsakenLords.csproj -c Debug` → `0 Warning(s), 0 Error(s)`
- [x] `dotnet run --project Tests\ForsakenLords.Tests.csproj -c Release` → **`739 passed, 0 failed`**
- [x] `CampaignPlaytestJudge` → **`94 / 100`**, **`48/48` wins** across all 16 missions & 3 difficulties (`Story=100`, `Feat=100`, `Diff=94`, `Fun=85`, `Tutorial=True 5/5`, `Survival=W7 5800`, `Archive 538.0 KB / 10 MB`, `94.5%` saved)
- [x] `godot --path . --disable-vsync -- --judge` → **`97 / 100` S-Tier (Genre Benchmark)**, `0` clips / `0` overlaps / `0` hidden footers / `0` bad HScrolls / `0` text overflows / `0` collapsed labels across **`95` screen states / `137` captures** (`144.4 FPS`, Avg `6.92 ms`, P95 `15.61 ms`, P99 `27.8 ms`, Boot `1.5 ms`, `Touch & Desktop HUD 15/15`, `Idle Worker Verified=True (392)`, `OrphanNodeDelta=0`, `STDERR_BYTES=0`)
- [x] Visually inspected `33`, `07`, `136`, `14` via `read_file`
- [x] Refreshed `store_kit/screenshots/` (`33`, `07`, `136`, `14`)
- [x] Verified `ForsakenLords.csproj` main `<TargetFramework>net8.0</TargetFramework>` and `TwoDogWeb` conditional `<TargetFramework>net10.0</TargetFramework>`

## 2. itch.io (Web HTML5, Windows Win64, Android APK)
- [x] `build_windows_release.ps1` → `dist\ForsakenLords_v2.9.0_Win64.zip` (`134.30 MiB`, live build `#3019922`, `99.79%` delta savings)
- [x] `setup_and_build_apk.ps1 -SideloadRelease` → `dist\ForsakenLords_v2.9.0.apk` (`130.41 MiB`, live build `#3019924`, `63.84%` delta savings)
- [x] `build_web_release.ps1` → `dist\ForsakenLords_v2.9.0_Web_HTML5.zip` (`151.93 MiB`, `636` POSIX files, `0` backslashes, `CSPROJ_DIFF=EMPTY`, live build `#3019931`, `99.65%` delta savings)
- [x] `butler status gaonmaor/forsaken-lords` shows `√` on `windows`, `android`, `html5` (`2.9.0` — live `13:11 +02:00`: `windows #3019922`, `android #3019924`, `html5 #3019931`)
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
- [x] Trailer director synced to `487 VOICES` and `v2.9.0` (`store_kit/video/`)
