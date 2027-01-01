using System;

namespace ForsakenLords.Core
{
    public readonly struct Vec2 : IEquatable<Vec2>
    {
        public readonly float X;
        public readonly float Y;

        public static readonly Vec2 Zero = new(0f, 0f);

        public Vec2(float x, float y) { X = x; Y = y; }

        public float LengthSquared() => X * X + Y * Y;
        public float Length() => MathF.Sqrt(LengthSquared());

        public Vec2 Normalized()
        {
            float len = Length();
            return len > 1e-5f ? new Vec2(X / len, Y / len) : Zero;
        }

        public static float Distance(Vec2 a, Vec2 b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        public static float DistanceSquared(Vec2 a, Vec2 b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        public static Vec2 Lerp(Vec2 a, Vec2 b, float t) =>
            new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

        public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float s) => new(a.X * s, a.Y * s);
        public static Vec2 operator /(Vec2 a, float s) => new(a.X / s, a.Y / s);
        public static bool operator ==(Vec2 a, Vec2 b) => a.Equals(b);
        public static bool operator !=(Vec2 a, Vec2 b) => !a.Equals(b);

        public bool Equals(Vec2 other) => X.Equals(other.X) && Y.Equals(other.Y);
        public override bool Equals(object? obj) => obj is Vec2 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X:F1}, {Y:F1})";
    }

    public readonly struct Int2 : IEquatable<Int2>
    {
        public readonly int X;
        public readonly int Y;
        public Int2(int x, int y) { X = x; Y = y; }
        public static bool operator ==(Int2 a, Int2 b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Int2 a, Int2 b) => !(a == b);
        public bool Equals(Int2 other) => X == other.X && Y == other.Y;
        public override bool Equals(object? obj) => obj is Int2 i && Equals(i);
        public override int GetHashCode() => HashCode.Combine(X, Y);
    }

    public enum FactionId { Player = 0, Enemy = 1, Neutral = 2, Ally = 3, Rogue = 4 }
    public enum RaceId : byte { IronCrown = 0, XenoHive = 1 }
    public enum TileKind : byte { Grass = 0, Dirt = 1, Forest = 2, OreVein = 3, Water = 4, Stone = 5, Bridge = 6, Cliff = 7, Lava = 8 }
    public enum LandmarkKind : byte { Watermill = 0, RuinedCastle = 1, VarionStatue = 2, CrashedPod = 3, StarwardenObelisk = 4 }

    public readonly struct MapLandmark
    {
        public readonly LandmarkKind Kind;
        public readonly Vec2 Position;
        public MapLandmark(LandmarkKind kind, Vec2 position) { Kind = kind; Position = position; }
    }
    public enum FogState : byte { Unexplored = 0, Explored = 1, Visible = 2 }

    public enum UnitType
    {
        Peasant = 0,
        Footman = 1,
        Archer = 2,
        Acolyte = 3,
        Warden = 4,
        Templar = 5,
        Spellbow = 6,
        Champion = 7,
        KnightRider = 8,
        HorseArcher = 9,
        PaladinRider = 10,
        Ballista = 11,
        Dragon = 12,
        Berserker = 13,
        Crossbowman = 14,
        Warlock = 15,
        Catapult = 16,
        GryphonRider = 17,
        Drone = 18,
        Scytheling = 19,
        AcidSpitter = 20,
        Ravager = 21,
        Mutalisk = 22,
        Cerebrate = 23,
        BileBomber = 24,
        SporeLurker = 25,
        BroodQueen = 26,
        HiveLeviathan = 27,
        ForestGolem = 28,
        EmberDrake = 29,
        VoidStalker = 30,
        BoneColossus = 31,
        Sapper = 32,
        Broodlord = 33,
        DireWolf = 34,
        CrystalBasilisk = 35,
        MagmaBehemoth = 36,
        RoyalGuard = 37,
        VoidStinger = 38,
        CarapaceCharger = 39,
        PlasmaMantis = 40,
        ArtilleryBeetle = 41,
        WraithScreecher = 42
    }

    public enum TowerUpgradeMode : byte
    {
        None = 0,
        ArcaneFrost = 1,
        HeavyCannon = 2,
        VenomAcid = 3,
        BioPlasma = 4
    }

    public enum OfficerRank { Soldier = 0, Lieutenant = 1, Commander = 2 }
    public enum CombatStyle : byte { Melee = 0, Ranged = 1, Hybrid = 2 }
    public enum DamageType : byte { Normal = 0, Pierce = 1, Magic = 2, Siege = 3, Chaos = 4 }
    public enum ArmorType : byte { Unarmored = 0, Light = 1, Heavy = 2, Fortified = 3, Hero = 4 }
    public enum UpgradeKind : byte
    {
        None = 0,
        Weapons = 1,
        Armor = 2,
        ArcaneMastery = 3,
        SacredVigor = 4,
        FortifiedMasonry = 5,
        TimberAxes = 6,
        WarBarding = 7,
        DragonfireScale = 8,
        SiegeEngineering = 9,
        BattleTactics = 10,
        KeepTierUpgrade = 11
    }

    [Flags]
    public enum TrainingDiscipline : byte
    {
        None = 0,
        Combat = 1 << 0,
        Archery = 1 << 1,
        Arcane = 1 << 2,
        AllThree = Combat | Archery | Arcane
    }

    public enum LieutenantArchetype : byte
    {
        None = 0,
        VanguardCaptain = 1,
        RunebladeMarshal = 2,
        AstralRanger = 3,
        GrandChampionOfficer = 4,
        StormriderCaptain = 5
    }

    public enum WorkerDuty { Auto = 0, GatherTimber = 1, MineOre = 2, BuildAndRepair = 3 }
    public enum SquadOrderType { GuardCamp = 0, HoldZone = 1, HuntArea = 2, AttackTarget = 3 }
    public enum FormationKind : byte { Line = 0, Wedge = 1, Box = 2 }

    public enum CommanderDirective
    {
        DefendRealm = 0,
        CreepAndLevel = 1,
        ExpandAndFortify = 2,
        GrandAssault = 3
    }

    public enum HeroLineage
    {
        None = 0,
        Warlord = 1,
        Shadowstalker = 2,
        Archmage = 3,
        FolkSovereign = 4,
        ApexBehemoth = 5,
        VenomMatriarch = 6,
        BroodSovereign = 7,
        ElderCerebrate = 8
    }

    public enum RelicKind
    {
        VampiricFang = 0,
        BannerOfHaste = 1,
        AegisShard = 2,
        FrostbiteOrb = 3,
        CrownOfValor = 4,
        ChaliceOfRenewal = 5,
        TomeOfStrength = 6,
        TomeOfWisdom = 7,
        TomeOfFortitude = 8,
        BootsOfSwiftness = 9,
        CloakOfShadows = 10,
        RunebladeOfDawn = 11,
        VoidSymbioteCore = 12,
        CrystalOfMana = 13,
        HornOfTheAncients = 14,
        ScrollOfProtection = 15
    }

    public enum SkirmishDifficulty { Squire = 0, Lord = 1, Forsaken = 2 }
    public enum MapPreset
    {
        TwinFords = 0,
        ShatteredHighland = 1,
        CrownBasin = 2,
        ObsidianCaldera = 3,
        SunkenCitadel = 4,
        ShatteredArchipelago = 5,
        BastionHighlands = 6,
        TwinContinents = 7,
        SunkenRuinsCrossroads = 8,
        CalderaRing = 9,
        EmeraldDelta = 10
    }
    public enum ShrineKind : byte { HealingFountain = 0, MerchantCamp = 1, ShrineOfFury = 2 }
    public enum MerchantItemKind : byte { HealingSalve = 0, TownPortal = 1, OrbOfVenom = 2 }
    public enum MercenaryKind : byte { IroncladSellsword = 0, FrostbowOutrider = 1, PowderSapper = 2 }
    public enum HeroConsumableKind : byte { None = 0, HealingSalve = 1, TownPortal = 2, ScrollOfProtection = 3 }
    public enum HeroTalent : byte { None = 0, VanguardMight = 1, ArcaneSwiftness = 2, TitanResilience = 3, WarcallerAura = 4 }
    public enum CommanderDoctrine : byte { Default = 0, IronVanguard = 1, SkyAndSiege = 2, SwarmSurge = 3, ApexBrood = 4 }

    [Flags]
    public enum BattleMutator : byte
    {
        None = 0,
        BloodMoon = 1,
        RichVeins = 2,
        FoglessWar = 4,
        HeroicAwakening = 8,
        RapidSiege = 16,
        RelicStorm = 32,
        BountyFrenzy = 64
    }

    public enum SurvivalBlessingKind : byte
    {
        ForgeOfTitans = 0,
        AegisBastion = 1,
        GoldenTribute = 2,
        SwiftMarch = 3,
        ArcaneSurge = 4,
        EliteReinforcements = 5,
        VampiricFury = 6,
        BastionArtillery = 7,
        VanguardChampion = 8
    }

    public enum BuildingType
    {
        Keep = 0,
        Hovel = 1,
        LumberMill = 2,
        Barracks = 3,
        ArcheryRange = 4,
        ArcaneSanctum = 5,
        Watchtower = 6,
        Blacksmith = 7,
        AltarOfLords = 8,
        Stables = 9,
        DragonRoost = 10,
        SiegeWorkshop = 11,
        Overhive = 12,
        BroodPit = 13,
        SpawningPool = 14,
        SporeNest = 15,
        SpineCrawler = 16,
        BioSpire = 17,
        EvoChamber = 18,
        SporeCannon = 19,
        AbyssalDen = 20,
        ChitinFoundry = 21,
        SynapseSpire = 22,
        MyceliumExtractor = 23
    }

    public enum UnitState
    {
        Idle = 0, Moving = 1, Gathering = 2, ReturningResource = 3,
        Building = 4, EnteringTraining = 5, TrainingInside = 6,
        Combat = 7, Retreating = 8, Dead = 9
    }

    public enum ProjectileKind { Arrow = 0, ArcaneBolt = 1, HealOrb = 2, TowerBolt = 3, FrostBolt = 4, SiegeBolt = 5, DragonFire = 6, SunfireOrb = 7, Boulder = 8, ChainLightning = 9, AcidGlob = 10, BioGlaive = 11, CannonBall = 12, BioPlasma = 13 }
    public enum MatchStatus { Playing = 0, Victory = 1, Defeat = 2 }
    public enum WeatherKind { Clear = 0, Misty = 1, Rain = 2, Storm = 3 }
    public enum AlertCategory : byte { BaseBuilding = 0, Keep = 1, Expansion = 2, Workers = 3, Hero = 4, Army = 5 }
    public enum AiStrategyStyle : byte { Balanced = 0, Rush = 1, EcoExpand = 2, TechAirSiege = 3, Turtle = 4 }
    public enum AiCounterFocus : byte { None = 0, AntiAir = 1, AntiSwarm = 2, AntiArmor = 3, AntiTurret = 4 }
    public enum CampaignHeroId : byte { None = 0, Aldric = 1, Lyra = 2, Bram = 3, Kael = 4, Kraxthul = 5, Vexara = 6 }

    public enum SimEventKind
    {
        Damage = 0, Heal = 1, ResourceDeposit = 2, UnitEvolved = 3,
        BuildingComplete = 4, SquadOrder = 5, UnderAttack = 6,
        UnitDied = 7, MatchEnded = 8, UnitTrained = 9, Promoted = 10,
        HeroAscended = 11, HeroLevelUp = 12, HeroAbilityCast = 13,
        RelicCollected = 14, CommanderOrder = 15, UpgradeComplete = 16,
        AttackMelee = 17, AttackRanged = 18, AttackMagic = 19,
        GatherChop = 20, GatherMine = 21, BuildHammer = 22,
        BuildingDestroyed = 23, TowerFired = 24, OrderIssued = 25,
        CinematicLine = 26,
        ObjectiveUpdated = 27
    }

    public readonly struct SimEvent
    {
        public readonly SimEventKind Kind;
        public readonly Vec2 Position;
        public readonly FactionId Faction;
        public readonly float Value;
        public readonly string Text;

        public SimEvent(SimEventKind kind, Vec2 position, FactionId faction, float value = 0f, string text = "")
        {
            Kind = kind; Position = position; Faction = faction; Value = value; Text = text;
        }
    }

    public sealed class UnitSpec
    {
        public UnitType Type { get; init; }
        public string Name { get; init; } = "";
        public int Tier { get; init; } = 1;
        public float MaxHp { get; init; }
        public float AttackDamage { get; init; }
        public float Armor { get; init; }
        public float AttackRange { get; init; }
        public float AttackCooldown { get; init; }
        public float MoveSpeed { get; init; }
        public float Radius { get; init; }
        public float VisionTiles { get; init; }
        public int TrainCostOre { get; init; }
        public int TrainCostTimber { get; init; }
        public float TrainTime { get; init; }
        public int TimberCarry { get; init; }
        public int OreCarry { get; init; }
        public bool IsRanged { get; init; }
        public bool IsFlying { get; init; }
        public bool IsMounted { get; init; }
        public bool IsSiege { get; init; }
        public bool IsXeno { get; init; }
        public float SplashRadius { get; init; }
        public CombatStyle Style { get; init; } = CombatStyle.Melee;
        public bool CanHeal { get; init; }
        public bool AppliesSlow { get; init; }
        public float SelfRegen { get; init; }
        public float BuildingDamageMult { get; init; } = 1.0f;
        public float HealAmount { get; init; }
        public float HealRange { get; init; }
        public float HealCooldown { get; init; }
        public BuildingType? TrainedAt { get; init; }
        public UnitType? EvolvesFrom { get; init; }
    }

    public sealed class BuildingSpec
    {
        public BuildingType Type { get; init; }
        public string Name { get; init; } = "";
        public string ShortName { get; init; } = "";
        public int WidthTiles { get; init; }
        public int HeightTiles { get; init; }
        public float MaxHp { get; init; }
        public int CostTimber { get; init; }
        public int CostOre { get; init; }
        public float BuildTime { get; init; }
        public float VisionTiles { get; init; }
        public int PopBonus { get; init; }
        public bool IsDropOff { get; init; }
        public bool IsOrganic { get; init; }
        public float SelfRegen { get; init; }
        public UnitType? EvolvesTo { get; init; }
        public float AttackDamage { get; init; }
        public float AttackRange { get; init; }
        public float AttackCooldown { get; init; }
    }

    public static class GameCatalog
    {
        public const int LieutenantPromoteCostOre = 40;
        public const int CommanderPromoteCostOre = 80;
        public const int HeroAscendCostOre = 100;
        public const int MaxHeroesPerPlayer = 3;
        public const int MaxRelicsPerHero = 4;
        public const int MaxConsumablesPerHero = 2;
        public const float LieutenantHpMult = 1.35f;
        public const float LieutenantDamageMult = 1.20f;
        public const float CommanderHpMult = 1.45f;
        public const float CommanderDamageMult = 1.25f;
        public const float LieutenantAuraRadius = 185f;
        public const float LieutenantAuraArmorBonus = 0.12f;
        public const float LieutenantAuraSpeedMult = 1.09f;
        public const int MaxSquadMembers = 6;
        public const int MaxDojoQueue = 6;
        public const int MaxKeepQueue = 6;
        public const int DefaultAutoTrainTarget = 8;
        public const float DayCycleLength = 150f;
        public const int MaxUpgradeLevel = 3;
        public const int MaxBuildingMagicLevel = 2;

        public static readonly UnitSpec Peasant = new()
        {
            Type = UnitType.Peasant, Name = "Peasant", Tier = 0,
            MaxHp = 65f, AttackDamage = 6f, Armor = 0f, AttackRange = 24f, AttackCooldown = 1.15f,
            MoveSpeed = 100f, Radius = 10f, VisionTiles = 7f,
            TrainCostOre = 45, TrainCostTimber = 0, TrainTime = 5.0f,
            TimberCarry = 12, OreCarry = 12
        };

        public static readonly UnitSpec Footman = new()
        {
            Type = UnitType.Footman, Name = "Shieldguard", Tier = 1,
            MaxHp = 185f, AttackDamage = 16f, Armor = 4f, AttackRange = 28f, AttackCooldown = 1.0f,
            MoveSpeed = 104f, Radius = 12f, VisionTiles = 8f,
            TrainCostOre = 25, TrainCostTimber = 15, TrainTime = 4.5f,
            Style = CombatStyle.Melee,
            TrainedAt = BuildingType.Barracks, EvolvesFrom = UnitType.Peasant
        };

        public static readonly UnitSpec Archer = new()
        {
            Type = UnitType.Archer, Name = "Longbowman", Tier = 1,
            MaxHp = 120f, AttackDamage = 18f, Armor = 0f, AttackRange = 175f, AttackCooldown = 1.15f,
            MoveSpeed = 112f, Radius = 11f, VisionTiles = 10f,
            TrainCostOre = 30, TrainCostTimber = 30, TrainTime = 4.5f,
            IsRanged = true, Style = CombatStyle.Ranged,
            TrainedAt = BuildingType.ArcheryRange, EvolvesFrom = UnitType.Peasant
        };

        public static readonly UnitSpec Acolyte = new()
        {
            Type = UnitType.Acolyte, Name = "Sunpriest", Tier = 1,
            MaxHp = 110f, AttackDamage = 12f, Armor = 1f, AttackRange = 150f, AttackCooldown = 1.30f,
            MoveSpeed = 100f, Radius = 11f, VisionTiles = 9f,
            TrainCostOre = 45, TrainCostTimber = 25, TrainTime = 5.0f,
            IsRanged = true, Style = CombatStyle.Ranged, CanHeal = true, HealAmount = 22f, HealRange = 165f, HealCooldown = 2.0f,
            TrainedAt = BuildingType.ArcaneSanctum, EvolvesFrom = UnitType.Peasant
        };

        // Tier 2 Dojo Cross-Training Hybrids
        public static readonly UnitSpec Warden = new()
        {
            Type = UnitType.Warden, Name = "Bladewarden", Tier = 2,
            MaxHp = 230f, AttackDamage = 24f, Armor = 4f, AttackRange = 135f, AttackCooldown = 1.05f,
            MoveSpeed = 114f, Radius = 12f, VisionTiles = 10f,
            TrainCostOre = 55, TrainCostTimber = 30, TrainTime = 5.5f,
            IsRanged = true, Style = CombatStyle.Hybrid,
            TrainedAt = BuildingType.ArcheryRange, EvolvesFrom = UnitType.Footman
        };

        public static readonly UnitSpec Templar = new()
        {
            Type = UnitType.Templar, Name = "Dawnblade", Tier = 2,
            MaxHp = 265f, AttackDamage = 24f, Armor = 6f, AttackRange = 32f, AttackCooldown = 0.95f,
            MoveSpeed = 106f, Radius = 13f, VisionTiles = 9f,
            TrainCostOre = 65, TrainCostTimber = 25, TrainTime = 6.0f,
            IsRanged = false, Style = CombatStyle.Melee, CanHeal = true, HealAmount = 18f, HealRange = 130f, HealCooldown = 4.0f,
            SelfRegen = 4.5f, TrainedAt = BuildingType.ArcaneSanctum, EvolvesFrom = UnitType.Footman
        };

        public static readonly UnitSpec Spellbow = new()
        {
            Type = UnitType.Spellbow, Name = "Starweaver", Tier = 2,
            MaxHp = 140f, AttackDamage = 23f, Armor = 1f, AttackRange = 195f, AttackCooldown = 1.15f,
            MoveSpeed = 116f, Radius = 11f, VisionTiles = 11f,
            TrainCostOre = 60, TrainCostTimber = 30, TrainTime = 5.5f,
            IsRanged = true, Style = CombatStyle.Ranged, AppliesSlow = true,
            TrainedAt = BuildingType.ArcaneSanctum, EvolvesFrom = UnitType.Archer
        };

        public static readonly UnitSpec Champion = new()
        {
            Type = UnitType.Champion, Name = "Grand Archon", Tier = 3,
            MaxHp = 370f, AttackDamage = 34f, Armor = 7f, AttackRange = 175f, AttackCooldown = 1.05f,
            MoveSpeed = 108f, Radius = 14f, VisionTiles = 10.5f,
            TrainCostOre = 85, TrainCostTimber = 45, TrainTime = 6.5f,
            IsRanged = true, Style = CombatStyle.Hybrid, AppliesSlow = true, SelfRegen = 5.0f,
            BuildingDamageMult = 1.85f, TrainedAt = null, EvolvesFrom = null
        };

        // Mounted Cavalry Specialists (Warhorse Stables)
        public static readonly UnitSpec KnightRider = new()
        {
            Type = UnitType.KnightRider, Name = "Sunlance", Tier = 2,
            MaxHp = 285f, AttackDamage = 28f, Armor = 6f, AttackRange = 32f, AttackCooldown = 0.95f,
            MoveSpeed = 146f, Radius = 14f, VisionTiles = 9.5f,
            TrainCostOre = 60, TrainCostTimber = 45, TrainTime = 5.5f,
            IsMounted = true, Style = CombatStyle.Melee,
            TrainedAt = BuildingType.Stables, EvolvesFrom = UnitType.Footman
        };

        public static readonly UnitSpec HorseArcher = new()
        {
            Type = UnitType.HorseArcher, Name = "Windstrider", Tier = 2,
            MaxHp = 180f, AttackDamage = 22f, Armor = 2f, AttackRange = 192f, AttackCooldown = 0.95f,
            MoveSpeed = 154f, Radius = 13f, VisionTiles = 11f,
            TrainCostOre = 60, TrainCostTimber = 50, TrainTime = 5.5f,
            IsMounted = true, IsRanged = true, Style = CombatStyle.Ranged,
            TrainedAt = BuildingType.Stables, EvolvesFrom = UnitType.Archer
        };

        public static readonly UnitSpec PaladinRider = new()
        {
            Type = UnitType.PaladinRider, Name = "Dawnstrider", Tier = 2,
            MaxHp = 295f, AttackDamage = 25f, Armor = 6f, AttackRange = 32f, AttackCooldown = 0.98f,
            MoveSpeed = 142f, Radius = 14f, VisionTiles = 10f,
            TrainCostOre = 70, TrainCostTimber = 45, TrainTime = 6.0f,
            IsMounted = true, Style = CombatStyle.Melee, CanHeal = true, HealAmount = 24f, HealRange = 150f, HealCooldown = 3.5f,
            SelfRegen = 4.0f, TrainedAt = BuildingType.Stables, EvolvesFrom = UnitType.Acolyte
        };

        // Heavy Siege Engine (Blacksmith)
        public static readonly UnitSpec Ballista = new()
        {
            Type = UnitType.Ballista, Name = "Ironbolt Ballista", Tier = 2,
            MaxHp = 210f, AttackDamage = 36f, Armor = 3f, AttackRange = 268f, AttackCooldown = 2.45f,
            MoveSpeed = 72f, Radius = 15f, VisionTiles = 11f,
            TrainCostOre = 95, TrainCostTimber = 85, TrainTime = 9.0f,
            IsSiege = true, IsRanged = true, Style = CombatStyle.Ranged,
            BuildingDamageMult = 2.75f, SplashRadius = 36f,
            TrainedAt = BuildingType.Blacksmith, EvolvesFrom = null
        };

        // Airborne Dragon (Wyrmspire)
        public static readonly UnitSpec Dragon = new()
        {
            Type = UnitType.Dragon, Name = "Emberwyrm", Tier = 3,
            MaxHp = 440f, AttackDamage = 38f, Armor = 5f, AttackRange = 172f, AttackCooldown = 1.45f,
            MoveSpeed = 132f, Radius = 16f, VisionTiles = 12.5f,
            TrainCostOre = 145, TrainCostTimber = 110, TrainTime = 12.0f,
            IsFlying = true, IsRanged = true, Style = CombatStyle.Ranged,
            BuildingDamageMult = 1.65f, SplashRadius = 54f, SelfRegen = 3.0f,
            TrainedAt = BuildingType.DragonRoost, EvolvesFrom = null
        };

        // Forge-Specialized Tier 2 Units (Blacksmith)
        public static readonly UnitSpec Berserker = new()
        {
            Type = UnitType.Berserker, Name = "Ironbreaker", Tier = 2,
            MaxHp = 255f, AttackDamage = 30f, Armor = 4f, AttackRange = 30f, AttackCooldown = 0.88f,
            MoveSpeed = 116f, Radius = 13f, VisionTiles = 9f,
            TrainCostOre = 65, TrainCostTimber = 20, TrainTime = 5.5f,
            Style = CombatStyle.Melee, SplashRadius = 44f,
            TrainedAt = BuildingType.Blacksmith, EvolvesFrom = UnitType.Footman
        };

        public static readonly UnitSpec Crossbowman = new()
        {
            Type = UnitType.Crossbowman, Name = "Arbalest", Tier = 2,
            MaxHp = 145f, AttackDamage = 28f, Armor = 2f, AttackRange = 205f, AttackCooldown = 1.22f,
            MoveSpeed = 108f, Radius = 11f, VisionTiles = 11f,
            TrainCostOre = 60, TrainCostTimber = 35, TrainTime = 5.5f,
            IsRanged = true, Style = CombatStyle.Ranged,
            TrainedAt = BuildingType.Blacksmith, EvolvesFrom = UnitType.Archer
        };

        public static readonly UnitSpec Warlock = new()
        {
            Type = UnitType.Warlock, Name = "Pyromancer", Tier = 2,
            MaxHp = 135f, AttackDamage = 24f, Armor = 1f, AttackRange = 185f, AttackCooldown = 1.25f,
            MoveSpeed = 104f, Radius = 11f, VisionTiles = 10f,
            TrainCostOre = 70, TrainCostTimber = 35, TrainTime = 6.0f,
            IsRanged = true, Style = CombatStyle.Ranged, SplashRadius = 46f,
            TrainedAt = BuildingType.Blacksmith, EvolvesFrom = UnitType.Acolyte
        };

        // Heavy Siege Artillery (Siege Foundry)
        public static readonly UnitSpec Catapult = new()
        {
            Type = UnitType.Catapult, Name = "Brimstone Trebuchet", Tier = 3,
            MaxHp = 260f, AttackDamage = 52f, Armor = 3f, AttackRange = 315f, AttackCooldown = 3.10f,
            MoveSpeed = 58f, Radius = 16f, VisionTiles = 11.5f,
            TrainCostOre = 125, TrainCostTimber = 115, TrainTime = 11.0f,
            IsSiege = true, IsRanged = true, Style = CombatStyle.Ranged,
            BuildingDamageMult = 3.20f, SplashRadius = 74f,
            TrainedAt = BuildingType.SiegeWorkshop, EvolvesFrom = null
        };

        // Storm-Lance Airborne Knight (Stables + Stronghold)
        public static readonly UnitSpec GryphonRider = new()
        {
            Type = UnitType.GryphonRider, Name = "Skyclaw Griffin", Tier = 3,
            MaxHp = 300f, AttackDamage = 28f, Armor = 4f, AttackRange = 168f, AttackCooldown = 1.15f,
            MoveSpeed = 148f, Radius = 14f, VisionTiles = 12.5f,
            TrainCostOre = 115, TrainCostTimber = 95, TrainTime = 9.5f,
            IsFlying = true, IsRanged = true, Style = CombatStyle.Ranged, SelfRegen = 2.5f,
            TrainedAt = BuildingType.Stables, EvolvesFrom = null
        };

        // --- Asymmetric Alien Xeno Hive Roster ---
        public static readonly UnitSpec Drone = new()
        {
            Type = UnitType.Drone, Name = "Xeno Drone", Tier = 1,
            MaxHp = 65f, AttackDamage = 6f, Armor = 1f, AttackRange = 22f, AttackCooldown = 1.15f,
            MoveSpeed = 112f, Radius = 9.5f, VisionTiles = 7.5f,
            TrainCostOre = 45, TrainCostTimber = 0, TrainTime = 4.5f,
            TimberCarry = 12, OreCarry = 12, SelfRegen = 1.2f, IsXeno = true,
            Style = CombatStyle.Melee, TrainedAt = BuildingType.Overhive
        };

        public static readonly UnitSpec Scytheling = new()
        {
            Type = UnitType.Scytheling, Name = "Scytheling", Tier = 1,
            MaxHp = 94f, AttackDamage = 15f, Armor = 1f, AttackRange = 24f, AttackCooldown = 0.84f,
            MoveSpeed = 156f, Radius = 9f, VisionTiles = 8.5f,
            TrainCostOre = 35, TrainCostTimber = 10, TrainTime = 3.2f,
            SelfRegen = 1.6f, IsXeno = true, Style = CombatStyle.Melee,
            TrainedAt = BuildingType.SpawningPool
        };

        public static readonly UnitSpec AcidSpitter = new()
        {
            Type = UnitType.AcidSpitter, Name = "Acid Spitter", Tier = 2,
            MaxHp = 120f, AttackDamage = 20f, Armor = 1f, AttackRange = 185f, AttackCooldown = 1.24f,
            MoveSpeed = 122f, Radius = 11f, VisionTiles = 10f,
            TrainCostOre = 65, TrainCostTimber = 30, TrainTime = 4.8f,
            IsRanged = true, AppliesSlow = true, SplashRadius = 36f, SelfRegen = 1.8f, IsXeno = true,
            Style = CombatStyle.Ranged, TrainedAt = BuildingType.SporeNest
        };

        public static readonly UnitSpec Ravager = new()
        {
            Type = UnitType.Ravager, Name = "Ravager", Tier = 2,
            MaxHp = 365f, AttackDamage = 36f, Armor = 6f, AttackRange = 32f, AttackCooldown = 1.10f,
            MoveSpeed = 108f, Radius = 15f, VisionTiles = 9f,
            TrainCostOre = 110, TrainCostTimber = 45, TrainTime = 7.2f,
            SplashRadius = 48f, BuildingDamageMult = 1.55f, SelfRegen = 3.0f, IsXeno = true,
            Style = CombatStyle.Melee, TrainedAt = BuildingType.SpawningPool
        };

        public static readonly UnitSpec Mutalisk = new()
        {
            Type = UnitType.Mutalisk, Name = "Vesperwing", Tier = 3,
            MaxHp = 245f, AttackDamage = 25f, Armor = 3f, AttackRange = 165f, AttackCooldown = 1.05f,
            MoveSpeed = 162f, Radius = 13f, VisionTiles = 12f,
            TrainCostOre = 105, TrainCostTimber = 85, TrainTime = 8.0f,
            IsFlying = true, IsRanged = true, SelfRegen = 2.4f, IsXeno = true,
            Style = CombatStyle.Ranged, TrainedAt = BuildingType.BioSpire
        };

        public static readonly UnitSpec Cerebrate = new()
        {
            Type = UnitType.Cerebrate, Name = "Synapse Lord", Tier = 3,
            MaxHp = 360f, AttackDamage = 28f, Armor = 5f, AttackRange = 195f, AttackCooldown = 1.20f,
            MoveSpeed = 118f, Radius = 15f, VisionTiles = 13f,
            TrainCostOre = 140, TrainCostTimber = 90, TrainTime = 9.0f,
            IsRanged = true, IsFlying = true, AppliesSlow = true, SelfRegen = 3.5f, IsXeno = true,
            Style = CombatStyle.Ranged, TrainedAt = BuildingType.Overhive
        };

        public static readonly UnitSpec BileBomber = new()
        {
            Type = UnitType.BileBomber, Name = "Bile Bomber", Tier = 1,
            MaxHp = 65f, AttackDamage = 64f, Armor = 0f, AttackRange = 24f, AttackCooldown = 0.5f,
            MoveSpeed = 168f, Radius = 9.5f, VisionTiles = 8.5f,
            TrainCostOre = 45, TrainCostTimber = 25, TrainTime = 3.8f,
            SplashRadius = 78f, BuildingDamageMult = 3.0f, SelfRegen = 1.0f, IsXeno = true,
            Style = CombatStyle.Melee, TrainedAt = BuildingType.SpawningPool
        };

        public static readonly UnitSpec SporeLurker = new()
        {
            Type = UnitType.SporeLurker, Name = "Spore Lurker", Tier = 2,
            MaxHp = 265f, AttackDamage = 34f, Armor = 5f, AttackRange = 195f, AttackCooldown = 1.45f,
            MoveSpeed = 104f, Radius = 14f, VisionTiles = 10.5f,
            TrainCostOre = 95, TrainCostTimber = 55, TrainTime = 6.8f,
            IsRanged = true, IsSiege = true, AppliesSlow = true, SplashRadius = 60f, BuildingDamageMult = 1.95f,
            SelfRegen = 2.6f, IsXeno = true, Style = CombatStyle.Ranged, TrainedAt = BuildingType.SporeNest
        };

        public static readonly UnitSpec BroodQueen = new()
        {
            Type = UnitType.BroodQueen, Name = "Brood Queen", Tier = 2,
            MaxHp = 240f, AttackDamage = 20f, Armor = 3f, AttackRange = 190f, AttackCooldown = 1.25f,
            MoveSpeed = 112f, Radius = 14f, VisionTiles = 11f,
            TrainCostOre = 105, TrainCostTimber = 60, TrainTime = 7.5f,
            IsRanged = true, AppliesSlow = true, CanHeal = true,
            HealAmount = 32f, HealRange = 175f, HealCooldown = 3.0f,
            SelfRegen = 2.8f, IsXeno = true, Style = CombatStyle.Ranged, TrainedAt = BuildingType.AbyssalDen
        };

        public static readonly UnitSpec HiveLeviathan = new()
        {
            Type = UnitType.HiveLeviathan, Name = "Hive Leviathan", Tier = 3,
            MaxHp = 525f, AttackDamage = 48f, Armor = 7f, AttackRange = 36f, AttackCooldown = 1.20f,
            MoveSpeed = 106f, Radius = 17f, VisionTiles = 10f,
            TrainCostOre = 165, TrainCostTimber = 120, TrainTime = 11.5f,
            IsSiege = true, SplashRadius = 64f, BuildingDamageMult = 2.40f,
            SelfRegen = 4.2f, IsXeno = true, Style = CombatStyle.Melee, TrainedAt = BuildingType.AbyssalDen
        };

        public static readonly UnitSpec ForestGolem = new()
        {
            Type = UnitType.ForestGolem, Name = "Forest Golem", Tier = 3,
            MaxHp = 520f, AttackDamage = 32f, Armor = 6f, AttackRange = 34f, AttackCooldown = 1.45f,
            MoveSpeed = 88f, Radius = 18f, VisionTiles = 9f,
            SplashRadius = 46f, SelfRegen = 2.5f, Style = CombatStyle.Melee
        };

        public static readonly UnitSpec EmberDrake = new()
        {
            Type = UnitType.EmberDrake, Name = "Ember Drake", Tier = 3,
            MaxHp = 440f, AttackDamage = 28f, Armor = 4f, AttackRange = 175f, AttackCooldown = 1.40f,
            MoveSpeed = 124f, Radius = 16f, VisionTiles = 11f,
            IsRanged = true, IsFlying = true, SplashRadius = 56f, Style = CombatStyle.Ranged
        };

        public static readonly UnitSpec VoidStalker = new()
        {
            Type = UnitType.VoidStalker, Name = "Void Stalker", Tier = 3,
            MaxHp = 380f, AttackDamage = 30f, Armor = 3f, AttackRange = 32f, AttackCooldown = 0.95f,
            MoveSpeed = 138f, Radius = 15f, VisionTiles = 11f,
            AppliesSlow = true, SelfRegen = 2.0f, IsXeno = true, Style = CombatStyle.Melee
        };

        public static readonly UnitSpec BoneColossus = new()
        {
            Type = UnitType.BoneColossus, Name = "Bone Colossus", Tier = 3,
            MaxHp = 600f, AttackDamage = 36f, Armor = 7f, AttackRange = 38f, AttackCooldown = 1.50f,
            MoveSpeed = 86f, Radius = 19f, VisionTiles = 9f,
            SplashRadius = 58f, Style = CombatStyle.Melee
        };

        // v1.1.4 Playable Demolition/Siege & Living World Monsters
        public static readonly UnitSpec Sapper = new()
        {
            Type = UnitType.Sapper, Name = "Alchemist Sapper", Tier = 2,
            MaxHp = 135f, AttackDamage = 38f, Armor = 1f, AttackRange = 175f, AttackCooldown = 1.95f,
            MoveSpeed = 122f, Radius = 11.5f, VisionTiles = 9.5f,
            TrainCostOre = 85, TrainCostTimber = 55, TrainTime = 6.0f,
            IsRanged = true, IsSiege = true, SplashRadius = 68f, BuildingDamageMult = 2.80f,
            Style = CombatStyle.Ranged, TrainedAt = BuildingType.SiegeWorkshop
        };

        public static readonly UnitSpec Broodlord = new()
        {
            Type = UnitType.Broodlord, Name = "Spore Broodlord", Tier = 3,
            MaxHp = 420f, AttackDamage = 34f, Armor = 4f, AttackRange = 220f, AttackCooldown = 1.90f,
            MoveSpeed = 112f, Radius = 16.5f, VisionTiles = 12f,
            TrainCostOre = 155, TrainCostTimber = 115, TrainTime = 10.5f,
            IsFlying = true, IsRanged = true, IsSiege = true, SplashRadius = 60f, BuildingDamageMult = 2.15f,
            SelfRegen = 3.2f, IsXeno = true, Style = CombatStyle.Ranged, TrainedAt = BuildingType.AbyssalDen
        };

        public static readonly UnitSpec DireWolf = new()
        {
            Type = UnitType.DireWolf, Name = "Dire Wolf", Tier = 1,
            MaxHp = 165f, AttackDamage = 15f, Armor = 1.5f, AttackRange = 26f, AttackCooldown = 0.85f,
            MoveSpeed = 150f, Radius = 12f, VisionTiles = 8.5f,
            Style = CombatStyle.Melee
        };

        public static readonly UnitSpec CrystalBasilisk = new()
        {
            Type = UnitType.CrystalBasilisk, Name = "Crystal Basilisk", Tier = 2,
            MaxHp = 330f, AttackDamage = 24f, Armor = 5f, AttackRange = 165f, AttackCooldown = 1.45f,
            MoveSpeed = 100f, Radius = 15f, VisionTiles = 9.5f,
            IsRanged = true, AppliesSlow = true, SplashRadius = 40f,
            Style = CombatStyle.Ranged
        };

        public static readonly UnitSpec MagmaBehemoth = new()
        {
            Type = UnitType.MagmaBehemoth, Name = "Magma Behemoth", Tier = 3,
            MaxHp = 640f, AttackDamage = 40f, Armor = 7.5f, AttackRange = 40f, AttackCooldown = 1.55f,
            MoveSpeed = 90f, Radius = 20f, VisionTiles = 9.5f,
            SplashRadius = 64f, SelfRegen = 3.0f, Style = CombatStyle.Melee
        };

        // v1.5.0 Signature Elite Frontline & Bio-Assassin
        public static readonly UnitSpec RoyalGuard = new()
        {
            Type = UnitType.RoyalGuard, Name = "Sunshield Bulwark", Tier = 3,
            MaxHp = 430f, AttackDamage = 26f, Armor = 8f, AttackRange = 34f, AttackCooldown = 1.15f,
            MoveSpeed = 104f, Radius = 13.5f, VisionTiles = 9f,
            TrainCostOre = 130, TrainCostTimber = 85, TrainTime = 8.5f,
            Style = CombatStyle.Melee, TrainedAt = BuildingType.Barracks
        };

        public static readonly UnitSpec VoidStinger = new()
        {
            Type = UnitType.VoidStinger, Name = "Void Stinger", Tier = 2,
            MaxHp = 195f, AttackDamage = 23f, Armor = 2f, AttackRange = 32f, AttackCooldown = 0.78f,
            MoveSpeed = 148f, Radius = 12f, VisionTiles = 10f,
            TrainCostOre = 95, TrainCostTimber = 65, TrainTime = 6.2f,
            SelfRegen = 2.8f, IsXeno = true, Style = CombatStyle.Melee, TrainedAt = BuildingType.SpawningPool
        };

        public static readonly UnitSpec CarapaceCharger = new()
        {
            Type = UnitType.CarapaceCharger, Name = "Chitin Charger", Tier = 2,
            MaxHp = 355f, AttackDamage = 31f, Armor = 5f, AttackRange = 32f, AttackCooldown = 0.96f,
            MoveSpeed = 152f, Radius = 14f, VisionTiles = 9f,
            TrainCostTimber = 55, TrainCostOre = 85, TrainTime = 6.2f,
            IsMounted = true, BuildingDamageMult = 1.45f,
            SelfRegen = 3.2f, IsXeno = true, Style = CombatStyle.Melee, TrainedAt = BuildingType.ChitinFoundry
        };

        public static readonly UnitSpec PlasmaMantis = new()
        {
            Type = UnitType.PlasmaMantis, Name = "Bio-Mantis", Tier = 2,
            MaxHp = 175f, AttackDamage = 33f, Armor = 2f, AttackRange = 225f, AttackCooldown = 1.05f,
            MoveSpeed = 118f, Radius = 11f, VisionTiles = 11f,
            TrainCostTimber = 40, TrainCostOre = 70, TrainTime = 5.8f,
            IsRanged = true, SelfRegen = 2.2f, IsXeno = true, Style = CombatStyle.Ranged, TrainedAt = BuildingType.SporeNest
        };

        public static readonly UnitSpec ArtilleryBeetle = new()
        {
            Type = UnitType.ArtilleryBeetle, Name = "Bile Mortar", Tier = 3,
            MaxHp = 290f, AttackDamage = 58f, Armor = 4f, AttackRange = 290f, AttackCooldown = 2.35f,
            MoveSpeed = 76f, Radius = 15f, VisionTiles = 12f,
            TrainCostTimber = 105, TrainCostOre = 120, TrainTime = 8.4f,
            IsRanged = true, IsSiege = true, SplashRadius = 64f, BuildingDamageMult = 2.60f, AppliesSlow = true,
            SelfRegen = 2.4f, IsXeno = true, Style = CombatStyle.Ranged, TrainedAt = BuildingType.ChitinFoundry
        };

        public static readonly UnitSpec WraithScreecher = new()
        {
            Type = UnitType.WraithScreecher, Name = "Void Shrieker", Tier = 2,
            MaxHp = 240f, AttackDamage = 26f, Armor = 3f, AttackRange = 185f, AttackCooldown = 0.88f,
            MoveSpeed = 158f, Radius = 13f, VisionTiles = 11f,
            TrainCostTimber = 75, TrainCostOre = 95, TrainTime = 6.8f,
            IsFlying = true, IsRanged = true, SelfRegen = 2.6f, IsXeno = true, Style = CombatStyle.Ranged, TrainedAt = BuildingType.BioSpire
        };

        public static readonly BuildingSpec Keep = new()
        {
            Type = BuildingType.Keep, Name = "Keep", ShortName = "Keep",
            WidthTiles = 3, HeightTiles = 3, MaxHp = 950f,
            CostTimber = 220, CostOre = 180, BuildTime = 16f, VisionTiles = 11f, PopBonus = 6, IsDropOff = true
        };

        public static readonly BuildingSpec Hovel = new()
        {
            Type = BuildingType.Hovel, Name = "Hovel", ShortName = "Hovel",
            WidthTiles = 2, HeightTiles = 2, MaxHp = 260f,
            CostTimber = 45, CostOre = 20, BuildTime = 6f, VisionTiles = 6f, PopBonus = 5
        };

        public static readonly BuildingSpec LumberMill = new()
        {
            Type = BuildingType.LumberMill, Name = "Lumber Mill", ShortName = "Mill",
            WidthTiles = 2, HeightTiles = 2, MaxHp = 320f,
            CostTimber = 65, CostOre = 35, BuildTime = 7.5f, VisionTiles = 7f, IsDropOff = true
        };

        public static readonly BuildingSpec Barracks = new()
        {
            Type = BuildingType.Barracks, Name = "Barracks", ShortName = "Barracks",
            WidthTiles = 3, HeightTiles = 2, MaxHp = 500f,
            CostTimber = 90, CostOre = 60, BuildTime = 9.5f, VisionTiles = 8f, EvolvesTo = UnitType.Footman
        };

        public static readonly BuildingSpec ArcheryRange = new()
        {
            Type = BuildingType.ArcheryRange, Name = "Archery Range", ShortName = "Archery",
            WidthTiles = 3, HeightTiles = 2, MaxHp = 440f,
            CostTimber = 100, CostOre = 55, BuildTime = 9.0f, VisionTiles = 9f, EvolvesTo = UnitType.Archer
        };

        public static readonly BuildingSpec ArcaneSanctum = new()
        {
            Type = BuildingType.ArcaneSanctum, Name = "Arcane Sanctum", ShortName = "Sanctum",
            WidthTiles = 3, HeightTiles = 2, MaxHp = 420f,
            CostTimber = 85, CostOre = 85, BuildTime = 10.5f, VisionTiles = 9f, EvolvesTo = UnitType.Acolyte
        };

        public static readonly BuildingSpec Watchtower = new()
        {
            Type = BuildingType.Watchtower, Name = "Watchtower", ShortName = "Tower",
            WidthTiles = 2, HeightTiles = 2, MaxHp = 380f,
            CostTimber = 55, CostOre = 45, BuildTime = 8.0f, VisionTiles = 11f,
            AttackDamage = 19f, AttackRange = 235f, AttackCooldown = 1.25f
        };

        public static readonly BuildingSpec Blacksmith = new()
        {
            Type = BuildingType.Blacksmith, Name = "Blacksmith", ShortName = "Forge",
            WidthTiles = 2, HeightTiles = 2, MaxHp = 460f,
            CostTimber = 85, CostOre = 70, BuildTime = 9.5f, VisionTiles = 8f
        };

        public static readonly BuildingSpec AltarOfLords = new()
        {
            Type = BuildingType.AltarOfLords, Name = "Altar of Lords", ShortName = "Altar",
            WidthTiles = 3, HeightTiles = 3, MaxHp = 600f,
            CostTimber = 110, CostOre = 90, BuildTime = 11.5f, VisionTiles = 10f
        };

        public static readonly BuildingSpec Stables = new()
        {
            Type = BuildingType.Stables, Name = "Warhorse Stables", ShortName = "Stables",
            WidthTiles = 3, HeightTiles = 2, MaxHp = 480f,
            CostTimber = 85, CostOre = 60, BuildTime = 9.5f, VisionTiles = 8f
        };

        public static readonly BuildingSpec DragonRoost = new()
        {
            Type = BuildingType.DragonRoost, Name = "Wyrmspire", ShortName = "Wyrmspire",
            WidthTiles = 3, HeightTiles = 3, MaxHp = 620f,
            CostTimber = 135, CostOre = 125, BuildTime = 12.5f, VisionTiles = 10f
        };

        public static readonly BuildingSpec SiegeWorkshop = new()
        {
            Type = BuildingType.SiegeWorkshop, Name = "Siege Foundry", ShortName = "Foundry",
            WidthTiles = 3, HeightTiles = 2, MaxHp = 520f,
            CostTimber = 115, CostOre = 90, BuildTime = 10.5f, VisionTiles = 8f
        };

        // --- Asymmetric Alien Xeno Hive Living Bio-Buildings ---
        public static readonly BuildingSpec Overhive = new()
        {
            Type = BuildingType.Overhive, Name = "Overhive", ShortName = "Overhive",
            WidthTiles = 3, HeightTiles = 3, MaxHp = 1050f,
            CostTimber = 180, CostOre = 160, BuildTime = 14f, VisionTiles = 12f,
            PopBonus = 6, IsDropOff = true, IsOrganic = true, SelfRegen = 2.4f
        };

        public static readonly BuildingSpec BroodPit = new()
        {
            Type = BuildingType.BroodPit, Name = "Brood Pit", ShortName = "Brood Pit",
            WidthTiles = 2, HeightTiles = 2, MaxHp = 290f,
            CostTimber = 40, CostOre = 25, BuildTime = 5.5f, VisionTiles = 7f,
            PopBonus = 5, IsOrganic = true, SelfRegen = 1.4f
        };

        public static readonly BuildingSpec SpawningPool = new()
        {
            Type = BuildingType.SpawningPool, Name = "Spawning Pool", ShortName = "Pool",
            WidthTiles = 3, HeightTiles = 2, MaxHp = 520f,
            CostTimber = 85, CostOre = 55, BuildTime = 8.5f, VisionTiles = 8f,
            IsOrganic = true, SelfRegen = 1.8f
        };

        public static readonly BuildingSpec SporeNest = new()
        {
            Type = BuildingType.SporeNest, Name = "Spore Nest", ShortName = "Spore Nest",
            WidthTiles = 3, HeightTiles = 2, MaxHp = 450f,
            CostTimber = 90, CostOre = 65, BuildTime = 8.5f, VisionTiles = 9f,
            IsOrganic = true, SelfRegen = 1.6f
        };

        public static readonly BuildingSpec SpineCrawler = new()
        {
            Type = BuildingType.SpineCrawler, Name = "Spine Crawler", ShortName = "Crawler",
            WidthTiles = 2, HeightTiles = 2, MaxHp = 420f,
            CostTimber = 50, CostOre = 55, BuildTime = 7.5f, VisionTiles = 11f,
            AttackDamage = 23f, AttackRange = 225f, AttackCooldown = 1.05f,
            IsOrganic = true, SelfRegen = 2.2f
        };

        public static readonly BuildingSpec BioSpire = new()
        {
            Type = BuildingType.BioSpire, Name = "Bio-Spire", ShortName = "Bio-Spire",
            WidthTiles = 2, HeightTiles = 2, MaxHp = 540f,
            CostTimber = 120, CostOre = 110, BuildTime = 11.0f, VisionTiles = 10f,
            IsOrganic = true, SelfRegen = 1.9f
        };

        public static readonly BuildingSpec EvoChamber = new()
        {
            Type = BuildingType.EvoChamber, Name = "Evo Chamber", ShortName = "Evo Chamber",
            WidthTiles = 2, HeightTiles = 2, MaxHp = 480f,
            CostTimber = 75, CostOre = 70, BuildTime = 9.0f, VisionTiles = 8f,
            IsOrganic = true, SelfRegen = 1.7f
        };

        public static readonly BuildingSpec SporeCannon = new()
        {
            Type = BuildingType.SporeCannon, Name = "Spore Cannon", ShortName = "Spore AA",
            WidthTiles = 2, HeightTiles = 2, MaxHp = 430f,
            CostTimber = 65, CostOre = 65, BuildTime = 8.0f, VisionTiles = 12f,
            AttackDamage = 24f, AttackRange = 255f, AttackCooldown = 1.05f,
            IsOrganic = true, SelfRegen = 2.0f
        };

        public static readonly BuildingSpec AbyssalDen = new()
        {
            Type = BuildingType.AbyssalDen, Name = "Abyssal Den", ShortName = "Abyssal Den",
            WidthTiles = 3, HeightTiles = 3, MaxHp = 640f,
            CostTimber = 125, CostOre = 115, BuildTime = 11.5f, VisionTiles = 10f,
            IsOrganic = true, SelfRegen = 2.2f
        };

        public static readonly BuildingSpec ChitinFoundry = new()
        {
            Type = BuildingType.ChitinFoundry, Name = "Chitin Foundry", ShortName = "Foundry",
            WidthTiles = 3, HeightTiles = 2, MaxHp = 580f,
            CostTimber = 95, CostOre = 85, BuildTime = 9.5f, VisionTiles = 9f,
            IsOrganic = true, SelfRegen = 2.0f
        };

        public static readonly BuildingSpec SynapseSpire = new()
        {
            Type = BuildingType.SynapseSpire, Name = "Synapse Spire", ShortName = "Synapse",
            WidthTiles = 2, HeightTiles = 2, MaxHp = 560f,
            CostTimber = 105, CostOre = 95, BuildTime = 10.0f, VisionTiles = 12f,
            IsOrganic = true, SelfRegen = 2.4f
        };

        public static readonly BuildingSpec MyceliumExtractor = new()
        {
            Type = BuildingType.MyceliumExtractor, Name = "Mycelium Vat", ShortName = "Mycelium",
            WidthTiles = 2, HeightTiles = 2, MaxHp = 410f,
            CostTimber = 60, CostOre = 40, BuildTime = 7.0f, VisionTiles = 8f,
            IsDropOff = true, IsOrganic = true, SelfRegen = 1.8f
        };

        public static UnitSpec GetUnit(UnitType type) => type switch
        {
            UnitType.Peasant => Peasant,
            UnitType.Footman => Footman,
            UnitType.Archer => Archer,
            UnitType.Acolyte => Acolyte,
            UnitType.Warden => Warden,
            UnitType.Templar => Templar,
            UnitType.Spellbow => Spellbow,
            UnitType.Champion => Champion,
            UnitType.KnightRider => KnightRider,
            UnitType.HorseArcher => HorseArcher,
            UnitType.PaladinRider => PaladinRider,
            UnitType.Ballista => Ballista,
            UnitType.Dragon => Dragon,
            UnitType.Berserker => Berserker,
            UnitType.Crossbowman => Crossbowman,
            UnitType.Warlock => Warlock,
            UnitType.Catapult => Catapult,
            UnitType.GryphonRider => GryphonRider,
            UnitType.Drone => Drone,
            UnitType.Scytheling => Scytheling,
            UnitType.AcidSpitter => AcidSpitter,
            UnitType.Ravager => Ravager,
            UnitType.Mutalisk => Mutalisk,
            UnitType.Cerebrate => Cerebrate,
            UnitType.BileBomber => BileBomber,
            UnitType.SporeLurker => SporeLurker,
            UnitType.BroodQueen => BroodQueen,
            UnitType.HiveLeviathan => HiveLeviathan,
            UnitType.ForestGolem => ForestGolem,
            UnitType.EmberDrake => EmberDrake,
            UnitType.VoidStalker => VoidStalker,
            UnitType.BoneColossus => BoneColossus,
            UnitType.Sapper => Sapper,
            UnitType.Broodlord => Broodlord,
            UnitType.DireWolf => DireWolf,
            UnitType.CrystalBasilisk => CrystalBasilisk,
            UnitType.MagmaBehemoth => MagmaBehemoth,
            UnitType.RoyalGuard => RoyalGuard,
            UnitType.VoidStinger => VoidStinger,
            UnitType.CarapaceCharger => CarapaceCharger,
            UnitType.PlasmaMantis => PlasmaMantis,
            UnitType.ArtilleryBeetle => ArtilleryBeetle,
            UnitType.WraithScreecher => WraithScreecher,
            _ => Peasant
        };

        public static BuildingSpec GetBuilding(BuildingType type) => type switch
        {
            BuildingType.Keep => Keep,
            BuildingType.Hovel => Hovel,
            BuildingType.LumberMill => LumberMill,
            BuildingType.Barracks => Barracks,
            BuildingType.ArcheryRange => ArcheryRange,
            BuildingType.ArcaneSanctum => ArcaneSanctum,
            BuildingType.Watchtower => Watchtower,
            BuildingType.Blacksmith => Blacksmith,
            BuildingType.AltarOfLords => AltarOfLords,
            BuildingType.Stables => Stables,
            BuildingType.DragonRoost => DragonRoost,
            BuildingType.SiegeWorkshop => SiegeWorkshop,
            BuildingType.Overhive => Overhive,
            BuildingType.BroodPit => BroodPit,
            BuildingType.SpawningPool => SpawningPool,
            BuildingType.SporeNest => SporeNest,
            BuildingType.SpineCrawler => SpineCrawler,
            BuildingType.BioSpire => BioSpire,
            BuildingType.EvoChamber => EvoChamber,
            BuildingType.SporeCannon => SporeCannon,
            BuildingType.AbyssalDen => AbyssalDen,
            BuildingType.ChitinFoundry => ChitinFoundry,
            BuildingType.SynapseSpire => SynapseSpire,
            BuildingType.MyceliumExtractor => MyceliumExtractor,
            _ => Hovel
        };

        public static HeroLineage LineageForUnit(UnitType type) => type switch
        {
            UnitType.Footman or UnitType.Templar or UnitType.Champion or UnitType.KnightRider or UnitType.PaladinRider or UnitType.Berserker or UnitType.RoyalGuard => HeroLineage.Warlord,
            UnitType.Archer or UnitType.Warden or UnitType.HorseArcher or UnitType.Crossbowman => HeroLineage.Shadowstalker,
            UnitType.Acolyte or UnitType.Spellbow or UnitType.Warlock => HeroLineage.Archmage,
            UnitType.Ravager or UnitType.HiveLeviathan or UnitType.Broodlord or UnitType.Scytheling or UnitType.CarapaceCharger => HeroLineage.ApexBehemoth,
            UnitType.AcidSpitter or UnitType.SporeLurker or UnitType.BroodQueen or UnitType.PlasmaMantis or UnitType.ArtilleryBeetle => HeroLineage.VenomMatriarch,
            UnitType.Mutalisk or UnitType.VoidStinger or UnitType.WraithScreecher => HeroLineage.BroodSovereign,
            UnitType.Cerebrate or UnitType.Drone or UnitType.BileBomber => HeroLineage.ElderCerebrate,
            _ => HeroLineage.FolkSovereign
        };

        public static float GetHeroSkillBaseCooldown(HeroLineage lineage) => lineage switch
        {
            HeroLineage.Warlord => 8.5f,
            HeroLineage.Shadowstalker => 8.0f,
            HeroLineage.Archmage => 9.5f,
            HeroLineage.FolkSovereign => 10.5f,
            HeroLineage.ApexBehemoth => 8.5f,
            HeroLineage.VenomMatriarch => 8.0f,
            HeroLineage.BroodSovereign => 8.5f,
            HeroLineage.ElderCerebrate => 9.0f,
            _ => 9.0f
        };

        public static float GetHeroUltBaseCooldown(HeroLineage lineage) => lineage switch
        {
            HeroLineage.Warlord => 28f,
            HeroLineage.Shadowstalker => 24f,
            HeroLineage.Archmage => 26f,
            HeroLineage.FolkSovereign => 30f,
            HeroLineage.ApexBehemoth => 26f,
            HeroLineage.VenomMatriarch => 25f,
            HeroLineage.BroodSovereign => 24f,
            HeroLineage.ElderCerebrate => 28f,
            _ => 28f
        };

        public static string GetHeroSkillName(HeroLineage lineage) => lineage switch
        {
            HeroLineage.Warlord => "CLEAVE",
            HeroLineage.Shadowstalker => "VOLLEY",
            HeroLineage.Archmage => "NOVA",
            HeroLineage.FolkSovereign => "RALLY",
            HeroLineage.ApexBehemoth => "CHITIN SLAM",
            HeroLineage.VenomMatriarch => "ACID VOLLEY",
            HeroLineage.BroodSovereign => "GLAIVE STORM",
            HeroLineage.ElderCerebrate => "PSIONIC BILE",
            _ => "SKILL"
        };

        public static string GetHeroSkillShortLabel(HeroLineage lineage) => lineage switch
        {
            HeroLineage.ApexBehemoth => "CHITIN",
            HeroLineage.VenomMatriarch => "VOLLEY",
            HeroLineage.BroodSovereign => "GLAIVE",
            HeroLineage.ElderCerebrate => "PSIONIC",
            _ => GetHeroSkillName(lineage)
        };

        public static string GetHeroUltShortLabel(HeroLineage lineage) => lineage switch
        {
            HeroLineage.ApexBehemoth => "FRENZY",
            HeroLineage.VenomMatriarch => "PLAGUE",
            HeroLineage.BroodSovereign => "SURGE",
            HeroLineage.ElderCerebrate => "SWARM",
            _ => GetHeroUltName(lineage)
        };

        public static string GetHeroUltName(HeroLineage lineage) => lineage switch
        {
            HeroLineage.Warlord => "AVATAR",
            HeroLineage.Shadowstalker => "BARRAGE",
            HeroLineage.Archmage => "STARFALL",
            HeroLineage.FolkSovereign => "CALL BANNER",
            HeroLineage.ApexBehemoth => "APEX FRENZY",
            HeroLineage.VenomMatriarch => "PLAGUE CLOUD",
            HeroLineage.BroodSovereign => "BROOD SURGE",
            HeroLineage.ElderCerebrate => "SWARM CALL",
            _ => "ULT"
        };

        public static (float Radius, bool IsTargetSeeking, bool IsAllyBuff, bool IsSummon) GetHeroSkillPreviewSpec(HeroLineage lineage, bool isUlt)
        {
            if (!isUlt)
            {
                return lineage switch
                {
                    HeroLineage.Warlord => (115f, false, false, false),
                    HeroLineage.Shadowstalker => (240f, false, false, false),
                    HeroLineage.Archmage => (145f, true, false, false),
                    HeroLineage.FolkSovereign => (180f, false, true, false),
                    HeroLineage.ApexBehemoth => (130f, false, false, false),
                    HeroLineage.VenomMatriarch => (260f, false, false, false),
                    HeroLineage.BroodSovereign => (270f, false, false, false),
                    HeroLineage.ElderCerebrate => (160f, true, false, false),
                    _ => (140f, false, false, false)
                };
            }
            return lineage switch
            {
                HeroLineage.Warlord => (130f, false, true, false),
                HeroLineage.Shadowstalker => (300f, false, false, false),
                HeroLineage.Archmage => (210f, true, false, false),
                HeroLineage.FolkSovereign => (140f, false, true, true),
                HeroLineage.ApexBehemoth => (180f, false, true, false),
                HeroLineage.VenomMatriarch => (200f, true, false, false),
                HeroLineage.BroodSovereign => (310f, false, false, false),
                HeroLineage.ElderCerebrate => (140f, false, true, true),
                _ => (180f, false, false, false)
            };
        }

        public static bool HasSpecialSkill1(UnitEntity u) =>
            u.IsCommander || (!u.IsHero && u.Type is UnitType.Champion or UnitType.Acolyte or UnitType.Templar or UnitType.Warlock or UnitType.Cerebrate or UnitType.BroodQueen or UnitType.HiveLeviathan);

        public static bool HasSpecialSkill2(UnitEntity u) =>
            u.IsCommander || (!u.IsHero && u.Type is UnitType.Champion or UnitType.Acolyte or UnitType.Warlock or UnitType.Cerebrate or UnitType.BroodQueen);

        public static string GetSpecialSkill1Name(UnitEntity u)
        {
            if (u.IsCommander) return u.Spec.IsXeno ? "HIVE PULSE" : "WARHORN";
            return u.Type switch
            {
                UnitType.Champion => "SLAM",
                UnitType.Acolyte => "SUNFIRE",
                UnitType.Templar => "SMITE",
                UnitType.Warlock => "METEOR",
                UnitType.Cerebrate => "BILE NOVA",
                UnitType.BroodQueen => "TRANSFUSE",
                UnitType.HiveLeviathan => "GORE",
                _ => "SKILL"
            };
        }

        public static string GetSpecialSkill2Name(UnitEntity u)
        {
            if (u.IsCommander) return u.Spec.IsXeno ? "HIVE CALL" : "BANNER";
            return u.Type switch
            {
                UnitType.Champion => "STORM",
                UnitType.Acolyte => "WARD",
                UnitType.Warlock => "IGNITE",
                UnitType.Cerebrate => "BROODLINGS",
                UnitType.BroodQueen => "LARVA",
                _ => "SKILL"
            };
        }

        public static string GetSpecialSkill1Tooltip(UnitEntity u)
        {
            if (u.IsCommander)
            {
                string echo = u.Type switch
                {
                    UnitType.PaladinRider => " + Solar Mend (+30 HP) & Runic Smite (36 AoE)",
                    UnitType.HorseArcher => " + 3 FrostBolts volley",
                    UnitType.Champion => " + Archon Slam (52 AoE + slow)",
                    UnitType.Templar => " + Holy Smite (AoE + Heal)",
                    UnitType.Warlock => " + Meteor strike (48 AoE)",
                    UnitType.Cerebrate => " + Bile Nova (44 AoE + slow)",
                    UnitType.BroodQueen => " + AoE Heal (+48 HP) & +1 Overhive Larva",
                    UnitType.HiveLeviathan => " + Tectonic Gore (56 AoE + slow)",
                    _ => ""
                };
                return u.Spec.IsXeno
                    ? $"Hive Pulse (18s CD): Buffs & shields nearby brood + attached companies (+35 Shield, +35% Dmg, +3 Armor, +18% Spd & Haste, 9s){echo}."
                    : $"Warhorn (18s CD): Buffs & shields nearby army + attached companies (+35 Shield, +35% Dmg, +3 Armor, +18% Spd & Haste, 9s){echo}.";
            }
            return u.Type switch
            {
                UnitType.Champion => "Archon Slam (11s CD): 120px seismic AoE shockwave + 2.8s slow.",
                UnitType.Acolyte => "Sunfire (9.5s CD): Blazing solar orb that splashes enemies & scorches ground.",
                UnitType.Templar => "Holy Smite (11s CD): Radiant AoE burst + heals nearby allies.",
                UnitType.Warlock => "Meteor (12s CD): Calls a blazing meteor strike dealing 55 AoE damage (85px) + scorch.",
                UnitType.Cerebrate => "Bile Nova (11s CD): 115px corrosive psychic shockwave + slow.",
                UnitType.BroodQueen => "Transfuse (10s CD): Rapidly heals the lowest-HP friendly unit or living Hive building (+85 HP).",
                UnitType.HiveLeviathan => "Tectonic Gore (12s CD): Brutal 120px scythe slam damaging ground foes & buildings.",
                _ => ""
            };
        }

        public static string GetSpecialSkill2Tooltip(UnitEntity u)
        {
            if (u.IsCommander)
            {
                string guard = u.Type switch
                {
                    UnitType.PaladinRider => "2 Dawnstrider Guards",
                    UnitType.HorseArcher => "2 Outrider Guards",
                    UnitType.KnightRider => "2 Sunlance Guards",
                    UnitType.HiveLeviathan => "2 Ravager Broodguards",
                    _ => u.Spec.IsXeno ? "2 Scytheling Broodguards" : "2 spectral Oathguards"
                };
                return u.Spec.IsXeno
                    ? $"Hive Call (28s CD): Heals & buffs brood (240px) and hatches {guard} (24s)."
                    : $"War Banner (28s CD): Heals & buffs allies (240px) and summons {guard} (24s).";
            }
            return u.Type switch
            {
                UnitType.Champion => "Astral Storm (18s CD): Fires 5 homing FrostBolts, heals self +65 HP & grants 55 Shield.",
                UnitType.Acolyte => "Aegis Ward (14s CD): Shields up to 4 allies (+48 Shield, 8.5s) & heals +18 HP.",
                UnitType.Warlock => "Ignite (14s CD): Explosive 130px fire ring dealing 38 AoE damage around self.",
                UnitType.Cerebrate => "Spawn Broodlings (16s CD): Summons 2 rapid Scytheling broodlings (22s).",
                UnitType.BroodQueen => "Inject Larva (18s CD, 680px range): Restores +2 Larva charges to an Overhive below 4.",
                _ => ""
            };
        }

        public static bool IsInstantConsumableRelic(RelicKind kind) =>
            kind is RelicKind.TomeOfStrength or RelicKind.TomeOfWisdom or RelicKind.TomeOfFortitude or RelicKind.ScrollOfProtection;

        public static string GetRelicName(RelicKind kind) => kind switch
        {
            RelicKind.VampiricFang => "Vampiric Fang",
            RelicKind.BannerOfHaste => "Banner of Haste",
            RelicKind.AegisShard => "Aegis Shard",
            RelicKind.FrostbiteOrb => "Frostbite Orb",
            RelicKind.CrownOfValor => "Crown of Valor",
            RelicKind.ChaliceOfRenewal => "Chalice of Renewal",
            RelicKind.TomeOfStrength => "Tome of Strength",
            RelicKind.TomeOfWisdom => "Tome of Wisdom",
            RelicKind.TomeOfFortitude => "Tome of Fortitude",
            RelicKind.BootsOfSwiftness => "Boots of Swiftness",
            RelicKind.CloakOfShadows => "Cloak of Shadows",
            RelicKind.RunebladeOfDawn => "Runeblade of Dawn",
            RelicKind.VoidSymbioteCore => "Void Symbiote Core",
            RelicKind.CrystalOfMana => "Crystal of Mana",
            RelicKind.HornOfTheAncients => "Horn of the Ancients",
            RelicKind.ScrollOfProtection => "Scroll of Protection",
            _ => "Relic"
        };

        public static string GetRelicBonusSummary(RelicKind kind) => kind switch
        {
            RelicKind.VampiricFang => "Equipped: 25% Lifesteal on Hero attacks",
            RelicKind.BannerOfHaste => "Equipped: +22% Attack Speed & +18% Move Speed",
            RelicKind.AegisShard => "Equipped: +45 Max HP & +2.5 Armor",
            RelicKind.FrostbiteOrb => "Equipped: Frost-slowing attacks (2.8s)",
            RelicKind.CrownOfValor => "Equipped: +6 Attack Dmg & +25% XP gain",
            RelicKind.ChaliceOfRenewal => "Equipped: +6 HP/s passive Hero regeneration",
            RelicKind.TomeOfStrength => "Instant: +6 Attack Dmg & +35 Max HP",
            RelicKind.TomeOfWisdom => "Instant: +120 Hero XP & -15% Skill CD",
            RelicKind.TomeOfFortitude => "Instant: +2 Armor & +65 Max HP",
            RelicKind.BootsOfSwiftness => "Equipped: +28% Hero Move Speed",
            RelicKind.CloakOfShadows => "Equipped: -20% Damage Taken & +3 Vision",
            RelicKind.RunebladeOfDawn => "Equipped: +12 Attack Dmg & 35% Cleave Splash",
            RelicKind.VoidSymbioteCore => "Equipped: +5 HP/s Regen & Slows targets (2.5s)",
            RelicKind.CrystalOfMana => "Equipped: +33% faster Hero Skill/Ult CD",
            RelicKind.HornOfTheAncients => "Equipped: Rally Aura (+DMG/+Speed to nearby allies)",
            RelicKind.ScrollOfProtection => "Stores [C]/[N] Ward Scroll (+120 AoE Shield, 14s; instant if bag full)",
            _ => "Ancient artifact"
        };

        public static string GetWeatherName(WeatherKind w) => w switch
        {
            WeatherKind.Misty => "MIST",
            WeatherKind.Rain => "RAIN",
            WeatherKind.Storm => "STORM",
            _ => "CLEAR"
        };

        public static TrainingDiscipline GetBuildingDiscipline(BuildingType bt) => bt switch
        {
            BuildingType.Barracks => TrainingDiscipline.Combat,
            BuildingType.ArcheryRange => TrainingDiscipline.Archery,
            BuildingType.ArcaneSanctum => TrainingDiscipline.Arcane,
            _ => TrainingDiscipline.None
        };

        public static BuildingType? GetDisciplineBuilding(TrainingDiscipline d) => d switch
        {
            TrainingDiscipline.Combat => BuildingType.Barracks,
            TrainingDiscipline.Archery => BuildingType.ArcheryRange,
            TrainingDiscipline.Arcane => BuildingType.ArcaneSanctum,
            _ => null
        };

        public static TrainingDiscipline GetDefaultDisciplines(UnitType type) => type switch
        {
            UnitType.Footman or UnitType.KnightRider or UnitType.Berserker or UnitType.RoyalGuard => TrainingDiscipline.Combat,
            UnitType.Archer or UnitType.HorseArcher or UnitType.Crossbowman => TrainingDiscipline.Archery,
            UnitType.Acolyte or UnitType.Warlock => TrainingDiscipline.Arcane,
            UnitType.Warden => TrainingDiscipline.Combat | TrainingDiscipline.Archery,
            UnitType.Templar or UnitType.PaladinRider => TrainingDiscipline.Combat | TrainingDiscipline.Arcane,
            UnitType.Spellbow => TrainingDiscipline.Archery | TrainingDiscipline.Arcane,
            UnitType.Champion => TrainingDiscipline.AllThree,
            _ => TrainingDiscipline.None
        };

        public static UnitType? ResolveMountedType(UnitType baseType) => baseType switch
        {
            UnitType.Footman or UnitType.Warden => UnitType.KnightRider,
            UnitType.Archer or UnitType.Spellbow => UnitType.HorseArcher,
            UnitType.Acolyte or UnitType.Templar => UnitType.PaladinRider,
            _ => null
        };

        public static UnitType? ResolveForgeSpecialist(UnitType baseType) => baseType switch
        {
            UnitType.Footman => UnitType.Berserker,
            UnitType.Archer => UnitType.Crossbowman,
            UnitType.Acolyte => UnitType.Warlock,
            _ => null
        };

        public static bool CanForgeSpecialize(UnitEntity u) =>
            u.IsAlive && !u.IsHero && !u.IsSummoned && !u.Spec.IsMounted && !u.Spec.IsFlying && !u.Spec.IsSiege
            && ResolveForgeSpecialist(u.Type).HasValue;

        public static bool CanMountAtStables(UnitEntity u) =>
            u.IsAlive && !u.IsHero && !u.IsSummoned && !u.Spec.IsMounted && !u.Spec.IsFlying && !u.Spec.IsSiege
            && ResolveMountedType(u.Type).HasValue;

        public static int CountDisciplines(TrainingDiscipline d)
        {
            int c = 0;
            if ((d & TrainingDiscipline.Combat) != 0) c++;
            if ((d & TrainingDiscipline.Archery) != 0) c++;
            if ((d & TrainingDiscipline.Arcane) != 0) c++;
            return c;
        }

        public static UnitType ResolveUnitTypeForDisciplines(TrainingDiscipline d) => d switch
        {
            TrainingDiscipline.AllThree => UnitType.Champion,
            TrainingDiscipline.Combat | TrainingDiscipline.Archery => UnitType.Warden,
            TrainingDiscipline.Combat | TrainingDiscipline.Arcane => UnitType.Templar,
            TrainingDiscipline.Archery | TrainingDiscipline.Arcane => UnitType.Spellbow,
            TrainingDiscipline.Combat => UnitType.Footman,
            TrainingDiscipline.Archery => UnitType.Archer,
            TrainingDiscipline.Arcane => UnitType.Acolyte,
            _ => UnitType.Peasant
        };

        public static LieutenantArchetype ResolveLieutenantArchetype(UnitEntity u) => u.Type switch
        {
            UnitType.PaladinRider => LieutenantArchetype.RunebladeMarshal, // Mounted Mage-Paladin keeps Runic/Arcane mastery
            UnitType.HorseArcher => LieutenantArchetype.AstralRanger,      // Mounted Archer keeps Ranged/Volley mastery
            UnitType.KnightRider => LieutenantArchetype.StormriderCaptain, // Heavy Lancer keeps Thunder Charge mastery
            UnitType.Warlock or UnitType.RoyalGuard => LieutenantArchetype.RunebladeMarshal,
            UnitType.Crossbowman => LieutenantArchetype.AstralRanger,
            UnitType.Berserker or UnitType.GryphonRider or UnitType.Dragon => LieutenantArchetype.VanguardCaptain,
            _ => u.Spec.IsMounted ? LieutenantArchetype.StormriderCaptain : ResolveLieutenantArchetype(u.Disciplines)
        };

        public static string GetUnitClassBadge(UnitType type) => type switch
        {
            UnitType.Peasant => "Worker",
            UnitType.Footman => "Shield Infantry",
            UnitType.Archer => "Ranged Bowman",
            UnitType.Acolyte => "Arcane Healer",
            UnitType.Warden => "Hybrid Skirmisher",
            UnitType.Templar => "Holy Melee",
            UnitType.Spellbow => "Arcane Archer",
            UnitType.Champion => "Tri-Art Master",
            UnitType.KnightRider => "Mounted Lancer",
            UnitType.HorseArcher => "Mounted Archer",
            UnitType.PaladinRider => "Mounted Mage",
            UnitType.Ballista => "Siege Bolt",
            UnitType.Catapult => "Heavy Siege",
            UnitType.Sapper => "Demolition Siege",
            UnitType.Dragon => "Flying Dragon",
            UnitType.GryphonRider => "Flying Rider",
            UnitType.Berserker => "Heavy Shock",
            UnitType.Crossbowman => "Armor-Piercer",
            UnitType.Warlock => "Fire Mage",
            UnitType.RoyalGuard => "Heavy Guard",
            UnitType.Drone => "Hive Worker",
            UnitType.Scytheling => "Swarm Melee",
            UnitType.AcidSpitter => "Venom Ranged",
            UnitType.Ravager => "Heavy Bio-Brute",
            UnitType.Mutalisk => "Flying Glider",
            UnitType.BileBomber => "Volatile Acid",
            UnitType.SporeLurker => "Burrow Siege",
            UnitType.Cerebrate => "Psionic Caster",
            UnitType.BroodQueen => "Hive Support",
            UnitType.HiveLeviathan => "Apex Titan",
            UnitType.VoidStinger => "Ambush Assassin",
            UnitType.Broodlord => "Flying Siege",
            UnitType.CarapaceCharger => "Armored Bio-Ram",
            UnitType.PlasmaMantis => "Plasma Sniper",
            UnitType.ArtilleryBeetle => "Acid Artillery",
            UnitType.WraithScreecher => "Sonic Interceptor",
            _ => GetUnit(type).Name
        };

        public static LieutenantArchetype ResolveLieutenantArchetype(TrainingDiscipline d) => d switch
        {
            TrainingDiscipline.AllThree => LieutenantArchetype.GrandChampionOfficer,
            TrainingDiscipline.Combat | TrainingDiscipline.Archery => LieutenantArchetype.VanguardCaptain,
            TrainingDiscipline.Combat | TrainingDiscipline.Arcane => LieutenantArchetype.RunebladeMarshal,
            TrainingDiscipline.Archery | TrainingDiscipline.Arcane => LieutenantArchetype.AstralRanger,
            _ => LieutenantArchetype.None
        };

        public static string GetLieutenantArchetypeName(LieutenantArchetype a) => a switch
        {
            LieutenantArchetype.VanguardCaptain => "High Marshal",
            LieutenantArchetype.RunebladeMarshal => "Dawnblade Lord",
            LieutenantArchetype.AstralRanger => "Starfall Warden",
            LieutenantArchetype.StormriderCaptain => "Stormrider Captain",
            LieutenantArchetype.GrandChampionOfficer => "Grand Archon",
            _ => "Captain"
        };

        public static string GetLieutenantAuraSummary(LieutenantArchetype a) => a switch
        {
            LieutenantArchetype.VanguardCaptain => "Skirmish Haste",
            LieutenantArchetype.RunebladeMarshal => "Bastion Regen",
            LieutenantArchetype.AstralRanger => "Astral Volley",
            LieutenantArchetype.StormriderCaptain => "Thunder Charge (+16% Spd & +15% Dmg)",
            LieutenantArchetype.GrandChampionOfficer => "Tri-Master Aura",
            _ => "Command Aura"
        };

        public static string FormatDisciplineBadges(TrainingDiscipline d)
        {
            if (d == TrainingDiscipline.AllThree) return "COMBAT • ARCHERY • ARCANE";
            if (d == TrainingDiscipline.None) return "UNTRAINED";
            var parts = new System.Collections.Generic.List<string>(3);
            if ((d & TrainingDiscipline.Combat) != 0) parts.Add("COMBAT");
            if ((d & TrainingDiscipline.Archery) != 0) parts.Add("ARCHERY");
            if ((d & TrainingDiscipline.Arcane) != 0) parts.Add("ARCANE");
            return string.Join(" • ", parts);
        }

        public static string GetCombatStyleLabel(UnitType type)
        {
            UnitSpec s = GetUnit(type);
            return s.Style switch
            {
                CombatStyle.Hybrid => $"HYBRID (MELEE + {(int)s.AttackRange})",
                CombatStyle.Ranged => $"RANGED ({(int)s.AttackRange})",
                _ => "MELEE"
            };
        }

        public static string GetCombatStyleLabel(UnitEntity u)
        {
            if (u.Type == UnitType.Champion || u.LtArchetype == LieutenantArchetype.GrandChampionOfficer)
                return $"HYBRID (MELEE + {(int)u.Spec.AttackRange})";
            if (u.LtArchetype == LieutenantArchetype.VanguardCaptain && u.Type == UnitType.Warden)
                return $"HYBRID (MELEE + {(int)u.Spec.AttackRange})";
            if (u.LtArchetype == LieutenantArchetype.RunebladeMarshal && u.Type == UnitType.Templar)
                return "MELEE • RUNIC";
            if (u.LtArchetype == LieutenantArchetype.AstralRanger && u.Spec.IsRanged)
                return $"RANGED ({(int)u.Spec.AttackRange}) • TWIN";
            return GetCombatStyleLabel(u.Type);
        }

        public static string GetUnitMagicSummary(UnitEntity u)
        {
            var parts = new System.Collections.Generic.List<string>(3);
            if (u.IsHero)
            {
                string sk = GetHeroSkillName(u.HeroLineage);
                string ul = GetHeroUltName(u.HeroLineage);
                string skDesc = u.HeroLineage switch
                {
                    HeroLineage.Warlord => $"{sk} (AoE 8.5s) & Lv.6 {ul} (Heal+Buff)",
                    HeroLineage.Shadowstalker => $"{sk} (4-Arrow Fan) & Lv.6 {ul} (7 Frost Bolts)",
                    HeroLineage.Archmage => $"{sk} (Slow Nova) & Lv.6 {ul} (Starfall+Heal)",
                    HeroLineage.ApexBehemoth => $"{sk} (AoE Crush) & Lv.6 {ul} (Heal+Shield+Buff)",
                    HeroLineage.VenomMatriarch => $"{sk} (5 Slow Globs) & Lv.6 {ul} (Corrosive AoE)",
                    HeroLineage.BroodSovereign => $"{sk} (Bio-Glaives) & Lv.6 {ul} (7 Glaives+Buff)",
                    HeroLineage.ElderCerebrate => $"{sk} (Psionic Slow) & Lv.6 {ul} (4 Scythes+Bomber)",
                    _ => $"{sk} (Ally Heal) & Lv.6 {ul} (Oathguard)"
                };
                parts.Add($"Hero: {skDesc} — Auto or tap Skill");
            }
            if (u.IsCommander)
            {
                string echoTag = u.Type switch
                {
                    UnitType.PaladinRider => "+Solar Smite",
                    UnitType.HorseArcher => "+Frost Volley",
                    UnitType.Champion => "+Archon Slam",
                    UnitType.Templar => "+Holy Smite",
                    UnitType.Warlock => "+Meteor",
                    UnitType.Cerebrate => "+Bile Nova",
                    UnitType.BroodQueen => "+Heal/Larva",
                    UnitType.HiveLeviathan => "+Tectonic Gore",
                    _ => ""
                };
                string guardTag = u.Type switch
                {
                    UnitType.PaladinRider => "2 Dawnstriders",
                    UnitType.HorseArcher => "2 Outriders",
                    UnitType.KnightRider => "2 Sunlances",
                    UnitType.HiveLeviathan => "2 Ravagers",
                    _ => u.Spec.IsXeno ? "2 Broodguards" : "2 Oathguards"
                };
                parts.Add(u.Spec.IsXeno
                    ? $"Commander: Hive Pulse (Buff+Shield{echoTag}) & Hive Call (Heal + {guardTag})"
                    : $"Commander: Warhorn (Buff+Shield{echoTag}) & War Banner (Heal + {guardTag})");
            }
            else if (u.LtArchetype == LieutenantArchetype.StormriderCaptain)
                parts.Add("Mounted Officer • Aura: +16% Move Speed & +15% Attack Dmg");
            else if (u.LtArchetype == LieutenantArchetype.VanguardCaptain)
                parts.Add("Officer Aura: +16% Attack Haste (Passive)");
            else if (u.LtArchetype == LieutenantArchetype.RunebladeMarshal)
                parts.Add(u.Type == UnitType.Warlock
                    ? "Officer Aura: +2.5 HP/s & +22% Armor"
                    : "Shockwave + Heal Pulse • Aura: +2.5 HP/s & +22% Armor");
            else if (u.LtArchetype == LieutenantArchetype.AstralRanger)
                parts.Add("Twin FrostBolt (Slows) • Aura: +28 Range & Frost");

            if (u.Type == UnitType.Champion || u.LtArchetype == LieutenantArchetype.GrandChampionOfficer)
                parts.Add("Archon Slam + Astral Storm + Cleave + FrostBolt + 1.85× Siege");
            else if (u.Type == UnitType.Dragon)
                parts.Add("Flying: Crosses water/forests, immune to ground melee • Splash Dragonfire (1.65× Siege)");
            else if (u.Type == UnitType.Ballista)
                parts.Add("Siege: Prioritizes buildings (2.75× dmg) • Outranges Watchtowers (268 > 235)");
            else if (u.Type == UnitType.KnightRider)
                parts.Add("Cavalry: Fast armored lancer • Eligible for Stormrider Captain & Hero!");
            else if (u.Type == UnitType.HorseArcher)
                parts.Add("Cavalry: Swift mounted archer specialist • Eligible for Starfall Warden & Hero!");
            else if (u.Type == UnitType.PaladinRider)
                parts.Add($"Cavalry: Mounted Holy Mend (+{(int)u.Spec.HealAmount} HP/{u.Spec.HealCooldown:F1}s) & +4 HP/s regen • Eligible for Dawnblade Lord & Hero!");
            else if (u.Type == UnitType.RoyalGuard)
                parts.Add("Passive: Sunshield reflects 22% melee damage back to attackers");
            else if (u.Type == UnitType.Sapper)
                parts.Add("Siege: Demolition bombs deal 2.8× splash damage to structures & towers");
            else if (u.Type == UnitType.Catapult)
                parts.Add("Siege: Extreme-range Brimstone Boulders (3.2× vs buildings) • Supports Bombard");
            else if (u.Type == UnitType.GryphonRider)
                parts.Add("Flying: Bouncing Chain Lightning hits 3 targets (ground & air)");
            else if (u.Type == UnitType.Berserker)
                parts.Add("Passive: Bloodlust cleave hits nearby frontline enemies");
            else if (u.Type == UnitType.Crossbowman)
                parts.Add("Passive: Pierces 60% armor • +25% vs Air & shreds Heavy tanks");
            else if (u.Type == UnitType.Warlock)
                parts.Add("Magic: Meteor AoE Strike & Ignite Fire Ring (Auto or Manual)");
            else if (u.Type == UnitType.Templar)
                parts.Add($"Magic: Holy Smite (AoE + Heal) & Holy Mend (+{(int)u.Spec.HealAmount} HP/{u.Spec.HealCooldown:F0}s)");
            else if (u.Type == UnitType.Acolyte)
                parts.Add($"Magic: Sunfire Orb, Aegis Ward (Shield) & Auto-Heal (+{(int)u.Spec.HealAmount} HP/{u.Spec.HealCooldown:F0}s)");
            else if (u.Type == UnitType.Spellbow)
                parts.Add("Magic: Frost Arrows (Auto-slows enemies 2.8s)");
            else if (u.Type == UnitType.Warden)
                parts.Add("Kit: Sword up close + Crossbow bolts at mid-range");
            else if (u.Type == UnitType.Scytheling)
                parts.Add("Swarm: Fast Bio-Creep predator (+18% speed & regen on Creep)");
            else if (u.Type == UnitType.AcidSpitter)
                parts.Add("Corrosive: Acid Glob splash slows foes • +35% vs Air");
            else if (u.Type == UnitType.Ravager)
                parts.Add("Juggernaut: Armored melee frontline with rapid bio-regeneration");
            else if (u.Type == UnitType.Mutalisk)
                parts.Add("Flying: Bouncing Bio-Glaives strike up to 3 enemies (ground & air)");
            else if (u.Type == UnitType.Cerebrate)
                parts.Add("Psionic: Bile Nova AoE slow & Spawn Broodlings (Auto or Manual)");
            else if (u.Type == UnitType.BileBomber)
                parts.Add("Detonator: Volatile toxic suicide blast (3× damage vs buildings)");
            else if (u.Type == UnitType.SporeLurker)
                parts.Add("Siege: 50% armor pierce spines; Burrow [B] for stealth, +35% DMG & +30% range");
            else if (u.Type == UnitType.BroodQueen)
                parts.Add("Hive Support: Transfuse heal, Inject Larva, Plant Bio-Creep [Alt+C] & +35% vs Air");
            else if (u.Type == UnitType.HiveLeviathan)
                parts.Add("Titan: Tectonic Gore AoE stomp, 2.4× Siege & heavy armored regeneration");
            else if (u.Type == UnitType.Broodlord)
                parts.Add("Flying Siege: Launches acid sacs that hatch swarming Scythelings");
            else if (u.Type == UnitType.VoidStinger)
                parts.Add("Assassin: +35% DMG vs Unarmored/Light & +20% Night Ambush bonus");
            else if (u.IsWorker)
                parts.Add(u.Spec.IsXeno
                    ? "Drone: Gather Timber/Ore or morph permanently into living Hive buildings"
                    : "Worker: Gather Timber/Ore, Build & Repair (Auto/Duties)");

            if (!u.IsHero && !u.IsWorker && !u.Spec.IsXeno && u.Spec.Tier == 1 && !u.IsSummoned)
                parts.Add("1/2 Arts — Train at 2nd Dojo or mount at Stables");
            else if (!u.IsHero && !u.IsWorker && u.CanAscendToHero && !u.IsLieutenant)
                parts.Add(u.Spec.IsXeno
                    ? (u.CanPromoteToLieutenant
                        ? "Apex Strain — Eligible for Hero (Overhive Lair) & Officer!"
                        : "Apex Strain — Eligible for Hero (Overhive Lair)!")
                    : (u.CanPromoteToLieutenant
                        ? "Veteran — Eligible for Hero (Altar) & Officer!"
                        : "Veteran — Eligible for Hero (Altar)!"));
            else if (parts.Count == 0)
                parts.Add("No active spells — Frontline melee fighter");

            return string.Join("  •  ", parts);
        }

        public static string GetUnitTooltip(UnitType type)
        {
            UnitSpec s = GetUnit(type);
            string role = type switch
            {
                UnitType.Peasant => "Worker: gathers Timber/Ore, constructs & repairs buildings.",
                UnitType.Footman => "Melee tank. Archery -> Bladewarden, Sanctum -> Dawnblade, Stables -> Sunlance.",
                UnitType.Archer => "Ranged kiter (+25% vs Air). Barracks -> Bladewarden, Sanctum -> Starweaver, Stables -> Windstrider.",
                UnitType.Acolyte => "Ranged healer (+22 HP/2s). Barracks -> Dawnblade, Archery -> Starweaver, Stables -> Dawnstrider.",
                UnitType.Warden => "Hybrid Melee+Ranged (135). Holds frontline, shoots mid-range. Eligible for Hero/Officer.",
                UnitType.Templar => "Melee Holy Battlemage. Auto-heals (+18 HP/4s) & +4.5 HP/s regen. Eligible for Hero/Officer.",
                UnitType.Spellbow => "Long-range Frost Archer (195). Slows foes 2.8s. Eligible for Hero/Officer.",
                UnitType.Champion => "Tri-Master (all 3 arts): Melee Cleave, FrostBolt, 1.85× Siege, +5 HP/s regen.",
                UnitType.KnightRider => "Mounted Lancer (Warhorse Stables): fast armored cavalry charger. Promotes to Stormrider Captain!",
                UnitType.HorseArcher => "Mounted Archer Specialist (Warhorse Stables): swift kiting bowman. Promotes to Starfall Warden!",
                UnitType.PaladinRider => "Mounted Dawnstrider (Warhorse Stables): fast healer + heavy lance. Promotes to Dawnblade Lord!",
                UnitType.Ballista => "Heavy Siege Engine (Blacksmith): 2.75× building damage, outranges Watchtowers (268 > 235), splashes foes.",
                UnitType.Catapult => "Brimstone Trebuchet (Siege Foundry): massive 3.2× siege splash & long-range bombardment (315 range).",
                UnitType.Berserker => "Fierce melee cleaver (Blacksmith): cleaves nearby foes; below 55% HP Bloodlust grants +39% attack speed & +18% move speed.",
                UnitType.Crossbowman => "Heavy Arbalest (Blacksmith): pierces 60% of enemy armor; excels vs armored tanks and air units.",
                UnitType.Warlock => "Arcane Pyromancer (Blacksmith): calls down Meteor AoE strikes and Ignite fire rings.",
                UnitType.GryphonRider => "Flying Skyclaw Griffin (Warhorse Stables, Keep T2+): fast aerial striker with Chain Lightning bolts.",
                UnitType.Dragon => "Flying Dragon (Wyrmspire): crosses rivers/forests, immune to melee, splash Dragonfire & 1.65× siege!",
                UnitType.BileBomber => "Volatile acid crawler (Spawning Pool): sprints in and self-detonates in wide toxic splash (3× vs buildings!).",
                UnitType.SporeLurker => "Armored spine-siege beast (Spore Nest, Tier 2): pierces 50% armor with slow splash spines (1.95× vs buildings); Burrow [B] for stealth, +35% DMG & +30% range!",
                UnitType.Drone => "Living Xeno worker: harvests Timber/Ore and morphs directly into Hive bio-structures.",
                UnitType.Scytheling => "Fast swarm raptor (Spawning Pool): swift flanking melee rusher with self-regen.",
                UnitType.AcidSpitter => "Ranged corrosive spitter (Spore Nest): splashes corrosive slow acid (+35% vs Air).",
                UnitType.Ravager => "Colossal chitin tank (Spawning Pool, Tier 2): massive HP/armor, cleaves ground foes, 1.55× siege.",
                UnitType.Mutalisk => "Flying Hive striker (Bio-Spire): bounces Bio-Glaives across clustered targets!",
                UnitType.Cerebrate => "Floating Hive lord (Overhive, Tier 2): psychic acid bolts, Bile Nova & Spawn Broodlings!",
                UnitType.BroodQueen => "Hive matriarch (Abyssal Den): anti-air acid spines (+35% vs Air), Transfuse (+85 HP) & Inject Larva!",
                UnitType.HiveLeviathan => "Colossal siege behemoth (Abyssal Den): 525 HP armored titan, Tectonic Gore & 2.4× siege!",
                UnitType.Sapper => "Volatile demolitionist (Siege Foundry): hurls alchemical fire flasks for 2.8× siege splash vs structures & clusters!",
                UnitType.Broodlord => "Flying siege monarch (Abyssal Den): bombards ground & towers from afar, hatching a Scytheling broodling on impact!",
                UnitType.DireWolf => "Swift forest predator: hunts in packs around borderland timberlines.",
                UnitType.CrystalBasilisk => "Armored frost-spit guardian: chills invaders protecting highland Relic shrines.",
                UnitType.MagmaBehemoth => "Volcanic titan mini-boss: telegraphs devastating Molten Slams across the crater floor.",
                UnitType.ForestGolem => "Ancient timber sentinel: high-armor melee guardian protecting frontier Relic glades.",
                UnitType.EmberDrake => "Volcanic flying drake: breathes splash fire across highland Relic ridges.",
                UnitType.VoidStalker => "Rift-touched shadow assassin: blinks toward intruders with Phase Strike and shields.",
                UnitType.BoneColossus => "Undead dread titan: cleaves frontline armies and telegraphs crushing Ossuary Slams.",
                UnitType.RoyalGuard => "Gilded royal defender (Barracks, Keep T2+): 430 HP, 8 Armor, Sunshield reflects 22% of melee damage back to attackers!",
                UnitType.VoidStinger => "Swift bio-assassin (Spawning Pool / Bio-Spire, Lair T2+): ultra-fast Chaos stinger blades shred Unarmored & Light backlines (+35%, +20% Night Ambush).",
                UnitType.CarapaceCharger => "Heavy armored quadruped ram (Chitin Foundry): high-speed shock cavalry (152 spd, 5 Armor) smashing fortifications (1.45×) & backlines.",
                UnitType.PlasmaMantis => "Long-range bio-sniper (Spore Nest, Lair T2+): pierces heavy armor from 225px with glowing emerald bio-plasma scythe volleys.",
                UnitType.ArtilleryBeetle => "Heavy corrosive siege mortar (Chitin Foundry, Lair T2+): fires high-arc acid shells (290px, 64px splash, 2.6× siege, slows foes).",
                UnitType.WraithScreecher => "Winged sonic interceptor (Bio-Spire): ultra-fast flyer unleashing bouncing cyan bio-shriek lightning arcs across sky & caster squads.",
                _ => s.Name
            };
            return $"{s.Name} (Tier {s.Tier}) — {GetCombatStyleLabel(type)}\nHP {(int)s.MaxHp} • DMG {(int)s.AttackDamage} • ARM {(int)s.Armor} • CD {s.AttackCooldown:F2}s\nCost: {s.TrainCostTimber} Timb • {s.TrainCostOre} Ore\n{role}";
        }

        public static string GetUnitCommandSummary(UnitType type)
        {
            string cmds = type switch
            {
                UnitType.Peasant => "Move • Timber / Ore / Build • Auto • Enter Dojo",
                UnitType.Drone => "Move • Timber / Ore • Morph Building • Auto",
                UnitType.Ballista or UnitType.Catapult or UnitType.Sapper or UnitType.Dragon or UnitType.HiveLeviathan or UnitType.Broodlord or UnitType.BileBomber or UnitType.ArtilleryBeetle
                    => "Move • A-Move [V] • Defend (Hold) • Patrol [L] • Stop • Bombard Ground",
                UnitType.SporeLurker => "Move • A-Move [V] • Defend (Hold) • Patrol [L] • Stop • Bombard Ground • Burrow [B]",
                UnitType.BroodQueen => "Move • A-Move [V] • Defend (Hold) • Patrol [L] • Stop • Plant Creep Node",
                _ => "Move • A-Move [V] • Defend (Hold) • Patrol [L] • Stop"
            };
            string magic = type switch
            {
                UnitType.Acolyte => "Sunfire Orb • Aegis Ward • Auto-Heal",
                UnitType.Templar => "Holy Smite (AoE+Heal) • Holy Mend",
                UnitType.Spellbow => "Frost Arrows (Slow 2.8s)",
                UnitType.Warden => "Blade + Crossbow Hybrid",
                UnitType.Champion => "Archon Slam • Astral Storm • Cleave • FrostBolt",
                UnitType.PaladinRider => "Mounted Holy Mend • Self-Regen",
                UnitType.Dragon => "DragonFire Splash (1.65× Siege) • Flying",
                UnitType.GryphonRider => "Chain Lightning • Flying",
                UnitType.Warlock => "Meteor AoE • Ignite Blast",
                UnitType.Berserker => "Bloodlust Cleave",
                UnitType.RoyalGuard => "Sunshield (22% Melee Reflect)",
                UnitType.Sapper => "Fire Flask (2.8× Siege Splash)",
                UnitType.BileBomber => "Detonate (3× Bldg Splash)",
                UnitType.SporeLurker => "Burrow Stealth • +30% Rng • Siege Spines",
                UnitType.AcidSpitter => "Corrosive Acid Slow",
                UnitType.Mutalisk => "Bouncing Bio-Glaive • Flying",
                UnitType.Cerebrate => "Bile Nova • Spawn Broodlings",
                UnitType.BroodQueen => "Transfuse Heal • Inject Larva • Creep Node",
                UnitType.Broodlord => "Siege Bombard • Hatch Scytheling • Flying",
                UnitType.HiveLeviathan => "Tectonic Gore • 2.4× Siege",
                UnitType.VoidStinger => "Chaos Ambush (+35% vs Light, +20% Night)",
                UnitType.CarapaceCharger => "Ram Charge (1.45× Bldg • Fast Heavy)",
                UnitType.PlasmaMantis => "Emerald Plasma (Long-Range AP)",
                UnitType.ArtilleryBeetle => "Acid Mortar (2.6× Siege • Slow Splash)",
                UnitType.WraithScreecher => "Chain Shriek (Bouncing Anti-Air) • Flying",
                _ => ""
            };
            return string.IsNullOrEmpty(magic) ? $"CMDS: {cmds}" : $"CMDS: {cmds}\nMAGIC: {magic}";
        }

        public static string GetUnitMagicShortTag(UnitEntity u)
        {
            if (u.IsHero) return $"{GetHeroSkillName(u.HeroLineage)} / {GetHeroUltName(u.HeroLineage)}";
            if (u.IsCommander) return u.Spec.IsXeno ? "Hive Pulse / Hive Call" : "Warhorn / Banner";
            if (u.Type == UnitType.Dragon) return "Fire Breath";
            if (u.Type == UnitType.Ballista) return "Siege 2.75×";
            if (u.Type == UnitType.Catapult) return "Siege 3.2×";
            if (u.Type == UnitType.GryphonRider) return "Chain Bolt";
            if (u.Type == UnitType.Berserker) return "Bloodlust";
            if (u.Type == UnitType.Crossbowman) return "60% Pierce";
            if (u.Type == UnitType.Warlock) return "Meteor / Ignite";
            if (u.Type == UnitType.Cerebrate) return "Bile / Brood";
            if (u.Type == UnitType.BroodQueen) return "Transfuse / Larva";
            if (u.Type == UnitType.HiveLeviathan) return "Tectonic Gore";
            if (u.Type == UnitType.Broodlord) return "Broodling Spawn";
            if (u.Type == UnitType.Sapper) return "Fire Flask AoE";
            if (u.Type == UnitType.RoyalGuard) return "22% Reflect";
            if (u.Type == UnitType.VoidStinger) return "Chaos Ambush";
            if (u.Type == UnitType.CarapaceCharger) return "Ram Charge";
            if (u.Type == UnitType.PlasmaMantis) return "Plasma AP";
            if (u.Type == UnitType.ArtilleryBeetle) return "Siege 2.6×";
            if (u.Type == UnitType.WraithScreecher) return "Chain Shriek";
            if (u.Type == UnitType.BileBomber) return "Acid Blast";
            if (u.Type == UnitType.SporeLurker) return "Spine Siege";
            if (u.Type == UnitType.Mutalisk) return "Bio-Glaive";
            if (u.Type == UnitType.AcidSpitter) return "Acid Slow";
            if (u.Type == UnitType.Ravager) return "Bio-Cleave";
            if (u.Type == UnitType.Champion || u.LtArchetype == LieutenantArchetype.GrandChampionOfficer) return "Slam / Storm";
            if (u.LtArchetype == LieutenantArchetype.StormriderCaptain) return "Charge Aura";
            if (u.LtArchetype == LieutenantArchetype.VanguardCaptain) return "Haste Aura";
            if (u.LtArchetype == LieutenantArchetype.RunebladeMarshal) return "Heal + Wave";
            if (u.LtArchetype == LieutenantArchetype.AstralRanger) return "Twin Frost";
            if (u.Type == UnitType.Templar) return "Smite + Mend";
            if (u.Type == UnitType.Warden) return "Blade + Bolt";
            if (u.Type == UnitType.KnightRider) return "Mounted Charge";
            if (u.Type == UnitType.HorseArcher) return "Mounted Volley";
            if (u.Type == UnitType.PaladinRider) return "Holy Mend";
            if (u.Type == UnitType.Acolyte) return "Sunfire / Ward";
            if (u.Type == UnitType.Spellbow) return "Frost Slow";
            return "";
        }

        public static int GetMaxUpgradeLevel(UpgradeKind kind) => kind switch
        {
            UpgradeKind.Weapons or UpgradeKind.Armor => MaxUpgradeLevel,
            UpgradeKind.ArcaneMastery or UpgradeKind.SacredVigor or UpgradeKind.FortifiedMasonry
                or UpgradeKind.TimberAxes or UpgradeKind.WarBarding or UpgradeKind.DragonfireScale
                or UpgradeKind.SiegeEngineering or UpgradeKind.BattleTactics or UpgradeKind.KeepTierUpgrade => MaxBuildingMagicLevel,
            _ => 0
        };

        public static string GetKeepTierName(int tier) => GetKeepTierName(tier, RaceId.IronCrown);

        public static string GetKeepTierName(int tier, RaceId race) => race == RaceId.XenoHive
            ? (tier switch { 2 => "Lair", 3 => "Apex Overhive", _ => "Overhive" })
            : (tier switch { 2 => "Stronghold", 3 => "Grand Citadel", _ => "Keep" });

        public static bool IsXenoBuilding(BuildingType bt) => GetBuilding(bt).IsOrganic;
        public static bool IsXenoUnit(UnitType ut) => GetUnit(ut).IsXeno;

        public static (int minKeepTier, BuildingType? reqBuilding) GetBuildingRequirement(BuildingType bt) => bt switch
        {
            BuildingType.ArcaneSanctum => (1, BuildingType.LumberMill),
            BuildingType.Blacksmith => (1, BuildingType.Barracks),
            BuildingType.Stables => (1, BuildingType.Barracks),
            BuildingType.AltarOfLords => (2, BuildingType.Barracks),
            BuildingType.DragonRoost => (2, BuildingType.AltarOfLords),
            BuildingType.SiegeWorkshop => (2, BuildingType.Blacksmith),
            BuildingType.SporeNest => (1, BuildingType.SpawningPool),
            BuildingType.SporeCannon => (1, BuildingType.SporeNest),
            BuildingType.EvoChamber => (1, BuildingType.SpawningPool),
            BuildingType.ChitinFoundry => (1, BuildingType.SpawningPool),
            BuildingType.SynapseSpire => (2, BuildingType.SpawningPool),
            BuildingType.BioSpire => (2, BuildingType.SpawningPool),
            BuildingType.AbyssalDen => (2, BuildingType.SpawningPool),
            _ => (1, null)
        };

        public static string GetBuildingRequirementText(BuildingType bt)
        {
            var (minKeep, reqB) = GetBuildingRequirement(bt);
            if (minKeep <= 1 && !reqB.HasValue) return "";
            RaceId race = IsXenoBuilding(bt) ? RaceId.XenoHive : RaceId.IronCrown;
            if (minKeep >= 2 && reqB.HasValue)
                return $"Need {GetKeepTierName(minKeep, race)} + {GetBuilding(reqB.Value).ShortName}";
            if (minKeep >= 2)
                return $"Need {GetKeepTierName(minKeep, race)}";
            return $"Need {GetBuilding(reqB!.Value).ShortName}";
        }

        public static string GetBuildingUnlocksSummary(BuildingType bt) => bt switch
        {
            BuildingType.Keep => "Peasants, Call to Arms, Keep Tier upgrades",
            BuildingType.Hovel => "+5 Pop (+7 with Masonry)",
            BuildingType.LumberMill => "Timber Drop-off, Masonry, Keen Axes; unlocks Sanctum",
            BuildingType.Barracks => "Shieldguard, Officer Dojo, Sunshield Bulwark (T2), War Drums",
            BuildingType.ArcheryRange => "Longbowman, Ranged Dojo",
            BuildingType.Watchtower => "Base Defense (upgrades to Frost / Cannon)",
            BuildingType.Blacksmith => "Weapons/Armor/Siege tech, Ballista, Ironbreaker, Arbalest, Pyromancer",
            BuildingType.Stables => "Mounted Cavalry, Stormrider, Skyclaw Griffin (T2)",
            BuildingType.ArcaneSanctum => "Sunpriest, Arcane Dojo, Arcane Mastery",
            BuildingType.AltarOfLords => "Hero Ascension (max 3), Hero Revival, Sacred Vigor",
            BuildingType.SiegeWorkshop => "Ballista, Sapper, Trebuchet",
            BuildingType.DragonRoost => "Emberwyrm Dragon, Volcanic Scales",
            BuildingType.Overhive => "Drones, Larva Inject, Hive Tier upgrades, Hero Ascend/Revive (T2), Synapse Lord (T2)",
            BuildingType.BroodPit => "+5 Pop (+7 with Bio-Walls Lv.2), Bio-Creep",
            BuildingType.SpawningPool => "Scytheling, Bile Bomber, Ravager (T2), Void Stinger (T2), Adrenal Glands",
            BuildingType.SpineCrawler => "Living Bio-Defense (upgrades to Venom Spine Crown)",
            BuildingType.SporeNest => "Acid Spitter, Spore Lurker (T2), Bio-Mantis (T2)",
            BuildingType.EvoChamber => "Claws, Bio-Carapace, Venom & Siege Upgrades",
            BuildingType.SporeCannon => "Anti-Air Defense (upgrades to Bio-Plasma Spire)",
            BuildingType.ChitinFoundry => "Chitin Charger (Shock), Bile Mortar (T2+ Siege), Chitin Tech",
            BuildingType.SynapseSpire => "Hero Ascend/Revive, Creep Pulse, Ally Regen/Haste Aura",
            BuildingType.MyceliumExtractor => "Forward Resource Drop-Off + Passive +4 Timb/Ore Trickle",
            BuildingType.BioSpire => "Vesperwing, Void Shrieker (Sonic AA), Void Stinger",
            BuildingType.AbyssalDen => "Brood Queen, Spore Broodlord, Hive Leviathan",
            _ => ""
        };

        public static BuildingType GetUpgradeRequiredBuilding(UpgradeKind kind) => GetUpgradeRequiredBuilding(kind, RaceId.IronCrown);

        public static BuildingType GetUpgradeRequiredBuilding(UpgradeKind kind, RaceId race)
        {
            if (race == RaceId.XenoHive)
            {
                return kind switch
                {
                    UpgradeKind.KeepTierUpgrade => BuildingType.Overhive,
                    UpgradeKind.BattleTactics => BuildingType.SpawningPool,
                    _ => BuildingType.EvoChamber
                };
            }
            return kind switch
            {
                UpgradeKind.ArcaneMastery => BuildingType.ArcaneSanctum,
                UpgradeKind.SacredVigor => BuildingType.AltarOfLords,
                UpgradeKind.FortifiedMasonry or UpgradeKind.TimberAxes => BuildingType.LumberMill,
                UpgradeKind.WarBarding => BuildingType.Stables,
                UpgradeKind.DragonfireScale => BuildingType.DragonRoost,
                UpgradeKind.BattleTactics => BuildingType.Barracks,
                UpgradeKind.KeepTierUpgrade => BuildingType.Keep,
                _ => BuildingType.Blacksmith
            };
        }

        public static string GetUpgradeShortName(UpgradeKind kind) => GetUpgradeShortName(kind, RaceId.IronCrown);

        public static string GetUpgradeShortName(UpgradeKind kind, RaceId race)
        {
            if (race == RaceId.XenoHive)
            {
                return kind switch
                {
                    UpgradeKind.Weapons => "Claws",
                    UpgradeKind.Armor => "Carapace",
                    UpgradeKind.ArcaneMastery => "Acid Glands",
                    UpgradeKind.BattleTactics => "Adrenal",
                    UpgradeKind.KeepTierUpgrade => "Hive Tier",
                    UpgradeKind.FortifiedMasonry => "Bio-Walls",
                    UpgradeKind.TimberAxes => "Harvesting",
                    UpgradeKind.SacredVigor => "Hive Regen",
                    UpgradeKind.WarBarding => "Barding",
                    UpgradeKind.DragonfireScale => "Wing Chitin",
                    UpgradeKind.SiegeEngineering => "Spore Sacs",
                    _ => GetUpgradeShortName(kind, RaceId.IronCrown)
                };
            }
            return kind switch
            {
                UpgradeKind.Weapons => "Weapons",
                UpgradeKind.Armor => "Armor",
                UpgradeKind.ArcaneMastery => "Arcane",
                UpgradeKind.SacredVigor => "Vigor",
                UpgradeKind.FortifiedMasonry => "Masonry",
                UpgradeKind.TimberAxes => "Keen Axes",
                UpgradeKind.WarBarding => "Barding",
                UpgradeKind.DragonfireScale => "Volcanic Scales",
                UpgradeKind.SiegeEngineering => "Torsion",
                UpgradeKind.BattleTactics => "War Drums",
                UpgradeKind.KeepTierUpgrade => "Keep Tier",
                _ => "Upgrade"
            };
        }

        public static (int timber, int ore) GetUpgradeCost(int currentLevel) => GetUpgradeCost(UpgradeKind.Weapons, currentLevel);

        public static (int timber, int ore) GetUpgradeCost(UpgradeKind kind, int currentLevel) => kind switch
        {
            UpgradeKind.ArcaneMastery => currentLevel switch { 0 => (55, 80), 1 => (90, 130), _ => (9999, 9999) },
            UpgradeKind.SacredVigor => currentLevel switch { 0 => (60, 90), 1 => (100, 140), _ => (9999, 9999) },
            UpgradeKind.FortifiedMasonry => currentLevel switch { 0 => (75, 65), 1 => (120, 105), _ => (9999, 9999) },
            UpgradeKind.TimberAxes => currentLevel switch { 0 => (45, 50), 1 => (75, 90), _ => (9999, 9999) },
            UpgradeKind.WarBarding => currentLevel switch { 0 => (65, 85), 1 => (105, 135), _ => (9999, 9999) },
            UpgradeKind.DragonfireScale => currentLevel switch { 0 => (95, 120), 1 => (145, 180), _ => (9999, 9999) },
            UpgradeKind.SiegeEngineering => currentLevel switch { 0 => (70, 90), 1 => (110, 140), _ => (9999, 9999) },
            UpgradeKind.BattleTactics => currentLevel switch { 0 => (60, 75), 1 => (95, 125), _ => (9999, 9999) },
            UpgradeKind.KeepTierUpgrade => currentLevel switch { 0 => (120, 140), 1 => (210, 240), _ => (9999, 9999) },
            _ => currentLevel switch { 0 => (40, 70), 1 => (70, 110), 2 => (100, 160), _ => (9999, 9999) }
        };

        public static float GetUpgradeTime(int currentLevel) => GetUpgradeTime(UpgradeKind.Weapons, currentLevel);

        public static float GetUpgradeTime(UpgradeKind kind, int currentLevel) => kind switch
        {
            UpgradeKind.ArcaneMastery => currentLevel == 0 ? 8.0f : 11.0f,
            UpgradeKind.SacredVigor => currentLevel == 0 ? 8.5f : 11.5f,
            UpgradeKind.FortifiedMasonry => currentLevel == 0 ? 8.0f : 11.0f,
            UpgradeKind.TimberAxes => currentLevel == 0 ? 6.5f : 9.0f,
            UpgradeKind.WarBarding => currentLevel == 0 ? 8.0f : 11.0f,
            UpgradeKind.DragonfireScale => currentLevel == 0 ? 9.5f : 12.5f,
            UpgradeKind.SiegeEngineering => currentLevel == 0 ? 8.5f : 11.5f,
            UpgradeKind.BattleTactics => currentLevel == 0 ? 7.5f : 10.5f,
            UpgradeKind.KeepTierUpgrade => currentLevel == 0 ? 9.5f : 13.0f,
            _ => currentLevel switch { 0 => 7.0f, 1 => 9.5f, 2 => 12.0f, _ => 12.0f }
        };

        public static string GetUpgradeTooltip(UpgradeKind kind, int currentLevel) => GetUpgradeTooltip(kind, currentLevel, RaceId.IronCrown);

        public static string GetUpgradeEffectText(UpgradeKind kind, RaceId race) => kind switch
        {
            UpgradeKind.Weapons => race == RaceId.XenoHive ? "+18% claw, acid & spine damage for all Hive organisms per level." : "+18% attack damage for all friendly units per level.",
            UpgradeKind.Armor => race == RaceId.XenoHive ? "+2 chitin carapace armor for all Hive organisms per level." : "+2 armor for all friendly units per level.",
            UpgradeKind.ArcaneMastery => race == RaceId.XenoHive ? "+25% corrosive bile & acid potency, +0.8s slow per level." : "+25% magic healing & spell damage, +0.8s Frost slow per level.",
            UpgradeKind.SacredVigor => "-15% Hero skill/ult cooldown, +2 HP/s regen, +15% Hero XP per level.",
            UpgradeKind.FortifiedMasonry => "+25% building Max HP, +20% Tower damage & +15% range per level. Lv.2 adds +2 Pop Cap per housing!",
            UpgradeKind.TimberAxes => race == RaceId.XenoHive ? "+35% Drone harvest speed & +4 Timber/Ore carry per level." : "+35% Peasant gather speed & +4 Timber/Ore carry capacity per level.",
            UpgradeKind.WarBarding => "+15% Cavalry move speed & +3 Armor for mounted units per level.",
            UpgradeKind.DragonfireScale => race == RaceId.XenoHive ? "+60 Max HP for all flying Hive organisms per level." : "+25% Dragon splash radius & +60 Max HP for all flying units per level.",
            UpgradeKind.SiegeEngineering => "+22% Siege attack range & +30% building damage per level.",
            UpgradeKind.BattleTactics => race == RaceId.XenoHive ? "+20% Hive aura radius & -18% Synapse Lord/Hero skill cooldowns per level." : "+20% Officer Aura radius & -18% unit special skill cooldowns per level.",
            UpgradeKind.KeepTierUpgrade => race == RaceId.XenoHive ? "Overhive -> Lair -> Apex Overhive: +260 HP, +3 Pop/tier. Unlocks Ravager, Lurker, Bio-Spire, Den & Heroes." : "Keep -> Stronghold -> Citadel: +260 HP, +3 Pop/tier. Unlocks Altar, Foundry, Bulwark, Griffins & Wyrmspire.",
            _ => ""
        };

        public static string GetUpgradeTooltip(UpgradeKind kind, int currentLevel, RaceId race)
        {
            string bName = GetBuilding(GetUpgradeRequiredBuilding(kind, race)).Name;
            int max = GetMaxUpgradeLevel(kind);
            var (t, o) = GetUpgradeCost(kind, currentLevel);
            string cost = currentLevel >= max ? "MAX LEVEL" : $"Cost: {t} Timb • {o} Ore ({GetUpgradeTime(kind, currentLevel):F0}s at {bName})";
            string effect = GetUpgradeEffectText(kind, race);
            return $"{GetUpgradeShortName(kind, race)} ({currentLevel}/{max}) — {bName}\n{cost}\n{effect}";
        }

        // Strictly sorted Tier I (Eco -> Military) -> Tier II -> Tier III like classic RTS command cards
        public static readonly BuildingType[] BuildableList =
        {
            // Tier I — Basics & Defense
            BuildingType.Hovel,
            BuildingType.LumberMill,
            BuildingType.Barracks,
            BuildingType.ArcheryRange,
            BuildingType.Watchtower,
            // Tier II — Forges, Cavalry, Magic & Heroes
            BuildingType.Blacksmith,
            BuildingType.Stables,
            BuildingType.ArcaneSanctum,
            BuildingType.AltarOfLords,
            // Tier III — Heavy Siege & Sky Dominion
            BuildingType.SiegeWorkshop,
            BuildingType.DragonRoost
        };

        public static readonly BuildingType[] XenoBuildableList =
        {
            // Tier I — Brood Basics, Economy & Defense
            BuildingType.BroodPit,
            BuildingType.MyceliumExtractor,
            BuildingType.SpawningPool,
            BuildingType.SpineCrawler,
            // Tier II — Evolved Ground, Siege Forge & Creep Defense
            BuildingType.SporeNest,
            BuildingType.EvoChamber,
            BuildingType.ChitinFoundry,
            BuildingType.SporeCannon,
            // Tier III — Psionic Altar, Sky & Apex Leviathans
            BuildingType.SynapseSpire,
            BuildingType.BioSpire,
            BuildingType.AbyssalDen
        };

        public static int GetBuildingVisualTier(BuildingType bt) => bt switch
        {
            BuildingType.DragonRoost or BuildingType.SiegeWorkshop or BuildingType.BioSpire or BuildingType.AbyssalDen => 3,
            BuildingType.Blacksmith or BuildingType.Stables or BuildingType.ArcaneSanctum or BuildingType.AltarOfLords
                or BuildingType.SporeNest or BuildingType.EvoChamber or BuildingType.SporeCannon
                or BuildingType.ChitinFoundry or BuildingType.SynapseSpire => 2,
            _ => 1
        };

        public static TowerUpgradeMode[] GetTowerUpgradeModes(BuildingType bt) => bt switch
        {
            BuildingType.Watchtower => new[] { TowerUpgradeMode.ArcaneFrost, TowerUpgradeMode.HeavyCannon },
            BuildingType.SpineCrawler => new[] { TowerUpgradeMode.VenomAcid },
            BuildingType.SporeCannon => new[] { TowerUpgradeMode.BioPlasma },
            _ => Array.Empty<TowerUpgradeMode>()
        };

        public static string GetTowerUpgradeName(TowerUpgradeMode mode) => mode switch
        {
            TowerUpgradeMode.ArcaneFrost => "Arcane Frost Spire",
            TowerUpgradeMode.HeavyCannon => "Iron Cannon Bastion",
            TowerUpgradeMode.VenomAcid => "Venom Spine Crown",
            TowerUpgradeMode.BioPlasma => "Bio-Plasma Spire",
            _ => "Base Tower"
        };

        public static (int timber, int ore) GetTowerUpgradeCost(TowerUpgradeMode mode) => mode switch
        {
            TowerUpgradeMode.ArcaneFrost => (65, 85),
            TowerUpgradeMode.HeavyCannon => (80, 95),
            TowerUpgradeMode.VenomAcid => (65, 75),
            TowerUpgradeMode.BioPlasma => (80, 95),
            _ => (0, 0)
        };

        public static float GetTowerUpgradeTime(TowerUpgradeMode mode) => mode switch
        {
            TowerUpgradeMode.ArcaneFrost => 7.5f,
            TowerUpgradeMode.HeavyCannon => 8.0f,
            TowerUpgradeMode.VenomAcid => 7.0f,
            TowerUpgradeMode.BioPlasma => 8.0f,
            _ => 0f
        };

        public static string GetTowerUpgradeTooltip(TowerUpgradeMode mode) => mode switch
        {
            TowerUpgradeMode.ArcaneFrost => "Arcane Frost Spire: Slows foes on hit, +25% range, +35% dmg & +160 HP.",
            TowerUpgradeMode.HeavyCannon => "Iron Cannon Bastion: Heavy AoE splash cannonballs, +65% dmg & +240 HP.",
            TowerUpgradeMode.VenomAcid => "Venom Spine Crown: Corrosive wider acid splash, +50% dmg & +180 HP.",
            TowerUpgradeMode.BioPlasma => "Bio-Plasma Spire: Rapid anti-air plasma bolts (1.85× vs Flying), +45% dmg & +190 HP.",
            _ => ""
        };

        public static int GetMerchantItemCost(MerchantItemKind item) => item switch
        {
            MerchantItemKind.HealingSalve => 45,
            MerchantItemKind.TownPortal => 65,
            MerchantItemKind.OrbOfVenom => 80,
            _ => 50
        };

        public static string GetMerchantItemName(MerchantItemKind item) => item switch
        {
            MerchantItemKind.HealingSalve => "Salve",
            MerchantItemKind.TownPortal => "Portal",
            MerchantItemKind.OrbOfVenom => "Venom Orb",
            _ => "Item"
        };

        public static string GetMerchantItemTooltip(MerchantItemKind item) => item switch
        {
            MerchantItemKind.HealingSalve => "Healing Salve (45 Ore): Carry in Hero slot [C]/[N]; restores +180 HP to Hero & nearby allies (165px).",
            MerchantItemKind.TownPortal => "Scroll of Town Portal (65 Ore): Carry in Hero slot [C]/[N]; teleports Hero & army (195px) to your Keep/Overhive.",
            MerchantItemKind.OrbOfVenom => "Orb of Venom (80 Ore): Permanent +8 DMG, toxic slow & 44px splash on every attack!",
            _ => ""
        };

        public static string GetConsumableName(HeroConsumableKind kind) => kind switch
        {
            HeroConsumableKind.HealingSalve => "Healing Salve",
            HeroConsumableKind.TownPortal => "Town Portal",
            HeroConsumableKind.ScrollOfProtection => "Ward Scroll",
            _ => ""
        };

        public static string GetConsumableShort(HeroConsumableKind kind) => kind switch
        {
            HeroConsumableKind.HealingSalve => "SALVE",
            HeroConsumableKind.TownPortal => "PORTAL",
            HeroConsumableKind.ScrollOfProtection => "WARD",
            _ => ""
        };

        public static string GetConsumableSummary(HeroConsumableKind kind) => kind switch
        {
            HeroConsumableKind.HealingSalve => "Restores +180 HP to Hero & nearby allies (165px).",
            HeroConsumableKind.TownPortal => "Teleports Hero & nearby army (195px) straight home to Keep/Overhive.",
            HeroConsumableKind.ScrollOfProtection => "Grants +120 Shield (14s) to Hero & nearby allies (260px).",
            _ => ""
        };

        public static string GetTalentName(HeroTalent talent) => talent switch
        {
            HeroTalent.VanguardMight => "Might",
            HeroTalent.ArcaneSwiftness => "Swift",
            HeroTalent.TitanResilience => "Titan",
            HeroTalent.WarcallerAura => "Warcall",
            _ => ""
        };

        public static string GetTalentTooltip(HeroTalent talent) => talent switch
        {
            HeroTalent.VanguardMight => "Lv.3 Talent — Vanguard Might: Permanent +18% Attack DMG & +2 Armor.",
            HeroTalent.ArcaneSwiftness => "Lv.3 Talent — Arcane Swiftness: -22% Skill/Ult cooldown & +15% Move Speed.",
            HeroTalent.TitanResilience => "Lv.6 Talent — Titan Resilience: Permanent +160 Max HP & +4 HP/s regen.",
            HeroTalent.WarcallerAura => "Lv.6 Talent — Warcaller Aura: Nearby allies (210px) gain +14% DMG & +10% Move Speed.",
            _ => ""
        };

        public static CommanderDoctrine[] GetDoctrinesForRace(RaceId race) => race == RaceId.XenoHive
            ? new[] { CommanderDoctrine.Default, CommanderDoctrine.SwarmSurge, CommanderDoctrine.ApexBrood }
            : new[] { CommanderDoctrine.Default, CommanderDoctrine.IronVanguard, CommanderDoctrine.SkyAndSiege };

        public static string GetDoctrineName(CommanderDoctrine doc) => doc switch
        {
            CommanderDoctrine.IronVanguard => "Vanguard",
            CommanderDoctrine.SkyAndSiege => "Sky & Siege",
            CommanderDoctrine.SwarmSurge => "Swarm Rush",
            CommanderDoctrine.ApexBrood => "Apex Brood",
            _ => "Balanced"
        };

        public static string GetDoctrineTooltip(CommanderDoctrine doc) => doc switch
        {
            CommanderDoctrine.IronVanguard => "Iron Vanguard: +15% infantry HP, +12% melee DMG, +1.5 Armor near Heroes/Officers & -25% Militia CD.",
            CommanderDoctrine.SkyAndSiege => "Sky & Siege: -15% Siege/Dragon/Griffin train time, +20% building DMG & +12% Siege/Air range.",
            CommanderDoctrine.SwarmSurge => "Swarm Rush: +12% Scytheling/Bile speed, +15% Scytheling creep DMG & +1 starting Overhive Larva.",
            CommanderDoctrine.ApexBrood => "Apex Brood: +16% HP on Ravager, Queen, Leviathan & Synapse Lord + extra Bio-Regen.",
            _ => "Balanced: Standard faction training & stats."
        };

        public static BuildingType[] GetBuildableList(RaceId race) =>
            race == RaceId.XenoHive ? XenoBuildableList : BuildableList;

        public static DamageType GetUnitDamageType(UnitEntity u)
        {
            if (u.IsHero || u.Faction == FactionId.Neutral || u.Type == UnitType.VoidStinger) return DamageType.Chaos;
            if (u.Spec.IsSiege || u.Type is UnitType.BileBomber or UnitType.SporeLurker or UnitType.HiveLeviathan or UnitType.Sapper or UnitType.Broodlord or UnitType.ArtilleryBeetle) return DamageType.Siege;
            if (u.Type is UnitType.Acolyte or UnitType.Spellbow or UnitType.Warlock or UnitType.Dragon or UnitType.GryphonRider or UnitType.Cerebrate or UnitType.BroodQueen or UnitType.WraithScreecher) return DamageType.Magic;
            if (u.Spec.IsRanged) return DamageType.Pierce;
            return DamageType.Normal;
        }

        public static ArmorType GetUnitArmorType(UnitEntity u)
        {
            if (u.IsHero) return ArmorType.Hero;
            if (u.Spec.IsSiege && u.Type != UnitType.HiveLeviathan) return ArmorType.Fortified;
            if (u.Spec.Armor >= 5f || u.Type is UnitType.Ravager or UnitType.HiveLeviathan or UnitType.ForestGolem or UnitType.BoneColossus or UnitType.CrystalBasilisk or UnitType.MagmaBehemoth or UnitType.CarapaceCharger) return ArmorType.Heavy;
            if (u.Spec.Armor >= 1f || u.Spec.IsFlying) return ArmorType.Light;
            return ArmorType.Unarmored;
        }

        public static DamageType GetUnitSpecDamageType(UnitSpec spec)
        {
            if (spec.Type is UnitType.VoidStinger
                or UnitType.ForestGolem or UnitType.EmberDrake or UnitType.VoidStalker
                or UnitType.BoneColossus or UnitType.DireWolf or UnitType.CrystalBasilisk or UnitType.MagmaBehemoth)
                return DamageType.Chaos;
            if (spec.IsSiege || spec.Type is UnitType.BileBomber or UnitType.SporeLurker or UnitType.HiveLeviathan or UnitType.Sapper or UnitType.Broodlord or UnitType.ArtilleryBeetle) return DamageType.Siege;
            if (spec.Type is UnitType.Acolyte or UnitType.Spellbow or UnitType.Warlock or UnitType.Dragon or UnitType.GryphonRider or UnitType.Cerebrate or UnitType.BroodQueen or UnitType.WraithScreecher) return DamageType.Magic;
            if (spec.IsRanged) return DamageType.Pierce;
            return DamageType.Normal;
        }

        public static ArmorType GetUnitSpecArmorType(UnitSpec spec)
        {
            if (spec.IsSiege && spec.Type != UnitType.HiveLeviathan) return ArmorType.Fortified;
            if (spec.Armor >= 5f || spec.Type is UnitType.Ravager or UnitType.HiveLeviathan or UnitType.ForestGolem or UnitType.BoneColossus or UnitType.CrystalBasilisk or UnitType.MagmaBehemoth or UnitType.CarapaceCharger) return ArmorType.Heavy;
            if (spec.Armor >= 1f || spec.IsFlying) return ArmorType.Light;
            return ArmorType.Unarmored;
        }

        public static float GetDamageArmorMultiplier(DamageType dmg, ArmorType armor) => dmg switch
        {
            DamageType.Chaos => 1.00f,
            DamageType.Normal => armor switch
            {
                ArmorType.Unarmored => 1.10f,
                ArmorType.Light => 1.15f,
                ArmorType.Heavy => 1.00f,
                ArmorType.Fortified => 0.80f,
                ArmorType.Hero => 1.00f,
                _ => 1.00f
            },
            DamageType.Pierce => armor switch
            {
                ArmorType.Unarmored => 1.20f,
                ArmorType.Light => 1.25f,
                ArmorType.Heavy => 0.85f,
                ArmorType.Fortified => 0.75f,
                ArmorType.Hero => 1.00f,
                _ => 1.00f
            },
            DamageType.Magic => armor switch
            {
                ArmorType.Unarmored => 1.10f,
                ArmorType.Light => 0.95f,
                ArmorType.Heavy => 1.25f,
                ArmorType.Fortified => 0.80f,
                ArmorType.Hero => 0.90f,
                _ => 1.00f
            },
            DamageType.Siege => armor switch
            {
                ArmorType.Unarmored => 1.15f,
                ArmorType.Light => 0.95f,
                ArmorType.Heavy => 0.95f,
                ArmorType.Fortified => 1.35f,
                ArmorType.Hero => 0.85f,
                _ => 1.00f
            },
            _ => 1.00f
        };

        public static string GetDamageTypeName(DamageType d) => d switch
        {
            DamageType.Normal => "Normal",
            DamageType.Pierce => "Pierce",
            DamageType.Magic => "Magic",
            DamageType.Siege => "Siege",
            DamageType.Chaos => "Chaos",
            _ => "Normal"
        };

        public static string GetArmorTypeName(ArmorType a) => a switch
        {
            ArmorType.Unarmored => "Unarmored",
            ArmorType.Light => "Light",
            ArmorType.Heavy => "Heavy",
            ArmorType.Fortified => "Fortified",
            ArmorType.Hero => "Hero",
            _ => "Light"
        };

        public static string GetFormationName(FormationKind f) => f switch
        {
            FormationKind.Wedge => "Wedge",
            FormationKind.Box => "Box",
            _ => "Line"
        };

        public static string GetFormationTooltip(FormationKind f) => f switch
        {
            FormationKind.Wedge => "Wedge Formation [O]: Spearhead charge with vanguard tip & flanking wings.",
            FormationKind.Box => "Box Formation [O]: Melee shield-ring protects archers, healers & siege inside.",
            _ => "Line Formation [O]: Melee screens front row, ranged mid, healers & siege in back."
        };
    }

    public readonly record struct MatchTimelinePoint(float TimeSec, int PlayerEco, int EnemyEco, int PlayerArmy, int EnemyArmy);
}
