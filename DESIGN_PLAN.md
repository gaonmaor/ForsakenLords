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

### Milestone 1 — Touch Foundation, Economy & First Squads (`v0.1.0`)
- Project scaffold, studio splash, procedural audio, smooth GPU Fog of War.
- `64×44` deterministic skirmish map with choppable forests, Ore veins, central river with 2 fords, neutral camps, and enemy raider base.
- Keep queued Peasant training + `AUTO` toggle; autonomous Timber/Ore/Build&Repair duty pools.
- Tier 1 Battle Realms evolution: Footman (Barracks), Archer (Archery Range), Acolyte (Arcane Sanctum).
- Organic Lieutenant promotion, squad recruitment, `GuardCamp` / `HoldZone` / `HuntArea` / `AttackTarget` orders, formation screening, Acolyte healing, Archer kiting, tactical retreat.
- Pure C# headless unit tests & 120s skirmish soak test.

### Milestone 2 — Commander Hierarchy & Tier 2 Cross-Training
- **Commander** rank directing 2–4 Lieutenants (*Defend Territory / Expand & Secure / Creep & Level / Assault Objective*).
- Tier 2 cross-training evolutions (Footman + Archery → Warden, Footman + Sanctum → Templar, Archer + Sanctum → Spellbow, Footman + Foundry → Siege Champion).
- Blacksmith/Foundry upgrades, radial order wheel on tap, and squad reinforcement templates.

### Milestone 3 — Warcraft III Heroes, Leveling & Relics
- **Altar of Lords**: ascend any unit into a Hero (max 3 per player), keeping lineage archetype and history.
- Levels 1–10 with 3 upgradable skills + Level 6 Ultimate (smart auto-cast + manual clutch Hero strip).
- Neutral creep camps dropping Ore, XP, and equippable Relics; Reliquary building; Day/Night cycle.

### Milestone 4 — Full Skirmish AI, Art/Audio Polish & Multi-Platform Releases
- Full AI Lord opponent obeying the same economy/command/hero rules.
- Hand-painted sprites & living GPU shaders, adaptive music, atomic mid-match auto-save/resume.
- Android APK/AAB, Windows ZIP, and Web HTML5 release scripts.

### Milestone 5+ — Asymmetric Factions & Campaign
- Additional playable factions with unique evolution trees, conquest campaign maps, and automated balance judge.
