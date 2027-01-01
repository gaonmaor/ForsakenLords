using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForsakenLords.Core
{
    public sealed class SimulationWorld
    {
        private static readonly string[] OfficerNames =
        {
            "Aldric", "Garrick", "Torin", "Bram", "Valen", "Orin", "Halden", "Thane", "Corvus", "Kaelen"
        };

        private static readonly string[] FemaleOfficerNames =
        {
            "Maren", "Sera", "Lyra", "Daria", "Isolde", "Vesper", "Riven", "Brynn", "Caelia", "Talia"
        };

        private static bool UsesFemaleCrownPortrait(UnitType t) =>
            t is UnitType.Warden or UnitType.Acolyte or UnitType.Spellbow;

        private static readonly string[] XenoOfficerNames =
        {
            "Krax", "Zylth", "Vexis", "Vorak", "Skarr", "Nyxx", "Threx", "Qorath",
            "Xel", "Dravok", "Zorak", "Malyx", "Vex'ul", "Kyrath", "Slyth", "Orax"
        };

        public WorldMap Map { get; }
        public MapPreset Preset { get; private set; }
        public int Seed { get; private set; }
        public string CustomMapCode { get; private set; } = "";
        public SkirmishDifficulty Difficulty { get; }

        public FactionState Player { get; } = new() { Id = FactionId.Player };
        public FactionState Enemy { get; } = new() { Id = FactionId.Enemy };

        public List<UnitEntity> Units { get; } = new();
        public List<BuildingEntity> Buildings { get; } = new();
        public List<SquadEntity> Squads { get; } = new();
        public List<CommanderEntity> Commanders { get; } = new();
        public List<RelicDropEntity> RelicDrops { get; } = new();
        public List<MapShrineEntity> Shrines { get; } = new();
        public List<CreepNodeEntity> CreepNodes { get; } = new();
        public List<ControlBeaconEntity> ControlBeacons { get; } = new();
        public int[] MercenaryStock { get; } = { 2, 2, 1 };
        public float MercenaryRestockTimer { get; set; } = 90f;
        public List<ProjectileEntity> Projectiles { get; } = new();
        public List<SimEvent> Events { get; } = new();

        // Endless Survival & Guided Tutorial Modes
        public bool IsSurvivalMode { get; private set; }
        public int SurvivalWave { get; private set; }
        public int SurvivalScore { get; private set; }
        public float SurvivalWaveTimer { get; private set; } = 18f;
        public BattleMutator Mutators { get; private set; } = BattleMutator.None;
        public List<SurvivalBlessingKind> ActiveBlessings { get; } = new();
        public List<SurvivalBlessingKind> PendingBlessingChoices { get; } = new();
        public float PlayerDamageMult { get; private set; } = 1f;
        public float PlayerSpeedMult { get; private set; } = 1f;
        public float PlayerHpMult { get; private set; } = 1f;
        public bool IsTutorialMode { get; private set; }
        public int TutorialStep { get; private set; }
        private bool _tutMovedOrAttacked, _tutTrainedOrBuilt, _tutEvolved, _tutUpgradedTower;

        public MatchStatus Status { get; internal set; } = MatchStatus.Playing;
        public float ElapsedTime { get; internal set; }
        public float SimSpeed { get; set; } = 1.0f;
        public bool DisableEnemyAi { get; set; }

        // Day / Night cycle (0..90s Day, 90..150s Night)
        public float DayTimeSeconds => ElapsedTime % GameCatalog.DayCycleLength;
        public bool IsNight => DayTimeSeconds >= 90f;
        public float NightFactor
        {
            get
            {
                if ((Mutators & BattleMutator.BloodMoon) != 0) return 1.0f;
                float t = DayTimeSeconds;
                if (t < 82f) return 0f;
                if (t < 96f) return (t - 82f) / 14f;
                if (t < 140f) return 1f;
                return Math.Clamp(1f - (t - 140f) / 10f, 0f, 1f);
            }
        }

        // Per-faction alert notification for quick-snap button & Commanders (0 = Player, 1 = Enemy)
        private readonly Vec2[] _lastAlertPos = new Vec2[2];
        private readonly AlertCategory[] _lastAlertCat = { AlertCategory.BaseBuilding, AlertCategory.BaseBuilding };
        private readonly float[] _alertTimerByFaction = new float[2];
        private readonly float[,] _alertCategoryCooldown = new float[2, 6];
        private static int AlertIdx(FactionId f) => f == FactionId.Enemy ? 1 : 0;
        public Vec2 LastAlertPosition { get => _lastAlertPos[0]; private set => _lastAlertPos[0] = value; }
        public AlertCategory LastAlertCategory { get => _lastAlertCat[0]; private set => _lastAlertCat[0] = value; }
        public float AlertTimer { get => _alertTimerByFaction[0]; private set => _alertTimerByFaction[0] = value; }
        public (float Timer, Vec2 Position, AlertCategory Category) GetAlertState(FactionId faction)
        {
            int fi = AlertIdx(faction);
            return (_alertTimerByFaction[fi], _lastAlertPos[fi], _lastAlertCat[fi]);
        }

        // Camp tracking for Relic drops + Ally/Rogue multi-stage campaign factions
        private readonly FactionState _neutralFaction = new() { Id = FactionId.Neutral };
        private readonly FactionState _allyFaction = new() { Id = FactionId.Ally };
        private readonly FactionState _rogueFaction = new() { Id = FactionId.Rogue };
        private readonly List<(Vec2 Center, bool Rewarded)> _campStates = new();
        private readonly Dictionary<int, List<int>> _campGuardIds = new();
        // Reusable spatial-hash buckets for smooth O(N) soft separation & O(1) melee saturation checks
        private readonly Dictionary<int, List<int>> _sepBuckets = new();
        private readonly List<List<int>> _sepPool = new();
        private readonly List<UnitEntity> _hostilesScratch = new(8);
        private readonly List<(Vec2 Pos, float Radius, bool HitsAir)> _activeBossTelegraphs = new(4);
        private readonly List<(Int2 Tile, float DistSq)> _expSortScratch = new(8);
        private readonly Dictionary<int, UnitEntity> _unitsById = new();
        private readonly Dictionary<int, BuildingEntity> _buildingsById = new();
        private int _unitsIndexCount = -1;
        private int _buildingsIndexCount = -1;

        public int ActiveMissionId { get; private set; }
        public string ActiveMissionTitle { get; private set; } = "";
        public string ActiveMissionObjective { get; private set; } = "";
        public ulong ActiveAllowedBuildingsMask { get; private set; } = ulong.MaxValue;
        public int ActiveMaxKeepTier { get; private set; } = 3;
        public ulong ActiveEnemyAllowedBuildingsMask { get; private set; } = ulong.MaxValue;
        public int ActiveEnemyMaxKeepTier { get; private set; } = 3;
        public string ActiveMissionUnlockCallout { get; private set; } = "";

        internal void RestoreCampaignTech(ulong allowedMask, int maxKeepTier, string unlockCallout, ulong enemyAllowedMask = ulong.MaxValue, int enemyMaxKeepTier = 3)
        {
            ActiveAllowedBuildingsMask = allowedMask;
            ActiveMaxKeepTier = Math.Clamp(maxKeepTier, 1, 3);
            ActiveEnemyAllowedBuildingsMask = enemyAllowedMask;
            ActiveEnemyMaxKeepTier = Math.Clamp(enemyMaxKeepTier, 1, 3);
            ActiveMissionUnlockCallout = unlockCallout ?? "";
        }

        public bool IsBuildingUnlockedInCampaign(FactionId faction, BuildingType bt)
        {
            if (ActiveMissionId <= 0) return true;
            ulong mask = faction == FactionId.Player ? ActiveAllowedBuildingsMask : ActiveEnemyAllowedBuildingsMask;
            return (mask & (1UL << (int)bt)) != 0;
        }

        public bool IsUnitUnlockedInCampaign(FactionId faction, UnitType ut)
        {
            if (ActiveMissionId <= 0) return true;
            int maxT = faction == FactionId.Player ? ActiveMaxKeepTier : ActiveEnemyMaxKeepTier;
            bool Has(BuildingType bt) => IsBuildingUnlockedInCampaign(faction, bt);
            return ut switch
            {
                // Iron Crown base & Dojos
                UnitType.Peasant => Has(BuildingType.Keep),
                UnitType.Footman => Has(BuildingType.Barracks),
                UnitType.Archer => Has(BuildingType.ArcheryRange),
                UnitType.Acolyte => Has(BuildingType.ArcaneSanctum),
                // Iron Crown Dojo combos (require ALL parent Dojos!)
                UnitType.Warden => Has(BuildingType.Barracks) && Has(BuildingType.ArcheryRange),
                UnitType.Templar => Has(BuildingType.Barracks) && Has(BuildingType.ArcaneSanctum),
                UnitType.Spellbow => Has(BuildingType.ArcheryRange) && Has(BuildingType.ArcaneSanctum),
                UnitType.Champion => Has(BuildingType.Barracks) && Has(BuildingType.ArcheryRange) && Has(BuildingType.ArcaneSanctum),
                // Iron Crown Stables, Forge, T2+, Siege & Air
                UnitType.KnightRider => Has(BuildingType.Stables) && Has(BuildingType.Barracks),
                UnitType.HorseArcher => Has(BuildingType.Stables) && Has(BuildingType.ArcheryRange),
                UnitType.PaladinRider => Has(BuildingType.Stables) && Has(BuildingType.ArcaneSanctum),
                UnitType.Berserker => Has(BuildingType.Blacksmith),
                UnitType.Crossbowman => Has(BuildingType.Blacksmith),
                UnitType.Warlock => Has(BuildingType.Blacksmith) && Has(BuildingType.ArcaneSanctum),
                UnitType.Ballista => Has(BuildingType.Blacksmith) || Has(BuildingType.SiegeWorkshop),
                UnitType.RoyalGuard => Has(BuildingType.Barracks) && maxT >= 2,
                UnitType.Sapper => Has(BuildingType.SiegeWorkshop),
                UnitType.Catapult => Has(BuildingType.SiegeWorkshop),
                UnitType.GryphonRider => Has(BuildingType.Stables) && maxT >= 2,
                UnitType.Dragon => Has(BuildingType.DragonRoost),
                // Xeno Hive base, brood & apex
                UnitType.Drone => Has(BuildingType.Overhive),
                UnitType.Scytheling => Has(BuildingType.SpawningPool),
                UnitType.BileBomber => Has(BuildingType.SpawningPool),
                UnitType.Ravager => Has(BuildingType.SpawningPool) && maxT >= 2,
                UnitType.AcidSpitter => Has(BuildingType.SporeNest),
                UnitType.SporeLurker => Has(BuildingType.SporeNest) && maxT >= 2,
                UnitType.PlasmaMantis => Has(BuildingType.SporeNest) && maxT >= 2,
                UnitType.CarapaceCharger => Has(BuildingType.ChitinFoundry),
                UnitType.ArtilleryBeetle => Has(BuildingType.ChitinFoundry) && maxT >= 2,
                UnitType.Mutalisk => Has(BuildingType.BioSpire),
                UnitType.WraithScreecher => Has(BuildingType.BioSpire),
                UnitType.VoidStinger => Has(BuildingType.BioSpire) || (Has(BuildingType.SpawningPool) && maxT >= 2),
                UnitType.Cerebrate => Has(BuildingType.Overhive) && maxT >= 2,
                UnitType.BroodQueen => Has(BuildingType.AbyssalDen),
                UnitType.Broodlord => Has(BuildingType.AbyssalDen),
                UnitType.HiveLeviathan => Has(BuildingType.AbyssalDen),
                _ => true
            };
        }

        public bool IsUpgradeUnlockedInCampaign(FactionId faction, UpgradeKind kind)
        {
            var fs = GetFaction(faction);
            // Xeno Hive has zero mounted units — hide WarBarding permanently for Xeno!
            if (fs.Race == RaceId.XenoHive && kind == UpgradeKind.WarBarding)
                return false;
            if (ActiveMissionId <= 0) return true;
            int maxT = faction == FactionId.Player ? ActiveMaxKeepTier : ActiveEnemyMaxKeepTier;
            if (kind == UpgradeKind.KeepTierUpgrade)
                return maxT >= 2 && fs.KeepTier < maxT;
            // On starter missions (M1/X1, MaxKeepTier == 1), keep BattleTactics hidden so TECH stays focused on basics!
            if (kind == UpgradeKind.BattleTactics && maxT < 2)
                return false;
            BuildingType reqBt = GameCatalog.GetUpgradeRequiredBuilding(kind, fs.Race);
            return IsBuildingUnlockedInCampaign(faction, reqBt);
        }

        public bool IsHeroReviveUnlockedInCampaign(FactionId faction)
        {
            if (ActiveMissionId <= 0) return true;
            var fs = GetFaction(faction);
            if (fs.Race == RaceId.XenoHive)
                return (faction == FactionId.Player ? ActiveMaxKeepTier : ActiveEnemyMaxKeepTier) >= 2
                    || IsBuildingUnlockedInCampaign(faction, BuildingType.SynapseSpire);
            return IsBuildingUnlockedInCampaign(faction, BuildingType.AltarOfLords);
        }
        public MissionGoalKind ActiveMissionGoalKind { get; private set; } = MissionGoalKind.DestroyStronghold;
        public float MissionGoalTimer { get; private set; }
        public int MissionWaveIndex => _enemyWaveIndex;
        public int MissionGoalTargetCount { get; private set; }
        public BuildingType MissionGoalTargetBuilding { get; private set; } = BuildingType.SporeNest;
        public int MissionRelicsCollectedCount { get; private set; }
        public int MissionTargetsDestroyedCount { get; private set; }
        // Multi-stage campaign narrative state
        public int ActiveStageIndex { get; private set; }
        public MissionStageSpec[] MissionStages { get; private set; } = Array.Empty<MissionStageSpec>();
        public int ActiveStageCount => MissionStages.Length;
        public float StageHoldElapsed { get; private set; }
        public int RescuedGarrisonsCount { get; private set; }
        public int EscortArrivedCount { get; private set; }
        public int StageBossesSlainCount { get; private set; }
        public bool AllowEarlyStrongholdVictory { get; private set; } = true;
        public bool AllowCurrentEarlyStrongholdVictory =>
            MissionStages.Length > 0 && ActiveStageIndex < MissionStages.Length
                ? MissionStages[ActiveStageIndex].AllowEarlyStrongholdVictory
                : AllowEarlyStrongholdVictory;
        public int UnitsTrainedCount { get; private set; }
        public int EnemiesSlainCount { get; private set; }
        public int BossesSlainCount { get; private set; }
        public int BuildingsRazedCount { get; private set; }
        public int TotalTimberHarvested { get; private set; }
        public int TotalOreHarvested { get; private set; }
        public int EnemyUnitsTrainedCount { get; private set; }
        public int EnemyEnemiesSlainCount { get; private set; }
        public int EnemyBuildingsRazedCount { get; private set; }
        public int EnemyTotalTimberHarvested { get; private set; }
        public int EnemyTotalOreHarvested { get; private set; }
        public int EnemyPeakArmySize { get; private set; }
        public int EnemyBossesSlainCount { get; private set; }
        public int EnemyRelicsCollectedCount { get; private set; }
        public int EnemyBeaconsCapturedCount { get; private set; }
        public float EnemyTotalDamageDealt { get; private set; }
        public (int Timber, int Ore, int Slain, int Razed, int Trained, int PeakArmy) GetFactionStats(FactionId faction) =>
            faction == FactionId.Enemy
                ? (EnemyTotalTimberHarvested, EnemyTotalOreHarvested, EnemyEnemiesSlainCount, EnemyBuildingsRazedCount, EnemyUnitsTrainedCount, EnemyPeakArmySize)
                : (TotalTimberHarvested, TotalOreHarvested, EnemiesSlainCount, BuildingsRazedCount, UnitsTrainedCount, PeakArmySize);
        public (int Bosses, int Relics, int Beacons, float Damage) GetFactionAccoladeStats(FactionId faction) =>
            faction == FactionId.Enemy
                ? (EnemyBossesSlainCount, EnemyRelicsCollectedCount, EnemyBeaconsCapturedCount, EnemyTotalDamageDealt)
                : (BossesSlainCount, RelicsCollectedCount, BeaconsCapturedCount, TotalDamageDealt);
        public void ApplySyncedFactionStats(FactionId faction, int timber, int ore, int slain, int razed, int trained, int peakArmy,
            int bosses = 0, int relics = 0, int beacons = 0, float damage = 0f, bool hasExtended = false)
        {
            if (faction == FactionId.Enemy)
            {
                EnemyTotalTimberHarvested = timber; EnemyTotalOreHarvested = ore;
                EnemyEnemiesSlainCount = slain; EnemyBuildingsRazedCount = razed;
                EnemyUnitsTrainedCount = trained; EnemyPeakArmySize = peakArmy;
                if (hasExtended) { EnemyBossesSlainCount = bosses; EnemyRelicsCollectedCount = relics; EnemyBeaconsCapturedCount = beacons; EnemyTotalDamageDealt = damage; }
            }
            else
            {
                TotalTimberHarvested = timber; TotalOreHarvested = ore;
                EnemiesSlainCount = slain; BuildingsRazedCount = razed;
                UnitsTrainedCount = trained; PeakArmySize = peakArmy;
                if (hasExtended) { BossesSlainCount = bosses; RelicsCollectedCount = relics; BeaconsCapturedCount = beacons; TotalDamageDealt = damage; }
            }
        }
        public void ApplySyncedAlert(Vec2 pos, AlertCategory category, float timer)
            => ApplySyncedAlert(FactionId.Player, pos, category, timer);
        public void ApplySyncedAlert(FactionId faction, Vec2 pos, AlertCategory category, float timer)
        {
            int fi = AlertIdx(faction);
            _lastAlertPos[fi] = pos;
            _lastAlertCat[fi] = category;
            _alertTimerByFaction[fi] = Math.Max(0f, timer);
        }
        private readonly List<(float Time, int Amount)> _playerTimberSamples = new();
        private readonly List<(float Time, int Amount)> _playerOreSamples = new();
        private readonly List<(float Time, int Amount)> _enemyTimberSamples = new();
        private readonly List<(float Time, int Amount)> _enemyOreSamples = new();
        private void RecordPlayerIncome(int timber, int ore) => RecordFactionIncome(FactionId.Player, timber, ore);
        private void RecordFactionIncome(FactionId faction, int timber, int ore)
        {
            var tList = faction == FactionId.Player ? _playerTimberSamples : _enemyTimberSamples;
            var oList = faction == FactionId.Player ? _playerOreSamples : _enemyOreSamples;
            if (timber > 0) tList.Add((ElapsedTime, timber));
            if (ore > 0) oList.Add((ElapsedTime, ore));
            float cutoff = ElapsedTime - 30f;
            while (tList.Count > 0 && tList[0].Time < cutoff) tList.RemoveAt(0);
            while (oList.Count > 0 && oList[0].Time < cutoff) oList.RemoveAt(0);
        }
        private int ComputeIncomePerMin(List<(float Time, int Amount)> samples)
        {
            float cutoff = ElapsedTime - 30f;
            int sum = 0;
            for (int i = samples.Count - 1; i >= 0; i--)
            {
                if (samples[i].Time < cutoff) break;
                sum += samples[i].Amount;
            }
            float window = Math.Clamp(ElapsedTime, 10f, 30f);
            return (int)MathF.Round(sum * (60f / window));
        }
        private bool _syncedIncomeActive;
        private int _syncedPTimberInc, _syncedPOreInc, _syncedETimberInc, _syncedEOreInc;
        internal void ApplySyncedIncomePerMin(int pt, int po, int et, int eo)
        {
            _syncedIncomeActive = true;
            _syncedPTimberInc = pt; _syncedPOreInc = po;
            _syncedETimberInc = et; _syncedEOreInc = eo;
        }
        public int PlayerTimberIncomePerMin => _syncedIncomeActive ? _syncedPTimberInc : ComputeIncomePerMin(_playerTimberSamples);
        public int PlayerOreIncomePerMin => _syncedIncomeActive ? _syncedPOreInc : ComputeIncomePerMin(_playerOreSamples);
        public int EnemyTimberIncomePerMin => _syncedIncomeActive ? _syncedETimberInc : ComputeIncomePerMin(_enemyTimberSamples);
        public int EnemyOreIncomePerMin => _syncedIncomeActive ? _syncedEOreInc : ComputeIncomePerMin(_enemyOreSamples);
        public int GetCombatArmyCount(FactionId faction)
        {
            int c = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == faction && u.IsCombatUnit) c++;
            }
            return c;
        }
        public int PeakArmySize { get; private set; }
        public int[] PlayerUnitsTrainedByType { get; } = new int[40];
        public int[] PlayerUnitsLostByType { get; } = new int[40];
        public int[] PlayerKillsByType { get; } = new int[40];
        public int[] EnemyUnitsTrainedByType { get; } = new int[40];
        public int[] EnemyUnitsLostByType { get; } = new int[40];
        public int[] EnemyKillsByType { get; } = new int[40];
        public float TotalDamageDealt { get; private set; }
        public int BeaconsCapturedCount { get; private set; }
        public int RelicsCollectedCount { get; private set; }

        public List<(UnitType Type, int Trained, int Kills, int Lost)> GetTopWarLedgerEntries(int maxEntries = 6) =>
            GetTopWarLedgerEntries(FactionId.Player, maxEntries);

        public List<(UnitType Type, int Trained, int Kills, int Lost)> GetTopWarLedgerEntries(FactionId faction, int maxEntries = 6)
        {
            var trained = faction == FactionId.Enemy ? EnemyUnitsTrainedByType : PlayerUnitsTrainedByType;
            var kills = faction == FactionId.Enemy ? EnemyKillsByType : PlayerKillsByType;
            var lost = faction == FactionId.Enemy ? EnemyUnitsLostByType : PlayerUnitsLostByType;
            var rows = new List<(UnitType Type, int Trained, int Kills, int Lost)>();
            for (int i = 0; i < trained.Length; i++)
            {
                int tr = trained[i];
                int kl = kills[i];
                int ls = lost[i];
                if (tr > 0 || kl > 0 || ls > 0)
                    rows.Add(((UnitType)i, tr, kl, ls));
            }
            rows.Sort((a, b) =>
            {
                int kc = b.Kills.CompareTo(a.Kills);
                return kc != 0 ? kc : b.Trained.CompareTo(a.Trained);
            });
            if (rows.Count > maxEntries) rows.RemoveRange(maxEntries, rows.Count - maxEntries);
            return rows;
        }

        public string ExportWarLedgerCsv(FactionId faction)
        {
            var trained = faction == FactionId.Enemy ? EnemyUnitsTrainedByType : PlayerUnitsTrainedByType;
            var kills = faction == FactionId.Enemy ? EnemyKillsByType : PlayerKillsByType;
            var lost = faction == FactionId.Enemy ? EnemyUnitsLostByType : PlayerUnitsLostByType;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < trained.Length; i++)
            {
                if (trained[i] == 0 && kills[i] == 0 && lost[i] == 0) continue;
                if (sb.Length > 0) sb.Append(',');
                sb.Append(i).Append(':').Append(trained[i]).Append(':').Append(kills[i]).Append(':').Append(lost[i]);
            }
            return sb.ToString();
        }

        public void ApplySyncedWarLedgerCsv(FactionId faction, string csv)
        {
            var trained = faction == FactionId.Enemy ? EnemyUnitsTrainedByType : PlayerUnitsTrainedByType;
            var kills = faction == FactionId.Enemy ? EnemyKillsByType : PlayerKillsByType;
            var lost = faction == FactionId.Enemy ? EnemyUnitsLostByType : PlayerUnitsLostByType;
            Array.Clear(trained, 0, trained.Length);
            Array.Clear(kills, 0, kills.Length);
            Array.Clear(lost, 0, lost.Length);
            if (string.IsNullOrEmpty(csv)) return;
            var parts = csv.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i].Split(':');
                if (p.Length != 4) continue;
                if (!int.TryParse(p[0], out int idx) || idx < 0 || idx >= trained.Length) continue;
                if (!int.TryParse(p[1], out int tr)) tr = 0;
                if (!int.TryParse(p[2], out int kl)) kl = 0;
                if (!int.TryParse(p[3], out int ls)) ls = 0;
                trained[idx] = Math.Max(0, tr);
                kills[idx] = Math.Max(0, kl);
                lost[idx] = Math.Max(0, ls);
            }
        }
        public bool SideQuestActive { get; private set; }
        public bool SideQuestCompleted { get; private set; }
        public string SideQuestTitle { get; private set; } = "";
        public string SideQuestRewardText { get; private set; } = "";
        public Vec2 SideQuestTargetPos { get; private set; }
        private int _sideQuestBossUnitId = -1;
        private int _campaignEventStage;
        private float _lastCampaignBeatTime = -30f;
        private bool _campaignPhase2Triggered;

        internal void RestoreSideQuestState(bool active, bool completed, string title, string reward, Vec2 pos, int totT, int totO, int pkA)
        {
            SideQuestActive = active;
            SideQuestCompleted = completed;
            SideQuestTitle = title ?? "";
            SideQuestRewardText = reward ?? "";
            SideQuestTargetPos = pos;
            TotalTimberHarvested = totT;
            TotalOreHarvested = totO;
            PeakArmySize = pkA;
        }

        public (string Name, int Level, int Kills) GetHeroMvpSummary(FactionId faction)
        {
            UnitEntity? bestHero = null;
            UnitEntity? bestVet = null;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Faction != faction || !u.IsAlive) continue;
                if (u.IsHero)
                {
                    if (bestHero == null || u.HeroLevel > bestHero.HeroLevel || (u.HeroLevel == bestHero.HeroLevel && u.KillCount > bestHero.KillCount))
                        bestHero = u;
                }
                else if (u.IsCombatUnit && u.KillCount > 0)
                {
                    if (bestVet == null || u.KillCount > bestVet.KillCount)
                        bestVet = u;
                }
            }
            if (bestHero != null) return (bestHero.DisplayName, bestHero.HeroLevel, bestHero.KillCount);
            var fallen = GetFaction(faction).FallenHeroes;
            if (fallen.Count > 0)
            {
                var bestFallen = fallen[0];
                for (int fi = 1; fi < fallen.Count; fi++)
                {
                    var cand = fallen[fi];
                    if (cand.Level > bestFallen.Level || (cand.Level == bestFallen.Level && cand.KillCount > bestFallen.KillCount))
                        bestFallen = cand;
                }
                return (bestFallen.Name, bestFallen.Level, bestFallen.KillCount);
            }
            if (bestVet != null) return (bestVet.DisplayName, 0, bestVet.KillCount);
            return ("None", 0, 0);
        }

        // Dynamic weather state (deterministic per match & map preset)
        public WeatherKind CurrentWeather { get; private set; } = WeatherKind.Clear;
        public float WeatherIntensity { get; private set; }
        public float WindStrength { get; private set; } = 0.35f;
        private WeatherKind _targetWeather = WeatherKind.Clear;
        private float _weatherTimer = 55f;
        private int _weatherStep;

        public void SetWeather(WeatherKind kind, float intensity = 1f)
        {
            CurrentWeather = kind;
            _targetWeather = kind;
            WeatherIntensity = Math.Clamp(intensity, 0f, 1f);
            WindStrength = kind switch
            {
                WeatherKind.Misty => 0.25f,
                WeatherKind.Rain => 0.78f,
                WeatherKind.Storm => 1.25f,
                _ => 0.35f
            };
        }

        // Strategic AI telemetry & state
        public AiStrategyStyle EnemyStrategy { get; private set; }
        public AiCounterFocus EnemyCounterFocus { get; private set; }
        public int EnemyArmyProducedCount { get; private set; }
        public int EnemyExpansionsBuiltCount { get; private set; }
        public int EnemyTowersUpgradedCount { get; private set; }
        public int EnemyCreepRunsCount { get; private set; }
        public int EnemyHarassRunsCount { get; private set; }
        public int EnemyRetreatsCount { get; private set; }
        public int EnemyScoutsDispatchedCount { get; private set; }
        public int EnemyFlankAttacksCount { get; private set; }
        public int EnemyTauntsCount { get; private set; }
        public readonly List<MatchTimelinePoint> Timeline = new();
        private float _timelineTimer;
        private float _enemyTauntCooldown = 12f;
        private bool _enemyTurtleTauntSent;
        private bool _enemyExpandTauntSent;
        private bool _forsakenEarlyRaidSent;
        private bool _holdoutReliefSent;
        private bool _campaignCounterRaidSent;
        public bool CampaignCounterRaidSent => _campaignCounterRaidSent;
        private float _relicStormTimer = 60f;

        // Timers
        private float _enemyWaveTimer = 48f;
        private int _enemyWaveIndex;
        private float _enemyIncomeTimer;
        private float _enemyAiTimer = 6f;
        private int _enemyBuildStage;
        private bool _enemyHeroAscended;
        private float _enemyRecallCooldown;
        private float _enemyMacroTimer = 2.0f;
        private float _enemyScoutTimer = 18f;
        private float _enemyCounterTimer = 5f;
        private float _enemyTacticsTimer = 2.2f;
        private float _enemyHarassTimer = 52f;
        private float _enemyCreepTimer = 26f;
        private float _enemyMerchantTimer = 45f;
        private float _enemyExpandClearTimer;
        private bool _enemyNeedsSiege;
        private bool _enemyNeedsDetection;
        private float _enemyWorkerRebalanceTimer = 3.5f;
        private float _enemyAttackCooldown;
        private Vec2 _enemyRallyPos;
        private int _enemyAttackWaveCount;
        private float _fogUpdateTimer;
        private float _dutyRebalanceTimer;
        private float _autoRepairTimer = 2.0f;
        private readonly float[] _exhaustionAlertCooldown = new float[2];
        private bool _inOnHitSplash;
        private bool _inThorns;
        private float _enemyBeaconTimer = 65f;
        private float _commanderTimer = 1.5f;
        private int _nextId = 1;
        private int _nextSquadNumber = 1;
        private int _nameCursor;
        private readonly Random _rng;

        public SimulationWorld(int seed = 1337, MapPreset preset = MapPreset.TwinFords, SkirmishDifficulty difficulty = SkirmishDifficulty.Lord, RaceId playerRace = RaceId.IronCrown, RaceId enemyRace = RaceId.IronCrown, string? customMapCode = null, CommanderDoctrine playerDoctrine = CommanderDoctrine.Default, AiStrategyStyle? forcedAiStrategy = null, bool disableEnemyAi = false)
        {
            _rng = new Random(seed);
            Seed = seed;
            Preset = preset;
            Difficulty = difficulty;
            DisableEnemyAi = disableEnemyAi;
            Player.Race = playerRace;
            Player.Doctrine = playerDoctrine;
            Enemy.Race = enemyRace;
            _enemyWaveTimer = difficulty switch
            {
                SkirmishDifficulty.Squire => 75f,
                SkirmishDifficulty.Lord => 60f,
                _ => 48f
            };
            MapPreset dimPreset = WorldMap.TryPeekCustomMapPreset(customMapCode, out var peekP) ? peekP : preset;
            var (mapW, mapH) = WorldMap.GetPresetDimensions(dimPreset);
            Map = new WorldMap(mapW, mapH);
            if (!string.IsNullOrWhiteSpace(customMapCode) && Map.TryApplyCustomMapCode(customMapCode, out int cSeed, out MapPreset cPreset, preset))
            {
                Seed = cSeed;
                Preset = cPreset;
                CustomMapCode = customMapCode.Trim();
            }
            else
            {
                Map.GenerateSkirmishMap(seed, preset);
            }
            EnemyStrategy = forcedAiStrategy ?? (difficulty == SkirmishDifficulty.Squire ? AiStrategyStyle.Balanced : (AiStrategyStyle)(Math.Abs(seed) % 5));
            // Assign varied AI Commander Doctrine in Lord/Forsaken Skirmish BEFORE SetupInitialMatch so starting units/Larva receive doctrine perks!
            if (!disableEnemyAi && difficulty != SkirmishDifficulty.Squire && ActiveMissionId == 0 && !IsSurvivalMode && !IsTutorialMode)
            {
                Enemy.Doctrine = Enemy.Race == RaceId.XenoHive
                    ? (EnemyStrategy == AiStrategyStyle.Rush ? CommanderDoctrine.SwarmSurge : (EnemyStrategy is AiStrategyStyle.TechAirSiege or AiStrategyStyle.Turtle ? CommanderDoctrine.ApexBrood : CommanderDoctrine.Default))
                    : (EnemyStrategy is AiStrategyStyle.TechAirSiege ? CommanderDoctrine.SkyAndSiege : (EnemyStrategy is AiStrategyStyle.Rush or AiStrategyStyle.Turtle ? CommanderDoctrine.IronVanguard : CommanderDoctrine.Default));
            }
            SetupInitialMatch();
            var ekInit = GetKeep(FactionId.Enemy);
            if (ekInit != null)
            {
                Vec2 toCenter = new(Map.WorldWidth * 0.5f - ekInit.Center.X, Map.WorldHeight * 0.5f - ekInit.Center.Y);
                float len = toCenter.Length();
                _enemyRallyPos = len > 10f ? ekInit.Center + toCenter * (260f / len) : ekInit.Center + new Vec2(-200f, 160f);
            }
            RefreshPopulation();
            SampleTimelinePoint();
            UpdateFogOfWar();
        }

        private void UpdateSideQuest()
        {
            if (!SideQuestActive || SideQuestCompleted || ActiveMissionId <= 0) return;
            var sq = CampaignCatalog.GetSideQuest(ActiveMissionId);
            if (sq == null) return;
            bool done = false;
            if (sq.Kind == SideQuestKind.SlayBoss)
            {
                if (_sideQuestBossUnitId >= 0)
                {
                    var b = GetUnit(_sideQuestBossUnitId);
                    if (b == null || !b.IsAlive) done = true;
                    else SideQuestTargetPos = b.Position; // Live-track moving/kiting boss!
                }
                else
                {
                    // Fallback after loading an older save: check if target boss is still alive near objective
                    bool anyAlive = false;
                    float br2 = 420f * 420f;
                    for (int i = 0; i < Units.Count; i++)
                    {
                        var cu = Units[i];
                        if (cu.IsAlive && cu.Faction == FactionId.Neutral && cu.Type == sq.TargetBossType
                            && Vec2.DistanceSquared(cu.Position, SideQuestTargetPos) <= br2)
                        {
                            _sideQuestBossUnitId = cu.Id;
                            anyAlive = true;
                            break;
                        }
                    }
                    if (!anyAlive) done = true;
                }
            }
            else
            {
                float r2 = 145f * 145f;
                for (int i = 0; i < Units.Count; i++)
                {
                    var u = Units[i];
                    if (u.IsAlive && !u.IsHiddenInside && u.Faction == FactionId.Player && !u.IsWorker && Vec2.DistanceSquared(u.Position, SideQuestTargetPos) <= r2)
                    { done = true; break; }
                }
            }
            if (done) CompleteSideQuest(sq);
        }

        private void CompleteSideQuest(CampaignSideQuest sq)
        {
            SideQuestCompleted = true;
            Player.Ore += sq.RewardOre;
            var pKeep = GetKeep(FactionId.Player);
            Vec2 spawnOrigin = (sq.Kind is SideQuestKind.RescueScouts or SideQuestKind.VisitShrine && SideQuestTargetPos.LengthSquared() > 1f)
                ? SideQuestTargetPos
                : (pKeep?.Center ?? SideQuestTargetPos);
            if (sq.RewardUnit.HasValue && sq.RewardUnitCount > 0)
            {
                for (int i = 0; i < sq.RewardUnitCount; i++)
                {
                    Vec2 off = sq.Kind is SideQuestKind.RescueScouts or SideQuestKind.VisitShrine
                        ? new Vec2(-24f + i * 28f, 24f)
                        : new Vec2(105f + i * 28f, -40f);
                    SpawnCampaignUnitSafe(FactionId.Player, sq.RewardUnit.Value, spawnOrigin + off);
                }
            }
            if (sq.RewardRelic.HasValue)
            {
                var heroes = GetActiveHeroes(FactionId.Player);
                bool instantRelic = GameCatalog.IsInstantConsumableRelic(sq.RewardRelic.Value);
                UnitEntity? targetHero = null;
                if (instantRelic)
                {
                    for (int hi = 0; hi < heroes.Count; hi++)
                        if (!heroes[hi].IsHiddenInside) { targetHero = heroes[hi]; break; }
                }
                else
                {
                    for (int hi = 0; hi < heroes.Count; hi++)
                        if (!heroes[hi].IsHiddenInside && heroes[hi].Relics.Count < GameCatalog.MaxRelicsPerHero) { targetHero = heroes[hi]; break; }
                }
                if (targetHero != null && !instantRelic)
                {
                    targetHero.Relics.Add(sq.RewardRelic.Value);
                    if (targetHero.IsHero && !targetHero.IsCustomScaledBoss) RecalculateHeroStats(targetHero, preserveHpRatio: true);
                    else ApplyRelicFlatStats(targetHero, sq.RewardRelic.Value, +1);
                    RelicsCollectedCount++;
                    Events.Add(new SimEvent(SimEventKind.RelicCollected, targetHero.Position, FactionId.Player, 0f, $"{targetHero.DisplayName} claimed {GameCatalog.GetRelicName(sq.RewardRelic.Value)}!"));
                }
                else if (targetHero != null && instantRelic)
                {
                    var rk = sq.RewardRelic.Value;
                    if (rk == RelicKind.TomeOfStrength)
                    {
                        targetHero.BonusTomeDamage += 6f; targetHero.BonusTomeHp += 35f;
                        if (!targetHero.IsCustomScaledBoss) RecalculateHeroStats(targetHero);
                        else { targetHero.AttackDamage += 6f; targetHero.MaxHp += 35f; targetHero.Hp += 35f; }
                    }
                    else if (rk == RelicKind.TomeOfWisdom)
                    {
                        AwardXpToSingleHero(targetHero, 120);
                        targetHero.BonusTomeWisdomCount++;
                        targetHero.HeroSkillCooldown *= 0.85f;
                        targetHero.HeroUltCooldown *= 0.85f;
                    }
                    else if (rk == RelicKind.TomeOfFortitude)
                    {
                        targetHero.BonusTomeArmor += 2f; targetHero.BonusTomeHp += 65f;
                        if (!targetHero.IsCustomScaledBoss) RecalculateHeroStats(targetHero);
                        else { targetHero.Armor += 2f; targetHero.MaxHp += 65f; targetHero.Hp += 65f; }
                    }
                    else if (rk == RelicKind.ScrollOfProtection)
                    {
                        if (targetHero.Consumables.Count < GameCatalog.MaxConsumablesPerHero)
                        {
                            targetHero.Consumables.Add(HeroConsumableKind.ScrollOfProtection);
                        }
                        else
                        {
                            // Bag full fallback: trigger immediate +120 AoE shield matching UpdateRelicPickups
                            for (int ai = 0; ai < Units.Count; ai++)
                            {
                                var al = Units[ai];
                                if (al.IsAlive && !al.IsHiddenInside && al.Faction == targetHero.Faction && Vec2.DistanceSquared(al.Position, targetHero.Position) <= 260f * 260f)
                                {
                                    al.ShieldHp = MathF.Max(al.ShieldHp, 120f);
                                    al.ShieldTimer = MathF.Max(al.ShieldTimer, 14f);
                                }
                            }
                        }
                    }
                    RelicsCollectedCount++;
                    Events.Add(new SimEvent(SimEventKind.RelicCollected, targetHero.Position, FactionId.Player, 0f, $"{targetHero.DisplayName} claimed {GameCatalog.GetRelicName(rk)}!"));
                }
                else
                {
                    RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = sq.RewardRelic.Value, Position = SnapWalkableWorldPos(spawnOrigin + new Vec2(28f, 18f), 6) });
                }
            }
            // Triumph Rally Burst: heal, shield & award Hero XP to nearby player forces!
            float burstR2 = 260f * 260f;
            for (int i = 0; i < Units.Count; i++)
            {
                var fu = Units[i];
                if (!fu.IsAlive || fu.IsHiddenInside || fu.Faction != FactionId.Player) continue;
                if (Vec2.DistanceSquared(fu.Position, SideQuestTargetPos) <= burstR2)
                {
                    fu.Hp = MathF.Min(fu.MaxHp, fu.Hp + fu.MaxHp * 0.35f);
                    fu.ShieldHp = MathF.Max(fu.ShieldHp, 80f);
                    fu.ShieldTimer = MathF.Max(fu.ShieldTimer, 12f);
                    fu.HealFlashTimer = 0.7f;
                }
            }
            AwardHeroXp(SideQuestTargetPos, FactionId.Player, 75);
            Events.Add(new SimEvent(SimEventKind.HeroAscended, SideQuestTargetPos, FactionId.Player, 0f, $"BONUS COMPLETE: {sq.Title} ({sq.RewardSummary})"));
        }

        public static SimulationWorld CreateCampaignWorld(int missionId, SkirmishDifficulty? difficultyOverride = null, int priorArcMasteryCount = 0)
        {
            var spec = CampaignCatalog.GetMission(missionId) ?? CampaignCatalog.Missions[0];
            SkirmishDifficulty effDiff = difficultyOverride ?? spec.Difficulty;
            var world = new SimulationWorld(spec.Seed, spec.Preset, effDiff, spec.PlayerRace, spec.EnemyRace);
            world.ApplyCampaignMission(spec.Id, effDiff, priorArcMasteryCount);
            return world;
        }

        internal sealed class SavedInternalState
        {
            public bool TutMovedOrAttacked, TutTrainedOrBuilt, TutEvolved, TutUpgradedTower;
            public List<(Vec2 Center, bool Rewarded)> CampStates = new();
            public Dictionary<int, List<int>> CampGuardIds = new();
            public int CampaignEventStage;
            public float LastCampaignBeatTime = -30f;
            public bool CampaignPhase2Triggered;
            public int SideQuestBossUnitId = -1;
            public float RelicStormTimer = 60f;
            public bool ForsakenEarlyRaidSent;
            public bool HoldoutReliefSent;
            public bool EnemyTurtleTauntSent;
            public bool EnemyExpandTauntSent;
            public int ActiveStageIndex;
            public float StageHoldElapsed;
            public int RescuedGarrisonsCount;
            public int EscortArrivedCount;
            public int StageBossesSlainCount;
            public AiStrategyStyle EnemyStrategy;
            public WeatherKind TargetWeather;
            public float WeatherTimer;
            public int WeatherStep;
            public float EnemyWaveTimer;
            public int EnemyWaveIndex;
            public int EnemyAttackWaveCount;
            public int EnemyArmyProducedCount;
            public float EnemyAttackCooldown;
            public int EnemyTowersUpgradedCount;
            public Vec2 EnemyRallyPos;
            public float EnemyIncomeTimer;
            public float EnemyAiTimer;
            public int EnemyBuildStage;
            public bool EnemyHeroAscended;
            public float EnemyRecallCooldown;
            public float FogUpdateTimer;
            public float DutyRebalanceTimer;
            public float CommanderTimer;
            public int NextId;
            public int NextSquadNumber;
            public int NameCursor;
            public Vec2 LastAlertPosition;
            public AlertCategory LastAlertCategory;
            public float AlertTimer;
            public Vec2 EnemyLastAlertPosition;
            public AlertCategory EnemyLastAlertCategory;
            public float EnemyAlertTimer;
            public AiCounterFocus EnemyCounterFocus;
            public float EnemyMacroTimer, EnemyScoutTimer, EnemyCounterTimer, EnemyTacticsTimer, EnemyHarassTimer, EnemyCreepTimer, EnemyBeaconTimer;
            public float EnemyMerchantTimer = 45f, EnemyExpandClearTimer, EnemyWorkerRebalanceTimer = 3.5f, TimelineTimer, EnemyTauntCooldown = 12f;
            public bool EnemyNeedsSiege, EnemyNeedsDetection;
            public int BossesSlainCount, BeaconsCapturedCount, RelicsCollectedCount;
            public float TotalDamageDealt;
            public int EnemyUnitsTrainedCount, EnemyEnemiesSlainCount, EnemyBuildingsRazedCount;
            public int EnemyTotalTimberHarvested, EnemyTotalOreHarvested, EnemyPeakArmySize;
            public int EnemyBossesSlainCount, EnemyBeaconsCapturedCount, EnemyRelicsCollectedCount;
            public float EnemyTotalDamageDealt;
            public int[]? PlayerUnitsTrained, PlayerUnitsLost, PlayerKills;
            public int[]? EnemyUnitsTrained, EnemyUnitsLost, EnemyKills;
        }

        internal SimulationWorld(WorldMap map, int seed, MapPreset preset, SkirmishDifficulty difficulty, string customMapCode)
        {
            _rng = new Random(seed ^ 0x5A39);
            Map = map;
            Seed = seed;
            Preset = preset;
            Difficulty = difficulty;
            CustomMapCode = customMapCode ?? "";
        }

        internal void SetLoadedModes(
            bool isSurvival, int survivalWave, int survivalScore, float survivalWaveTimer,
            bool isTutorial, int tutorialStep,
            int missionId, string missionTitle, string missionObjective,
            MissionGoalKind goalKind, float goalTimer, int goalTargetCount, BuildingType goalTargetBuilding,
            int relicsCollected, int targetsDestroyed,
            int trainedCount, int slainCount, int razedCount,
            WeatherKind curWeather, float weatherIntensity, float windStrength)
        {
            IsSurvivalMode = isSurvival;
            SurvivalWave = survivalWave;
            SurvivalScore = survivalScore;
            SurvivalWaveTimer = survivalWaveTimer;
            IsTutorialMode = isTutorial;
            TutorialStep = tutorialStep;
            ActiveMissionId = missionId;
            ActiveMissionTitle = missionTitle ?? "";
            ActiveMissionObjective = missionObjective ?? "";
            ActiveMissionGoalKind = goalKind;
            MissionGoalTimer = goalTimer;
            MissionGoalTargetCount = goalTargetCount;
            MissionGoalTargetBuilding = goalTargetBuilding;
            MissionRelicsCollectedCount = relicsCollected;
            MissionTargetsDestroyedCount = targetsDestroyed;
            UnitsTrainedCount = trainedCount;
            EnemiesSlainCount = slainCount;
            BuildingsRazedCount = razedCount;
            CurrentWeather = curWeather;
            WeatherIntensity = weatherIntensity;
            WindStrength = windStrength;
        }

        internal void ApplySyncedModeProgress(
            int survivalWave, int survivalScore, float survivalWaveTimer, List<SurvivalBlessingKind>? blessings,
            float missionGoalTimer, int missionRelicsCollected, int missionTargetsDestroyed, bool sideQuestCompleted,
            bool hasSideQuestPos = false, float sideQuestX = 0f, float sideQuestY = 0f, int missionWaveIndex = 0, int tutorialStep = 0)
        {
            if (IsSurvivalMode)
            {
                SurvivalWave = survivalWave;
                SurvivalScore = survivalScore;
                SurvivalWaveTimer = survivalWaveTimer;
                if (blessings != null)
                {
                    ActiveBlessings.Clear();
                    for (int i = 0; i < blessings.Count; i++) ActiveBlessings.Add(blessings[i]);
                }
            }
            if (ActiveMissionId > 0)
            {
                MissionGoalTimer = missionGoalTimer;
                MissionRelicsCollectedCount = missionRelicsCollected;
                MissionTargetsDestroyedCount = missionTargetsDestroyed;
                SideQuestCompleted = sideQuestCompleted;
                if (hasSideQuestPos) SideQuestTargetPos = new Vec2(sideQuestX, sideQuestY);
                if (missionWaveIndex > 0) _enemyWaveIndex = missionWaveIndex;
            }
            if (IsTutorialMode)
                TutorialStep = Math.Max(0, tutorialStep);
        }

        internal SavedInternalState ExportInternalState()
        {
            var st = new SavedInternalState
            {
                TutMovedOrAttacked = _tutMovedOrAttacked,
                TutTrainedOrBuilt = _tutTrainedOrBuilt,
                TutEvolved = _tutEvolved,
                TutUpgradedTower = _tutUpgradedTower,
                CampaignEventStage = _campaignEventStage,
                LastCampaignBeatTime = _lastCampaignBeatTime,
                CampaignPhase2Triggered = _campaignPhase2Triggered,
                SideQuestBossUnitId = _sideQuestBossUnitId,
                RelicStormTimer = _relicStormTimer,
                ForsakenEarlyRaidSent = _forsakenEarlyRaidSent,
                HoldoutReliefSent = _holdoutReliefSent,
                EnemyTurtleTauntSent = _enemyTurtleTauntSent,
                EnemyExpandTauntSent = _enemyExpandTauntSent,
                ActiveStageIndex = ActiveStageIndex,
                StageHoldElapsed = StageHoldElapsed,
                RescuedGarrisonsCount = RescuedGarrisonsCount,
                EscortArrivedCount = EscortArrivedCount,
                StageBossesSlainCount = StageBossesSlainCount,
                EnemyStrategy = EnemyStrategy,
                TargetWeather = _targetWeather,
                WeatherTimer = _weatherTimer,
                WeatherStep = _weatherStep,
                EnemyWaveTimer = _enemyWaveTimer,
                EnemyWaveIndex = _enemyWaveIndex,
                EnemyAttackWaveCount = _enemyAttackWaveCount,
                EnemyArmyProducedCount = EnemyArmyProducedCount,
                EnemyAttackCooldown = _enemyAttackCooldown,
                EnemyTowersUpgradedCount = EnemyTowersUpgradedCount,
                EnemyRallyPos = _enemyRallyPos,
                EnemyIncomeTimer = _enemyIncomeTimer,
                EnemyAiTimer = _enemyAiTimer,
                EnemyBuildStage = _enemyBuildStage,
                EnemyHeroAscended = _enemyHeroAscended,
                EnemyRecallCooldown = _enemyRecallCooldown,
                FogUpdateTimer = _fogUpdateTimer,
                DutyRebalanceTimer = _dutyRebalanceTimer,
                CommanderTimer = _commanderTimer,
                NextId = _nextId,
                NextSquadNumber = _nextSquadNumber,
                NameCursor = _nameCursor,
                LastAlertPosition = LastAlertPosition,
                LastAlertCategory = LastAlertCategory,
                AlertTimer = AlertTimer,
                EnemyLastAlertPosition = _lastAlertPos[1],
                EnemyLastAlertCategory = _lastAlertCat[1],
                EnemyAlertTimer = _alertTimerByFaction[1],
                EnemyCounterFocus = EnemyCounterFocus,
                EnemyMacroTimer = _enemyMacroTimer,
                EnemyScoutTimer = _enemyScoutTimer,
                EnemyCounterTimer = _enemyCounterTimer,
                EnemyTacticsTimer = _enemyTacticsTimer,
                EnemyHarassTimer = _enemyHarassTimer,
                EnemyCreepTimer = _enemyCreepTimer,
                EnemyBeaconTimer = _enemyBeaconTimer,
                EnemyMerchantTimer = _enemyMerchantTimer,
                EnemyExpandClearTimer = _enemyExpandClearTimer,
                EnemyWorkerRebalanceTimer = _enemyWorkerRebalanceTimer,
                TimelineTimer = _timelineTimer,
                EnemyTauntCooldown = _enemyTauntCooldown,
                EnemyNeedsSiege = _enemyNeedsSiege,
                EnemyNeedsDetection = _enemyNeedsDetection,
                BossesSlainCount = BossesSlainCount,
                BeaconsCapturedCount = BeaconsCapturedCount,
                RelicsCollectedCount = RelicsCollectedCount,
                TotalDamageDealt = TotalDamageDealt,
                EnemyUnitsTrainedCount = EnemyUnitsTrainedCount,
                EnemyEnemiesSlainCount = EnemyEnemiesSlainCount,
                EnemyBuildingsRazedCount = EnemyBuildingsRazedCount,
                EnemyTotalTimberHarvested = EnemyTotalTimberHarvested,
                EnemyTotalOreHarvested = EnemyTotalOreHarvested,
                EnemyPeakArmySize = EnemyPeakArmySize,
                EnemyBossesSlainCount = EnemyBossesSlainCount,
                EnemyBeaconsCapturedCount = EnemyBeaconsCapturedCount,
                EnemyRelicsCollectedCount = EnemyRelicsCollectedCount,
                EnemyTotalDamageDealt = EnemyTotalDamageDealt,
                PlayerUnitsTrained = (int[])PlayerUnitsTrainedByType.Clone(),
                PlayerUnitsLost = (int[])PlayerUnitsLostByType.Clone(),
                PlayerKills = (int[])PlayerKillsByType.Clone(),
                EnemyUnitsTrained = (int[])EnemyUnitsTrainedByType.Clone(),
                EnemyUnitsLost = (int[])EnemyUnitsLostByType.Clone(),
                EnemyKills = (int[])EnemyKillsByType.Clone()
            };
            st.CampStates.AddRange(_campStates);
            foreach (var kv in _campGuardIds)
                st.CampGuardIds[kv.Key] = new List<int>(kv.Value);
            return st;
        }

        internal void ImportInternalState(SavedInternalState st)
        {
            _tutMovedOrAttacked = st.TutMovedOrAttacked;
            _tutTrainedOrBuilt = st.TutTrainedOrBuilt;
            _tutEvolved = st.TutEvolved;
            _tutUpgradedTower = st.TutUpgradedTower;
            _campStates.Clear();
            _campStates.AddRange(st.CampStates);
            _campGuardIds.Clear();
            foreach (var kv in st.CampGuardIds)
                _campGuardIds[kv.Key] = new List<int>(kv.Value);
            _campaignEventStage = st.CampaignEventStage;
            _lastCampaignBeatTime = st.LastCampaignBeatTime;
            _campaignPhase2Triggered = st.CampaignPhase2Triggered;
            _sideQuestBossUnitId = st.SideQuestBossUnitId;
            _relicStormTimer = st.RelicStormTimer > 0f ? st.RelicStormTimer : 60f;
            _forsakenEarlyRaidSent = st.ForsakenEarlyRaidSent;
            _holdoutReliefSent = st.HoldoutReliefSent;
            _enemyTurtleTauntSent = st.EnemyTurtleTauntSent;
            _enemyExpandTauntSent = st.EnemyExpandTauntSent;
            SyncMultiStageState(st.ActiveStageIndex, st.StageHoldElapsed, st.RescuedGarrisonsCount, st.EscortArrivedCount, st.StageBossesSlainCount);
            EnemyStrategy = st.EnemyStrategy;
            _targetWeather = st.TargetWeather;
            _weatherTimer = st.WeatherTimer;
            _weatherStep = st.WeatherStep;
            _enemyWaveTimer = st.EnemyWaveTimer;
            _enemyWaveIndex = st.EnemyWaveIndex;
            _enemyAttackWaveCount = st.EnemyAttackWaveCount;
            EnemyArmyProducedCount = st.EnemyArmyProducedCount;
            _enemyAttackCooldown = st.EnemyAttackCooldown;
            EnemyTowersUpgradedCount = st.EnemyTowersUpgradedCount;
            _enemyRallyPos = st.EnemyRallyPos;
            _enemyIncomeTimer = st.EnemyIncomeTimer;
            _enemyAiTimer = st.EnemyAiTimer;
            _enemyBuildStage = st.EnemyBuildStage;
            _enemyHeroAscended = st.EnemyHeroAscended;
            _enemyRecallCooldown = st.EnemyRecallCooldown;
            _fogUpdateTimer = st.FogUpdateTimer;
            _dutyRebalanceTimer = st.DutyRebalanceTimer;
            _commanderTimer = st.CommanderTimer;
            _nextId = Math.Max(1, st.NextId);
            _nextSquadNumber = Math.Max(1, st.NextSquadNumber);
            _nameCursor = st.NameCursor;
            LastAlertPosition = st.LastAlertPosition;
            LastAlertCategory = st.LastAlertCategory;
            AlertTimer = st.AlertTimer;
            _lastAlertPos[1] = st.EnemyLastAlertPosition;
            _lastAlertCat[1] = st.EnemyLastAlertCategory;
            _alertTimerByFaction[1] = Math.Max(0f, st.EnemyAlertTimer);
            EnemyCounterFocus = st.EnemyCounterFocus;
            _enemyMacroTimer = st.EnemyMacroTimer;
            _enemyScoutTimer = st.EnemyScoutTimer;
            _enemyCounterTimer = st.EnemyCounterTimer;
            _enemyTacticsTimer = st.EnemyTacticsTimer;
            _enemyHarassTimer = st.EnemyHarassTimer;
            _enemyCreepTimer = st.EnemyCreepTimer;
            _enemyBeaconTimer = st.EnemyBeaconTimer;
            _enemyMerchantTimer = st.EnemyMerchantTimer;
            _enemyExpandClearTimer = st.EnemyExpandClearTimer;
            _enemyWorkerRebalanceTimer = st.EnemyWorkerRebalanceTimer;
            _timelineTimer = st.TimelineTimer;
            _enemyTauntCooldown = st.EnemyTauntCooldown;
            _enemyNeedsSiege = st.EnemyNeedsSiege;
            _enemyNeedsDetection = st.EnemyNeedsDetection;
            BossesSlainCount = st.BossesSlainCount;
            BeaconsCapturedCount = st.BeaconsCapturedCount;
            RelicsCollectedCount = st.RelicsCollectedCount;
            TotalDamageDealt = st.TotalDamageDealt;
            EnemyUnitsTrainedCount = st.EnemyUnitsTrainedCount;
            EnemyEnemiesSlainCount = st.EnemyEnemiesSlainCount;
            EnemyBuildingsRazedCount = st.EnemyBuildingsRazedCount;
            EnemyTotalTimberHarvested = st.EnemyTotalTimberHarvested;
            EnemyTotalOreHarvested = st.EnemyTotalOreHarvested;
            EnemyPeakArmySize = st.EnemyPeakArmySize;
            EnemyBossesSlainCount = st.EnemyBossesSlainCount;
            EnemyBeaconsCapturedCount = st.EnemyBeaconsCapturedCount;
            EnemyRelicsCollectedCount = st.EnemyRelicsCollectedCount;
            EnemyTotalDamageDealt = st.EnemyTotalDamageDealt;
            if (st.PlayerUnitsTrained != null) Array.Copy(st.PlayerUnitsTrained, PlayerUnitsTrainedByType, Math.Min(st.PlayerUnitsTrained.Length, PlayerUnitsTrainedByType.Length));
            if (st.PlayerUnitsLost != null) Array.Copy(st.PlayerUnitsLost, PlayerUnitsLostByType, Math.Min(st.PlayerUnitsLost.Length, PlayerUnitsLostByType.Length));
            if (st.PlayerKills != null) Array.Copy(st.PlayerKills, PlayerKillsByType, Math.Min(st.PlayerKills.Length, PlayerKillsByType.Length));
            if (st.EnemyUnitsTrained != null) Array.Copy(st.EnemyUnitsTrained, EnemyUnitsTrainedByType, Math.Min(st.EnemyUnitsTrained.Length, EnemyUnitsTrainedByType.Length));
            if (st.EnemyUnitsLost != null) Array.Copy(st.EnemyUnitsLost, EnemyUnitsLostByType, Math.Min(st.EnemyUnitsLost.Length, EnemyUnitsLostByType.Length));
            if (st.EnemyKills != null) Array.Copy(st.EnemyKills, EnemyKillsByType, Math.Min(st.EnemyKills.Length, EnemyKillsByType.Length));
        }

        public void ApplyCampaignMission(int missionId, SkirmishDifficulty? difficultyOverride = null, int priorArcMasteryCount = 0)
        {
            var spec = CampaignCatalog.GetMission(missionId);
            if (spec == null) return;
            SkirmishDifficulty effDiff = difficultyOverride ?? spec.Difficulty;
            Enemy.Doctrine = CommanderDoctrine.Default;
            ActiveMissionId = spec.Id;
            ActiveMissionTitle = $"{spec.Code}: {spec.Title}";
            ActiveMissionObjective = spec.Objective;
            ActiveAllowedBuildingsMask = spec.AllowedBuildingsMask;
            ActiveMaxKeepTier = Math.Clamp(spec.MaxKeepTierAllowed, 1, 3);
            ActiveEnemyAllowedBuildingsMask = spec.EnemyAllowedBuildingsMask;
            ActiveEnemyMaxKeepTier = Math.Clamp(spec.EnemyMaxKeepTierAllowed, 1, 3);
            ActiveMissionUnlockCallout = spec.UnlockCallout;
            // Rebuild neutral monster camps to match this mission's tech level (remove ALL base neutrals so zero snapped EmberDrakes leak as orphans!)
            if (spec.CampBossPool.Length > 0)
            {
                for (int ui = Units.Count - 1; ui >= 0; ui--)
                {
                    var u = Units[ui];
                    if (u.Faction != FactionId.Neutral) continue;
                    _unitsById.Remove(u.Id);
                    Units.RemoveAt(ui);
                }
                int keepCamps = Math.Clamp(spec.MaxNeutralCamps, 1, Math.Max(1, _campStates.Count));
                if (_campStates.Count > keepCamps)
                    _campStates.RemoveRange(keepCamps, _campStates.Count - keepCamps);
                _campGuardIds.Clear();
                for (int ci = 0; ci < _campStates.Count; ci++)
                {
                    Vec2 cPos = _campStates[ci].Center;
                    UnitType bossT = spec.CampBossPool[ci % spec.CampBossPool.Length];
                    UnitType[] escPool = spec.CampEscortPool.Length > 0 ? spec.CampEscortPool : new[] { UnitType.DireWolf };
                    var gIds = new List<int>(3);
                    var bGuard = SpawnCampaignUnitSafe(FactionId.Neutral, bossT, cPos + new Vec2(0f, -10f));
                    bGuard.ManualGuardPos = cPos; gIds.Add(bGuard.Id);
                    var eGuard1 = SpawnCampaignUnitSafe(FactionId.Neutral, escPool[ci % escPool.Length], cPos + new Vec2(-28f, 16f));
                    eGuard1.ManualGuardPos = cPos; gIds.Add(eGuard1.Id);
                    if (!spec.GentleStarterMission)
                    {
                        var eGuard2 = SpawnCampaignUnitSafe(FactionId.Neutral, escPool[(ci + 1) % escPool.Length], cPos + new Vec2(28f, 18f));
                        eGuard2.ManualGuardPos = cPos; gIds.Add(eGuard2.Id);
                    }
                    _campGuardIds[ci] = gIds;
                }
            }
            if (spec.StripEnemyStarterTowers)
            {
                for (int bi = Buildings.Count - 1; bi >= 0; bi--)
                {
                    var eb = Buildings[bi];
                    if (eb.Faction == FactionId.Enemy && (eb.Type == BuildingType.Watchtower || eb.Type == BuildingType.SpineCrawler || eb.Type == BuildingType.SporeCannon))
                    {
                        var ebs = GameCatalog.GetBuilding(eb.Type);
                        Map.ClearBuildingOccupancy(eb.Id, eb.TileOrigin.X, eb.TileOrigin.Y, ebs.WidthTiles, ebs.HeightTiles);
                        _buildingsById.Remove(eb.Id);
                        Buildings.RemoveAt(bi);
                    }
                }
                for (int ui = Units.Count - 1; ui >= 0; ui--)
                {
                    var eu = Units[ui];
                    if (eu.Faction == FactionId.Enemy && (eu.Type == UnitType.Archer || eu.Type == UnitType.AcidSpitter))
                    {
                        RemoveUnitFromSquad(eu);
                        _unitsById.Remove(eu.Id);
                        Units.RemoveAt(ui);
                    }
                }
            }
            _campaignEventStage = 0;
            _campaignPhase2Triggered = false;
            ActiveStageIndex = 0;
            MissionStages = spec.Stages ?? Array.Empty<MissionStageSpec>();
            StageHoldElapsed = 0f;
            RescuedGarrisonsCount = 0;
            EscortArrivedCount = 0;
            StageBossesSlainCount = 0;
            AllowEarlyStrongholdVictory = spec.AllowEarlyStrongholdVictory;
            if (MissionStages.Length > 0)
            {
                var st0 = MissionStages[0];
                ActiveMissionGoalKind = st0.GoalKind;
                MissionGoalTimer = st0.GoalTimerSeconds;
                MissionGoalTargetCount = st0.GoalTargetCount;
                MissionGoalTargetBuilding = st0.GoalTargetBuilding;
                if (!string.IsNullOrEmpty(st0.Objective)) ActiveMissionObjective = st0.Objective;
            }
            else
            {
                ActiveMissionGoalKind = spec.GoalKind;
                MissionGoalTimer = spec.GoalTimerSeconds;
                MissionGoalTargetCount = spec.GoalTargetCount;
                MissionGoalTargetBuilding = spec.GoalTargetBuilding;
            }
            MissionRelicsCollectedCount = 0;
            MissionTargetsDestroyedCount = 0;
            if (!string.IsNullOrEmpty(spec.StartTransmission))
                Events.Add(new SimEvent(SimEventKind.OrderIssued, GetKeep(FactionId.Player)?.Center ?? Vec2.Zero, FactionId.Player, 0f, spec.StartTransmission));
            Player.Timber = spec.StartTimber + (effDiff == SkirmishDifficulty.Squire ? 110 : (effDiff == SkirmishDifficulty.Lord ? 40 : 0));
            Player.Ore = spec.StartOre + (effDiff == SkirmishDifficulty.Squire ? 110 : (effDiff == SkirmishDifficulty.Lord ? 40 : 0));
            Player.KeepTier = Math.Max(Player.KeepTier, spec.StartKeepTier);
            float eBonusMult = effDiff switch
            {
                SkirmishDifficulty.Squire => 0.35f,
                SkirmishDifficulty.Lord => 0.65f,
                _ => 0.85f
            };
            int eBonusFlat = effDiff == SkirmishDifficulty.Forsaken ? 50 : 0;
            Enemy.Timber += (int)MathF.Round(spec.EnemyBonusTimber * eBonusMult) + eBonusFlat;
            Enemy.Ore += (int)MathF.Round(spec.EnemyBonusOre * eBonusMult) + eBonusFlat;

            var pKeep = GetKeep(FactionId.Player);
            if (spec.GentleStarterMission)
            {
                bool starterForgiving = effDiff != SkirmishDifficulty.Forsaken;
                if (starterForgiving) DisableEnemyAi = true;
                var starterEnemyKeep = GetKeep(FactionId.Enemy);
                if (starterEnemyKeep != null)
                {
                    if (starterForgiving)
                    {
                        float starterKeepMult = effDiff == SkirmishDifficulty.Squire ? 0.52f : 0.72f;
                        starterEnemyKeep.MaxHp = MathF.Round(starterEnemyKeep.MaxHp * starterKeepMult);
                        starterEnemyKeep.Hp = starterEnemyKeep.MaxHp;
                    }
                    else
                    {
                        float forsakenKeepMult = spec.Id == 9 ? 1.75f : (spec.Id == 1 ? 1.65f : 0.68f);
                        starterEnemyKeep.MaxHp = MathF.Round(starterEnemyKeep.MaxHp * forsakenKeepMult);
                        starterEnemyKeep.Hp = starterEnemyKeep.MaxHp;
                    }
                    var guardType = Enemy.Race == RaceId.XenoHive ? UnitType.Scytheling : UnitType.Footman;
                    SpawnCampaignUnitSafe(FactionId.Enemy, guardType, starterEnemyKeep.Center + new Vec2(-82f, 52f));
                    SpawnCampaignUnitSafe(FactionId.Enemy, guardType, starterEnemyKeep.Center + new Vec2(-56f, 88f));
                    if (spec.Id == 1 && pKeep != null)
                    {
                        // Mid-path vanguard raider near the Waystone/Shrine trail for earlier crisp skirmish action
                        Vec2 trailPt = Vec2.Lerp(pKeep.Center, starterEnemyKeep.Center, 0.50f) + new Vec2(32f, -24f);
                        var vr = SpawnCampaignUnitSafe(FactionId.Enemy, guardType, trailPt);
                        vr.MaxHp = MathF.Round(vr.MaxHp * 0.80f);
                        vr.Hp = vr.MaxHp;
                    }
                    if (starterForgiving && pKeep != null)
                    {
                        SpawnCampaignUnitSafe(FactionId.Enemy, guardType, Vec2.Lerp(pKeep.Center, starterEnemyKeep.Center, 0.58f));
                        // Early low-HP frontier scout pair on Story/Veteran for crisp first-60s skirmish action without threatening Squire survivability
                        Vec2 scoutPt = Vec2.Lerp(pKeep.Center, starterEnemyKeep.Center, 0.38f);
                        int scoutCnt = spec.Id == 9 ? 3 : 2;
                        for (int si = 0; si < scoutCnt; si++)
                        {
                            var sc = SpawnCampaignUnitSafe(FactionId.Enemy, guardType, scoutPt + new Vec2(si * 24f - 18f, si * 18f - 9f));
                            sc.MaxHp = MathF.Round(sc.MaxHp * 0.65f);
                            sc.Hp = sc.MaxHp;
                        }
                    }
                    if (!starterForgiving)
                    {
                        if (spec.Id == 1)
                        {
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, starterEnemyKeep.Center + new Vec2(-108f, 34f));
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, starterEnemyKeep.Center + new Vec2(-92f, 96f));
                        }
                        else
                        {
                            SpawnCampaignUnitSafe(FactionId.Enemy, guardType, starterEnemyKeep.Center + new Vec2(-108f, 34f));
                        }
                        if (spec.Id == 9)
                        {
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, starterEnemyKeep.Center + new Vec2(-118f, 76f));
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, starterEnemyKeep.Center + new Vec2(-94f, -34f));
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, starterEnemyKeep.Center + new Vec2(-68f, 114f));
                        }
                    }
                }
                if (pKeep != null)
                {
                    // Strip out-of-tier skirmish starter units locked in M1/X1 so beginners only see unlocked Tier-1 units
                    for (int ui = Units.Count - 1; ui >= 0; ui--)
                    {
                        var su = Units[ui];
                        if (su.Faction == FactionId.Player && !su.IsWorker && !su.IsHero && !IsUnitUnlockedInCampaign(FactionId.Player, su.Type))
                        {
                            RemoveUnitFromSquad(su);
                            _unitsById.Remove(su.Id);
                            Units.RemoveAt(ui);
                        }
                    }
                    var allyType = Player.Race == RaceId.XenoHive ? UnitType.Scytheling : UnitType.Footman;
                    SpawnCampaignUnitSafe(FactionId.Player, allyType, pKeep.Center + new Vec2(128f, 20f));
                    if (spec.Id == 1 && effDiff == SkirmishDifficulty.Forsaken)
                        SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Barracks, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y - 2), true);
                    if (spec.Id == 9)
                        SpawnCampaignUnitSafe(FactionId.Player, UnitType.BileBomber, pKeep.Center + new Vec2(154f, -12f));
                }
            }
            if (pKeep != null && spec.StartKeepTier >= 2)
            {
                pKeep.MaxHp += 260f * (spec.StartKeepTier - 1);
                pKeep.Hp = pKeep.MaxHp;
            }
            // Scale Enemy Keep tier & fortress HP on late-arc Veteran/Forsaken missions (M7/M8/X6/X7/X8) so climactic sieges play out cleanly!
            var eKeepScale = GetKeep(FactionId.Enemy);
            if (eKeepScale != null && effDiff != SkirmishDifficulty.Squire && spec.Id is 4 or 7 or 8 or 10 or 14 or 15 or 16)
            {
                if (spec.Id == 4)
                {
                    if (effDiff == SkirmishDifficulty.Forsaken)
                    {
                        eKeepScale.MaxHp = MathF.Round(eKeepScale.MaxHp * 2.15f);
                        eKeepScale.Hp = eKeepScale.MaxHp;
                        SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.SpineCrawler, new Int2(eKeepScale.TileOrigin.X - 3, eKeepScale.TileOrigin.Y + 3), true);
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Ravager, eKeepScale.Center + new Vec2(-95f, 40f));
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.AcidSpitter, eKeepScale.Center + new Vec2(-78f, -44f));
                    }
                }
                else if (spec.Id == 10)
                {
                    if (effDiff == SkirmishDifficulty.Forsaken)
                    {
                        eKeepScale.MaxHp = MathF.Round(eKeepScale.MaxHp * 1.55f);
                        eKeepScale.Hp = eKeepScale.MaxHp;
                        if (pKeep != null)
                        {
                            SpawnCampaignUnitSafe(FactionId.Player, UnitType.BileBomber, pKeep.Center + new Vec2(142f, -18f));
                            SpawnCampaignUnitSafe(FactionId.Player, UnitType.BileBomber, pKeep.Center + new Vec2(158f, 12f));
                            SpawnCampaignUnitSafe(FactionId.Player, UnitType.Scytheling, pKeep.Center + new Vec2(130f, 34f));
                            SpawnCampaignUnitSafe(FactionId.Player, UnitType.Scytheling, pKeep.Center + new Vec2(130f, -42f));
                        }
                    }
                }
                else
                {
                    int targetEnemyTier = Math.Min(spec.StartKeepTier, spec.EnemyMaxKeepTierAllowed);
                    if (targetEnemyTier >= 2)
                    {
                        Enemy.KeepTier = Math.Max(Enemy.KeepTier, targetEnemyTier);
                        eKeepScale.MaxHp += 260f * (Enemy.KeepTier - 1);
                    }
                    if (effDiff == SkirmishDifficulty.Forsaken && spec.Id is 8 or 14 or 16)
                    {
                        float mult = spec.Id == 14 ? 4.10f : (spec.Id == 16 ? 3.15f : 3.05f);
                        eKeepScale.MaxHp = MathF.Round(eKeepScale.MaxHp * mult);
                    }
                    eKeepScale.Hp = eKeepScale.MaxHp;
                }
            }

            if (pKeep != null)
            {
                // Early frontier skirmish cache so the first 60-90s have rewarding skirmish pickups & Hero XP across ALL 16 missions
                Vec2 frontCachePos = SnapWalkableWorldPos(pKeep.Center + new Vec2(280f, -130f), 8);
                RelicKind frontTome = (spec.Id % 3) switch
                {
                    1 => RelicKind.TomeOfStrength,
                    2 => RelicKind.TomeOfFortitude,
                    _ => RelicKind.ScrollOfProtection
                };
                RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = frontTome, Position = frontCachePos });
                SpawnCampaignUnitSafe(FactionId.Neutral, UnitType.DireWolf, frontCachePos + new Vec2(28f, 14f));
                SpawnCampaignUnitSafe(FactionId.Neutral, UnitType.DireWolf, frontCachePos + new Vec2(-26f, -18f));
                // Light mid-lane neutral scout pair on early/relic arcs for brisk opening skirmishes
                if (spec.Id is 1 or 5 or 9)
                {
                    Vec2 scoutPt = SnapWalkableWorldPos(Vec2.Lerp(pKeep.Center, new Vec2(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f), 0.72f), 8);
                    for (int si = 0; si < 2; si++)
                    {
                        var sc = SpawnCampaignUnitSafe(FactionId.Neutral, UnitType.DireWolf, scoutPt + new Vec2(si * 24f - 12f, si * 18f - 9f));
                        sc.MaxHp = 55f; sc.Hp = 55f;
                    }
                }
            }
            if (pKeep != null && spec.Id == 2)
            {
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Barracks, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y - 2), true);
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Archer, pKeep.Center + new Vec2(130f, -20f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(145f, 22f));
            }
            if (pKeep != null && spec.Id == 4 && effDiff != SkirmishDifficulty.Squire)
            {
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(150f, 32f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Acolyte, pKeep.Center + new Vec2(126f, 44f));
            }
            if (pKeep != null && spec.Id == 6)
            {
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Hovel, new Int2(pKeep.TileOrigin.X - 3, pKeep.TileOrigin.Y - 2), true);
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.SiegeWorkshop, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y + 2), true);
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Ballista, pKeep.Center + new Vec2(168f, 26f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(150f, -28f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Archer, pKeep.Center + new Vec2(128f, -52f));
                if (effDiff == SkirmishDifficulty.Squire)
                {
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(174f, -12f));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.Archer, pKeep.Center + new Vec2(142f, -72f));
                }
                else if (effDiff == SkirmishDifficulty.Lord)
                {
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.RoyalGuard, pKeep.Center + new Vec2(174f, -12f));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.Sapper, pKeep.Center + new Vec2(146f, 42f));
                }
                else
                {
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.RoyalGuard, pKeep.Center + new Vec2(174f, -12f));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.Sapper, pKeep.Center + new Vec2(146f, 42f));
                }
            }
            if (pKeep != null && spec.BonusForgeAndCavalry)
            {
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Barracks, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y - 2), true);
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Blacksmith, new Int2(pKeep.TileOrigin.X - 3, pKeep.TileOrigin.Y + 1), true);
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.KnightRider, pKeep.Center + new Vec2(165f, -35f));
                if (IsBuildingUnlockedInCampaign(FactionId.Player, BuildingType.SiegeWorkshop))
                {
                    SpawnCampaignUnitSafe(FactionId.Player, spec.Id == 6 ? UnitType.Catapult : UnitType.Ballista, pKeep.Center + new Vec2(130f, 35f));
                    if (spec.Id == 6 && effDiff == SkirmishDifficulty.Squire)
                    {
                        SpawnCampaignUnitSafe(FactionId.Player, UnitType.Catapult, pKeep.Center + new Vec2(158f, 48f));
                        SpawnCampaignUnitSafe(FactionId.Player, UnitType.Sapper, pKeep.Center + new Vec2(142f, -12f));
                        SpawnCampaignUnitSafe(FactionId.Player, UnitType.RoyalGuard, pKeep.Center + new Vec2(178f, -10f));
                    }
                    else if (spec.Id == 6 && effDiff == SkirmishDifficulty.Forsaken)
                    {
                        SpawnCampaignUnitSafe(FactionId.Player, UnitType.Catapult, pKeep.Center + new Vec2(158f, 48f));
                        SpawnCampaignUnitSafe(FactionId.Player, UnitType.RoyalGuard, pKeep.Center + new Vec2(178f, -10f));
                    }
                }
            }
            if (pKeep != null && spec.BonusXenoOutpost)
            {
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.SpawningPool, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y - 2), true);
                if ((ActiveAllowedBuildingsMask & (1UL << (int)BuildingType.SporeNest)) != 0)
                    SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.SporeNest, new Int2(pKeep.TileOrigin.X - 3, pKeep.TileOrigin.Y + 2), true);
                SpawnCampaignUnitSafe(FactionId.Player, ActiveMaxKeepTier >= 2 ? UnitType.Ravager : UnitType.Scytheling, pKeep.Center + new Vec2(165f, -35f));
                if ((ActiveAllowedBuildingsMask & (1UL << (int)BuildingType.SporeNest)) != 0)
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.AcidSpitter, pKeep.Center + new Vec2(140f, 32f));
                if (spec.Id is 15 or 16 && Enemy.Race == RaceId.IronCrown)
                {
                    var eKeepCrown = GetKeep(FactionId.Enemy);
                    if (eKeepCrown != null)
                    {
                        SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.Barracks, new Int2(eKeepCrown.TileOrigin.X - 4, eKeepCrown.TileOrigin.Y + 2), true);
                        SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.Watchtower, new Int2(eKeepCrown.TileOrigin.X - 3, eKeepCrown.TileOrigin.Y - 3), true);
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.RoyalGuard, eKeepCrown.Center + new Vec2(-95f, 35f));
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.RoyalGuard, eKeepCrown.Center + new Vec2(-115f, 55f));
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Archer, eKeepCrown.Center + new Vec2(-75f, 65f));
                        if (spec.Id == 16)
                        {
                            SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.Stables, new Int2(eKeepCrown.TileOrigin.X - 6, eKeepCrown.TileOrigin.Y + 2), true);
                            SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.DragonRoost, new Int2(eKeepCrown.TileOrigin.X - 1, eKeepCrown.TileOrigin.Y - 5), true);
                            SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.ArcaneSanctum, new Int2(eKeepCrown.TileOrigin.X + 3, eKeepCrown.TileOrigin.Y + 2), true);
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.KnightRider, eKeepCrown.Center + new Vec2(-130f, 18f));
                            if (effDiff != SkirmishDifficulty.Squire)
                            {
                                SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.Watchtower, new Int2(eKeepCrown.TileOrigin.X - 5, eKeepCrown.TileOrigin.Y - 2), true);
                                SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Dragon, eKeepCrown.Center + new Vec2(-110f, -65f));
                                SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Catapult, eKeepCrown.Center + new Vec2(-95f, 92f));
                                var aldricBoss = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Champion, eKeepCrown.Center + new Vec2(-108f, 22f));
                                PromoteScriptedBoss(aldricBoss, CampaignHeroId.Aldric, "Cmdr. Aldric", 6, effDiff == SkirmishDifficulty.Forsaken ? 2.35f : 1.95f, 1.48f, 3f);
                                if (effDiff == SkirmishDifficulty.Forsaken)
                                {
                                    var tX8a = SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.Watchtower, new Int2(eKeepCrown.TileOrigin.X + 4, eKeepCrown.TileOrigin.Y - 3), true);
                                    if (tX8a != null) { tX8a.TowerMode = TowerUpgradeMode.HeavyCannon; tX8a.MaxHp = MathF.Round(tX8a.MaxHp * 1.45f); tX8a.Hp = tX8a.MaxHp; }
                                    for (int ti = 0; ti < Buildings.Count; ti++)
                                    {
                                        var tw8 = Buildings[ti];
                                        if (tw8.IsAlive && tw8.Faction == FactionId.Enemy && tw8.Type == BuildingType.Watchtower && tw8.TowerMode == TowerUpgradeMode.None)
                                        { tw8.TowerMode = TowerUpgradeMode.ArcaneFrost; tw8.MaxHp = MathF.Round(tw8.MaxHp * 1.45f); tw8.Hp = tw8.MaxHp; break; }
                                    }
                                    SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.PaladinRider, eKeepCrown.Center + new Vec2(-132f, -22f));
                                    SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.RoyalGuard, eKeepCrown.Center + new Vec2(-84f, 62f));
                                    SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Templar, eKeepCrown.Center + new Vec2(-108f, -54f));
                                    SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.GryphonRider, eKeepCrown.Center + new Vec2(-74f, -86f));
                                }
                            }
                        }
                    }
                    if (spec.Id == 15)
                    {
                        void SpawnRelayGuard(UnitType gt, Vec2 gpos, Vec2 anchor)
                        {
                            var gu = SpawnCampaignUnitSafe(FactionId.Enemy, gt, gpos);
                            gu.HoldManualPosition = true;
                            gu.ManualGuardPos = anchor;
                        }
                        for (int bi = 0; bi < ControlBeacons.Count; bi++)
                        {
                            Vec2 bp = ControlBeacons[bi].Position;
                            SpawnRelayGuard(UnitType.Footman, bp + new Vec2(32f, 22f), bp);
                            SpawnRelayGuard(UnitType.Archer, bp + new Vec2(-34f, -24f), bp);
                            if (bi == 0 && effDiff != SkirmishDifficulty.Squire)
                                SpawnRelayGuard(UnitType.KnightRider, bp + new Vec2(22f, -38f), bp);
                            if (effDiff == SkirmishDifficulty.Forsaken)
                            {
                                SpawnRelayGuard(UnitType.RoyalGuard, bp + new Vec2(-26f, 34f), bp);
                                SpawnRelayGuard(UnitType.Crossbowman, bp + new Vec2(40f, -16f), bp);
                                if (bi > 0)
                                {
                                    SpawnRelayGuard(UnitType.KnightRider, bp + new Vec2(22f, -38f), bp);
                                    SpawnRelayGuard(UnitType.Templar, bp + new Vec2(-42f, 12f), bp);
                                    SpawnRelayGuard(UnitType.PaladinRider, bp + new Vec2(16f, 44f), bp);
                                }
                            }
                        }
                    }
                }
                if (spec.Id == 14 && Player.Race == RaceId.XenoHive)
                {
                    // Fair X6 starter anti-air + new v3.0.0 Chitin Foundry showcase
                    SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.BioSpire, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y + 2), true);
                    SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.ChitinFoundry, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y - 2), true);
                    SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.SporeCannon, new Int2(pKeep.TileOrigin.X - 3, pKeep.TileOrigin.Y - 2), true);
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.Mutalisk, pKeep.Center + new Vec2(145f, -65f));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.WraithScreecher, pKeep.Center + new Vec2(178f, -85f));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.CarapaceCharger, pKeep.Center + new Vec2(138f, 18f));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.ArtilleryBeetle, pKeep.Center + new Vec2(115f, 48f));
                    if (effDiff == SkirmishDifficulty.Forsaken)
                    {
                        var eKeepX6 = GetKeep(FactionId.Enemy);
                        if (eKeepX6 != null)
                        {
                            var tX6a = SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.Watchtower, new Int2(eKeepX6.TileOrigin.X - 4, eKeepX6.TileOrigin.Y - 2), true);
                            if (tX6a != null) { tX6a.TowerMode = TowerUpgradeMode.HeavyCannon; tX6a.MaxHp = MathF.Round(tX6a.MaxHp * 1.65f); tX6a.Hp = tX6a.MaxHp; }
                            var tX6b = SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.Watchtower, new Int2(eKeepX6.TileOrigin.X + 4, eKeepX6.TileOrigin.Y + 2), true);
                            if (tX6b != null) { tX6b.TowerMode = TowerUpgradeMode.ArcaneFrost; tX6b.MaxHp = MathF.Round(tX6b.MaxHp * 1.65f); tX6b.Hp = tX6b.MaxHp; }
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.RoyalGuard, eKeepX6.Center + new Vec2(-115f, 32f));
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.PaladinRider, eKeepX6.Center + new Vec2(-128f, -14f));
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.KnightRider, eKeepX6.Center + new Vec2(-95f, -55f));
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Catapult, eKeepX6.Center + new Vec2(-132f, 84f));
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.GryphonRider, eKeepX6.Center + new Vec2(-78f, -88f));
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Archer, eKeepX6.Center + new Vec2(-64f, 68f));
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.RoyalGuard, eKeepX6.Center + new Vec2(-100f, 76f));
                            SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Templar, eKeepX6.Center + new Vec2(-84f, -38f));
                        }
                    }
                }
                else if (spec.Id == 16 && Player.Race == RaceId.XenoHive)
                {
                    SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.BioSpire, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y + 2), true);
                    SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.ChitinFoundry, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y - 2), true);
                    SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.SynapseSpire, new Int2(pKeep.TileOrigin.X - 3, pKeep.TileOrigin.Y + 2), true);
                    SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.AbyssalDen, new Int2(pKeep.TileOrigin.X - 3, pKeep.TileOrigin.Y - 3), true);
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.Mutalisk, pKeep.Center + new Vec2(145f, -65f));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.WraithScreecher, pKeep.Center + new Vec2(178f, -85f));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.BroodQueen, pKeep.Center + new Vec2(165f, 18f));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.CarapaceCharger, pKeep.Center + new Vec2(138f, 38f));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.ArtilleryBeetle, pKeep.Center + new Vec2(115f, 62f));
                    if (effDiff == SkirmishDifficulty.Squire)
                    {
                        SpawnCampaignUnitSafe(FactionId.Player, UnitType.Ravager, pKeep.Center + new Vec2(168f, 44f));
                        SpawnCampaignUnitSafe(FactionId.Player, UnitType.PlasmaMantis, pKeep.Center + new Vec2(205f, -92f));
                    }
                }
            }
            if (pKeep != null && spec.BonusRelicSquad)
            {
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Barracks, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y - 2), true);
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.AltarOfLords, new Int2(pKeep.TileOrigin.X - 3, pKeep.TileOrigin.Y - 3), true);
                var ch = SpawnCampaignUnitSafe(FactionId.Player, UnitType.Champion, pKeep.Center + new Vec2(160f, -20f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(145f, 18f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(165f, 24f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Archer, pKeep.Center + new Vec2(125f, 12f));
                RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = RelicKind.CrownOfValor, Position = SnapWalkableWorldPos(ch.Position + new Vec2(45f, -15f), 6) });
            }
            if (pKeep != null && spec.BonusAirArmada && Player.Race == RaceId.IronCrown)
            {
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Barracks, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y - 2), true);
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Stables, new Int2(pKeep.TileOrigin.X - 3, pKeep.TileOrigin.Y + 2), true);
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.AltarOfLords, new Int2(pKeep.TileOrigin.X - 3, pKeep.TileOrigin.Y - 3), true);
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.DragonRoost, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y + 2), true);
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.GryphonRider, pKeep.Center + new Vec2(140f, -55f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.GryphonRider, pKeep.Center + new Vec2(170f, -80f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Dragon, pKeep.Center + new Vec2(190f, -35f));
            }
            if (pKeep != null && spec.BonusFullTechEndgame && Player.Race == RaceId.IronCrown)
            {
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Barracks, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y - 2), true);
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Blacksmith, new Int2(pKeep.TileOrigin.X - 3, pKeep.TileOrigin.Y + 1), true);
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.AltarOfLords, new Int2(pKeep.TileOrigin.X - 3, pKeep.TileOrigin.Y - 3), true);
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.SiegeWorkshop, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y + 2), true);
                SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.DragonRoost, new Int2(pKeep.TileOrigin.X - 6, pKeep.TileOrigin.Y - 2), true);
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Catapult, pKeep.Center + new Vec2(160f, 20f));
                if (effDiff != SkirmishDifficulty.Forsaken)
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.Catapult, pKeep.Center + new Vec2(188f, 44f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.GryphonRider, pKeep.Center + new Vec2(150f, -65f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.Dragon, pKeep.Center + new Vec2(190f, -45f));
                if (effDiff == SkirmishDifficulty.Squire)
                {
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.RoyalGuard, pKeep.Center + new Vec2(138f, 38f));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.Dragon, pKeep.Center + new Vec2(212f, -88f));
                }
                var eKeep = GetKeep(FactionId.Enemy);
                if (eKeep != null && Enemy.Race == RaceId.XenoHive)
                {
                    SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.SporeNest, new Int2(eKeep.TileOrigin.X + 4, eKeep.TileOrigin.Y + 1), true);
                    SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.BioSpire, new Int2(eKeep.TileOrigin.X + 1, eKeep.TileOrigin.Y - 3), true);
                    SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Mutalisk, eKeep.Center + new Vec2(-80f, 90f));
                    if (effDiff != SkirmishDifficulty.Squire)
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Cerebrate, eKeep.Center + new Vec2(-50f, 120f));
                    if (effDiff == SkirmishDifficulty.Forsaken)
                    {
                        var scM8a = SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.SpineCrawler, new Int2(eKeep.TileOrigin.X - 4, eKeep.TileOrigin.Y + 3), true);
                        if (scM8a != null) { scM8a.TowerMode = TowerUpgradeMode.VenomAcid; scM8a.MaxHp = MathF.Round(scM8a.MaxHp * 1.35f); scM8a.Hp = scM8a.MaxHp; }
                        var spM8 = SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.SporeCannon, new Int2(eKeep.TileOrigin.X - 3, eKeep.TileOrigin.Y - 3), true);
                        if (spM8 != null) { spM8.TowerMode = TowerUpgradeMode.BioPlasma; spM8.MaxHp = MathF.Round(spM8.MaxHp * 1.35f); spM8.Hp = spM8.MaxHp; }
                        var scM8b = SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.SpineCrawler, new Int2(eKeep.TileOrigin.X + 4, eKeep.TileOrigin.Y - 2), true);
                        if (scM8b != null) { scM8b.TowerMode = TowerUpgradeMode.VenomAcid; scM8b.MaxHp = MathF.Round(scM8b.MaxHp * 1.35f); scM8b.Hp = scM8b.MaxHp; }
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Ravager, eKeep.Center + new Vec2(-115f, 48f));
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Broodlord, eKeep.Center + new Vec2(-132f, -10f));
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.BroodQueen, eKeep.Center + new Vec2(-90f, -40f));
                    }
                }
            }

            // Bespoke Multi-Objective Mission Targets
            if (spec.GoalKind == MissionGoalKind.SurviveTimer)
            {
                _enemyWaveTimer = 14f;
            }
            else if (spec.GoalKind == MissionGoalKind.CollectRelics && pKeep != null)
            {
                RelicKind[] rk = { RelicKind.CrownOfValor, RelicKind.AegisShard, RelicKind.FrostbiteOrb };
                Vec2 mid = new(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f);
                Vec2[] spots = spec.Id == 12
                    ? new[] { pKeep.Center + new Vec2(460f, -240f), mid + new Vec2(40f, -40f), mid + new Vec2(460f, -340f) }
                    : new[] { pKeep.Center + new Vec2(480f, -240f), mid + new Vec2(-20f, 110f), mid + new Vec2(620f, -380f) };
                int need = Math.Max(1, spec.GoalTargetCount);
                void SpawnRelicGuard(FactionId gf, UnitType gt, Vec2 gpos)
                {
                    var gu = SpawnCampaignUnitSafe(gf, gt, gpos);
                    gu.HoldManualPosition = true;
                    gu.ManualGuardPos = gu.Position;
                    if (effDiff == SkirmishDifficulty.Forsaken && spec.Id == 5)
                    {
                        gu.MaxHp = MathF.Round(gu.MaxHp * 1.42f);
                        gu.Hp = gu.MaxHp;
                    }
                }
                for (int i = 0; i < need; i++)
                {
                    Vec2 sp = spots[i % spots.Length];
                    Int2 tile = Map.FindNearestWalkableTile(Map.WorldToTile(sp).X, Map.WorldToTile(sp).Y, 6);
                    Vec2 wPos = Map.TileToWorldCenter(tile.X, tile.Y);
                    // Clear any overlapping neutral creep camp near an Enemy-guarded Objective Relic so Neutral+Enemy never fight at t=0 (and no Tick-1 free camp clear!)
                    for (int ni = Units.Count - 1; ni >= 0; ni--)
                    {
                        var nu = Units[ni];
                        if (nu.Faction == FactionId.Neutral && Vec2.Distance(nu.Position, wPos) <= 340f)
                        {
                            _unitsById.Remove(nu.Id);
                            Units.RemoveAt(ni);
                        }
                    }
                    for (int ci = 0; ci < _campStates.Count; ci++)
                    {
                        if (Vec2.Distance(_campStates[ci].Center, wPos) <= 340f)
                        {
                            _campStates[ci] = (_campStates[ci].Center, true);
                            if (_campGuardIds.TryGetValue(ci, out var gl)) gl.Clear();
                        }
                    }
                    RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = rk[i % rk.Length], Position = wPos, IsObjectiveRelic = true });
                    // Pure thematic FactionId.Enemy Relic garrisons (never mix Neutral+Enemy at the same site or they slaughter each other at t=0!)
                    bool xenoGuard = Enemy.Race == RaceId.XenoHive;
                    if (i == 0)
                    {
                        if (xenoGuard)
                        {
                            SpawnRelicGuard(FactionId.Enemy, UnitType.Scytheling, wPos + new Vec2(36f, 18f));
                            SpawnRelicGuard(FactionId.Enemy, UnitType.Scytheling, wPos + new Vec2(-34f, -22f));
                            if (effDiff != SkirmishDifficulty.Squire)
                                SpawnRelicGuard(FactionId.Enemy, UnitType.AcidSpitter, wPos + new Vec2(24f, -36f));
                            if (effDiff == SkirmishDifficulty.Forsaken)
                                SpawnRelicGuard(FactionId.Enemy, UnitType.Ravager, wPos + new Vec2(-26f, 34f));
                        }
                        else
                        {
                            SpawnRelicGuard(FactionId.Enemy, UnitType.Footman, wPos + new Vec2(36f, 18f));
                            SpawnRelicGuard(FactionId.Enemy, UnitType.Footman, wPos + new Vec2(-34f, -22f));
                            if (effDiff != SkirmishDifficulty.Squire)
                                SpawnRelicGuard(FactionId.Enemy, UnitType.Archer, wPos + new Vec2(24f, -36f));
                            if (effDiff == SkirmishDifficulty.Forsaken)
                                SpawnRelicGuard(FactionId.Enemy, UnitType.Footman, wPos + new Vec2(-26f, 34f));
                        }
                    }
                    else if (i == 1)
                    {
                        if (xenoGuard)
                        {
                            SpawnRelicGuard(FactionId.Enemy, UnitType.Ravager, wPos + new Vec2(28f, -26f));
                            SpawnRelicGuard(FactionId.Enemy, UnitType.Scytheling, wPos + new Vec2(-40f, 22f));
                            if (effDiff != SkirmishDifficulty.Squire)
                                SpawnRelicGuard(FactionId.Enemy, UnitType.AcidSpitter, wPos + new Vec2(-22f, -38f));
                            if (effDiff == SkirmishDifficulty.Forsaken)
                            {
                                SpawnRelicGuard(FactionId.Enemy, UnitType.Ravager, wPos + new Vec2(40f, 26f));
                                SpawnRelicGuard(FactionId.Enemy, UnitType.AcidSpitter, wPos + new Vec2(-36f, -14f));
                                if (spec.Id == 5)
                                {
                                    var lk = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.SporeLurker, wPos + new Vec2(16f, 34f));
                                    lk.IsBurrowed = true;
                                    lk.HoldManualPosition = true;
                                    lk.ManualGuardPos = lk.Position;
                                }
                            }
                        }
                        else
                        {
                            SpawnRelicGuard(FactionId.Enemy, UnitType.KnightRider, wPos + new Vec2(28f, -26f));
                            SpawnRelicGuard(FactionId.Enemy, UnitType.Footman, wPos + new Vec2(-40f, 22f));
                            if (effDiff != SkirmishDifficulty.Squire)
                                SpawnRelicGuard(FactionId.Enemy, UnitType.Archer, wPos + new Vec2(-22f, -38f));
                            if (effDiff == SkirmishDifficulty.Forsaken)
                            {
                                SpawnRelicGuard(FactionId.Enemy, UnitType.GryphonRider, wPos + new Vec2(-18f, -42f));
                                SpawnRelicGuard(FactionId.Enemy, UnitType.Footman, wPos + new Vec2(40f, 28f));
                            }
                        }
                    }
                    else
                    {
                        if (xenoGuard)
                        {
                            SpawnRelicGuard(FactionId.Enemy, UnitType.Ravager, wPos + new Vec2(34f, 16f));
                            SpawnRelicGuard(FactionId.Enemy, UnitType.AcidSpitter, wPos + new Vec2(-36f, -28f));
                            if (effDiff != SkirmishDifficulty.Squire)
                                SpawnRelicGuard(FactionId.Enemy, UnitType.Mutalisk, wPos + new Vec2(46f, -24f));
                            if (effDiff == SkirmishDifficulty.Forsaken)
                            {
                                SpawnRelicGuard(FactionId.Enemy, UnitType.Ravager, wPos + new Vec2(-24f, 40f));
                                SpawnRelicGuard(FactionId.Enemy, UnitType.AcidSpitter, wPos + new Vec2(12f, 44f));
                                SpawnRelicGuard(FactionId.Enemy, UnitType.AcidSpitter, wPos + new Vec2(-48f, 12f));
                                if (spec.Id == 5)
                                {
                                    SpawnRelicGuard(FactionId.Enemy, UnitType.Mutalisk, wPos + new Vec2(-44f, -38f));
                                    SpawnRelicGuard(FactionId.Enemy, UnitType.Ravager, wPos + new Vec2(38f, -24f));
                                }
                            }
                        }
                        else
                        {
                            SpawnRelicGuard(FactionId.Enemy, UnitType.KnightRider, wPos + new Vec2(34f, 16f));
                            SpawnRelicGuard(FactionId.Enemy, UnitType.Archer, wPos + new Vec2(-36f, -28f));
                            if (effDiff != SkirmishDifficulty.Squire)
                                SpawnRelicGuard(FactionId.Enemy, UnitType.GryphonRider, wPos + new Vec2(-12f, -44f));
                            if (effDiff == SkirmishDifficulty.Forsaken)
                            {
                                SpawnRelicGuard(FactionId.Enemy, UnitType.KnightRider, wPos + new Vec2(46f, -22f));
                                SpawnRelicGuard(FactionId.Enemy, UnitType.Archer, wPos + new Vec2(-24f, 40f));
                            }
                        }
                    }
                }
            }
            else if (spec.GoalKind == MissionGoalKind.DestroyStructures)
            {
                var eKeep = GetKeep(FactionId.Enemy);
                if (eKeep != null)
                {
                    int[][] offsets =
                    {
                        new[] { -6, 2 }, new[] { -2, 6 }, new[] { 4, 2 }, new[] { -5, -4 },
                        new[] { 4, -4 }, new[] { 0, -6 }, new[] { -8, 0 }, new[] { 6, 0 },
                        new[] { -6, 6 }, new[] { 4, 6 }, new[] { -6, -6 }, new[] { 2, -6 }
                    };
                    int already = 0;
                    for (int bi = 0; bi < Buildings.Count; bi++)
                        if (Buildings[bi].IsAlive && Buildings[bi].Faction == FactionId.Enemy && Buildings[bi].Type == spec.GoalTargetBuilding) already++;
                    for (int i = 0; i < offsets.Length && already < spec.GoalTargetCount; i++)
                    {
                        Int2 t = new(eKeep.TileOrigin.X + offsets[i][0], eKeep.TileOrigin.Y + offsets[i][1]);
                        if (Map.CanPlaceBuilding(spec.GoalTargetBuilding, t.X, t.Y))
                        {
                            SpawnBuilding(FactionId.Enemy, spec.GoalTargetBuilding, t, true);
                            already++;
                        }
                    }
                    if (already == 0)
                    {
                        SpawnCampaignBuildingSafe(FactionId.Enemy, spec.GoalTargetBuilding, new Int2(eKeep.TileOrigin.X - 4, eKeep.TileOrigin.Y + 4), true);
                        already = 1;
                    }
                    MissionGoalTargetCount = Math.Max(1, already);
                    if (spec.Id == 13 && effDiff == SkirmishDifficulty.Forsaken)
                    {
                        int fortified = 0;
                        for (int bi = 0; bi < Buildings.Count; bi++)
                        {
                            var tb = Buildings[bi];
                            if (!tb.IsAlive || tb.Faction != FactionId.Enemy || tb.Type != BuildingType.Watchtower) continue;
                            tb.TowerMode = fortified < 3 ? TowerUpgradeMode.HeavyCannon : TowerUpgradeMode.ArcaneFrost;
                            tb.MaxHp = MathF.Round(tb.MaxHp * 1.85f);
                            tb.Hp = tb.MaxHp;
                            fortified++;
                        }
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.RoyalGuard, eKeep.Center + new Vec2(-95f, 35f));
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.RoyalGuard, eKeep.Center + new Vec2(-120f, -15f));
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Archer, eKeep.Center + new Vec2(-78f, 64f));
                    }
                    else if (spec.Id == 6 && effDiff == SkirmishDifficulty.Forsaken)
                    {
                        for (int bi = 0; bi < Buildings.Count; bi++)
                        {
                            var sn = Buildings[bi];
                            if (!sn.IsAlive || sn.Faction != FactionId.Enemy || sn.Type != BuildingType.SporeNest) continue;
                            sn.MaxHp = MathF.Round(sn.MaxHp * 1.15f);
                            sn.Hp = sn.MaxHp;
                        }
                        var sc6 = SpawnCampaignBuildingSafe(FactionId.Enemy, BuildingType.SpineCrawler, new Int2(eKeep.TileOrigin.X - 4, eKeep.TileOrigin.Y + 3), true);
                        if (sc6 != null) { sc6.TowerMode = TowerUpgradeMode.VenomAcid; sc6.MaxHp = MathF.Round(sc6.MaxHp * 1.15f); sc6.Hp = sc6.MaxHp; }
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.AcidSpitter, eKeep.Center + new Vec2(-84f, -34f));
                    }
                }
            }

            // Spawn Iconic Named Campaign Heroes with free campaign ascension & level scaling
            var eKeepForHero = GetKeep(FactionId.Enemy);
            for (int hi = 0; hi < spec.HeroSpawns.Length; hi++)
            {
                var hs = spec.HeroSpawns[hi];
                var anchor = hs.Faction == FactionId.Player ? pKeep : eKeepForHero;
                if (anchor == null) continue;
                var hu = SpawnCampaignUnitSafe(hs.Faction, hs.BaseType, anchor.Center + new Vec2(hs.OffsetX, hs.OffsetY));
                hu.IsHero = true;
                hu.CampaignHeroId = hs.HeroId;
                hu.Name = hs.Name;
                hu.HeroLineage = GameCatalog.LineageForUnit(hs.BaseType);
                int carryBonus = (hs.Faction == FactionId.Player && priorArcMasteryCount > 0) ? Math.Min(3, priorArcMasteryCount) : 0;
                hu.HeroLevel = Math.Clamp(hs.Level + carryBonus, 1, 10);
                hu.HeroXp = 0;
                hu.HeroXpNext = 100 + (hu.HeroLevel - 1) * 85;
                if (hs.Faction == FactionId.Enemy)
                {
                    _enemyHeroAscended = true;
                    hu.IsCustomScaledBoss = true;
                    float diffHp = effDiff switch { SkirmishDifficulty.Squire => 0.80f, SkirmishDifficulty.Lord => 1.00f, _ => 1.15f };
                    float diffDmg = effDiff switch { SkirmishDifficulty.Squire => 0.86f, SkirmishDifficulty.Lord => 1.00f, _ => 1.10f };
                    float lvScale = 1f + (hu.HeroLevel - 1) * 0.12f;
                    hu.MaxHp = MathF.Round(hu.MaxHp * 2.0f * lvScale * diffHp);
                    hu.AttackDamage = MathF.Round(hu.AttackDamage * 1.38f * lvScale * diffDmg);
                    hu.Armor += 1.5f;
                }
                else
                {
                    if (priorArcMasteryCount >= 2 && hu.Relics.Count < GameCatalog.MaxRelicsPerHero)
                    {
                        RelicKind heirloom = spec.PlayerRace == RaceId.XenoHive ? RelicKind.VoidSymbioteCore : RelicKind.CrownOfValor;
                        hu.Relics.Add(heirloom);
                    }
                    RecalculateHeroStats(hu, fullHeal: true);
                }
                hu.Hp = hu.MaxHp;
                if (hs.Faction == FactionId.Player && hu.SquadId < 0) TryAutoJoinSquad(hu);
            }

            // M7 TwinContinents sky duel & coastal guard patrol: Vesperwings + ground swarm contest the strait relays!
            if (spec.Id == 7 && Enemy.Race == RaceId.XenoHive && ControlBeacons.Count > 0)
            {
                int skyCnt = effDiff == SkirmishDifficulty.Forsaken ? 3 : 2;
                for (int si = 0; si < skyCnt; si++)
                {
                    var cb = ControlBeacons[si % ControlBeacons.Count];
                    var mv = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Mutalisk, cb.Position + new Vec2(-40f + si * 38f, -35f + si * 18f));
                    mv.ManualGuardPos = cb.Position;
                    mv.HoldManualPosition = true;
                }
                var midCb = ControlBeacons[ControlBeacons.Count / 2];
                int groundScy = effDiff == SkirmishDifficulty.Forsaken ? 3 : 2;
                for (int gi = 0; gi < groundScy; gi++)
                {
                    var gs = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Scytheling, midCb.Position + new Vec2(-28f + gi * 26f, 28f + (gi & 1) * 16f));
                    gs.ManualGuardPos = midCb.Position;
                    gs.HoldManualPosition = true;
                }
                var spGuard = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.AcidSpitter, midCb.Position + new Vec2(36f, -18f));
                spGuard.ManualGuardPos = midCb.Position;
                spGuard.HoldManualPosition = true;
            }
            // Forsaken-only tension escorts on fast mid/late missions (Squire stays casual, Veteran balanced!)
            if (effDiff == SkirmishDifficulty.Forsaken && eKeepForHero != null && spec.Id is 4 or 5 or 7 or 11 or 14)
            {
                Enemy.Timber += 140;
                Enemy.Ore += 180;
                if (Enemy.Race == RaceId.XenoHive)
                {
                    var rv = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Ravager, eKeepForHero.Center + new Vec2(-95f, 48f));
                    rv.MaxHp = MathF.Round(rv.MaxHp * 1.20f); rv.Hp = rv.MaxHp;
                    SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.AcidSpitter, eKeepForHero.Center + new Vec2(-120f, -20f));
                    if (spec.Id != 4)
                        SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Mutalisk, eKeepForHero.Center + new Vec2(-70f, 82f));
                }
                else
                {
                    var rg = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.RoyalGuard, eKeepForHero.Center + new Vec2(-95f, 48f));
                    rg.MaxHp = MathF.Round(rg.MaxHp * 1.25f); rg.Hp = rg.MaxHp;
                    SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Crossbowman, eKeepForHero.Center + new Vec2(-120f, -20f));
                    SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.GryphonRider, eKeepForHero.Center + new Vec2(-70f, 82f));
                }
            }
            // Initialize mission's optional Bonus Side Quest
            var sq = CampaignCatalog.GetSideQuest(spec.Id);
            SideQuestActive = false;
            SideQuestCompleted = false;
            SideQuestTitle = "";
            SideQuestRewardText = "";
            _sideQuestBossUnitId = -1;
            if (sq != null && pKeep != null)
            {
                SideQuestActive = true;
                SideQuestTitle = sq.Title;
                SideQuestRewardText = sq.RewardSummary;
                if (sq.Kind == SideQuestKind.SlayBoss)
                {
                    UnitEntity? boss = null;
                    for (int bi = 0; bi < Units.Count; bi++)
                        if (Units[bi].IsAlive && Units[bi].Faction == FactionId.Neutral && Units[bi].Type == sq.TargetBossType)
                        { boss = Units[bi]; break; }
                    if (boss == null)
                    {
                        Vec2 bPos = new(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f);
                        bool pickedCamp = false;
                        for (int ci = 0; ci < Map.NeutralCampTiles.Count; ci++)
                        {
                            Vec2 cand = Map.TileToWorldCenter(Map.NeutralCampTiles[ci].X, Map.NeutralCampTiles[ci].Y);
                            bool occupied = false;
                            for (int ui = 0; ui < Units.Count; ui++)
                            {
                                var eu = Units[ui];
                                if (eu.IsAlive && eu.Faction == FactionId.Neutral && Vec2.Distance(eu.Position, cand) < 96f)
                                { occupied = true; break; }
                            }
                            if (!occupied) { bPos = cand; pickedCamp = true; break; }
                        }
                        if (!pickedCamp)
                            bPos = Map.NeutralCampTiles.Count > 0
                                ? SnapWalkableWorldPos(Map.TileToWorldCenter(Map.NeutralCampTiles[0].X, Map.NeutralCampTiles[0].Y) + new Vec2(120f, -90f), 8)
                                : SnapWalkableWorldPos(new Vec2(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f), 8);
                        boss = SpawnUnit(FactionId.Neutral, sq.TargetBossType, bPos);
                    }
                    _sideQuestBossUnitId = boss.Id;
                    SideQuestTargetPos = boss.Position;
                }
                else if (sq.Kind == SideQuestKind.VisitShrine)
                {
                    MapShrineEntity? sh = null;
                    if (spec.Id is 1 or 9 or 10)
                    {
                        float bestD = float.MaxValue;
                        for (int si = 0; si < Shrines.Count; si++)
                        {
                            if (Shrines[si].Kind == ShrineKind.MerchantCamp) continue;
                            float d = Vec2.Distance(Shrines[si].Position, pKeep.Center);
                            if (d < bestD) { bestD = d; sh = Shrines[si]; }
                        }
                    }
                    else
                    {
                        for (int si = 0; si < Shrines.Count; si++)
                            if (Shrines[si].Kind == ShrineKind.ShrineOfFury) { sh = Shrines[si]; break; }
                    }
                    sh ??= Shrines.Count > 0 ? Shrines[0] : null;
                    SideQuestTargetPos = sh?.Position ?? new Vec2(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f);
                }
                else
                {
                    Vec2 mapCenter = new(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f);
                    LandmarkKind? prefLm = spec.Id switch
                    {
                        12 => LandmarkKind.CrashedPod,
                        6 => LandmarkKind.RuinedCastle,
                        2 => LandmarkKind.Watermill,
                        _ => null
                    };
                    Vec2 bestLm = mapCenter;
                    float bestLmD = float.MaxValue;
                    bool foundPref = false;
                    if (prefLm.HasValue)
                    {
                        for (int li = 0; li < Map.Landmarks.Count; li++)
                        {
                            if (Map.Landmarks[li].Kind != prefLm.Value) continue;
                            float d = Vec2.Distance(Map.Landmarks[li].Position, mapCenter);
                            if (d < bestLmD) { bestLmD = d; bestLm = Map.Landmarks[li].Position; foundPref = true; }
                        }
                    }
                    if (!foundPref)
                    {
                        for (int li = 0; li < Map.Landmarks.Count; li++)
                        {
                            float d = Vec2.Distance(Map.Landmarks[li].Position, mapCenter);
                            if (d < bestLmD) { bestLmD = d; bestLm = Map.Landmarks[li].Position; }
                        }
                    }
                    SideQuestTargetPos = bestLm;
                    // Guard RescueScouts landmarks with 2 light captors so rescuing them sparks an immediate skirmish!
                    UnitType capType = spec.EnemyRace == RaceId.XenoHive ? UnitType.Scytheling : UnitType.Footman;
                    for (int ci = 0; ci < 2; ci++)
                    {
                        var cap = SpawnCampaignUnitSafe(FactionId.Neutral, capType, bestLm + new Vec2(-28f + ci * 56f, 24f));
                        cap.ManualGuardPos = cap.Position;
                    }
                }
            }
            // Contested mid-map river crossing patrol guarding a Tome on M2 & X2
            if (spec.Code is "M2" or "X2")
            {
                Vec2 midFord = new(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f);
                RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = spec.Code == "M2" ? RelicKind.TomeOfStrength : RelicKind.ScrollOfProtection, Position = SnapWalkableWorldPos(midFord, 6) });
                UnitType pt = spec.EnemyRace == RaceId.XenoHive ? UnitType.Scytheling : UnitType.Footman;
                int pCnt = effDiff == SkirmishDifficulty.Squire ? 2 : 3;
                for (int pi = 0; pi < pCnt; pi++)
                {
                    var gu = SpawnCampaignUnitSafe(FactionId.Enemy, pi == 2 ? (spec.EnemyRace == RaceId.XenoHive ? UnitType.AcidSpitter : UnitType.Archer) : pt, midFord + new Vec2(-34f + pi * 34f, 28f));
                    gu.ManualGuardPos = gu.Position;
                    gu.HoldManualPosition = true;
                }
            }
            // Ensure mid/late campaign missions never launch already pop-capped (PopFree < 5) on second 1
            if (MissionStages.Length > 0 && !string.IsNullOrEmpty(MissionStages[0].OnStartSpawnAction))
                ExecuteStageSpawnAction(MissionStages[0].OnStartSpawnAction);
            RefreshPopulation();
            if (!spec.GentleStarterMission && pKeep != null)
            {
                BuildingType supType = Player.Race == RaceId.XenoHive ? BuildingType.BroodPit : BuildingType.Hovel;
                int addedSup = 0;
                while (Player.PopCap - Player.PopUsed < 5 && addedSup < 2)
                {
                    Int2 supOff = addedSup == 0 ? new Int2(-3, -3) : new Int2(-5, 2);
                    var sb = SpawnCampaignBuildingSafe(FactionId.Player, supType, new Int2(pKeep.TileOrigin.X + supOff.X, pKeep.TileOrigin.Y + supOff.Y), true);
                    if (sb == null) break;
                    addedSup++;
                    RefreshPopulation();
                }
            }
            RefreshPopulation();
        }

        public string GetNextSurvivalWaveTheme()
        {
            int nextWave = SurvivalWave + 1;
            int themeIdx = (nextWave - 1 + (nextWave - 1) / 5) % 5;
            string baseTheme = themeIdx switch
            {
                0 => "Swarm Rush",
                1 => "Siege Column",
                2 => "Sky Raid",
                3 => "Caster Coven",
                _ => "Dual-Lane Pincer"
            };
            return nextWave % 5 == 0 ? $"BOSS {baseTheme}" : baseTheme;
        }

        public bool CanCallSurvivalWaveEarly =>
            IsSurvivalMode && Status == MatchStatus.Playing && SurvivalWave >= 1 && SurvivalWaveTimer > 3.5f && PendingBlessingChoices.Count == 0;

        public bool CallNextSurvivalWaveEarly()
        {
            if (!CanCallSurvivalWaveEarly) return false;
            Player.Ore += 50;
            SurvivalWaveTimer = 0.05f;
            Events.Add(new SimEvent(SimEventKind.OrderIssued, GetKeep(FactionId.Player)?.Center ?? Vec2.Zero, FactionId.Player, 50f, "EARLY_WAVE_CALL|+50 Ore"));
            return true;
        }

        public string GetMissionProgressText()
        {
            if (IsSurvivalMode)
                return $"W{SurvivalWave}  •  NEXT: {GetNextSurvivalWaveTheme().ToUpperInvariant()} ({Math.Max(0, (int)MathF.Ceiling(SurvivalWaveTimer))}s)  •  {SurvivalScore} PTS";
            if (IsTutorialMode)
                return GetTutorialObjectiveText();
            if (ActiveMissionId <= 0) return "";
            if (ActiveMissionGoalKind == MissionGoalKind.DestroyStronghold)
            {
                var ek = GetKeep(FactionId.Enemy);
                if (ek != null && ek.IsAlive && ek.HpRatio < 0.99f)
                    return $"{ActiveMissionObjective} ({Math.Max(1, (int)MathF.Ceiling(ek.HpRatio * 100f))}%)";
                return ActiveMissionObjective;
            }
            return ActiveMissionGoalKind switch
            {
                MissionGoalKind.SurviveTimer => $"SURVIVE {Math.Max(0, (int)(MissionGoalTimer - ElapsedTime)) / 60:00}:{Math.Max(0, (int)(MissionGoalTimer - ElapsedTime)) % 60:00}  •  W{Math.Max(1, _enemyWaveIndex)}",
                MissionGoalKind.CollectRelics => $"RELICS {MissionRelicsCollectedCount}/{MissionGoalTargetCount} (Hero)",
                MissionGoalKind.DestroyStructures => $"{GameCatalog.GetBuilding(MissionGoalTargetBuilding).ShortName.ToUpperInvariant()} {MissionTargetsDestroyedCount}/{MissionGoalTargetCount}",
                MissionGoalKind.CaptureRelays => $"RELAYS {CountOwnedRelays(FactionId.Player)}/{MissionGoalTargetCount}",
                MissionGoalKind.BreakWards => $"WARD PYLONS {Math.Max(0, MissionGoalTargetCount - CountAliveWardPylons(1))}/{Math.Max(1, MissionGoalTargetCount)}",
                MissionGoalKind.RescueGarrisons => $"RESCUED {RescuedGarrisonsCount}/{Math.Max(1, MissionGoalTargetCount)}",
                MissionGoalKind.EscortConvoy => $"ESCORT {EscortArrivedCount}/{Math.Max(1, MissionGoalTargetCount)}",
                MissionGoalKind.HoldRelaysTimer => $"HOLD {Math.Max(0, (int)(MissionGoalTimer - StageHoldElapsed)) / 60:00}:{Math.Max(0, (int)(MissionGoalTimer - StageHoldElapsed)) % 60:00}  •  RELAYS {CountOwnedRelays(FactionId.Player)}/{Math.Max(1, MissionGoalTargetCount)}",
                MissionGoalKind.SlayBosses => $"BOSSES {StageBossesSlainCount}/{Math.Max(1, MissionGoalTargetCount)}",
                _ => ActiveMissionObjective
            };
        }

        public int CountOwnedRelays(FactionId faction)
        {
            int c = 0;
            for (int i = 0; i < ControlBeacons.Count; i++)
                if (ControlBeacons[i].Owner == faction) c++;
            return c;
        }

        public string GetTutorialObjectiveText() => TutorialStep switch
        {
            0 => "STEP 1/5: Move or Attack-Move a unit [Double-Tap ground / R-Click / M / V]",
            1 => "STEP 2/5: Train a Peasant or build a structure",
            2 => "STEP 3/5: Select a Peasant & tap Barracks (or click Barracks -> Shieldguard)",
            3 => "STEP 4/5: Select Watchtower & upgrade (Frost/Cannon in CMD or Long-Press)",
            4 => "STEP 5/5: Defeat the incoming scout raiders!",
            _ => "TUTORIAL COMPLETE!"
        };

        public static SimulationWorld CreateSurvivalWorld(RaceId playerRace = RaceId.IronCrown, CommanderDoctrine doctrine = CommanderDoctrine.Default, int seed = 5501)
        {
            RaceId enemyRace = playerRace == RaceId.IronCrown ? RaceId.XenoHive : RaceId.IronCrown;
            var world = new SimulationWorld(seed, MapPreset.CrownBasin, SkirmishDifficulty.Lord, playerRace, enemyRace, playerDoctrine: doctrine);
            world.StartSurvival(doctrine);
            return world;
        }

        public void StartSurvival(CommanderDoctrine doctrine = CommanderDoctrine.Default)
        {
            IsSurvivalMode = true;
            IsTutorialMode = false;
            DisableEnemyAi = true;
            Player.Doctrine = doctrine;
            Enemy.Doctrine = CommanderDoctrine.Default;
            // Remove AFK skirmish starter enemy garrison & structures so Survival is a pure Endless Wave defense!
            for (int ui = Units.Count - 1; ui >= 0; ui--)
            {
                if (Units[ui].Faction == FactionId.Enemy)
                {
                    RemoveUnitFromSquad(Units[ui]);
                    _unitsById.Remove(Units[ui].Id);
                    Units.RemoveAt(ui);
                }
            }
            for (int bi = Buildings.Count - 1; bi >= 0; bi--)
            {
                var eb = Buildings[bi];
                if (eb.Faction == FactionId.Enemy)
                {
                    Map.ClearBuildingOccupancy(eb.Id, eb.TileOrigin.X, eb.TileOrigin.Y, eb.WidthTiles, eb.HeightTiles);
                    _buildingsById.Remove(eb.Id);
                    Buildings.RemoveAt(bi);
                }
            }
            SurvivalWave = 0;
            SurvivalScore = 0;
            SurvivalWaveTimer = 16f;
            ActiveBlessings.Clear();
            PendingBlessingChoices.Clear();
            QueuedBlessingDrafts = 0;
            PlayerDamageMult = 1.0f;
            PlayerSpeedMult = 1.0f;
            PlayerHpMult = 1.0f;
            ActiveMissionTitle = "ENDLESS SURVIVAL";
            Player.Timber = Math.Max(Player.Timber, 520);
            Player.Ore = Math.Max(Player.Ore, 580);
            var pKeep = GetKeep(FactionId.Player);
            if (pKeep != null)
            {
                if (Player.Race == RaceId.IronCrown)
                {
                    if (GetBuildingOfType(FactionId.Player, BuildingType.Barracks, true) == null)
                        SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Barracks, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y - 2));
                    if (GetBuildingOfType(FactionId.Player, BuildingType.Watchtower, true) == null)
                        SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Watchtower, new Int2(pKeep.TileOrigin.X + 5, pKeep.TileOrigin.Y - 4));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.KnightRider, pKeep.Center + new Vec2(130f, -40f));
                }
                else
                {
                    if (GetBuildingOfType(FactionId.Player, BuildingType.SpawningPool, true) == null)
                        SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.SpawningPool, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y - 2));
                    if (GetBuildingOfType(FactionId.Player, BuildingType.SpineCrawler, true) == null)
                        SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.SpineCrawler, new Int2(pKeep.TileOrigin.X + 5, pKeep.TileOrigin.Y - 4));
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.Ravager, pKeep.Center + new Vec2(130f, -40f));
                }
                Events.Add(new SimEvent(SimEventKind.OrderIssued, pKeep.Center, FactionId.Player, 0f, "SURVIVAL_START"));
            }
            RefreshPopulation();
        }

        public void ApplyMutators(BattleMutator mutators, bool applyStartingEffects = true)
        {
            Mutators = mutators;
            if (!applyStartingEffects || mutators == BattleMutator.None) return;
            if ((mutators & BattleMutator.RichVeins) != 0)
            {
                Player.Ore += 180; Player.Timber += 180;
                Enemy.Ore += 180; Enemy.Timber += 180;
                for (int i = 0; i < Map.TileResource.Length; i++)
                    if (Map.TileResource[i] > 0) Map.TileResource[i] *= 2;
            }
            if ((mutators & BattleMutator.HeroicAwakening) != 0)
            {
                SpawnStarterMutatorHero(FactionId.Player);
                if (!IsSurvivalMode) SpawnStarterMutatorHero(FactionId.Enemy);
                RefreshPopulation();
            }
            if ((mutators & BattleMutator.FoglessWar) != 0) UpdateFogOfWar();
        }

        private void SpawnStarterMutatorHero(FactionId faction)
        {
            var fs = GetFaction(faction);
            if (GetActiveHeroes(faction).Count > 0) return;
            var kp = GetKeep(faction);
            if (kp == null) return;
            UnitType ut = fs.Race == RaceId.XenoHive ? UnitType.Ravager : UnitType.Templar;
            var h = SpawnCampaignUnitSafe(faction, ut, kp.Center + new Vec2(faction == FactionId.Player ? 88f : -88f, 44f));
            h.IsHero = true;
            h.HeroLevel = 2;
            h.HeroXpNext = 100 + 85;
            h.HeroLineage = GameCatalog.LineageForUnit(ut);
            h.Name = fs.Race == RaceId.XenoHive ? "Vanguard Brood" : "Dawn Warden";
            RecalculateHeroStats(h, fullHeal: true);
            if (faction == FactionId.Enemy) _enemyHeroAscended = true;
            if (faction == FactionId.Player && h.SquadId < 0) TryAutoJoinSquad(h);
        }

        internal void RestoreMutatorsAndBlessings(BattleMutator mut, float dmgMult, float spdMult, float hpMult = 1f)
        {
            Mutators = mut;
            PlayerDamageMult = dmgMult > 0.1f ? dmgMult : 1f;
            PlayerSpeedMult = spdMult > 0.1f ? spdMult : 1f;
            PlayerHpMult = hpMult > 0.1f ? hpMult : 1f;
        }

        public static (string Title, string ShortDesc) GetBlessingMeta(SurvivalBlessingKind kind) => kind switch
        {
            SurvivalBlessingKind.ForgeOfTitans => ("FORGE OF TITANS", "+18% Damage to all forces"),
            SurvivalBlessingKind.AegisBastion => ("AEGIS BASTION", "+20% Max HP & Full Heal"),
            SurvivalBlessingKind.GoldenTribute => ("GOLDEN TRIBUTE", "+220 Ore & +220 Timber"),
            SurvivalBlessingKind.SwiftMarch => ("SWIFT MARCH", "+15% Speed & -20% CDs"),
            SurvivalBlessingKind.ArcaneSurge => ("ARCANE SURGE", "+1 Hero Level & Full Heal"),
            SurvivalBlessingKind.VampiricFury => ("VAMPIRIC FURY", "Forces heal 15% of DMG dealt"),
            SurvivalBlessingKind.BastionArtillery => ("BASTION ARTILLERY", "Towers +30% DMG, +18% Rng & Heal"),
            SurvivalBlessingKind.VanguardChampion => ("VANGUARD CHAMPION", "Lv.3 Hero (or +1 Lv & Relic)"),
            _ => ("ELITE GUARD", "Spawn 2 Tier-2 Veterans")
        };

        public int QueuedBlessingDrafts { get; private set; }
        public void RestoreQueuedBlessingDrafts(int q) => QueuedBlessingDrafts = Math.Max(0, q);

        public bool ApplySurvivalBlessing(SurvivalBlessingKind kind)
        {
            if (PendingBlessingChoices.Count == 0 || !PendingBlessingChoices.Contains(kind)) return false;
            ActiveBlessings.Add(kind);
            PendingBlessingChoices.Clear();
            var pKeep = GetKeep(FactionId.Player);
            switch (kind)
            {
                case SurvivalBlessingKind.ForgeOfTitans:
                    // Rely solely on PlayerDamageMult (was double-dipping 1.18^2 = +39.2% per pick!)
                    PlayerDamageMult = MathF.Min(2.5f, PlayerDamageMult * 1.18f);
                    break;
                case SurvivalBlessingKind.AegisBastion:
                    {
                        float oldHpMult = PlayerHpMult;
                        PlayerHpMult = MathF.Min(2.0f, PlayerHpMult * 1.20f);
                        float hpDelta = oldHpMult > 0.01f ? (PlayerHpMult / oldHpMult) : 1.20f;
                        for (int i = 0; i < Units.Count; i++)
                        {
                            var u = Units[i];
                            if (!u.IsAlive || u.Faction != FactionId.Player) continue;
                            if (u.IsHero && !u.IsCustomScaledBoss) RecalculateHeroStats(u, fullHeal: true);
                            else { u.MaxHp = MathF.Round(u.MaxHp * hpDelta); u.Hp = u.MaxHp; }
                        }
                        for (int i = 0; i < Buildings.Count; i++)
                        {
                            var b = Buildings[i];
                            if (!b.IsAlive || b.Faction != FactionId.Player) continue;
                            b.MaxHp = MathF.Round(b.MaxHp * hpDelta);
                            b.Hp = b.IsConstructed ? b.MaxHp : MathF.Min(b.MaxHp, MathF.Round(b.Hp * hpDelta));
                        }
                    }
                    break;
                case SurvivalBlessingKind.GoldenTribute:
                    Player.Ore += 220; Player.Timber += 220;
                    break;
                case SurvivalBlessingKind.SwiftMarch:
                    PlayerSpeedMult = MathF.Min(1.6f, PlayerSpeedMult * 1.15f);
                    for (int i = 0; i < Units.Count; i++)
                    {
                        var u = Units[i];
                        if (!u.IsAlive || u.Faction != FactionId.Player) continue;
                        u.HeroSkillCooldown *= 0.80f;
                        u.HeroUltCooldown *= 0.80f;
                        u.SpecialSkill1Cooldown *= 0.80f;
                        u.SpecialSkill2Cooldown *= 0.80f;
                    }
                    break;
                case SurvivalBlessingKind.ArcaneSurge:
                    for (int i = 0; i < Units.Count; i++)
                    {
                        var u = Units[i];
                        if (!u.IsAlive || u.Faction != FactionId.Player) continue;
                        bool leveledHero = false;
                        if (u.IsHero && u.HeroLevel < 10)
                        {
                            u.HeroLevel++;
                            u.HeroXpNext = 100 + (u.HeroLevel - 1) * 85;
                            leveledHero = true;
                            Events.Add(new SimEvent(SimEventKind.HeroLevelUp, u.Position, u.Faction, u.HeroLevel, $"LV.{u.HeroLevel}!"));
                        }
                        if (u.IsHero && !u.IsCustomScaledBoss)
                        {
                            RecalculateHeroStats(u, fullHeal: true);
                        }
                        else
                        {
                            if (leveledHero) { u.MaxHp = MathF.Round(u.MaxHp * 1.14f); u.AttackDamage = MathF.Round(u.AttackDamage * 1.12f); }
                            u.Hp = u.MaxHp;
                        }
                    }
                    break;
                case SurvivalBlessingKind.EliteReinforcements:
                    if (pKeep != null)
                    {
                        UnitType vet = Player.Race == RaceId.XenoHive ? UnitType.Ravager : UnitType.Templar;
                        SpawnCampaignUnitSafe(FactionId.Player, vet, pKeep.Center + new Vec2(78f, 38f));
                        SpawnCampaignUnitSafe(FactionId.Player, vet, pKeep.Center + new Vec2(106f, 54f));
                        RefreshPopulation();
                    }
                    break;
                case SurvivalBlessingKind.VampiricFury:
                    // Passive 15% lifesteal active via ActiveBlessings.Contains(VampiricFury) + immediate 20% heal
                    for (int i = 0; i < Units.Count; i++)
                        if (Units[i].IsAlive && Units[i].Faction == FactionId.Player)
                            Units[i].Hp = MathF.Min(Units[i].MaxHp, Units[i].Hp + Units[i].MaxHp * 0.20f);
                    break;
                case SurvivalBlessingKind.BastionArtillery:
                    for (int i = 0; i < Buildings.Count; i++)
                    {
                        var fb = Buildings[i];
                        if (fb.IsAlive && fb.Faction == FactionId.Player && fb.IsConstructed) fb.Hp = fb.MaxHp;
                    }
                    break;
                case SurvivalBlessingKind.VanguardChampion:
                    {
                        var curHeroes = GetActiveHeroes(FactionId.Player);
                        bool allActiveMaxed = curHeroes.Count > 0;
                        for (int hi = 0; hi < curHeroes.Count; hi++)
                            if (curHeroes[hi].HeroLevel < 10 || curHeroes[hi].Relics.Count < GameCatalog.MaxRelicsPerHero) { allActiveMaxed = false; break; }
                        if (pKeep != null && (curHeroes.Count == 0 || (allActiveMaxed && Player.FallenHeroes.Count > 0)))
                        {
                            if (Player.FallenHeroes.Count > 0)
                            {
                                // Revive Fallen Hero for free so VanguardChampion never breaches MaxHeroesPerPlayer (3)!
                                var rec = Player.FallenHeroes[0];
                                Player.FallenHeroes.RemoveAt(0);
                                var rev = SpawnCampaignUnitSafe(FactionId.Player, rec.BaseType, pKeep.Center + new Vec2(95f, -35f));
                                rev.IsHero = true;
                                rev.Name = rec.Name;
                                rev.HeroLineage = rec.Lineage;
                                rev.HeroLevel = Math.Min(10, Math.Max(3, rec.Level + 1));
                                rev.HeroXp = rec.Xp;
                                rev.HeroXpNext = 100 + (rev.HeroLevel - 1) * 85;
                                rev.TalentTier1 = rec.TalentTier1;
                                rev.TalentTier2 = rec.TalentTier2;
                                rev.VeterancyRank = rec.VeterancyRank;
                                rev.KillCount = rec.KillCount;
                                RestoreRevivedHeroOfficerRank(rev, rec, FactionId.Player, pKeep.Center);
                                rev.CampaignHeroId = rec.CampaignHeroId;
                                rev.HasVenomOrb = rec.HasVenomOrb;
                                rev.HasFrostArrows = rec.HasFrostArrows;
                                rev.BonusTomeDamage = rec.BonusTomeDamage;
                                rev.BonusTomeHp = rec.BonusTomeHp;
                                rev.BonusTomeArmor = rec.BonusTomeArmor;
                                rev.BonusTomeWisdomCount = rec.BonusTomeWisdomCount;
                                foreach (var r in rec.Relics) rev.Relics.Add(r);
                                foreach (var c in rec.Consumables) rev.Consumables.Add(c);
                                RecalculateHeroStats(rev, fullHeal: true);
                                if (rev.SquadId < 0 && !rev.IsLieutenant) TryAutoJoinSquad(rev);
                                RefreshPopulation();
                                Events.Add(new SimEvent(SimEventKind.HeroLevelUp, rev.Position, FactionId.Player, rev.HeroLevel, $"{rev.DisplayName} REVIVED Lv.{rev.HeroLevel}!"));
                            }
                            else if (CountTotalHeroes(FactionId.Player) < GameCatalog.MaxHeroesPerPlayer)
                            {
                                UnitType hType = Player.Race == RaceId.XenoHive ? UnitType.Ravager : UnitType.Champion;
                                var nh = SpawnCampaignUnitSafe(FactionId.Player, hType, pKeep.Center + new Vec2(95f, -35f));
                                nh.IsHero = true;
                                nh.HeroLineage = Player.Race == RaceId.XenoHive ? HeroLineage.ApexBehemoth : HeroLineage.Warlord;
                                nh.Name = Player.Race == RaceId.XenoHive ? "Vex'ara" : "Vanguard Aldric";
                                nh.HeroLevel = 3;
                                nh.HeroXpNext = 100 + 2 * 85;
                                RecalculateHeroStats(nh, fullHeal: true);
                                if (nh.SquadId < 0) TryAutoJoinSquad(nh);
                                RefreshPopulation();
                                Events.Add(new SimEvent(SimEventKind.HeroLevelUp, nh.Position, FactionId.Player, 3f, $"{nh.DisplayName} Lv.3"));
                            }
                        }
                        else if (curHeroes.Count > 0)
                        {
                            // Prioritize the lowest-level Hero (or one with open Relic slots) rather than always curHeroes[0]!
                            var h = curHeroes[0];
                            for (int hi = 1; hi < curHeroes.Count; hi++)
                            {
                                var cand = curHeroes[hi];
                                bool candNeedsLv = cand.HeroLevel < 10;
                                bool curNeedsLv = h.HeroLevel < 10;
                                if ((candNeedsLv && !curNeedsLv)
                                    || (candNeedsLv == curNeedsLv && cand.HeroLevel < h.HeroLevel)
                                    || (cand.HeroLevel == h.HeroLevel && cand.Relics.Count < h.Relics.Count))
                                {
                                    h = cand;
                                }
                            }
                            if (h.HeroLevel < 10)
                            {
                                h.HeroLevel++;
                                h.HeroXpNext = 100 + (h.HeroLevel - 1) * 85;
                                if (!h.IsCustomScaledBoss) RecalculateHeroStats(h, fullHeal: true);
                                else { h.MaxHp = MathF.Round(h.MaxHp * 1.14f); h.AttackDamage = MathF.Round(h.AttackDamage * 1.12f); }
                            }
                            h.Hp = h.MaxHp;
                            if (pKeep != null)
                            {
                                RelicKind chosen;
                                if (h.Relics.Count >= GameCatalog.MaxRelicsPerHero)
                                {
                                    chosen = _rng.Next(2) == 0 ? RelicKind.TomeOfStrength : RelicKind.TomeOfFortitude;
                                }
                                else
                                {
                                    RelicKind[] preferred = { RelicKind.RunebladeOfDawn, RelicKind.VampiricFang, RelicKind.CrownOfValor, RelicKind.AegisShard, RelicKind.FrostbiteOrb, RelicKind.VoidSymbioteCore };
                                    chosen = RelicKind.TomeOfStrength;
                                    for (int pi = 0; pi < preferred.Length; pi++)
                                        if (!h.HasRelic(preferred[pi])) { chosen = preferred[pi]; break; }
                                }
                                RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = chosen, Position = SnapWalkableWorldPos(pKeep.Center + new Vec2(95f, 20f), 6) });
                            }
                        }
                    }
                    break;
            }
            Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, pKeep?.Center ?? Vec2.Zero, FactionId.Player, 150f, $"BLESSING: {GetBlessingMeta(kind).Title}!"));
            if (QueuedBlessingDrafts > 0)
            {
                QueuedBlessingDrafts--;
                RollSurvivalBlessingChoices();
            }
            return true;
        }

        private void RollSurvivalBlessingChoices()
        {
            if (PendingBlessingChoices.Count > 0)
            {
                QueuedBlessingDrafts++;
                return;
            }
            var pool = new List<SurvivalBlessingKind>
            {
                SurvivalBlessingKind.GoldenTribute,
                SurvivalBlessingKind.EliteReinforcements
            };
            var curSurvHeroes = GetActiveHeroes(FactionId.Player);
            bool anyHeroCanGrow = curSurvHeroes.Count == 0 || Player.FallenHeroes.Count > 0;
            for (int hi = 0; hi < curSurvHeroes.Count && !anyHeroCanGrow; hi++)
                if (curSurvHeroes[hi].HeroLevel < 10 || curSurvHeroes[hi].Relics.Count < GameCatalog.MaxRelicsPerHero)
                    anyHeroCanGrow = true;
            if (anyHeroCanGrow)
                pool.Add(SurvivalBlessingKind.VanguardChampion);
            if (PlayerDamageMult < 2.49f) pool.Add(SurvivalBlessingKind.ForgeOfTitans);
            if (PlayerHpMult < 1.99f) pool.Add(SurvivalBlessingKind.AegisBastion);
            if (PlayerSpeedMult < 1.59f) pool.Add(SurvivalBlessingKind.SwiftMarch);
            if (!ActiveBlessings.Contains(SurvivalBlessingKind.VampiricFury))
                pool.Add(SurvivalBlessingKind.VampiricFury);
            if (!ActiveBlessings.Contains(SurvivalBlessingKind.BastionArtillery))
                pool.Add(SurvivalBlessingKind.BastionArtillery);
            if (GetActiveHeroes(FactionId.Player).Count > 0)
            {
                bool anyBelowCap = false;
                for (int hi = 0; hi < curSurvHeroes.Count; hi++)
                    if (curSurvHeroes[hi].HeroLevel < 10) { anyBelowCap = true; break; }
                if (anyBelowCap) pool.Add(SurvivalBlessingKind.ArcaneSurge);
            }
            // Guarantee a full 3-card draft even in deep late-game Survival (drops Tome of Strength/Fortitude when capped!)
            if (pool.Count < 3 && !pool.Contains(SurvivalBlessingKind.VanguardChampion))
                pool.Add(SurvivalBlessingKind.VanguardChampion);
            for (int i = 0; i < 3 && pool.Count > 0; i++)
            {
                int idx = _rng.Next(pool.Count);
                PendingBlessingChoices.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            Events.Add(new SimEvent(SimEventKind.OrderIssued, GetKeep(FactionId.Player)?.Center ?? Vec2.Zero, FactionId.Player, 0f, "WAR BLESSING AVAILABLE! Choose 1 of 3."));
        }

        public static SimulationWorld CreateTutorialWorld(int seed = 4401)
        {
            var world = new SimulationWorld(seed, MapPreset.TwinFords, SkirmishDifficulty.Squire, RaceId.IronCrown, RaceId.IronCrown);
            world.StartTutorial();
            return world;
        }

        public void StartTutorial()
        {
            IsTutorialMode = true;
            IsSurvivalMode = false;
            DisableEnemyAi = true;
            TutorialStep = 0;
            _tutMovedOrAttacked = _tutTrainedOrBuilt = _tutEvolved = _tutUpgradedTower = false;
            ActiveMissionTitle = "TUTORIAL";
            Player.Timber = 450;
            Player.Ore = 500;
            // Remove distant enemy units cleanly from squads & _unitsById so step 5 raiders are clean and predictable
            for (int i = Units.Count - 1; i >= 0; i--)
                if (Units[i].Faction == FactionId.Enemy)
                {
                    RemoveUnitFromSquad(Units[i]);
                    _unitsById.Remove(Units[i].Id);
                    Units.RemoveAt(i);
                }
            var pKeep = GetKeep(FactionId.Player);
            if (pKeep != null)
            {
                if (GetBuildingOfType(FactionId.Player, BuildingType.Barracks, true) == null)
                    SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Barracks, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y), true);
                if (GetBuildingOfType(FactionId.Player, BuildingType.Watchtower, true) == null)
                    SpawnCampaignBuildingSafe(FactionId.Player, BuildingType.Watchtower, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y - 3), true);
                // Reserve 1 surplus Peasant (4 workers vs 3 duty quota) so Step 3/5 Barracks evolution is never blocked by DUTY quotas
                Player.DesiredTimberWorkers = 2;
                Player.DesiredOreWorkers = 1;
                Player.DesiredBuilderWorkers = 0;
                Events.Add(new SimEvent(SimEventKind.OrderIssued, pKeep.Center, FactionId.Player, 0f, "TUTORIAL_WELCOME"));
            }
            RefreshPopulation();
        }

        public bool BuyMerchantItem(int heroUnitId, MerchantItemKind item)
        {
            var h = GetUnit(heroUnitId);
            if (h == null || !h.IsAlive || !h.IsHero || h.IsHiddenInside) return false;
            MapShrineEntity? shop = null;
            for (int i = 0; i < Shrines.Count; i++)
            {
                if (Shrines[i].Kind == ShrineKind.MerchantCamp && Vec2.Distance(h.Position, Shrines[i].Position) <= 195f)
                { shop = Shrines[i]; break; }
            }
            if (shop == null) return false;
            if (item == MerchantItemKind.OrbOfVenom && h.HasVenomOrb) return false;
            if (item != MerchantItemKind.OrbOfVenom && h.Consumables.Count >= GameCatalog.MaxConsumablesPerHero) return false;
            var fs = GetFaction(h.Faction);
            int cost = GameCatalog.GetMerchantItemCost(item);
            if (fs.Ore < cost) return false;
            fs.Ore -= cost;

            if (item == MerchantItemKind.HealingSalve)
            {
                h.Consumables.Add(HeroConsumableKind.HealingSalve);
                Events.Add(new SimEvent(SimEventKind.RelicCollected, h.Position, h.Faction, 0f, "Healing Salve"));
            }
            else if (item == MerchantItemKind.TownPortal)
            {
                h.Consumables.Add(HeroConsumableKind.TownPortal);
                Events.Add(new SimEvent(SimEventKind.RelicCollected, h.Position, h.Faction, 0f, "Town Portal"));
            }
            else if (item == MerchantItemKind.OrbOfVenom)
            {
                h.HasVenomOrb = true;
                if (h.IsHero && !h.IsCustomScaledBoss) RecalculateHeroStats(h);
                else h.AttackDamage += 8f;
                Events.Add(new SimEvent(SimEventKind.RelicCollected, h.Position, h.Faction, 0f, "Orb of Venom"));
            }
            return true;
        }

        public bool UseHeroConsumable(int heroUnitId, int slotIdx)
        {
            var h = GetUnit(heroUnitId);
            if (h == null || !h.IsAlive || !h.IsHero || h.IsHiddenInside || slotIdx < 0 || slotIdx >= h.Consumables.Count) return false;
            var item = h.Consumables[slotIdx];
            if (item == HeroConsumableKind.TownPortal)
            {
                var kp = GetKeep(h.Faction);
                if (kp == null) return false;
                h.Consumables.RemoveAt(slotIdx);
                Vec2 departPos = h.Position;
                Vec2 dest = kp.Center + new Vec2(h.Faction == FactionId.Player ? 72f : -72f, 52f);
                float r2 = 195f * 195f;
                var teleportedUnits = new List<UnitEntity>(12);
                var teleportedLtSquads = new HashSet<int>();
                for (int i = 0; i < Units.Count; i++)
                {
                    var u = Units[i];
                    if (!u.IsAlive || u.IsHiddenInside || u.Faction != h.Faction) continue;
                    if (u.IsWorker && u.Id != h.Id) continue;
                    // Compare against departPos (NOT h.Position, which moves when u.Id == h.Id!)
                    if (u.Id == h.Id || Vec2.DistanceSquared(departPos, u.Position) <= r2)
                    {
                        CancelPendingDojoIfEntering(u);
                        if (u.IsBurrowed)
                        {
                            u.IsBurrowed = false;
                            Events.Add(new SimEvent(SimEventKind.OrderIssued, u.Position, u.Faction, 0f, "XENO_UNBURROW"));
                        }
                        Vec2 rawTp = dest + new Vec2((float)(_rng.NextDouble() - 0.5) * 64f, (float)(_rng.NextDouble() - 0.5) * 64f);
                        if (!u.Spec.IsFlying)
                        {
                            Int2 tpTile = Map.WorldToTile(rawTp);
                            if (!Map.IsWalkable(tpTile.X, tpTile.Y)) tpTile = Map.FindNearestWalkableTile(tpTile.X, tpTile.Y, 6);
                            rawTp = Map.TileToWorldCenter(tpTile.X, tpTile.Y);
                        }
                        u.Position = rawTp;
                        u.Path.Clear();
                        ClearTransientOrders(u);
                        u.TargetUnitId = -1;
                        u.TargetBuildingId = -1;
                        u.State = UnitState.Idle;
                        u.HealFlashTimer = 0.65f;
                        teleportedUnits.Add(u);
                        if (u.SquadId >= 0)
                        {
                            var tpSq = GetSquad(u.SquadId);
                            if (tpSq != null && tpSq.LieutenantUnitId == u.Id)
                            {
                                tpSq.Order = SquadOrderType.GuardCamp;
                                tpSq.ZoneCenter = kp.Center;
                                SetSquadAttachedToCommander(tpSq, false);
                                tpSq.IsRetreating = false;
                                teleportedLtSquads.Add(tpSq.Id);
                            }
                        }
                    }
                }
                for (int ti = 0; ti < teleportedUnits.Count; ti++)
                {
                    var tu = teleportedUnits[ti];
                    if (tu.SquadId >= 0 && !teleportedLtSquads.Contains(tu.SquadId))
                        RemoveUnitFromSquad(tu);
                }
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, departPos, h.Faction, 110f, "TOWN_PORTAL_DEPART"));
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, dest, h.Faction, 130f, "TOWN_PORTAL!"));
                Events.Add(new SimEvent(SimEventKind.OrderIssued, dest, h.Faction, 0f, "CONSUMABLE_USED"));
                return true;
            }
            if (item == HeroConsumableKind.HealingSalve)
            {
                h.Consumables.RemoveAt(slotIdx);
                float r2 = 165f * 165f;
                for (int i = 0; i < Units.Count; i++)
                {
                    var u = Units[i];
                    if (u.IsAlive && !u.IsHiddenInside && u.Faction == h.Faction && Vec2.DistanceSquared(h.Position, u.Position) <= r2)
                    { u.Hp = Math.Min(u.MaxHp, u.Hp + 180f); u.HealFlashTimer = 0.65f; }
                }
                Events.Add(new SimEvent(SimEventKind.Heal, h.Position, h.Faction, 180f, "+180 SALVE"));
                Events.Add(new SimEvent(SimEventKind.OrderIssued, h.Position, h.Faction, 0f, "CONSUMABLE_USED"));
                return true;
            }
            if (item == HeroConsumableKind.ScrollOfProtection)
            {
                h.Consumables.RemoveAt(slotIdx);
                float sr2 = 260f * 260f;
                for (int k = 0; k < Units.Count; k++)
                {
                    var ally = Units[k];
                    if (ally.IsAlive && !ally.IsHiddenInside && ally.Faction == h.Faction && Vec2.DistanceSquared(ally.Position, h.Position) <= sr2)
                    { ally.ShieldHp = Math.Max(ally.ShieldHp, 120f); ally.ShieldTimer = Math.Max(ally.ShieldTimer, 14f); }
                }
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 120f, "WARD_SCROLL!"));
                Events.Add(new SimEvent(SimEventKind.OrderIssued, h.Position, h.Faction, 0f, "CONSUMABLE_USED"));
                return true;
            }
            return false;
        }

        public void RecalculateHeroStats(UnitEntity h, float extraHpGain = 0f, bool fullHeal = false, bool preserveHpRatio = false)
        {
            if (!h.IsHero || h.IsCustomScaledBoss) return;
            UnitSpec spec = GameCatalog.GetUnit(h.Type);
            FactionState fs = GetFaction(h.Faction);
            float weapMult = 1f + fs.WeaponUpgradeLevel * 0.18f;
            float armorAdd = fs.ArmorUpgradeLevel * 2f + (spec.IsMounted ? fs.WarBardingLevel * 3f : 0f);
            float maxHpAdd = spec.IsFlying ? fs.DragonScaleLevel * 60f : 0f;
            float hpMult = h.Faction == FactionId.Player ? PlayerHpMult : 1f;
            if (fs.Doctrine == CommanderDoctrine.IronVanguard && !spec.IsXeno && !spec.IsFlying && !spec.IsSiege && !spec.IsMounted && h.Type != UnitType.Peasant)
            {
                hpMult *= 1.15f;
                if (!spec.IsRanged || spec.Style == CombatStyle.Hybrid) weapMult *= 1.12f;
            }
            else if (fs.Doctrine == CommanderDoctrine.ApexBrood && h.Type is UnitType.Ravager or UnitType.BroodQueen or UnitType.HiveLeviathan or UnitType.Cerebrate)
            {
                hpMult *= 1.16f;
            }

            float baseHp = MathF.Round((spec.MaxHp + maxHpAdd) * hpMult);
            float baseDmg = MathF.Round(spec.AttackDamage * weapMult);
            float baseArmor = spec.Armor + armorAdd;

            if (h.VeterancyRank > 0)
            {
                baseHp = MathF.Round(baseHp * MathF.Pow(1.08f, h.VeterancyRank));
                baseDmg = MathF.Round(baseDmg * MathF.Pow(1.10f, h.VeterancyRank));
                baseArmor += h.VeterancyRank * 1f;
            }
            if (h.Rank == OfficerRank.Lieutenant)
            {
                baseHp *= GameCatalog.LieutenantHpMult;
                baseDmg *= GameCatalog.LieutenantDamageMult;
            }
            else if (h.Rank == OfficerRank.Commander)
            {
                baseHp *= GameCatalog.LieutenantHpMult * GameCatalog.CommanderHpMult;
                baseDmg *= GameCatalog.LieutenantDamageMult * GameCatalog.CommanderDamageMult;
            }

            int lv = Math.Clamp(h.HeroLevel, 1, 10);
            float heroHp, heroDmg, heroArmor;
            if (h.CampaignHeroId != CampaignHeroId.None)
            {
                float lvScale = 1f + (lv - 1) * 0.13f;
                heroHp = MathF.Round(baseHp * 2.05f * lvScale);
                heroDmg = MathF.Round(baseDmg * 1.45f * lvScale);
                heroArmor = baseArmor + 2.5f;
            }
            else
            {
                float sovBonus = h.Type == UnitType.Champion ? 1.10f : 1.0f;
                heroHp = MathF.Round(baseHp * 2.05f * sovBonus * MathF.Pow(1.14f, lv - 1));
                heroDmg = MathF.Round(baseDmg * 1.55f * sovBonus * MathF.Pow(1.12f, lv - 1));
                heroArmor = baseArmor + 3f;
            }

            if (h.TalentTier1 == HeroTalent.VanguardMight)
            {
                heroDmg = MathF.Round(heroDmg * 1.18f);
                heroArmor += 2f;
            }
            if (h.TalentTier2 == HeroTalent.TitanResilience)
                heroHp += 160f;

            // Flat bonuses applied LAST so stat math is 100% deterministic & order-independent
            int aegisCnt = h.CountRelic(RelicKind.AegisShard);
            int crownCnt = h.CountRelic(RelicKind.CrownOfValor);
            int runeCnt = h.CountRelic(RelicKind.RunebladeOfDawn);
            heroHp += h.BonusTomeHp + aegisCnt * 45f;
            heroDmg += h.BonusTomeDamage + (h.HasVenomOrb ? 8f : 0f) + crownCnt * 6f + runeCnt * 12f;
            heroArmor += h.BonusTomeArmor + aegisCnt * 2.5f;

            float prevMax = h.MaxHp;
            h.MaxHp = Math.Max(50f, heroHp);
            h.AttackDamage = Math.Max(1f, heroDmg);
            h.Armor = Math.Max(0f, heroArmor);
            if (fullHeal)
                h.Hp = h.MaxHp;
            else if (preserveHpRatio)
                h.Hp = Math.Clamp(h.Hp * (h.MaxHp / Math.Max(1f, prevMax)), 1f, h.MaxHp);
            else
            {
                float deltaMax = h.MaxHp - prevMax;
                h.Hp = Math.Clamp(h.Hp + Math.Max(0f, deltaMax) + extraHpGain, 1f, h.MaxHp);
            }
        }

        private static void ApplyRelicFlatStats(UnitEntity hero, RelicKind relic, int sign)
        {
            if (relic == RelicKind.AegisShard)
            {
                float prevMax = Math.Max(1f, hero.MaxHp);
                hero.MaxHp = Math.Max(50f, hero.MaxHp + 45f * sign);
                hero.Hp = Math.Clamp(hero.Hp * (hero.MaxHp / prevMax), 1f, hero.MaxHp);
                hero.Armor = Math.Max(0f, hero.Armor + 2.5f * sign);
            }
            else if (relic == RelicKind.CrownOfValor)
                hero.AttackDamage = Math.Max(1f, hero.AttackDamage + 6f * sign);
            else if (relic == RelicKind.RunebladeOfDawn)
                hero.AttackDamage = Math.Max(1f, hero.AttackDamage + 12f * sign);
        }

        private Vec2 SnapWalkableWorldPos(Vec2 pos, int maxRadius = 6)
        {
            Int2 t = Map.WorldToTile(pos);
            if (!Map.IsWalkable(t.X, t.Y)) t = Map.FindNearestWalkableTile(t.X, t.Y, maxRadius);
            if (!Map.IsWalkable(t.X, t.Y)) t = Map.FindNearestWalkableTile(t.X, t.Y, Math.Max(Map.Width, Map.Height));
            return Map.TileToWorldCenter(t.X, t.Y);
        }

        public bool DropHeroRelic(int heroUnitId, int slotIdx, FactionId? requester = null)
        {
            var h = GetUnit(heroUnitId);
            if (h == null || !h.IsAlive || h.IsHiddenInside || !h.IsHero || slotIdx < 0 || slotIdx >= h.Relics.Count) return false;
            if (requester.HasValue && h.Faction != requester.Value) return false;
            var relic = h.Relics[slotIdx];
            h.Relics.RemoveAt(slotIdx);
            if (h.IsHero && !h.IsCustomScaledBoss) RecalculateHeroStats(h, preserveHpRatio: true);
            else ApplyRelicFlatStats(h, relic, -1);
            Vec2 dropPos = SnapWalkableWorldPos(h.Position + new Vec2(44f, 0f), 6);
            RelicDrops.Add(new RelicDropEntity
            {
                Id = _nextId++,
                Kind = relic,
                Position = dropPos,
                DroppedByUnitId = heroUnitId,
                DropIgnoreTimer = 2.5f
            });
            Events.Add(new SimEvent(SimEventKind.OrderIssued, dropPos, h.Faction, 0f, "RELIC_DROPPED"));
            return true;
        }

        public bool TransferHeroRelic(int fromHeroId, int slotIdx, int toHeroId, FactionId? requester = null)
        {
            if (fromHeroId == toHeroId) return false;
            var src = GetUnit(fromHeroId);
            var dst = GetUnit(toHeroId);
            if (src == null || !src.IsAlive || src.IsHiddenInside || !src.IsHero || dst == null || !dst.IsAlive || dst.IsHiddenInside || !dst.IsHero) return false;
            if (requester.HasValue && src.Faction != requester.Value) return false;
            if (src.Faction != dst.Faction || slotIdx < 0 || slotIdx >= src.Relics.Count) return false;
            if (dst.Relics.Count >= GameCatalog.MaxRelicsPerHero) return false;
            var relic = src.Relics[slotIdx];
            src.Relics.RemoveAt(slotIdx);
            if (src.IsHero && !src.IsCustomScaledBoss) RecalculateHeroStats(src, preserveHpRatio: true);
            else ApplyRelicFlatStats(src, relic, -1);
            dst.Relics.Add(relic);
            if (dst.IsHero && !dst.IsCustomScaledBoss) RecalculateHeroStats(dst, preserveHpRatio: true);
            else ApplyRelicFlatStats(dst, relic, +1);
            Events.Add(new SimEvent(SimEventKind.RelicCollected, dst.Position, dst.Faction, 0f, $"{GameCatalog.GetRelicName(relic)} -> {dst.Name}"));
            return true;
        }

        public bool ChooseHeroTalent(int heroUnitId, HeroTalent talent)
        {
            var h = GetUnit(heroUnitId);
            if (h == null || !h.IsAlive || !h.IsHero || talent == HeroTalent.None) return false;
            if (talent is HeroTalent.VanguardMight or HeroTalent.ArcaneSwiftness)
            {
                if (h.HeroLevel < 3 || h.TalentTier1 != HeroTalent.None) return false;
                h.TalentTier1 = talent;
                if (talent == HeroTalent.VanguardMight)
                {
                    if (!h.IsCustomScaledBoss) RecalculateHeroStats(h);
                    else { h.AttackDamage = MathF.Round(h.AttackDamage * 1.18f); h.Armor += 2f; }
                }
                Events.Add(new SimEvent(SimEventKind.Promoted, h.Position, h.Faction, 3, $"TALENT: {GameCatalog.GetTalentName(talent)}"));
                return true;
            }
            if (talent is HeroTalent.TitanResilience or HeroTalent.WarcallerAura)
            {
                if (h.HeroLevel < 6 || h.TalentTier2 != HeroTalent.None) return false;
                h.TalentTier2 = talent;
                if (talent == HeroTalent.TitanResilience)
                {
                    if (!h.IsCustomScaledBoss) RecalculateHeroStats(h);
                    else { h.MaxHp += 160f; h.Hp += 160f; }
                }
                Events.Add(new SimEvent(SimEventKind.Promoted, h.Position, h.Faction, 6, $"TALENT: {GameCatalog.GetTalentName(talent)}"));
                return true;
            }
            return false;
        }

        public bool IsHeroNearMerchant(UnitEntity u)
        {
            if (!u.IsAlive || u.IsHiddenInside || !u.IsHero) return false;
            for (int i = 0; i < Shrines.Count; i++)
                if (Shrines[i].Kind == ShrineKind.MerchantCamp && Vec2.Distance(u.Position, Shrines[i].Position) <= 195f) return true;
            return false;
        }

        public List<SimEvent> DrainEvents()
        {
            var copy = new List<SimEvent>(Events);
            Events.Clear();
            return copy;
        }

        public FactionState GetFaction(FactionId id) => id switch
        {
            FactionId.Player => Player,
            FactionId.Enemy => Enemy,
            FactionId.Ally => _allyFaction,
            FactionId.Rogue => _rogueFaction,
            _ => _neutralFaction
        };

        public void RebuildEntityIndex()
        {
            _unitsById.Clear();
            for (int i = 0; i < Units.Count; i++) _unitsById[Units[i].Id] = Units[i];
            _unitsIndexCount = Units.Count;
            _buildingsById.Clear();
            for (int i = 0; i < Buildings.Count; i++) _buildingsById[Buildings[i].Id] = Buildings[i];
            _buildingsIndexCount = Buildings.Count;
        }

        public UnitEntity? GetUnit(int id)
        {
            if (id < 0) return null;
            if (_unitsIndexCount != Units.Count)
            {
                _unitsById.Clear();
                for (int i = 0; i < Units.Count; i++) _unitsById[Units[i].Id] = Units[i];
                _unitsIndexCount = Units.Count;
            }
            return _unitsById.TryGetValue(id, out var u) ? u : null;
        }

        public BuildingEntity? GetBuilding(int id)
        {
            if (id < 0) return null;
            if (_buildingsIndexCount != Buildings.Count)
            {
                _buildingsById.Clear();
                for (int i = 0; i < Buildings.Count; i++) _buildingsById[Buildings[i].Id] = Buildings[i];
                _buildingsIndexCount = Buildings.Count;
            }
            return _buildingsById.TryGetValue(id, out var b) ? b : null;
        }

        public float GetEffectiveTowerRange(BuildingEntity b)
        {
            if (b.Spec.AttackRange <= 0f) return 0f;
            FactionState tFs = GetFaction(b.Faction);
            float r = b.Spec.AttackRange * (1f + tFs.MasonryUpgradeLevel * 0.15f);
            if (b.TowerMode == TowerUpgradeMode.ArcaneFrost) r *= 1.25f;
            if (b.Faction == FactionId.Player && ActiveBlessings.Contains(SurvivalBlessingKind.BastionArtillery)) r *= 1.18f;
            return r;
        }

        public float GetEffectiveUnitRange(UnitEntity u)
        {
            if (u.Spec.AttackRange <= 0f) return 0f;
            FactionState fs = GetFaction(u.Faction);
            float mult = (u.Spec.IsSiege ? (1f + fs.SiegeEngineeringLevel * 0.22f) : 1f) * (u.IsBurrowed ? 1.30f : 1f);
            if (fs.Doctrine == CommanderDoctrine.SkyAndSiege && (u.Spec.IsSiege || u.Spec.IsFlying)) mult *= 1.12f;
            float auraBonus = (u.Spec.IsRanged && (u.ActiveSquadAura == LieutenantArchetype.AstralRanger || u.ActiveSquadAura == LieutenantArchetype.GrandChampionOfficer)) ? 28f : 0f;
            return u.Spec.AttackRange * mult + auraBonus;
        }

        public SquadEntity? GetSquad(int id)
        {
            for (int i = 0; i < Squads.Count; i++)
                if (Squads[i].Id == id) return Squads[i];
            return null;
        }

        public CommanderEntity? GetCommander(FactionId faction)
        {
            for (int i = 0; i < Commanders.Count; i++)
            {
                if (Commanders[i].Faction != faction) continue;
                var cu = GetUnit(Commanders[i].CommanderUnitId);
                if (cu != null && cu.IsAlive) return Commanders[i];
            }
            return null;
        }

        private void SetSquadAttachedToCommander(SquadEntity sq, bool attached)
        {
            sq.AttachedToCommander = attached;
            var cmdr = GetCommander(sq.Faction);
            if (cmdr == null) return;
            if (attached)
            {
                if (!cmdr.AttachedSquadIds.Contains(sq.Id)) cmdr.AttachedSquadIds.Add(sq.Id);
            }
            else
            {
                cmdr.AttachedSquadIds.Remove(sq.Id);
            }
        }

        public BuildingEntity? GetKeep(FactionId faction)
        {
            var bt = GetFaction(faction).Race == RaceId.XenoHive ? BuildingType.Overhive : BuildingType.Keep;
            return GetBuildingOfType(faction, bt)
                ?? GetBuildingOfType(faction, BuildingType.Keep)
                ?? GetBuildingOfType(faction, BuildingType.Overhive);
        }

        public BuildingEntity? GetBuildingOfType(FactionId faction, BuildingType type, bool requireConstructed = true)
        {
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.Faction == faction && b.Type == type && (!requireConstructed || b.IsConstructed))
                    return b;
            }
            return null;
        }

        public List<SquadEntity> GetFactionSquads(FactionId faction)
        {
            List<SquadEntity> list = new();
            for (int i = 0; i < Squads.Count; i++)
                if (Squads[i].Faction == faction) list.Add(Squads[i]);
            return list;
        }

        public int CountActiveHeroes(FactionId faction)
        {
            int c = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == faction && u.IsHero) c++;
            }
            return c;
        }

        public List<UnitEntity> GetActiveHeroes(FactionId faction)
        {
            List<UnitEntity> list = new();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == faction && u.IsHero) list.Add(u);
            }
            return list;
        }

        public int CountTotalHeroes(FactionId faction) =>
            GetActiveHeroes(faction).Count + GetFaction(faction).FallenHeroes.Count;

        public int CountAliveUnitsOfType(FactionId faction, UnitType type)
        {
            int count = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && !u.IsSummoned && u.Faction == faction && u.Type == type) count++;
            }
            return count;
        }

        public int CountWorkersByDuty(FactionId faction, WorkerDuty duty)
        {
            int count = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == faction && u.IsWorker && u.AssignedDuty == duty
                    && u.State != UnitState.EnteringTraining && u.State != UnitState.TrainingInside)
                    count++;
            }
            return count;
        }

        private void SetupInitialMatch()
        {
            // Symmetrical PvP start when AI is disabled (LAN / mirrors); tiered casual->normal->hard Skirmish start vs AI
            if (DisableEnemyAi)
            {
                Player.Timber = 240;
                Player.Ore = 260;
                Enemy.Timber = 240;
                Enemy.Ore = 260;
            }
            else
            {
                Player.Timber = Difficulty switch { SkirmishDifficulty.Squire => 300, SkirmishDifficulty.Lord => 250, _ => 220 };
                Player.Ore = Difficulty switch { SkirmishDifficulty.Squire => 320, SkirmishDifficulty.Lord => 270, _ => 240 };
                Enemy.Timber = Difficulty switch { SkirmishDifficulty.Squire => 160, SkirmishDifficulty.Lord => 200, _ => 240 };
                Enemy.Ore = Difficulty switch { SkirmishDifficulty.Squire => 180, SkirmishDifficulty.Lord => 220, _ => 260 };
            }
            Player.DesiredTimberWorkers = 2;
            Player.DesiredOreWorkers = 2;
            Player.DesiredBuilderWorkers = 1;

            if (Player.Race == RaceId.XenoHive)
            {
                var pKeep = SpawnBuilding(FactionId.Player, BuildingType.Overhive, Map.PlayerKeepTile, true);
                pKeep.AutoTrainPeasants = false;
                SpawnBuilding(FactionId.Player, BuildingType.BroodPit, new Int2(Map.PlayerKeepTile.X + 4, Map.PlayerKeepTile.Y + 1), true);
                Vec2 kp = pKeep.Center;
                for (int i = 0; i < 4; i++)
                {
                    var d = SpawnCampaignUnitSafe(FactionId.Player, UnitType.Drone, kp + new Vec2(-85f + i * 32f, 92f));
                    d.AssignedDuty = i < 2 ? WorkerDuty.GatherTimber : WorkerDuty.MineOre;
                }
                var rav = SpawnCampaignUnitSafe(FactionId.Player, UnitType.Ravager, kp + new Vec2(125f, -72f));
                var s1 = SpawnCampaignUnitSafe(FactionId.Player, UnitType.Scytheling, kp + new Vec2(158f, -52f));
                var s2 = SpawnCampaignUnitSafe(FactionId.Player, UnitType.Scytheling, kp + new Vec2(142f, -106f));
                var sp1 = SpawnCampaignUnitSafe(FactionId.Player, UnitType.AcidSpitter, kp + new Vec2(96f, -92f));
                var brood = PromoteUnitInternal(rav, "Alpha Brood");
                AddUnitToSquad(s1, brood);
                AddUnitToSquad(s2, brood);
                AddUnitToSquad(sp1, brood);
                brood.Order = SquadOrderType.GuardCamp;
                brood.ZoneCenter = kp + new Vec2(130f, -85f);
                brood.ZoneRadius = 210f;
            }
            else
            {
                var pKeep = SpawnBuilding(FactionId.Player, BuildingType.Keep, Map.PlayerKeepTile, true);
                pKeep.AutoTrainPeasants = false;
                SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(Map.PlayerKeepTile.X + 4, Map.PlayerKeepTile.Y + 1), true);

                Vec2 keepPos = pKeep.Center;
                for (int i = 0; i < 4; i++)
                {
                    var p = SpawnCampaignUnitSafe(FactionId.Player, UnitType.Peasant, keepPos + new Vec2(-85f + i * 32f, 92f));
                    p.AssignedDuty = i < 2 ? WorkerDuty.GatherTimber : WorkerDuty.MineOre;
                }

                // Starter combat squad ("1st Vanguard") led by a real Vanguard Captain (Combat + Archery)
                var lt = SpawnCampaignUnitSafe(FactionId.Player, UnitType.Warden, keepPos + new Vec2(125f, -72f));
                var f1 = SpawnCampaignUnitSafe(FactionId.Player, UnitType.Footman, keepPos + new Vec2(158f, -52f));
                var f2 = SpawnCampaignUnitSafe(FactionId.Player, UnitType.Footman, keepPos + new Vec2(142f, -106f));
                var a1 = SpawnCampaignUnitSafe(FactionId.Player, UnitType.Archer, keepPos + new Vec2(96f, -92f));

                var vanguard = PromoteUnitInternal(lt, "1st Vanguard");
                AddUnitToSquad(f1, vanguard);
                AddUnitToSquad(f2, vanguard);
                AddUnitToSquad(a1, vanguard);
                vanguard.Order = SquadOrderType.GuardCamp;
                vanguard.ZoneCenter = keepPos + new Vec2(130f, -85f);
                vanguard.ZoneRadius = 210f;
            }

            // Enemy Base (Medieval Raider Keep OR Alien Xeno Overhive)
            bool fullEnemyStartDefense = DisableEnemyAi || Difficulty == SkirmishDifficulty.Forsaken;
            bool includeThirdEnemyGuard = DisableEnemyAi || Difficulty != SkirmishDifficulty.Squire;
            if (Enemy.Race == RaceId.XenoHive)
            {
                var eKeep = SpawnBuilding(FactionId.Enemy, BuildingType.Overhive, Map.EnemyKeepTile, true);
                SpawnBuilding(FactionId.Enemy, BuildingType.SpawningPool, new Int2(Map.EnemyKeepTile.X - 4, Map.EnemyKeepTile.Y + 1), true);
                SpawnBuilding(FactionId.Enemy, BuildingType.SpineCrawler, new Int2(Map.EnemyKeepTile.X - 3, Map.EnemyKeepTile.Y + 4), true);
                if (fullEnemyStartDefense)
                    SpawnBuilding(FactionId.Enemy, BuildingType.SpineCrawler, new Int2(Map.EnemyKeepTile.X + 2, Map.EnemyKeepTile.Y + 4), true);
                for (int i = 0; i < 3; i++)
                    SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Drone, eKeep.Center + new Vec2(-65f + i * 36f, 95f));
                SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Scytheling, eKeep.Center + new Vec2(-120f, 120f));
                if (includeThirdEnemyGuard)
                    SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Scytheling, eKeep.Center + new Vec2(-95f, 148f));
                SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.AcidSpitter, eKeep.Center + new Vec2(-40f, 125f));
            }
            else
            {
                var eKeep = SpawnBuilding(FactionId.Enemy, BuildingType.Keep, Map.EnemyKeepTile, true);
                SpawnBuilding(FactionId.Enemy, BuildingType.Barracks, new Int2(Map.EnemyKeepTile.X - 4, Map.EnemyKeepTile.Y + 1), true);
                SpawnBuilding(FactionId.Enemy, BuildingType.Watchtower, new Int2(Map.EnemyKeepTile.X - 3, Map.EnemyKeepTile.Y + 4), true);
                if (fullEnemyStartDefense)
                    SpawnBuilding(FactionId.Enemy, BuildingType.Watchtower, new Int2(Map.EnemyKeepTile.X + 2, Map.EnemyKeepTile.Y + 4), true);

                for (int i = 0; i < 3; i++)
                    SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Peasant, eKeep.Center + new Vec2(-65f + i * 36f, 95f));

                SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-120f, 120f));
                if (includeThirdEnemyGuard)
                    SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-80f, 150f));
                SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Archer, eKeep.Center + new Vec2(-40f, 125f));
            }

            // 6 Neutral Boss & Relic Camps guarding contested Ore expansions (now featuring Dire Wolves, Crystal Basilisks & Magma Behemoths!)
            UnitType[] campBosses = Map.Preset == MapPreset.ObsidianCaldera
                ? new[] { UnitType.MagmaBehemoth, UnitType.EmberDrake, UnitType.BoneColossus, UnitType.CrystalBasilisk, UnitType.MagmaBehemoth, UnitType.VoidStalker }
                : (Map.Preset == MapPreset.SunkenCitadel
                    ? new[] { UnitType.CrystalBasilisk, UnitType.MagmaBehemoth, UnitType.VoidStalker, UnitType.ForestGolem, UnitType.CrystalBasilisk, UnitType.BoneColossus }
                    : new[] { UnitType.ForestGolem, UnitType.CrystalBasilisk, UnitType.BoneColossus, UnitType.EmberDrake, UnitType.MagmaBehemoth, UnitType.VoidStalker });
            _campGuardIds.Clear();
            for (int ci = 0; ci < Map.NeutralCampTiles.Count; ci++)
            {
                var campTile = Map.NeutralCampTiles[ci];
                Vec2 campPos = Map.TileToWorldCenter(campTile.X, campTile.Y);
                _campStates.Add((campPos, false));
                var gIds = new List<int>(3);
                var gBoss = SpawnCampaignUnitSafe(FactionId.Neutral, campBosses[ci % campBosses.Length], campPos + new Vec2(0f, -10f));
                gBoss.ManualGuardPos = campPos; gIds.Add(gBoss.Id);
                var gEsc1 = SpawnCampaignUnitSafe(FactionId.Neutral, ci % 2 == 0 ? UnitType.DireWolf : UnitType.Footman, campPos + new Vec2(-28f, 16f));
                gEsc1.ManualGuardPos = campPos; gIds.Add(gEsc1.Id);
                var gEsc2 = SpawnCampaignUnitSafe(FactionId.Neutral, ci % 3 == 0 ? UnitType.DireWolf : UnitType.Archer, campPos + new Vec2(28f, 18f));
                gEsc2.ManualGuardPos = campPos; gIds.Add(gEsc2.Id);
                _campGuardIds[ci] = gIds;
            }

            // Bonus World Tome & Scroll alcoves rewarding early scouting & Hero exploration
            if (Map.NeutralCampTiles.Count > 0)
            {
                Int2 t1 = Map.FindNearestWalkableTile(Map.Width / 2 - 9, Map.Height / 2 + 8, 8);
                RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = RelicKind.TomeOfStrength, Position = Map.TileToWorldCenter(t1.X, t1.Y) });
                Int2 t2 = Map.FindNearestWalkableTile(Map.Width / 2 + 9, Map.Height / 2 - 8, 8);
                RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = RelicKind.ScrollOfProtection, Position = Map.TileToWorldCenter(t2.X, t2.Y) });
            }

            // Neutral Map Objectives: Symmetric Healing Fountain + Merchant Camp + Shrine of Fury
            Int2 ft = Map.FindNearestWalkableTile(Map.Width / 2 - 5, Map.Height / 2 - 5, 10);
            Shrines.Add(new MapShrineEntity { Id = _nextId++, Kind = ShrineKind.HealingFountain, Position = Map.TileToWorldCenter(ft.X, ft.Y), Radius = 145f });
            Int2 mt = Map.FindNearestWalkableTile(Map.Width / 2, Map.Height / 2 + 5, 10);
            Shrines.Add(new MapShrineEntity { Id = _nextId++, Kind = ShrineKind.MerchantCamp, Position = Map.TileToWorldCenter(mt.X, mt.Y), Radius = 195f });
            Int2 st = Map.FindNearestWalkableTile(Map.Width / 2 + 5, Map.Height / 2 + 5, 10);
            Shrines.Add(new MapShrineEntity { Id = _nextId++, Kind = ShrineKind.ShrineOfFury, Position = Map.TileToWorldCenter(st.X, st.Y), Radius = 155f });

            // Contested Mid-Map Starwarden Relays (3 symmetric beacons >= 288px clear of Neutral Boss camps)
            ControlBeacons.Clear();
            Int2 b1 = Map.FindNearestWalkableTile(Map.Width / 2, Map.Height / 2, 10);
            Int2 b2 = Map.FindNearestWalkableTile((int)(Map.Width * 0.28f), (int)(Map.Height * 0.42f), 10);
            Int2 b3 = Map.FindNearestWalkableTile((int)(Map.Width * 0.72f), (int)(Map.Height * 0.58f), 10);
            ControlBeacons.Add(new ControlBeaconEntity { Id = _nextId++, Label = "Heart Relay", Position = Map.TileToWorldCenter(b1.X, b1.Y), PulsePhase = 0f });
            ControlBeacons.Add(new ControlBeaconEntity { Id = _nextId++, Label = "North Relay", Position = Map.TileToWorldCenter(b2.X, b2.Y), PulsePhase = 2.1f });
            ControlBeacons.Add(new ControlBeaconEntity { Id = _nextId++, Label = "South Relay", Position = Map.TileToWorldCenter(b3.X, b3.Y), PulsePhase = 4.2f });

            // Apply custom Map Editor 2.0 objective stamps
            for (int oi = 0; oi < Map.CustomObjectives.Count; oi++)
            {
                var (ot, okind) = Map.CustomObjectives[oi];
                Int2 safeOt = Map.IsWalkable(ot.X, ot.Y) ? ot : Map.FindNearestWalkableTile(ot.X, ot.Y, 8);
                Vec2 wp = Map.TileToWorldCenter(safeOt.X, safeOt.Y);
                if (okind == 0) Shrines.Add(new MapShrineEntity { Id = _nextId++, Kind = ShrineKind.HealingFountain, Position = wp, Radius = 145f });
                else if (okind == 1) Shrines.Add(new MapShrineEntity { Id = _nextId++, Kind = ShrineKind.MerchantCamp, Position = wp, Radius = 195f });
                else ControlBeacons.Add(new ControlBeaconEntity { Id = _nextId++, Label = $"Custom Relay {oi + 1}", Position = wp, PulsePhase = oi * 1.1f });
            }

            // Apply Swarm Rush doctrine starting Overhive Larva bonus (both Player & Enemy)
            for (int fi = 0; fi < 2; fi++)
            {
                var fid = fi == 0 ? FactionId.Player : FactionId.Enemy;
                var fState = GetFaction(fid);
                if (fState.Race == RaceId.XenoHive && fState.Doctrine == CommanderDoctrine.SwarmSurge)
                {
                    var ov = GetKeep(fid);
                    if (ov != null) ov.LarvaCharges = Math.Min(4, ov.LarvaCharges + 1);
                }
            }
        }

        private string NextOfficerName(bool isXeno = false, bool isFemale = false)
        {
            var pool = isXeno ? XenoOfficerNames : (isFemale ? FemaleOfficerNames : OfficerNames);
            string name = pool[_nameCursor % pool.Length];
            _nameCursor++;
            return name;
        }

        public UnitEntity SpawnUnit(FactionId faction, UnitType type, Vec2 pos)
        {
            UnitSpec spec = GameCatalog.GetUnit(type);
            FactionState fs = GetFaction(faction);
            Int2 tile = Map.WorldToTile(pos);
            if (!Map.IsWalkable(tile.X, tile.Y))
                tile = Map.FindNearestWalkableTile(tile.X, tile.Y, 6);
            Vec2 safePos = Map.TileToWorldCenter(tile.X, tile.Y) + new Vec2((float)(_rng.NextDouble() - 0.5) * 14f, (float)(_rng.NextDouble() - 0.5) * 14f);

            float weapMult = 1f + fs.WeaponUpgradeLevel * 0.18f;
            float armorAdd = fs.ArmorUpgradeLevel * 2f + (spec.IsMounted ? fs.WarBardingLevel * 3f : 0f);
            float maxHpAdd = spec.IsFlying ? fs.DragonScaleLevel * 60f : 0f;
            float hpMult = faction == FactionId.Player ? PlayerHpMult : 1f;
            if (fs.Doctrine == CommanderDoctrine.IronVanguard && !spec.IsXeno && !spec.IsFlying && !spec.IsSiege && !spec.IsMounted && type != UnitType.Peasant)
            {
                hpMult *= 1.15f;
                if (!spec.IsRanged || spec.Style == CombatStyle.Hybrid) weapMult *= 1.12f;
            }
            else if (fs.Doctrine == CommanderDoctrine.ApexBrood && type is UnitType.Ravager or UnitType.BroodQueen or UnitType.HiveLeviathan or UnitType.Cerebrate)
            { hpMult *= 1.16f; }

            var unit = new UnitEntity
            {
                Id = _nextId++,
                Faction = faction,
                Type = type,
                Position = safePos,
                LastProgressPos = safePos,
                MoveGoal = safePos,
                Hp = MathF.Round((spec.MaxHp + maxHpAdd) * hpMult),
                MaxHp = MathF.Round((spec.MaxHp + maxHpAdd) * hpMult),
                Armor = spec.Armor + armorAdd,
                AttackDamage = MathF.Round(spec.AttackDamage * weapMult),
                Disciplines = GameCatalog.GetDefaultDisciplines(type),
                AnimPhase = (float)(_rng.NextDouble() * MathF.PI * 2f)
            };
            Units.Add(unit);
            _unitsById[unit.Id] = unit;
            _unitsIndexCount = Units.Count;
            return unit;
        }

        public BuildingEntity SpawnBuilding(FactionId faction, BuildingType type, Int2 tileOrigin, bool constructed)
        {
            BuildingSpec spec = GameCatalog.GetBuilding(type);
            Vec2 center = new(
                (tileOrigin.X + spec.WidthTiles * 0.5f) * WorldMap.TileSize,
                (tileOrigin.Y + spec.HeightTiles * 0.5f) * WorldMap.TileSize
            );
            float rallyOffsetY = faction == FactionId.Player ? -spec.HeightTiles * 0.5f * WorldMap.TileSize - 52f : spec.HeightTiles * 0.5f * WorldMap.TileSize + 52f;
            float rallyOffsetX = faction == FactionId.Player ? spec.WidthTiles * 0.5f * WorldMap.TileSize + 36f : -spec.WidthTiles * 0.5f * WorldMap.TileSize - 36f;

            FactionState bFs = GetFaction(faction);
            float hpMult = (1f + bFs.MasonryUpgradeLevel * 0.25f) * (faction == FactionId.Player ? PlayerHpMult : 1f);
            float tierHpBonus = (type is BuildingType.Keep or BuildingType.Overhive) ? Math.Max(0, bFs.KeepTier - 1) * 260f : 0f;
            float maxHp = MathF.Round(spec.MaxHp * hpMult + tierHpBonus);
            Vec2 rawRally = new(
                Math.Clamp(center.X + rallyOffsetX, 96f, Map.WorldWidth - 96f),
                Math.Clamp(center.Y + rallyOffsetY, 96f, Map.WorldHeight - 96f)
            );
            var b = new BuildingEntity
            {
                Id = _nextId++,
                Faction = faction,
                Type = type,
                TileOrigin = tileOrigin,
                WidthTiles = spec.WidthTiles,
                HeightTiles = spec.HeightTiles,
                Center = center,
                MaxHp = maxHp,
                Hp = constructed ? maxHp : Math.Max(40f, maxHp * 0.2f),
                IsConstructed = constructed,
                BuildProgress = constructed ? spec.BuildTime : 0f,
                RallyPoint = SnapWalkableWorldPos(rawRally, 6)
            };
            Buildings.Add(b);
            _buildingsById[b.Id] = b;
            _buildingsIndexCount = Buildings.Count;
            Map.SetBuildingOccupancy(b.Id, tileOrigin.X, tileOrigin.Y, spec.WidthTiles, spec.HeightTiles);
            b.RallyPoint = SnapWalkableWorldPos(b.RallyPoint, 6);
            // Displace any existing visible ground unit standing inside the new building footprint
            for (int ui = 0; ui < Units.Count; ui++)
            {
                var u = Units[ui];
                if (!u.IsAlive || u.IsHiddenInside || u.Spec.IsFlying) continue;
                var ut = Map.WorldToTile(u.Position);
                if (ut.X >= tileOrigin.X && ut.X < tileOrigin.X + spec.WidthTiles && ut.Y >= tileOrigin.Y && ut.Y < tileOrigin.Y + spec.HeightTiles)
                    u.Position = SnapWalkableWorldPos(u.Position, 8);
            }
            return b;
        }

        public void RefreshPopulation()
        {
            int pAlive = 0, pQueued = 0, pHovels = 0, pCap = 0;
            int eAlive = 0, eQueued = 0, eHovels = 0, eCap = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsSummoned) continue;
                if (u.Faction == FactionId.Player) pAlive++;
                else if (u.Faction == FactionId.Enemy) eAlive++;
            }
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Faction == FactionId.Player)
                {
                    pQueued += b.TrainQueue.Count;
                    if (b.IsConstructed)
                    {
                        pCap += b.Spec.PopBonus;
                        if (b.Type is BuildingType.Keep or BuildingType.Overhive) pCap += (Player.KeepTier - 1) * 3;
                        if (b.Type is BuildingType.Hovel or BuildingType.BroodPit)
                        {
                            pHovels++;
                            if (Player.MasonryUpgradeLevel >= 2) pCap += 2;
                        }
                    }
                }
                else if (b.Faction == FactionId.Enemy)
                {
                    eQueued += b.TrainQueue.Count;
                    if (b.IsConstructed)
                    {
                        eCap += b.Spec.PopBonus;
                        if (b.Type is BuildingType.Keep or BuildingType.Overhive) eCap += (Enemy.KeepTier - 1) * 3;
                        if (b.Type is BuildingType.Hovel or BuildingType.BroodPit)
                        {
                            eHovels++;
                            if (Enemy.MasonryUpgradeLevel >= 2) eCap += 2;
                        }
                    }
                }
            }
            Player.AliveUnits = pAlive; Player.QueuedUnits = pQueued; Player.ConstructedHovels = pHovels;
            Player.PopUsed = pAlive + pQueued; Player.PopCap = Math.Max(6, pCap);
            Enemy.AliveUnits = eAlive; Enemy.QueuedUnits = eQueued; Enemy.ConstructedHovels = eHovels;
            Enemy.PopUsed = eAlive + eQueued; Enemy.PopCap = Math.Max(10, eCap);
        }

        public static bool CanAttackUnit(UnitEntity attacker, UnitEntity target)
        {
            if (!target.Spec.IsFlying) return true;
            if (attacker.Spec.IsSiege) return false; // Ground-only siege engines (Ballista/Trebuchet/Sapper/Lurker/Broodlord) cannot shoot air!
            return attacker.Spec.IsRanged || attacker.Spec.IsFlying;
        }

        // ---- PLAYER COMMAND API ----

        public bool HasBuildingRequirement(FactionId faction, BuildingType type, out string missingReason)
        {
            if (ActiveMissionId > 0 && !IsBuildingUnlockedInCampaign(faction, type))
            {
                missingReason = "Unlocks in a later campaign mission";
                return false;
            }
            var (minKeepTier, reqBldg) = GameCatalog.GetBuildingRequirement(type);
            var fs = GetFaction(faction);
            if (GameCatalog.IsXenoBuilding(type) != (fs.Race == RaceId.XenoHive))
            {
                missingReason = fs.Race == RaceId.XenoHive ? "Iron Crown structure only" : "Xeno Hive structure only";
                return false;
            }
            if (fs.KeepTier < minKeepTier)
            {
                missingReason = $"Upgrade {GameCatalog.GetKeepTierName(1, fs.Race)} to {GameCatalog.GetKeepTierName(minKeepTier, fs.Race)} first";
                return false;
            }
            if (reqBldg.HasValue && GetBuildingOfType(faction, reqBldg.Value, requireConstructed: true) == null)
            {
                missingReason = $"Build {GameCatalog.GetBuilding(reqBldg.Value).Name} first";
                return false;
            }
            missingReason = "";
            return true;
        }

        private int CountUnmorphedOrganicBuildings(FactionId faction)
        {
            int count = 0;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.Faction == faction && b.Spec.IsOrganic && !b.IsConstructed && !b.IsMorphing)
                    count++;
            }
            return count;
        }

        private readonly Dictionary<int, (int BuildingId, float UntilTime)> _workerBlockedBuilding = new();
        private readonly Dictionary<int, (Int2 Tile, float UntilTime)> _workerBlockedTile = new();

        private bool IsWorkerBlockedFromBuilding(int workerId, int buildingId)
            => _workerBlockedBuilding.TryGetValue(workerId, out var e) && e.BuildingId == buildingId && ElapsedTime < e.UntilTime;

        private bool IsWorkerBlockedFromTile(int workerId, Int2 tile)
            => _workerBlockedTile.TryGetValue(workerId, out var e) && e.Tile == tile && ElapsedTime < e.UntilTime;

        private bool HasHostileUnitInBuildingFootprint(FactionId faction, BuildingType type, Int2 tileOrigin, bool checkDetection)
        {
            var spec = GameCatalog.GetBuilding(type);
            float minX = tileOrigin.X * WorldMap.TileSize - 10f;
            float minY = tileOrigin.Y * WorldMap.TileSize - 10f;
            float maxX = (tileOrigin.X + spec.WidthTiles) * WorldMap.TileSize + 10f;
            float maxY = (tileOrigin.Y + spec.HeightTiles) * WorldMap.TileSize + 10f;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Spec.IsFlying || !AreHostile(faction, u.Faction)) continue;
                if (checkDetection && !IsUnitDetected(u, faction)) continue;
                if (u.Position.X >= minX && u.Position.X <= maxX && u.Position.Y >= minY && u.Position.Y <= maxY)
                    return true;
            }
            return false;
        }

        private bool IsFootprintUnexplored(BuildingType type, Int2 tileOrigin)
        {
            if ((Mutators & BattleMutator.FoglessWar) != 0) return false;
            var spec = GameCatalog.GetBuilding(type);
            for (int dy = 0; dy < spec.HeightTiles; dy++)
                for (int dx = 0; dx < spec.WidthTiles; dx++)
                {
                    int tx = tileOrigin.X + dx, ty = tileOrigin.Y + dy;
                    if (!Map.InBounds(tx, ty)) return true;
                    if (Map.GetFog(tx, ty) == FogState.Unexplored) return true;
                }
            return false;
        }

        private bool HasMapObjectiveInBuildingFootprint(BuildingType type, Int2 tileOrigin, out string reason)
        {
            reason = "";
            BuildingSpec spec = GameCatalog.GetBuilding(type);
            float minX = tileOrigin.X * WorldMap.TileSize - 24f;
            float minY = tileOrigin.Y * WorldMap.TileSize - 24f;
            float maxX = (tileOrigin.X + spec.WidthTiles) * WorldMap.TileSize + 24f;
            float maxY = (tileOrigin.Y + spec.HeightTiles) * WorldMap.TileSize + 24f;
            for (int i = 0; i < Shrines.Count; i++)
            {
                var p = Shrines[i].Position;
                if (p.X >= minX && p.X <= maxX && p.Y >= minY && p.Y <= maxY)
                { reason = "Blocked by Shrine/Merchant"; return true; }
            }
            for (int i = 0; i < ControlBeacons.Count; i++)
            {
                var p = ControlBeacons[i].Position;
                if (p.X >= minX && p.X <= maxX && p.Y >= minY && p.Y <= maxY)
                { reason = "Blocked by Starwarden Relay"; return true; }
            }
            for (int i = 0; i < RelicDrops.Count; i++)
            {
                if (RelicDrops[i].Collected) continue;
                var p = RelicDrops[i].Position;
                if (p.X >= minX && p.X <= maxX && p.Y >= minY && p.Y <= maxY)
                { reason = "Blocked by uncollected Relic"; return true; }
            }
            return false;
        }

        public bool CheckPlaceBuilding(FactionId faction, BuildingType type, Int2 tileOrigin, out string reason)
        {
            reason = "";
            FactionState fs = GetFaction(faction);
            if (!IsBuildingUnlockedInCampaign(faction, type)) { reason = "Locked in this mission"; return false; }
            if (!HasBuildingRequirement(faction, type, out string reqMsg)) { reason = reqMsg; return false; }
            BuildingSpec spec = GameCatalog.GetBuilding(type);
            if (fs.Timber < spec.CostTimber) { reason = $"Need +{spec.CostTimber - fs.Timber} Timber"; return false; }
            if (fs.Ore < spec.CostOre) { reason = $"Need +{spec.CostOre - fs.Ore} Ore"; return false; }
            if (spec.IsOrganic && CountWorkers(faction) <= CountUnmorphedOrganicBuildings(faction)) { reason = "Need a Drone to morph"; return false; }
            if (IsFootprintUnexplored(type, tileOrigin)) { reason = "Explore area first"; return false; }
            if (HasHostileUnitInBuildingFootprint(faction, type, tileOrigin, checkDetection: true)) { reason = "Blocked by enemy unit"; return false; }
            if (HasMapObjectiveInBuildingFootprint(type, tileOrigin, out reason)) return false;
            return Map.CheckCanPlaceBuilding(type, tileOrigin.X, tileOrigin.Y, out reason);
        }

        public bool PlaceBuilding(FactionId faction, BuildingType type, Int2 tileOrigin, out BuildingEntity? created, bool ignoreDependencies = false)
        {
            created = null;
            if (!ignoreDependencies && !HasBuildingRequirement(faction, type, out _)) return false;
            BuildingSpec spec = GameCatalog.GetBuilding(type);
            FactionState fs = GetFaction(faction);
            if (fs.Timber < spec.CostTimber || fs.Ore < spec.CostOre) return false;
            if (spec.IsOrganic && CountWorkers(faction) <= CountUnmorphedOrganicBuildings(faction)) return false;
            if (faction == FactionId.Player && !ignoreDependencies && IsFootprintUnexplored(type, tileOrigin)) return false;
            if (HasHostileUnitInBuildingFootprint(faction, type, tileOrigin, checkDetection: false)) return false;
            if (HasMapObjectiveInBuildingFootprint(type, tileOrigin, out _)) return false;
            if (!Map.CanPlaceBuilding(type, tileOrigin.X, tileOrigin.Y)) return false;

            fs.Timber -= spec.CostTimber;
            fs.Ore -= spec.CostOre;
            created = SpawnBuilding(faction, type, tileOrigin, false);
            RefreshPopulation();

            var builder = FindAvailableWorker(faction, created.Center, preferBuilders: true);
            if (builder != null)
            {
                ClearTransientOrders(builder);
                builder.TargetTile = null;
                builder.TargetUnitId = -1;
                builder.TargetBuildingId = created.Id;
                builder.State = UnitState.Building;
                AssignPath(builder, NearestPointAroundBuilding(created, builder.Position));
            }
            return true;
        }

        public bool QueuePeasant(int keepId)
        {
            var keep = GetBuilding(keepId);
            if (keep == null || !keep.IsAlive || !keep.IsConstructed) return false;
            if (keep.Type == BuildingType.Overhive) return QueueBuildingUnit(keep.Id, UnitType.Drone);
            return keep.Type == BuildingType.Keep && TryEnqueuePeasant(keep);
        }

        public bool QueuePeasantAtAnyKeep(FactionId faction)
        {
            var bt = GetFaction(faction).Race == RaceId.XenoHive ? BuildingType.Overhive : BuildingType.Keep;
            var keep = GetLeastBusyQueueBuilding(faction, bt) ?? GetKeep(faction);
            if (keep == null) return false;
            return keep.Type == BuildingType.Overhive
                ? QueueBuildingUnit(keep.Id, UnitType.Drone)
                : TryEnqueuePeasant(keep);
        }

        private bool TryEnqueuePeasant(BuildingEntity keep) =>
            QueueBuildingUnit(keep.Id, keep.Type == BuildingType.Overhive ? UnitType.Drone : UnitType.Peasant);

        public bool QueueXenoUnit(FactionId faction, UnitType unitType)
        {
            var bType = GameCatalog.GetUnit(unitType).TrainedAt;
            if (!bType.HasValue) return false;
            var host = GetLeastBusyQueueBuilding(faction, bType.Value);
            if (unitType == UnitType.VoidStinger)
            {
                var spire = GetLeastBusyQueueBuilding(faction, BuildingType.BioSpire);
                if (spire != null && (host == null || spire.TrainQueue.Count < host.TrainQueue.Count))
                    host = spire;
            }
            return host != null && QueueBuildingUnit(host.Id, unitType);
        }

        public bool QueueBuildingUnit(int buildingId, UnitType unitType)
        {
            var b = GetBuilding(buildingId);
            if (b == null || !b.IsAlive || !b.IsConstructed) return false;
            if (!IsUnitUnlockedInCampaign(b.Faction, unitType)) return false;
            bool validPair = (b.Type == BuildingType.Keep && unitType == UnitType.Peasant)
                || (b.Type == BuildingType.Barracks && unitType == UnitType.RoyalGuard && GetFaction(b.Faction).KeepTier >= 2)
                || (b.Type == BuildingType.Blacksmith && unitType == UnitType.Ballista)
                || (b.Type == BuildingType.SiegeWorkshop && (unitType == UnitType.Ballista || unitType == UnitType.Sapper || unitType == UnitType.Catapult))
                || (b.Type == BuildingType.Stables && unitType == UnitType.GryphonRider && GetFaction(b.Faction).KeepTier >= 2)
                || (b.Type == BuildingType.DragonRoost && unitType == UnitType.Dragon)
                || (b.Type == BuildingType.Overhive && (unitType == UnitType.Drone || (unitType == UnitType.Cerebrate && GetFaction(b.Faction).KeepTier >= 2)))
                || (b.Type == BuildingType.SpawningPool && (unitType == UnitType.Scytheling || unitType == UnitType.BileBomber || (unitType is UnitType.Ravager or UnitType.VoidStinger && GetFaction(b.Faction).KeepTier >= 2)))
                || (b.Type == BuildingType.SporeNest && (unitType == UnitType.AcidSpitter || (unitType is UnitType.SporeLurker or UnitType.PlasmaMantis && GetFaction(b.Faction).KeepTier >= 2)))
                || (b.Type == BuildingType.ChitinFoundry && (unitType == UnitType.CarapaceCharger || (unitType == UnitType.ArtilleryBeetle && GetFaction(b.Faction).KeepTier >= 2)))
                || (b.Type == BuildingType.BioSpire && (unitType == UnitType.Mutalisk || unitType == UnitType.WraithScreecher || unitType == UnitType.VoidStinger))
                || (b.Type == BuildingType.AbyssalDen && (unitType == UnitType.BroodQueen || unitType == UnitType.HiveLeviathan || unitType == UnitType.Broodlord));
            if (!validPair) return false;

            RefreshPopulation();
            FactionState fs = GetFaction(b.Faction);
            UnitSpec spec = GameCatalog.GetUnit(unitType);
            if (b.TrainQueue.Count >= GameCatalog.MaxKeepQueue || fs.PopUsed >= fs.PopCap) return false;
            if (fs.Ore < spec.TrainCostOre || fs.Timber < spec.TrainCostTimber) return false;
            fs.Ore -= spec.TrainCostOre;
            fs.Timber -= spec.TrainCostTimber;
            b.TrainQueue.Add(unitType);
            if (b.TrainQueue.Count == 1)
            {
                float trainTime = ComputeNextTrainTime(fs, unitType);
                b.CurrentTrainTotal = trainTime;
                b.CurrentTrainTimer = trainTime;
            }
            RefreshPopulation();
            return true;
        }

        private float ComputeNextTrainTime(FactionState fs, UnitType unitType)
        {
            UnitSpec spec = GameCatalog.GetUnit(unitType);
            float trainTime = spec.TrainTime;
            if (fs.Doctrine == CommanderDoctrine.SkyAndSiege && (spec.IsSiege || spec.IsFlying)) trainTime *= 0.85f;
            if (spec.IsXeno)
            {
                BuildingEntity? ov = null;
                for (int i = 0; i < Buildings.Count; i++)
                {
                    var b = Buildings[i];
                    if (!b.IsAlive || !b.IsConstructed || b.Faction != fs.Id || b.Type != BuildingType.Overhive || b.LarvaCharges <= 0) continue;
                    if (ov == null || b.LarvaCharges > ov.LarvaCharges) ov = b;
                }
                if (ov != null)
                {
                    ov.LarvaCharges--;
                    trainTime *= 0.50f; // Larva hatch charge cuts Xeno spawn time in half!
                }
            }
            return trainTime;
        }

        private void RefundLarvaChargeIfBoosted(FactionState fs, UnitSpec spec, float trainTotal)
        {
            if (!spec.IsXeno) return;
            float baseTime = spec.TrainTime * (fs.Doctrine == CommanderDoctrine.SkyAndSiege && (spec.IsSiege || spec.IsFlying) ? 0.85f : 1f);
            if (trainTotal >= baseTime * 0.75f) return;
            BuildingEntity? ov = null;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var hb = Buildings[i];
                if (!hb.IsAlive || !hb.IsConstructed || hb.Faction != fs.Id || hb.Type != BuildingType.Overhive || hb.LarvaCharges >= 4) continue;
                if (ov == null || hb.LarvaCharges < ov.LarvaCharges) ov = hb;
            }
            if (ov != null) ov.LarvaCharges++;
        }

        public bool IsOnFriendlyCreep(FactionId faction, Vec2 pos)
        {
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive || !b.IsConstructed || b.Faction != faction || !b.Spec.IsOrganic) continue;
                float r = b.Type == BuildingType.Overhive ? 225f : 145f;
                if (Vec2.DistanceSquared(pos, b.Center) <= r * r) return true;
            }
            for (int i = 0; i < CreepNodes.Count; i++)
            {
                var cn = CreepNodes[i];
                if (!cn.IsAlive || cn.Faction != faction) continue;
                if (Vec2.DistanceSquared(pos, cn.Position) <= cn.CreepRadius * cn.CreepRadius) return true;
            }
            return false;
        }

        public int TriggerCallToArms(FactionId faction)
        {
            var fs = GetFaction(faction);
            if (fs.Race != RaceId.IronCrown || fs.CallToArmsCooldown > 0.05f) return 0;
            BuildingEntity? keep = null;
            for (int bi = 0; bi < Buildings.Count; bi++)
            {
                var kb = Buildings[bi];
                if (kb.IsAlive && kb.IsConstructed && kb.Faction == faction && kb.Type == BuildingType.Keep)
                {
                    if (keep == null || kb.HpRatio < keep.HpRatio) keep = kb;
                }
            }
            if (keep == null) return 0;

            int armed = 0;
            float r2 = 480f * 480f;
            Vec2 defendPt = FindNearestHostileUnit(faction, keep.Center, 480f)?.Position ?? keep.Center;
            var candPeasants = new List<(UnitEntity Unit, float DistSq)>();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Faction != faction || u.Type != UnitType.Peasant || u.IsHero || u.IsMilitia) continue;
                if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) continue;
                float bestKeepD2 = float.MaxValue;
                for (int bi = 0; bi < Buildings.Count; bi++)
                {
                    var kb = Buildings[bi];
                    if (kb.IsAlive && kb.IsConstructed && kb.Faction == faction && kb.Type == BuildingType.Keep)
                    {
                        float d2 = Vec2.DistanceSquared(u.Position, kb.Center);
                        if (d2 <= r2)
                        {
                            // Prioritize peasants closest to the threatened/lowest-HP keep
                            float prioD2 = kb.Id == keep.Id ? d2 * 0.25f : d2;
                            if (prioD2 < bestKeepD2) bestKeepD2 = prioD2;
                        }
                    }
                }
                if (bestKeepD2 < float.MaxValue) candPeasants.Add((u, bestKeepD2));
            }
            candPeasants.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
            for (int ci = 0; ci < candPeasants.Count && armed < 8; ci++)
            {
                var u = candPeasants[ci].Unit;
                u.MilitiaTimer = 35f;
                u.MaxHp += 40f;
                u.Hp = Math.Min(u.MaxHp, u.Hp + 40f);
                u.AttackDamage = MathF.Max(u.AttackDamage, 13f);
                u.Armor += 2f;
                u.TargetTile = null;
                u.TargetBuildingId = -1;
                ClearTransientOrders(u);
                u.AttackMoveTarget = defendPt;
                u.ManualGuardPos = keep.Center;
                u.State = UnitState.Moving;
                AssignPath(u, defendPt);
                armed++;
            }
            if (armed == 0) return 0;
            fs.CallToArmsCooldown = fs.Doctrine == CommanderDoctrine.IronVanguard ? 56.25f : 75f;
            Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, keep.Center, faction, 160f, "CALL_TO_ARMS!"));
            Events.Add(new SimEvent(SimEventKind.OrderIssued, keep.Center, faction, armed, $"CALL TO ARMS! ({armed} Militia)"));
            return armed;
        }

        public int IssueRepairAll(FactionId faction)
        {
            var fs = GetFaction(faction);
            if (fs.Race != RaceId.IronCrown) return 0;

            var damagedList = new List<BuildingEntity>();
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive || !b.IsConstructed || b.Faction != faction || b.HpRatio >= 0.999f) continue;
                damagedList.Add(b);
            }
            if (damagedList.Count == 0) return 0;
            damagedList.Sort((a, b) => a.HpRatio.CompareTo(b.HpRatio));

            for (int di = 0; di < damagedList.Count; di++)
            {
                var damaged = damagedList[di];
                int alreadyAssigned = 0;
                for (int i = 0; i < Units.Count; i++)
                {
                    var u = Units[i];
                    if (u.IsAlive && !u.IsHiddenInside && !u.IsMilitia && u.Faction == faction && u.IsWorker
                        && u.State == UnitState.Building && u.TargetBuildingId == damaged.Id)
                        alreadyAssigned++;
                }
                int needed = 2 - alreadyAssigned;
                if (needed <= 0) continue;

                var freshCandidates = new List<(UnitEntity Unit, float DistSq)>();
                var fallbackCandidates = new List<(UnitEntity Unit, float DistSq)>();
                for (int i = 0; i < Units.Count; i++)
                {
                    var u = Units[i];
                    if (!u.IsAlive || u.IsHiddenInside || u.IsMilitia || u.Faction != faction || !u.IsWorker) continue;
                    if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) continue;
                    if (u.State == UnitState.Building && u.TargetBuildingId == damaged.Id) continue;
                    float d2 = Vec2.DistanceSquared(u.Position, damaged.Center);
                    bool repairingOtherDamaged = false;
                    if (u.State == UnitState.Building && u.TargetBuildingId >= 0)
                    {
                        var tb = GetBuilding(u.TargetBuildingId);
                        if (tb != null && tb.IsAlive && tb.IsConstructed && tb.Faction == faction && tb.HpRatio < 0.999f)
                            repairingOtherDamaged = true;
                    }
                    if (repairingOtherDamaged) fallbackCandidates.Add((u, d2));
                    else freshCandidates.Add((u, d2));
                }
                freshCandidates.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
                fallbackCandidates.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));

                int sent = 0;
                for (int i = 0; i < freshCandidates.Count && sent < needed; i++)
                {
                    var rw = freshCandidates[i].Unit;
                    ClearTransientOrders(rw);
                    rw.TargetTile = null;
                    rw.TargetUnitId = -1;
                    rw.TargetBuildingId = damaged.Id;
                    rw.State = UnitState.Building;
                    AssignPath(rw, NearestPointAroundBuilding(damaged, rw.Position));
                    sent++;
                }
                for (int i = 0; i < fallbackCandidates.Count && sent < needed; i++)
                {
                    var rw = fallbackCandidates[i].Unit;
                    ClearTransientOrders(rw);
                    rw.TargetTile = null;
                    rw.TargetUnitId = -1;
                    rw.TargetBuildingId = damaged.Id;
                    rw.State = UnitState.Building;
                    AssignPath(rw, NearestPointAroundBuilding(damaged, rw.Position));
                    sent++;
                }
                if (sent > 0)
                {
                    Events.Add(new SimEvent(SimEventKind.OrderIssued, damaged.Center, faction, sent, $"Repairing {damaged.Spec.ShortName} ({sent})"));
                    return sent;
                }
            }

            // Fallback: every damaged building already has 2+ assigned repairers — reinforce the most critical structure on explicit re-issue
            var critical = damagedList[0];
            var reinforceCandidates = new List<(UnitEntity Unit, float DistSq)>();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.IsMilitia || u.Faction != faction || !u.IsWorker) continue;
                if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) continue;
                reinforceCandidates.Add((u, Vec2.DistanceSquared(u.Position, critical.Center)));
            }
            reinforceCandidates.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
            int reinforced = 0;
            for (int i = 0; i < reinforceCandidates.Count && reinforced < 2; i++)
            {
                var rw = reinforceCandidates[i].Unit;
                ClearTransientOrders(rw);
                rw.TargetTile = null;
                rw.TargetUnitId = -1;
                rw.TargetBuildingId = critical.Id;
                rw.State = UnitState.Building;
                AssignPath(rw, NearestPointAroundBuilding(critical, rw.Position));
                reinforced++;
            }
            if (reinforced > 0)
                Events.Add(new SimEvent(SimEventKind.OrderIssued, critical.Center, faction, reinforced, $"Repairing {critical.Spec.ShortName} ({reinforced})"));
            return reinforced;
        }

        public bool OrderPlantCreepNode(int unitId)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.IsHiddenInside || u.Type != UnitType.BroodQueen || u.CreepNodeCooldown > 0.05f) return false;
            int count = 0;
            int oldestIdx = -1;
            int oldestId = int.MaxValue;
            for (int i = 0; i < CreepNodes.Count; i++)
            {
                var cn = CreepNodes[i];
                if (!cn.IsAlive || cn.Faction != u.Faction) continue;
                count++;
                if (cn.Id < oldestId) { oldestId = cn.Id; oldestIdx = i; }
            }
            if (count >= 6 && oldestIdx >= 0) CreepNodes.RemoveAt(oldestIdx);

            CreepNodes.Add(new CreepNodeEntity
            {
                Id = _nextId++,
                Faction = u.Faction,
                Position = u.Position,
                Hp = 220f,
                MaxHp = 220f,
                CreepRadius = 195f,
                VisionTiles = 6f,
                PulsePhase = (float)_rng.NextDouble() * 6.28f
            });
            u.CreepNodeCooldown = 22f;
            u.CastAnimTimer = 0.45f;
            Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 96f, "CREEP_NODE!"));
            Events.Add(new SimEvent(SimEventKind.OrderIssued, u.Position, u.Faction, 0f, "Bio-Creep Node planted!"));
            UpdateFogOfWar();
            return true;
        }

        private int CountWorkersTargetingTile(FactionId faction, Int2 tile, int excludeUnitId = -1)
        {
            int c = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var w = Units[i];
                if (w.Id != excludeUnitId && w.IsAlive && w.Faction == faction && w.IsWorker && w.TargetTile.HasValue && w.TargetTile.Value.X == tile.X && w.TargetTile.Value.Y == tile.Y)
                    c++;
            }
            return c;
        }

        private CreepNodeEntity? FindNearestHostileCreepNode(FactionId myFaction, Vec2 origin, float radius)
        {
            CreepNodeEntity? best = null;
            float bestD2 = radius * radius;
            for (int i = 0; i < CreepNodes.Count; i++)
            {
                var cn = CreepNodes[i];
                if (!cn.IsAlive || !AreHostile(myFaction, cn.Faction)) continue;
                float d2 = Vec2.DistanceSquared(origin, cn.Position);
                if (d2 <= bestD2) { bestD2 = d2; best = cn; }
            }
            return best;
        }

        private void CheckResourceExhaustionAlert(FactionId faction, Int2 depletedTile, TileKind kind)
        {
            if (faction is not (FactionId.Player or FactionId.Enemy)) return;
            int fi = AlertIdx(faction);
            if (_exhaustionAlertCooldown[fi] > 0f) return;
            int remaining = 0;
            for (int dy = -7; dy <= 7; dy++)
            {
                for (int dx = -7; dx <= 7; dx++)
                {
                    int nx = depletedTile.X + dx, ny = depletedTile.Y + dy;
                    if (!Map.InBounds(nx, ny)) continue;
                    if (Map.GetTile(nx, ny) == kind && Map.GetResource(nx, ny) > 0) remaining++;
                }
            }
            if (remaining >= 2) return;
            _exhaustionAlertCooldown[fi] = 12f;
            Vec2 pos = Map.TileToWorldCenter(depletedTile.X, depletedTile.Y);
            TriggerAlert(pos, AlertCategory.Workers, faction);
            Events.Add(new SimEvent(SimEventKind.OrderIssued, pos, faction, 0f,
                kind == TileKind.OreVein ? "ORE_DEPLETED" : "TIMBER_DEPLETED"));
        }

        private static void ClearTransientOrders(UnitEntity u)
        {
            u.ManualMoveTarget = null;
            u.ManualGuardPos = null;
            u.AttackMoveTarget = null;
            u.AttackGroundTarget = null;
            u.HoldManualPosition = false;
            u.IsPatrolling = false;
            u.PatrolAnchorA = null;
            u.PatrolAnchorB = null;
            u.WaypointQueue.Clear();
        }

        public bool ToggleBurrow(int unitId)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.IsHiddenInside || u.Type != UnitType.SporeLurker) return false;
            u.IsBurrowed = !u.IsBurrowed;
            u.Path.Clear();
            ClearTransientOrders(u);
            u.TargetUnitId = -1;
            u.TargetBuildingId = -1;
            u.Velocity = Vec2.Zero;
            if (u.IsBurrowed) u.State = UnitState.Idle;
            Events.Add(new SimEvent(SimEventKind.OrderIssued, u.Position, u.Faction, 0f, u.IsBurrowed ? "XENO_BURROW" : "XENO_UNBURROW"));
            return true;
        }

        public bool CancelTrainQueueItem(int buildingId, int queueIndex = -1)
        {
            var b = GetBuilding(buildingId);
            if (b == null || !b.IsAlive || b.TrainQueue.Count == 0) return false;
            int idx = queueIndex < 0 ? b.TrainQueue.Count - 1 : queueIndex;
            if (idx < 0 || idx >= b.TrainQueue.Count) return false;

            UnitType removed = b.TrainQueue[idx];
            b.TrainQueue.RemoveAt(idx);
            FactionState fs = GetFaction(b.Faction);
            UnitSpec spec = GameCatalog.GetUnit(removed);
            fs.Ore += spec.TrainCostOre;
            fs.Timber += spec.TrainCostTimber;

            if (idx == 0)
            {
                RefundLarvaChargeIfBoosted(fs, spec, b.CurrentTrainTotal);
                if (b.TrainQueue.Count > 0)
                {
                    float nextTime = ComputeNextTrainTime(fs, b.TrainQueue[0]);
                    b.CurrentTrainTotal = nextTime;
                    b.CurrentTrainTimer = nextTime;
                }
                else
                {
                    b.CurrentTrainTotal = 0f;
                    b.CurrentTrainTimer = 0f;
                }
            }
            RefreshPopulation();
            Events.Add(new SimEvent(SimEventKind.OrderIssued, b.Center, b.Faction, 0f, "CANCEL_QUEUE"));
            return true;
        }

        public bool CancelDojoTrainee(int buildingId, int unitId)
        {
            var b = GetBuilding(buildingId);
            if (b == null || !b.IsAlive) return false;
            if (!b.ActiveTraineeIds.Remove(unitId)) return false;
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive) return false;
            if (u.TrainingTargetType.HasValue)
            {
                var fs = GetFaction(u.Faction);
                var targetSpec = GameCatalog.GetUnit(u.TrainingTargetType.Value);
                fs.Ore += targetSpec.TrainCostOre;
                fs.Timber += targetSpec.TrainCostTimber;
            }
            bool wasInside = u.State == UnitState.TrainingInside;
            u.TrainingBuildingId = -1;
            u.TrainingTargetType = null;
            u.TrainingTimer = 0f;
            u.TrainingTotalTime = 0f;
            u.State = UnitState.Idle;
            u.Velocity = Vec2.Zero;
            u.Path.Clear();
            if (wasInside)
            {
                Vec2 doorPt = NearestPointAroundBuilding(b, b.RallyPoint);
                Int2 doorTile = Map.WorldToTile(doorPt);
                if (!Map.IsWalkable(doorTile.X, doorTile.Y)) doorTile = Map.FindNearestWalkableTile(doorTile.X, doorTile.Y, 6);
                u.Position = Map.TileToWorldCenter(doorTile.X, doorTile.Y);
            }
            u.LastProgressPos = u.Position;
            RefreshPopulation();
            Events.Add(new SimEvent(SimEventKind.OrderIssued, b.Center, b.Faction, 0f, "CANCEL_DOJO"));
            return true;
        }

        public bool QueueBallista(FactionId faction)
        {
            var foundry = GetLeastBusyQueueBuilding(faction, BuildingType.SiegeWorkshop);
            if (foundry != null && QueueBuildingUnit(foundry.Id, UnitType.Ballista)) return true;
            var forge = GetLeastBusyQueueBuilding(faction, BuildingType.Blacksmith);
            return forge != null && QueueBuildingUnit(forge.Id, UnitType.Ballista);
        }

        public bool QueueSapper(FactionId faction)
        {
            var foundry = GetLeastBusyQueueBuilding(faction, BuildingType.SiegeWorkshop);
            return foundry != null && QueueBuildingUnit(foundry.Id, UnitType.Sapper);
        }

        public bool QueueCatapult(FactionId faction)
        {
            var foundry = GetLeastBusyQueueBuilding(faction, BuildingType.SiegeWorkshop);
            return foundry != null && QueueBuildingUnit(foundry.Id, UnitType.Catapult);
        }

        public bool QueueGryphon(FactionId faction)
        {
            if (GetFaction(faction).KeepTier < 2) return false;
            var stables = GetLeastBusyQueueBuilding(faction, BuildingType.Stables);
            return stables != null && QueueBuildingUnit(stables.Id, UnitType.GryphonRider);
        }

        public bool QueueDragon(FactionId faction)
        {
            var roost = GetLeastBusyQueueBuilding(faction, BuildingType.DragonRoost);
            return roost != null && QueueBuildingUnit(roost.Id, UnitType.Dragon);
        }

        private BuildingEntity? GetLeastBusyQueueBuilding(FactionId faction, BuildingType type)
        {
            BuildingEntity? best = null;
            int minQ = int.MaxValue;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.IsConstructed && b.Faction == faction && b.Type == type && b.TrainQueue.Count < minQ)
                {
                    minQ = b.TrainQueue.Count;
                    best = b;
                }
            }
            return best;
        }

        public bool ToggleAutoTrain(int keepId)
        {
            var keep = GetBuilding(keepId);
            if (keep == null || !keep.IsAlive || !keep.IsConstructed || keep.Type is not (BuildingType.Keep or BuildingType.Overhive)) return false;
            keep.AutoTrainPeasants = !keep.AutoTrainPeasants;
            return keep.AutoTrainPeasants;
        }

        public bool OrderEvolveUnit(int buildingId)
        {
            var b = GetBuilding(buildingId);
            if (b == null || !b.IsAlive || !b.IsConstructed || !b.Spec.EvolvesTo.HasValue) return false;
            UnitType targetType = b.Spec.EvolvesTo.Value;
            return DispatchTrainee(b, targetType, UnitType.Peasant);
        }

        private static bool IsWorkerEligibleForDojo(UnitEntity u, FactionState fs, int tCount, int oCount, int bCount, bool anyBuildWork)
        {
            if (!u.IsAlive || !u.IsWorker || u.IsMilitia || u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside)
                return false;
            if (u.State == UnitState.Idle || u.AssignedDuty == WorkerDuty.Auto) return true;
            if (u.AssignedDuty == WorkerDuty.GatherTimber && tCount > fs.DesiredTimberWorkers) return true;
            if (u.AssignedDuty == WorkerDuty.MineOre && oCount > fs.DesiredOreWorkers) return true;
            if (u.AssignedDuty == WorkerDuty.BuildAndRepair && bCount > (anyBuildWork ? fs.DesiredBuilderWorkers : 0)) return true;
            return false;
        }

        public int CountAvailableWorkersForDojo(FactionId faction)
        {
            FactionState fs = GetFaction(faction);
            bool anyBuildWork = FindBuildingNeedingWork(faction, GetKeep(faction)?.Center ?? Vec2.Zero) != null;
            int idleOrAuto = 0, tBusy = 0, oBusy = 0, bBusy = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.Faction != faction || !u.IsWorker || u.IsMilitia) continue;
                if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) continue;
                if (u.State == UnitState.Idle || u.AssignedDuty == WorkerDuty.Auto) { idleOrAuto++; continue; }
                if (u.AssignedDuty == WorkerDuty.GatherTimber) tBusy++;
                else if (u.AssignedDuty == WorkerDuty.MineOre) oBusy++;
                else if (u.AssignedDuty == WorkerDuty.BuildAndRepair) bBusy++;
            }
            int surplusT = Math.Max(0, tBusy - fs.DesiredTimberWorkers);
            int surplusO = Math.Max(0, oBusy - fs.DesiredOreWorkers);
            int surplusB = Math.Max(0, bBusy - (anyBuildWork ? fs.DesiredBuilderWorkers : 0));
            return idleOrAuto + surplusT + surplusO + surplusB;
        }

        private UnitEntity? FindAvailableWorkerForDojo(FactionId faction, Vec2 targetPos)
        {
            FactionState fs = GetFaction(faction);
            bool anyBuildWork = FindBuildingNeedingWork(faction, GetKeep(faction)?.Center ?? Vec2.Zero) != null;
            int tBusy = 0, oBusy = 0, bBusy = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.Faction != faction || !u.IsWorker || u.IsMilitia) continue;
                if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) continue;
                if (u.State == UnitState.Idle || u.AssignedDuty == WorkerDuty.Auto) continue;
                if (u.AssignedDuty == WorkerDuty.GatherTimber) tBusy++;
                else if (u.AssignedDuty == WorkerDuty.MineOre) oBusy++;
                else if (u.AssignedDuty == WorkerDuty.BuildAndRepair) bBusy++;
            }
            UnitEntity? best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Faction != faction || !IsWorkerEligibleForDojo(u, fs, tBusy, oBusy, bBusy, anyBuildWork)) continue;
                float bias = u.State == UnitState.Idle ? -600f : (u.AssignedDuty == WorkerDuty.Auto ? -400f : -120f);
                float cargoPenalty = u.CarriedAmount > 0 ? 260f : 0f;
                float score = Vec2.Distance(u.Position, targetPos) + bias + cargoPenalty;
                if (score < bestScore) { bestScore = score; best = u; }
            }
            return best;
        }

        public bool OrderEvolveByBuildingType(FactionId faction, BuildingType buildingType) =>
            OrderEvolveByBuildingType(faction, buildingType, out _, out _);

        public bool OrderEvolveByBuildingType(FactionId faction, BuildingType buildingType, out UnitEntity? dispatchedPeasant, out BuildingEntity? dojo)
        {
            dispatchedPeasant = null;
            dojo = null;
            BuildingEntity? best = null;
            int minQueue = int.MaxValue;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.IsConstructed && b.Faction == faction && b.Type == buildingType && b.ActiveTraineeIds.Count < minQueue)
                {
                    minQueue = b.ActiveTraineeIds.Count;
                    best = b;
                }
            }
            if (best == null || !best.Spec.EvolvesTo.HasValue) return false;
            UnitType targetType = best.Spec.EvolvesTo.Value;
            UnitSpec targetSpec = GameCatalog.GetUnit(targetType);
            FactionState fs = GetFaction(faction);
            if (fs.Ore < targetSpec.TrainCostOre || fs.Timber < targetSpec.TrainCostTimber) return false;
            if (best.ActiveTraineeIds.Count >= GameCatalog.MaxDojoQueue) return false;
            UnitEntity? trainee = FindAvailableWorkerForDojo(faction, best.Center);
            if (trainee == null) return false;
            if (SendUnitToBuilding(trainee.Id, best.Id))
            {
                dispatchedPeasant = trainee;
                dojo = best;
                return true;
            }
            return false;
        }

        // Direct Dojo Sending (any specific unit -> Barracks / Archery / Sanctum / Stables)
        public bool CanSendUnitToBuilding(int unitId, int buildingId, out UnitType resultingType)
        {
            resultingType = UnitType.Peasant;
            var u = GetUnit(unitId);
            var b = GetBuilding(buildingId);
            if (u == null || !u.IsAlive || u.IsHero || u.IsSummoned || u.IsMilitia) return false;
            if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) return false;
            if (b == null || !b.IsAlive || !b.IsConstructed || b.Faction != u.Faction) return false;
            if (b.ActiveTraineeIds.Count >= GameCatalog.MaxDojoQueue) return false;

            if (b.Type == BuildingType.Stables)
            {
                if (!GameCatalog.CanMountAtStables(u)) return false;
                var mounted = GameCatalog.ResolveMountedType(u.Type);
                if (!mounted.HasValue) return false;
                resultingType = mounted.Value;
                return IsUnitUnlockedInCampaign(u.Faction, resultingType);
            }

            if (b.Type == BuildingType.Blacksmith)
            {
                if (!GameCatalog.CanForgeSpecialize(u)) return false;
                var specType = GameCatalog.ResolveForgeSpecialist(u.Type);
                if (!specType.HasValue) return false;
                resultingType = specType.Value;
                return IsUnitUnlockedInCampaign(u.Faction, resultingType);
            }

            if (u.Spec.IsMounted || u.Spec.IsFlying || u.Spec.IsSiege
                || u.Type is UnitType.Berserker or UnitType.Crossbowman or UnitType.Warlock or UnitType.RoyalGuard) return false;
            TrainingDiscipline disc = GameCatalog.GetBuildingDiscipline(b.Type);
            if (disc == TrainingDiscipline.None) return false;
            if ((u.Disciplines & disc) != 0) return false; // already mastered this dojo's art

            resultingType = GameCatalog.ResolveUnitTypeForDisciplines(u.Disciplines | disc);
            return resultingType != u.Type && IsUnitUnlockedInCampaign(u.Faction, resultingType);
        }

        public bool OrderMountCavalry(FactionId faction, UnitType targetMountedType) =>
            OrderMountCavalry(faction, targetMountedType, -1, out _, out _);

        public bool OrderMountCavalry(FactionId faction, UnitType targetMountedType, int preferredUnitId, out UnitEntity? dispatchedUnit, out BuildingEntity? stables)
        {
            dispatchedUnit = null;
            stables = GetLeastBusyBuilding(faction, BuildingType.Stables);
            if (stables == null || stables.ActiveTraineeIds.Count >= GameCatalog.MaxDojoQueue) return false;

            UnitSpec spec = GameCatalog.GetUnit(targetMountedType);
            if (!spec.IsMounted) return false;
            FactionState fs = GetFaction(faction);
            if (fs.Ore < spec.TrainCostOre || fs.Timber < spec.TrainCostTimber) return false;

            if (preferredUnitId >= 0)
            {
                var pref = GetUnit(preferredUnitId);
                if (pref != null && pref.Faction == faction && !pref.IsHiddenInside && pref.State != UnitState.EnteringTraining
                    && GameCatalog.CanMountAtStables(pref) && GameCatalog.ResolveMountedType(pref.Type) == targetMountedType
                    && SendUnitToBuilding(pref.Id, stables.Id))
                {
                    dispatchedUnit = pref;
                    return true;
                }
            }

            UnitEntity? best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Faction != faction || !GameCatalog.CanMountAtStables(u)) continue;
                if (u.State is UnitState.EnteringTraining or UnitState.TrainingInside or UnitState.Combat or UnitState.Retreating) continue;
                if (faction == FactionId.Enemy && !DisableEnemyAi && u.AttackMoveTarget.HasValue && Vec2.Distance(u.Position, stables.Center) > 520f) continue;
                if (GameCatalog.ResolveMountedType(u.Type) != targetMountedType) continue;
                float bias = u.IsLieutenant ? 600f : (u.Spec.Tier == 1 ? -150f : 0f);
                float score = Vec2.Distance(u.Position, stables.Center) + bias;
                if (score < bestScore) { bestScore = score; best = u; }
            }
            if (best != null && SendUnitToBuilding(best.Id, stables.Id))
            {
                dispatchedUnit = best;
                return true;
            }
            return false;
        }

        public bool OrderForgeSpecialist(FactionId faction, UnitType targetType, int preferredUnitId, out UnitEntity? dispatchedUnit, out BuildingEntity? forge)
        {
            dispatchedUnit = null;
            forge = GetLeastBusyBuilding(faction, BuildingType.Blacksmith);
            if (forge == null || forge.ActiveTraineeIds.Count >= GameCatalog.MaxDojoQueue) return false;

            UnitSpec spec = GameCatalog.GetUnit(targetType);
            if (spec.TrainedAt != BuildingType.Blacksmith || !spec.EvolvesFrom.HasValue) return false;
            FactionState fs = GetFaction(faction);
            if (fs.Ore < spec.TrainCostOre || fs.Timber < spec.TrainCostTimber) return false;

            if (preferredUnitId >= 0)
            {
                var pref = GetUnit(preferredUnitId);
                if (pref != null && pref.Faction == faction && !pref.IsHiddenInside && pref.State != UnitState.EnteringTraining
                    && GameCatalog.CanForgeSpecialize(pref) && GameCatalog.ResolveForgeSpecialist(pref.Type) == targetType
                    && SendUnitToBuilding(pref.Id, forge.Id))
                {
                    dispatchedUnit = pref;
                    return true;
                }
            }

            UnitEntity? best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Faction != faction || !GameCatalog.CanForgeSpecialize(u)) continue;
                if (u.State is UnitState.EnteringTraining or UnitState.TrainingInside or UnitState.Combat or UnitState.Retreating) continue;
                if (faction == FactionId.Enemy && !DisableEnemyAi && u.AttackMoveTarget.HasValue && Vec2.Distance(u.Position, forge.Center) > 520f) continue;
                if (GameCatalog.ResolveForgeSpecialist(u.Type) != targetType) continue;
                float d = Vec2.Distance(u.Position, forge.Center) + (u.IsLieutenant ? 600f : 0f);
                if (d < bestDist) { bestDist = d; best = u; }
            }
            if (best != null && SendUnitToBuilding(best.Id, forge.Id))
            {
                dispatchedUnit = best;
                return true;
            }
            return false;
        }

        public bool SendUnitToBuilding(int unitId, int buildingId)
        {
            if (!CanSendUnitToBuilding(unitId, buildingId, out UnitType targetType)) return false;
            var u = GetUnit(unitId)!;
            var b = GetBuilding(buildingId)!;
            UnitSpec targetSpec = GameCatalog.GetUnit(targetType);
            FactionState fs = GetFaction(u.Faction);
            if (fs.Ore < targetSpec.TrainCostOre || fs.Timber < targetSpec.TrainCostTimber) return false;

            fs.Ore -= targetSpec.TrainCostOre;
            fs.Timber -= targetSpec.TrainCostTimber;

            // Remove previous training link if any
            if (u.TrainingBuildingId >= 0)
            {
                var prev = GetBuilding(u.TrainingBuildingId);
                prev?.ActiveTraineeIds.Remove(u.Id);
            }

            // Preserve worker cargo until graduation so cancelled Dojo trainees never lose carried Timber/Ore!
            ClearTransientOrders(u);
            u.ManualGuardPos = null;
            u.TargetTile = null;
            u.TargetUnitId = -1;
            u.TargetBuildingId = b.Id;
            u.TrainingBuildingId = b.Id;
            u.TrainingTargetType = targetType;
            u.TrainingTotalTime = targetSpec.TrainTime;
            u.TrainingTimer = targetSpec.TrainTime;
            u.State = UnitState.EnteringTraining;
            if (!b.ActiveTraineeIds.Contains(u.Id)) b.ActiveTraineeIds.Add(u.Id);
            AssignPath(u, NearestPointAroundBuilding(b, u.Position));
            Events.Add(new SimEvent(SimEventKind.OrderIssued, b.Center, u.Faction, 0f, $"{u.Spec.Name} -> {b.Spec.ShortName}"));
            return true;
        }

        public bool SendUnitToDisciplineBuilding(int unitId, BuildingType buildingType)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive) return false;
            BuildingEntity? best = null;
            int minQueue = int.MaxValue;
            float bestDist = float.MaxValue;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive || !b.IsConstructed || b.Faction != u.Faction || b.Type != buildingType) continue;
                float d = Vec2.Distance(u.Position, b.Center);
                if (b.ActiveTraineeIds.Count < minQueue || (b.ActiveTraineeIds.Count == minQueue && d < bestDist))
                {
                    minQueue = b.ActiveTraineeIds.Count;
                    bestDist = d;
                    best = b;
                }
            }
            return best != null && SendUnitToBuilding(unitId, best.Id);
        }

        // Order-Independent Dojo Cross-Training (T2 from either parent T1; T3 Champion from any T2 + 3rd dojo)
        public bool OrderCrossTrain(FactionId faction, UnitType targetType, int preferredUnitId = -1) =>
            OrderCrossTrain(faction, targetType, preferredUnitId, out _, out _);

        public bool OrderCrossTrain(FactionId faction, UnitType targetType, int preferredUnitId, out UnitEntity? dispatchedUnit, out BuildingEntity? targetDojo)
        {
            dispatchedUnit = null;
            targetDojo = null;
            UnitSpec spec = GameCatalog.GetUnit(targetType);
            if (spec.Tier < 2) return false;
            FactionState fs = GetFaction(faction);
            if (fs.Ore < spec.TrainCostOre || fs.Timber < spec.TrainCostTimber) return false;

            (UnitType from, BuildingType dojo)[] routes = targetType switch
            {
                UnitType.Warden => new[] { (UnitType.Footman, BuildingType.ArcheryRange), (UnitType.Archer, BuildingType.Barracks) },
                UnitType.Templar => new[] { (UnitType.Footman, BuildingType.ArcaneSanctum), (UnitType.Acolyte, BuildingType.Barracks) },
                UnitType.Spellbow => new[] { (UnitType.Archer, BuildingType.ArcaneSanctum), (UnitType.Acolyte, BuildingType.ArcheryRange) },
                UnitType.Champion => new[] { (UnitType.Warden, BuildingType.ArcaneSanctum), (UnitType.Templar, BuildingType.ArcheryRange), (UnitType.Spellbow, BuildingType.Barracks) },
                _ => Array.Empty<(UnitType, BuildingType)>()
            };

            if (preferredUnitId >= 0)
            {
                var pref = GetUnit(preferredUnitId);
                if (pref != null && pref.IsAlive && !pref.IsHiddenInside && pref.State != UnitState.EnteringTraining && pref.Faction == faction && !pref.IsHero && !pref.IsSummoned)
                {
                    foreach (var (fromType, dojoType) in routes)
                    {
                        if (pref.Type != fromType) continue;
                        var dojo = GetLeastBusyBuilding(faction, dojoType);
                        if (dojo != null && SendUnitToBuilding(pref.Id, dojo.Id))
                        {
                            dispatchedUnit = pref;
                            targetDojo = dojo;
                            return true;
                        }
                    }
                }
            }

            UnitEntity? bestUnit = null;
            BuildingEntity? bestBuilding = null;
            float bestDist = float.MaxValue;
            foreach (var (fromType, dojoType) in routes)
            {
                var dojo = GetLeastBusyBuilding(faction, dojoType);
                if (dojo == null || dojo.ActiveTraineeIds.Count >= GameCatalog.MaxDojoQueue) continue;
                var candidate = FindAvailableWarriorForEvolution(faction, fromType, dojo.Center);
                if (candidate == null) continue;
                float d = Vec2.Distance(candidate.Position, dojo.Center);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestUnit = candidate;
                    bestBuilding = dojo;
                }
            }
            if (bestUnit != null && bestBuilding != null && SendUnitToBuilding(bestUnit.Id, bestBuilding.Id))
            {
                dispatchedUnit = bestUnit;
                targetDojo = bestBuilding;
                return true;
            }
            return false;
        }

        private BuildingEntity? GetLeastBusyBuilding(FactionId faction, BuildingType type)
        {
            BuildingEntity? best = null;
            int minQ = int.MaxValue;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.IsConstructed && b.Faction == faction && b.Type == type && b.ActiveTraineeIds.Count < minQ)
                {
                    minQ = b.ActiveTraineeIds.Count;
                    best = b;
                }
            }
            return best;
        }

        private bool DispatchTrainee(BuildingEntity b, UnitType targetType, UnitType requiredFrom)
        {
            UnitSpec targetSpec = GameCatalog.GetUnit(targetType);
            FactionState fs = GetFaction(b.Faction);
            if (fs.Ore < targetSpec.TrainCostOre || fs.Timber < targetSpec.TrainCostTimber) return false;

            UnitEntity? trainee = requiredFrom == UnitType.Peasant
                ? FindAvailableWorkerForDojo(b.Faction, b.Center)
                : FindAvailableWarriorForEvolution(b.Faction, requiredFrom, b.Center);
            if (trainee == null) return false;
            return SendUnitToBuilding(trainee.Id, b.Id);
        }

        public bool PromoteToLieutenant(int unitId, out SquadEntity? squad)
        {
            squad = null;
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.IsHiddenInside || !u.CanPromoteToLieutenant) return false;
            if (GetFactionSquads(u.Faction).Count >= 4) return false;
            FactionState fs = GetFaction(u.Faction);
            if (fs.Ore < GameCatalog.LieutenantPromoteCostOre) return false;
            CancelPendingDojoIfEntering(u);
            fs.Ore -= GameCatalog.LieutenantPromoteCostOre;
            RemoveUnitFromSquad(u);
            squad = PromoteUnitInternal(u);
            Events.Add(new SimEvent(SimEventKind.Promoted, u.Position, u.Faction, 0f, u.DisplayName));
            return true;
        }

        private SquadEntity PromoteUnitInternal(UnitEntity u, string? customSquadName = null)
        {
            u.HoldManualPosition = false;
            u.Rank = OfficerRank.Lieutenant;
            u.LtArchetype = GameCatalog.ResolveLieutenantArchetype(u);
            if (string.IsNullOrEmpty(u.Name)) u.Name = NextOfficerName(u.Spec.IsXeno, !u.Spec.IsXeno && UsesFemaleCrownPortrait(u.Type));
            float hpPct = u.HpRatio;
            u.MaxHp *= GameCatalog.LieutenantHpMult;
            u.Hp = u.MaxHp * Math.Max(0.75f, hpPct);
            u.AttackDamage *= GameCatalog.LieutenantDamageMult;

            string defaultSquadName = u.Spec.IsXeno
                ? $"Brood {_nextSquadNumber}"
                : u.Type switch
                {
                    UnitType.PaladinRider => $"{_nextSquadNumber} Dawnstriders",
                    UnitType.HorseArcher => $"{_nextSquadNumber} Windstriders",
                    UnitType.KnightRider => $"{_nextSquadNumber} Sunlances",
                    UnitType.Warlock => $"{_nextSquadNumber} Pyromancers",
                    UnitType.Crossbowman => $"{_nextSquadNumber} Arbalests",
                    UnitType.Berserker => $"{_nextSquadNumber} Ironbreakers",
                    UnitType.RoyalGuard => $"{_nextSquadNumber} Bulwarks",
                    UnitType.GryphonRider => $"{_nextSquadNumber} Skyclaws",
                    UnitType.Dragon => $"{_nextSquadNumber} Emberwyrms",
                    _ => u.LtArchetype switch
                    {
                        LieutenantArchetype.VanguardCaptain => $"{_nextSquadNumber} Marshals",
                        LieutenantArchetype.RunebladeMarshal => $"{_nextSquadNumber} Dawnblades",
                        LieutenantArchetype.AstralRanger => $"{_nextSquadNumber} Starfalls",
                        LieutenantArchetype.StormriderCaptain => $"{_nextSquadNumber} Stormriders",
                        LieutenantArchetype.GrandChampionOfficer => $"{_nextSquadNumber} Archons",
                        _ => $"{_nextSquadNumber} Company"
                    }
                };

            var squad = new SquadEntity
            {
                Id = _nextId++,
                Faction = u.Faction,
                Name = customSquadName ?? defaultSquadName,
                LieutenantUnitId = u.Id,
                Order = SquadOrderType.HoldZone,
                ZoneCenter = u.Position,
                ZoneRadius = 220f,
                AttachedToCommander = false,
                ColorIndex = (_nextSquadNumber - 1) % 4
            };
            _nextSquadNumber++;
            Squads.Add(squad);
            u.SquadId = squad.Id;
            var existingCmdr = GetCommander(u.Faction);
            if (existingCmdr != null && squad.AttachedToCommander && !existingCmdr.AttachedSquadIds.Contains(squad.Id))
                existingCmdr.AttachedSquadIds.Add(squad.Id);
            return squad;
        }

        public bool PromoteToCommander(int unitId, out CommanderEntity? cmdr)
        {
            cmdr = null;
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.IsHiddenInside || u.Rank != OfficerRank.Lieutenant) return false;
            if (GetCommander(u.Faction) != null) return false;
            FactionState fs = GetFaction(u.Faction);
            if (fs.Ore < GameCatalog.CommanderPromoteCostOre) return false;
            CancelPendingDojoIfEntering(u);

            fs.Ore -= GameCatalog.CommanderPromoteCostOre;
            u.Rank = OfficerRank.Commander;
            if (u.IsHero && !u.IsCustomScaledBoss)
            {
                RecalculateHeroStats(u, fullHeal: true);
            }
            else
            {
                u.MaxHp *= GameCatalog.CommanderHpMult;
                u.Hp = u.MaxHp;
                u.AttackDamage *= GameCatalog.CommanderDamageMult;
            }

            cmdr = new CommanderEntity
            {
                Id = _nextId++,
                Faction = u.Faction,
                CommanderUnitId = u.Id,
                Directive = CommanderDirective.DefendRealm,
                DirectiveTarget = GetKeep(u.Faction)?.Center ?? u.Position
            };
            Commanders.Add(cmdr);
            AttachAllSquadsToCommander(u.Faction);
            Events.Add(new SimEvent(SimEventKind.CommanderOrder, u.Position, u.Faction, 0f, $"{u.DisplayName} Promoted!"));
            return true;
        }

        public bool IssueCommanderDirective(FactionId faction, CommanderDirective directive)
        {
            var cmdr = GetCommander(faction);
            if (cmdr == null) return false;
            cmdr.Directive = directive;
            AttachAllSquadsToCommander(faction);
            _commanderTimer = 0.05f;
            var cu = GetUnit(cmdr.CommanderUnitId);
            string label = directive switch
            {
                CommanderDirective.DefendRealm => "Army: Defending",
                CommanderDirective.CreepAndLevel => "Army: Hunting Camps",
                CommanderDirective.ExpandAndFortify => "Army: Expanding",
                CommanderDirective.GrandAssault => "Army: Grand Assault",
                _ => "Army Ready"
            };
            Events.Add(new SimEvent(SimEventKind.CommanderOrder, cu?.Position ?? Vec2.Zero, faction, 0f, label));
            return true;
        }

        public void AttachAllSquadsToCommander(FactionId faction)
        {
            var cmdr = GetCommander(faction);
            if (cmdr == null) return;
            cmdr.AttachedSquadIds.Clear();
            for (int i = 0; i < Squads.Count; i++)
            {
                var sq = Squads[i];
                if (sq.Faction == faction)
                {
                    sq.AttachedToCommander = true;
                    cmdr.AttachedSquadIds.Add(sq.Id);
                }
            }
        }

        public void ReattachSquadToCommander(int squadId)
        {
            var sq = GetSquad(squadId);
            if (sq == null) return;
            SetSquadAttachedToCommander(sq, true);
        }

        // ---- HEROES & ASCENSION ----

        public bool AscendToHero(int unitId)
        {
            var u = GetUnit(unitId);
            if (u == null || u.IsHiddenInside || !u.CanAscendToHero) return false;
            FactionState fs = GetFaction(u.Faction);
            bool hasAltar = fs.Race == RaceId.XenoHive
                ? (GetBuildingOfType(u.Faction, BuildingType.SynapseSpire, requireConstructed: true) != null
                    || (GetBuildingOfType(u.Faction, BuildingType.Overhive, requireConstructed: true) != null && fs.KeepTier >= 2))
                : GetBuildingOfType(u.Faction, BuildingType.AltarOfLords, requireConstructed: true) != null;
            if (!hasAltar) return false;
            if (CountTotalHeroes(u.Faction) >= GameCatalog.MaxHeroesPerPlayer) return false;

            if (fs.Ore < GameCatalog.HeroAscendCostOre) return false;
            CancelPendingDojoIfEntering(u);
            fs.Ore -= GameCatalog.HeroAscendCostOre;

            u.IsHero = true;
            u.HeroLineage = GameCatalog.LineageForUnit(u.Type);
            u.HeroLevel = 1;
            u.HeroXp = 0;
            u.HeroXpNext = 100;
            u.HeroSkillCooldown = 0f;
            u.HeroUltCooldown = 0f;
            if (string.IsNullOrEmpty(u.Name))
            {
                u.Name = fs.Race == RaceId.XenoHive
                    ? (u.Type switch
                    {
                        UnitType.Ravager => "Apex Behemoth",
                        UnitType.AcidSpitter => "Venom Matriarch",
                        UnitType.Mutalisk => "Brood Sovereign",
                        UnitType.Cerebrate => "Elder Synapse",
                        _ => "Hive Alpha"
                    })
                    : NextOfficerName(isXeno: false, isFemale: false);
            }

            RecalculateHeroStats(u, fullHeal: true);

            Events.Add(new SimEvent(SimEventKind.HeroAscended, u.Position, u.Faction, 0f, $"HERO: {u.DisplayName}"));
            return true;
        }

        public bool ReviveFallenHero(FactionId faction, int fallenIndex)
        {
            if (Status != MatchStatus.Playing || GetKeep(faction) == null) return false;
            if (ActiveMissionId > 0 && !IsHeroReviveUnlockedInCampaign(faction)) return false;
            RefreshPopulation();
            FactionState fs = GetFaction(faction);
            if (fs.PopUsed >= fs.PopCap) return false;
            if (fs.Race == RaceId.XenoHive && fs.KeepTier < 2 && GetBuildingOfType(faction, BuildingType.SynapseSpire, requireConstructed: true) == null && !IsSurvivalMode) return false;
            var altar = fs.Race == RaceId.XenoHive
                ? (GetBuildingOfType(faction, BuildingType.SynapseSpire, requireConstructed: true)
                    ?? GetBuildingOfType(faction, BuildingType.Overhive, requireConstructed: true))
                : (GetBuildingOfType(faction, BuildingType.AltarOfLords, requireConstructed: true)
                    ?? (IsSurvivalMode ? GetBuildingOfType(faction, BuildingType.Keep, requireConstructed: true) : null));
            if (altar == null) return false;
            if (fallenIndex < 0 || fallenIndex >= fs.FallenHeroes.Count) return false;
            var rec = fs.FallenHeroes[fallenIndex];
            if (fs.Ore < rec.ReviveCostOre) return false;

            fs.Ore -= rec.ReviveCostOre;
            fs.FallenHeroes.RemoveAt(fallenIndex);

            Vec2 spawnPt = NearestPointAroundBuilding(altar, altar.RallyPoint);
            if (!GameCatalog.GetUnit(rec.BaseType).IsFlying)
                spawnPt = SnapWalkableWorldPos(spawnPt, 6);
            var h = SpawnUnit(faction, rec.BaseType, spawnPt);
            h.Name = rec.Name;
            h.IsHero = true;
            h.CampaignHeroId = rec.CampaignHeroId;
            h.HeroLineage = rec.Lineage;
            h.HeroLevel = rec.Level;
            h.HeroXp = rec.Xp;
            h.HeroXpNext = 100 + (rec.Level - 1) * 85;
            h.VeterancyRank = rec.VeterancyRank;
            h.KillCount = rec.KillCount;
            RestoreRevivedHeroOfficerRank(h, rec, faction, altar.Center);
            h.TalentTier1 = rec.TalentTier1;
            h.TalentTier2 = rec.TalentTier2;
            h.HasVenomOrb = rec.HasVenomOrb;
            h.HasFrostArrows = rec.HasFrostArrows;
            h.BonusTomeHp = rec.BonusTomeHp;
            h.BonusTomeDamage = rec.BonusTomeDamage;
            h.BonusTomeArmor = rec.BonusTomeArmor;
            h.BonusTomeWisdomCount = rec.BonusTomeWisdomCount;
            h.Consumables.AddRange(rec.Consumables);
            h.Relics.AddRange(rec.Relics);
            RecalculateHeroStats(h, fullHeal: true);
            // Resolve rally AFTER restoring IsHero/Rank/SquadId so Officer Heroes are never ghost-added to another squad!
            Vec2 revRally = ResolveBuildingRallyDest(altar, h);
            if (h.SquadId < 0 && Vec2.Distance(spawnPt, revRally) > 64f)
            {
                h.ManualMoveTarget = revRally;
                h.State = UnitState.Moving;
                AssignPath(h, revRally);
            }
            RefreshPopulation();
            Events.Add(new SimEvent(SimEventKind.HeroAscended, h.Position, faction, 0f, $"REVIVED: {h.DisplayName}"));
            return true;
        }

        public bool CastHeroSkill(int heroId)
        {
            var h = GetUnit(heroId);
            if (h == null || !h.IsAlive || h.IsHiddenInside || !h.IsHero || h.HeroSkillCooldown > 0f) return false;
            float dmgScale = 1f + (h.HeroLevel - 1) * 0.14f;
            var hFs = GetFaction(h.Faction);
            float baseVigor = Math.Max(0.42f, (1f - hFs.SanctuaryUpgradeLevel * 0.15f) * (hFs.Race == RaceId.XenoHive ? (1f - hFs.BattleTacticsLevel * 0.18f) : 1f));
            float wisdomMult = h.BonusTomeWisdomCount > 0 ? MathF.Pow(0.85f, h.BonusTomeWisdomCount) : 1f;
            float vigorCdMult = Math.Max(0.35f, baseVigor * (h.TalentTier1 == HeroTalent.ArcaneSwiftness ? 0.78f : 1f) * wisdomMult);
            float arcaneMult = 1f + hFs.ArcaneUpgradeLevel * 0.25f;

            switch (h.HeroLineage)
            {
                case HeroLineage.Warlord: // Whirlwind Cleave (115px AoE, ground only!)
                    h.HeroSkillCooldown = 8.5f * vigorCdMult;
                    h.AttackAnimTimer = 0.35f;
                    h.CastAnimTimer = 0.48f;
                    DamageEnemiesInRadius(h.Faction, h.Position, 115f, 44f * dmgScale, applySlow: false, hitsAir: false, attackerUnitId: h.Id);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 115f, "CLEAVE!"));
                    return true;

                case HeroLineage.Shadowstalker: // Volley of Thorns (up to 4 targets)
                    var targets = FindHostilesInRadius(h.Faction, h.Position, 240f, 4);
                    if (targets.Count == 0) return false;
                    h.HeroSkillCooldown = 8.0f * vigorCdMult;
                    h.AttackAnimTimer = 0.32f;
                    h.CastAnimTimer = 0.42f;
                    foreach (var t in targets)
                        SpawnProjectile(ProjectileKind.Arrow, h.Faction, h.Position, t.Id, -1, t.Position, 440f, 36f * dmgScale, false, h.Id, allowOnHitSplash: false);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 140f, "VOLLEY!"));
                    return true;

                case HeroLineage.Archmage: // Arcane Nova (145px AoE + slow centered on nearest foe within 210px or self)
                    {
                        var novaFoe = FindNearestHostileUnit(h.Faction, h.Position, 210f, h);
                        Vec2 novaPos = novaFoe?.Position ?? h.Position;
                        h.HeroSkillCooldown = 9.5f * vigorCdMult;
                        h.CastAnimTimer = 0.50f;
                        DamageEnemiesInRadius(h.Faction, novaPos, 145f, 38f * dmgScale * arcaneMult, applySlow: true, attackerUnitId: h.Id);
                        Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, novaPos, h.Faction, 145f, "NOVA!"));
                        return true;
                    }

                case HeroLineage.FolkSovereign: // Rally the Levy (180px ally heal + buff)
                    h.HeroSkillCooldown = 10.5f * vigorCdMult;
                    h.CastAnimTimer = 0.50f;
                    HealAndBuffAllies(h.Faction, h.Position, 180f, 42f * dmgScale * arcaneMult, 8f);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 180f, "RALLY!"));
                    return true;

                case HeroLineage.ApexBehemoth: // Chitin Slam (130px heavy bio-quake + slow)
                    h.HeroSkillCooldown = 8.5f * vigorCdMult;
                    h.AttackAnimTimer = 0.36f;
                    h.CastAnimTimer = 0.50f;
                    DamageEnemiesInRadius(h.Faction, h.Position, 130f, 52f * dmgScale, applySlow: true, hitsAir: false, attackerUnitId: h.Id);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 130f, "CHITIN_SLAM!"));
                    Events.Add(new SimEvent(SimEventKind.AttackMagic, h.Position, h.Faction, 1.3f, "BILE_BURST"));
                    return true;

                case HeroLineage.VenomMatriarch: // Acid Volley (5 corrosive slow globs)
                    var vTargets = FindHostilesInRadius(h.Faction, h.Position, 260f, 5, h);
                    if (vTargets.Count == 0) return false;
                    h.HeroSkillCooldown = 8.0f * vigorCdMult;
                    h.CastAnimTimer = 0.48f;
                    foreach (var vt in vTargets)
                        SpawnProjectile(ProjectileKind.AcidGlob, h.Faction, h.Position, vt.Id, -1, vt.Position, 400f, 42f * dmgScale, true, h.Id, 46f, 1.25f, forceArcaneScale: true, allowOnHitSplash: false);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 150f, "ACID_VOLLEY!"));
                    return true;

                case HeroLineage.BroodSovereign: // Glaive Storm (bouncing Bio-Glaive barrage)
                    var gTargets = FindHostilesInRadius(h.Faction, h.Position, 270f, 4);
                    if (gTargets.Count == 0) return false;
                    h.HeroSkillCooldown = 8.5f * vigorCdMult;
                    h.CastAnimTimer = 0.46f;
                    foreach (var gt in gTargets)
                        SpawnProjectile(ProjectileKind.BioGlaive, h.Faction, h.Position + new Vec2(0, -14f), gt.Id, -1, gt.Position, 450f, 40f * dmgScale, false, h.Id, 120f, 1.0f, allowOnHitSplash: false);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 155f, "GLAIVE_STORM!"));
                    return true;

                case HeroLineage.ElderCerebrate: // Psionic Bile (160px corrosive psychic shockwave + slow centered on nearest foe within 210px or self)
                    {
                        var psiFoe = FindNearestHostileUnit(h.Faction, h.Position, 210f, h);
                        Vec2 psiPos = psiFoe?.Position ?? h.Position;
                        h.HeroSkillCooldown = 9.0f * vigorCdMult;
                        h.CastAnimTimer = 0.56f;
                        DamageEnemiesInRadius(h.Faction, psiPos, 160f, 48f * dmgScale * arcaneMult, applySlow: true, hitsAir: true, attackerUnitId: h.Id);
                        Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, psiPos, h.Faction, 160f, "PSIONIC_BILE!"));
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, psiPos, h.Faction, 1.4f, "CEREBRATE"));
                        return true;
                    }
            }
            return false;
        }

        public bool CastHeroUltimate(int heroId)
        {
            var h = GetUnit(heroId);
            if (h == null || !h.IsAlive || h.IsHiddenInside || !h.IsHero || h.HeroLevel < 6 || h.HeroUltCooldown > 0f) return false;
            float dmgScale = 1f + (h.HeroLevel - 1) * 0.16f;
            var hFs = GetFaction(h.Faction);
            float baseVigor = Math.Max(0.42f, (1f - hFs.SanctuaryUpgradeLevel * 0.15f) * (hFs.Race == RaceId.XenoHive ? (1f - hFs.BattleTacticsLevel * 0.18f) : 1f));
            float wisdomMult = h.BonusTomeWisdomCount > 0 ? MathF.Pow(0.85f, h.BonusTomeWisdomCount) : 1f;
            float vigorCdMult = Math.Max(0.35f, baseVigor * (h.TalentTier1 == HeroTalent.ArcaneSwiftness ? 0.78f : 1f) * wisdomMult);
            float arcaneMult = 1f + hFs.ArcaneUpgradeLevel * 0.25f;

            switch (h.HeroLineage)
            {
                case HeroLineage.Warlord: // Avatar of War
                    h.HeroUltCooldown = 28f * vigorCdMult;
                    h.BuffTimer = 12f;
                    h.Hp = Math.Min(h.MaxHp, h.Hp + h.MaxHp * 0.45f);
                    h.HealFlashTimer = 0.8f;
                    h.CastAnimTimer = 0.62f;
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 130f, "AVATAR! [ULT]"));
                    return true;

                case HeroLineage.Shadowstalker: // Phantom Barrage (7 arrows)
                    var targets = FindHostilesInRadius(h.Faction, h.Position, 300f, 7);
                    if (targets.Count == 0) return false;
                    h.HeroUltCooldown = 24f * vigorCdMult;
                    h.AttackAnimTimer = 0.36f;
                    h.CastAnimTimer = 0.58f;
                    for (int i = 0; i < 7; i++)
                    {
                        var t = targets[i % targets.Count];
                        SpawnProjectile(ProjectileKind.FrostBolt, h.Faction, h.Position, t.Id, -1, t.Position, 480f, 46f * dmgScale, true, h.Id, forceArcaneScale: false, allowOnHitSplash: false);
                    }
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 190f, "BARRAGE! [ULT]"));
                    return true;

                case HeroLineage.Archmage: // Starfall Tempest (210px AoE centered on nearest foe + ally heal)
                    {
                        var starFoe = FindNearestHostileUnit(h.Faction, h.Position, 210f, h);
                        Vec2 starPos = starFoe?.Position ?? h.Position;
                        h.HeroUltCooldown = 26f * vigorCdMult;
                        h.CastAnimTimer = 0.65f;
                        DamageEnemiesInRadius(h.Faction, starPos, 210f, 78f * dmgScale * arcaneMult, applySlow: true, attackerUnitId: h.Id);
                        HealAndBuffAllies(h.Faction, h.Position, 210f, 60f * arcaneMult, 5f);
                        Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, starPos, h.Faction, 210f, "STARFALL! [ULT]"));
                        return true;
                    }

                case HeroLineage.FolkSovereign: // Call the Banner (3 spectral Footmen for 28s)
                    h.HeroUltCooldown = 30f * vigorCdMult;
                    h.CastAnimTimer = 0.62f;
                    for (int i = 0; i < 3; i++)
                    {
                        var s = SpawnUnit(h.Faction, UnitType.Footman, SnapWalkableWorldPos(h.Position + new Vec2((i - 1) * 32f, 24f), 4));
                        s.IsSummoned = true;
                        s.SummonLifeRemaining = 28f;
                        s.Name = "Oathguard";
                    }
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 140f, "CALL BANNER! [ULT]"));
                    return true;

                case HeroLineage.ApexBehemoth: // Apex Frenzy (huge heal + carapace shield + haste buff)
                    h.HeroUltCooldown = 26f * vigorCdMult;
                    h.BuffTimer = 14f;
                    h.ShieldHp = Math.Max(h.ShieldHp, 120f);
                    h.ShieldTimer = 14f;
                    h.Hp = Math.Min(h.MaxHp, h.Hp + h.MaxHp * 0.50f);
                    h.CastAnimTimer = 0.62f;
                    HealAndBuffAllies(h.Faction, h.Position, 180f, 35f, 8f);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 160f, "APEX FRENZY! [ULT]"));
                    return true;

                case HeroLineage.VenomMatriarch: // Plague Cloud (200px deadly corrosive AoE + slow centered on nearest foe)
                    {
                        var plFoe = FindNearestHostileUnit(h.Faction, h.Position, 210f, h);
                        Vec2 plPos = plFoe?.Position ?? h.Position;
                        h.HeroUltCooldown = 25f * vigorCdMult;
                        h.CastAnimTimer = 0.62f;
                        DamageEnemiesInRadius(h.Faction, plPos, 200f, 88f * dmgScale * arcaneMult, applySlow: true, hitsAir: true, attackerUnitId: h.Id);
                        Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, plPos, h.Faction, 200f, "PLAGUE CLOUD! [ULT]"));
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, plPos, h.Faction, 2.0f, "BILE_BURST"));
                        return true;
                    }

                case HeroLineage.BroodSovereign: // Brood Surge (7 bouncing Bio-Glaives + ally regen/buff)
                    var bsTargets = FindHostilesInRadius(h.Faction, h.Position, 310f, 7);
                    if (bsTargets.Count == 0) return false;
                    h.HeroUltCooldown = 24f * vigorCdMult;
                    h.CastAnimTimer = 0.60f;
                    for (int i = 0; i < 7; i++)
                    {
                        var t = bsTargets[i % bsTargets.Count];
                        SpawnProjectile(ProjectileKind.BioGlaive, h.Faction, h.Position + new Vec2(0, -14f), t.Id, -1, t.Position, 490f, 50f * dmgScale, false, h.Id, 130f, 1.0f, allowOnHitSplash: false);
                    }
                    HealAndBuffAllies(h.Faction, h.Position, 160f, 40f, 6f);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 190f, "BROOD SURGE! [ULT]"));
                    return true;

                case HeroLineage.ElderCerebrate: // Swarm Call (4 Scythelings + 1 Bile Bomber — NEVER medieval Footmen!)
                    h.HeroUltCooldown = 28f * vigorCdMult;
                    h.CastAnimTimer = 0.64f;
                    for (int i = 0; i < 4; i++)
                    {
                        var sc = SpawnUnit(h.Faction, UnitType.Scytheling, SnapWalkableWorldPos(h.Position + new Vec2((i - 1.5f) * 28f, 22f), 4));
                        sc.IsSummoned = true;
                        sc.SummonLifeRemaining = 26f;
                        sc.Name = "Apex Broodling";
                    }
                    var bb = SpawnUnit(h.Faction, UnitType.BileBomber, SnapWalkableWorldPos(h.Position + new Vec2(0f, -24f), 4));
                    bb.IsSummoned = true;
                    bb.SummonLifeRemaining = 22f;
                    bb.Name = "Hive Bomber";
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, h.Position, h.Faction, 180f, "SWARM CALL! [ULT]"));
                    Events.Add(new SimEvent(SimEventKind.AttackMagic, h.Position, h.Faction, 1.5f, "CEREBRATE"));
                    return true;
            }
            return false;
        }

        public bool CastUnitSpecial1(int unitId)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || (u.IsHero && !u.IsCommander) || u.IsHiddenInside || u.SpecialSkill1Cooldown > 0f) return false;
            var ufs = GetFaction(u.Faction);
            float arcaneMult = 1f + ufs.ArcaneUpgradeLevel * 0.25f;
            float cdMult = Math.Max(0.45f, 1f - ufs.BattleTacticsLevel * 0.18f);

            if (u.IsCommander)
            {
                // WARHORN / HIVE PULSE: buff & shield nearby army + all attached squad members (18s CD)
                // PLUS unit-type signature echo so promoting a Mounted Mage, Champion, Warlock, Templar, Cerebrate, BroodQueen, or Leviathan preserves class identity!
                u.SpecialSkill1Cooldown = 18f * cdMult;
                u.CastAnimTimer = 0.56f;
                float r2 = 280f * 280f;
                var cmdr = GetCommander(u.Faction);
                for (int i = 0; i < Units.Count; i++)
                {
                    var a = Units[i];
                    if (!a.IsAlive || a.IsHiddenInside || a.Faction != u.Faction) continue;
                    bool inRange = Vec2.DistanceSquared(u.Position, a.Position) <= r2;
                    // Warhorn / Hive Pulse rallies nearby troops AND every active friendly Company across the realm (even detached field squads holding position!)
                    bool inSquad = cmdr != null && a.SquadId >= 0 && GetSquad(a.SquadId) != null;
                    if (inRange || inSquad)
                    {
                        a.BuffTimer = Math.Max(a.BuffTimer, 9f);
                        a.ShieldHp = Math.Max(a.ShieldHp, 35f);
                        a.ShieldTimer = Math.Max(a.ShieldTimer, 9f);
                        a.HealFlashTimer = Math.Max(a.HealFlashTimer, 0.45f);
                    }
                }
                if (u.Type == UnitType.PaladinRider)
                {
                    // Mounted Mage Commander: radiant Solar Mend + Runic Smite pulse!
                    HealAndBuffAllies(u.Faction, u.Position, 165f, 30f * arcaneMult, 4f);
                    DamageEnemiesInRadius(u.Faction, u.Position, 115f, 36f * arcaneMult, applySlow: false, hitsAir: true, attackerUnitId: u.Id);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 130f, "RUNIC_SMITE!"));
                }
                else if (u.Type == UnitType.HorseArcher)
                {
                    var fTargets = FindHostilesInRadius(u.Faction, u.Position, 240f, 3);
                    for (int fi = 0; fi < fTargets.Count; fi++)
                        SpawnProjectile(ProjectileKind.FrostBolt, u.Faction, u.Position, fTargets[fi].Id, -1, fTargets[fi].Position, 420f, 26f * arcaneMult, true, u.Id);
                }
                else if (u.Type == UnitType.Champion)
                {
                    DamageEnemiesInRadius(u.Faction, u.Position, 120f, 52f * arcaneMult, applySlow: true, hitsAir: false, attackerUnitId: u.Id);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 120f, "ARCHON_SLAM!"));
                }
                else if (u.Type == UnitType.Templar)
                {
                    DamageEnemiesInRadius(u.Faction, u.Position, 105f, 36f * arcaneMult, applySlow: false, hitsAir: false, attackerUnitId: u.Id);
                    HealAndBuffAllies(u.Faction, u.Position, 145f, 26f * arcaneMult, 3.0f);
                }
                else if (u.Type == UnitType.Warlock)
                {
                    var mTarget = FindNearestHostileUnit(u.Faction, u.Position, 230f, u);
                    Vec2 mDest = mTarget != null ? mTarget.Position : u.Position;
                    DamageEnemiesInRadius(u.Faction, mDest, 90f, 48f * arcaneMult, applySlow: false, hitsAir: true, attackerUnitId: u.Id);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, mDest, u.Faction, 90f, "METEOR!"));
                }
                else if (u.Type == UnitType.Cerebrate)
                {
                    DamageEnemiesInRadius(u.Faction, u.Position, 120f, 44f * arcaneMult, applySlow: true, hitsAir: true, attackerUnitId: u.Id);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 120f, "BILE_NOVA!"));
                }
                else if (u.Type == UnitType.BroodQueen)
                {
                    HealAndBuffAllies(u.Faction, u.Position, 180f, 48f * arcaneMult, 4.5f);
                    var ov = GetKeep(u.Faction);
                    if (ov != null && ov.Type == BuildingType.Overhive && ov.LarvaCharges < 4)
                        ov.LarvaCharges = Math.Min(4, ov.LarvaCharges + 1);
                }
                else if (u.Type == UnitType.HiveLeviathan)
                {
                    DamageEnemiesInRadius(u.Faction, u.Position, 125f, 56f * arcaneMult, applySlow: true, hitsAir: false, attackerUnitId: u.Id);
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 125f, "TECTONIC_GORE!"));
                }
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 260f, ufs.Race == RaceId.XenoHive ? "HIVE_PULSE!" : "WARHORN!"));
                return true;
            }

            if (u.Type == UnitType.Champion)
            {
                // ARCHON SLAM: 120px seismic AoE + 2.5s slow (11s CD)
                u.SpecialSkill1Cooldown = 11f * cdMult;
                u.AttackAnimTimer = 0.36f;
                u.CastAnimTimer = 0.52f;
                DamageEnemiesInRadius(u.Faction, u.Position, 120f, 58f * arcaneMult, applySlow: true, hitsAir: false, attackerUnitId: u.Id);
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 120f, "ARCHON_SLAM!"));
                return true;
            }

            if (u.Type == UnitType.Acolyte)
            {
                // SUNFIRE: blazing solar flare orb splashing 62px (9.5s CD)
                var targetU = FindNearestHostileUnit(u.Faction, u.Position, 195f, u);
                BuildingEntity? targetB = targetU == null ? FindNearestHostileBuilding(u.Faction, u.Position, 205f) : null;
                if (targetU == null && targetB == null) return false;
                Vec2 dest = targetU != null ? targetU.Position : targetB!.Center;
                u.SpecialSkill1Cooldown = 9.5f * cdMult;
                u.CastAnimTimer = 0.48f;
                u.FacingAngle = MathF.Atan2(dest.Y - u.Position.Y, dest.X - u.Position.X);
                float sunDmg = 30f * arcaneMult * (targetB != null ? 1.35f : 1f);
                SpawnProjectile(ProjectileKind.SunfireOrb, u.Faction, u.Position + new Vec2(0, -10f),
                    targetU?.Id ?? -1, targetB?.Id ?? -1, dest, 340f, sunDmg,
                    appliesSlow: false, shooterUnitId: u.Id, splashRadius: 62f, buildingDamageMult: 1.35f, forceArcaneScale: false);
                Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.0f, "SUNFIRE"));
                return true;
            }

            if (u.Type == UnitType.Templar)
            {
                // HOLY SMITE: 95px radiant AoE burst + 130px ally heal (11s CD)
                u.SpecialSkill1Cooldown = 11f * cdMult;
                u.AttackAnimTimer = 0.34f;
                u.CastAnimTimer = 0.50f;
                DamageEnemiesInRadius(u.Faction, u.Position, 95f, 36f * arcaneMult, applySlow: false, hitsAir: false, attackerUnitId: u.Id);
                HealAndBuffAllies(u.Faction, u.Position, 130f, 24f * arcaneMult, 3.0f);
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 115f, "HOLY_SMITE!"));
                return true;
            }

            if (u.Type == UnitType.Warlock)
            {
                // METEOR: blazing 85px AoE meteor strike + scorch crater (12s CD)
                var targetU = FindNearestHostileUnit(u.Faction, u.Position, 220f, u);
                BuildingEntity? targetB = targetU == null ? FindNearestHostileBuilding(u.Faction, u.Position, 230f) : null;
                if (targetU == null && targetB == null) return false;
                Vec2 dest = targetU != null ? targetU.Position : targetB!.Center;
                u.SpecialSkill1Cooldown = 12f * cdMult;
                u.CastAnimTimer = 0.54f;
                u.FacingAngle = MathF.Atan2(dest.Y - u.Position.Y, dest.X - u.Position.X);
                DamageEnemiesInRadius(u.Faction, dest, 85f, 55f * arcaneMult, applySlow: false, hitsAir: true, attackerUnitId: u.Id);
                if (targetB != null && targetB.IsAlive) ApplyDamageToBuilding(targetB, 52f * arcaneMult, u.Faction);
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, dest, u.Faction, 85f, "METEOR!"));
                return true;
            }

            if (u.Type == UnitType.Cerebrate)
            {
                // BILE_NOVA: 115px corrosive psychic acid shockwave + slow (11s CD)
                u.SpecialSkill1Cooldown = 11f * cdMult;
                u.CastAnimTimer = 0.56f;
                DamageEnemiesInRadius(u.Faction, u.Position, 115f, 44f * arcaneMult, applySlow: true, hitsAir: true, attackerUnitId: u.Id);
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 115f, "BILE_NOVA!"));
                Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.2f, "CEREBRATE"));
                return true;
            }

            if (u.Type == UnitType.BroodQueen)
            {
                // TRANSFUSE: heal lowest-HP-ratio friendly unit or organic Hive building within 240px (+85 HP)
                UnitEntity? bestU = null;
                BuildingEntity? bestB = null;
                float lowestRatio = 0.96f;
                float r2 = 240f * 240f;
                for (int i = 0; i < Units.Count; i++)
                {
                    var a = Units[i];
                    if (!a.IsAlive || a.IsHiddenInside || a.Faction != u.Faction) continue;
                    if (a.HpRatio < lowestRatio && Vec2.DistanceSquared(u.Position, a.Position) <= r2)
                    { lowestRatio = a.HpRatio; bestU = a; bestB = null; }
                }
                for (int i = 0; i < Buildings.Count; i++)
                {
                    var b = Buildings[i];
                    if (!b.IsAlive || !b.IsConstructed || !b.Spec.IsOrganic || b.Faction != u.Faction) continue;
                    if (b.HpRatio < lowestRatio && Vec2.DistanceSquared(u.Position, b.Center) <= r2)
                    { lowestRatio = b.HpRatio; bestB = b; bestU = null; }
                }
                if (bestU == null && bestB == null) return false;
                float healAmt = 85f * arcaneMult;
                u.SpecialSkill1Cooldown = 10f * cdMult;
                u.CastAnimTimer = 0.50f;
                if (bestU != null)
                {
                    u.LastHealTargetId = bestU.Id;
                    bestU.Hp = Math.Min(bestU.MaxHp, bestU.Hp + healAmt);
                    bestU.HealFlashTimer = 0.65f;
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, bestU.Position, u.Faction, 64f, "TRANSFUSE!"));
                    Events.Add(new SimEvent(SimEventKind.Heal, bestU.Position, u.Faction, healAmt, $"+{(int)healAmt}"));
                }
                else if (bestB != null)
                {
                    bestB.Hp = Math.Min(bestB.MaxHp, bestB.Hp + healAmt);
                    bestB.WorkPulseTimer = 0.65f;
                    Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, bestB.Center, u.Faction, 80f, "TRANSFUSE!"));
                    Events.Add(new SimEvent(SimEventKind.Heal, bestB.Center, u.Faction, healAmt, $"+{(int)healAmt}"));
                }
                return true;
            }

            if (u.Type == UnitType.HiveLeviathan)
            {
                // TECTONIC_GORE: brutal 120px scythe slam damaging ground foes & nearby buildings
                u.SpecialSkill1Cooldown = 12f * cdMult;
                u.AttackAnimTimer = 0.42f;
                u.CastAnimTimer = 0.55f;
                float unitDmg = 62f * arcaneMult;
                DamageEnemiesInRadius(u.Faction, u.Position, 120f, unitDmg, applySlow: true, hitsAir: false, attackerUnitId: u.Id);
                float bldgDmg = 85f * arcaneMult;
                for (int bi = 0; bi < Buildings.Count; bi++)
                {
                    var bd = Buildings[bi];
                    if (!bd.IsAlive || !AreHostile(u.Faction, bd.Faction)) continue;
                    if (DistanceToBuildingFootprint(u.Position, bd) <= 120f + 12f)
                        ApplyDamageToBuilding(bd, bldgDmg, u.Faction);
                }
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 120f, "TECTONIC_GORE!"));
                return true;
            }

            return false;
        }

        public bool CastUnitSpecial2(int unitId)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || (u.IsHero && !u.IsCommander) || u.IsHiddenInside || u.SpecialSkill2Cooldown > 0f) return false;
            var ufs2 = GetFaction(u.Faction);
            float arcaneMult = 1f + ufs2.ArcaneUpgradeLevel * 0.25f;
            float cdMult2 = Math.Max(0.45f, 1f - ufs2.BattleTacticsLevel * 0.18f);

            if (u.IsCommander)
            {
                // WAR BANNER / HIVE CALL: heals & buffs allies (240px) + summons 2 spectral honor guards matching Commander class (28s CD)
                u.SpecialSkill2Cooldown = 28f * cdMult2;
                u.CastAnimTimer = 0.62f;
                HealAndBuffAllies(u.Faction, u.Position, 240f, 45f, 6f);
                bool isXenoCmdr = ufs2.Race == RaceId.XenoHive;
                UnitType guardUnitType = isXenoCmdr
                    ? (u.Type == UnitType.HiveLeviathan ? UnitType.Ravager : UnitType.Scytheling)
                    : u.Type switch
                    {
                        UnitType.PaladinRider => UnitType.PaladinRider,
                        UnitType.HorseArcher => UnitType.HorseArcher,
                        UnitType.KnightRider => UnitType.KnightRider,
                        _ => UnitType.Footman
                    };
                string guardName = isXenoCmdr ? "Broodguard"
                    : guardUnitType switch
                    {
                        UnitType.PaladinRider => "Dawnstrider Guard",
                        UnitType.HorseArcher => "Outrider Guard",
                        UnitType.KnightRider => "Sunlance Guard",
                        _ => "Oathguard"
                    };
                for (int i = 0; i < 2; i++)
                {
                    Vec2 sgPos = u.Position + new Vec2((i == 0 ? -30f : 30f), 20f);
                    Int2 sgTile = Map.WorldToTile(sgPos);
                    if (!Map.IsWalkable(sgTile.X, sgTile.Y)) sgTile = Map.FindNearestWalkableTile(sgTile.X, sgTile.Y, 4);
                    var sg = SpawnUnit(u.Faction, guardUnitType, Map.TileToWorldCenter(sgTile.X, sgTile.Y));
                    sg.IsSummoned = true;
                    sg.SummonLifeRemaining = 24f;
                    sg.Name = guardName;
                }
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 220f, isXenoCmdr ? "HIVE_CALL! [ULT]" : "WAR_BANNER! [ULT]"));
                return true;
            }

            if (u.Type == UnitType.Champion)
            {
                // ASTRAL STORM: fires up to 5 homing FrostBolts + heals self +65 + Shield 55 (18s CD)
                var targets = FindHostilesInRadius(u.Faction, u.Position, 230f, 5);
                u.SpecialSkill2Cooldown = 18f * cdMult2;
                u.CastAnimTimer = 0.58f;
                u.Hp = Math.Min(u.MaxHp, u.Hp + 65f);
                u.ShieldHp = Math.Max(u.ShieldHp, 55f);
                u.ShieldTimer = Math.Max(u.ShieldTimer, 8f);
                u.HealFlashTimer = 0.65f;
                if (targets.Count > 0)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        var t = targets[i % targets.Count];
                        SpawnProjectile(ProjectileKind.FrostBolt, u.Faction, u.Position, t.Id, -1, t.Position, 430f, 36f, true, u.Id);
                    }
                }
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 195f, "ASTRAL_STORM!"));
                return true;
            }

            if (u.Type == UnitType.Acolyte)
            {
                // AEGIS WARD: shields up to 4 friendly units within 185px + heals +18 (14s CD)
                var candidates = new List<UnitEntity>(8);
                float r2 = 185f * 185f;
                for (int i = 0; i < Units.Count; i++)
                {
                    var a = Units[i];
                    if (!a.IsAlive || a.IsHiddenInside || a.Faction != u.Faction) continue;
                    if (Vec2.DistanceSquared(u.Position, a.Position) <= r2) candidates.Add(a);
                }
                if (candidates.Count == 0) return false;
                candidates.Sort((a, b) => a.HpRatio.CompareTo(b.HpRatio));
                u.SpecialSkill2Cooldown = 14f * cdMult2;
                u.CastAnimTimer = 0.50f;
                float shieldAmt = 48f * arcaneMult;
                float healAmt = 18f * arcaneMult;
                int applied = 0;
                for (int i = 0; i < candidates.Count && applied < 4; i++)
                {
                    var a = candidates[i];
                    a.ShieldHp = Math.Max(a.ShieldHp, shieldAmt);
                    a.ShieldTimer = Math.Max(a.ShieldTimer, 8.5f);
                    a.Hp = Math.Min(a.MaxHp, a.Hp + healAmt);
                    a.HealFlashTimer = 0.50f;
                    applied++;
                }
                Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 175f, "WARD"));
                return true;
            }

            if (u.Type == UnitType.Warlock)
            {
                // IGNITE: explosive 130px fiery ring blast around self (14s CD)
                u.SpecialSkill2Cooldown = 14f * cdMult2;
                u.CastAnimTimer = 0.52f;
                DamageEnemiesInRadius(u.Faction, u.Position, 130f, 38f * arcaneMult, applySlow: false, hitsAir: true, attackerUnitId: u.Id);
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 130f, "IGNITE!"));
                return true;
            }

            if (u.Type == UnitType.Cerebrate)
            {
                // SPAWN_BROODLINGS: summon 2 temporary fast Scytheling broodlings (16s CD)
                u.SpecialSkill2Cooldown = 16f * cdMult2;
                u.CastAnimTimer = 0.56f;
                for (int k = 0; k < 2; k++)
                {
                    var br = SpawnUnit(u.Faction, UnitType.Scytheling, SnapWalkableWorldPos(u.Position + new Vec2(k == 0 ? -24f : 24f, 18f), 4));
                    br.IsSummoned = true;
                    br.SummonLifeRemaining = 22f;
                    br.Name = "Broodling";
                }
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, 96f, "BROODLINGS!"));
                Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.2f, "CEREBRATE"));
                return true;
            }

                if (u.Type == UnitType.BroodQueen)
                {
                    // INJECT_LARVA: grants +2 Larva charges to lowest-Larva constructed Overhive under cap (max 4) within 680f (tie-break by distance)
                    BuildingEntity? ov = null;
                    int bestLarva = int.MaxValue;
                    float bestD2 = 680f * 680f;
                    for (int i = 0; i < Buildings.Count; i++)
                    {
                        var b = Buildings[i];
                        if (!b.IsAlive || !b.IsConstructed || b.Faction != u.Faction || b.Type != BuildingType.Overhive || b.LarvaCharges >= 4) continue;
                        float d2 = Vec2.DistanceSquared(u.Position, b.Center);
                        if (d2 > 680f * 680f) continue;
                        if (b.LarvaCharges < bestLarva || (b.LarvaCharges == bestLarva && d2 < bestD2))
                        { bestLarva = b.LarvaCharges; bestD2 = d2; ov = b; }
                    }
                if (ov == null) return false;
                u.SpecialSkill2Cooldown = 18f * cdMult2;
                u.CastAnimTimer = 0.52f;
                ov.LarvaCharges = Math.Min(4, ov.LarvaCharges + 2);
                ov.WorkPulseTimer = 0.85f;
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, ov.Center, u.Faction, 108f, "INJECT_LARVA!"));
                return true;
            }

            return false;
        }
        public int CountIdleWorkers(FactionId faction)
        {
            int c = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == faction && u.IsWorker && u.State == UnitState.Idle && !u.IsHiddenInside) c++;
            }
            return c;
        }

        public int CountCombatUnits(FactionId faction)
        {
            int c = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == faction && u.IsCombatUnit && !u.IsHiddenInside) c++;
            }
            return c;
        }

        public int CountIdleCombatUnits(FactionId faction)
        {
            int c = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == faction && u.IsCombatUnit && !u.IsHiddenInside
                    && u.State == UnitState.Idle && !u.ManualMoveTarget.HasValue && !u.AttackMoveTarget.HasValue) c++;
            }
            return c;
        }

        public List<UnitEntity> GetIdleWorkers(FactionId faction)
        {
            var list = new List<UnitEntity>();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == faction && u.IsWorker && u.State == UnitState.Idle && !u.IsHiddenInside)
                    list.Add(u);
            }
            return list;
        }

        public List<UnitEntity> GetCombatUnits(FactionId faction)
        {
            var list = new List<UnitEntity>();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == faction && u.IsCombatUnit && !u.IsHiddenInside)
                    list.Add(u);
            }
            return list;
        }

        /// <summary>Returns all living non-worker combat units NOT currently assigned to any Officer/Commander company.</summary>
        public List<UnitEntity> GetUnassignedCombatUnits(FactionId faction)
        {
            var list = new List<UnitEntity>();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == faction && u.IsCombatUnit && !u.IsHiddenInside && u.SquadId <= 0)
                    list.Add(u);
            }
            return list;
        }

        /// <summary>Rallies all combat forces (or only unassigned non-worker forces) toward target via smart Attack-Move formation.</summary>
        public int RallyCombatUnits(FactionId faction, Vec2 target, bool unassignedOnly, out List<int> ralliedIds)
        {
            var units = unassignedOnly ? GetUnassignedCombatUnits(faction) : GetCombatUnits(faction);
            ralliedIds = new List<int>(units.Count);
            for (int i = 0; i < units.Count; i++) ralliedIds.Add(units[i].Id);
            if (ralliedIds.Count == 0) return 0;
            IssueGroupAttackMove(ralliedIds, target, FormationKind.Line);
            return ralliedIds.Count;
        }

        public List<UnitEntity> GetIdleCombatUnits(FactionId faction)
        {
            var list = new List<UnitEntity>();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == faction && u.IsCombatUnit && !u.IsHiddenInside
                    && u.State == UnitState.Idle && !u.ManualMoveTarget.HasValue && !u.AttackMoveTarget.HasValue)
                    list.Add(u);
            }
            return list;
        }

        private static int GetUnitFormationRoleTier(UnitEntity u) =>
            (u.CanHeal || u.Spec.IsSiege) ? 2 : (u.Spec.IsRanged ? 1 : 0);

        public static Vec2 ComputeFormationOffset(FormationKind formation, int index, int count, Vec2 forwardDir, int roleTier)
        {
            Vec2 fwd = forwardDir.LengthSquared() > 0.001f ? forwardDir.Normalized() : new Vec2(1f, 0f);
            Vec2 right = new(-fwd.Y, fwd.X);
            if (formation == FormationKind.Wedge)
            {
                if (index == 0) return fwd * 44f;
                float side = (index % 2 == 1) ? -1f : 1f;
                int rank = (index + 1) / 2;
                return fwd * (44f - rank * 34f) + right * (side * rank * 38f);
            }
            if (formation == FormationKind.Box)
            {
                float radius = roleTier == 0 ? 58f : 24f;
                float ang = (index / Math.Max(1f, count)) * MathF.Tau;
                return new Vec2(MathF.Cos(ang) * radius, MathF.Sin(ang) * radius);
            }
            // Line: Melee front (+28), Ranged mid (-20), Healer/Siege rear (-68)
            float depth = roleTier == 0 ? 28f : (roleTier == 1 ? -20f : -68f);
            int cols = Math.Clamp((int)MathF.Ceiling(MathF.Sqrt(Math.Max(1, count))), 1, 8);
            float lateral = ((index % cols) - (cols - 1) * 0.5f) * 44f;
            float rowWrap = (index / cols) * -28f;
            return fwd * (depth + rowWrap) + right * lateral;
        }

        public bool SetSquadFormation(int squadId, FormationKind formation)
        {
            var sq = GetSquad(squadId);
            if (sq == null) return false;
            sq.Formation = formation;
            var lt = GetUnit(sq.LieutenantUnitId);
            Vec2 anchor = (lt != null && lt.IsAlive) ? lt.Position : sq.ZoneCenter;
            Events.Add(new SimEvent(SimEventKind.OrderIssued, anchor, sq.Faction, 0f, $"{sq.Name}: {GameCatalog.GetFormationName(formation)} Formation"));
            return true;
        }

        public bool CycleSquadFormation(int squadId)
        {
            var sq = GetSquad(squadId);
            if (sq == null) return false;
            var next = (FormationKind)(((int)sq.Formation + 1) % 3);
            return SetSquadFormation(squadId, next);
        }

        private List<UnitEntity> SortUnitsForFormation(IReadOnlyList<int> unitIds, out Vec2 centroid)
        {
            var list = new List<UnitEntity>(unitIds.Count);
            Vec2 sum = Vec2.Zero;
            for (int i = 0; i < unitIds.Count; i++)
            {
                var u = GetUnit(unitIds[i]);
                if (u != null && u.IsAlive && !u.IsHiddenInside) { list.Add(u); sum += u.Position; }
            }
            centroid = list.Count > 0 ? sum / list.Count : Vec2.Zero;
            list.Sort((a, b) => GetUnitFormationRoleTier(a).CompareTo(GetUnitFormationRoleTier(b)));
            return list;
        }

        private void SyncOfficerSquadAnchor(UnitEntity u, Vec2 dest, SquadOrderType order)
        {
            if (!u.IsLieutenant || u.SquadId < 0) return;
            var sq = GetSquad(u.SquadId);
            if (sq == null) return;
            sq.ZoneCenter = new Vec2(Math.Clamp(dest.X, 96f, Map.WorldWidth - 96f), Math.Clamp(dest.Y, 96f, Map.WorldHeight - 96f));
            sq.Order = order;
            SetSquadAttachedToCommander(sq, false);
            sq.IsRetreating = false;
        }

        private HashSet<int>? CollectGroupOfficerSquads(IReadOnlyList<int> unitIds, Vec2 dest, SquadOrderType order)
        {
            HashSet<int>? keptSquadIds = null;
            for (int i = 0; i < unitIds.Count; i++)
            {
                var u = GetUnit(unitIds[i]);
                if (u != null && u.IsAlive && !u.IsHiddenInside && u.IsLieutenant && u.SquadId >= 0)
                {
                    keptSquadIds ??= new HashSet<int>();
                    keptSquadIds.Add(u.SquadId);
                    SyncOfficerSquadAnchor(u, dest, order);
                }
            }
            return keptSquadIds;
        }

        private Vec2 ResolveGroupFormationGoal(UnitEntity u, Vec2 centerGoal, Vec2 offsetGoal)
        {
            if (u.Spec.IsFlying) return ResolveExactOrWalkableGoal(u, offsetGoal);
            Vec2 clamped = new(Math.Clamp(offsetGoal.X, 96f, Map.WorldWidth - 96f), Math.Clamp(offsetGoal.Y, 96f, Map.WorldHeight - 96f));
            Int2 cTile = Map.WorldToTile(clamped);
            if (Map.IsWalkable(cTile.X, cTile.Y) && Map.HasWalkableLineOfSight(centerGoal, clamped))
                return clamped;
            // Step inward toward centerGoal so rivers/moats/cliffs never split formation slots onto the opposite bank!
            Vec2 safeCenter = ResolveExactOrWalkableGoal(u, centerGoal);
            float[] blends = { 0.65f, 0.35f };
            for (int bi = 0; bi < blends.Length; bi++)
            {
                float t = blends[bi];
                Vec2 cand = new(safeCenter.X + (clamped.X - safeCenter.X) * t, safeCenter.Y + (clamped.Y - safeCenter.Y) * t);
                Int2 ct = Map.WorldToTile(cand);
                if (Map.IsWalkable(ct.X, ct.Y) && Map.HasWalkableLineOfSight(safeCenter, cand))
                    return cand;
            }
            return safeCenter;
        }

        public int IssueGroupMove(IReadOnlyList<int> unitIds, Vec2 worldPos, FormationKind formation = FormationKind.Line)
        {
            int issued = 0;
            var keptSquads = CollectGroupOfficerSquads(unitIds, worldPos, SquadOrderType.HoldZone);
            var sorted = SortUnitsForFormation(unitIds, out Vec2 centroid);
            Vec2 fwd = (worldPos - centroid).LengthSquared() > 4f ? (worldPos - centroid).Normalized() : new Vec2(1f, 0f);
            int meleeTotal = 0, backTotal = 0;
            if (formation == FormationKind.Box)
                for (int i = 0; i < sorted.Count; i++) if (GetUnitFormationRoleTier(sorted[i]) == 0) meleeTotal++; else backTotal++;
            int meleeIdx = 0, backIdx = 0;
            for (int i = 0; i < sorted.Count; i++)
            {
                int tier = GetUnitFormationRoleTier(sorted[i]);
                Vec2 offset = formation == FormationKind.Box
                    ? ComputeFormationOffset(formation, tier == 0 ? meleeIdx++ : backIdx++, tier == 0 ? meleeTotal : backTotal, fwd, tier)
                    : ComputeFormationOffset(formation, i, sorted.Count, fwd, tier);
                bool keepSq = keptSquads != null && sorted[i].SquadId >= 0 && keptSquads.Contains(sorted[i].SquadId);
                Vec2 goal = ResolveGroupFormationGoal(sorted[i], worldPos, worldPos + offset);
                if (IssueUnitMoveInternal(sorted[i].Id, goal, keepSq)) issued++;
            }
            return issued;
        }

        private void CancelPendingDojoIfEntering(UnitEntity u)
        {
            if (u.State == UnitState.EnteringTraining && u.TrainingBuildingId >= 0)
                CancelDojoTrainee(u.TrainingBuildingId, u.Id);
        }

        public bool IssueUnitAttackMove(int unitId, Vec2 worldPos) => IssueUnitAttackMoveInternal(unitId, worldPos, keepSquad: false);

        private Vec2 ResolveExactOrWalkableGoal(UnitEntity u, Vec2 worldPos)
        {
            Vec2 clamped = new(Math.Clamp(worldPos.X, 96f, Map.WorldWidth - 96f), Math.Clamp(worldPos.Y, 96f, Map.WorldHeight - 96f));
            if (u.Spec.IsFlying) return clamped;
            Int2 cTile = Map.WorldToTile(clamped);
            if (Map.IsWalkable(cTile.X, cTile.Y)) return clamped;
            Int2 wTile = Map.FindNearestWalkableTile(cTile.X, cTile.Y, 6);
            return Map.TileToWorldCenter(wTile.X, wTile.Y);
        }

        private bool IssueUnitAttackMoveInternal(int unitId, Vec2 worldPos, bool keepSquad)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.State == UnitState.TrainingInside || u.IsBurrowed) return false;
            CancelPendingDojoIfEntering(u);
            Vec2 goal = ResolveExactOrWalkableGoal(u, worldPos);
            u.TargetTile = null; u.TargetUnitId = -1; u.TargetBuildingId = -1;
            if (u.IsLieutenant && u.SquadId >= 0) SyncOfficerSquadAnchor(u, goal, SquadOrderType.AttackTarget);
            else if (!keepSquad && u.SquadId >= 0) RemoveUnitFromSquad(u);
            u.ManualMoveTarget = null;
            u.ManualGuardPos = goal;
            u.AttackMoveTarget = goal;
            u.AttackGroundTarget = null;
            u.IsPatrolling = false; u.PatrolAnchorA = null; u.PatrolAnchorB = null; u.WaypointQueue.Clear();
            u.HoldManualPosition = false;
            u.State = UnitState.Moving;
            AssignPath(u, goal);
            if (u.Faction == FactionId.Player) _tutMovedOrAttacked = true;
            Events.Add(new SimEvent(SimEventKind.OrderIssued, goal, u.Faction, 0f, $"{u.DisplayName}: Attack-Move"));
            return true;
        }

        public bool IssueUnitPatrol(int unitId, Vec2 worldPos) => IssueUnitPatrolInternal(unitId, worldPos, keepSquad: false);

        private bool IssueUnitPatrolInternal(int unitId, Vec2 worldPos, bool keepSquad)
        {
            if (!float.IsFinite(worldPos.X) || !float.IsFinite(worldPos.Y)) return false;
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.State == UnitState.TrainingInside || u.IsBurrowed) return false;
            CancelPendingDojoIfEntering(u);
            Vec2 goal = ResolveExactOrWalkableGoal(u, worldPos);
            u.TargetTile = null; u.TargetUnitId = -1; u.TargetBuildingId = -1;
            if (u.IsLieutenant && u.SquadId >= 0) SyncOfficerSquadAnchor(u, goal, SquadOrderType.HuntArea);
            else if (!keepSquad && u.SquadId >= 0) RemoveUnitFromSquad(u);
            u.ManualMoveTarget = null;
            u.AttackGroundTarget = null;
            u.WaypointQueue.Clear();
            u.PatrolAnchorA = u.Position;
            u.PatrolAnchorB = goal;
            u.IsPatrolling = true;
            u.AttackMoveTarget = goal;
            u.HoldManualPosition = false;
            u.State = UnitState.Moving;
            AssignPath(u, goal);
            Events.Add(new SimEvent(SimEventKind.OrderIssued, goal, u.Faction, 0f, $"{u.DisplayName}: Patrol"));
            return true;
        }

        public int IssueGroupPatrol(IReadOnlyList<int> unitIds, Vec2 worldPos, FormationKind formation = FormationKind.Line)
        {
            int issued = 0;
            var keptSquads = CollectGroupOfficerSquads(unitIds, worldPos, SquadOrderType.HuntArea);
            var sorted = SortUnitsForFormation(unitIds, out Vec2 centroid);
            Vec2 fwd = (worldPos - centroid).LengthSquared() > 4f ? (worldPos - centroid).Normalized() : new Vec2(1f, 0f);
            int meleeTotal = 0, backTotal = 0;
            if (formation == FormationKind.Box)
                for (int i = 0; i < sorted.Count; i++) if (GetUnitFormationRoleTier(sorted[i]) == 0) meleeTotal++; else backTotal++;
            int meleeIdx = 0, backIdx = 0;
            for (int i = 0; i < sorted.Count; i++)
            {
                int tier = GetUnitFormationRoleTier(sorted[i]);
                Vec2 offset = formation == FormationKind.Box
                    ? ComputeFormationOffset(formation, tier == 0 ? meleeIdx++ : backIdx++, tier == 0 ? meleeTotal : backTotal, fwd, tier)
                    : ComputeFormationOffset(formation, i, sorted.Count, fwd, tier);
                bool keepSq = keptSquads != null && sorted[i].SquadId >= 0 && keptSquads.Contains(sorted[i].SquadId);
                Vec2 goal = ResolveGroupFormationGoal(sorted[i], worldPos, worldPos + offset);
                if (IssueUnitPatrolInternal(sorted[i].Id, goal, keepSq)) issued++;
            }
            return issued;
        }

        public bool EnqueueUnitWaypoint(int unitId, Vec2 worldPos, bool attackMove) =>
            EnqueueUnitWaypointInternal(unitId, worldPos, attackMove, keepSquad: false);

        private bool EnqueueUnitWaypointInternal(int unitId, Vec2 worldPos, bool attackMove, bool keepSquad)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.State == UnitState.TrainingInside) return false;
            // If a Company member is marching to squad.ZoneCenter (no individual ManualMoveTarget yet), preserve Point A before queueing Point B!
            if (keepSquad && !u.ManualMoveTarget.HasValue && !u.AttackMoveTarget.HasValue && u.TargetUnitId < 0 && u.TargetBuildingId < 0 && u.SquadId >= 0)
            {
                var sq = GetSquad(u.SquadId);
                if (sq != null && Vec2.Distance(u.Position, sq.ZoneCenter) > 48f)
                {
                    Vec2 curLeg = ResolveExactOrWalkableGoal(u, sq.ZoneCenter);
                    if (sq.Order == SquadOrderType.AttackTarget || sq.Order == SquadOrderType.HuntArea) u.AttackMoveTarget = curLeg;
                    else u.ManualMoveTarget = curLeg;
                }
            }
            if (!u.ManualMoveTarget.HasValue && !u.AttackMoveTarget.HasValue && u.TargetUnitId < 0 && u.TargetBuildingId < 0)
                return attackMove ? IssueUnitAttackMoveInternal(unitId, worldPos, keepSquad) : IssueUnitMoveInternal(unitId, worldPos, keepSquad);
            if (u.WaypointQueue.Count >= 6) return false;
            Vec2 goal = ResolveExactOrWalkableGoal(u, worldPos);
            u.IsPatrolling = false; u.PatrolAnchorA = null; u.PatrolAnchorB = null;
            u.WaypointQueue.Add((goal, attackMove));
            return true;
        }

        public int EnqueueGroupWaypoint(IReadOnlyList<int> unitIds, Vec2 worldPos, bool attackMove, FormationKind formation = FormationKind.Line)
        {
            int queued = 0;
            // Snapshot officer squad membership BEFORE updating ZoneCenter so EnqueueUnitWaypointInternal preserves Point A before queueing Point B!
            HashSet<int>? officerSquadIds = null;
            for (int i = 0; i < unitIds.Count; i++)
            {
                var lu = GetUnit(unitIds[i]);
                if (lu != null && lu.IsAlive && !lu.IsHiddenInside && lu.IsLieutenant && lu.SquadId >= 0)
                {
                    officerSquadIds ??= new HashSet<int>();
                    officerSquadIds.Add(lu.SquadId);
                }
            }
            var sorted = SortUnitsForFormation(unitIds, out Vec2 centroid);
            Vec2 fwd = (worldPos - centroid).LengthSquared() > 4f ? (worldPos - centroid).Normalized() : new Vec2(1f, 0f);
            int meleeTotal = 0, backTotal = 0;
            if (formation == FormationKind.Box)
                for (int i = 0; i < sorted.Count; i++) if (GetUnitFormationRoleTier(sorted[i]) == 0) meleeTotal++; else backTotal++;
            int meleeIdx = 0, backIdx = 0;
            for (int i = 0; i < sorted.Count; i++)
            {
                int tier = GetUnitFormationRoleTier(sorted[i]);
                Vec2 offset = formation == FormationKind.Box
                    ? ComputeFormationOffset(formation, tier == 0 ? meleeIdx++ : backIdx++, tier == 0 ? meleeTotal : backTotal, fwd, tier)
                    : ComputeFormationOffset(formation, i, sorted.Count, fwd, tier);
                bool keepSq = officerSquadIds != null && sorted[i].SquadId >= 0 && officerSquadIds.Contains(sorted[i].SquadId);
                Vec2 goal = ResolveGroupFormationGoal(sorted[i], worldPos, worldPos + offset);
                if (EnqueueUnitWaypointInternal(sorted[i].Id, goal, attackMove, keepSq)) queued++;
            }
            if (officerSquadIds != null)
                CollectGroupOfficerSquads(unitIds, worldPos, attackMove ? SquadOrderType.AttackTarget : SquadOrderType.HoldZone);
            return queued;
        }

        private bool AdvanceWaypointOrPatrol(UnitEntity u)
        {
            if (u.WaypointQueue.Count > 0)
            {
                var next = u.WaypointQueue[0];
                u.WaypointQueue.RemoveAt(0);
                if (next.AttackMove) { u.ManualMoveTarget = null; u.AttackMoveTarget = next.Pos; }
                else { u.AttackMoveTarget = null; u.ManualMoveTarget = next.Pos; }
                if (u.IsCombatUnit) u.ManualGuardPos = next.Pos;
                u.State = UnitState.Moving;
                AssignPath(u, next.Pos);
                return true;
            }
            if (u.IsPatrolling && u.PatrolAnchorA.HasValue && u.PatrolAnchorB.HasValue)
            {
                var prevA = u.PatrolAnchorA.Value;
                var prevB = u.PatrolAnchorB.Value;
                u.PatrolAnchorA = prevB;
                u.PatrolAnchorB = prevA;
                u.ManualMoveTarget = null;
                u.AttackMoveTarget = prevA;
                if (u.IsCombatUnit) u.ManualGuardPos = prevA;
                u.State = UnitState.Moving;
                AssignPath(u, prevA);
                return true;
            }
            return false;
        }

        public int IssueGroupAttackMove(IReadOnlyList<int> unitIds, Vec2 worldPos, FormationKind formation = FormationKind.Line)
        {
            int issued = 0;
            var keptSquads = CollectGroupOfficerSquads(unitIds, worldPos, SquadOrderType.AttackTarget);
            var sorted = SortUnitsForFormation(unitIds, out Vec2 centroid);
            Vec2 fwd = (worldPos - centroid).LengthSquared() > 4f ? (worldPos - centroid).Normalized() : new Vec2(1f, 0f);
            int meleeTotal = 0, backTotal = 0;
            if (formation == FormationKind.Box)
                for (int i = 0; i < sorted.Count; i++) if (GetUnitFormationRoleTier(sorted[i]) == 0) meleeTotal++; else backTotal++;
            int meleeIdx = 0, backIdx = 0;
            for (int i = 0; i < sorted.Count; i++)
            {
                int tier = GetUnitFormationRoleTier(sorted[i]);
                Vec2 offset = formation == FormationKind.Box
                    ? ComputeFormationOffset(formation, tier == 0 ? meleeIdx++ : backIdx++, tier == 0 ? meleeTotal : backTotal, fwd, tier)
                    : ComputeFormationOffset(formation, i, sorted.Count, fwd, tier);
                bool keepSq = keptSquads != null && sorted[i].SquadId >= 0 && keptSquads.Contains(sorted[i].SquadId);
                Vec2 goal = ResolveGroupFormationGoal(sorted[i], worldPos, worldPos + offset);
                if (IssueUnitAttackMoveInternal(sorted[i].Id, goal, keepSq)) issued++;
            }
            return issued;
        }

        public int IssueGroupAttackUnit(IReadOnlyList<int> unitIds, int targetUnitId)
        {
            var target = GetUnit(targetUnitId);
            if (target == null || !target.IsAlive || target.IsHiddenInside) return 0;
            bool anyValid = false;
            for (int i = 0; i < unitIds.Count; i++)
            {
                var cu = GetUnit(unitIds[i]);
                if (cu != null && cu.IsAlive && !cu.IsHiddenInside && cu.IsCombatUnit && AreHostile(cu.Faction, target.Faction) && IsUnitDetected(target, cu.Faction))
                { anyValid = true; break; }
            }
            if (!anyValid) return 0;
            var keptSquads = CollectGroupOfficerSquads(unitIds, target.Position, SquadOrderType.AttackTarget);
            int issued = 0;
            for (int i = 0; i < unitIds.Count; i++)
            {
                var u = GetUnit(unitIds[i]);
                if (u == null || !u.IsAlive || u.IsHiddenInside || !u.IsCombatUnit || !AreHostile(u.Faction, target.Faction) || !IsUnitDetected(target, u.Faction)) continue;
                bool keepSq = keptSquads != null && u.SquadId >= 0 && keptSquads.Contains(u.SquadId);
                if (CanAttackUnit(u, target))
                {
                    if (IssueUnitAttackUnitInternal(u.Id, targetUnitId, keepSq)) issued++;
                }
                else
                {
                    // Mixed-army advance: melee/siege units march to battle zone instead of standing idle when right-clicking a flyer!
                    IssueUnitAttackMoveInternal(u.Id, target.Position, keepSq);
                }
            }
            return issued;
        }

        public int IssueGroupAttackBuilding(IReadOnlyList<int> unitIds, int targetBuildingId)
        {
            var bld = GetBuilding(targetBuildingId);
            if (bld == null || !bld.IsAlive) return 0;
            var keptSquads = CollectGroupOfficerSquads(unitIds, bld.Center, SquadOrderType.AttackTarget);
            int issued = 0;
            for (int i = 0; i < unitIds.Count; i++)
            {
                var u = GetUnit(unitIds[i]);
                if (u == null || !u.IsAlive || u.IsHiddenInside || !u.IsCombatUnit) continue;
                bool keepSq = keptSquads != null && u.SquadId >= 0 && keptSquads.Contains(u.SquadId);
                if (IssueUnitAttackBuildingInternal(u.Id, targetBuildingId, keepSq)) issued++;
            }
            return issued;
        }

        public int IssueGroupHold(IReadOnlyList<int> unitIds)
        {
            int issued = 0;
            HashSet<int>? keptSquads = null;
            for (int i = 0; i < unitIds.Count; i++)
            {
                var lu = GetUnit(unitIds[i]);
                if (lu != null && lu.IsAlive && !lu.IsHiddenInside && lu.IsLieutenant && lu.SquadId >= 0)
                {
                    keptSquads ??= new HashSet<int>();
                    keptSquads.Add(lu.SquadId);
                    SyncOfficerSquadAnchor(lu, lu.Position, SquadOrderType.HoldZone);
                }
            }
            for (int i = 0; i < unitIds.Count; i++)
            {
                var u = GetUnit(unitIds[i]);
                if (u == null || !u.IsAlive || u.IsHiddenInside) continue;
                CancelPendingDojoIfEntering(u);
                u.Path.Clear();
                u.Velocity = Vec2.Zero;
                ClearTransientOrders(u);
                u.TargetUnitId = -1;
                u.TargetBuildingId = -1;
                u.TargetTile = null;
                u.MoveGoal = u.Position;
                bool keepSq = keptSquads != null && u.SquadId >= 0 && keptSquads.Contains(u.SquadId);
                if (!u.IsLieutenant && !keepSq && u.SquadId >= 0) RemoveUnitFromSquad(u);
                u.HoldManualPosition = true;
                u.State = UnitState.Idle;
                issued++;
            }
            return issued;
        }

        public int IssueGroupStop(IReadOnlyList<int> unitIds)
        {
            int issued = 0;
            HashSet<int>? keptSquads = null;
            for (int i = 0; i < unitIds.Count; i++)
            {
                var lu = GetUnit(unitIds[i]);
                if (lu != null && lu.IsAlive && !lu.IsHiddenInside && lu.IsLieutenant && lu.SquadId >= 0)
                {
                    keptSquads ??= new HashSet<int>();
                    keptSquads.Add(lu.SquadId);
                    SyncOfficerSquadAnchor(lu, lu.Position, SquadOrderType.HoldZone);
                }
            }
            for (int i = 0; i < unitIds.Count; i++)
            {
                var u = GetUnit(unitIds[i]);
                if (u == null || !u.IsAlive || u.IsHiddenInside) continue;
                CancelPendingDojoIfEntering(u);
                u.Path.Clear();
                u.Velocity = Vec2.Zero;
                ClearTransientOrders(u);
                u.TargetUnitId = -1;
                u.TargetBuildingId = -1;
                u.MoveGoal = u.Position;
                bool keepSq = keptSquads != null && u.SquadId >= 0 && keptSquads.Contains(u.SquadId);
                if (!u.IsLieutenant && !keepSq && u.SquadId >= 0) RemoveUnitFromSquad(u);
                if (u.IsWorker)
                {
                    u.TargetTile = null;
                    u.HoldManualPosition = true;
                }
                u.State = UnitState.Idle;
                issued++;
            }
            return issued;
        }

        public string ComputeMatchRating(MatchStatus status, FactionId faction = FactionId.Player)
        {
            if (IsSurvivalMode)
                return SurvivalWave >= 10 ? "S" : (SurvivalWave >= 6 ? "A" : (SurvivalWave >= 3 ? "B" : "C"));
            var st = GetFactionStats(faction);
            int pts = st.Slain * 2 + st.Razed * 15 + st.Trained * 3;
            if (status != MatchStatus.Victory) return pts >= 45 ? "B" : "C";
            if (ElapsedTime < 600f) pts += 25;
            return pts >= 90 ? "S" : (pts >= 50 ? "A" : "B");
        }

        public int AssignAllIdleWorkersToAuto(FactionId faction)
        {
            int count = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.Faction != faction || !u.IsWorker || u.IsHiddenInside) continue;
                if (u.State != UnitState.Idle) continue;
                u.HoldManualPosition = false;
                u.ManualDutyOverride = false;
                u.ManualMoveTarget = null;
                u.AssignedDuty = WorkerDuty.Auto;
                u.TargetTile = null;
                u.TargetBuildingId = -1;
                count++;
            }
            if (count > 0)
            {
                var kp = GetKeep(faction);
                if (kp != null)
                    Events.Add(new SimEvent(SimEventKind.OrderIssued, kp.Center, faction, count, $"{count} idle worker(s) sent to work"));
            }
            return count;
        }

        public bool IssueUnitMove(int unitId, Vec2 worldPos) => IssueUnitMoveInternal(unitId, worldPos, keepSquad: false);

        private bool IssueUnitMoveInternal(int unitId, Vec2 worldPos, bool keepSquad)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.State == UnitState.TrainingInside || u.IsBurrowed) return false;
            CancelPendingDojoIfEntering(u);
            Vec2 goal = ResolveExactOrWalkableGoal(u, worldPos);

            u.TargetTile = null;
            u.TargetUnitId = -1;
            u.TargetBuildingId = -1;
            // Sync officer's squad anchor so Lieutenants NEVER snap back to Keep; detach solo soldiers whose officer wasn't moved!
            if (u.IsLieutenant && u.SquadId >= 0) SyncOfficerSquadAnchor(u, goal, SquadOrderType.HoldZone);
            else if (!keepSquad && u.SquadId >= 0) RemoveUnitFromSquad(u);
            // Workers park as Idle (HoldManualPosition=true); combat units guard their new post without freezing!
            u.HoldManualPosition = u.IsWorker;
            u.ManualMoveTarget = goal;
            u.ManualGuardPos = u.IsCombatUnit ? goal : null;
            u.AttackMoveTarget = null;
            u.AttackGroundTarget = null;
            u.IsPatrolling = false; u.PatrolAnchorA = null; u.PatrolAnchorB = null; u.WaypointQueue.Clear();
            u.State = UnitState.Moving;
            AssignPath(u, goal);
            if (u.Faction == FactionId.Player) _tutMovedOrAttacked = true;
            Events.Add(new SimEvent(SimEventKind.OrderIssued, goal, u.Faction, 0f, $"{u.DisplayName}: Move"));
            return true;
        }

        // Direct Move command for an entire Lieutenant squad (keeps formation)
        public bool IssueSquadMove(int squadId, Vec2 worldPos)
        {
            var sq = GetSquad(squadId);
            if (sq == null) return false;
            ClearSquadUnitOverrides(sq);
            return IssueSquadOrder(squadId, SquadOrderType.HoldZone, worldPos, manualOverride: true);
        }

        private void ClearSquadUnitOverrides(SquadEntity sq)
        {
            void ResetMember(UnitEntity? m)
            {
                if (m == null || !m.IsAlive || m.IsHiddenInside || m.State is UnitState.EnteringTraining or UnitState.TrainingInside) return;
                ClearTransientOrders(m);
                m.TargetUnitId = -1;
                m.TargetBuildingId = -1;
            }
            ResetMember(GetUnit(sq.LieutenantUnitId));
            for (int i = 0; i < sq.MemberIds.Count; i++)
                ResetMember(GetUnit(sq.MemberIds[i]));
        }

        // Set building Rally Point (Keep/Overhive snaps 1-tile onto Timber/Ore; combat buildings can rally onto a Hero/Officer!)
        public bool SetBuildingRallyPoint(int buildingId, Vec2 worldPos)
        {
            var b = GetBuilding(buildingId);
            if (b == null || !b.IsAlive || !b.IsConstructed || !b.SupportsRallyPoint) return false;
            Vec2 clamped = new(Math.Clamp(worldPos.X, 96f, Map.WorldWidth - 96f), Math.Clamp(worldPos.Y, 96f, Map.WorldHeight - 96f));
            Int2 rawTile = Map.WorldToTile(clamped);
            TileKind rawKind = Map.GetTile(rawTile.X, rawTile.Y);
            if (b.Type is BuildingType.Keep or BuildingType.Overhive)
            {
                Int2? resSnap = null;
                TileKind resKind = TileKind.Grass;
                if ((rawKind is TileKind.Forest or TileKind.OreVein) && Map.GetResource(rawTile.X, rawTile.Y) > 0)
                {
                    resSnap = rawTile;
                    resKind = rawKind;
                }
                else
                {
                    // Forgiving 1-tile resource snap so near-misses on trees/ore still auto-harvest!
                    float bestResD = 42f;
                    int[] rdx = { 0, 1, -1, 0, 1, -1, 1, -1 };
                    int[] rdy = { 1, 0, 0, -1, 1, -1, -1, 1 };
                    for (int ri = 0; ri < 8; ri++)
                    {
                        Int2 nt = new(rawTile.X + rdx[ri], rawTile.Y + rdy[ri]);
                        if (!Map.InBounds(nt.X, nt.Y)) continue;
                        TileKind nk = Map.GetTile(nt.X, nt.Y);
                        if ((nk is not (TileKind.Forest or TileKind.OreVein)) || Map.GetResource(nt.X, nt.Y) <= 0) continue;
                        float d = Vec2.Distance(clamped, Map.TileToWorldCenter(nt.X, nt.Y));
                        if (d < bestResD) { bestResD = d; resSnap = nt; resKind = nk; }
                    }
                }
                if (resSnap.HasValue)
                {
                    Int2 rTile = resSnap.Value;
                    if (!Map.HasAdjacentWalkable(rTile.X, rTile.Y))
                    {
                        var reachable = Map.FindNearestResourceTile(Map.TileToWorldCenter(rTile.X, rTile.Y), resKind, 6);
                        if (reachable.HasValue) rTile = reachable.Value;
                    }
                    b.RallyResourceTile = rTile;
                    b.RallyResourceKind = resKind;
                    b.RallyTargetUnitId = -1;
                    b.RallyPoint = Map.TileToWorldCenter(rTile.X, rTile.Y);
                    string tag = resKind == TileKind.OreVein ? "Ore" : "Timber";
                    Events.Add(new SimEvent(SimEventKind.OrderIssued, b.RallyPoint, b.Faction, 0f, $"{b.Spec.ShortName} Rally -> {tag}"));
                    return true;
                }
            }
            b.RallyResourceTile = null;
            b.RallyResourceKind = TileKind.Grass;
            // Rally combat production buildings directly onto a friendly Hero/Officer/Unit!
            UnitEntity? followUnit = null;
            float bestFollowD = 42f;
            for (int i = 0; i < Units.Count; i++)
            {
                var fu = Units[i];
                if (!fu.IsAlive || fu.IsHiddenInside || fu.Faction != b.Faction || !fu.IsCombatUnit) continue;
                float d = Vec2.Distance(clamped, fu.Position);
                if (d < bestFollowD) { bestFollowD = d; followUnit = fu; }
            }
            if (followUnit != null && b.Type is not (BuildingType.Keep or BuildingType.Overhive))
            {
                b.RallyTargetUnitId = followUnit.Id;
                b.RallyPoint = followUnit.Position;
                Events.Add(new SimEvent(SimEventKind.OrderIssued, followUnit.Position, b.Faction, 0f, $"{b.Spec.ShortName} Rally -> {followUnit.DisplayName}"));
                return true;
            }
            b.RallyTargetUnitId = -1;
            Int2 tile = rawTile;
            if (!Map.IsWalkable(tile.X, tile.Y))
                tile = Map.FindNearestWalkableTile(tile.X, tile.Y, 6);
            b.RallyPoint = Map.TileToWorldCenter(tile.X, tile.Y);
            Events.Add(new SimEvent(SimEventKind.OrderIssued, b.RallyPoint, b.Faction, 0f, $"{b.Spec.ShortName} Rally Set"));
            return true;
        }

        private Vec2 ResolveBuildingRallyDest(BuildingEntity b, UnitEntity spawnedUnit)
        {
            if (b.RallyTargetUnitId >= 0)
            {
                var follow = GetUnit(b.RallyTargetUnitId);
                if (follow != null && follow.IsAlive && follow.Faction == b.Faction)
                {
                    if (follow.IsHiddenInside)
                    {
                        var dojo = GetBuilding(follow.TrainingBuildingId);
                        return SnapWalkableWorldPos(dojo?.Center ?? follow.Position, 6);
                    }
                    Vec2 dest = (follow.Spec.IsFlying && !spawnedUnit.Spec.IsFlying)
                        ? SnapWalkableWorldPos(follow.Position, 6)
                        : follow.Position;
                    if (!follow.Spec.IsFlying) b.RallyPoint = follow.Position;
                    if (CanJoinSquadAsMember(spawnedUnit) && !spawnedUnit.Spec.IsSiege && !spawnedUnit.Spec.IsFlying && spawnedUnit.SquadId < 0 && follow.SquadId >= 0)
                    {
                        var fSq = GetSquad(follow.SquadId);
                        if (fSq != null && fSq.MemberIds.Count < GameCatalog.MaxSquadMembers)
                            AddUnitToSquad(spawnedUnit, fSq);
                    }
                    return dest;
                }
                b.RallyTargetUnitId = -1;
            }
            if (DistanceToBuildingFootprint(b.RallyPoint, b) <= 28f)
                return spawnedUnit.Position;
            return b.RallyPoint;
        }

        public BuildingEntity? GetActiveUpgradeBuilding(FactionId faction, UpgradeKind kind)
        {
            if (kind == UpgradeKind.None) return null;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.IsConstructed && b.Faction == faction && b.ActiveUpgrade == kind)
                    return b;
            }
            return null;
        }

        public bool HasUpgradeInProgress(FactionId faction, UpgradeKind kind) => GetActiveUpgradeBuilding(faction, kind) != null;

        public bool ResearchUpgrade(FactionId faction, UpgradeKind kind)
        {
            if (kind == UpgradeKind.None) return false;
            if (!IsUpgradeUnlockedInCampaign(faction, kind)) return false;
            FactionState fs = GetFaction(faction);
            int maxT = faction == FactionId.Player ? ActiveMaxKeepTier : ActiveEnemyMaxKeepTier;
            if (kind == UpgradeKind.KeepTierUpgrade && ActiveMissionId > 0 && fs.KeepTier >= maxT)
                return false;
            BuildingType reqType = GameCatalog.GetUpgradeRequiredBuilding(kind, fs.Race);
            BuildingEntity? host = null;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.IsConstructed && b.Faction == faction && b.Type == reqType && b.ActiveUpgrade == UpgradeKind.None)
                { host = b; break; }
            }
            if (host == null) return false;
            if (HasUpgradeInProgress(faction, kind)) return false;

            int curLv = fs.GetUpgradeLevel(kind);
            if (curLv >= GameCatalog.GetMaxUpgradeLevel(kind)) return false;
            var (t, o) = GameCatalog.GetUpgradeCost(kind, curLv);
            if (fs.Timber < t || fs.Ore < o) return false;

            fs.Timber -= t; fs.Ore -= o;
            host.ActiveUpgrade = kind;
            host.UpgradeTotalTime = GameCatalog.GetUpgradeTime(kind, curLv);
            host.UpgradeTimer = host.UpgradeTotalTime;
            host.WorkPulseTimer = 0.5f;
            Events.Add(new SimEvent(SimEventKind.OrderIssued, host.Center, faction, 0f, $"Researching {GameCatalog.GetUpgradeShortName(kind, fs.Race)} Lv.{curLv + 1}..."));
            return true;
        }

        public bool ResearchWeaponUpgrade(FactionId faction) => ResearchUpgrade(faction, UpgradeKind.Weapons);
        public bool ResearchArmorUpgrade(FactionId faction) => ResearchUpgrade(faction, UpgradeKind.Armor);

        public bool StartTowerUpgrade(int buildingId, TowerUpgradeMode mode, FactionId? requester = null)
        {
            if (mode == TowerUpgradeMode.None) return false;
            var b = GetBuilding(buildingId);
            if (b == null || !b.IsAlive || !b.IsConstructed) return false;
            if (requester.HasValue && b.Faction != requester.Value) return false;
            if (b.TowerMode != TowerUpgradeMode.None || b.PendingTowerUpgrade != TowerUpgradeMode.None) return false;
            var allowed = GameCatalog.GetTowerUpgradeModes(b.Type);
            bool valid = false;
            for (int i = 0; i < allowed.Length; i++)
                if (allowed[i] == mode) { valid = true; break; }
            if (!valid) return false;

            FactionState fs = GetFaction(b.Faction);
            var (t, o) = GameCatalog.GetTowerUpgradeCost(mode);
            if (fs.Timber < t || fs.Ore < o) return false;

            fs.Timber -= t;
            fs.Ore -= o;
            b.PendingTowerUpgrade = mode;
            b.TowerUpgradeTotalTime = GameCatalog.GetTowerUpgradeTime(mode);
            b.TowerUpgradeTimer = b.TowerUpgradeTotalTime;
            b.WorkPulseTimer = 0.6f;
            if (b.Faction == FactionId.Player) _tutUpgradedTower = true;
            Events.Add(new SimEvent(SimEventKind.OrderIssued, b.Center, b.Faction, 0f, $"Upgrading to {GameCatalog.GetTowerUpgradeName(mode)}..."));
            return true;
        }

        public bool IssueSquadOrder(int squadId, SquadOrderType order, Vec2 zoneCenter, float zoneRadius = 220f, bool manualOverride = true)
        {
            var squad = GetSquad(squadId);
            if (squad == null) return false;
            bool orderChanged = squad.Order != order;
            squad.Order = order;
            squad.ZoneRadius = Math.Clamp(zoneRadius, 120f, 380f);
            if (manualOverride || orderChanged) squad.IsRetreating = false;
            if (manualOverride) SetSquadAttachedToCommander(squad, false);
            if (squad.Faction == FactionId.Player && manualOverride) _tutMovedOrAttacked = true;

            if (order == SquadOrderType.GuardCamp)
                squad.ZoneCenter = GetKeep(squad.Faction)?.Center ?? zoneCenter;
            else
                squad.ZoneCenter = new Vec2(Math.Clamp(zoneCenter.X, 96f, Map.WorldWidth - 96f), Math.Clamp(zoneCenter.Y, 96f, Map.WorldHeight - 96f));

            if (manualOverride || orderChanged)
                ClearSquadUnitOverrides(squad);

            if (manualOverride)
                Events.Add(new SimEvent(SimEventKind.SquadOrder, squad.ZoneCenter, squad.Faction, 0f, $"{squad.Name}: {order}"));
            return true;
        }

        private static bool CanJoinSquadAsMember(UnitEntity u) =>
            u.IsAlive && !u.IsHiddenInside && !u.IsBurrowed && !u.IsSummoned && !u.IsMilitia && !u.IsWorker
            && u.IsCombatUnit && !u.IsLieutenant && u.State != UnitState.EnteringTraining;

        public int RecruitNearestToSquad(int squadId, int maxToRecruit = 2)
        {
            var squad = GetSquad(squadId);
            if (squad == null) return 0;
            var lt = GetUnit(squad.LieutenantUnitId);
            Vec2 anchor = (lt != null && lt.IsAlive && !lt.IsHiddenInside) ? lt.Position : squad.ZoneCenter;
            int added = 0;
            while (squad.MemberIds.Count < GameCatalog.MaxSquadMembers && added < maxToRecruit)
            {
                UnitEntity? best = null;
                float bestDistSq = float.MaxValue;
                for (int i = 0; i < Units.Count; i++)
                {
                    var u = Units[i];
                    if (u.Faction != squad.Faction || u.SquadId >= 0 || !CanJoinSquadAsMember(u)) continue;
                    float d2 = Vec2.DistanceSquared(anchor, u.Position);
                    if (d2 < bestDistSq) { bestDistSq = d2; best = u; }
                }
                if (best == null) break;
                ClearTransientOrders(best);
                AddUnitToSquad(best, squad);
                added++;
            }
            return added;
        }

        public bool JoinNearestSquad(int unitId)
        {
            var u = GetUnit(unitId);
            if (u == null || !CanJoinSquadAsMember(u)) return false;
            SquadEntity? best = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < Squads.Count; i++)
            {
                var sq = Squads[i];
                if (sq.Faction != u.Faction || sq.MemberIds.Count >= GameCatalog.MaxSquadMembers) continue;
                var lt = GetUnit(sq.LieutenantUnitId);
                Vec2 sqAnchor = (lt != null && lt.IsAlive && !lt.IsHiddenInside) ? lt.Position : sq.ZoneCenter;
                float d2 = Vec2.DistanceSquared(u.Position, sqAnchor);
                if (d2 < bestDistSq) { bestDistSq = d2; best = sq; }
            }
            if (best == null) return false;
            ClearTransientOrders(u);
            AddUnitToSquad(u, best);
            return true;
        }

        public bool AssignUnitToSquad(int unitId, int squadId)
        {
            var u = GetUnit(unitId);
            var sq = GetSquad(squadId);
            if (u == null || sq == null || u.Faction != sq.Faction || !CanJoinSquadAsMember(u))
                return false;
            if (u.SquadId == sq.Id) return true;
            if (sq.MemberIds.Count >= GameCatalog.MaxSquadMembers) return false;
            ClearTransientOrders(u);
            AddUnitToSquad(u, sq);
            Events.Add(new SimEvent(SimEventKind.OrderIssued, u.Position, u.Faction, 0f, $"{u.DisplayName} -> {sq.Name}"));
            return true;
        }

        public bool LeaveSquad(int unitId)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.IsLieutenant || u.SquadId < 0) return false;
            RemoveUnitFromSquad(u);
            ClearTransientOrders(u);
            u.HoldManualPosition = true;
            Events.Add(new SimEvent(SimEventKind.OrderIssued, u.Position, u.Faction, 0f, $"{u.DisplayName}: Detached"));
            return true;
        }

        public SquadEntity? FormCompanyFromUnits(FactionId faction, IReadOnlyList<int> unitIds, out int assignedCount)
        {
            assignedCount = 0;
            if (GetFactionSquads(faction).Count >= 4) return null;
            var candidates = new List<UnitEntity>();
            for (int i = 0; i < unitIds.Count; i++)
            {
                var u = GetUnit(unitIds[i]);
                if (u == null || !u.IsAlive || u.IsHiddenInside || u.State == UnitState.EnteringTraining || u.Faction != faction || u.IsWorker || !u.IsCombatUnit || u.IsMilitia || u.IsSummoned || u.IsLieutenant) continue;
                if (!candidates.Contains(u)) candidates.Add(u);
            }
            if (candidates.Count == 0) return null;

            // Never promote Heroes (free permanent +35% HP/+20% DMG exploit!), flying units (except Cerebrate), suicide BileBombers, or fragile Siege engines to Lieutenant!
            UnitEntity? leader = null;
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (c.IsHero || (c.Spec.IsFlying && c.Type != UnitType.Cerebrate) || c.Type == UnitType.BileBomber || (c.Spec.IsSiege && c.Type != UnitType.HiveLeviathan)) continue;
                if (leader == null || c.Spec.Tier > leader.Spec.Tier || (c.Spec.Tier == leader.Spec.Tier && c.MaxHp > leader.MaxHp))
                    leader = c;
            }
            if (leader == null) return null;
            RemoveUnitFromSquad(leader);
            ClearTransientOrders(leader);
            var squad = PromoteUnitInternal(leader);
            // Hold right where the player formed this group (centroid of selected units if walkable, else leader position) — never yank back to base!
            float sumX = 0f, sumY = 0f;
            for (int i = 0; i < candidates.Count; i++) { sumX += candidates[i].Position.X; sumY += candidates[i].Position.Y; }
            Vec2 centroid = candidates.Count > 0 ? new Vec2(sumX / candidates.Count, sumY / candidates.Count) : leader.Position;
            Int2 cTile = Map.WorldToTile(centroid);
            Vec2 formCenter = Map.IsWalkable(cTile.X, cTile.Y) ? centroid : leader.Position;
            squad.Order = SquadOrderType.HoldZone;
            squad.ZoneCenter = new Vec2(Math.Clamp(formCenter.X, 96f, Map.WorldWidth - 96f), Math.Clamp(formCenter.Y, 96f, Map.WorldHeight - 96f));
            SetSquadAttachedToCommander(squad, false);
            assignedCount = 1;
            for (int i = 0; i < candidates.Count && squad.MemberIds.Count < GameCatalog.MaxSquadMembers; i++)
            {
                var m = candidates[i];
                if (m.Id == leader.Id) continue;
                ClearTransientOrders(m);
                m.TargetUnitId = -1;
                m.TargetBuildingId = -1;
                AddUnitToSquad(m, squad);
                assignedCount++;
            }
            Events.Add(new SimEvent(SimEventKind.Promoted, leader.Position, faction, 0f, $"Formed {squad.Name} ({assignedCount})"));
            return squad;
        }

        public int AssignUnitsToSquad(FactionId faction, IReadOnlyList<int> unitIds, int targetSquadId)
        {
            var sq = GetSquad(targetSquadId);
            if (sq == null || sq.Faction != faction) return 0;
            int moved = 0;
            for (int i = 0; i < unitIds.Count && sq.MemberIds.Count < GameCatalog.MaxSquadMembers; i++)
            {
                var u = GetUnit(unitIds[i]);
                if (u == null || u.Faction != faction || !CanJoinSquadAsMember(u)) continue;
                if (u.SquadId == sq.Id) continue;
                ClearTransientOrders(u);
                AddUnitToSquad(u, sq);
                moved++;
            }
            if (moved > 0)
                Events.Add(new SimEvent(SimEventKind.OrderIssued, sq.ZoneCenter, faction, 0f, $"Assigned {moved} -> {sq.Name}"));
            return moved;
        }

        public int SplitUnitsFromCompanies(FactionId faction, IReadOnlyList<int> unitIds)
        {
            int detached = 0;
            for (int i = 0; i < unitIds.Count; i++)
            {
                var u = GetUnit(unitIds[i]);
                if (u == null || u.Faction != faction || !u.IsAlive || u.IsLieutenant || u.SquadId < 0) continue;
                if (LeaveSquad(u.Id)) detached++;
            }
            return detached;
        }

        private void DemoteLieutenantToSoldier(UnitEntity u)
        {
            if (u.Rank != OfficerRank.Lieutenant) return;
            u.Rank = OfficerRank.Soldier;
            u.LtArchetype = LieutenantArchetype.None;
            if (u.IsHero && !u.IsCustomScaledBoss)
            {
                RecalculateHeroStats(u);
                return;
            }
            u.MaxHp = MathF.Max(u.Spec.MaxHp, MathF.Round(u.MaxHp / GameCatalog.LieutenantHpMult));
            u.Hp = Math.Clamp(u.Hp, 1f, u.MaxHp);
            u.AttackDamage = MathF.Max(u.Spec.AttackDamage, MathF.Round(u.AttackDamage / GameCatalog.LieutenantDamageMult));
        }

        private void RemoveSquadAndPruneCommanders(SquadEntity sq)
        {
            Squads.Remove(sq);
            for (int ci = 0; ci < Commanders.Count; ci++)
                Commanders[ci].AttachedSquadIds.Remove(sq.Id);
        }

        public int MergeSquadInto(int sourceSquadId, int targetSquadId)
        {
            if (sourceSquadId == targetSquadId) return 0;
            var src = GetSquad(sourceSquadId);
            var dst = GetSquad(targetSquadId);
            if (src == null || dst == null || src.Faction != dst.Faction) return 0;
            var srcLeader = GetUnit(src.LieutenantUnitId);
            if (srcLeader != null && srcLeader.Rank == OfficerRank.Commander) return 0; // never dissolve Commander's company
            int moved = 0;
            var copy = new List<int>(src.MemberIds);
            for (int i = 0; i < copy.Count && dst.MemberIds.Count < GameCatalog.MaxSquadMembers; i++)
            {
                var u = GetUnit(copy[i]);
                if (u == null || !u.IsAlive || u.IsWorker || u.IsHiddenInside || u.State == UnitState.EnteringTraining) continue;
                if (u.Id == src.LieutenantUnitId && copy.Count > 1) continue; // move leader only if last member
                src.MemberIds.Remove(u.Id);
                ClearTransientOrders(u);
                u.TargetUnitId = -1;
                u.TargetBuildingId = -1;
                u.SquadId = dst.Id;
                if (!dst.MemberIds.Contains(u.Id)) dst.MemberIds.Add(u.Id);
                if (u.Rank == OfficerRank.Lieutenant && u.Id != dst.LieutenantUnitId)
                    DemoteLieutenantToSoldier(u);
                moved++;
            }
            if (src.MemberIds.Count == 0 && src.LieutenantUnitId < 0)
                RemoveSquadAndPruneCommanders(src);
            else if (src.MemberIds.Count == 0 && src.LieutenantUnitId >= 0)
            {
                var oldLt = GetUnit(src.LieutenantUnitId);
                if (oldLt == null || !oldLt.IsAlive)
                {
                    RemoveSquadAndPruneCommanders(src);
                }
                else if (dst.MemberIds.Count < GameCatalog.MaxSquadMembers)
                {
                    ClearTransientOrders(oldLt);
                    oldLt.TargetUnitId = -1;
                    oldLt.TargetBuildingId = -1;
                    oldLt.SquadId = dst.Id;
                    DemoteLieutenantToSoldier(oldLt);
                    if (!dst.MemberIds.Contains(oldLt.Id)) dst.MemberIds.Add(oldLt.Id);
                    moved++;
                    RemoveSquadAndPruneCommanders(src);
                }
            }
            else if (src.MemberIds.Count == 1 && src.MemberIds[0] == src.LieutenantUnitId && dst.MemberIds.Count < GameCatalog.MaxSquadMembers)
            {
                var oldLt = GetUnit(src.LieutenantUnitId);
                if (oldLt != null && oldLt.IsAlive)
                {
                    src.MemberIds.Clear();
                    ClearTransientOrders(oldLt);
                    oldLt.TargetUnitId = -1;
                    oldLt.TargetBuildingId = -1;
                    oldLt.SquadId = dst.Id;
                    DemoteLieutenantToSoldier(oldLt);
                    if (!dst.MemberIds.Contains(oldLt.Id)) dst.MemberIds.Add(oldLt.Id);
                    moved++;
                }
                RemoveSquadAndPruneCommanders(src);
            }
            if (moved > 0)
                Events.Add(new SimEvent(SimEventKind.OrderIssued, dst.ZoneCenter, dst.Faction, moved, $"Merged {moved} into {dst.Name}"));
            return moved;
        }

        public SquadEntity? SplitSquadHalf(int squadId, out int movedCount)
        {
            movedCount = 0;
            var sq = GetSquad(squadId);
            if (sq == null || sq.MemberIds.Count < 2) return null;
            var nonLtIds = new List<int>(sq.MemberIds.Count);
            for (int i = 0; i < sq.MemberIds.Count; i++)
                if (sq.MemberIds[i] != sq.LieutenantUnitId) nonLtIds.Add(sq.MemberIds[i]);
            if (nonLtIds.Count == 0) return null;
            int splitCount = Math.Max(1, nonLtIds.Count / 2);
            var halfIds = new List<int>(splitCount);
            for (int i = nonLtIds.Count - splitCount; i < nonLtIds.Count; i++)
                halfIds.Add(nonLtIds[i]);
            if (GetFactionSquads(sq.Faction).Count < 4)
            {
                var created = FormCompanyFromUnits(sq.Faction, halfIds, out movedCount);
                if (created != null) return created;
            }
            movedCount = SplitUnitsFromCompanies(sq.Faction, halfIds);
            return null;
        }

        public int GatherNearbyToSquad(int squadId, float radius = 480f)
        {
            var sq = GetSquad(squadId);
            if (sq == null) return 0;
            var lt = GetUnit(sq.LieutenantUnitId);
            Vec2 anchor = (lt != null && lt.IsAlive && !lt.IsHiddenInside) ? lt.Position : sq.ZoneCenter;
            float r2 = radius * radius;
            var eligible = new List<(UnitEntity Unit, float DistSq)>();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Faction != sq.Faction || u.SquadId >= 0 || !CanJoinSquadAsMember(u)) continue;
                float d2 = Vec2.DistanceSquared(anchor, u.Position);
                if (d2 <= r2) eligible.Add((u, d2));
            }
            eligible.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
            int added = 0;
            for (int i = 0; i < eligible.Count && sq.MemberIds.Count < GameCatalog.MaxSquadMembers; i++)
            {
                var u = eligible[i].Unit;
                ClearTransientOrders(u);
                AddUnitToSquad(u, sq);
                added++;
            }
            if (added > 0)
                Events.Add(new SimEvent(SimEventKind.SquadOrder, anchor, sq.Faction, 0f, $"{sq.Name}: Gathered {added}"));
            return added;
        }

        public int GatherNearbyCombatUnitsUnderNearestOfficer(FactionId faction, Vec2 nearWorldPos, out SquadEntity? officerSquad, float radius = 480f)
        {
            officerSquad = null;
            SquadEntity? best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Squads.Count; i++)
            {
                var sq = Squads[i];
                if (sq.Faction != faction || sq.MemberIds.Count >= GameCatalog.MaxSquadMembers) continue;
                var lt = GetUnit(sq.LieutenantUnitId);
                if (lt == null || !lt.IsAlive || lt.IsHiddenInside) continue;
                float score = Vec2.Distance(nearWorldPos, lt.Position) - (lt.IsCommander ? 180f : 0f);
                if (score < bestScore) { bestScore = score; best = sq; }
            }
            if (best == null) return 0;
            officerSquad = best;
            var leader = GetUnit(best.LieutenantUnitId);
            Vec2 officerPos = leader?.Position ?? best.ZoneCenter;
            float r2 = radius * radius;
            var eligible = new List<(UnitEntity Unit, float DistSq)>();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Faction != faction || u.SquadId >= 0 || !CanJoinSquadAsMember(u)) continue;
                float dNear = Vec2.DistanceSquared(nearWorldPos, u.Position);
                float dOff = Vec2.DistanceSquared(officerPos, u.Position);
                float d2 = MathF.Min(dNear, dOff);
                if (d2 <= r2) eligible.Add((u, d2));
            }
            eligible.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
            int added = 0;
            for (int i = 0; i < eligible.Count && best.MemberIds.Count < GameCatalog.MaxSquadMembers; i++)
            {
                var u = eligible[i].Unit;
                ClearTransientOrders(u);
                AddUnitToSquad(u, best);
                added++;
            }
            if (added > 0)
                Events.Add(new SimEvent(SimEventKind.SquadOrder, officerPos, faction, 0f, $"{best.Name}: Gathered {added}"));
            return added;
        }

        public void ToggleSquadAutoRecruit(int squadId)
        {
            var sq = GetSquad(squadId);
            if (sq != null) sq.AutoRecruit = !sq.AutoRecruit;
        }

        public void AdjustDutyTarget(FactionId faction, WorkerDuty duty, int delta)
        {
            var fs = GetFaction(faction);
            switch (duty)
            {
                case WorkerDuty.GatherTimber: fs.DesiredTimberWorkers = Math.Clamp(fs.DesiredTimberWorkers + delta, 0, 12); break;
                case WorkerDuty.MineOre: fs.DesiredOreWorkers = Math.Clamp(fs.DesiredOreWorkers + delta, 0, 12); break;
                case WorkerDuty.BuildAndRepair: fs.DesiredBuilderWorkers = Math.Clamp(fs.DesiredBuilderWorkers + delta, 0, 6); break;
            }
            RebalanceWorkerDuties(faction);
        }

        public bool SetWorkerDuty(int unitId, WorkerDuty duty)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.IsHiddenInside || !u.IsWorker || u.State == UnitState.TrainingInside) return false;
            CancelPendingDojoIfEntering(u);
            u.AssignedDuty = duty;
            u.ManualDutyOverride = duty != WorkerDuty.Auto;
            u.HoldManualPosition = false;
            u.ManualMoveTarget = null;
            u.TargetTile = null;
            u.TargetBuildingId = -1;
            u.State = UnitState.Idle;
            return true;
        }

        public bool OrderWorkerToGatherTile(int unitId, Int2 tile, bool manualOverride = true)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.IsHiddenInside || !u.IsWorker || u.IsMilitia) return false;
            if (u.State == UnitState.TrainingInside) return false;
            TileKind kind = Map.GetTile(tile.X, tile.Y);
            if (kind != TileKind.Forest && kind != TileKind.OreVein) return false;
            if (Map.GetResource(tile.X, tile.Y) <= 0) return false;
            if (!Map.HasAdjacentWalkable(tile.X, tile.Y))
            {
                var edgeTile = Map.FindNearestResourceTile(Map.TileToWorldCenter(tile.X, tile.Y), kind, 6);
                if (!edgeTile.HasValue) return false;
                tile = edgeTile.Value;
            }
            CancelPendingDojoIfEntering(u);
            _workerBlockedTile.Remove(u.Id);

            u.AssignedDuty = kind == TileKind.Forest ? WorkerDuty.GatherTimber : WorkerDuty.MineOre;
            if (manualOverride) u.ManualDutyOverride = true;
            ClearTransientOrders(u);
            u.TargetBuildingId = -1;
            u.TargetUnitId = -1;
            u.TargetTile = tile;
            var drop = u.CarriedAmount > 0 ? FindNearestDropOff(u.Faction, u.Position, u.CarriedResourceKind) : null;
            if (drop != null)
            {
                u.State = UnitState.ReturningResource;
                AssignPath(u, NearestPointAroundBuilding(drop, u.Position));
            }
            else
            {
                u.State = UnitState.Gathering;
                AssignPath(u, NearestAdjacentWalkable(tile, u.Position));
            }
            Events.Add(new SimEvent(SimEventKind.OrderIssued, Map.TileToWorldCenter(tile.X, tile.Y), u.Faction, 0f,
                $"{u.DisplayName}: {(kind == TileKind.Forest ? "Chop Timber" : "Mine Ore")}"));
            return true;
        }

        public bool OrderWorkerToBuildOrRepair(int unitId, int buildingId)
        {
            var u = GetUnit(unitId);
            var b = GetBuilding(buildingId);
            if (u == null || !u.IsAlive || u.IsHiddenInside || !u.IsWorker || u.IsMilitia) return false;
            if (u.State == UnitState.TrainingInside) return false;
            if (b == null || !b.IsAlive || b.Faction != u.Faction) return false;
            if (b.Spec.IsOrganic && (b.IsConstructed || b.IsMorphing)) return false;
            if (b.IsConstructed && b.Hp >= b.MaxHp) return false;
            CancelPendingDojoIfEntering(u);
            _workerBlockedBuilding.Remove(u.Id);

            u.AssignedDuty = WorkerDuty.BuildAndRepair;
            u.ManualDutyOverride = true;
            ClearTransientOrders(u);
            u.TargetTile = null;
            u.TargetUnitId = -1;
            u.TargetBuildingId = b.Id;
            u.State = UnitState.Building;
            AssignPath(u, NearestPointAroundBuilding(b, u.Position));
            Events.Add(new SimEvent(SimEventKind.OrderIssued, b.Center, u.Faction, 0f,
                $"{u.DisplayName}: {(b.IsConstructed ? "Repair" : "Build")} {b.Spec.ShortName}"));
            return true;
        }

        public bool OrderWorkerReturnResources(int unitId)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.IsHiddenInside || !u.IsWorker || u.CarriedAmount <= 0) return false;
            if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) return false;
            var dropOff = FindNearestDropOff(u.Faction, u.Position, u.CarriedResourceKind);
            if (dropOff == null) return false;

            ClearTransientOrders(u);
            u.TargetUnitId = -1;
            u.TargetBuildingId = -1;
            u.State = UnitState.ReturningResource;
            AssignPath(u, NearestPointAroundBuilding(dropOff, u.Position));
            Events.Add(new SimEvent(SimEventKind.OrderIssued, dropOff.Center, u.Faction, 0f, $"{u.DisplayName}: Return Cargo"));
            return true;
        }

        public bool IssueUnitAttackUnit(int unitId, int targetUnitId) => IssueUnitAttackUnitInternal(unitId, targetUnitId, keepSquad: false);

        private bool IssueUnitAttackUnitInternal(int unitId, int targetUnitId, bool keepSquad)
        {
            var u = GetUnit(unitId);
            var target = GetUnit(targetUnitId);
            if (u == null || !u.IsAlive || u.IsHiddenInside || !u.IsCombatUnit) return false;
            if (target == null || !target.IsAlive || target.IsHiddenInside || !AreHostile(u.Faction, target.Faction)) return false;
            if (!IsUnitDetected(target, u.Faction)) return false;
            if (!CanAttackUnit(u, target)) return false;
            CancelPendingDojoIfEntering(u);

            if (u.IsLieutenant && u.SquadId >= 0) SyncOfficerSquadAnchor(u, target.Position, SquadOrderType.AttackTarget);
            else if (!keepSquad && u.SquadId >= 0) RemoveUnitFromSquad(u);
            ClearTransientOrders(u);
            if (u.IsBurrowed && Vec2.Distance(u.Position, target.Position) > GetEffectiveUnitRange(u) + target.Spec.Radius)
            {
                u.IsBurrowed = false;
                Events.Add(new SimEvent(SimEventKind.OrderIssued, u.Position, u.Faction, 0f, "XENO_UNBURROW"));
            }
            u.TargetBuildingId = -1;
            u.TargetTile = null;
            u.TargetUnitId = targetUnitId;
            // Keep ManualGuardPos on battle spot so surviving warriors switch to Attack-Move & finish the enemy pack when target dies!
            u.ManualGuardPos = target.Position;
            u.State = UnitState.Combat;
            AssignPath(u, target.Position);
            if (u.Faction == FactionId.Player) _tutMovedOrAttacked = true;
            Events.Add(new SimEvent(SimEventKind.OrderIssued, target.Position, u.Faction, 0f, $"{u.DisplayName}: Attack {target.DisplayName}"));
            return true;
        }

        public bool IssueUnitAttackBuilding(int unitId, int targetBuildingId) => IssueUnitAttackBuildingInternal(unitId, targetBuildingId, keepSquad: false);

        private bool IssueUnitAttackBuildingInternal(int unitId, int targetBuildingId, bool keepSquad)
        {
            var u = GetUnit(unitId);
            var target = GetBuilding(targetBuildingId);
            if (u == null || !u.IsAlive || u.IsHiddenInside || !u.IsCombatUnit) return false;
            if (target == null || !target.IsAlive || !AreHostile(u.Faction, target.Faction)) return false;
            CancelPendingDojoIfEntering(u);

            if (u.IsLieutenant && u.SquadId >= 0) SyncOfficerSquadAnchor(u, target.Center, SquadOrderType.AttackTarget);
            else if (!keepSquad && u.SquadId >= 0) RemoveUnitFromSquad(u);
            ClearTransientOrders(u);
            if (u.IsBurrowed && DistanceToBuildingFootprint(u.Position, target) > GetEffectiveUnitRange(u) + u.Spec.Radius + 12f)
            {
                u.IsBurrowed = false;
                Events.Add(new SimEvent(SimEventKind.OrderIssued, u.Position, u.Faction, 0f, "XENO_UNBURROW"));
            }
            u.TargetUnitId = -1;
            u.TargetTile = null;
            u.TargetBuildingId = targetBuildingId;
            Vec2 approach = NearestPointAroundBuilding(target, u.Position);
            u.ManualGuardPos = target.Center;
            u.State = UnitState.Combat;
            AssignPath(u, approach);
            if (u.Faction == FactionId.Player) _tutMovedOrAttacked = true;
            Events.Add(new SimEvent(SimEventKind.OrderIssued, target.Center, u.Faction, 0f, $"{u.DisplayName}: Siege {target.Spec.ShortName}"));
            return true;
        }

        public bool IssueUnitAttackGround(int unitId, Vec2 worldPos)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || u.IsHiddenInside || !u.CanAttackGround) return false;
            CancelPendingDojoIfEntering(u);
            Vec2 clamped = new(Math.Clamp(worldPos.X, 48f, Map.WorldWidth - 48f), Math.Clamp(worldPos.Y, 48f, Map.WorldHeight - 48f));
            u.TargetTile = null;
            u.TargetUnitId = -1;
            u.TargetBuildingId = -1;
            u.ManualMoveTarget = null;
            u.AttackMoveTarget = null;
            u.IsPatrolling = false;
            u.PatrolAnchorA = null;
            u.PatrolAnchorB = null;
            u.WaypointQueue.Clear();
            u.HoldManualPosition = true;
            u.AttackGroundTarget = clamped;
            if (u.IsBurrowed && Vec2.Distance(u.Position, clamped) > GetEffectiveUnitRange(u))
            {
                u.IsBurrowed = false;
                Events.Add(new SimEvent(SimEventKind.OrderIssued, u.Position, u.Faction, 0f, "XENO_UNBURROW"));
            }
            u.State = UnitState.Combat;
            AssignPath(u, clamped);
            if (u.Faction == FactionId.Player) _tutMovedOrAttacked = true;
            Events.Add(new SimEvent(SimEventKind.OrderIssued, clamped, u.Faction, 0f, $"{u.DisplayName}: Bombard Ground"));
            return true;
        }

        public bool IssueSquadAttackTarget(int squadId, Vec2 worldPos, int targetUnitId = -1, int targetBuildingId = -1)
        {
            var sq = GetSquad(squadId);
            if (sq == null) return false;
            IssueSquadOrder(squadId, SquadOrderType.AttackTarget, worldPos, manualOverride: true);

            void ApplyFocus(UnitEntity? m)
            {
                if (m == null || !m.IsAlive || m.IsHiddenInside || !m.IsCombatUnit || m.State == UnitState.EnteringTraining) return;
                ClearTransientOrders(m);
                if (targetUnitId >= 0)
                {
                    var tu = GetUnit(targetUnitId);
                    if (tu != null && tu.IsAlive && !tu.IsHiddenInside && AreHostile(m.Faction, tu.Faction) && IsUnitDetected(tu, m.Faction) && CanAttackUnit(m, tu))
                    {
                        m.TargetUnitId = targetUnitId;
                        m.TargetBuildingId = -1;
                        m.ManualGuardPos = tu.Position;
                    }
                    else if (tu != null && tu.IsAlive && IsUnitDetected(tu, m.Faction))
                    {
                        m.ManualGuardPos = tu.Position;
                    }
                }
                else if (targetBuildingId >= 0)
                {
                    var tb = GetBuilding(targetBuildingId);
                    if (tb != null && tb.IsAlive && AreHostile(m.Faction, tb.Faction))
                    {
                        m.TargetBuildingId = targetBuildingId;
                        m.TargetUnitId = -1;
                        m.ManualGuardPos = tb.Center;
                    }
                }
            }

            ApplyFocus(GetUnit(sq.LieutenantUnitId));
            for (int i = 0; i < sq.MemberIds.Count; i++)
                ApplyFocus(GetUnit(sq.MemberIds[i]));
            return true;
        }

        public void AssignWorkersToResourceTile(FactionId faction, Int2 tile)
        {
            TileKind kind = Map.GetTile(tile.X, tile.Y);
            if (kind != TileKind.Forest && kind != TileKind.OreVein) return;
            if (!Map.HasAdjacentWalkable(tile.X, tile.Y))
            {
                var edgeTile = Map.FindNearestResourceTile(Map.TileToWorldCenter(tile.X, tile.Y), kind, 6);
                if (!edgeTile.HasValue) return;
                tile = edgeTile.Value;
            }
            WorkerDuty duty = kind == TileKind.Forest ? WorkerDuty.GatherTimber : WorkerDuty.MineOre;
            int assigned = 0;
            for (int i = 0; i < Units.Count && assigned < 2; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Faction != faction || !u.IsWorker || u.IsMilitia) continue;
                if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) continue;
                if (u.AssignedDuty == duty || u.State == UnitState.Idle)
                {
                    ClearTransientOrders(u);
                    _workerBlockedTile.Remove(u.Id);
                    u.AssignedDuty = duty; u.TargetTile = tile;
                    var drop = u.CarriedAmount > 0 ? FindNearestDropOff(u.Faction, u.Position, u.CarriedResourceKind) : null;
                    if (drop != null)
                    {
                        u.State = UnitState.ReturningResource;
                        AssignPath(u, NearestPointAroundBuilding(drop, u.Position));
                    }
                    else
                    {
                        u.State = UnitState.Gathering;
                        AssignPath(u, NearestAdjacentWalkable(tile, u.Position));
                    }
                    assigned++;
                }
            }
        }

        private void AddUnitToSquad(UnitEntity u, SquadEntity squad)
        {
            RemoveUnitFromSquad(u);
            u.HoldManualPosition = false;
            u.ManualGuardPos = null;
            if (!squad.MemberIds.Contains(u.Id)) squad.MemberIds.Add(u.Id);
            u.SquadId = squad.Id;
        }

        private void RemoveUnitFromSquad(UnitEntity u)
        {
            if (u.SquadId < 0) return;
            GetSquad(u.SquadId)?.MemberIds.Remove(u.Id);
            u.SquadId = -1;
        }

        // ---- MAIN SIMULATION STEP ----

        public void Step(float rawDt)
        {
            if (Status != MatchStatus.Playing || rawDt <= 0f) return;
            float dt = Math.Min(rawDt, 0.1f) * Math.Max(0f, SimSpeed);
            if (dt <= 0f) return;

            ElapsedTime += dt;
            for (int fi = 0; fi < 2; fi++)
                if (_exhaustionAlertCooldown[fi] > 0f) _exhaustionAlertCooldown[fi] = Math.Max(0f, _exhaustionAlertCooldown[fi] - dt);
            if (Player.CallToArmsCooldown > 0f) Player.CallToArmsCooldown = Math.Max(0f, Player.CallToArmsCooldown - dt);
            if (Enemy.CallToArmsCooldown > 0f) Enemy.CallToArmsCooldown = Math.Max(0f, Enemy.CallToArmsCooldown - dt);
            for (int fi = 0; fi < 2; fi++)
            {
                if (_alertTimerByFaction[fi] > 0f) _alertTimerByFaction[fi] = Math.Max(0f, _alertTimerByFaction[fi] - dt);
                for (int ac = 0; ac < 6; ac++)
                    if (_alertCategoryCooldown[fi, ac] > 0f) _alertCategoryCooldown[fi, ac] = Math.Max(0f, _alertCategoryCooldown[fi, ac] - dt);
            }

            UpdateAuras(dt);
            UpdateBuildings(dt);

            _dutyRebalanceTimer -= dt;
            if (_dutyRebalanceTimer <= 0f)
            {
                _dutyRebalanceTimer = 1.25f;
                RebalanceWorkerDuties(FactionId.Player);
                if (DisableEnemyAi) RebalanceWorkerDuties(FactionId.Enemy);
            }

            _autoRepairTimer -= dt;
            if (_autoRepairTimer <= 0f)
            {
                _autoRepairTimer = 2.5f;
                if (Player.Race == RaceId.IronCrown && Player.AutoRepairEnabled)
                    TryAutoAssignRepair(FactionId.Player);
                if (DisableEnemyAi && Enemy.Race == RaceId.IronCrown && Enemy.AutoRepairEnabled)
                    TryAutoAssignRepair(FactionId.Enemy);
            }

            _commanderTimer -= dt;
            if (_commanderTimer <= 0f) { _commanderTimer = 2.5f; UpdateCommanders(); }

            Map.ClearTileCongestion();
            for (int ci = 0; ci < Units.Count; ci++)
            {
                var cu = Units[ci];
                if (!cu.IsAlive || cu.IsHiddenInside || cu.IsBurrowed || cu.Spec.IsFlying) continue;
                Int2 ct = Map.WorldToTile(cu.Position);
                Map.AddTileCongestion(ct.X, ct.Y);
            }

            UpdateSquads(dt);
            RebuildUnitSpatialGrid();
            UpdateUnits(dt);
            ApplySoftSeparation(dt);
            UpdateProjectiles(dt);
            UpdateRelicPickups(dt);
            UpdateShrines(dt);
            UpdateControlBeacons(dt);
            CheckNeutralCampsCleared();
            UpdateWeather(dt);
            UpdateEnemyStrategicAi(dt);
            if (IsSurvivalMode) UpdateSurvivalWaves(dt);
            if (IsTutorialMode) UpdateTutorialProgress();
            UpdateCampaignEvents(dt);
            UpdateMultiStageObjectives(dt);
            UpdateAllyAi(dt);
            UpdateSideQuest();
            _timelineTimer += dt;
            if (_timelineTimer >= 15f)
            {
                _timelineTimer = 0f;
                SampleTimelinePoint();
            }
            int curArmy = 0, curEnemyArmy = 0;
            for (int ai = 0; ai < Units.Count; ai++)
            {
                if (!Units[ai].IsAlive) continue;
                if (Units[ai].Faction == FactionId.Player) curArmy++;
                else if (Units[ai].Faction == FactionId.Enemy) curEnemyArmy++;
            }
            if (curArmy > PeakArmySize) PeakArmySize = curArmy;
            if (curEnemyArmy > EnemyPeakArmySize) EnemyPeakArmySize = curEnemyArmy;
            for (int ci = 0; ci < CreepNodes.Count; ci++)
                if (CreepNodes[ci].IsAlive) CreepNodes[ci].PulsePhase += dt * 3.0f;
            CleanupDeadEntities();
            RefreshPopulation();

            _fogUpdateTimer -= dt;
            if (_fogUpdateTimer <= 0f) { _fogUpdateTimer = 0.2f; UpdateFogOfWar(); }

            CheckVictoryDefeat();
        }

        private void UpdateCommanders()
        {
            for (int i = Commanders.Count - 1; i >= 0; i--)
            {
                var cmdr = Commanders[i];
                var cu = GetUnit(cmdr.CommanderUnitId);
                if (cu == null || !cu.IsAlive) { Commanders.RemoveAt(i); continue; }

                var keep = GetKeep(cmdr.Faction);
                var enemyKeep = GetKeep(cmdr.Faction == FactionId.Player ? FactionId.Enemy : FactionId.Player);
                if (keep == null) continue;

                int idx = 0;
                for (int s = 0; s < Squads.Count; s++)
                {
                    var sq = Squads[s];
                    if (sq.Faction != cmdr.Faction || !sq.AttachedToCommander) continue;
                    idx++;

                    switch (cmdr.Directive)
                    {
                        case CommanderDirective.DefendRealm:
                            var (fAlertT, fAlertPos, fAlertCat) = GetAlertState(cmdr.Faction);
                            bool isBaseDefenseAlert = fAlertCat is AlertCategory.Keep or AlertCategory.Expansion or AlertCategory.BaseBuilding or AlertCategory.Workers;
                            if (fAlertT > 0.5f && isBaseDefenseAlert)
                                IssueSquadOrder(sq.Id, SquadOrderType.HuntArea, fAlertPos, 210f, manualOverride: false);
                            else
                            {
                                var threat = FindNearestHostileUnit(cmdr.Faction, keep.Center, 420f);
                                if (threat != null)
                                    IssueSquadOrder(sq.Id, SquadOrderType.HuntArea, threat.Position, 210f, manualOverride: false);
                                else
                                    IssueSquadOrder(sq.Id, SquadOrderType.GuardCamp, keep.Center, 230f, manualOverride: false);
                            }
                            break;

                        case CommanderDirective.CreepAndLevel:
                            Vec2? camp = FindNearestLivingCamp(sq.ZoneCenter);
                            if (camp.HasValue)
                                IssueSquadOrder(sq.Id, SquadOrderType.HuntArea, camp.Value, 220f, manualOverride: false);
                            else
                                IssueSquadOrder(sq.Id, SquadOrderType.HuntArea, new Vec2(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f), 260f, manualOverride: false);
                            break;

                        case CommanderDirective.ExpandAndFortify:
                            if (Map.ExpansionOreTiles.Count > 0)
                            {
                                _expSortScratch.Clear();
                                for (int ei = 0; ei < Map.ExpansionOreTiles.Count; ei++)
                                {
                                    var et = Map.ExpansionOreTiles[ei];
                                    Vec2 ew = Map.TileToWorldCenter(et.X, et.Y);
                                    float dOwn = Vec2.DistanceSquared(keep.Center, ew);
                                    if (enemyKeep != null && dOwn > Vec2.DistanceSquared(enemyKeep.Center, ew)) continue;
                                    _expSortScratch.Add((et, dOwn));
                                }
                                if (_expSortScratch.Count == 0)
                                {
                                    for (int ei = 0; ei < Map.ExpansionOreTiles.Count; ei++)
                                    {
                                        var et = Map.ExpansionOreTiles[ei];
                                        _expSortScratch.Add((et, Vec2.DistanceSquared(keep.Center, Map.TileToWorldCenter(et.X, et.Y))));
                                    }
                                }
                                _expSortScratch.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
                                var exp = _expSortScratch[(idx - 1) % _expSortScratch.Count].Tile;
                                IssueSquadOrder(sq.Id, SquadOrderType.HoldZone, Map.TileToWorldCenter(exp.X, exp.Y), 210f, manualOverride: false);
                            }
                            break;

                        case CommanderDirective.GrandAssault:
                            if (enemyKeep != null)
                                IssueSquadOrder(sq.Id, SquadOrderType.AttackTarget, enemyKeep.Center, 260f, manualOverride: false);
                            break;
                    }
                }
            }
        }

        private Vec2? FindNearestLivingCamp(Vec2 from)
        {
            Vec2? best = null;
            float bestD2 = float.MaxValue;
            for (int i = 0; i < _campStates.Count; i++)
            {
                if (_campStates[i].Rewarded) continue;
                float d2 = Vec2.DistanceSquared(from, _campStates[i].Center);
                if (d2 < bestD2) { bestD2 = d2; best = _campStates[i].Center; }
            }
            return best;
        }

        private void CheckNeutralCampsCleared()
        {
            for (int i = 0; i < _campStates.Count; i++)
            {
                if (_campStates[i].Rewarded) continue;
                Vec2 center = _campStates[i].Center;
                bool anyAlive = false;
                if (_campGuardIds.TryGetValue(i, out var gIds) && gIds.Count > 0)
                {
                    for (int gi = 0; gi < gIds.Count; gi++)
                    {
                        var gu = GetUnit(gIds[gi]);
                        if (gu != null && gu.IsAlive) { anyAlive = true; break; }
                    }
                }
                else
                {
                    for (int u = 0; u < Units.Count; u++)
                    {
                        var unit = Units[u];
                        if (!unit.IsAlive || unit.Faction != FactionId.Neutral) continue;
                        if (Vec2.DistanceSquared(unit.Position, center) <= 220f * 220f
                            || (unit.ManualGuardPos.HasValue && Vec2.DistanceSquared(unit.ManualGuardPos.Value, center) <= 120f * 120f))
                        { anyAlive = true; break; }
                    }
                }
                if (!anyAlive)
                {
                    _campStates[i] = (center, true);
                    FactionId winner = FactionId.Player;
                    float bestP = float.MaxValue, bestE = float.MaxValue;
                    for (int u = 0; u < Units.Count; u++)
                    {
                        var fu = Units[u];
                        if (!fu.IsAlive || fu.IsHiddenInside || (fu.Faction != FactionId.Player && fu.Faction != FactionId.Enemy)) continue;
                        float d2 = Vec2.DistanceSquared(fu.Position, center);
                        if (fu.Faction == FactionId.Player && d2 < bestP) bestP = d2;
                        else if (fu.Faction == FactionId.Enemy && d2 < bestE) bestE = d2;
                    }
                    if (bestE < bestP && bestE <= 520f * 520f) winner = FactionId.Enemy;
                    FactionState winFs = GetFaction(winner);
                    var owned = new HashSet<RelicKind>();
                    for (int h = 0; h < Units.Count; h++)
                        if (Units[h].Faction == winner && Units[h].IsHero)
                            foreach (var rel in Units[h].Relics) owned.Add(rel);
                    foreach (var fh in winFs.FallenHeroes)
                        foreach (var rel in fh.Relics) owned.Add(rel);
                    foreach (var dr in RelicDrops)
                        if (!dr.Collected) owned.Add(dr.Kind);
                    var pool = new List<RelicKind>(16);
                    for (int rkIdx = 0; rkIdx < 16; rkIdx++)
                    {
                        var candidate = (RelicKind)rkIdx;
                        if (GameCatalog.IsInstantConsumableRelic(candidate) || !owned.Contains(candidate)) pool.Add(candidate);
                    }
                    RelicKind rk = pool.Count > 0 ? pool[_rng.Next(0, pool.Count)] : (RelicKind)((i + _rng.Next(0, 16)) % 16);
                    RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = rk, Position = SnapWalkableWorldPos(center, 6) });
                    winFs.Ore += 30;
                    // Neutral Camp Triumph Surge: heal friendly units near cleared camp by +25% MaxHp
                    float surgeR2 = 280f * 280f;
                    for (int u = 0; u < Units.Count; u++)
                    {
                        var fu = Units[u];
                        if (!fu.IsAlive || fu.IsHiddenInside || fu.Faction != winner) continue;
                        if (Vec2.DistanceSquared(fu.Position, center) <= surgeR2)
                        {
                            fu.Hp = Math.Min(fu.MaxHp, fu.Hp + fu.MaxHp * 0.25f);
                            fu.HealFlashTimer = 0.6f;
                        }
                    }
                    Events.Add(new SimEvent(SimEventKind.ResourceDeposit, center, winner, 30, "+30 Ore CAMP"));
                }
            }
        }

        public bool IsObjectiveRelicSealed(RelicDropEntity drop, out int guardCount)
        {
            guardCount = 0;
            if (!drop.IsObjectiveRelic || drop.Collected) return false;
            float guardR2 = 220f * 220f;
            for (int gi = 0; gi < Units.Count; gi++)
            {
                var gu = Units[gi];
                if (gu.IsAlive && !gu.IsHiddenInside && gu.Faction != FactionId.Player && Vec2.DistanceSquared(gu.Position, drop.Position) <= guardR2)
                    guardCount++;
            }
            return guardCount > 0;
        }

        public UnitEntity? GetActiveDojoTrainee(BuildingEntity b)
        {
            if (b.ActiveTraineeIds.Count == 0) return null;
            for (int i = 0; i < b.ActiveTraineeIds.Count; i++)
            {
                var tu = GetUnit(b.ActiveTraineeIds[i]);
                if (tu != null && tu.IsAlive && tu.State == UnitState.TrainingInside) return tu;
            }
            for (int i = 0; i < b.ActiveTraineeIds.Count; i++)
            {
                var tu = GetUnit(b.ActiveTraineeIds[i]);
                if (tu != null && tu.IsAlive) return tu;
            }
            return null;
        }

        private void UpdateRelicPickups(float dt)
        {
            // RelicStorm mutator: drop a contested Relic or Tome at mid-map every 60s!
            if ((Mutators & BattleMutator.RelicStorm) != 0)
            {
                _relicStormTimer -= dt;
                if (_relicStormTimer <= 0f)
                {
                    _relicStormTimer = 60f;
                    Vec2 stormPos = SnapWalkableWorldPos(new Vec2(Map.WorldWidth * 0.5f + _rng.Next(-220, 221), Map.WorldHeight * 0.5f + _rng.Next(-160, 161)), 8);
                    RelicKind rk = (RelicKind)_rng.Next(0, 16);
                    RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = rk, Position = stormPos });
                    Events.Add(new SimEvent(SimEventKind.OrderIssued, stormPos, FactionId.Player, 0f, $"RELIC STORM: {GameCatalog.GetRelicName(rk)} dropped at mid-map!"));
                }
            }
            for (int r = 0; r < RelicDrops.Count; r++)
            {
                var drop = RelicDrops[r];
                if (drop.Collected) continue;
                if (drop.DropIgnoreTimer > 0f) drop.DropIgnoreTimer = Math.Max(0f, drop.DropIgnoreTimer - dt);
                if (drop.SealedHintCooldown > 0f) drop.SealedHintCooldown = Math.Max(0f, drop.SealedHintCooldown - dt);
                bool instant = GameCatalog.IsInstantConsumableRelic(drop.Kind);
                // Guardian Seal: Objective Relics in campaign missions cannot be ghost-snatched while enemy/neutral guards stand within 220px!
                if (IsObjectiveRelicSealed(drop, out int sealGuards))
                {
                    if (drop.SealedHintCooldown <= 0f)
                    {
                        for (int u = 0; u < Units.Count; u++)
                        {
                            var hero = Units[u];
                            if (hero.IsAlive && !hero.IsHiddenInside && hero.IsHero && hero.Faction == FactionId.Player
                                && Vec2.Distance(hero.Position, drop.Position) <= 72f)
                            {
                                drop.SealedHintCooldown = 3.5f;
                                Events.Add(new SimEvent(SimEventKind.OrderIssued, drop.Position, FactionId.Player, sealGuards, $"GUARDIAN_SEAL|{sealGuards}"));
                                break;
                            }
                        }
                    }
                    continue;
                }
                for (int u = 0; u < Units.Count; u++)
                {
                    var hero = Units[u];
                    if (!hero.IsAlive || hero.IsHiddenInside || !hero.IsHero || (hero.Faction != FactionId.Player && hero.Faction != FactionId.Enemy))
                        continue;
                    if (hero.Id == drop.DroppedByUnitId && drop.DropIgnoreTimer > 0f) continue;
                    if (drop.IsObjectiveRelic && hero.Faction != FactionId.Player) continue;
                    if (!instant && !drop.IsObjectiveRelic && hero.Relics.Count >= GameCatalog.MaxRelicsPerHero) continue;
                    float pickupR = drop.IsObjectiveRelic ? 50f : 58f;
                    if (Vec2.Distance(hero.Position, drop.Position) <= pickupR)
                    {
                        drop.Collected = true;
                        if (drop.DroppedByUnitId < 0)
                        {
                            if (hero.Faction == FactionId.Player)
                            {
                                if (drop.IsObjectiveRelic)
                                {
                                    MissionRelicsCollectedCount++;
                                    // Relic Resonance Surge: reward clearing & claiming each Objective Relic!
                                    Player.Ore += 50;
                                    hero.HeroSkillCooldown = MathF.Max(0f, hero.HeroSkillCooldown - 4f);
                                    hero.HeroUltCooldown = MathF.Max(0f, hero.HeroUltCooldown - 4f);
                                    float resR2 = 220f * 220f;
                                    for (int ri = 0; ri < Units.Count; ri++)
                                    {
                                        var al = Units[ri];
                                        if (al.IsAlive && !al.IsHiddenInside && al.Faction == FactionId.Player && Vec2.DistanceSquared(al.Position, drop.Position) <= resR2)
                                        { al.Hp = MathF.Min(al.MaxHp, al.Hp + al.MaxHp * 0.30f); al.HealFlashTimer = 0.65f; }
                                    }
                                }
                                RelicsCollectedCount++;
                            }
                            else if (hero.Faction == FactionId.Enemy)
                                EnemyRelicsCollectedCount++;
                        }
                        if (instant)
                        {
                            if (drop.Kind == RelicKind.TomeOfStrength)
                            {
                                hero.BonusTomeDamage += 6f; hero.BonusTomeHp += 35f;
                                if (hero.IsHero && !hero.IsCustomScaledBoss) RecalculateHeroStats(hero);
                                else { hero.AttackDamage += 6f; hero.MaxHp += 35f; hero.Hp += 35f; }
                            }
                            else if (drop.Kind == RelicKind.TomeOfWisdom) { AwardXpToSingleHero(hero, 120); hero.BonusTomeWisdomCount++; hero.HeroSkillCooldown *= 0.85f; hero.HeroUltCooldown *= 0.85f; }
                            else if (drop.Kind == RelicKind.TomeOfFortitude)
                            {
                                hero.BonusTomeArmor += 2f; hero.BonusTomeHp += 65f;
                                if (hero.IsHero && !hero.IsCustomScaledBoss) RecalculateHeroStats(hero);
                                else { hero.Armor += 2f; hero.MaxHp += 65f; hero.Hp += 65f; }
                            }
                            else if (drop.Kind == RelicKind.ScrollOfProtection)
                            {
                                if (hero.Consumables.Count < GameCatalog.MaxConsumablesPerHero)
                                    hero.Consumables.Add(HeroConsumableKind.ScrollOfProtection);
                                else
                                {
                                    float sr2 = 260f * 260f;
                                    for (int k = 0; k < Units.Count; k++)
                                    {
                                        var ally = Units[k];
                                        if (ally.IsAlive && !ally.IsHiddenInside && ally.Faction == hero.Faction && Vec2.DistanceSquared(ally.Position, hero.Position) <= sr2)
                                        { ally.ShieldHp = Math.Max(ally.ShieldHp, 120f); ally.ShieldTimer = Math.Max(ally.ShieldTimer, 14f); }
                                    }
                                }
                            }
                        }
                        else if (hero.Relics.Count < GameCatalog.MaxRelicsPerHero)
                        {
                            hero.Relics.Add(drop.Kind);
                            if (hero.IsHero && !hero.IsCustomScaledBoss) RecalculateHeroStats(hero, preserveHpRatio: true);
                            else ApplyRelicFlatStats(hero, drop.Kind, +1);
                        }
                        else if (drop.IsObjectiveRelic)
                        {
                            GetFaction(hero.Faction).Ore += 90;
                        }
                        Events.Add(new SimEvent(SimEventKind.RelicCollected, hero.Position, hero.Faction, drop.IsObjectiveRelic ? 1f : 0f, GameCatalog.GetRelicName(drop.Kind)));
                        break;
                    }
                }
            }
        }

        private void AwardXpToSingleHero(UnitEntity u, int xp)
        {
            if (!u.IsAlive || u.IsHiddenInside || !u.IsHero || u.HeroLevel >= 10) return;
            float mult = 1f + u.CountRelic(RelicKind.CrownOfValor) * 0.25f + GetFaction(u.Faction).SanctuaryUpgradeLevel * 0.15f + ((Mutators & BattleMutator.HeroicAwakening) != 0 ? 0.40f : 0f);
            u.HeroXp += (int)(xp * mult);
            while (u.HeroXp >= u.HeroXpNext && u.HeroLevel < 10)
            {
                u.HeroXp -= u.HeroXpNext;
                u.HeroLevel++;
                u.HeroXpNext = 100 + (u.HeroLevel - 1) * 85;
                if (!u.IsCustomScaledBoss) RecalculateHeroStats(u, extraHpGain: u.MaxHp * 0.35f);
                else
                {
                    u.MaxHp = MathF.Round(u.MaxHp * 1.14f);
                    u.Hp = Math.Min(u.MaxHp, u.Hp + u.MaxHp * 0.35f);
                    u.AttackDamage = MathF.Round(u.AttackDamage * 1.12f);
                }
                u.HealFlashTimer = 0.7f;
                Events.Add(new SimEvent(SimEventKind.HeroLevelUp, u.Position, u.Faction, u.HeroLevel, $"LV.{u.HeroLevel}!"));
            }
        }

        private void AwardHeroXp(Vec2 pos, FactionId attackerFaction, int xp)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || !u.IsHero || u.Faction != attackerFaction || u.HeroLevel >= 10) continue;
                if (Vec2.Distance(u.Position, pos) <= 440f)
                    AwardXpToSingleHero(u, xp);
            }
        }

        public bool IsUnitNearMerchant(UnitEntity u)
        {
            if (!u.IsAlive || u.IsHiddenInside) return false;
            for (int i = 0; i < Shrines.Count; i++)
                if (Shrines[i].Kind == ShrineKind.MerchantCamp && Vec2.Distance(u.Position, Shrines[i].Position) <= 215f) return true;
            return false;
        }

        public static (string Name, UnitType BaseType, int CostOre, int MaxStock) GetMercenarySpec(MercenaryKind kind) => kind switch
        {
            MercenaryKind.IroncladSellsword => ("Sellsword", UnitType.Footman, 75, 2),
            MercenaryKind.FrostbowOutrider => ("Outrider", UnitType.HorseArcher, 95, 2),
            _ => ("Powder Sapper", UnitType.Sapper, 90, 1)
        };

        public bool HireMercenary(int buyerUnitId, MercenaryKind kind, FactionId? requester = null)
        {
            var buyer = GetUnit(buyerUnitId);
            if (buyer == null || !buyer.IsAlive || buyer.IsHiddenInside) return false;
            if (requester.HasValue && buyer.Faction != requester.Value) return false;
            if (!IsUnitNearMerchant(buyer)) return false;

            int idx = (int)kind;
            if (idx < 0 || idx >= MercenaryStock.Length || MercenaryStock[idx] <= 0) return false;
            var spec = GetMercenarySpec(kind);
            RefreshPopulation();
            var fs = GetFaction(buyer.Faction);
            if (fs.Ore < spec.CostOre || fs.PopUsed >= fs.PopCap) return false;

            fs.Ore -= spec.CostOre;
            MercenaryStock[idx]--;
            Vec2 rawMercPos = buyer.Position + new Vec2(28f, 18f);
            if (!GameCatalog.GetUnit(spec.BaseType).IsFlying)
            {
                Int2 mt = Map.WorldToTile(rawMercPos);
                if (!Map.IsWalkable(mt.X, mt.Y)) mt = Map.FindNearestWalkableTile(mt.X, mt.Y, 6);
                rawMercPos = Map.TileToWorldCenter(mt.X, mt.Y);
            }
            var merc = SpawnUnit(buyer.Faction, spec.BaseType, rawMercPos);
            merc.Name = spec.Name;
            if (kind == MercenaryKind.IroncladSellsword) { merc.MaxHp += 55f; merc.Hp = merc.MaxHp; merc.Armor += 2f; merc.AttackDamage += 4f; }
            else if (kind == MercenaryKind.FrostbowOutrider)
            {
                merc.MaxHp += 25f; merc.Hp = merc.MaxHp; merc.AttackDamage += 4f;
                merc.HasFrostArrows = true; // Innate frost-slowing arrows (never injects a droppable FrostbiteOrb relic!)
            }
            else { merc.MaxHp += 35f; merc.Hp = merc.MaxHp; merc.AttackDamage += 8f; }
            RefreshPopulation();
            if (buyer.Faction == FactionId.Player)
            {
                UnitsTrainedCount++;
                int mi = (int)spec.BaseType;
                if (mi >= 0 && mi < PlayerUnitsTrainedByType.Length) PlayerUnitsTrainedByType[mi]++;
            }
            else if (buyer.Faction == FactionId.Enemy)
            {
                EnemyUnitsTrainedCount++;
                int mi = (int)spec.BaseType;
                if (mi >= 0 && mi < EnemyUnitsTrainedByType.Length) EnemyUnitsTrainedByType[mi]++;
            }
            Events.Add(new SimEvent(SimEventKind.UnitTrained, merc.Position, buyer.Faction, (float)merc.Type, $"Hired {spec.Name}!"));
            return true;
        }

        private void UpdateControlBeacons(float dt)
        {
            // Restock Mercenary Guild every 90s
            MercenaryRestockTimer -= dt;
            if (MercenaryRestockTimer <= 0f)
            {
                MercenaryRestockTimer = 90f;
                for (int i = 0; i < MercenaryStock.Length; i++)
                {
                    int maxS = GetMercenarySpec((MercenaryKind)i).MaxStock;
                    if (MercenaryStock[i] < maxS) MercenaryStock[i]++;
                }
            }

            for (int i = 0; i < ControlBeacons.Count; i++)
            {
                var cb = ControlBeacons[i];
                cb.PulsePhase += dt;
                float r2 = cb.Radius * cb.Radius;
                int pCount = 0, eCount = 0;
                for (int u = 0; u < Units.Count; u++)
                {
                    var un = Units[u];
                    if (!un.IsAlive || un.IsHiddenInside || un.IsWorker || un.IsBurrowed) continue;
                    if (Vec2.DistanceSquared(un.Position, cb.Position) > r2) continue;
                    if (un.Faction == FactionId.Player) pCount++;
                    else if (un.Faction == FactionId.Enemy) eCount++;
                }

                if (pCount > 0 && eCount == 0 && cb.Owner != FactionId.Player)
                {
                    if (cb.CapturingFaction != FactionId.Player) { cb.CapturingFaction = FactionId.Player; cb.CaptureProgress = 0f; }
                    cb.CaptureProgress += dt / 7.0f;
                    if (cb.CaptureProgress >= 1f)
                    {
                        cb.Owner = FactionId.Player;
                        cb.CaptureProgress = 1f;
                        cb.CapturingFaction = FactionId.Neutral;
                        cb.IncomeTimer = 12f;
                        BeaconsCapturedCount++;
                        Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, cb.Position, FactionId.Player, cb.Radius, "RELAY_CAPTURED!"));
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, cb.Position, FactionId.Player, 0f, $"{cb.Label} Captured! (+8 Ore / +5 Timb)"));
                        UpdateFogOfWar();
                    }
                }
                else if (eCount > 0 && pCount == 0 && cb.Owner != FactionId.Enemy)
                {
                    if (cb.CapturingFaction != FactionId.Enemy) { cb.CapturingFaction = FactionId.Enemy; cb.CaptureProgress = 0f; }
                    cb.CaptureProgress += dt / 7.0f;
                    if (cb.CaptureProgress >= 1f)
                    {
                        cb.Owner = FactionId.Enemy;
                        cb.CaptureProgress = 1f;
                        cb.CapturingFaction = FactionId.Neutral;
                        cb.IncomeTimer = 12f;
                        EnemyBeaconsCapturedCount++;
                        Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, cb.Position, FactionId.Enemy, cb.Radius, "RELAY_CAPTURED!"));
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, cb.Position, FactionId.Enemy, 0f, $"ALERT: Enemy captured {cb.Label}!"));
                        UpdateFogOfWar();
                    }
                }
                else if (cb.CapturingFaction != FactionId.Neutral && (cb.CapturingFaction == FactionId.Player ? pCount == 0 : eCount == 0))
                {
                    cb.CaptureProgress = Math.Max(0f, cb.CaptureProgress - dt * 0.25f);
                    if (cb.CaptureProgress <= 0f) cb.CapturingFaction = FactionId.Neutral;
                }

                if (cb.Owner != FactionId.Neutral)
                {
                    cb.IncomeTimer -= dt;
                    if (cb.IncomeTimer <= 0f)
                    {
                        cb.IncomeTimer = 12f;
                        var fs = GetFaction(cb.Owner);
                        fs.Ore += 8;
                        fs.Timber += 5;
                        if (cb.Owner == FactionId.Player) { TotalOreHarvested += 8; TotalTimberHarvested += 5; }
                        else if (cb.Owner == FactionId.Enemy) { EnemyTotalOreHarvested += 8; EnemyTotalTimberHarvested += 5; }
                        RecordFactionIncome(cb.Owner, 5, 8);
                        Events.Add(new SimEvent(SimEventKind.ResourceDeposit, cb.Position, cb.Owner, 8f, "+8 Ore +5 Timb"));
                    }
                }
            }

            if (!DisableEnemyAi && Difficulty != SkirmishDifficulty.Squire && ElapsedTime >= 65f && ControlBeacons.Count > 0)
            {
                _enemyBeaconTimer -= dt;
                if (_enemyBeaconTimer <= 0f)
                {
                    _enemyBeaconTimer = 25f;
                    var eKeep = GetKeep(FactionId.Enemy);
                    if (eKeep != null && FindNearestHostileUnit(FactionId.Enemy, eKeep.Center, 420f) != null)
                        return; // Never send relay squads while stronghold is under attack!
                    Vec2 refPos = eKeep != null ? eKeep.Center : new Vec2(Map.WorldWidth, 0f);
                    // Prioritize actively contested relays first, skipping any relay guarded by alive Neutral creeps
                    ControlBeaconEntity? prio1 = null, prio2 = null;
                    float bestScore1 = float.MaxValue, bestScore2 = float.MaxValue;
                    for (int i = 0; i < ControlBeacons.Count; i++)
                    {
                        var cb = ControlBeacons[i];
                        if (cb.Owner == FactionId.Enemy && cb.CapturingFaction != FactionId.Player) continue;
                        bool neutralGuarded = false;
                        for (int nu = 0; nu < Units.Count; nu++)
                        {
                            var u = Units[nu];
                            if (u.IsAlive && u.Faction == FactionId.Neutral && Vec2.DistanceSquared(u.Position, cb.Position) <= 240f * 240f)
                            { neutralGuarded = true; break; }
                        }
                        if (neutralGuarded) continue;
                        float score = Vec2.Distance(refPos, cb.Position) - (cb.CapturingFaction == FactionId.Player ? 1200f : 0f);
                        if (score < bestScore1) { bestScore2 = bestScore1; prio2 = prio1; bestScore1 = score; prio1 = cb; }
                        else if (score < bestScore2) { bestScore2 = score; prio2 = cb; }
                    }
                    int sent1 = 0, sent2 = 0;
                    for (int i = 0; i < Units.Count && (sent1 < 3 || (prio2 != null && sent2 < 2)); i++)
                    {
                        var u = Units[i];
                        if (!u.IsAlive || u.IsHiddenInside || u.Faction != FactionId.Enemy || !u.IsCombatUnit || u.IsHero || u.IsLieutenant || u.Spec.IsSiege || u.Type == UnitType.BroodQueen) continue;
                        if (u.State == UnitState.Idle && !u.ManualMoveTarget.HasValue && !u.AttackMoveTarget.HasValue)
                        {
                            if (prio1 != null && sent1 < 3) { IssueUnitAttackMove(u.Id, prio1.Position); sent1++; }
                            else if (prio2 != null && sent2 < 2) { IssueUnitAttackMove(u.Id, prio2.Position); sent2++; }
                        }
                    }
                }
            }
        }

        private void UpdateShrines(float dt)
        {
            for (int i = 0; i < Shrines.Count; i++)
            {
                var sh = Shrines[i];
                sh.PulseTimer += dt;
                if (sh.Kind == ShrineKind.MerchantCamp) continue;
                float r2 = sh.Radius * sh.Radius;
                for (int u = 0; u < Units.Count; u++)
                {
                    var unit = Units[u];
                    if (!unit.IsAlive || unit.IsHiddenInside || unit.Faction == FactionId.Neutral) continue;
                    if (Vec2.DistanceSquared(unit.Position, sh.Position) <= r2)
                    {
                        if (sh.Kind == ShrineKind.HealingFountain && unit.Hp < unit.MaxHp)
                        {
                            unit.Hp = Math.Min(unit.MaxHp, unit.Hp + 9f * dt);
                            unit.HealFlashTimer = Math.Max(unit.HealFlashTimer, 0.25f);
                        }
                        else if (sh.Kind == ShrineKind.ShrineOfFury)
                        {
                            unit.BuffTimer = Math.Max(unit.BuffTimer, 0.5f);
                        }
                    }
                }
            }
        }

        private void UpdateSurvivalWaves(float dt)
        {
            // Auto-burrow Survival SporeLurkers when engaging Player forces even though DisableEnemyAi is true
            if (Enemy.Race == RaceId.XenoHive && SurvivalWave > 0)
            {
                var pKeepL = GetKeep(FactionId.Player);
                for (int i = 0; i < Units.Count; i++)
                {
                    var lu = Units[i];
                    if (!lu.IsAlive || lu.IsHiddenInside || lu.HoldManualPosition || lu.Faction != FactionId.Enemy || lu.Type != UnitType.SporeLurker) continue;
                    float lRange = GetEffectiveUnitRange(lu);
                    float foeR = lu.IsBurrowed ? lRange + 10f : lRange + 35f;
                    float bldR = lu.IsBurrowed ? lRange + 10f : lRange + 20f;
                    bool nearTarget = FindNearestHostileUnit(FactionId.Enemy, lu.Position, foeR, lu) != null
                        || FindNearestHostileBuilding(FactionId.Enemy, lu.Position, bldR) != null;
                    if (!lu.IsBurrowed && nearTarget) ToggleBurrow(lu.Id);
                    else if (lu.IsBurrowed && !nearTarget)
                    {
                        ToggleBurrow(lu.Id);
                        if (!lu.IsBurrowed && pKeepL != null)
                            SendCampaignWaveAttackMove(lu, pKeepL.Center, holdManual: false);
                    }
                }
            }
            _survivalUnstickTimer -= dt;
            if (_survivalUnstickTimer <= 0f)
            {
                _survivalUnstickTimer = 2.0f;
                var pKeepRec = GetKeep(FactionId.Player);
                if (pKeepRec != null)
                {
                    for (int ui = 0; ui < Units.Count; ui++)
                    {
                        var su = Units[ui];
                        if (!su.IsAlive || su.IsHiddenInside || su.IsBurrowed || su.Faction != FactionId.Enemy || !su.IsCombatUnit) continue;
                        if (su.State == UnitState.Idle && !su.AttackMoveTarget.HasValue && su.TargetUnitId < 0 && su.TargetBuildingId < 0)
                            SendCampaignWaveAttackMove(su, pKeepRec.Center, holdManual: false);
                    }
                }
            }
            if (SurvivalWave > 0 && SurvivalWaveTimer > 6f && PendingBlessingChoices.Count == 0 && GetCombatArmyCount(FactionId.Enemy) == 0)
                SurvivalWaveTimer = 6f; // Eliminate 25s dead-air wait once the previous wave is wiped clean (never rush while player is drafting a Blessing!)
            SurvivalWaveTimer -= dt;
            if (SurvivalWaveTimer > 0f) return;
            SurvivalWave++;
            SurvivalWaveTimer = Math.Max(22f, 38f - SurvivalWave * 0.8f);
            bool isBossWave = SurvivalWave % 5 == 0;
            var pKeep = GetKeep(FactionId.Player);
            if (pKeep == null) return;
            var eKeep = GetKeep(FactionId.Enemy);
            Vec2 eAnchor = eKeep != null ? eKeep.Center : Map.TileToWorldCenter(Map.EnemyKeepTile.X, Map.EnemyKeepTile.Y);
            Vec2 rawA = new(Math.Clamp(eAnchor.X - 80f, 96f, Map.WorldWidth - 96f), Math.Clamp(eAnchor.Y + 80f, 96f, Map.WorldHeight - 96f));
            Vec2 rawB = new(Math.Clamp(Map.WorldWidth - eAnchor.X + 40f, 96f, Map.WorldWidth - 96f),
                Math.Clamp(eAnchor.Y + 120f, 96f, Map.WorldHeight - 96f));
            Int2 tileA = Map.WorldToTile(rawA);
            if (!Map.IsWalkable(tileA.X, tileA.Y)) tileA = Map.FindNearestWalkableTile(tileA.X, tileA.Y, 10);
            Int2 tileB = Map.WorldToTile(rawB);
            if (!Map.IsWalkable(tileB.X, tileB.Y)) tileB = Map.FindNearestWalkableTile(tileB.X, tileB.Y, 10);
            Vec2 spawnA = Map.TileToWorldCenter(tileA.X, tileA.Y);
            Vec2 spawnB = Map.TileToWorldCenter(tileB.X, tileB.Y);
            int themeIdx = (SurvivalWave - 1 + (SurvivalWave - 1) / 5) % 5;
            string themeName = themeIdx switch
            {
                0 => "Swarm Rush",
                1 => "Siege Column",
                2 => "Sky Raid",
                3 => "Caster Coven",
                _ => "Dual-Lane Pincer"
            };
            bool isXeno = Enemy.Race == RaceId.XenoHive;
            int rawCount = themeIdx == 0 ? (4 + SurvivalWave) : (themeIdx == 2 ? Math.Max(2, 2 + SurvivalWave / 2) : (3 + SurvivalWave));
            const int MaxActiveSurvivalEnemies = 42;
            int activeEnemies = GetCombatArmyCount(FactionId.Enemy);
            int budget = Math.Max(0, MaxActiveSurvivalEnemies - activeEnemies);
            int count = Math.Min(rawCount, budget);
            if (count == 0 && !isBossWave) count = 1;
            float eliteOverflowBoost = rawCount > count ? MathF.Min(0.35f, (rawCount - count) * 0.04f) : 0f;
            for (int i = 0; i < count; i++)
            {
                UnitType ut;
                if (themeIdx == 1) // Siege Column
                {
                    if (isXeno) ut = SurvivalWave < 4
                        ? (i == 0 ? UnitType.BileBomber : (i % 3 == 1 ? UnitType.SporeLurker : UnitType.Scytheling))
                        : (SurvivalWave >= 10 && i == 0 ? UnitType.HiveLeviathan
                            : (i % 3 == 0 ? UnitType.SporeLurker : (i % 3 == 1 ? UnitType.BileBomber : UnitType.Ravager)));
                    else ut = SurvivalWave < 4
                        ? (i == 0 ? UnitType.Ballista : UnitType.Footman)
                        : (SurvivalWave >= 10 && i % 4 == 2 ? UnitType.Sapper
                            : (i == 0 ? UnitType.Catapult : (i % 3 == 1 ? UnitType.Ballista : (SurvivalWave >= 8 ? UnitType.RoyalGuard : UnitType.Footman))));
                }
                else if (themeIdx == 2) // Sky Raid
                {
                    if (isXeno) ut = (SurvivalWave >= 8 && (i == 0 || (SurvivalWave >= 13 && i == 1))) ? UnitType.Broodlord : UnitType.Mutalisk;
                    else ut = (SurvivalWave >= 4 && (i == 0 || (SurvivalWave >= 8 && i == 1) || (SurvivalWave >= 13 && i == 2))) ? UnitType.Dragon : UnitType.GryphonRider;
                }
                else if (themeIdx == 3) // Caster Coven
                {
                    if (isXeno) ut = i == 0 ? UnitType.BroodQueen : ((i == 1 || (SurvivalWave >= 6 && i % 3 == 1)) ? UnitType.Cerebrate : UnitType.AcidSpitter);
                    else ut = i == 0 ? UnitType.Warlock : (i % 3 == 1 ? (SurvivalWave >= 9 ? UnitType.PaladinRider : UnitType.Acolyte) : UnitType.Spellbow);
                }
                else if (themeIdx == 4) // Dual-Lane Pincer
                {
                    if (isXeno) ut = i % 4 == 0 ? (SurvivalWave >= 10 ? UnitType.Broodlord : UnitType.Ravager) : (i % 2 == 0 ? (SurvivalWave >= 10 ? UnitType.VoidStinger : UnitType.Scytheling) : UnitType.AcidSpitter);
                    else ut = i % 4 == 0 ? (SurvivalWave >= 10 ? UnitType.PaladinRider : UnitType.KnightRider) : (i % 2 == 0 ? (SurvivalWave >= 10 ? UnitType.RoyalGuard : UnitType.Footman) : (SurvivalWave >= 10 ? UnitType.Crossbowman : UnitType.Archer));
                }
                else // Swarm Rush
                {
                    if (isXeno) ut = (SurvivalWave >= 8 && i % 3 == 1) ? UnitType.VoidStinger : ((SurvivalWave >= 3 && i % 5 == 0) ? UnitType.Ravager : UnitType.Scytheling);
                    else ut = (SurvivalWave >= 8 && i % 3 == 1) ? UnitType.Berserker : ((SurvivalWave >= 3 && i % 5 == 0) ? (SurvivalWave >= 11 ? UnitType.Templar : UnitType.KnightRider) : (SurvivalWave >= 11 ? UnitType.RoyalGuard : UnitType.Footman));
                }
                Vec2 sp = (themeIdx == 4 && i % 2 == 1) ? spawnB : spawnA;
                Vec2 rawPos = sp + new Vec2((i % 4 - 1.5f) * 30f, (i / 4) * 28f);
                Vec2 unitPos = new(Math.Clamp(rawPos.X, 96f, Map.WorldWidth - 96f), Math.Clamp(rawPos.Y, 96f, Map.WorldHeight - 96f));
                var eu = SpawnCampaignUnitSafe(FactionId.Enemy, ut, unitPos);
                if (SurvivalWave > 1 || eliteOverflowBoost > 0f)
                {
                    float waveHpScale = (1f + MathF.Min(1.5f, (SurvivalWave - 1) * 0.06f)) * (1f + eliteOverflowBoost);
                    float waveDmgScale = (1f + MathF.Min(0.9f, (SurvivalWave - 1) * 0.04f)) * (1f + eliteOverflowBoost * 0.75f);
                    eu.MaxHp = MathF.Round(eu.MaxHp * waveHpScale);
                    eu.Hp = eu.MaxHp;
                    eu.AttackDamage = MathF.Round(eu.AttackDamage * waveDmgScale);
                }
                SendCampaignWaveAttackMove(eu, pKeep.Center, holdManual: false);
            }
            if (isBossWave)
            {
                UnitType bossType = isXeno
                    ? ((SurvivalWave % 10 == 0) ? UnitType.HiveLeviathan : UnitType.Cerebrate)
                    : ((SurvivalWave % 10 == 0) ? UnitType.Dragon : UnitType.Champion);
                var boss = SpawnCampaignUnitSafe(FactionId.Enemy, bossType, spawnA);
                boss.MaxHp = MathF.Round(boss.MaxHp * (1.35f + SurvivalWave * 0.08f));
                boss.Hp = boss.MaxHp;
                boss.AttackDamage = MathF.Round(boss.AttackDamage * (1.25f + MathF.Min(1.0f, SurvivalWave * 0.05f)));
                boss.Name = isXeno ? $"Apex Titan W{SurvivalWave}" : $"Dreadlord W{SurvivalWave}";
                SendCampaignWaveAttackMove(boss, pKeep.Center, holdManual: false);
                Events.Add(new SimEvent(SimEventKind.OrderIssued, spawnA, FactionId.Enemy, SurvivalWave, $"SURVIVAL_BOSS|{SurvivalWave}|{themeName}"));
            }
            else
            {
                if (SurvivalWave % 2 == 0)
                {
                    Vec2 cachePos = ControlBeacons.Count > 0 ? ControlBeacons[(SurvivalWave / 2) % ControlBeacons.Count].Position : new Vec2(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f);
                    Vec2 snappedCache = SnapWalkableWorldPos(cachePos, 6);
                    RelicKind ck = (SurvivalWave % 4 == 0) ? RelicKind.ScrollOfProtection : RelicKind.TomeOfWisdom;
                    RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = ck, Position = snappedCache });
                    Player.Ore += 40;
                    Events.Add(new SimEvent(SimEventKind.OrderIssued, snappedCache, FactionId.Player, 40f, $"SUPPLY_CACHE|{GameCatalog.GetRelicName(ck)}"));
                }
                Events.Add(new SimEvent(SimEventKind.OrderIssued, spawnA, FactionId.Enemy, SurvivalWave, $"SURVIVAL_WAVE|{SurvivalWave}|{themeName}"));
            }
            SurvivalScore += 100 * SurvivalWave;
            Player.Ore += 45 + SurvivalWave * 10;
            Player.Timber += 35 + SurvivalWave * 8;
            if (SurvivalWave == 2 || (SurvivalWave >= 5 && (SurvivalWave - 2) % 3 == 0))
                RollSurvivalBlessingChoices();
        }

        private void UpdateTutorialProgress()
        {
            if (TutorialStep == 0 && _tutMovedOrAttacked)
            {
                TutorialStep = 1;
                Events.Add(new SimEvent(SimEventKind.OrderIssued, GetKeep(FactionId.Player)?.Center ?? Vec2.Zero, FactionId.Player, 1, "Tutorial 2/5: Train a Peasant or build!"));
            }
            else if (TutorialStep == 1 && (_tutTrainedOrBuilt || UnitsTrainedCount > 0))
            {
                TutorialStep = 2;
                Events.Add(new SimEvent(SimEventKind.OrderIssued, GetKeep(FactionId.Player)?.Center ?? Vec2.Zero, FactionId.Player, 2, "Tutorial 3/5: Send a Peasant to Barracks to evolve!"));
            }
            else if (TutorialStep == 2)
            {
                int footmen = 0;
                for (int i = 0; i < Units.Count; i++)
                    if (Units[i].IsAlive && Units[i].Faction == FactionId.Player && Units[i].Type == UnitType.Footman) footmen++;
                if (_tutEvolved || footmen >= 3)
                {
                    TutorialStep = 3;
                    Events.Add(new SimEvent(SimEventKind.OrderIssued, GetKeep(FactionId.Player)?.Center ?? Vec2.Zero, FactionId.Player, 3, "Tutorial 4/5: Upgrade your Watchtower!"));
                }
            }
            else if (TutorialStep == 3 && _tutUpgradedTower)
            {
                TutorialStep = 4;
                var pKeep = GetKeep(FactionId.Player)!;
                for (int i = 0; i < 3; i++)
                {
                    var raider = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, pKeep.Center + new Vec2(360f + i * 24f, -180f));
                    raider.MaxHp = MathF.Round(raider.MaxHp * 0.72f);
                    raider.Hp = raider.MaxHp;
                    IssueUnitAttackMove(raider.Id, pKeep.Center);
                }
                Events.Add(new SimEvent(SimEventKind.OrderIssued, pKeep.Center + new Vec2(360f, -180f), FactionId.Player, 4, "Tutorial 5/5: Defeat the scout raiders!"));
            }
            else if (TutorialStep == 4)
            {
                bool anyEnemy = false;
                for (int i = 0; i < Units.Count; i++)
                    if (Units[i].IsAlive && Units[i].Faction == FactionId.Enemy) { anyEnemy = true; break; }
                if (!anyEnemy)
                {
                    TutorialStep = 5;
                    Status = MatchStatus.Victory;
                    Events.Add(new SimEvent(SimEventKind.MatchEnded, GetKeep(FactionId.Player)?.Center ?? Vec2.Zero, FactionId.Player, 1f, "VICTORY"));
                }
            }
        }

        private void UpdateAuras(float dt)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Units[i].HasLieutenantAura = false;
                Units[i].ActiveSquadAura = LieutenantArchetype.None;
            }
            for (int i = 0; i < Squads.Count; i++)
            {
                var sq = Squads[i];
                var lt = GetUnit(sq.LieutenantUnitId);
                if (lt == null || !lt.IsAlive || lt.IsHiddenInside) continue;
                lt.ActiveSquadAura = lt.LtArchetype;
                lt.HasLieutenantAura = true;
                float auraRad = GameCatalog.LieutenantAuraRadius * (1f + GetFaction(lt.Faction).BattleTacticsLevel * 0.20f);
                float r2 = auraRad * auraRad;
                for (int j = 0; j < sq.MemberIds.Count; j++)
                {
                    var m = GetUnit(sq.MemberIds[j]);
                    if (m != null && m.IsAlive && !m.IsHiddenInside && Vec2.DistanceSquared(lt.Position, m.Position) <= r2)
                    {
                        m.HasLieutenantAura = true;
                        m.ActiveSquadAura = lt.LtArchetype;
                    }
                }
            }
            // Ensure squadless Officers (revived Commander Hero at 4-squad cap, Enemy Stormrider, M2 Captain) still receive their own Officer aura!
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && !u.IsHiddenInside && u.IsLieutenant && !u.HasLieutenantAura)
                {
                    u.HasLieutenantAura = true;
                    u.ActiveSquadAura = u.LtArchetype;
                }
            }
            // Lv.6 Hero Talent: Warcaller Aura boosts nearby allies within 210px & Iconic Campaign Hero Auras
            const float wcR2 = 210f * 210f;
            const float campAuraR2 = 270f * 270f;
            for (int i = 0; i < Units.Count; i++)
            {
                var h = Units[i];
                if (!h.IsAlive || h.IsHiddenInside || !h.IsHero) continue;
                bool warcaller = h.TalentTier2 == HeroTalent.WarcallerAura || h.HasRelic(RelicKind.HornOfTheAncients);
                bool isAldric = h.CampaignHeroId == CampaignHeroId.Aldric;
                bool isKrax = h.CampaignHeroId == CampaignHeroId.Kraxthul;
                if (!warcaller && !isAldric && !isKrax) continue;
                for (int j = 0; j < Units.Count; j++)
                {
                    var a = Units[j];
                    if (!a.IsAlive || a.IsHiddenInside || a.Faction != h.Faction) continue;
                    float d2 = Vec2.DistanceSquared(h.Position, a.Position);
                    if (warcaller && a.Id != h.Id && d2 <= wcR2)
                        a.WarcallerAuraTimer = Math.Max(a.WarcallerAuraTimer, 0.35f);
                    if (isAldric && a.Id != h.Id && d2 <= campAuraR2)
                        a.WarcallerAuraTimer = Math.Max(a.WarcallerAuraTimer, 0.30f);
                    if (isKrax && d2 <= campAuraR2 && a.Spec.IsXeno && a.Hp < a.MaxHp)
                        a.Hp = Math.Min(a.MaxHp, a.Hp + 4.8f * dt);
                }
            }
        }

        private void UpdateBuildings(float dt)
        {
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive) continue;
                if (b.HitFlashTimer > 0f) b.HitFlashTimer = Math.Max(0f, b.HitFlashTimer - dt);
                if (b.FireAnimTimer > 0f) b.FireAnimTimer = Math.Max(0f, b.FireAnimTimer - dt);
                if (b.WorkPulseTimer > 0f) b.WorkPulseTimer = Math.Max(0f, b.WorkPulseTimer - dt);
                if (b.WardFeedbackCooldown > 0f) b.WardFeedbackCooldown = Math.Max(0f, b.WardFeedbackCooldown - dt);
                if (!b.IsConstructed)
                {
                    if (b.Spec.IsOrganic && b.IsMorphing)
                    {
                        float rapidMult = (Mutators & BattleMutator.RapidSiege) != 0 ? 2.0f : 1.0f;
                        b.BuildProgress += dt * rapidMult;
                        b.Hp = Math.Min(b.MaxHp, b.Hp + (b.MaxHp * 0.90f / Math.Max(1f, b.Spec.BuildTime)) * dt * rapidMult);
                        b.WorkPulseTimer = 0.25f;
                        if (b.BuildProgress >= b.Spec.BuildTime)
                        {
                            b.IsConstructed = true;
                            b.IsMorphing = false;
                            b.BuildProgress = b.Spec.BuildTime;
                            b.Hp = Math.Clamp(b.Hp, 1f, b.MaxHp);
                            if (b.Faction == FactionId.Player) _tutTrainedOrBuilt = true;
                            Events.Add(new SimEvent(SimEventKind.BuildingComplete, b.Center, b.Faction, (float)b.Type, "XENO_HIVE_READY"));
                            RefreshPopulation();
                        }
                    }
                    continue;
                }

                // Living Xeno bio-buildings slowly self-heal & bleed ichor when wounded
                if (b.Type == BuildingType.Overhive && b.LarvaCharges < 3)
                {
                    b.LarvaTimer -= dt * ((Mutators & BattleMutator.RapidSiege) != 0 ? 2.0f : 1.0f);
                    if (b.LarvaTimer <= 0f)
                    {
                        b.LarvaCharges++;
                        b.LarvaTimer = 14f;
                    }
                }
                if (b.Spec.IsOrganic && b.Hp < b.MaxHp)
                {
                    b.Hp = Math.Min(b.MaxHp, b.Hp + b.Spec.SelfRegen * dt);
                    if (b.HpRatio < 0.88f)
                    {
                        b.BleedFxTimer -= dt;
                        if (b.BleedFxTimer <= 0f)
                        {
                            b.BleedFxTimer = 1.6f;
                            Events.Add(new SimEvent(SimEventKind.Damage, b.Center, b.Faction, 0f, "XENO_BLEED"));
                        }
                    }
                }

                // Mycelium Vat passive biomass resource trickle (+4 Timber / +4 Ore every 4s)
                if (b.Type == BuildingType.MyceliumExtractor && b.IsConstructed)
                {
                    b.LarvaTimer -= dt;
                    if (b.LarvaTimer <= 0f)
                    {
                        b.LarvaTimer = 4.0f;
                        var mFs = GetFaction(b.Faction);
                        mFs.Timber += 4;
                        mFs.Ore += 4;
                        if (b.Faction == FactionId.Player) { TotalTimberHarvested += 4; TotalOreHarvested += 4; }
                        else if (b.Faction == FactionId.Enemy) { EnemyTotalTimberHarvested += 4; EnemyTotalOreHarvested += 4; }
                        Events.Add(new SimEvent(SimEventKind.ResourceDeposit, b.Center, b.Faction, 4f, "+4 Biomass"));
                    }
                }
                // Synapse Spire psionic aura: heals & invigorates nearby allied Xeno units
                if (b.Type == BuildingType.SynapseSpire && b.IsConstructed)
                {
                    b.LarvaTimer -= dt;
                    if (b.LarvaTimer <= 0f)
                    {
                        b.LarvaTimer = 1.0f;
                        for (int ui = 0; ui < Units.Count; ui++)
                        {
                            var au = Units[ui];
                            if (!au.IsAlive || au.Faction != b.Faction || au.IsHiddenInside || !au.Spec.IsXeno) continue;
                            if (Vec2.Distance(au.Position, b.Center) <= 230f)
                            {
                                if (au.Hp < au.MaxHp) au.Hp = Math.Min(au.MaxHp, au.Hp + 3.5f);
                                au.WarcallerAuraTimer = Math.Max(au.WarcallerAuraTimer, 1.4f);
                            }
                        }
                    }
                }
                if (b.TrainQueue.Count > 0 && b.Type is BuildingType.Keep or BuildingType.Barracks or BuildingType.Blacksmith or BuildingType.SiegeWorkshop or BuildingType.Stables or BuildingType.DragonRoost or BuildingType.Overhive or BuildingType.SpawningPool or BuildingType.SporeNest or BuildingType.ChitinFoundry or BuildingType.BioSpire or BuildingType.AbyssalDen)
                {
                    b.CurrentTrainTimer -= dt * ((Mutators & BattleMutator.RapidSiege) != 0 ? 2.0f : 1.0f);
                    if (b.CurrentTrainTimer <= 0f)
                    {
                        var qFs = GetFaction(b.Faction);
                        if (qFs.AliveUnits >= qFs.PopCap)
                        {
                            // Supply-blocked after Hovel/SporeMound loss: hold at 0s until Pop frees up (do NOT skip ActiveUpgrade!)
                            b.CurrentTrainTimer = 0f;
                        }
                        else
                        {
                            UnitType trained = b.TrainQueue[0];
                            b.TrainQueue.RemoveAt(0);
                            Vec2 doorPt = NearestPointAroundBuilding(b, b.RallyPoint);
                            if (!GameCatalog.GetUnit(trained).IsFlying)
                            {
                                Int2 dtile = Map.WorldToTile(doorPt);
                                if (!Map.IsWalkable(dtile.X, dtile.Y)) dtile = Map.FindNearestWalkableTile(dtile.X, dtile.Y, 6);
                                doorPt = Map.TileToWorldCenter(dtile.X, dtile.Y);
                            }
                            var u = SpawnUnit(b.Faction, trained, doorPt);
                            if (u.IsWorker && b.RallyResourceTile.HasValue)
                            {
                                var rt = b.RallyResourceTile.Value;
                                TileKind rtk = Map.GetTile(rt.X, rt.Y);
                                if ((rtk is TileKind.Forest or TileKind.OreVein) && Map.GetResource(rt.X, rt.Y) > 0)
                                {
                                    OrderWorkerToGatherTile(u.Id, rt, manualOverride: false);
                                }
                                else
                                {
                                    // Hop rally to an adjacent remaining resource tile of the SAME kind first (avoiding hostile-guarded veins)!
                                    Vec2 rtWorld = Map.TileToWorldCenter(rt.X, rt.Y);
                                    TileKind prefKind = b.RallyResourceKind is TileKind.Forest or TileKind.OreVein ? b.RallyResourceKind : TileKind.OreVein;
                                    TileKind altKind = prefKind == TileKind.Forest ? TileKind.OreVein : TileKind.Forest;
                                    Int2? hop = Map.FindNearestResourceTile(rtWorld, prefKind, 4, null, t => IsResourceTileGuardedByHostile(b.Faction, t))
                                        ?? Map.FindNearestResourceTile(rtWorld, altKind, 4, null, t => IsResourceTileGuardedByHostile(b.Faction, t));
                                    if (hop.HasValue)
                                    {
                                        b.RallyResourceTile = hop.Value;
                                        b.RallyResourceKind = Map.GetTile(hop.Value.X, hop.Value.Y);
                                        b.RallyPoint = Map.TileToWorldCenter(hop.Value.X, hop.Value.Y);
                                        OrderWorkerToGatherTile(u.Id, hop.Value, manualOverride: false);
                                    }
                                    else
                                    {
                                        b.RallyResourceTile = null;
                                        b.RallyResourceKind = TileKind.Grass;
                                        u.AssignedDuty = WorkerDuty.Auto;
                                    }
                                }
                            }
                            else
                            {
                                if (u.IsWorker) u.AssignedDuty = WorkerDuty.Auto;
                                Vec2 rallyDest = ResolveBuildingRallyDest(b, u);
                                if (u.SquadId < 0 && Vec2.Distance(doorPt, rallyDest) > 64f)
                                {
                                    if (u.IsCombatUnit) { u.AttackMoveTarget = rallyDest; u.ManualGuardPos = rallyDest; }
                                    else u.ManualMoveTarget = rallyDest;
                                    u.State = UnitState.Moving;
                                    AssignPath(u, rallyDest);
                                }
                            }
                            if (b.Faction == FactionId.Player)
                            {
                                UnitsTrainedCount++;
                                int uti = (int)trained;
                                if (uti >= 0 && uti < PlayerUnitsTrainedByType.Length) PlayerUnitsTrainedByType[uti]++;
                            }
                            else if (b.Faction == FactionId.Enemy)
                            {
                                EnemyUnitsTrainedCount++;
                                int euti = (int)trained;
                                if (euti >= 0 && euti < EnemyUnitsTrainedByType.Length) EnemyUnitsTrainedByType[euti]++;
                                if (!u.IsWorker) EnemyArmyProducedCount++;
                            }
                            string readyMsg = trained == UnitType.Dragon ? "Emberwyrm Hatched!" : $"{u.Spec.Name} ready";
                            if (u.Spec.IsXeno)
                            {
                                string xTag = trained switch
                                {
                                    UnitType.Cerebrate => "XENO_CEREBRATE",
                                    UnitType.BroodQueen => "XENO_BROOD_QUEEN",
                                    UnitType.HiveLeviathan => "XENO_LEVIATHAN",
                                    UnitType.VoidStinger => "XENO_VOID_STINGER",
                                    UnitType.Broodlord => "XENO_BROODLORD",
                                    UnitType.SporeLurker => "XENO_SPORE_LURKER",
                                    UnitType.BileBomber => "XENO_BILE_BOMBER",
                                    UnitType.Ravager => "XENO_RAVAGER",
                                    UnitType.AcidSpitter => "XENO_SPITTER",
                                    UnitType.Mutalisk => "XENO_MUTALISK",
                                    _ => "XENO_SPAWN"
                                };
                                Events.Add(new SimEvent(SimEventKind.UnitTrained, u.Position, b.Faction, 0f, xTag));
                            }
                            else
                                Events.Add(new SimEvent(SimEventKind.UnitTrained, u.Position, b.Faction, 0f, readyMsg));
                            if ((b.Faction == FactionId.Player || (b.Faction == FactionId.Enemy && DisableEnemyAi)) && u.IsCombatUnit && !u.Spec.IsSiege && !u.Spec.IsFlying && u.SquadId < 0 && b.RallyTargetUnitId < 0)
                                TryAutoJoinSquad(u);
                            if (b.TrainQueue.Count > 0)
                            {
                                b.CurrentTrainTotal = ComputeNextTrainTime(GetFaction(b.Faction), b.TrainQueue[0]);
                                b.CurrentTrainTimer = b.CurrentTrainTotal;
                            }
                            else { b.CurrentTrainTotal = 0f; b.CurrentTrainTimer = 0f; }
                            RefreshPopulation();
                        }
                    }
                }
                else if (b.Type is BuildingType.Keep or BuildingType.Overhive && b.AutoTrainPeasants && CountWorkersAndQueued(b.Faction) < b.AutoTrainTarget)
                {
                    TryEnqueuePeasant(b);
                }

                if (b.ActiveUpgrade != UpgradeKind.None)
                {
                    b.UpgradeTimer -= dt * ((Mutators & BattleMutator.RapidSiege) != 0 ? 2.0f : 1.0f);
                    b.WorkPulseTimer = 0.25f;
                    if (b.UpgradeTimer <= 0f)
                    {
                        FactionState fs = GetFaction(b.Faction);
                        UpgradeKind doneKind = b.ActiveUpgrade;
                        b.ActiveUpgrade = UpgradeKind.None;
                        b.UpgradeTimer = 0f;
                        b.UpgradeTotalTime = 0f;
                        if (doneKind == UpgradeKind.Weapons)
                        {
                            int prevLv = fs.WeaponUpgradeLevel;
                            fs.WeaponUpgradeLevel++;
                            float ratio = (1f + fs.WeaponUpgradeLevel * 0.18f) / (1f + prevLv * 0.18f);
                            for (int ui = 0; ui < Units.Count; ui++)
                                if (Units[ui].IsAlive && Units[ui].Faction == b.Faction)
                                {
                                    if (Units[ui].IsHero && !Units[ui].IsCustomScaledBoss) RecalculateHeroStats(Units[ui]);
                                    else Units[ui].AttackDamage *= ratio;
                                }
                            Events.Add(new SimEvent(SimEventKind.UpgradeComplete, b.Center, b.Faction, fs.WeaponUpgradeLevel, $"{GameCatalog.GetUpgradeShortName(doneKind, fs.Race)} Lv.{fs.WeaponUpgradeLevel}!"));
                        }
                        else if (doneKind == UpgradeKind.Armor)
                        {
                            fs.ArmorUpgradeLevel++;
                            for (int ui = 0; ui < Units.Count; ui++)
                                if (Units[ui].IsAlive && Units[ui].Faction == b.Faction)
                                {
                                    if (Units[ui].IsHero && !Units[ui].IsCustomScaledBoss) RecalculateHeroStats(Units[ui]);
                                    else Units[ui].Armor += 2f;
                                }
                            Events.Add(new SimEvent(SimEventKind.UpgradeComplete, b.Center, b.Faction, fs.ArmorUpgradeLevel, $"{GameCatalog.GetUpgradeShortName(doneKind, fs.Race)} Lv.{fs.ArmorUpgradeLevel}!"));
                        }
                        else if (doneKind == UpgradeKind.ArcaneMastery)
                        {
                            fs.ArcaneUpgradeLevel++;
                            Events.Add(new SimEvent(SimEventKind.UpgradeComplete, b.Center, b.Faction, fs.ArcaneUpgradeLevel, $"{GameCatalog.GetUpgradeShortName(doneKind, fs.Race)} Lv.{fs.ArcaneUpgradeLevel}!"));
                        }
                        else if (doneKind == UpgradeKind.SacredVigor)
                        {
                            fs.SanctuaryUpgradeLevel++;
                            Events.Add(new SimEvent(SimEventKind.UpgradeComplete, b.Center, b.Faction, fs.SanctuaryUpgradeLevel, $"{GameCatalog.GetUpgradeShortName(doneKind, fs.Race)} Lv.{fs.SanctuaryUpgradeLevel}!"));
                        }
                        else if (doneKind == UpgradeKind.FortifiedMasonry)
                        {
                            fs.MasonryUpgradeLevel++;
                            for (int bi = 0; bi < Buildings.Count; bi++)
                            {
                                var fb = Buildings[bi];
                                if (!fb.IsAlive || fb.Faction != b.Faction) continue;
                                float boost = MathF.Round(fb.Spec.MaxHp * 0.25f);
                                fb.MaxHp = MathF.Round(fb.MaxHp + boost);
                                fb.Hp = Math.Min(fb.MaxHp, fb.Hp + boost);
                            }
                            RefreshPopulation();
                            string popName = fs.Race == RaceId.XenoHive ? "Brood Pit" : "Hovel";
                            string upgName = GameCatalog.GetUpgradeShortName(doneKind, fs.Race);
                            Events.Add(new SimEvent(SimEventKind.UpgradeComplete, b.Center, b.Faction, fs.MasonryUpgradeLevel,
                                fs.MasonryUpgradeLevel >= 2 ? $"{upgName} Lv.2! (+2 Pop/{popName})" : $"{upgName} Lv.1!"));
                        }
                        else if (doneKind == UpgradeKind.TimberAxes)
                        {
                            fs.TimberAxesLevel++;
                            Events.Add(new SimEvent(SimEventKind.UpgradeComplete, b.Center, b.Faction, fs.TimberAxesLevel, $"{GameCatalog.GetUpgradeShortName(doneKind, fs.Race)} Lv.{fs.TimberAxesLevel}!"));
                        }
                        else if (doneKind == UpgradeKind.WarBarding)
                        {
                            fs.WarBardingLevel++;
                            for (int ui = 0; ui < Units.Count; ui++)
                                if (Units[ui].IsAlive && Units[ui].Faction == b.Faction && Units[ui].Spec.IsMounted)
                                {
                                    if (Units[ui].IsHero && !Units[ui].IsCustomScaledBoss) RecalculateHeroStats(Units[ui]);
                                    else Units[ui].Armor += 3f;
                                }
                            Events.Add(new SimEvent(SimEventKind.UpgradeComplete, b.Center, b.Faction, fs.WarBardingLevel, $"{GameCatalog.GetUpgradeShortName(doneKind, fs.Race)} Lv.{fs.WarBardingLevel}!"));
                        }
                        else if (doneKind == UpgradeKind.DragonfireScale)
                        {
                            fs.DragonScaleLevel++;
                            for (int ui = 0; ui < Units.Count; ui++)
                                if (Units[ui].IsAlive && Units[ui].Faction == b.Faction && Units[ui].Spec.IsFlying)
                                {
                                    if (Units[ui].IsHero && !Units[ui].IsCustomScaledBoss) RecalculateHeroStats(Units[ui]);
                                    else { Units[ui].MaxHp += 60f; Units[ui].Hp += 60f; }
                                }
                            Events.Add(new SimEvent(SimEventKind.UpgradeComplete, b.Center, b.Faction, fs.DragonScaleLevel, $"{GameCatalog.GetUpgradeShortName(doneKind, fs.Race)} Lv.{fs.DragonScaleLevel}!"));
                        }
                        else if (doneKind == UpgradeKind.SiegeEngineering)
                        {
                            fs.SiegeEngineeringLevel++;
                            Events.Add(new SimEvent(SimEventKind.UpgradeComplete, b.Center, b.Faction, fs.SiegeEngineeringLevel, $"{GameCatalog.GetUpgradeShortName(doneKind, fs.Race)} Lv.{fs.SiegeEngineeringLevel}!"));
                        }
                        else if (doneKind == UpgradeKind.BattleTactics)
                        {
                            fs.BattleTacticsLevel++;
                            Events.Add(new SimEvent(SimEventKind.UpgradeComplete, b.Center, b.Faction, fs.BattleTacticsLevel, $"{GameCatalog.GetUpgradeShortName(doneKind, fs.Race)} Lv.{fs.BattleTacticsLevel}!"));
                        }
                        else if (doneKind == UpgradeKind.KeepTierUpgrade)
                        {
                            fs.KeepTier = Math.Min(3, fs.KeepTier + 1);
                            for (int bi = 0; bi < Buildings.Count; bi++)
                            {
                                var fb = Buildings[bi];
                                if (!fb.IsAlive || fb.Faction != b.Faction || fb.Type is not (BuildingType.Keep or BuildingType.Overhive)) continue;
                                fb.MaxHp += 260f;
                                fb.Hp = Math.Min(fb.MaxHp, fb.Hp + 260f);
                            }
                            RefreshPopulation();
                            Events.Add(new SimEvent(SimEventKind.UpgradeComplete, b.Center, b.Faction, fs.KeepTier, $"{GameCatalog.GetKeepTierName(fs.KeepTier, fs.Race)} Complete!"));
                        }
                    }
                }

                if (b.PendingTowerUpgrade != TowerUpgradeMode.None)
                {
                    b.TowerUpgradeTimer -= dt * ((Mutators & BattleMutator.RapidSiege) != 0 ? 2.0f : 1.0f);
                    b.WorkPulseTimer = 0.25f;
                    if (b.TowerUpgradeTimer <= 0f)
                    {
                        TowerUpgradeMode doneMode = b.PendingTowerUpgrade;
                        b.PendingTowerUpgrade = TowerUpgradeMode.None;
                        b.TowerUpgradeTimer = 0f;
                        b.TowerUpgradeTotalTime = 0f;
                        b.TowerMode = doneMode;
                        float hpBoost = doneMode switch
                        {
                            TowerUpgradeMode.ArcaneFrost => 160f,
                            TowerUpgradeMode.HeavyCannon => 240f,
                            TowerUpgradeMode.VenomAcid => 180f,
                            TowerUpgradeMode.BioPlasma => 190f,
                            _ => 0f
                        };
                        b.MaxHp += hpBoost;
                        b.Hp = Math.Min(b.MaxHp, b.Hp + hpBoost);
                        Events.Add(new SimEvent(SimEventKind.UpgradeComplete, b.Center, b.Faction, (float)doneMode, $"{GameCatalog.GetTowerUpgradeName(doneMode)} Complete!"));
                    }
                }

                if (b.Spec.AttackDamage > 0f)
                {
                    b.AttackCooldownTimer = Math.Max(0f, b.AttackCooldownTimer - dt);
                    if (b.AttackCooldownTimer <= 0f)
                    {
                        FactionState tFs = GetFaction(b.Faction);
                        float tRange = GetEffectiveTowerRange(b);
                        float tDmg = b.Spec.AttackDamage * (1f + tFs.MasonryUpgradeLevel * 0.20f)
                            * (b.Faction == FactionId.Player && ActiveBlessings.Contains(SurvivalBlessingKind.BastionArtillery) ? 1.30f : 1f);
                        float tCd = b.Spec.AttackCooldown;
                        bool isCrawler = b.Type == BuildingType.SpineCrawler;
                        bool isSporeAa = b.Type == BuildingType.SporeCannon;
                        ProjectileKind pk = isCrawler ? ProjectileKind.AcidGlob : (isSporeAa ? ProjectileKind.BioPlasma : ProjectileKind.TowerBolt);
                        bool tSlow = isCrawler;
                        float tSplash = isCrawler ? 28f : (isSporeAa ? 34f : 0f);
                        float airMult = isSporeAa ? 1.60f : 1.0f;

                        if (b.TowerMode == TowerUpgradeMode.ArcaneFrost)
                        { tDmg *= 1.35f; pk = ProjectileKind.FrostBolt; tSlow = true; }
                        else if (b.TowerMode == TowerUpgradeMode.HeavyCannon)
                        { tDmg *= 1.65f; tCd *= 1.18f; pk = ProjectileKind.CannonBall; tSplash = 58f; }
                        else if (b.TowerMode == TowerUpgradeMode.VenomAcid)
                        { tDmg *= 1.50f; pk = ProjectileKind.AcidGlob; tSlow = true; tSplash = 52f; }
                        else if (b.TowerMode == TowerUpgradeMode.BioPlasma)
                        { tDmg *= 1.45f; tCd *= 0.85f; pk = ProjectileKind.BioPlasma; tSplash = 42f; airMult = 1.85f; }

                        UnitEntity? target = null;
                        if (isSporeAa)
                        {
                            float bestD2 = tRange * tRange;
                            for (int ui = 0; ui < Units.Count; ui++)
                            {
                                var cand = Units[ui];
                                if (!cand.IsAlive || cand.IsHiddenInside || !cand.Spec.IsFlying || !AreHostile(b.Faction, cand.Faction)) continue;
                                float d2 = Vec2.DistanceSquared(b.Center, cand.Position);
                                if (d2 <= bestD2) { bestD2 = d2; target = cand; }
                            }
                        }
                        if (target == null) target = FindNearestHostileUnit(b.Faction, b.Center, tRange);
                        if (target != null)
                        {
                            b.AttackCooldownTimer = tCd;
                            b.FireAnimTimer = 0.35f;
                            float finalDmg = target.Spec.IsFlying ? tDmg * airMult : tDmg;
                            SpawnProjectile(pk, b.Faction, b.Center + new Vec2(0f, -24f), target.Id, -1, target.Position, pk == ProjectileKind.BioPlasma ? 480f : (pk == ProjectileKind.CannonBall ? 360f : 420f), finalDmg, tSlow, -1, tSplash);
                            string tTag = pk == ProjectileKind.CannonBall ? "CANNON"
                                : (pk == ProjectileKind.BioPlasma ? "PLASMA"
                                : (pk == ProjectileKind.AcidGlob ? "ACID"
                                : (pk == ProjectileKind.FrostBolt ? "FROST" : "")));
                            Events.Add(new SimEvent(SimEventKind.TowerFired, b.Center + new Vec2(0f, -24f), b.Faction, 0f, tTag));
                        }
                        else
                        {
                            var creepTgt = FindNearestHostileCreepNode(b.Faction, b.Center, tRange);
                            if (creepTgt != null)
                            {
                                b.AttackCooldownTimer = tCd;
                                b.FireAnimTimer = 0.35f;
                                creepTgt.Hp -= MathF.Max(4f, tDmg);
                                string cTag = pk == ProjectileKind.CannonBall ? "CANNON"
                                    : (pk == ProjectileKind.BioPlasma ? "PLASMA"
                                    : (pk == ProjectileKind.AcidGlob ? "ACID"
                                    : (pk == ProjectileKind.FrostBolt ? "FROST" : "")));
                                Events.Add(new SimEvent(SimEventKind.TowerFired, b.Center + new Vec2(0f, -24f), b.Faction, 0f, cTag));
                                Events.Add(new SimEvent(SimEventKind.Damage, creepTgt.Position, creepTgt.Faction, tDmg, "CREEP_HIT"));
                                if (creepTgt.Hp <= 0f)
                                {
                                    Events.Add(new SimEvent(SimEventKind.BuildingDestroyed, creepTgt.Position, creepTgt.Faction, 0f, "Bio-Creep Node"));
                                    UpdateFogOfWar();
                                }
                            }
                        }
                    }
                }
            }
        }

        private void UpdateSquads(float dt)
        {
            for (int i = Squads.Count - 1; i >= 0; i--)
            {
                var sq = Squads[i];
                var lt = GetUnit(sq.LieutenantUnitId);
                for (int m = sq.MemberIds.Count - 1; m >= 0; m--)
                {
                    var member = GetUnit(sq.MemberIds[m]);
                    if (member == null || !member.IsAlive) sq.MemberIds.RemoveAt(m);
                }

                if (lt == null || !lt.IsAlive)
                {
                    if (sq.MemberIds.Count > 0)
                    {
                        int pickIdx = -1;
                        int pickTier = -1;
                        for (int si = 0; si < sq.MemberIds.Count; si++)
                        {
                            var cand = GetUnit(sq.MemberIds[si]);
                            if (cand == null || !cand.IsAlive || cand.IsHiddenInside || cand.State == UnitState.EnteringTraining || cand.IsHero || cand.IsSummoned || cand.IsMilitia || cand.Type == UnitType.BileBomber || (cand.Spec.IsFlying && cand.Type != UnitType.Cerebrate) || (cand.Spec.IsSiege && cand.Type != UnitType.HiveLeviathan)) continue;
                            int score = (cand.CanPromoteToLieutenant ? 10 : 0) + cand.Spec.Tier;
                            if (score > pickTier) { pickTier = score; pickIdx = si; }
                        }
                        if (pickIdx < 0)
                        {
                            for (int si = 0; si < sq.MemberIds.Count; si++)
                            {
                                var rem = GetUnit(sq.MemberIds[si]);
                                if (rem != null && rem.SquadId == sq.Id) rem.SquadId = -1;
                            }
                            RemoveSquadAndPruneCommanders(sq);
                            continue;
                        }
                        var successor = GetUnit(sq.MemberIds[pickIdx]);
                        if (successor != null && successor.IsAlive)
                        {
                            sq.MemberIds.RemoveAt(pickIdx);
                            successor.Rank = OfficerRank.Lieutenant;
                            successor.LtArchetype = GameCatalog.ResolveLieutenantArchetype(successor);
                            if (string.IsNullOrEmpty(successor.Name)) successor.Name = NextOfficerName(successor.Spec.IsXeno, !successor.Spec.IsXeno && UsesFemaleCrownPortrait(successor.Type));
                            successor.MaxHp *= GameCatalog.LieutenantHpMult;
                            successor.Hp = Math.Min(successor.MaxHp, successor.Hp * GameCatalog.LieutenantHpMult);
                            successor.AttackDamage *= GameCatalog.LieutenantDamageMult;
                            sq.LieutenantUnitId = successor.Id;
                            lt = successor;
                        }
                    }
                    else { RemoveSquadAndPruneCommanders(sq); continue; }
                }

                if (sq.Order == SquadOrderType.GuardCamp)
                {
                    var keep = GetKeep(sq.Faction);
                    if (keep != null) sq.ZoneCenter = keep.Center;
                }

                if (sq.AutoRecruit && sq.MemberIds.Count < GameCatalog.MaxSquadMembers && lt != null)
                {
                    // Balance AutoRecruit: skip if another AutoRecruit company of the same faction has fewer members!
                    bool hasSmaller = false;
                    for (int s2 = 0; s2 < Squads.Count; s2++)
                    {
                        var other = Squads[s2];
                        if (other.Id != sq.Id && other.Faction == sq.Faction && other.AutoRecruit
                            && other.MemberIds.Count < sq.MemberIds.Count && other.MemberIds.Count < GameCatalog.MaxSquadMembers)
                        { hasSmaller = true; break; }
                    }
                    if (!hasSmaller)
                    {
                        for (int uIdx = 0; uIdx < Units.Count && sq.MemberIds.Count < GameCatalog.MaxSquadMembers; uIdx++)
                        {
                            var cand = Units[uIdx];
                            if (!cand.IsAlive || cand.IsHiddenInside || cand.IsBurrowed || cand.IsMilitia || cand.IsSummoned || cand.Faction != sq.Faction || !cand.IsCombatUnit || cand.IsLieutenant || cand.SquadId >= 0 || cand.ManualMoveTarget.HasValue || cand.ManualGuardPos.HasValue || cand.HoldManualPosition || cand.AttackMoveTarget.HasValue || cand.TargetUnitId >= 0 || cand.TargetBuildingId >= 0) continue;
                            // Only auto-recruit nearby unassigned soldiers so base squads NEVER yank army units back across the map!
                            if (Vec2.DistanceSquared(cand.Position, lt.Position) > 340f * 340f) continue;
                            AddUnitToSquad(cand, sq);
                            break; // One balanced recruit per pass so sibling companies stay even
                        }
                    }
                }

                float hpSum = lt != null ? lt.HpRatio : 1f;
                int count = lt != null ? 1 : 0;
                for (int m = 0; m < sq.MemberIds.Count; m++)
                {
                    var mem = GetUnit(sq.MemberIds[m]);
                    if (mem != null && mem.IsAlive) { hpSum += mem.HpRatio; count++; }
                }
                float avgHp = count > 0 ? hpSum / count : 1f;
                if (sq.AttachedToCommander && GetKeep(sq.Faction) != null && sq.Order != SquadOrderType.GuardCamp)
                {
                    if (!sq.IsRetreating && avgHp < 0.30f) sq.IsRetreating = true;
                    else if (sq.IsRetreating && avgHp > 0.68f) sq.IsRetreating = false;
                }
                else sq.IsRetreating = false;

                if (sq.Order == SquadOrderType.HuntArea) sq.PatrolAngle += dt * 0.38f;
            }
        }

        private void UpdateUnits(float dt)
        {
            BuildingEntity? playerKeep = GetKeep(FactionId.Player);
            BuildingEntity? enemyKeep = GetKeep(FactionId.Enemy);
            _activeBossTelegraphs.Clear();
            for (int ti = 0; ti < Units.Count; ti++)
            {
                var bu = Units[ti];
                if (bu.IsAlive && bu.BossTelegraphTimer > 0f)
                {
                    float rad = MathF.Max(72f, bu.BossTelegraphRadius) + (bu.Type == UnitType.MagmaBehemoth ? 14f : 0f);
                    _activeBossTelegraphs.Add((bu.BossTelegraphPos, rad, bu.Type is UnitType.EmberDrake or UnitType.CrystalBasilisk));
                }
            }
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive) continue;

                if (u.IsSummoned)
                {
                    u.SummonLifeRemaining -= dt;
                    if (u.SummonLifeRemaining <= 0f) { RemoveUnitFromSquad(u); u.Hp = 0f; u.State = UnitState.Dead; continue; }
                }

                float spd = u.Velocity.Length();
                float sizeScale = Math.Clamp(16f / MathF.Max(10f, u.Spec.Radius), 0.65f, 1.25f);
                if (spd > 5f)
                    u.AnimPhase += dt * Math.Clamp(spd / 72f, 0.55f, 2.2f) * 9.2f * sizeScale;
                else
                    u.AnimPhase = MathF.Sin(u.AnimPhase) * Math.Max(0f, 1f - dt * 10f) * 0.5f + MathF.Round(u.AnimPhase / MathF.Tau) * MathF.Tau;
                if (u.AttackCooldownTimer > 0f)
                    u.AttackCooldownTimer = Math.Max(0f, u.AttackCooldownTimer - dt * (u.VeterancyRank >= 3 ? 1.12f : 1f));
                if (u.HealCooldownTimer > 0f) u.HealCooldownTimer = Math.Max(0f, u.HealCooldownTimer - dt);
                if (u.HitFlashTimer > 0f) u.HitFlashTimer = Math.Max(0f, u.HitFlashTimer - dt);
                if (u.HealFlashTimer > 0f) u.HealFlashTimer = Math.Max(0f, u.HealFlashTimer - dt);
                if (u.AttackAnimTimer > 0f)
                {
                    u.AttackAnimTimer = Math.Max(0f, u.AttackAnimTimer - dt);
                    if (u.AttackAnimTimer <= 0f) u.IsBossSlam = false;
                }
                if (u.CastAnimTimer > 0f)
                {
                    u.CastAnimTimer = Math.Max(0f, u.CastAnimTimer - dt);
                    if (u.CastAnimTimer <= 0f) u.LastHealTargetId = -1;
                }
                if (u.SlowTimer > 0f)
                {
                    u.SlowTimer = Math.Max(0f, u.SlowTimer - dt);
                    if (u.SlowTimer <= 0f) u.SlowIsAcid = false;
                }
                if (u.BuffTimer > 0f) u.BuffTimer = Math.Max(0f, u.BuffTimer - dt);
                if (u.WarcallerAuraTimer > 0f) u.WarcallerAuraTimer = Math.Max(0f, u.WarcallerAuraTimer - dt);
                float swiftCdMult = 1f;
                if (u.Faction == FactionId.Player && ActiveBlessings.Count > 0)
                {
                    for (int bi = 0; bi < ActiveBlessings.Count; bi++)
                        if (ActiveBlessings[bi] == SurvivalBlessingKind.SwiftMarch) swiftCdMult *= 1.25f;
                    if (swiftCdMult > 1.75f) swiftCdMult = 1.75f;
                }
                if (u.HeroSkillCooldown > 0f)
                {
                    float cdMult = swiftCdMult * (u.CampaignHeroId == CampaignHeroId.Lyra ? 1.25f : 1f) * (u.HasRelic(RelicKind.CrystalOfMana) ? 1.33f : 1f);
                    u.HeroSkillCooldown = Math.Max(0f, u.HeroSkillCooldown - dt * cdMult);
                }
                if (u.HeroUltCooldown > 0f)
                {
                    float ultMult = swiftCdMult * (u.HasRelic(RelicKind.CrystalOfMana) ? 1.33f : 1f);
                    u.HeroUltCooldown = Math.Max(0f, u.HeroUltCooldown - dt * ultMult);
                }
                if (u.SpecialSkill1Cooldown > 0f) u.SpecialSkill1Cooldown = Math.Max(0f, u.SpecialSkill1Cooldown - dt * swiftCdMult);
                if (u.SpecialSkill2Cooldown > 0f) u.SpecialSkill2Cooldown = Math.Max(0f, u.SpecialSkill2Cooldown - dt * swiftCdMult);
                if (u.CreepNodeCooldown > 0f) u.CreepNodeCooldown = Math.Max(0f, u.CreepNodeCooldown - dt * swiftCdMult);
                if (u.MilitiaTimer > 0f)
                {
                    u.MilitiaTimer -= dt;
                    if (u.MilitiaTimer <= 0f)
                    {
                        u.MilitiaTimer = 0f;
                        u.MaxHp = Math.Max(GameCatalog.Peasant.MaxHp, u.MaxHp - 40f);
                        u.Hp = Math.Clamp(u.Hp, 1f, u.MaxHp);
                        u.Armor = Math.Max(0f, u.Armor - 2f);
                        u.AttackDamage = GameCatalog.Peasant.AttackDamage * (1f + GetFaction(u.Faction).WeaponUpgradeLevel * 0.18f) * MathF.Pow(1.10f, u.VeterancyRank);
                        RemoveUnitFromSquad(u);
                        ClearTransientOrders(u);
                        u.TargetUnitId = -1;
                        u.TargetBuildingId = -1;
                        u.State = UnitState.Idle;
                        u.Path.Clear();
                    }
                }
                if (u.ShieldTimer > 0f)
                {
                    u.ShieldTimer = Math.Max(0f, u.ShieldTimer - dt);
                    if (u.ShieldTimer <= 0f) u.ShieldHp = 0f;
                }
                if (u.LastChargeFxTimer > 0f) u.LastChargeFxTimer = Math.Max(0f, u.LastChargeFxTimer - dt);
                if (u.RepathTimer > 0f) u.RepathTimer = Math.Max(0f, u.RepathTimer - dt);
                if (u.FleeTimer > 0f) u.FleeTimer = Math.Max(0f, u.FleeTimer - dt);

                // Passive regeneration (Keep proximity, Bio-Creep, Burrow, Templar/Champion innate, Chalice relic, Sacred Vigor)
                var homeKeep = u.Faction == FactionId.Player ? playerKeep : (u.Faction == FactionId.Enemy ? enemyKeep : null);
                u.OnCreep = u.Spec.IsXeno && IsOnFriendlyCreep(u.Faction, u.Position);
                float regen = u.Spec.SelfRegen + u.CountRelic(RelicKind.ChaliceOfRenewal) * 6.0f + u.CountRelic(RelicKind.VoidSymbioteCore) * 5.0f;
                if (u.OnCreep) regen += 2.0f;
                if (u.IsBurrowed) regen += 3.0f;
                if (u.IsHero || u.Type is UnitType.Templar or UnitType.Champion or UnitType.Cerebrate or UnitType.BroodQueen or UnitType.HiveLeviathan)
                    regen += GetFaction(u.Faction).SanctuaryUpgradeLevel * 2.0f;
                if (u.TalentTier2 == HeroTalent.TitanResilience) regen += 4.0f;
                if (u.Spec.IsXeno && GetFaction(u.Faction).Doctrine == CommanderDoctrine.ApexBrood) regen += 1.6f;
                if (u.ActiveSquadAura == LieutenantArchetype.RunebladeMarshal || u.ActiveSquadAura == LieutenantArchetype.GrandChampionOfficer)
                    regen += 2.5f;
                if (u.VeterancyRank >= 2)
                    regen += 2.0f;
                bool nearAnyHomeKeep = false;
                if (homeKeep != null && Vec2.DistanceSquared(u.Position, homeKeep.Center) <= 220f * 220f)
                    nearAnyHomeKeep = true;
                else
                {
                    for (int kbIdx = 0; kbIdx < Buildings.Count; kbIdx++)
                    {
                        var kb = Buildings[kbIdx];
                        if (kb.IsAlive && kb.IsConstructed && kb.Faction == u.Faction && kb.Type is BuildingType.Keep or BuildingType.Overhive
                            && Vec2.DistanceSquared(u.Position, kb.Center) <= 220f * 220f)
                        { nearAnyHomeKeep = true; break; }
                    }
                }
                if (nearAnyHomeKeep)
                    regen += 4.5f;
                if (regen > 0f && u.Hp < u.MaxHp)
                    u.Hp = Math.Min(u.MaxHp, u.Hp + dt * regen);

                if (u.IsWorker && u.State != UnitState.Dead) UpdateWorker(u, dt);
                else UpdateCombatUnit(u, dt);
            }
        }

        private void UpdateWorker(UnitEntity u, float dt)
        {
            if (HandleTrainingLifecycle(u, dt)) return;

            if (u.ManualMoveTarget.HasValue)
            {
                if (Vec2.Distance(u.Position, u.ManualMoveTarget.Value) <= 22f)
                {
                    u.ManualMoveTarget = null;
                    if (!AdvanceWaypointOrPatrol(u)) { u.Velocity = Vec2.Zero; u.State = UnitState.Idle; }
                }
                else { u.State = UnitState.Moving; MoveAlongPath(u, u.ManualMoveTarget.Value, dt); return; }
            }

            if (u.AttackMoveTarget.HasValue)
            {
                var amHostile = FindNearestHostileUnit(u.Faction, u.Position, 220f, u);
                if (amHostile != null) { ExecuteCombatAgainstUnit(u, amHostile, dt); return; }
                var amBldg = FindNearestHostileBuilding(u.Faction, u.Position, 220f);
                if (amBldg != null) { ExecuteCombatAgainstBuilding(u, amBldg, dt); return; }
                var amNode = FindNearestHostileCreepNode(u.Faction, u.Position, 160f);
                if (amNode != null)
                {
                    EngageHostileCreepNode(u, amNode, dt, allowChase: true);
                    return;
                }
                if (Vec2.Distance(u.Position, u.AttackMoveTarget.Value) <= 26f)
                {
                    u.AttackMoveTarget = null;
                    if (!AdvanceWaypointOrPatrol(u)) { u.HoldManualPosition = true; u.Velocity = Vec2.Zero; u.State = UnitState.Idle; }
                }
                else { u.State = UnitState.Moving; MoveAlongPath(u, u.AttackMoveTarget.Value, dt); return; }
            }

            // Player-focused hostile target override (Unit or Building)
            if (u.TargetUnitId >= 0)
            {
                var focusU = GetUnit(u.TargetUnitId);
                if (focusU != null && focusU.IsAlive && !focusU.IsHiddenInside && AreHostile(u.Faction, focusU.Faction) && CanAttackUnit(u, focusU) && IsUnitDetected(focusU, u.Faction))
                {
                    if (TryCombatAutoSupportAndSkills(u, focusU)) return;
                    ExecuteCombatAgainstUnit(u, focusU, dt);
                    return;
                }
                u.TargetUnitId = -1;
            }
            if (u.TargetBuildingId >= 0 && u.State != UnitState.EnteringTraining && u.State != UnitState.Building)
            {
                var focusB = GetBuilding(u.TargetBuildingId);
                if (focusB != null && focusB.IsAlive && AreHostile(u.Faction, focusB.Faction))
                {
                    ExecuteCombatAgainstBuilding(u, focusB, dt);
                    return;
                }
                u.TargetBuildingId = -1;
            }

            if (u.FleeTimer > 0f)
            {
                var shelter = FindNearestDropOff(u.Faction, u.Position, TileKind.OreVein) ?? GetKeep(u.Faction);
                if (shelter != null) { u.State = UnitState.Retreating; MoveAlongPath(u, NearestPointAroundBuilding(shelter, u.Position), dt); }
                return;
            }
            if (u.State == UnitState.Retreating && u.TargetBuildingId >= 0)
            {
                var resumeBld = GetBuilding(u.TargetBuildingId);
                if (resumeBld != null && resumeBld.IsAlive && resumeBld.Faction == u.Faction && (!resumeBld.IsConstructed || (!resumeBld.Spec.IsOrganic && resumeBld.Hp < resumeBld.MaxHp)))
                {
                    if (resumeBld.IsConstructed && FindNearestHostileUnit(u.Faction, resumeBld.Center, 240f) != null)
                    {
                        u.TargetBuildingId = -1;
                        u.State = UnitState.Idle;
                    }
                    else
                        u.State = UnitState.Building;
                }
            }

            if (u.HoldManualPosition && !u.ManualMoveTarget.HasValue)
            {
                u.State = UnitState.Idle;
                u.Velocity = Vec2.Zero;
                return;
            }

            if (u.State == UnitState.ReturningResource && u.CarriedAmount > 0)
            {
                var dropOff = FindNearestDropOff(u.Faction, u.Position, u.CarriedResourceKind, excludeBlockedForWorkerId: u.Id);
                if (dropOff == null) { u.Velocity = Vec2.Zero; return; } // Keep ReturningResource state so cargo auto-deposits once a drop-off is rebuilt!
                Vec2 dropPt = NearestPointAroundBuilding(dropOff, u.Position);
                if (DistanceToBuildingFootprint(u.Position, dropOff) <= 68f)
                {
                    FactionState fs = GetFaction(u.Faction);
                    if (u.CarriedResourceKind == TileKind.Forest) { fs.Timber += u.CarriedAmount; if (u.Faction == FactionId.Player) TotalTimberHarvested += u.CarriedAmount; else if (u.Faction == FactionId.Enemy) EnemyTotalTimberHarvested += u.CarriedAmount; RecordFactionIncome(u.Faction, u.CarriedAmount, 0); }
                    else { fs.Ore += u.CarriedAmount; if (u.Faction == FactionId.Player) TotalOreHarvested += u.CarriedAmount; else if (u.Faction == FactionId.Enemy) EnemyTotalOreHarvested += u.CarriedAmount; RecordFactionIncome(u.Faction, 0, u.CarriedAmount); }
                    Events.Add(new SimEvent(SimEventKind.ResourceDeposit, dropOff.Center, u.Faction, u.CarriedAmount,
                        u.CarriedResourceKind == TileKind.Forest ? $"+{u.CarriedAmount} Timb" : $"+{u.CarriedAmount} Ore"));
                    u.CarriedAmount = 0; u.State = UnitState.Gathering;
                    TileKind nextKind = u.AssignedDuty switch
                    {
                        WorkerDuty.GatherTimber => TileKind.Forest,
                        WorkerDuty.MineOre => TileKind.OreVein,
                        _ => u.CarriedResourceKind
                    };
                    if (!u.TargetTile.HasValue || Map.GetTile(u.TargetTile.Value.X, u.TargetTile.Value.Y) != nextKind || Map.GetResource(u.TargetTile.Value.X, u.TargetTile.Value.Y) <= 0 || IsWorkerBlockedFromTile(u.Id, u.TargetTile.Value))
                        u.TargetTile = Map.FindNearestResourceTile(u.Position, nextKind, nextKind == TileKind.OreVein ? 56 : 36, (u.Faction == FactionId.Player || DisableEnemyAi) ? (t => CountWorkersTargetingTile(u.Faction, t, u.Id)) : null, t => IsResourceTileGuardedByHostile(u.Faction, t) || IsWorkerBlockedFromTile(u.Id, t));
                    if (u.TargetTile.HasValue) AssignPath(u, NearestAdjacentWalkable(u.TargetTile.Value, u.Position));
                }
                else MoveAlongPath(u, dropPt, dt);
                return;
            }
            if (u.CarriedAmount > 0 && u.State == UnitState.Idle && !u.HoldManualPosition)
            {
                // Auto-recover carrying worker after transient path block so cargo is never silently lost!
                u.State = UnitState.ReturningResource;
                var recDrop = FindNearestDropOff(u.Faction, u.Position, u.CarriedResourceKind, excludeBlockedForWorkerId: u.Id);
                if (recDrop != null) AssignPath(u, NearestPointAroundBuilding(recDrop, u.Position));
                return;
            }

            if (u.AssignedDuty == WorkerDuty.BuildAndRepair || u.State == UnitState.Building)
            {
                var buildTarget = GetBuilding(u.TargetBuildingId);
                if (buildTarget == null || !buildTarget.IsAlive || (buildTarget.IsConstructed && buildTarget.Hp >= buildTarget.MaxHp) || IsWorkerBlockedFromBuilding(u.Id, buildTarget.Id))
                {
                    buildTarget = FindBuildingNeedingWork(u.Faction, u.Position, excludeWorkerId: u.Id);
                    u.TargetBuildingId = buildTarget?.Id ?? -1;
                }
                if (buildTarget == null && u.CarriedAmount > 0)
                {
                    var drop = FindNearestDropOff(u.Faction, u.Position, u.CarriedResourceKind, excludeBlockedForWorkerId: u.Id);
                    if (drop != null)
                    {
                        u.State = UnitState.ReturningResource;
                        AssignPath(u, NearestPointAroundBuilding(drop, u.Position));
                        return;
                    }
                }
                if (buildTarget == null && u.AssignedDuty == WorkerDuty.BuildAndRepair && u.ManualDutyOverride)
                {
                    bool wasWorking = u.State != UnitState.Idle;
                    u.State = UnitState.Idle;
                    u.Velocity = Vec2.Zero;
                    if (wasWorking)
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, u.Position, u.Faction, 0f, "WORKER_IDLE_BUILDER"));
                    return;
                }
                if (buildTarget != null)
                {
                    u.State = UnitState.Building;
                    if (DistanceToBuildingFootprint(u.Position, buildTarget) <= 68f)
                    {
                        // Asymmetric Xeno Hive: Drone morphs directly into the living bio-building (consumed!)
                        if (u.Type == UnitType.Drone && buildTarget.Spec.IsOrganic && !buildTarget.IsConstructed)
                        {
                            if (!buildTarget.IsMorphing)
                            {
                                if (u.CarriedAmount > 0)
                                {
                                    var mFs = GetFaction(u.Faction);
                                    if (u.CarriedResourceKind == TileKind.Forest) { mFs.Timber += u.CarriedAmount; if (u.Faction == FactionId.Player) TotalTimberHarvested += u.CarriedAmount; else if (u.Faction == FactionId.Enemy) EnemyTotalTimberHarvested += u.CarriedAmount; RecordFactionIncome(u.Faction, u.CarriedAmount, 0); }
                                    else { mFs.Ore += u.CarriedAmount; if (u.Faction == FactionId.Player) TotalOreHarvested += u.CarriedAmount; else if (u.Faction == FactionId.Enemy) EnemyTotalOreHarvested += u.CarriedAmount; RecordFactionIncome(u.Faction, 0, u.CarriedAmount); }
                                    u.CarriedAmount = 0;
                                }
                                buildTarget.IsMorphing = true;
                                buildTarget.BuildProgress = Math.Max(buildTarget.BuildProgress, 0.1f);
                                buildTarget.Hp = Math.Max(buildTarget.Hp, buildTarget.MaxHp * 0.20f);
                                u.Hp = 0f;
                                u.State = UnitState.Dead;
                                Events.Add(new SimEvent(SimEventKind.BuildHammer, buildTarget.Center, u.Faction, 1f, "XENO_MORPH"));
                                RefreshPopulation();
                                return;
                            }
                            u.State = UnitState.Idle;
                            u.TargetBuildingId = -1;
                            return;
                        }
                        u.Velocity = Vec2.Zero;
                        u.FacingAngle = MathF.Atan2(buildTarget.Center.Y - u.Position.Y, buildTarget.Center.X - u.Position.X);
                        u.GatherProgress += dt;
                        if (u.GatherProgress >= 0.85f)
                        {
                            u.GatherProgress = 0f;
                            u.AttackAnimTimer = 0.28f;
                            u.AttackSwingParity ^= 1;
                            buildTarget.WorkPulseTimer = 0.50f;
                            Events.Add(new SimEvent(SimEventKind.BuildHammer, buildTarget.Center, u.Faction));
                        }
                        if (!buildTarget.IsConstructed)
                        {
                            float buildMult = (Mutators & BattleMutator.RapidSiege) != 0 ? 2.0f : 1.0f;
                            buildTarget.BuildProgress += dt * buildMult;
                            buildTarget.Hp = Math.Min(buildTarget.MaxHp, buildTarget.Hp + (buildTarget.MaxHp * 0.8f / buildTarget.Spec.BuildTime) * dt * buildMult);
                            if (buildTarget.BuildProgress >= buildTarget.Spec.BuildTime)
                            {
                                buildTarget.IsConstructed = true; buildTarget.BuildProgress = buildTarget.Spec.BuildTime; buildTarget.Hp = Math.Clamp(buildTarget.Hp, 1f, buildTarget.MaxHp);
                                if (buildTarget.Faction == FactionId.Player) _tutTrainedOrBuilt = true;
                                RefreshPopulation();
                                Events.Add(new SimEvent(SimEventKind.BuildingComplete, buildTarget.Center, buildTarget.Faction, 0f, $"{buildTarget.Spec.Name} Built!"));
                            }
                        }
                        else if (buildTarget.Hp < buildTarget.MaxHp && !buildTarget.Spec.IsOrganic)
                            buildTarget.Hp = Math.Min(buildTarget.MaxHp, buildTarget.Hp + dt * 28f);
                    }
                    else MoveAlongPath(u, NearestPointAroundBuilding(buildTarget, u.Position), dt);
                    return;
                }
            }

            TileKind desiredKind = u.AssignedDuty switch
            {
                WorkerDuty.GatherTimber => TileKind.Forest,
                WorkerDuty.MineOre => TileKind.OreVein,
                _ => (u.TargetTile.HasValue && Map.GetTile(u.TargetTile.Value.X, u.TargetTile.Value.Y) == TileKind.OreVein) ? TileKind.OreVein : TileKind.Forest
            };
            bool hasValidTile = u.TargetTile.HasValue && Map.GetResource(u.TargetTile.Value.X, u.TargetTile.Value.Y) > 0
                && Map.GetTile(u.TargetTile.Value.X, u.TargetTile.Value.Y) is TileKind.Forest or TileKind.OreVein;
            TileKind activeTileKind = hasValidTile ? Map.GetTile(u.TargetTile!.Value.X, u.TargetTile.Value.Y) : desiredKind;
            // Stay on a valid fallback resource tile instead of re-scanning & resetting A* 60x/sec; only probe periodically when RepathTimer expires!
            bool needResourceSearch = (!hasValidTile && (u.State != UnitState.Idle || u.RepathTimer <= 0f))
                || (hasValidTile && activeTileKind != desiredKind && u.RepathTimer <= 0f);
            if (needResourceSearch)
            {
                int mapMaxR = Math.Max(Map.Width, Map.Height);
                int searchR = u.State == UnitState.Idle ? mapMaxR : (desiredKind == TileKind.OreVein ? 56 : 36);
                Func<Int2, int>? spreadFn = (u.Faction == FactionId.Player || DisableEnemyAi) ? (t => CountWorkersTargetingTile(u.Faction, t, u.Id)) : null;
                Int2? primary = Map.FindNearestResourceTile(u.Position, desiredKind, searchR, spreadFn, t => IsResourceTileGuardedByHostile(u.Faction, t) || IsWorkerBlockedFromTile(u.Id, t));
                if (primary.HasValue)
                {
                    u.TargetTile = primary;
                    activeTileKind = desiredKind;
                    AssignPath(u, NearestAdjacentWalkable(u.TargetTile.Value, u.Position));
                }
                else if (hasValidTile && !IsResourceTileGuardedByHostile(u.Faction, u.TargetTile!.Value) && !IsWorkerBlockedFromTile(u.Id, u.TargetTile!.Value))
                {
                    // Keep walking/harvesting our fallback tile and wait 3.0s before probing primary again
                    u.RepathTimer = 3.0f;
                }
                else
                {
                    TileKind fallback = desiredKind == TileKind.Forest ? TileKind.OreVein : TileKind.Forest;
                    int fbR = u.State == UnitState.Idle ? mapMaxR : (fallback == TileKind.OreVein ? 56 : 36);
                    u.TargetTile = Map.FindNearestResourceTile(u.Position, fallback, fbR, spreadFn, t => IsResourceTileGuardedByHostile(u.Faction, t) || IsWorkerBlockedFromTile(u.Id, t));
                    if (!u.TargetTile.HasValue && searchR < mapMaxR)
                    {
                        u.TargetTile = Map.FindNearestResourceTile(u.Position, desiredKind, mapMaxR, spreadFn, t => IsResourceTileGuardedByHostile(u.Faction, t) || IsWorkerBlockedFromTile(u.Id, t));
                        if (u.TargetTile.HasValue) activeTileKind = desiredKind;
                        else
                        {
                            u.TargetTile = Map.FindNearestResourceTile(u.Position, fallback, mapMaxR, spreadFn, t => IsResourceTileGuardedByHostile(u.Faction, t) || IsWorkerBlockedFromTile(u.Id, t));
                            if (u.TargetTile.HasValue) activeTileKind = fallback;
                        }
                    }
                    else if (u.TargetTile.HasValue)
                    {
                        activeTileKind = fallback;
                    }
                    if (u.TargetTile.HasValue)
                    {
                        AssignPath(u, NearestAdjacentWalkable(u.TargetTile.Value, u.Position));
                        u.RepathTimer = 3.0f;
                    }
                    else
                    {
                        // Map has no unguarded resources at all — throttle idle scans to 3.0s instead of running every tick!
                        u.RepathTimer = 3.0f;
                    }
                }
            }
            desiredKind = activeTileKind;

            if (u.TargetTile.HasValue)
            {
                u.State = UnitState.Gathering;
                Vec2 resPos = Map.TileToWorldCenter(u.TargetTile.Value.X, u.TargetTile.Value.Y);
                if (Vec2.Distance(u.Position, resPos) <= WorldMap.TileSize * 1.55f)
                {
                    u.Velocity = Vec2.Zero;
                    u.FacingAngle = MathF.Atan2(resPos.Y - u.Position.Y, resPos.X - u.Position.X);
                    float axesLv = GetFaction(u.Faction).TimberAxesLevel;
                    float speedBonus = (HasLumberMill(u.Faction) && desiredKind == TileKind.Forest ? 1.25f : 1.0f) * (1f + axesLv * 0.35f);
                    float prevGp = u.GatherProgress;
                    u.GatherProgress += dt * speedBonus;
                    if (MathF.Floor(prevGp / 0.80f) != MathF.Floor(u.GatherProgress / 0.80f))
                    {
                        u.AttackAnimTimer = 0.28f;
                        u.AttackSwingParity ^= 1;
                        Events.Add(new SimEvent(desiredKind == TileKind.Forest ? SimEventKind.GatherChop : SimEventKind.GatherMine, resPos, u.Faction, 0f, u.Spec.IsXeno ? "XENO" : ""));
                    }
                    if (u.GatherProgress >= (desiredKind == TileKind.Forest ? 1.65f : 1.95f))
                    {
                        u.GatherProgress = 0f;
                        u.AttackAnimTimer = 0.24f;
                        int carryCap = (desiredKind == TileKind.Forest ? u.Spec.TimberCarry : u.Spec.OreCarry) + (int)axesLv * 4;
                        Int2 harvestedTile = u.TargetTile.Value;
                        int harvested = Map.HarvestTile(harvestedTile.X, harvestedTile.Y, carryCap);
                        if (harvested > 0)
                        {
                            if (Map.GetResource(harvestedTile.X, harvestedTile.Y) <= 0)
                                CheckResourceExhaustionAlert(u.Faction, harvestedTile, desiredKind);
                            u.CarriedResourceKind = desiredKind; u.CarriedAmount = harvested; u.State = UnitState.ReturningResource;
                            var drop = FindNearestDropOff(u.Faction, u.Position, u.CarriedResourceKind, excludeBlockedForWorkerId: u.Id);
                            if (drop != null) AssignPath(u, NearestPointAroundBuilding(drop, u.Position));
                        }
                        else u.TargetTile = null;
                    }
                }
                else MoveAlongPath(u, NearestAdjacentWalkable(u.TargetTile.Value, u.Position), dt);
            }
            else { u.State = UnitState.Idle; u.Velocity = Vec2.Zero; }
        }

        private void PromoteDojoTraineeToInsideOrder(BuildingEntity b, UnitEntity u)
        {
            u.State = UnitState.TrainingInside;
            u.Velocity = Vec2.Zero;
            u.Path.Clear();
            u.StuckTimer = 0f;
            u.StuckRetries = 0;
            // Arrival-order FIFO: place newly arrived trainee after any already-inside trainees so active progress never preempts/regresses!
            int curIdx = b.ActiveTraineeIds.IndexOf(u.Id);
            if (curIdx >= 0)
            {
                b.ActiveTraineeIds.RemoveAt(curIdx);
                int insertAt = 0;
                while (insertAt < b.ActiveTraineeIds.Count)
                {
                    var other = GetUnit(b.ActiveTraineeIds[insertAt]);
                    if (other != null && other.IsAlive && other.State == UnitState.TrainingInside) insertAt++;
                    else break;
                }
                b.ActiveTraineeIds.Insert(insertAt, u.Id);
            }
        }

        private bool HandleTrainingLifecycle(UnitEntity u, float dt)
        {
            if (u.State == UnitState.EnteringTraining)
            {
                var b = GetBuilding(u.TrainingBuildingId);
                if (b == null || !b.IsAlive)
                {
                    if (u.TrainingTargetType.HasValue)
                    {
                        var rfs = GetFaction(u.Faction);
                        var rSpec = GameCatalog.GetUnit(u.TrainingTargetType.Value);
                        rfs.Ore += rSpec.TrainCostOre;
                        rfs.Timber += rSpec.TrainCostTimber;
                    }
                    u.State = UnitState.Idle; u.TrainingBuildingId = -1; u.TrainingTargetType = null; return true;
                }
                if (DistanceToBuildingFootprint(u.Position, b) <= 64f
                    || (u.StuckRetries >= 1 && DistanceToBuildingFootprint(u.Position, b) <= 116f))
                {
                    PromoteDojoTraineeToInsideOrder(b, u);
                }
                else MoveAlongPath(u, NearestPointAroundBuilding(b, u.Position), dt);
                return true;
            }
            if (u.State == UnitState.TrainingInside)
            {
                var b = GetBuilding(u.TrainingBuildingId);
                if (b == null || !b.IsAlive || !u.TrainingTargetType.HasValue)
                { u.State = UnitState.Idle; u.TrainingBuildingId = -1; u.TrainingTargetType = null; return true; }
                // Strict FIFO single-unit dojo training: first trainee actually inside progresses (never stalled by a distant walker!)
                int activeInsideId = -1;
                for (int ti = 0; ti < b.ActiveTraineeIds.Count; ti++)
                {
                    var tu = GetUnit(b.ActiveTraineeIds[ti]);
                    if (tu != null && tu.IsAlive && tu.State == UnitState.TrainingInside) { activeInsideId = tu.Id; break; }
                }
                if (activeInsideId >= 0 && activeInsideId != u.Id)
                    return true;
                u.TrainingTimer -= dt * ((Mutators & BattleMutator.RapidSiege) != 0 ? 2.0f : 1.0f);
                if (u.TrainingTimer <= 0f)
                {
                    UnitType evolved = u.TrainingTargetType.Value;
                    UnitSpec spec = GameCatalog.GetUnit(evolved);
                    _workerBlockedBuilding.Remove(u.Id);
                    _workerBlockedTile.Remove(u.Id);
                    FactionState fs = GetFaction(u.Faction);
                    if (u.CarriedAmount > 0)
                    {
                        if (u.CarriedResourceKind == TileKind.OreVein) fs.Ore += u.CarriedAmount;
                        else fs.Timber += u.CarriedAmount;
                        u.CarriedAmount = 0;
                    }
                    b.ActiveTraineeIds.Remove(u.Id);
                    bool isMount = b.Type == BuildingType.Stables;
                    if (!isMount)
                        u.Disciplines |= GameCatalog.GetBuildingDiscipline(b.Type);
                    u.Type = evolved;
                    u.MaxHp = u.Faction == FactionId.Player ? MathF.Round(spec.MaxHp * PlayerHpMult) : spec.MaxHp;
                    u.Armor = spec.Armor + fs.ArmorUpgradeLevel * 2f + (spec.IsMounted ? fs.WarBardingLevel * 3f : 0f);
                    float weapMult = 1f + fs.WeaponUpgradeLevel * 0.18f;
                    if (fs.Doctrine == CommanderDoctrine.IronVanguard && !spec.IsXeno && !spec.IsFlying && !spec.IsSiege && !spec.IsMounted && evolved != UnitType.Peasant)
                    {
                        u.MaxHp = MathF.Round(u.MaxHp * 1.15f);
                        if (!spec.IsRanged || spec.Style == CombatStyle.Hybrid) weapMult *= 1.12f;
                    }
                    u.AttackDamage = spec.AttackDamage * weapMult;
                    if (u.VeterancyRank > 0)
                    {
                        u.MaxHp = MathF.Round(u.MaxHp * MathF.Pow(1.08f, u.VeterancyRank));
                        u.AttackDamage = MathF.Round(u.AttackDamage * MathF.Pow(1.10f, u.VeterancyRank));
                        u.Armor += u.VeterancyRank;
                    }
                    if (u.IsLieutenant)
                    {
                        u.LtArchetype = GameCatalog.ResolveLieutenantArchetype(u);
                        u.MaxHp *= GameCatalog.LieutenantHpMult;
                        u.AttackDamage *= GameCatalog.LieutenantDamageMult;
                        if (u.IsCommander)
                        {
                            u.MaxHp *= GameCatalog.CommanderHpMult;
                            u.AttackDamage *= GameCatalog.CommanderDamageMult;
                        }
                    }
                    if (u.IsHero) RecalculateHeroStats(u, fullHeal: true);
                    else u.Hp = u.MaxHp;
                    if (u.Faction == FactionId.Player) _tutEvolved = true;
                    u.AssignedDuty = WorkerDuty.Auto;
                    u.TrainingBuildingId = -1; u.TrainingTargetType = null; u.TrainingTimer = 0f; u.TrainingTotalTime = 0f;
                    u.TargetBuildingId = -1;
                    Vec2 doorPt = NearestPointAroundBuilding(b, b.RallyPoint);
                    Int2 doorTile = Map.WorldToTile(doorPt);
                    if (!Map.IsWalkable(doorTile.X, doorTile.Y)) doorTile = Map.FindNearestWalkableTile(doorTile.X, doorTile.Y, 6);
                    u.Position = Map.TileToWorldCenter(doorTile.X, doorTile.Y);
                    u.LastProgressPos = u.Position;
                    Vec2 gradRally = ResolveBuildingRallyDest(b, u);
                    if (u.SquadId < 0 && Vec2.Distance(u.Position, gradRally) > 64f)
                    {
                        if (u.IsCombatUnit) { u.AttackMoveTarget = gradRally; u.ManualGuardPos = gradRally; }
                        else u.ManualMoveTarget = gradRally;
                        u.State = UnitState.Moving;
                        AssignPath(u, gradRally);
                    }
                    else { u.ManualGuardPos = null; u.State = UnitState.Idle; }
                    string evoMsg = isMount
                        ? $"Mounted -> {spec.Name}!"
                        : (evolved == UnitType.Champion
                            ? "Tri-Master: Grand Archon!"
                            : (u.IsLieutenant ? $"{GameCatalog.GetLieutenantArchetypeName(u.LtArchetype)} Ready!" : $"Evolved: {spec.Name}"));
                    Events.Add(new SimEvent(SimEventKind.UnitEvolved, u.Position, u.Faction, 0f, evoMsg));
                    int evoIdx = (int)evolved;
                    if (u.Faction == FactionId.Player)
                    {
                        UnitsTrainedCount++;
                        if (evoIdx >= 0 && evoIdx < PlayerUnitsTrainedByType.Length) PlayerUnitsTrainedByType[evoIdx]++;
                    }
                    else if (u.Faction == FactionId.Enemy)
                    {
                        EnemyUnitsTrainedCount++;
                        if (evoIdx >= 0 && evoIdx < EnemyUnitsTrainedByType.Length) EnemyUnitsTrainedByType[evoIdx]++;
                    }
                    if (u.Faction == FactionId.Enemy && u.IsCombatUnit) EnemyArmyProducedCount++;
                    if ((u.Faction == FactionId.Player || (u.Faction == FactionId.Enemy && DisableEnemyAi)) && u.SquadId < 0 && b.RallyTargetUnitId < 0) TryAutoJoinSquad(u);
                }
                return true;
            }
            return false;
        }

        private void UpdateCombatUnit(UnitEntity u, float dt)
        {
            if (HandleTrainingLifecycle(u, dt)) return;

            if (u.ManualMoveTarget.HasValue)
            {
                float moveArriveDist = u.StuckTimer > 0.55f ? 52f : 28f;
                if (Vec2.Distance(u.Position, u.ManualMoveTarget.Value) <= moveArriveDist)
                {
                    u.ManualMoveTarget = null;
                    if (!AdvanceWaypointOrPatrol(u)) { u.Velocity = Vec2.Zero; u.State = UnitState.Idle; }
                }
                else { if (u.State != UnitState.Retreating) u.State = UnitState.Moving; MoveAlongPath(u, u.ManualMoveTarget.Value, dt); return; }
            }

            // Player-focused hostile target override (Unit or Building) takes priority over Attack-Move fallback!
            if (u.TargetUnitId >= 0)
            {
                var focusU = GetUnit(u.TargetUnitId);
                bool burrowedOutOfReach = focusU != null && u.IsBurrowed && Vec2.Distance(u.Position, focusU.Position) > GetEffectiveUnitRange(u) + focusU.Spec.Radius;
                if (focusU != null && !burrowedOutOfReach && focusU.IsAlive && !focusU.IsHiddenInside && AreHostile(u.Faction, focusU.Faction) && CanAttackUnit(u, focusU) && IsUnitDetected(focusU, u.Faction))
                {
                    u.ManualGuardPos = focusU.Position;
                    // Smart melee assist: if blocked behind allied frontliners or stuck trying to reach a backline target, engage any nearby blocker immediately!
                    if (!u.Spec.IsRanged)
                    {
                        float effRange = GetEffectiveUnitRange(u);
                        float distToFocus = Vec2.Distance(u.Position, focusU.Position);
                        if (distToFocus > effRange + focusU.Spec.Radius + 8f
                            && (u.StuckTimer >= 0.20f || (distToFocus <= 165f && (u.StuckTimer >= 0.14f || distToFocus <= 84f))))
                        {
                            float assistSearch = u.StuckTimer >= 0.18f ? 105f : (effRange + 28f);
                            var altHostile = FindNearestHostileUnit(u.Faction, u.Position, assistSearch, u);
                            if (altHostile != null && altHostile.Id != focusU.Id && CanAttackUnit(u, altHostile))
                            {
                                ExecuteCombatAgainstUnit(u, altHostile, dt);
                                return;
                            }
                        }
                    }
                    if (TryCombatAutoSupportAndSkills(u, focusU)) return;
                    ExecuteCombatAgainstUnit(u, focusU, dt);
                    return;
                }
                u.TargetUnitId = -1;
                if (!u.IsBurrowed && !AdvanceWaypointOrPatrol(u) && u.ManualGuardPos.HasValue && !u.AttackMoveTarget.HasValue)
                    u.AttackMoveTarget = u.ManualGuardPos.Value;
            }
            if (u.TargetBuildingId >= 0 && u.State != UnitState.EnteringTraining && u.State != UnitState.Building)
            {
                var focusB = GetBuilding(u.TargetBuildingId);
                bool burrowedBldOutOfReach = focusB != null && u.IsBurrowed && DistanceToBuildingFootprint(u.Position, focusB) > GetEffectiveUnitRange(u) + u.Spec.Radius + 12f;
                if (focusB != null && !burrowedBldOutOfReach && focusB.IsAlive && AreHostile(u.Faction, focusB.Faction))
                {
                    ExecuteCombatAgainstBuilding(u, focusB, dt);
                    return;
                }
                u.TargetBuildingId = -1;
                if (!u.IsBurrowed && !AdvanceWaypointOrPatrol(u) && u.ManualGuardPos.HasValue && !u.AttackMoveTarget.HasValue)
                    u.AttackMoveTarget = u.ManualGuardPos.Value;
            }

            if (u.AttackMoveTarget.HasValue)
            {
                if (u.Spec.IsSiege)
                {
                    float threatR = !u.Spec.IsRanged ? 135f : 95f;
                    var closeThreat = FindNearestHostileUnit(u.Faction, u.Position, threatR, u);
                    if (closeThreat == null)
                    {
                        float effSiegeR = GetEffectiveUnitRange(u);
                        var amSiegeB = FindNearestHostileBuilding(u.Faction, u.Position, effSiegeR + 70f);
                        if (amSiegeB != null && (DistanceToBuildingFootprint(u.Position, amSiegeB) <= effSiegeR + u.Spec.Radius + (u.Spec.IsRanged ? 48f : 18f)
                            || amSiegeB.Spec.AttackDamage > 0f || amSiegeB.Type is BuildingType.Keep or BuildingType.Overhive
                            || (u.Faction == FactionId.Player && ActiveMissionGoalKind == MissionGoalKind.DestroyStructures && amSiegeB.Type == MissionGoalTargetBuilding)))
                        { ExecuteCombatAgainstBuilding(u, amSiegeB, dt); return; }
                    }
                }
                var amHostile = FindNearestHostileUnit(u.Faction, u.Position, MathF.Max(240f, GetEffectiveUnitRange(u) + 24f), u);
                if (amHostile != null)
                {
                    if (TryCombatAutoSupportAndSkills(u, amHostile)) return;
                    ExecuteCombatAgainstUnit(u, amHostile, dt);
                    return;
                }
                if (u.CanHeal && TryHealAlly(u)) return;
                var amBldg = FindNearestHostileBuilding(u.Faction, u.Position, 220f);
                if (amBldg != null) { ExecuteCombatAgainstBuilding(u, amBldg, dt); return; }
                var amNode = FindNearestHostileCreepNode(u.Faction, u.Position, 160f);
                if (amNode != null)
                {
                    EngageHostileCreepNode(u, amNode, dt, allowChase: true);
                    return;
                }
                float amArriveDist = u.StuckTimer > 0.55f ? 56f : 32f;
                if (Vec2.Distance(u.Position, u.AttackMoveTarget.Value) <= amArriveDist)
                {
                    u.AttackMoveTarget = null;
                    if (!AdvanceWaypointOrPatrol(u)) { u.Velocity = Vec2.Zero; u.State = UnitState.Idle; }
                }
                else { u.State = UnitState.Moving; MoveAlongPath(u, u.AttackMoveTarget.Value, dt); return; }
            }

            // Splash Siege Ground Bombardment (hits burrowed units & fogged chokepoints!)
            if (u.AttackGroundTarget.HasValue && u.CanAttackGround)
            {
                Vec2 gt = u.AttackGroundTarget.Value;
                var atkFs = GetFaction(u.Faction);
                float dist = Vec2.Distance(u.Position, gt);
                float groundRange = u.Type == UnitType.BileBomber ? MathF.Max(GetEffectiveUnitRange(u), 36f) : GetEffectiveUnitRange(u);
                u.FacingAngle = MathF.Atan2(gt.Y - u.Position.Y, gt.X - u.Position.X);
                if (dist <= groundRange)
                {
                    u.Velocity = Vec2.Zero;
                    u.State = UnitState.Combat;
                    if (u.AttackCooldownTimer <= 0f)
                    {
                        u.AttackCooldownTimer = ComputeEffectiveAttackCooldown(u);
                        u.AttackAnimTimer = 0.30f;
                        u.AttackSwingParity ^= 1;
                        float dmg = u.AttackDamage * (u.IsBurrowed ? 1.35f : 1f) * (u.BuffTimer > 0f ? 1.35f : 1f) * (u.WarcallerAuraTimer > 0f ? 1.14f : 1f);
                        float skySiegeDoc = (atkFs.Doctrine == CommanderDoctrine.SkyAndSiege && (u.Spec.IsSiege || u.Spec.IsFlying)) ? 1.20f : 1f;
                        if (u.Type == UnitType.Catapult)
                        {
                            float bldgMult = u.Spec.BuildingDamageMult * (1f + atkFs.SiegeEngineeringLevel * 0.30f) * skySiegeDoc;
                            Events.Add(new SimEvent(SimEventKind.AttackRanged, u.Position, u.Faction, 1.4f, "TREBUCHET"));
                            SpawnProjectile(ProjectileKind.Boulder, u.Faction, u.Position + new Vec2(0, -14f), -1, -1, gt, 275f, dmg, false, u.Id, Math.Max(48f, u.Spec.SplashRadius), bldgMult);
                        }
                        else if (u.Type == UnitType.Ballista)
                        {
                            float bldgMult = u.Spec.BuildingDamageMult * (1f + atkFs.SiegeEngineeringLevel * 0.30f) * skySiegeDoc;
                            Events.Add(new SimEvent(SimEventKind.AttackRanged, u.Position, u.Faction, 1.2f, "SIEGE"));
                            SpawnProjectile(ProjectileKind.SiegeBolt, u.Faction, u.Position, -1, -1, gt, 420f, dmg, false, u.Id, Math.Max(36f, u.Spec.SplashRadius), bldgMult);
                        }
                        else if (u.Type == UnitType.Sapper)
                        {
                            float bldgMult = u.Spec.BuildingDamageMult * (1f + atkFs.SiegeEngineeringLevel * 0.30f) * skySiegeDoc;
                            Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.2f, "SUNFIRE"));
                            SpawnProjectile(ProjectileKind.SunfireOrb, u.Faction, u.Position + new Vec2(0, -10f), -1, -1, gt, 310f, dmg, false, u.Id, Math.Max(52f, u.Spec.SplashRadius), bldgMult);
                        }
                        else if (u.Type == UnitType.SporeLurker)
                        {
                            float bldgMult = u.Spec.BuildingDamageMult * (1f + atkFs.SiegeEngineeringLevel * 0.30f) * skySiegeDoc;
                            Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.0f, "ACID_HIT"));
                            SpawnProjectile(ProjectileKind.AcidGlob, u.Faction, u.Position + new Vec2(0, -10f), -1, -1, gt, 385f, dmg, true, u.Id, Math.Max(44f, u.Spec.SplashRadius), bldgMult);
                        }
                        else if (u.Type == UnitType.Broodlord)
                        {
                            u.CastAnimTimer = 0.36f;
                            float bldgMult = u.Spec.BuildingDamageMult * (1f + atkFs.SiegeEngineeringLevel * 0.30f) * skySiegeDoc;
                            Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.35f, "ACID"));
                            SpawnProjectile(ProjectileKind.AcidGlob, u.Faction, u.Position + new Vec2(0, -18f), -1, -1, gt, 330f, dmg, true, u.Id, Math.Max(52f, u.Spec.SplashRadius), bldgMult);
                        }
                        else if (u.Type == UnitType.Dragon)
                        {
                            u.CastAnimTimer = 0.50f;
                            float drSplash = Math.Max(52f, u.Spec.SplashRadius * (1f + atkFs.DragonScaleLevel * 0.25f));
                            string fireMeta = string.Format(CultureInfo.InvariantCulture, "FIRE|{0:F0}|{1:F0}", gt.X, gt.Y);
                            Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 0.8f, fireMeta));
                            SpawnProjectile(ProjectileKind.DragonFire, u.Faction, u.Position + new Vec2(0, -18f), -1, -1, gt, 320f, dmg, false, u.Id, drSplash, u.Spec.BuildingDamageMult * skySiegeDoc);
                        }
                        else if (u.Type == UnitType.HiveLeviathan)
                        {
                            // Ground-only melee siege slam (never spawns anti-air BioPlasma!)
                            float bldgMult = u.Spec.BuildingDamageMult * (1f + atkFs.SiegeEngineeringLevel * 0.30f) * skySiegeDoc;
                            float slamR = Math.Max(56f, u.Spec.SplashRadius);
                            Events.Add(new SimEvent(SimEventKind.AttackMelee, gt, u.Faction, u.AttackSwingParity, "XENO_MELEE"));
                            DamageEnemiesInRadius(u.Faction, gt, slamR, dmg * 0.72f, applySlow: false, hitsAir: false, excludeUnitId: -1, attackerUnitId: u.Id);
                            for (int bi = 0; bi < Buildings.Count; bi++)
                            {
                                var bd = Buildings[bi];
                                if (!bd.IsAlive || !AreHostile(u.Faction, bd.Faction)) continue;
                                if (DistanceToBuildingFootprint(gt, bd) <= slamR + 12f)
                                    ApplyDamageToBuilding(bd, dmg * 0.65f * Math.Max(1f, bldgMult), u.Faction);
                            }
                        }
                        else if (u.Type == UnitType.BileBomber)
                        {
                            DetonateBileBomber(u, gt, dmg, Math.Max(54f, u.Spec.SplashRadius));
                        }
                    }
                }
                else
                {
                    u.State = UnitState.Moving;
                    MoveAlongPath(u, gt, dt);
                }
                return;
            }

            SquadEntity? squad = u.SquadId >= 0 ? GetSquad(u.SquadId) : null;

            // Neutral camp defenders leash tightly and sleep at Night until approached closely or hit
            if (u.Faction == FactionId.Neutral)
            {
                if (IsNeutralBoss(u.Type))
                {
                    if (u.BossSpecialCooldown > 0f) u.BossSpecialCooldown -= dt;
                    if (u.BossTelegraphTimer > 0f)
                    {
                        u.BossTelegraphTimer -= dt;
                        u.CastAnimTimer = Math.Max(u.CastAnimTimer, 0.25f);
                        u.Velocity = Vec2.Zero;
                        if (u.BossTelegraphTimer <= 0f)
                        {
                            u.BossTelegraphTimer = 0f;
                            ExecuteBossTelegraphedAbility(u);
                        }
                        return;
                    }
                }
                if (u.SleepProvokeTimer > 0f) u.SleepProvokeTimer = Math.Max(0f, u.SleepProvokeTimer - dt);
                Vec2 homePos = u.ManualGuardPos ?? u.Position;
                if (!u.ManualGuardPos.HasValue) u.ManualGuardPos = homePos;
                float distHomeSq = Vec2.DistanceSquared(u.Position, homePos);
                if (u.State == UnitState.Retreating)
                {
                    if (distHomeSq <= 64f * 64f)
                    {
                        u.State = UnitState.Idle;
                        u.Velocity = Vec2.Zero;
                    }
                    else
                    {
                        u.TargetUnitId = -1;
                        u.IsSleeping = false;
                        MoveAlongPath(u, homePos, dt);
                    }
                    return;
                }
                if (distHomeSq > 280f * 280f)
                {
                    u.TargetUnitId = -1;
                    u.SleepProvokeTimer = 0f;
                    u.IsSleeping = false;
                    u.State = UnitState.Retreating;
                    MoveAlongPath(u, homePos, dt);
                    return;
                }
                bool provoked = u.SleepProvokeTimer > 0f || u.TargetUnitId >= 0;
                float nAggro = provoked ? 380f : (IsNight ? 88f : 210f);
                var enemy = FindNearestHostileUnit(u.Faction, u.Position, nAggro, u);
                if (enemy != null)
                {
                    u.IsSleeping = false;
                    u.SleepProvokeTimer = 7.0f;
                    if (IsNeutralBoss(u.Type) && u.BossSpecialCooldown <= 0f && Vec2.Distance(u.Position, enemy.Position) <= u.Spec.AttackRange + 75f)
                    {
                        u.BossTelegraphPos = enemy.Position;
                        u.BossTelegraphRadius = u.Type == UnitType.VoidStalker ? 85f : 122f;
                        u.BossTelegraphTimer = 1.15f;
                        u.BossSpecialCooldown = 9.0f;
                        u.CastAnimTimer = 0.35f;
                        u.Velocity = Vec2.Zero;
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, u.BossTelegraphPos, u.Faction, u.BossTelegraphRadius, "BOSS_TELEGRAPH_WARN"));
                        return;
                    }
                    ExecuteCombatAgainstUnit(u, enemy, dt);
                }
                else if (Vec2.DistanceSquared(u.Position, homePos) > 52f * 52f)
                {
                    u.IsSleeping = false;
                    u.State = UnitState.Moving;
                    MoveAlongPath(u, homePos, dt);
                }
                else
                {
                    u.IsSleeping = IsNight && !provoked;
                    u.State = UnitState.Idle;
                    u.Velocity = Vec2.Zero;
                }
                return;
            }

            // Autonomous dodge of active Neutral Boss telegraphed AoE slams (skips Enemy AI on Squire & manual-held units)
            if (_activeBossTelegraphs.Count > 0 && u.Faction != FactionId.Neutral && !u.IsBurrowed && !u.HoldManualPosition && !u.ManualMoveTarget.HasValue
                && !(u.Faction == FactionId.Enemy && !DisableEnemyAi && Difficulty == SkirmishDifficulty.Squire))
            {
                for (int bi = 0; bi < _activeBossTelegraphs.Count; bi++)
                {
                    var (tPos, tRad, hitsAir) = _activeBossTelegraphs[bi];
                    if (u.Spec.IsFlying && !hitsAir) continue;
                    float dangerR = tRad + u.Spec.Radius + 10f;
                    Vec2 delta = u.Position - tPos;
                    if (delta.LengthSquared() < dangerR * dangerR)
                    {
                        Vec2 away = delta.LengthSquared() > 1f ? delta.Normalized() : new Vec2(1f, 0f);
                        Vec2 desired = tPos + away * (tRad + u.Spec.Radius + 26f);
                        Vec2 safeDest = u.Spec.IsFlying
                            ? new Vec2(Math.Clamp(desired.X, 24f, Map.WorldWidth - 24f), Math.Clamp(desired.Y, 24f, Map.WorldHeight - 24f))
                            : ClampWalkable(u.Position, desired);
                        u.State = UnitState.Moving;
                        MoveDirect(u, safeDest, dt);
                        return;
                    }
                }
            }

            if (u.Faction == FactionId.Enemy && !DisableEnemyAi)
            {
                if (u.CanHeal && TryHealAlly(u)) return;
                if (u.HoldManualPosition && u.ManualGuardPos.HasValue)
                {
                    Vec2 gp = u.ManualGuardPos.Value;
                    float guardR = u.IsBurrowed ? (GetEffectiveUnitRange(u) + 18f) : MathF.Max(220f, GetEffectiveUnitRange(u) + 24f);
                    if (!u.IsBurrowed && Vec2.Distance(u.Position, gp) > 220f)
                    { u.State = UnitState.Moving; MoveAlongPath(u, gp, dt); return; }
                    var gFoe = FindNearestHostileUnit(u.Faction, u.IsBurrowed ? u.Position : gp, guardR, u);
                    if (gFoe != null && (!u.IsBurrowed || Vec2.Distance(u.Position, gFoe.Position) <= GetEffectiveUnitRange(u) + gFoe.Spec.Radius + 12f))
                    {
                        if (Difficulty != SkirmishDifficulty.Squire && TryCombatAutoSupportAndSkills(u, gFoe)) return;
                        ExecuteCombatAgainstUnit(u, gFoe, dt);
                        return;
                    }
                    if (!u.IsBurrowed && Vec2.Distance(u.Position, gp) > 36f)
                    { u.State = UnitState.Moving; MoveAlongPath(u, gp, dt); }
                    else { u.State = UnitState.Idle; u.Velocity = Vec2.Zero; }
                    return;
                }
                if (u.Spec.IsSiege)
                {
                    float threatR = !u.Spec.IsRanged ? 135f : 95f;
                    var closeThreat = FindNearestHostileUnit(u.Faction, u.Position, threatR, u);
                    if (closeThreat != null) { ExecuteCombatAgainstUnit(u, closeThreat, dt); return; }
                    float effSiegeR = GetEffectiveUnitRange(u);
                    float maxSiegeSearch = u.IsBurrowed ? (effSiegeR + u.Spec.Radius + 12f) : (effSiegeR + 160f);
                    var siegeB = FindNearestHostileBuilding(u.Faction, u.Position, maxSiegeSearch);
                    if (siegeB != null && (!u.IsBurrowed || DistanceToBuildingFootprint(u.Position, siegeB) <= effSiegeR + u.Spec.Radius + 12f)
                        && (DistanceToBuildingFootprint(u.Position, siegeB) <= effSiegeR + u.Spec.Radius + (u.Spec.IsRanged ? 48f : 18f)
                            || siegeB.Spec.AttackDamage > 0f || siegeB.Type is BuildingType.Keep or BuildingType.Overhive))
                    { ExecuteCombatAgainstBuilding(u, siegeB, dt); return; }
                }
                var tu = FindNearestHostileUnit(u.Faction, u.Position, MathF.Max(280f, GetEffectiveUnitRange(u) + 24f), u);
                if (tu != null)
                {
                    if (Difficulty != SkirmishDifficulty.Squire)
                    {
                        float eDist = Vec2.Distance(u.Position, tu.Position);
                        if (u.IsHero)
                        {
                            if (u.HeroLevel >= 6 && u.HeroUltCooldown <= 0f && IsHeroUltInRange(u, tu, eDist) && ShouldAutoCastHeroUltimate(u, tu))
                                CastHeroUltimate(u.Id);
                            else if (u.HeroSkillCooldown <= 0f && IsHeroSkillInRange(u, tu, eDist))
                                CastHeroSkill(u.Id);
                            if (u.IsCommander) TryAutoCastSpecialistSkill(u, tu, eDist);
                        }
                        else if (TryCombatAutoSupportAndSkills(u, tu)) return;
                    }
                    ExecuteCombatAgainstUnit(u, tu, dt);
                    return;
                }
                float aiTbRange = u.IsBurrowed ? (GetEffectiveUnitRange(u) + u.Spec.Radius + 12f) : 340f;
                var tb = FindNearestHostileBuilding(u.Faction, u.Position, aiTbRange);
                if (tb != null && (!u.IsBurrowed || DistanceToBuildingFootprint(u.Position, tb) <= aiTbRange)) { ExecuteCombatAgainstBuilding(u, tb, dt); return; }
                if (u.IsBurrowed) { u.State = UnitState.Idle; u.Velocity = Vec2.Zero; return; }
                if (u.MoveGoal != Vec2.Zero && Vec2.Distance(u.Position, u.MoveGoal) > 65f)
                { u.State = UnitState.Moving; MoveAlongPath(u, u.MoveGoal, dt); }
                else { u.State = UnitState.Idle; u.Velocity = Vec2.Zero; }
                return;
            }

            if (squad != null && squad.IsRetreating && !u.IsBurrowed)
            {
                var keep = GetKeep(u.Faction);
                if (keep != null)
                {
                    u.State = UnitState.Retreating;
                    if (u.CanHeal && TryHealAlly(u)) return;
                    MoveAlongPath(u, NearestPointAroundBuilding(keep, u.Position), dt);
                    return;
                }
            }

            if (squad == null && u.HpRatio < 0.22f && !u.IsBurrowed && !u.ManualGuardPos.HasValue && !u.HoldManualPosition && u.Type != UnitType.BileBomber)
            {
                var keep = GetKeep(u.Faction);
                if (keep != null && Vec2.Distance(u.Position, keep.Center) > 150f)
                { u.State = UnitState.Retreating; MoveAlongPath(u, NearestPointAroundBuilding(keep, u.Position), dt); return; }
            }

            if (u.CanHeal && TryHealAlly(u)) return;

            // Sunpriest proactive Aegis Ward on wounded unshielded ally (respects AutoCastEnabled; skip Commanders whose Special2 is War Banner!)
            if (u.Type == UnitType.Acolyte && !u.IsHero && !u.IsCommander && u.AutoCastEnabled && u.SpecialSkill2Cooldown <= 0f)
            {
                for (int ai = 0; ai < Units.Count; ai++)
                {
                    var a = Units[ai];
                    if (a.IsAlive && !a.IsHiddenInside && a.Faction == u.Faction && a.HpRatio < 0.75f && !a.IsShielded && Vec2.DistanceSquared(u.Position, a.Position) <= 185f * 185f)
                    {
                        CastUnitSpecial2(u.Id);
                        break;
                    }
                }
            }

            // BroodQueen proactive base macro (Inject Larva at <=2 charges so +2 isn't wasted + Transfuse out of combat; skip Commanders whose Specials are Hive Pulse/Hive Call!)
            if (u.Type == UnitType.BroodQueen && !u.IsHero && !u.IsCommander && u.AutoCastEnabled)
            {
                if (u.SpecialSkill2Cooldown <= 0f)
                {
                    for (int bi = 0; bi < Buildings.Count; bi++)
                    {
                        var ov = Buildings[bi];
                        if (ov.IsAlive && ov.IsConstructed && ov.Faction == u.Faction && ov.Type == BuildingType.Overhive
                            && ov.LarvaCharges <= 2 && Vec2.DistanceSquared(u.Position, ov.Center) <= 680f * 680f)
                        {
                            CastUnitSpecial2(u.Id);
                            break;
                        }
                    }
                }
                if (u.SpecialSkill1Cooldown <= 0f)
                {
                    const float tr2 = 240f * 240f;
                    bool needTransfuse = false;
                    for (int ai = 0; ai < Units.Count; ai++)
                    {
                        var a = Units[ai];
                        if (a.IsAlive && !a.IsHiddenInside && a.Faction == u.Faction && a.HpRatio < 0.85f && Vec2.DistanceSquared(u.Position, a.Position) <= tr2)
                        { needTransfuse = true; break; }
                    }
                    if (!needTransfuse)
                    {
                        for (int bi = 0; bi < Buildings.Count; bi++)
                        {
                            var hb = Buildings[bi];
                            if (hb.IsAlive && hb.IsConstructed && hb.Faction == u.Faction && hb.Spec.IsOrganic && hb.HpRatio < 0.85f && Vec2.DistanceSquared(u.Position, hb.Center) <= tr2)
                            { needTransfuse = true; break; }
                        }
                    }
                    if (needTransfuse) CastUnitSpecial1(u.Id);
                }
            }

            Vec2 anchor = squad?.ZoneCenter ?? (u.ManualGuardPos ?? u.Position);
            float leashRadius = squad != null ? squad.ZoneRadius + 100f : 280f;
            float aggroRadius = squad?.Order switch
            {
                SquadOrderType.GuardCamp => 300f,
                SquadOrderType.HoldZone => squad.ZoneRadius + 75f,
                SquadOrderType.HuntArea => squad.ZoneRadius + 115f,
                SquadOrderType.AttackTarget => 420f,
                _ => MathF.Max(240f, GetEffectiveUnitRange(u) + 24f)
            };
            if (squad != null && squad.Order == SquadOrderType.HuntArea)
            {
                float pr = Math.Max(70f, squad.ZoneRadius * 0.58f);
                anchor = squad.ZoneCenter + new Vec2(MathF.Cos(squad.PatrolAngle) * pr, MathF.Sin(squad.PatrolAngle) * pr);
            }

            // True Hold-Position for combat & siege units (strictly filtered to exact weapon reach — never walks forward or skips in-range foes!):
            if (u.HoldManualPosition && !u.ManualMoveTarget.HasValue && !u.AttackMoveTarget.HasValue)
            {
                float effR = GetEffectiveUnitRange(u);
                float meleeBonus = !u.Spec.IsRanged ? MathF.Min(4f, u.Spec.Radius * 0.25f) : 0f;
                UnitEntity? inRange = null;
                float bestScore = float.MaxValue;
                for (int hi = 0; hi < Units.Count; hi++)
                {
                    var cand = Units[hi];
                    if (!cand.IsAlive || cand.IsHiddenInside || !AreHostile(u.Faction, cand.Faction) || !CanAttackUnit(u, cand) || !IsUnitDetected(cand, u.Faction)) continue;
                    float d = Vec2.Distance(u.Position, cand.Position);
                    if (d > effR + cand.Spec.Radius + meleeBonus) continue;
                    float sc = d;
                    if (cand.IsWorker) sc += 120f;
                    else
                    {
                        float estInc = cand.PendingIncomingDamage > 0f ? Math.Max(2f, cand.PendingIncomingDamage - cand.Armor * 0.55f) : 0f;
                        if (effR > 52f && cand.PendingIncomingDamage > 0f && (cand.Hp + cand.ShieldHp) - estInc <= 0f)
                            sc += 220f;
                        else if (cand.HpRatio < 0.4f) sc -= 20f;
                        if (cand.CanHeal || cand.Type is UnitType.Warlock or UnitType.Cerebrate or UnitType.Spellbow) sc -= 35f;
                        else if (cand.Spec.IsSiege) sc -= 30f;
                    }
                    if (sc < bestScore) { bestScore = sc; inRange = cand; }
                }
                if (inRange != null)
                {
                    u.Velocity = Vec2.Zero;
                    if (TryCombatAutoSupportAndSkills(u, inRange)) return;
                    ExecuteCombatAgainstUnit(u, inRange, dt);
                    return;
                }
                float bldReach = effR + u.Spec.Radius + 12f;
                BuildingEntity? bInRange = FindNearestHostileBuilding(u.Faction, u.Position, bldReach + 0.01f);
                if (bInRange != null && DistanceToBuildingFootprint(u.Position, bInRange) <= bldReach)
                {
                    u.Velocity = Vec2.Zero;
                    ExecuteCombatAgainstBuilding(u, bInRange, dt);
                    return;
                }
                var holdNode = FindNearestHostileCreepNode(u.Faction, u.Position, MathF.Max(effR + 14f, 44f));
                if (holdNode != null)
                {
                    EngageHostileCreepNode(u, holdNode, dt, allowChase: false);
                    return;
                }
                u.State = UnitState.Idle;
                u.Velocity = Vec2.Zero;
                return;
            }

            // Siege Ballistas & Catapults prioritize enemy structures unless threatened up close
            if (u.Spec.IsSiege)
            {
                float threatR = !u.Spec.IsRanged ? 135f : 95f;
                var closeThreat = FindNearestHostileUnit(u.Faction, u.Position, threatR, u);
                if (closeThreat == null)
                {
                    float effSiegeR = GetEffectiveUnitRange(u);
                    float maxSiegeSearch = u.IsBurrowed ? (effSiegeR + u.Spec.Radius + 12f) : (effSiegeR + 160f);
                    var siegeTarget = FindNearestHostileBuilding(u.Faction, u.Position, maxSiegeSearch);
                    if (siegeTarget != null && (!u.IsBurrowed || DistanceToBuildingFootprint(u.Position, siegeTarget) <= effSiegeR + u.Spec.Radius + 12f)
                        && (DistanceToBuildingFootprint(u.Position, siegeTarget) <= effSiegeR + u.Spec.Radius + (u.Spec.IsRanged ? 48f : 18f)
                            || siegeTarget.Spec.AttackDamage > 0f || siegeTarget.Type is BuildingType.Keep or BuildingType.Overhive
                            || (u.Faction == FactionId.Player && ActiveMissionGoalKind == MissionGoalKind.DestroyStructures && siegeTarget.Type == MissionGoalTargetBuilding)))
                    { ExecuteCombatAgainstBuilding(u, siegeTarget, dt); return; }
                }
            }

            // Search from unit's own position when near the squad's battle area so every warrior participates,
            // while far-away reinforcements march intact in formation to rejoin the squad instead of trickling 1-by-1!
            if (u.IsBurrowed)
                aggroRadius = GetEffectiveUnitRange(u) + 18f;
            float distToSquad = squad != null ? Vec2.Distance(u.Position, squad.ZoneCenter) : 0f;
            UnitEntity? hostile = (u.IsBurrowed || squad == null || distToSquad <= leashRadius + 140f)
                ? FindNearestHostileUnit(u.Faction, u.Position, aggroRadius, u)
                : null;
            if (!u.IsBurrowed && hostile == null && squad != null && distToSquad <= leashRadius + 180f)
                hostile = FindNearestHostileUnit(u.Faction, squad.ZoneCenter, aggroRadius, u);
            if (!u.IsBurrowed && hostile == null && squad != null && squad.Order != SquadOrderType.HoldZone)
            {
                var closeAmbush = FindNearestHostileUnit(u.Faction, u.Position, 220f, u);
                if (closeAmbush != null && closeAmbush.Faction != FactionId.Neutral)
                    hostile = closeAmbush;
            }

            bool canEngageHostile = false;
            if (hostile != null)
            {
                if (u.IsBurrowed)
                    canEngageHostile = Vec2.Distance(hostile.Position, u.Position) <= GetEffectiveUnitRange(u) + hostile.Spec.Radius + 12f;
                else if (squad == null)
                    canEngageHostile = Vec2.Distance(hostile.Position, u.Position) <= leashRadius + 140f;
                else if (Vec2.Distance(hostile.Position, squad.ZoneCenter) <= leashRadius + 140f)
                    canEngageHostile = true;
                else if (hostile.Faction != FactionId.Neutral && Vec2.Distance(hostile.Position, u.Position) <= 220f)
                    canEngageHostile = true;
            }
            if (hostile != null && canEngageHostile)
            {
                if (TryCombatAutoSupportAndSkills(u, hostile)) return;
                ExecuteCombatAgainstUnit(u, hostile, dt);
                return;
            }

            if (u.IsBurrowed)
            {
                u.State = UnitState.Idle;
                u.Velocity = Vec2.Zero;
                return;
            }

            float bldScanR = (squad != null && (squad.Order == SquadOrderType.AttackTarget || squad.Order == SquadOrderType.HuntArea))
                ? 340f
                : MathF.Max(260f, GetEffectiveUnitRange(u) + 32f);
            var nearBld = FindNearestHostileBuilding(u.Faction, u.Position, bldScanR);
            if (nearBld != null && (squad != null && (squad.Order == SquadOrderType.AttackTarget || squad.Order == SquadOrderType.HuntArea)
                || nearBld.Spec.AttackDamage > 0f
                || DistanceToBuildingFootprint(u.Position, nearBld) <= MathF.Max(195f, GetEffectiveUnitRange(u) + 32f)))
            { ExecuteCombatAgainstBuilding(u, nearBld, dt); return; }
            var nearCreep = FindNearestHostileCreepNode(u.Faction, u.Position, 190f);
            if (nearCreep != null)
            {
                EngageHostileCreepNode(u, nearCreep, dt, allowChase: true);
                return;
            }

            Vec2 slot = squad != null ? ComputeFormationSlot(u, squad, anchor) : anchor;
            float settleTol = squad != null ? ((u.StuckTimer > 0.55f || u.StuckRetries > 0) ? 54f : 26f) : 140f;
            if (Vec2.Distance(u.Position, slot) > settleTol) { u.State = UnitState.Moving; MoveAlongPath(u, slot, dt); }
            else { u.State = UnitState.Idle; u.Velocity = Vec2.Zero; }
        }

        private void EngageHostileCreepNode(UnitEntity u, CreepNodeEntity cn, float dt, bool allowChase)
        {
            float reach = MathF.Max(GetEffectiveUnitRange(u) + 14f, 44f);
            if (Vec2.Distance(u.Position, cn.Position) <= reach)
            {
                u.Velocity = Vec2.Zero;
                u.FacingAngle = MathF.Atan2(cn.Position.Y - u.Position.Y, cn.Position.X - u.Position.X);
                if (u.AttackCooldownTimer <= 0f)
                {
                    if (u.Type == UnitType.BileBomber)
                    {
                        DetonateBileBomber(u, cn.Position, u.AttackDamage, u.Spec.SplashRadius);
                        cn.Hp = 0f;
                        Events.Add(new SimEvent(SimEventKind.BuildingDestroyed, cn.Position, cn.Faction, 0f, "Bio-Creep Node"));
                        UpdateFogOfWar();
                        return;
                    }
                    u.AttackCooldownTimer = ComputeEffectiveAttackCooldown(u);
                    u.AttackAnimTimer = 0.24f;
                    float dmg = MathF.Max(4f, u.AttackDamage);
                    cn.Hp -= dmg;
                    if (u.Faction == FactionId.Player) TotalDamageDealt += dmg;
                    else if (u.Faction == FactionId.Enemy) EnemyTotalDamageDealt += dmg;
                    Events.Add(new SimEvent(u.Spec.IsRanged ? SimEventKind.AttackRanged : SimEventKind.AttackMelee, cn.Position, u.Faction, u.AttackSwingParity, u.Spec.IsXeno ? "XENO_MELEE" : ""));
                    Events.Add(new SimEvent(SimEventKind.Damage, cn.Position, u.Faction, dmg, "CREEP_HIT"));
                    if (cn.Hp <= 0f)
                    {
                        Events.Add(new SimEvent(SimEventKind.BuildingDestroyed, cn.Position, cn.Faction, 0f, "Bio-Creep Node"));
                        UpdateFogOfWar();
                    }
                }
            }
            else if (allowChase)
            {
                u.State = UnitState.Moving;
                MoveAlongPath(u, cn.Position, dt);
            }
        }

        private Vec2 ComputeFormationSlot(UnitEntity u, SquadEntity squad, Vec2 anchor)
        {
            var enemyKeep = GetKeep(squad.Faction == FactionId.Player ? FactionId.Enemy : FactionId.Player);
            Vec2 towardEnemy = enemyKeep != null ? (enemyKeep.Center - anchor).Normalized() : new Vec2(0.707f, -0.707f);
            if (towardEnemy.LengthSquared() < 0.01f) towardEnemy = new Vec2(1f, 0f);
            Vec2 safeAnchor = anchor;
            if (squad.Order == SquadOrderType.GuardCamp)
            {
                var ownKeep = GetKeep(squad.Faction);
                if (ownKeep != null && DistanceToBuildingFootprint(safeAnchor, ownKeep) < 42f)
                    safeAnchor = ownKeep.Center + towardEnemy * (MathF.Max(ownKeep.WidthTiles, ownKeep.HeightTiles) * WorldMap.TileSize * 0.5f + 58f);
            }
            if (u.Id == squad.LieutenantUnitId)
                return ResolveGroupFormationGoal(u, safeAnchor, safeAnchor + towardEnemy * (squad.Formation == FormationKind.Wedge ? 44f : 12f));
            int myTier = GetUnitFormationRoleTier(u);
            int myRawIdx = squad.MemberIds.IndexOf(u.Id);
            if (myRawIdx < 0) myRawIdx = 0;
            // Rank members by role tier (Melee=0 front, Ranged=1 mid, Healer/Siege=2 rear) with MemberIds order as tie-breaker
            int sortedIdx = 0;
            int ringIdx = 0, ringCount = 0;
            bool myMelee = myTier == 0;
            for (int mi = 0; mi < squad.MemberIds.Count; mi++)
            {
                int mid = squad.MemberIds[mi];
                var m = GetUnit(mid);
                if (m == null || !m.IsAlive) continue;
                int mt = GetUnitFormationRoleTier(m);
                if ((mt == 0) == myMelee)
                {
                    ringCount++;
                    if (mid != u.Id && (mt < myTier || (mt == myTier && mi < myRawIdx))) ringIdx++;
                }
                if (mid == u.Id) continue;
                if (mt < myTier || (mt == myTier && mi < myRawIdx)) sortedIdx++;
            }
            // In Wedge, Lieutenant occupies apex slot 0 (+44 fwd), so squad members start at rank 1 behind the officer;
            // in Box, distribute Melee around a full 360° outer ring and Ranged/Healers around the inner ring!
            int effIdx = squad.Formation == FormationKind.Wedge ? (sortedIdx + 1) : (squad.Formation == FormationKind.Box ? ringIdx : sortedIdx);
            int effCount = squad.Formation == FormationKind.Box ? Math.Max(1, ringCount) : Math.Max(1, squad.MemberIds.Count);
            Vec2 rawSlot = safeAnchor + ComputeFormationOffset(squad.Formation, effIdx, effCount, towardEnemy, myTier);
            return ResolveGroupFormationGoal(u, safeAnchor, rawSlot);
        }

        public bool ToggleAutoCast(int unitId)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive) return false;
            u.AutoCastEnabled = !u.AutoCastEnabled;
            return u.AutoCastEnabled;
        }

        public List<UnitEntity> GetDamagedCombatUnits(FactionId faction, float hpThreshold = 0.40f)
        {
            var list = new List<UnitEntity>();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && !u.IsHiddenInside && u.Faction == faction && u.IsCombatUnit && u.HpRatio < hpThreshold)
                    list.Add(u);
            }
            return list;
        }

        private bool TryHealAlly(UnitEntity healer)
        {
            if (!healer.AutoCastEnabled || healer.HealCooldownTimer > 0f) return false;
            UnitEntity? mostWounded = null;
            float lowestRatio = 0.86f;
            float r2 = healer.Spec.HealRange * healer.Spec.HealRange;
            for (int i = 0; i < Units.Count; i++)
            {
                var ally = Units[i];
                if (!ally.IsAlive || ally.IsHiddenInside || ally.Faction != healer.Faction || ally.Id == healer.Id) continue;
                if (ally.HpRatio < lowestRatio && Vec2.DistanceSquared(healer.Position, ally.Position) <= r2)
                { lowestRatio = ally.HpRatio; mostWounded = ally; }
            }
            if (mostWounded == null) return false;
            healer.HealCooldownTimer = healer.Spec.HealCooldown;
            healer.FacingAngle = MathF.Atan2(mostWounded.Position.Y - healer.Position.Y, mostWounded.Position.X - healer.Position.X);
            healer.Velocity = Vec2.Zero;
            healer.CastAnimTimer = 0.42f;
            healer.LastHealTargetId = mostWounded.Id;
            float healAmt = healer.Spec.HealAmount * (1f + GetFaction(healer.Faction).ArcaneUpgradeLevel * 0.25f);
            SpawnProjectile(ProjectileKind.HealOrb, healer.Faction, healer.Position, mostWounded.Id, -1, mostWounded.Position, 310f, healAmt);
            Events.Add(new SimEvent(SimEventKind.AttackMagic, healer.Position, healer.Faction, 0f, "HEAL"));
            return true;
        }

        private static float ComputeEffectiveAttackCooldown(UnitEntity u)
        {
            float hasteMult = (u.ActiveSquadAura == LieutenantArchetype.VanguardCaptain || u.ActiveSquadAura == LieutenantArchetype.GrandChampionOfficer) ? 0.86f : 1f;
            float bloodlustMult = (u.Type == UnitType.Berserker && u.HpRatio < 0.55f) ? 0.72f : 1f;
            float buffMult = u.BuffTimer > 0f ? 0.80f : 1f;
            float bannerMult = u.HasRelic(RelicKind.BannerOfHaste) ? 0.78f : 1f;
            return u.Spec.AttackCooldown * hasteMult * bloodlustMult * buffMult * bannerMult;
        }

        private void ExecuteCombatAgainstUnit(UnitEntity u, UnitEntity target, float dt)
        {
            if (!CanAttackUnit(u, target)) { u.State = UnitState.Idle; u.Velocity = Vec2.Zero; return; }
            u.State = UnitState.Combat;
            float dist = Vec2.Distance(u.Position, target.Position);
            u.FacingAngle = MathF.Atan2(target.Position.Y - u.Position.Y, target.Position.X - u.Position.X);

            bool isVanguardHybrid = u.LtArchetype == LieutenantArchetype.VanguardCaptain;
            bool isWardenHybrid = u.Type == UnitType.Warden && !isVanguardHybrid;
            bool isTriMaster = u.Type == UnitType.Champion || u.LtArchetype == LieutenantArchetype.GrandChampionOfficer;
            bool isRuneblade = u.LtArchetype == LieutenantArchetype.RunebladeMarshal;
            bool isAstral = u.LtArchetype == LieutenantArchetype.AstralRanger;

            // Pure ranged non-siege units kite; hybrid Warden, Vanguard Captain, Tri-Master Champion, Siege, Burrowed & Hold-Position units hold ground!
            if (u.Spec.IsRanged && !u.HoldManualPosition && !u.IsBurrowed && !u.Spec.IsSiege && !isTriMaster && !isVanguardHybrid && !isWardenHybrid && dist < 65f && u.AttackCooldownTimer > 0.25f)
            {
                Vec2 away = u.Position - target.Position;
                if (away.LengthSquared() > 1f)
                {
                    Vec2 rawKite = u.Position + away.Normalized() * 55f;
                    Vec2 kitePt = u.Spec.IsFlying
                        ? new Vec2(Math.Clamp(rawKite.X, 24f, Map.WorldWidth - 24f), Math.Clamp(rawKite.Y, 24f, Map.WorldHeight - 24f))
                        : ClampWalkable(u.Position, rawKite);
                    if (Vec2.Distance(kitePt, u.Position) > 6f)
                    {
                        MoveDirect(u, kitePt, dt);
                        return;
                    }
                }
            }

            var atkFs = GetFaction(u.Faction);
            float effectiveRange = GetEffectiveUnitRange(u);
            float meleeReachBonus = !u.Spec.IsRanged ? MathF.Min(u.Spec.Radius * 0.25f, 4f) : 0f;
            if (dist <= effectiveRange + target.Spec.Radius + meleeReachBonus)
            {
                u.Velocity = Vec2.Zero;
                // Only reset stuck tracking when engaging our primary target (so smart-assist melee blockers don't bounce every 0.20s)
                if (u.TargetUnitId < 0 || target.Id == u.TargetUnitId)
                {
                    u.StuckTimer = 0f; u.StuckRetries = 0; u.LastProgressPos = u.Position;
                }
                if (u.AttackCooldownTimer <= 0f)
                {
                    u.AttackCooldownTimer = ComputeEffectiveAttackCooldown(u);
                    u.AttackAnimTimer = 0.28f;
                    u.AttackSwingParity ^= 1;
                    u.LastAttackWasMelee = false;
                    bool auraFrost = u.Spec.IsRanged && (u.ActiveSquadAura == LieutenantArchetype.AstralRanger || u.ActiveSquadAura == LieutenantArchetype.GrandChampionOfficer);
                    bool frost = u.Spec.AppliesSlow || u.HasFrostArrows || u.HasRelic(RelicKind.FrostbiteOrb) || auraFrost;
                    float chargeDmgMult = u.ActiveSquadAura == LieutenantArchetype.StormriderCaptain ? 1.15f : 1f;
                    float dmg = u.AttackDamage * chargeDmgMult * (u.IsBurrowed ? 1.35f : 1f) * (u.BuffTimer > 0f ? 1.35f : 1f) * (u.WarcallerAuraTimer > 0f ? 1.14f : 1f);

                    if (u.Type is UnitType.Dragon or UnitType.EmberDrake)
                    {
                        u.AttackAnimTimer = 0.38f;
                        u.CastAnimTimer = 0.50f;
                        float drSplash = u.Spec.SplashRadius * (1f + atkFs.DragonScaleLevel * 0.25f);
                        string fireMeta = string.Format(CultureInfo.InvariantCulture, "FIRE|{0:F0}|{1:F0}", target.Position.X, target.Position.Y);
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 0.8f, fireMeta));
                        SpawnProjectile(ProjectileKind.DragonFire, u.Faction, u.Position + new Vec2(0, -18f), target.Id, -1, target.Position, 320f, dmg, frost, u.Id, drSplash, u.Spec.BuildingDamageMult);
                    }
                    else if (u.Type == UnitType.Sapper)
                    {
                        float bldgMult = u.Spec.BuildingDamageMult * (1f + atkFs.SiegeEngineeringLevel * 0.30f);
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.2f, "SUNFIRE"));
                        SpawnProjectile(ProjectileKind.SunfireOrb, u.Faction, u.Position + new Vec2(0, -10f), target.Id, -1, target.Position, 310f, dmg, frost, u.Id, u.Spec.SplashRadius, bldgMult);
                    }
                    else if (u.Type == UnitType.Broodlord)
                    {
                        u.CastAnimTimer = 0.36f;
                        float siegeBldg = u.Spec.BuildingDamageMult * (1f + atkFs.SiegeEngineeringLevel * 0.30f);
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.35f, "ACID"));
                        SpawnProjectile(ProjectileKind.AcidGlob, u.Faction, u.Position + new Vec2(0, -18f), target.Id, -1, target.Position, 330f, dmg, true, u.Id, u.Spec.SplashRadius, siegeBldg);
                    }
                    else if (u.Type == UnitType.ArtilleryBeetle)
                    {
                        u.CastAnimTimer = 0.34f;
                        float siegeBldg = u.Spec.BuildingDamageMult * (1f + atkFs.SiegeEngineeringLevel * 0.30f);
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.45f, "ACID"));
                        SpawnProjectile(ProjectileKind.AcidGlob, u.Faction, u.Position + new Vec2(0, -16f), target.Id, -1, target.Position, 265f, dmg, true, u.Id, u.Spec.SplashRadius, siegeBldg);
                    }
                    else if (u.Type == UnitType.PlasmaMantis)
                    {
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 0.9f, "BIOPLASMA"));
                        SpawnProjectile(ProjectileKind.BioPlasma, u.Faction, u.Position + new Vec2(0, -12f), target.Id, -1, target.Position, 490f, dmg, frost, u.Id, 0f, 1.0f);
                    }
                    else if (u.Type == UnitType.WraithScreecher)
                    {
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.0f, "LIGHTNING"));
                        SpawnProjectile(ProjectileKind.ChainLightning, u.Faction, u.Position + new Vec2(0, -14f), target.Id, -1, target.Position, 540f, dmg, frost, u.Id, 118f, 1.0f);
                    }
                    else if (u.Type == UnitType.CrystalBasilisk)
                    {
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.0f, "FROSTBOLT"));
                        SpawnProjectile(ProjectileKind.FrostBolt, u.Faction, u.Position + new Vec2(0, -10f), target.Id, -1, target.Position, 360f, dmg, true, u.Id, u.Spec.SplashRadius, 1.0f);
                    }
                    else if (u.Type == UnitType.Catapult)
                    {
                        float bldgMult = u.Spec.BuildingDamageMult * (1f + atkFs.SiegeEngineeringLevel * 0.30f);
                        Events.Add(new SimEvent(SimEventKind.AttackRanged, u.Position, u.Faction, 1.4f, "TREBUCHET"));
                        SpawnProjectile(ProjectileKind.Boulder, u.Faction, u.Position + new Vec2(0, -14f), target.Id, -1, target.Position, 275f, dmg, frost, u.Id, u.Spec.SplashRadius, bldgMult);
                    }
                    else if (u.Type == UnitType.GryphonRider)
                    {
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.0f, "LIGHTNING"));
                        SpawnProjectile(ProjectileKind.ChainLightning, u.Faction, u.Position + new Vec2(0, -16f), target.Id, -1, target.Position, 520f, dmg, frost, u.Id, 115f, 1.0f);
                    }
                    else if (u.Type == UnitType.Warlock)
                    {
                        u.CastAnimTimer = 0.38f;
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.0f, "SUNFIRE"));
                        SpawnProjectile(ProjectileKind.SunfireOrb, u.Faction, u.Position + new Vec2(0, -8f), target.Id, -1, target.Position, 360f, dmg, frost, u.Id, u.Spec.SplashRadius, 1.25f);
                    }
                    else if (u.Type == UnitType.BileBomber)
                    {
                        DetonateBileBomber(u, target.Position, dmg, u.Spec.SplashRadius);
                        return;
                    }
                    else if (u.Type is UnitType.AcidSpitter or UnitType.Cerebrate or UnitType.SporeLurker or UnitType.BroodQueen)
                    {
                        u.CastAnimTimer = 0.34f;
                        float siegeBldg = u.Type == UnitType.SporeLurker ? u.Spec.BuildingDamageMult * (1f + atkFs.SiegeEngineeringLevel * 0.30f) : 1.0f;
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, u.Type == UnitType.SporeLurker ? 1.3f : 1.0f, u.Type == UnitType.Cerebrate ? "CEREBRATE" : "ACID"));
                        SpawnProjectile(ProjectileKind.AcidGlob, u.Faction, u.Position + new Vec2(0, -10f), target.Id, -1, target.Position, u.Type == UnitType.SporeLurker ? 385f : 340f, dmg, true, u.Id, u.Spec.SplashRadius, siegeBldg);
                    }
                    else if (u.Type == UnitType.Mutalisk)
                    {
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.0f, "ACID"));
                        SpawnProjectile(ProjectileKind.BioGlaive, u.Faction, u.Position + new Vec2(0, -14f), target.Id, -1, target.Position, 420f, dmg, frost, u.Id, 110f, 1.0f);
                    }
                    else if (!u.Spec.IsRanged && u.Spec.SplashRadius > 1f && (u.Faction != FactionId.Neutral || Difficulty != SkirmishDifficulty.Squire))
                    {
                        float splashMult = u.Faction == FactionId.Neutral ? 0.22f : 0.45f;
                        Events.Add(new SimEvent(SimEventKind.AttackMelee, target.Position, u.Faction, u.AttackSwingParity, u.Spec.IsXeno ? "XENO_MELEE" : ""));
                        ApplyDamageToUnit(target, dmg, u.Faction, frost, u.Id);
                        DamageEnemiesInRadius(u.Faction, target.Position, u.Spec.SplashRadius, dmg * splashMult, false, hitsAir: false, excludeUnitId: target.Id, attackerUnitId: u.Id);
                    }
                    else if (u.Type == UnitType.Ballista)
                    {
                        float bldgMult = u.Spec.BuildingDamageMult * (1f + atkFs.SiegeEngineeringLevel * 0.30f);
                        Events.Add(new SimEvent(SimEventKind.AttackRanged, u.Position, u.Faction, 1.0f, "SIEGE"));
                        SpawnProjectile(ProjectileKind.SiegeBolt, u.Faction, u.Position, target.Id, -1, target.Position, 420f, dmg, frost, u.Id, u.Spec.SplashRadius, bldgMult);
                    }
                    else if (isTriMaster && !target.Spec.IsFlying && dist <= 48f + target.Spec.Radius)
                    {
                        // Tri-Master Grand Champion close-range Runic Greatsword Cleave!
                        u.LastAttackWasMelee = true;
                        u.CastAnimTimer = 0.24f;
                        Events.Add(new SimEvent(SimEventKind.AttackMelee, target.Position, u.Faction, u.AttackSwingParity));
                        ApplyDamageToUnit(target, dmg * 1.15f, u.Faction, frost, u.Id);
                        DamageEnemiesInRadius(u.Faction, target.Position, 48f, dmg * 0.45f, false, hitsAir: false, excludeUnitId: target.Id, attackerUnitId: u.Id);
                    }
                    else if (isTriMaster)
                    {
                        // Tri-Master Grand Champion ranged Arcane-Frost Volley!
                        u.CastAnimTimer = 0.36f;
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1f));
                        SpawnProjectile(ProjectileKind.FrostBolt, u.Faction, u.Position, target.Id, -1, target.Position, 410f, dmg, true, u.Id);
                    }
                    else if (isVanguardHybrid && !target.Spec.IsFlying && dist <= 46f + target.Spec.Radius)
                    {
                        // Vanguard Captain close-range halberd strike
                        u.LastAttackWasMelee = true;
                        Events.Add(new SimEvent(SimEventKind.AttackMelee, target.Position, u.Faction, u.AttackSwingParity));
                        ApplyDamageToUnit(target, dmg * 1.10f, u.Faction, frost, u.Id);
                    }
                    else if (isVanguardHybrid)
                    {
                        // Vanguard Captain wrist-crossbow bolt
                        Events.Add(new SimEvent(SimEventKind.AttackRanged, u.Position, u.Faction));
                        SpawnProjectile(ProjectileKind.Arrow, u.Faction, u.Position, target.Id, -1, target.Position, 420f, dmg, frost, u.Id);
                    }
                    else if (isWardenHybrid && !target.Spec.IsFlying && dist <= 42f + target.Spec.Radius)
                    {
                        // Warden close-range blade slash
                        u.LastAttackWasMelee = true;
                        Events.Add(new SimEvent(SimEventKind.AttackMelee, target.Position, u.Faction, u.AttackSwingParity));
                        ApplyDamageToUnit(target, dmg * 1.08f, u.Faction, frost, u.Id);
                    }
                    else if (isWardenHybrid)
                    {
                        // Warden mid-range crossbow bolt
                        Events.Add(new SimEvent(SimEventKind.AttackRanged, u.Position, u.Faction));
                        SpawnProjectile(ProjectileKind.Arrow, u.Faction, u.Position, target.Id, -1, target.Position, 410f, dmg, frost, u.Id);
                    }
                    else if (isRuneblade)
                    {
                        // Runeblade Marshal melee strike + Runic Shockwave + squad heal pulse on even swings
                        u.LastAttackWasMelee = true;
                        u.CastAnimTimer = 0.22f;
                        bool rbCharge = u.Spec.IsMounted && u.LastChargeFxTimer <= 0f;
                        if (rbCharge) u.LastChargeFxTimer = 2.6f;
                        Events.Add(new SimEvent(SimEventKind.AttackMelee, target.Position, u.Faction, u.AttackSwingParity, rbCharge ? "CHARGE" : ""));
                        ApplyDamageToUnit(target, dmg, u.Faction, frost, u.Id);
                        DamageEnemiesInRadius(u.Faction, target.Position, 54f, dmg * 0.35f, false, hitsAir: false, excludeUnitId: target.Id, attackerUnitId: u.Id);
                        if (u.AttackSwingParity == 0)
                        {
                            for (int ai = 0; ai < Units.Count; ai++)
                            {
                                var ally = Units[ai];
                                if (ally.IsAlive && !ally.IsHiddenInside && ally.Faction == u.Faction && ally.Hp < ally.MaxHp && Vec2.DistanceSquared(u.Position, ally.Position) <= 130f * 130f)
                                {
                                    ally.Hp = Math.Min(ally.MaxHp, ally.Hp + 6f);
                                    ally.HealFlashTimer = 0.30f;
                                    Events.Add(new SimEvent(SimEventKind.Heal, ally.Position, u.Faction, 6f, "+6"));
                                    break;
                                }
                            }
                        }
                    }
                    else if (isAstral)
                    {
                        // Astral Ranger twin Starlight Frost volley!
                        u.CastAnimTimer = 0.34f;
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1f));
                        SpawnProjectile(ProjectileKind.FrostBolt, u.Faction, u.Position, target.Id, -1, target.Position, 415f, dmg, true, u.Id);
                        UnitEntity? secondary = null;
                        float secR = MathF.Max(195f, GetEffectiveUnitRange(u) + 12f);
                        float bestS = secR * secR;
                        for (int si = 0; si < Units.Count; si++)
                        {
                            var cand = Units[si];
                            if (cand.Id == target.Id || !cand.IsAlive || cand.IsHiddenInside || !AreHostile(u.Faction, cand.Faction) || !IsUnitDetected(cand, u.Faction)) continue;
                            float d2 = Vec2.DistanceSquared(u.Position, cand.Position);
                            if (d2 < bestS) { bestS = d2; secondary = cand; }
                        }
                        if (secondary != null)
                            SpawnProjectile(ProjectileKind.FrostBolt, u.Faction, u.Position, secondary.Id, -1, secondary.Position, 415f, dmg * 0.65f, true, u.Id);
                    }
                    else if (u.Spec.IsRanged)
                    {
                        var pk = frost ? ProjectileKind.FrostBolt : (u.Type == UnitType.Acolyte ? ProjectileKind.ArcaneBolt : ProjectileKind.Arrow);
                        if (pk == ProjectileKind.ArcaneBolt || pk == ProjectileKind.FrostBolt)
                        {
                            u.CastAnimTimer = 0.38f;
                            Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, pk == ProjectileKind.FrostBolt ? 1f : 0f));
                        }
                        else
                        {
                            Events.Add(new SimEvent(SimEventKind.AttackRanged, u.Position, u.Faction));
                        }
                        SpawnProjectile(pk, u.Faction, u.Position, target.Id, -1, target.Position, 390f, dmg, frost, u.Id);
                    }
                    else
                    {
                        u.LastAttackWasMelee = true;
                        bool cavCharge = u.Spec.IsMounted && u.LastChargeFxTimer <= 0f;
                        if (cavCharge) u.LastChargeFxTimer = 2.6f;
                        string meleeTag = cavCharge ? "CHARGE" : (u.Spec.IsXeno ? "XENO_MELEE" : "");
                        Events.Add(new SimEvent(SimEventKind.AttackMelee, target.Position, u.Faction, u.AttackSwingParity, meleeTag));
                        ApplyDamageToUnit(target, dmg, u.Faction, frost, u.Id);
                    }
                }
            }
            else
            {
                if (u.HoldManualPosition && !u.ManualMoveTarget.HasValue && !u.AttackMoveTarget.HasValue && u.TargetUnitId < 0)
                { u.Velocity = Vec2.Zero; return; }
                Vec2 moveGoal = target.Position;
                // Deterministic melee surround ring: when closing within 84px, fan gently around target's front/flanks without flip-flopping!
                if (!u.Spec.IsRanged && !u.Spec.IsFlying && dist <= 84f)
                {
                    float ringR = target.Spec.Radius + u.Spec.Radius + 2f;
                    float baseAng = MathF.Atan2(u.Position.Y - target.Position.Y, u.Position.X - target.Position.X);
                    float prefSign = (u.Id & 1) == 0 ? 1f : -1f;
                    float occR2 = (u.Spec.Radius * 1.35f) * (u.Spec.Radius * 1.35f);
                    for (int ai = 0; ai < MeleeSurroundAngles.Length; ai++)
                    {
                        float a = baseAng + MeleeSurroundAngles[ai] * prefSign;
                        Vec2 slotPt = target.Position + new Vec2(MathF.Cos(a) * ringR, MathF.Sin(a) * ringR);
                        Int2 st = Map.WorldToTile(slotPt);
                        if (!Map.IsWalkable(st.X, st.Y)) continue;
                        bool occupied = false;
                        for (int oi = 0; oi < Units.Count; oi++)
                        {
                            var ou = Units[oi];
                            if (ou.Id == u.Id || !ou.IsAlive || ou.IsHiddenInside || ou.Faction != u.Faction || ou.Spec.IsFlying) continue;
                            if (Vec2.DistanceSquared(ou.Position, slotPt) < occR2) { occupied = true; break; }
                        }
                        if (!occupied) { moveGoal = slotPt; break; }
                    }
                }
                MoveAlongPath(u, moveGoal, dt);
            }
        }

        private void ExecuteCombatAgainstBuilding(UnitEntity u, BuildingEntity target, float dt)
        {
            u.State = UnitState.Combat;
            float distToEdge = DistanceToBuildingFootprint(u.Position, target);
            u.FacingAngle = MathF.Atan2(target.Center.Y - u.Position.Y, target.Center.X - u.Position.X);
            var bAtkFs = GetFaction(u.Faction);
            float bSiegeDmgMult = (u.Spec.IsSiege ? (1f + bAtkFs.SiegeEngineeringLevel * 0.30f) : 1f)
                * ((bAtkFs.Doctrine == CommanderDoctrine.SkyAndSiege && (u.Spec.IsSiege || u.Spec.IsFlying)) ? 1.20f : 1f);
            if (distToEdge <= GetEffectiveUnitRange(u) + u.Spec.Radius + 12f)
            {
                u.Velocity = Vec2.Zero;
                u.StuckTimer = 0f; u.StuckRetries = 0; u.LastProgressPos = u.Position;
                if (u.AutoCastEnabled && u.SpecialSkill1Cooldown <= 0f
                    && !(u.Faction == FactionId.Enemy && Difficulty == SkirmishDifficulty.Squire)
                    && u.Type is UnitType.Acolyte or UnitType.Warlock or UnitType.HiveLeviathan
                    && (u.Type != UnitType.HiveLeviathan || distToEdge <= 120f))
                {
                    if (CastUnitSpecial1(u.Id)) return;
                }
                if (u.AttackCooldownTimer <= 0f)
                {
                    u.AttackCooldownTimer = ComputeEffectiveAttackCooldown(u);
                    u.AttackAnimTimer = 0.28f;
                    u.AttackSwingParity ^= 1;
                    u.LastAttackWasMelee = false;
                    float chargeDmgMult = u.ActiveSquadAura == LieutenantArchetype.StormriderCaptain ? 1.15f : 1f;
                    float dmg = u.AttackDamage * chargeDmgMult * (u.IsBurrowed ? 1.35f : 1f) * u.Spec.BuildingDamageMult * bSiegeDmgMult * (u.BuffTimer > 0f ? 1.35f : 1f) * (u.WarcallerAuraTimer > 0f ? 1.14f : 1f);
                    if (u.Type is UnitType.Dragon or UnitType.EmberDrake)
                    {
                        u.AttackAnimTimer = 0.38f;
                        u.CastAnimTimer = 0.50f;
                        float drSplash = u.Spec.SplashRadius * (1f + bAtkFs.DragonScaleLevel * 0.25f);
                        string fireMeta = string.Format(CultureInfo.InvariantCulture, "FIRE|{0:F0}|{1:F0}", target.Center.X, target.Center.Y);
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 0.8f, fireMeta));
                        SpawnProjectile(ProjectileKind.DragonFire, u.Faction, u.Position + new Vec2(0, -18f), -1, target.Id, target.Center, 320f, dmg, false, u.Id, drSplash, 1.0f);
                    }
                    else if (u.Type == UnitType.Sapper)
                    {
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.25f, "SUNFIRE"));
                        SpawnProjectile(ProjectileKind.SunfireOrb, u.Faction, u.Position + new Vec2(0, -10f), -1, target.Id, target.Center, 310f, dmg, false, u.Id, u.Spec.SplashRadius, 1.0f);
                    }
                    else if (u.Type == UnitType.Broodlord)
                    {
                        u.CastAnimTimer = 0.36f;
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.35f, "ACID"));
                        SpawnProjectile(ProjectileKind.AcidGlob, u.Faction, u.Position + new Vec2(0, -18f), -1, target.Id, target.Center, 330f, dmg, false, u.Id, u.Spec.SplashRadius, 1.0f);
                    }
                    else if (u.Type == UnitType.ArtilleryBeetle)
                    {
                        u.CastAnimTimer = 0.34f;
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.45f, "ACID"));
                        SpawnProjectile(ProjectileKind.AcidGlob, u.Faction, u.Position + new Vec2(0, -16f), -1, target.Id, target.Center, 265f, dmg, true, u.Id, u.Spec.SplashRadius, 1.0f);
                    }
                    else if (u.Type == UnitType.PlasmaMantis)
                    {
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 0.9f, "BIOPLASMA"));
                        SpawnProjectile(ProjectileKind.BioPlasma, u.Faction, u.Position + new Vec2(0, -12f), -1, target.Id, target.Center, 490f, dmg, false, u.Id, 0f, 1.0f);
                    }
                    else if (u.Type == UnitType.WraithScreecher)
                    {
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.0f, "LIGHTNING"));
                        SpawnProjectile(ProjectileKind.ChainLightning, u.Faction, u.Position + new Vec2(0, -14f), -1, target.Id, target.Center, 540f, dmg, false, u.Id, 118f, 1.0f);
                    }
                    else if (u.Type == UnitType.Catapult)
                    {
                        Events.Add(new SimEvent(SimEventKind.AttackRanged, u.Position, u.Faction, 1.4f, "TREBUCHET"));
                        SpawnProjectile(ProjectileKind.Boulder, u.Faction, u.Position + new Vec2(0, -14f), -1, target.Id, target.Center, 275f, dmg, false, u.Id, u.Spec.SplashRadius, 1.0f);
                    }
                    else if (u.Type == UnitType.GryphonRider)
                    {
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.0f, "LIGHTNING"));
                        SpawnProjectile(ProjectileKind.ChainLightning, u.Faction, u.Position + new Vec2(0, -16f), -1, target.Id, target.Center, 520f, dmg, false, u.Id, 115f, 1.0f);
                    }
                    else if (u.Type == UnitType.Warlock)
                    {
                        u.CastAnimTimer = 0.38f;
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.0f, "SUNFIRE"));
                        SpawnProjectile(ProjectileKind.SunfireOrb, u.Faction, u.Position + new Vec2(0, -8f), -1, target.Id, target.Center, 360f, dmg, false, u.Id, u.Spec.SplashRadius, 1.0f);
                    }
                    else if (u.Type == UnitType.BileBomber)
                    {
                        DetonateBileBomber(u, u.Position, dmg / Math.Max(1f, u.Spec.BuildingDamageMult), u.Spec.SplashRadius);
                        return;
                    }
                    else if (u.Type is UnitType.AcidSpitter or UnitType.Cerebrate or UnitType.SporeLurker or UnitType.BroodQueen)
                    {
                        u.CastAnimTimer = 0.34f;
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, u.Type == UnitType.SporeLurker ? 1.3f : 1.0f, u.Type == UnitType.Cerebrate ? "CEREBRATE" : "ACID"));
                        SpawnProjectile(ProjectileKind.AcidGlob, u.Faction, u.Position + new Vec2(0, -10f), -1, target.Id, target.Center, u.Type == UnitType.SporeLurker ? 385f : 340f, dmg, false, u.Id, u.Spec.SplashRadius, 1.0f);
                    }
                    else if (u.Type == UnitType.Mutalisk)
                    {
                        Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.0f, "ACID"));
                        SpawnProjectile(ProjectileKind.BioGlaive, u.Faction, u.Position + new Vec2(0, -14f), -1, target.Id, target.Center, 420f, dmg, false, u.Id, 110f, 1.0f);
                    }
                    else if (u.Type == UnitType.Ballista)
                    {
                        Events.Add(new SimEvent(SimEventKind.AttackRanged, u.Position, u.Faction, 1.0f, "SIEGE"));
                        SpawnProjectile(ProjectileKind.SiegeBolt, u.Faction, u.Position, -1, target.Id, target.Center, 420f, dmg, false, u.Id, u.Spec.SplashRadius, 1.0f);
                    }
                    else if (u.Spec.IsRanged)
                    {
                        var pk = u.Type == UnitType.Acolyte
                            ? ProjectileKind.ArcaneBolt
                            : ((u.Type is UnitType.Spellbow or UnitType.Champion || u.LtArchetype == LieutenantArchetype.AstralRanger)
                                ? ProjectileKind.FrostBolt
                                : ProjectileKind.Arrow);
                        if (pk is ProjectileKind.ArcaneBolt or ProjectileKind.FrostBolt) { u.CastAnimTimer = 0.38f; Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction)); }
                        else Events.Add(new SimEvent(SimEventKind.AttackRanged, u.Position, u.Faction));
                        SpawnProjectile(pk, u.Faction, u.Position, -1, target.Id, target.Center, 390f, dmg, false, u.Id);
                    }
                    else
                    {
                        u.LastAttackWasMelee = true;
                        Events.Add(new SimEvent(SimEventKind.AttackMelee, target.Center, u.Faction, u.AttackSwingParity, u.Spec.IsXeno ? "XENO_MELEE" : ""));
                        ApplyDamageToBuilding(target, dmg, u.Faction);
                    }
                }
            }
            else
            {
                if (u.HoldManualPosition && !u.ManualMoveTarget.HasValue && !u.AttackMoveTarget.HasValue && u.TargetBuildingId < 0)
                { u.Velocity = Vec2.Zero; return; }
                Vec2 approach = !u.Spec.IsRanged
                    ? FindBestMeleeBuildingSlot(u, target)
                    : NearestPointAroundBuilding(target, u.Position);
                MoveAlongPath(u, approach, dt);
            }
        }

        private Vec2 FindBestMeleeBuildingSlot(UnitEntity u, BuildingEntity b)
        {
            float pad = MathF.Max(14f, u.Spec.Radius + 4f);
            float x0 = b.TileOrigin.X * WorldMap.TileSize - pad;
            float y0 = b.TileOrigin.Y * WorldMap.TileSize - pad;
            float x1 = (b.TileOrigin.X + b.WidthTiles) * WorldMap.TileSize + pad;
            float y1 = (b.TileOrigin.Y + b.HeightTiles) * WorldMap.TileSize + pad;
            float xm = (x0 + x1) * 0.5f, ym = (y0 + y1) * 0.5f;
            float xq1 = x0 + (x1 - x0) * 0.25f, xq3 = x0 + (x1 - x0) * 0.75f;
            float yq1 = y0 + (y1 - y0) * 0.25f, yq3 = y0 + (y1 - y0) * 0.75f;
            Span<Vec2> slots = stackalloc Vec2[12]
            {
                new Vec2(xm, y0), new Vec2(xm, y1), new Vec2(x0, ym), new Vec2(x1, ym),
                new Vec2(xq1, y0), new Vec2(xq3, y0), new Vec2(xq1, y1), new Vec2(xq3, y1),
                new Vec2(x0, yq1), new Vec2(x0, yq3), new Vec2(x1, yq1), new Vec2(x1, yq3)
            };
            Vec2 best = NearestPointAroundBuilding(b, u.Position);
            float bestScore = float.MaxValue;
            for (int i = 0; i < slots.Length; i++)
            {
                Vec2 cand = slots[i];
                Int2 ct = Map.WorldToTile(cand);
                if (!Map.IsWalkable(ct.X, ct.Y)) continue;
                int crowd = 0;
                for (int ui = 0; ui < Units.Count; ui++)
                {
                    var o = Units[ui];
                    if (!o.IsAlive || o.IsHiddenInside || o.Spec.IsFlying || o.Id == u.Id) continue;
                    if (Vec2.DistanceSquared(o.Position, cand) <= 28f * 28f) crowd++;
                }
                float score = Vec2.Distance(u.Position, cand) + crowd * 68f;
                if (score < bestScore) { bestScore = score; best = cand; }
            }
            return best;
        }

        private void DamageEnemiesInRadius(FactionId myFaction, Vec2 center, float radius, float dmg, bool applySlow, bool hitsAir = true, int excludeUnitId = -1, int attackerUnitId = -1)
        {
            float r2 = radius * radius;
            for (int i = 0; i < Units.Count; i++)
            {
                var t = Units[i];
                if (!t.IsAlive || t.IsHiddenInside || t.Id == excludeUnitId || !AreHostile(myFaction, t.Faction)) continue;
                if (!hitsAir && t.Spec.IsFlying) continue;
                if (Vec2.DistanceSquared(center, t.Position) <= r2)
                    ApplyDamageToUnit(t, dmg, myFaction, applySlow, attackerUnitId, allowOnHitSplash: false);
            }
        }

        private void HealAndBuffAllies(FactionId myFaction, Vec2 center, float radius, float healAmt, float buffSec)
        {
            float r2 = radius * radius;
            for (int i = 0; i < Units.Count; i++)
            {
                var a = Units[i];
                if (!a.IsAlive || a.IsHiddenInside || a.Faction != myFaction) continue;
                if (Vec2.DistanceSquared(center, a.Position) <= r2)
                {
                    a.Hp = Math.Min(a.MaxHp, a.Hp + healAmt);
                    a.BuffTimer = Math.Max(a.BuffTimer, buffSec);
                    a.HealFlashTimer = 0.55f;
                }
            }
        }

        private float GetAiCombatDamageMultiplier(FactionId attackerFaction, FactionId targetFaction)
        {
            if (DisableEnemyAi) return 1f;
            if (attackerFaction == FactionId.Enemy && targetFaction == FactionId.Player)
                return Difficulty switch { SkirmishDifficulty.Squire => 0.78f, SkirmishDifficulty.Lord => 0.90f, _ => 1.00f };
            if (attackerFaction == FactionId.Player && targetFaction == FactionId.Enemy)
                return Difficulty switch { SkirmishDifficulty.Squire => 1.15f, SkirmishDifficulty.Lord => 1.06f, _ => 1.00f };
            return 1f;
        }

        private void ApplyDamageToUnit(UnitEntity target, float rawDamage, FactionId attackerFaction, bool applySlow = false, int attackerUnitId = -1, bool allowOnHitSplash = true, bool isReflect = false)
        {
            if (!target.IsAlive || target.IsHiddenInside) return;
            float baseRawDamage = rawDamage;
            if (!isReflect)
            {
                if ((Mutators & BattleMutator.BloodMoon) != 0) rawDamage *= 1.20f;
                rawDamage *= GetAiCombatDamageMultiplier(attackerFaction, target.Faction);
                if (attackerFaction == FactionId.Player && PlayerDamageMult > 1.01f) rawDamage *= PlayerDamageMult;
            }
            if (attackerFaction == FactionId.Player && target.Faction != FactionId.Player) TotalDamageDealt += MathF.Max(0f, rawDamage);
            else if (attackerFaction == FactionId.Enemy && target.Faction != FactionId.Enemy) EnemyTotalDamageDealt += MathF.Max(0f, rawDamage);
            float armorMult = 1f;
            if (target.HasLieutenantAura)
                armorMult = (target.ActiveSquadAura == LieutenantArchetype.RunebladeMarshal || target.ActiveSquadAura == LieutenantArchetype.GrandChampionOfficer)
                    ? 1.22f
                    : 1f + GameCatalog.LieutenantAuraArmorBonus;
            float armorPierce = 1f;
            float armorTypeMult = 1f;
            bool highGroundBonus = false;
            bool nightAmbushBonus = false;
            if (!isReflect && attackerUnitId >= 0)
            {
                var atkUnit = GetUnit(attackerUnitId);
                if (atkUnit != null)
                {
                    armorTypeMult = GameCatalog.GetDamageArmorMultiplier(GameCatalog.GetUnitDamageType(atkUnit), GameCatalog.GetUnitArmorType(target));
                    rawDamage *= armorTypeMult;
                    if (!atkUnit.Spec.IsFlying && !target.Spec.IsFlying)
                    {
                        int atkElev = Map.GetElevationAt(atkUnit.Position);
                        int tgtElev = Map.GetElevationAt(target.Position);
                        if (atkElev > tgtElev) { rawDamage *= 1.15f; highGroundBonus = true; }
                        else if (atkElev < tgtElev && atkUnit.Spec.IsRanged) rawDamage *= 0.82f;
                    }
                    if (IsNight && (target.IsSleeping || atkUnit.HeroLineage == HeroLineage.Shadowstalker || atkUnit.Type == UnitType.VoidStinger || (atkUnit.Type == UnitType.SporeLurker && atkUnit.IsBurrowed) || atkUnit.HasRelic(RelicKind.CloakOfShadows)))
                    { rawDamage *= 1.20f; nightAmbushBonus = true; }
                    if (atkUnit.Type == UnitType.VoidStinger)
                    {
                        var tgtArm = GameCatalog.GetUnitArmorType(target);
                        if (tgtArm is ArmorType.Unarmored or ArmorType.Light) rawDamage *= 1.35f;
                    }
                    if (atkUnit.Type == UnitType.Scytheling && atkUnit.OnCreep && GetFaction(atkUnit.Faction).Doctrine == CommanderDoctrine.SwarmSurge)
                        rawDamage *= 1.15f;
                    if (atkUnit.Type == UnitType.Crossbowman)
                    {
                        armorPierce = 0.40f; // Ignores 60% of armor!
                        if (GameCatalog.GetUnitArmorType(target) == ArmorType.Heavy)
                            rawDamage *= (1.28f / MathF.Max(0.5f, armorTypeMult)); // Cancel Pierce-vs-Heavy penalty & shred Heavy tanks/bosses!
                    }
                    else if (atkUnit.Type == UnitType.SporeLurker) armorPierce = 0.50f; // Ignores 50% of armor!
                    if (target.Spec.IsFlying)
                    {
                        if (atkUnit.Type is UnitType.Archer or UnitType.Crossbowman) rawDamage *= 1.25f;
                        else if (atkUnit.Type is UnitType.AcidSpitter or UnitType.BroodQueen) rawDamage *= 1.35f;
                    }
                }
            }
            if (target.Faction == FactionId.Neutral)
            {
                target.IsSleeping = false;
                target.SleepProvokeTimer = 7.0f;
                const float wakeR2 = 110f * 110f;
                for (int ni = 0; ni < Units.Count; ni++)
                {
                    var mate = Units[ni];
                    if (mate.Id == target.Id || !mate.IsAlive || mate.Faction != FactionId.Neutral) continue;
                    if (Vec2.DistanceSquared(mate.Position, target.Position) <= wakeR2)
                    {
                        mate.IsSleeping = false;
                        mate.SleepProvokeTimer = MathF.Max(mate.SleepProvokeTimer, 7.0f);
                    }
                }
            }
            float vanguardArmorBonus = 0f;
            if (target.Faction is FactionId.Player or FactionId.Enemy && GetFaction(target.Faction).Doctrine == CommanderDoctrine.IronVanguard)
            {
                if (target.HasLieutenantAura || target.IsHero || target.IsLieutenant) vanguardArmorBonus = 1.5f;
                else
                {
                    float ivR2 = GameCatalog.LieutenantAuraRadius * GameCatalog.LieutenantAuraRadius;
                    for (int vi = 0; vi < Units.Count; vi++)
                    {
                        var ally = Units[vi];
                        if (ally.IsAlive && !ally.IsHiddenInside && ally.Faction == target.Faction && (ally.IsHero || ally.IsLieutenant)
                            && Vec2.DistanceSquared(ally.Position, target.Position) <= ivR2)
                        { vanguardArmorBonus = 1.5f; break; }
                    }
                }
            }
            float mitigation = (target.Armor + vanguardArmorBonus + (target.BuffTimer > 0f ? 3f : 0f)) * armorMult * 0.55f * armorPierce;
            float dmg = Math.Max(2f, rawDamage - mitigation);
            if (target.HasRelic(RelicKind.CloakOfShadows)) dmg *= 0.80f;
            float preShieldDmg = dmg;
            if (target.ShieldHp > 0f && target.ShieldTimer > 0f)
            {
                float absorbed = Math.Min(target.ShieldHp, dmg);
                target.ShieldHp -= absorbed;
                dmg -= absorbed;
                if (target.ShieldHp <= 0.1f) { target.ShieldHp = 0f; target.ShieldTimer = 0f; }
                target.HealFlashTimer = Math.Max(target.HealFlashTimer, 0.16f);
            }
            target.Hp -= dmg;
            target.HitFlashTimer = 0.14f;
            if (!_inThorns && allowOnHitSplash && target.Type == UnitType.RoyalGuard && attackerUnitId >= 0)
            {
                var atkReflect = GetUnit(attackerUnitId);
                if (atkReflect != null && atkReflect.IsAlive && atkReflect.Faction != target.Faction && atkReflect.Type != UnitType.BileBomber
                    && (!atkReflect.Spec.IsRanged || Vec2.Distance(atkReflect.Position, target.Position) <= atkReflect.Spec.Radius + target.Spec.Radius + 56f))
                {
                    float thorn = MathF.Max(2f, preShieldDmg * 0.22f);
                    _inThorns = true;
                    try { ApplyDamageToUnit(atkReflect, thorn, target.Faction, false, target.Id, allowOnHitSplash: false, isReflect: true); }
                    finally { _inThorns = false; }
                }
            }
            if (applySlow)
            {
                target.SlowTimer = Math.Max(target.SlowTimer, 2.8f + GetFaction(attackerFaction).ArcaneUpgradeLevel * 0.8f);
                var slowAtk = attackerUnitId >= 0 ? GetUnit(attackerUnitId) : null;
                target.SlowIsAcid = (slowAtk != null && (slowAtk.Spec.IsXeno || slowAtk.HasVenomOrb || slowAtk.HasRelic(RelicKind.VoidSymbioteCore)))
                    || (slowAtk == null && GetFaction(attackerFaction).Race == RaceId.XenoHive);
            }

            // Lifesteal from Vampiric Fang relic + directional hit-flinch recoil vector
            if (attackerUnitId >= 0)
            {
                var atk = GetUnit(attackerUnitId);
                if (atk != null)
                {
                    Vec2 d = (target.Position - atk.Position).Normalized();
                    if (d.LengthSquared() > 0.01f) target.LastHitFromDir = d;
                    if (atk.IsAlive && atk.HasRelic(RelicKind.VampiricFang))
                        atk.Hp = Math.Min(atk.MaxHp, atk.Hp + dmg * 0.25f * atk.CountRelic(RelicKind.VampiricFang));
                    if (atk.IsAlive && atk.CampaignHeroId == CampaignHeroId.Kael)
                        atk.Hp = Math.Min(atk.MaxHp, atk.Hp + dmg * 0.15f);
                    if (atk.CampaignHeroId == CampaignHeroId.Vexara)
                    { target.SlowTimer = Math.Max(target.SlowTimer, 2.0f); target.SlowIsAcid = true; }
                    if (atk.HasRelic(RelicKind.VoidSymbioteCore))
                    { target.SlowTimer = Math.Max(target.SlowTimer, 2.5f); target.SlowIsAcid = true; }
                    if (allowOnHitSplash && !_inOnHitSplash && (atk.HasRelic(RelicKind.RunebladeOfDawn) || atk.HasVenomOrb))
                    {
                        _inOnHitSplash = true;
                        try
                        {
                            if (atk.HasRelic(RelicKind.RunebladeOfDawn))
                            {
                                DamageEnemiesInRadius(attackerFaction, target.Position, 54f, baseRawDamage * 0.35f, applySlow: false, hitsAir: false, excludeUnitId: target.Id, attackerUnitId: atk.Id);
                                Events.Add(new SimEvent(SimEventKind.AttackMagic, target.Position, attackerFaction, 54f, "CLEAVE_HIT"));
                            }
                            if (atk.HasVenomOrb)
                            {
                                target.SlowTimer = Math.Max(target.SlowTimer, 3.0f);
                                target.SlowIsAcid = true;
                                DamageEnemiesInRadius(attackerFaction, target.Position, 44f, baseRawDamage * 0.35f, applySlow: true, hitsAir: true, excludeUnitId: target.Id, attackerUnitId: atk.Id);
                                Events.Add(new SimEvent(SimEventKind.AttackMagic, target.Position, attackerFaction, 44f, "ACID_HIT"));
                            }
                        }
                        finally { _inOnHitSplash = false; }
                    }
                    if (atk.IsAlive && attackerFaction == FactionId.Player && ActiveBlessings.Contains(SurvivalBlessingKind.VampiricFury) && dmg > 0f)
                        atk.Hp = MathF.Min(atk.MaxHp, atk.Hp + dmg * 0.15f);
                }
            }

            if (target.IsWorker && target.FleeTimer <= 0f) target.FleeTimer = 2.6f;
            if (target.Faction is FactionId.Player or FactionId.Enemy)
            {
                if (target.IsHero && target.Hp < target.MaxHp * 0.72f) TriggerAlert(target.Position, AlertCategory.Hero, target.Faction);
                else if (target.IsWorker) TriggerAlert(target.Position, AlertCategory.Workers, target.Faction);
                else TriggerAlert(target.Position, AlertCategory.Army, target.Faction);
            }
            string dmgTag = dmg >= 10f
                ? (nightAmbushBonus ? "AMBUSH" : (highGroundBonus ? "HIGH_GROUND" : (armorTypeMult >= 1.20f ? "COUNTER" : (armorTypeMult <= 0.80f ? "RESIST" : ""))))
                : "";
            Events.Add(new SimEvent(SimEventKind.Damage, target.Position, attackerFaction, dmg, dmgTag));

            if (target.Hp <= 0f)
            {
                bool wasEnteringTraining = target.State == UnitState.EnteringTraining;
                target.Hp = 0f;
                target.PendingIncomingDamage = 0f;
                target.State = UnitState.Dead;
                if (target.TrainingBuildingId >= 0)
                {
                    if (wasEnteringTraining && target.TrainingTargetType.HasValue)
                    {
                        var dfs = GetFaction(target.Faction);
                        var dSpec = GameCatalog.GetUnit(target.TrainingTargetType.Value);
                        dfs.Ore += dSpec.TrainCostOre;
                        dfs.Timber += dSpec.TrainCostTimber;
                    }
                    GetBuilding(target.TrainingBuildingId)?.ActiveTraineeIds.Remove(target.Id);
                    target.TrainingBuildingId = -1;
                    target.TrainingTargetType = null;
                }
                RemoveUnitFromSquad(target);

                if (target.IsHero && !target.IsSummoned && !target.IsCustomScaledBoss)
                {
                    var rec = new FallenHeroRecord
                    {
                        Name = target.Name, BaseType = target.Type, Lineage = target.HeroLineage,
                        Level = target.HeroLevel, Xp = target.HeroXp,
                        VeterancyRank = target.VeterancyRank,
                        KillCount = target.KillCount,
                        Rank = target.Rank,
                        LtArchetype = target.LtArchetype,
                        CampaignHeroId = target.CampaignHeroId,
                        TalentTier1 = target.TalentTier1,
                        TalentTier2 = target.TalentTier2,
                        HasVenomOrb = target.HasVenomOrb,
                        HasFrostArrows = target.HasFrostArrows,
                        BonusTomeHp = target.BonusTomeHp,
                        BonusTomeDamage = target.BonusTomeDamage,
                        BonusTomeArmor = target.BonusTomeArmor,
                        BonusTomeWisdomCount = target.BonusTomeWisdomCount
                    };
                    rec.Relics.AddRange(target.Relics);
                    rec.Consumables.AddRange(target.Consumables);
                    GetFaction(target.Faction).FallenHeroes.Add(rec);
                }

                if (!target.IsSummoned)
                {
                    var (bounty, xp) = ComputeKillRewards(target);
                    if ((Mutators & BattleMutator.BountyFrenzy) != 0)
                    {
                        bounty *= 2;
                        xp = (int)MathF.Round(xp * 1.30f);
                        if (attackerUnitId >= 0)
                        {
                            var killerU = GetUnit(attackerUnitId);
                            if (killerU != null && killerU.IsAlive)
                            {
                                killerU.Hp = MathF.Min(killerU.MaxHp, killerU.Hp + killerU.MaxHp * 0.15f);
                                killerU.HealFlashTimer = 0.45f;
                            }
                        }
                    }
                    if (IsSurvivalMode && target.Faction == FactionId.Enemy && attackerFaction == FactionId.Player
                        && (target.Name.StartsWith("Apex Titan W", StringComparison.Ordinal) || target.Name.StartsWith("Dreadlord W", StringComparison.Ordinal)))
                    {
                        int bossPts = 500 * Math.Max(1, SurvivalWave);
                        SurvivalScore += bossPts;
                        BossesSlainCount++;
                        Player.Ore += 150;
                        RelicKind[] bossPool =
                        {
                            RelicKind.RunebladeOfDawn, RelicKind.VampiricFang, RelicKind.AegisShard, RelicKind.FrostbiteOrb,
                            RelicKind.CrownOfValor, RelicKind.ChaliceOfRenewal, RelicKind.BootsOfSwiftness, RelicKind.BannerOfHaste,
                            RelicKind.CrystalOfMana, RelicKind.HornOfTheAncients, RelicKind.VoidSymbioteCore, RelicKind.CloakOfShadows
                        };
                        int startIdx = Math.Abs((Math.Max(0, SurvivalWave / 5 - 1) + Seed)) % bossPool.Length;
                        RelicKind bossRelic = bossPool[startIdx];
                        var pHeroes = GetActiveHeroes(FactionId.Player);
                        for (int ri = 0; ri < bossPool.Length; ri++)
                        {
                            var cand = bossPool[(startIdx + ri) % bossPool.Length];
                            bool owned = false;
                            for (int hi = 0; hi < pHeroes.Count; hi++) if (pHeroes[hi].HasRelic(cand)) { owned = true; break; }
                            if (!owned) { bossRelic = cand; break; }
                        }
                        RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = bossRelic, Position = SnapWalkableWorldPos(target.Position, 6) });
                        Events.Add(new SimEvent(SimEventKind.HeroAscended, target.Position, FactionId.Player, SurvivalWave, $"BOSS SLAIN! +{bossPts} PTS & RELIC DROPPED!"));
                    }
                    if (attackerFaction == FactionId.Player && target.Faction != FactionId.Player)
                    {
                        Player.Ore += bounty;
                        AwardHeroXp(target.Position, FactionId.Player, xp);
                        Events.Add(new SimEvent(SimEventKind.ResourceDeposit, target.Position, FactionId.Player, bounty, $"+{bounty} Ore"));
                    }
                    else if (attackerFaction == FactionId.Enemy && target.Faction != FactionId.Enemy)
                    {
                        if (DisableEnemyAi)
                        {
                            Enemy.Ore += bounty;
                            Events.Add(new SimEvent(SimEventKind.ResourceDeposit, target.Position, FactionId.Enemy, bounty, $"+{bounty} Ore"));
                        }
                        AwardHeroXp(target.Position, FactionId.Enemy, xp);
                    }
                    if (target.Faction == FactionId.Enemy && attackerFaction == FactionId.Player) EnemiesSlainCount++;
                    else if (target.Faction == FactionId.Player && attackerFaction == FactionId.Enemy) EnemyEnemiesSlainCount++;
                    if (target.IsBossObjective) StageBossesSlainCount++;
                    if (IsNeutralBoss(target.Type))
                    {
                        if (attackerFaction == FactionId.Player) BossesSlainCount++;
                        else if (attackerFaction == FactionId.Enemy) EnemyBossesSlainCount++;
                    }
                    if (target.Faction == FactionId.Player)
                    {
                        int li = (int)target.Type;
                        if (li >= 0 && li < PlayerUnitsLostByType.Length) PlayerUnitsLostByType[li]++;
                    }
                    else if (target.Faction == FactionId.Enemy)
                    {
                        int li = (int)target.Type;
                        if (li >= 0 && li < EnemyUnitsLostByType.Length) EnemyUnitsLostByType[li]++;
                    }
                    if (attackerUnitId >= 0)
                    {
                        var killer = GetUnit(attackerUnitId);
                        if (killer != null && killer.Faction == FactionId.Player && target.Faction != FactionId.Player)
                        {
                            int ki = (int)killer.Type;
                            if (ki >= 0 && ki < PlayerKillsByType.Length) PlayerKillsByType[ki]++;
                        }
                        else if (killer != null && killer.Faction == FactionId.Enemy && target.Faction != FactionId.Enemy)
                        {
                            int ki = (int)killer.Type;
                            if (ki >= 0 && ki < EnemyKillsByType.Length) EnemyKillsByType[ki]++;
                        }
                        if (killer != null && killer.IsAlive && killer.CampaignHeroId == CampaignHeroId.Vexara)
                            killer.Hp = Math.Min(killer.MaxHp, killer.Hp + 20f);
                        AwardKillVeterancy(killer);
                    }
                }
                Events.Add(new SimEvent(SimEventKind.UnitDied, target.Position, target.Faction, target.Id,
                    string.Create(CultureInfo.InvariantCulture, $"{(int)target.Type}|{(int)target.Rank}|{(int)target.HeroLineage}|{target.FacingAngle:F2}|{(int)target.LtArchetype}|{(int)attackerFaction}")));
            }
        }

        private void AwardKillVeterancy(UnitEntity? atk)
        {
            if (atk == null || !atk.IsAlive || atk.IsSummoned || atk.Type == UnitType.BileBomber) return;
            atk.KillCount++;
            if (atk.IsHero) return;
            int targetRank = atk.KillCount >= 10 ? 3 : (atk.KillCount >= 5 ? 2 : (atk.KillCount >= 2 ? 1 : 0));
            if (targetRank > atk.VeterancyRank)
            {
                atk.VeterancyRank = targetRank;
                atk.MaxHp = MathF.Round(atk.MaxHp * 1.08f);
                atk.Hp = Math.Min(atk.MaxHp, atk.Hp + atk.MaxHp * 0.15f);
                atk.AttackDamage = MathF.Round(atk.AttackDamage * 1.10f);
                atk.Armor += 1f;
                atk.HealFlashTimer = 0.55f;
                string vetTag = targetRank switch { 1 => "VETERAN I", 2 => "VETERAN II", _ => "VETERAN III" };
                Events.Add(new SimEvent(SimEventKind.Promoted, atk.Position, atk.Faction, targetRank, vetTag));
            }
        }

        private void DetonateBileBomber(UnitEntity u, Vec2 blastPos, float unitDmg, float blastRadius)
        {
            float scaledDmg = unitDmg * (1f + GetFaction(u.Faction).ArcaneUpgradeLevel * 0.25f);
            Events.Add(new SimEvent(SimEventKind.AttackMagic, blastPos, u.Faction, 1.8f, "BILE_BURST"));
            DamageEnemiesInRadius(u.Faction, blastPos, blastRadius, scaledDmg, true, hitsAir: false, attackerUnitId: u.Id);
            float bldgBlastDmg = scaledDmg * u.Spec.BuildingDamageMult * (1f + GetFaction(u.Faction).SiegeEngineeringLevel * 0.30f);
            for (int bi = 0; bi < Buildings.Count; bi++)
            {
                var bd = Buildings[bi];
                if (!bd.IsAlive || !AreHostile(u.Faction, bd.Faction)) continue;
                if (DistanceToBuildingFootprint(blastPos, bd) <= blastRadius + 12f)
                    ApplyDamageToBuilding(bd, bldgBlastDmg, u.Faction);
            }
            u.Hp = 0f;
            u.PendingIncomingDamage = 0f;
            u.State = UnitState.Dead;
            if (!u.IsSummoned)
            {
                int li = (int)u.Type;
                if (u.Faction == FactionId.Player && li >= 0 && li < PlayerUnitsLostByType.Length) PlayerUnitsLostByType[li]++;
                else if (u.Faction == FactionId.Enemy && li >= 0 && li < EnemyUnitsLostByType.Length) EnemyUnitsLostByType[li]++;
            }
            RemoveUnitFromSquad(u);
            Events.Add(new SimEvent(SimEventKind.UnitDied, u.Position, u.Faction, u.Id,
                string.Create(CultureInfo.InvariantCulture, $"{(int)u.Type}|{(int)u.Rank}|{(int)u.HeroLineage}|{u.FacingAngle:F2}|{(int)u.LtArchetype}|{(int)u.Faction}")));
            RefreshPopulation();
        }

        private void ApplyDamageToBuilding(BuildingEntity target, float rawDamage, FactionId attackerFaction)
        {
            if (!target.IsAlive) return;
            // Ward Pylon shield: reduces damage to warded citadels/gates by 88% until linked pylons fall!
            if (target.ShieldNodeGroupId > 0 && HasAliveWardPylon(target.ShieldNodeGroupId))
            {
                rawDamage *= 0.12f;
                if (target.WardFeedbackCooldown <= 0f)
                {
                    target.WardFeedbackCooldown = 2.0f;
                    Events.Add(new SimEvent(SimEventKind.Damage, target.Center, target.Faction, 0f, "WARDED"));
                }
            }
            if ((Mutators & BattleMutator.BloodMoon) != 0) rawDamage *= 1.20f;
            rawDamage *= GetAiCombatDamageMultiplier(attackerFaction, target.Faction);
            if (attackerFaction == FactionId.Player && PlayerDamageMult > 1.01f) rawDamage *= PlayerDamageMult;
            float applied = Math.Max(2f, rawDamage * 0.9f);
            target.Hp -= applied;
            if (AreHostile(attackerFaction, target.Faction))
            {
                if (attackerFaction == FactionId.Player) TotalDamageDealt += applied;
                else if (attackerFaction == FactionId.Enemy) EnemyTotalDamageDealt += applied;
            }
            target.HitFlashTimer = 0.14f;
            if (target.Spec.IsOrganic)
                Events.Add(new SimEvent(SimEventKind.Damage, target.Center, target.Faction, rawDamage, "XENO_BLEED"));
            if (target.Faction is FactionId.Player or FactionId.Enemy)
            {
                var primaryKeep = GetKeep(target.Faction);
                AlertCategory bCat = AlertCategory.BaseBuilding;
                if (target.Type is BuildingType.Keep or BuildingType.Overhive)
                    bCat = (primaryKeep == null || target.Id == primaryKeep.Id || Vec2.Distance(target.Center, primaryKeep.Center) < 260f) ? AlertCategory.Keep : AlertCategory.Expansion;
                else if (primaryKeep != null && Vec2.Distance(target.Center, primaryKeep.Center) > 480f)
                    bCat = AlertCategory.Expansion;
                TriggerAlert(target.Center, bCat, target.Faction);
            }
            Events.Add(new SimEvent(SimEventKind.Damage, target.Center, attackerFaction, rawDamage));
            if (target.Hp <= 0f)
            {
                target.Hp = 0f;
                Map.ClearBuildingOccupancy(target.Id, target.TileOrigin.X, target.TileOrigin.Y, target.WidthTiles, target.HeightTiles);
                // Release any trainees trapped/en-route to the destroyed building & clear stale queues/upgrades
                for (int ti = 0; ti < target.ActiveTraineeIds.Count; ti++)
                {
                    var tr = GetUnit(target.ActiveTraineeIds[ti]);
                    if (tr != null && tr.IsAlive)
                    {
                        bool wasInside = tr.IsHiddenInside;
                        if (tr.TrainingTargetType.HasValue)
                        {
                            var dfs = GetFaction(tr.Faction);
                            var dSpec = GameCatalog.GetUnit(tr.TrainingTargetType.Value);
                            dfs.Ore += dSpec.TrainCostOre;
                            dfs.Timber += dSpec.TrainCostTimber;
                        }
                        tr.TrainingBuildingId = -1;
                        tr.TrainingTargetType = null;
                        tr.TrainingTimer = 0f;
                        tr.TrainingTotalTime = 0f;
                        tr.TargetBuildingId = -1;
                        tr.State = UnitState.Idle;
                        tr.Path.Clear();
                        if (wasInside) tr.Position = SnapWalkableWorldPos(target.Center, 6);
                    }
                }
                target.ActiveTraineeIds.Clear();
                var dfsDestroy = GetFaction(target.Faction);
                if (target.TrainQueue.Count > 0)
                {
                    RefundLarvaChargeIfBoosted(dfsDestroy, GameCatalog.GetUnit(target.TrainQueue[0]), target.CurrentTrainTotal);
                    for (int qi = 0; qi < target.TrainQueue.Count; qi++)
                    {
                        var qSpec = GameCatalog.GetUnit(target.TrainQueue[qi]);
                        dfsDestroy.Timber += qSpec.TrainCostTimber;
                        dfsDestroy.Ore += qSpec.TrainCostOre;
                    }
                }
                if (target.ActiveUpgrade != UpgradeKind.None)
                {
                    var (ut, uo) = GameCatalog.GetUpgradeCost(target.ActiveUpgrade, dfsDestroy.GetUpgradeLevel(target.ActiveUpgrade));
                    dfsDestroy.Timber += ut;
                    dfsDestroy.Ore += uo;
                }
                if (target.PendingTowerUpgrade != TowerUpgradeMode.None)
                {
                    var (tt, to) = GameCatalog.GetTowerUpgradeCost(target.PendingTowerUpgrade);
                    dfsDestroy.Timber += tt;
                    dfsDestroy.Ore += to;
                }
                target.TrainQueue.Clear();
                target.ActiveUpgrade = UpgradeKind.None;
                target.UpgradeTimer = 0f;
                target.UpgradeTotalTime = 0f;
                target.PendingTowerUpgrade = TowerUpgradeMode.None;
                target.TowerUpgradeTimer = 0f;
                target.TowerUpgradeTotalTime = 0f;
                RefreshPopulation();
                string bldMeta = target.IsWardPylon ? $"{target.WidthTiles}x{target.HeightTiles}|WARD_PYLON" : $"{target.WidthTiles}x{target.HeightTiles}";
                Events.Add(new SimEvent(SimEventKind.BuildingDestroyed, target.Center, target.Faction, (float)target.Type, bldMeta));
                if (attackerFaction == FactionId.Enemy && target.Faction == FactionId.Player)
                {
                    EnemyBuildingsRazedCount++;
                    if (DisableEnemyAi)
                    {
                        Enemy.Ore += 55;
                        AwardHeroXp(target.Center, FactionId.Enemy, 80);
                        Events.Add(new SimEvent(SimEventKind.ResourceDeposit, target.Center, FactionId.Enemy, 55, "+55 Ore"));
                    }
                }
                else if (attackerFaction == FactionId.Player && target.Faction == FactionId.Enemy)
                {
                    BuildingsRazedCount++;
                    if (ActiveMissionId > 0 && ActiveMissionGoalKind == MissionGoalKind.DestroyStructures && target.Type == MissionGoalTargetBuilding)
                        MissionTargetsDestroyedCount++;
                    Player.Ore += 55;
                    AwardHeroXp(target.Center, FactionId.Player, 80);
                    Events.Add(new SimEvent(SimEventKind.ResourceDeposit, target.Center, FactionId.Player, 55, "+55 Ore"));
                }
            }
        }

        private void TriggerAlert(Vec2 pos, AlertCategory category = AlertCategory.BaseBuilding, FactionId faction = FactionId.Player)
        {
            int fi = AlertIdx(faction);
            int idx = Math.Clamp((int)category, 0, 5);
            float cd = category switch
            {
                AlertCategory.Keep or AlertCategory.Hero => 7f,
                AlertCategory.Workers or AlertCategory.Expansion => 11f,
                AlertCategory.Army => 15f,
                _ => 10f
            };
            string tag = category switch
            {
                AlertCategory.Keep => "KEEP",
                AlertCategory.Expansion => "OUTPOST",
                AlertCategory.Workers => "WORKERS",
                AlertCategory.Hero => "HERO",
                AlertCategory.Army => "ARMY",
                _ => "BASE"
            };
            if (_alertCategoryCooldown[fi, idx] <= 0.05f)
            {
                _alertCategoryCooldown[fi, idx] = cd;
                Events.Add(new SimEvent(SimEventKind.UnderAttack, pos, faction, (float)category, tag));
            }
            bool higherOrReady = _alertTimerByFaction[fi] <= 3.0f || category is AlertCategory.Keep or AlertCategory.Hero or AlertCategory.Workers;
            if (higherOrReady)
            {
                _lastAlertPos[fi] = pos;
                _lastAlertCat[fi] = category;
            }
            _alertTimerByFaction[fi] = 6.0f;
        }

        public static (int BountyOre, int HeroXp) ComputeKillRewards(UnitEntity target)
        {
            if (target.IsSummoned) return (0, 0);
            if (IsNeutralBoss(target.Type)) return (55, 135);
            if (target.IsHero) return (42, 110);
            int bounty;
            int xp;
            if (target.Type is UnitType.Dragon or UnitType.HiveLeviathan or UnitType.BroodQueen or UnitType.Cerebrate or UnitType.Champion or UnitType.Catapult)
            {
                bounty = 36; xp = 85;
            }
            else if (target.Spec.Tier >= 2 || target.Spec.IsMounted || target.Spec.IsSiege || target.Spec.IsFlying)
            {
                bounty = 20; xp = 52;
            }
            else
            {
                bounty = 10; xp = 28;
            }
            if (target.Faction == FactionId.Neutral) { bounty += 4; xp += 10; }
            return (bounty, xp);
        }

        private void SpawnProjectile(ProjectileKind kind, FactionId faction, Vec2 pos, int targetUnitId, int targetBuildingId,
            Vec2 fallback, float speed, float amount, bool appliesSlow = false, int shooterUnitId = -1, float splashRadius = 0f, float buildingDamageMult = 1.0f, bool? forceArcaneScale = null, bool allowOnHitSplash = true)
        {
            float amt = amount;
            if (forceArcaneScale == true)
            {
                amt *= 1f + GetFaction(faction).ArcaneUpgradeLevel * 0.25f;
            }
            else if (forceArcaneScale == null && shooterUnitId >= 0)
            {
                var shooterU = GetUnit(shooterUnitId);
                bool isArcaneCaster = shooterU != null && shooterU.Type is UnitType.Acolyte or UnitType.Spellbow or UnitType.Warlock
                    or UnitType.Champion or UnitType.AcidSpitter or UnitType.Cerebrate or UnitType.BroodQueen;
                bool isCasterProj = kind is ProjectileKind.ArcaneBolt or ProjectileKind.FrostBolt or ProjectileKind.AcidGlob or ProjectileKind.SunfireOrb;
                if (isArcaneCaster && isCasterProj)
                    amt *= 1f + GetFaction(faction).ArcaneUpgradeLevel * 0.25f;
            }
            if (kind != ProjectileKind.HealOrb && targetUnitId >= 0)
            {
                var ptu = GetUnit(targetUnitId);
                if (ptu != null && ptu.IsAlive) ptu.PendingIncomingDamage += amt;
            }
            Projectiles.Add(new ProjectileEntity
            {
                Id = _nextId++, Kind = kind, Faction = faction, StartPos = pos, Position = pos,
                TargetUnitId = targetUnitId, TargetBuildingId = targetBuildingId,
                FallbackTarget = fallback, Speed = speed, Amount = amt,
                SplashRadius = splashRadius, BuildingDamageMult = buildingDamageMult,
                AppliesSlow = appliesSlow, ShooterUnitId = shooterUnitId,
                AllowOnHitSplash = allowOnHitSplash
            });
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                var p = Projectiles[i];
                p.LifeRemaining -= dt;
                UnitEntity? tu = p.TargetUnitId >= 0 ? GetUnit(p.TargetUnitId) : null;
                if (p.LifeRemaining <= 0f)
                {
                    if (p.Kind != ProjectileKind.HealOrb && tu != null)
                        tu.PendingIncomingDamage = Math.Max(0f, tu.PendingIncomingDamage - p.Amount);
                    Projectiles.RemoveAt(i);
                    continue;
                }

                Vec2 dest = p.FallbackTarget;
                BuildingEntity? tb = p.TargetBuildingId >= 0 ? GetBuilding(p.TargetBuildingId) : null;
                if (tu != null && tu.IsAlive && !tu.IsHiddenInside) dest = tu.Position;
                else if (tb != null && tb.IsAlive) dest = tb.Center;

                Vec2 to = dest - p.Position;
                float dist = to.Length();
                float step = p.Speed * dt;
                if (dist <= step + 8f)
                {
                    if (p.Kind != ProjectileKind.HealOrb && tu != null)
                        tu.PendingIncomingDamage = Math.Max(0f, tu.PendingIncomingDamage - p.Amount);
                    if (p.Kind == ProjectileKind.HealOrb)
                    {
                        if (tu != null && tu.IsAlive && !tu.IsHiddenInside)
                        {
                            tu.Hp = Math.Min(tu.MaxHp, tu.Hp + p.Amount);
                            tu.HealFlashTimer = 0.45f;
                            Events.Add(new SimEvent(SimEventKind.Heal, tu.Position, p.Faction, p.Amount, $"+{(int)p.Amount}"));
                        }
                    }
                    else
                    {
                        bool aimedAtBuilding = p.TargetBuildingId >= 0;
                        bool aimedAtUnit = p.TargetUnitId >= 0;
                        bool isAttackGround = !aimedAtUnit && !aimedAtBuilding;
                        if (tu != null && tu.IsAlive && !tu.IsHiddenInside) ApplyDamageToUnit(tu, p.Amount, p.Faction, p.AppliesSlow, p.ShooterUnitId, allowOnHitSplash: p.AllowOnHitSplash);
                        else if (tb != null && tb.IsAlive) ApplyDamageToBuilding(tb, p.Amount, p.Faction);

                        if (p.Kind == ProjectileKind.DragonFire && p.SplashRadius > 1f)
                        {
                            DamageEnemiesInRadius(p.Faction, dest, p.SplashRadius, p.Amount * (aimedAtBuilding ? 0.30f : 0.55f), applySlow: false, hitsAir: true, excludeUnitId: tu?.Id ?? -1, attackerUnitId: p.ShooterUnitId);
                            Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, dest, p.Faction, p.SplashRadius, "FIREBREATH"));
                        }
                        else if (p.Kind == ProjectileKind.SunfireOrb)
                        {
                            var sShooter = p.ShooterUnitId >= 0 ? GetUnit(p.ShooterUnitId) : null;
                            bool sunHitsAir = sShooter == null || !sShooter.Spec.IsSiege;
                            if (p.SplashRadius > 1f)
                                DamageEnemiesInRadius(p.Faction, dest, p.SplashRadius, p.Amount * (aimedAtBuilding ? 0.25f : 0.60f), applySlow: false, hitsAir: sunHitsAir, excludeUnitId: tu?.Id ?? -1, attackerUnitId: p.ShooterUnitId);
                            Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, dest, p.Faction, p.SplashRadius, "SUNFIRE_HIT"));
                        }
                        else if (p.Kind == ProjectileKind.Boulder)
                        {
                            // Reduce splash multiplier when aimed at a building (even if building died mid-flight!); preserve strong Attack-Ground splash!
                            if (p.SplashRadius > 1f)
                                DamageEnemiesInRadius(p.Faction, dest, p.SplashRadius, p.Amount * (aimedAtBuilding ? 0.28f : (aimedAtUnit ? 0.62f : 0.72f)), applySlow: false, hitsAir: false, excludeUnitId: tu?.Id ?? -1, attackerUnitId: p.ShooterUnitId);
                            Events.Add(new SimEvent(SimEventKind.AttackRanged, dest, p.Faction, 2.0f, "BOULDER_HIT"));
                        }
                        else if (p.Kind == ProjectileKind.ChainLightning)
                        {
                            // Chain to up to 2 nearby enemies within 115px for 65% damage each
                            var chainTargets = FindHostilesInRadius(p.Faction, dest, Math.Max(95f, p.SplashRadius), 3);
                            Vec2 prevPt = dest;
                            int jumped = 0;
                            for (int ci = 0; ci < chainTargets.Count && jumped < 2; ci++)
                            {
                                var ct = chainTargets[ci];
                                if (tu != null && ct.Id == tu.Id) continue;
                                ApplyDamageToUnit(ct, p.Amount * 0.65f, p.Faction, applySlow: p.AppliesSlow, p.ShooterUnitId, allowOnHitSplash: false);
                                string arcMeta = string.Format(CultureInfo.InvariantCulture, "LIGHTNING|{0:F0}|{1:F0}|{2:F0}|{3:F0}", prevPt.X, prevPt.Y, ct.Position.X, ct.Position.Y);
                                Events.Add(new SimEvent(SimEventKind.AttackMagic, prevPt, p.Faction, 1.0f, arcMeta));
                                prevPt = ct.Position;
                                jumped++;
                            }
                            if (jumped == 0)
                                Events.Add(new SimEvent(SimEventKind.AttackMagic, dest, p.Faction, 0.8f, "LIGHTNING"));
                        }
                        else if (p.Kind == ProjectileKind.SiegeBolt)
                        {
                            if (p.SplashRadius > 1f)
                                DamageEnemiesInRadius(p.Faction, dest, p.SplashRadius, p.Amount * (aimedAtUnit ? 0.45f : (aimedAtBuilding ? 0.22f : 0.55f)), applySlow: false, hitsAir: false, excludeUnitId: tu?.Id ?? -1, attackerUnitId: p.ShooterUnitId);
                            Events.Add(new SimEvent(SimEventKind.AttackRanged, dest, p.Faction, aimedAtBuilding ? 1.5f : 1.0f, "SIEGE_HIT"));
                        }
                        else if (p.Kind == ProjectileKind.AcidGlob)
                        {
                            var shooter = p.ShooterUnitId >= 0 ? GetUnit(p.ShooterUnitId) : null;
                            bool acidHitsAir = shooter == null || (shooter.Type != UnitType.SporeLurker && shooter.Type != UnitType.Broodlord);
                            if (p.SplashRadius > 1f)
                                DamageEnemiesInRadius(p.Faction, dest, p.SplashRadius, p.Amount * (aimedAtBuilding ? 0.28f : (aimedAtUnit ? 0.50f : 0.65f)), applySlow: true, hitsAir: acidHitsAir, excludeUnitId: tu?.Id ?? -1, attackerUnitId: p.ShooterUnitId);
                            if (shooter != null && shooter.IsAlive && shooter.Type == UnitType.Broodlord)
                                TrySpawnBroodlordScytheling(shooter, dest);
                            Events.Add(new SimEvent(SimEventKind.AttackMagic, dest, p.Faction, p.SplashRadius, "ACID_HIT"));
                        }
                        else if (p.Kind == ProjectileKind.CannonBall)
                        {
                            if (p.SplashRadius > 1f)
                                DamageEnemiesInRadius(p.Faction, dest, p.SplashRadius, p.Amount * (aimedAtBuilding ? 0.28f : (aimedAtUnit ? 0.58f : 0.70f)), applySlow: false, hitsAir: false, excludeUnitId: tu?.Id ?? -1, attackerUnitId: p.ShooterUnitId);
                            Events.Add(new SimEvent(SimEventKind.AttackRanged, dest, p.Faction, 2.0f, "BOULDER_HIT"));
                        }
                        else if (p.Kind == ProjectileKind.BioPlasma)
                        {
                            var bShooter = p.ShooterUnitId >= 0 ? GetUnit(p.ShooterUnitId) : null;
                            bool bioHitsAir = bShooter == null || !bShooter.Spec.IsSiege;
                            if (p.SplashRadius > 1f)
                                DamageEnemiesInRadius(p.Faction, dest, p.SplashRadius, p.Amount * 0.52f, applySlow: false, hitsAir: bioHitsAir, excludeUnitId: tu?.Id ?? -1, attackerUnitId: p.ShooterUnitId);
                            Events.Add(new SimEvent(SimEventKind.AttackMagic, dest, p.Faction, p.SplashRadius, "ACID_HIT"));
                        }
                        else if (p.Kind == ProjectileKind.BioGlaive)
                        {
                            var bTargets = FindHostilesInRadius(p.Faction, dest, Math.Max(95f, p.SplashRadius), 3);
                            Vec2 prevPt = dest;
                            int bounced = 0;
                            for (int bi = 0; bi < bTargets.Count && bounced < 2; bi++)
                            {
                                var bt = bTargets[bi];
                                if (tu != null && bt.Id == tu.Id) continue;
                                ApplyDamageToUnit(bt, p.Amount * 0.60f, p.Faction, applySlow: p.AppliesSlow, p.ShooterUnitId, allowOnHitSplash: false);
                                string bgMeta = string.Format(CultureInfo.InvariantCulture, "BIOGLAIVE|{0:F0}|{1:F0}|{2:F0}|{3:F0}", prevPt.X, prevPt.Y, bt.Position.X, bt.Position.Y);
                                Events.Add(new SimEvent(SimEventKind.AttackMagic, prevPt, p.Faction, 0.8f, bgMeta));
                                prevPt = bt.Position;
                                bounced++;
                            }
                            Events.Add(new SimEvent(SimEventKind.AttackMagic, dest, p.Faction, 0.8f, "ACID_HIT"));
                        }
                        else if (p.Kind == ProjectileKind.FrostBolt)
                        {
                            if (p.SplashRadius > 1f)
                                DamageEnemiesInRadius(p.Faction, dest, p.SplashRadius, p.Amount * 0.45f, applySlow: p.AppliesSlow, hitsAir: true, excludeUnitId: tu?.Id ?? -1, attackerUnitId: p.ShooterUnitId);
                            Events.Add(new SimEvent(SimEventKind.AttackMagic, dest, p.Faction, 0.8f, "FROST_HIT"));
                        }
                        else if (p.Kind == ProjectileKind.ArcaneBolt)
                            Events.Add(new SimEvent(SimEventKind.AttackMagic, dest, p.Faction, 0.8f, "ARCANE_HIT"));
                        else if (p.Kind == ProjectileKind.Arrow)
                            Events.Add(new SimEvent(SimEventKind.AttackRanged, dest, p.Faction, 0.5f, "ARROW_HIT"));

                        // True Attack-Ground siege bombardment (never mid-flight destroyed unit/building shots!) splashes hostile buildings!
                        if (isAttackGround && p.SplashRadius > 1f
                            && p.Kind is ProjectileKind.Boulder or ProjectileKind.SiegeBolt or ProjectileKind.DragonFire
                                or ProjectileKind.BioPlasma or ProjectileKind.AcidGlob or ProjectileKind.CannonBall or ProjectileKind.SunfireOrb)
                        {
                            float bSplashDmg = p.Amount * 0.65f * Math.Max(1f, p.BuildingDamageMult);
                            for (int bi = 0; bi < Buildings.Count; bi++)
                            {
                                var bd = Buildings[bi];
                                if (!bd.IsAlive || !AreHostile(p.Faction, bd.Faction)) continue;
                                if (DistanceToBuildingFootprint(dest, bd) <= p.SplashRadius + 12f)
                                    ApplyDamageToBuilding(bd, bSplashDmg, p.Faction);
                            }
                        }
                    }
                    Projectiles.RemoveAt(i);
                }
                else
                {
                    Vec2 dir = to / dist;
                    p.Velocity = dir * p.Speed;
                    p.Position += p.Velocity * dt;
                }
            }
        }

        private static int SepCellKey(int cx, int cy) => (cx * 73856093) ^ (cy * 19349663);

        private void RebuildUnitSpatialGrid()
        {
            const float cellSize = 64f;
            foreach (var kv in _sepBuckets) { kv.Value.Clear(); _sepPool.Add(kv.Value); }
            _sepBuckets.Clear();

            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.IsBurrowed) continue;
                int key = SepCellKey((int)MathF.Floor(u.Position.X / cellSize), (int)MathF.Floor(u.Position.Y / cellSize));
                if (!_sepBuckets.TryGetValue(key, out var list))
                {
                    if (_sepPool.Count > 0) { list = _sepPool[^1]; _sepPool.RemoveAt(_sepPool.Count - 1); }
                    else list = new List<int>(8);
                    _sepBuckets[key] = list;
                }
                list.Add(i);
            }
        }

        private void ApplySoftSeparation(float dt)
        {
            const float cellSize = 64f;
            RebuildUnitSpatialGrid();

            for (int i = 0; i < Units.Count; i++)
            {
                var a = Units[i];
                if (!a.IsAlive || a.IsHiddenInside || a.IsBurrowed) continue;
                bool aFly = a.Spec.IsFlying;
                float ra = a.Spec.Radius;
                int cx = (int)MathF.Floor(a.Position.X / cellSize);
                int cy = (int)MathF.Floor(a.Position.Y / cellSize);
                Vec2 push = Vec2.Zero;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (!_sepBuckets.TryGetValue(SepCellKey(cx + dx, cy + dy), out var bucket)) continue;
                        for (int k = 0; k < bucket.Count; k++)
                        {
                            int j = bucket[k];
                            if (i == j) continue;
                            var b = Units[j];
                            if (b.Spec.IsFlying != aFly) continue;
                            float minDist = ra + b.Spec.Radius + 2f;
                            Vec2 diff = a.Position - b.Position;
                            float d2 = diff.LengthSquared();
                            if (d2 < minDist * minDist)
                            {
                                if (d2 <= 0.01f)
                                {
                                    // Deterministic tiebreak nudge so units spawned on identical coords never stay permanently glued
                                    float ang = ((a.Id * 73 + b.Id * 31) % 360) * (MathF.PI / 180f);
                                    push += new Vec2(MathF.Cos(ang), MathF.Sin(ang)) * (minDist * 3.2f);
                                }
                                else
                                {
                                    float d = MathF.Sqrt(d2);
                                    float nx = diff.X / d, ny = diff.Y / d;
                                    float overlap = (minDist - d) * 3.2f;
                                    push += new Vec2(nx * overlap, ny * overlap);
                                    // Consistent right-hand lane-slide for head-on pairs (avoids double-negation!) + deterministic Id tiebreak vs stationary units
                                    bool bStationary = b.Velocity.LengthSquared() < 16f;
                                    if (a.Velocity.LengthSquared() > 25f && (bStationary || (a.Velocity.X * b.Velocity.X + a.Velocity.Y * b.Velocity.Y) < 0f))
                                    {
                                        float sideSign = bStationary ? (a.Id < b.Id ? 1f : -1f) : 1f;
                                        push += new Vec2(-ny * sideSign, nx * sideSign) * (overlap * 0.65f);
                                    }
                                }
                            }
                        }
                    }
                }
                float pLen = push.Length();
                if (pLen > 0.3f)
                {
                    bool enteringDojoNear = a.State == UnitState.EnteringTraining && a.TrainingBuildingId >= 0
                        && GetBuilding(a.TrainingBuildingId) is { IsAlive: true } dtb
                        && DistanceToBuildingFootprint(a.Position, dtb) <= 96f;
                    bool stationaryCombat = a.State == UnitState.Combat && a.Velocity.LengthSquared() < 16f;
                    float heavyWeight = (a.HoldManualPosition || stationaryCombat || a.Spec.IsSiege || enteringDojoNear
                        || a.Type is UnitType.HiveLeviathan or UnitType.Ravager or UnitType.Dragon) ? 0.28f : 1.0f;
                    if (pLen > 55f) push = push * (55f / pLen);
                    Vec2 next = a.Position + push * (dt * heavyWeight);
                    a.Position = aFly
                        ? new Vec2(Math.Clamp(next.X, 24f, Map.WorldWidth - 24f), Math.Clamp(next.Y, 24f, Map.WorldHeight - 24f))
                        : ClampWalkable(a.Position, next);
                }
            }
        }

        private void MoveAlongPath(UnitEntity u, Vec2 destination, float dt)
        {
            bool wpBlocked = false;
            if (!u.Spec.IsFlying && u.PathIndex < u.Path.Count)
            {
                Int2 wpt = Map.WorldToTile(u.Path[u.PathIndex]);
                if (!Map.IsWalkable(wpt.X, wpt.Y)) wpBlocked = true;
            }
            bool goalShifted = Vec2.Distance(u.MoveGoal, destination) > WorldMap.TileSize * 1.4f;
            if (goalShifted && u.Path.Count > 0 && u.PathIndex < u.Path.Count && !wpBlocked
                && u.State is UnitState.ReturningResource or UnitState.Building or UnitState.EnteringTraining)
            {
                BuildingEntity? perimB = u.State == UnitState.EnteringTraining
                    ? GetBuilding(u.TrainingBuildingId)
                    : (u.State == UnitState.Building ? GetBuilding(u.TargetBuildingId) : FindNearestDropOff(u.Faction, u.Position, u.CarriedResourceKind));
                if (perimB != null && perimB.IsAlive && DistanceToBuildingFootprint(u.MoveGoal, perimB) <= WorldMap.TileSize * 1.6f)
                    goalShifted = false;
            }
            bool cachedUnreachable = !u.Spec.IsFlying && u.Path.Count > 0 && !IsPathReachable(u.Position, u.MoveGoal, u.Path);
            bool needRepath;
            if (cachedUnreachable && !goalShifted && u.RepathTimer > 0f)
                needRepath = false;
            else
                needRepath = u.Path.Count == 0 || u.PathIndex >= u.Path.Count || wpBlocked || (u.RepathTimer <= 0f && goalShifted);
            if (needRepath) AssignPath(u, destination);
            if (u.PathIndex < u.Path.Count)
            {
                Vec2 wp = u.Path[u.PathIndex];
                float distWp = Vec2.Distance(u.Position, wp);
                bool passedWp = distWp < 22f;
                if (!passedWp && u.PathIndex + 1 < u.Path.Count && distWp < WorldMap.TileSize * 0.85f)
                {
                    Vec2 nextWp = u.Path[u.PathIndex + 1];
                    Vec2 seg = nextWp - wp;
                    Vec2 rel = u.Position - wp;
                    if (rel.X * seg.X + rel.Y * seg.Y > 0f)
                    {
                        if (u.Spec.IsFlying || Map.HasWalkableLineOfSight(u.Position, nextWp))
                            passedWp = true;
                    }
                }
                if (passedWp)
                {
                    u.PathIndex++;
                    if (u.PathIndex < u.Path.Count) wp = u.Path[u.PathIndex];
                }
                MoveDirect(u, wp, dt);
            }
            else if (!u.Spec.IsFlying && !IsPathReachable(u.Position, destination, u.Path))
                u.Velocity = Vec2.Zero;
            else MoveDirect(u, destination, dt);

            float progThreshold = u.StuckRetries > 0 ? 18f : 10f;
            if (Vec2.Distance(u.Position, u.LastProgressPos) < progThreshold)
            {
                u.StuckTimer += dt;
                if (u.StuckTimer > 1.0f)
                {
                    u.StuckTimer = 0f;
                    u.StuckRetries++;
                    if (u.StuckRetries >= 3)
                    {
                        u.StuckRetries = 0;
                        u.Path.Clear();
                        if (u.State == UnitState.Moving && u.ManualMoveTarget.HasValue && Vec2.Distance(u.Position, u.ManualMoveTarget.Value) < 96f)
                        {
                            u.ManualMoveTarget = null;
                            if (!AdvanceWaypointOrPatrol(u)) { u.State = UnitState.Idle; u.Velocity = Vec2.Zero; }
                        }
                        else if (u.State == UnitState.Moving && u.AttackMoveTarget.HasValue && Vec2.Distance(u.Position, u.AttackMoveTarget.Value) < 96f)
                        {
                            u.AttackMoveTarget = null;
                            if (!AdvanceWaypointOrPatrol(u)) { u.State = UnitState.Idle; u.Velocity = Vec2.Zero; }
                        }
                        else if (u.IsWorker && u.State == UnitState.ReturningResource && u.CarriedAmount > 0)
                        {
                            // Never drop cargo to Idle on transient choke block: try an alternate perimeter side or alternate drop-off!
                            var drop = FindNearestDropOff(u.Faction, u.Position, u.CarriedResourceKind, excludeBlockedForWorkerId: u.Id);
                            if (drop != null)
                            {
                                if (!TryAssignReachableBuildingPerimeter(u, drop))
                                {
                                    _workerBlockedBuilding[u.Id] = (drop.Id, ElapsedTime + 12f);
                                    var altDrop = FindNearestDropOff(u.Faction, u.Position, u.CarriedResourceKind, excludeBlockedForWorkerId: u.Id);
                                    if (altDrop != null && altDrop.Id != drop.Id)
                                    {
                                        if (!TryAssignReachableBuildingPerimeter(u, altDrop))
                                            AssignPath(u, NearestPointAroundBuilding(altDrop, u.Position));
                                    }
                                    else
                                        AssignPath(u, NearestPointAroundBuilding(drop, u.Position));
                                }
                                u.RepathTimer = 3.5f;
                            }
                        }
                        else if (u.IsWorker && u.State == UnitState.Building)
                        {
                            var tb = GetBuilding(u.TargetBuildingId);
                            if (tb != null && tb.IsAlive && TryAssignReachableBuildingPerimeter(u, tb))
                            {
                                u.RepathTimer = 3.5f;
                            }
                            else
                            {
                                if (tb != null) _workerBlockedBuilding[u.Id] = (tb.Id, ElapsedTime + 12f);
                                u.TargetBuildingId = -1;
                                u.State = UnitState.Idle;
                                u.Velocity = Vec2.Zero;
                            }
                        }
                        else if (u.IsWorker && u.State == UnitState.Gathering)
                        {
                            if (u.TargetTile.HasValue) _workerBlockedTile[u.Id] = (u.TargetTile.Value, ElapsedTime + 12f);
                            u.TargetTile = null;
                            u.State = UnitState.Idle;
                            u.Velocity = Vec2.Zero;
                        }
                        else if (u.State == UnitState.EnteringTraining)
                        {
                            var tb = GetBuilding(u.TrainingBuildingId);
                            if (tb != null && tb.IsAlive && DistanceToBuildingFootprint(u.Position, tb) <= 160f)
                            {
                                PromoteDojoTraineeToInsideOrder(tb, u);
                            }
                            else if (tb != null && tb.IsAlive && TryAssignReachableBuildingPerimeter(u, tb))
                            {
                                u.RepathTimer = 3.5f;
                            }
                            else
                            {
                                AssignPath(u, destination);
                                if (!u.Spec.IsFlying && !IsPathReachable(u.Position, destination, u.Path))
                                {
                                    // Genuinely unreachable across an obstacle: refund dojo cost cleanly instead of stranding unit
                                    CancelPendingDojoIfEntering(u);
                                    u.State = UnitState.Idle;
                                    u.Velocity = Vec2.Zero;
                                }
                            }
                        }
                        else
                        {
                            AssignPath(u, destination);
                            if (!u.Spec.IsFlying && !IsPathReachable(u.Position, destination, u.Path))
                            {
                                // Unreachable destination: release move & combat target orders instead of stalling forever
                                u.ManualMoveTarget = null;
                                u.AttackMoveTarget = null;
                                u.AttackGroundTarget = null;
                                u.TargetUnitId = -1;
                                u.TargetBuildingId = -1;
                                if (!AdvanceWaypointOrPatrol(u))
                                {
                                    u.State = UnitState.Idle;
                                    u.Velocity = Vec2.Zero;
                                }
                            }
                        }
                    }
                    else
                    {
                        AssignPath(u, destination);
                        float minDetourDist = u.State == UnitState.Combat ? (GetEffectiveUnitRange(u) + 18f) : 72f;
                        if (!u.Spec.IsFlying && u.Path.Count > 0 && Vec2.Distance(u.Position, destination) > minDetourDist)
                        {
                            // Inject a short perpendicular detour waypoint along local path tangent (validated by walkable LOS!)
                            Vec2 localTarget = u.PathIndex < u.Path.Count ? u.Path[u.PathIndex] : destination;
                            Vec2 dir = localTarget - u.Position;
                            float dLen = dir.Length();
                            if (dLen < 4f) { dir = destination - u.Position; dLen = dir.Length(); }
                            if (dLen > 1f)
                            {
                                float sign = ((u.Id + u.StuckRetries) & 1) == 0 ? 1f : -1f;
                                Vec2 perp = new Vec2(-dir.Y / dLen, dir.X / dLen) * (sign * WorldMap.TileSize * 0.88f);
                                Vec2 detour = ClampWalkable(u.Position, u.Position + perp);
                                if (Vec2.Distance(detour, u.Position) > 8f && Map.HasWalkableLineOfSight(u.Position, detour))
                                {
                                    u.Path.Insert(Math.Min(u.PathIndex, u.Path.Count), detour);
                                }
                            }
                        }
                    }
                }
            }
            else { u.StuckTimer = 0f; u.StuckRetries = 0; u.LastProgressPos = u.Position; }
        }

        private readonly List<Vec2> _perimScratchPath = new(64);
        private float _survivalUnstickTimer = 2.0f;

        private bool TryAssignReachableBuildingPerimeter(UnitEntity u, BuildingEntity b)
        {
            int x0 = b.TileOrigin.X - 1, y0 = b.TileOrigin.Y - 1;
            int x1 = b.TileOrigin.X + b.WidthTiles, y1 = b.TileOrigin.Y + b.HeightTiles;
            float minShiftSq = (WorldMap.TileSize * 0.75f) * (WorldMap.TileSize * 0.75f);
            bool hasFailedGoal = u.MoveGoal != Vec2.Zero;

            for (int pass = 0; pass < 2; pass++)
            {
                bool skipFailedSide = pass == 0 && hasFailedGoal;
                for (int ty = y0; ty <= y1; ty++)
                {
                    for (int tx = x0; tx <= x1; tx++)
                    {
                        if (tx > x0 && tx < x1 && ty > y0 && ty < y1) continue; // interior footprint
                        if (!Map.IsWalkable(tx, ty)) continue;
                        Vec2 cand = Map.TileToWorldCenter(tx, ty);
                        if (skipFailedSide && Vec2.DistanceSquared(cand, u.MoveGoal) < minShiftSq) continue;
                        _perimScratchPath.Clear();
                        Map.FindPathInto(u.Position, cand, _perimScratchPath);
                        if (IsPathReachable(u.Position, cand, _perimScratchPath))
                        {
                            u.Path.Clear();
                            for (int pi = 0; pi < _perimScratchPath.Count; pi++) u.Path.Add(_perimScratchPath[pi]);
                            u.PathIndex = 0;
                            u.MoveGoal = cand;
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        private void MoveDirect(UnitEntity u, Vec2 target, float dt)
        {
            if (u.IsBurrowed) { u.Velocity = Vec2.Zero; return; }
            Vec2 diff = target - u.Position;
            float dist = diff.Length();
            if (dist < 1f) { u.Velocity = Vec2.Zero; return; }
            float bardingMult = u.Spec.IsMounted ? (1f + GetFaction(u.Faction).WarBardingLevel * 0.15f) : 1f;
            float bloodlustSpd = (u.Type == UnitType.Berserker && u.HpRatio < 0.55f) ? 1.18f : 1f;
            float docSpd = (GetFaction(u.Faction).Doctrine == CommanderDoctrine.SwarmSurge && u.Type is UnitType.Scytheling or UnitType.BileBomber) ? 1.12f : 1f;
            float talentSpd = u.TalentTier1 == HeroTalent.ArcaneSwiftness ? 1.15f : 1f;
            float creepMult = u.OnCreep ? 1.18f : 1f;
            float speed = u.Spec.MoveSpeed
                * (u.Faction == FactionId.Player ? PlayerSpeedMult : 1f)
                * bardingMult
                * bloodlustSpd
                * docSpd
                * talentSpd
                * creepMult
                * (u.ActiveSquadAura == LieutenantArchetype.StormriderCaptain
                    ? 1.16f
                    : ((u.ActiveSquadAura == LieutenantArchetype.VanguardCaptain || u.ActiveSquadAura == LieutenantArchetype.GrandChampionOfficer || u.HasLieutenantAura) ? GameCatalog.LieutenantAuraSpeedMult : 1f))
                * (1f + u.CountRelic(RelicKind.BannerOfHaste) * 0.18f + (u.HasRelic(RelicKind.BootsOfSwiftness) ? 0.28f : 0f))
                * (u.BuffTimer > 0f ? 1.18f : 1f)
                * (u.WarcallerAuraTimer > 0f ? 1.10f : 1f)
                * (u.SlowTimer > 0f ? 0.62f : 1f);
            Vec2 dir = diff / dist;
            Vec2 prevPos = u.Position;
            u.FacingAngle = MathF.Atan2(dir.Y, dir.X);
            Vec2 nextPos = u.Position + dir * Math.Min(dist, speed * dt);
            u.Position = u.Spec.IsFlying
                ? new Vec2(Math.Clamp(nextPos.X, 24f, Map.WorldWidth - 24f), Math.Clamp(nextPos.Y, 24f, Map.WorldHeight - 24f))
                : ClampWalkable(u.Position, nextPos);
            // Report actual displacement velocity so blocked units don't run in place!
            u.Velocity = dt > 0.0001f ? (u.Position - prevPos) * (1f / dt) : Vec2.Zero;
        }

        private Vec2 ClampWalkable(Vec2 current, Vec2 candidate)
        {
            float cx = Math.Clamp(candidate.X, 24f, Map.WorldWidth - 24f);
            float cy = Math.Clamp(candidate.Y, 24f, Map.WorldHeight - 24f);
            Int2 tile = Map.WorldToTile(new Vec2(cx, cy));
            if (Map.IsWalkable(tile.X, tile.Y)) return new Vec2(cx, cy);
            if (Map.IsWalkable(Map.WorldToTile(new Vec2(cx, current.Y)).X, Map.WorldToTile(new Vec2(cx, current.Y)).Y)) return new Vec2(cx, current.Y);
            if (Map.IsWalkable(Map.WorldToTile(new Vec2(current.X, cy)).X, Map.WorldToTile(new Vec2(current.X, cy)).Y)) return new Vec2(current.X, cy);
            return current;
        }

        private bool IsPathReachable(Vec2 from, Vec2 dest, List<Vec2> path)
        {
            if (path.Count == 0) return false;
            Int2 endTile = Map.WorldToTile(path[path.Count - 1]);
            if (path.Count == 1 && !Map.IsWalkable(endTile.X, endTile.Y)) return false;
            if (Vec2.Distance(from, dest) > WorldMap.TileSize * 3.5f
                && Vec2.Distance(path[path.Count - 1], dest) > WorldMap.TileSize * 3.5f)
                return false;
            return true;
        }

        private int CountWorkersAndQueued(FactionId faction)
        {
            int c = CountActiveGatherWorkers(faction);
            for (int i = 0; i < Buildings.Count; i++)
            {
                var kb = Buildings[i];
                if (!kb.IsAlive || kb.Faction != faction || kb.Type is not (BuildingType.Keep or BuildingType.Overhive)) continue;
                for (int q = 0; q < kb.TrainQueue.Count; q++)
                    if (kb.TrainQueue[q] is UnitType.Peasant or UnitType.Drone) c++;
            }
            return c;
        }

        private bool TryCombatAutoSupportAndSkills(UnitEntity u, UnitEntity hostile)
        {
            bool aiSkillGated = !DisableEnemyAi && u.Faction == FactionId.Enemy && Difficulty == SkirmishDifficulty.Squire;
            if (u.CanHeal && TryHealAlly(u)) return true;
            if (!aiSkillGated && u.Type == UnitType.Acolyte && !u.IsHero && !u.IsCommander && u.AutoCastEnabled && u.SpecialSkill2Cooldown <= 0f)
            {
                for (int ai = 0; ai < Units.Count; ai++)
                {
                    var a = Units[ai];
                    if (a.IsAlive && !a.IsHiddenInside && a.Faction == u.Faction && a.HpRatio < 0.75f && !a.IsShielded && Vec2.DistanceSquared(u.Position, a.Position) <= 185f * 185f)
                    {
                        CastUnitSpecial2(u.Id);
                        break;
                    }
                }
            }
            bool allowAutoCast = u.AutoCastEnabled;
            if (!aiSkillGated && allowAutoCast)
            {
                float hDist = Vec2.Distance(u.Position, hostile.Position);
                if (u.IsHero)
                {
                    if (u.HeroLevel >= 6 && u.HeroUltCooldown <= 0f && IsHeroUltInRange(u, hostile, hDist) && ShouldAutoCastHeroUltimate(u, hostile))
                        CastHeroUltimate(u.Id);
                    else if (u.HeroSkillCooldown <= 0f && IsHeroSkillInRange(u, hostile, hDist))
                        CastHeroSkill(u.Id);
                    if (u.IsCommander) TryAutoCastSpecialistSkill(u, hostile, hDist);
                }
                else
                {
                    TryAutoCastSpecialistSkill(u, hostile, hDist);
                }
            }
            return false;
        }

        private static bool IsHeroSkillInRange(UnitEntity hero, UnitEntity target, float dist)
        {
            bool flying = target.Spec.IsFlying;
            return hero.HeroLineage switch
            {
                HeroLineage.Warlord => !flying && dist <= 112f,
                HeroLineage.ApexBehemoth => !flying && dist <= 126f,
                HeroLineage.Archmage => dist <= 200f,
                HeroLineage.ElderCerebrate => dist <= 200f,
                HeroLineage.Shadowstalker => dist <= 235f,
                HeroLineage.VenomMatriarch => dist <= 255f,
                HeroLineage.BroodSovereign => dist <= 265f,
                HeroLineage.FolkSovereign => dist <= 220f,
                _ => dist <= 185f
            };
        }

        private static bool IsHeroUltInRange(UnitEntity hero, UnitEntity target, float dist)
        {
            // Match each Ultimate's true cast/summon radius so ranged Heroes auto-cast at their own attack range!
            return hero.HeroLineage switch
            {
                HeroLineage.Warlord or HeroLineage.ApexBehemoth => dist <= 220f,
                HeroLineage.Shadowstalker => dist <= 295f,
                HeroLineage.Archmage => dist <= 205f,
                HeroLineage.VenomMatriarch => dist <= 195f,
                HeroLineage.BroodSovereign => dist <= 305f,
                HeroLineage.ElderCerebrate or HeroLineage.FolkSovereign => dist <= 240f,
                _ => IsHeroSkillInRange(hero, target, dist)
            };
        }

        private bool ShouldAutoCastHeroUltimate(UnitEntity hero, UnitEntity hostile)
        {
            float evalR = MathF.Max(195f, hero.Spec.AttackRange + 40f);
            float evalR2 = evalR * evalR;
            int closeFoes = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var foe = Units[i];
                if (foe.IsAlive && !foe.IsHiddenInside && AreHostile(hero.Faction, foe.Faction)
                    && IsUnitDetected(foe, hero.Faction)
                    && Vec2.DistanceSquared(hero.Position, foe.Position) <= evalR2)
                {
                    closeFoes++;
                    if (closeFoes >= 3) break;
                }
            }
            if (hero.HeroLineage is HeroLineage.Warlord or HeroLineage.ApexBehemoth)
                return hero.HpRatio < 0.68f || closeFoes >= 3 || (closeFoes >= 2 && hero.HpRatio < 0.85f);
            return closeFoes >= 2 || hero.HpRatio < 0.55f || hostile.IsHero || IsNeutralBoss(hostile.Type);
        }

        private void TryAutoCastSpecialistSkill(UnitEntity u, UnitEntity hostile, float hDist)
        {
            bool flying = hostile.Spec.IsFlying;
            if (u.IsCommander)
            {
                // Commanders replace base skills with Warhorn/Hive Pulse (Special1) & War Banner/Hive Call (Special2) — never fall through!
                if (hDist <= 220f && u.SpecialSkill1Cooldown <= 0f) CastUnitSpecial1(u.Id);
                else if (hDist <= 230f && u.SpecialSkill2Cooldown <= 0f && (u.HpRatio < 0.85f || FindHostilesInRadius(u.Faction, u.Position, 230f, 2).Count >= 2))
                    CastUnitSpecial2(u.Id);
                return;
            }
            if (u.Type == UnitType.Champion && hDist <= 185f)
            {
                if (u.SpecialSkill2Cooldown <= 0f && (u.HpRatio < 0.85f || FindHostilesInRadius(u.Faction, u.Position, 225f, 3).Count >= 3)) CastUnitSpecial2(u.Id);
                else if (u.SpecialSkill1Cooldown <= 0f && !flying && hDist <= 118f) CastUnitSpecial1(u.Id);
            }
            else if (u.Type == UnitType.Templar && !flying && hDist <= 95f && u.SpecialSkill1Cooldown <= 0f) CastUnitSpecial1(u.Id);
            else if (u.Type == UnitType.Acolyte && hDist <= 190f && u.SpecialSkill1Cooldown <= 0f) CastUnitSpecial1(u.Id);
            else if (u.Type == UnitType.Warlock)
            {
                if (u.SpecialSkill2Cooldown <= 0f && hDist <= 115f) CastUnitSpecial2(u.Id);
                else if (u.SpecialSkill1Cooldown <= 0f && hDist <= 210f) CastUnitSpecial1(u.Id);
            }
            else if (u.Type == UnitType.Cerebrate)
            {
                if (u.SpecialSkill2Cooldown <= 0f && hDist <= 220f) CastUnitSpecial2(u.Id);
                else if (u.SpecialSkill1Cooldown <= 0f && hDist <= 112f) CastUnitSpecial1(u.Id);
            }
            else if (u.Type == UnitType.BroodQueen)
            {
                bool castTransfuse = false;
                if (u.SpecialSkill1Cooldown <= 0f)
                {
                    bool needHeal = false;
                    float r2 = 240f * 240f;
                    for (int bi = 0; bi < Units.Count; bi++)
                    {
                        var a = Units[bi];
                        if (a.IsAlive && !a.IsHiddenInside && a.Faction == u.Faction && a.HpRatio < 0.85f && Vec2.DistanceSquared(u.Position, a.Position) <= r2)
                        { needHeal = true; break; }
                    }
                    if (!needHeal)
                    {
                        for (int bi = 0; bi < Buildings.Count; bi++)
                        {
                            var hb = Buildings[bi];
                            if (hb.IsAlive && hb.IsConstructed && hb.Faction == u.Faction && hb.Spec.IsOrganic && hb.HpRatio < 0.85f && Vec2.DistanceSquared(u.Position, hb.Center) <= r2)
                            { needHeal = true; break; }
                        }
                    }
                    if (needHeal) castTransfuse = CastUnitSpecial1(u.Id);
                }
                if (!castTransfuse && u.SpecialSkill2Cooldown <= 0f)
                {
                    bool needLarva = false;
                    for (int bi = 0; bi < Buildings.Count; bi++)
                    {
                        var ov = Buildings[bi];
                        if (ov.IsAlive && ov.IsConstructed && ov.Faction == u.Faction && ov.Type == BuildingType.Overhive && ov.LarvaCharges <= 2)
                        { needLarva = true; break; }
                    }
                    if (needLarva) CastUnitSpecial2(u.Id);
                }
            }
            else if (u.Type == UnitType.HiveLeviathan && !flying && hDist <= 118f && u.SpecialSkill1Cooldown <= 0f)
                CastUnitSpecial1(u.Id);
        }

        private void AssignPath(UnitEntity u, Vec2 destination)
        {
            u.MoveGoal = destination; u.Path.Clear();
            if (u.Spec.IsFlying)
                u.Path.Add(new Vec2(Math.Clamp(destination.X, 24f, Map.WorldWidth - 24f), Math.Clamp(destination.Y, 24f, Map.WorldHeight - 24f)));
            else
                Map.FindPathInto(u.Position, destination, u.Path);
            u.PathIndex = 0;
            u.RepathTimer = (!u.Spec.IsFlying && !IsPathReachable(u.Position, destination, u.Path)) ? 1.25f : 0.75f;
        }

        private void RebalanceWorkerDuties(FactionId faction)
        {
            FactionState fs = GetFaction(faction);
            Vec2 keepAnchor = GetKeep(faction)?.Center ?? Vec2.Zero;
            int mapR = Math.Max(Map.Width, Map.Height);
            bool hasForest = Map.FindNearestResourceTile(keepAnchor, TileKind.Forest, mapR) != null;
            bool hasOre = Map.FindNearestResourceTile(keepAnchor, TileKind.OreVein, mapR) != null;
            bool anyBuildWork = FindBuildingNeedingWork(faction, keepAnchor) != null;
            List<UnitEntity> pool = new();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Faction != faction || !u.IsWorker || u.IsMilitia) continue;
                if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) continue;
                if (u.HoldManualPosition || u.ManualMoveTarget.HasValue) continue;
                pool.Add(u);
            }
            int tTgt = hasForest ? fs.DesiredTimberWorkers : 0;
            int oTgt = hasOre ? fs.DesiredOreWorkers : 0;
            int bTgt = anyBuildWork ? fs.DesiredBuilderWorkers : 0;
            int tCur = 0, oCur = 0, bCur = 0;
            foreach (var u in pool)
            {
                if (!u.ManualDutyOverride)
                {
                    if (!hasForest && u.AssignedDuty == WorkerDuty.GatherTimber && hasOre)
                    { u.AssignedDuty = WorkerDuty.MineOre; u.TargetTile = null; }
                    else if (!hasOre && u.AssignedDuty == WorkerDuty.MineOre && hasForest)
                    { u.AssignedDuty = WorkerDuty.GatherTimber; u.TargetTile = null; }
                }
                if (u.AssignedDuty == WorkerDuty.BuildAndRepair && u.ManualDutyOverride)
                {
                    if (anyBuildWork) bCur++;
                    continue;
                }
                if (u.AssignedDuty == WorkerDuty.GatherTimber) tCur++;
                else if (u.AssignedDuty == WorkerDuty.MineOre) oCur++;
                else if (u.AssignedDuty == WorkerDuty.BuildAndRepair && anyBuildWork) bCur++;
                else u.AssignedDuty = WorkerDuty.Auto;
            }
            bool oreStarved = hasOre && fs.Ore < 120 && fs.Timber > fs.Ore + 350;
            bool criticalOreLock = hasOre && fs.Ore < 50 && fs.Timber >= 120 && pool.Count <= 2;
            foreach (var u in pool)
            {
                if (u.AssignedDuty != WorkerDuty.Auto || u.ManualDutyOverride) continue;
                if (criticalOreLock && oCur == 0) { u.AssignedDuty = WorkerDuty.MineOre; oCur++; }
                else if (bCur < bTgt) { u.AssignedDuty = WorkerDuty.BuildAndRepair; bCur++; }
                else if (oreStarved && oCur < Math.Max(oTgt, 2)) { u.AssignedDuty = WorkerDuty.MineOre; oCur++; }
                else if (tCur < tTgt && oCur < oTgt)
                {
                    if (oCur <= tCur) { u.AssignedDuty = WorkerDuty.MineOre; oCur++; }
                    else { u.AssignedDuty = WorkerDuty.GatherTimber; tCur++; }
                }
                else if (oCur < oTgt) { u.AssignedDuty = WorkerDuty.MineOre; oCur++; }
                else if (tCur < tTgt) { u.AssignedDuty = WorkerDuty.GatherTimber; tCur++; }
                else { u.AssignedDuty = (oreStarved || oCur <= tCur) ? WorkerDuty.MineOre : WorkerDuty.GatherTimber; if (u.AssignedDuty == WorkerDuty.GatherTimber) tCur++; else oCur++; }
            }
            // Escape critical worker-replacement Ore soft-lock: if <=2 workers remain with <50 Ore and >=120 Timber,
            // ensure at least 1 non-manual worker mines Ore so the player can always afford a replacement Peasant/Drone!
            if (criticalOreLock && oCur == 0 && pool.Count > 0)
            {
                var myKeep = GetKeep(faction);
                bool keepCritical = myKeep != null && myKeep.IsAlive && myKeep.HpRatio < 0.35f;
                for (int i = pool.Count - 1; i >= 0; i--)
                {
                    var u = pool[i];
                    if (u.ManualDutyOverride || u.AssignedDuty == WorkerDuty.MineOre) continue;
                    if (u.Type == UnitType.Drone && u.State == UnitState.Building && u.TargetBuildingId >= 0) continue;
                    if (u.AssignedDuty == WorkerDuty.BuildAndRepair && keepCritical) continue;
                    if (u.AssignedDuty == WorkerDuty.GatherTimber) tCur--;
                    else if (u.AssignedDuty == WorkerDuty.BuildAndRepair) bCur--;
                    u.AssignedDuty = WorkerDuty.MineOre;
                    u.TargetTile = null;
                    u.TargetBuildingId = -1;
                    oCur++;
                    break;
                }
            }
            // Shift surplus non-manual Timber workers onto Ore when floating heavy Timber with starved Ore (never breaks ManualDutyOverride or drops Timber to 0)
            if (oreStarved && tCur > 1)
            {
                int maxShift = Math.Min(tCur - 1, Math.Max(1, pool.Count / 3));
                int shifted = 0;
                for (int i = pool.Count - 1; i >= 0 && shifted < maxShift; i--)
                {
                    var u = pool[i];
                    if (u.ManualDutyOverride || u.AssignedDuty != WorkerDuty.GatherTimber) continue;
                    u.AssignedDuty = WorkerDuty.MineOre;
                    u.TargetTile = null;
                    tCur--; oCur++; shifted++;
                }
            }
            for (int i = pool.Count - 1; i >= 0; i--)
            {
                var u = pool[i];
                if (u.ManualDutyOverride) continue;
                if (u.AssignedDuty == WorkerDuty.GatherTimber && tCur > tTgt && oCur < oTgt) { u.AssignedDuty = WorkerDuty.MineOre; u.TargetTile = null; tCur--; oCur++; }
                else if (u.AssignedDuty == WorkerDuty.MineOre && oCur > oTgt && tCur < tTgt && !oreStarved) { u.AssignedDuty = WorkerDuty.GatherTimber; u.TargetTile = null; oCur--; tCur++; }
                else if (u.AssignedDuty == WorkerDuty.BuildAndRepair && bCur > bTgt) { u.AssignedDuty = (oreStarved || tCur > oCur) ? WorkerDuty.MineOre : WorkerDuty.GatherTimber; u.TargetTile = null; bCur--; }
            }
            // Never strand an unfinished foundation when non-manual gatherers exist!
            bool anyUnconstructed = false;
            for (int bi = 0; bi < Buildings.Count; bi++)
            {
                var bd = Buildings[bi];
                if (bd.IsAlive && bd.Faction == faction && !bd.IsConstructed && !(bd.Spec.IsOrganic && bd.IsMorphing)) { anyUnconstructed = true; break; }
            }
            if (anyUnconstructed && bCur < bTgt && pool.Count > 0)
            {
                for (int i = pool.Count - 1; i >= 0 && bCur < bTgt; i--)
                {
                    var u = pool[i];
                    if (u.ManualDutyOverride || u.AssignedDuty == WorkerDuty.BuildAndRepair) continue;
                    if (u.AssignedDuty == WorkerDuty.GatherTimber && (tCur > 1 || (bCur == 0 && (oCur >= 1 || (pool.Count == 1 && u.Type != UnitType.Drone)))))
                    { u.AssignedDuty = WorkerDuty.BuildAndRepair; u.TargetTile = null; tCur--; bCur++; }
                    else if (u.AssignedDuty == WorkerDuty.MineOre && (oCur > 1 || (bCur == 0 && (tCur >= 1 || (pool.Count == 1 && u.Type != UnitType.Drone)))))
                    { u.AssignedDuty = WorkerDuty.BuildAndRepair; u.TargetTile = null; oCur--; bCur++; }
                }
            }
        }

        public bool EnemyKeepUnderAttack
        {
            get
            {
                var k = GetKeep(FactionId.Enemy);
                return k != null && FindNearestHostileUnit(FactionId.Enemy, k.Center, 380f) != null;
            }
        }

        private void TryPlaceEnemyBuilding(BuildingType type, Int2 keepOrigin, int dx, int dy)
        {
            for (int r = 0; r <= 6; r++)
            {
                for (int ox = -r; ox <= r; ox++)
                    for (int oy = -r; oy <= r; oy++)
                    {
                        if (PlaceBuilding(FactionId.Enemy, type, new Int2(keepOrigin.X + dx + ox, keepOrigin.Y + dy + oy), out _))
                            return;
                    }
            }
        }

        private void UpdateEnemyStrategicAi(float dt)
        {
            if (DisableEnemyAi) return;
            var eKeep = GetKeep(FactionId.Enemy);
            var pKeep = GetKeep(FactionId.Player);
            if (eKeep == null || pKeep == null) return;

            // Fair macro gather-rate assist (Squire=0 honest gathering, Lord=+5/8s light assist, Forsaken=+12/6s)
            _enemyIncomeTimer += dt;
            float incPeriod = Difficulty switch { SkirmishDifficulty.Squire => 10.0f, SkirmishDifficulty.Lord => 8.0f, _ => 6.0f };
            if (_enemyIncomeTimer >= incPeriod)
            {
                _enemyIncomeTimer = 0f;
                int inc = Difficulty switch { SkirmishDifficulty.Squire => 0, SkirmishDifficulty.Lord => 5, _ => 12 };
                if (ActiveMissionId > 0 && ActiveMissionGoalKind == MissionGoalKind.SurviveTimer)
                    inc = inc > 0 ? Math.Max(4, (int)MathF.Round(inc * 0.5f)) : 0;
                if (ActiveMissionId > 0 && CampaignCatalog.GetMission(ActiveMissionId)?.GentleStarterMission == true)
                    inc = 0;
                if (inc > 0) { Enemy.Ore += inc; Enemy.Timber += inc; }
            }

            // Rebalance enemy workers regularly so gathering scales with expansions
            _enemyWorkerRebalanceTimer -= dt;
            if (_enemyWorkerRebalanceTimer <= 0f)
            {
                _enemyWorkerRebalanceTimer = 4.0f;
                if (Enemy.Timber > Enemy.Ore + 400 && Enemy.Ore < 120 && Enemy.DesiredOreWorkers < 6 && Enemy.DesiredTimberWorkers > 1)
                {
                    Enemy.DesiredOreWorkers++;
                    Enemy.DesiredTimberWorkers--;
                }
                else if (Enemy.Ore > Enemy.Timber + 400 && Enemy.Timber < 120 && Enemy.DesiredTimberWorkers < 6 && Enemy.DesiredOreWorkers > 1)
                {
                    Enemy.DesiredTimberWorkers++;
                    Enemy.DesiredOreWorkers--;
                }
                RebalanceWorkerDuties(FactionId.Enemy);
            }

            // Dynamic army composition counter-picking
            _enemyCounterTimer -= dt;
            if (_enemyCounterTimer <= 0f)
            {
                _enemyCounterTimer = Difficulty switch { SkirmishDifficulty.Squire => 18f, SkirmishDifficulty.Lord => 10f, _ => 6f };
                UpdateEnemyCounterAnalysis();
            }

            // Scouting & map awareness
            _enemyScoutTimer -= dt;
            if (_enemyScoutTimer <= 0f)
            {
                _enemyScoutTimer = Difficulty == SkirmishDifficulty.Squire ? 65f : 42f;
                DispatchEnemyScout(eKeep, pKeep);
            }

            // Real base building, expansions, T2/T3 tech, tower upgrades & Hero ascension
            _enemyAiTimer -= dt;
            if (_enemyAiTimer <= 0f)
            {
                _enemyAiTimer = Difficulty switch { SkirmishDifficulty.Squire => 8.5f, SkirmishDifficulty.Lord => 5.8f, _ => 4.0f };
                UpdateEnemyAiLogic(eKeep);
            }

            // Real worker saturation & paid army production queues (smart saving for key tech/Hero timings!)
            _enemyMacroTimer -= dt;
            if (_enemyMacroTimer <= 0f)
            {
                _enemyMacroTimer = Difficulty switch { SkirmishDifficulty.Squire => 5.5f, SkirmishDifficulty.Lord => 3.8f, _ => 2.6f };
                bool altarUnlockedForAi = IsBuildingUnlockedInCampaign(FactionId.Enemy, BuildingType.AltarOfLords);
                bool saveForCrownAltar = Enemy.Race == RaceId.IronCrown && altarUnlockedForAi && Enemy.KeepTier >= 2 && Enemy.Timber >= 80 && GetBuildingOfType(FactionId.Enemy, BuildingType.AltarOfLords, false) == null;
                bool xenoT2AllowedForAi = !(ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Squire)
                    && (ActiveMissionId == 0 || ActiveEnemyMaxKeepTier >= 2);
                bool saveForXenoHero = Enemy.Race == RaceId.XenoHive && xenoT2AllowedForAi && !_enemyHeroAscended && CountTotalHeroes(FactionId.Enemy) == 0
                    && (Enemy.KeepTier >= 2 || (ElapsedTime >= 55f && CountActiveGatherWorkers(FactionId.Enemy) >= 5 && EnemyStrategy != AiStrategyStyle.Rush && GetBuildingOfType(FactionId.Enemy, BuildingType.SpawningPool, true) != null));
                bool saveForCrownHero = Enemy.Race == RaceId.IronCrown && altarUnlockedForAi && GetBuildingOfType(FactionId.Enemy, BuildingType.AltarOfLords, false) != null && !_enemyHeroAscended && CountTotalHeroes(FactionId.Enemy) == 0;
                int turtleTowerTarget = Difficulty == SkirmishDifficulty.Lord ? 1 : 2;
                bool saveForTurtleTowers = EnemyStrategy == AiStrategyStyle.Turtle && EnemyTowersUpgradedCount < turtleTowerTarget
                    && (Enemy.Race == RaceId.IronCrown
                        ? (ElapsedTime >= 42f && CountBuildingsOfType(FactionId.Enemy, BuildingType.Watchtower) > EnemyTowersUpgradedCount)
                        : (ElapsedTime >= 36f && (CountBuildingsOfType(FactionId.Enemy, BuildingType.SpineCrawler) + CountBuildingsOfType(FactionId.Enemy, BuildingType.SporeCannon)) > EnemyTowersUpgradedCount));
                bool saveForKeepT2 = Difficulty != SkirmishDifficulty.Squire && Enemy.KeepTier == 1
                    && (ActiveMissionId == 0 || ActiveEnemyMaxKeepTier >= 2)
                    && !HasUpgradeInProgress(FactionId.Enemy, UpgradeKind.KeepTierUpgrade)
                    && ElapsedTime >= (ActiveMissionId == 0 ? 40f : 75f)
                    && GetBuildingOfType(FactionId.Enemy, Enemy.Race == RaceId.XenoHive ? BuildingType.SpawningPool : BuildingType.ArcheryRange, true) != null;
                int oreReserve = saveForCrownAltar ? 95
                    : (saveForCrownHero ? 160
                    : (saveForXenoHero ? 105
                    : (saveForTurtleTowers ? 115 : 0)));
                if (saveForKeepT2) oreReserve = Math.Max(oreReserve, 140);
                if (EnemyStrategy == AiStrategyStyle.EcoExpand && Difficulty != SkirmishDifficulty.Squire && ElapsedTime >= 18f && CountEnemyKeeps() < 2 && GetCombatArmyCount(FactionId.Enemy) >= 7)
                    oreReserve = Math.Max(oreReserve, GameCatalog.GetBuilding(Enemy.Race == RaceId.XenoHive ? BuildingType.Overhive : BuildingType.Keep).CostOre);
                if (EnemyKeepUnderAttack || GetCombatArmyCount(FactionId.Enemy) < 4) oreReserve = 0;

                int enemyKeeps = CountEnemyKeeps();
                bool isCrownAi = Enemy.Race == RaceId.IronCrown;
                bool isGentleStarter = ActiveMissionId > 0 && CampaignCatalog.GetMission(ActiveMissionId)?.GentleStarterMission == true;
                int baseWorkers = isGentleStarter ? 4 : (Difficulty switch { SkirmishDifficulty.Squire => isCrownAi ? 5 : 4, SkirmishDifficulty.Lord => isCrownAi ? 7 : 5, _ => isCrownAi ? 9 : 6 });
                int maxWorkers = isGentleStarter ? 4 : (Difficulty switch { SkirmishDifficulty.Squire => 6, SkirmishDifficulty.Lord => isCrownAi ? 11 : 9, _ => isCrownAi ? 14 : 12 });
                int workerTarget = Math.Min(maxWorkers, baseWorkers + Math.Max(0, enemyKeeps - 1) * 3);
                int curWorkers = CountWorkersAndQueued(FactionId.Enemy);
                int workerOreGate = curWorkers < 4 ? 45 : (oreReserve + 45);
                if (curWorkers < workerTarget && Enemy.Ore >= workerOreGate)
                {
                    for (int i = 0; i < Buildings.Count && curWorkers < workerTarget; i++)
                    {
                        var kb = Buildings[i];
                        if (kb.IsAlive && kb.IsConstructed && kb.Faction == FactionId.Enemy && kb.Type is BuildingType.Keep or BuildingType.Overhive)
                        {
                            if (kb.TrainQueue.Count < 2 && QueuePeasant(kb.Id)) curWorkers++;
                        }
                    }
                }
                if (Enemy.Race == RaceId.XenoHive) UpdateEnemyXenoProduction(eKeep, oreReserve);
                else UpdateEnemyCrownProduction(eKeep, workerTarget, oreReserve);
            }

            // Defense recall, tactical retreat, Hero creeping/relics, harassment & cohesive assaults
            if (_enemyRecallCooldown > 0f) _enemyRecallCooldown -= dt;
            if (_enemyTauntCooldown > 0f) _enemyTauntCooldown -= dt;
            if (_enemyAttackCooldown > 0f) _enemyAttackCooldown -= dt;
            _enemyCreepTimer = Math.Max(0f, _enemyCreepTimer - dt);
            _enemyHarassTimer = Math.Max(0f, _enemyHarassTimer - dt);
            _enemyMerchantTimer = Math.Max(0f, _enemyMerchantTimer - dt);
            _enemyExpandClearTimer = Math.Max(0f, _enemyExpandClearTimer - dt);
            _enemyTacticsTimer -= dt;
            if (_enemyTacticsTimer <= 0f)
            {
                _enemyTacticsTimer = Difficulty switch { SkirmishDifficulty.Squire => 3.5f, SkirmishDifficulty.Lord => 2.6f, _ => 2.0f };
                UpdateEnemyTactics(eKeep, pKeep);
            }
        }

        private int CountEnemyKeeps()
        {
            int c = 0;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.Faction == FactionId.Enemy && b.Type is BuildingType.Keep or BuildingType.Overhive) c++;
            }
            return c;
        }

        private void UpdateEnemyCounterAnalysis()
        {
            int pAir = 0, pSwarm = 0, pHeavy = 0, pTowers = 0, pLurkers = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.Faction != FactionId.Player || u.IsWorker) continue;
                if (u.Spec.IsFlying) pAir++;
                if (u.Type == UnitType.SporeLurker) pLurkers++;
                if (u.Armor >= 4f || u.MaxHp >= 220f) pHeavy++;
                else if (u.MaxHp <= 145f && u.Armor <= 2.5f) pSwarm++;
            }
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.Faction == FactionId.Player && b.Type is BuildingType.Watchtower or BuildingType.SpineCrawler or BuildingType.SporeCannon)
                    pTowers++;
            }
            _enemyNeedsSiege = pTowers >= 2;
            _enemyNeedsDetection = pLurkers >= 1;
            if (pAir >= 2) EnemyCounterFocus = AiCounterFocus.AntiAir;
            else if (pHeavy >= 4) EnemyCounterFocus = AiCounterFocus.AntiArmor;
            else if (pSwarm >= 7) EnemyCounterFocus = AiCounterFocus.AntiSwarm;
            else if (pTowers >= 2) EnemyCounterFocus = AiCounterFocus.AntiTurret;
            else EnemyCounterFocus = AiCounterFocus.None;
        }

        private void DispatchEnemyScout(BuildingEntity eKeep, BuildingEntity pKeep)
        {
            UnitEntity? scout = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.Faction != FactionId.Enemy || u.IsWorker || u.IsHero || u.IsHiddenInside || u.State == UnitState.Combat) continue;
                if (u.Spec.IsSiege || u.State is UnitState.EnteringTraining or UnitState.TrainingInside or UnitState.Retreating or UnitState.Building) continue;
                float score = u.Spec.IsMounted || u.Spec.IsFlying || u.Type is UnitType.Scytheling or UnitType.VoidStinger ? -200f : 0f;
                score += Vec2.Distance(u.Position, eKeep.Center) * 0.25f;
                if (score < bestScore) { bestScore = score; scout = u; }
            }
            if (scout == null) return;
            Vec2 rawTarget = Map.ExpansionOreTiles.Count > 0
                ? Map.TileToWorldCenter(Map.ExpansionOreTiles[EnemyScoutsDispatchedCount % Map.ExpansionOreTiles.Count].X, Map.ExpansionOreTiles[EnemyScoutsDispatchedCount % Map.ExpansionOreTiles.Count].Y)
                : new Vec2((eKeep.Center.X + pKeep.Center.X) * 0.5f, (eKeep.Center.Y + pKeep.Center.Y) * 0.5f);
            // Offset 250px short of Neutral Boss camps & use Move so scouts recon safely instead of suiciding into 600-HP bosses!
            Vec2 toKeep = (eKeep.Center - rawTarget).LengthSquared() > 1f ? (eKeep.Center - rawTarget).Normalized() : new Vec2(1f, 0f);
            Vec2 safeTarget = rawTarget + toKeep * 250f;
            IssueUnitMove(scout.Id, safeTarget);
            EnemyScoutsDispatchedCount++;
        }

        public void SampleTimelinePoint()
        {
            int pArmy = 0, eArmy = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsWorker) continue;
                int val = Math.Max(40, u.Spec.TrainCostOre + u.Spec.TrainCostTimber + (u.IsHero ? 150 + u.HeroLevel * 30 : 0));
                if (u.Faction == FactionId.Player) pArmy += val;
                else if (u.Faction == FactionId.Enemy) eArmy += val;
            }
            int pEco = TotalOreHarvested + TotalTimberHarvested;
            int eEco = EnemyTotalOreHarvested + EnemyTotalTimberHarvested;
            if (Timeline.Count >= 48)
            {
                // Preserve match start [0] & end; drop the interior point with the narrowest neighbor time gap so 00:00..End stays evenly distributed past 12:00!
                int dropIdx = 1;
                float minSpan = float.MaxValue;
                for (int ti = 1; ti < Timeline.Count - 1; ti++)
                {
                    float span = Timeline[ti + 1].TimeSec - Timeline[ti - 1].TimeSec;
                    if (span < minSpan)
                    {
                        minSpan = span;
                        dropIdx = ti;
                    }
                }
                Timeline.RemoveAt(dropIdx);
            }
            Timeline.Add(new MatchTimelinePoint(ElapsedTime, pEco, eEco, pArmy, eArmy));
        }

        private void TryFortifyEnemyExpansions(BuildingEntity mainKeep, BuildingType towerType)
        {
            for (int i = 0; i < Buildings.Count; i++)
            {
                var exp = Buildings[i];
                if (!exp.IsAlive || !exp.IsConstructed || exp.Faction != FactionId.Enemy) continue;
                if (exp.Type is not (BuildingType.Keep or BuildingType.Overhive)) continue;
                if (exp.Id == mainKeep.Id || Vec2.Distance(exp.Center, mainKeep.Center) <= 280f) continue;
                bool hasTower = false;
                for (int j = 0; j < Buildings.Count; j++)
                {
                    var t = Buildings[j];
                    if (!t.IsAlive || t.Faction != FactionId.Enemy) continue;
                    if (t.Type is BuildingType.Watchtower or BuildingType.SporeCannon or BuildingType.SpineCrawler && Vec2.Distance(t.Center, exp.Center) <= 240f)
                    { hasTower = true; break; }
                }
                if (!hasTower)
                {
                    if (TryStartEnemyBuilding(towerType, exp.TileOrigin, 4, 2) || TryStartEnemyBuilding(towerType, exp.TileOrigin, -3, -3))
                        return;
                }
            }
        }

        private bool TryBuildEnemyExpansion(BuildingEntity eKeep)
        {
            if (Difficulty == SkirmishDifficulty.Squire) return false;
            if (ActiveMissionId > 0 && CampaignCatalog.GetMission(ActiveMissionId)?.GentleStarterMission == true) return false;
            if (Enemy.Race == RaceId.XenoHive && CountWorkers(FactionId.Enemy) <= 2) return false; // Never morph the Hive's last Drones!
            float expTime = EnemyStrategy switch
            {
                AiStrategyStyle.EcoExpand => 18f,
                AiStrategyStyle.Balanced => 72f,
                AiStrategyStyle.Turtle => 85f,
                _ => 90f
            };
            if (Difficulty == SkirmishDifficulty.Lord) expTime = MathF.Max(expTime, EnemyStrategy == AiStrategyStyle.EcoExpand ? 70f : 115f);
            int maxKeeps = Map.Width >= 112
                ? (Difficulty == SkirmishDifficulty.Forsaken ? 4 : (Difficulty == SkirmishDifficulty.Lord ? 3 : 2))
                : ((Difficulty == SkirmishDifficulty.Forsaken && Map.Width >= 88 && ElapsedTime >= 160f) ? 3 : 2);
            if (ElapsedTime < expTime || Map.ExpansionOreTiles.Count == 0 || CountEnemyKeeps() >= maxKeeps) return false;
            var hallType = Enemy.Race == RaceId.XenoHive ? BuildingType.Overhive : BuildingType.Keep;
            var spec = GameCatalog.GetBuilding(hallType);

            Int2 bestTile = default;
            float bestDist = float.MaxValue;
            bool found = false;
            Vec2? guardedCampPos = null;
            float bestGuardedDist = float.MaxValue;
            for (int i = 0; i < Map.ExpansionOreTiles.Count; i++)
            {
                var ot = Map.ExpansionOreTiles[i];
                var wp = Map.TileToWorldCenter(ot.X, ot.Y);
                bool occupied = false;
                for (int b = 0; b < Buildings.Count; b++)
                {
                    var eb = Buildings[b];
                    if (!eb.IsAlive) continue;
                    if (eb.Faction == FactionId.Player && Vec2.Distance(eb.Center, wp) < 340f) { occupied = true; break; }
                    if (eb.Faction == FactionId.Enemy && eb.Type is BuildingType.Keep or BuildingType.Overhive && Vec2.Distance(eb.Center, wp) < 300f) { occupied = true; break; }
                }
                if (occupied) continue;
                float d = Vec2.Distance(wp, eKeep.Center);
                // Never place a Keep/Overhive onto a live Neutral Boss camp or enemy garrison — clear it with a combat squad first!
                if (FindNearestHostileUnit(FactionId.Enemy, wp, 280f) != null)
                {
                    if (d < bestGuardedDist) { bestGuardedDist = d; guardedCampPos = wp; }
                    continue;
                }
                if (d < bestDist) { bestDist = d; bestTile = ot; found = true; }
            }
            if (!found)
            {
                int minClearArmy = EnemyStrategy == AiStrategyStyle.EcoExpand ? 5 : 6;
                if (guardedCampPos.HasValue && GetCombatArmyCount(FactionId.Enemy) >= minClearArmy && !EnemyKeepUnderAttack && _enemyExpandClearTimer <= 0f)
                {
                    int readyCount = 0;
                    for (int i = 0; i < Units.Count; i++)
                    {
                        var u = Units[i];
                        if (!u.IsAlive || u.IsHiddenInside || u.Faction != FactionId.Enemy || !u.IsCombatUnit || u.Spec.IsSiege) continue;
                        if (u.State is UnitState.Retreating or UnitState.TrainingInside or UnitState.EnteringTraining) continue;
                        if (u.IsHero && u.HpRatio < 0.65f) continue;
                        if (u.State is UnitState.Idle or UnitState.Moving && Vec2.Distance(u.Position, eKeep.Center) <= 820f)
                            readyCount++;
                    }
                    if (readyCount >= minClearArmy)
                    {
                        _enemyExpandClearTimer = 24f;
                        int sent = 0;
                        int maxSend = EnemyStrategy == AiStrategyStyle.EcoExpand ? 9 : 6;
                        for (int i = 0; i < Units.Count && sent < maxSend; i++)
                        {
                            var u = Units[i];
                            if (!u.IsAlive || u.IsHiddenInside || u.Faction != FactionId.Enemy || !u.IsCombatUnit || u.Spec.IsSiege) continue;
                            if (u.State is UnitState.Retreating or UnitState.TrainingInside or UnitState.EnteringTraining) continue;
                            if (u.IsHero && u.HpRatio < 0.65f) continue;
                            if (u.State is UnitState.Idle or UnitState.Moving && Vec2.Distance(u.Position, eKeep.Center) <= 820f)
                            {
                                IssueUnitAttackMove(u.Id, guardedCampPos.Value);
                                sent++;
                            }
                        }
                    }
                }
                return false;
            }
            if (Enemy.Timber < spec.CostTimber || Enemy.Ore < spec.CostOre) return false;
            for (int r = 1; r <= 10; r++)
            {
                for (int ox = -r; ox <= r; ox++)
                    for (int oy = -r; oy <= r; oy++)
                    {
                        if (PlaceBuilding(FactionId.Enemy, hallType, new Int2(bestTile.X + ox, bestTile.Y + oy), out _))
                        {
                            EnemyExpansionsBuiltCount++;
                            if (!_enemyExpandTauntSent)
                            {
                                _enemyExpandTauntSent = true;
                                EmitAiTaunt(eKeep.Center, Enemy.Race == RaceId.XenoHive ? "HIVE MIND: A new brood cluster spreads across your flank." : "RIVAL LORD: Our banner claims a second stronghold. Yield now.");
                            }
                            return true;
                        }
                    }
            }
            return false;
        }

        private bool TryStartEnemyBuilding(BuildingType type, Int2 origin, int dx, int dy)
        {
            var spec = GameCatalog.GetBuilding(type);
            if (Enemy.Race == RaceId.XenoHive && spec.IsOrganic)
            {
                int pendingMorphs = 0;
                for (int bi = 0; bi < Buildings.Count; bi++)
                {
                    var eb = Buildings[bi];
                    if (eb.IsAlive && eb.Faction == FactionId.Enemy && eb.Spec.IsOrganic && !eb.IsConstructed && !eb.IsMorphing)
                        pendingMorphs++;
                }
                int reserveWorkers = type == BuildingType.BroodPit ? 1 : 2;
                if (CountWorkers(FactionId.Enemy) - pendingMorphs <= reserveWorkers)
                    return false;
            }
            if (Enemy.Timber < spec.CostTimber || Enemy.Ore < spec.CostOre) return false;
            if (!HasBuildingRequirement(FactionId.Enemy, type, out _)) return false;
            // First pass: prefer 1-tile walkable clearance around existing structures so AI never boxes in workers/Dojos
            for (int pass = 0; pass < 2; pass++)
            {
                for (int r = 0; r <= 7; r++)
                {
                    for (int ox = -r; ox <= r; ox++)
                        for (int oy = -r; oy <= r; oy++)
                        {
                            int tx = origin.X + dx + ox, ty = origin.Y + dy + oy;
                            if (pass == 0 && !Map.HasBuildingClearanceGap(type, tx, ty)) continue;
                            if (PlaceBuilding(FactionId.Enemy, type, new Int2(tx, ty), out _))
                                return true;
                        }
                }
            }
            return false;
        }

        private void UpdateEnemyAiLogic(BuildingEntity eKeep)
        {
            if (Enemy.Race == RaceId.XenoHive)
            {
                UpdateEnemyXenoAiLogic(eKeep);
                return;
            }
            // Keep workers building/repairing unfinished or damaged enemy structures (never march builders into active siege!)
            var unfinished = FindBuildingNeedingWork(FactionId.Enemy, eKeep.Center);
            if (unfinished != null && (!unfinished.IsConstructed || FindNearestHostileUnit(FactionId.Enemy, unfinished.Center, 260f) == null))
            {
                var builder = FindAvailableWorker(FactionId.Enemy, unfinished.Center, preferBuilders: true);
                if (builder != null && builder.State != UnitState.Building && !IsWorkerBlockedFromBuilding(builder.Id, unfinished.Id))
                {
                    ClearTransientOrders(builder);
                    builder.TargetBuildingId = unfinished.Id;
                    builder.State = UnitState.Building;
                    AssignPath(builder, NearestPointAroundBuilding(unfinished, builder.Position));
                }
            }

            // Ascend Rival Enemy Warlord Hero ("Dreadlord Kael") once Altar completes (delayed on casual Skirmish Squire)
            var altar = GetBuildingOfType(FactionId.Enemy, BuildingType.AltarOfLords, requireConstructed: true);
            bool allowSkirmishHeroNow = !(ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Squire && ElapsedTime < 115f);
            int maxAiHeroes = Difficulty == SkirmishDifficulty.Forsaken ? 2 : 1;
            int curAiHeroes = CountTotalHeroes(FactionId.Enemy);
            int neededHeroOre = curAiHeroes == 0 ? GameCatalog.HeroAscendCostOre : GameCatalog.HeroAscendCostOre + 140;
            bool allowExtraHeroNow = curAiHeroes == 0 || ElapsedTime >= 150f;
            if (altar != null && allowSkirmishHeroNow)
            {
                if (Enemy.FallenHeroes.Count > 0 && Enemy.Ore >= Enemy.FallenHeroes[0].ReviveCostOre && ReviveFallenHero(FactionId.Enemy, 0))
                {
                    // Prioritize reviving leveled Fallen Hero over ascending a fresh Lv.1 Hero!
                }
                else if (curAiHeroes < maxAiHeroes && allowExtraHeroNow && Enemy.Ore >= neededHeroOre && CountTotalHeroes(FactionId.Enemy) < GameCatalog.MaxHeroesPerPlayer)
                {
                    UnitEntity? candidate = null;
                    for (int i = 0; i < Units.Count; i++)
                    {
                        var u = Units[i];
                        if (u.IsAlive && u.Faction == FactionId.Enemy && u.CanAscendToHero)
                        { candidate = u; break; }
                    }
                    bool spawnedFallback = false;
                    if (candidate == null && GetBuildingOfType(FactionId.Enemy, BuildingType.ArcaneSanctum, requireConstructed: true) != null
                        && Enemy.Ore >= GameCatalog.Templar.TrainCostOre + GameCatalog.HeroAscendCostOre
                        && Enemy.Timber >= GameCatalog.Templar.TrainCostTimber)
                    {
                        Enemy.Ore -= GameCatalog.Templar.TrainCostOre;
                        Enemy.Timber -= GameCatalog.Templar.TrainCostTimber;
                        candidate = SpawnUnit(FactionId.Enemy, UnitType.Templar, SnapWalkableWorldPos(altar.RallyPoint));
                        spawnedFallback = true;
                    }
                    if (candidate == null) { /* wait for an eligible veteran or Sanctum+funds */ }
                    else if (AscendToHero(candidate.Id))
                    {
                        bool firstHero = CountTotalHeroes(FactionId.Enemy) <= 1;
                        candidate.Name = firstHero ? "Dreadlord Kael" : "Lord Malakor";
                        if (Difficulty == SkirmishDifficulty.Forsaken)
                        {
                            candidate.HeroLevel = 2;
                            candidate.HeroXpNext = 100 + (candidate.HeroLevel - 1) * 85;
                            RecalculateHeroStats(candidate, fullHeal: true);
                        }
                        _enemyHeroAscended = true;
                        Events.Add(new SimEvent(SimEventKind.HeroAscended, candidate.Position, FactionId.Enemy, 0f, $"{candidate.Name.ToUpperInvariant()} RISES!"));
                        EmitAiTaunt(candidate.Position, $"{candidate.Name.ToUpperInvariant()}: Kneel before steel, mortal commander!");
                    }
                    else if (spawnedFallback)
                    {
                        Enemy.Ore += GameCatalog.Templar.TrainCostOre;
                        Enemy.Timber += GameCatalog.Templar.TrainCostTimber;
                        _unitsById.Remove(candidate.Id);
                        Units.Remove(candidate);
                    }
                }
            }

            // Proactive supply (Hovels up to 6)
            RefreshPopulation();
            int enemyHovels = 0;
            bool enemyHovelInProgress = false;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var eb = Buildings[i];
                if (eb.IsAlive && eb.Faction == FactionId.Enemy && eb.Type == BuildingType.Hovel)
                {
                    enemyHovels++;
                    if (!eb.IsConstructed) enemyHovelInProgress = true;
                }
            }
            if (!enemyHovelInProgress && enemyHovels < 6 && Enemy.PopUsed >= Enemy.PopCap - 3)
            {
                if (!TryStartEnemyBuilding(BuildingType.Hovel, eKeep.TileOrigin, -2, -3))
                {
                    for (int ki = 0; ki < Buildings.Count; ki++)
                    {
                        var ek2 = Buildings[ki];
                        if (ek2.IsAlive && ek2.Id != eKeep.Id && ek2.Faction == FactionId.Enemy && ek2.Type == BuildingType.Keep)
                            if (TryStartEnemyBuilding(BuildingType.Hovel, ek2.TileOrigin, -2, -3)) break;
                    }
                }
            }

            // Adaptive base construction & Keep T2/T3 progression (smart budget order: tech -> Stronghold -> Altar -> expansion!)
            float minTimeForStage = Difficulty switch { SkirmishDifficulty.Squire => 48f, SkirmishDifficulty.Lord => 26f, _ => 10f };
            if (ElapsedTime >= minTimeForStage)
            {
                bool hasBarracks = GetBuildingOfType(FactionId.Enemy, BuildingType.Barracks, false) != null;
                bool hasLumber = GetBuildingOfType(FactionId.Enemy, BuildingType.LumberMill, false) != null;
                bool hasArchery = GetBuildingOfType(FactionId.Enemy, BuildingType.ArcheryRange, false) != null;
                bool altarAllowed = IsBuildingUnlockedInCampaign(FactionId.Enemy, BuildingType.AltarOfLords);
                bool hasAltar = GetBuildingOfType(FactionId.Enemy, BuildingType.AltarOfLords, false) != null;
                bool savingForAltar = altarAllowed && Enemy.KeepTier >= 2 && !hasAltar;

                if (!hasBarracks)
                    TryStartEnemyBuilding(BuildingType.Barracks, eKeep.TileOrigin, 3, -1);
                if (EnemyStrategy == AiStrategyStyle.EcoExpand && ElapsedTime >= 18f && CountEnemyKeeps() < 2)
                    TryBuildEnemyExpansion(eKeep);
                if (!hasLumber && (Enemy.KeepTier >= 2 || Enemy.Timber >= 260))
                    TryStartEnemyBuilding(BuildingType.LumberMill, eKeep.TileOrigin, 4, -4);
                if (!hasArchery)
                {
                    if (TryStartEnemyBuilding(BuildingType.ArcheryRange, eKeep.TileOrigin, -7, 1))
                        _enemyBuildStage = Math.Max(_enemyBuildStage, 1);
                }
                bool allowSkirmishT2 = !(ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Squire);
                if (allowSkirmishT2 && Enemy.KeepTier < 2 && hasArchery)
                {
                    if (!HasUpgradeInProgress(FactionId.Enemy, UpgradeKind.KeepTierUpgrade))
                        ResearchUpgrade(FactionId.Enemy, UpgradeKind.KeepTierUpgrade);
                }
                if (savingForAltar)
                {
                    if (TryStartEnemyBuilding(BuildingType.AltarOfLords, eKeep.TileOrigin, -4, -3))
                        _enemyBuildStage = Math.Max(_enemyBuildStage, 3);
                }

                // Wait to build secondary T1/T2 structures until Altar is placed, and protect Hero Ore until Dreadlord Kael ascends!
                bool needHeroAscend = altarAllowed && hasAltar && !_enemyHeroAscended && CountTotalHeroes(FactionId.Enemy) == 0;
                bool hasHeroCand = false;
                if (needHeroAscend)
                {
                    for (int hi = 0; hi < Units.Count; hi++)
                        if (Units[hi].IsAlive && !Units[hi].IsHiddenInside && Units[hi].Faction == FactionId.Enemy && Units[hi].CanAscendToHero)
                        { hasHeroCand = true; break; }
                }
                bool hasSanctum = GetBuildingOfType(FactionId.Enemy, BuildingType.ArcaneSanctum, false) != null;
                bool holdBuildingsForHero = needHeroAscend && (hasHeroCand || hasSanctum);
                if (!holdBuildingsForHero && (!altarAllowed || hasAltar || (Enemy.KeepTier < 2 && ElapsedTime < 22f && Enemy.Ore >= 420 && Enemy.Timber >= 420)))
                {
                    if (Difficulty != SkirmishDifficulty.Squire && EnemyStrategy == AiStrategyStyle.TechAirSiege && !needHeroAscend && GetBuildingOfType(FactionId.Enemy, BuildingType.Blacksmith, false) == null)
                        TryStartEnemyBuilding(BuildingType.Blacksmith, eKeep.TileOrigin, 3, 3);
                    if (!needHeroAscend && GetBuildingOfType(FactionId.Enemy, BuildingType.Stables, false) == null)
                    {
                        if (TryStartEnemyBuilding(BuildingType.Stables, eKeep.TileOrigin, -3, 5))
                            _enemyBuildStage = Math.Max(_enemyBuildStage, 2);
                    }
                    if (!needHeroAscend && GetBuildingOfType(FactionId.Enemy, BuildingType.Blacksmith, false) == null &&
                        (!altarAllowed || hasAltar || EnemyCounterFocus == AiCounterFocus.AntiArmor))
                        TryStartEnemyBuilding(BuildingType.Blacksmith, eKeep.TileOrigin, 3, 3);
                    if ((!altarAllowed || hasAltar) && !hasSanctum)
                        TryStartEnemyBuilding(BuildingType.ArcaneSanctum, eKeep.TileOrigin, 4, -2);
                }
                bool isTurtle = EnemyStrategy == AiStrategyStyle.Turtle;
                bool wantDetect = Difficulty != SkirmishDifficulty.Squire && _enemyNeedsDetection;
                int targetTowers = (isTurtle ? 4 : 2) + (EnemyCounterFocus == AiCounterFocus.AntiAir ? 1 : 0) + (wantDetect ? 1 : 0);
                if (isTurtle && hasBarracks && CountBuildingsOfType(FactionId.Enemy, BuildingType.Watchtower) < 2)
                {
                    TryStartEnemyBuilding(BuildingType.Watchtower, eKeep.TileOrigin, -6, 5);
                    TryStartEnemyBuilding(BuildingType.Watchtower, eKeep.TileOrigin, 5, -5);
                }
                if (!needHeroAscend && (hasAltar || isTurtle || wantDetect || EnemyCounterFocus == AiCounterFocus.AntiAir) && CountBuildingsOfType(FactionId.Enemy, BuildingType.Watchtower) < targetTowers && ElapsedTime >= (isTurtle || wantDetect ? 14f : 22f))
                {
                    if (!TryStartEnemyBuilding(BuildingType.Watchtower, eKeep.TileOrigin, -6, 5))
                        TryStartEnemyBuilding(BuildingType.Watchtower, eKeep.TileOrigin, 5, -5);
                    if (isTurtle) TryStartEnemyBuilding(BuildingType.Watchtower, eKeep.TileOrigin, 5, 3);
                }
                if (!needHeroAscend && hasAltar && Enemy.KeepTier >= 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.SiegeWorkshop, false) == null &&
                    (EnemyCounterFocus == AiCounterFocus.AntiTurret || _enemyNeedsSiege || EnemyStrategy == AiStrategyStyle.TechAirSiege || Enemy.Doctrine == CommanderDoctrine.SkyAndSiege || ElapsedTime >= 60f))
                    TryStartEnemyBuilding(BuildingType.SiegeWorkshop, eKeep.TileOrigin, 2, 5);
                bool allowCrownT3 = !(ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Squire);
                float t3WaitCrown = Difficulty == SkirmishDifficulty.Lord ? 135f : 75f;
                if (!needHeroAscend && allowCrownT3 && Enemy.KeepTier == 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.AltarOfLords, true) != null && ElapsedTime >= t3WaitCrown)
                {
                    if (!HasUpgradeInProgress(FactionId.Enemy, UpgradeKind.KeepTierUpgrade))
                        ResearchUpgrade(FactionId.Enemy, UpgradeKind.KeepTierUpgrade);
                }
                if (!needHeroAscend && allowCrownT3 && Enemy.KeepTier >= 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.AltarOfLords, true) != null &&
                    GetBuildingOfType(FactionId.Enemy, BuildingType.DragonRoost, false) == null &&
                    (Difficulty == SkirmishDifficulty.Forsaken
                        ? (EnemyStrategy == AiStrategyStyle.TechAirSiege || Enemy.Doctrine == CommanderDoctrine.SkyAndSiege || EnemyCounterFocus == AiCounterFocus.AntiAir || ElapsedTime >= 95f)
                        : ElapsedTime >= (Enemy.Doctrine == CommanderDoctrine.SkyAndSiege ? 95f : 140f)))
                    TryStartEnemyBuilding(BuildingType.DragonRoost, eKeep.TileOrigin, -6, -5);

                if (!needHeroAscend && (hasAltar || (EnemyStrategy == AiStrategyStyle.EcoExpand && hasBarracks)))
                    TryBuildEnemyExpansion(eKeep);
                TryFortifyEnemyExpansions(eKeep, BuildingType.Watchtower);
            }

            // Upgrade constructed Watchtowers into ArcaneFrost / HeavyCannon (skip on Story difficulty so T1 players aren't stonewalled!)
            if (Difficulty != SkirmishDifficulty.Squire && (_enemyHeroAscended || ElapsedTime >= (EnemyStrategy == AiStrategyStyle.Turtle ? 42f : 68f)))
            {
                bool lordTowerGate = Difficulty == SkirmishDifficulty.Lord && (ElapsedTime < (EnemyStrategy == AiStrategyStyle.Turtle ? 42f : 95f) || EnemyTowersUpgradedCount >= 1);
                for (int i = 0; i < Buildings.Count && !lordTowerGate; i++)
                {
                    var tw = Buildings[i];
                    if (!tw.IsAlive || !tw.IsConstructed || tw.Faction != FactionId.Enemy || tw.Type != BuildingType.Watchtower) continue;
                    if (tw.TowerMode != TowerUpgradeMode.None || tw.PendingTowerUpgrade != TowerUpgradeMode.None) continue;
                    var mode = EnemyCounterFocus == AiCounterFocus.AntiSwarm ? TowerUpgradeMode.HeavyCannon
                        : (EnemyCounterFocus == AiCounterFocus.AntiAir ? TowerUpgradeMode.ArcaneFrost
                        : (EnemyTowersUpgradedCount % 2 == 0 ? TowerUpgradeMode.ArcaneFrost : TowerUpgradeMode.HeavyCannon));
                    if (StartTowerUpgrade(tw.Id, mode, FactionId.Enemy))
                    {
                        EnemyTowersUpgradedCount++;
                        if (EnemyStrategy == AiStrategyStyle.Turtle && EnemyTowersUpgradedCount >= 2 && !_enemyTurtleTauntSent)
                        {
                            _enemyTurtleTauntSent = true;
                            EmitAiTaunt(tw.Center, "RIVAL LORD: Break your armies against our fortress walls!");
                        }
                        if (Difficulty == SkirmishDifficulty.Lord) break;
                    }
                }
            }

            // Save resources for Hero ascension (and Turtle Watchtower upgrades!) before optional tech upgrades
            int crownTurtleTowerGoal = Difficulty == SkirmishDifficulty.Lord ? 1 : 2;
            bool turtleSavingTowerUpg = EnemyStrategy == AiStrategyStyle.Turtle && EnemyTowersUpgradedCount < crownTurtleTowerGoal
                && CountBuildingsOfType(FactionId.Enemy, BuildingType.Watchtower) > EnemyTowersUpgradedCount
                && Enemy.Ore < 210;
            bool allowCrownTechUpg = Difficulty == SkirmishDifficulty.Forsaken
                ? (_enemyHeroAscended || ElapsedTime >= 68f)
                : (Difficulty == SkirmishDifficulty.Lord && ElapsedTime >= 95f);
            if (Difficulty != SkirmishDifficulty.Squire && !turtleSavingTowerUpg && allowCrownTechUpg)
            {
                int targetWeapArm = Enemy.KeepTier >= 3 ? GameCatalog.MaxUpgradeLevel : 2;
                if (Difficulty == SkirmishDifficulty.Lord) targetWeapArm = 1;
                if (EnemyStrategy == AiStrategyStyle.Turtle)
                {
                    if (GetBuildingOfType(FactionId.Enemy, BuildingType.LumberMill, true) != null && Enemy.MasonryUpgradeLevel < 1)
                        ResearchUpgrade(FactionId.Enemy, UpgradeKind.FortifiedMasonry);
                    if (GetBuildingOfType(FactionId.Enemy, BuildingType.Blacksmith, true) != null && Enemy.ArmorUpgradeLevel < targetWeapArm)
                        ResearchArmorUpgrade(FactionId.Enemy);
                }
                if (GetBuildingOfType(FactionId.Enemy, BuildingType.Blacksmith, true) != null)
                {
                    if (Enemy.WeaponUpgradeLevel < targetWeapArm) ResearchWeaponUpgrade(FactionId.Enemy);
                    else if (Enemy.ArmorUpgradeLevel < targetWeapArm) ResearchArmorUpgrade(FactionId.Enemy);
                    else if (Difficulty == SkirmishDifficulty.Forsaken && Enemy.SiegeEngineeringLevel < 1) ResearchUpgrade(FactionId.Enemy, UpgradeKind.SiegeEngineering);
                }
                if (GetBuildingOfType(FactionId.Enemy, BuildingType.ArcaneSanctum, true) != null && Enemy.ArcaneUpgradeLevel < (Difficulty == SkirmishDifficulty.Lord ? 1 : 2))
                    ResearchUpgrade(FactionId.Enemy, UpgradeKind.ArcaneMastery);
                if (Difficulty == SkirmishDifficulty.Forsaken && GetBuildingOfType(FactionId.Enemy, BuildingType.Stables, true) != null && Enemy.WarBardingLevel < 1)
                    ResearchUpgrade(FactionId.Enemy, UpgradeKind.WarBarding);
                if (GetBuildingOfType(FactionId.Enemy, BuildingType.LumberMill, true) != null)
                {
                    int targetMasonry = (Difficulty == SkirmishDifficulty.Forsaken && Enemy.KeepTier >= 3) ? GameCatalog.MaxBuildingMagicLevel : 1;
                    if (Enemy.TimberAxesLevel < 1) ResearchUpgrade(FactionId.Enemy, UpgradeKind.TimberAxes);
                    else if (Enemy.MasonryUpgradeLevel < targetMasonry) ResearchUpgrade(FactionId.Enemy, UpgradeKind.FortifiedMasonry);
                }
                if (Difficulty == SkirmishDifficulty.Forsaken && altar != null)
                {
                    if (Enemy.SanctuaryUpgradeLevel < 1) ResearchUpgrade(FactionId.Enemy, UpgradeKind.SacredVigor);
                    else if (Enemy.BattleTacticsLevel < 1) ResearchUpgrade(FactionId.Enemy, UpgradeKind.BattleTactics);
                }
                if (Difficulty == SkirmishDifficulty.Forsaken && GetBuildingOfType(FactionId.Enemy, BuildingType.DragonRoost, true) != null && Enemy.DragonScaleLevel < 1)
                    ResearchUpgrade(FactionId.Enemy, UpgradeKind.DragonfireScale);
            }
        }

        private int CountBuildingsOfType(FactionId faction, BuildingType type)
        {
            int c = 0;
            for (int i = 0; i < Buildings.Count; i++)
                if (Buildings[i].IsAlive && Buildings[i].Faction == faction && Buildings[i].Type == type) c++;
            return c;
        }

        private void UpdateEnemyCrownProduction(BuildingEntity eKeep, int workerTarget, int oreReserve)
        {
            RefreshPopulation();
            if (ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Squire && GetCombatArmyCount(FactionId.Enemy) >= 6) return;
            if (ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Lord && GetCombatArmyCount(FactionId.Enemy) >= 18) return;
            int curWorkers = CountActiveGatherWorkers(FactionId.Enemy);
            bool ironVanguard = Enemy.Doctrine == CommanderDoctrine.IronVanguard;
            bool skyAndSiege = Enemy.Doctrine == CommanderDoctrine.SkyAndSiege;

            // Mount cavalry FIRST whenever Stables are constructed (IronVanguard keeps Footmen for RoyalGuard/Templar/Berserker unless AntiAir!)
            var stables = GetBuildingOfType(FactionId.Enemy, BuildingType.Stables, true);
            if (stables != null && stables.ActiveTraineeIds.Count < 2 && Enemy.Ore >= oreReserve + 55 && Enemy.Timber >= 40
                && (!ironVanguard || EnemyCounterFocus == AiCounterFocus.AntiAir))
            {
                UnitType mountPick = EnemyCounterFocus == AiCounterFocus.AntiAir ? UnitType.HorseArcher : UnitType.KnightRider;
                if (!OrderMountCavalry(FactionId.Enemy, mountPick, -1, out _, out _))
                    if (!OrderMountCavalry(FactionId.Enemy, UnitType.PaladinRider, -1, out _, out _))
                        OrderMountCavalry(FactionId.Enemy, UnitType.HorseArcher, -1, out _, out _);
            }
            // Stormrider Captain promotion is handled dynamically every 2s in UpdateEnemyTactics

            // If Altar is placed & Enemy has zero T2 Hero candidates yet, cross-train 1 Warden/Templar BEFORE reserve gate!
            bool altarAllowedProd = IsBuildingUnlockedInCampaign(FactionId.Enemy, BuildingType.AltarOfLords);
            bool altarPlacedProd = GetBuildingOfType(FactionId.Enemy, BuildingType.AltarOfLords, false) != null;
            if (altarAllowedProd && altarPlacedProd && !_enemyHeroAscended && CountTotalHeroes(FactionId.Enemy) == 0 && Enemy.KeepTier >= 2 && Enemy.Ore >= 50 && Enemy.Timber >= 30)
            {
                bool hasCand = false;
                for (int ci = 0; ci < Units.Count; ci++)
                {
                    var cu = Units[ci];
                    if (!cu.IsAlive || cu.Faction != FactionId.Enemy) continue;
                    if ((!cu.IsHiddenInside && cu.CanAscendToHero) || (cu.TrainingTargetType.HasValue && cu.TrainingTargetType.Value is UnitType.Warden or UnitType.Templar or UnitType.Spellbow or UnitType.KnightRider or UnitType.PaladinRider or UnitType.HorseArcher))
                    { hasCand = true; break; }
                }
                if (!hasCand)
                {
                    if (!OrderCrossTrain(FactionId.Enemy, UnitType.Warden))
                        OrderCrossTrain(FactionId.Enemy, UnitType.Templar);
                }
            }

            // Reserve Ore when saving for Altar / Hero ascension!
            if (Enemy.Ore < oreReserve + 40) return;

            // Keep gathering workers alive; send spare Peasants into Dojos (up to 2/tick on Lord/Forsaken when floating resources!)
            int minCrownWorkers = Difficulty == SkirmishDifficulty.Squire ? 4 : 5;
            int crownEvolveBudget = (Difficulty != SkirmishDifficulty.Squire && curWorkers >= minCrownWorkers + 2 && Enemy.Ore >= oreReserve + 140) ? 2 : 1;
            for (int ce = 0; ce < crownEvolveBudget && curWorkers - ce >= minCrownWorkers && Enemy.PopUsed <= Enemy.PopCap; ce++)
            {
                var eBar = GetBuildingOfType(FactionId.Enemy, BuildingType.Barracks, true);
                if (Enemy.KeepTier >= 2 && Enemy.Ore >= Math.Max(140, oreReserve + 120) && Enemy.Timber >= 85
                    && eBar != null && _rng.Next(ironVanguard ? 2 : 4) == 0)
                {
                    QueueBuildingUnit(eBar.Id, UnitType.RoyalGuard);
                }
                else
                {
                    bool wantAir = EnemyCounterFocus == AiCounterFocus.AntiAir;
                    bool wantSwarm = EnemyCounterFocus == AiCounterFocus.AntiSwarm;
                    bool wantDetectorCaster = Difficulty != SkirmishDifficulty.Squire && _enemyNeedsDetection && CountUnitType(FactionId.Enemy, UnitType.Acolyte) < 2;
                    if (wantDetectorCaster && GetBuildingOfType(FactionId.Enemy, BuildingType.ArcaneSanctum, true) != null)
                        OrderEvolveByBuildingType(FactionId.Enemy, BuildingType.ArcaneSanctum);
                    else if (wantAir && GetBuildingOfType(FactionId.Enemy, BuildingType.ArcheryRange, true) != null)
                        OrderEvolveByBuildingType(FactionId.Enemy, BuildingType.ArcheryRange);
                    else if (wantSwarm && GetBuildingOfType(FactionId.Enemy, BuildingType.ArcaneSanctum, true) != null)
                        OrderEvolveByBuildingType(FactionId.Enemy, BuildingType.ArcaneSanctum);
                    else
                    {
                        int roll = (_enemyAttackWaveCount + ce) % 3;
                        var dojo = roll == 0 ? BuildingType.Barracks : (roll == 1 ? BuildingType.ArcheryRange : BuildingType.ArcaneSanctum);
                        if (GetBuildingOfType(FactionId.Enemy, dojo, true) != null) OrderEvolveByBuildingType(FactionId.Enemy, dojo);
                        else if (GetBuildingOfType(FactionId.Enemy, BuildingType.Barracks, true) != null) OrderEvolveByBuildingType(FactionId.Enemy, BuildingType.Barracks);
                        else if (GetBuildingOfType(FactionId.Enemy, BuildingType.ArcheryRange, true) != null) OrderEvolveByBuildingType(FactionId.Enemy, BuildingType.ArcheryRange);
                    }
                }
            }

            // Cross-train T2 hybrids & T3 Champions (keep reserve if saving for Altar/Hero)
            bool holdForHero = altarAllowedProd && (!altarPlacedProd || (!_enemyHeroAscended && CountTotalHeroes(FactionId.Enemy) == 0 && Enemy.KeepTier >= 2));
            if (!holdForHero && Enemy.Ore >= Math.Max(140, oreReserve + 90) && Enemy.Timber >= 80)
            {
                UnitType hybrid = EnemyCounterFocus == AiCounterFocus.AntiAir ? UnitType.Spellbow
                    : (EnemyCounterFocus == AiCounterFocus.AntiArmor || ironVanguard ? UnitType.Templar
                    : (_rng.Next(3) == 0 ? UnitType.Warden : (_rng.Next(2) == 0 ? UnitType.Templar : UnitType.Spellbow)));
                if (!OrderCrossTrain(FactionId.Enemy, UnitType.Champion))
                    OrderCrossTrain(FactionId.Enemy, hybrid);
            }

            // Forge specialists & siege/air units using real paid queues (AntiAir prioritizes Crossbowman & skips ground-only siege!)
            var forge = GetBuildingOfType(FactionId.Enemy, BuildingType.Blacksmith, true);
            if (forge != null && Enemy.Ore >= oreReserve + 95 && Enemy.Timber >= 55)
            {
                UnitType specUnit = (EnemyCounterFocus is AiCounterFocus.AntiArmor or AiCounterFocus.AntiAir) ? UnitType.Crossbowman
                    : (EnemyCounterFocus == AiCounterFocus.AntiSwarm ? UnitType.Warlock : UnitType.Berserker);
                OrderForgeSpecialist(FactionId.Enemy, specUnit, -1, out _, out _);
            }
            if (EnemyCounterFocus != AiCounterFocus.AntiAir && (EnemyCounterFocus == AiCounterFocus.AntiTurret || _enemyNeedsSiege || (skyAndSiege && ElapsedTime >= 45f) || ElapsedTime >= 75f))
            {
                if (GetBuildingOfType(FactionId.Enemy, BuildingType.SiegeWorkshop, true) != null)
                {
                    int roll = _rng.Next(3);
                    if (roll == 0 && Enemy.Ore >= oreReserve + GameCatalog.GetUnit(UnitType.Sapper).TrainCostOre && QueueSapper(FactionId.Enemy)) { }
                    else if (Enemy.Ore >= oreReserve + GameCatalog.GetUnit(UnitType.Catapult).TrainCostOre && QueueCatapult(FactionId.Enemy)) { }
                    else if (Enemy.Ore >= oreReserve + GameCatalog.GetUnit(UnitType.Ballista).TrainCostOre) QueueBallista(FactionId.Enemy);
                }
                else if (forge != null && Enemy.Ore >= oreReserve + GameCatalog.GetUnit(UnitType.Ballista).TrainCostOre) QueueBallista(FactionId.Enemy);
            }
            if (GetBuildingOfType(FactionId.Enemy, BuildingType.DragonRoost, true) != null && Enemy.Ore >= oreReserve + 140 && Enemy.Timber >= 110)
            {
                if (EnemyCounterFocus == AiCounterFocus.AntiAir)
                {
                    if (!QueueGryphon(FactionId.Enemy)) QueueDragon(FactionId.Enemy);
                }
                else if (!QueueDragon(FactionId.Enemy)) QueueGryphon(FactionId.Enemy);
            }
            else if (!(ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Squire) && stables != null && Enemy.KeepTier >= 2 && (EnemyCounterFocus == AiCounterFocus.AntiAir || skyAndSiege) && Enemy.Ore >= oreReserve + GameCatalog.GetUnit(UnitType.GryphonRider).TrainCostOre)
            {
                QueueGryphon(FactionId.Enemy);
            }
            _ = workerTarget;
        }

        private void UpdateEnemyXenoProduction(BuildingEntity eKeep, int oreReserve)
        {
            // Brood Queen autonomous macro ALWAYS runs (even when supply-capped or saving Ore for Tech/Hive!)
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Faction != FactionId.Enemy || u.Type != UnitType.BroodQueen) continue;
                bool hasNeedHive = false;
                if (u.SpecialSkill2Cooldown <= 0f)
                {
                    for (int h = 0; h < Buildings.Count; h++)
                    {
                        var hb = Buildings[h];
                        if (hb.IsAlive && hb.IsConstructed && hb.Faction == FactionId.Enemy && hb.Type == BuildingType.Overhive
                            && hb.LarvaCharges <= 2 && Vec2.Distance(u.Position, hb.Center) <= 680f)
                        { hasNeedHive = true; break; }
                    }
                }
                if (hasNeedHive)
                    CastUnitSpecial2(u.Id);
                else if (u.SpecialSkill1Cooldown <= 0f)
                {
                    UnitEntity? hurt = null;
                    for (int j = 0; j < Units.Count; j++)
                    {
                        var al = Units[j];
                        if (al.IsAlive && !al.IsHiddenInside && al.Faction == FactionId.Enemy && al.Id != u.Id && al.HpRatio < 0.65f && Vec2.Distance(al.Position, u.Position) <= 200f)
                        { hurt = al; break; }
                    }
                    if (hurt != null) CastUnitSpecial1(u.Id);
                }
                else if (u.CreepNodeCooldown <= 0f)
                {
                    int enemyNodes = 0;
                    float nearestNodeD = float.MaxValue;
                    for (int cn = 0; cn < CreepNodes.Count; cn++)
                    {
                        if (CreepNodes[cn].IsAlive && CreepNodes[cn].Faction == FactionId.Enemy)
                        {
                            enemyNodes++;
                            float nd = Vec2.Distance(u.Position, CreepNodes[cn].Position);
                            if (nd < nearestNodeD) nearestNodeD = nd;
                        }
                    }
                    if (enemyNodes < 4)
                    {
                        Vec2 creepGoal = _enemyRallyPos.LengthSquared() > 1f ? _enemyRallyPos : eKeep.Center + new Vec2(-220f, 160f);
                        if (Vec2.Distance(u.Position, eKeep.Center) >= 240f && nearestNodeD >= 220f) OrderPlantCreepNode(u.Id);
                        else if (u.State == UnitState.Idle) { u.ManualMoveTarget = creepGoal; u.State = UnitState.Moving; AssignPath(u, creepGoal); }
                    }
                }
            }

            RefreshPopulation();
            if (ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Squire && GetCombatArmyCount(FactionId.Enemy) >= 6) return;
            if (ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Lord && GetCombatArmyCount(FactionId.Enemy) >= 18) return;
            if (EnemyArmyProducedCount < 3) oreReserve = 0;
            int maxQueuesThisTick = ActiveMissionId == 0
                ? (Difficulty == SkirmishDifficulty.Squire ? 1 : (Difficulty == SkirmishDifficulty.Lord ? 2 : 3))
                : (Difficulty == SkirmishDifficulty.Squire ? 1 : (Difficulty == SkirmishDifficulty.Lord ? 2 : 3));
            int queuedThisTick = 0;
            bool CanQueueXeno(UnitType ut) => Enemy.PopUsed < Enemy.PopCap && Enemy.Ore >= oreReserve + GameCatalog.GetUnit(ut).TrainCostOre;
            bool TryQueueXeno(UnitType ut)
            {
                if (queuedThisTick >= maxQueuesThisTick || !CanQueueXeno(ut) || !QueueXenoUnit(FactionId.Enemy, ut)) return false;
                queuedThisTick++;
                return true;
            }
            if (Enemy.PopUsed >= Enemy.PopCap || Enemy.Ore < oreReserve + 35) return;
            if (EnemyCounterFocus == AiCounterFocus.AntiAir)
            {
                if (GetBuildingOfType(FactionId.Enemy, BuildingType.BioSpire, true) != null)
                {
                    if (!TryQueueXeno(UnitType.WraithScreecher)) TryQueueXeno(UnitType.Mutalisk);
                }
                if (Enemy.KeepTier >= 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.AbyssalDen, true) != null && CountUnitType(FactionId.Enemy, UnitType.BroodQueen) < 3)
                    TryQueueXeno(UnitType.BroodQueen);
                if (GetBuildingOfType(FactionId.Enemy, BuildingType.SporeNest, true) != null)
                {
                    if (Enemy.KeepTier >= 2 && Enemy.Ore >= oreReserve + 75) TryQueueXeno(UnitType.PlasmaMantis);
                    else TryQueueXeno(UnitType.AcidSpitter);
                    if (Enemy.Ore >= oreReserve + 120) TryQueueXeno(UnitType.AcidSpitter);
                }
                if (queuedThisTick > 0) return; // Fall through to ground core if AA structures were razed!
            }
            if (GetBuildingOfType(FactionId.Enemy, BuildingType.ChitinFoundry, true) != null)
            {
                if (Enemy.KeepTier >= 2 && CountUnitType(FactionId.Enemy, UnitType.ArtilleryBeetle) < 2)
                    TryQueueXeno(UnitType.ArtilleryBeetle);
                if (CountUnitType(FactionId.Enemy, UnitType.CarapaceCharger) < 3)
                    TryQueueXeno(UnitType.CarapaceCharger);
            }
            if (Enemy.KeepTier >= 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.AbyssalDen, true) != null)
            {
                int roll = _rng.Next(3);
                if ((roll == 0 || (Difficulty != SkirmishDifficulty.Squire && EnemyStrategy == AiStrategyStyle.TechAirSiege && CountUnitType(FactionId.Enemy, UnitType.Broodlord) < 3)) && TryQueueXeno(UnitType.Broodlord)) { }
                else if (CountUnitType(FactionId.Enemy, UnitType.BroodQueen) < 2 && TryQueueXeno(UnitType.BroodQueen)) { }
                else if (TryQueueXeno(UnitType.HiveLeviathan)) { }
                else TryQueueXeno(UnitType.Broodlord);
            }
            int mutaCap = (Difficulty != SkirmishDifficulty.Squire && EnemyStrategy == AiStrategyStyle.TechAirSiege) ? 5 : 3;
            if (GetBuildingOfType(FactionId.Enemy, BuildingType.BioSpire, true) != null &&
                (EnemyCounterFocus == AiCounterFocus.AntiAir || (Enemy.KeepTier >= 2 && CountUnitType(FactionId.Enemy, UnitType.Mutalisk) < mutaCap)))
                TryQueueXeno(UnitType.Mutalisk);
            int pTowerCnt = CountBuildingsOfType(FactionId.Player, BuildingType.Watchtower)
                + CountBuildingsOfType(FactionId.Player, BuildingType.SpineCrawler)
                + CountBuildingsOfType(FactionId.Player, BuildingType.SporeCannon);
            bool swarmSurge = Enemy.Doctrine == CommanderDoctrine.SwarmSurge;
            bool apexBrood = Enemy.Doctrine == CommanderDoctrine.ApexBrood;
            int bomberCap = swarmSurge ? 3 : 2;
            if ((EnemyCounterFocus == AiCounterFocus.AntiTurret || _enemyNeedsSiege || pTowerCnt >= 2 || swarmSurge) && GetBuildingOfType(FactionId.Enemy, BuildingType.SpawningPool, true) != null && CountUnitType(FactionId.Enemy, UnitType.BileBomber) < bomberCap)
                TryQueueXeno(UnitType.BileBomber);
            int cerebrateCap = (Difficulty != SkirmishDifficulty.Squire && _enemyNeedsDetection) ? 3 : 2;
            if (Enemy.KeepTier >= 2 && CountUnitType(FactionId.Enemy, UnitType.Cerebrate) < cerebrateCap)
                TryQueueXeno(UnitType.Cerebrate);
            if (Enemy.KeepTier >= 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.SpawningPool, true) != null && _rng.Next(4) == 0)
                TryQueueXeno(UnitType.VoidStinger);
            if (GetBuildingOfType(FactionId.Enemy, BuildingType.SporeNest, true) != null)
            {
                if (Enemy.KeepTier >= 2 && _rng.Next(3) == 0 && TryQueueXeno(UnitType.SporeLurker)) { }
                else TryQueueXeno(UnitType.AcidSpitter);
            }
            if (GetBuildingOfType(FactionId.Enemy, BuildingType.SpawningPool, true) != null)
            {
                bool rollRavager = Enemy.KeepTier >= 2 && (apexBrood ? _rng.Next(5) < 3 : _rng.Next(3) == 0);
                if (rollRavager && TryQueueXeno(UnitType.Ravager)) { }
                else TryQueueXeno(UnitType.Scytheling);
                if (Enemy.Ore >= oreReserve + (swarmSurge ? 120 : 180))
                    TryQueueXeno(UnitType.Scytheling);
            }
        }

        private int CountUnitType(FactionId faction, UnitType type)
        {
            int c = 0;
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlive && Units[i].Faction == faction && Units[i].Type == type) c++;
            return c;
        }

        private void UpdateEnemyTactics(BuildingEntity eKeep, BuildingEntity pKeep)
        {
            // Ensure Enemy Stables always maintains a Stormrider Captain commanding its mounted wing
            if (Enemy.Race == RaceId.IronCrown && GetBuildingOfType(FactionId.Enemy, BuildingType.Stables, true) != null)
            {
                bool hasStormrider = false;
                for (int i = 0; i < Units.Count; i++)
                {
                    var u = Units[i];
                    if (u.IsAlive && u.Faction == FactionId.Enemy && u.IsLieutenant && u.LtArchetype == LieutenantArchetype.StormriderCaptain)
                    { hasStormrider = true; break; }
                }
                if (!hasStormrider)
                {
                    UnitEntity? pick = null;
                    for (int i = 0; i < Units.Count; i++)
                    {
                        var u = Units[i];
                        if (!u.IsAlive || u.IsHiddenInside || u.Faction != FactionId.Enemy || !u.Spec.IsMounted || u.IsLieutenant || u.IsHero) continue;
                        pick = u; break;
                    }
                    if (pick != null)
                    {
                        pick.Rank = OfficerRank.Lieutenant;
                        pick.LtArchetype = LieutenantArchetype.StormriderCaptain;
                        if (!pick.IsHero)
                        {
                            pick.MaxHp *= GameCatalog.LieutenantHpMult;
                            pick.Hp = pick.MaxHp;
                            pick.AttackDamage *= GameCatalog.LieutenantDamageMult;
                            pick.Name = "Crimson Outrider";
                        }
                    }
                }
            }

            // 1. Keep, Expansion & Production defense recall (+ AI Militia Bell, Lurker Burrow & Merc Hiring; off on casual Squire)
            if (Difficulty != SkirmishDifficulty.Squire && Enemy.Race == RaceId.IronCrown && Enemy.CallToArmsCooldown <= 0f && FindNearestHostileUnit(FactionId.Enemy, eKeep.Center, 340f) != null)
                TriggerCallToArms(FactionId.Enemy);

            if (Difficulty != SkirmishDifficulty.Squire && Enemy.Ore >= 240)
            {
                for (int i = 0; i < Units.Count; i++)
                {
                    var mu = Units[i];
                    if (!mu.IsAlive || mu.IsHiddenInside || mu.Faction != FactionId.Enemy || !mu.IsCombatUnit) continue;
                    if (IsUnitNearMerchant(mu))
                    {
                        if (HireMercenary(mu.Id, MercenaryKind.IroncladSellsword, FactionId.Enemy)
                            || HireMercenary(mu.Id, MercenaryKind.FrostbowOutrider, FactionId.Enemy)
                            || HireMercenary(mu.Id, MercenaryKind.PowderSapper, FactionId.Enemy))
                            break;
                    }
                }
            }

            if (Enemy.Race == RaceId.XenoHive)
            {
                for (int i = 0; i < Units.Count; i++)
                {
                    var lu = Units[i];
                    if (!lu.IsAlive || lu.IsHiddenInside || lu.HoldManualPosition || lu.Faction != FactionId.Enemy || lu.Type != UnitType.SporeLurker) continue;
                    float effLurkR = GetEffectiveUnitRange(lu);
                    float lurkFoeR = lu.IsBurrowed ? (effLurkR + 12f) : (effLurkR + 35f);
                    float lurkBldR = lu.IsBurrowed ? (effLurkR + 12f) : (effLurkR + 20f);
                    var nearFoe = FindNearestHostileUnit(FactionId.Enemy, lu.Position, lurkFoeR, lu);
                    var nearBld = nearFoe == null ? FindNearestHostileBuilding(FactionId.Enemy, lu.Position, lurkBldR) : null;
                    if (!lu.IsBurrowed && ((nearFoe != null && Vec2.Distance(lu.Position, nearFoe.Position) <= 245f) || nearBld != null))
                        ToggleBurrow(lu.Id);
                    else if (lu.IsBurrowed && nearFoe == null && nearBld == null)
                    {
                        ToggleBurrow(lu.Id);
                        if (!lu.IsBurrowed && Vec2.Distance(lu.Position, eKeep.Center) > 450f)
                            IssueUnitAttackMove(lu.Id, pKeep.Center);
                    }
                }
            }

            // Always evaluate base/expansion/worker threat EVERY tactics tick so defenders never wander away on alternating ticks!
            Vec2? threatPos = null;
            bool isKeepThreat = false;
            for (int b = 0; b < Buildings.Count; b++)
            {
                var kb = Buildings[b];
                if (!kb.IsAlive || kb.Faction != FactionId.Enemy || kb.Type is BuildingType.Hovel or BuildingType.BroodPit or BuildingType.Watchtower or BuildingType.SpineCrawler or BuildingType.SporeCannon) continue;
                bool isStronghold = kb.Type is BuildingType.Keep or BuildingType.Overhive;
                // Ignore unconstructed expansion foundations far from main Keep so a scout/boss near a fresh site never yanks the whole army home
                if (!kb.IsConstructed && Vec2.Distance(kb.Center, eKeep.Center) > 360f) continue;
                var thr = FindNearestHostileUnit(FactionId.Enemy, kb.Center, isStronghold ? 380f : 240f);
                if (thr != null)
                {
                    if (thr.Faction == FactionId.Neutral && thr.State != UnitState.Combat && thr.TargetBuildingId != kb.Id) continue;
                    if (isStronghold) { threatPos = thr.Position; isKeepThreat = true; break; }
                    if (!threatPos.HasValue) threatPos = thr.Position;
                }
            }
            if (!threatPos.HasValue && Difficulty != SkirmishDifficulty.Squire)
            {
                var (eAlertT, eAlertPos, eAlertCat) = GetAlertState(FactionId.Enemy);
                if (eAlertT > 0f && eAlertCat is AlertCategory.Workers or AlertCategory.Keep or AlertCategory.Expansion or AlertCategory.BaseBuilding)
                {
                    var wThreat = FindNearestHostileUnit(FactionId.Enemy, eAlertPos, 280f);
                    if (wThreat != null)
                    {
                        threatPos = wThreat.Position;
                        if (eAlertCat == AlertCategory.Keep) isKeepThreat = true;
                    }
                    else if (eAlertCat is AlertCategory.Keep or AlertCategory.Expansion or AlertCategory.BaseBuilding)
                    {
                        // Stealthed SporeLurker or out-of-sight Siege attacking base: sweep defenders ~150px toward attacker lane to bring detectors in range!
                        Vec2 sweepDir = (pKeep.Center - eAlertPos).LengthSquared() > 1f ? (pKeep.Center - eAlertPos).Normalized() : new Vec2(-1f, 0f);
                        threatPos = eAlertPos + sweepDir * 150f;
                        if (eAlertCat == AlertCategory.Keep) isKeepThreat = true;
                    }
                }
            }
            bool keepUnderThreat = threatPos.HasValue;
            if (threatPos.HasValue && _enemyRecallCooldown <= 0f)
            {
                _enemyRecallCooldown = 2.5f;
                bool starterMission = ActiveMissionId > 0 && CampaignCatalog.GetMission(ActiveMissionId)?.GentleStarterMission == true;
                bool fullMapRecall = isKeepThreat && !starterMission;
                int recalled = 0;
                float maxRecallDist = fullMapRecall ? float.MaxValue : 1050f;
                for (int i = 0; i < Units.Count && recalled < (fullMapRecall ? 20 : 16); i++)
                {
                    var u = Units[i];
                    if (!u.IsAlive || u.Faction != FactionId.Enemy || !u.IsCombatUnit || u.IsHiddenInside || u.HoldManualPosition) continue;
                    if (!fullMapRecall && u.IsHero) continue;
                    if (u.State is UnitState.TrainingInside or UnitState.EnteringTraining or UnitState.Retreating) continue;
                    float distToThreat = Vec2.Distance(u.Position, threatPos.Value);
                    if (isKeepThreat && u.IsHero && distToThreat > 720f)
                    {
                        int tpIdx = u.Consumables.IndexOf(HeroConsumableKind.TownPortal);
                        if (tpIdx >= 0 && UseHeroConsumable(u.Id, tpIdx)) { recalled++; continue; }
                    }
                    if (distToThreat <= maxRecallDist)
                    {
                        if (u.IsBurrowed) ToggleBurrow(u.Id);
                        ClearTransientOrders(u);
                        u.AttackMoveTarget = threatPos.Value;
                        u.State = UnitState.Moving;
                        AssignPath(u, threatPos.Value);
                        u.TargetUnitId = -1;
                        u.TargetBuildingId = -1;
                        recalled++;
                    }
                }
            }

            // 2. Tactical Retreat for wounded Heroes & badly outnumbered skirmish groups
            UnitEntity? enemyHero = null;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.Faction != FactionId.Enemy || !u.IsCombatUnit || u.IsHiddenInside) continue;
                if (u.IsHero)
                {
                    enemyHero = u;
                    // Auto-pick Lv.3 & Lv.6 Talents so rival AI Heroes stay competitive
                    if (u.HeroLevel >= 3 && u.TalentTier1 == HeroTalent.None)
                    {
                        HeroTalent t1 = (u.Spec.IsRanged || u.HeroLineage is HeroLineage.Archmage or HeroLineage.Shadowstalker or HeroLineage.VenomMatriarch or HeroLineage.ElderCerebrate)
                            ? HeroTalent.ArcaneSwiftness
                            : HeroTalent.VanguardMight;
                        ChooseHeroTalent(u.Id, t1);
                    }
                    if (u.HeroLevel >= 6 && u.TalentTier2 == HeroTalent.None)
                    {
                        HeroTalent t2 = Enemy.AliveUnits >= 8 ? HeroTalent.WarcallerAura : HeroTalent.TitanResilience;
                        ChooseHeroTalent(u.Id, t2);
                    }
                    // Smart Enemy Hero AoE ability & Ultimate usage when engaged or pressured!
                    int heroCloseFoes = 0;
                    if (u.State == UnitState.Combat)
                    {
                        float skillEvalR = MathF.Max(185f, u.Spec.AttackRange + 40f);
                        for (int jf = 0; jf < Units.Count; jf++)
                        {
                            var foe = Units[jf];
                            if (foe.IsAlive && !foe.IsHiddenInside && AreHostile(u.Faction, foe.Faction) && Vec2.Distance(u.Position, foe.Position) <= skillEvalR)
                                heroCloseFoes++;
                        }
                        if (Difficulty != SkirmishDifficulty.Squire && u.HeroLevel >= 6 && u.HeroUltCooldown <= 0f
                            && u.HeroLineage is HeroLineage.Warlord or HeroLineage.ApexBehemoth
                            && heroCloseFoes >= 1 && u.HpRatio < 0.45f)
                        {
                            CastHeroUltimate(u.Id);
                        }
                    }
                    if (u.State == UnitState.Combat && u.Consumables.Count > 0)
                    {
                        int protIdx = u.Consumables.IndexOf(HeroConsumableKind.ScrollOfProtection);
                        if (protIdx >= 0 && (u.HpRatio < 0.72f || heroCloseFoes >= 2)) UseHeroConsumable(u.Id, protIdx);
                    }
                    if (u.HpRatio < 0.42f && u.Consumables.Count > 0)
                    {
                        int salveIdx = u.Consumables.IndexOf(HeroConsumableKind.HealingSalve);
                        if (salveIdx >= 0) UseHeroConsumable(u.Id, salveIdx);
                    }
                    if (u.HpRatio < 0.20f && Vec2.Distance(u.Position, eKeep.Center) > 420f && u.Consumables.Count > 0)
                    {
                        int tpIdx = u.Consumables.IndexOf(HeroConsumableKind.TownPortal);
                        if (tpIdx >= 0 && UseHeroConsumable(u.Id, tpIdx)) continue;
                    }
                    if (Enemy.Ore >= 165 && IsHeroNearMerchant(u) && (!u.HasVenomOrb || u.Consumables.Count < 2))
                    {
                        if (!u.HasVenomOrb) BuyMerchantItem(u.Id, MerchantItemKind.OrbOfVenom);
                        else if (!u.Consumables.Contains(HeroConsumableKind.HealingSalve)) BuyMerchantItem(u.Id, MerchantItemKind.HealingSalve);
                        else if (!u.Consumables.Contains(HeroConsumableKind.TownPortal)) BuyMerchantItem(u.Id, MerchantItemKind.TownPortal);
                    }
                    // Immediate close Relic pickup (<= 280px) for ANY healthy Enemy Hero, decoupled from creep cooldown!
                    if (!keepUnderThreat && u.HpRatio >= 0.65f && u.State is UnitState.Idle or UnitState.Moving)
                    {
                        for (int r = 0; r < RelicDrops.Count; r++)
                        {
                            var rd = RelicDrops[r];
                            if (rd.Collected || rd.IsObjectiveRelic) continue;
                            if (!GameCatalog.IsInstantConsumableRelic(rd.Kind) && u.Relics.Count >= GameCatalog.MaxRelicsPerHero) continue;
                            if (Vec2.Distance(u.Position, rd.Position) <= 280f)
                            {
                                IssueUnitAttackMove(u.Id, rd.Position);
                                break;
                            }
                        }
                    }
                    if (u.State != UnitState.Retreating && u.Hp < u.MaxHp * 0.28f && Vec2.Distance(u.Position, eKeep.Center) > 220f)
                    {
                        Vec2 safeTarget = NearestPointAroundBuilding(eKeep, u.Position);
                        for (int s = 0; s < Shrines.Count; s++)
                        {
                            if (Shrines[s].Kind == ShrineKind.HealingFountain
                                && Vec2.Distance(Shrines[s].Position, u.Position) < Vec2.Distance(safeTarget, u.Position)
                                && FindNearestHostileUnit(FactionId.Enemy, Shrines[s].Position, 260f) == null)
                                safeTarget = Shrines[s].Position;
                        }
                        ClearTransientOrders(u);
                        u.TargetUnitId = -1;
                        u.TargetBuildingId = -1;
                        u.ManualMoveTarget = safeTarget;
                        u.State = UnitState.Retreating;
                        AssignPath(u, safeTarget);
                        EnemyRetreatsCount++;
                        continue;
                    }
                }
                else if (Difficulty != SkirmishDifficulty.Squire && u.State != UnitState.Retreating && !keepUnderThreat && !u.IsBurrowed && u.HpRatio < 0.35f && Vec2.Distance(u.Position, eKeep.Center) > 220f
                    && u.Type is UnitType.Ballista or UnitType.Catapult or UnitType.Dragon or UnitType.GryphonRider or UnitType.HiveLeviathan or UnitType.Broodlord or UnitType.BroodQueen or UnitType.Acolyte or UnitType.Warlock)
                {
                    Vec2 safePt = NearestPointAroundBuilding(eKeep, u.Position);
                    for (int s = 0; s < Shrines.Count; s++)
                        if (Shrines[s].Kind == ShrineKind.HealingFountain
                            && Vec2.Distance(Shrines[s].Position, u.Position) < Vec2.Distance(safePt, u.Position)
                            && FindNearestHostileUnit(FactionId.Enemy, Shrines[s].Position, 260f) == null)
                            safePt = Shrines[s].Position;
                    ClearTransientOrders(u);
                    u.TargetUnitId = -1;
                    u.TargetBuildingId = -1;
                    u.ManualMoveTarget = safePt;
                    u.State = UnitState.Retreating;
                    AssignPath(u, safePt);
                    EnemyRetreatsCount++;
                    continue;
                }
                else if (!u.IsBurrowed && Vec2.Distance(u.Position, eKeep.Center) > 360f && u.State == UnitState.Combat)
                {
                    int nearAllies = 0, nearFoes = 0;
                    for (int j = 0; j < Units.Count; j++)
                    {
                        var o = Units[j];
                        if (!o.IsAlive || o.IsHiddenInside || !o.IsCombatUnit) continue;
                        if (Vec2.Distance(u.Position, o.Position) <= 240f)
                        {
                            if (o.Faction == FactionId.Enemy) nearAllies++;
                            else if (o.Faction == FactionId.Player) nearFoes++;
                        }
                    }
                    if (nearAllies <= 3 && nearFoes >= 6)
                    {
                        ClearTransientOrders(u);
                        u.ManualMoveTarget = _enemyRallyPos;
                        u.State = UnitState.Retreating;
                        AssignPath(u, _enemyRallyPos);
                        EnemyRetreatsCount++;
                    }
                }
            }

            // Do not send offensive creeping/harass/waves while defending a threatened base
            if (keepUnderThreat) return;

            // 2b. Opportunistically clear hostile Bio-Creep Nodes encroaching near the enemy Keep
            CreepNodeEntity? nearbyCreep = null;
            float bestCreepD = 420f;
            for (int ci = 0; ci < CreepNodes.Count; ci++)
            {
                var cn = CreepNodes[ci];
                if (cn.Hp <= 0f || !AreHostile(FactionId.Enemy, cn.Faction)) continue;
                float cd = Vec2.Distance(eKeep.Center, cn.Position);
                if (cd < bestCreepD) { bestCreepD = cd; nearbyCreep = cn; }
            }
            if (nearbyCreep != null)
            {
                int sent = 0;
                for (int i = 0; i < Units.Count && sent < 2; i++)
                {
                    var u = Units[i];
                    if (!u.IsAlive || u.Faction != FactionId.Enemy || !u.IsCombatUnit || u.IsHero || u.IsHiddenInside) continue;
                    if (u.State is UnitState.Idle or UnitState.Moving && Vec2.Distance(u.Position, nearbyCreep.Position) <= 650f)
                    {
                        IssueUnitAttackMove(u.Id, nearbyCreep.Position);
                        sent++;
                    }
                }
            }

            // 3. Hero Creeping neutral camps & grabbing nearby Relics
            if (enemyHero != null && enemyHero.Hp > enemyHero.MaxHp * 0.65f && _enemyCreepTimer <= 0f)
            {
                Vec2? relicTarget = null;
                float bestRD = 950f;
                for (int r = 0; r < RelicDrops.Count; r++)
                {
                    var rd = RelicDrops[r];
                    if (rd.Collected || rd.IsObjectiveRelic) continue;
                    if (!GameCatalog.IsInstantConsumableRelic(rd.Kind) && enemyHero.Relics.Count >= GameCatalog.MaxRelicsPerHero) continue;
                    float d = Vec2.Distance(enemyHero.Position, rd.Position);
                    if (d < bestRD) { bestRD = d; relicTarget = rd.Position; }
                }
                if (relicTarget.HasValue)
                {
                    _enemyCreepTimer = 14f;
                    IssueUnitAttackMove(enemyHero.Id, relicTarget.Value);
                    EnemyCreepRunsCount++;
                }
                else
                {
                    Vec2? campTarget = null;
                    float bestCD = float.MaxValue;
                    for (int c = 0; c < _campStates.Count; c++)
                    {
                        if (_campStates[c].Rewarded) continue;
                        float d = Vec2.Distance(enemyHero.Position, _campStates[c].Center);
                        if (d < bestCD) { bestCD = d; campTarget = _campStates[c].Center; }
                    }
                    if (campTarget.HasValue)
                    {
                        _enemyCreepTimer = 26f;
                        IssueUnitAttackMove(enemyHero.Id, campTarget.Value);
                        int escorts = 0;
                        for (int i = 0; i < Units.Count && escorts < 3; i++)
                        {
                            var u = Units[i];
                            if (!u.IsAlive || u.Faction != FactionId.Enemy || !u.IsCombatUnit || u.IsHero || u.Spec.IsSiege || u.IsHiddenInside) continue;
                            if (u.State == UnitState.Idle && Vec2.Distance(u.Position, _enemyRallyPos) <= 360f)
                            {
                                IssueUnitAttackMove(u.Id, campTarget.Value);
                                escorts++;
                            }
                        }
                        EnemyCreepRunsCount++;
                    }
                }
            }

            // 3b. Uncontested Merchant Camp detour for Enemy Hero on Lord/Forsaken to stock Venom Orb / Salve / Town Portal
            if (Difficulty != SkirmishDifficulty.Squire && enemyHero != null && enemyHero.HpRatio >= 0.70f
                && enemyHero.State is UnitState.Idle or UnitState.Moving && _enemyMerchantTimer <= 0f
                && Enemy.Ore >= 175 && (!enemyHero.HasVenomOrb || enemyHero.Consumables.Count < 2))
            {
                Vec2? merchPos = null;
                float bestMD = 950f;
                for (int s = 0; s < Shrines.Count; s++)
                {
                    if (Shrines[s].Kind != ShrineKind.MerchantCamp) continue;
                    float md = Vec2.Distance(enemyHero.Position, Shrines[s].Position);
                    if (md < bestMD && FindNearestHostileUnit(FactionId.Enemy, Shrines[s].Position, 260f) == null)
                    {
                        bestMD = md;
                        merchPos = Shrines[s].Position;
                    }
                }
                if (merchPos.HasValue)
                {
                    _enemyMerchantTimer = 55f;
                    IssueUnitMove(enemyHero.Id, merchPos.Value);
                }
            }

            // 4. Flanking worker-harassment pack (Hard / Forsaken only)
            if (Difficulty == SkirmishDifficulty.Forsaken && ElapsedTime >= 80f && _enemyHarassTimer <= 0f)
            {
                var pWorker = FindAnyPlayerWorker();
                if (pWorker != null)
                {
                    int sent = 0;
                    for (int i = 0; i < Units.Count && sent < 3; i++)
                    {
                        var u = Units[i];
                        if (!u.IsAlive || u.Faction != FactionId.Enemy || !u.IsCombatUnit || u.IsHero || u.IsHiddenInside || u.HoldManualPosition) continue;
                        if (u.State is UnitState.TrainingInside or UnitState.EnteringTraining or UnitState.Retreating) continue;
                        bool fast = u.Spec.IsMounted || u.Spec.IsFlying || u.Type == UnitType.Scytheling;
                        if (!fast || Vec2.Distance(u.Position, _enemyRallyPos) > 400f) continue;
                        IssueUnitAttackMove(u.Id, pWorker.Position);
                        sent++;
                    }
                    if (sent >= 2)
                    {
                        _enemyHarassTimer = 65f;
                        EnemyHarassRunsCount++;
                    }
                }
            }

            // 5. Rally Staging & Cohesive Main Army Assault (+ decisive finisher push when supply-capped & overwhelming!)
            // If the original main Keep fell and AI fell back to an expansion Keep, re-anchor _enemyRallyPos near the surviving Keep!
            if (Vec2.Distance(_enemyRallyPos, eKeep.Center) > 460f)
            {
                Vec2 toCenter = new Vec2(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f) - eKeep.Center;
                Vec2 dir = toCenter.LengthSquared() > 1f ? toCenter.Normalized() : new Vec2(-1f, 0f);
                _enemyRallyPos = SnapWalkableWorldPos(eKeep.Center + dir * 220f, 8);
            }
            int stagedCount = 0;
            int totalEnemyCombat = 0, totalPlayerCombat = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || !u.IsCombatUnit || u.IsHiddenInside) continue;
                if (u.Faction == FactionId.Player) { totalPlayerCombat++; continue; }
                if (u.Faction != FactionId.Enemy || u.State == UnitState.Retreating || u.HoldManualPosition) continue;
                totalEnemyCombat++;
                float dRally = Vec2.Distance(u.Position, _enemyRallyPos);
                bool capturingRelay = false;
                for (int bi = 0; bi < ControlBeacons.Count; bi++)
                {
                    var cb = ControlBeacons[bi];
                    float capR = cb.Radius + 24f;
                    if (cb.Owner != FactionId.Enemy && Vec2.DistanceSquared(u.Position, cb.Position) <= capR * capR)
                    { capturingRelay = true; break; }
                }
                if (!capturingRelay && u.State == UnitState.Idle && !u.AttackMoveTarget.HasValue && !u.IsHero && !u.IsBurrowed && dRally > 220f
                    && (Vec2.Distance(u.Position, eKeep.Center) <= 520f || (Difficulty != SkirmishDifficulty.Squire && FindNearestHostileBuilding(FactionId.Enemy, u.Position, 260f) == null)))
                    IssueUnitAttackMove(u.Id, _enemyRallyPos);
                if (dRally <= 360f && u.State is UnitState.Idle or UnitState.Moving)
                    stagedCount++;
            }

            int baseMin = EnemyStrategy switch
            {
                AiStrategyStyle.Rush => 4,
                AiStrategyStyle.Turtle => 8,
                _ => Difficulty switch { SkirmishDifficulty.Squire => 5, SkirmishDifficulty.Lord => 6, _ => 6 }
            };
            // On SurviveTimer missions (M3/X3), scripted waves + Phase 2 own offensive pacing (no triple-stacking AI waves!)
            bool suppressAiAssault = ActiveMissionId > 0 && ActiveMissionGoalKind == MissionGoalKind.SurviveTimer;
            // Give casual/normal Skirmish players breathing room before the first enemy attack wave & between waves
            float skirmishFirstWaveMinTime = ActiveMissionId == 0
                ? (Difficulty switch { SkirmishDifficulty.Squire => 135f, SkirmishDifficulty.Lord => 75f, _ => 0f })
                : 0f;
            if (ElapsedTime < skirmishFirstWaveMinTime || _enemyAttackCooldown > 0f)
                suppressAiAssault = true;
            int maxWaveSize = Difficulty == SkirmishDifficulty.Squire ? 5 : 12;
            int minAttackSize = Math.Min(maxWaveSize, baseMin + Math.Min(4, _enemyAttackWaveCount));
            bool decisiveKillPush = totalEnemyCombat >= 10 && totalEnemyCombat >= totalPlayerCombat * 2 + 4 && Enemy.PopFree <= 4;
            if (decisiveKillPush && stagedCount < minAttackSize) stagedCount = minAttackSize;
            if (!suppressAiAssault && stagedCount >= minAttackSize)
            {
                // EcoExpand clears its nearest guarded expansion camp BEFORE marching across the map (skip if an unguarded natural expansion is already open!)
                if (EnemyStrategy == AiStrategyStyle.EcoExpand && Difficulty != SkirmishDifficulty.Squire && CountEnemyKeeps() < 2 && Map.ExpansionOreTiles.Count > 0)
                {
                    bool hasOpenUnguardedSite = false;
                    Vec2? expCampToClear = null;
                    float bestExpD = float.MaxValue;
                    for (int ei = 0; ei < Map.ExpansionOreTiles.Count; ei++)
                    {
                        var wp = Map.TileToWorldCenter(Map.ExpansionOreTiles[ei].X, Map.ExpansionOreTiles[ei].Y);
                        bool siteOcc = false;
                        for (int bi = 0; bi < Buildings.Count; bi++)
                        {
                            var eb = Buildings[bi];
                            if (!eb.IsAlive) continue;
                            if (eb.Faction == FactionId.Player && Vec2.Distance(eb.Center, wp) < 340f) { siteOcc = true; break; }
                            if (eb.Faction == FactionId.Enemy && eb.Type is BuildingType.Keep or BuildingType.Overhive && Vec2.Distance(eb.Center, wp) < 300f) { siteOcc = true; break; }
                        }
                        if (siteOcc) continue;
                        if (FindNearestHostileUnit(FactionId.Enemy, wp, 280f) == null)
                        { hasOpenUnguardedSite = true; break; }
                        float d = Vec2.Distance(wp, eKeep.Center);
                        if (d < bestExpD) { bestExpD = d; expCampToClear = wp; }
                    }
                    if (!hasOpenUnguardedSite && expCampToClear.HasValue)
                    {
                        _enemyExpandClearTimer = 18f;
                        int clearedSent = 0;
                        for (int i = 0; i < Units.Count && clearedSent < 7; i++)
                        {
                            var u = Units[i];
                            if (!u.IsAlive || u.Faction != FactionId.Enemy || !u.IsCombatUnit || u.IsHiddenInside || u.Spec.IsSiege) continue;
                            if (u.State is UnitState.TrainingInside or UnitState.EnteringTraining or UnitState.Retreating) continue;
                            if (u.IsHero && u.HpRatio < 0.65f) continue;
                            if (Vec2.Distance(u.Position, _enemyRallyPos) <= 460f)
                            {
                                IssueUnitAttackMove(u.Id, expCampToClear.Value);
                                clearedSent++;
                            }
                        }
                        if (clearedSent >= 4) return;
                    }
                }
                _enemyAttackWaveCount++;
                _enemyAttackCooldown = Difficulty switch { SkirmishDifficulty.Squire => 50f, SkirmishDifficulty.Lord => 32f, _ => 18f };
                Vec2 attackTarget = pKeep.Center;
                float bestTD = Vec2.Distance(eKeep.Center, pKeep.Center);
                for (int b = 0; b < Buildings.Count; b++)
                {
                    var pb = Buildings[b];
                    if (pb.IsAlive && pb.Faction == FactionId.Player && pb.Type is BuildingType.Keep or BuildingType.Overhive)
                    {
                        float d = Vec2.Distance(eKeep.Center, pb.Center);
                        if (d < bestTD) { bestTD = d; attackTarget = pb.Center; }
                    }
                }
                // Coordinated 2-Prong Flank Assault (Hard / Forsaken only; Squire & Lord march cleanly down the main lane!)
                var flankWorker = Difficulty == SkirmishDifficulty.Forsaken ? FindAnyPlayerWorker() : null;
                int flankSent = 0;
                bool keptHomeQueen = false;
                for (int i = 0; i < Units.Count; i++)
                {
                    var u = Units[i];
                    if (!u.IsAlive || u.Faction != FactionId.Enemy || !u.IsCombatUnit || u.IsHiddenInside || u.HoldManualPosition) continue;
                    if (u.State is UnitState.TrainingInside or UnitState.EnteringTraining or UnitState.Retreating) continue;
                    // Keep 1 Brood Queen at home for continuous Larva Inject & Transfuse macro
                    if (u.Type == UnitType.BroodQueen && !decisiveKillPush && !keptHomeQueen) { keptHomeQueen = true; continue; }
                    // Never march critically wounded Heroes or high-value VIPs back into meatgrinders before they recover!
                    if (!decisiveKillPush && u.IsHero && u.HpRatio < 0.65f) continue;
                    if (!decisiveKillPush && !u.IsHero && u.HpRatio < 0.55f
                        && u.Type is UnitType.Ballista or UnitType.Catapult or UnitType.Dragon or UnitType.GryphonRider or UnitType.HiveLeviathan or UnitType.Broodlord or UnitType.BroodQueen or UnitType.Acolyte or UnitType.Warlock)
                        continue;
                    if (!decisiveKillPush && Vec2.Distance(u.Position, _enemyRallyPos) > 420f) continue;
                    if (decisiveKillPush && u.IsBurrowed) ToggleBurrow(u.Id);
                    bool fastFlanker = !u.IsHero && (u.Spec.IsMounted || u.Spec.IsFlying || u.Type == UnitType.Scytheling);
                    if (flankWorker != null && fastFlanker && flankSent < 3 && _enemyAttackWaveCount >= 1 && !decisiveKillPush)
                    {
                        Vec2 flankOffset = new Vec2(flankWorker.Position.X < attackTarget.X ? -90f : 90f, flankWorker.Position.Y < attackTarget.Y ? -70f : 70f);
                        IssueUnitAttackMove(u.Id, flankWorker.Position + flankOffset * 0.35f);
                        flankSent++;
                    }
                    else
                    {
                        IssueUnitAttackMove(u.Id, attackTarget);
                    }
                }
                if (flankSent > 0) EnemyFlankAttacksCount++;
                if (_enemyAttackWaveCount == 1)
                {
                    EmitAiTaunt(eKeep.Center, Enemy.Race == RaceId.XenoHive
                        ? "HIVE MIND: The swarm marches — none survive the carapace tide!"
                        : "RIVAL LORD: Sound the horns! Forward to crush the usurper!");
                }
            }
        }

        private UnitEntity? FindAnyPlayerWorker()
        {
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == FactionId.Player && u.IsWorker && !u.IsHiddenInside) return u;
            }
            return null;
        }

        private void UpdateWeather(float dt)
        {
            _weatherTimer -= dt;
            if (_weatherTimer <= 0f)
            {
                _weatherTimer = 65f;
                _weatherStep++;
                _targetWeather = Preset switch
                {
                    MapPreset.ShatteredHighland => (_weatherStep % 5) switch { 0 => WeatherKind.Misty, 1 => WeatherKind.Storm, 2 => WeatherKind.Clear, 3 => WeatherKind.Rain, _ => WeatherKind.Clear },
                    MapPreset.CrownBasin => (_weatherStep % 5) switch { 0 => WeatherKind.Misty, 1 => WeatherKind.Rain, 2 => WeatherKind.Clear, 3 => WeatherKind.Misty, _ => WeatherKind.Storm },
                    _ => (_weatherStep % 5) switch { 0 => WeatherKind.Misty, 1 => WeatherKind.Rain, 2 => WeatherKind.Clear, 3 => WeatherKind.Storm, _ => WeatherKind.Clear }
                };
            }

            if (CurrentWeather != _targetWeather)
            {
                WeatherIntensity = Math.Max(0f, WeatherIntensity - dt / 3.5f);
                if (WeatherIntensity <= 0.01f) CurrentWeather = _targetWeather;
            }
            else
            {
                float targetInt = CurrentWeather == WeatherKind.Clear ? 0f : 1f;
                float step = dt / 6.0f;
                if (WeatherIntensity < targetInt) WeatherIntensity = Math.Min(targetInt, WeatherIntensity + step);
                else WeatherIntensity = Math.Max(targetInt, WeatherIntensity - step);
            }

            float targetWind = CurrentWeather switch
            {
                WeatherKind.Misty => 0.25f,
                WeatherKind.Rain => 0.78f,
                WeatherKind.Storm => 1.25f,
                _ => 0.35f
            };
            WindStrength += (targetWind - WindStrength) * Math.Clamp(dt * 0.65f, 0f, 1f);
        }

        private void UpdateEnemyXenoAiLogic(BuildingEntity eKeep)
        {
            RefreshPopulation();

            // Xeno AI Hero Ascension (prioritize highest-tier Cerebrate/Leviathan > Ravager/Mutalisk > AcidSpitter!; delayed on casual Skirmish Squire & early campaign T2 starts)
            bool allowXenoHeroNow = !(ActiveMissionId > 0 && ElapsedTime < 28f) && !(ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Squire && ElapsedTime < 115f);
            int maxXenoHeroes = Difficulty == SkirmishDifficulty.Forsaken ? 2 : 1;
            int curXenoHeroes = CountTotalHeroes(FactionId.Enemy);
            int neededXenoHeroOre = curXenoHeroes == 0 ? GameCatalog.HeroAscendCostOre : GameCatalog.HeroAscendCostOre + 140;
            bool allowExtraXenoHeroNow = curXenoHeroes == 0 || ElapsedTime >= 150f;
            if (Enemy.KeepTier >= 2 && allowXenoHeroNow)
            {
                if (Enemy.FallenHeroes.Count > 0 && Enemy.Ore >= Enemy.FallenHeroes[0].ReviveCostOre && ReviveFallenHero(FactionId.Enemy, 0))
                {
                    // Prioritize reviving leveled Fallen Xeno Hero over ascending a fresh Lv.1 Hero!
                }
                else if (curXenoHeroes < maxXenoHeroes && allowExtraXenoHeroNow && Enemy.Ore >= neededXenoHeroOre && curXenoHeroes < GameCatalog.MaxHeroesPerPlayer)
                {
                    UnitEntity? candidate = null;
                    int bestRank = -1;
                    for (int i = 0; i < Units.Count; i++)
                    {
                        var u = Units[i];
                        if (!u.IsAlive || u.IsHiddenInside || u.Faction != FactionId.Enemy || !u.CanAscendToHero) continue;
                        int rank = u.Type switch
                        {
                            UnitType.Cerebrate => 5,
                            UnitType.HiveLeviathan => 5,
                            UnitType.Ravager => 4,
                            UnitType.BroodQueen => 4,
                            UnitType.Mutalisk => 3,
                            _ => 1
                        };
                        if (rank > bestRank) { bestRank = rank; candidate = u; }
                    }
                    if (candidate != null && AscendToHero(candidate.Id))
                    {
                        candidate.Name = candidate.Type == UnitType.Cerebrate ? "Elder Krax'thul" : "Apex Stalker Vex";
                        if (Difficulty == SkirmishDifficulty.Forsaken)
                        {
                            candidate.HeroLevel = 2;
                            candidate.HeroXpNext = 100 + (candidate.HeroLevel - 1) * 85;
                            RecalculateHeroStats(candidate, fullHeal: true);
                        }
                        _enemyHeroAscended = true;
                        Events.Add(new SimEvent(SimEventKind.HeroAscended, candidate.Position, FactionId.Enemy, 0f, $"{candidate.Name} AWAKENS!"));
                    }
                }
            }

            int broodPits = 0;
            bool pitMorphing = false;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var eb = Buildings[i];
                if (eb.IsAlive && eb.Faction == FactionId.Enemy && eb.Type == BuildingType.BroodPit)
                {
                    broodPits++;
                    if (!eb.IsConstructed) pitMorphing = true;
                }
            }
            if (!pitMorphing && broodPits < 6 && Enemy.PopUsed >= Enemy.PopCap - 3)
            {
                if (!TryStartEnemyBuilding(BuildingType.BroodPit, eKeep.TileOrigin, -2, -3))
                {
                    for (int ki = 0; ki < Buildings.Count; ki++)
                    {
                        var ek2 = Buildings[ki];
                        if (ek2.IsAlive && ek2.Id != eKeep.Id && ek2.Faction == FactionId.Enemy && ek2.Type == BuildingType.Overhive)
                            if (TryStartEnemyBuilding(BuildingType.BroodPit, ek2.TileOrigin, -2, -3)) break;
                    }
                }
            }

            for (int i = 0; i < Buildings.Count; i++)
            {
                var eb = Buildings[i];
                if (eb.IsAlive && eb.Faction == FactionId.Enemy && eb.Spec.IsOrganic && !eb.IsConstructed && !eb.IsMorphing)
                {
                    bool droneAlreadyEnRoute = false;
                    for (int ui = 0; ui < Units.Count; ui++)
                    {
                        var eu = Units[ui];
                        if (eu.IsAlive && !eu.IsHiddenInside && eu.Faction == FactionId.Enemy && eu.Type == UnitType.Drone
                            && eu.State == UnitState.Building && eu.TargetBuildingId == eb.Id)
                        { droneAlreadyEnRoute = true; break; }
                    }
                    if (droneAlreadyEnRoute) continue;
                    var d = FindAvailableWorker(FactionId.Enemy, eb.Center, preferBuilders: true);
                    if (d != null && d.State != UnitState.Building && !IsWorkerBlockedFromBuilding(d.Id, eb.Id))
                    { ClearTransientOrders(d); d.TargetBuildingId = eb.Id; d.State = UnitState.Building; AssignPath(d, NearestPointAroundBuilding(eb, d.Position)); }
                }
            }

            float minTime = Difficulty switch { SkirmishDifficulty.Squire => 45f, SkirmishDifficulty.Lord => 24f, _ => 8f };
            if (ElapsedTime >= minTime)
            {
                int placedThisTick = 0;
                if (placedThisTick < 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.SpawningPool, false) == null)
                    if (TryStartEnemyBuilding(BuildingType.SpawningPool, eKeep.TileOrigin, 3, -1)) placedThisTick++;
                if (EnemyStrategy == AiStrategyStyle.EcoExpand && ElapsedTime >= 18f && CountEnemyKeeps() < 2)
                    if (TryBuildEnemyExpansion(eKeep)) placedThisTick++;
                if (placedThisTick < 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.MyceliumExtractor, false) == null && CountWorkers(FactionId.Enemy) >= 4)
                    if (TryStartEnemyBuilding(BuildingType.MyceliumExtractor, eKeep.TileOrigin, -5, 4)) placedThisTick++;
                if (placedThisTick < 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.SporeNest, false) == null)
                    if (TryStartEnemyBuilding(BuildingType.SporeNest, eKeep.TileOrigin, -7, 1)) placedThisTick++;
                if (placedThisTick < 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.EvoChamber, false) == null)
                    if (TryStartEnemyBuilding(BuildingType.EvoChamber, eKeep.TileOrigin, 3, 3)) placedThisTick++;
                if (placedThisTick < 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.SpawningPool, true) != null && GetBuildingOfType(FactionId.Enemy, BuildingType.ChitinFoundry, false) == null)
                    if (TryStartEnemyBuilding(BuildingType.ChitinFoundry, eKeep.TileOrigin, 6, 2)) placedThisTick++;
                bool allowXenoT2 = !(ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Squire);
                if (allowXenoT2 && Enemy.KeepTier < 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.SpawningPool, true) != null
                    && (EnemyStrategy == AiStrategyStyle.Turtle || ElapsedTime >= 24f || GetBuildingOfType(FactionId.Enemy, BuildingType.SporeNest, true) != null))
                {
                    if (!HasUpgradeInProgress(FactionId.Enemy, UpgradeKind.KeepTierUpgrade))
                        ResearchUpgrade(FactionId.Enemy, UpgradeKind.KeepTierUpgrade);
                }
                bool allowXenoT3 = !(ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Squire);
                if (allowXenoT3 && placedThisTick < 2 && Enemy.KeepTier >= 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.SynapseSpire, false) == null)
                    if (TryStartEnemyBuilding(BuildingType.SynapseSpire, eKeep.TileOrigin, -2, -5)) placedThisTick++;
                if (allowXenoT3 && placedThisTick < 2 && Enemy.KeepTier >= 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.BioSpire, false) == null)
                    if (TryStartEnemyBuilding(BuildingType.BioSpire, eKeep.TileOrigin, -4, -3)) placedThisTick++;
                bool xenoTurtle = EnemyStrategy == AiStrategyStyle.Turtle;
                bool wantXenoDetect = Difficulty != SkirmishDifficulty.Squire && _enemyNeedsDetection;
                int targetSpines = xenoTurtle ? 2 : 1;
                int targetSpores = (xenoTurtle ? 2 : 1) + (EnemyCounterFocus == AiCounterFocus.AntiAir ? 1 : 0) + (wantXenoDetect ? 1 : 0);
                if (placedThisTick < 2 && CountBuildingsOfType(FactionId.Enemy, BuildingType.SpineCrawler) < 1)
                    if (TryStartEnemyBuilding(BuildingType.SpineCrawler, eKeep.TileOrigin, -6, 6)) placedThisTick++;
                if (placedThisTick < 2 && CountBuildingsOfType(FactionId.Enemy, BuildingType.SporeCannon) < 1)
                    if (TryStartEnemyBuilding(BuildingType.SporeCannon, eKeep.TileOrigin, 4, 5)) placedThisTick++;
                if ((xenoTurtle || wantXenoDetect || EnemyCounterFocus == AiCounterFocus.AntiAir) && ElapsedTime >= (wantXenoDetect ? 14f : 22f) && CountWorkers(FactionId.Enemy) >= 4)
                {
                    if (xenoTurtle && CountBuildingsOfType(FactionId.Enemy, BuildingType.SpineCrawler) < targetSpines)
                        TryStartEnemyBuilding(BuildingType.SpineCrawler, eKeep.TileOrigin, 5, -4);
                    if (CountBuildingsOfType(FactionId.Enemy, BuildingType.SporeCannon) < targetSpores)
                        TryStartEnemyBuilding(BuildingType.SporeCannon, eKeep.TileOrigin, -5, -6);
                }
                float t3WaitXeno = Difficulty == SkirmishDifficulty.Lord ? 135f : 75f;
                if (allowXenoT3 && Enemy.KeepTier == 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.BioSpire, true) != null && ElapsedTime >= t3WaitXeno)
                {
                    if (!HasUpgradeInProgress(FactionId.Enemy, UpgradeKind.KeepTierUpgrade))
                        ResearchUpgrade(FactionId.Enemy, UpgradeKind.KeepTierUpgrade);
                }
                if (allowXenoT3 && placedThisTick < 2 && Enemy.KeepTier >= 2 && GetBuildingOfType(FactionId.Enemy, BuildingType.AbyssalDen, false) == null
                    && (Difficulty == SkirmishDifficulty.Forsaken || ElapsedTime >= (Enemy.Doctrine == CommanderDoctrine.ApexBrood ? 100f : 140f)))
                    TryStartEnemyBuilding(BuildingType.AbyssalDen, eKeep.TileOrigin, -6, -4);

                if (EnemyStrategy != AiStrategyStyle.Turtle)
                    TryBuildEnemyExpansion(eKeep);
                TryFortifyEnemyExpansions(eKeep, BuildingType.SporeCannon);
            }

            // Upgrade SpineCrawler -> VenomAcid & SporeCannon -> BioPlasma (skip on Story difficulty!)
            if (Difficulty != SkirmishDifficulty.Squire && (_enemyHeroAscended || ElapsedTime >= (EnemyStrategy == AiStrategyStyle.Turtle ? 36f : 45f)))
            {
                bool lordXenoTowerGate = Difficulty == SkirmishDifficulty.Lord && (ElapsedTime < (EnemyStrategy == AiStrategyStyle.Turtle ? 42f : 95f) || EnemyTowersUpgradedCount >= 1);
                for (int i = 0; i < Buildings.Count && !lordXenoTowerGate; i++)
                {
                    var tw = Buildings[i];
                    if (!tw.IsAlive || !tw.IsConstructed || tw.Faction != FactionId.Enemy) continue;
                    if (tw.TowerMode != TowerUpgradeMode.None || tw.PendingTowerUpgrade != TowerUpgradeMode.None) continue;
                    if (tw.Type == BuildingType.SpineCrawler)
                    {
                        if (StartTowerUpgrade(tw.Id, TowerUpgradeMode.VenomAcid, FactionId.Enemy)) { EnemyTowersUpgradedCount++; if (Difficulty == SkirmishDifficulty.Lord) break; }
                    }
                    else if (tw.Type == BuildingType.SporeCannon)
                    {
                        if (StartTowerUpgrade(tw.Id, TowerUpgradeMode.BioPlasma, FactionId.Enemy)) { EnemyTowersUpgradedCount++; if (Difficulty == SkirmishDifficulty.Lord) break; }
                    }
                }
                if (EnemyStrategy == AiStrategyStyle.Turtle && EnemyTowersUpgradedCount >= 2 && !_enemyTurtleTauntSent)
                {
                    _enemyTurtleTauntSent = true;
                    EmitAiTaunt(eKeep.Center, "HIVE MIND: Our living spines await your flesh.");
                }
            }
            if (ElapsedTime >= minTime && EnemyStrategy == AiStrategyStyle.Turtle)
                TryBuildEnemyExpansion(eKeep);

            // Xeno Evo Chamber / Spawning Pool Upgrades (skip on Squire; gentle Lv.1 cap on Lord; preserve Ore for Turtle Spine/Spore evolutions first!)
            int xenoTurtleTowerGoal = Difficulty == SkirmishDifficulty.Lord ? 1 : 2;
            bool xenoTurtleSavingTowers = EnemyStrategy == AiStrategyStyle.Turtle && EnemyTowersUpgradedCount < xenoTurtleTowerGoal
                && (CountBuildingsOfType(FactionId.Enemy, BuildingType.SpineCrawler) + CountBuildingsOfType(FactionId.Enemy, BuildingType.SporeCannon)) > EnemyTowersUpgradedCount
                && Enemy.Ore < 210;
            bool allowXenoTechUpg = Difficulty == SkirmishDifficulty.Forsaken || (Difficulty == SkirmishDifficulty.Lord && ElapsedTime >= 95f);
            if (Difficulty != SkirmishDifficulty.Squire && allowXenoTechUpg && !xenoTurtleSavingTowers && GetBuildingOfType(FactionId.Enemy, BuildingType.EvoChamber, true) != null)
            {
                int targetWeapArm = Difficulty == SkirmishDifficulty.Lord ? 1 : (Enemy.KeepTier >= 3 ? GameCatalog.MaxUpgradeLevel : 2);
                int targetMasonry = (Difficulty == SkirmishDifficulty.Forsaken && Enemy.KeepTier >= 3) ? GameCatalog.MaxBuildingMagicLevel : 1;
                int targetArc = (Difficulty == SkirmishDifficulty.Forsaken && Enemy.KeepTier >= 3) ? GameCatalog.MaxBuildingMagicLevel : 1;
                if (EnemyStrategy == AiStrategyStyle.Turtle && Enemy.ArmorUpgradeLevel < targetWeapArm) ResearchUpgrade(FactionId.Enemy, UpgradeKind.Armor);
                else if (Enemy.WeaponUpgradeLevel < targetWeapArm) ResearchUpgrade(FactionId.Enemy, UpgradeKind.Weapons);
                else if (Enemy.ArmorUpgradeLevel < targetWeapArm) ResearchUpgrade(FactionId.Enemy, UpgradeKind.Armor);
                else if (Enemy.ArcaneUpgradeLevel < targetArc) ResearchUpgrade(FactionId.Enemy, UpgradeKind.ArcaneMastery);
                else if (Enemy.TimberAxesLevel < 1) ResearchUpgrade(FactionId.Enemy, UpgradeKind.TimberAxes);
                else if (Enemy.MasonryUpgradeLevel < targetMasonry) ResearchUpgrade(FactionId.Enemy, UpgradeKind.FortifiedMasonry);
                else if (Enemy.KeepTier >= 2 && Enemy.SanctuaryUpgradeLevel < targetMasonry) ResearchUpgrade(FactionId.Enemy, UpgradeKind.SacredVigor);
                else if (Difficulty == SkirmishDifficulty.Forsaken && Enemy.KeepTier >= 2 && Enemy.SiegeEngineeringLevel < 1 && (GetBuildingOfType(FactionId.Enemy, BuildingType.SporeNest, true) != null || GetBuildingOfType(FactionId.Enemy, BuildingType.AbyssalDen, true) != null))
                    ResearchUpgrade(FactionId.Enemy, UpgradeKind.SiegeEngineering);
            }
            if (Difficulty == SkirmishDifficulty.Forsaken && !xenoTurtleSavingTowers && GetBuildingOfType(FactionId.Enemy, BuildingType.SpawningPool, true) != null && Enemy.KeepTier >= 2 && Enemy.BattleTacticsLevel < 1)
                ResearchUpgrade(FactionId.Enemy, UpgradeKind.BattleTactics);
            if (Difficulty == SkirmishDifficulty.Forsaken && allowXenoTechUpg && !xenoTurtleSavingTowers && GetBuildingOfType(FactionId.Enemy, BuildingType.BioSpire, true) != null
                && Enemy.KeepTier >= 2 && Enemy.DragonScaleLevel < 1)
                ResearchUpgrade(FactionId.Enemy, UpgradeKind.DragonfireScale);
        }

        private void TryAutoAssignRepair(FactionId faction)
        {
            BuildingEntity? damaged = null;
            float lowest = 0.75f;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive || !b.IsConstructed || b.Spec.IsOrganic || b.Faction != faction || b.HpRatio >= lowest) continue;
                if (FindNearestHostileUnit(faction, b.Center, 260f) != null) continue;
                bool alreadyBeingRepaired = false;
                for (int j = 0; j < Units.Count; j++)
                {
                    var w = Units[j];
                    if (w.IsAlive && w.Faction == faction && w.IsWorker && w.State == UnitState.Building && w.TargetBuildingId == b.Id)
                    { alreadyBeingRepaired = true; break; }
                }
                if (!alreadyBeingRepaired) { lowest = b.HpRatio; damaged = b; }
            }
            if (damaged == null) return;
            UnitEntity? helper = null;
            float bestD2 = float.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                var w = Units[i];
                if (!w.IsAlive || w.IsHiddenInside || w.Faction != faction || !w.IsWorker || w.IsMilitia || w.HoldManualPosition || w.FleeTimer > 0f) continue;
                if (w.State == UnitState.EnteringTraining || w.State == UnitState.TrainingInside) continue;
                if (IsWorkerBlockedFromBuilding(w.Id, damaged.Id)) continue;
                if (w.State != UnitState.Idle && !(w.State == UnitState.Gathering && w.AssignedDuty == WorkerDuty.GatherTimber && !w.ManualDutyOverride)) continue;
                float d2 = Vec2.DistanceSquared(w.Position, damaged.Center);
                if (w.State == UnitState.Idle) d2 *= 0.25f;
                if (d2 < bestD2) { bestD2 = d2; helper = w; }
            }
            if (helper != null)
            {
                ClearTransientOrders(helper);
                helper.TargetTile = null;
                helper.TargetUnitId = -1;
                helper.TargetBuildingId = damaged.Id;
                helper.State = UnitState.Building;
                AssignPath(helper, NearestPointAroundBuilding(damaged, helper.Position));
            }
        }

        private void CleanupDeadEntities()
        {
            for (int i = Units.Count - 1; i >= 0; i--)
            {
                if (!Units[i].IsAlive)
                {
                    int deadUid = Units[i].Id;
                    _unitsById.Remove(deadUid);
                    _workerBlockedBuilding.Remove(deadUid);
                    _workerBlockedTile.Remove(deadUid);
                    Units.RemoveAt(i);
                }
            }
            _unitsIndexCount = Units.Count;
            for (int i = Buildings.Count - 1; i >= 0; i--)
            {
                var b = Buildings[i];
                if (!b.IsAlive) { _buildingsById.Remove(b.Id); Buildings.RemoveAt(i); continue; }
                for (int ti = b.ActiveTraineeIds.Count - 1; ti >= 0; ti--)
                {
                    var tr = GetUnit(b.ActiveTraineeIds[ti]);
                    if (tr == null || !tr.IsAlive || tr.TrainingBuildingId != b.Id
                        || (tr.State != UnitState.EnteringTraining && tr.State != UnitState.TrainingInside))
                        b.ActiveTraineeIds.RemoveAt(ti);
                }
            }
            _buildingsIndexCount = Buildings.Count;
            for (int i = Commanders.Count - 1; i >= 0; i--)
            {
                var cu = GetUnit(Commanders[i].CommanderUnitId);
                if (cu == null || !cu.IsAlive) Commanders.RemoveAt(i);
            }
            if (_workerBlockedBuilding.Count > 0)
            {
                List<int>? staleB = null;
                foreach (var kv in _workerBlockedBuilding)
                {
                    if (kv.Value.UntilTime <= ElapsedTime || GetUnit(kv.Key) == null || GetBuilding(kv.Value.BuildingId) == null)
                    { staleB ??= new List<int>(); staleB.Add(kv.Key); }
                }
                if (staleB != null) for (int si = 0; si < staleB.Count; si++) _workerBlockedBuilding.Remove(staleB[si]);
            }
            if (_workerBlockedTile.Count > 0)
            {
                List<int>? staleT = null;
                foreach (var kv in _workerBlockedTile)
                {
                    if (kv.Value.UntilTime <= ElapsedTime || GetUnit(kv.Key) == null)
                    { staleT ??= new List<int>(); staleT.Add(kv.Key); }
                }
                if (staleT != null) for (int si = 0; si < staleT.Count; si++) _workerBlockedTile.Remove(staleT[si]);
            }
            for (int i = 0; i < Squads.Count; i++)
            {
                var sq = Squads[i];
                for (int mi = sq.MemberIds.Count - 1; mi >= 0; mi--)
                {
                    var m = GetUnit(sq.MemberIds[mi]);
                    if (m == null || !m.IsAlive)
                        sq.MemberIds.RemoveAt(mi);
                }
            }
            for (int i = CreepNodes.Count - 1; i >= 0; i--) if (!CreepNodes[i].IsAlive) CreepNodes.RemoveAt(i);
        }

        private void SendCampaignWaveAttackMove(UnitEntity u, Vec2 dest, bool holdManual = true)
        {
            Vec2 goal = new(Math.Clamp(dest.X, 96f, Map.WorldWidth - 96f), Math.Clamp(dest.Y, 96f, Map.WorldHeight - 96f));
            if (!u.Spec.IsFlying)
            {
                Int2 t = Map.WorldToTile(goal);
                if (!Map.IsWalkable(t.X, t.Y)) t = Map.FindNearestWalkableTile(t.X, t.Y, 6);
                goal = Map.TileToWorldCenter(t.X, t.Y);
            }
            ClearTransientOrders(u);
            u.AttackMoveTarget = goal;
            u.HoldManualPosition = holdManual;
            u.State = UnitState.Moving;
            AssignPath(u, goal);
        }

        private void UpdateCampaignEvents(float dt)
        {
            if (ActiveMissionId <= 0) return;
            var spec = CampaignCatalog.GetMission(ActiveMissionId);
            if (spec == null) return;
            var pKeep = GetKeep(FactionId.Player);
            var eKeep = GetKeep(FactionId.Enemy);
            if (pKeep == null || eKeep == null) return;

            UpdateCampaignPhase2(spec, pKeep, eKeep);

            // Targeted early vanguard raids on Veteran (light 2-unit harass at 36s) and Forsaken (full vanguard at 16s) — Squire stays untouched & casual!
            if (!_forsakenEarlyRaidSent && Difficulty == SkirmishDifficulty.Lord && ElapsedTime >= 36f
                && spec.Code is "M2" or "M4" or "M7" or "M8" or "X2" or "X6" or "X8")
            {
                _forsakenEarlyRaidSent = true;
                Vec2 raidSrc = SnapWalkableWorldPos(Vec2.Lerp(eKeep.Center, pKeep.Center, 0.35f), 8);
                UnitType[] lightRaid = Enemy.Race == RaceId.XenoHive
                    ? new[] { UnitType.Scytheling, UnitType.AcidSpitter }
                    : new[] { UnitType.Footman, UnitType.Archer };
                for (int ri = 0; ri < lightRaid.Length; ri++)
                {
                    var ru = SpawnCampaignUnitSafe(FactionId.Enemy, lightRaid[ri], raidSrc + new Vec2(ri * 26f, (ri % 2) * 24f));
                    SendCampaignWaveAttackMove(ru, pKeep.Center);
                }
                Events.Add(new SimEvent(SimEventKind.OrderIssued, raidSrc, FactionId.Enemy, 0f, "VETERAN SCOUT RAID: Enemy vanguard probing your stronghold!"));
            }
            if (!_forsakenEarlyRaidSent && Difficulty == SkirmishDifficulty.Forsaken && ElapsedTime >= 16f
                && spec.Code is "M4" or "M5" or "M6" or "M7" or "M8" or "X2" or "X4" or "X5" or "X6" or "X7" or "X8")
            {
                _forsakenEarlyRaidSent = true;
                Vec2 raidSrc = SnapWalkableWorldPos(Vec2.Lerp(eKeep.Center, pKeep.Center, 0.35f), 8);
                UnitType[] raidUnits = spec.Code switch
                {
                    "M4" => new[] { UnitType.Scytheling, UnitType.Scytheling, UnitType.AcidSpitter },
                    "M5" => new[] { UnitType.Scytheling, UnitType.Scytheling, UnitType.Ravager, UnitType.AcidSpitter },
                    "M6" => new[] { UnitType.Scytheling, UnitType.Scytheling, UnitType.AcidSpitter },
                    "M7" => new[] { UnitType.Mutalisk, UnitType.Mutalisk },
                    "M8" => new[] { UnitType.Mutalisk, UnitType.Ravager, UnitType.Ravager },
                    "X2" => new[] { UnitType.Footman, UnitType.Footman },
                    "X4" => new[] { UnitType.Footman, UnitType.Archer, UnitType.Archer },
                    "X5" => new[] { UnitType.KnightRider, UnitType.KnightRider, UnitType.Crossbowman },
                    "X6" => new[] { UnitType.GryphonRider, UnitType.KnightRider, UnitType.KnightRider },
                    "X8" => new[] { UnitType.GryphonRider, UnitType.GryphonRider, UnitType.KnightRider },
                    _ => new[] { UnitType.KnightRider, UnitType.KnightRider, UnitType.Archer }
                };
                for (int ri = 0; ri < raidUnits.Length; ri++)
                {
                    var ru = SpawnCampaignUnitSafe(FactionId.Enemy, raidUnits[ri], raidSrc + new Vec2(ri * 26f, (ri % 2) * 24f));
                    SendCampaignWaveAttackMove(ru, pKeep.Center);
                }
                Events.Add(new SimEvent(SimEventKind.OrderIssued, raidSrc, FactionId.Enemy, 0f, "FORSAKEN VANGUARD: Early enemy raid inbound!"));
            }

            if (ActiveMissionGoalKind == MissionGoalKind.SurviveTimer && !DisableEnemyAi)
            {
                _enemyWaveTimer -= dt;
                if (_enemyWaveTimer <= 0f)
                {
                    _enemyWaveIndex++;
                    bool xenoEnemy = Enemy.Race == RaceId.XenoHive;
                    float baseWaveInterval = xenoEnemy
                        ? MathF.Max(22f, 34f - _enemyWaveIndex * 2.5f)
                        : MathF.Max(19f, 29f - _enemyWaveIndex * 2.5f);
                    _enemyWaveTimer = Difficulty switch
                    {
                        SkirmishDifficulty.Squire => baseWaveInterval + 6f,
                        SkirmishDifficulty.Lord => baseWaveInterval + 3f,
                        _ => baseWaveInterval
                    };
                    int diffBonus = Difficulty == SkirmishDifficulty.Forsaken ? 1 : 0;
                    int waveCount = Math.Min(xenoEnemy ? 9 : 10, (xenoEnemy ? 3 : 4) + _enemyWaveIndex + diffBonus);
                    string waveTitle = _enemyWaveIndex switch
                    {
                        1 => "Vanguard Skirmishers",
                        2 => "Volley Line",
                        3 => "Breakers",
                        4 => "Siege Column",
                        _ => "All-Out Assault"
                    };
                    for (int wi = 0; wi < waveCount; wi++)
                    {
                        UnitType wt;
                        if (xenoEnemy)
                            wt = (_enemyWaveIndex >= 4 && wi == 0) ? UnitType.BileBomber
                                : ((_enemyWaveIndex >= 3 && wi <= 1) ? UnitType.SporeLurker
                                : (wi % 3 == 0 ? UnitType.AcidSpitter : UnitType.Scytheling));
                        else
                            wt = (_enemyWaveIndex >= 4 && wi == 0) ? UnitType.Ballista
                                : ((_enemyWaveIndex >= 3 && wi == 1 && Difficulty != SkirmishDifficulty.Squire) ? UnitType.Warlock
                                : ((_enemyWaveIndex >= 3 && wi <= 2) ? UnitType.Berserker
                                : (wi % 3 == 0 ? UnitType.Archer : UnitType.Footman)));
                        float flankShift = (_enemyWaveIndex % 2 == 0) ? -145f : -65f;
                        // Wave 3+ dual-lane pincer adds tactical tension to Holdout missions (M3/X3)
                        bool secondFlank = _enemyWaveIndex >= 3 && wi % 2 == 1;
                        Vec2 spawnPos = secondFlank
                            ? eKeep.Center + new Vec2(-210f + (wi % 3) * 26f, -95f + (wi / 3) * 24f)
                            : eKeep.Center + new Vec2(flankShift + (wi % 4) * 26f, 80f + (wi / 4) * 26f);
                        var wu = SpawnCampaignUnitSafe(FactionId.Enemy, wt, spawnPos);
                        SendCampaignWaveAttackMove(wu, pKeep.Center);
                    }
                    Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, $"WAVE {_enemyWaveIndex} INBOUND ({waveTitle}): Hold the line!"));
                }
                // Final-40s Dawn Relief Climax: allied elite reinforcements arrive to break the last siege!
                if (!_holdoutReliefSent && MissionGoalTimer > 60f && ElapsedTime >= MissionGoalTimer - 40f)
                {
                    _holdoutReliefSent = true;
                    UnitType reliefType = Player.Race == RaceId.XenoHive ? UnitType.Ravager : UnitType.RoyalGuard;
                    for (int ri = 0; ri < 2; ri++)
                        SpawnCampaignUnitSafe(FactionId.Player, reliefType, pKeep.Center + new Vec2(95f + ri * 34f, -45f));
                    RefreshPopulation();
                    Events.Add(new SimEvent(SimEventKind.HeroAscended, pKeep.Center, FactionId.Player, 0f,
                        Player.Race == RaceId.XenoHive ? "APEX RELIEF: 2 Ravagers burst forth for the final stand!" : "DAWN RELIEF: 2 Sunshield Bulwarks arrive for the final stand!"));
                }
            }

            // Veteran (Lord) & Forsaken mid-mission flanking counter-raid for exciting defensive tension (never on Story/Squire!)
            if (!_campaignCounterRaidSent
                && !_forsakenEarlyRaidSent
                && Difficulty != SkirmishDifficulty.Squire
                && spec.Id >= 4 && spec.Id != 9
                && spec.GoalKind != MissionGoalKind.SurviveTimer
                && (ElapsedTime >= 42f || eKeep.HpRatio < 0.94f || ActiveStageIndex >= 1))
            {
                _campaignCounterRaidSent = true;
                int raidCount = Difficulty == SkirmishDifficulty.Forsaken ? 4 : 3;
                bool xenoFoe = Enemy.Race == RaceId.XenoHive;
                for (int ri = 0; ri < raidCount; ri++)
                {
                    UnitType rt;
                    if (xenoFoe)
                        rt = (Difficulty == SkirmishDifficulty.Forsaken && ri == raidCount - 1) ? UnitType.Ravager
                            : (ri == 1 ? UnitType.AcidSpitter : UnitType.Scytheling);
                    else
                        rt = (Difficulty == SkirmishDifficulty.Forsaken && ri == raidCount - 1) ? UnitType.KnightRider
                            : (ri == 1 ? UnitType.Archer : UnitType.Footman);
                    var ru = SpawnCampaignUnitSafe(FactionId.Enemy, rt, eKeep.Center + new Vec2(-130f + ri * 24f, 110f - (ri & 1) * 28f));
                    SendCampaignWaveAttackMove(ru, pKeep.Center);
                }
                Events.Add(new SimEvent(SimEventKind.OrderIssued, pKeep.Center, FactionId.Enemy, raidCount,
                    xenoFoe ? "ALERT: Xeno flanking brood surging toward our stronghold!" : "ALERT: Enemy flanking column marching on our stronghold!"));
            }

            if (_campaignEventStage >= spec.CutsceneBeats.Length) return;

            var beat = spec.CutsceneBeats[_campaignEventStage];
            bool earlyObjectiveTrigger = beat.SpawnAction switch
            {
                "M5_VEXARA_AMBUSH" => MissionTargetsDestroyedCount >= 1 || MissionRelicsCollectedCount >= 1,
                "X5_DRAGONS" => eKeep.HpRatio < 0.85f,
                "X6_RELAY_GUARD" => CountOwnedRelays(FactionId.Player) >= 2,
                "M7_KRAXTHUL_FINALE" or "X7_CROWN_ARMADA" => eKeep.HpRatio < 0.65f,
                _ => false
            };
            // Event-drive key non-spawn story twists & onboarding beats so fast victories never skip them!
            if (!earlyObjectiveTrigger && _campaignEventStage >= 1)
            {
                if (spec.Id == 1 && _campaignEventStage == 1 && (CountBuildingsOfType(FactionId.Player, BuildingType.Barracks) > 0 || CountBuildingsOfType(FactionId.Player, BuildingType.Hovel) >= 2))
                    earlyObjectiveTrigger = true;
                else if (spec.Id == 9 && _campaignEventStage == 1 && (CountBuildingsOfType(FactionId.Player, BuildingType.SpawningPool) > 0 || CountBuildingsOfType(FactionId.Player, BuildingType.BroodPit) >= 2))
                    earlyObjectiveTrigger = true;
                else if (spec.Id is 1 or 9 && _campaignEventStage == 2 && GetCombatArmyCount(FactionId.Player) >= 5)
                    earlyObjectiveTrigger = true;
                else if (spec.Id is 5 or 12 && _campaignEventStage == 1 && MissionRelicsCollectedCount >= 1)
                    earlyObjectiveTrigger = true;
                else if (spec.Id == 6 && _campaignEventStage == 1 && MissionTargetsDestroyedCount >= 1)
                    earlyObjectiveTrigger = true;
                else if (spec.Id is 2 or 4 or 10 && _campaignEventStage == 1 && eKeep.HpRatio < 0.88f)
                    earlyObjectiveTrigger = true;
            }
            if (ElapsedTime < beat.TriggerTimeSec && !earlyObjectiveTrigger) return;
            if (_campaignEventStage > 0 && (string.IsNullOrEmpty(beat.SpawnAction) || ElapsedTime - beat.TriggerTimeSec < 10f))
            {
                var prevBeat = spec.CutsceneBeats[_campaignEventStage - 1];
                float prevVoiceDur = prevBeat.MinDurationSec > 0.1f ? prevBeat.MinDurationSec : 8.0f;
                float scaledVoiceGap = (prevVoiceDur + 0.8f) * MathF.Max(1f, SimSpeed);
                float minBeatGap = earlyObjectiveTrigger ? 6f : 10f;
                float effectiveGap = string.IsNullOrEmpty(beat.SpawnAction)
                    ? MathF.Max(minBeatGap, scaledVoiceGap)
                    : MathF.Max(6f, scaledVoiceGap);
                if (ElapsedTime - _lastCampaignBeatTime < effectiveGap) return;
            }
            _campaignEventStage++;
            _lastCampaignBeatTime = ElapsedTime;

            // Execute scripted mid-mission twist/reinforcement actions
            if (beat.SpawnAction == "M3_FLANK_SWARM")
            {
                int count = Difficulty == SkirmishDifficulty.Squire ? 2 : 3;
                Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "HIVE MIND: Flanking Scytheling swarm inbound!"));
                for (int i = 0; i < count; i++)
                {
                    var u = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Scytheling, eKeep.Center + new Vec2(-130f + i * 20f, 120f));
                    SendCampaignWaveAttackMove(u, pKeep.Center);
                }
            }
            else if (beat.SpawnAction == "M5_VEXARA_AMBUSH")
            {
                Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "ALERT: Brood Matriarch Vex'ara emerges!"));
                var vx = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Ravager, eKeep.Center + new Vec2(-115f, 110f));
                float hpMult = Difficulty == SkirmishDifficulty.Squire ? 1.20f : 1.40f;
                PromoteScriptedBoss(vx, CampaignHeroId.Vexara, "Vex'ara", 4, hpMult, 1.18f, 1.5f);
                SendCampaignWaveAttackMove(vx, new Vec2(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f));
            }
            else if (beat.SpawnAction == "M6_GRIFFINS")
            {
                Events.Add(new SimEvent(SimEventKind.OrderIssued, pKeep.Center, FactionId.Player, 0f, "REINFORCEMENTS: 2 Skyclaw Griffins arrived!"));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.GryphonRider, pKeep.Center + new Vec2(120f, -70f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.GryphonRider, pKeep.Center + new Vec2(155f, -50f));
            }
            else if (beat.SpawnAction == "M7_KRAXTHUL_FINALE")
            {
                Vec2 siegeTarget = FindNearestHostileUnit(FactionId.Enemy, eKeep.Center, 680f)?.Position ?? pKeep.Center;
                Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "ALERT: Elder Krax'thul & Vesperwing brood awakening!"));
                var cer = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Cerebrate, eKeep.Center + new Vec2(-80f, 100f));
                PromoteScriptedBoss(cer, CampaignHeroId.Kraxthul, "Elder Krax'thul", 6, 2.4f, 1.60f, 3f);
                SendCampaignWaveAttackMove(cer, siegeTarget);
                for (int i = 0; i < 2; i++)
                {
                    var m = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Mutalisk, eKeep.Center + new Vec2(-110f + i * 35f, 80f));
                    SendCampaignWaveAttackMove(m, siegeTarget);
                }
            }
            else if (beat.SpawnAction == "X4_BILE_DROP")
            {
                int dropCount = Difficulty == SkirmishDifficulty.Forsaken ? 1 : 2;
                Events.Add(new SimEvent(SimEventKind.OrderIssued, pKeep.Center, FactionId.Player, 0f, "HIVE MIND: Bile Bomber assault brood reinforced!"));
                for (int i = 0; i < dropCount; i++)
                    SpawnCampaignUnitSafe(FactionId.Player, UnitType.BileBomber, pKeep.Center + new Vec2(120f + i * 24f, 65f));
                if (Difficulty == SkirmishDifficulty.Forsaken)
                {
                    var bal = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Ballista, eKeep.Center + new Vec2(-85f, 60f));
                    var tmp = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Templar, eKeep.Center + new Vec2(-60f, 92f));
                    SendCampaignWaveAttackMove(bal, pKeep.Center);
                    SendCampaignWaveAttackMove(tmp, pKeep.Center);
                }
            }
            else if (beat.SpawnAction == "X5_DRAGONS")
            {
                Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "IRON CROWN: Dragonspire air sortie inbound!"));
                if (Difficulty == SkirmishDifficulty.Squire)
                {
                    var gr = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.GryphonRider, eKeep.Center + new Vec2(-105f, 95f));
                    SendCampaignWaveAttackMove(gr, pKeep.Center);
                }
                else
                {
                    var dr = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Dragon, eKeep.Center + new Vec2(-95f, 90f));
                    SendCampaignWaveAttackMove(dr, pKeep.Center);
                    for (int i = 0; i < 2; i++)
                    {
                        var gr = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.GryphonRider, eKeep.Center + new Vec2(-125f + i * 30f, 110f));
                        SendCampaignWaveAttackMove(gr, pKeep.Center);
                    }
                }
            }
            else if (beat.SpawnAction == "X6_RELAY_GUARD")
            {
                Vec2 relayGoal = new(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f);
                for (int ri = ControlBeacons.Count - 1; ri >= 0; ri--)
                    if (ControlBeacons[ri].Owner != FactionId.Player) { relayGoal = ControlBeacons[ri].Position; break; }
                Events.Add(new SimEvent(SimEventKind.OrderIssued, relayGoal, FactionId.Enemy, 0f, "IRON CROWN: Dawnstrider knights ride to retake the Relays!"));
                for (int i = 0; i < 2; i++)
                {
                    var pr = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.PaladinRider, eKeep.Center + new Vec2(-95f + i * 32f, 90f));
                    SendCampaignWaveAttackMove(pr, relayGoal);
                }
                var ly = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Spellbow, eKeep.Center + new Vec2(-115f, 115f));
                PromoteScriptedBoss(ly, CampaignHeroId.Lyra, "Archmage Lyra", 5, 2.2f, 1.50f, 3f);
                SendCampaignWaveAttackMove(ly, relayGoal);
            }
            else if (beat.SpawnAction == "X7_CROWN_ARMADA")
            {
                Vec2 siegeTarget = FindNearestHostileUnit(FactionId.Enemy, eKeep.Center, 680f)?.Position ?? pKeep.Center;
                Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "IRON CROWN: Grand Armada unleashed in defense of Valenreach!"));
                var d1 = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Dragon, eKeep.Center + new Vec2(-85f, 80f));
                SendCampaignWaveAttackMove(d1, siegeTarget);
                if (Difficulty != SkirmishDifficulty.Squire)
                {
                    var d2 = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Dragon, eKeep.Center + new Vec2(-130f, 110f));
                    SendCampaignWaveAttackMove(d2, siegeTarget);
                    var tr = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Catapult, eKeep.Center + new Vec2(-105f, 130f));
                    SendCampaignWaveAttackMove(tr, siegeTarget);
                }
            }

            Vec2 focusPos = beat.FocusEnemyBase ? eKeep.Center
                : (beat.FocusMidMap ? new Vec2(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f) : pKeep.Center);
            int panFlag = (beat.FocusEnemyBase || beat.FocusMidMap) ? 1 : 0;
            Events.Add(new SimEvent(SimEventKind.CinematicLine, focusPos, beat.SpeakerFaction, (float)beat.PortraitUnit,
                $"{beat.SpeakerName}|{beat.SpeakerTitle}|{beat.VoiceId}|{panFlag}|{beat.Dialogue}"));
        }

        private bool CanPlaceCampaignBuildingWithMargin(BuildingType type, int tx, int ty, int margin)
        {
            if (!Map.CanPlaceBuilding(type, tx, ty)) return false;
            BuildingSpec bs = GameCatalog.GetBuilding(type);
            for (int y = ty - margin; y < ty + bs.HeightTiles + margin; y++)
            {
                for (int x = tx - margin; x < tx + bs.WidthTiles + margin; x++)
                {
                    if (x >= tx && x < tx + bs.WidthTiles && y >= ty && y < ty + bs.HeightTiles) continue;
                    if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height) continue;
                    if (!Map.IsWalkable(x, y)) return false;
                }
            }
            return true;
        }

        private BuildingEntity SpawnCampaignBuildingSafe(FactionId faction, BuildingType type, Int2 desiredOrigin, bool constructed = true)
        {
            // First pass: require a 1-tile walkable breathing margin so pre-built bases NEVER seal units/heroes in a pocket!
            if (CanPlaceCampaignBuildingWithMargin(type, desiredOrigin.X, desiredOrigin.Y, 1))
                return SpawnBuilding(faction, type, desiredOrigin, constructed);
            for (int r = 1; r <= 7; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Abs(dx) != r && Math.Abs(dy) != r) continue;
                        int tx = desiredOrigin.X + dx;
                        int ty = desiredOrigin.Y + dy;
                        if (CanPlaceCampaignBuildingWithMargin(type, tx, ty, 1))
                            return SpawnBuilding(faction, type, new Int2(tx, ty), constructed);
                    }
                }
            }
            // Second pass: relax margin if map corner is genuinely tight
            if (Map.CanPlaceBuilding(type, desiredOrigin.X, desiredOrigin.Y))
                return SpawnBuilding(faction, type, desiredOrigin, constructed);
            for (int r = 1; r <= 6; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Abs(dx) != r && Math.Abs(dy) != r) continue;
                        int tx = desiredOrigin.X + dx;
                        int ty = desiredOrigin.Y + dy;
                        if (Map.CanPlaceBuilding(type, tx, ty))
                            return SpawnBuilding(faction, type, new Int2(tx, ty), constructed);
                    }
                }
            }
            // Fallback: clear non-walkable tiles under the clamped desired footprint
            BuildingSpec bs = GameCatalog.GetBuilding(type);
            int cx = Math.Clamp(desiredOrigin.X, 1, Map.Width - bs.WidthTiles - 1);
            int cy = Math.Clamp(desiredOrigin.Y, 1, Map.Height - bs.HeightTiles - 1);
            bool modified = false;
            for (int dy = 0; dy < bs.HeightTiles; dy++)
                for (int dx = 0; dx < bs.WidthTiles; dx++)
                    if (Map.GetTile(cx + dx, cy + dy) is TileKind.Forest or TileKind.OreVein or TileKind.Water or TileKind.Cliff or TileKind.Lava)
                    {
                        Map.SetTile(cx + dx, cy + dy, TileKind.Grass);
                        modified = true;
                    }
            if (modified) Map.FullTerrainRebuildNeeded = true;
            return SpawnBuilding(faction, type, new Int2(cx, cy), constructed);
        }

        private UnitEntity SpawnCampaignUnitSafe(FactionId faction, UnitType type, Vec2 desiredPos)
        {
            var spec = GameCatalog.GetUnit(type);
            Vec2 pos = spec.IsFlying ? desiredPos : SnapWalkableWorldPos(desiredPos, 10);
            // Verify non-flying starter/spawned units aren't sealed inside a building pocket
            var refKeep = faction == FactionId.Enemy ? GetKeep(FactionId.Player) : GetKeep(FactionId.Enemy);
            Vec2 refTarget = refKeep != null ? refKeep.Center : new Vec2(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f);
            if (!spec.IsFlying && Vec2.Distance(pos, refTarget) > 400f)
            {
                var p0 = Map.FindPath(pos, refTarget);
                float lastDist = p0.Count > 0 ? Vec2.Distance(p0[p0.Count - 1], refTarget) : 9999f;
                if (p0.Count <= 2 && lastDist > 400f)
                {
                    Int2 orig = Map.WorldToTile(desiredPos);
                    for (int r = 1; r <= 12; r++)
                    {
                        bool found = false;
                        for (int dy = -r; dy <= r && !found; dy++)
                        {
                            for (int dx = -r; dx <= r && !found; dx++)
                            {
                                if (Math.Abs(dx) != r && Math.Abs(dy) != r) continue;
                                int tx = orig.X + dx, ty = orig.Y + dy;
                                if (!Map.InBounds(tx, ty) || !Map.IsWalkable(tx, ty)) continue;
                                Vec2 cand = Map.TileToWorldCenter(tx, ty);
                                var pc = Map.FindPath(cand, refTarget);
                                float cd = pc.Count > 0 ? Vec2.Distance(pc[pc.Count - 1], refTarget) : 9999f;
                                if (pc.Count > 2 || cd <= 400f)
                                {
                                    pos = cand;
                                    found = true;
                                }
                            }
                        }
                        if (found) break;
                    }
                }
            }
            return SpawnUnit(faction, type, pos);
        }

        private void UpdateCampaignPhase2(MissionSpec spec, BuildingEntity pKeep, BuildingEntity eKeep)
        {
            if (_campaignPhase2Triggered) return;
            Vec2 mid = new(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f);

            switch (spec.Code)
            {
                case "M1":
                    if (ElapsedTime >= (Difficulty == SkirmishDifficulty.Forsaken ? 28f : 14f))
                    {
                        _campaignPhase2Triggered = true;
                        Vec2 m1Start = Difficulty == SkirmishDifficulty.Forsaken ? mid : Vec2.Lerp(pKeep.Center, eKeep.Center, 0.38f);
                        int m1Raid = Difficulty == SkirmishDifficulty.Squire ? 2 : 3;
                        for (int ri = 0; ri < m1Raid; ri++)
                        {
                            var ru = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, m1Start + new Vec2(75f + ri * 26f, -20f + (ri % 2) * 32f));
                            SendCampaignWaveAttackMove(ru, pKeep.Center);
                        }
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, m1Start, FactionId.Enemy, 0f, "RAIDER VANGUARD: Scouts crossing the ford — repel them!"));
                    }
                    break;
                case "M2":
                    if (ElapsedTime >= 32f || BuildingsRazedCount >= 1)
                    {
                        _campaignPhase2Triggered = true;
                        var cap = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, mid + new Vec2(95f, -15f));
                        cap.Rank = OfficerRank.Lieutenant; cap.LtArchetype = LieutenantArchetype.VanguardCaptain; cap.MaxHp = MathF.Round(cap.MaxHp * 1.40f); cap.Hp = cap.MaxHp;
                        SendCampaignWaveAttackMove(cap, pKeep.Center);
                        for (int i = 0; i < 2; i++)
                        {
                            var s = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, mid + new Vec2(120f + i * 26f, 20f));
                            SendCampaignWaveAttackMove(s, pKeep.Center);
                        }
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, mid, FactionId.Enemy, 0f, "CRIMSON CAPTAIN: Hold Twin Fords!"));
                    }
                    break;
                case "M3":
                    if (MissionGoalTimer > 10f && ElapsedTime >= MissionGoalTimer * 0.5f)
                    {
                        _campaignPhase2Triggered = true;
                        for (int i = 0; i < 4; i++)
                        {
                            var u = SpawnCampaignUnitSafe(FactionId.Enemy, i % 2 == 0 ? UnitType.Footman : UnitType.Archer, eKeep.Center + new Vec2(-90f + i * 24f, 85f));
                            SendCampaignWaveAttackMove(u, pKeep.Center);
                        }
                        RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = RelicKind.TomeOfStrength, Position = SnapWalkableWorldPos(mid, 8) });
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, mid, FactionId.Enemy, 0f, "MIDPOINT SURGE: Defend the pass! Tome revealed at the ford!"));
                    }
                    break;
                case "M4":
                    float m4Wait = Difficulty == SkirmishDifficulty.Squire ? 85f : 55f;
                    if (ElapsedTime >= m4Wait || eKeep.HpRatio < 0.78f)
                    {
                        _campaignPhase2Triggered = true;
                        Vec2 m4Target = FindNearestHostileUnit(FactionId.Enemy, eKeep.Center, 680f)?.Position ?? pKeep.Center;
                        if (Difficulty != SkirmishDifficulty.Squire)
                        {
                            var lurker = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.SporeLurker, eKeep.Center + new Vec2(-85f, 95f));
                            SendCampaignWaveAttackMove(lurker, m4Target);
                        }
                        for (int i = 0; i < 3; i++)
                        {
                            var s = SpawnCampaignUnitSafe(FactionId.Enemy, i == 0 ? UnitType.AcidSpitter : UnitType.Scytheling, eKeep.Center + new Vec2(-115f + i * 26f, 110f));
                            SendCampaignWaveAttackMove(s, m4Target);
                        }
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "FIRST CONTACT: Spore Lurker & brood surge forward!"));
                    }
                    break;
                case "M6":
                    if (MissionTargetsDestroyedCount >= 1 || ElapsedTime >= 95f)
                    {
                        _campaignPhase2Triggered = true;
                        if (Difficulty != SkirmishDifficulty.Squire)
                        {
                            var lk = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.SporeLurker, eKeep.Center + new Vec2(-90f, 85f));
                            SendCampaignWaveAttackMove(lk, mid);
                            var sc = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Scytheling, eKeep.Center + new Vec2(-132f, 118f));
                            SendCampaignWaveAttackMove(sc, mid);
                        }
                        var bb = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.BileBomber, eKeep.Center + new Vec2(-120f, 100f));
                        SendCampaignWaveAttackMove(bb, mid);
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "HIVE FURY: Bile Bomber & Spore Lurker counterattack!"));
                    }
                    break;
                case "M7":
                    if (ElapsedTime >= 85f || eKeep.HpRatio < 0.75f)
                    {
                        _campaignPhase2Triggered = true;
                        int mCount = Difficulty == SkirmishDifficulty.Forsaken ? 3 : 2;
                        for (int i = 0; i < mCount; i++)
                        {
                            var fl = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Mutalisk, eKeep.Center + new Vec2(-90f + i * 34f, 75f));
                            SendCampaignWaveAttackMove(fl, pKeep.Center);
                        }
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "SKY AMBUSH: Vesperwing flight sweeps from Dragonspire!"));
                    }
                    break;
                case "M5":
                    if (MissionRelicsCollectedCount >= 1)
                    {
                        _campaignPhase2Triggered = true;
                        Vec2 huntTarget = mid;
                        for (int ri = 0; ri < RelicDrops.Count; ri++)
                            if (!RelicDrops[ri].Collected && RelicDrops[ri].IsObjectiveRelic) { huntTarget = RelicDrops[ri].Position; break; }
                        for (int i = 0; i < 3; i++)
                        {
                            var u = SpawnCampaignUnitSafe(FactionId.Enemy, i == 0 ? UnitType.Ravager : UnitType.Scytheling, huntTarget + new Vec2(95f + i * 24f, -45f + (i % 2) * 30f));
                            SendCampaignWaveAttackMove(u, huntTarget);
                        }
                        if (Difficulty == SkirmishDifficulty.Forsaken)
                        {
                            var rv = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Ravager, huntTarget + new Vec2(125f, 35f));
                            SendCampaignWaveAttackMove(rv, huntTarget);
                            var sp = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.AcidSpitter, huntTarget + new Vec2(85f, 55f));
                            SendCampaignWaveAttackMove(sp, huntTarget);
                            var sc = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Scytheling, huntTarget + new Vec2(105f, -60f));
                            SendCampaignWaveAttackMove(sc, huntTarget);
                        }
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, huntTarget, FactionId.Enemy, 0f, "HIVE ALERT: Hunter brood contesting the remaining relics!"));
                    }
                    break;
                case "M8":
                    if (eKeep.HpRatio < (Difficulty == SkirmishDifficulty.Forsaken ? 0.85f : 0.65f) || ElapsedTime >= 55f)
                    {
                        _campaignPhase2Triggered = true;
                        Vec2 siegeTarget = FindNearestHostileUnit(FactionId.Enemy, eKeep.Center, 680f)?.Position ?? pKeep.Center;
                        var lev = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.HiveLeviathan, eKeep.Center + new Vec2(-70f, 95f));
                        SendCampaignWaveAttackMove(lev, siegeTarget);
                        for (int i = 0; i < 2; i++)
                        {
                            var v = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Mutalisk, eKeep.Center + new Vec2(-110f + i * 40f, 70f));
                            SendCampaignWaveAttackMove(v, siegeTarget);
                        }
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "LAST STAND: Hive Leviathan & Vesperwings awaken!"));
                    }
                    break;
                case "X1":
                    if (ElapsedTime >= (Difficulty == SkirmishDifficulty.Forsaken ? 20f : 14f))
                    {
                        _campaignPhase2Triggered = true;
                        Vec2 x1Start = Difficulty == SkirmishDifficulty.Forsaken ? mid : Vec2.Lerp(pKeep.Center, eKeep.Center, 0.38f);
                        int x1Raid = Difficulty == SkirmishDifficulty.Squire ? 2 : (Difficulty == SkirmishDifficulty.Lord ? 3 : 4);
                        for (int ri = 0; ri < x1Raid; ri++)
                        {
                            var ru = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, x1Start + new Vec2(75f + ri * 26f, -20f + (ri % 2) * 32f));
                            SendCampaignWaveAttackMove(ru, pKeep.Center);
                        }
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, x1Start, FactionId.Enemy, 0f, "BROOD SENSE: Human scout patrol approaching — devour them!"));
                    }
                    break;
                case "X2":
                    if (ElapsedTime >= 50f || Player.ConstructedHovels >= 2)
                    {
                        _campaignPhase2Triggered = true;
                        for (int i = 0; i < 2; i++)
                        {
                            var fm = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-85f + i * 26f, 85f));
                            var ar = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Archer, eKeep.Center + new Vec2(-115f + i * 26f, 105f));
                            SendCampaignWaveAttackMove(fm, pKeep.Center); SendCampaignWaveAttackMove(ar, pKeep.Center);
                        }
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "IRON CROWN: Frontier patrol probing the Hive!"));
                    }
                    break;
                case "X3":
                    if (MissionGoalTimer > 10f && ElapsedTime >= MissionGoalTimer * 0.5f)
                    {
                        _campaignPhase2Triggered = true;
                        for (int i = 0; i < 3; i++)
                        {
                            var u = SpawnCampaignUnitSafe(FactionId.Enemy, i == 0 ? UnitType.PaladinRider : UnitType.KnightRider, eKeep.Center + new Vec2(-95f + i * 28f, 90f));
                            SendCampaignWaveAttackMove(u, pKeep.Center);
                        }
                        RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = RelicKind.TomeOfWisdom, Position = SnapWalkableWorldPos(mid, 8) });
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, mid, FactionId.Enemy, 0f, "CRUSADE SURGE: Dawnstrider relief column arrives!"));
                    }
                    break;
                case "X4":
                    if (MissionRelicsCollectedCount >= 1 || (Difficulty != SkirmishDifficulty.Forsaken && ElapsedTime >= 22f))
                    {
                        _campaignPhase2Triggered = true;
                        Vec2 huntTarget = mid;
                        for (int ri = 0; ri < RelicDrops.Count; ri++)
                            if (!RelicDrops[ri].Collected && RelicDrops[ri].IsObjectiveRelic) { huntTarget = RelicDrops[ri].Position; break; }
                        if (Difficulty == SkirmishDifficulty.Squire)
                        {
                            // Bio-Spire/Spore Cannon unlock in X5 — send fair ground interceptors on Story (Squire)!
                            var f1 = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Footman, huntTarget + new Vec2(95f, -35f));
                            var a1 = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Archer, huntTarget + new Vec2(125f, -15f));
                            SendCampaignWaveAttackMove(f1, pKeep.Center);
                            SendCampaignWaveAttackMove(a1, huntTarget);
                            Events.Add(new SimEvent(SimEventKind.OrderIssued, huntTarget, FactionId.Enemy, 0f, "IRON CROWN: Royal outriders intercepting relic bearers!"));
                        }
                        else
                        {
                            var gr = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.GryphonRider, huntTarget + new Vec2(95f, -35f));
                            SendCampaignWaveAttackMove(gr, huntTarget);
                            var kn = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.KnightRider, huntTarget + new Vec2(125f, -15f));
                            SendCampaignWaveAttackMove(kn, huntTarget);
                            if (Difficulty == SkirmishDifficulty.Forsaken)
                            {
                                var cb = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Crossbowman, huntTarget + new Vec2(120f, 35f));
                                SendCampaignWaveAttackMove(cb, huntTarget);
                            }
                            Events.Add(new SimEvent(SimEventKind.OrderIssued, huntTarget, FactionId.Enemy, 0f, "IRON CROWN: Skyclaw Griffin & Sunlance outriders intercepting relic bearers!"));
                        }
                    }
                    break;
                case "X5":
                    if (MissionTargetsDestroyedCount >= 1 || ElapsedTime >= 60f)
                    {
                        _campaignPhase2Triggered = true;
                        var cat = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Catapult, eKeep.Center + new Vec2(-90f, 85f));
                        SendCampaignWaveAttackMove(cat, mid);
                        for (int i = 0; i < 2; i++)
                        {
                            var arb = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Crossbowman, eKeep.Center + new Vec2(-120f + i * 30f, 100f));
                            SendCampaignWaveAttackMove(arb, pKeep.Center);
                        }
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "IRON COUNTERFIRE: Trebuchet & Arbalests deploy!"));
                    }
                    break;
                case "X6":
                    if (eKeep.HpRatio < (Difficulty == SkirmishDifficulty.Forsaken ? 0.85f : 0.60f))
                    {
                        _campaignPhase2Triggered = true;
                        Vec2 x6Target = FindNearestHostileUnit(FactionId.Enemy, eKeep.Center, 680f)?.Position ?? pKeep.Center;
                        var dr = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Dragon, eKeep.Center + new Vec2(-70f, 90f));
                        SendCampaignWaveAttackMove(dr, x6Target);
                        for (int i = 0; i < 2; i++)
                        {
                            var kn = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.KnightRider, eKeep.Center + new Vec2(-110f + i * 34f, 105f));
                            SendCampaignWaveAttackMove(kn, x6Target);
                        }
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "ROYAL LAST STAND: Sunlance Guard & Emberwyrm rally!"));
                    }
                    break;
                case "X7":
                    if (CountOwnedRelays(FactionId.Player) >= 1 || ElapsedTime >= 65f)
                    {
                        _campaignPhase2Triggered = true;
                        Vec2 relayTarget = mid;
                        for (int ri = ControlBeacons.Count - 1; ri >= 0; ri--)
                            if (ControlBeacons[ri].Owner != FactionId.Player) { relayTarget = ControlBeacons[ri].Position; break; }
                        for (int i = 0; i < 2; i++)
                        {
                            var pr = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.PaladinRider, eKeep.Center + new Vec2(-90f + i * 30f, 88f));
                            SendCampaignWaveAttackMove(pr, relayTarget);
                        }
                        var gr = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.GryphonRider, eKeep.Center + new Vec2(-75f, 65f));
                        SendCampaignWaveAttackMove(gr, relayTarget);
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, relayTarget, FactionId.Enemy, 0f, "RELAY COUNTERSTRIKE: Dawnstriders & Skyclaw Griffin rush the ridges!"));
                    }
                    break;
                case "X8":
                    if (eKeep.HpRatio < (Difficulty == SkirmishDifficulty.Forsaken ? 0.85f : 0.72f) || ElapsedTime >= 55f)
                    {
                        _campaignPhase2Triggered = true;
                        Vec2 siegeTarget = FindNearestHostileUnit(FactionId.Enemy, eKeep.Center, 680f)?.Position ?? pKeep.Center;
                        var ald = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Champion, eKeep.Center + new Vec2(-78f, 92f));
                        PromoteScriptedBoss(ald, CampaignHeroId.Aldric, "Cmdr. Aldric", 6, 2.3f, 1.45f, 3f);
                        SendCampaignWaveAttackMove(ald, siegeTarget);
                        if (Difficulty != SkirmishDifficulty.Squire)
                        {
                            var dr = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Dragon, eKeep.Center + new Vec2(-115f, 76f));
                            SendCampaignWaveAttackMove(dr, siegeTarget);
                            var cat = SpawnCampaignUnitSafe(FactionId.Enemy, UnitType.Catapult, eKeep.Center + new Vec2(-132f, 118f));
                            SendCampaignWaveAttackMove(cat, siegeTarget);
                        }
                        Events.Add(new SimEvent(SimEventKind.OrderIssued, eKeep.Center, FactionId.Enemy, 0f, "ECLIPSE CLIMAX: Cmdr. Aldric leads the last Citadel defense!"));
                    }
                    break;
            }
        }

        public void PromoteScriptedBoss(UnitEntity u, CampaignHeroId heroId, string name, int level, float hpMult, float dmgMult, float bonusArmor)
        {
            float diffHp = Difficulty switch { SkirmishDifficulty.Squire => 0.80f, SkirmishDifficulty.Lord => 1.00f, _ => 1.15f };
            float diffDmg = Difficulty switch { SkirmishDifficulty.Squire => 0.86f, SkirmishDifficulty.Lord => 1.00f, _ => 1.10f };
            u.IsHero = true;
            u.IsCustomScaledBoss = true;
            if (u.Faction == FactionId.Enemy) _enemyHeroAscended = true;
            u.CampaignHeroId = heroId;
            u.Name = name;
            u.HeroLineage = GameCatalog.LineageForUnit(u.Type);
            u.HeroLevel = level;
            u.HeroXpNext = 100 + (level - 1) * 85;
            float minBossHp = level >= 5 ? MathF.Round(580f * diffHp) : 0f;
            u.MaxHp = MathF.Max(minBossHp, MathF.Round(u.MaxHp * hpMult * diffHp));
            u.Hp = u.MaxHp;
            u.AttackDamage = MathF.Round(u.AttackDamage * dmgMult * diffDmg);
            u.Armor += bonusArmor;
        }

        private void CheckVictoryDefeat()
        {
            if (IsTutorialMode)
            {
                bool anyPlayerKeep = GetKeep(FactionId.Player) != null
                    || GetBuildingOfType(FactionId.Player, BuildingType.Keep, requireConstructed: false) != null
                    || GetBuildingOfType(FactionId.Player, BuildingType.Overhive, requireConstructed: false) != null;
                if (anyPlayerKeep) return;
            }
            if (GetKeep(FactionId.Player) == null)
            {
                Status = MatchStatus.Defeat;
                SampleTimelinePoint();
                Events.Add(new SimEvent(SimEventKind.MatchEnded, Map.TileToWorldCenter(Map.PlayerKeepTile.X, Map.PlayerKeepTile.Y), FactionId.Enemy, 0f, "DEFEAT"));
                return;
            }

            if (ActiveMissionId > 0)
            {
                bool stageDone = false;
                Vec2 donePos = GetKeep(FactionId.Player)?.Center ?? Vec2.Zero;
                if (ActiveMissionGoalKind == MissionGoalKind.SurviveTimer && ElapsedTime >= MissionGoalTimer)
                    stageDone = true;
                else if (ActiveMissionGoalKind == MissionGoalKind.CollectRelics && MissionRelicsCollectedCount >= Math.Max(1, MissionGoalTargetCount))
                    stageDone = true;
                else if (ActiveMissionGoalKind == MissionGoalKind.CaptureRelays && CountOwnedRelays(FactionId.Player) >= Math.Max(1, MissionGoalTargetCount))
                    stageDone = true;
                else if (ActiveMissionGoalKind == MissionGoalKind.DestroyStructures)
                {
                    int remaining = 0;
                    for (int i = 0; i < Buildings.Count; i++)
                        if (Buildings[i].IsAlive && Buildings[i].Faction == FactionId.Enemy && Buildings[i].Type == MissionGoalTargetBuilding) remaining++;
                    if (MissionTargetsDestroyedCount >= Math.Max(1, MissionGoalTargetCount) || remaining == 0)
                    { stageDone = true; donePos = Map.TileToWorldCenter(Map.EnemyKeepTile.X, Map.EnemyKeepTile.Y); }
                }
                else if (ActiveMissionGoalKind == MissionGoalKind.BreakWards && CountAliveWardPylons(1) == 0)
                { stageDone = true; donePos = GetKeep(FactionId.Enemy)?.Center ?? donePos; }
                else if (ActiveMissionGoalKind == MissionGoalKind.RescueGarrisons && RescuedGarrisonsCount >= Math.Max(1, MissionGoalTargetCount))
                    stageDone = true;
                else if (ActiveMissionGoalKind == MissionGoalKind.EscortConvoy && EscortArrivedCount >= Math.Max(1, MissionGoalTargetCount))
                    stageDone = true;
                else if (ActiveMissionGoalKind == MissionGoalKind.HoldRelaysTimer && StageHoldElapsed >= Math.Max(1f, MissionGoalTimer))
                    stageDone = true;
                else if (ActiveMissionGoalKind == MissionGoalKind.SlayBosses && (StageBossesSlainCount >= Math.Max(1, MissionGoalTargetCount) || CountAliveObjectiveBosses() == 0 && ElapsedTime > 3f))
                    stageDone = true;

                if (stageDone)
                {
                    AdvanceMissionStageOrWin(donePos);
                    return;
                }
            }

            if (GetKeep(FactionId.Enemy) == null && !IsSurvivalMode && AllowCurrentEarlyStrongholdVictory)
            {
                Status = MatchStatus.Victory;
                SampleTimelinePoint();
                Events.Add(new SimEvent(SimEventKind.MatchEnded, Map.TileToWorldCenter(Map.EnemyKeepTile.X, Map.EnemyKeepTile.Y), FactionId.Player, 1f, "VICTORY"));
            }
        }

        public static bool IsNeutralBoss(UnitType t) =>
            t is UnitType.ForestGolem or UnitType.EmberDrake or UnitType.VoidStalker or UnitType.BoneColossus or UnitType.MagmaBehemoth or UnitType.CrystalBasilisk;

        private void TrySpawnBroodlordScytheling(UnitEntity broodlord, Vec2 impactPos)
        {
            int activeBroodlordSpawns = 0;
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlive && Units[i].Faction == broodlord.Faction && Units[i].IsSummoned && Units[i].Name == "Broodlord Spawn")
                    activeBroodlordSpawns++;
            if (activeBroodlordSpawns >= 6) return;
            Vec2 off = new((float)(_rng.NextDouble() * 24.0 - 12.0), (float)(_rng.NextDouble() * 24.0 - 12.0));
            Int2 t = Map.WorldToTile(impactPos + off);
            if (!Map.IsWalkable(t.X, t.Y)) t = Map.FindNearestWalkableTile(t.X, t.Y, 6);
            if (!Map.IsWalkable(t.X, t.Y)) return;
            var brood = SpawnUnit(broodlord.Faction, UnitType.Scytheling, Map.TileToWorldCenter(t.X, t.Y));
            brood.IsSummoned = true;
            brood.Name = "Broodlord Spawn";
            brood.SummonLifeRemaining = 10f;
            brood.MaxHp = MathF.Round(brood.MaxHp * 0.65f);
            brood.Hp = brood.MaxHp;
        }

        private void ExecuteBossTelegraphedAbility(UnitEntity u)
        {
            Vec2 pos = u.BossTelegraphPos;
            float rad = Math.Max(72f, u.BossTelegraphRadius);
            u.AttackAnimTimer = 0.45f;
            u.AttackAnimDuration = 0.45f;
            u.IsBossSlam = true;
            if (u.Type == UnitType.ForestGolem)
            {
                DamageEnemiesInRadius(u.Faction, pos, rad, u.AttackDamage * 1.65f, applySlow: true, hitsAir: false, excludeUnitId: u.Id, attackerUnitId: u.Id);
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, pos, u.Faction, rad, "QUAKE_SLAM!"));
            }
            else if (u.Type == UnitType.EmberDrake)
            {
                DamageEnemiesInRadius(u.Faction, pos, rad, u.AttackDamage * 1.55f, applySlow: false, hitsAir: true, excludeUnitId: u.Id, attackerUnitId: u.Id);
                Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.0f, string.Format(CultureInfo.InvariantCulture, "FIRE|{0:F0}|{1:F0}", pos.X, pos.Y)));
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, pos, u.Faction, rad, "MAGMA_NOVA!"));
            }
            else if (u.Type == UnitType.VoidStalker)
            {
                Vec2 blinkPos = pos;
                if (u.ManualGuardPos.HasValue)
                {
                    Vec2 off = blinkPos - u.ManualGuardPos.Value;
                    float dist = off.Length();
                    if (dist > 250f) blinkPos = u.ManualGuardPos.Value + off * (250f / dist);
                }
                u.Position = SnapWalkableWorldPos(blinkPos, 6);
                u.Path.Clear();
                DamageEnemiesInRadius(u.Faction, u.Position, rad, u.AttackDamage * 1.90f, applySlow: true, hitsAir: false, excludeUnitId: u.Id, attackerUnitId: u.Id);
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, u.Position, u.Faction, rad, "PHASE_STRIKE!"));
            }
            else if (u.Type == UnitType.BoneColossus)
            {
                DamageEnemiesInRadius(u.Faction, pos, rad, u.AttackDamage * 1.70f, applySlow: false, hitsAir: false, excludeUnitId: u.Id, attackerUnitId: u.Id);
                u.Hp = Math.Min(u.MaxHp, u.Hp + 55f);
                u.HealFlashTimer = 0.45f;
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, pos, u.Faction, rad, "SOUL_CLEAVE!"));
            }
            else if (u.Type == UnitType.MagmaBehemoth)
            {
                DamageEnemiesInRadius(u.Faction, pos, rad + 14f, u.AttackDamage * 1.85f, applySlow: true, hitsAir: false, excludeUnitId: u.Id, attackerUnitId: u.Id);
                Events.Add(new SimEvent(SimEventKind.AttackMagic, u.Position, u.Faction, 1.3f, string.Format(CultureInfo.InvariantCulture, "FIRE|{0:F0}|{1:F0}", pos.X, pos.Y)));
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, pos, u.Faction, rad + 14f, "MOLTEN_SLAM!"));
            }
            else if (u.Type == UnitType.CrystalBasilisk)
            {
                DamageEnemiesInRadius(u.Faction, pos, rad, u.AttackDamage * 1.60f, applySlow: true, hitsAir: true, excludeUnitId: u.Id, attackerUnitId: u.Id);
                Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, pos, u.Faction, rad, "FROST_NOVA!"));
            }
        }

        public void UpdateFogOfWar(FactionId fogFaction = FactionId.Player)
        {
            float nightScale = 1f - NightFactor * 0.20f;
            Map.BeginFogUpdate();
            if ((Mutators & BattleMutator.FoglessWar) != 0)
            {
                for (int y = 0; y < Map.Height; y++)
                    for (int x = 0; x < Map.Width; x++)
                        Map.FogOfWar[Map.Index(x, y)] = FogState.Visible;
                Map.FogDirty = true;
                return;
            }
            for (int i = 0; i < Buildings.Count; i++)
                if (Buildings[i].IsAlive && Buildings[i].Faction == fogFaction)
                {
                    float bVis = Buildings[i].IsConstructed ? Buildings[i].Spec.VisionTiles : MathF.Min(2.5f, Buildings[i].Spec.VisionTiles);
                    Map.RevealCircle(Buildings[i].Center, bVis * nightScale);
                }
            for (int i = 0; i < CreepNodes.Count; i++)
                if (CreepNodes[i].IsAlive && CreepNodes[i].Faction == fogFaction)
                    Map.RevealCircle(CreepNodes[i].Position, CreepNodes[i].VisionTiles * nightScale);
            for (int i = 0; i < ControlBeacons.Count; i++)
                if (ControlBeacons[i].Owner == fogFaction)
                    Map.RevealCircle(ControlBeacons[i].Position, ControlBeacons[i].VisionTiles * nightScale);
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && !u.IsHiddenInside && u.Faction == fogFaction)
                {
                    float vs = (u.Type == UnitType.Archer || u.Type == UnitType.Spellbow || u.HeroLineage == HeroLineage.Shadowstalker) ? 0.96f : nightScale;
                    float elevBonus = (!u.Spec.IsFlying && Map.GetElevationAt(u.Position) >= 2) ? 1.5f : 0f;
                    Map.RevealCircle(u.Position, u.Spec.VisionTiles * vs + elevBonus + (u.HasRelic(RelicKind.CloakOfShadows) ? 3f : 0f));
                }
            }
        }

        public int CountWorkers(FactionId faction)
        {
            int c = 0;
            for (int i = 0; i < Units.Count; i++) if (Units[i].IsAlive && Units[i].Faction == faction && Units[i].IsWorker) c++;
            return c;
        }

        private int CountActiveGatherWorkers(FactionId faction)
        {
            int c = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && u.Faction == faction && (u.IsWorker || u.IsMilitia) && u.State != UnitState.EnteringTraining && u.State != UnitState.TrainingInside) c++;
            }
            return c;
        }

        private bool HasLumberMill(FactionId faction) => GetBuildingOfType(faction, BuildingType.LumberMill, requireConstructed: true) != null;

        private void RestoreRevivedHeroOfficerRank(UnitEntity h, FallenHeroRecord rec, FactionId faction, Vec2 anchorPos)
        {
            if (rec.Rank >= OfficerRank.Lieutenant && GetFactionSquads(faction).Count < 4)
            {
                h.Rank = OfficerRank.Lieutenant;
                h.LtArchetype = rec.LtArchetype != LieutenantArchetype.None ? rec.LtArchetype : GameCatalog.ResolveLieutenantArchetype(h);
                var revSq = new SquadEntity
                {
                    Id = _nextId++,
                    Faction = faction,
                    Name = h.Spec.IsXeno ? $"Brood {_nextSquadNumber}" : $"{_nextSquadNumber} Company",
                    LieutenantUnitId = h.Id,
                    Order = SquadOrderType.GuardCamp,
                    ZoneCenter = anchorPos,
                    ZoneRadius = 220f,
                    AttachedToCommander = true,
                    ColorIndex = (_nextSquadNumber - 1) % 4
                };
                _nextSquadNumber++;
                Squads.Add(revSq);
                h.SquadId = revSq.Id;
                var existingCmdr = GetCommander(faction);
                if (existingCmdr != null && !existingCmdr.AttachedSquadIds.Contains(revSq.Id))
                    existingCmdr.AttachedSquadIds.Add(revSq.Id);
                if (rec.Rank == OfficerRank.Commander && existingCmdr == null)
                {
                    h.Rank = OfficerRank.Commander;
                    Commanders.Add(new CommanderEntity
                    {
                        Id = _nextId++,
                        Faction = faction,
                        CommanderUnitId = h.Id,
                        Directive = CommanderDirective.DefendRealm,
                        DirectiveTarget = GetKeep(faction)?.Center ?? h.Position
                    });
                    AttachAllSquadsToCommander(faction);
                }
            }
            else if (rec.Rank == OfficerRank.Commander && GetCommander(faction) == null)
            {
                // Preserve Commander rank & global Warhorn/Directive authority even when 4 squads already exist!
                h.Rank = OfficerRank.Commander;
                h.LtArchetype = rec.LtArchetype != LieutenantArchetype.None ? rec.LtArchetype : GameCatalog.ResolveLieutenantArchetype(h);
                Commanders.Add(new CommanderEntity
                {
                    Id = _nextId++,
                    Faction = faction,
                    CommanderUnitId = h.Id,
                    Directive = CommanderDirective.DefendRealm,
                    DirectiveTarget = GetKeep(faction)?.Center ?? h.Position
                });
                AttachAllSquadsToCommander(faction);
            }
            else
            {
                h.Rank = OfficerRank.Soldier;
                h.LtArchetype = LieutenantArchetype.None;
            }
        }

        private void TryAutoJoinSquad(UnitEntity u)
        {
            if (u.IsLieutenant || u.ManualMoveTarget.HasValue || u.HoldManualPosition || u.AttackMoveTarget.HasValue) return;
            SquadEntity? best = null;
            int minMembers = int.MaxValue;
            for (int i = 0; i < Squads.Count; i++)
            {
                var sq = Squads[i];
                if (sq.Faction == u.Faction && sq.AutoRecruit && sq.MemberIds.Count < GameCatalog.MaxSquadMembers && sq.MemberIds.Count < minMembers)
                {
                    minMembers = sq.MemberIds.Count;
                    best = sq;
                }
            }
            if (best != null) AddUnitToSquad(u, best);
        }

        private UnitEntity? FindAvailableWorker(FactionId faction, Vec2 targetPos, bool preferBuilders)
        {
            var fs = GetFaction(faction);
            bool preferTimberOverOre = fs.Ore < fs.Timber;
            UnitEntity? best = null; float bestScore = float.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Faction != faction || !u.IsWorker || u.IsMilitia) continue;
                if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) continue;
                if (u.State == UnitState.Building && u.Type == UnitType.Drone)
                {
                    var morphB = GetBuilding(u.TargetBuildingId);
                    if (morphB != null && morphB.IsAlive && morphB.Spec.IsOrganic && !morphB.IsConstructed && !morphB.IsMorphing)
                        continue; // Never yank a Drone already dispatched to morph an organic building!
                }
                float bias = 0f;
                if (u.State == UnitState.Idle && !u.HoldManualPosition) bias = -520f;
                else if (u.State == UnitState.Building) bias = 900f;
                else if (u.HoldManualPosition) bias = 420f;
                else if (preferBuilders && u.AssignedDuty == WorkerDuty.BuildAndRepair) bias = -350f;
                else if (u.AssignedDuty == WorkerDuty.GatherTimber) bias = (!preferBuilders ? -120f : (preferTimberOverOre ? -90f : 0f));
                else if (preferBuilders && preferTimberOverOre && u.AssignedDuty == WorkerDuty.MineOre) bias = 60f;
                if (u.CarriedAmount > 0) bias += 260f;
                float score = Vec2.Distance(u.Position, targetPos) + bias;
                if (score < bestScore) { bestScore = score; best = u; }
            }
            return best;
        }

        private bool IsResourceTileGuardedByHostile(FactionId workerFaction, Int2 tile)
        {
            Vec2 tp = Map.TileToWorldCenter(tile.X, tile.Y);
            const float unitGuardR2 = 300f * 300f;
            for (int i = 0; i < Units.Count; i++)
            {
                var other = Units[i];
                if (!other.IsAlive || other.IsHiddenInside || other.IsWorker || !AreHostile(workerFaction, other.Faction)) continue;
                if (Vec2.DistanceSquared(tp, other.Position) <= unitGuardR2) return true;
            }
            const float towerGuardR2 = 340f * 340f;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive || !b.IsConstructed || b.Spec.AttackDamage <= 0f || !AreHostile(workerFaction, b.Faction)) continue;
                if (Vec2.DistanceSquared(tp, b.Center) <= towerGuardR2) return true;
            }
            return false;
        }

        private UnitEntity? FindAvailableWarriorForEvolution(FactionId faction, UnitType requiredType, Vec2 targetPos)
        {
            UnitEntity? best = null; float bestScore = float.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Faction != faction || u.Type != requiredType || u.IsHero || u.IsLieutenant || u.IsSummoned) continue;
                if (u.State is UnitState.EnteringTraining or UnitState.TrainingInside or UnitState.Combat or UnitState.Retreating) continue;
                if (faction == FactionId.Enemy && !DisableEnemyAi && u.AttackMoveTarget.HasValue && Vec2.Distance(u.Position, targetPos) > 520f) continue;
                float bias = u.AttackMoveTarget.HasValue ? 650f : (u.State == UnitState.Idle ? -300f : 0f);
                float d = Vec2.Distance(u.Position, targetPos) + bias;
                if (d < bestScore) { bestScore = d; best = u; }
            }
            return best;
        }

        private BuildingEntity? FindNearestDropOff(FactionId faction, Vec2 pos, TileKind? resKind = null, int excludeBlockedForWorkerId = -1)
        {
            BuildingEntity? best = null; float bestD2 = float.MaxValue;
            BuildingEntity? fallback = null; float fallbackD2 = float.MaxValue;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive || !b.IsConstructed || b.Faction != faction || !b.Spec.IsDropOff) continue;
                if (resKind == TileKind.OreVein && b.Type == BuildingType.LumberMill) continue;
                float d2 = Vec2.DistanceSquared(pos, b.Center);
                if (d2 < fallbackD2) { fallbackD2 = d2; fallback = b; }
                if (excludeBlockedForWorkerId >= 0 && IsWorkerBlockedFromBuilding(excludeBlockedForWorkerId, b.Id)) continue;
                if (d2 < bestD2) { bestD2 = d2; best = b; }
            }
            return best ?? fallback;
        }

        private BuildingEntity? FindBuildingNeedingWork(FactionId faction, Vec2 pos, int excludeWorkerId = -1)
        {
            BuildingEntity? best = null; float bestScore = float.MaxValue;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive || b.Faction != faction || (b.IsConstructed && b.Hp >= b.MaxHp) || (b.Spec.IsOrganic && (b.IsMorphing || b.IsConstructed))) continue;
                if (excludeWorkerId >= 0 && IsWorkerBlockedFromBuilding(excludeWorkerId, b.Id)) continue;
                float score = Vec2.Distance(pos, b.Center) + (b.IsConstructed ? 400f : 0f);
                if (score < bestScore) { bestScore = score; best = b; }
            }
            return best;
        }

        public bool IsUnitDetected(UnitEntity target, FactionId viewerFaction)
        {
            if (!target.IsBurrowed || target.Faction == viewerFaction) return true;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive || !b.IsConstructed || b.Faction != viewerFaction) continue;
                if (b.Type is not (BuildingType.Watchtower or BuildingType.SporeCannon or BuildingType.SpineCrawler)) continue;
                float minModeR = b.TowerMode is TowerUpgradeMode.ArcaneFrost or TowerUpgradeMode.BioPlasma
                    ? 265f
                    : (b.TowerMode == TowerUpgradeMode.VenomAcid ? 255f : 225f);
                float tr = MathF.Max(minModeR, GetEffectiveTowerRange(b));
                if (Vec2.DistanceSquared(b.Center, target.Position) <= tr * tr) return true;
            }
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Faction != viewerFaction) continue;
                float casterR = u.Type is UnitType.Cerebrate or UnitType.BroodQueen or UnitType.Acolyte
                    or UnitType.Warlock or UnitType.Champion or UnitType.Spellbow or UnitType.Templar or UnitType.PaladinRider
                    ? 185f : 95f;
                float dr = u.IsHero ? MathF.Max(195f, casterR) : casterR;
                if (Vec2.DistanceSquared(u.Position, target.Position) <= dr * dr) return true;
            }
            return false;
        }

        private List<UnitEntity> FindHostilesInRadius(FactionId myFaction, Vec2 origin, float radius, int max, UnitEntity? attacker = null)
        {
            _hostilesScratch.Clear();
            float r2 = radius * radius;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || !AreHostile(myFaction, u.Faction)) continue;
                if (attacker != null && !CanAttackUnit(attacker, u)) continue;
                float d2 = Vec2.DistanceSquared(origin, u.Position);
                if (d2 > r2) continue;
                if (!IsUnitDetected(u, myFaction)) continue;
                _hostilesScratch.Add(u);
            }
            if (_hostilesScratch.Count > 1)
            {
                _hostilesScratch.Sort((a, b) =>
                {
                    float sa = Vec2.DistanceSquared(origin, a.Position) + (a.IsWorker ? 40000f : 0f);
                    float sb = Vec2.DistanceSquared(origin, b.Position) + (b.IsWorker ? 40000f : 0f);
                    return sa.CompareTo(sb);
                });
            }
            if (_hostilesScratch.Count > max)
                _hostilesScratch.RemoveRange(max, _hostilesScratch.Count - max);
            return _hostilesScratch;
        }

        private void EmitAiTaunt(Vec2 pos, string line)
        {
            if (_enemyTauntCooldown > 0f || DisableEnemyAi || ActiveMissionId > 0 || IsSurvivalMode || IsTutorialMode) return;
            _enemyTauntCooldown = 38f;
            EnemyTauntsCount++;
            Events.Add(new SimEvent(SimEventKind.OrderIssued, pos, FactionId.Enemy, 0f, line));
        }

        private UnitEntity? FindNearestHostileUnit(FactionId myFaction, Vec2 origin, float radius, UnitEntity? attacker = null)
        {
            UnitEntity? best = null;
            float bestScore = float.MaxValue;
            float r2 = radius * radius;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || !AreHostile(myFaction, u.Faction)) continue;
                if (attacker != null && !CanAttackUnit(attacker, u)) continue;
                float d2 = Vec2.DistanceSquared(origin, u.Position);
                if (d2 > r2) continue;
                if (!IsUnitDetected(u, myFaction)) continue;
                float dist = MathF.Sqrt(d2);
                float bonus = 0f;
                if (attacker != null && attacker.IsCombatUnit)
                {
                    if (u.IsWorker)
                        bonus -= 120f; // Never chase unarmed workers while enemy soldiers are shooting!
                    else
                    {
                        float estIncoming = u.PendingIncomingDamage > 0f ? Math.Max(2f, u.PendingIncomingDamage - u.Armor * 0.55f) : 0f;
                        if ((attacker.Spec.AttackRange > 52f || attacker.Type == UnitType.BileBomber) && u.PendingIncomingDamage > 0f && (u.Hp + u.ShieldHp) - estIncoming <= 0f)
                            bonus -= 220f; // Overkill prevention aligned with flat armor mitigation
                        else if (attacker.Type == UnitType.BileBomber)
                        {
                            // BileBomber seeks dense hostile clusters instead of suiciding on lone dying units
                            int cluster = 0;
                            if (_sepBuckets.Count > 0)
                            {
                                int bcx = (int)MathF.Floor(u.Position.X / 64f);
                                int bcy = (int)MathF.Floor(u.Position.Y / 64f);
                                for (int sdy = -1; sdy <= 1 && cluster < 4; sdy++)
                                    for (int sdx = -1; sdx <= 1 && cluster < 4; sdx++)
                                    {
                                        if (!_sepBuckets.TryGetValue(SepCellKey(bcx + sdx, bcy + sdy), out var bkt)) continue;
                                        for (int bk = 0; bk < bkt.Count && cluster < 4; bk++)
                                        {
                                            int bi = bkt[bk];
                                            if (bi < 0 || bi >= Units.Count) continue;
                                            var bu = Units[bi];
                                            if (bu.Id == u.Id || !bu.IsAlive || bu.IsHiddenInside || bu.Faction != u.Faction) continue;
                                            if (Vec2.DistanceSquared(bu.Position, u.Position) <= 72f * 72f) cluster++;
                                        }
                                    }
                            }
                            bonus += cluster * 35f;
                        }
                        else if (u.HpRatio < 0.45f) bonus += 45f; // Focus-fire wounded combat enemies!
                        if (u.Type is UnitType.Acolyte or UnitType.Warlock or UnitType.BroodQueen or UnitType.Cerebrate or UnitType.Spellbow)
                            bonus += 35f; // Prioritize healers & casters
                        else if (u.Spec.IsSiege)
                            bonus += 30f; // Prioritize siege engines
                        if (!attacker.Spec.IsRanged)
                        {
                            // O(1) spatial-hash melee saturation penalty when 2+ allies already crowd a target
                            int nearbyMeleeAllies = 0;
                            if (_sepBuckets.Count > 0)
                            {
                                int ucx = (int)MathF.Floor(u.Position.X / 64f);
                                int ucy = (int)MathF.Floor(u.Position.Y / 64f);
                                for (int sdy = -1; sdy <= 1 && nearbyMeleeAllies < 6; sdy++)
                                {
                                    for (int sdx = -1; sdx <= 1 && nearbyMeleeAllies < 6; sdx++)
                                    {
                                        if (!_sepBuckets.TryGetValue(SepCellKey(ucx + sdx, ucy + sdy), out var bucket)) continue;
                                        for (int bk = 0; bk < bucket.Count && nearbyMeleeAllies < 6; bk++)
                                        {
                                            int ui = bucket[bk];
                                            if (ui < 0 || ui >= Units.Count) continue;
                                            var au = Units[ui];
                                            if (au.Id == attacker.Id || !au.IsAlive || au.IsHiddenInside || au.Faction != myFaction || au.Spec.IsRanged) continue;
                                            if (Vec2.DistanceSquared(au.Position, u.Position) <= 44f * 44f) nearbyMeleeAllies++;
                                        }
                                    }
                                }
                            }
                            else
                            {
                                for (int mi = 0; mi < Units.Count && nearbyMeleeAllies < 6; mi++)
                                {
                                    var au = Units[mi];
                                    if (au.Id == attacker.Id || !au.IsAlive || au.IsHiddenInside || au.Faction != myFaction || au.Spec.IsRanged) continue;
                                    if (Vec2.DistanceSquared(au.Position, u.Position) <= 44f * 44f) nearbyMeleeAllies++;
                                }
                            }
                            if (nearbyMeleeAllies >= 2)
                                bonus -= (nearbyMeleeAllies - 1) * 26f;
                            if (attacker.StuckTimer >= 0.22f && dist <= GetEffectiveUnitRange(attacker) + u.Spec.Radius + 24f)
                                bonus += 95f; // Stuck back-row melee cleanly switches to adjacent reachable enemy!
                        }
                    }
                    if (dist <= GetEffectiveUnitRange(attacker) + u.Spec.Radius + 10f)
                        bonus += 35f; // Hysteresis stickiness for targets already in weapon reach
                }
                float score = dist - bonus;
                if (score < bestScore) { bestScore = score; best = u; }
            }
            return best;
        }

        private BuildingEntity? FindNearestHostileBuilding(FactionId myFaction, Vec2 origin, float radius)
        {
            BuildingEntity? best = null; float bestScore = float.MaxValue;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive || !AreHostile(myFaction, b.Faction)) continue;
                float d = DistanceToBuildingFootprint(origin, b);
                if (d >= radius) continue;
                float bBonus = b.Spec.AttackDamage > 0f ? 140f
                    : (b.Type is BuildingType.Keep or BuildingType.Overhive ? 75f
                    : (b.Type is BuildingType.Hovel or BuildingType.BroodPit ? -45f : 35f));
                if (myFaction == FactionId.Player && ActiveMissionId > 0 && ActiveMissionGoalKind == MissionGoalKind.DestroyStructures && b.Type == MissionGoalTargetBuilding)
                    bBonus = MathF.Max(bBonus, 165f); // Mission target structures take top siege priority
                float score = d - bBonus;
                if (score < bestScore) { bestScore = score; best = b; }
            }
            return best;
        }

        public static bool AreAllied(FactionId a, FactionId b) =>
            a == b || (a is FactionId.Player or FactionId.Ally && b is FactionId.Player or FactionId.Ally);

        public static bool AreHostile(FactionId a, FactionId b) => !AreAllied(a, b);

        public bool HasAliveWardPylon(int groupId) => CountAliveWardPylons(groupId) > 0;

        public int CountAliveWardPylons(int groupId)
        {
            int c = 0;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.IsWardPylon && (groupId <= 0 || b.WardGroupId == groupId)) c++;
            }
            return c;
        }

        public int CountAliveObjectiveBosses()
        {
            int c = 0;
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlive && Units[i].IsBossObjective) c++;
            return c;
        }

        public BuildingEntity? GetWardedStronghold()
        {
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.ShieldNodeGroupId > 0 && HasAliveWardPylon(b.ShieldNodeGroupId)) return b;
            }
            return null;
        }

        public UnitEntity? GetPrimaryObjectiveBoss()
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlive && Units[i].IsBossObjective) return Units[i];
            return null;
        }

        public Vec2? GetPrimaryObjectiveTarget()
        {
            if (ActiveMissionId <= 0) return GetKeep(FactionId.Enemy)?.Center;
            if (ActiveMissionGoalKind == MissionGoalKind.BreakWards)
            {
                for (int i = 0; i < Buildings.Count; i++)
                    if (Buildings[i].IsAlive && Buildings[i].IsWardPylon) return Buildings[i].Center;
            }
            if (ActiveMissionGoalKind == MissionGoalKind.RescueGarrisons)
            {
                for (int i = 0; i < Units.Count; i++)
                    if (Units[i].IsAlive && Units[i].IsRescuable) return Units[i].Position;
            }
            if (ActiveMissionGoalKind == MissionGoalKind.EscortConvoy)
            {
                if (ControlBeacons.Count > 0) return ControlBeacons[0].Position;
                var ek = GetKeep(FactionId.Enemy);
                if (ek != null) return ek.Center;
            }
            if (ActiveMissionGoalKind is MissionGoalKind.CaptureRelays or MissionGoalKind.HoldRelaysTimer)
            {
                for (int i = 0; i < ControlBeacons.Count; i++)
                    if (ControlBeacons[i].Owner != FactionId.Player) return ControlBeacons[i].Position;
                if (ControlBeacons.Count > 0) return ControlBeacons[0].Position;
            }
            if (ActiveMissionGoalKind == MissionGoalKind.SlayBosses)
            {
                var boss = GetPrimaryObjectiveBoss();
                if (boss != null) return boss.Position;
            }
            if (ActiveMissionGoalKind == MissionGoalKind.DestroyStructures)
            {
                for (int i = 0; i < Buildings.Count; i++)
                    if (Buildings[i].IsAlive && Buildings[i].Faction == FactionId.Enemy && Buildings[i].Type == MissionGoalTargetBuilding)
                        return Buildings[i].Center;
            }
            if (ActiveMissionGoalKind == MissionGoalKind.CollectRelics && RelicDrops.Count > 0)
                return RelicDrops[0].Position;
            return GetKeep(FactionId.Enemy)?.Center;
        }

        private void AdvanceMissionStageOrWin(Vec2 fxPos)
        {
            if (MissionStages.Length > 0 && ActiveStageIndex + 1 < MissionStages.Length)
            {
                ActiveStageIndex++;
                var st = MissionStages[ActiveStageIndex];
                ActiveMissionGoalKind = st.GoalKind;
                MissionGoalTargetCount = st.GoalTargetCount;
                MissionGoalTimer = st.GoalKind == MissionGoalKind.SurviveTimer ? ElapsedTime + st.GoalTimerSeconds : st.GoalTimerSeconds;
                MissionGoalTargetBuilding = st.GoalTargetBuilding;
                StageHoldElapsed = 0f;
                if (!string.IsNullOrEmpty(st.Objective)) ActiveMissionObjective = st.Objective;
                string banner = !string.IsNullOrEmpty(st.StageBannerText) ? st.StageBannerText : $"STAGE {ActiveStageIndex + 1}/{MissionStages.Length}: {st.Title}";
                Events.Add(new SimEvent(SimEventKind.ObjectiveUpdated, fxPos, FactionId.Player, ActiveStageIndex + 1, banner));
                if (!string.IsNullOrEmpty(st.StageDialogue))
                {
                    string spk = string.IsNullOrEmpty(st.StageSpeakerName) ? "COMMAND" : st.StageSpeakerName;
                    string ttl = st.StageSpeakerTitle ?? "";
                    Events.Add(new SimEvent(SimEventKind.CinematicLine, fxPos, st.StageSpeakerFaction, (float)(int)st.StageSpeakerPortrait,
                        $"{spk}|{ttl}||0|{st.StageDialogue}"));
                }
                if (!string.IsNullOrEmpty(st.OnStartSpawnAction)) ExecuteStageSpawnAction(st.OnStartSpawnAction);
                return;
            }
            Status = MatchStatus.Victory;
            SampleTimelinePoint();
            Events.Add(new SimEvent(SimEventKind.MatchEnded, fxPos, FactionId.Player, 1f, "VICTORY"));
        }

        private float _allyAiTimer;
        private void UpdateMultiStageObjectives(float dt)
        {
            if (ActiveMissionId <= 0 || Status != MatchStatus.Playing) return;

            // 1. Rescue Garrisons auto-flip when Player/Ally approaches and nearby hostiles are cleared
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || !u.IsRescuable) continue;
                bool friendNear = false;
                bool foeNear = false;
                for (int j = 0; j < Units.Count; j++)
                {
                    var o = Units[j];
                    if (!o.IsAlive || o.Id == u.Id || o.IsRescuable) continue;
                    float d = Vec2.Distance(u.Position, o.Position);
                    if (d <= 175f && AreAllied(FactionId.Player, o.Faction)) friendNear = true;
                    else if (d <= 195f && (o.Faction == FactionId.Enemy || o.Faction == FactionId.Rogue)) foeNear = true;
                }
                if (friendNear && !foeNear)
                {
                    int gid = u.RescueGroupId;
                    int flipped = 0;
                    Vec2 anchor = u.Position;
                    for (int k = 0; k < Units.Count; k++)
                    {
                        var r = Units[k];
                        if (!r.IsAlive || !r.IsRescuable || r.RescueGroupId != gid) continue;
                        r.IsRescuable = false;
                        r.Faction = FactionId.Player;
                        r.Hp = MathF.Min(r.MaxHp, r.Hp + r.MaxHp * 0.30f);
                        r.HealFlashTimer = 0.6f;
                        flipped++;
                    }
                    if (flipped > 0)
                    {
                        RescuedGarrisonsCount++;
                        Events.Add(new SimEvent(SimEventKind.ObjectiveUpdated, anchor, FactionId.Player, RescuedGarrisonsCount, $"GARRISON RESCUED! (+{flipped} units)"));
                    }
                }
            }

            // 2. Escort Convoy VIP arrival check
            Vec2 escortDest = ControlBeacons.Count > 0
                ? ControlBeacons[0].Position
                : (GetKeep(FactionId.Enemy)?.Center ?? new Vec2(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f));
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || !u.IsEscortVip) continue;
                if (Vec2.Distance(u.Position, escortDest) <= 185f)
                {
                    u.IsEscortVip = false;
                    EscortArrivedCount++;
                    Events.Add(new SimEvent(SimEventKind.ObjectiveUpdated, u.Position, FactionId.Player, EscortArrivedCount, "CONVOY ARRIVED!"));
                }
            }

            // 3. Hold Relays Timer progression
            if (ActiveMissionGoalKind == MissionGoalKind.HoldRelaysTimer)
            {
                if (CountOwnedRelays(FactionId.Player) >= Math.Max(1, MissionGoalTargetCount))
                    StageHoldElapsed += dt;
                else if (StageHoldElapsed > 0f)
                    StageHoldElapsed = MathF.Max(0f, StageHoldElapsed - dt * 0.25f);
            }
        }

        private void UpdateAllyAi(float dt)
        {
            _allyAiTimer -= dt;
            if (_allyAiTimer > 0f) return;
            _allyAiTimer = 1.4f;
            var eKeep = GetKeep(FactionId.Enemy);
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.Faction != FactionId.Ally || u.IsRescuable || u.TargetUnitId >= 0) continue;
                var foe = FindNearestHostileUnit(FactionId.Ally, u.Position, 620f);
                if (foe != null)
                {
                    u.AttackMoveTarget = foe.Position;
                    u.State = UnitState.Moving;
                }
                else if (eKeep != null && Vec2.Distance(u.Position, eKeep.Center) > 280f && u.State == UnitState.Idle)
                {
                    u.AttackMoveTarget = eKeep.Center;
                    u.State = UnitState.Moving;
                }
            }
        }

        public void ExecuteStageSpawnAction(string action)
        {
            var pKeep = GetKeep(FactionId.Player);
            var eKeep = GetKeep(FactionId.Enemy);
            if (pKeep == null || string.IsNullOrEmpty(action)) return;
            if (action == "SPAWN_ALLY_REINFORCE")
            {
                for (int i = 0; i < 3; i++)
                    SpawnCampaignUnitSafe(FactionId.Ally, i == 0 ? UnitType.Templar : UnitType.Archer, pKeep.Center + new Vec2(100f + i * 28f, -65f));
                Events.Add(new SimEvent(SimEventKind.ObjectiveUpdated, pKeep.Center, FactionId.Ally, 3f, "ALLIED REINFORCEMENTS ARRIVED!"));
            }
            else if (action is "SPAWN_ROGUE_RAID" or "SPAWN_ROGUE_VANGUARD" && eKeep != null)
            {
                Vec2 mid = new(Map.WorldWidth * 0.5f, Map.WorldHeight * 0.5f);
                int cnt = action == "SPAWN_ROGUE_VANGUARD" ? 4 : 3;
                for (int i = 0; i < cnt; i++)
                {
                    var r = SpawnCampaignUnitSafe(FactionId.Rogue, i == 0 ? UnitType.Berserker : UnitType.Footman, mid + new Vec2(-45f + i * 32f, -85f));
                    r.AttackMoveTarget = (i % 2 == 0) ? eKeep.Center : pKeep.Center;
                    r.State = UnitState.Moving;
                }
                Events.Add(new SimEvent(SimEventKind.OrderIssued, mid, FactionId.Rogue, cnt, "ROGUE RAIDERS ENTERED THE FRAY!"));
            }
            else if (action is "SPAWN_WARD_PYLONS_2" or "SPAWN_WARD_PYLONS_3" && eKeep != null)
            {
                eKeep.ShieldNodeGroupId = 1;
                int want = action == "SPAWN_WARD_PYLONS_3" ? 3 : 2;
                BuildingType pType = Enemy.Race == RaceId.XenoHive ? BuildingType.SpineCrawler : BuildingType.Watchtower;
                int[][] offs = { new[] { -6, 3 }, new[] { -3, 6 }, new[] { -6, -3 }, new[] { -9, 2 }, new[] { 2, 7 } };
                int placed = 0;
                for (int i = 0; i < offs.Length && placed < want; i++)
                {
                    Int2 cand = new(Math.Clamp(eKeep.TileOrigin.X + offs[i][0], 3, Map.Width - 5), Math.Clamp(eKeep.TileOrigin.Y + offs[i][1], 3, Map.Height - 5));
                    var b = SpawnCampaignBuildingSafe(FactionId.Enemy, pType, cand, true);
                    if (b == null) continue;
                    b.IsWardPylon = true;
                    b.WardGroupId = 1;
                    b.IsObjectiveNode = true;
                    b.MaxHp = MathF.Round(b.MaxHp * (Difficulty == SkirmishDifficulty.Squire ? 0.72f : (Difficulty == SkirmishDifficulty.Forsaken ? 1.45f : 0.95f)));
                    b.Hp = b.MaxHp;
                    placed++;
                }
                if (placed == 0) eKeep.ShieldNodeGroupId = 0;
                else Events.Add(new SimEvent(SimEventKind.ObjectiveUpdated, eKeep.Center, FactionId.Enemy, placed, $"WARD SHIELD ACTIVE — SHATTER {placed} PYLONS!"));
            }
            else if (action == "SPAWN_RESCUE_GARRISON_1" && eKeep != null)
            {
                Vec2 rPos = SnapWalkableWorldPos(new Vec2(
                    pKeep.Center.X + (eKeep.Center.X - pKeep.Center.X) * 0.34f,
                    pKeep.Center.Y + (eKeep.Center.Y - pKeep.Center.Y) * 0.34f), 8);
                int alliedCount = Difficulty == SkirmishDifficulty.Squire ? 3 : 2;
                for (int i = 0; i < alliedCount; i++)
                {
                    var cu = SpawnCampaignUnitSafe(FactionId.Ally, i == 0 ? UnitType.Footman : UnitType.Archer, rPos + new Vec2(-22f + i * 24f, 0f));
                    cu.IsRescuable = true;
                    cu.RescueGroupId = 1;
                    cu.ManualGuardPos = cu.Position;
                    cu.HoldManualPosition = true;
                }
                UnitType gt = Enemy.Race == RaceId.XenoHive ? UnitType.Scytheling : UnitType.Footman;
                for (int g = 0; g < 2; g++)
                {
                    var gu = SpawnCampaignUnitSafe(FactionId.Enemy, gt, rPos + new Vec2(75f + g * 24f, -35f + g * 24f));
                    gu.ManualGuardPos = gu.Position;
                    gu.HoldManualPosition = true;
                }
                Events.Add(new SimEvent(SimEventKind.ObjectiveUpdated, rPos, FactionId.Ally, 1f, "RESCUE ALLIED GARRISON!"));
            }
            else if (action is "SPAWN_BOSS_VEXARA" or "SPAWN_BOSS_KRAXTHUL" or "SPAWN_BOSS_BRAM" or "SPAWN_BOSS_ALDRIC" && eKeep != null)
            {
                // Flag existing matching enemy hero or spawn fresh objective boss!
                UnitEntity? boss = null;
                for (int i = 0; i < Units.Count; i++)
                    if (Units[i].IsAlive && Units[i].Faction == FactionId.Enemy && Units[i].IsHero) { boss = Units[i]; break; }
                if (boss == null)
                {
                    UnitType bt = action switch
                    {
                        "SPAWN_BOSS_VEXARA" => UnitType.Ravager,
                        "SPAWN_BOSS_KRAXTHUL" => UnitType.Cerebrate,
                        "SPAWN_BOSS_BRAM" => UnitType.KnightRider,
                        _ => UnitType.Templar
                    };
                    string bName = action switch
                    {
                        "SPAWN_BOSS_VEXARA" => "Vex'ara",
                        "SPAWN_BOSS_KRAXTHUL" => "Elder Krax'thul",
                        "SPAWN_BOSS_BRAM" => "Marshal Bram",
                        _ => "Lord Aldric"
                    };
                    CampaignHeroId hid = action switch
                    {
                        "SPAWN_BOSS_VEXARA" => CampaignHeroId.Vexara,
                        "SPAWN_BOSS_KRAXTHUL" => CampaignHeroId.Kraxthul,
                        "SPAWN_BOSS_BRAM" => CampaignHeroId.Bram,
                        _ => CampaignHeroId.Aldric
                    };
                    boss = SpawnCampaignUnitSafe(FactionId.Enemy, bt, eKeep.Center + new Vec2(-95f, 80f));
                    float hpMult = Difficulty == SkirmishDifficulty.Squire ? 1.15f : 1.45f;
                    PromoteScriptedBoss(boss, hid, bName, 4, hpMult, 1.15f, 1.5f);
                }
                boss.IsBossObjective = true;
                Events.Add(new SimEvent(SimEventKind.ObjectiveUpdated, boss.Position, FactionId.Enemy, 1f, $"ELIMINATE {boss.Name.ToUpperInvariant()}!"));
            }
            else if (action == "M6_GRIFFINS")
            {
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.GryphonRider, pKeep.Center + new Vec2(120f, -70f));
                SpawnCampaignUnitSafe(FactionId.Player, UnitType.GryphonRider, pKeep.Center + new Vec2(155f, -50f));
            }
        }

        public void SyncMultiStageState(int stageIdx, float holdElapsed, int rescued, int escortArrived, int bossesSlain)
        {
            ActiveStageIndex = Math.Max(0, stageIdx);
            StageHoldElapsed = Math.Max(0f, holdElapsed);
            RescuedGarrisonsCount = Math.Max(0, rescued);
            EscortArrivedCount = Math.Max(0, escortArrived);
            StageBossesSlainCount = Math.Max(0, bossesSlain);
            if (ActiveMissionId > 0)
            {
                var spec = CampaignCatalog.GetMission(ActiveMissionId);
                if (spec != null)
                {
                    MissionStages = spec.Stages ?? Array.Empty<MissionStageSpec>();
                    AllowEarlyStrongholdVictory = spec.AllowEarlyStrongholdVictory;
                }
            }
        }

        private static readonly float[] MeleeSurroundAngles = { 0f, 0.72f, -0.72f, 1.45f, -1.45f, 2.20f, -2.20f, 3.14f };

        private static readonly (int dx, int dy)[] AdjNeighborDirs =
        {
            (0, 1), (0, -1), (1, 0), (-1, 0),
            (1, 1), (-1, 1), (1, -1), (-1, -1)
        };

        private Vec2 NearestAdjacentWalkable(Int2 tile) => NearestAdjacentWalkable(tile, Map.TileToWorldCenter(tile.X, tile.Y));

        private Vec2 NearestAdjacentWalkable(Int2 tile, Vec2 fromPos)
        {
            bool found = false;
            Vec2 bestPos = Vec2.Zero;
            float bestDistSq = float.MaxValue;
            // Check cardinals first (indices 0..3), then diagonals (4..7), choosing closest side to the worker (zero heap alloc!)
            for (int i = 0; i < 4; i++)
            {
                int nx = tile.X + AdjNeighborDirs[i].dx, ny = tile.Y + AdjNeighborDirs[i].dy;
                if (!Map.IsWalkable(nx, ny)) continue;
                Vec2 cand = Map.TileToWorldCenter(nx, ny);
                float d2 = Vec2.DistanceSquared(fromPos, cand);
                if (d2 < bestDistSq) { bestDistSq = d2; bestPos = cand; found = true; }
            }
            if (found) return bestPos;
            for (int i = 4; i < 8; i++)
            {
                int nx = tile.X + AdjNeighborDirs[i].dx, ny = tile.Y + AdjNeighborDirs[i].dy;
                if (!Map.IsWalkable(nx, ny)) continue;
                Vec2 cand = Map.TileToWorldCenter(nx, ny);
                float d2 = Vec2.DistanceSquared(fromPos, cand);
                if (d2 < bestDistSq) { bestDistSq = d2; bestPos = cand; found = true; }
            }
            if (found) return bestPos;
            Int2 w = Map.FindNearestWalkableTile(tile.X, tile.Y, 3);
            return Map.TileToWorldCenter(w.X, w.Y);
        }

        public static float DistanceToBuildingFootprint(Vec2 pos, BuildingEntity b)
        {
            float minX = b.TileOrigin.X * WorldMap.TileSize;
            float minY = b.TileOrigin.Y * WorldMap.TileSize;
            float maxX = minX + b.WidthTiles * WorldMap.TileSize;
            float maxY = minY + b.HeightTiles * WorldMap.TileSize;
            float dx = pos.X < minX ? minX - pos.X : (pos.X > maxX ? pos.X - maxX : 0f);
            float dy = pos.Y < minY ? minY - pos.Y : (pos.Y > maxY ? pos.Y - maxY : 0f);
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        private Vec2 NearestPointAroundBuilding(BuildingEntity b, Vec2 fromPos)
        {
            // Scan exact 1-tile perimeter ring touching the building footprint so doorway tiles are always adjacent
            int x0 = b.TileOrigin.X - 1;
            int y0 = b.TileOrigin.Y - 1;
            int x1 = b.TileOrigin.X + b.WidthTiles;
            int y1 = b.TileOrigin.Y + b.HeightTiles;
            bool found = false;
            Vec2 bestPos = b.Center;
            float bestDistSq = float.MaxValue;
            for (int tx = x0; tx <= x1; tx++)
            {
                for (int ty = y0; ty <= y1; ty++)
                {
                    if (tx > x0 && tx < x1 && ty > y0 && ty < y1) continue; // Interior of building
                    if (!Map.IsWalkable(tx, ty)) continue;
                    Vec2 cand = Map.TileToWorldCenter(tx, ty);
                    float d2 = Vec2.DistanceSquared(fromPos, cand);
                    if (d2 < bestDistSq) { bestDistSq = d2; bestPos = cand; found = true; }
                }
            }
            if (found) return bestPos;

            Vec2 dir = (fromPos - b.Center).Normalized();
            if (dir.LengthSquared() < 0.01f) dir = new Vec2(0f, 1f);
            float dist = Math.Max(b.WidthTiles, b.HeightTiles) * WorldMap.TileSize * 0.5f + 22f;
            Int2 tile = Map.WorldToTile(b.Center + dir * dist);
            if (!Map.IsWalkable(tile.X, tile.Y)) tile = Map.FindNearestWalkableTile(tile.X, tile.Y, 5);
            return Map.TileToWorldCenter(tile.X, tile.Y);
        }
    }
}
