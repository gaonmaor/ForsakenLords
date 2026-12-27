# 02 — Notable Issues & Verified Solutions (Engineering Ledger)

> Every entry below reflects a real bug encountered in *Forsaken Lords* (`v0.1.0 → v1.57.0`), its exact root cause, and the reusable fix to carry into **all Wonky Wolf Games projects**.

---

## A. Godot Rendering, Shaders & Performance

| Issue / Symptom | Root Cause | Verified Solution |
| :--- | :--- | :--- |
| **`P99` frame spike (`38.11 ms`)** | `SyncFogTexture()` called `SetPixel()` 6,144× per frame across the C#→C++ boundary. | Reuse a single `byte[] _fogBytes` buffer, upload via `Image.SetData(...)`, and throttle updates to `0.08s` (**~24–26 ms P99, 102+ FPS**). |
| **Fog-of-War visual leaks** (enemy VFX, projectiles, dragon breath, corpses, hostile Relay progress) | `ConsumeSimEvents`, projectiles, and `MinimapControl` rendered enemy world state without visibility checks. | Strict fog-visibility culling in `ConsumeSimEvents`, projectile/breath rendering, and `MinimapControl` (plus `LocalFaction`-aware colors). |
| **Objective beacons hidden under 94%-opaque Fog** | In-world objective markers drew below `FogOverlay` (`ZIndex = 20`). | Added dedicated `OverFogBeaconCanvas` (`ZIndex = 25`) + pulsing `RELIC` / `TARGET` markers directly on the Minimap. |
| **Floating Quick Menu overlapped 2-row phone dock on selection frame** | `GrowDirection.Begin` defers `Control` expansion by 1 frame, so `GlobalPosition.Y` returned stale height. | Reserve pre-layout clearance (`ctxPlannedH`), raise short-phone 2-row dock offsets, and clamp continuously in `_Process` + add `HasQuickPopupDockOverlapForJudge()`. |
| **Phone `CMD -` panel disappeared off-screen right after desktop resize** | `ApplyResponsiveBottomLayout()` set `_contextPanel.AnchorLeft = 1f` on `>= 1520px` desktop and never reset it to `0f` in `phoneMode`. | **Always reset all 4 anchors** (`AnchorLeft/Right/Top/Bottom`) explicitly inside every layout-tier branch. |
| **Critical `StackOverflowException` crash on splash items** | `RunebladeOfDawn` / `OrbOfVenom` splash triggered recursive damage handling back into itself. | Pass an explicit non-recursive splash flag/guard so splash hits never re-trigger splash procs. |
| **Weird sheep/deer critter walking** | Idle nose-tilt, wrong sprite pivot, and instant wall-bounce loops. | Hoof-pivot anchoring, remove idle nose-tilt, `0.7s` post-wall-hit flee cooldown, and `cr.Timer <= 2.4f` idle dwell before grazing. |
| **Dead numeric `UnitDied` VFX** | Locale-sensitive number formatting / mismatched parsing skipped death FX on non-EN locales. | Always parse/serialize gameplay strings with `CultureInfo.InvariantCulture`. |

---

## B. Touch, Mobile & Cross-Resolution UI

| Issue / Symptom | Root Cause | Verified Solution |
| :--- | :--- | :--- |
| **WebAssembly tofu boxes (`[2605]`, `25B2`, `25BC`)** | Bundled `Cinzel`/`Rajdhani` TTFs lacked 10 Unicode glyphs (`★ ▲ ▼ → ✓ ✕ ■ ▶ ○ Δ`). | Replace missing glyphs with crisp ASCII (`*`, `->`, `-`, `x`), and run an automated **TTF `cmap` glyph audit** in `Tests/` against all C# string literals. |
| **Ambiguous cost labels (`20O` → `200`, `140O` → `1400`)** | Condensed/serif fonts render uppercase `O` almost identically to digit `0` when jammed after digits. | Use inline resource icon chips (`IconTimber` + `IconOre`) with per-resource red affordability tinting across 100% of buttons/DAGs; text fallback is always `"Timb • Ore"`. |
| **Touch scrolling dead inside modals** | Godot `ScrollContainer` ignores `InputEventScreenDrag` when `emulate_mouse_from_touch=false`. | Add a universal `_Input`/`_Process` touch-drag + inertia scroll controller wired to every `ScrollContainer` (explicitly skipping sliders). |
| **Hold-to-drag Box Select cancelled on real thumbs** | `0.42s` hold and `15px` `TapThresholdPx` killed the hold timer on natural thumb wobble; `_lassoVisual` drew at `ZIndex = 0`. | Tune to `0.28s` hold + `26px` pre-hold wobble tolerance (`14px` drag trigger), `ZIndex = 190`, live `BOX SELECT • N (+W wrk excl)` badge, and clean 2nd-finger pinch handoff. |
| **Selection dock overlapped `BUILD` drawer on phones** | Both bottom sheets displayed side-by-side at `vpW < 1040f`. | Make macro drawer (`HUD`) and selection dock (`CMD`) **mutually exclusive** on compact screens; never auto-re-pop `CMD` on phone unit tap. |
| **Modal footers (`LAUNCH`, `END GAME`) clipped or buried in scroll** | `ScrollContainer` minimum heights exceeded `412px`/`390px` short-phone viewports. | Bound scroll height to `Min(minH, vpH - chromeReserve)` and pin primary/exit actions strictly **outside** the `ScrollContainer`. |
| **Portrait `TECH` detail title truncated (`45 Tim...`)** | Single-line title included `"• Needs Lumber Mill"` even though the button right beside it already said `NEED MILL`. | Use compact portrait formatting (`isNarrowTech` at `vpW < 520f`) and remove duplicate prerequisite text from the title line. |

---

## C. Simulation, AI & Campaign Design

| Issue / Symptom | Root Cause | Verified Solution |
| :--- | :--- | :--- |
| **85 starter units & Heroes permanently trapped (`M6`, `M7`, `M8`, `X6`, `X8`)** | `SpawnCampaignBuildingSafe` packed `Barracks`, `Hovel`, and `SiegeWorkshop` tightly against `Keep`, sealing a `1×2` tile pocket (`(11,50)`–`(11,51)`); `SnapWalkableWorldPos` dropped heroes like `Marshal Bram`, `Lyra`, `Aldric`, and `Vex'ara` straight inside (`pathCount=1`). | Added `CanPlaceCampaignBuildingWithMargin(..., margin: 1)` first pass (relax only if corner-constrained), A*-verified `SpawnCampaignUnitSafe` scanning outward if sealed, removed dup `SiegeWorkshop`, and added permanent **48-start trap test** (`M6 Story`: `420s` timeout → **`68s` Victory**!). |
| **Worker Ore-starvation deadlock (`1,300–2,700` Timber vs `2–32` Ore)** | `RebalanceWorkerDuties` assigned too many Auto workers to Timber, then `MineOre -> GatherTimber` reversed them on the same tick (ping-pong!). | Alternate Ore/Timber on Auto workers, shift surplus non-manual Timber workers to Ore when `Ore < 120 && Timber > Ore + 350`, and guard reversal with `&& !oreStarved`. |
| **Xeno Rival AI stopped ascending Heroes (`Enemy Hero False`)** | `TryStartEnemyBuilding` morphed its last Drones into non-supply organic structures (`8 → 1` Drones) and failed to reserve Ore before `KeepTier 2`. | Protect `CountWorkers(Enemy) <= 2` from non-supply morphs and reserve Ore for Lair T2 + Hero on non-`Rush` styles once `SpawningPool` completes. |
| **Supply-capped AI stalled outside base (`36/36`, `39/39` pop)** | Defensive rally radius (`420f`) trapped large winning AI armies from finishing the match. | Added `decisiveKillPush` map-wide finisher wave (unburrowing siege units too) when `totalEnemyCombat >= 10 && totalEnemyCombat >= totalPlayerCombat * 2 + 4 && PopFree <= 4`. |
| **Dojo FIFO freezes, stolen workers & lost refunds** | `FindAvailableWorker` pulled quota-assigned economy workers; razed Dojos checked `tr.IsHiddenInside` after setting `State = Idle`; redirects/deaths leaked fees. | Add `IsWorkerEligibleForDojo` (idle/auto/surplus only), snapshot `wasInside`/`wasEnteringTraining` before resetting state, 100% refunds on cancel/raze/death, and centralize `ClearTransientOrders(u)`. |
| **Campaign/mode softlocks** | Full Hero Relic bag blocked Objective Relics; Tutorial Keep destruction in Step 4 didn't trigger Defeat; Survival overwrote unpicked blessings. | Overflow objective relics grant `+90 Ore` + wider `96f` pickup; trigger Defeat when `TutorialStep >= 4 && GetKeep(Player) == null`; guard `PendingBlessingChoices.Count > 0`. |

---

## D. WebAssembly (`.NET 10` / `2dog`) & HTML5 Audio

| Issue / Symptom | Root Cause | Verified Solution |
| :--- | :--- | :--- |
| **`ILLink IL2026` / `IL3050` warnings risking broken WASM saves** | Reflection-based `JsonSerializer.Serialize/Deserialize` in `PlayerProfileStore` and `RtsAiJudge`. | Source-generated `[JsonSerializable(typeof(PlayerProfileData))]` `JsonSerializerContext`, `#if DEBUG` around judge telemetry JSON, and `EscapeJsString(json)`. Result: **`0` trim warnings**. |
| **itch.io rejected HTML5 ZIP (`> 1000` files)** | Godot scanned `dist/` & `wwwroot/`, writing **558 stray `.import` files** into the staged web bundle. | Put `.gdignore` in `dist/`, `*.web/AppBundle/`, and `*.web/wwwroot/` AND explicitly exclude `*.import` in the ZIP staging script (**`605` POSIX files**). |
| **`NETSDK1005`: missing `net8.0` target in `project.assets.json`** | Running the `.NET 10` `TwoDogWeb` build overwrote shared `obj/project.assets.json`. | Keep main `<TargetFramework>net8.0</TargetFramework>`, `TwoDogWeb` conditional `net10.0`, and run `dotnet restore ForsakenLords.csproj` when switching back. |
| **WebAudio voice/SFX races & clipped subtitles** | Shared `voiceSeq` let SFX cancel narration; `900ms` fetch cutoff dropped uncached lines; missing duration metadata ended subtitles early. | Split `sfxVoiceSeq` + `narrSeq` (both bumped in `stopVoice()`), add `pendingAmbience` unlock queue, live `isVoicePlaying()` `-6 dB` ducking, `2800ms` uncached fetch cutoff, and static measured **`CineVoiceDurations`** table for all 33 cutscene `.ogg` clips. |

---

## E. Windows, PowerShell 5.1 & Godot CLI Tooling

| Issue / Symptom | Root Cause | Verified Solution |
| :--- | :--- | :--- |
| **Headless Godot / build script exit hangs** | Roslyn `VBCSCompiler` shared daemon stayed alive after `dotnet build`. | Always set `$env:UseSharedCompilation = "false"` in build/export scripts. |
| **PS 5.1 `2>&1` stdout-pipe deadlock & truncated `--import`** | Piping Godot output (`\| Select-String -First 15`) killed `--import` mid-run before `.ogg.import` files were written (making Judge see `453` instead of `456` voices!). | Always run Godot via `Start-Process` with `-RedirectStandardOutput` / `-RedirectStandardError` + `$null = $p.Handle` + watchdog timeout (`180s`). Never pipe live Godot processes. |
| **Judge CLI flag silently ignored** | `Main.cs` reads `OS.GetCmdlineUserArgs()`, which only captures args *after* `--`. | Always invoke `--path . -- --judge` (double-dash separator). |
| **SSD bloat (`22+ GB` in `dist/`)** | Retaining every historical Win64/APK/Web ZIP across rapid milestones. | Auto-prune old `dist/` packages after confirming itch.io uploads (keep latest 2–3 versions locally). |

---

## F. LAN Networking, Replays & Persistence

- **Missing snapshot fields silently desynced clients:** Explicitly sync `Commanders`, `Duty`, `Patrol`, `Alerts`, `DepletedTiles`, `Waypoints`, `Sleep`, `AttackGround`, `Retreat`, `Proj StartPos`, `HeroXpNext`, `RallyPoint`, `LarvaCharges`, and `AutoCastEnabled` — plus `try/catch` packet parsing and `NaN`/`Infinity`/enum-bounds validation.
- **Backward replay scrubbing left forests/ore permanently depleted:** Cache `_origTiles`/`_origRes` at replay start and restore via `Map.SetTile(x, y, _origTiles[k], _origRes[k])` inside `ReplayPlayer.Seek`.
- **Save-file forward-compatibility:** Keep War Ledger arrays at a minimum slot floor (`40+` slots) so adding new unit types never shrinks/corrupts older saves.
- **Back/`Esc` modal UX:** Always route `Esc` and Android Back through `TryCloseTopModal()` (dismissing Quick Menus/Radial Wheels first) before leaving Map Editor, Replay Theater, or pausing.
