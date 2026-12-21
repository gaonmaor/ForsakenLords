# Forsaken Lords — Autonomous RTS Judge Report (`v0.7.0` — Pass 7 Verified)

> **Generated:** `2026-12-21 21:39:31` | **Logical Viewport:** `1280x720` | **Physical:** `2560x1440` | **Boot:** `0.8 ms` | **Sim Elapsed:** `92.3s` | **Wall Runtime:** `14.7s`

## Real-Player Judge Score Progression (`rts-player-judge`)

| Pass | Version | Overall | Avg Frame | P99 Frame | Key Highlights |
| :---: | :---: | :---: | :---: | :---: | :--- |
| Pass 1 | `v0.4.0` | `63.5 / 100` | — | — | Baseline critique; caught BUILD clipping, checkerboard grass, small buttons |
| Pass 2 | `v0.4.0` | `79.0 / 100` | — | `126.38 ms` | Fixed BUILD icons, continuous meadow terrain, diorama Title, 44px touch floor |
| Pass 4 | `v0.5.0` | `87.4 / 100` | — | `41.04 ms` | Rival AI Lord (`Dreadlord Kael`), sliders, Relic sockets, quick duties, `HOW TO PLAY` |
| Pass 5 | `v0.6.0` | `91.8 / 100` | `17.43 ms` | `24.44 ms` | Biome terrain, incremental patching, dynamic weather, stumps, fog-free Title |
| Pass 6 | `v0.7.0` | `93.0 / 100` | `16.29 ms` | `20.13 ms` | GPU splatmap tiles, 17 glossy icons, 9-slice HUD; caught `TileFit` crossbars & Flow icons |
| **Pass 7** | **`v0.7.0`** | **`95.1 / 100`** | **`16.33 ms` (`61.2 FPS`)** | **`19.06 ms`** | **Zero panel seams (`Stretch`), ALL centered button icons restored, gold L-brackets, spaced logs!** |

### Pass 7 Category Breakdown (`/10`)
- First Impression & Title Screen: **`9.6 / 10`** *(+0.3 vs P6)*
- Unit Action Animations & Combat Juice: **`9.3 / 10`**
- Building Art, Scale & Living World: **`9.6 / 10`** *(+0.2 vs P6)*
- Touch HUD, Readability & Layout: **`9.6 / 10`** *(+0.9 vs P6)*
- Visual Hierarchy & Silhouette Clarity (Day/Night): **`9.4 / 10`** *(+0.2 vs P6)*
- RTS Depth & Progression Telemetry: **`9.6 / 10`**
- Performance & Frame Pacing: **`9.8 / 10`** *(+0.1 vs P6 — all-time best `19.06 ms` P99!)*
- Orchestral Audio Coverage: **`9.2 / 10`**

## Live Telemetry Summary

| Metric | Value |
| :--- | :--- |
| Frame Pacing | Avg `16.33 ms` (`61.2 FPS`), P95 `17.98 ms`, P99 `19.06 ms` |
| HUD Audit | `29` buttons, Min Height `44 px`, Overlap `False`, Build Icons Valid `True` |
| Economy & Base | Peak `1506 T / 1140 O`, `10` placed, Max Pop `22`, Enemy Bldgs `10`, Enemy Hero `True` |
| Living World & Weather | Decor Props `389`, Stumps `4`, Weather Particles `37932` |
| Combat & Heroes | Kills `20`, Losses `3`, Max Hero `Lv.7`, Skills `2`, Ults `3` |
| Action Animations | Action Pose Frames `5426`, Slash Arcs `364`, Heal Beams `72`, Tree Shakes `125`, Corpses `23` |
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
