# 04 — Optimization & 3×–5× Speedup Blueprint

> How to build **Project #4+** (and upgrade existing Wonky Wolf Games titles) dramatically faster, cleaner, smaller, and with far less rework.

---

## 1. Extract a Reusable `WonkyWolf.Shared` Studio Starter Kit

Stop re-solving the same infrastructure on every game. Promote these **8 proven modules** into a shared template repository copied (or submodule-linked) on Day 1 of every new Godot 4.7.2 + C# project:

| Module | Source Best-of-Breed | What It Gives You on Day 1 |
| :--- | :--- | :--- |
| **`CoreTemplate` + `Tests/`** | *Forsaken Lords* | Pure-C# deterministic sim loop (zero Godot, zero LINQ, zero reflection JSON) + console test runner (<5s feedback) + TTF `cmap` glyph audit + banned-term / reflection-JSON static guard. |
| **`SafeStorage`** | *Wyrm-Morph* + *Forsaken Lords* | Source-generated `[JsonSerializable]` save/profile contexts, atomic write-to-temp + rename, `.bak` corruption recovery, size/depth caps, `NaN`/clamp sanitizers, `localStorage` bridge on WebAssembly. |
| **`ResponsiveUiKit`** | *Forsaken Lords* | `UiScalePolicy` (`430×932` portrait, `844×390`, `915×412`, `1024×600`, `1280×720`–`3840×2160`), explicit 4-anchor reset helpers, pinned-footer modal builder, universal touch-drag inertia `ScrollContainer` controller, inline icon cost chips, `>= 44px` target constants, `TryCloseTopModal()` Back/`Esc` stack. |
| **`AudioAndWebBridge`** | *Forsaken Lords* | Dual-deck crossfade music director, `-6 dB` voice ducking, spatial SFX throttler, split `sfxVoiceSeq`/`narrSeq` JS bridge, `pendingAmbience` unlock queue, auto-generated `VoiceDurations` table, `2800ms` fetch timeout, `index.html` WebAudio template. |
| **`AndroidPowerGovernor`** | *Wyrm-Morph* | Adaptive FPS (`60` active / `30` animated menu / `10` backgrounded / `LowProcessorUsageMode` behind static modals), `gl_compatibility` zero-MSAA on mobile, dynamic wake-lock, lifecycle pause/mute/atomic save flush, double-back exit on Title. |
| **`StudioJudgeTemplate`** | *Forsaken Lords* | Windowed multi-res Judge (clips, overlaps, hidden footers, bad HScrolls, text overflows, missing textures, FPS/P99/boot telemetry, PNG screenshots) + headless full-run playthrough bot + GZip `.flrep.gz` highlight archive capped at `10 MB`. |
| **`ManifestAssetPipeline`** | Consolidated from `Tools/` | **One** Python sprite CLI (`assets_manifest.json` → Nano Banana generation, chroma-key, trim, pad, **WebP export**, hash cache) + **one** voice CLI (`voices_manifest.json` → Gemini TTS, loudness normalize, `.ogg` + `.mp3` + duration C# table + Godot `--import`). |
| **`BuildAndPublishKit`** | *Forsaken Lords* + *Wyrm-Morph* | Parameterized `build_all.ps1` + `publish_to_itch.ps1`: `UseSharedCompilation=false`, `Start-Process` file redirection, `.gdignore` auto-check, `0 IL20xx/IL30xx` gate, `< 1000` POSIX HTML5 ZIP check, `apksigner` verify, `butler` publish + status verify, Google Drive backup, and `dist/` retention pruning (keep latest 2–3 builds). |

---

## 2. Architecture Rules to Cut Rework in Half

1. **Cap File Sizes Early:** Split UI and Simulation files into clean C# `partial class` modules (`~600–1,200` LOC max). Example for a strategy/tactics game:
   - `SimEconomy.cs`, `SimCombat.cs`, `SimAi.cs`, `SimCampaign.cs`, `SimOrders.cs`, `SimPersistence.cs`
   - `HudTopBar.cs`, `HudDrawer.cs`, `HudContextDock.cs`, `HudQuickMenu.cs`, `HudModals.cs`, `HudCodex.cs`
2. **Data-Driven Catalogs Over Hardcoded Branches:** Drive units, buildings, upgrades, tech unlocks, and campaign missions from structured catalog tables so tooltips, Bestiary, Tech Tree DAG, AI, and balancing tests all read one single source of truth (prevents drift like `Need Altar` / `+6 vs +9 Pop` / `453 vs 456`).
3. **Invariant Tests Over String Tests:**
   - Every map/mission start asserts **A* reachability for every non-flying unit/Hero**.
   - Every economy/queue transition asserts **resource conservation** (no free units, 100% cancel/destroy refunds).
   - Every AI faction runs a **2-minute headless soak** verifying economy stays alive, supply isn't deadlocked, and tier-2/hero milestones fire.
4. **Separate Fast Inner Loop vs. Outer Loop:**
   - **Inner loop (`< 10s`):** `dotnet build` (`net8.0`) + `CoreTests` + targeted headless soak. Run on every edit.
   - **Outer loop (`~2 min`):** Windowed Judge v6 across all viewports + manual visual inspection of changed PNGs. Run once per milestone.
   - **Release loop (`~12 min`):** Win64 + Android APK + `.NET 10` WebAssembly AOT + `butler` push. Run roughly **every ~2 hours** or on tagged stable releases.

---

## 3. Concrete Runtime & Bundle-Size Optimizations

| Optimization | Expected Impact | Notes |
| :--- | :--- | :--- |
| **PNG → WebP sprite migration** | **35%–55% smaller Web/APK**, faster browser cold-start | Proven in *Wyrm-Morph* (`160+` WebP sprites). Biggest single win for *Forsaken Lords*'s `126.75 MB` WebAssembly download! |
| **Pre-compressed Brotli/GZip siblings + lazy audio streaming** | Faster itch.io/browser first-frame & lower peak WASM heap | Already outputting 78 precompressed siblings via `2dog`; keep music/ambience/voices external MP3s (never embedded in `.pck`) so initial `.pck` boots fast. |
| **Zero-allocation hot paths** | Stable `100+ FPS` / `< 25 ms P99` | Reuse `byte[]` buffers for dynamic textures (`FogOverlay`), O(N) spatial hash for separation/targeting, cached UI labels, avoid LINQ/closures inside `_Process` and sim ticks. |
| **Lazy/on-demand asset & music loading** | Lower Android RAM & faster launch | Proven in *Wyrm-Morph* (LRU-cached chapter bosses & lazy-synthesized music themes); adopt for campaign portraits/biome tracks in larger titles. |
| **Automated `dist/` pruning** | Reclaim `15–25 GB` SSD periodically | Keep only latest 2–3 builds locally once verified on itch.io & Google Drive. |

---

## 4. Recommended Production Cadence for Future Games

1. **Vertical Slice First (Week 1–2 equivalent):** One map, one faction/character, full core loop, mobile portrait + landscape + desktop UI skeleton, `CoreTests`, `SafeStorage`, and `Judge` running across all 6 viewports — *before* expanding content!
2. **Content Scaling via Manifests:** Once the vertical slice passes a **real phone + browser human playtest**, batch-generate sprites (WebP), voices (TTS + duration table), and levels from JSON manifests in parallel.
3. **Hardening & Asymmetric Expansion:** Add 2nd faction / endgame / multiplayer / editor using the shared invariants (`0` trapped spawns, full LAN snapshot parity, `0` trim warnings).
4. **Release Gate & Human Playtest Pause:** Hit `0/0` build warnings, `100%` tests, `100/100` Judge, fresh screenshots + short FFmpeg trailer (`~7–15 MB`, `libx264`/`aac` `+faststart`), publish all 3 itch.io channels, and pause for real player feedback.
