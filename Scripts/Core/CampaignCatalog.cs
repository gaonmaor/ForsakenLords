using System;

namespace ForsakenLords.Core
{
    public enum MissionGoalKind : byte
    {
        DestroyStronghold = 0,
        SurviveTimer = 1,
        CollectRelics = 2,
        DestroyStructures = 3,
        CaptureRelays = 4,
        BreakWards = 5,
        RescueGarrisons = 6,
        EscortConvoy = 7,
        HoldRelaysTimer = 8,
        SlayBosses = 9
    }

    public sealed class MissionStageSpec
    {
        public string Title { get; init; } = "";
        public string Objective { get; init; } = "";
        public MissionGoalKind GoalKind { get; init; } = MissionGoalKind.DestroyStronghold;
        public int GoalTargetCount { get; init; } = 1;
        public float GoalTimerSeconds { get; init; }
        public BuildingType GoalTargetBuilding { get; init; } = BuildingType.SporeNest;
        public string StageBannerText { get; init; } = "";
        public string StageVoiceId { get; init; } = "";
        public string StageSpeakerName { get; init; } = "";
        public string StageSpeakerTitle { get; init; } = "";
        public UnitType StageSpeakerPortrait { get; init; } = UnitType.Templar;
        public FactionId StageSpeakerFaction { get; init; } = FactionId.Player;
        public string StageDialogue { get; init; } = "";
        public string OnStartSpawnAction { get; init; } = "";
        public bool AllowEarlyStrongholdVictory { get; init; } = true;
    }

    public enum SideQuestKind : byte
    {
        None = 0,
        SlayBoss = 1,
        VisitShrine = 2,
        RescueScouts = 3
    }

    public sealed class CampaignSideQuest
    {
        public SideQuestKind Kind { get; init; }
        public string Title { get; init; } = "";
        public string Description { get; init; } = "";
        public string RewardSummary { get; init; } = "";
        public UnitType TargetBossType { get; init; } = UnitType.ForestGolem;
        public RelicKind? RewardRelic { get; init; }
        public UnitType? RewardUnit { get; init; }
        public int RewardUnitCount { get; init; }
        public int RewardOre { get; init; } = 120;
    }

    public sealed class CampaignHeroSpawn
    {
        public CampaignHeroId HeroId { get; init; }
        public FactionId Faction { get; init; }
        public UnitType BaseType { get; init; }
        public string Name { get; init; } = "";
        public int Level { get; init; } = 1;
        public float OffsetX { get; init; }
        public float OffsetY { get; init; }
    }

    public sealed class CampaignCutsceneBeat
    {
        public float TriggerTimeSec { get; init; }
        public string SpeakerName { get; init; } = "";
        public string SpeakerTitle { get; init; } = "";
        public UnitType PortraitUnit { get; init; }
        public FactionId SpeakerFaction { get; init; }
        public string Dialogue { get; init; } = "";
        public string VoiceId { get; init; } = "";
        public float MinDurationSec { get; init; }
        public bool FocusEnemyBase { get; init; }
        public bool FocusMidMap { get; init; }
        public string SpawnAction { get; init; } = "";
        public bool IsSubtitleOnly { get; init; }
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

        // Progressive campaign tech gating, enemy/monster parity, iconic heroes & in-engine cutscene beats
        public bool GentleStarterMission { get; init; }
        public ulong AllowedBuildingsMask { get; init; } = ulong.MaxValue;
        public int MaxKeepTierAllowed { get; init; } = 3;
        public ulong EnemyAllowedBuildingsMask { get; init; } = ulong.MaxValue;
        public int EnemyMaxKeepTierAllowed { get; init; } = 3;
        public int MaxNeutralCamps { get; init; } = 6;
        public UnitType[] CampBossPool { get; init; } = Array.Empty<UnitType>();
        public UnitType[] CampEscortPool { get; init; } = Array.Empty<UnitType>();
        public bool StripEnemyStarterTowers { get; init; }
        public string UnlockCallout { get; init; } = "";
        public CampaignHeroSpawn[] HeroSpawns { get; init; } = Array.Empty<CampaignHeroSpawn>();
        public CampaignCutsceneBeat[] CutsceneBeats { get; init; } = Array.Empty<CampaignCutsceneBeat>();
        public MissionStageSpec[] Stages { get; init; } = Array.Empty<MissionStageSpec>();
        public bool AllowEarlyStrongholdVictory { get; init; } = true;
    }

    /// <summary>
    /// Sixteen handcrafted campaign missions across two playable story arcs:
    /// Iron Crown (M1–M8) and Xeno Hive (X1–X8), starting with gentle onboarding missions
    /// that teach gathering, building, training & raiding before progressively unlocking
    /// every building tier, combo lineage, flying armada, siege engine, and iconic hero.
    /// </summary>
    public static class CampaignCatalog
    {
        public static ulong MaskOf(params BuildingType[] types)
        {
            ulong m = 0UL;
            for (int i = 0; i < types.Length; i++) m |= 1UL << (int)types[i];
            return m;
        }

        private static readonly ulong CrownM1StarterMask = MaskOf(
            BuildingType.Keep, BuildingType.Hovel, BuildingType.LumberMill, BuildingType.Barracks);

        private static readonly ulong CrownM2Mask = CrownM1StarterMask | MaskOf(
            BuildingType.ArcheryRange, BuildingType.Watchtower);

        private static readonly ulong CrownM3Mask = CrownM2Mask | MaskOf(
            BuildingType.Blacksmith, BuildingType.Stables);

        private static readonly ulong CrownM4Mask = CrownM3Mask | MaskOf(
            BuildingType.ArcaneSanctum);

        private static readonly ulong CrownM5Mask = CrownM4Mask | MaskOf(
            BuildingType.AltarOfLords);

        private static readonly ulong CrownM6Mask = CrownM5Mask | MaskOf(
            BuildingType.SiegeWorkshop);

        private static readonly ulong CrownM7Mask = CrownM6Mask | MaskOf(
            BuildingType.DragonRoost);

        private static readonly ulong XenoX1StarterMask = MaskOf(
            BuildingType.Overhive, BuildingType.BroodPit, BuildingType.MyceliumExtractor, BuildingType.SpawningPool);

        private static readonly ulong XenoX2Mask = XenoX1StarterMask | MaskOf(
            BuildingType.SpineCrawler);

        private static readonly ulong XenoX3Mask = XenoX2Mask | MaskOf(
            BuildingType.SporeNest, BuildingType.ChitinFoundry);

        private static readonly ulong XenoX4Mask = XenoX3Mask | MaskOf(
            BuildingType.EvoChamber, BuildingType.SynapseSpire);

        private static readonly ulong XenoX5Mask = XenoX4Mask | MaskOf(
            BuildingType.BioSpire, BuildingType.SporeCannon);

        // Tier-matched neutral monster camp pools (never spawn flying Drakes when player lacks anti-air!)
        private static readonly UnitType[] CampsCrownT1Starter = { UnitType.DireWolf, UnitType.Footman };
        private static readonly UnitType[] EscortsCrownT1Starter = { UnitType.DireWolf };
        private static readonly UnitType[] CampsT1Ground = { UnitType.DireWolf, UnitType.ForestGolem };
        private static readonly UnitType[] EscortsT1Ground = { UnitType.DireWolf, UnitType.Footman };
        private static readonly UnitType[] CampsT2Ground = { UnitType.ForestGolem, UnitType.CrystalBasilisk, UnitType.VoidStalker };
        private static readonly UnitType[] EscortsT2Mixed = { UnitType.DireWolf, UnitType.Footman, UnitType.Archer };
        private static readonly UnitType[] CampsT2Plus = { UnitType.CrystalBasilisk, UnitType.VoidStalker, UnitType.MagmaBehemoth, UnitType.ForestGolem };
        private static readonly UnitType[] CampsT2PlusAir = { UnitType.CrystalBasilisk, UnitType.VoidStalker, UnitType.EmberDrake, UnitType.MagmaBehemoth };
        private static readonly UnitType[] CampsEndgame = { UnitType.MagmaBehemoth, UnitType.EmberDrake, UnitType.BoneColossus, UnitType.CrystalBasilisk, UnitType.VoidStalker };
        private static readonly UnitType[] CampsXenoT1Starter = { UnitType.DireWolf, UnitType.Scytheling };

        public static readonly MissionSpec[] Missions =
        {
            // ---- IRON CROWN CAMPAIGN ARC (8 Missions: IDs 1..8) ----
            new()
            {
                Id = 1, Code = "M1", ActLabel = "ACT I  •  THE FRONTIER CALL",
                Title = "Lumber & Steel", CampaignArc = "IronCrown",
                StoryPrologue = "Before the great war reaches the heartland, a modest border village must gather timber and ore, raise its first Barracks, and clear a band of rogue raiders camped across the ford.",
                Briefing = "Learn the foundations of command: gather Timber & Ore, raise a Hovel and Barracks, train Shieldguards, and clear the small raider camp.",
                VictoryEpilogue = "The village cheers as the last raider banner falls. Scouts ride in with grave news—a larger force marches on Twin Fords!",
                Objective = "Clear the Raider Outpost",
                StartTransmission = "Cmdr. Aldric: Gather timber, raise a Barracks, and train Shieldguards!",
                NarratorVoiceId = "brief_m1",
                PortraitUnit = UnitType.Peasant,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Squire,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.IronCrown,
                StartTimber = 320, StartOre = 340, Seed = 2001,
                GentleStarterMission = true,
                AllowedBuildingsMask = CrownM1StarterMask, MaxKeepTierAllowed = 1,
                EnemyAllowedBuildingsMask = CrownM1StarterMask, EnemyMaxKeepTierAllowed = 1,
                MaxNeutralCamps = 3, CampBossPool = CampsCrownT1Starter, CampEscortPool = EscortsCrownT1Starter,
                StripEnemyStarterTowers = true,
                UnlockCallout = "BASICS UNLOCKED: Hovel (Pop), Lumber Mill, Barracks (Shieldguard)",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Aldric, Faction = FactionId.Player, BaseType = UnitType.Footman, Name = "Cmdr. Aldric", Level = 1, OffsetX = 110f, OffsetY = -30f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 1.8f, SpeakerName = "COMMANDER ALDRIC", SpeakerTitle = "Frontier Training", PortraitUnit = UnitType.Templar, SpeakerFaction = FactionId.Player, VoiceId = "cine_aldric_m1_basics", MinDurationSec = 9.06f, Dialogue = "First, gather timber and ore, raise a Barracks, and train our Shieldguards. Together we reclaim the frontier!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 22.0f, SpeakerName = "FRONTIER STEWARD", SpeakerTitle = "Step 2: Supply & Shelter", PortraitUnit = UnitType.Peasant, SpeakerFaction = FactionId.Player, VoiceId = "cine_steward_m1_hovel", MinDurationSec = 5.91f, Dialogue = "Build a Hovel in the BUILD tab whenever your population approaches full so we can train more troops." },
                    new CampaignCutsceneBeat { TriggerTimeSec = 46.0f, SpeakerName = "COMMANDER ALDRIC", SpeakerTitle = "Step 3: Rally & March", PortraitUnit = UnitType.Footman, SpeakerFaction = FactionId.Player, VoiceId = "cine_aldric_m1_march", MinDurationSec = 5.97f, Dialogue = "Select your Shieldguards, tap Attack-Move across the ford, and shatter the raider camp!" }
                }
            },
            new()
            {
                Id = 2, Code = "M2", ActLabel = "ACT I  •  THE SHATTERED CROWN",
                Title = "Twin Fords Vanguard", CampaignArc = "IronCrown",
                StoryPrologue = "When High King Varion vanished atop the Obsidian Caldera, the Five Houses splintered into civil war. Now borderland raiders flying Dreadlord Kael's crimson banner threaten the river crossings of Twin Fords.",
                Briefing = "Rescue the trapped border garrison across the delta with newly unlocked Longbowmen and Watchtowers, then push out to crush Kael's rival Keep.",
                VictoryEpilogue = "With Twin Fords secured, refugees stream beneath Commander Aldric's blue-and-gold banner. Yet dark rumors ride north from the highland passes.",
                Objective = "Destroy the Enemy Keep",
                StartTransmission = "Cmdr. Aldric: Raise Watchtowers and train Longbowmen to take Twin Fords!",
                NarratorVoiceId = "brief_m2",
                PortraitUnit = UnitType.Footman,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.EmeraldDelta, Difficulty = SkirmishDifficulty.Squire,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.IronCrown,
                StartTimber = 360, StartOre = 380, Seed = 2100,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Rescue Border Watch", Objective = "Rescue the trapped garrison across the delta", GoalKind = MissionGoalKind.RescueGarrisons, GoalTargetCount = 1, StageBannerText = "STAGE 1/2: RESCUE THE GARRISON", OnStartSpawnAction = "SPAWN_RESCUE_GARRISON_1", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Shatter Kael's Keep", Objective = "Destroy the Enemy Keep", GoalKind = MissionGoalKind.DestroyStronghold, StageBannerText = "STAGE 2/2: GARRISON FREED — STORM THE KEEP!", StageSpeakerName = "COMMANDER ALDRIC", StageSpeakerTitle = "Delta Vanguard", StageSpeakerPortrait = UnitType.Footman, StageSpeakerFaction = FactionId.Player, StageDialogue = "The border watch stands with us again! Cross the delta fords and topple Kael's Keep!", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = CrownM2Mask, MaxKeepTierAllowed = 1,
                EnemyAllowedBuildingsMask = CrownM2Mask, EnemyMaxKeepTierAllowed = 1,
                MaxNeutralCamps = 4, CampBossPool = CampsT1Ground, CampEscortPool = EscortsT1Ground,
                UnlockCallout = "NEW UNLOCKS: Archery Range (Longbowman), Watchtower (Defense)",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Aldric, Faction = FactionId.Player, BaseType = UnitType.Footman, Name = "Cmdr. Aldric", Level = 1, OffsetX = 115f, OffsetY = -35f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "COMMANDER ALDRIC", SpeakerTitle = "Vanguard of the Iron Crown", PortraitUnit = UnitType.Templar, SpeakerFaction = FactionId.Player, VoiceId = "cine_aldric_m1_intro", MinDurationSec = 5.70f, Dialogue = "River crossings ahead! Rally the militia and break Kael's traitors at Twin Fords!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 38.0f, SpeakerName = "DREADLORD KAEL", SpeakerTitle = "Usurper of the Crimson Banner", PortraitUnit = UnitType.KnightRider, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_kael_m1_taunt", MinDurationSec = 6.60f, FocusEnemyBase = true, Dialogue = "Brave little marshal... cling to your crumbling crown while you still breathe." },
                    new CampaignCutsceneBeat { TriggerTimeSec = 78.0f, SpeakerName = "COMMANDER ALDRIC", SpeakerTitle = "Vanguard of the Iron Crown", PortraitUnit = UnitType.Footman, SpeakerFaction = FactionId.Player, VoiceId = "cine_aldric_m2_press", MinDurationSec = 4.72f, Dialogue = "Their line bends! Press the crossings with Longbowmen and shatter Kael's Keep!" }
                }
            },
            new()
            {
                Id = 3, Code = "M3", ActLabel = "ACT I  •  THE SHATTERED CROWN",
                Title = "Hold the Iron Pass", CampaignArc = "IronCrown",
                StoryPrologue = "Furious at his loss at the fords, Dreadlord Kael hurls his finest siege column against the narrow Iron Pass. If the pass falls, Valenreach's capital stands undefended.",
                Briefing = "A siege army marches on the highland pass! Fortify your Keep with Watchtowers, Blacksmith upgrades, and Cavalry until reinforcements arrive.",
                VictoryEpilogue = "At dawn the royal horns echo through the mist and Kael withdraws. Before cheers can fade, a blinding violet star tears across the northern sky.",
                Objective = "Survive for 3:00",
                StartTransmission = "Cmdr. Aldric: Man the Watchtowers! Hold the line for three minutes!",
                NarratorVoiceId = "brief_m3",
                PortraitUnit = UnitType.KnightRider,
                GoalKind = MissionGoalKind.SurviveTimer, GoalTimerSeconds = 180f,
                Preset = MapPreset.BastionHighlands, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.IronCrown,
                StartTimber = 380, StartOre = 400, StartKeepTier = 2,
                BonusForgeAndCavalry = true, Seed = 2200,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Hold the Bastion", Objective = "Survive for 3:00", GoalKind = MissionGoalKind.SurviveTimer, GoalTimerSeconds = 180f, StageBannerText = "STAGE 1/1: HOLD THE HIGHLAND BASTION", OnStartSpawnAction = "SPAWN_ROGUE_RAID", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = CrownM3Mask, MaxKeepTierAllowed = 2,
                EnemyAllowedBuildingsMask = CrownM3Mask, EnemyMaxKeepTierAllowed = 2,
                MaxNeutralCamps = 5, CampBossPool = CampsT2Ground, CampEscortPool = EscortsT2Mixed,
                UnlockCallout = "NEW UNLOCKS: Stables (Cavalry & Griffins), Blacksmith, Bulwark & Stronghold T2",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Aldric, Faction = FactionId.Player, BaseType = UnitType.Templar, Name = "Cmdr. Aldric", Level = 2, OffsetX = 115f, OffsetY = -35f },
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Bram, Faction = FactionId.Player, BaseType = UnitType.KnightRider, Name = "Marshal Bram", Level = 2, OffsetX = 140f, OffsetY = 25f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "COMMANDER ALDRIC", SpeakerTitle = "Vanguard of the Iron Crown", PortraitUnit = UnitType.Templar, SpeakerFaction = FactionId.Player, VoiceId = "cine_aldric_m2_hold", MinDurationSec = 5.40f, Dialogue = "Hold the Iron Pass! Raise Watchtowers and wheel out our new Stables and Forges!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 70.0f, SpeakerName = "DREADLORD KAEL", SpeakerTitle = "Usurper of the Crimson Banner", PortraitUnit = UnitType.KnightRider, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_kael_m2_taunt", MinDurationSec = 9.70f, FocusEnemyBase = true, Dialogue = "Another pass, another doomed garrison. My riders will burn your forges by dusk!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 138.0f, SpeakerName = "MARSHAL BRAM", SpeakerTitle = "Highland Relief Column", PortraitUnit = UnitType.KnightRider, SpeakerFaction = FactionId.Player, VoiceId = "cine_bram_m3_dawn", MinDurationSec = 6.22f, Dialogue = "Dawn breaks over the pass! Royal Bulwarks are riding in — hold steady, brothers!" }
                }
            },
            new()
            {
                Id = 4, Code = "M4", ActLabel = "ACT II  •  THE VIOLET STARFALL",
                Title = "First Contact — The Overhive", CampaignArc = "IronCrown",
                StoryPrologue = "The fallen star was no comet. The Sunken Citadel now writhes beneath violet Bio-Creep, bleeding obsidian spires, and clicking alien beasts that swallow steel and flesh alike.",
                Briefing = "An alien bio-meteor has taken root in the Sunken Citadel. Purge the living Overhive before its swarm overwhelms the realm.",
                VictoryEpilogue = "The basin spire collapses in emerald ash, but Archmage Lyra discovers the creature was pulsing in rhythm with the ancient Sunforged Relics.",
                Objective = "Destroy the Xeno Overhive",
                StartTransmission = "Herald: My lord, strange violet spires burst from the basin!",
                NarratorVoiceId = "brief_m4",
                PortraitUnit = UnitType.Templar,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.SunkenCitadel, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 380, StartOre = 400, StartKeepTier = 2,
                BonusForgeAndCavalry = true, EnemyBonusOre = 40, Seed = 2303,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Break the Bio-Wards", Objective = "Shatter 2 Ward Pylons shielding the Overhive", GoalKind = MissionGoalKind.BreakWards, GoalTargetCount = 2, StageBannerText = "STAGE 1/2: SHATTER THE 2 WARD PYLONS", OnStartSpawnAction = "SPAWN_WARD_PYLONS_2", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Purge the Overhive", Objective = "Destroy the Xeno Overhive", GoalKind = MissionGoalKind.DestroyStronghold, StageBannerText = "STAGE 2/2: SHIELD DOWN — PURGE THE OVERHIVE!", StageSpeakerName = "ARCHMAGE LYRA", StageSpeakerTitle = "Keeper of the Sun-Seal", StageSpeakerPortrait = UnitType.Spellbow, StageSpeakerFaction = FactionId.Player, StageDialogue = "The bio-ward shatters! Their Overhive stands naked — strike now before it regenerates!", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = CrownM4Mask, MaxKeepTierAllowed = 2,
                EnemyAllowedBuildingsMask = XenoX3Mask, EnemyMaxKeepTierAllowed = 2,
                MaxNeutralCamps = 5, CampBossPool = CampsT2Ground, CampEscortPool = EscortsT2Mixed,
                UnlockCallout = "NEW UNLOCKS: Arcane Sanctum (Sunpriests, Dawnblades & Starweavers)",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Aldric, Faction = FactionId.Player, BaseType = UnitType.Templar, Name = "Cmdr. Aldric", Level = 3, OffsetX = 115f, OffsetY = -35f },
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Lyra, Faction = FactionId.Player, BaseType = UnitType.Spellbow, Name = "Archmage Lyra", Level = 2, OffsetX = 135f, OffsetY = 25f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "ARCHMAGE LYRA", SpeakerTitle = "Keeper of the Sun-Seal", PortraitUnit = UnitType.Spellbow, SpeakerFaction = FactionId.Player, VoiceId = "cine_lyra_m3_contact", MinDurationSec = 7.50f, Dialogue = "By the Sun-Seal... that fallen star is alive! Summon the Arcane Sanctum at once!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 45.0f, SpeakerName = "ELDER KRAX'THUL", SpeakerTitle = "Synapse Lord of the Overhive", PortraitUnit = UnitType.Cerebrate, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_kraxthul_m3_root", MinDurationSec = 9.28f, FocusEnemyBase = true, SpawnAction = "M3_FLANK_SWARM", Dialogue = "Our meteor has taken root. Morph the Drones. Spread the living creep across their rivers." },
                    new CampaignCutsceneBeat { TriggerTimeSec = 88.0f, SpeakerName = "COMMANDER ALDRIC", SpeakerTitle = "Vanguard of the Iron Crown", PortraitUnit = UnitType.Templar, SpeakerFaction = FactionId.Player, VoiceId = "cine_aldric_m4_sanctum", MinDurationSec = 5.55f, Dialogue = "Cross-train Dawnblades and Starweavers at the Sanctum — burn this Overhive to ash!" }
                }
            },
            new()
            {
                Id = 5, Code = "M5", ActLabel = "ACT II  •  THE VIOLET STARFALL",
                Title = "Relics of the Ancients", CampaignArc = "IronCrown",
                StoryPrologue = "Three of the six Sunforged Relics rest in ruined highland shrines. Should the Xeno Apex Will absorb their resonance, it will awaken broods across every province.",
                Briefing = "Three sacred relics lie guarded in the highlands. Lead your Champion Hero and claim all three before the Hive consumes them.",
                VictoryEpilogue = "The recovered Relics blaze in royal silver once more. Their light reveals Dreadlord Kael's betrayal—the Sixth Seal was broken by a human hand.",
                Objective = "Collect 3 Ancient Relics",
                StartTransmission = "Archmage Lyra: Ascend a Hero and recover the three lost Relics!",
                NarratorVoiceId = "brief_m5",
                PortraitUnit = UnitType.Spellbow,
                GoalKind = MissionGoalKind.CollectRelics, GoalTargetCount = 3,
                Preset = MapPreset.SunkenRuinsCrossroads, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 460, StartOre = 540, StartKeepTier = 2,
                BonusRelicSquad = true, Seed = 2404,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Claim Sunforged Relics", Objective = "Collect 3 Ancient Relics", GoalKind = MissionGoalKind.CollectRelics, GoalTargetCount = 3, StageBannerText = "STAGE 1/2: COLLECT 3 SUNFORGED RELICS", OnStartSpawnAction = "SPAWN_ROGUE_VANGUARD", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Slay Vex'ara", Objective = "Defeat Brood Matriarch Vex'ara", GoalKind = MissionGoalKind.SlayBosses, GoalTargetCount = 1, StageBannerText = "STAGE 2/2: VEX'ARA ENTERS — SLAY HER!", StageSpeakerName = "VEX'ARA", StageSpeakerTitle = "Brood Matriarch", StageSpeakerPortrait = UnitType.Ravager, StageSpeakerFaction = FactionId.Enemy, StageDialogue = "Those glowing stones belong to the Apex Will! I will tear them from your broken hands!", OnStartSpawnAction = "SPAWN_BOSS_VEXARA", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = CrownM5Mask, MaxKeepTierAllowed = 2,
                EnemyAllowedBuildingsMask = XenoX4Mask, EnemyMaxKeepTierAllowed = 2,
                MaxNeutralCamps = 6, CampBossPool = CampsT2Ground, CampEscortPool = EscortsT2Mixed,
                UnlockCallout = "NEW UNLOCKS: Altar of Lords (Hero Ascension & Revival)",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Lyra, Faction = FactionId.Player, BaseType = UnitType.Spellbow, Name = "Archmage Lyra", Level = 3, OffsetX = 125f, OffsetY = -20f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "ARCHMAGE LYRA", SpeakerTitle = "Keeper of the Sun-Seal", PortraitUnit = UnitType.Spellbow, SpeakerFaction = FactionId.Player, VoiceId = "cine_lyra_m4_seal", MinDurationSec = 6.70f, Dialogue = "The Sunforged Relics are humming in resonance. Recover all three before the Hive claims them!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 42.0f, SpeakerName = "DREADLORD KAEL", SpeakerTitle = "Breaker of the Sixth Seal", PortraitUnit = UnitType.KnightRider, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_kael_m4_twist", MinDurationSec = 9.30f, FocusMidMap = true, Dialogue = "Fools! I shattered the Sixth Seal atop the Caldera! The stars answered my call!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 78.0f, SpeakerName = "ARCHMAGE LYRA", SpeakerTitle = "Keeper of the Sun-Seal", PortraitUnit = UnitType.Spellbow, SpeakerFaction = FactionId.Player, VoiceId = "cine_lyra_m5_relic", MinDurationSec = 7.33f, Dialogue = "Traitors and alien broods alike shall answer to the Sun-Seal! Claim the last Relic!" }
                }
            },
            new()
            {
                Id = 6, Code = "M6", ActLabel = "ACT III  •  WAR OF TWO WORLDS",
                Title = "Purge the Spore Nests", CampaignArc = "IronCrown",
                StoryPrologue = "Across the Shattered Archipelago, corrosive acid rains from three entrenched Xeno Spore Nests. Marshal Bram wheels his newest Ironbolt Ballistas, Trebuchets, and Alchemist Sappers onto the ridge.",
                Briefing = "Corrosive acid rains from three entrenched Xeno Spore Nests. Lead your cavalry, sappers, and siege engines to raze every nest!",
                VictoryEpilogue = "Smoldering craters mark where the nests once breathed. Yet far overhead, winged silhouettes blot out the twilight sun.",
                Objective = "Destroy 3 Xeno Spore Nests",
                StartTransmission = "Marshal Bram: Bring down those three Spore Nests before they drown us in acid!",
                NarratorVoiceId = "brief_m6",
                PortraitUnit = UnitType.Ballista,
                GoalKind = MissionGoalKind.DestroyStructures, GoalTargetCount = 3, GoalTargetBuilding = BuildingType.SporeNest,
                Preset = MapPreset.ShatteredArchipelago, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 580, StartOre = 620, StartKeepTier = 2,
                BonusForgeAndCavalry = true, Seed = 2504,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Purge Spore Nests", Objective = "Destroy 3 Xeno Spore Nests", GoalKind = MissionGoalKind.DestroyStructures, GoalTargetCount = 3, GoalTargetBuilding = BuildingType.SporeNest, StageBannerText = "STAGE 1/2: RAZE 3 SPORE NESTS", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Clear the Archipelago", Objective = "Destroy the Xeno Overhive", GoalKind = MissionGoalKind.DestroyStronghold, StageBannerText = "STAGE 2/2: GRIFFINS INBOUND — CRUSH THE HIVE!", StageSpeakerName = "MARSHAL BRAM", StageSpeakerTitle = "Master of Siegecraft", StageSpeakerPortrait = UnitType.GryphonRider, StageSpeakerFaction = FactionId.Player, StageDialogue = "Spore nests down! Skyclaw Griffins are sweeping the causeways — finish their Overhive!", OnStartSpawnAction = "M6_GRIFFINS", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = CrownM6Mask, MaxKeepTierAllowed = 2,
                EnemyAllowedBuildingsMask = XenoX4Mask, EnemyMaxKeepTierAllowed = 2,
                MaxNeutralCamps = 6, CampBossPool = CampsT2Plus, CampEscortPool = EscortsT2Mixed,
                UnlockCallout = "NEW UNLOCKS: Siege Foundry (Sappers & Trebuchets)",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Bram, Faction = FactionId.Player, BaseType = UnitType.KnightRider, Name = "Marshal Bram", Level = 4, OffsetX = 125f, OffsetY = -18f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "MARSHAL BRAM", SpeakerTitle = "Master of Siegecraft", PortraitUnit = UnitType.KnightRider, SpeakerFaction = FactionId.Player, VoiceId = "cine_bram_m5_siege", MinDurationSec = 7.60f, Dialogue = "Let those acid nests spit all they like. Roll out the Siege Foundry and crack their shells!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 42.0f, SpeakerName = "MARSHAL BRAM", SpeakerTitle = "Master of Siegecraft", PortraitUnit = UnitType.KnightRider, SpeakerFaction = FactionId.Player, VoiceId = "cine_bram_m5_charge", MinDurationSec = 5.70f, FocusEnemyBase = true, SpawnAction = "M5_VEXARA_AMBUSH", Dialogue = "Watch the flank! A Brood Matriarch crawls from the mire — load heavy boulders!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 52.0f, SpeakerName = "VEX'ARA", SpeakerTitle = "Brood Matriarch", PortraitUnit = UnitType.Ravager, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_vexara_m6_banter", MinDurationSec = 11.56f, Dialogue = "Your wooden wheels creak in fear, mortal! My acid will melt your cannons to slag!" }
                }
            },
            new()
            {
                Id = 7, Code = "M7", ActLabel = "ACT III  •  WAR OF TWO WORLDS",
                Title = "Wings Over Dragonspire", CampaignArc = "IronCrown",
                StoryPrologue = "Vesperwing clouds swarm above the river valleys. Desperate, the Iron Crown unchains the ancient Emberwyrm Dragons and Skyclaw Griffins of Wyrmspire to rule the burning sky.",
                Briefing = "The skies burn above the twin continents! Deploy Emberwyrm Dragons and Skyclaw Griffins to seize two Strait Relays and banish Elder Krax'thul.",
                VictoryEpilogue = "With the skies reclaimed in fire and thunder, only one lair remains—the volcanic cradle where both King Varion's crown and the Apex Will wait.",
                Objective = "Seize 2 Relays & Slay Krax'thul",
                StartTransmission = "Wyrmrider: The skies belong to the Iron Crown! Loose the Dragons!",
                NarratorVoiceId = "brief_m7",
                PortraitUnit = UnitType.Dragon,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.TwinContinents, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 460, StartOre = 500, StartKeepTier = 2,
                EnemyBonusTimber = 280, EnemyBonusOre = 320,
                BonusAirArmada = true, Seed = 2604,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Seize Strait Relays", Objective = "Capture 2 Starwarden Relays", GoalKind = MissionGoalKind.CaptureRelays, GoalTargetCount = 2, StageBannerText = "STAGE 1/2: CAPTURE 2 STRAIT RELAYS", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Banish Elder Krax'thul", Objective = "Eliminate Elder Krax'thul", GoalKind = MissionGoalKind.SlayBosses, GoalTargetCount = 1, StageBannerText = "STAGE 2/2: KRAX'THUL AWAKENS — SLAY IT!", StageSpeakerName = "ELDER KRAX'THUL", StageSpeakerTitle = "Synapse Lord", StageSpeakerPortrait = UnitType.Cerebrate, StageSpeakerFaction = FactionId.Enemy, StageDialogue = "You steal our relays across the great strait? Come then — witness the fury of the Apex Will!", OnStartSpawnAction = "SPAWN_BOSS_KRAXTHUL", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = CrownM7Mask, MaxKeepTierAllowed = 3,
                EnemyAllowedBuildingsMask = ulong.MaxValue, EnemyMaxKeepTierAllowed = 3,
                MaxNeutralCamps = 6, CampBossPool = CampsEndgame, CampEscortPool = EscortsT2Mixed,
                UnlockCallout = "NEW UNLOCKS: Wyrmspire (Emberwyrm Dragons & Volcanic Scales), Citadel T3",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Aldric, Faction = FactionId.Player, BaseType = UnitType.Templar, Name = "Cmdr. Aldric", Level = 5, OffsetX = 115f, OffsetY = -30f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "COMMANDER ALDRIC", SpeakerTitle = "Vanguard of the Iron Crown", PortraitUnit = UnitType.Dragon, SpeakerFaction = FactionId.Player, VoiceId = "cine_aldric_m6_wings", MinDurationSec = 8.40f, Dialogue = "The sky darkens with alien wings! Unchain Wyrmspire — let dragonfire cleanse the clouds!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 34.0f, SpeakerName = "COMMANDER ALDRIC", SpeakerTitle = "Sky Reinforcements", PortraitUnit = UnitType.GryphonRider, SpeakerFaction = FactionId.Player, VoiceId = "cine_aldric_m6_reinforce", MinDurationSec = 4.90f, SpawnAction = "M6_GRIFFINS", Dialogue = "Skyclaw Griffins swoop from Dragonspire! Press the attack!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 46.0f, SpeakerName = "VEX'ARA", SpeakerTitle = "Brood Matriarch", PortraitUnit = UnitType.Mutalisk, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_vexara_m7_banter", MinDurationSec = 11.48f, Dialogue = "Pretty wings of ash and bone! My Vesperwings will tear your dragons from the clouds!" }
                }
            },
            new()
            {
                Id = 8, Code = "M8", ActLabel = "FINALE  •  ASHES OF VALENREACH",
                Title = "Obsidian Caldera Finale", CampaignArc = "IronCrown",
                StoryPrologue = "Beneath storm-torn volcanic skies, the Apex Overhive coils around the sunken crater of the Shattered Crown. Infested Dreadlord Kael stands at the Apex Will's right hand as Valenreach gathers for its final reckoning.",
                Briefing = "Volcanic ash chokes the caldera rim! Free the trapped vanguard, shatter three bio-ward pylons, and purge the Apex Overhive forever.",
                VictoryEpilogue = "The Apex Overhive shatters into silence. Beneath cooled magma, the Iron Crown is forged anew—scarred by starfire, yet unbroken for another age.",
                Objective = "Purge the Apex Overhive",
                StartTransmission = "Cmdr. Aldric: One final strike atop the caldera! For the Iron Crown!",
                NarratorVoiceId = "brief_m8",
                PortraitUnit = UnitType.Champion,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.CalderaRing, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.IronCrown, EnemyRace = RaceId.XenoHive,
                StartTimber = 560, StartOre = 600, StartKeepTier = 3,
                EnemyBonusTimber = 240, EnemyBonusOre = 280,
                BonusFullTechEndgame = true, Seed = 2708,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Free the Vanguard", Objective = "Rescue the trapped vanguard", GoalKind = MissionGoalKind.RescueGarrisons, GoalTargetCount = 1, StageBannerText = "STAGE 1/3: RESCUE THE CALDERA VANGUARD", OnStartSpawnAction = "SPAWN_RESCUE_GARRISON_1", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Shatter Caldera Wards", Objective = "Destroy 3 Ward Pylons shielding the Overhive", GoalKind = MissionGoalKind.BreakWards, GoalTargetCount = 3, StageBannerText = "STAGE 2/3: SHATTER THE 3 WARD PYLONS", StageSpeakerName = "ARCHMAGE LYRA", StageSpeakerTitle = "Keeper of the Sun-Seal", StageSpeakerPortrait = UnitType.Spellbow, StageSpeakerFaction = FactionId.Player, StageDialogue = "The vanguard is free, Aldric! Three pulsing bio-pylons still shield the Apex Overhive — shatter them first!", OnStartSpawnAction = "SPAWN_WARD_PYLONS_3", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Purge the Apex Overhive", Objective = "Destroy the Apex Overhive", GoalKind = MissionGoalKind.DestroyStronghold, StageBannerText = "STAGE 3/3: WARD FALLEN — FOR VALENREACH!", StageSpeakerName = "COMMANDER ALDRIC", StageSpeakerTitle = "High Marshal of Valenreach", StageSpeakerPortrait = UnitType.Champion, StageSpeakerFaction = FactionId.Player, StageDialogue = "The caldera shield breaks! Sound every horn — Valenreach claims this crater today!", OnStartSpawnAction = "SPAWN_ALLY_REINFORCE", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = ulong.MaxValue, MaxKeepTierAllowed = 3,
                EnemyAllowedBuildingsMask = ulong.MaxValue, EnemyMaxKeepTierAllowed = 3,
                MaxNeutralCamps = 6, CampBossPool = CampsEndgame, CampEscortPool = EscortsT2Mixed,
                UnlockCallout = "FULL IRON CROWN ARSENAL UNLOCKED (All Tiers, Dragons & Siege)",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Aldric, Faction = FactionId.Player, BaseType = UnitType.Champion, Name = "Cmdr. Aldric", Level = 6, OffsetX = 115f, OffsetY = -42f },
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Lyra, Faction = FactionId.Player, BaseType = UnitType.Spellbow, Name = "Archmage Lyra", Level = 5, OffsetX = 135f, OffsetY = 0f },
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Bram, Faction = FactionId.Player, BaseType = UnitType.KnightRider, Name = "Marshal Bram", Level = 5, OffsetX = 115f, OffsetY = 42f },
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Kael, Faction = FactionId.Enemy, BaseType = UnitType.Ravager, Name = "Infested Kael", Level = 6, OffsetX = -110f, OffsetY = 65f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "COMMANDER ALDRIC", SpeakerTitle = "High Marshal of Valenreach", PortraitUnit = UnitType.Champion, SpeakerFaction = FactionId.Player, VoiceId = "cine_aldric_m7_finale", MinDurationSec = 6.90f, Dialogue = "Every banner of Valenreach stands beside us atop the Caldera. Strike for the Shattered Crown!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 40.0f, SpeakerName = "ARCHMAGE LYRA", SpeakerTitle = "Keeper of the Sun-Seal", PortraitUnit = UnitType.Spellbow, SpeakerFaction = FactionId.Player, VoiceId = "cine_lyra_m8_siege", MinDurationSec = 7.95f, Dialogue = "Bram's trebuchets are aligned and the Sun-Seal burns bright — shatter the Obsidian Overhive!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 102.0f, SpeakerName = "INFESTED KAEL", SpeakerTitle = "Herald of the Abyss", PortraitUnit = UnitType.Ravager, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_kael_m7_corrupted", MinDurationSec = 10.20f, FocusEnemyBase = true, SpawnAction = "M7_KRAXTHUL_FINALE", Dialogue = "Steel failed me... now the Overhive grants eternity! Kneel before the Abyss!" }
                }
            },

            // ---- XENO HIVE CAMPAIGN ARC (8 Missions: IDs 9..16) ----
            new()
            {
                Id = 9, Code = "X1", ActLabel = "BROOD ACT I  •  FIRST SPORE",
                Title = "First Hatching", CampaignArc = "XenoHive",
                StoryPrologue = "The meteor shell cracks open in silent river mist. A newborn Overhive hungers for ore and timber, teaching its first Drones to morph living flesh into an unstoppable swarm.",
                Briefing = "Learn the Hive: harvest with Drones, morph a Brood Pit & Spawning Pool, hatch Scythelings with Larva charges, and consume the frontier scout camp.",
                VictoryEpilogue = "The first wooden camp dissolves beneath glowing emerald acid. Now the true conquest of Twin Fords begins.",
                Objective = "Consume the Scout Outpost",
                StartTransmission = "Elder Krax'thul: Morph the Spawning Pool and expand the living creep!",
                NarratorVoiceId = "brief_x1",
                PortraitUnit = UnitType.Drone,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.TwinFords, Difficulty = SkirmishDifficulty.Squire,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 360, StartOre = 380, Seed = 2701,
                GentleStarterMission = true,
                AllowedBuildingsMask = XenoX1StarterMask, MaxKeepTierAllowed = 1,
                EnemyAllowedBuildingsMask = CrownM1StarterMask, EnemyMaxKeepTierAllowed = 1,
                MaxNeutralCamps = 3, CampBossPool = CampsXenoT1Starter, CampEscortPool = EscortsCrownT1Starter,
                StripEnemyStarterTowers = true,
                UnlockCallout = "HIVE BASICS: Brood Pit (Supply), Mycelium Vat (Drop-Off + Trickle), Spawning Pool (Scytheling & Bile Bomber)",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Kraxthul, Faction = FactionId.Player, BaseType = UnitType.Scytheling, Name = "Elder Krax'thul", Level = 1, OffsetX = 110f, OffsetY = -28f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 1.8f, SpeakerName = "ELDER KRAX'THUL", SpeakerTitle = "Voice of the Apex Will", PortraitUnit = UnitType.Cerebrate, SpeakerFaction = FactionId.Player, VoiceId = "cine_kraxthul_x1_hatch", MinDurationSec = 14.95f, Dialogue = "Awaken, little Drones. Morph the Spawning Pool, expand the living creep, and consume their weak outpost." },
                    new CampaignCutsceneBeat { TriggerTimeSec = 24.0f, SpeakerName = "HIVE MIND", SpeakerTitle = "Brood Instinct", PortraitUnit = UnitType.Drone, SpeakerFaction = FactionId.Player, VoiceId = "cine_hivemind_x1_creep", MinDurationSec = 10.86f, Dialogue = "Every living structure grows from a Drone and slowly heals itself atop Bio-Creep." },
                    new CampaignCutsceneBeat { TriggerTimeSec = 48.0f, SpeakerName = "ELDER KRAX'THUL", SpeakerTitle = "The Swarm Strikes", PortraitUnit = UnitType.Scytheling, SpeakerFaction = FactionId.Player, VoiceId = "cine_kraxthul_x1_larva", MinDurationSec = 9.93f, Dialogue = "Spend Larva charges to hatch twin Scythelings and overrun their wooden camp!" }
                }
            },
            new()
            {
                Id = 10, Code = "X2", ActLabel = "BROOD ACT I  •  THE STARFALL",
                Title = "Brood Awakening", CampaignArc = "XenoHive",
                StoryPrologue = "Across a thousand cold light-years, the psychic song of Valenreach's Relics drew our meteor home. Now the Overhive pulses alive in warm river mud, tasting frightened human steel.",
                Briefing = "Expand the Overhive with Spine Crawlers, shatter two Crown Watchtowers, and assimilate the Iron Crown Keep.",
                VictoryEpilogue = "The first borderland keep dissolves into nourishing Bio-Creep. The Apex Will expands its gaze toward the distant crusader armies.",
                Objective = "Assimilate the Iron Crown Keep",
                StartTransmission = "HIVE MIND: Spread the Bio-Creep. Devour the armored insects.",
                NarratorVoiceId = "brief_x2",
                PortraitUnit = UnitType.Scytheling,
                GoalKind = MissionGoalKind.DestroyStructures, GoalTargetCount = 2, GoalTargetBuilding = BuildingType.Watchtower,
                Preset = MapPreset.CrownBasin, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 360, StartOre = 380, BonusXenoOutpost = true, Seed = 2808,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Raze Crown Watchtowers", Objective = "Destroy 2 Watchtowers", GoalKind = MissionGoalKind.DestroyStructures, GoalTargetCount = 2, GoalTargetBuilding = BuildingType.Watchtower, StageBannerText = "STAGE 1/2: SHATTER 2 WATCHTOWERS", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Assimilate the Keep", Objective = "Assimilate the Iron Crown Keep", GoalKind = MissionGoalKind.DestroyStronghold, StageBannerText = "STAGE 2/2: DEVOUR THE KEEP!", StageSpeakerName = "ELDER KRAX'THUL", StageSpeakerTitle = "Voice of the Apex Will", StageSpeakerPortrait = UnitType.Cerebrate, StageSpeakerFaction = FactionId.Player, StageDialogue = "Their wooden towers splinter into ash! Flood the basin and assimilate the Iron Crown Keep!", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = XenoX2Mask, MaxKeepTierAllowed = 1,
                EnemyAllowedBuildingsMask = CrownM2Mask, EnemyMaxKeepTierAllowed = 1,
                MaxNeutralCamps = 4, CampBossPool = CampsT1Ground, CampEscortPool = EscortsT1Ground,
                UnlockCallout = "NEW UNLOCK: Spine Crawler (Living Bio-Defense Tower)",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Kraxthul, Faction = FactionId.Player, BaseType = UnitType.Scytheling, Name = "Elder Krax'thul", Level = 2, OffsetX = 115f, OffsetY = -30f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "ELDER KRAX'THUL", SpeakerTitle = "Voice of the Apex Will", PortraitUnit = UnitType.Cerebrate, SpeakerFaction = FactionId.Player, VoiceId = "cine_kraxthul_x1_awake", MinDurationSec = 12.42f, Dialogue = "The river valley warms beneath our roots. Morph fresh Spine Crawlers and swallow the Iron Crown garrison!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 42.0f, SpeakerName = "COMMANDER ALDRIC", SpeakerTitle = "Iron Crown Defender", PortraitUnit = UnitType.Templar, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_aldric_x1_blight", MinDurationSec = 3.90f, FocusEnemyBase = true, Dialogue = "River crossings ahead! Rally the militia and push back the alien blight!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 78.0f, SpeakerName = "ELDER KRAX'THUL", SpeakerTitle = "Voice of the Apex Will", PortraitUnit = UnitType.Scytheling, SpeakerFaction = FactionId.Player, VoiceId = "cine_kraxthul_x2_push", MinDurationSec = 12.02f, Dialogue = "Their wooden towers splinter beneath our Spine Crawlers. Flood the crossings and assimilate their Keep!" }
                }
            },
            new()
            {
                Id = 11, Code = "X3", ActLabel = "BROOD ACT I  •  THE STARFALL",
                Title = "Defend the Spawning Grounds", CampaignArc = "XenoHive",
                StoryPrologue = "Iron Crown lancers march on our vulnerable Spawning Grounds before the deeper brood chambers mature. Hide Spore Lurkers beneath the soil and bleed their ranks dry.",
                Briefing = "Break the Crown's sanctum wards on Shattered Highland and overrun their fortress.",
                VictoryEpilogue = "Their shattered lances carpet the violet earth. Deep inside the Overhive, the Elder Synapse Lord awakens with fresh hunger.",
                Objective = "Break Sanctum Wards & Keep",
                StartTransmission = "Vex'ara: Shatter the two Sanctum Ward Pylons and overrun their highland fortress!",
                NarratorVoiceId = "brief_x3",
                PortraitUnit = UnitType.SporeLurker,
                GoalKind = MissionGoalKind.BreakWards, GoalTargetCount = 2,
                Preset = MapPreset.ShatteredHighland, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 420, StartOre = 440, StartKeepTier = 2,
                BonusXenoOutpost = true, EnemyBonusTimber = 180, EnemyBonusOre = 200, Seed = 2909,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Break Sanctum Wards", Objective = "Shatter 2 Crown Ward Pylons", GoalKind = MissionGoalKind.BreakWards, GoalTargetCount = 2, StageBannerText = "STAGE 1/2: BREAK 2 SANCTUM PYLONS", OnStartSpawnAction = "SPAWN_WARD_PYLONS_2", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Consume the Highland Keep", Objective = "Destroy the Iron Crown Keep", GoalKind = MissionGoalKind.DestroyStronghold, StageBannerText = "STAGE 2/2: CONSUME THE KEEP!", StageSpeakerName = "VEX'ARA", StageSpeakerTitle = "Brood Matriarch", StageSpeakerPortrait = UnitType.Ravager, StageSpeakerFaction = FactionId.Player, StageDialogue = "Their sanctum wards crumble into dust! Swarm up the ridge and feast upon their Keep!", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = XenoX3Mask, MaxKeepTierAllowed = 2,
                EnemyAllowedBuildingsMask = CrownM3Mask, EnemyMaxKeepTierAllowed = 2,
                MaxNeutralCamps = 5, CampBossPool = CampsT2Ground, CampEscortPool = EscortsT2Mixed,
                UnlockCallout = "NEW UNLOCKS: Spore Nest (Spitter, Bio-Mantis & Lurker), Chitin Foundry (Chitin Charger & Bile Mortar), Void Stinger, Synapse Lord & Lair T2",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Vexara, Faction = FactionId.Player, BaseType = UnitType.Ravager, Name = "Vex'ara", Level = 2, OffsetX = 120f, OffsetY = -20f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "VEX'ARA", SpeakerTitle = "Brood Matriarch", PortraitUnit = UnitType.Ravager, SpeakerFaction = FactionId.Player, VoiceId = "cine_vexara_x2_ambush", MinDurationSec = 9.58f, Dialogue = "Armored prey approaches the Spawning Grounds. Burrow the Lurkers... let them bleed." },
                    new CampaignCutsceneBeat { TriggerTimeSec = 65.0f, SpeakerName = "DREADLORD KAEL", SpeakerTitle = "Secret Ally of the Rift", PortraitUnit = UnitType.KnightRider, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_kael_x2_ally", MinDurationSec = 9.10f, FocusMidMap = true, Dialogue = "You fight well, alien herald. Break their shields, and the Caldera seal opens for both of us!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 138.0f, SpeakerName = "VEX'ARA", SpeakerTitle = "Brood Matriarch", PortraitUnit = UnitType.Ravager, SpeakerFaction = FactionId.Player, VoiceId = "cine_vexara_x3_ravagers", MinDurationSec = 10.18f, Dialogue = "Fresh Apex Ravagers erupt from the Spawning Pool! Shred the final crusader wave!" }
                }
            },
            new()
            {
                Id = 12, Code = "X4", ActLabel = "BROOD ACT II  •  ASSIMILATION",
                Title = "Harvest of Relics", CampaignArc = "XenoHive",
                StoryPrologue = "The star-metal artifacts left by the Starwardens sing with familiar energy. Absorb three Sunforged Relics to fuse ancient magic directly into the Hive's chitinous genome.",
                Briefing = "Strange crystalline artifacts pulse with primal energy. Lead Elder Krax'thul and absorb all three Relics!",
                VictoryEpilogue = "Every spore now burns with relic-forged vigor. Stone walls will no longer stop the advancing Swarm.",
                Objective = "Absorb 3 Ancient Relics",
                StartTransmission = "Elder Synapse Lord: Claim the three crystals to evolve the swarm!",
                NarratorVoiceId = "brief_x4",
                PortraitUnit = UnitType.Cerebrate,
                GoalKind = MissionGoalKind.CollectRelics, GoalTargetCount = 3,
                Preset = MapPreset.EmeraldDelta, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 440, StartOre = 540, StartKeepTier = 2,
                EnemyBonusTimber = 140, EnemyBonusOre = 140,
                BonusXenoOutpost = true, Seed = 3012,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Harvest Sunforged Relics", Objective = "Absorb 3 Ancient Relics", GoalKind = MissionGoalKind.CollectRelics, GoalTargetCount = 3, StageBannerText = "STAGE 1/2: ABSORB 3 RELICS", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Overrun the Delta", Objective = "Destroy the Iron Crown Keep", GoalKind = MissionGoalKind.DestroyStronghold, StageBannerText = "STAGE 2/2: CONSUME THE DELTA KEEP!", StageSpeakerName = "ELDER KRAX'THUL", StageSpeakerTitle = "Voice of the Apex Will", StageSpeakerPortrait = UnitType.Cerebrate, StageSpeakerFaction = FactionId.Player, StageDialogue = "All three star-relics sing inside our blood! Swarm across the emerald channels and devour their Keep!", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = XenoX4Mask, MaxKeepTierAllowed = 2,
                EnemyAllowedBuildingsMask = CrownM4Mask, EnemyMaxKeepTierAllowed = 2,
                MaxNeutralCamps = 6, CampBossPool = CampsT2Ground, CampEscortPool = EscortsT2Mixed,
                UnlockCallout = "NEW UNLOCKS: Evolution Chamber (Bio-Upgrades) & Synapse Spire (Hero Altar, Regen & Haste Aura)",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Kraxthul, Faction = FactionId.Player, BaseType = UnitType.Cerebrate, Name = "Elder Krax'thul", Level = 3, OffsetX = 120f, OffsetY = -20f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "ELDER KRAX'THUL", SpeakerTitle = "Voice of the Apex Will", PortraitUnit = UnitType.Cerebrate, SpeakerFaction = FactionId.Player, VoiceId = "cine_kraxthul_x3_relics", MinDurationSec = 10.35f, Dialogue = "Their star-relics sing with ancient power. Absorb them into the Overhive genome." },
                    new CampaignCutsceneBeat { TriggerTimeSec = 55.0f, SpeakerName = "ARCHMAGE LYRA", SpeakerTitle = "Keeper of the Sun-Seal", PortraitUnit = UnitType.Spellbow, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_lyra_x3_stop", MinDurationSec = 6.30f, FocusMidMap = true, Dialogue = "The Sunforged Relics are humming in resonance. Stop the Hive before they claim them!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 88.0f, SpeakerName = "ELDER KRAX'THUL", SpeakerTitle = "Voice of the Apex Will", PortraitUnit = UnitType.Cerebrate, SpeakerFaction = FactionId.Player, VoiceId = "cine_kraxthul_x4_evo", MinDurationSec = 10.22f, Dialogue = "The crystal resonance strengthens our Evolution Chamber. Seize the final Sunforged Relic!" }
                }
            },
            new()
            {
                Id = 13, Code = "X5", ActLabel = "BROOD ACT II  •  ASSIMILATION",
                Title = "Shatter the Watchtowers", CampaignArc = "XenoHive",
                StoryPrologue = "Four fortified Watchtowers seal the approaches to the volcanic caldera. Unleash swollen Bile Bombers and burrowed Lurkers to drown their stone parapets in toxic acid.",
                Briefing = "Four fortified Iron Crown Watchtowers block our advance. Detonate Bile Bombers and bombard them with burrowed Spore Lurkers!",
                VictoryEpilogue = "The human defense line collapses into steaming rubble. Above the black caldera rim, the last Grand Citadel awaits consumption.",
                Objective = "Raze 4 Enemy Watchtowers",
                StartTransmission = "HIVE MIND: Unleash the Bile Bombers. Shatter their stone towers.",
                NarratorVoiceId = "brief_x5",
                PortraitUnit = UnitType.BileBomber,
                GoalKind = MissionGoalKind.DestroyStructures, GoalTargetCount = 4, GoalTargetBuilding = BuildingType.Watchtower,
                Preset = MapPreset.ShatteredArchipelago, Difficulty = SkirmishDifficulty.Lord,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 420, StartOre = 460, StartKeepTier = 2,
                EnemyBonusTimber = 200, EnemyBonusOre = 220,
                BonusXenoOutpost = true, Seed = 3112,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Raze Crown Watchtowers", Objective = "Raze 4 Enemy Watchtowers", GoalKind = MissionGoalKind.DestroyStructures, GoalTargetCount = 4, GoalTargetBuilding = BuildingType.Watchtower, StageBannerText = "STAGE 1/2: SHATTER 4 WATCHTOWERS", OnStartSpawnAction = "SPAWN_ROGUE_RAID", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Swarm the Archipelago", Objective = "Destroy the Iron Crown Keep", GoalKind = MissionGoalKind.DestroyStronghold, StageBannerText = "STAGE 2/2: DROWN THEIR CITADEL!", StageSpeakerName = "VEX'ARA", StageSpeakerTitle = "Brood Matriarch", StageSpeakerPortrait = UnitType.Ravager, StageSpeakerFaction = FactionId.Player, StageDialogue = "Every watchtower lies drowned in acid! Surge across the stone causeways — leave nothing standing!", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = XenoX5Mask, MaxKeepTierAllowed = 2,
                EnemyAllowedBuildingsMask = CrownM6Mask, EnemyMaxKeepTierAllowed = 2,
                MaxNeutralCamps = 6, CampBossPool = CampsT2PlusAir, CampEscortPool = EscortsT2Mixed,
                UnlockCallout = "NEW UNLOCKS: Bio-Spire (Vesperwing & Void Shrieker Sonic AA) & Spore Cannon (Anti-Air)",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Vexara, Faction = FactionId.Player, BaseType = UnitType.Ravager, Name = "Vex'ara", Level = 4, OffsetX = 120f, OffsetY = -18f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "VEX'ARA", SpeakerTitle = "Brood Matriarch", PortraitUnit = UnitType.Ravager, SpeakerFaction = FactionId.Player, VoiceId = "cine_vexara_x4_towers", MinDurationSec = 10.69f, Dialogue = "Stone towers guard the volcanic road. Unleash Bile Bombers and darken the sky with Vesperwings!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 38.0f, SpeakerName = "VEX'ARA", SpeakerTitle = "Assault Brood Drop", PortraitUnit = UnitType.BileBomber, SpeakerFaction = FactionId.Player, VoiceId = "cine_vexara_x4_drop", MinDurationSec = 7.29f, SpawnAction = "X4_BILE_DROP", Dialogue = "Fresh Bile Bombers burst from the subterranean tunnels! Shatter their parapets!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 52.0f, SpeakerName = "MARSHAL BRAM", SpeakerTitle = "Bastion Defender", PortraitUnit = UnitType.Ballista, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_bram_x5_banter", MinDurationSec = 5.39f, Dialogue = "Hold the parapets, men! Do not let those bloated horrors reach the Watchtowers!" }
                }
            },
            new()
            {
                Id = 14, Code = "X6", ActLabel = "BROOD ACT II  •  CALDERA BREACH",
                Title = "Apex Dominion: Caldera", CampaignArc = "XenoHive",
                StoryPrologue = "All biomass converges atop the Obsidian Caldera. The Iron Crown's surviving dragons, knights, and champions make one final stand before their Citadel joins the eternal Hive.",
                Briefing = "Command the full Xeno Hive—including Spore Broodlords & Hive Leviathans—to hunt down Marshal Bram and consume the Caldera Citadel.",
                VictoryEpilogue = "The golden crown sinks beneath breathing purple creep. Valenreach falls silent—and the Apex Will turns its endless eyes toward the next star.",
                Objective = "Devour the Caldera Citadel",
                StartTransmission = "Vex'ara: Hunt down Marshal Bram, then devour the Caldera Citadel!",
                NarratorVoiceId = "brief_x6",
                PortraitUnit = UnitType.HiveLeviathan,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.ObsidianCaldera, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 540, StartOre = 600, StartKeepTier = 2,
                EnemyBonusTimber = 220, EnemyBonusOre = 240,
                BonusXenoOutpost = true, Seed = 3212,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Hunt Marshal Bram", Objective = "Eliminate Marshal Bram", GoalKind = MissionGoalKind.SlayBosses, GoalTargetCount = 1, StageBannerText = "STAGE 1/2: SLAY MARSHAL BRAM", OnStartSpawnAction = "SPAWN_BOSS_BRAM", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Devour the Caldera", Objective = "Devour the Caldera Citadel", GoalKind = MissionGoalKind.DestroyStronghold, StageBannerText = "STAGE 2/2: BRAM FALLEN — DEVOUR THE CITADEL!", StageSpeakerName = "VEX'ARA", StageSpeakerTitle = "Brood Matriarch", StageSpeakerPortrait = UnitType.Ravager, StageSpeakerFaction = FactionId.Player, StageDialogue = "Their siege-master falls! Without Bram's iron, the Caldera Citadel is fresh meat for our Leviathans!", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = ulong.MaxValue, MaxKeepTierAllowed = 3,
                EnemyAllowedBuildingsMask = ulong.MaxValue, EnemyMaxKeepTierAllowed = 3,
                MaxNeutralCamps = 6, CampBossPool = CampsEndgame, CampEscortPool = EscortsT2Mixed,
                UnlockCallout = "FULL XENO HIVE UNLOCKED: Abyssal Den (Brood Queens, Broodlords & Leviathans)",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Kraxthul, Faction = FactionId.Player, BaseType = UnitType.Cerebrate, Name = "Elder Krax'thul", Level = 6, OffsetX = 115f, OffsetY = -32f },
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Vexara, Faction = FactionId.Player, BaseType = UnitType.Ravager, Name = "Vex'ara", Level = 5, OffsetX = 135f, OffsetY = 24f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "ELDER KRAX'THUL", SpeakerTitle = "Voice of the Apex Will", PortraitUnit = UnitType.HiveLeviathan, SpeakerFaction = FactionId.Player, VoiceId = "cine_kraxthul_x5_dominion", MinDurationSec = 10.83f, Dialogue = "All biomass converges on the Caldera Citadel. Awaken the Leviathans — consume this world!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 36.0f, SpeakerName = "COMMANDER ALDRIC", SpeakerTitle = "Last Stand of the Crown", PortraitUnit = UnitType.Dragon, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_aldric_x5_dragons", MinDurationSec = 7.00f, FocusEnemyBase = true, SpawnAction = "X5_DRAGONS", Dialogue = "Every banner of Valenreach stands beside us atop the Caldera. Loose the Dragons!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 72.0f, SpeakerName = "VEX'ARA", SpeakerTitle = "Brood Matriarch", PortraitUnit = UnitType.BroodQueen, SpeakerFaction = FactionId.Player, VoiceId = "cine_vexara_x6_wyrms", MinDurationSec = 10.85f, Dialogue = "Their sky-wyrms bleed! Tear down their spires with Vesperwings and Brood Queens!" }
                }
            },
            new()
            {
                Id = 15, Code = "X7", ActLabel = "BROOD ACT III  •  ECLIPSE OF VALENREACH",
                Title = "Relays of the Shattered Sky", CampaignArc = "XenoHive",
                StoryPrologue = "Even as the Caldera fortress cracks, Archmage Lyra anchors a sky-ward network across three ancient Starwarden Relays. Sever the mortals' sightlines and bind the crystal network to the living Hive.",
                Briefing = "Hold the highland ridges and seize all 3 Starwarden Relays with your ground brood while holding off mounted Iron Crown counterattacks.",
                VictoryEpilogue = "Each crystalline obelisk pulses violent violet as bio-tendrils drink the Starwardens' light. Blinded across the clouds, Valenreach's final sky-citadel stands exposed.",
                Objective = "Capture 3 Starwarden Relays",
                StartTransmission = "Elder Krax'thul: Seize all three Starwarden Relays to blind the Iron Crown!",
                NarratorVoiceId = "brief_x7",
                PortraitUnit = UnitType.Mutalisk,
                GoalKind = MissionGoalKind.CaptureRelays, GoalTargetCount = 3,
                Preset = MapPreset.BastionHighlands, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 460, StartOre = 500, StartKeepTier = 3,
                EnemyBonusTimber = 400, EnemyBonusOre = 440,
                BonusXenoOutpost = true, Seed = 3312,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Seize Highland Relays", Objective = "Capture 3 Starwarden Relays", GoalKind = MissionGoalKind.CaptureRelays, GoalTargetCount = 3, StageBannerText = "STAGE 1/2: SEIZE ALL 3 RELAYS", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Hold the Network", Objective = "Hold all 3 Relays for 0:45", GoalKind = MissionGoalKind.HoldRelaysTimer, GoalTargetCount = 3, GoalTimerSeconds = 45f, StageBannerText = "STAGE 2/2: HOLD THE RELAYS (0:45)!", StageSpeakerName = "ELDER KRAX'THUL", StageSpeakerTitle = "Synapse Lord", StageSpeakerPortrait = UnitType.Cerebrate, StageSpeakerFaction = FactionId.Player, StageDialogue = "All three crystals hum beneath our creep. Hold the ridge until their sightlines burn away!", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = ulong.MaxValue, MaxKeepTierAllowed = 3,
                EnemyAllowedBuildingsMask = ulong.MaxValue, EnemyMaxKeepTierAllowed = 3,
                MaxNeutralCamps = 6, CampBossPool = CampsEndgame, CampEscortPool = EscortsT2Mixed,
                UnlockCallout = "APEX NETWORK: Capture & defend Starwarden Relays for vision + income!",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Kraxthul, Faction = FactionId.Player, BaseType = UnitType.Cerebrate, Name = "Elder Krax'thul", Level = 6, OffsetX = 115f, OffsetY = -30f },
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Vexara, Faction = FactionId.Player, BaseType = UnitType.Ravager, Name = "Vex'ara", Level = 5, OffsetX = 140f, OffsetY = 26f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "ELDER KRAX'THUL", SpeakerTitle = "Voice of the Apex Will", PortraitUnit = UnitType.Cerebrate, SpeakerFaction = FactionId.Player, VoiceId = "cine_kraxthul_x6_relays", MinDurationSec = 11.40f, Dialogue = "Three Starwarden Relays crown these cliffs. Bind them to our creep — and blind the Iron Crown forever!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 45.0f, SpeakerName = "ARCHMAGE LYRA", SpeakerTitle = "Warden of the Sky-Seal", PortraitUnit = UnitType.Spellbow, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_lyra_x6_counter", MinDurationSec = 5.19f, FocusMidMap = true, SpawnAction = "X6_RELAY_GUARD", Dialogue = "Do not let their spores touch the Starwarden crystals! Knights, retake the ridges!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 84.0f, SpeakerName = "VEX'ARA", SpeakerTitle = "Brood Matriarch", PortraitUnit = UnitType.Ravager, SpeakerFaction = FactionId.Player, VoiceId = "cine_vexara_x7_relays", MinDurationSec = 11.38f, Dialogue = "The crystal network pulses with our spore-song. Crush Lyra's riders and lock the final Relay!" }
                }
            },
            new()
            {
                Id = 16, Code = "X8", ActLabel = "BROOD FINALE  •  ECLIPSE OF VALENREACH",
                Title = "Eclipse of Valenreach", CampaignArc = "XenoHive",
                StoryPrologue = "Blinded and cornered atop the smoking rim of Obsidian Caldera, the surviving banners of the Five Houses unite beneath Commander Aldric for one final dawn. Let the Hive answer with an endless eclipse.",
                Briefing = "Wield the full might of the Xeno Hive to shatter three Citadel Ward Pylons, slay Grand Marshal Aldric, and bring the endless eclipse.",
                VictoryEpilogue = "Ash settles over silent marble spires wrapped in pulsing violet roots. The Starforged Crown is no more, and a thousand sleeping spores lift toward the stars.",
                Objective = "Destroy the High Crown Citadel",
                StartTransmission = "Vex'ara: Shatter the last bastion of Valenreach. Leave only the eclipse.",
                NarratorVoiceId = "brief_x8",
                PortraitUnit = UnitType.Broodlord,
                GoalKind = MissionGoalKind.DestroyStronghold,
                Preset = MapPreset.CalderaRing, Difficulty = SkirmishDifficulty.Forsaken,
                PlayerRace = RaceId.XenoHive, EnemyRace = RaceId.IronCrown,
                StartTimber = 520, StartOre = 560, StartKeepTier = 3,
                EnemyBonusTimber = 420, EnemyBonusOre = 480,
                BonusXenoOutpost = true, Seed = 3416,
                AllowEarlyStrongholdVictory = false,
                Stages = new[]
                {
                    new MissionStageSpec { Title = "Crack Citadel Wards", Objective = "Shatter 3 Ward Pylons shielding the Citadel", GoalKind = MissionGoalKind.BreakWards, GoalTargetCount = 3, StageBannerText = "STAGE 1/3: SHATTER THE 3 WARD PYLONS", OnStartSpawnAction = "SPAWN_WARD_PYLONS_3", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Slay Lord Aldric", Objective = "Eliminate Grand Marshal Aldric", GoalKind = MissionGoalKind.SlayBosses, GoalTargetCount = 1, StageBannerText = "STAGE 2/3: SLAY GRAND MARSHAL ALDRIC!", StageSpeakerName = "COMMANDER ALDRIC", StageSpeakerTitle = "Grand Marshal of Valenreach", StageSpeakerPortrait = UnitType.Templar, StageSpeakerFaction = FactionId.Enemy, StageDialogue = "You shattered our wards, monsters — then face Valenreach's High Marshal steel to claw!", OnStartSpawnAction = "SPAWN_BOSS_ALDRIC", AllowEarlyStrongholdVictory = false },
                    new MissionStageSpec { Title = "Endless Eclipse", Objective = "Destroy the High Crown Citadel", GoalKind = MissionGoalKind.DestroyStronghold, StageBannerText = "STAGE 3/3: SHATTER THE HIGH CROWN CITADEL!", StageSpeakerName = "ELDER KRAX'THUL", StageSpeakerTitle = "Voice of the Apex Will", StageSpeakerPortrait = UnitType.Cerebrate, StageSpeakerFaction = FactionId.Player, StageDialogue = "Their champion lies silenced in the ash. Tear down the High Crown Citadel — bring the endless eclipse!", AllowEarlyStrongholdVictory = true }
                },
                AllowedBuildingsMask = ulong.MaxValue, MaxKeepTierAllowed = 3,
                EnemyAllowedBuildingsMask = ulong.MaxValue, EnemyMaxKeepTierAllowed = 3,
                MaxNeutralCamps = 6, CampBossPool = CampsEndgame, CampEscortPool = EscortsT2Mixed,
                UnlockCallout = "FINAL ASSAULT: Full Tech, Dragons & Leviathans Clash at Caldera!",
                HeroSpawns = new[]
                {
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Kraxthul, Faction = FactionId.Player, BaseType = UnitType.Cerebrate, Name = "Elder Krax'thul", Level = 7, OffsetX = 115f, OffsetY = -32f },
                    new CampaignHeroSpawn { HeroId = CampaignHeroId.Vexara, Faction = FactionId.Player, BaseType = UnitType.Ravager, Name = "Vex'ara", Level = 6, OffsetX = 138f, OffsetY = 26f }
                },
                CutsceneBeats = new[]
                {
                    new CampaignCutsceneBeat { TriggerTimeSec = 2.0f, SpeakerName = "VEX'ARA", SpeakerTitle = "Brood Matriarch", PortraitUnit = UnitType.HiveLeviathan, SpeakerFaction = FactionId.Player, VoiceId = "cine_vexara_x7_eclipse", MinDurationSec = 11.78f, Dialogue = "The last mortal bastion burns beneath the ash cloud. Let our Leviathans crack the Citadel gates!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 40.0f, SpeakerName = "ELDER KRAX'THUL", SpeakerTitle = "Voice of the Apex Will", PortraitUnit = UnitType.Cerebrate, SpeakerFaction = FactionId.Player, VoiceId = "cine_kraxthul_x8_eclipse", MinDurationSec = 13.25f, Dialogue = "The Sun-Seal dims at last. Unleash Broodlords and Leviathans — let the Endless Eclipse begin!" },
                    new CampaignCutsceneBeat { TriggerTimeSec = 102.0f, SpeakerName = "COMMANDER ALDRIC", SpeakerTitle = "Grand Marshal of Valenreach", PortraitUnit = UnitType.Templar, SpeakerFaction = FactionId.Enemy, VoiceId = "cine_aldric_x7_laststand", MinDurationSec = 5.48f, FocusEnemyBase = true, SpawnAction = "X7_CROWN_ARMADA", Dialogue = "Hold the ramparts until the last blade breaks! For Valenreach — unleash everything!" }
                }
            }
        };

        public static MissionSpec? GetMission(int id)
        {
            for (int i = 0; i < Missions.Length; i++)
                if (Missions[i].Id == id) return Missions[i];
            return null;
        }

        public static CampaignSideQuest? GetSideQuest(int missionId) => missionId switch
        {
            1 => new CampaignSideQuest { Kind = SideQuestKind.VisitShrine, Title = "Visit the Waystone", Description = "Send Aldric or a Shieldguard to inspect the village shrine.", RewardSummary = "+2 Shieldguards, Tome of Wisdom & +90 Ore", RewardUnit = UnitType.Footman, RewardUnitCount = 2, RewardRelic = RelicKind.TomeOfWisdom, RewardOre = 90 },
            2 => new CampaignSideQuest { Kind = SideQuestKind.RescueScouts, Title = "Rescue Ford Watchers", Description = "Reach the ancient landmark along the river crossing.", RewardSummary = "+2 Shieldguards & +120 Ore", RewardUnit = UnitType.Footman, RewardUnitCount = 2, RewardOre = 120 },
            3 => new CampaignSideQuest { Kind = SideQuestKind.SlayBoss, Title = "Clear the Pass Golem", Description = "Defeat the ancient Forest Golem guarding the northern ridge.", RewardSummary = "Runeblade of Dawn & +150 Ore", TargetBossType = UnitType.ForestGolem, RewardRelic = RelicKind.RunebladeOfDawn, RewardOre = 150 },
            4 => new CampaignSideQuest { Kind = SideQuestKind.VisitShrine, Title = "Claim the Fury Brazier", Description = "Send a warrior to consecrate the Shrine of Fury.", RewardSummary = "+2 Longbowmen & +130 Ore", RewardUnit = UnitType.Archer, RewardUnitCount = 2, RewardOre = 130 },
            5 => new CampaignSideQuest { Kind = SideQuestKind.SlayBoss, Title = "Banish the Void Stalker", Description = "Hunt the rift beast prowling near the star-craters.", RewardSummary = "Crystal of Mana & +160 Ore", TargetBossType = UnitType.VoidStalker, RewardRelic = RelicKind.CrystalOfMana, RewardOre = 160 },
            6 => new CampaignSideQuest { Kind = SideQuestKind.RescueScouts, Title = "Relieve the Siege Engineers", Description = "Escort troops to the ruined outpost landmark.", RewardSummary = "+1 Ironbolt Ballista & +150 Ore", RewardUnit = UnitType.Ballista, RewardUnitCount = 1, RewardOre = 150 },
            7 => new CampaignSideQuest { Kind = SideQuestKind.SlayBoss, Title = "Slay the Ember Drake", Description = "Bring down the wild magma drake above the cloud peaks.", RewardSummary = "Boots of Swiftness & +180 Ore", TargetBossType = UnitType.EmberDrake, RewardRelic = RelicKind.BootsOfSwiftness, RewardOre = 180 },
            8 => new CampaignSideQuest { Kind = SideQuestKind.SlayBoss, Title = "Shatter the Bone Colossus", Description = "Topple the towering skeletal titan guarding the Caldera vault.", RewardSummary = "Horn of the Ancients & +220 Ore", TargetBossType = UnitType.BoneColossus, RewardRelic = RelicKind.HornOfTheAncients, RewardOre = 220 },
            9 => new CampaignSideQuest { Kind = SideQuestKind.VisitShrine, Title = "Feed on the First Well", Description = "Guide a Scytheling to taste the shallow forest spring.", RewardSummary = "+1 Scytheling, Tome of Wisdom & +90 Ore", RewardUnit = UnitType.Scytheling, RewardUnitCount = 1, RewardRelic = RelicKind.TomeOfWisdom, RewardOre = 90 },
            10 => new CampaignSideQuest { Kind = SideQuestKind.VisitShrine, Title = "Corrupt the Sacred Spring", Description = "Send brood warriors to claim the contested shrine.", RewardSummary = "+3 Scythelings & +120 Ore", RewardUnit = UnitType.Scytheling, RewardUnitCount = 3, RewardOre = 120 },
            11 => new CampaignSideQuest { Kind = SideQuestKind.SlayBoss, Title = "Devour the Moss Guardian", Description = "Harvest the biomass of the northern Forest Golem.", RewardSummary = "Void Symbiote Core & +150 Ore", TargetBossType = UnitType.ForestGolem, RewardRelic = RelicKind.VoidSymbioteCore, RewardOre = 150 },
            12 => new CampaignSideQuest { Kind = SideQuestKind.RescueScouts, Title = "Retrieve the Fallen Pod", Description = "Reach the cracked alien pod landmark.", RewardSummary = "+2 Acid Spitters & +140 Ore", RewardUnit = UnitType.AcidSpitter, RewardUnitCount = 2, RewardOre = 140 },
            13 => new CampaignSideQuest { Kind = SideQuestKind.SlayBoss, Title = "Consume the Void Stalker", Description = "Assimilate the rogue rift stalker lurking beyond the towers.", RewardSummary = "Cloak of Shadows & +175 Ore", TargetBossType = UnitType.VoidStalker, RewardRelic = RelicKind.CloakOfShadows, RewardOre = 175 },
            14 => new CampaignSideQuest { Kind = SideQuestKind.SlayBoss, Title = "Break the Caldera Titan", Description = "Crush the Bone Colossus guarding the final magma bridge.", RewardSummary = "+1 Hive Leviathan & +220 Ore", TargetBossType = UnitType.BoneColossus, RewardUnit = UnitType.HiveLeviathan, RewardUnitCount = 1, RewardOre = 220 },
            15 => new CampaignSideQuest { Kind = SideQuestKind.SlayBoss, Title = "Claim the Rift Phantom", Description = "Hunt down the Void Stalker haunting the relay ridges.", RewardSummary = "Crown of Valor & +190 Ore", TargetBossType = UnitType.VoidStalker, RewardRelic = RelicKind.CrownOfValor, RewardOre = 190 },
            16 => new CampaignSideQuest { Kind = SideQuestKind.SlayBoss, Title = "Assimilate the Caldera Sovereign", Description = "Shatter the Bone Colossus standing before the final Citadel gate.", RewardSummary = "+1 Hive Leviathan & +260 Ore", TargetBossType = UnitType.BoneColossus, RewardUnit = UnitType.HiveLeviathan, RewardUnitCount = 1, RewardOre = 260 },
            _ => null
        };
    }
}
