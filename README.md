# Forsaken Lords `v0.12.0` — *Touch-First Autonomous Fantasy RTS*

By **Wonky Wolf Games** — built in **Godot 4.7.2 (.NET 8 / C#)** for **Tablets, Phones (Landscape), PC (Win64), and Web (WebAssembly HTML5)**.

A dark-fantasy RTS inspired by **Warcraft II/III** and **Battle Realms**, engineered from the ground up for touch screens: command by **intent, duties, officers, heroes, and squad zones** rather than 200 APM box-selection.

---

## What's New in `v0.12.0` — *Wings, Warsteeds & Siegecraft*

- **Flying `Emberwyrm Dragon` & True Air-vs-Ground Combat (`Wyrmspire`):**
  - New **`Wyrmspire` (`DragonRoost`, 3×3)** structure hatches **Emberwyrm Dragons** (`110 T • 145 O`, `12s` live queue + progress pill).
  - Dragons fly **directly over rivers, forests, stone ridges, and buildings** with elevated soaring altitude, flapping animation, and offset winged ground shadows.
  - True *Warcraft II/III* targeting: pure ground melee units **cannot** attack flying units (`CanAttackUnit`); ranged units, Watchtowers, Arcane/Starfall spells, and other flyers engage them! Breathes splash **`DragonFire`** (`54px` AoE, `1.65×` building damage).
- **Heavy Siege Engine (`Ironbolt Ballista` at `Blacksmith`):**
  - Crafted directly in the **Blacksmith** production queue (`85 T • 95 O`, live `BALLISTA % • s` world-space pill).
  - **`2.75×` building damage multiplier**, splash damage vs ground clumps, **prioritizes hostile structures**, and **outranges Watchtowers (`268 > 235`)**.
- **`Warhorse Stables` Cavalry Mounting (*Battle Realms* Style!):**
  - Send eligible ground soldiers into **`Warhorse Stables` (3×2)** via tap, right-click, `→ Stables` dock button, or the new **`ELITE`** tab to mount warsteeds (**`Sunlance`** armored lancer, **`Windstrider`** swift mounted archer specialist, **`Dawnstrider`** mounted holy healer-paladin).
  - Promoting a mounted veteran forms a **`Stormrider Captain`** with the passive **Thunder Charge** aura (`+16%` move speed & `+15%` attack damage)!
- **Refreshed High-Fantasy Roster, Captains & 5×2 `BUILD` Grid + `ELITE` Tab:**
  - Fantasy names across units & officers: **Shieldguard**, **Longbowman**, **Sunpriest**, **Bladewarden**, **Dawnblade**, **Starweaver**, **Grand Archon**; Captains: **High Marshal**, **Dawnblade Lord**, **Starfall Warden**, **Stormrider Captain**, **Grand Archon**.
  - Crisp **5×2 `BUILD` grid** (all **10 buildings** with spaced `O` costs), new **`ELITE`** drawer tab (`Sunlance`, `Windstrider`, `Dawnstrider`, `Ballista`, `Emberwyrm`), `[FLY]` / `[SIEGE 2.75×]` / `[MOUNTED]` stat chips, and clean context docks (no invalid dojo buttons on Dragons/Ballistas/Cavalry).
- **7 New Bespoke Nano Banana Hand-Painted Sprites:** `unit_dragon.png`, `bld_stables.png`, `bld_wyrmspire.png`, `unit_ballista.png`, `unit_sunlance.png`, `unit_dawnstrider.png`, and `unit_lt_stormrider.png` (`unit_windstrider` cleanly falls back to genuine Nano Banana `Archer` after HTTP 503).
- **Verification:** **`35/35` Core Tests**, **`0 Warning(s) / 0 Error(s)`**, **`SMOKE_EXIT=0`** (zero leaks!), **Judge Pass 14 `97.1 / 100`** (New All-Time High! **`RTS Depth: 10.0 / 10`**, **`61.2 FPS`**, **`P99: 20.32 ms`**, Modern RTS Benchmark **`8.7 / 10`**!).

## Earlier Highlights (`v0.11.0` — *Warcraft III Icon-First Command HUD, Pop/Farm Clarity, Building Magic Upgrades & 3×2 Tech Tree*)

- **Clear Population, Farm & Supply Tracking:**
  - Top-bar Pop well now shows **`{Used}/{Cap} (+{Free})`** (turning coral-red **`FULL`** at 0 free slots and amber at `+1`) with full hover breakdown (`Alive`, `Queued`, `Cap`, `Hovels`, `Free Recruit Slots`).
  - `TRAIN` tab features a live **Supply & Farm Strip** (`Alive: 23 • Cap: 31 • +8 Free (5 Hovels)`) and live army counts (`Footman ×4 [M]`, `Archer ×3 [R]`, `Acolyte ×1 [H]`, `Warden ×2 [HYB]`, `Templar ×2 [H]`, `Spellbow ×2 [FRS]`, `Champ ×1 [3A]`).
- **Warcraft III Icon-First Command Grid & Iconic Unit Stat Chips:**
  - Replaced text walls with crisp **Iconic Stat Chips** (`HP`, `DMG` w/ melee/ranged/hybrid icon, `ARM`, `Magic`), compact Company roster/aura chips, and uniform **`72×58` Command Tiles** (`Move`, `Guard`, `Hold`, `Hunt`, `Attack`, `Assign`, `Recruit`, `Auto`, `Leave`, `Rally`, `Cmdr`, `Hero`, `3rd Art`) with spaced costs (`50 O`, `80 O`, `100 O`, `40 O`) and full tooltips.
  - Consolidated top-bar speed controls into **`||`** + **1 cycling speed pill** (`1×` → `1.5×` → `.35×`).
- **3 New Building Magic / Realm Upgrades + Organized 3×2 Tech Tree:**
  - **Arcane Mastery** (*Arcane Sanctum*, 0–2): `+25%/lv` magic healing & spell damage, `+0.8s/lv` Frost slow duration.
  - **Sacred Vigor** (*Altar of Lords*, 0–2): `-15%/lv` Hero skill/ult cooldowns, `+2 HP/s/lv` regen (Heroes/Templars/Champions), `+15%/lv` Hero XP.
  - **Fortified Masonry** (*Lumber Mill*, 0–2): `+25%/lv` building Max HP, `+20%/lv` Watchtower damage & `+15%/lv` range, **`+2` Pop Cap per Hovel** at Lv.2!
  - `TECH` tab is now a balanced **3×2 grid** (`Weapons`, `Armor`, `Masonry` / `Arcane`, `Vigor`, `Heroes/Revive`) with inline progress bars and prerequisite badges (`Need Mill`). Each building's dock also exposes its own upgrades directly.
- **Layer-Order Fix & Verification:** Dedicated `DrawBuildingProgressPills` pass draws house progress bars **above** unit Company Crests and skips clipped edge stubs. **`31/31` Core Tests**, **`0 Warning(s) / 0 Error(s)`**, **`SMOKE_EXIT=0` (zero leaks!)**, **Judge Pass 13 `96.6 / 100`** (`RTS Depth: 10.0 / 10`, **`61.2 FPS`**, **`P99: 23.12 ms`**, **`Boot: 0.7 ms`** at `2560×1440`).
- **Note on Bespoke Icons:** `gemini-nano-banana-3` experienced a transient HTTP 503 capacity outage during `v0.11.0`; `SpriteVault.cs` wires all 12 dedicated icon paths with clean fallbacks to existing glossy Nano Banana icons until capacity returns.

## Earlier Highlights (`v0.10.0` — *Company Clarity, Veteran Heroes, Combat Cards & FIFO Dojo Balance*)

- **Effortless Company Command & On-Field Identity:**
  - Compact color-coded top-bar buttons **`C1`–`C4`** (fitting alongside `CMD`, `ZONE`, `!ALT`, `MENU` with zero overflow at `1280×720`).
  - Every assigned soldier wears a matching **colored ground ring** and crisp **Company Number Crest** (`1`–`7`), Lieutenants display their number inside their banner, and tether lines light up whenever either the company **or any member** is selected.
  - Tap **`+ASSIGN`** on a company to multi-tap soldiers directly on the map, use 1-tap colored **`→ CO. 1` / `→ CO. 2`** buttons on free soldiers, **`SELECT CO. N`** / **`LEAVE CO.`** on assigned soldiers, and see live **Roster Composition & Aura** lines on the Company Dock. Balanced `AutoRecruit` reinforces the smallest company first.
- **Veteran-Only Hero Ascension (`Tier >= 2` / `2+` Disciplines):**
  - Peasants and T1 soldiers (`Footman`, `Archer`, `Acolyte`) can no longer ascend to Hero (enforced fairly for **both** the Player and **Dreadlord Kael**!). Rebalanced Hero scaling (`2.05× HP / 1.55× DMG` + `1.10×` Sovereign Champion bonus).
- **Clear Combat Style, Damage, Armor, Magic & How-to-Cast Info:**
  - Context Dock shows `HP`, `DMG`, `ARM`, Combat Style (`MELEE`, `RANGED (175)`, `HYBRID (MELEE + 135)`), company tag, and a dedicated **Magic / Ability & How-to-Cast** summary line (plus `1/2 Arts` / `Veteran` progression hints).
  - `TRAIN` tab displays compact mode tags (`[MELEE]`, `[RANGED]`, `[HEAL]`, `[HYBRID]`, `[FROST]`, `[3 ARTS]`) and full stat/magic/evolution tooltips.
- **Strict Single-Unit FIFO Dojo Training & Rebalanced Kits:**
  - Sending **1 Acolyte** to a Barracks trains **only that 1 Acolyte** into a **Templar** in strict FIFO order — sibling Acolytes remain untouched.
  - **Warden** (`Combat + Archery`) is now a true **Hybrid** (melee blade up close + crossbow bolts at mid-range, holds frontline). **Templar** (`Combat + Arcane`) is now a frontline melee **Holy Battlemage** with **Holy Mend** (`+18 HP / 4s` + `+4.5 HP/s` regen).
- **Pass 11 Visual Polish Included:** Deduplicated Hero Relic drops (`CROWN | FANG | FROST | AEGIS`), hidden `BUILDING 0%` pills until work begins, compact `→ {UNIT}` badges, `•` separators on `TECH` costs (`40 T • 70 O`), and valid green `03` placement ghost.
- **`27/27` Core Tests, `0 Warning(s) / 0 Error(s)` & Judge Pass 12 Verified:** **`96.5 / 100`** (new all-time high, **`RTS Depth: 10.0 / 10`**, **`Touch HUD: 9.8 / 10`**), **`61.0 FPS`** (`Avg 16.39 ms`, `P95 18.26 ms`, `P99 24.31 ms`, `Boot 1.0 ms` at `2560×1440`).

## Earlier Highlights (`v0.9.0` — *Direct Move, Touch Rally Points & Live Building Progress*)

- **Direct `MOVE` Command (Touch & Desktop):** Every selected friendly unit and Squad now has a dedicated **`MOVE`** button with a bespoke emerald winged-boot Nano Banana icon (`icon_cmd_move.png`). Tap the map in touch mode (or right-click on desktop) to move units directly; individually moved soldiers set `HoldManualPosition` so they hold at the destination while still self-defending without being pulled back by squad auto-recruit.
- **Touch & Desktop `RALLY` Points:** All production & revival buildings (`Keep`, `Barracks`, `Archery Range`, `Arcane Sanctum`, `Altar of Lords`) support setting a custom **`RALLY`** point (`icon_cmd_rally.png` button, tap-map preview, or desktop right-click). Live animated dashed flag lines show destinations and newly trained/evolved/revived units march cleanly from the doorway to the flag.
- **Timed Blacksmith Upgrades:** Weapons and Armor upgrades (`Lv.1–3`) now forge over timed progression (`7.0s / 9.5s / 12.0s`) on an idle Blacksmith (rejecting double-starts) with pulsing forge sparks.
- **Live House & HUD Progress Feedback:** Crisp dark-slate, gold-bordered `DrawHouseProgressPill` overlays appear directly above active structures (**Keep Recruiting** `% • s [Q:N]` + queue pips, **Dojo Training** `% • s` / `INCOMING: {UNIT}`, **Blacksmith Forging** `% • s`, **Constructing** `%`), paired with live progress bars in the **`TRAIN`** tab (Keep), **`TECH`** tab (Weapons & Armor), and **Context Selection Dock**.
- **110/110 Hand-Painted Sprites, `23/23` Core Tests & Judge Pass 11 Verified:** **`96.0 / 100`** (all-time high, **`RTS Depth: 10.0 / 10`**!), **`61.3 FPS`** (`Avg 16.32 ms`, `P95 17.8 ms`, `P99 21.44 ms`, `Boot 0.7 ms` at `2560×1440`), `0 Warning(s), 0 Error(s)`.

## Earlier Highlights (`v0.8.0` — *Disciplines of War: Battle Realms Dojo Training, Combo Lieutenants & Tri-Master Champion*)

- **Direct Dojo Sending & Order-Independent Cross-Training:**
  - Select any **Peasant**, **T1 soldier**, **T2 combo unit**, or **2-discipline Lieutenant** and tap/right-click a constructed `Barracks`, `Archery Range`, or `Arcane Sanctum` — or press its Context Dock button (`→ BARRACKS`, `→ ARCHERY`, `→ SANCTUM`) — to march them directly into training with a golden dashed path & top-layer `→ Dojo` pill badge.
  - Any 2-discipline combo works in **either order** (e.g., `Footman + Archery` OR `Archer + Barracks` = **Warden**).
- **3 Bespoke Special Combo Lieutenants (`2-Discipline Promotion Gate`):**
  - Promoting to **Lieutenant** now requires mastering **at least 2 disciplines** — and the combination dictates the special combo officer class, bespoke front/back/attack Nano Banana sprites, combat kit, and squad aura:
    - `Combat + Archery` → **Vanguard Captain** (halberd + wrist crossbow hybrid; *Skirmish Haste* aura)
    - `Combat + Arcane` → **Runeblade Marshal** (runic greatsword cleave + shockwave + heal pulse; *Bastion Regen* aura)
    - `Archery + Arcane` → **Astral Ranger** (twin starlight FrostBolt volley; *Astral Volley* aura)
- **Tri-Master Grand Champion (`All 3 Disciplines`):**
  - Requires mastering **Combat + Archery + Arcane** (from any T2 unit + 3rd missing dojo, or via **`MASTER 3RD → CHAMP`** on a 2-discipline Lieutenant).
  - Switches seamlessly between **ranged arcane-frost longbow volleys** (`unit_champion_cast.png`) and **close-range runic greatsword cleave**, crowned by a bright orbiting **3-color Discipline Halo** (ruby/emerald/sapphire).
- **108/108 Hand-Painted Sprites & Polish Pass:** Added **11 new Nano Banana assets** (full front/back/attack sets for all 3 Combo Lieutenants, `unit_champion_cast.png`, and dedicated golden-emerald **`icon_relic_chalice.png`** for `4/4` distinct Relic sockets). Fixed Y-staggered dark-backed squad zone pills, top-layer dojo march pills, 2-row non-clipping Peasant Context Dock, `03` ghost preview capture, and allied officer naming (`Valen` instead of duplicating `Dreadlord Kael`).
- **20/20 Pure C# Core Tests & Judge Pass 9/10 Verified:** **`95.9 / 100`** (`RTS Depth: 9.9 / 10`!), **`61.4 FPS`** (`Avg 16.29 ms`, `P95 17.75 ms`, `P99 19.97 ms`, `Boot 0.7 ms` at `2560×1440`).

## Earlier Highlights (`v0.7.0` — *Artisanal Fantasy HUD, Hand-Painted Tiles & Multi-Frame Animations*)

- **97/97 Hand-Painted Nano Banana Assets (+31 New):**
  - **4 Seamless 512×512 Terrain Tiles (`Assets/Sprites/tiles/`):** `tile_grass`, `tile_dirt`, `tile_water`, `tile_stone` blended on-GPU via **`Shaders/fantasy_terrain.gdshader`** (`64×44` RGBA8 splatmap, dual-scale anti-tiling, animated counterflow river currents, wet shoreline foam, and 2.6-tile forest vignette).
  - **4 Multi-Frame Unit Action Keyframes:** `unit_peasant_chop_up`, `unit_peasant_mine_up`, `unit_peasant_carry`, and `unit_footman_windup` paired with crisp worker axe/pickaxe/hammer overlays.
  - **4 New Environment Props:** `prop_bridge_ford`, `prop_camp_banner`, `prop_fallen_log` (3-tile anti-mirror spacing), and `prop_shrub_berry`.
  - **2 Ornate 9-Slice Carved Stone & Gold UI Frames (`ui_panel_stone`, `ui_btn_bevel`) + 17 Glossy Warcraft III-Style 128×128 HUD Icons:** Timber, Ore, Population Helmet, Sun, Moon, Rain/Storm, Guard, Hold, Hunt, Attack, Crown, Build/Repair, Weapons Upgrade, Armor Upgrade, Vampiric Fang, Crown of Valor, and Frostbite Orb.
- **Full Artisanal HUD Overhaul (`Scripts/UI/RtsHud.cs`):**
  - Seamless carved stone-and-gold `StyleBoxTexture` panels (`AxisStretchMode.Stretch` with size-matched `TextureMargin` — zero interior seams) across the Top Bar, ornate Minimap Bezel, Command Drawer, Context Selection Dock, Event Toasts, Banner, Pause, How-To-Play, and End modals.
  - Recessed dark resource stat wells with glossy hand-painted icons (`Timber`, `Ore`, `POP`, dynamic `DAY`/`NIGHT`/`RAIN` weather emblem).
  - Centered icon+label layouts across `PLAY SKIRMISH`, drawer tabs (`BUILD`/`TRAIN`/`TECH`/`DUTIES`), Squad Orders, Commander Directives, Peasant Quick Duties, Blacksmith upgrades, and **4 Hero Relic Sockets** displaying glossy painted Relic icons.
  - Stylized **4 golden corner L-brackets** with drop shadows around selected buildings.
- **Real-Player Judge Pass 7 Verdict:** **`95.1 / 100`** (`63.5 → 79.0 → 87.4 → 91.8 → 93.0 → 95.1`, **`+31.6 pts`!**) at an all-time best **`P99: 19.06 ms`** (`61.2 FPS` avg, `0.8 ms` boot at `2560×1440`).

## Earlier Highlights (`v0.6.0` — *Living World, Weather, Terrain & Animation Overhaul*)

- **62/62 Hand-Painted Game Sprites (`66/66` incl. UI splash):** Added 9 new Nano Banana sprites — oak tree, ancient pine, chopped tree stump, mossy highland boulder crag, wet river rocks & cattails, meadow grass/fern tuft, alpine wildflower bush, glowing ruined rune pillar archways flanking neutral camps, and bespoke Rival Boss **Dreadlord Kael** (`hero_dreadlord.png`).
- **Rich Biome Terrain & Zero-Hitch Incremental Patching:** Preset-aware biome palettes (*Twin Fords*, *Shattered Highland*, *Crown Basin*), shoreline wet sand transitions, shallow-to-deep river gradients, cobblestone dirt paths, Keep foundation aprons, and **incremental `±2` tile pixel patching** that cut **`P99` frame time by 80.7%** (`126.38 ms → 41.04 ms → 24.44 ms`!).
- **Dynamic Weather & Atmosphere System:** Deterministically cycles `CLEAR`, `MIST`, `RAIN`, and `STORM` (displayed live in the top bar) with wind-gust shader coupling (`u_wind_gust`), drifting cloud shadows, animated water currents & ripples, sunlit pollen motes, emerald-gold Night fireflies, drifting mist ribbons, slanted rain streaks, puddle splash rings, and Storm lightning flashes.
- **Upgraded Animations, Building Craft & HUD:** Falling-tree timber collapse leaving persistent stumps, ballistic arrow/bolt parabolic arcs with ground shadows, synchronized footstep dust puffs, crafted construction scaffolding with bold diagonal cross-braces + stacked lumber + warm swaying night lanterns, **full-width fog-free Title Screen diorama**, **top-center Event Toast Lane**, Rival AI Hovel cap fix (clean 10-structure fortress + **Dreadlord Kael**), and **17/17 Core Tests**.
- **Real-Player Judge Pass 5 Verdict:** **`91.8 / 100`** (`63.5 → 79.0 → 87.4 → 91.8`, **`+28.3 pts`**, zero P0/P1 regressions across 10 `2560×1440` screenshots!).

## Earlier Highlights (`v0.5.0` — *Sovereign Polish & Full AI Lord*)

- **Rival Enemy AI Lord (`Dreadlord Kael`):** The enemy faction now expands its own base (Archery Range, Altar of Lords, Blacksmith, Watchtowers, Hovels respecting Ore clearance), dispatches builders to unfinished sites, researches weapon/armor upgrades, ascends & revives its own Warlord Hero (**Dreadlord Kael** with combat auto-cast skills/ultimates), recalls nearby defenders when its Keep is threatened, and scales mixed T1/T2 waves by difficulty (*Squire* / *Lord* / *Forsaken*).
- **Music & SFX Volume Sliders + Persistence:** Smooth `0–100%` `HSlider` controls beside mute toggles in the Pause Menu across Desktop, Android, and WebAudio, saved atomically in `PlayerProfile`.
- **Real-Player Judge Pass 4 Verified (`63.5 → 79.0 → 87.4 / 100`, Zero P0 Regressions):**
  - Natural 2.6-tile deep-forest vignette border + tight camera bounds clamping (zero black void edges on Title or gameplay).
  - Always-visible outer crimson rings beneath every hostile unit (including casting Acolytes & Bosses), Hero 4-slot Relic socket badges (`CROWN`/`FANG`/`FROST`/`—`), and Peasant 4-button Quick-Duty Context Dock (`CHOP TIMBER`, `MINE ORE`, `BUILD/REPAIR`, `AUTO DUTY`).
  - `HOW TO PLAY` reference modal on Title & Pause, `EVOLVE` badges on T2 buttons, unified `T • O` currency spacing (`+190 O`, `90 T • 60 O`), feathered Starfall meteor glows, coalesced resource-deposit popups, `44 px` minimum touch target floor, and `P99` frame hitch reduced **67.5%** (`126.38 ms → 41.04 ms`).
- **16 Pure C# Core Tests** (new Test #16 verifies Rival Enemy AI Lord base building, Altar, Dreadlord Kael ascension & Keep defense recall).

## Earlier Highlights (`v0.4.0` — *Action Mastery & Real-Player Judgment Loop*)

- **53/53 Hand-Painted Nano Banana Sprites (Complete Action Roster):** Added 8 more dedicated action sprites (`unit_peasant_mine`, `unit_peasant_build`, `unit_lieutenant_attack`, `unit_commander_attack`, `unit_warden_attack`, `unit_templar_attack`, `unit_spellbow_attack`, `unit_champion_attack`) so every unit, officer, and hero has bespoke idle, back-3/4, and action/attack/gather/build/cast poses.
- **3-Phase Action Choreography & Visceral Combat Juice:** Coiled anticipation crouch → explosive strike lunge → elastic follow-through, micro hit-stop on heavy Hero/Templar/Champion strikes, directional hit-flinch recoil (`LastHitFromDir`), targeted pine-tree chop shaking & ore vein glint shakes, 3-layer melee crescent slash smears, Templar golden cross flashes, Champion shockwaves, tapered falling **Starfall** meteors, **Blade Hurricanes**, **Arrow Fans**, and tethered emerald **Acolyte Heal Beams**.
- **Autonomous Real-Player Judgment System ([`run_judge.bat`](run_judge.bat) & [`JUDGE_REPORT.md`](JUDGE_REPORT.md)):** Built `Scripts/Judge/RtsAiJudge.cs` capturing 8 live rendered screenshots + full telemetry and ran an iterative **multi-pass critique loop** with an independent `rts-player-judge` subagent — jumping overall player verdict from **63.5 → 79.0/100 (+15.5 pts)** in Pass 2 plus Pass 3 performance & touch-target polish:
  - Fixed `BUILD` menu sprite-card clipping (`HudBuildIconsValid: true`), added unit costs + `Queue: 0/5` on `TRAIN`, `Timber`/`Ore` labels, labeled `XP` bar, `>=44px` touch buttons, and `CLV 9s`/`AVA 28s`/`STA 26s` cooldown chips.
  - Replaced checkerboard grass with continuous multi-octave bilinear painterly terrain, added a live panning camp diorama Title Screen with `MAP`/`DIFFICULTY` labels, open timber scaffolding construction sites, 1-tile Ore clearance buffer, green/gold/red faction rings, anti-overlap floating text stacker, and deeper moonlit Night lighting with warm amber torch/forge/altar glow pools.

## Earlier Highlights (`v0.3.0` — *Living Armies & Symphony of Iron*)

- **Warcraft II/III-Grade Orchestral Soundtrack & 32 Mastered SFX:** Built offline via [`Tools/AudioForge`](Tools/AudioForge) using **MeltySynth** + **GeneralUser GS v1.471.sf2** orchestral SoundFont2 + **FFmpeg** mastering (`loudnorm`, concert-hall warmth, Vorbis encoding).
  - **4 Seamless Orchestral Themes (`Assets/Audio/Music/*.ogg`, 3.69 MB total):** *Crown of the Forsaken* (Title), *Hearth and Timber* (Peacetime Day), *Shadows Over the Fords* (Night), and *March of the Iron Lords* (Battle) with dual-deck **2.0s crossfade** on Desktop, Android, and WebAssembly.
  - **32 Mastered Orchestral + Physical-Modeling Foley SFX (`Assets/Audio/Sfx/*.wav`, 1.05 MB total):** sword clangs, bow twangs, arcane/frost casts, tower bolts, chops, ore strikes, hammers, warhorns, commander directives, promotions, Hero ascensions/ultimates, Relic pickups, victory/defeat fanfares, and UI feedback with throttling & pitch variation.
- **45 Hand-Painted Nano Banana Sprites & All-Direction / All-Action Animations:**
  - Added **13 back-3/4 sprites** (walking North/away) and **7 dynamic action/attack/cast pose sprites** on top of the 25 base sprites.
  - Upgraded `fantasy_sprite.gdshader` (GLES3 & WebGL2 safe) with 8-octant 3D perspective yaw banking (`u_bank`), articulated leg-stride walk cycles (`u_walk_phase`), upper-body attack/chop/cast twists (`u_action_swing`), glowing construction scanlines, and ember/ash death dissolves (`u_dissolve`).
  - Full action choreography: 2-phase windup→strike lunges, directional slash arcs, bow glints, cast rune sigils, corpse knockback/fall/dissolve deaths, retreat leans, and directional dust/splinters.
- **Living Building Animations & Illustrated Menus:**
  - Every building animates uniquely (Keep pennants/torches/smoke/training halo, Hovel chimney smoke & warm windows, Lumber Mill spinning saw & sawdust, Barracks war-sparks, Archery Range practice arrows, Arcane Sanctum counter-rotating rune rings, Watchtower brazier/recoil/night sweep, Blacksmith bellows/sparks, Altar sacred flame/ascension light pillars), plus damaged smoke/flames, construction scaffolding, and rubble collapse.
  - **Illustrated 4×2 Build Menu** with animated sprite cards, live affordability tinting, and glowing hand-painted sprite placement ghosts (+ Watchtower range preview).
  - Unit portraits on **TRAIN** buttons, **Hero Strip**, and an animated `58×58` portrait frame in the **Context Selection Dock**.
- **RTS Juice:** Granular `SimEventKind`s, tap-to-command ground pings, camera micro-shake on Ultimates/destruction, floating combat damage numbers, and pulsing red minimap battle pings.

## Earlier Features (`v0.2.0`)

- **25 Hand-Painted Nano Banana Sprites:** Full Warcraft III-inspired raster sprite cast mounted via `YSortEnabled` `Sprite2D` + `fantasy_sprite.gdshader` (13 units/officers/heroes, 9 buildings, 3 environment/relic props) with feathered shadows, volumetric glows, and crisp alpha cutouts.
- **Tier 2 Cross-Training (Battle Realms):** Cross-train evolved soldiers across secondary buildings to unlock **Warden**, **Templar**, **Spellbow**, and **Siege Champion**.
- **Commander Hierarchy:** Promote a Lieutenant into an army **Commander** commanding multiple squads with 4 strategic directives: *Defend Realm*, *Creep & Level*, *Expand & Fortify*, and *Grand Assault*.
- **Warcraft III Heroes & Relics:** Build the **Altar of Lords** to organically ascend any unit into a Hero (cap 3 per player; Warlord, Archmage, or Shadowstalker lineages). Level 1–10 with XP, active skills + Level 6 Ultimates (smart auto-cast + manual clutch **Hero Strip**), Altar revival keeping level & relics, and **6 equippable Relics** dropped by **4 neutral creep camps**.
- **Blacksmith Upgrades & Day/Night Cycle:** Forged Weapons/Armor upgrades Lv.1–3 plus a dynamic `150s` Day/Night lighting cycle (`CanvasModulate` scoped to world space).
- **3 Maps × 3 Difficulties & Persistent Profile:** Choose *Twin Fords*, *Shattered Highland*, or *Crown Basin* at *Squire*, *Lord*, or *Forsaken* difficulty. Atomic `PlayerProfile` saves settings, wins, matches, and highest Hero level (`.tmp` + `.bak` on Desktop/Android; `localStorage` on Web).
- **Adaptive Medieval Music:** Procedural D Dorian harp/cello Title theme and dynamic Battlefield war-drum/brass/string score with Web Audio bridge and independent `MUSIC` / `SFX` toggles in Pause Menu.

## Foundation Features (`v0.1.0`)

- **Wonky Wolf Games Opening Splash:** Exact animated howling wolf & bouncing carrot-nose snowman intro with iconic procedural audio, Title logo branding, **`REPLAY INTRO`**, **`EXIT GAME`**, and in-match **Pause Menu** (`MENU` / `Esc` / Android Back).
- **Touch-First Landscape Camera & Minimap:** 1-finger pan with gentle inertia, 2-finger pinch-zoom, tap-to-jump interactive minimap, Quick-Snap pills (`CAMP`, `CMD`, `LT 1`, `LT 2`, `ALERT`), and Command Time (`||`, `0.35×`, `1×`, `1.5×`).
- **Queued Peasant Training + Auto-Train Toggle:** Train Peasants in a Keep queue (up to 5, 50 Ore, respects Pop Cap) or toggle `AUTO` on the Keep for hands-free growth.
- **Autonomous Worker Duties:** Balance Peasants across **Timber**, **Ore**, and **Build/Repair** pools. Workers chop dynamic forest lanes (`Forest → Dirt`), mine Ore, build blueprints, repair structures, and flee raids briefly.
- **Battle Realms Unit Evolution:** Dispatch Peasants into Barracks, Archery Range, or Arcane Sanctum to transform into **Footmen**, **Archers**, or **Acolytes**.
- **Organic Lieutenant Squads:** Promote any warrior to a **Lieutenant** (`40 Ore`, aura buff, max 6 members) with `GuardCamp`, `HoldZone`, `HuntArea`, and `AttackTarget` orders, formation screening, Acolyte healing, Archer kiting, and tactical retreat.

---

## Quick Start & Multi-Platform Builds

- **Play on Windows (Dev):** Run [`run.bat`](run.bat) (or `run.bat editor` to open in Godot 4.7.2).
- **Run Pure C# Core Tests (31 tests incl. pop/farm tracking, Arcane/Vigor/Masonry upgrades, FIFO dojo, veteran-only Hero gate & 180s soak):**
  ```powershell
  & "$env:LOCALAPPDATA\dotnet-sdk-build\dotnet.exe" run --project Tests/ForsakenLords.Tests.csproj
  ```
- **Build Standalone Windows Release ZIP:** Run [`build_windows_release.bat`](build_windows_release.bat) → `dist\ForsakenLords_v0.11.0_Win64.zip`.
- **Build Android Release APK (ARM64):** Run [`build_android_apk.bat`](build_android_apk.bat) → `dist\ForsakenLords_v0.11.0.apk`.
- **Build WebAssembly HTML5 ZIP:** Run [`build_web_release.bat`](build_web_release.bat) → `dist\ForsakenLords_v0.11.0_Web_HTML5.zip`.
- **Run Autonomous Real-Player Judge:** Run [`run_judge.bat`](run_judge.bat) → `JUDGE_REPORT.md` & `judge_output\shots\`.
- **Build All Platforms (+ Google Drive Upload):** Run [`build_all_releases.bat`](build_all_releases.bat) (pass `--release` to sync all artifacts to `Games/ForsakenLords` on Google Drive).
- **Push to GitHub:** Run [`push_to_github.bat`](push_to_github.bat) → `https://github.com/gaonmaor/ForsakenLords`.
- **See Full Roadmap:** [`DESIGN_PLAN.md`](DESIGN_PLAN.md)
