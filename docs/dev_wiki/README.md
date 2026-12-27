# Wonky Wolf Games — Dev Wiki (Master Index)

> **Purpose:** Living engineering wiki for **Wonky Wolf Games** capturing real post-mortems, root-cause bug fixes, studio pitfalls, reusable architecture playbooks, and cross-game optimizations. Every lesson here is grounded in shipped code, automated metrics, and verified fixes — read this before starting **Project #4+** or shipping the next major update to an existing title.

---

## Studio Portfolio Snapshot (`2026-12-27`)

| Title | Version | Genre | Engine / Runtime | Platforms | Key Strength |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **[Wyrm-Morph](https://gaonmaor.itch.io/wyrn-morph)** | `v2.28.0` | Elemental dragon roguelike shoot-'em-up | Godot 4.7.2 (`.NET 10` / C#) | Win64, Android ARM64, HTML5 WASM | WebP sprites (`160+`), Android Battery/Power Governor, atomic `.bak` `SafeStorage` |
| **[Immune Vector](https://gaonmaor.itch.io/immune-vector)** | `v0.12.0` | Bioluminescent microscopic roguelike | Godot 4.7.2 (`.NET 8` / C#) | Win64, Android ARM64, HTML5 WASM | De-sensitized finger-follow touch ergonomics, glanceable bonus icons, endless escalation |
| **[Forsaken Lords](https://gaonmaor.itch.io/forsaken-lords)** | `v1.57.0` | Touch-first dark-fantasy & sci-fi RTS | Godot 4.7.2 (`.NET 8` + `.NET 10` WASM AOT) | Win64, Android ARM64, HTML5 WASM | Pure-C# simulation core (`443/443` tests), dual-layer Judge v6 + Campaign Judge, `456` voiced lines, LAN PvP |

*All three titles ship free on itch.io with **Windows 64-bit**, **Android ARM64 APK**, and **single-threaded HTML5/WebAssembly AOT** builds.*

---

## Wiki Navigation

| Page | Contents |
| :--- | :--- |
| **[01 — Forsaken Lords Retrospective](./01_forsaken_lords_retrospective.md)** | Full `v0.1.0 → v1.57.0` post-mortem: verified metrics, what worked extraordinarily well, what caused rework, and why we stopped at `v1.57.0` for real-device playtesting. |
| **[02 — Notable Issues & Solutions](./02_notable_issues_and_solutions.md)** | Deep engineering ledger across 6 domains: Rendering/Perf, Touch/Mobile UI, Simulation/AI/Campaign, WebAssembly/Audio, Windows/PS 5.1/Godot Tooling, and LAN/Persistence. |
| **[03 — Pitfalls & Anti-Patterns](./03_pitfalls_and_antipatterns.md)** | The 12 highest-cost traps we hit (and hard studio rules to never repeat them). |
| **[04 — Optimization & Speedup Blueprint](./04_optimization_and_speedup_blueprint.md)** | The proposed `WonkyWolf.Shared` starter kit, manifest-driven asset/voice pipelines, build automation, and runtime/size optimizations for **3×–5× faster** delivery. |
| **[05 — Cross-Game Improvements & Roadmap](./05_cross_game_improvements_and_roadmap.md)** | Concrete backport checklist across *Wyrm-Morph*, *Immune Vector*, *Forsaken Lords* (`v1.58.0+`), and Project #4+. |

---

## New Game Day-1 Fast-Start Checklist

Before writing your first gameplay system on any future Wonky Wolf Games title, set up these **10 non-negotiable foundations**:

1. **Pure-C# `Scripts/Core/` + Headless `Tests/` Project:** Zero `Godot`, zero `System.Linq`, zero reflection JSON. Keep inner-loop unit/soak tests under **5 seconds**.
2. **AOT-Safe Persistence (`SafeStorage`):** Source-generated `[JsonSerializable]` contexts + atomic write-and-rename + `.bak` fallback + `NaN`/bounds clamping from Day 1.
3. **Mobile-First `UiScalePolicy` Tiers:** Design for **`430×932` portrait**, **`844×390` short landscape**, **`915×412` phone landscape**, **`1024×600` tablet**, and **`1280×720`–`3840×2160` desktop** before building desktop panels. Keep all touch targets `>= 44px` and pin modal footers outside `ScrollContainer`.
4. **Modular UI Files (`<= 1,000` LOC each):** Never let a single HUD file balloon to ~10,000 lines; split into `HudTopBar`, `HudDrawer`, `HudContextDock`, `HudModals`, `HudQuickMenu` partial files from Day 1.
5. **`.gdignore` in Every Build/Staging Dir:** Place `.gdignore` inside `dist/`, `*.web/AppBundle/`, and `*.web/wwwroot/` on Day 1 so Godot never pollutes exports with stray `.import` files or breaches itch.io's `< 1000`-file HTML5 ZIP cap.
6. **Manifest-Driven Asset & Audio Pipelines:** One `assets_manifest.json` + one sprite CLI (auto chroma-key + **WebP export**, not bloated PNGs) and one voice CLI (TTS → `.ogg`/`.mp3` + duration manifest + Godot `--import`).
7. **Automated TTF Glyph Audit:** Validate every literal UI string against the actual bundled `.ttf` `cmap` tables in `Tests/` so WebAssembly never ships tofu `[2605]` missing-glyph boxes.
8. **Day-1 Dual-Layer Judge + Playthrough Bot:** Pair a windowed multi-res screenshot/clip/overlap/FPS/P99 judge (`-- --judge`) with a headless playthrough simulator + GZip replay archive (`<= 10 MB`).
9. **Build Script Hygiene:** `$env:UseSharedCompilation = "false"`, `Start-Process` with file redirection (never piped Godot `--import` or `2>&1` deadlocks), `0 IL20xx/IL30xx` trim gate, and automatic `dist/` pruning.
10. **Human Playtest Cadence & Release Window:** Commit continuously to Git, push live itch.io HTML5 updates at most **once every ~2 hours**, and schedule a real phone/tablet/browser human playtest after every major vertical slice — automated `100/100` cannot measure *fun*.
