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
                    "For three centuries, High King Varion bound the Five Houses of Valenreach beneath a single golden circlet—the Iron Crown—forged from fallen star-metal and anchored by six Sunforged Relics. Peace held until the crimson night Varion vanished atop the Obsidian Caldera, leaving only a broken diadem cooling in volcanic ash.\n\n" +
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
                    "An ancient cosmic intelligence—the Xeno Overmind—had detected the resonant hum of the Sunforged Relics across the void. Within days, Cerebrates hatched beneath the basin, bending steel and flesh alike toward one decree: assimilate everything.",
                VoiceId = "lore_xeno_hive_prologue"
            },
            new()
            {
                Number = 3,
                EraTag = "THE SIX ANCHORS • MYTHIC ERA",
                Title = "III. The Sunforged Relics",
                Body =
                    "Long before the Five Houses raised stone keeps, the ancient Starwardens forged six artifacts from pure astral alloy. Each Relic bends the leylines of Valenreach: draining life from foes, quickening warbands, hardening armor, invoking winter, inspiring valor, or renewing wounded flesh.\n\n" +
                    "To Iron Crown Heroes, the Relics are sacred birthrights—proof of sovereignty over the Shattered Crown. To the Xeno Hive, they are harmonic beacons that amplify the Overmind across whole continents. Whoever holds them shapes the fate of the realm.",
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
                KeyFigures = "The Overmind (Psionic Will)  •  Elder Cerebrate (Brood Tactician)  •  Apex Behemoth (Relic Hunter)  •  Brood Queen (Matriarch)",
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
                Lore = "Living defensive tendrils guard the perimeter of every Hive. Spine Crawlers evolve into dripping Venom Acid Crowns against ground armor, while anti-air Spore Cannons mature into glowing Bio-Plasma Spires.",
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
                Lore = "Soldiers who survive bloodshed earn gleaming veteran stars (★/★★/★★★ at 2/5/10 kills). Fully trained veterans may ascend at the Altar or Overhive into one of three Heroes—gaining Levels 1–10, Talents, and Ultimates.",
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
                EffectSummary = "+12% Damage & Lifesteal on every strike."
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
                EffectSummary = "+6 Armor & +80 Max HP."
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
                EffectSummary = "+20% Attack Damage & heroic presence."
            },
            new()
            {
                Kind = RelicKind.ChaliceOfRenewal,
                Name = "Chalice of Renewal",
                OriginLore = "Filled once at the dawn spring of Crown Basin, its golden mist closes deep wounds between skirmishes.",
                EffectSummary = "Continuous HP regeneration & +60 Max HP."
            },
            new()
            {
                Kind = RelicKind.TomeOfStrength,
                Name = "Tome of Strength",
                OriginLore = "A battered field manual bound in blackened wyrmhide, annotating crushing strikes perfected by Valenreach's first marshals.",
                EffectSummary = "Instant: +10% permanent Attack Damage for the collector."
            },
            new()
            {
                Kind = RelicKind.TomeOfWisdom,
                Name = "Tome of Wisdom",
                OriginLore = "Astral star-charts etched onto thin silver plates by the mages of the Fallen Citadel before the sky split open.",
                EffectSummary = "Instant: +180 XP (advances Hero level immediately)."
            },
            new()
            {
                Kind = RelicKind.TomeOfFortitude,
                Name = "Tome of Fortitude",
                OriginLore = "An oath-ledger chronicling soldiers who held Twin Fords for seven sleepless nights against overwhelming odds.",
                EffectSummary = "Instant: +45 permanent Max HP and heals +45 HP."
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
                OriginLore = "A harvested Bio-Core pulsing with cold violet ichor; bonds cautiously to its bearer to mend flesh and chill enemies.",
                EffectSummary = "+5 HP/s Regen & attacks slow foes."
            },
            new()
            {
                Kind = RelicKind.CrystalOfMana,
                Name = "Crystal of Mana",
                OriginLore = "A resonant shard pried from a shattered Starwarden Obelisk, humming with relentless arcane rhythm.",
                EffectSummary = "-25% Hero ability cooldowns."
            },
            new()
            {
                Kind = RelicKind.HornOfTheAncients,
                Name = "Horn of the Ancients",
                OriginLore = "A gilded warhorn sounded at the founding of the Iron Crown; its call steels every heart within earshot.",
                EffectSummary = "Aura: +10% Attack Damage to nearby allies."
            },
            new()
            {
                Kind = RelicKind.ScrollOfProtection,
                Name = "Scroll of Protection",
                OriginLore = "A wax-sealed decree inscribed with layered ward-sigils meant to turn the tide of a desperate ambush.",
                EffectSummary = "Instant AoE: Grants +60 Shield to nearby allies."
            }
        };

        public static string GetDoctrineLore(CommanderDoctrine doc) => doc switch
        {
            CommanderDoctrine.IronVanguard => "Shield-walls forged in Twin Fords: tougher infantry HP & armor at the front.",
            CommanderDoctrine.SkyAndSiege => "Marshal Bram's grand battery: boosted siege building damage & aerial might.",
            CommanderDoctrine.SwarmSurge => "Overmind frenzy protocol: cheaper, swifter brood hatch speed & swarm rush.",
            CommanderDoctrine.ApexBrood => "Deep-carapace evolution: stronger Xeno Hive beasts, bosses & tougher chitin.",
            _ => "Balanced command doctrine — adaptable economy, army & hero leadership."
        };
    }
}
