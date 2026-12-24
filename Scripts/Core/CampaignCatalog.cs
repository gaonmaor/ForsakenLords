using System;

namespace ForsakenLords.Core
{
    public sealed class MissionSpec
    {
        public int Id { get; init; }
        public string Code { get; init; } = "";
        public string Title { get; init; } = "";
        public string Briefing { get; init; } = "";
        public string Objective { get; init; } = "";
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
    /// Seven handcrafted single-player campaign missions spanning Iron Crown
    /// and asymmetric Xeno Hive factions (pure C#, zero Godot imports).
    /// </summary>
    public static class CampaignCatalog
    {
        public static readonly MissionSpec[] Missions =
        {
            new()
            {
                Id = 1, Code = "M1", Title = "Twin Fords Vanguard",
                Briefing = "Hold the river crossings and rally your Peasant militia against rival raiders threatening the borderland Keep.",
                Objective = "Destroy the Enemy Keep",
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Squire,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.IronCrown,
                StartTimber = 280, StartOre = 300, Seed = 2101
            },
            new()
            {
                Id = 2, Code = "M2", Title = "Siege of Iron Pass",
                Briefing = "A fortified rival citadel blocks the mountain pass. Forge siege engines and smash its watchtowers.",
                Objective = "Raze the Highland Citadel",
                Preset = MapPreset.ShatteredHighland, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.IronCrown,
                StartTimber = 340, StartOre = 360, StartKeepTier = 2,
                BonusForgeAndCavalry = true, Seed = 2202
            },
            new()
            {
                Id = 3, Code = "M3", Title = "First Contact — The Overhive",
                Briefing = "An alien bio-meteor has taken root in Crown Basin. Purge the living Overhive before its swarm overwhelms the realm.",
                Objective = "Destroy the Xeno Overhive",
                Preset = MapPreset.CrownBasin, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 360, StartOre = 380, StartKeepTier = 2,
                BonusForgeAndCavalry = true, EnemyBonusOre = 120, Seed = 2303
            },
            new()
            {
                Id = 4, Code = "M4", Title = "Brood Awakening",
                Briefing = "Command the Xeno Hive! Morph Drones into living bio-structures and assimilate the Iron Crown garrison.",
                Objective = "Assimilate the Iron Crown Keep",
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 320, StartOre = 340, BonusXenoOutpost = true, Seed = 2404
            },
            new()
            {
                Id = 5, Code = "M5", Title = "Relics of the Ancients",
                Briefing = "Ancient crowns and frost shards lie guarded in the highlands. Ascend a Champion Hero and reclaim them before the Hive arrives.",
                Objective = "Ascend & Crush the Enemy Base",
                Preset = MapPreset.ShatteredHighland, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 380, StartOre = 460, StartKeepTier = 2,
                BonusRelicSquad = true, Seed = 2505
            },
            new()
            {
                Id = 6, Code = "M6", Title = "Wings Over Dragonspire",
                Briefing = "The skies burn above the twin rivers! Deploy Emberwyrm Dragons and Skyclaw Griffins against swarming Brood Mutalisks.",
                Objective = "Win the Air War & Destroy Hive",
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 440, StartOre = 480, StartKeepTier = 2,
                EnemyBonusTimber = 180, EnemyBonusOre = 200,
                BonusAirArmada = true, Seed = 2606
            },
            new()
            {
                Id = 7, Code = "M7", Title = "Fall of the Apex Overhive",
                Briefing = "All-out finale across Crown Basin: Dragons, Trebuchets & Heroes clash against the full Apex Overhive and Elder Cerebrate.",
                Objective = "Purge the Apex Overhive",
                Preset = MapPreset.CrownBasin, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 520, StartOre = 560, StartKeepTier = 2,
                EnemyBonusTimber = 260, EnemyBonusOre = 300,
                BonusFullTechEndgame = true, Seed = 2707
            },
            new()
            {
                Id = 8, Code = "M8", Title = "Obsidian Caldera Siege",
                Briefing = "Volcanic ash chokes the caldera rim! Seize the central ore plateau and purge the entrenched Overhive before Bile Bombers breach your lines.",
                Objective = "Crush the Caldera Overhive",
                Preset = MapPreset.ObsidianCaldera, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 460, StartOre = 520, StartKeepTier = 2,
                EnemyBonusTimber = 220, EnemyBonusOre = 240,
                BonusForgeAndCavalry = true, Seed = 2808
            },
            new()
            {
                Id = 9, Code = "M9", Title = "Apex Swarm: Caldera",
                Briefing = "Lead the full Xeno Hive—including Bile Bombers and Spore Lurkers—to devour the fortified Iron Crown Grand Citadel atop Obsidian Caldera.",
                Objective = "Devour the Caldera Citadel",
                Preset = MapPreset.ObsidianCaldera, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 480, StartOre = 540, StartKeepTier = 2,
                EnemyBonusTimber = 240, EnemyBonusOre = 260,
                BonusXenoOutpost = true, Seed = 2909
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
