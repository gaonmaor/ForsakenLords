# Forsaken Lords — Autonomous RTS Judge Report (`v0.10.0`)

> **Generated:** `2026-12-21 23:29:46` | **Logical Viewport:** `1280x720` | **Physical:** `2560x1440` | **Boot:** `1 ms` | **Sim Elapsed:** `92.8s` | **Wall Runtime:** `15.2s`

## Live Telemetry Summary

| Metric | Value |
| :--- | :--- |
| Frame Pacing | Avg `16.39 ms` (`61 FPS`), P95 `18.26 ms`, P99 `24.31 ms` |
| HUD Audit | `32` buttons, Min Height `44 px`, Overlap `False`, Build Icons Valid `True` |
| Economy & Base | Peak `1090 T / 972 O`, `10` placed, Max Pop `29`, Enemy Bldgs `10`, Enemy Hero `True` |
| Living World & Weather | Decor Props `410`, Stumps `1`, Weather Particles `38356` |
| Combat & Heroes | Kills `21`, Losses `0`, Max Hero `Lv.8`, Skills `6`, Ults `4` |
| Action Animations | Action Pose Frames `3654`, Slash Arcs `130`, Heal Beams `145`, Tree Shakes `44`, Corpses `21` |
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

## Independent Real-Player Judge Verdict — Pass 12 (`v0.10.0`)

**Score: `96.5 / 100` (NEW ALL-TIME HIGH — zero P0 blockers, ship as-is)**

*Progression:* Pass 1 `63.5` → Pass 2 `79.0` → Pass 4 `87.4` → Pass 5 `91.8` → Pass 6 `93.0` → Pass 7 `95.1` → Pass 8 `94.9` → Pass 9 `95.9` → Pass 11 `96.0` → **Pass 12 `96.5`** (`+33.0 pts`!)

| # | Category | Pass 11 | Pass 12 (`v0.10.0`) | Δ |
| :--- | :--- | :---: | :---: | :---: |
| 1 | First Impression & Title Screen | 9.6 | **9.6 / 10** | 0.0 |
| 2 | Unit Action Animations & Combat Juice | 9.6 | **9.7 / 10** | +0.1 |
| 3 | Building Art, Scale & Living World | 9.6 | **9.6 / 10** | 0.0 |
| 4 | Touch HUD, Readability & Layout | 9.7 | **9.8 / 10** | +0.1 |
| 5 | Visual Hierarchy & Silhouette Clarity (Day/Night) | 9.3 | **9.6 / 10** | +0.3 |
| 6 | RTS Depth & Progression Telemetry | 10.0 | **10.0 / 10** | 0.0 |
| 7 | Performance & Frame Pacing | 9.7 | **9.6 / 10** | -0.1 |
| 8 | Orchestral Audio Coverage | 9.3 | **9.3 / 10** | 0.0 |

### Noted `v0.10.1` Polish Opportunities (Non-Blocking)
- Draw `DrawHouseProgressPill` above unit Company Number Crests so passing soldiers never overlap Keep progress timers.
- Lift `→ {UNIT}` pill ~18 px above the Archery roof and hide pills near the viewport left edge.
- Add a quick cycle arrow or company picker inside `ZONE` for Companies `5+`, plus looped rain/storm/mist ambient SFX beds.
