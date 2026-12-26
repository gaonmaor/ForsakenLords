# Forsaken Lords — Living Roadmap, Regression Ledger & Backlog

> **Purpose:** Single source of truth so every bug fix earns a permanent automated regression guard (CoreTests and/or Judge v6), large-screen play never degrades, and ongoing self-improvement tasks are never lost when jumping onto urgent fixes.
>
> **Current Version:** `v1.24.0` | **Live itch.io:** https://gaonmaor.itch.io/forsaken-lords | **Repo:** https://github.com/gaonmaor/ForsakenLords

---

## A. Resolved Failures & Permanent Regression Guards

Every bug discovered by player screenshots, live testing, or Judge runs MUST stay paired with an automated check below:

| Version | Failure / Symptom | Root Cause | Fix Summary | Permanent Guard |
| :--- | :--- | :--- | :--- | :--- |
| `v1.3.0` | Phone Briefing modal (`M1: Lumber & Steel`) clipped `LAUNCH MISSION` / `BACK` footer | `ScrollContainer` `CustomMinimumSize.Y` exceeded short viewport height (`412px`) | Bounded scroll height `MathF.Min(minH, h - chromeReserve)` + pinned footers + thin gold scrollbars | Judge `40_phone_land_briefing_m1.png`, `44_iphone_short_briefing.png`, `46_phone_portrait_briefing.png`, `63_phone_land_briefing_x1.png` (`reqFound=2/2`, `hiddenFooters=0`) |
| `v1.3.0` | Title screen clipped `TUTORIAL` right edge & stats pill overlapped buttons on phone landscape | Fixed desktop bottom bar width | Responsive wrapping title bar + safe stats pill placement | Judge `39_phone_land_title.png`, `45_phone_portrait_title.png` (`checkTitleOverlap=true`, `clips=0`, `overlaps=0`) |
| `v1.4.0` | `P99` frame spike (`38.11 ms`) | `SyncFogTexture()` called `SetPixel` 6,144× per frame across managed→native boundary | Reusable `byte[] _fogBytes` + `SetData(...)` + `0.08s` throttle (**~24 ms P99, 104+ FPS**) | Judge Frame Pacing pillar (`p99Ms <= 28f`, `fps >= 90f`) |
| `v1.4.0` | Bottom toolbars obscured battlefield & building placement on touch/desktop | No global hide/show toggle; docks stayed open while placing buildings | Added `44px` `HIDE HUD ▼` / `SHOW HUD ▲` toggle + `HIDE ▼` dock toggle + auto-hide during placement | Judge `59_phone_land_placing_hovel.png` (`CANCEL`, `SHOW HUD`), `60_phone_land_tools_hidden.png` (`SHOW HUD`) |
| `v1.5.0` | Right selection menu hid part of the Build drawer on phones | Both `_drawerPanel` (`384px`) and `_contextPanel` displayed side-by-side at `vpW < 1040f` | Mutually exclusive bottom sheets on phone; open `CMD` drawer spans `OffsetLeft=124..OffsetRight=-10` | Judge `62_phone_land_build_drawer_open.png` & `77_iphone_short_build_drawer.png` (`GetBottomDockAuditRects()` zero-intersection check) |
| `v1.6.0` | Unreferenced orphan voice clips & stray `ForsakenLords.csproj.old.1` | Leftover scratch files after interrupted exports | Deleted stray `.old` & orphan `.ogg` files; added `Bulwark`/`Void Stinger`/`Leviathan` to ELITE quick-train | CoreTests `TestAll39UnitsAnd21BuildingsCatalogGuard` |
| `v1.7.0` | Cost labels like `20O`/`140O` visually read like `200`/`1400`, inconsistent `O•T` vs `T•O` order | Jammed uppercase `O` right after digits in button templates | Standardized `FormatCost` / `FormatCostTight` (`Timber T • Ore O`) across HUD & Tech DAGs | CoreTests `TestNoAmbiguousCostLabelsStaticGuard` |
| `v1.7.0` | Phone `DUTY` tab clipped `Build / Repair` `−`/`+` buttons 7px past `y=412` | Vertical stack (`idleCard` + 3 × `44px` rows) exceeded `230px` drawer height | Redesigned into 3-column horizontal cards (`Timber` \| `Ore` \| `Build / Fix`) with full `44px` buttons | Judge `68_phone_land_tab_duty.png` (`915×412`) & `76_iphone_short_tab_duty.png` (`844×390`) |
| `v1.7.0` | Pause `MAIN MENU` buried inside scroll area on short phones | Only `RESUME MATCH` was pinned above scroll | Pinned **`RESUME MATCH` \| `END GAME`** strictly outside scroll area across all Pause tabs & viewports | Judge `51_phone_land_pause_game.png` & `74_desktop_pause_1920x1080.png` (`reqFound=2/2`) |
| `v1.7.0` | `CMD` & `Action` menus felt oversized across screens | Generous padding (`16×14`/`18×12`), tall cards (`76×74`), large tiles (`92×78`) | Trimmed `CMD` (`-44px` desktop / `-16px` phone), `Action` dock (`-22..48px`), compact cards/portraits | Judge `72_desktop_hud_1280x720.png`, `73_desktop_hud_1920x1080.png`, `62_phone_land_build_drawer_open.png`, `55_phone_land_xeno_hud.png` |
| `v1.8.0` | Armory star counter showed `/42` instead of `/48` (16 missions × 3 stars) | Hardcoded denominator from old 14-mission campaign | Updated to `/48` + upgraded Mastery Aura 6-rune orbiting glow | CoreTests `TestAll16CampaignMissionsIntegrityGuard` |
| `v1.8.0` | Longest endgame briefings (`M8`, `X8`) unverified on shortest phone (`844×390`) | Judge only checked starter `M1`/`X1` briefings | Added `M8`/`X8` endgame checks on `844×390` + live tab `•` badges + 50-match tourney | Judge `78_iphone_short_briefing_m8.png`, `79_iphone_short_briefing_x8.png` (`reqFound=2/2`, `0` clips) |
| `v1.11.0` | Queued units lacked visual icon strip & `TRAIN` queue icons initially pushed row 3 slightly down on 720p | `_keepQueueIconRow` sat on its own vertical row inside `TRAIN` | Raised queue cap to **`6`** (single crisp row), added clickable tap-to-cancel portrait queue strips inline in `TRAIN` (`kr` row) & building `Action` dock (`100%` refund, LAN-synced) | CoreTests `TestQueueCap6AndCancelAnySlotRefunds` + Judge `80_desktop_queue_icons.png` & `81_phone_land_queue_icons.png` |
| `v1.12.0` | Dojos (`ActiveTraineeIds`) & Xeno `TRAIN` bar didn't show queued trainee icons / aggregate queue count | Only `b.TrainQueue` populated the icon strip | Added `SyncDojoQueueIconStrip`, Xeno aggregate `Q: N` counter, and `82_desktop_mastery_aura.png` verifying 6-rune Mastery Aura + Dojo trainee icons | Judge `82_desktop_mastery_aura.png` |
| `v1.13.0` | Dojo trainees (`ActiveTraineeIds`) couldn't be cancelled from their icon strip; Xeno `Spawning Pool` 6-unit queue lacked dedicated Judge coverage | Dojo slots rendered as static `PanelContainer` without `CancelDojoTrainee` command | Added `SimulationWorld.CancelDojoTrainee` (100% Ore/Timber refund, releases unit Idle at door), LAN `NetCmdKind.CancelDojoTrainee = 28`, clickable Dojo cancel buttons, and Xeno 6-queue Judge shot | CoreTests `TestCancelDojoTraineeRefundsAndReleasesWorker` + Judge `83_xeno_queue_icons.png` |
| `v1.14.0` | Uppercase `O` in `20 O`/`140 O` serif card costs still resembled `0` at small phone DPI; trailer & web log text carried stale `v1.0.2`/`427` numbers | Text-only cost labels on `BUILD` & `TECH` cards; static `Write-Host` string in `build_web_release.ps1` | Added inline `SpriteVault.IconTimber` + `IconOre` resource cost chips with per-resource affordability tinting on `BUILD` & `TECH` cards, dynamic web audio staging counts, and updated `TrailerDirector.cs` (`16-mission`, `453` voices, `Bulwark`/`Void Stinger`/`Broodlord`) | CoreTests `TestInlineResourceIconCostChipsGuard` + Judge `62_phone_land_build_drawer_open.png` & `67_phone_land_tab_tech.png` |
| `v1.15.0` | Selected-building `Action` dock tiles still rendered text `210 T • 240 O` / `45 O` beside the new icon-based `BUILD` cards; full 6-unit queues lacked 1-tap `Cancel All` | `AddCmdTile` lacked optional `costTimber`/`costOre` icon row; `SyncQueueIconStrip` had only per-slot cancel buttons | Extended `AddCmdTile` with inline `IconTimber`/`IconOre` cost chips + per-resource red affordability tint across Iron Crown, Xeno Hive, Tower & Upgrade tiles; added 1-tap `×` `Cancel ALL` chip when `TrainQueue.Count >= 2` | CoreTests `TestActionDockIconCostsAndCancelAllGuard` + Judge `72_desktop_hud_1280x720.png` & `83_xeno_queue_icons.png` |
| `v1.16.0` | Remaining `TRAIN`, `ELITE`, `Xeno TRAIN` & `Xeno HIVE` drawer buttons still used `T`/`O` text labels (`10 T·30 O`, `45 O`) | `MakePortraitButton` rendered single flat `Button.Text` without icon cost row | Upgraded `MakePortraitButton` with `showIconCost` portrait + title + inline `IconTimber`/`IconOre` row & live per-resource affordability tinting across all Iron Crown & Xeno drawer buttons | CoreTests `TestPortraitButtonIconCostsGuard` + Judge `65_phone_land_tab_train.png`, `66_phone_land_tab_elite.png`, `69_phone_land_xeno_train.png`, `83_xeno_queue_icons.png` |
| `v1.17.0` | Spectator / LAN Tournament banner lacked rolling income/min and combat army lead deltas | Only `Player` rolling income was sampled; `_spectatorLbl` omitted army count & rate lead | Added symmetric `RecordFactionIncome`, `EnemyTimberIncomePerMin`/`EnemyOreIncomePerMin`, `GetCombatArmyCount(FactionId)`, and live `Δ` army & income/min telemetry in `_spectatorLbl` | CoreTests `TestSpectatorEnemyIncomeAndArmyDelta` |
| `v1.18.0` | Bestiary cards showed jammed `45O 0T`/`35O 15T` (`450 0T`!), Mercenary Guild / Hero / Cmdr / Revive tiles & Victory `HARVESTED` still used jammed `O`/`T` | Static guard didn't include `CostOre}O`/`CostTimber}T`/`Harvested}O`/`Harvested}T` | Replaced Bestiary costs with inline `IconTimber`/`IconOre` chips, converted Mercenary/Cmdr/Hero/Lieutenant/Revive tiles to `AddCmdTile` icon costs, spaced Victory `HARVESTED`, and hardened static guard | CoreTests `TestNoAmbiguousCostLabelsStaticGuard` + Judge `50_phone_land_bestiary.png` & `57_desktop_bestiary_portraits.png` |
| `v1.19.0` | New Spectator `Δ` strip & Xeno 6-queue `[×]` Cancel-All on shortest `844×390` phone lacked dedicated visual Judge checks; `ITCH_STORE_PAGE.md` was stale at `v1.9.0` | Added stages `83` & `84` to Judge v6 (`86` shots / `47` checks) and updated `ITCH_STORE_PAGE.md` to `v1.19.0` | Visually verifies `84_desktop_spectator_delta.png` & `85_iphone_short_xeno_queue.png` (`0` clips/overlaps/overflows) | Judge `84_desktop_spectator_delta.png` & `85_iphone_short_xeno_queue.png` |
| `v1.20.0` | Interactive Tech Tree DAG nodes still drew `T`/`O` text labels; `1920×1080` Action dock stretched across empty dead width | `TechNode` held only string `CostText`; `_contextPanel` spanned `drawerW..vpW` on Full HD+ | Upgraded both Iron Crown & Xeno `TechTreeCanvas` DAGs to draw inline `IconTimber`/`IconOre` textures; capped `_contextPanel` right-aligned (`max 920px`) on `>= 1520px` displays for even more open battlefield | CoreTests `TestTechTreeIconCostsAndWideCapGuard` + Judge `64_phone_land_tech_tree.png`, `71_phone_land_xeno_tech_fit.png`, `73_desktop_hud_1920x1080.png`, `75_desktop_tech_tree_1920x1080.png` |
| `v1.21.0` | Desktop `BattleSetup` modal wrapped `BACK` onto an orphan 2nd row and left an empty 6th slot in the `3×2` map grid | Footer button widths summed to `628px` (> `~600px` card width); 5 maps in a 3-col grid | Tightened footer buttons (`546px` total, crisp single row!) and added a 6th **`RANDOM MAP`** button for balanced `3×2` symmetry + quick skirmish variety | CoreTests `TestBattleSetupSymmetryGuard` + Judge `34_battle_setup_ai_styles.png` |
| `v1.22.0` | Desktop `Save / Load` modal showed `SLOT 3` half-clipped in scroll area; Google Play & Steam packaging prep lacked a dedicated release checklist | Modal card height was `500px` with `10px` list gap | Raised `Save / Load` desktop card height to `588px` (`8px` gap) so all 4 slots (`AUTO-SAVE`, `SLOT 1–3`) display unclipped; added `store_kit/RELEASE_CHECKLIST.md` | Judge `22_save_load_modal.png` & `53_phone_land_save_load.png` |
| `v1.23.0` | Event toasts (`_toastLane`) overlapped `_missionPill` and stale Survival toasts bled into Tutorial start | `_toastLane.OffsetTop` hardcoded to `72f` when banner hidden; `BindWorld` didn't clear `_toasts` | Centralized `_toastLane.OffsetTop` inside `ApplyOverlaySafeZones` (clears both `_bannerPanel` and `_missionPill`), refreshed on pill visibility changes, and added `ClearToasts()` called from `BindWorld` | CoreTests `TestToastLaneSafeZoneAndClearGuard` + Judge `19_survival_and_shrines.png` & `20_radial_wheel_and_tutorial.png` |
| `v1.24.0` | Orphan `HIDE HUD ▼` button floated in Spectator mode; Hero Merchant Shop still showed `\n45 O`/`\n65 O`/`\n80 O` text; `ELITE` abbreviated `Ironbrk` | Early return in `ApplyResponsiveBottomLayout()` skipped `_toolsToggleBtn`; last 3 `AddCmdTile` callers lacked `costOre:` | Hidden `_toolsToggleBtn` in Spectator/Replay/Editor modes, converted Merchant tiles to inline `IconOre` chips (**100%** HUD icon cost coverage), and unabbreviated `Ironbreaker` | CoreTests `TestMerchantIconCostsAndSpecialHudGuard` + hardened `TestNoAmbiguousCostLabelsStaticGuard` + Judge `84_desktop_spectator_delta.png`, `66_phone_land_tab_elite.png` & `11_combo_dojo_and_champion.png` |

---

## B. Multi-Resolution & Large-Screen Guardrails

Every release must pass **`0` clips, `0` overlaps, `0` hidden footers, `0` bad HScrolls, `0` text overflows** across:

- **Large Screens (Desktop / 1080p / QHD / 4K):**
  - `1280×720` (`Desktop_HUD_1280x720`): `CMD` drawer & `Action` dock side-by-side (`drawer.End.X < ctx.Position.X`), open battlefield ≥ 52% viewport height.
  - `1920×1080` (`Desktop_FullHD_1920x1080`): side-by-side docks, open battlefield ≥ 62% height, Pause modal has pinned `RESUME MATCH` + `END GAME` + `EXIT TO DESKTOP`, Tech DAG stays crisp at **100% scale** (never mobile-shrunk).
  - `2560×1440` & `3840×2160`: `UiScalePolicy` MUST stay `UiLayoutTier.Desktop`, `IsCompactHud == false`, logical height `>= 720`.
- **Tablet:** `1024×600` (`Tablet_HUD_1024x600`): clean top bar (`MENU`, `CAMP`), `46px+` touch targets.
- **Phone Landscape:** `915×412` & `844×390`: ALL 7 drawer tabs (`BUILD`, `TRAIN`, `ELITE`, `TECH`, `DUTY`, Xeno `TRAIN`, Xeno `HIVE`), `M1`/`X1` briefings, Tech Tree `FIT / 100%` toggle, `Pause`, `Workshop`, `Save/Load`, `LoreCodex`, `Bestiary`.
- **Phone Portrait:** `430×932`: `Title`, `Briefing M1`, `Campaign`, `BattleSetup`.

---

## C. Active Self-Improvement Backlog (Return Here After Fixes!)

### Priority P1 — Gameplay Depth & Polish
- [x] **Campaign Mission Briefing Audit (`M1..M8`, `X1..X8`):** Verified all 16 missions via `TestAll16CampaignMissionsIntegrityGuard` + Judge `M8`/`X8` endgame briefings on `844×390` (`v1.8.0`).
- [x] **Campaign Mastery Hero Skin / Aura Visuals:** Upgraded equipped Sunforged / Frost / Void Mastery Auras with 6 glowing color-matched orbiting rune motes in `WorldRenderer.cs` (`v1.8.0`).
- [x] **Bespoke Voice Lines for `Sunshield Bulwark` & `Void Stinger`:** Generated & wired 12 cycling `gemini-3.8-flash-tts` clips for `RoyalGuard` (**453 total voices**!) (`v1.9.0`) + bespoke eerie high-pitch assassin bio-click/hiss/screech cycle for `VoidStinger` in `PlayXenoCreatureBioCycle` (`v1.10.0`).
- [x] **Balance Tuning Pass (30 → 50-match tourney):** Expanded to 50 matches across all 5 maps × 10 tactical compositions — **Iron Crown 28 (56%) vs Xeno Hive 22 (44%)** (`v1.8.0`).

### Priority P2 — Visuals, UX & Store Polish
- [x] **Fresh itch.io Store Trailer & Screenshots:** Rendered fresh 34s 720p60 H.264 trailer (`store_kit/video/ForsakenLords_v1.14.0_Trailer_720p60.mp4`, 51.1 MB) featuring `Sunshield Bulwark`, `Void Stinger`, `Spore Broodlord`, `16-Mission Campaign` & `453` voices + refreshed `BUILD`/`TECH` inline icon screenshots (`v1.14.0`).
- [x] **Compact `CMD` Drawer Notification Dots & Tab Memory:** Added live zero-shift `•` badges on `DUTY`, `TRAIN`, and `TECH` (`v1.8.0`) plus cross-match `_savedDrawerTab` persistence (`v1.10.0`).
- [x] **Large-Screen Minimap & Replay Upgrades:** Scaled minimap to `244×172` on `>= 1760px` displays and added color-coded `ReplayBookmarkTrack` diamond markers below the Replay Theater scrub bar (`v1.9.0`).
- [x] **Zero-Warning Release Build:** Eliminated Release warnings (`_judge`/`_trailer`/`runJudge` + `CS8602` in `RtsHud.cs`) (`v1.8.0`).

### Priority P3 — Long-Term Vision
- [ ] **LAN Tournament / Spectator Polish:** Spectator unit-count / income delta strip and optional 2-v-2 AI co-op skirmish slots.
- [x] **Google Play / Steam Packaging Prep:** Documented non-secret release checklist (`store_kit/RELEASE_CHECKLIST.md`) covering AAB signing, offline-first permissions, SteamPipe excludes, and pre-flight gates (`v1.22.0`).

---

## D. Build & Release Invariants (Do Not Break)
- Keep `ForsakenLords.csproj` main `<TargetFramework>net8.0</TargetFramework>` and `TwoDogWeb` conditional `<TargetFramework>net10.0</TargetFramework>`.
- Set `$env:UseSharedCompilation = "false"` when running `build_windows_release.ps1` / Godot headless exports to prevent Roslyn `VBCSCompiler` exit hangs.
- Keep `Scripts/Core/*.cs` 100% pure C# (zero `Godot`, zero `System.Linq`, zero reflection JSON).
- Keep WebAssembly HTML5 zip strictly `< 1000` files (`itch.io` limit).
- Never print, log, or commit `GEMINI_API_KEY` or `ITCH_API_KEY`.
- Zero third-party game/franchise/unit names in player-facing text, tooltips, lore, or store docs.
- Always run `dotnet build` (`0/0`), `CoreTests` (`100%`), `Judge v6` (`0` clips/overlaps/hidden footers/overflows, `100/100`), **visually inspect new screenshots via `read_file`**, then publish & verify `butler status gaonmaor/forsaken-lords`.
