# 01 — Forsaken Lords Retrospective (`v0.1.0 → v1.57.0`)

**Project:** *Forsaken Lords: Chronicles of the Shattered Crown* (Wonky Wolf Games #3)  
**Stable Release:** `v1.57.0` (`2026-12-27`, Git tag `1ee225b`, docs `4e8b8e7`)  
**Live itch.io:** `windows #2920388` · `android #2920394` · `html5 #2920403`

---

## Verified Project Snapshot (`v1.57.0`)

| Metric | Value | Notes |
| :--- | :--- | :--- |
| Git History | `379` commits | 3 retained milestone tags (`v1.55.0`–`v1.57.0`) |
| Codebase (`Scripts/`) | `47,690` LOC C# | `Scripts/Core/`: `18,639` lines (`SimulationWorld.cs`: `9,587` non-blank lines); `RtsHud.cs`: `9,735` non-blank lines (`10,274` raw lines) |
| Visual Assets | `426` PNG sprites | `39` units/monsters, `45` structure/tier models, `53` portraits (`39/39` units), `16` relic icons, `11/11` upgrade icons |
| Audio Assets | `22` music · `5` ambience · `78` SFX (`76` WAV + `2` proc) · `456` voices | Full Gemini 3.8 Flash TTS cycling + per-species alien bio-acoustics + WebAudio bridge |
| Tooling (`Tools/`) | `49` scripts (`.py` / `.ps1`) | Sprite, portrait, relic, music, wolf howl, and TTS generators |
| Automated Core Suite | **`443 passed, 0 failed`** | `0` warnings / `0` errors across Debug & Release (`net8.0`) |
| Windowed Judge v6 | **`100 / 100` S-Tier** | `80` screen states / `119` shots · `102.4 FPS` · `26.23 ms P99` · `0.8 ms` boot · `0` clips/overlaps/hidden footers/overflows · `Enemy Hero True` |
| Campaign Playtest Judge | **`86 / 100`** | `48` runs (`42W / 5L / 1T`) · `16/16` Story wins · `0` trapped starter units/heroes · `Diff=86 Fun=69 Story=94 Feat=100` |
| Retrospective Archive | `380.4 KB / 10 MB` cap | GZip `.flrep.gz` replays (`14,486.9 KB` raw → **`97.4%` compression**) |
| Package Sizes (`v1.57.0`) | Win64 `112.43 MB` · APK `110.23 MB` · Web `126.75 MB` | Web HTML5 ZIP: **`605` POSIX files**, **`0` `IL20xx`/`IL30xx` warnings**, signed ARM64 APK |

---

## Scope Shipped

- **Two Asymmetric Factions:** *Iron Crown* (autonomous peasants, hybrid dojo cross-training, mounted cavalry, siege engines, flying dragons, Militia Bell, Auto-Repair) vs. *Xeno Hive* (worker-morphed living structures, Bio-Creep regen/speed, Overhive Larva charges, stealth/burrow specialists, flying broodlords, titanic leviathans).
- **16-Mission Dual-Arc Campaign (`M1–M8` / `X1–X8`):** 6 named Heroes, progressive tech hiding, voiced cutscenes, 3 difficulty tiers (`Story`, `Veteran`, `Forsaken`), Side Quests, `CaptureRelays`, `DestroyStructures`, Phase-2 escalations, and Campaign Mastery Armory (`48` stars).
- **Modes & Systems:** Tutorial Mission 0, Survival 2.0 (5 rotating themed waves + War Blessings), 5 Skirmish Mutators, 5 maps (up to `96×64` Obsidian Caldera), 6-tab Field Manual & Lore Codex (`FIT`/`100%` DAG tech tree), War Ledger + Timeline graph, 16 Medals, Save/Load (3 slots + Auto-Save + `F5`/`F9`), LAN/Direct-IP PvP + Spectator Mode, Replay Theater 2.0, and Map Editor 2.0 (`FLMAP2:` + continuous touch painting).

---

## What Worked Exceptionally Well

1. **Pure-C# Deterministic Core (`Scripts/Core/`):** Keeping simulation logic 100% free of `Godot`, `System.Linq`, and reflection JSON paid off massively. It let us run **443 tests** plus **48 full campaign playthroughs** in ~16 seconds without spinning up the engine, guaranteed **0 `IL20xx`/`IL30xx` trim warnings** on `.NET 10` WebAssembly AOT, and enabled deterministic replays and LAN host-authoritative sync.
2. **Dual-Layer Automated Judging (`RtsAiJudge` + `CampaignPlaytestJudge`):**
   - **Judge v6** caught real layout clipping, anchor leaks, missing textures, FPS/P99 regressions, missing audio assets, and AI laziness (`Enemy Hero False`) across **80 screen states** from `430×932` portrait phone to `1920×1080` desktop.
   - **CampaignPlaytestJudge** caught bugs visual UI checks never could: `RebalanceWorkerDuties` Ore-starvation deadlocks (`1,300–2,700` Timber vs `2–32` Ore), supply-capped enemy AI stalemates, and the flagship **`M19` 85-trapped-starter-unit bug**.
3. **Compressed Retrospective Replays (`.flrep.gz`):** Saving only key highlights (anomaly, closest win, most fun, fastest clear, Xeno showcase, Survival run) with GZip achieved **`97.4%` compression (`380.4 KB` total)** — rich debugging evidence with near-zero SSD footprint.
4. **Touch-First RTS Ergonomics:** Hold-and-drag Box Selection (`0.28s` + `26px` wobble tolerance + 2nd-finger pinch handoff), long-press Quick Menus with tactile radial charge ring, dual `CMD`/`HUD` mutually exclusive bottom sheets, inline Timber/Ore icon cost chips, and universal touch-drag inertia scrolling turned a notoriously PC-only genre into a genuinely playable phone/tablet experience.
5. **Permanent Regression Ledger (`ROADMAP_BACKLOG.md`):** Pairing every user screenshot/bug report with an automated CoreTest or dedicated Judge screenshot stage stopped regressions from quietly creeping back across dozens of releases.
6. **~2-Hour itch.io Release Cadence:** Committing/pushing every verified milestone to Git continuously while bundling live itch.io publishes into ~2-hour windows stopped active WebAssembly players from being reset mid-match every few minutes.

---

## What Slowed Us Down & Created Rework

1. **Monolithic UI & Simulation Files:** `RtsHud.cs` grew to **`9,735` non-blank lines (`10,274` raw)** and `SimulationWorld.cs` to **`9,587` non-blank lines (`10,104` raw)**. Every layout tweak carried elevated risk of breaking another viewport tier, modal, or faction dock.
2. **Retrofitting Mobile Portrait & Short-Phone Layouts:** Designing desktop-first (`1280×720`) and retrofitting `915×412`, `844×390`, and `430×932` later caused dozens of cascading fixes (dock overlaps, clipped footers, anchor leaks, truncated titles, hidden `CMD` panels).
3. **Brittle Static Literal-Substring Tests:** Several regression tests asserted exact source-code substrings (`sim.Contains(...)`, `html.Contains("voiceSeq")`). Benign refactors and variable renames broke tests repeatedly until strings were restored or loosened — slowing down clean fixes (e.g., `M4`, `M8`, `M10`, `M13`, `M19`).
4. **Proliferating One-Off Asset Scripts (`Tools/`):** Accumulating `49` version-stamped generator scripts (`GenerateSpritesV37..V9910.py`, `GenerateVoicesV*.py`, `key_*_sprites.ps1`) made asset lineage harder to track and regenerate cleanly than a single manifest-driven CLI.
5. **Delayed Discovery of Structural Map/Spawn Bugs:** Because the early Judge only sampled skirmish openings, **85 starter units & Heroes** across `M6`, `M7`, `M8`, `X6`, and `X8` stayed trapped inside a sealed `1×2` base pocket until `CampaignPlaytestJudge` traced `M6 Story`'s `420s` timeout.
6. **Diminishing Returns of Unattended AI Loops:** Once automated checks hit `100/100` visually and `443/443` logically, further unattended loops yielded smaller real-world gains while `Fun` (`69/100`), thumb feel, real browser load times, and 2-device LAN play still awaited real human eyes and hands.

---

## Why Stopping at `v1.57.0` Was the Right Call

*Forsaken Lords* `v1.57.0` is **feature-complete, beta-polished, cross-platform live, and free of known P0/P1 bugs** (every user-uploaded screenshot bug verified fixed). Pausing autonomous iterations here lets real human playtesting on phone portrait, phone landscape, tablet, desktop, WebAssembly, and real LAN networks drive a crisp, high-ROI **`v1.58.0`** polish pass instead of guessing blindly.
