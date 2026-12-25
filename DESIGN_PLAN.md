# Forsaken Lords — Architecture & Design Plan (`v0.68.0`)

**Studio:** Wonky Wolf Games  
**Engine:** Godot 4.7.2 (.NET 8 / C#; WebAssembly AOT via `.NET 10`)  
**Platforms:** Windows (Win64), Android (ARM64), WebAssembly (HTML5)

## Core Architecture

1. **Pure-C# Deterministic Core (`Scripts/Core/`):**
   - Zero `Godot`, zero `System.Linq`, zero reflection-based JSON (100% NativeAOT & WASM safe).
   - `SimulationWorld.cs`: Economy, Dojo cross-training, living Bio-Creep, autonomous squads & Commander hierarchy, Hero leveling/talents/relics/consumables, High-Ground & Damage×Armor matrix, Night sleeping creeps, 4 Neutral Bosses with telegraphed AoE, 5 strategic AI personalities, 12-mission dual-arc Campaign with Phase-2 escalations & Side Quests, Survival, Tutorial, and 15s `MatchTimelinePoint` sampling.
   - `WorldMap.cs`: Deterministic `TwinFords`, `Crossroads`, `HighlandPass` (`88×60`), and `ObsidianCaldera` (`96×64`) generators with A* pathfinding, elevation plateaus, fog of war, landmarks, and custom map code serialization.
   - `WorldSaveCodec.cs` & `MatchReplay.cs`: Versioned AOT-safe JSON serialization persisting full world state, fog, campaign progress/phase-2 flag, AI personality, side quests, hero consumables, and War Timeline graph.
   - `NetProtocol.cs`: Lockstep/Host-authoritative LAN PvP & Spectator protocol (`PlaceBuilding`, `QueueUnit`, `MoveUnit`, `AttackUnit`, `AttackBuilding`, `GatherTile`, `SquadOrder`, `ResearchUpgrade`, `CastSkill`, `CancelQueue`, `ToggleBurrow`, `ChatPing`, `UpgradeTower`, `AttackMove`, `CycleFormation`, `UseConsumable`).

2. **Presentation & Rendering (`Scripts/Rendering/`):**
   - `SpriteVault.cs`: Hand-painted RGBA sprite catalog covering **32 units**, **21 buildings** (with tier upgrades & tower variants), **6 iconic Campaign Hero portraits**, **4 Neutral Bosses** with attack/windup/breath/back poses, **16 unique Relic/Item icons**, **4 painted critters**, **4 Caldera volcanic props**, **3 Neutral Shrine/Merchant sprites**, and directional back-3/4 + action keyframes.
   - `WorldRenderer.cs`: Layered 2D renderer with terrain blending, dynamic day/night & weather lighting, Bio-Creep territory, building `u_damage` scorch shader, living Xeno/Iron Crown ambient particles & overlays, Hero aura rings, Dragon breath plumes, shockwave rings, Attack-Move crimson waypoints, and floating tactical callouts (`HIGH!`, `AMBUSH!`).

3. **Touch-First UI & Audio (`Scripts/UI/`, `Scripts/Audio/`):**
   - `RtsHud.cs`: Ornate 9-slice medieval/sci-fi UI supporting Full Desktop and Compact Phone modes (`≥44px` targets, zero overlap), Hero Strip with cooldown fill bars & quick-click consumables, Warband multi-unit Context Dock, touch-visible Damage×Armor chips, `[1–4]` Army Pins, `[F6]` `ARMY ×N` pill, enhanced Minimap (Bio-Creep, Shrines, Boss danger dots, Side-Quest beacon), context-aware Touch Radial Wheel, 6-tab illustrated Field Manual with interactive DAG tech tree, and Post-Match War Timeline Graph.
   - `RtsAudioEngine.cs`: Dual-deck crossfading Music Director with `-6 dB` voice ducking, spatial camera-attenuated SFX (`760px` full → `1850px` cull), **16 seamless music themes**, **4 ambient biome loops**, **64 mastered SFX**, and **345 unique TTS voice lines** bridged to Web Audio API on HTML5.

4. **Verification Pipeline (`Tests/`, `Scripts/Judge/`):**
   - `Tests/ForsakenLords.Tests.csproj`: **160** pure-C# deterministic unit & multi-personality balance soak tests (`0` warnings, `0` errors).
   - `Scripts/Judge/RtsAiJudge.cs`: Autonomous windowed playtest Judge v2 auditing 35 `1920×1080` captures, HUD bounds, `SpriteVault` texture completeness, `96×64` stress FPS, AI strategy execution, and audio assets (`100 / 100 S-Tier`).
