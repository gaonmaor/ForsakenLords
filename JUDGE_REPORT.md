# Forsaken Lords — Autonomous RTS Judge Report (`v0.6.0`)

> **Generated:** `2026-12-21 20:38:12` | **Logical Viewport:** `1280x720` | **Physical:** `2560x1440` | **Boot:** `0.7 ms` | **Sim Elapsed:** `92.4s` | **Wall Runtime:** `14.8s`

## Live Telemetry Summary

| Metric | Value |
| :--- | :--- |
| Frame Pacing | Avg `17.43 ms` (`57.4 FPS`), P95 `17.85 ms`, P99 `24.44 ms` |
| HUD Audit | `29` buttons, Min Height `44 px`, Overlap `False`, Build Icons Valid `True` |
| Economy & Base | Peak `1518 T / 1138 O`, `10` placed, Max Pop `23`, Enemy Bldgs `10`, Enemy Hero `True` |
| Living World & Weather | Decor Props `356`, Stumps `4`, Weather Particles `43123` |
| Combat & Heroes | Kills `22`, Losses `3`, Max Hero `Lv.7`, Skills `2`, Ults `3` |
| Action Animations | Action Pose Frames `5613`, Slash Arcs `436`, Heal Beams `81`, Tree Shakes `127`, Corpses `25` |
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
- `09_rival_ai_lord_base.png`
- `10_how_to_play_modal.png`

---

## Real-Player Judgment Agent Audit Trail (`rts-player-judge`)

| Pillar | Pass 1 | Pass 2 | Pass 4 | Pass 5 (`v0.6.0`) | Δ vs Pass 4 | Notes |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| 1. First Impression & Title Screen | 42 | 74 | 84 | **93** | **+9** | Full-width fog-free living diorama with oaks, pines, boulders & glowing rune pillars, zero HP-bar bleed, crisp `HOW TO PLAY`. |
| 2. Unit Action Animations & Combat Juice | 64 | 82 | 87 | **90** | **+3** | 5,613 action frames, 436 slashes, 78 building pulses, falling-tree stumps, rain puddle splashes, storm Starfall & framed event toasts. |
| 3. Building Art, Scale & Living World | 52 | 72 | 82 | **89** | **+7** | 62/62 game sprites (`66/66` incl. UI), 4 weather states, biome terrain palettes, shoreline transitions, glowing site lanterns & 10-bldg AI fortress. |
| 4. Touch HUD, Readability & Layout | 40 | 76 | 90 | **92** | **+2** | Crisp `HOW TO COMMAND` (`10`), spaced `T`/`O` fixing `+280`→`+28 O`, `44 px` floor, weather indicator, Relic sockets & quick duties. |
| 5. Visual Hierarchy & Silhouette Clarity | 58 | 78 | 85 | **91** | **+6** | Bold outer crimson base ring on casting Enemy Acolytes (`05`–`06`), `NIGHT • STORM` / `MIST` atmosphere, squad labels layered above ground decor. |
| 6. RTS Depth & Progression Telemetry | 76 | 88 | 92 | **95** | **+3** | Visually confirmed 10-structure Rival AI fortress (`09`), `EnemyHeroActive: true`, `StumpsCreated: 4`, `DecorPropsPlaced: 356`, `WeatherParticlesRendered: 43123`. |
| 7. Performance & Frame Pacing | 94 | 78 | 88 | **93** | **+5** | Incremental terrain patching cut **`P99` by 80.7% (`126.38 → 41.04 → 24.44 ms`)**, `P95: 17.85 ms`, `Avg: 17.43 ms` (`57.4 FPS`). |
| 8. Orchestral Audio Coverage | 82 | 84 | 91 | **91** | **0** | Persistent 0–100% sliders (`85%`/`90%`), 4 themes & 34 SFX loaded, 23 SFX & 3 themes triggered live. |
| **Overall Average** | **63.5** | **79.0** | **87.4** | **91.8** | **+4.4** | **`+28.3 pts` vs Pass 1 — Zero P0/P1 regressions!** |

> **Final Pre-Release Polish Applied (from Pass 5 eagle-eye notes):** Clustered & softened grass/wildflower tufts around natural feature edges, moved squad zone labels above ground props, thickened diagonal scaffold cross-braces & lumber stacks, fixed last 2 unspaced `(50 O)` / `(90 T • 60 O)` strings, and cleaned `ENEMY HERO:` toast wording.
