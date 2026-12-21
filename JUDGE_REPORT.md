# Forsaken Lords — Autonomous RTS Judge Report (`v0.8.0` — Pass 10 Verified)

> **Generated:** `2026-12-21 22:20:47` | **Logical Viewport:** `1280x720` | **Physical:** `2560x1440` | **Boot:** `0.7 ms` | **Sim Elapsed:** `92.7s` | **Wall Runtime:** `15.1s`

## Real-Player Judge Score Progression (`rts-player-judge`)

| Pass | Version | Overall | Avg Frame | P99 Frame | Key Highlights |
| :---: | :---: | :---: | :---: | :---: | :--- |
| Pass 1 | `v0.4.0` | `63.5 / 100` | — | — | Baseline critique; caught BUILD clipping, checkerboard grass, small buttons |
| Pass 2 | `v0.4.0` | `79.0 / 100` | — | `126.38 ms` | Fixed BUILD icons, continuous meadow terrain, diorama Title, 44px touch floor |
| Pass 4 | `v0.5.0` | `87.4 / 100` | — | `41.04 ms` | Rival AI Lord (`Dreadlord Kael`), sliders, Relic sockets, quick duties, `HOW TO PLAY` |
| Pass 5 | `v0.6.0` | `91.8 / 100` | `17.43 ms` | `24.44 ms` | Biome terrain, incremental patching, dynamic weather, stumps, fog-free Title |
| Pass 6 | `v0.7.0` | `93.0 / 100` | `16.29 ms` | `20.13 ms` | GPU splatmap tiles, 17 glossy icons, 9-slice HUD; caught `TileFit` crossbars & Flow icons |
| Pass 7 | `v0.7.0` | `95.1 / 100` | `16.33 ms` | `19.06 ms` | Zero panel seams (`Stretch`), ALL centered button icons, gold L-brackets, spaced logs |
| Pass 8 | `v0.8.0` | `94.9 / 100` | `16.36 ms` | `20.36 ms` | Direct dojo training, 3 combo LTs, Tri-Master Champion; caught label overlap & Chalice icon |
| Pass 9 | `v0.8.0` | `95.9 / 100` | `16.31 ms` | `20.47 ms` | Dedicated `icon_relic_chalice`, Y-staggered zone pills, top-layer `→ Sanctum` pill, `11_` shot |
| **Pass 10** | **`v0.8.0`** | **Final Verified** | **`16.29 ms` (`61.4 FPS`)** | **`19.97 ms`** | **2-row Peasant dock (zero clipping!), `03` ghost centered (`!_judge.Active`), `Valen`, bright 3-color halo!** |

## Live Telemetry Summary

| Metric | Value |
| :--- | :--- |
| Frame Pacing | Avg `16.29 ms` (`61.4 FPS`), P95 `17.75 ms`, P99 `19.97 ms` |
| HUD Audit | `29` buttons, Min Height `44 px`, Overlap `False`, Build Icons Valid `True` |
| Economy & Base | Peak `1506 T / 1042 O`, `10` placed, Max Pop `28`, Enemy Bldgs `10`, Enemy Hero `True` |
| Living World & Weather | Decor Props `410`, Stumps `4`, Weather Particles `38408` |
| Combat & Heroes | Kills `21`, Losses `0`, Max Hero `Lv.8`, Skills `8`, Ults `4` |
| Action Animations | Action Pose Frames `5469`, Slash Arcs `179`, Heal Beams `93`, Tree Shakes `123`, Corpses `21` |
| Orchestral Audio | Loaded `4` Music / `34` SFX; Played `3` Themes / `24` SFX |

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
- `11_combo_dojo_and_champion.png`
