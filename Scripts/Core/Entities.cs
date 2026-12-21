using System;
using System.Collections.Generic;

namespace ForsakenLords.Core
{
    public sealed class UnitEntity
    {
        public int Id { get; init; }
        public FactionId Faction { get; init; }
        public UnitType Type { get; set; }
        public OfficerRank Rank { get; set; } = OfficerRank.Soldier;
        public string Name { get; set; } = "";

        public Vec2 Position { get; set; }
        public Vec2 Velocity { get; set; }
        public float FacingAngle { get; set; }
        public float Hp { get; set; }
        public float MaxHp { get; set; }
        public float Armor { get; set; }
        public float AttackDamage { get; set; }
        public float AttackCooldownTimer { get; set; }
        public float HealCooldownTimer { get; set; }
        public float HitFlashTimer { get; set; }
        public float HealFlashTimer { get; set; }
        public float AttackAnimTimer { get; set; }
        public float AnimPhase { get; set; }

        public UnitState State { get; set; } = UnitState.Idle;
        public WorkerDuty AssignedDuty { get; set; } = WorkerDuty.Auto;
        public int SquadId { get; set; } = -1;
        public int TargetUnitId { get; set; } = -1;
        public int TargetBuildingId { get; set; } = -1;
        public Int2? TargetTile { get; set; }

        // Carrying resources (Peasant)
        public TileKind CarriedResourceKind { get; set; } = TileKind.Grass;
        public int CarriedAmount { get; set; }
        public float GatherProgress { get; set; }

        // Battle Realms training inside building
        public int TrainingBuildingId { get; set; } = -1;
        public UnitType? TrainingTargetType { get; set; }
        public float TrainingTimer { get; set; }
        public float TrainingTotalTime { get; set; }

        // Combat & movement
        public List<Vec2> Path { get; } = new();
        public int PathIndex { get; set; }
        public Vec2 MoveGoal { get; set; }
        public float RepathTimer { get; set; }
        public float StuckTimer { get; set; }
        public Vec2 LastProgressPos { get; set; }
        public float FleeTimer { get; set; }
        public bool IsHiddenInside => State == UnitState.TrainingInside;

        // Aura cache refreshed each tick
        public bool HasLieutenantAura { get; set; }

        public bool IsAlive => State != UnitState.Dead && Hp > 0f;
        public bool IsWorker => Type == UnitType.Peasant;
        public bool IsCombatUnit => Type != UnitType.Peasant;
        public bool IsLieutenant => Rank == OfficerRank.Lieutenant || Rank == OfficerRank.Commander;
        public bool CanHeal => GameCatalog.GetUnit(Type).CanHeal;
        public float HpRatio => MaxHp > 0f ? Math.Clamp(Hp / MaxHp, 0f, 1f) : 0f;
        public UnitSpec Spec => GameCatalog.GetUnit(Type);

        public string DisplayName
        {
            get
            {
                string title = Rank switch
                {
                    OfficerRank.Lieutenant => "Lt. ",
                    OfficerRank.Commander => "Cmdr. ",
                    _ => ""
                };
                return string.IsNullOrEmpty(Name) ? $"{title}{Spec.Name}" : $"{title}{Name}";
            }
        }
    }

    public sealed class BuildingEntity
    {
        public int Id { get; init; }
        public FactionId Faction { get; init; }
        public BuildingType Type { get; init; }
        public Int2 TileOrigin { get; init; }
        public int WidthTiles { get; init; }
        public int HeightTiles { get; init; }
        public Vec2 Center { get; init; }

        public float Hp { get; set; }
        public float MaxHp { get; set; }
        public bool IsConstructed { get; set; }
        public float BuildProgress { get; set; }
        public float HitFlashTimer { get; set; }
        public float AttackCooldownTimer { get; set; }

        // Keep queued Peasant training + optional Auto-Train toggle
        public List<UnitType> TrainQueue { get; } = new();
        public float CurrentTrainTimer { get; set; }
        public float CurrentTrainTotal { get; set; }
        public bool AutoTrainPeasants { get; set; }
        public int AutoTrainTarget { get; set; } = GameCatalog.DefaultAutoTrainTarget;

        // Rally point for newly trained or evolved units
        public Vec2 RallyPoint { get; set; }

        // Battle Realms active trainee IDs currently entering/inside
        public List<int> ActiveTraineeIds { get; } = new();

        public bool IsAlive => Hp > 0f;
        public float HpRatio => MaxHp > 0f ? Math.Clamp(Hp / MaxHp, 0f, 1f) : 0f;
        public float BuildRatio => IsConstructed ? 1f : Math.Clamp(BuildProgress / Math.Max(0.1f, Spec.BuildTime), 0f, 1f);
        public BuildingSpec Spec => GameCatalog.GetBuilding(Type);
    }

    public sealed class SquadEntity
    {
        public int Id { get; init; }
        public FactionId Faction { get; init; }
        public string Name { get; set; } = "Squad";
        public int LieutenantUnitId { get; set; }
        public List<int> MemberIds { get; } = new();

        public SquadOrderType Order { get; set; } = SquadOrderType.GuardCamp;
        public Vec2 ZoneCenter { get; set; }
        public float ZoneRadius { get; set; } = 220f;
        public bool AutoRecruit { get; set; } = true;
        public bool IsRetreating { get; set; }
        public float PatrolAngle { get; set; }
        public int ColorIndex { get; set; }
    }

    public sealed class ProjectileEntity
    {
        public int Id { get; init; }
        public ProjectileKind Kind { get; init; }
        public FactionId Faction { get; init; }
        public Vec2 Position { get; set; }
        public Vec2 Velocity { get; set; }
        public int TargetUnitId { get; init; } = -1;
        public int TargetBuildingId { get; init; } = -1;
        public Vec2 FallbackTarget { get; init; }
        public float Speed { get; init; }
        public float Amount { get; init; }
        public float LifeRemaining { get; set; } = 4f;
    }

    public sealed class FactionState
    {
        public FactionId Id { get; init; }
        public int Timber { get; set; }
        public int Ore { get; set; }
        public int PopUsed { get; set; }
        public int PopCap { get; set; }

        // Autonomous worker duty targets
        public int DesiredTimberWorkers { get; set; } = 2;
        public int DesiredOreWorkers { get; set; } = 2;
        public int DesiredBuilderWorkers { get; set; } = 1;
    }
}
