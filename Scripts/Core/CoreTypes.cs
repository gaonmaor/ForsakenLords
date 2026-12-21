using System;

namespace ForsakenLords.Core
{
    public readonly struct Vec2 : IEquatable<Vec2>
    {
        public readonly float X;
        public readonly float Y;

        public static readonly Vec2 Zero = new(0f, 0f);

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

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

        public Int2(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static bool operator ==(Int2 a, Int2 b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Int2 a, Int2 b) => !(a == b);
        public bool Equals(Int2 other) => X == other.X && Y == other.Y;
        public override bool Equals(object? obj) => obj is Int2 i && Equals(i);
        public override int GetHashCode() => HashCode.Combine(X, Y);
    }

    public enum FactionId
    {
        Player = 0,
        Enemy = 1,
        Neutral = 2
    }

    public enum TileKind : byte
    {
        Grass = 0,
        Dirt = 1,
        Forest = 2,
        OreVein = 3,
        Water = 4,
        Stone = 5
    }

    public enum FogState : byte
    {
        Unexplored = 0,
        Explored = 1,
        Visible = 2
    }

    public enum UnitType
    {
        Peasant = 0,
        Footman = 1,
        Archer = 2,
        Acolyte = 3
    }

    public enum OfficerRank
    {
        Soldier = 0,
        Lieutenant = 1,
        Commander = 2
    }

    public enum WorkerDuty
    {
        Auto = 0,
        GatherTimber = 1,
        MineOre = 2,
        BuildAndRepair = 3
    }

    public enum SquadOrderType
    {
        GuardCamp = 0,
        HoldZone = 1,
        HuntArea = 2,
        AttackTarget = 3
    }

    public enum BuildingType
    {
        Keep = 0,
        Hovel = 1,
        LumberMill = 2,
        Barracks = 3,
        ArcheryRange = 4,
        ArcaneSanctum = 5,
        Watchtower = 6
    }

    public enum UnitState
    {
        Idle = 0,
        Moving = 1,
        Gathering = 2,
        ReturningResource = 3,
        Building = 4,
        EnteringTraining = 5,
        TrainingInside = 6,
        Combat = 7,
        Retreating = 8,
        Dead = 9
    }

    public enum ProjectileKind
    {
        Arrow = 0,
        ArcaneBolt = 1,
        HealOrb = 2,
        TowerBolt = 3
    }

    public enum MatchStatus
    {
        Playing = 0,
        Victory = 1,
        Defeat = 2
    }

    public enum SimEventKind
    {
        Damage = 0,
        Heal = 1,
        ResourceDeposit = 2,
        UnitEvolved = 3,
        BuildingComplete = 4,
        SquadOrder = 5,
        UnderAttack = 6,
        UnitDied = 7,
        MatchEnded = 8,
        UnitTrained = 9,
        Promoted = 10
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
            Kind = kind;
            Position = position;
            Faction = faction;
            Value = value;
            Text = text;
        }
    }

    public sealed class UnitSpec
    {
        public UnitType Type { get; init; }
        public string Name { get; init; } = "";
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
        public bool CanHeal { get; init; }
        public float HealAmount { get; init; }
        public float HealRange { get; init; }
        public float HealCooldown { get; init; }
        public BuildingType? TrainedAt { get; init; }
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
        public UnitType? EvolvesTo { get; init; }
        public float AttackDamage { get; init; }
        public float AttackRange { get; init; }
        public float AttackCooldown { get; init; }
    }

    public static class GameCatalog
    {
        public const int LieutenantPromoteCostOre = 40;
        public const float LieutenantHpMult = 1.35f;
        public const float LieutenantDamageMult = 1.20f;
        public const float LieutenantAuraRadius = 180f;
        public const float LieutenantAuraArmorBonus = 0.10f;
        public const float LieutenantAuraSpeedMult = 1.08f;
        public const int MaxSquadMembers = 6;
        public const int MaxKeepQueue = 5;
        public const int DefaultAutoTrainTarget = 8;

        public static readonly UnitSpec Peasant = new()
        {
            Type = UnitType.Peasant,
            Name = "Peasant",
            MaxHp = 65f,
            AttackDamage = 6f,
            Armor = 0f,
            AttackRange = 24f,
            AttackCooldown = 1.15f,
            MoveSpeed = 92f,
            Radius = 10f,
            VisionTiles = 7f,
            TrainCostOre = 50,
            TrainCostTimber = 0,
            TrainTime = 5.5f,
            TimberCarry = 12,
            OreCarry = 10
        };

        public static readonly UnitSpec Footman = new()
        {
            Type = UnitType.Footman,
            Name = "Footman",
            MaxHp = 165f,
            AttackDamage = 16f,
            Armor = 3f,
            AttackRange = 28f,
            AttackCooldown = 1.0f,
            MoveSpeed = 104f,
            Radius = 12f,
            VisionTiles = 8f,
            TrainCostOre = 35,
            TrainCostTimber = 15,
            TrainTime = 4.5f,
            TrainedAt = BuildingType.Barracks
        };

        public static readonly UnitSpec Archer = new()
        {
            Type = UnitType.Archer,
            Name = "Archer",
            MaxHp = 95f,
            AttackDamage = 15f,
            Armor = 0f,
            AttackRange = 175f,
            AttackCooldown = 1.25f,
            MoveSpeed = 112f,
            Radius = 11f,
            VisionTiles = 10f,
            TrainCostOre = 40,
            TrainCostTimber = 30,
            TrainTime = 4.5f,
            IsRanged = true,
            TrainedAt = BuildingType.ArcheryRange
        };

        public static readonly UnitSpec Acolyte = new()
        {
            Type = UnitType.Acolyte,
            Name = "Acolyte",
            MaxHp = 105f,
            AttackDamage = 11f,
            Armor = 1f,
            AttackRange = 150f,
            AttackCooldown = 1.35f,
            MoveSpeed = 100f,
            Radius = 11f,
            VisionTiles = 9f,
            TrainCostOre = 45,
            TrainCostTimber = 25,
            TrainTime = 5.0f,
            IsRanged = true,
            CanHeal = true,
            HealAmount = 22f,
            HealRange = 165f,
            HealCooldown = 2.0f,
            TrainedAt = BuildingType.ArcaneSanctum
        };

        public static readonly BuildingSpec Keep = new()
        {
            Type = BuildingType.Keep,
            Name = "Keep",
            ShortName = "Keep",
            WidthTiles = 3,
            HeightTiles = 3,
            MaxHp = 900f,
            CostTimber = 220,
            CostOre = 180,
            BuildTime = 16f,
            VisionTiles = 11f,
            PopBonus = 6,
            IsDropOff = true
        };

        public static readonly BuildingSpec Hovel = new()
        {
            Type = BuildingType.Hovel,
            Name = "Hovel",
            ShortName = "Hovel",
            WidthTiles = 2,
            HeightTiles = 2,
            MaxHp = 260f,
            CostTimber = 45,
            CostOre = 20,
            BuildTime = 6f,
            VisionTiles = 6f,
            PopBonus = 5
        };

        public static readonly BuildingSpec LumberMill = new()
        {
            Type = BuildingType.LumberMill,
            Name = "Lumber Mill",
            ShortName = "Mill",
            WidthTiles = 2,
            HeightTiles = 2,
            MaxHp = 320f,
            CostTimber = 65,
            CostOre = 35,
            BuildTime = 7.5f,
            VisionTiles = 7f,
            IsDropOff = true
        };

        public static readonly BuildingSpec Barracks = new()
        {
            Type = BuildingType.Barracks,
            Name = "Barracks",
            ShortName = "Barracks",
            WidthTiles = 3,
            HeightTiles = 2,
            MaxHp = 500f,
            CostTimber = 90,
            CostOre = 60,
            BuildTime = 9.5f,
            VisionTiles = 8f,
            EvolvesTo = UnitType.Footman
        };

        public static readonly BuildingSpec ArcheryRange = new()
        {
            Type = BuildingType.ArcheryRange,
            Name = "Archery Range",
            ShortName = "Archery",
            WidthTiles = 3,
            HeightTiles = 2,
            MaxHp = 440f,
            CostTimber = 100,
            CostOre = 55,
            BuildTime = 9.0f,
            VisionTiles = 9f,
            EvolvesTo = UnitType.Archer
        };

        public static readonly BuildingSpec ArcaneSanctum = new()
        {
            Type = BuildingType.ArcaneSanctum,
            Name = "Arcane Sanctum",
            ShortName = "Sanctum",
            WidthTiles = 3,
            HeightTiles = 2,
            MaxHp = 420f,
            CostTimber = 85,
            CostOre = 85,
            BuildTime = 10.5f,
            VisionTiles = 9f,
            EvolvesTo = UnitType.Acolyte
        };

        public static readonly BuildingSpec Watchtower = new()
        {
            Type = BuildingType.Watchtower,
            Name = "Watchtower",
            ShortName = "Tower",
            WidthTiles = 2,
            HeightTiles = 2,
            MaxHp = 380f,
            CostTimber = 55,
            CostOre = 45,
            BuildTime = 8.0f,
            VisionTiles = 11f,
            AttackDamage = 18f,
            AttackRange = 235f,
            AttackCooldown = 1.25f
        };

        public static UnitSpec GetUnit(UnitType type) => type switch
        {
            UnitType.Peasant => Peasant,
            UnitType.Footman => Footman,
            UnitType.Archer => Archer,
            UnitType.Acolyte => Acolyte,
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
            _ => Hovel
        };

        public static readonly BuildingType[] BuildableList =
        {
            BuildingType.Hovel,
            BuildingType.LumberMill,
            BuildingType.Barracks,
            BuildingType.ArcheryRange,
            BuildingType.ArcaneSanctum,
            BuildingType.Watchtower
        };
    }
}
