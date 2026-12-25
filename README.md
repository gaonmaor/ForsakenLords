# Forsaken Lords (`v0.68.0`)

**By Wonky Wolf Games** — A touch-first dark-fantasy & sci-fi real-time strategy game built in **Godot 4.7.2 (.NET 8 / C#)** targeting **Windows (Win64)**, **Android (ARM64 APK)**, and **WebAssembly (HTML5)**.

## Key Features

- **Two Asymmetric Factions (32 Units • 21 Structures • 100% Original Lore):**
  - **Iron Crown:** Stone fortresses, autonomous Peasant resource economies, **Dojo Cross-Training** (`Shieldguard`, `Longbowman`, `Sunpriest` → `Bladewarden`, `Dawnblade`, `Starweaver` → Tri-Master **Grand Archon**), **Warhorse Stables** (`Sunlance`, `Windstrider`, `Dawnstrider`, `Stormrider Captain`), **Siege Foundry** (`Ironbolt Ballista`, `Brimstone Trebuchet`), **Blacksmith** (`Ironbreaker`, `Arbalest`, `Pyromancer`), and **Wyrmspire** (`Emberwyrm Dragon`, `Skyclaw Griffin`).
  - **Xeno Hive:** Living organic structures grown by sacrificing Drones on regenerative **Bio-Creep**, `Overhive` Larva 2× hatch charges, burrowing siege **`Spore Lurkers`**, explosive **`Bile Bombers`**, soaring **`Vesperwings`**, **`Synapse Lords`**, **`Brood Queens`**, and titanic **`Hive Leviathans`**.
- **Organic Command Hierarchy & Hero System:**
  - Promote veteran soldiers into **Lieutenants** leading 6-unit Companies with tactical formations (**Line / Wedge / Box**) and auras, and elevate a Lieutenant to **Army Commander** with realm-wide directives.
  - Ascend up to **3 Heroes per player** (`Lv.1–10`) with skills, ultimates, **Lv.3 & Lv.6 Talents**, **4 Relic sockets**, **2-slot quick consumables** (`Healing Salve`, `Town Portal`, `Scroll of Protection`), and Altar/Overhive revival keeping gear & level.
- **12-Mission Dual-Arc Campaign:**
  - **7 Iron Crown Missions** + **5 Xeno Hive Missions** featuring **6 iconic named Heroes** (`Aldric`, `Lyra`, `Bram`, `Kael`, `Krax'thul`, `Vex'ara`), bespoke painted portraits, progressive tech gating, **unique voiced cutscene lines**, **3 difficulty tiers** (`Story`, `Veteran`, `Forsaken`), dynamic **Side Quests**, Arc Hero carry-over mastery, and reactive **Phase-2 mid-mission escalations**.
- **Living Maps & Strategic AI:**
  - Larger **`88×60` & `96×64`** arenas including **Obsidian Caldera** with High-Ground elevation (`+15%`/`-18%` ranged), night sleeping creeps & ambush strikes (`+20%`), **4 Neutral Bosses** with telegraphed AoE abilities, **Neutral Shrines & Merchant Camps**, **16 World Relics/Tomes**, dynamic weather & day/night cycle, and painted passive critters.
  - **5 selectable AI personalities** (`Balanced`, `Rush`, `EcoExpand`, `TechAirSiege`, `Turtle` + `Random`) with fast-expand economy, 2-prong flanking, smart focus-fire, Hero spellcasting, and contextual commander taunts.
- **Touch & Desktop Ergonomics:**
  - Smart tap / double-tap / right-click commands, **context-aware Touch Radial Wheel** (`A-MOVE`/`WORK`, `MOVE`, `HOLD`/`PING`, `RALLY`, `SKILL`/`BURROW`), multi-unit drag-box lasso selection, double-click same-type screen selection, crimson Attack-Move waypoints, **`[F6]` ARMY** quick-select pill, **`[1–4]` Control Group Pins**, **`[K]` Tactical Ping**, **`[Tab/.]` Idle Worker** finder, compact phone HUD toggle, and **zero-overlap** `≥44px` touch targets.
- **Rich Modes & Tools:**
  - **6-Tab Illustrated Field Manual** with interactive DAG tech tree & bestiary, **Post-Match War Timeline Graph**, **Save / Load v2** (persists AI strategy, timeline, side quests, consumables & fog), **Endless Survival**, **Tutorial**, **LAN PvP + Spectator Mode**, **Replay Theater** with scrubber & bookmarks, and **Custom Map Editor** with share codes.
- **Orchestral Soundtrack, Ambience & Voices:**
  - **16 seamless orchestral & creepy sci-fi music themes** (`GeneralUser GS` SoundFont2), **4 seamless biome ambient loops**, **64 mastered SFX** with spatial offscreen attenuation, and **345 unique voiced character/hero/cutscene lines** (including full Web Audio API bridge on HTML5!).

## Controls & Quick Shortcuts

| Action | Shortcut / Gesture |
| :--- | :--- |
| Pan Camera | `WASD` / Arrow Keys / Touch drag |
| Smart Move / Gather / Attack | Double-tap (Touch) / Right-click (PC) |
| Context Radial Wheel | Long-press on map (Touch/Mouse) |
| Attack-Move | `[V]` |
| Cycle Formation | `[O]` (`Line` / `Wedge` / `Box`) |
| Select All Combat Army | `[F6]` or `ARMY ×N` pill |
| Army Pins / Control Groups | `[1–4]` (Double-tap snap) / `[Ctrl+1–4]` Bind |
| Heroes / Skill / Ultimate | `[F1–F3]` / `[Q]` / `[E]` |
| Hero Consumables | `[C]` / `[N]` or Hero Strip buttons |
| Tactical Ping (World + Minimap) | `[K]` (`[F4]` in LAN PvP) |
| Burrow (Spore Lurker) | `[B]` |
| Keep / Idle Worker | `[H]` / `[Tab]` or `[.]` |
| Quick Save / Quick Load | `[F5]` / `[F9]` |
| Pause / Close Modal | `` ` `` / `Pause` / `Esc` |

## Automated Quality Verification (`v0.68.0`)

- **Core Simulation Suite:** `dotnet run --project Tests/ForsakenLords.Tests.csproj -c Release` (`160` pure-C# deterministic unit & multi-personality balance soak tests).
- **Autonomous Real-Player Judge v2:** `run_judge.bat` — captures **35 live `1920×1080` screenshots**, verifies Full & Compact HUD overlap, `SpriteVault` texture completeness, `96×64` Caldera stress FPS, strategic AI gating, and audio telemetry (`100 / 100 S-Tier`).

## Build & Distribution

- **Windows (Win64):** `dist/ForsakenLords_Win64.zip`
- **Android (ARM64 Signed APK):** `dist/ForsakenLords.apk`
- **WebAssembly (HTML5 + Web Audio):** `dist/ForsakenLords_Web_HTML5.zip`
- **Live Store Page:** https://gaonmaor.itch.io/forsaken-lords
