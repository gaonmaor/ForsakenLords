# 05 — Cross-Game Action Plan & Future Roadmap

> Translating *Forsaken Lords* (`v1.57.0`), *Wyrm-Morph* (`v2.28.0`), and *Immune Vector* (`v0.12.0`) learnings into concrete, prioritized upgrades across the whole Wonky Wolf Games catalog.

---

## 1. Backport *Forsaken Lords* Wins → *Wyrm-Morph* (`v2.29+`) & *Immune Vector* (`v0.13+`)

| Reusable Win from *Forsaken Lords* | *Wyrm-Morph* | *Immune Vector* | Priority |
| :--- | :--- | :--- | :--- |
| **Automated TTF `cmap` Glyph Audit** in `Tests/` (prevents WebAssembly `[2605]` tofu boxes) | High | High | P0 |
| **`0 IL20xx / IL30xx` WASM Trim Gate + `.gdignore` `< 1000`-File HTML5 ZIP Check** | High | High | P0 |
| **Split WebAudio `sfxVoiceSeq` / `narrSeq` + Static Measured `VoiceDurations` Table** | High (`33` TTS lines!) | Medium | P1 |
| **Multi-Resolution Judge Matrix** (`430×932`, `844×390`, `915×412`, `1024×600`, `1280×720`, `1920×1080`, `3840×2160`) with `0` clips/overlaps/hidden footers/overflows | High | High | P1 |
| **Headless Full-Run Playthrough Judge + GZip `.flrep.gz` Highlight Archive (`<= 10 MB`)** | High (20 realms + mutators) | High (Stages 1–13+ endless) | P1 |
| **Universal Touch-Drag Inertia `ScrollContainer` Controller** + `>= 44px` target audit + `TryCloseTopModal()` Back/`Esc` stack | Medium | High | P2 |
| **Pure-C# `Scripts/Core/` Test Separation** (if any simulation code still imports Godot) | Medium | Medium | P2 |
| **FFmpeg Fast-Start Showcase Trailer Script** (`1280×720`, `~7–10 MB`, `music + VO`, `xfade`) | Low (nice refresh) | Low (nice refresh) | P3 |

---

## 2. Backport *Wyrm-Morph* & *Immune Vector* Wins → *Forsaken Lords* (`v1.58.0+`)

| Proven Win | Source Game | Concrete Benefit for *Forsaken Lords* | Priority |
| :--- | :--- | :--- | :--- |
| **Android Battery & Power Governor** (`60/30/10` adaptive FPS, `LowProcessorUsageMode` behind static menus, `gl_compatibility` zero-MSAA, lifecycle pause/mute/save flush) | *Wyrm-Morph* | Dramatically lower heat & battery drain on Android phones/tablets, cleaner backgrounding. | P1 |
| **PNG → WebP Sprite Migration** (`426` sprites) | *Wyrm-Morph* | Shrinks `126.75 MB` WebAssembly & `110.23 MB` APK substantially and cuts browser load time. | P1 |
| **Atomic `.bak` `SafeStorage` Pattern** | *Wyrm-Morph* | Extra corruption protection across manual saves, Auto-Save, and `PlayerProfileData`. | P2 |
| **De-Sensitized Touch Deadzone & Hysteresis Calibration** | *Immune Vector* | Smoother finger camera panning and accidental-tap prevention on smaller phone screens. | P2 |

---

## 3. *Forsaken Lords* `v1.58.0+` Backlog (After Real-Device Human Playtest)

### Tier 1 — Driven by Real Human Playtesting (Do First!)
- Playtest **`v1.57.0`** on real devices: phone portrait, phone landscape, tablet, desktop, WebAssembly (Chrome & Safari mobile), and a real 2-device LAN match.
- Collect top 5–10 thumb/feel/clarity/audio friction points (e.g., hold-drag feel, Quick Menu ergonomics, company forming clarity, subtitle timing on slow mobile networks).
- Refresh itch.io web page text, gallery screenshots, and trailer at `https://itch.io/game/edit/5721447` from `store_kit/ITCH_STORE_PAGE.md`, `store_kit/screenshots/`, and `store_kit/video/ForsakenLords_v1.57.0_Trailer_720p30.mp4`.

### Tier 2 — Balance, Fun & Readability (`Campaign Judge Fun: 69 → 85+`)
- Tighten **Xeno `Forsaken`** pacing on `X1`, `X2`, `X4`, `X5`, `X6`, and `X8` (several clear in `31–73s` once starter Heroes were freed in `M19`).
- Revisit **`M1 (Forsaken)`** (`280s` timeout) and **`M6 (Veteran)`** (`311s` defeat) to hit smooth escalation across all 3 difficulties.
- Boost early-game **first-90s action density** with richer neutral pickups and side-quest hooks.
- Finish **IP naming hygiene**: rename remaining legacy Xeno terms (`Spawning Pool`, `Spine Crawler`, `Broodlord`) to 100% original alien names in one dedicated refactor (updating matching tests cleanly).

### Tier 3 — Architecture, Size & Store Expansion
- **Decompose `RtsHud.cs` (`9,735` non-blank LOC)** and **`SimulationWorld.cs` (`9,587` non-blank LOC)** into clean partial-class files (`<= 1,200` LOC each).
- **Consolidate `Tools/`** (`49` scripts) into 2 manifest-driven CLIs (sprites + voices).
- **Google Play Prep:** Create external private upload keystore, export signed ARM64 **AAB**, verify `VIBRATE`-only permissions, and prepare `512×512` icon + `1024×500` feature graphic.
- **Steam Prep:** Clean SteamPipe depot packaging (`Tests/`, `judge_output/`, `store_kit/`, `*.md`, `*.ps1` excluded) + 4K/ultrawide HUD smoke test.
- **Optional Future Feature:** 2v2 AI co-op skirmish slots.

---

## 4. What to Measure on Project #4

Track these **6 studio KPIs** on Day 1 of the next game:
1. **Inner-loop test time:** target **`< 5s`**.
2. **Largest C# source file:** target **`<= 1,200` LOC** (no 10k-line files).
3. **WebAssembly HTML5 ZIP size:** target **`< 50 MB`** (WebP + external streaming audio) and **`< 700` files**.
4. **Trim & compiler warnings:** target **`0` Warning(s)**, **`0` `IL20xx`/`IL30xx`**.
5. **First human phone + browser playtest:** target **end of Week 1** (vertical slice), then after every major milestone.
6. **Judge parity:** **`100/100`** visual multi-res Judge + **0 timeouts / 0 trapped spawns / 100% Story wins** in headless playthrough Judge.
