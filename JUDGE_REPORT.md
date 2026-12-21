# Forsaken Lords — Autonomous RTS Judge Report (`v0.9.0`)

> **Generated:** `2026-12-21 22:53:49` | **Logical Viewport:** `1280x720` | **Physical:** `2560x1440` | **Boot:** `0.7 ms` | **Sim Elapsed:** `92.8s` | **Wall Runtime:** `15.1s`

## Live Telemetry Summary

| Metric | Value |
| :--- | :--- |
| Frame Pacing | Avg `16.32 ms` (`61.3 FPS`), P95 `17.8 ms`, P99 `21.44 ms` |
| HUD Audit | `31` buttons, Min Height `44 px`, Overlap `False`, Build Icons Valid `True` |
| Economy & Base | Peak `1090 T / 972 O`, `10` placed, Max Pop `28`, Enemy Bldgs `10`, Enemy Hero `True` |
| Living World & Weather | Decor Props `410`, Stumps `1`, Weather Particles `38086` |
| Combat & Heroes | Kills `21`, Losses `0`, Max Hero `Lv.8`, Skills `8`, Ults `4` |
| Action Animations | Action Pose Frames `3650`, Slash Arcs `158`, Heal Beams `109`, Tree Shakes `44`, Corpses `21` |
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

## Independent Real-Player Judge Verdict — Pass 11 (`v0.9.0`)

**Score: `96.0 / 100` (NEW ALL-TIME HIGH — zero P0 blockers, shippable as-is)**

*Progression:* Pass 1 `63.5` → Pass 2 `79.0` → Pass 4 `87.4` → Pass 5 `91.8` → Pass 6 `93.0` → Pass 7 `95.1` → Pass 8 `94.9` → Pass 9 `95.9` → **Pass 11 `96.0`** (`+32.5 pts`!)

| # | Category | Pass 9 | Pass 11 (`v0.9.0`) | Δ |
| :--- | :--- | :---: | :---: | :---: |
| 1 | First Impression & Title Screen | 9.6 | **9.6 / 10** | 0.0 |
| 2 | Unit Action Animations & Combat Juice | 9.5 | **9.6 / 10** | +0.1 |
| 3 | Building Art, Scale & Living World | 9.6 | **9.6 / 10** | 0.0 |
| 4 | Touch HUD, Readability & Layout | 9.5 | **9.7 / 10** | +0.2 |
| 5 | Visual Hierarchy & Silhouette Clarity (Day/Night) | 9.6 | **9.3 / 10** | -0.3 |
| 6 | RTS Depth & Progression Telemetry | 9.9 | **10.0 / 10** | +0.1 |
| 7 | Performance & Frame Pacing | 9.7 | **9.7 / 10** | 0.0 |
| 8 | Orchestral Audio Coverage | 9.3 | **9.3 / 10** | 0.0 |

### Noted `v0.9.1` Polish Opportunities (Non-Blocking)
- Hide `BUILDING 0%` text pill until progress `> 0%` and make `INCOMING: {UNIT}` compact/translucent so busy fights (`05`–`06`) stay extra clean.
- Deduplicate Hero Relic drops so a Hero collects 4 distinct icons rather than rolling two `CROWN` relics.
- Add `•` separators on `TECH` cost labels (`40 T • 70 O`), sync Keep world pill / dock `%` on the same tick, add tap-mode top banner for armed `MOVE`/`RALLY`, and add looped rain/mist weather ambience.
