# Forsaken Lords — Master Design Plan

**Genre:** Touch-First Autonomous Fantasy RTS (Warcraft III × Battle Realms)  
**Target Platforms:** Android Tablets & Phones (Landscape-first), Windows Desktop, Web HTML5  
**Engine:** Godot 4.7.2 (.NET 8 / C#), `gl_compatibility` mobile renderer  

---

## Confirmed Design Pillars
1. **Landscape-First Touch Ergonomics:** No box-selection required. 1-finger pan, 2-finger pinch-zoom, tap-to-select, tap-zone orders, large `>=52px` buttons, and Command Time slow-mo (`0.35×` / pause).
2. **Dark/High Fantasy Aesthetic:** Classic Warcraft III-inspired faction silhouettes, misty Fog of War, stone keeps, timber forests, and arcane sanctums.
3. **Queued Peasant Training + Auto-Train Toggle:** Classic Warcraft queued Keep training for Peasants (50 Ore, Pop Cap) with an optional one-tap `AUTO` toggle for hands-free mobile economy.
4. **Organic Officer Promotion:** Any soldier can rise to **Lieutenant** (and later **Commander** or **Hero** at the Altar of Lords).

---

## 5-Milestone Roadmap

### Milestone 1 — Touch Foundation, Economy & First Squads (`v0.1.0` — Done)
- Project scaffold, studio splash, procedural audio, smooth GPU Fog of War.
- `64×44` deterministic skirmish map with choppable forests, Ore veins, central river with 2 fords, neutral camps, and enemy raider base.
- Keep queued Peasant training + `AUTO` toggle; autonomous Timber/Ore/Build&Repair duty pools.
- Tier 1 Battle Realms evolution: Footman (Barracks), Archer (Archery Range), Acolyte (Arcane Sanctum).
- Organic Lieutenant promotion, squad recruitment, `GuardCamp` / `HoldZone` / `HuntArea` / `AttackTarget` orders, formation screening, Acolyte healing, Archer kiting, tactical retreat.
- Pure C# headless unit tests & 120s skirmish soak test.

### Milestone 2 — Commander Hierarchy, Tier 2 Cross-Training, Heroes & Relics (`v0.2.0` — Done)
- **25 Hand-Painted Nano Banana Sprites** across units, officers, heroes, buildings, and environment/relic props rendered with `YSortEnabled` `Sprite2D`, `fantasy_sprite.gdshader`, feathered shadows, and volumetric glows.
- **Commander** rank directing multiple Lieutenants (*Defend Realm / Creep & Level / Expand & Fortify / Grand Assault*).
- **Tier 2 cross-training** evolutions: **Warden**, **Templar**, **Spellbow**, and **Siege Champion**.
- **Blacksmith** building & weapon/armor upgrades Lv.1–3.
- **Altar of Lords**: organically ascend any unit into a Hero (cap 3 per player; Warlord, Archmage, Shadowstalker lineages), Levels 1–10, active skills + Level 6 Ultimates (auto-cast + manual clutch **Hero Strip**), Altar revival keeping level & relics.
- **4 Neutral Creep Camps** dropping **6 equippable Relics** (rendered with animated glowing chest sprite); **`150s` Day/Night cycle** (`CanvasModulate`).
- **3 Map Presets** (*Twin Fords*, *Shattered Highland*, *Crown Basin*) × **3 Difficulties** (*Squire*, *Lord*, *Forsaken*).
- **Adaptive Medieval Music** (procedural D Dorian Title & Battlefield scores + Web Audio bridge + independent `MUSIC`/`SFX` toggles) and **Persistent `PlayerProfile`** (atomic `.tmp`+`.bak` / Web `localStorage`).
- **14 Pure C# Core Tests** including a 180s full-feature soak test.

### Milestone 3 — Living Armies & Symphony of Iron (`v0.3.0` — Done)
- **Warcraft II/III-Grade Orchestral Audio** produced with **MeltySynth** + **GeneralUser GS v1.471.sf2** + **FFmpeg** (`Tools/AudioForge/`): 4 seamless 44.1 kHz stereo Vorbis themes (Title, Peacetime Day, Night, Battle) with 2.0s dual-deck crossfading + 32 mastered Foley+Orchestral WAV SFX across Desktop, Android, and WebAssembly.
- **45 Hand-Painted Nano Banana Sprites** (+13 back-3/4 views +7 action/attack/cast pose sprites) with 8-direction `u_bank` perspective yaw, articulated `u_walk_phase` stride, `u_action_swing` torso/weapon swings, directional FX, and `u_dissolve` corpse deaths.
- **Living Building Animations** for all 9 structures, construction scaffolding & golden scanline, damaged smoke/flames, rubble destruction, and animated sprite placement ghosts.
- **Illustrated HUD Menus:** 4×2 sprite-card Build Menu, unit portrait Train buttons, Hero Strip portraits, animated Context Dock portrait, live affordability tinting, command ground pings, camera micro-shake, combat damage numbers, and minimap battle pings.
- **15 Pure C# Core Tests** including granular combat/gather/build/tower/destruction event assertions and 180s soak test.

### Milestone 4 — Action Mastery & Real-Player Judgment Loop (`v0.4.0` — Done)
- **53/53 Hand-Painted Nano Banana Sprites:** Complete action/attack/gather/build/cast roster across every unit, officer, and hero (`+8` dedicated action sprites).
- **3-Phase Action Choreography:** Anticipation crouch → explosive lunge → elastic recovery, micro hit-stop, directional hit-flinch recoil, targeted pine-tree chop shudder, 3-layer slash smears, Templar cross flash, Champion shockwaves, tapered falling Starfall meteors, Blade Hurricanes, Arrow Fans, and tethered emerald Acolyte heal beams.
- **Autonomous Real-Player Judgment Harness (`Scripts/Judge/RtsAiJudge.cs`, `run_judge.bat`, `JUDGE_REPORT.md`):** Live windowed Vulkan playtester capturing 8 screenshots + full frame/HUD/animation/audio telemetry, audited by an independent `rts-player-judge` critic agent (**63.5 → 79.0/100** Pass 1→2 + Pass 3 polish fixing the P99 frame hitch, `44px` touch floor, open timber scaffolding, seamless meadow terrain, and Title Screen diorama).

### Milestone 5 — Sovereign Polish & Full AI Lord (`v0.5.0` — Done)
- **Rival Enemy AI Lord (`Dreadlord Kael`):** Staged base expansion (Archery Range, Altar of Lords, Blacksmith, Watchtower, Hovels), worker build rescue, Blacksmith upgrades, Warlord Hero ascension/revival & auto-cast combat skills, Keep defense recall, and difficulty-scaled mixed T1/T2 waves.
- **Audio Volume Sliders + Persistence:** Smooth `0–100%` Music/SFX sliders synced across Desktop, Android, and WebAudio in `PlayerProfile`.
- **Judge Pass 4 Verified (`63.5 → 79.0 → 87.4 / 100`, Zero P0s):** Forest-fade map edge & tight camera bounds, bold outer crimson rings on casting enemies, Hero 4-slot Relic sockets, Peasant 4-button quick duties, `HOW TO PLAY` modal, `EVOLVE` T2 labels, unified `T • O` currency spacing, feathered Starfall glow, and coalesced deposit popups (`16/16` CoreTests).

### Milestone 6 — Living World, Weather, Terrain & Animation Overhaul (`v0.6.0` — Done)
- **62/62 Hand-Painted Game Sprites (`66/66` incl. UI):** Added oak tree, ancient pine, chopped stump, mossy boulder crag, river rocks & cattails, grass/fern tuft, wildflower shrub, glowing ruined rune pillars, and bespoke Rival Boss **Dreadlord Kael** (`hero_dreadlord.png`).
- **Biome Terrain & Zero-Hitch Incremental Patching:** Preset-aware palettes, shoreline transitions, shallow-to-deep river gradients, cobblestone roads, Keep aprons, and `±2` tile pixel patching (**`P99: 24.44 ms`**, down 80.7%!).
- **Dynamic Weather & Atmosphere:** `CLEAR`/`MIST`/`RAIN`/`STORM` cycles, wind-gust shader coupling, cloud shadows, water currents, sunlit motes, Night fireflies, mist ribbons, slanted rain + puddle ripples, and Storm lightning flashes.
- **Animations, Craft & Judge Pass 5 (`91.8 / 100`):** Falling-tree stumps, ballistic arrow arcs, synchronized stride dust, bold diagonal scaffold cross-braces + night lanterns, fog-free Title diorama, top-center Event Toast lane, Rival AI Hovel-spam fix (`10`-structure fortress), and `17/17` CoreTests.

### Milestone 7 — Artisanal Fantasy HUD, Hand-Painted Tiles & Multi-Frame Animations (`v0.7.0` — Done)
- **97/97 Hand-Painted Nano Banana Assets (`+31` new):** 4 seamless 512×512 terrain tiles (`tile_grass`, `tile_dirt`, `tile_water`, `tile_stone`), 4 multi-frame unit keyframes (`unit_peasant_chop_up`, `unit_peasant_mine_up`, `unit_peasant_carry`, `unit_footman_windup`), 4 environment props (`prop_bridge_ford`, `prop_camp_banner`, `prop_fallen_log`, `prop_shrub_berry`), 2 ornate 9-slice UI frames (`ui_panel_stone`, `ui_btn_bevel`), and 17 glossy 128×128 HUD icons.
- **GPU Splatmap Terrain Shader (`Shaders/fantasy_terrain.gdshader`):** `64×44` RGBA8 splatmap with single-pixel incremental updates, dual-scale sampling, animated river currents & wet shoreline foam, biome tint, and forest vignette.
- **Ornate 9-Slice HUD & Relic Sockets (`Scripts/UI/RtsHud.cs`):** Carved stone/gold panels (`AxisStretchMode.Stretch`, zero seams), beveled buttons with centered icon+label layouts, top-bar resource/weather wells, framed minimap bezel, Relic icon sockets, golden corner L-brackets, and 3-tile fallen-log spacing.
- **Judge Pass 7 Verified:** **`95.1 / 100`** (`63.5 → 79.0 → 87.4 → 91.8 → 93.0 → 95.1`), **`Avg 16.33 ms` (`61.2 FPS`)**, **`P99: 19.06 ms`**, `17/17` CoreTests.

### Milestone 8 — Disciplines of War: Dojo Training, Combo Lieutenants & Tri-Master Champion (`v0.8.0` — Done)
- **108/108 Hand-Painted Nano Banana Assets (`+11` new):** Front/back/attack sprites for **Vanguard Captain**, **Runeblade Marshal**, and **Astral Ranger**, plus `unit_champion_cast.png` and dedicated `icon_relic_chalice.png`.
- **Direct Dojo Sending & Order-Independent Evolution:** Select any Peasant, T1, T2, or 2-discipline Lieutenant and tap/right-click a dojo (or use its Context Dock button `→ BARRACKS` / `→ ARCHERY` / `→ SANCTUM`); any 2 arts work in either order.
- **2-Discipline Combo Lieutenants & Tri-Master Grand Champion:** Enforces 2+ arts for Lieutenant promotion (3 bespoke archetypes with custom auras & hybrid kits) and requires all 3 arts (Combat + Archery + Arcane) for the ranged+melee **Grand Champion** crowned with an orbiting 3-color Discipline Halo.
- **Verification:** `20/20` CoreTests, `0 warn / 0 err`, Judge Pass 9 **`95.9 / 100`** (`RTS Depth: 9.9 / 10`) + Pass 10 polish (`61.4 FPS`, `P99: 19.97 ms`, zero dock clipping).

### Milestone 9 — Direct Move, Touch Rally Points & Live Building Progress (`v0.9.0` — Done)
- **110/110 Hand-Painted Nano Banana Assets (`+2` new):** `icon_cmd_move.png` (emerald winged boot + arrow) and `icon_cmd_rally.png` (royal sapphire-gold banner).
- **Direct Unit & Squad Move (`HoldManualPosition`):** Dedicated `MOVE` button (touch tap-map or desktop right-click) with cyan-gold path & ring preview; individually moved soldiers hold their manual position while still self-defending.
- **Touch & Desktop Building Rally Points:** `RALLY` button, tap-map preview, and right-click rally flag on `Keep`, `Barracks`, `ArcheryRange`, `ArcaneSanctum`, and `AltarOfLords` with door-to-rally marches.
- **Timed Upgrades & Live Progress Everywhere:** Timed Blacksmith forging (`7.0s / 9.5s / 12.0s`, no double-start), gold-bordered world-space `DrawHouseProgressPill` overlays on every active Keep/Dojo/Blacksmith/construction site, and live progress bars in `TRAIN`, `TECH`, and the Context Selection Dock.
- **Verification:** `23/23` CoreTests, `0 Warning(s) / 0 Error(s)`, Judge Pass 11 **`96.0 / 100`** (`RTS Depth: 10.0 / 10`, `61.3 FPS`, `P99: 21.44 ms`, zero P0 blockers).

### Milestone 10 — Company Clarity, Veteran Heroes, Combat Cards & FIFO Dojo Balance (`v0.10.0` — Done)
- **Company Command & On-Field Identity:** 6-color `SquadColors`, compact `C1`–`C4` top-bar pills, colored rings + mini Company Number Crests on every soldier & banner, `+ASSIGN` multi-tap mode, 1-tap `→ CO. N` / `SELECT CO. N` / `LEAVE CO.`, live Roster/Aura lines, and balanced `AutoRecruit`.
- **Veteran-Only Hero Ascension (`Tier >= 2` / `2+` Arts):** Enforced on both Player and Enemy AI (`Dreadlord Kael`), with rebalanced `2.05× HP / 1.55× DMG` scaling (`+10%` Sovereign Champion bonus).
- **Combat & Magic Clarity + Single-Unit FIFO Dojo:** Dedicated `MELEE`/`RANGED`/`HYBRID` + `DMG`/`ARM` + Magic/How-to-Cast Context Dock line, `TRAIN` mode tags + full tooltips, strict FIFO single-unit dojo progression (`MaxDojoQueue = 4`), Hybrid **Warden**, frontline Holy Mend **Templar**, deduplicated Relic drops, hidden `BUILDING 0%` pills, and `•` separators on `TECH` costs.
- **Verification:** `27/27` CoreTests, `0 Warning(s) / 0 Error(s)`, Judge Pass 12 **`96.5 / 100`** (`RTS Depth: 10.0 / 10`, `Touch HUD: 9.8 / 10`, `61.0 FPS`, zero P0 blockers).

### Milestone 11 — Warcraft III Icon-First HUD, Pop/Farm Clarity, Building Magic Upgrades & 3×2 Tech Tree (`v0.11.0` — Done)
- **Pop / Farm / Supply Clarity:** Top-bar `{Used}/{Cap} (+{Free})` / `FULL` well, `TRAIN` tab Supply & Farm Strip (`Alive`, `Cap`, `Free`, `Hovels`), and live unit counts (`Footman ×4 [M]`, etc.).
- **Warcraft III Command Grid & Iconic Stat Chips:** Uniform `72×58` icon-first command tiles with spaced costs (`50 O`, `80 O`, `100 O`, `40 O`), recessed `HP`/`DMG`/`ARM`/`Magic` stat chips, consolidated `||` + cycling `1×` speed button, and pruned redundant buttons.
- **3 New Building Magic / Realm Upgrades & 3×2 Tech Tree:** `ArcaneMastery` (Sanctum), `SacredVigor` (Altar), and `FortifiedMasonry` (Mill — `+2` Pop Cap per Hovel at Lv.2!) organized in a balanced 3×2 Tech Tree with inline progress bars and prerequisite badges, plus direct building-dock upgrade tiles.
- **Layering & Verification:** House progress pills draw above unit Company Number Crests & skip clipped edge stubs. `31/31` CoreTests, `0 Warning(s) / 0 Error(s)`, `SMOKE_EXIT=0` (zero leaks), Judge Pass 13 **`96.6 / 100`** (`RTS Depth: 10.0 / 10`, **`61.2 FPS`**, **`P99: 23.12 ms`**, Modern RTS Benchmark **`8.5 / 10`** overall / **`9.5`** touch UX & autonomy).

### Milestone 12 — Wings, Warsteeds & Siegecraft (`v0.12.0` — Done)
- **7 New Bespoke Nano Banana Sprites (`256×256` RGBA):** `unit_dragon.png` (Emberwyrm Dragon), `bld_stables.png` (Warhorse Stables), `bld_wyrmspire.png` (Wyrmspire), `unit_ballista.png` (Ironbolt Ballista), `unit_sunlance.png` (Sunlance Cavalier), `unit_dawnstrider.png` (Dawnstrider Paladin), and `unit_lt_stormrider.png` (Stormrider Captain); `unit_windstrider` falls back cleanly to genuine Nano Banana `Archer`.
- **Flying & Air-vs-Ground Rules (`Wyrmspire` + `Emberwyrm`):** Direct flight over water/forests/buildings, elevated wing-shadow & flapping lift, `CanAttackUnit` blocks ground melee vs air, splash `DragonFire` (`54px` AoE, `1.65×` siege), live Wyrmspire queue & progress pill.
- **Siege Warfare (`Ironbolt Ballista` at `Blacksmith`):** Crafted in the Forge queue (`85 T • 95 O`), `2.75×` building damage, outranges Watchtowers (`268 > 235`), prioritizes hostile structures, splash `SiegeBolt`.
- **Warhorse Stables Mounting (*Battle Realms* Style):** Mount land soldiers (`Footman/Warden` → **Sunlance**, `Archer/Spellbow` → **Windstrider**, `Acolyte/Templar` → **Dawnstrider**), preserving Disciplines; mounted officers become **Stormrider Captains** (*Thunder Charge*: `+16%` speed & `+15%` dmg).
- **Fantasy Roster, 5×2 `BUILD` Grid & `ELITE` Tab:** Refreshed fantasy display names/titles (`Shieldguard`, `Longbowman`, `Sunpriest`, `Bladewarden`, `Dawnblade`, `Starweaver`, `Grand Archon`, `High Marshal`, `Dawnblade Lord`, `Starfall Warden`), 10-card `5×2` `BUILD` grid, new `ELITE` tab, `[FLY]`/`[SIEGE 2.75×]`/`[MOUNTED]` chips, Enemy AI late-game Ballista/Dragon waves.
- **Verification:** `35/35` CoreTests, `0 Warning(s) / 0 Error(s)`, `SMOKE_EXIT=0`, Judge Pass 14 **`97.1 / 100`** (All-Time High! **`61.2 FPS`**, **`P99: 20.32 ms`**, Modern RTS Benchmark **`8.7 / 10`**).

### Milestone 13+ — Polish, Dread Court Faction, Voice Barks & Campaign (Planned)
- **`v0.13.0`:** Pass 14 polish (`Shieldguard` truncation, `T • O` cost consistency in `ELITE`, `HOW TO PLAY` Elite bullet, flame icon for `Fire Breath`, bespoke `unit_windstrider`) + unit voice barks & weather ambient audio beds (`Audio 7.8 → 9.2+`).
- **`v0.14.0`:** Second playable faction (**The Dread Court**) with Crypt/Bone/Shadow Dojos, Necromancers, Reavers & Dark Relics (biggest jump in Content & Replayability).
- **`v0.15.0`:** 5–7 mission **Realm Conquest** mini-campaign with persisted Hero traits, branching Lv.6 Hero Ultimates & post-match MVP timeline.
