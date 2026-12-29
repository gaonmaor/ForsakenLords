# Forsaken Lords — Master Perfection Roadmap V2 (Waves 76–81)

> **Goal:** Elevate *Forsaken Lords* (`v1.73.0` -> `v1.76.0+`) from "pretty good" to **100% professional, genre-benchmark AAA polish** across animations, sprite consistency, battlefield readability, larger varied strategic maps, living world environments, and deep multi-stage narrative campaigns.

---

## 1. User Feedback & Past Pitfalls Addressed

### Current User Feedback (2026-12-29)
1. **Clunky/unrefined animations & pose identity shifts:** Some animations snap abruptly, tear down the center, or drift off their shadows/feet; units visibly change armor/color/weapons/species/size between idle, walk, attack, back, carry, mounted, and hero/officer poses.
2. **Unclear battlefield circles:** Too many overlapping unexplained rings (up to 6–9 concentric rings on a single selected Hero Commander, cosmetic HQ circles impersonating mechanics, always-spinning building arcs, permanent unit/worker/creep hoops).
3. **Small, repetitive 2-base maps:** Only 5 presets (`88×60` / `96×64`), 3 of which share the same ring-moat + 4-bridge template, always fixed bottom-left vs top-right starts.
4. **World environment could be richer & more alive:** Mostly only `ObsidianCaldera` has rich biome props/music; flat `Elevation=2` plateaus lack rock walls/ramps; landmarks (except Obelisk) are static; ambient critters & clouds don't scale with map size.
5. **Short, repetitive, low-investment campaigns:** 14/16 missions end in 45–87s with **100% Keep HP** across all 48/48 runs; `SunkenCitadel` unused; 9/16 are plain `DestroyStronghold`; rigid 3-beat monologues with no multi-stage objectives, allied bases, rescues, escorts, warded citadels, or rival banter arcs.

### Known Project Pitfalls to Guard Against
- **Godot `.import` requirement:** Every added/replaced `.ogg` or `.png` must run `Godot --headless --path . --import --quit-after 5` before exports.
- **Web HTML5 budget:** Keep ZIP strictly `< 1000` POSIX files (currently `636` files) and `git diff ForsakenLords.csproj` empty after `build_web_release.ps1`.
- **Pure C# core:** `Scripts/Core/*.cs` must contain zero `Godot`, zero `System.Linq`, zero reflection JSON.
- **No third-party franchise terms:** Zero legacy names in player-facing text, tooltips, lore, voices, or store docs.
- **Judge lockstep:** `RtsAiJudge.cs` Stage 121 checks `SquadZoneCirclesDrawnLastFrame`; `CampaignPlaytestJudge.cs` penalizes `-12` per missing voiced beat file; `CoreTests.cs` guards presets `0..4` dimensions and symmetry.

---

## 2. Audit Findings Summary (2026-12-29)

| Pillar | Key Quantitative / Root-Cause Findings |
|---|---|
| **Sprites & Animations** | 210 PNGs audited. Off-model `192px` `*_attack_back`/`*_cast_back`/`*_down_back` batch breaks identity across 25+ units (`champion`, `arbalest`, `lt_stormrider`, `void_stalker`, `griffin`, `xeno_ravager`, `cerebrate`, `spitter`, `spore_lurker`, `leviathan`, `mutalisk`, `ironbreaker`, etc.). 21 sprites have severe interior white pockets (`2.6%–20.2%`). Width-based scaling + `-0.24*h` mid-shin pivot causes 15–44% scale pops & 19px foot jumps. `fantasy_sprite.gdshader` shears walking/galloping units at `uv.x = 0.5`. Hero/Officer promotion swaps silhouettes (`Dragon`/`KnightRider` -> footman hero; Enemy non-Xeno -> `HeroDreadlord`). Detached shadows/overlays ignore lunge/recoil/hop. |
| **Battlefield Circles** | Zero circular overlays in shaders; all in `WorldRenderer.cs`. Major offenders: `108px` cosmetic Keep ring, T3 Keep/Overhive permanent circles, decorative `StarwardenObelisk` ring impersonating a Relay, 10+ always-spinning/training building arcs, permanent rings on idle/working units/Xeno-on-creep/buffed/Militia/unselected flyers/Lt/Commander, single-unit selection popping `220px` Squad Zone hoops, unlabeled `190/210px` aura & range rings, and bright resting Creep/Beacon/Shrine rings. |
| **Maps & Environment** | Memory is only ~36 B/tile (`128×88` = ~406 KB), so WebAssembly easily supports `112×76` and `128×88`. Real blockers: unchunked `Sprite2D` prop nodes, hardcoded `maxExpansions=3200`, `0..4`/`%5` preset clamps across `Main.cs`/`PlayerProfile.cs`/`WorldMap.cs`/`RtsHud.cs`, and `camps[0]/[1]` erasing flanking cliffs on `TwinFords`/`ObsidianCaldera`/`SunkenCitadel`. |
| **Campaign & Story** | `CAMPAIGN_JUDGE_REPORT.md` v1.73.0: 48/48 W, Composite 93/100, Fun 84/100, Story 100/100, Diff 92/100 — **but** 14/16 end in 45–87s with 100% Keep HP and 3 Forsaken missions flagged too easy (`M4`/`M5`/`M7`). Single-goal `MissionSpec`, 1-line clipped `22px` `_missionPill`, only `{Player, Enemy, Neutral}` factions, stale `M3_FLANK_SWARM`..`X7_CROWN_ARMADA` action IDs, no multi-line dialogue queue, camera pan disabled after `t=6s`. |

---

## 3. Six-Wave Execution Plan

### Wave-76 — Battlefield Circles De-Clutter + Shader/Animation Engine + Sprite Normalization
- [x] Create `Docs/PERFECTION_ROADMAP_V2.md`
- [ ] Remove cosmetic/redundant building & landmark rings, permanent unit ring soup, and gate/label tactical aura, range, Squad Zone, Creep, Beacon, and Shrine rings (`WorldRenderer.cs`, `RtsHud.cs`, `RtsAiJudge.cs` Stage 121).
- [ ] Fix `fantasy_sprite.gdshader` center-seam tearing (`smoothstep`) and over-broad team tinting.
- [ ] Fix `WorldRenderer.cs` / `Entities.cs` / `SimulationWorld.cs` C1 attack curves, `IsBossSlam`, `facingNorth` hysteresis, continuous `u_bank`, speed-scaled damped `AnimPhase`, continuous cavalry gallop, worker gather sync, shadow/overlay `VisualOffset` anchoring, corpse facing/flyLift/foot pivot, foot-anchored spawn ease-out, and multiplicative status tints.
- [ ] Fix `SpriteVault.cs` `PreservesOwnOfficerSprite`, preserve mounted/flying/siege Hero silhouettes, gate Enemy Dreadlord override, and prevent north-facing siege reload flips.
- [ ] Run `Tools/NormalizeUnitSprites.py` across all 210 PNGs (interior white-pocket removal, `256×256` foot-locked normalization at `x=128, y=242`, pose body-height matching, dark back/carry luminance matching).
- **Gate:** Debug/Release/Tests `0W/0E`, `CoreTests` 100% PASS, `CampaignPlaytestJudge` 48/48 W, live windowed `Godot Judge v6` S-Tier (`STDERR=0`), before/after contact-sheet inspection, commit & push.

### Wave-77 — AAA Unit Pose Identity Unification & Missing Back-Pose Art (`image-generator`)
- [ ] Batch 1: Regenerate worst identity-breaking poses (locked to canonical `BASE` sprite & hex palette): `champion`, `arbalest`, `lt_stormrider`, `void_stalker`, `griffin`, `acolyte_cast_back`, `xeno_ravager`, `xeno_cerebrate`, `xeno_spitter`, `xeno_spore_lurker`, `xeno_leviathan`, `xeno_mutalisk`, `ironbreaker`.
- [ ] Batch 2: Regenerate weapon/wing/color mismatches: `dawnstrider`, `sunlance`, `windstrider_back`, `warden_attack_back`, `pyromancer`, `commander`, `templar_attack_back`, `archer_attack_back`, `lt_vanguard_attack_back`, `peasant_carry_back`, `bone_colossus`, `forest_golem_attack_back`, `hero_warlord_attack_back`, `xeno_brood_queen_cast_back`, `xeno_scytheling_attack_back`, `xeno_drone`.
- [ ] Batch 3: Generate missing high-impact back poses (`broodlord`, `ballista_fired_back`, `trebuchet_fired_back`, `royal_guard`, `sapper`, `void_stinger`, `bile_bomber`, `lieutenant`, `champion_cast_back`) and wire in `SpriteVault.cs`.
- **Gate:** Contact-sheet visual verification, `Godot --import`, full test + Judge v6 suite, commit & push. **Itch Checkpoint `v1.74.0`** (3 platforms via `butler`, GitHub tag).

### Wave-78 — Larger Hand-Crafted Strategic Maps (`112×76` & `128×88`) & Multi-Base Architecture
- [ ] Centralize `MapPreset` metadata (`WorldMap.GetPresetMeta`) and remove hardcoded `0..4` / `% 5` clamps.
- [ ] Area-scaled A* `maxExpansions`, O(1) ground connected-component ID grid, **16×16-tile prop chunk culling** in `WorldRenderer.cs`, dynamic `CameraTouchController.MinZoom`, AI `maxKeeps = 3–4` on large maps, cliff-erasure bug fix on existing presets.
- [ ] Add 6 handcrafted presets: `ShatteredArchipelago` (`128×88`), `BastionHighlands` (`112×76`), `TwinContinents` (`128×88`), `SunkenRuinsCrossroads` (`112×76`), `CalderaRing` (`128×88`), `EmeraldDelta` (`112×76`).
- [ ] Upgrade Battle Setup map picker to scrollable card grid with dimensions & tactical badges.
- **Gate:** Full tests + `128×88` Archipelago live Judge v6 frame-pacing check, commit & push.

### Wave-79 — Rich Living World Environment, Terrain Depth & Biome Life
- [ ] Terrain shader shallow-water turquoise rims, animated shoreline foam, shaded south-facing `Elevation=2` cliff faces + carved ramp cues, per-biome ground tint/texture palettes, contiguous stepped-stone/plank fords (`CarveFord`).
- [ ] Biome props & new animated landmarks (`HarborLighthouse`, `BrokenAqueduct`, `AncientGateArch`, spinning `Watermill`, fluttering `RuinedCastle`, sun-mote `VarionStatue`, sparking `CrashedPod`).
- [ ] Area-scaled ambient wildlife (`36–48`) & clouds (`12–16`), leaping fish, butterflies/dragonflies, soaring eagles/seabirds, volcanic ash/ember storms, ford splash ripples, road dust puffs, and coastal/highland/ruin ambience tracks.
- **Gate:** Full tests + live Judge v6 + multi-biome screenshot inspection, commit & push. **Itch Checkpoint `v1.75.0`**.

### Wave-80 — Multi-Stage Narrative Campaign Engine
- [ ] Extend `FactionId` (`Ally = 3`, `Rogue = 4`) + diplomacy matrix & `HoldNeutralTruce`.
- [ ] Add `ShieldNodeGroupId`/`IsGate`/`IsObjectiveNode` + 1-line ward damage reduction in `ApplyDamageToBuilding`.
- [ ] Add `MissionStageSpec[]`, new `MissionGoalKind` (`BreakWards`, `RescueGarrisons`, `EscortConvoy`, `HoldRelaysTimer`, `SlayBosses`), `AllowEarlyStrongholdVictory`, `GetPrimaryObjectiveTarget()`, `RescueGroup`, `EscortConvoy`, `UpdateAllyAi`, `CampaignMapOverlay`, and backward-compatible `WorldSaveCodec` fields.
- [ ] Upgrade HUD: collapsible multi-stage **Objective Card**, **Boss/Ward Shield Bar**, **Stage Transition Story Banner**, **`Queue<CutsceneEntry>` dialogue queue**, interruptible camera glide, radio banter mode, Ally/Rogue tints, and Ward Dome VFX.
- [ ] Upgrade `CampaignPlaytestJudge.cs` to drive bot via `GetPrimaryObjectiveTarget()`, `maxSimSec = 540f`, and `IsSubtitleOnly` banter support.
- **Gate:** Full tests + Judge v6, commit & push.

### Wave-81 — Re-Author All 16 Campaign Missions (M1–M8, X1–X8) + Bespoke Voices + Final AAA Release (`v1.76.0`)
- [ ] Clean stale `M3_FLANK_SWARM`..`X7_CROWN_ARMADA` action IDs; re-author all 16 missions across varied presets (zero consecutive repeats, showcasing `SunkenCitadel` & new large maps) with 2–3 evolving stages, visible rescue pens, escort convoys, 3-way battles, Kael betrayal/redemption arc, and Vex'ara/Krax'thul rivalry.
- [ ] Target pacing: Starters `2–3m`, Mid-arc `3.5–5m`, Finales `5–7m`, with real Veteran/Forsaken Keep tension while maintaining `48/48` W.
- [ ] Synthesize new bespoke story voice clips via Gemini TTS (Web ZIP `< 1000` files).
- **Gate:** `CoreTests` 100% PASS, `CampaignPlaytestJudge` (`48/48 W`, Fun >= 90, Story 100, Diff >= 92), live Judge v6 (`>= 98/100 S-Tier`, `STDERR=0`), full 3-platform itch.io release **`v1.76.0`**, GitHub tag, and roadmap updated with final metrics.
