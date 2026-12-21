# Forsaken Lords — Autonomous RTS Judge Report (`v0.5.0`)

> **Generated:** `2026-12-21 18:49:09` | **Viewport:** `1280x720` | **Boot:** `1.2 ms` | **Sim Elapsed:** `92.4s` | **Wall Runtime:** `14.3s`

## Live Telemetry Summary

| Metric | Value |
| :--- | :--- |
| Frame Pacing | Avg `17.42 ms` (`57.4 FPS`), P95 `17.8 ms`, P99 `41.04 ms` |
| HUD Audit | `29` buttons, Min Height `44 px`, Overlap `False`, Build Icons Valid `True` |
| Economy & Base | Peak `1518T / 1128O`, `10` placed, Max Pop `23` |
| Combat & Heroes | Kills `21`, Losses `3`, Max Hero `Lv.7`, Skills `2`, Ults `3` |
| Action Animations | Action Pose Frames `5656`, Slash Arcs `439`, Heal Beams `77`, Tree Shakes `112`, Corpses `24` |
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

| Pillar | Pass 1 | Pass 2 | Pass 4 (`v0.5.0`) | Δ vs Pass 2 | Notes |
| :--- | :---: | :---: | :---: | :---: | :--- |
| 1. First Impression & Title Screen | 42 | 74 | **84** | **+10** | Black left void & `1st Vanguard` bleed 100% gone; `HOW TO PLAY` added; unit HP bars hidden on Title diorama. |
| 2. Unit Action Animations & Combat Juice | 64 | 82 | **87** | **+5** | 5,656 action pose frames, 439 slash arcs, 77 heal beams, 64 building FX pulses, feathered Starfall glows & coalesced resource ticks. |
| 3. Building Art, Scale & Living World | 52 | 72 | **82** | **+10** | Smooth organic meadow (zero checkerboard/lime strips), 2.6-tile forest-fade border, clean Ore clearance, open timber scaffolding. |
| 4. Touch HUD, Readability & Layout | 40 | 76 | **90** | **+14** | **`44 px` touch floor**, Peasant 4-button quick duties, Hero 4-slot Relic sockets (`CROWN`/`FANG`/`FROST`/`—`), `EVOLVE` badges, unified `T • O` costs, Pause sliders & `HOW TO PLAY`. |
| 5. Visual Hierarchy & Silhouette Clarity | 58 | 78 | **85** | **+7** | Thicker outer crimson base rings on all enemy units (incl. casting Acolytes & Dreadlord Kael), atmospheric moonlit Night clash, spaced `+190 O` / `+196 T` popups. |
| 6. RTS Depth & Progression Telemetry | 76 | 88 | **92** | **+4** | Pop cap, cooldowns, Relics, Quick Duties, T2 `EVOLVE`, and Rival Enemy AI Lord (base expansion, Altar, **Dreadlord Kael**, Keep defense recall). |
| 7. Performance & Frame Pacing | 94 | 78 | **88** | **+10** | `P99` hitch cut **67.5%** (`126.38 ms → 41.04 ms`), `P95` flat at `17.8 ms`, `57.4 FPS` avg. |
| 8. Orchestral Audio Coverage | 82 | 84 | **91** | **+7** | **0–100% Music (`85%`) & SFX (`90%`) sliders** beside mute toggles in Pause (Desktop/Android/WebAudio persisted), 4 themes & 34 SFX loaded, 23 SFX & 3 themes played. |
| **Overall Average** | **63.5** | **79.0** | **87.4** | **+8.4** | **`+23.9 pts` vs Pass 1 — Zero P0/P1 regressions!** |

> **Final Pre-Release Polish Applied (from Pass 4 eagle-eye notes):** Spaced `O`/`T` currency labels (`+190 O`, `+196 T`, `90 T • 60 O`) so Rajdhani `O` never resembles `0`, thickened outer crimson ring on casting enemy Acolytes/Bosses (shifting enemy cast aura away from cyan), and hid unit HP bars on the Title diorama.
