# Forsaken Lords — Architecture & Design Plan (`v0.88.0`)

**Studio:** Wonky Wolf Games  
**Engine:** Godot 4.7.2 (.NET 8 / C#; WebAssembly AOT via `.NET 10`)  
**Platforms:** Windows (Win64), Android (ARM64), WebAssembly (HTML5)

## Core Architecture

1. **Pure-C# Deterministic Core (`Scripts/Core/`):**
   - Zero `Godot`, zero `System.Linq`, zero reflection-based JSON (100% NativeAOT & WASM safe).
   - `SimulationWorld.cs`: Economy, Dojo cross-training, living Bio-Creep & **Bio-Creep Nodes**, Militia Bell, Repair-All / Auto-Repair, **3 Starwarden Relays**, **Frontier Mercenary Guild**, autonomous squads & Commander hierarchy, Hero leveling/talents/relics/consumables, High-Ground & Damage×Armor matrix, Night sleeping creeps, 4 Neutral Bosses with telegraphed AoE, **scaled Kill Bounty/XP**, **O(N) spatial-hash separation**, **ranged overkill prevention**, **Auto-Heal toggle**, **Tactical AI 2.0** (5 personalities), **14-mission dual-arc Campaign (`M1–M7` / `X1–X7`)** with Phase-2 escalations, `CaptureRelays` & Side Quests, **Battle Mutators**, **Survival 2.0 themed waves + War Blessings**, Tutorial, and 15s `MatchTimelinePoint` sampling + War Ledger stats.
   - `WorldMap.cs`: Deterministic `TwinFords`, `ShatteredHighland` (`88×60`), `CrownBasin`, and `ObsidianCaldera` (`96×64`) generators with A* pathfinding, elevation plateaus, fog of war, landmarks, and **`FLMAP2:`** custom map code serialization (20-step Undo, objective stamps, backward-compatible with `FLMAP1:`).
   - `WorldSaveCodec.cs` & `MatchReplay.cs`: Versioned AOT-safe JSON serialization persisting full world state, fog, campaign progress/phase-2 flag, AI strategy, side quests, hero consumables, Patrol loops, Creep Nodes, Militia timer, Auto-Repair, Relays, Mercenaries, Mutators, Blessings, Auto-Cast, and War Timeline graph.
   - `NetProtocol.cs`: Host-authoritative LAN PvP & Spectator protocol (`NetCmdKind` `0–24`, covering building, training/siege/air, movement, Patrol, Attack-Move, formation, consumables, burrow, Call to Arms, Repair-All, Plant Creep Node, Hire Mercenary, Auto-Train/Auto-Repair toggles, and chat/ping).

2. **Presentation & Rendering (`Scripts/Rendering/`):**
   - `SpriteVault.cs`: Hand-painted RGBA sprite catalog covering **32 units**, **21 buildings** (with tier upgrades, tower variants, stone crane scaffolding & Xeno Bio-Cocoon morphs), **14 bust portraits** (`6` Campaign Heroes + `4` Neutral Bosses + `4` Skirmish Hero lineages), **16 unique Relic/Item icons**, painted objective props (`Starwarden Relay`, `Bio-Creep Node`, `Starwarden Obelisk`), collapse rubble & blast craters, north-facing Peasant & Drone carry poses, critters, and Caldera volcanic props.
   - `WorldRenderer.cs`: Layered 2D renderer with **9-tap Gaussian FBM Fog-of-War shader**, dynamic day/night, volcanic ash/embers, highland snow flurries, storm lightning bolts, colossal camera shake tiers, Bio-Creep territory, building `u_damage` scorch shader, Hero Mastery Armory auras & banners, Dragon breath plumes, Town Portal vortex FX, and floating tactical callouts.

3. **Touch-First UI & Audio (`Scripts/UI/`, `Scripts/Audio/`):**
   - `RtsHud.cs`: Ornate 9-slice medieval/sci-fi UI supporting Full Desktop and Compact Phone modes (`≥44px` targets, zero overlap), **6-wedge Touch Radial Wheel**, Hero Strip & Context Dock bust portraits, Warband multi-unit dock, Damage×Armor chips, `[1–4]` Army Pins, `[F6]` `ARMY ×N`, `[I]` wounded selection, 6-tab Field Manual with DAG tech tree, Post-Match **Overview | War Ledger** tabs, Replay Theater 2.0 (VS Army bar, Fog perspective, Auto-Follow), **16 Commander Medals / Lifetime Stats**, inline Campaign Briefing difficulty, and Accessibility (**Colorblind Palette**, **HUD Text Scale 100%/115%/130%**, **Subtitles**, **Screen Shake %**).
   - `RtsAudioEngine.cs`: Dual-deck crossfading Music Director with `-6 dB` voice ducking, spatial camera-attenuated SFX, **18 seamless music themes**, **5 ambient biome loops**, **77 mastered SFX** (w/ per-species Xeno acoustics & Hero/Boss stingers), and **365 unique TTS voice lines** bridged to Web Audio API on HTML5 (with live ambience gain sync).

4. **Verification Pipeline (`Tests/`, `Scripts/Judge/`):**
   - `Tests/ForsakenLords.Tests.csproj`: **187** pure-C# deterministic unit & multi-personality balance soak tests (`0` warnings, `0` errors).
   - `Scripts/Judge/RtsAiJudge.cs`: Autonomous windowed playtest Judge v2 auditing 35 `1920×1080` captures, HUD bounds, `SpriteVault` texture completeness, `96×64` stress FPS, AI strategy execution, and audio assets (`100 / 100 S-Tier`).
