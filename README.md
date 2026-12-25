# Forsaken Lords (`v1.0.2`)

**By Wonky Wolf Games** — A touch-first dark-fantasy & sci-fi real-time strategy game built in **Godot 4.7.2 (.NET 8 / C#)** targeting **Windows (Win64)**, **Android (ARM64 APK)**, and **WebAssembly (HTML5)**.

## Key Features

- **Two Asymmetric Factions (32 Units • 21 Structures + 14 Tier-2 Evolved Models • 100% Original Lore):**
  - **Iron Crown:** Stone fortresses with painted construction cranes, Keep **Militia Bell**, **Repair-All / Auto-Repair**, autonomous Peasant resource economies, **Dojo Cross-Training** (`Shieldguard`, `Longbowman`, `Sunpriest` → `Bladewarden`, `Dawnblade`, `Starweaver` → Tri-Master **Grand Archon**), **Warhorse Stables** (`Sunlance`, `Windstrider`, `Dawnstrider`, `Stormrider Captain`), **Siege Foundry** (`Ironbolt Ballista`, `Brimstone Trebuchet`), **Blacksmith** (`Ironbreaker`, `Arbalest`, `Pyromancer`), and **Wyrmspire** (`Emberwyrm Dragon`, `Skyclaw Griffin`).
  - **Xeno Hive:** Living organic structures grown inside pulsing **Bio-Cocoons** by sacrificing Drones on regenerative **Bio-Creep**, `Overhive` Larva 2× hatch charges, **Brood Queen Bio-Creep Nodes**, burrowing siege **`Spore Lurkers`**, explosive **`Bile Bombers`**, soaring **`Vesperwings`**, **`Synapse Lords`**, and titanic **`Hive Leviathans`**.
- **Organic Command Hierarchy & Hero System:**
  - Promote veteran soldiers into **Lieutenants** leading 6-unit Companies with tactical formations (**Line / Wedge / Box**) and auras, and elevate a Lieutenant to **Army Commander** with realm-wide directives.
  - Ascend up to **3 Heroes per player** (`Lv.1–10`) with skills, ultimates, **Lv.3 & Lv.6 Talents**, **4 Relic sockets**, **2-slot quick consumables** (`Healing Salve`, `Town Portal`, `Scroll of Protection`), painted bust portraits, and Altar/Overhive revival keeping gear & level.
- **14-Mission Dual-Arc Campaign (7v7 Parity):**
  - **7 Iron Crown Missions (`M1–M7`)** + **7 Xeno Hive Missions (`X1–X7`)** featuring **6 named Heroes** (`Aldric`, `Lyra`, `Bram`, `Kael`, `Krax'thul`, `Vex'ara`), progressive tech gating, **voiced cutscene lines**, **3 difficulty tiers** (`Story`, `Veteran`, `Forsaken`) selectable inline on Briefing, dynamic **Side Quests**, **`CaptureRelays`** objectives (`X6`), **Phase-2 mid-mission escalations** across all 14 missions, and Campaign Mastery Armory cosmetics (`42★` total).
- **Living Maps, Objectives & Tactical AI 3.0:**
  - Larger **`88×60` & `96×64`** arenas including **Obsidian Caldera** with High-Ground elevation (`+15%`/`-18%` ranged), **3 contested Starwarden Relays**, **Frontier Mercenary Guild**, **4 Neutral Bosses** with telegraphed AoE abilities, **16 World Relics/Tomes**, **9-tap soft Fog-of-War**, animated critters (flying ravens, grazing deer), rich glowing ore veins, volcanic braziers, highland cairns, Xeno ribcages, volcanic ash/embers, highland snow flurries, storm lightning, painted collapse rubble & craters, and **5 selectable AI personalities** (`Balanced`, `Rush`, `EcoExpand`, `TechAirSiege`, `Turtle` + `Random`) with True Sight burrow detection, low-HP siege/air retreat, and anti-air expansion defense.
- **Combat Polish, Survival 2.0 & Mutators:**
  - Scaled kill Bounty & Hero XP (`Boss > Hero > T3 > T2 > T1`), O(N) spatial-hash mass-weighted unit separation, ranged/air **overkill prevention**, **Auto-Heal** toggle, **5 Battle Mutators** (`BloodMoon`, `RichVeins`, `FoglessWar`, `HeroicAwakening`, `RapidSiege`), and **Survival 2.0** rotating 5 themed waves (*Swarm Rush*, *Siege Column*, *Sky Raid*, *Caster Coven*, *Dual-Lane Pincer*) with **3-card War Blessings**.
- **Touch & Desktop Ergonomics + Accessibility:**
  - Smart tap / double-tap / right-click commands, **6-wedge Touch Radial Wheel** (`A-MOVE`/`WORK`, `MOVE`, `PATROL`, `HOLD`/`PING`, `STOP`, `RALLY` + center `SKILL`/`BURROW`), **Patrol loops (`L`)**, Shift-queued waypoints, **`[I]` Select Wounded (`<40% HP`)**, **`[Alt+B/R/C/M]`** Militia Bell / Repair-All / Creep Node / Mute, **`[F6]` ARMY** quick-select, **Colorblind Palette (`Cyan/Amber`)**, **HUD Text Scale (`100%/115%/130%`)**, **Voice Subtitles**, **Screen Shake %**, and **Compact Phone HUD**.
- **Rich Modes & Audio:**
  - **6-Tab Field Manual** w/ DAG tech tree, **Post-Match War Ledger & Timeline Graph**, **16 Commander Medals / Lifetime Stats**, **Save / Load v2**, **LAN PvP + Spectator**, **Replay Theater 2.0** (VS Army bar, Fog perspective, Auto-Follow), **Map Editor 2.0** (`FLMAP2:` drag-brush + 20-step Undo + objective stamps).
  - **20 SoundFont2 orchestral & creepy sci-fi music themes**, **5 seamless biome ambient loops**, **75 mastered SFX files (`77` loaded)** (with per-species cycling Xeno bio-acoustics & Hero/Boss stingers), and **427 unique TTS voice lines** with multi-phrase round-robin cycling for every unit, officer, skirmish hero, and campaign hero across all actions (bridged to Web Audio API on HTML5).

## Controls & Quick Shortcuts

| Action | Shortcut / Gesture |
| :--- | :--- |
| Pan Camera | `WASD` / Arrow Keys / Touch drag |
| Smart Move / Gather / Attack | Double-tap (Touch) / Right-click (PC) |
| Context Radial Wheel | Long-press on map (Touch/Mouse) |
| Attack-Move / Patrol | `[V]` / `[L]` (`Shift+Click` queues waypoints) |
| Select All Army / Wounded `<40%` | `[F6]` / `[I]` |
| Cycle Formation | `[O]` (`Line` / `Wedge` / `Box`) |
| Militia Bell / Repair-All / Creep Node / Mute | `[Alt+B]` / `[Alt+R]` / `[Alt+C]` / `[Alt+M]` |
| Army Pins / Heroes / Skill / Ult | `[1–4]` (`Ctrl+1–4` bind) / `[F1–F3]` / `[Q]` / `[E]` |
| Hero Consumables / Ping / Burrow | `[C]` / `[N]` / `[K]` (`[F4]` LAN) / `[B]` |
| Keep / Idle Worker / Save / Load | `[H]` / `[Tab]` or `[.]` / `[F5]` / `[F9]` |
| Pause / Close Modal | `` ` `` / `Pause` / `Esc` |

## Automated Quality Verification (`v1.0.2`)

- **Core Simulation Suite:** `dotnet run --project Tests/ForsakenLords.Tests.csproj -c Release` (`209` pure-C# deterministic unit & multi-personality balance soak tests).
- **Autonomous Real-Player Judge v2:** `run_judge.bat` — captures **35 live `1920×1080` screenshots**, verifies Full & Compact HUD overlap, `SpriteVault` texture completeness (**352 hand-painted RGBA PNGs**), `96×64` Caldera stress FPS, strategic AI gating, and audio telemetry (`100 / 100 S-Tier`).

## Build & Distribution

- **Windows (Win64):** `dist/ForsakenLords_Win64.zip`
- **Android (ARM64 Signed APK):** `dist/ForsakenLords.apk`
- **WebAssembly (HTML5 + Web Audio):** `dist/ForsakenLords_Web_HTML5.zip`
- **Live Store Page:** https://gaonmaor.itch.io/forsaken-lords
