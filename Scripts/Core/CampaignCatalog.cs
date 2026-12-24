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
        public string Title { get; init; } = "";
        public string Briefing { get; init; } = "";
        public string Objective { get; init; } = "";
        public string CampaignArc { get; init; } = "IronCrown"; // "IronCrown" or "XenoHive"
        public string StartTransmission { get; init; } = "";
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
    /// Twelve handcrafted campaign missions across two playable arcs:
    /// Iron Crown (M1–M7) and Xeno Hive (X1–X5), featuring multi-objective victory rules
    /// (Destroy Stronghold, Survive Timer, Collect Relics, Destroy Structures).
    /// </summary>
    public static class CampaignCatalog
    {
        public static readonly MissionSpec[] Missions =
        {
            // ---- IRON CROWN CAMPAIGN ARC (7 Missions: IDs 1..7) ----
            new()
            {
                Id = 1, Code = "M1", Title = "Twin Fords Vanguard", CampaignArc = "IronCrown",
                Briefing = "Hold the river crossings and rally your Peasant militia against rival raiders threatening the borderland Keep.",
                Objective = "Destroy the Enemy Keep",
                StartTransmission = "Cmdr. Aldric: Secure the fords and crush the traitor's Keep!",
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Squire,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.IronCrown,
                StartTimber = 280, StartOre = 300, Seed = 2101
            },
            new()
            {
                Id = 2, Code = "M2", Title = "Hold the Iron Pass", CampaignArc = "IronCrown",
                Briefing = "A siege army marches on the highland pass! Fortify your Keep with Watchtowers and hold out until royal reinforcements arrive.",
                Objective = "Survive for 3:00",
                StartTransmission = "Cmdr. Aldric: Man the Watchtowers! Hold the line for three minutes!",
                GoalKind = MissionGoalKind.SurviveTimer, GoalTimerSeconds = 180f,
                Preset = MapPreset.ShatteredHighland, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.IronCrown,
                StartTimber = 380, StartOre = 400, StartKeepTier = 2,
                BonusForgeAndCavalry = true, Seed = 2202
            },
            new()
            {
                Id = 3, Code = "M3", Title = "First Contact — The Overhive", CampaignArc = "IronCrown",
                Briefing = "An alien bio-meteor has taken root in Crown Basin. Purge the living Overhive before its swarm overwhelms the realm.",
                Objective = "Destroy the Xeno Overhive",
                StartTransmission = "Herald: My lord, strange violet spires burst from the basin!",
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.CrownBasin, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 360, StartOre = 380, StartKeepTier = 2,
                BonusForgeAndCavalry = true, EnemyBonusOre = 120, Seed = 2303
            },
            new()
            {
                Id = 4, Code = "M4", Title = "Relics of the Ancients", CampaignArc = "IronCrown",
                Briefing = "Three sacred relics lie guarded in the highlands. Ascend a Champion Hero and claim all three before the Hive consumes them.",
                Objective = "Collect 3 Ancient Relics",
                StartTransmission = "Archmage Lyra: Ascend a Hero and recover the three lost Relics!",
                GoalKind = MissionGoalKind.CollectRelics, GoalTargetCount = 3,
                Preset = MapPreset.ShatteredHighland, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 400, StartOre = 480, StartKeepTier = 2,
                BonusRelicSquad = true, Seed = 2404
            },
            new()
            {
                Id = 5, Code = "M5", Title = "Purge the Spore Nests", CampaignArc = "IronCrown",
                Briefing = "Corrosive acid rains from three entrenched Xeno Spore Nests. Lead your cavalry and siege engines to raze every nest!",
                Objective = "Destroy 3 Xeno Spore Nests",
                StartTransmission = "Marshal Bram: Bring down those three Spore Nests before they drown us in acid!",
                GoalKind = MissionGoalKind.DestroyStructures, GoalTargetCount = 3, GoalTargetBuilding = BuildingType.SporeNest,
                Preset = MapPreset.CrownBasin, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 420, StartOre = 460, StartKeepTier = 2,
                BonusForgeAndCavalry = true, Seed = 2505
            },
            new()
            {
                Id = 6, Code = "M6", Title = "Wings Over Dragonspire", CampaignArc = "IronCrown",
                Briefing = "The skies burn above the twin rivers! Deploy Emberwyrm Dragons and Skyclaw Griffins against swarming Brood Mutalisks.",
                Objective = "Destroy the Xeno Overhive",
                StartTransmission = "Wyrmrider: The skies belong to the Iron Crown! Loose the Dragons!",
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 440, StartOre = 480, StartKeepTier = 2,
                EnemyBonusTimber = 180, EnemyBonusOre = 200,
                BonusAirArmada = true, Seed = 2606
            },
            new()
            {
                Id = 7, Code = "M7", Title = "Obsidian Caldera Finale", CampaignArc = "IronCrown",
                Briefing = "Volcanic ash chokes the caldera rim! Marshaling Dragons, Trebuchets & Heroes, purge the Apex Overhive forever.",
                Objective = "Purge the Apex Overhive",
                StartTransmission = "Cmdr. Aldric: One final strike atop the caldera! For the Iron Crown!",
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
                Id = 8, Code = "X1", Title = "Brood Awakening", CampaignArc = "XenoHive",
                Briefing = "Awaken the Overhive! Morph Drones into living bio-structures, use Larva charges, and assimilate the Iron Crown garrison.",
                Objective = "Assimilate the Iron Crown Keep",
                StartTransmission = "HIVE MIND: Spread the Bio-Creep. Devour the armored insects.",
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 340, StartOre = 360, BonusXenoOutpost = true, Seed = 2808
            },
            new()
            {
                Id = 9, Code = "X2", Title = "Defend the Spawning Grounds", CampaignArc = "XenoHive",
                Briefing = "Human crusaders descend on our brooding pool! Burrow Spore Lurkers along the creep edge and survive until the swarm matures.",
                Objective = "Survive for 3:00",
                StartTransmission = "HIVE MIND: Protect the Overhive! Hold the creep for three minutes.",
                GoalKind = MissionGoalKind.SurviveTimer, GoalTimerSeconds = 180f,
                Preset = MapPreset.CrownBasin, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 400, StartOre = 420, StartKeepTier = 2,
                BonusXenoOutpost = true, Seed = 2909
            },
            new()
            {
                Id = 10, Code = "X3", Title = "Harvest of Relics", CampaignArc = "XenoHive",
                Briefing = "Strange crystalline artifacts pulse with primal energy. Ascend an Apex Behemoth Hero and absorb all three Relics!",
                Objective = "Absorb 3 Ancient Relics",
                StartTransmission = "Elder Cerebrate: Claim the three crystals to evolve the swarm!",
                GoalKind = MissionGoalKind.CollectRelics, GoalTargetCount = 3,
                Preset = MapPreset.ShatteredHighland, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 420, StartOre = 520, StartKeepTier = 2,
                BonusXenoOutpost = true, Seed = 3010
            },
            new()
            {
                Id = 11, Code = "X4", Title = "Shatter the Watchtowers", CampaignArc = "XenoHive",
                Briefing = "Four fortified Iron Crown Watchtowers block our advance. Detonate Bile Bombers and bombard them with burrowed Spore Lurkers!",
                Objective = "Raze 4 Enemy Watchtowers",
                StartTransmission = "HIVE MIND: Unleash the Bile Bombers. Shatter their stone towers.",
                GoalKind = MissionGoalKind.DestroyStructures, GoalTargetCount = 4, GoalTargetBuilding = BuildingType.Watchtower,
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 450, StartOre = 490, StartKeepTier = 2,
                BonusXenoOutpost = true, Seed = 3111
            },
            new()
            {
                Id = 12, Code = "X5", Title = "Apex Dominion: Caldera", CampaignArc = "XenoHive",
                Briefing = "Command the full Xeno Hive—including Bile Bombers, Spore Lurkers & Mutalisks—to consume the Iron Crown Citadel atop Obsidian Caldera.",
                Objective = "Devour the Caldera Citadel",
                StartTransmission = "HIVE MIND: All biomass converges here. Leave only ash and creep.",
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
