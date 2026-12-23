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
        public bool BonusFullTechEndgame { get; init; }
        public bool BonusXenoOutpost { get; init; }
        public int Seed { get; init; }
    }

    /// <summary>
    /// Five handcrafted single-player campaign missions spanning both Iron Crown
    /// and asymmetric Xeno Hive factions (pure C#, zero Godot imports).
    /// </summary>
    public static class CampaignCatalog
    {
        public static readonly MissionSpec[] Missions =
        {
            new()
            {
                Id = 1, Code = "M1", Title = "Twin Fords Vanguard",
                Briefing = "Hold the river crossings and rally your Peasant militia against rival raiders.",
                Objective = "Destroy the Enemy Keep",
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Squire,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.IronCrown,
                StartTimber = 280, StartOre = 300, Seed = 2101
            },
            new()
            {
                Id = 2, Code = "M2", Title = "Siege of Iron Pass",
                Briefing = "A fortified rival citadel blocks the highlands. Forge siege engines and smash its walls.",
                Objective = "Raze the Highland Citadel",
                Preset = MapPreset.ShatteredHighland, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.IronCrown,
                StartTimber = 340, StartOre = 360, StartKeepTier = 2,
                BonusForgeAndCavalry = true, Seed = 2202
            },
            new()
            {
                Id = 3, Code = "M3", Title = "First Contact — The Overhive",
                Briefing = "An alien bio-meteor has taken root in Crown Basin. Purge the living Overhive before it spreads.",
                Objective = "Destroy the Xeno Overhive",
                Preset = MapPreset.CrownBasin, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 360, StartOre = 380, StartKeepTier = 2,
                BonusForgeAndCavalry = true, EnemyBonusOre = 120, Seed = 2303
            },
            new()
            {
                Id = 4, Code = "M4", Title = "Brood Awakening",
                Briefing = "Command the Xeno Hive! Morph Drones into living structures and overwhelm the human garrison.",
                Objective = "Assimilate the Iron Crown Keep",
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 320, StartOre = 340, BonusXenoOutpost = true, Seed = 2404
            },
            new()
            {
                Id = 5, Code = "M5", Title = "Fall of the Overhive",
                Briefing = "All-out war across Crown Basin: Dragons, Trebuchets & Heroes clash against the full Apex Swarm.",
                Objective = "Purge the Apex Overhive",
                Preset = MapPreset.CrownBasin, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 480, StartOre = 520, StartKeepTier = 2,
                EnemyBonusTimber = 240, EnemyBonusOre = 280,
                BonusFullTechEndgame = true, Seed = 2505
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
