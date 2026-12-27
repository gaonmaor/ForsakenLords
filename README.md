# Forsaken Lords (`v1.59.0` — Stable Release)

**By Wonky Wolf Games** — A touch-first dark-fantasy & sci-fi real-time strategy game built in **Godot 4.7.2 (.NET 8 / C#; WebAssembly AOT via `.NET 10`)** targeting **Windows (Win64)**, **Android (ARM64 APK)**, and **WebAssembly (HTML5)**.

**Play Free on itch.io:** https://gaonmaor.itch.io/forsaken-lords

## Key Features

- **Two Asymmetric Factions (39 Units • 21 Structures + 45 Painted Structure/Tier Models • 100% Original Lore):**
  - **Iron Crown:** Stone fortresses with painted construction cranes, Keep **Militia Bell**, **Repair-All / Auto-Repair**, autonomous Peasant resource economies, **Dojo Cross-Training** (`Shieldguard`, `Longbowman`, `Sunpriest` → `Bladewarden`, `Dawnblade`, `Starweaver` → Tri-Master **Grand Archon**), **Sunshield Bulwarks** (18% melee reflect), **Warhorse Stables** (`Sunlance`, `Windstrider`, `Dawnstrider`, `Stormrider Captain`), **Siege Foundry** (`Ironbolt Ballista`, `Alchemist Sapper`, `Brimstone Trebuchet`), **Blacksmith** (`Ironbreaker`, `Arbalest`, `Pyromancer`), and **Wyrmspire** (`Emberwyrm Dragon`, `Skyclaw Griffin`).
  - **Xeno Hive:** Living organic structures grown inside pulsing **Bio-Cocoons** by sacrificing Drones on regenerative **Bio-Creep**, `Overhive` Larva 2× hatch charges, **Brood Queen Bio-Creep Nodes**, stealth **Void Stingers** (Chaos armor-shredding assassins), burrowing siege **`Spore Lurkers`**, explosive **`Bile Bombers`** (3× building damage), **Bio-Plasma Spore Cannons**, soaring **`Vesperwings`**, **`Spore Broodlords`**, **`Synapse Lords`**, and titanic **`Hive Leviathans`**.
- **Organic Command Hierarchy & Hero System:**
  - Promote veteran soldiers into **Lieutenants** leading 6-unit Companies with tactical formations (**Line / Wedge / Box**) and auras, and elevate a Lieutenant to **Army Commander** with realm-wide directives.
  - Ascend up to **3 Heroes per player** (`Lv.1–10`) across 8 lineages with active skills, ultimates, **Lv.3 & Lv.6 Talents**, **4 Relic sockets**, **2-slot quick consumables** (`Healing Salve`, `Town Portal`, `Scroll of Protection`), painted bust portraits, and Altar/Overhive revival keeping gear & level.
- **16-Mission Dual-Arc Campaign (8v8 Parity) + Tutorial:**
  - **8 Iron Crown Missions (`M1–M8`)** + **8 Xeno Hive Missions (`X1–X8`)** featuring **6 named Heroes** (`Aldric`, `Lyra`, `Bram`, `Kael`, `Krax'thul`, `Vex'ara`), progressive tech hiding (locked buildings, units & upgrades stay hidden until earned!), **voiced story cutscenes** with WebAssembly duration sync, **3 difficulty tiers** (`Story`, `Veteran`, `Forsaken`) selectable inline on Briefing, dynamic **Side Quests**, **`CaptureRelays`** objectives (`X7`), **DestroyStructures** over-fog & minimap `TARGET`/`RELIC` beacons, **Phase-2 mid-mission escalations**, and **Campaign Mastery Armory** cosmetics (`48` stars + 6-rune orbiting Hero Auras).
- **Living Maps, Objectives & Tactical AI 3.0:**
  - **5 distinct maps** (including **Sunken Citadel** and **`96×64` Obsidian Caldera**) with High-Ground elevation (`+15%`/`-18%` ranged), **3 contested Starwarden Relays**, **Frontier Mercenary Guild**, **7 Neutral World Monsters & Bosses** (including `Dire Wolves`, `Crystal Basilisks` & `Magma Behemoths`), **16 unique Relic/Tome icons**, **9-tap soft Fog-of-War**, animated critters with smooth hoof-pivoted walking, rich glowing ore veins, dynamic weather, collapse rubble & blast craters, and **5 selectable AI personalities** (`Balanced`, `Rush`, `EcoExpand`, `TechAirSiege`, `Turtle` + `Random`) with True Sight burrow detection, Ore/Timber rebalancing, Xeno Hero/Lair reserve & Drone protection, decisive finisher pushes, and anti-air expansion defense.
- **Combat Polish, Survival 2.0 & Mutators:**
  - Scaled kill Bounty & Hero XP, O(N) spatial-hash unit separation, ranged/air **overkill prevention**, **Auto-Heal** toggle, **5 Battle Mutators** (*Blood Moon*, *Rich Veins*, *Fogless War*, *Heroic Awakening*, *Rapid Siege*), and **Survival 2.0** rotating 5 themed waves (*Swarm Rush*, *Siege Column*, *Sky Raid*, *Caster Coven*, *Dual-Lane Pincer*) with **3-card War Blessings**.
- **True Mobile-First, Portrait (`430×932`), Tablet & Desktop (`1280×720`–`4K`) HUD:**
  - **Hold-and-drag Box Selection (`BOX SELECT • N (+W wrk excl)`)** preferring combat units over workers and cancelling cleanly into pinch-zoom.
  - **Long-press Quick Menus** with tactile radial charge ring on friendly units, towers, Keeps, Overhives & all 12 production halls (Move, A-Move, Defend, Patrol, Stop, `New Co.`, full Magic + live CD dimming, Hero Consumables, Tower upgrades, rally).
  - **Dual `CMD`/`HUD` toggles** with mutually exclusive compact sheets (zero overlap on phones!), **redesigned `TECH` tab** with **11/11 unique hand-painted upgrade icons** & plain-English Selected-Upgrade Detail Panel, **6-slot visual portrait queues** with tap-to-cancel + `×` Cancel ALL, **inline Timber/Ore icon cost chips** across 100% of buttons, universal touch-drag scrolling with inertia, **Colorblind Palette**, **HUD Text Scale (`100%/115%/130%`)**, **Voice Subtitles**, and **Screen Shake %**.
- **Rich Modes & Mastered Audio:**
  - **6-Tab Field Manual & Lore Codex** with interactive DAG tech tree (`FIT`/`100%` zoom) & **39/39 unit portraits**, **Post-Match War Ledger & Timeline Graph**, **16 Commander Medals**, **Save / Load** (3 slots + Auto-Save + `F5`/`F9`), **LAN / Direct-IP Multiplayer + Spectator** (live Army & `/min` Income `Δ` strip, full snapshot parity), **Replay Theater 2.0** (VS Army bar, bookmark diamonds, Fog toggle, Auto-Follow), and **Map Editor 2.0** (`FLMAP2:` continuous touch brush painting, 20-step Undo & objective stamps).
  - **22 orchestral & sci-fi music themes**, **5 seamless biome ambient loops**, **78 SFX (`76` WAV + `2` procedural)** including `sfx_arrow_hit` and per-species cycling alien bio-acoustics, and **456 voiced lines** with round-robin cycling and Web Audio API bridging on HTML5.

## Controls & Quick Shortcuts

| Action | Shortcut / Gesture |
| :--- | :--- |
| Pan Camera | `WASD` / Arrow Keys / Middle-drag / Touch drag |
| Box Select | Hold-and-drag (`0.28s` hold → drag) / `Shift`+drag |
| Smart Move / Gather / Attack | Double-tap (Touch) / Right-click (PC) |
| Floating Quick Menu | Long-press unit / building / Keep |
| Attack-Move / Patrol / Burrow | `[V]` / `[L]` (`Shift+Click` queues waypoints) / `[B]` |
| Select All Army / Wounded `<40%` | `[F6]` / `[I]` |
| Cycle Formation | `[O]` (`Line` / `Wedge` / `Box`) |
| Militia Bell / Repair-All / Creep Node / Mute | `[Alt+B]` / `[Alt+R]` / `[Alt+C]` / `[Alt+M]` |
| Army Pins / Heroes / Skill / Ult | `[1–4]` (`Ctrl+1–4` bind) / `[F1–F3]` / `[Q]` / `[E]` |
| Hero Consumables / Ping | `[C]` / `[N]` / `[K]` (`[F4]` LAN) |
| Keep / Idle Worker / Save / Load | `[H]` / `[Tab]` or `[.]` / `[F5]` / `[F9]` |
| Pause / Close Top Modal | `` ` `` / `Pause` / `Esc` |

## Automated Quality Verification (`v1.57.0`)

- **Core Simulation Suite:** `dotnet run --project Tests/ForsakenLords.Tests.csproj -c Release` — **`443 passed, 0 failed`** (`0` warnings, `0` errors across Debug & Release).
- **Autonomous Real-Player Judge v6:** `godot --path . -- --judge` — **`100 / 100` S-Tier (Genre Benchmark)** across **`80` screen states / `119` captures** (`102.4 FPS`, `26.23 ms P99`, `0.8 ms` boot, `0` clips / `0` overlaps / `0` hidden footers / `0` bad HScrolls / `0` button overflows, `Enemy Hero True`).
- **Full Campaign & Feature Playtest Judge:** `dotnet run --project Tests/ForsakenLords.Tests.csproj -- --campaign-judge` — **`86 / 100`** (`48` runs: `16/16` Story wins, **`0` trapped ground starter units/heroes**, `97.4%` GZip retrospective archive at `380.4 KB / 10 MB`).

## Build & Distribution

- **Windows (Win64):** `dist/ForsakenLords_v1.57.0_Win64.zip`
- **Android (ARM64 Signed APK):** `dist/ForsakenLords_v1.57.0.apk`
- **WebAssembly (HTML5 + Web Audio):** `dist/ForsakenLords_v1.57.0_Web_HTML5.zip`
- **Live Store Page:** https://gaonmaor.itch.io/forsaken-lords
