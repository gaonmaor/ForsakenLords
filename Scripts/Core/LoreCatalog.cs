using System;

namespace ForsakenLords.Core
{
    public sealed class LoreChapter
    {
        public int Number { get; init; }
        public string EraTag { get; init; } = "";
        public string Title { get; init; } = "";
        public string Body { get; init; } = "";
        public string VoiceId { get; init; } = "lore_chronicle_intro";
    }

    public sealed class FactionLoreEntry
    {
        public RaceId Race { get; init; }
        public string Name { get; init; } = "";
        public string Subtitle { get; init; } = "";
        public string AlignmentTag { get; init; } = "";
        public string Summary { get; init; } = "";
        public string KeyFigures { get; init; } = "";
        public string VoiceId { get; init; } = "";
    }

    public sealed class CodexUnitEntry
    {
        public string Title { get; init; } = "";
        public string RoleTag { get; init; } = "";
        public string Lore { get; init; } = "";
        public string Tip { get; init; } = "";
        public UnitType? UnitIcon { get; init; }
        public BuildingType? BuildingIcon { get; init; }
        public RaceId? Race { get; init; }
    }

    public sealed class RelicLoreEntry
    {
        public RelicKind Kind { get; init; }
        public string Name { get; init; } = "";
        public string OriginLore { get; init; } = "";
        public string EffectSummary { get; init; } = "";
    }

    public readonly struct UnitTacticalInfo
    {
        public readonly string RoleTag;
        public readonly string StrongVs;
        public readonly string WeakVs;
        public readonly string AbilityNote;

        public UnitTacticalInfo(string roleTag, string strongVs, string weakVs, string abilityNote)
        {
            RoleTag = roleTag;
            StrongVs = strongVs;
            WeakVs = weakVs;
            AbilityNote = abilityNote;
        }
    }

    public sealed class ManualGuideCard
    {
        public string Title { get; init; } = "";
        public string Badge { get; init; } = "";
        public string Summary { get; init; } = "";
        public string Controls { get; init; } = "";
        public UnitType? UnitIcon { get; init; }
        public BuildingType? BuildingIcon { get; init; }
    }

    /// <summary>
    /// Pure-C# Story, World Chronicle, Faction History, Bestiary &amp; Relic Codex
    /// for Forsaken Lords: Chronicles of the Shattered Crown.
    /// Zero Godot / LINQ dependencies — AOT- and CoreTest-safe.
    /// </summary>
    public static class LoreCatalog
    {
        public const string WorldName = "Valenreach";
        public const string ChronicleSubtitle = "CHRONICLES OF THE SHATTERED CROWN";

        public static readonly LoreChapter[] Chapters =
        {
            new()
            {
                Number = 1,
                EraTag = "AGE OF IRON • YEAR 312",
                Title = "I. The Shattered Crown",
                Body =
                    "For three centuries, High King Varion bound the Five Houses of Valenreach beneath a single golden circlet—the Iron Crown—forged from fallen star-metal and anchored by six Prime Sunforged Relics (with ten lesser Tomes, Artifacts, and Scrolls orbiting their leylines). Peace held until the crimson night Varion vanished atop the Obsidian Caldera, leaving only a broken diadem cooling in volcanic ash.\n\n" +
                    "Without an heir, brother turned against brother. The noblest commanders marched under the banner of the Iron Crown, while renegade Dreadlord Kael rallied borderland warlords to claim the vacant throne. Every valley became a fortress; every crossing burned.",
                VoiceId = "lore_iron_crown_prologue"
            },
            new()
            {
                Number = 2,
                EraTag = "THE VIOLET STARFALL • YEAR 314",
                Title = "II. The Violet Starfall",
                Body =
                    "In the second winter of the civil war, the heavens tore open above Crown Basin. What the Archmages mistook for a comet struck with a silent psychic shockwave that extinguished every torch for ten leagues. From the crater grew a living spire of obsidian chitin, pulsing with emerald veins and spreading a carpet of violet Bio-Creep across dead grass.\n\n" +
                    "An ancient cosmic intelligence—the Xeno Apex Will—had detected the resonant hum of the Sunforged Relics across the void. Within days, Synapse Lords hatched beneath the basin, bending steel and flesh alike toward one decree: assimilate everything.",
                VoiceId = "lore_xeno_hive_prologue"
            },
            new()
            {
                Number = 3,
                EraTag = "THE SIX ANCHORS • MYTHIC ERA",
                Title = "III. The Sunforged Relics",
                Body =
                    "Long before the Five Houses raised stone keeps, the ancient Starwardens forged six Prime Relics from pure astral alloy—alongside ten lost Tomes, Artifacts, and Scrolls scattered across the frontiers. Each Relic bends the leylines of Valenreach: draining life from foes, quickening warbands, hardening armor, invoking winter, inspiring valor, or renewing wounded flesh.\n\n" +
                    "To Iron Crown Heroes, the Relics are sacred birthrights—proof of sovereignty over the Shattered Crown. To the Xeno Hive, they are harmonic beacons that amplify the Apex Will across whole continents. Whoever holds them shapes the fate of the realm.",
                VoiceId = "lore_chronicle_intro"
            },
            new()
            {
                Number = 4,
                EraTag = "THE RECKONING • PRESENT DAY",
                Title = "IV. War of Two Worlds",
                Body =
                    "Outnumbered and fractured, the Iron Crown turned to the forgotten discipline of the Royal War Dojos. Peasants no longer march as disposable levies—each soul may train in Steel, Archery, and the Arcane, mastering two arts to become a Combo Officer or all three to ascend as a Tri-Master Grand Archon.\n\n" +
                    "Now warsteed cavalry, Ironbolt Ballistas, Skyclaw Griffins, and fire-breathing Emberwyrm Dragons soar above the river valleys against burrowed Spore Lurkers, detonating Bile Bombers, Brood Queens, and towering Hive Leviathans. In the Obsidian Caldera, steel meets chitin in the final reckoning.",
                VoiceId = "lore_caldera_finale"
            }
        };

        public static readonly FactionLoreEntry[] Factions =
        {
            new()
            {
                Race = RaceId.IronCrown,
                Name = "The Iron Crown",
                Subtitle = "Disciplined Steel, Hybrid Dojo Mastery & Dragonfire",
                AlignmentTag = "FEUDAL REALM • ADAPTIVE MASTERY",
                Summary =
                    "Inheritors of the Shattered Crown, the Iron Crown wins through individual mastery, sturdy stone fortifications, and combined-arms synergy. Every Peasant can be trained across the Barracks, Archery Range, Arcane Sanctum, Warhorse Stables, and Blacksmith—combining arts into hybrid Lieutenants, mounted cavalry, and up to three leveling Heroes crowned with Sunforged Relics.",
                KeyFigures = "Cmdr. Aldric (Twin Fords)  •  Archmage Lyra (Sanctum Keeper)  •  Marshal Bram (Siege Master)  •  Dreadlord Kael (Rival Usurper)",
                VoiceId = "lore_iron_crown_prologue"
            },
            new()
            {
                Race = RaceId.XenoHive,
                Name = "The Xeno Hive",
                Subtitle = "Living Bio-Structures, Creep Dominion & Swarm Evolution",
                AlignmentTag = "COSMIC SWARM • ASYMMETRIC BIO-TECH",
                Summary =
                    "A ravenous extraterrestrial brood descended from the Violet Starfall. Rather than raising timber halls, Xeno Drones morph directly into living, bleeding, self-healing bio-structures that carpet the earth in Bio-Creep. Friendly units sprint and regenerate atop the creep, Overhive Larva halve hatch times, Spore Lurkers ambush from underground, and Abyssal Dens unleash colossal Leviathans.",
                KeyFigures = "The Apex Will (Psionic Mind)  •  Elder Synapse Lord (Brood Tactician)  •  Apex Behemoth (Relic Hunter)  •  Brood Queen (Matriarch)",
                VoiceId = "lore_xeno_hive_prologue"
            }
        };

        public static readonly CodexUnitEntry[] Bestiary =
        {
            new()
            {
                Title = "Peasant & Dojo Evolution",
                RoleTag = "IRON CROWN • BASE UNIT",
                Lore = "Sworn to the realm's soil and steel, every Peasant carries the spark of greatness. Send one into the Barracks, Archery Range, or Arcane Sanctum—in any order—to forge specialized warriors without losing prior training.",
                Tip = "Strict FIFO dojo queues evolve one Peasant at a time, letting you tailor every hybrid squad.",
                UnitIcon = UnitType.Peasant,
                Race = RaceId.IronCrown
            },
            new()
            {
                Title = "Tri-Master Grand Archon",
                RoleTag = "IRON CROWN • ALL THREE ARTS",
                Lore = "Legends say only one soldier in a hundred masters sword, bow, and spellcraft alike. Crowned by a spinning three-color Discipline Halo, the Grand Archon cleaves frontlines before loosing Frost-Arcane volleys at range.",
                Tip = "Train a unit across Barracks, Archery Range, and Arcane Sanctum to unlock Archon Slam & Astral Storm.",
                UnitIcon = UnitType.Champion,
                Race = RaceId.IronCrown
            },
            new()
            {
                Title = "Sunlance & Stormrider Cavalry",
                RoleTag = "IRON CROWN • MOUNTED CHARGE",
                Lore = "Bred in the Warhorse Stables, Valenreach warsteeds grant unmatched speed across the twin rivers. Shieldguards become Sunlance Knights, archers ride as Windstriders, and clerics charge as healing Dawnstriders.",
                Tip = "Promote a mounted veteran into a Stormrider Captain for the Thunder Charge aura (+16% speed & +15% damage).",
                UnitIcon = UnitType.KnightRider,
                Race = RaceId.IronCrown
            },
            new()
            {
                Title = "Emberwyrm & Skyclaw Griffin",
                RoleTag = "IRON CROWN • AERIAL ARMADA",
                Lore = "Tamed atop Wyrmspire crags and highland nests, dragons and griffins dominate the skyways above rivers and ridges. Pure ground melee cannot strike them—only ranged volleys, towers, magic, and rival flyers reach their wings.",
                Tip = "Emberwyrm DragonFire splashes infantry and melts structures (1.65×); Griffins chain lightning between clumps.",
                UnitIcon = UnitType.Dragon,
                Race = RaceId.IronCrown
            },
            new()
            {
                Title = "Ironbolt Ballista & Trebuchet",
                RoleTag = "IRON CROWN • SIEGE ENGINES",
                Lore = "Forged by Marshal Bram's engineers, rolling ballistas launch armor-shattering bolts from beyond Watchtower range, while Siege Foundry Trebuchets hurl high-arcing boulders across fortifications.",
                Tip = "Escort siege engines with melee guards—they auto-prioritize enemy Keeps, Overhives, and Towers.",
                UnitIcon = UnitType.Ballista,
                Race = RaceId.IronCrown
            },
            new()
            {
                Title = "Arcane Frost & Cannon Bastions",
                RoleTag = "IRON CROWN • FORTIFIED TOWERS",
                Lore = "Watchtowers may be consecrated by the Sanctum into levitating Arcane Frost Spires that chill advancing armies, or reinforced at the Forge into brass Iron Cannon Bastions that thunder against siege beasts.",
                Tip = "Upgrade key choke-point Watchtowers early to blunt both swarm rushes and heavy assaults.",
                BuildingIcon = BuildingType.Watchtower,
                Race = RaceId.IronCrown
            },
            new()
            {
                Title = "Xeno Drone & Living Overhive",
                RoleTag = "XENO HIVE • ORGANIC BASE",
                Lore = "Every Xeno stronghold begins as a single Drone sacrificing its carapace to bud into a living, self-healing structure. As the Overhive evolves to Lair (T2) and Apex Overhive (T3), its psychic dominion expands across the map.",
                Tip = "Keep Drones hatching with Larva charges (2× speed) and spread Bio-Creep forward to buff your army.",
                UnitIcon = UnitType.Drone,
                Race = RaceId.XenoHive
            },
            new()
            {
                Title = "Bile Bomber & Spore Lurker",
                RoleTag = "XENO HIVE • SIEGE & AMBUSH",
                Lore = "Swollen Bile Bombers barrel straight into masonry to rupture in corrosive acid blasts (3× structure damage). Meanwhile, Tier 2 Spore Lurkers burrow beneath the soil to snipe unaware columns with hidden splash spines.",
                Tip = "Press [B] on a Spore Lurker to Burrow for stealth, regeneration, extra range, and bonus damage.",
                UnitIcon = UnitType.SporeLurker,
                Race = RaceId.XenoHive
            },
            new()
            {
                Title = "Brood Queen & Hive Leviathan",
                RoleTag = "XENO HIVE • APEX TERROR",
                Lore = "Emerging from the Abyssal Den, the matriarchal Brood Queen mends wounded swarm-kin and fuels bio-storms, while the colossal Hive Leviathan carves through ranks with twin bone-scythe tusks forged for siege slaughter.",
                Tip = "Pair a Brood Queen behind Leviathans and Ravagers to out-sustain prolonged fortress battles.",
                UnitIcon = UnitType.HiveLeviathan,
                Race = RaceId.XenoHive
            },
            new()
            {
                Title = "Venom Spine & Bio-Plasma Spire",
                RoleTag = "XENO HIVE • DEFENSE SPIRES",
                Lore = "Living defensive tendrils guard the perimeter of every Hive. Spine Crawlers evolve into dripping Venom Spine Crowns against ground armor, while anti-air Spore Cannons mature into glowing Bio-Plasma Spires.",
                Tip = "Place Spore Cannons beside your Overhive to shred Emberwyrm Dragons and Skyclaw Griffins.",
                BuildingIcon = BuildingType.SporeCannon,
                Race = RaceId.XenoHive
            },
            new()
            {
                Title = "Sacred Shrines & Merchant Camps",
                RoleTag = "VALENREACH • NEUTRAL LANDMARKS",
                Lore = "Ancient Healing Fountains still pulse with gentle silver waters across contested crossroads, while daring Wayfarer Merchants hawk vials, portal scrolls, and venomous orbs to whichever lord commands the ground.",
                Tip = "Send wounded Heroes to a Healing Fountain (+9 HP/s) and buy Healing Salves, Town Portals, or Venom Orbs.",
                BuildingIcon = BuildingType.AltarOfLords
            },
            new()
            {
                Title = "Battle Veterancy & Hero Ascension",
                RoleTag = "ALL FACTIONS • LEGENDS OF WAR",
                Lore = "Soldiers who survive bloodshed earn gleaming veteran stars (*/**/*** at 2/5/10 kills). Fully trained veterans may ascend at the Altar or Overhive into one of three Heroes—gaining Levels 1–10, Talents, and Ultimates.",
                Tip = "Pick Lv.3 & Lv.6 Hero Talents on the command dock, and revive fallen Heroes without losing Relics!",
                UnitIcon = UnitType.Templar
            }
        };

        public static readonly RelicLoreEntry[] Relics =
        {
            new()
            {
                Kind = RelicKind.VampiricFang,
                Name = "Vampiric Fang",
                OriginLore = "Carved from the apex predator slain beneath the Sunken Crypts, this crimson tusk drinks the warmth of every blow.",
                EffectSummary = "Restores 25% of damage dealt as HP on every strike."
            },
            new()
            {
                Kind = RelicKind.BannerOfHaste,
                Name = "Banner of Haste",
                OriginLore = "A gale-blessed silk pennant carried by the swift couriers of Twin Fords before the civil war tore the roads apart.",
                EffectSummary = "+18% Movement Speed & quicker attack cadence."
            },
            new()
            {
                Kind = RelicKind.AegisShard,
                Name = "Aegis Shard",
                OriginLore = "Splintered from the first shield raised by High King Varion, humming with unyielding pale-gold barrier runes.",
                EffectSummary = "+45 Max HP & +2.5 Armor."
            },
            new()
            {
                Kind = RelicKind.FrostbiteOrb,
                Name = "Frostbite Orb",
                OriginLore = "A trapped fragment of the glacial peak above Shattered Highland that chills iron and chitin alike.",
                EffectSummary = "Attacks chill & slow foes on impact."
            },
            new()
            {
                Kind = RelicKind.CrownOfValor,
                Name = "Crown of Valor",
                OriginLore = "A lesser circlet forged alongside the Iron Crown itself—burning brightest when its bearer refuses to yield.",
                EffectSummary = "+6 Attack Damage & +25% Hero XP gain."
            },
            new()
            {
                Kind = RelicKind.ChaliceOfRenewal,
                Name = "Chalice of Renewal",
                OriginLore = "Filled once at the dawn spring of Crown Basin, its golden mist closes deep wounds between skirmishes.",
                EffectSummary = "Continuous +6 HP/s regeneration."
            },
            new()
            {
                Kind = RelicKind.TomeOfStrength,
                Name = "Tome of Strength",
                OriginLore = "A battered field manual bound in blackened wyrmhide, annotating crushing strikes perfected by Valenreach's first marshals.",
                EffectSummary = "Instant: +6 Attack Damage & +35 Max HP for the collector."
            },
            new()
            {
                Kind = RelicKind.TomeOfWisdom,
                Name = "Tome of Wisdom",
                OriginLore = "Astral star-charts etched onto thin silver plates by the mages of the Fallen Citadel before the sky split open.",
                EffectSummary = "Instant: +120 XP & permanent -15% Skill/Ult cooldowns."
            },
            new()
            {
                Kind = RelicKind.TomeOfFortitude,
                Name = "Tome of Fortitude",
                OriginLore = "An oath-ledger chronicling soldiers who held Twin Fords for seven sleepless nights against overwhelming odds.",
                EffectSummary = "Instant: +2 Armor & +65 permanent Max HP (heals +65 HP)."
            },
            new()
            {
                Kind = RelicKind.BootsOfSwiftness,
                Name = "Boots of Swiftness",
                OriginLore = "Feather-light greaves woven with highland gale-silk by the messengers of the Shattered Pass.",
                EffectSummary = "+28% Movement Speed & agile flanking."
            },
            new()
            {
                Kind = RelicKind.CloakOfShadows,
                Name = "Cloak of Shadows",
                OriginLore = "Stitched from twilight canopy mist and spider-silk; worn by scouts who watched Xeno pods descend unseen.",
                EffectSummary = "-20% incoming damage & +3 Vision tiles."
            },
            new()
            {
                Kind = RelicKind.RunebladeOfDawn,
                Name = "Runeblade of Dawn",
                OriginLore = "A twin-edged greatsword quenched in sunlit springwater whose runes flare bright when surrounded by foes.",
                EffectSummary = "+12 Damage & cleaving splash strikes."
            },
            new()
            {
                Kind = RelicKind.VoidSymbioteCore,
                Name = "Void Symbiote Core",
                OriginLore = "A harvested Bio-Core pulsing with corrosive violet ichor; bonds cautiously to its bearer to mend flesh and corrode and slow enemies.",
                EffectSummary = "+5 HP/s Regen & attacks slow foes."
            },
            new()
            {
                Kind = RelicKind.CrystalOfMana,
                Name = "Crystal of Mana",
                OriginLore = "A resonant shard pried from a shattered Starwarden Obelisk, humming with relentless arcane rhythm.",
                EffectSummary = "Hero ability cooldowns recharge 1.33x faster."
            },
            new()
            {
                Kind = RelicKind.HornOfTheAncients,
                Name = "Horn of the Ancients",
                OriginLore = "A gilded warhorn sounded at the founding of the Iron Crown; its call steels every heart within earshot.",
                EffectSummary = "Aura: +14% Attack Damage & +10% Move Speed to nearby allies (210px)."
            },
            new()
            {
                Kind = RelicKind.ScrollOfProtection,
                Name = "Scroll of Protection",
                OriginLore = "A wax-sealed decree inscribed with layered ward-sigils meant to turn the tide of a desperate ambush.",
                EffectSummary = "Stores consumable (or AoE +120 Shield for 14s when bag full)."
            }
        };

        public static string GetDoctrineLore(CommanderDoctrine doc) => doc switch
        {
            CommanderDoctrine.IronVanguard => "Shield-walls forged in Twin Fords: tougher infantry HP & armor at the front.",
            CommanderDoctrine.SkyAndSiege => "Marshal Bram's grand battery: boosted siege building damage & aerial might.",
            CommanderDoctrine.SwarmSurge => "Apex Will frenzy protocol: cheaper, swifter brood hatch speed & swarm rush.",
            CommanderDoctrine.ApexBrood => "Deep-carapace evolution: stronger Xeno Hive beasts, bosses & tougher chitin.",
            _ => "Balanced command doctrine — adaptable economy, army & hero leadership."
        };

        public static readonly ManualGuideCard[] HowToPlayCards =
        {
            new()
            {
                Title = "Touch & Mouse Controls",
                Badge = "GESTURES & SHORTCUTS",
                Summary = "Use bottom-left CMD to open/hide Unit Commands (auto-selects your army if nothing is selected) and HUD to open/hide Build, Train, Elite, Tech & Duty — tap either active button again to hide it for a full battlefield view. Hold & drag a finger on touch, or left-click & drag on mouse (Shift+Drag to add), to box-select units! Double-tap to interact, long-press any unit/tower/Keep (or right-hold on mouse) for its Quick Menu, or long-press ground for the radial wheel. Drag inside any menu or codex to touch-scroll.",
                Controls = "WASD Pan • Move [M] • A-Move [V] • Patrol [L] • Shift+R-Click Queue • Form [O] • Shift+1-4 Add Group • Tab Subgroup • Army [F6] • Idle [.] • Ping [K] • Bell/Repair [Alt+B/R] • Creep [Alt+C]",
                UnitIcon = UnitType.Footman
            },
            new()
            {
                Title = "Unit Commands & Magics",
                Badge = "DEFEND • PATROL • ATTACK • SPELLS",
                Summary = "Select any unit or squad to open its Action Dock: Move, A-Move (Attack), Defend (Hold position), Patrol, and Stop. Casters, Officers, Dragons & Heroes show active Magic, Heal toggle, Bombard, Burrow & Creep Node tiles — plus live cooldowns inside the long-press Quick Menu!",
                Controls = "Long-press unit/tower/Keep for Quick Menu (incl. STORM / Banner / Frost / Cannon / Peasant / Bell) • Heroes: [Q] Skill, [E] Ult, [C/N] Items",
                UnitIcon = UnitType.Acolyte
            },
            new()
            {
                Title = "Economy & Living Structures",
                Badge = "TIMBER • ORE • POP",
                Summary = "Iron Crown Peasants gather Timber and Ore and construct stone halls; Hovels raise population cap. Xeno Drones sacrifice their carapace to morph into living self-healing buildings atop Bio-Creep.",
                Controls = "Keep/Overhive Rally sets spawn path • Toggle AUTO to keep workers saturated • Upgrades live on structures",
                BuildingIcon = BuildingType.Keep
            },
            new()
            {
                Title = "Dojo Cross-Training & Evolution",
                Badge = "TIER 1 -> TIER 2 -> ARCHON",
                Summary = "Every Peasant is a blank slate. Send one to Barracks (Combat), Archery (Ranged), or Sanctum (Arcane). Combining 2 arts creates hybrid elites; mastering all 3 forges a Tri-Master Grand Archon.",
                Controls = "Barracks+Archery -> Bladewarden • Barracks+Sanctum -> Dawnblade • Archery+Sanctum -> Starweaver • Stables -> Cavalry",
                BuildingIcon = BuildingType.Barracks
            },
            new()
            {
                Title = "Squads & Command Hierarchy",
                Badge = "OFFICERS • COMMANDERS",
                Summary = "Double-tap any soldier to select all visible same-type troops, then tap New Co., ->Co.#, or Split! Use Gather on any officer or the ground radial wheel to pull nearby free combat units (never workers) under the nearest banner. Use Split 1/2 to divide a company in two. Dojos only auto-recruit idle or surplus Peasants beyond your DUTY quotas.",
                Controls = "1–4 / G1–G4 quick-select Groups (Shift+1–4 add) • ZONE shows squad radii • Double-tap -> New Co. / ->Co.# / Split • Long-press ground -> GATHER",
                UnitIcon = UnitType.Champion
            },
            new()
            {
                Title = "Heroes, Talents & Relics",
                Badge = "LEVEL 1–10 • MAX 3 HEROES",
                Summary = "Ascend up to 3 T2+ veterans into Heroes at the Altar or Overhive (100 Ore). Combat units display a dimmed 'Need Altar' / 'Need Lair' / 'Need T2+' hint tile until ready. Earn XP, pick Lv.3 & Lv.6 Talents, cast Skills & Ultimates, and equip up to 4 Relics each. Fallen Heroes revive keeping gear.",
                Controls = "F1–F3 Select Heroes • [Q] Hero Skill • [E] Ultimate • [C/N] Use Consumables • Hero Strip on left edge",
                UnitIcon = UnitType.Templar
            },
            new()
            {
                Title = "Bosses, Shrines & Hazards",
                Badge = "11 LIVING MAPS (UP TO 128×88)",
                Summary = "Six neutral camps hold fierce Boss Monsters guarding world Relics, Tomes, and Scrolls. Claim Healing Fountains (+9 HP/s), Wayfarer Merchants, and Shrines of Fury while fighting across Bridges, Causeways, Cliffs, and Lava.",
                Controls = "H snaps to Keep • F1–F3 select Heroes • Space jumps to alert / skips cutscenes • Spore Lurker [B] burrows",
                UnitIcon = UnitType.ForestGolem
            },
            new()
            {
                Title = "Base Defense & Bio-Creep Nodes",
                Badge = "MILITIA • REPAIR • CREEP",
                Summary = "Iron Crown Keeps can ring the Militia Bell (Call to Arms) to arm nearby Peasants for 35s, dispatch Repair-All crews, or enable Auto-Repair (<75% HP). Xeno Brood Queens plant Bio-Creep Nodes to extend creep & fog vision.",
                Controls = "Select Keep for Militia Bell / Repair-All / AutoRep • Select Brood Queen for Creep Node • [.] cycles idle workers",
                BuildingIcon = BuildingType.Keep
            },
            new()
            {
                Title = "Starwarden Relays & Mercenaries",
                Badge = "CONTESTED MID-MAP OBJECTS",
                Summary = "Hold the 3 mid-map Starwarden Relays (7s capture) for Fog-of-War vision and steady +8 Ore / +5 Timber every 12s. Bring any unit to a Frontier Merchant Camp to hire Ironclad Sellswords, Frostbow Outriders, or Powder Sappers.",
                Controls = "Units auto-capture Relays • Mercenary Guild restocks every 90s • Patrol [L] & Shift+Right-Click queue waypoints",
                UnitIcon = UnitType.KnightRider
            },
            new()
            {
                Title = "Mutators, Blessings & Armory",
                Badge = "REPLAYABILITY • MASTERY",
                Summary = "Toggle Skirmish & Survival Battle Mutators (Blood Moon, Rich Veins, Fogless, Heroic, Rapid Siege, Relic Storm, Bounty Frenzy), pick 1 of 3 War Blessings in Survival, review per-unit K/D in the War Ledger, and unlock Hero Auras & Keep Banners in Campaign.",
                Controls = "Battle Setup -> MUTATORS • Survival Wave 2/5/8 -> Draft Card • Campaign Modal -> Mastery Armory",
                UnitIcon = UnitType.Dragon
            }
        };

        public static UnitTacticalInfo GetUnitTacticalInfo(UnitType type) => type switch
        {
            UnitType.Peasant => new("WORKER • IRON CROWN", "Gathering & Building", "All Combat Units", "Auto-harvests Timber/Ore; enters Dojos to evolve."),
            UnitType.Footman => new("T1 MELEE • SHIELDWALL", "Ranged & Cavalry", "Air & Magic Splash", "Sturdy frontliner; cross-trains into Bladewarden/Dawnblade."),
            UnitType.Archer => new("T1 RANGED • ANTI-AIR", "Flying & Casters", "Cavalry & Armored", "Long-range volley fire; hits both ground and air."),
            UnitType.Acolyte => new("T1 SUPPORT • HEALER", "Sustained Fights", "Burst Assassins", "Sunfire AoE blast & autonomous Aegis Ward healing."),
            UnitType.Warden => new("T2 HYBRID • SKIRMISHER", "Light & Air Units", "Heavy Siege & Armor", "Balanced blade + bow combo trained in 2 arts."),
            UnitType.Templar => new("T2 MELEE • DAWNBLADE", "Swarms & Sustained Push", "Kiting & Anti-Armor", "Holy Smite AoE burst, ally heal & self-regeneration."),
            UnitType.Spellbow => new("T2 RANGED • FROST", "Melee & Fast Cavalry", "High-HP Bosses", "Enchanted arrows chill and slow hostile movement."),
            UnitType.Champion => new("T3 TRI-MASTER • ARCHON", "Armies & Structures", "Focused Anti-Air", "Master of all 3 arts: Archon Slam, Astral Storm & FrostBolt."),
            UnitType.KnightRider => new("T2 CAVALRY • CHARGE", "Archers & Siege", "Spears & Pikes", "Heavy armored lance rider with swift flanking speed."),
            UnitType.HorseArcher => new("T2 CAVALRY • KITER", "Slow Infantry & Air", "Focused Ranged", "High-speed mounted bowman firing from long range."),
            UnitType.PaladinRider => new("T2 CAVALRY • CLERIC", "Swarms & Prolonged Sieges", "Burst Magic", "Mounted healer combining speed, armor & renewal."),
            UnitType.Ballista => new("T2 SIEGE • ANTI-BLDG", "Towers & Keeps (2.75×)", "Fast Cavalry & Air", "Long-range bolt thrower; splashes defenders & walls."),
            UnitType.Dragon => new("T3 AIR • HEAVY FIRE", "Ground Armies & Bases", "Spore Cannons & Archers", "Flies over rivers/cliffs; splashes scorching DragonFire."),
            UnitType.Berserker => new("T2 MELEE • BRAWLER", "Swarms & Light Armor", "Chilling Slow & Air", "Frenzied twin-axe damage dealer from the Blacksmith."),
            UnitType.Crossbowman => new("T2 RANGED • PIERCER", "Heavy Armor & Bosses", "Fast Melee Rush", "High-velocity armor-piercing bolts shatter chitin/plate."),
            UnitType.Warlock => new("T2 RANGED • PYRO", "Clustered Infantry", "Fast Flankers", "Casts Meteor AoE & Ignite blasts from afar."),
            UnitType.Catapult => new("T3 SIEGE • TREBUCHET", "Walls & Clusters", "Air & Cavalry", "Extreme range high-arc Boulders demolish fortifications."),
            UnitType.GryphonRider => new("T3 AIR • LIGHTNING", "Armored Columns & Air", "Spore Cannons", "Swift winged lancer unleashing bouncing Chain Lightning."),
            UnitType.Drone => new("WORKER • XENO HIVE", "Morphs Into Structures", "All Combat Units", "Gathers resources or morphs permanently into Hive buildings."),
            UnitType.Scytheling => new("T1 MELEE • SWARMER", "Ranged & Siege", "AoE Splash & Fire", "Fast cheap ambush unit thriving atop Bio-Creep."),
            UnitType.AcidSpitter => new("T2 RANGED • CORROSIVE", "Air & Armored Lines", "Fast Cavalry", "Spits corrosive acid globs against ground & air."),
            UnitType.Ravager => new("T2 MELEE • JUGGERNAUT", "Frontlines & Heroes", "Chilling Kiting", "Massive armored bio-beast that regenerates fast."),
            UnitType.Mutalisk => new("T3 AIR • SKIRMISHER", "Clustered Ranged & Workers", "Spore Cannons & Frost", "Aerial predator firing bouncing Bio-Glaives."),
            UnitType.Cerebrate => new("T3 CASTER • COMMAND", "Slow Infantry", "Focused Snipers", "Casts Bile Nova & spawns swarming Broodlings."),
            UnitType.BileBomber => new("T1 SIEGE • DETONATOR", "Buildings (3×) & Groups", "Early Ranged Focus", "Volatile kamikaze beast; explodes in corrosive acid."),
            UnitType.SporeLurker => new("T2 SIEGE • AMBUSH", "Clumped Armies", "Aerial Hunters", "Press [B] to burrow: stealth, regen & long-range spines."),
            UnitType.BroodQueen => new("T2 SUPPORT • MATRIARCH", "Siege Sustain & Macro", "Burst Assassins", "Transfuse heals allies & Inject Larva boosts Overhive."),
            UnitType.HiveLeviathan => new("T3 APEX • SIEGE TITAN", "Fortresses & Lines", "Frost & Air Focus", "Twin bone-scythe colossus casting Tectonic Gore AoE."),
            UnitType.ForestGolem => new("NEUTRAL BOSS • EARTH", "Melees & Clusters", "Ranged Fire & Air", "Ancient stone sentinel guarding northern relic camps."),
            UnitType.EmberDrake => new("NEUTRAL BOSS • SKY", "Ground Packs", "Massed Archers/Spire", "Flying magma drake unleashing splashing fire breath."),
            UnitType.VoidStalker => new("NEUTRAL BOSS • VOID", "Single Targets", "Heavy Armor & Heal", "Phase-shifted chitin hunter defending outer ruins."),
            UnitType.BoneColossus => new("NEUTRAL BOSS • TITAN", "All Ground Forces", "Frost & Kiting", "Towering bone giant guarding the richest Vault relics."),
            UnitType.Sapper => new("T2 SIEGE • DEMOLITIONIST", "Buildings & Clusters", "Snipers & Air", "Volatile alchemist tossing fire flasks for 2.8× siege splash."),
            UnitType.Broodlord => new("T3 AIR • SIEGE MONARCH", "Towers & Ground Lines", "Anti-Air & Skyclaw Griffins", "Living bio-bomber hatching temporary Scythelings on impact."),
            UnitType.RoyalGuard => new("T3 TANK • SUNSHIELD", "Melee Swarms & Ravagers", "Magic & Siege", "430 HP, 8 Armor; Sunshield reflects 22% melee damage."),
            UnitType.VoidStinger => new("T2 ASSASSIN • CHAOS", "Archers, Casters & Workers", "Heavy Tanks & Towers", "Swift leaping venom stalker (+35% vs Light/Unarmored)."),
            UnitType.DireWolf => new("NEUTRAL • PACK HUNTER", "Unarmored Scouts", "Armored Infantry", "Swift timberline predator guarding early frontier camps."),
            UnitType.CrystalBasilisk => new("NEUTRAL • FROST GUARDIAN", "Melee Chargers", "Siege & Magic", "Armored crystal lizard exhaling slowing frost shards."),
            UnitType.MagmaBehemoth => new("NEUTRAL BOSS • VOLCANIC", "Clustered Ground", "Ranged & Flying", "Basalt colossus unleashing telegraphed Molten Slams."),
            _ => new("COMBATANT", "Balanced", "Focused Fire", "Adaptable battlefield unit.")
        };
    }
}
