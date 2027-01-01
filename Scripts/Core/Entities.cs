using System;
using System.Collections.Generic;

namespace ForsakenLords.Core
{
    public sealed class UnitEntity
    {
        public int Id { get; init; }
        public FactionId Faction { get; set; }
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
        public float AttackAnimDuration { get; set; } = 0.28f;
        public bool IsBossSlam { get; set; }
        public float CastAnimTimer { get; set; }
        public int AttackSwingParity { get; set; }
        public bool LastAttackWasMelee { get; set; }
        public Vec2 LastHitFromDir { get; set; }
        public int LastHealTargetId { get; set; } = -1;
        public float SlowTimer { get; set; }
        public bool SlowIsAcid { get; set; }
        public float BuffTimer { get; set; }
        public float WarcallerAuraTimer { get; set; }
        public float AnimPhase { get; set; }

        // Summoned spectral militia support
        public bool IsSummoned { get; set; }
        public float SummonLifeRemaining { get; set; }

        // Hero progression (up to 3 per player)
        public bool IsHero { get; set; }
        public HeroLineage HeroLineage { get; set; } = HeroLineage.None;
        public int HeroLevel { get; set; } = 1;
        public int HeroXp { get; set; }
        public int HeroXpNext { get; set; } = 100;
        public float HeroSkillCooldown { get; set; }
        public float HeroUltCooldown { get; set; }
        public float SpecialSkill1Cooldown { get; set; }
        public float SpecialSkill2Cooldown { get; set; }
        public float ShieldHp { get; set; }
        public float ShieldTimer { get; set; }
        public float LastChargeFxTimer { get; set; }
        public bool IsSleeping { get; set; }
        public float SleepProvokeTimer { get; set; }
        public float BossSpecialCooldown { get; set; } = 6.5f;
        public float BossTelegraphTimer { get; set; }
        public Vec2 BossTelegraphPos { get; set; }
        public float BossTelegraphRadius { get; set; }
        public List<RelicKind> Relics { get; } = new();
        public List<HeroConsumableKind> Consumables { get; } = new();

        public UnitState State { get; set; } = UnitState.Idle;
        public WorkerDuty AssignedDuty { get; set; } = WorkerDuty.Auto;
        public bool ManualDutyOverride { get; set; }
        public int SquadId { get; set; } = -1;
        public int TargetUnitId { get; set; } = -1;
        public int TargetBuildingId { get; set; } = -1;
        public Int2? TargetTile { get; set; }

        // Carrying resources (Peasant)
        public TileKind CarriedResourceKind { get; set; } = TileKind.Grass;
        public int CarriedAmount { get; set; }
        public float GatherProgress { get; set; }

        // Dojo training inside building
        public TrainingDiscipline Disciplines { get; set; } = TrainingDiscipline.None;
        public LieutenantArchetype LtArchetype { get; set; } = LieutenantArchetype.None;
        public LieutenantArchetype ActiveSquadAura { get; set; } = LieutenantArchetype.None;
        public int TrainingBuildingId { get; set; } = -1;
        public UnitType? TrainingTargetType { get; set; }
        public float TrainingTimer { get; set; }
        public float TrainingTotalTime { get; set; }

        // Combat & movement
        public List<Vec2> Path { get; } = new();
        public int PathIndex { get; set; }
        public Vec2 MoveGoal { get; set; }
        public Vec2? ManualMoveTarget { get; set; }
        public Vec2? ManualGuardPos { get; set; }
        public Vec2? AttackMoveTarget { get; set; }
        public Vec2? AttackGroundTarget { get; set; }
        public bool HoldManualPosition { get; set; }

        // Hero Talents (Lv.3 & Lv.6), permanent Merchant Orb of Venom & Tome stat bonuses
        public CampaignHeroId CampaignHeroId { get; set; } = CampaignHeroId.None;
        public HeroTalent TalentTier1 { get; set; } = HeroTalent.None;
        public HeroTalent TalentTier2 { get; set; } = HeroTalent.None;
        public bool HasVenomOrb { get; set; }
        public bool HasFrostArrows { get; set; }
        public bool IsCustomScaledBoss { get; set; }
        public float BonusTomeHp { get; set; }
        public float BonusTomeDamage { get; set; }
        public float BonusTomeArmor { get; set; }
        public int BonusTomeWisdomCount { get; set; }
        public float RepathTimer { get; set; }
        public float StuckTimer { get; set; }
        public int StuckRetries { get; set; }
        public Vec2 LastProgressPos { get; set; }
        public float FleeTimer { get; set; }
        public bool OnCreep { get; set; }
        public bool IsBurrowed { get; set; }
        public bool IsHiddenInside => State == UnitState.TrainingInside;

        // Aura cache refreshed each tick
        public bool HasLieutenantAura { get; set; }

        // Combat veterancy (kill chevron ranks)
        public int KillCount { get; set; }
        public int VeterancyRank { get; set; }

        // Tactical waypoint queue & patrol anchors
        public List<(Vec2 Pos, bool AttackMove)> WaypointQueue { get; } = new();
        public Vec2? PatrolAnchorA { get; set; }
        public Vec2? PatrolAnchorB { get; set; }
        public bool IsPatrolling { get; set; }

        // Militia Call to Arms & Brood Queen Creep Node
        public float MilitiaTimer { get; set; }
        public float CreepNodeCooldown { get; set; }
        public bool AutoCastEnabled { get; set; } = true;
        public float PendingIncomingDamage { get; set; }
        public bool IsMilitia => Type == UnitType.Peasant && !IsHero && MilitiaTimer > 0f;
        public bool IsBoss => Type is UnitType.ForestGolem or UnitType.EmberDrake or UnitType.VoidStalker or UnitType.BoneColossus or UnitType.MagmaBehemoth or UnitType.CrystalBasilisk;
        public bool CanAttackGround => IsAlive && !IsHiddenInside && (Type is UnitType.Catapult or UnitType.Ballista or UnitType.Sapper or UnitType.SporeLurker or UnitType.Dragon or UnitType.HiveLeviathan or UnitType.Broodlord or UnitType.BileBomber or UnitType.ArtilleryBeetle);

        public bool IsAlive => State != UnitState.Dead && Hp > 0f;
        // Multi-stage campaign narrative unit flags (optional, backward compatible)
        public bool IsRescuable { get; set; }
        public int RescueGroupId { get; set; }
        public bool IsEscortVip { get; set; }
        public bool IsBossObjective { get; set; }

        public bool IsWorker => ((Type == UnitType.Peasant && MilitiaTimer <= 0f) || Type == UnitType.Drone) && !IsHero;
        public bool IsCombatUnit => !IsWorker;
        public bool IsLieutenant => Rank == OfficerRank.Lieutenant || Rank == OfficerRank.Commander;
        public bool IsCommander => Rank == OfficerRank.Commander;
        public bool CanPromoteToLieutenant => IsAlive && !IsHero && !IsLieutenant && !IsSummoned && (!Spec.IsSiege || Type == UnitType.HiveLeviathan) && Type != UnitType.BileBomber && (!Spec.IsFlying || Type == UnitType.Cerebrate) && (GameCatalog.CountDisciplines(Disciplines) >= 2 || Spec.IsMounted || Type is UnitType.Ravager or UnitType.Cerebrate or UnitType.BroodQueen or UnitType.HiveLeviathan or UnitType.Berserker or UnitType.Crossbowman or UnitType.Warlock or UnitType.RoyalGuard);
        public bool IsHeroAscendCandidate => IsAlive && !IsHero && !IsSummoned && !IsWorker && (!Spec.IsSiege || Type == UnitType.HiveLeviathan) && Type != UnitType.BileBomber && (!Spec.IsFlying || Type is UnitType.Mutalisk or UnitType.Cerebrate);
        public bool CanAscendToHero => IsHeroAscendCandidate && Spec.Tier >= 2 && (GameCatalog.CountDisciplines(Disciplines) >= 2 || Spec.IsMounted || Spec.IsXeno || Type is UnitType.Berserker or UnitType.Crossbowman or UnitType.Warlock or UnitType.RoyalGuard);
        public bool CanHeal => GameCatalog.GetUnit(Type).CanHeal;
        public bool IsShielded => ShieldHp > 0.5f && ShieldTimer > 0f;
        public float HpRatio => MaxHp > 0f ? Math.Clamp(Hp / MaxHp, 0f, 1f) : 0f;
        public UnitSpec Spec => GameCatalog.GetUnit(Type);

        public bool HasRelic(RelicKind kind) => Relics.Contains(kind);

        public int CountRelic(RelicKind kind)
        {
            int c = 0;
            for (int i = 0; i < Relics.Count; i++)
                if (Relics[i] == kind) c++;
            return c;
        }

        public static string FormatHeroLineage(HeroLineage lineage) => lineage switch
        {
            HeroLineage.FolkSovereign => "Folk Sovereign",
            HeroLineage.ApexBehemoth => "Apex Behemoth",
            HeroLineage.VenomMatriarch => "Venom Matriarch",
            HeroLineage.BroodSovereign => "Brood Sovereign",
            HeroLineage.ElderCerebrate => "Elder Synapse",
            _ => lineage.ToString()
        };

        public string DisplayName
        {
            get
            {
                if (IsHero)
                {
                    string lin = FormatHeroLineage(HeroLineage);
                    if (string.IsNullOrEmpty(Name)) return $"{lin} Lv.{HeroLevel}";
                    string compactName = Name.Replace(" ", "");
                    string compactLin = HeroLineage.ToString();
                    return string.Equals(compactName, compactLin, StringComparison.OrdinalIgnoreCase)
                        ? Name
                        : $"{Name} ({lin})";
                }
                string unitPrefix = Type switch
                {
                    UnitType.PaladinRider => "Dawnstrider ",
                    UnitType.HorseArcher => "Windstrider ",
                    UnitType.KnightRider => "Sunlance ",
                    UnitType.Warlock => "Pyromancer ",
                    UnitType.Crossbowman => "Arbalest ",
                    UnitType.Berserker => "Ironbreaker ",
                    UnitType.RoyalGuard => "Bulwark ",
                    UnitType.GryphonRider => "Skyclaw ",
                    UnitType.Dragon => "Emberwyrm ",
                    UnitType.Acolyte => "Sunpriest ",
                    UnitType.Archer => "Longbow ",
                    UnitType.Champion => "Archon ",
                    _ => ""
                };
                string title = Spec.IsXeno
                    ? Rank switch
                    {
                        OfficerRank.Lieutenant => "Brood Alpha ",
                        OfficerRank.Commander => "Hive Marshal ",
                        _ => ""
                    }
                    : Rank switch
                    {
                        OfficerRank.Lieutenant => !string.IsNullOrEmpty(unitPrefix)
                            ? $"{unitPrefix}Capt. "
                            : LtArchetype switch
                            {
                                LieutenantArchetype.VanguardCaptain => "High Marshal ",
                                LieutenantArchetype.RunebladeMarshal => "Dawnblade Lord ",
                                LieutenantArchetype.AstralRanger => "Starfall ",
                                LieutenantArchetype.StormriderCaptain => "Stormrider ",
                                LieutenantArchetype.GrandChampionOfficer => "Archon ",
                                _ => "Capt. "
                            },
                        OfficerRank.Commander => !string.IsNullOrEmpty(unitPrefix)
                            ? $"{unitPrefix}Cmdr. "
                            : LtArchetype switch
                            {
                                LieutenantArchetype.VanguardCaptain => "Vanguard Cmdr. ",
                                LieutenantArchetype.RunebladeMarshal => "Dawnblade Cmdr. ",
                                LieutenantArchetype.AstralRanger => "Starfall Cmdr. ",
                                LieutenantArchetype.StormriderCaptain => "Stormrider Cmdr. ",
                                LieutenantArchetype.GrandChampionOfficer => "Archon Cmdr. ",
                                _ => "Cmdr. "
                            },
                        _ => ""
                    };
                return string.IsNullOrEmpty(Name) ? $"{title}{Spec.Name}" : $"{title}{Name}";
            }
        }
    }

    public sealed class BuildingEntity
    {
        public int Id { get; init; }
        public FactionId Faction { get; set; }
        public BuildingType Type { get; init; }
        public Int2 TileOrigin { get; init; }
        public int WidthTiles { get; init; }
        public int HeightTiles { get; init; }
        public Vec2 Center { get; init; }

        public float Hp { get; set; }
        public float MaxHp { get; set; }
        public bool IsConstructed { get; set; }
        public bool IsMorphing { get; set; }
        public float BleedFxTimer { get; set; }
        public int LarvaCharges { get; set; } = 2;
        public float LarvaTimer { get; set; } = 14f;
        public float BuildProgress { get; set; }
        public float HitFlashTimer { get; set; }
        public float AttackCooldownTimer { get; set; }
        public float FireAnimTimer { get; set; }
        public float WorkPulseTimer { get; set; }

        // Keep queued Peasant training + optional Auto-Train toggle
        public List<UnitType> TrainQueue { get; } = new();
        public float CurrentTrainTimer { get; set; }
        public float CurrentTrainTotal { get; set; }
        public bool AutoTrainPeasants { get; set; }
        public int AutoTrainTarget { get; set; } = GameCatalog.DefaultAutoTrainTarget;

        // Rally point for newly trained or evolved units
        public Vec2 RallyPoint { get; set; }
        public Int2? RallyResourceTile { get; set; }
        public TileKind RallyResourceKind { get; set; } = TileKind.Grass;
        public int RallyTargetUnitId { get; set; } = -1;

        // Timed Blacksmith / building upgrade progression
        public UpgradeKind ActiveUpgrade { get; set; } = UpgradeKind.None;
        public float UpgradeTimer { get; set; }
        public float UpgradeTotalTime { get; set; }

        // Guard tower specialization progression
        public TowerUpgradeMode TowerMode { get; set; } = TowerUpgradeMode.None;
        public TowerUpgradeMode PendingTowerUpgrade { get; set; } = TowerUpgradeMode.None;
        public float TowerUpgradeTimer { get; set; }
        public float TowerUpgradeTotalTime { get; set; }

        // Dojo active trainee IDs currently entering/inside
        public List<int> ActiveTraineeIds { get; } = new();

        // Multi-stage campaign warded citadel / pylon / objective flags (optional, backward compatible)
        public int ShieldNodeGroupId { get; set; }
        public bool IsWardPylon { get; set; }
        public int WardGroupId { get; set; }
        public bool IsObjectiveNode { get; set; }
        public float WardFeedbackCooldown { get; set; }

        public bool IsAlive => Hp > 0f;
        public float HpRatio => MaxHp > 0f ? Math.Clamp(Hp / MaxHp, 0f, 1f) : 0f;
        public float BuildRatio => IsConstructed ? 1f : Math.Clamp(BuildProgress / Math.Max(0.1f, Spec.BuildTime), 0f, 1f);
        public float KeepTrainRatio => (TrainQueue.Count > 0 && CurrentTrainTotal > 0.01f) ? Math.Clamp(1f - CurrentTrainTimer / CurrentTrainTotal, 0f, 1f) : 0f;
        public float UpgradeRatio => (ActiveUpgrade != UpgradeKind.None && UpgradeTotalTime > 0.01f) ? Math.Clamp(1f - UpgradeTimer / UpgradeTotalTime, 0f, 1f) : 0f;
        public float TowerUpgradeRatio => (PendingTowerUpgrade != TowerUpgradeMode.None && TowerUpgradeTotalTime > 0.01f) ? Math.Clamp(1f - TowerUpgradeTimer / TowerUpgradeTotalTime, 0f, 1f) : 0f;
        public bool SupportsRallyPoint => Type is BuildingType.Keep or BuildingType.Barracks or BuildingType.ArcheryRange or BuildingType.ArcaneSanctum or BuildingType.Blacksmith or BuildingType.AltarOfLords or BuildingType.Stables or BuildingType.DragonRoost or BuildingType.SiegeWorkshop or BuildingType.Overhive or BuildingType.SpawningPool or BuildingType.SporeNest or BuildingType.BioSpire or BuildingType.AbyssalDen;
        public BuildingSpec Spec => GameCatalog.GetBuilding(Type);
    }

    public sealed class SquadEntity
    {
        public int Id { get; init; }
        public FactionId Faction { get; set; }
        public string Name { get; set; } = "Squad";
        public int LieutenantUnitId { get; set; }
        public List<int> MemberIds { get; } = new();

        public SquadOrderType Order { get; set; } = SquadOrderType.GuardCamp;
        public FormationKind Formation { get; set; } = FormationKind.Line;
        public Vec2 ZoneCenter { get; set; }
        public float ZoneRadius { get; set; } = 220f;
        public bool AutoRecruit { get; set; } = true;
        public bool AttachedToCommander { get; set; } = true;
        public bool IsRetreating { get; set; }
        public float PatrolAngle { get; set; }
        public int ColorIndex { get; set; }
    }

    public sealed class CommanderEntity
    {
        public int Id { get; init; }
        public FactionId Faction { get; set; }
        public int CommanderUnitId { get; set; }
        public CommanderDirective Directive { get; set; } = CommanderDirective.DefendRealm;
        public List<int> AttachedSquadIds { get; } = new();
        public Vec2 DirectiveTarget { get; set; }
    }

    public sealed class RelicDropEntity
    {
        public int Id { get; init; }
        public RelicKind Kind { get; init; }
        public Vec2 Position { get; init; }
        public bool Collected { get; set; }
        public int DroppedByUnitId { get; set; } = -1;
        public float DropIgnoreTimer { get; set; }
        public bool IsObjectiveRelic { get; init; }
        public float SealedHintCooldown { get; set; }
    }

    public sealed class MapShrineEntity
    {
        public int Id { get; init; }
        public ShrineKind Kind { get; init; }
        public Vec2 Position { get; init; }
        public float Radius { get; init; } = 145f;
        public float PulseTimer { get; set; }
    }

    public sealed class CreepNodeEntity
    {
        public int Id { get; init; }
        public FactionId Faction { get; set; }
        public Vec2 Position { get; set; }
        public float Hp { get; set; } = 220f;
        public float MaxHp { get; set; } = 220f;
        public float CreepRadius { get; set; } = 195f;
        public float VisionTiles { get; set; } = 6f;
        public float PulsePhase { get; set; }
        public bool IsAlive => Hp > 0f;
        public float HpRatio => MaxHp > 0f ? Math.Clamp(Hp / MaxHp, 0f, 1f) : 0f;
    }

    public sealed class ControlBeaconEntity
    {
        public int Id { get; init; }
        public string Label { get; init; } = "Starwarden Relay";
        public Vec2 Position { get; init; }
        public float Radius { get; init; } = 155f;
        public float VisionTiles { get; init; } = 7.5f;
        public FactionId Owner { get; set; } = FactionId.Neutral;
        public FactionId CapturingFaction { get; set; } = FactionId.Neutral;
        public float CaptureProgress { get; set; } // 0..1
        public float IncomeTimer { get; set; } = 12f;
        public float PulsePhase { get; set; }
    }

    public sealed class FallenHeroRecord
    {
        public string Name { get; init; } = "";
        public UnitType BaseType { get; init; }
        public HeroLineage Lineage { get; init; }
        public int Level { get; init; }
        public int Xp { get; init; }
        public int VeterancyRank { get; init; }
        public int KillCount { get; init; }
        public OfficerRank Rank { get; init; }
        public LieutenantArchetype LtArchetype { get; init; }
        public CampaignHeroId CampaignHeroId { get; init; }
        public HeroTalent TalentTier1 { get; init; }
        public HeroTalent TalentTier2 { get; init; }
        public bool HasVenomOrb { get; init; }
        public bool HasFrostArrows { get; init; }
        public float BonusTomeHp { get; init; }
        public float BonusTomeDamage { get; init; }
        public float BonusTomeArmor { get; init; }
        public int BonusTomeWisdomCount { get; init; }
        public List<RelicKind> Relics { get; } = new();
        public List<HeroConsumableKind> Consumables { get; } = new();
        public int ReviveCostOre => 65 + Level * 15;
    }

    public sealed class ProjectileEntity
    {
        public int Id { get; init; }
        public ProjectileKind Kind { get; init; }
        public FactionId Faction { get; set; }
        public Vec2 StartPos { get; init; }
        public Vec2 Position { get; set; }
        public Vec2 Velocity { get; set; }
        public int TargetUnitId { get; init; } = -1;
        public int TargetBuildingId { get; init; } = -1;
        public Vec2 FallbackTarget { get; init; }
        public float Speed { get; init; }
        public float Amount { get; init; }
        public float SplashRadius { get; init; }
        public float BuildingDamageMult { get; init; } = 1.0f;
        public bool AppliesSlow { get; init; }
        public int ShooterUnitId { get; init; } = -1;
        public bool AllowOnHitSplash { get; init; } = true;
        public float LifeRemaining { get; set; } = 4f;
    }

    public sealed class FactionState
    {
        public FactionId Id { get; init; }
        public RaceId Race { get; set; } = RaceId.IronCrown;
        public CommanderDoctrine Doctrine { get; set; } = CommanderDoctrine.Default;
        public int Timber { get; set; }
        public int Ore { get; set; }
        public int PopUsed { get; set; }
        public int PopCap { get; set; }
        public int AliveUnits { get; set; }
        public int QueuedUnits { get; set; }
        public int ConstructedHovels { get; set; }
        public int PopFree => Math.Max(0, PopCap - PopUsed);

        // Building Upgrades (Blacksmith 0..3; Sanctum/Altar/Mill/Stables/Roost/Barracks/Keep 0..2)
        public int KeepTier { get; set; } = 1;
        public int WeaponUpgradeLevel { get; set; }
        public int ArmorUpgradeLevel { get; set; }
        public int ArcaneUpgradeLevel { get; set; }
        public int SanctuaryUpgradeLevel { get; set; }
        public int MasonryUpgradeLevel { get; set; }
        public int TimberAxesLevel { get; set; }
        public int WarBardingLevel { get; set; }
        public int DragonScaleLevel { get; set; }
        public int SiegeEngineeringLevel { get; set; }
        public int BattleTacticsLevel { get; set; }

        public int GetUpgradeLevel(UpgradeKind kind) => kind switch
        {
            UpgradeKind.Weapons => WeaponUpgradeLevel,
            UpgradeKind.Armor => ArmorUpgradeLevel,
            UpgradeKind.ArcaneMastery => ArcaneUpgradeLevel,
            UpgradeKind.SacredVigor => SanctuaryUpgradeLevel,
            UpgradeKind.FortifiedMasonry => MasonryUpgradeLevel,
            UpgradeKind.TimberAxes => TimberAxesLevel,
            UpgradeKind.WarBarding => WarBardingLevel,
            UpgradeKind.DragonfireScale => DragonScaleLevel,
            UpgradeKind.SiegeEngineering => SiegeEngineeringLevel,
            UpgradeKind.BattleTactics => BattleTacticsLevel,
            UpgradeKind.KeepTierUpgrade => Math.Max(0, KeepTier - 1),
            _ => 0
        };

        // Fallen heroes awaiting revival at the Altar of Lords
        public List<FallenHeroRecord> FallenHeroes { get; } = new();

        // Autonomous worker duty targets
        public int DesiredTimberWorkers { get; set; } = 2;
        public int DesiredOreWorkers { get; set; } = 2;
        public int DesiredBuilderWorkers { get; set; } = 1;

        // Iron Crown Keep tactical timers
        public float CallToArmsCooldown { get; set; }
        public bool AutoRepairEnabled { get; set; } = true;
    }
}
