# Forsaken Lords — Autonomous RTS Judge Report (`v0.12.0`)

> **Generated:** `2026-12-23 14:48:08` | **Logical Viewport:** `1280x720` | **Physical:** `2560x1440` | **Boot:** `0.7 ms` | **Sim Elapsed:** `92.8s` | **Wall Runtime:** `15.2s`

## Live Telemetry Summary

| Metric | Value |
| :--- | :--- |
| Frame Pacing | Avg `16.34 ms` (`61.2 FPS`), P95 `17.99 ms`, P99 `20.32 ms` |
| HUD Audit | `33` buttons, Min Height `44 px`, Overlap `False`, Build Icons Valid `True` |
| Economy & Base | Peak `1090 T / 982 O`, `10` placed, Max Pop `31`, Enemy Bldgs `11`, Enemy Hero `True` |
| Living World & Weather | Decor Props `385`, Stumps `1`, Weather Particles `38184` |
| Combat & Heroes | Kills `21`, Losses `0`, Max Hero `Lv.8`, Skills `8`, Ults `5` |
| Action Animations | Action Pose Frames `4006`, Slash Arcs `182`, Heal Beams `141`, Tree Shakes `42`, Corpses `21` |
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

---

## Independent Real-Player Judge Verdict — Pass 14 (`rts-player-judge`)

> **Verdict:** **CLEAN SHIP — ZERO P0/P1 BLOCKERS**  
> **Overall Score:** **`97.1 / 100`** *(+0.5 vs Pass 13 `96.6`, **+33.6 vs Pass 1 `63.5`** — New All-Time High!)*  
> **Modern RTS Benchmark:** **`8.7 / 10`** *(+0.2 vs Pass 13 `8.5` — Touch UX `9.5`, Autonomy `9.5`, Progression Depth `9.6`, Visual Craft `9.1`, Audio `7.8`, Content `6.5`)*

| Pillar | Pass 13 | Pass 14 (`v0.12.0`) | Δ |
| :--- | :---: | :---: | :---: |
| First Impression & Title Screen | 9.6 | **9.6 / 10** | 0.0 |
| Unit Action Animations & Combat Juice | 9.7 | **9.8 / 10** | +0.1 |
| Building Art, Scale & Living World | 9.6 | **9.8 / 10** | +0.2 |
| Touch HUD, Readability & Layout | 9.7 | **9.7 / 10** | 0.0 |
| Visual Hierarchy & Silhouette Clarity (Day/Night) | 9.7 | **9.7 / 10** | 0.0 |
| RTS Depth & Progression Telemetry | 10.0 | **10.0 / 10** | 0.0 |
| Performance & Frame Pacing | 9.7 | **9.8 / 10** | +0.1 |
| Orchestral Audio Coverage | 9.3 | **9.3 / 10** | 0.0 |

### Noted `v0.13.0` Polish Items (Non-Blocking)
- Standardize `Shieldguard` pill/chip truncation (`→ SHIELDGUAR` / `1 Shieldgua`) and `ELITE` tab cost order (`T • O` everywhere).
- Add a tight `ELITE / Stables / Siege / Dragon` bullet to `HOW TO PLAY` modal (`10_how_to_play_modal.png`).
- Swap `Fire Breath` blue crystal icon on `Emberwyrm` for a dedicated orange flame icon, plus bespoke `unit_windstrider` sprite when Nano Banana 503 clears.
- Next commercial jump: unit voice barks + weather ambient audio beds (`Audio 7.8 → 9.2+`), then a second playable faction (**Dread Court**).
