using System;

namespace ForsakenLords.Core
{
    public enum MissionGoalKind : byte
    {
        DestroyStronghold = 0,
        SurviveTimer = 1,
        CollectRelics = 2,
        DestroyStructures = 3
    }

    public sealed class MissionSpec
    {
        public int Id { get; init; }
        public string Code { get; init; } = "";
        public string ActLabel { get; init; } = "";
        public string Title { get; init; } = "";
        public string StoryPrologue { get; init; } = "";
        public string Briefing { get; init; } = "";
        public string VictoryEpilogue { get; init; } = "";
        public string Objective { get; init; } = "";
        public string CampaignArc { get; init; } = "IronCrown"; // "IronCrown" or "XenoHive"
        public string StartTransmission { get; init; } = "";
        public string NarratorVoiceId { get; init; } = "lore_chronicle_intro";
        public UnitType PortraitUnit { get; init; } = UnitType.Templar;
        public MissionGoalKind GoalKind { get; init; } = MissionGoalKind.DestroyStronghold;
        public float GoalTimerSeconds { get; init; }
        public int GoalTargetCount { get; init; }
        public BuildingType GoalTargetBuilding { get; init; } = BuildingType.SporeNest;
        public MapPreset Preset { get; init; }
        public SkirmishDifficulty Difficulty { get; init; }
        public RaceId PlayerRace { get; init; }
        public RaceId EnemyRace { get; init; }
        public int StartTimber { get; init; } = 240;
        public int StartOre { get; init; } = 260;
        public int StartKeepTier { get; init; } = 1;
        public int EnemyBonusTimber { get; init; }
        public int EnemyBonusOre { get; init; }
        public bool BonusForgeAndCavalry { get; init; }
        public bool BonusRelicSquad { get; init; }
        public bool BonusAirArmada { get; init; }
        public bool BonusFullTechEndgame { get; init; }
        public bool BonusXenoOutpost { get; init; }
        public int Seed { get; init; }
    }

    /// <summary>
    /// Twelve handcrafted campaign missions across two playable story arcs:
    /// Iron Crown (M1–M7) and Xeno Hive (X1–X5), featuring multi-objective victory rules,
    /// narrative prologues, victory epilogues, and voiced chronicle briefings.
    /// </summary>
    public static class CampaignCatalog
    {
        public static readonly MissionSpec[] Missions =
        {
            // ---- IRON CROWN CAMPAIGN ARC (7 Missions: IDs 1..7) ----
            new()
            {
                Id = 1, Code = "M1", ActLabel = "ACT I  •  THE SHATTERED CROWN",
                Title = "Twin Fords Vanguard", CampaignArc = "IronCrown",
                StoryPrologue = "When High King Varion vanished atop the Obsidian Caldera, the Five Houses splintered into civil war. Now borderland raiders flying Dreadlord Kael's crimson banner threaten the river crossings of Twin Fords.",
                Briefing = "Hold the river crossings and rally your Peasant militia against rival raiders threatening the borderland Keep.",
                VictoryEpilogue = "With Twin Fords secured, refugees stream beneath Commander Aldric's blue-and-gold banner. Yet dark rumors ride north from the highland passes.",
                Objective = "Destroy the Enemy Keep",
                StartTransmission = "Cmdr. Aldric: Secure the fords and crush the traitor's Keep!",
                NarratorVoiceId = "lore_iron_crown_prologue",
                PortraitUnit = UnitType.Footman,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Squire,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.IronCrown,
                StartTimber = 280, StartOre = 300, Seed = 2101
            },
            new()
            {
                Id = 2, Code = "M2", ActLabel = "ACT I  •  THE SHATTERED CROWN",
                Title = "Hold the Iron Pass", CampaignArc = "IronCrown",
                StoryPrologue = "Furious at his loss at the fords, Dreadlord Kael hurls his finest siege column against the narrow Iron Pass. If the pass falls, Valenreach's capital stands undefended.",
                Briefing = "A siege army marches on the highland pass! Fortify your Keep with Watchtowers and hold out until royal reinforcements arrive.",
                VictoryEpilogue = "At dawn the royal horns echo through the mist and Kael withdraws. Before cheers can fade, a blinding violet star tears across the northern sky.",
                Objective = "Survive for 3:00",
                StartTransmission = "Cmdr. Aldric: Man the Watchtowers! Hold the line for three minutes!",
                NarratorVoiceId = "lore_iron_crown_prologue",
                PortraitUnit = UnitType.KnightRider,
                GoalKind = MissionGoalKind.SurviveTimer, GoalTimerSeconds = 180f,
                Preset = MapPreset.ShatteredHighland, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.IronCrown,
                StartTimber = 380, StartOre = 400, StartKeepTier = 2,
                BonusForgeAndCavalry = true, Seed = 2202
            },
            new()
            {
                Id = 3, Code = "M3", ActLabel = "ACT II  •  THE VIOLET STARFALL",
                Title = "First Contact — The Overhive", CampaignArc = "IronCrown",
                StoryPrologue = "The fallen star was no comet. Crown Basin now writhes beneath violet Bio-Creep, bleeding obsidian spires, and clicking alien beasts that swallow steel and flesh alike.",
                Briefing = "An alien bio-meteor has taken root in Crown Basin. Purge the living Overhive before its swarm overwhelms the realm.",
                VictoryEpilogue = "The basin spire collapses in emerald ash, but Archmage Lyra discovers the creature was pulsing in rhythm with the ancient Sunforged Relics.",
                Objective = "Destroy the Xeno Overhive",
                StartTransmission = "Herald: My lord, strange violet spires burst from the basin!",
                NarratorVoiceId = "lore_chronicle_intro",
                PortraitUnit = UnitType.Templar,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.CrownBasin, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 360, StartOre = 380, StartKeepTier = 2,
                BonusForgeAndCavalry = true, EnemyBonusOre = 120, Seed = 2303
            },
            new()
            {
                Id = 4, Code = "M4", ActLabel = "ACT II  •  THE VIOLET STARFALL",
                Title = "Relics of the Ancients", CampaignArc = "IronCrown",
                StoryPrologue = "Three of the six Sunforged Relics rest in ruined highland shrines. Should the Xeno Overmind absorb their resonance, it will awaken broods across every province.",
                Briefing = "Three sacred relics lie guarded in the highlands. Ascend a Champion Hero and claim all three before the Hive consumes them.",
                VictoryEpilogue = "The recovered Relics blaze in royal silver once more. Their light reveals hidden Spore Nests choking the valleys below.",
                Objective = "Collect 3 Ancient Relics",
                StartTransmission = "Archmage Lyra: Ascend a Hero and recover the three lost Relics!",
                NarratorVoiceId = "lore_chronicle_intro",
                PortraitUnit = UnitType.Spellbow,
                GoalKind = MissionGoalKind.CollectRelics, GoalTargetCount = 3,
                Preset = MapPreset.ShatteredHighland, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 400, StartOre = 480, StartKeepTier = 2,
                BonusRelicSquad = true, Seed = 2404
            },
            new()
            {
                Id = 5, Code = "M5", ActLabel = "ACT III  •  WAR OF TWO WORLDS",
                Title = "Purge the Spore Nests", CampaignArc = "IronCrown",
                StoryPrologue = "Across Crown Basin, corrosive acid rains from three entrenched Xeno Spore Nests. Marshal Bram wheels his newest Ironbolt Ballistas and Trebuchets onto the ridge to crack their living shells.",
                Briefing = "Corrosive acid rains from three entrenched Xeno Spore Nests. Lead your cavalry and siege engines to raze every nest!",
                VictoryEpilogue = "Smoldering craters mark where the nests once breathed. Yet far overhead, winged silhouettes blot out the twilight sun.",
                Objective = "Destroy 3 Xeno Spore Nests",
                StartTransmission = "Marshal Bram: Bring down those three Spore Nests before they drown us in acid!",
                NarratorVoiceId = "lore_chronicle_intro",
                PortraitUnit = UnitType.Ballista,
                GoalKind = MissionGoalKind.DestroyStructures, GoalTargetCount = 3, GoalTargetBuilding = BuildingType.SporeNest,
                Preset = MapPreset.CrownBasin, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 420, StartOre = 460, StartKeepTier = 2,
                BonusForgeAndCavalry = true, Seed = 2505
            },
            new()
            {
                Id = 6, Code = "M6", ActLabel = "ACT III  •  WAR OF TWO WORLDS",
                Title = "Wings Over Dragonspire", CampaignArc = "IronCrown",
                StoryPrologue = "Mutalisk clouds swarm above the river valleys. Desperate, the Iron Crown unchains the ancient Emberwyrm Dragons and Skyclaw Griffins of Wyrmspire to rule the burning sky.",
                Briefing = "The skies burn above the twin rivers! Deploy Emberwyrm Dragons and Skyclaw Griffins against swarming Brood Mutalisks.",
                VictoryEpilogue = "With the skies reclaimed in fire and thunder, only one lair remains—the volcanic cradle where both King Varion's crown and the Overmind wait.",
                Objective = "Destroy the Xeno Overhive",
                StartTransmission = "Wyrmrider: The skies belong to the Iron Crown! Loose the Dragons!",
                NarratorVoiceId = "lore_chronicle_intro",
                PortraitUnit = UnitType.Dragon,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 440, StartOre = 480, StartKeepTier = 2,
                EnemyBonusTimber = 180, EnemyBonusOre = 200,
                BonusAirArmada = true, Seed = 2606
            },
            new()
            {
                Id = 7, Code = "M7", ActLabel = "FINALE  •  ASHES OF VALENREACH",
                Title = "Obsidian Caldera Finale", CampaignArc = "IronCrown",
                StoryPrologue = "Beneath storm-torn volcanic skies, the Apex Overhive coils around the sunken crater of the Shattered Crown. Every knight, mage, dragon, and siege engine marches for the fate of Valenreach.",
                Briefing = "Volcanic ash chokes the caldera rim! Marshaling Dragons, Trebuchets & Heroes, purge the Apex Overhive forever.",
                VictoryEpilogue = "The Apex Overhive shatters into silence. Beneath cooled magma, the Iron Crown is forged anew—scarred by starfire, yet unbroken for another age.",
                Objective = "Purge the Apex Overhive",
                StartTransmission = "Cmdr. Aldric: One final strike atop the caldera! For the Iron Crown!",
                NarratorVoiceId = "lore_caldera_finale",
                PortraitUnit = UnitType.Champion,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.ObsidianCaldera, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 540, StartOre = 580, StartKeepTier = 2,
                EnemyBonusTimber = 260, EnemyBonusOre = 300,
                BonusFullTechEndgame = true, Seed = 2707
            },

            // ---- XENO HIVE CAMPAIGN ARC (5 Missions: IDs 8..12) ----
            new()
            {
                Id = 8, Code = "X1", ActLabel = "BROOD ACT I  •  THE STARFALL",
                Title = "Brood Awakening", CampaignArc = "XenoHive",
                StoryPrologue = "Across a thousand cold light-years, the psychic song of Valenreach's Relics drew our meteor home. Now the first Overhive pulses alive in warm river mud, tasting frightened human steel.",
                Briefing = "Awaken the Overhive! Morph Drones into living bio-structures, use Larva charges, and assimilate the Iron Crown garrison.",
                VictoryEpilogue = "The first borderland keep dissolves into nourishing Bio-Creep. The Overmind expands its gaze toward the distant crusader armies.",
                Objective = "Assimilate the Iron Crown Keep",
                StartTransmission = "HIVE MIND: Spread the Bio-Creep. Devour the armored insects.",
                NarratorVoiceId = "lore_xeno_hive_prologue",
                PortraitUnit = UnitType.Drone,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 340, StartOre = 360, BonusXenoOutpost = true, Seed = 2808
            },
            new()
            {
                Id = 9, Code = "X2", ActLabel = "BROOD ACT I  •  THE STARFALL",
                Title = "Defend the Spawning Grounds", CampaignArc = "XenoHive",
                StoryPrologue = "Iron Crown lancers march on our vulnerable Spawning Grounds before the deeper brood chambers mature. Hide Spore Lurkers beneath the soil and bleed their ranks dry.",
                Briefing = "Human crusaders descend on our brooding pool! Burrow Spore Lurkers along the creep edge and survive until the swarm matures.",
                VictoryEpilogue = "Their shattered lances carpet the violet earth. Deep inside the Overhive, the Elder Cerebrate awakens with fresh hunger.",
                Objective = "Survive for 3:00",
                StartTransmission = "HIVE MIND: Protect the Overhive! Hold the creep for three minutes.",
                NarratorVoiceId = "lore_xeno_hive_prologue",
                PortraitUnit = UnitType.SporeLurker,
                GoalKind = MissionGoalKind.SurviveTimer, GoalTimerSeconds = 180f,
                Preset = MapPreset.CrownBasin, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 400, StartOre = 420, StartKeepTier = 2,
                BonusXenoOutpost = true, Seed = 2909
            },
            new()
            {
                Id = 10, Code = "X3", ActLabel = "BROOD ACT II  •  ASSIMILATION",
                Title = "Harvest of Relics", CampaignArc = "XenoHive",
                StoryPrologue = "The star-metal artifacts left by the Starwardens sing with familiar energy. Absorb three Sunforged Relics to fuse ancient magic directly into the Hive's chitinous genome.",
                Briefing = "Strange crystalline artifacts pulse with primal energy. Ascend an Apex Behemoth Hero and absorb all three Relics!",
                VictoryEpilogue = "Every spore now burns with relic-forged vigor. Stone walls will no longer stop the advancing Swarm.",
                Objective = "Absorb 3 Ancient Relics",
                StartTransmission = "Elder Cerebrate: Claim the three crystals to evolve the swarm!",
                NarratorVoiceId = "lore_xeno_hive_prologue",
                PortraitUnit = UnitType.Cerebrate,
                GoalKind = MissionGoalKind.CollectRelics, GoalTargetCount = 3,
                Preset = MapPreset.ShatteredHighland, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 420, StartOre = 520, StartKeepTier = 2,
                BonusXenoOutpost = true, Seed = 3010
            },
            new()
            {
                Id = 11, Code = "X4", ActLabel = "BROOD ACT II  •  ASSIMILATION",
                Title = "Shatter the Watchtowers", CampaignArc = "XenoHive",
                StoryPrologue = "Four fortified Watchtowers seal the approaches to the volcanic caldera. Unleash swollen Bile Bombers and burrowed Lurkers to drown their stone parapets in toxic acid.",
                Briefing = "Four fortified Iron Crown Watchtowers block our advance. Detonate Bile Bombers and bombard them with burrowed Spore Lurkers!",
                VictoryEpilogue = "The human defense line collapses into steaming rubble. Above the black caldera rim, the last Grand Citadel awaits consumption.",
                Objective = "Raze 4 Enemy Watchtowers",
                StartTransmission = "HIVE MIND: Unleash the Bile Bombers. Shatter their stone towers.",
                NarratorVoiceId = "lore_xeno_hive_prologue",
                PortraitUnit = UnitType.BileBomber,
                GoalKind = MissionGoalKind.DestroyStructures, GoalTargetCount = 4, GoalTargetBuilding = BuildingType.Watchtower,
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 450, StartOre = 490, StartKeepTier = 2,
                BonusXenoOutpost = true, Seed = 3111
            },
            new()
            {
                Id = 12, Code = "X5", ActLabel = "BROOD FINALE  •  APEX DOMINION",
                Title = "Apex Dominion: Caldera", CampaignArc = "XenoHive",
                StoryPrologue = "All biomass converges atop the Obsidian Caldera. The Iron Crown's surviving dragons, knights, and champions make one final stand before their Citadel joins the eternal Hive.",
                Briefing = "Command the full Xeno Hive—including Bile Bombers, Spore Lurkers & Mutalisks—to consume the Iron Crown Citadel atop Obsidian Caldera.",
                VictoryEpilogue = "The golden crown sinks beneath breathing purple creep. Valenreach falls silent—and the Overmind turns its endless eyes toward the next star.",
                Objective = "Devour the Caldera Citadel",
                StartTransmission = "HIVE MIND: All biomass converges here. Leave only ash and creep.",
                NarratorVoiceId = "lore_caldera_finale",
                PortraitUnit = UnitType.HiveLeviathan,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.ObsidianCaldera, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 520, StartOre = 580, StartKeepTier = 2,
                EnemyBonusTimber = 240, EnemyBonusOre = 260,
                BonusXenoOutpost = true, Seed = 3212
            }
        };

        public static MissionSpec? GetMission(int id)
        {
            for (int i = 0; i < Missions.Length; i++)
                if (Missions[i].Id == id) return Missions[i];
            return null;
        }
    }
}
