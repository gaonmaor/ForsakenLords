# Forsaken Lords — Autonomous RTS Judge Report (`v0.4.0`)

> **Generated:** `2026-12-21 18:37:19` | **Viewport:** `1280x720` | **Boot:** `0.7 ms` | **Sim Elapsed:** `92.4s` | **Wall Runtime:** `14.3s`

## Live Telemetry Summary

| Metric | Value |
| :--- | :--- |
| Frame Pacing | Avg `17.39 ms` (`57.5 FPS`), P95 `17.87 ms`, P99 `40.39 ms` |
| HUD Audit | `29` buttons, Min Height `44 px`, Overlap `False`, Build Icons Valid `True` |
| Economy & Base | Peak `1518T / 1160O`, `10` placed, Max Pop `23` |
| Combat & Heroes | Kills `21`, Losses `4`, Max Hero `Lv.7`, Skills `2`, Ults `3` |
| Action Animations | Action Pose Frames `5430`, Slash Arcs `453`, Heal Beams `76`, Tree Shakes `156`, Corpses `25` |
| Orchestral Audio | Loaded `4` Music / `34` SFX; Played `3` Themes / `23` SFX |

## Captured Screenshots (`judge_output/shots/`)
- `01_title_screen.png`
- `02_early_camp_build_menu.png`
- `03_building_placement_ghost.png`
- `04_worker_action_building.png`
- `05_squad_combat_actions.png`
- `06_hero_and_commander_hud.png`
- `07_night_battle_lighting.png`
- `08_pause_and_train_menu.png`

---

## Real-Player Judgment Agent Audit Trail (`rts-player-judge`)

| Pillar | Pass 1 | Pass 2 | Pass 3 Verification Notes |
| :--- | :---: | :---: | :--- |
| 1. First Impression & Title Screen | 42 | **74** | Live panning camp diorama + `MAP`/`DIFFICULTY` labels; **Pass 3:** hid `1st Vanguard` ring/label behind logo & shifted camera off left edge. |
| 2. Unit Action Animations & Combat Juice | 64 | **82** | 5,430 action pose frames, 453 3-layer slash arcs, 76 tethered heal beams, 156 pine-tree chop shakes, tapered diagonal **Starfall** meteors & staggered floating text. |
| 3. Building Art, Scale & Living World | 52 | **72** | All 9 buildings animate uniquely; 1-tile Ore clearance enforced; **Pass 3:** open rising timber scaffolding & stacked lumber + smooth meadow noise with zero lime strips. |
| 4. Touch HUD, Readability & Layout | 40 | **76** | All 8 `BUILD` icons crisp (`HudBuildIconsValid: true`), leaked sprite collage gone, `TRAIN` costs + `Queue: 0/5`, `Timber`/`Ore`, labeled `XP` bar, **Pass 3:** **`HudMinButtonHeightPx = 44 px`**. |
| 5. Visual Hierarchy & Silhouette Clarity | 58 | **78** | Standardized green=ally, gold=selected, red=enemy faction rings; active moonlit Night clash with warm amber torch/forge/altar glow pools. |
| 6. RTS Depth & Progression Telemetry | 76 | **88** | Pop cap enforced (`19/26`, `20/31`), stuck `0s` cooldown fixed (`CLE 9s` / `AVA 28s` / `STA 26s`), `RelicsCollected: 1` matches HUD (`2/4 → 3/4`). |
| 7. Performance & Frame Pacing | 94 | **78** | **Pass 3:** throttled terrain rebakes & `pxPerTile=8` cut `P99` hitch **`126.38 ms → 40.39 ms`** (`Avg 17.39 ms` / `57.5 FPS`, `P95 17.87 ms`). |
| 8. Orchestral Audio Coverage | 82 | **84** | 4 seamless SoundFont2 orchestral themes & 34 SFX loaded; 3 themes & 23 distinct SFX triggered automatically. |
| **Overall Average** | **63.5** | **79.0 (+15.5)** | **Pass 3:** all P0/P1 items + P99 frame hitch + 44px touch target floor resolved and verified! |
