using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace ForsakenLords.Core
{
    public enum NetCmdKind : byte
    {
        PlaceBuilding = 0,
        QueueUnit = 1,
        MoveUnit = 2,
        AttackUnit = 3,
        AttackBuilding = 4,
        GatherTile = 5,
        SquadOrder = 6,
        ResearchUpgrade = 7,
        CastSkill = 8,
        CancelQueue = 9,
        ToggleBurrow = 10,
        ChatPing = 11,
        UpgradeTower = 12,
        AttackMove = 13,
        CycleFormation = 14,
        UseConsumable = 15,
        Patrol = 16,
        CallToArms = 17,
        RepairAll = 18,
        PlantCreepNode = 19,
        HireMercenary = 20,
        ToggleAutoTrain = 21,
        ToggleAutoRepair = 22,
        EvolveByBuildingType = 23,
        CrossTrainUnit = 24,
        ToggleAutoCast = 25,
        HoldPosition = 26,
        Stop = 27,
        CancelDojoTrainee = 28,
        AscendHero = 29,
        ReviveHero = 30,
        ChooseHeroTalent = 31,
        PromoteOfficer = 32,
        AdjustWorkerDuty = 33,
        WorkAllIdle = 34,
        SetBuildingRally = 35,
        GatherToSquad = 36,
        CompanyAction = 37,
        CommanderAction = 38,
        RelicAction = 39,
        BuyMerchantItem = 40,
        SquadMove = 41,
        AttackGround = 42,
        WorkerBuildOrRepair = 43,
        WorkerReturnResources = 44,
        SetWorkerDuty = 45,
        SendUnitToBuilding = 46,
        AssignWorkersToTile = 47,
        EnqueueWaypoint = 48,
        GroupOrder = 49
    }

    public sealed class NetCommandMsg
    {
        public NetCmdKind Kind { get; set; }
        public int EntityId { get; set; } = -1;
        public int TargetId { get; set; } = -1;
        public int IntArg { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public string Text { get; set; } = "";
    }

    public sealed class NetProjectileState
    {
        public int Kind { get; set; }
        public int Faction { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Tx { get; set; }
        public float Ty { get; set; }
        public float Sx { get; set; }
        public float Sy { get; set; }
        public bool HasStart { get; set; }
    }

    public sealed class NetUnitState
    {
        public int Id { get; set; }
        public int Faction { get; set; }
        public int Type { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Hp { get; set; }
        public float MaxHp { get; set; }
        public int State { get; set; }
        public int Rank { get; set; }
        public bool IsHero { get; set; }
        public int HeroLevel { get; set; }
        public bool IsBurrowed { get; set; }
        public bool HoldManualPosition { get; set; }
        public bool OnCreep { get; set; }
        public float FacingAngle { get; set; }
        public int VeterancyRank { get; set; }
        public float ShieldHp { get; set; }
        public float MilitiaTimer { get; set; }
        public bool AutoCastEnabled { get; set; } = true;
        public bool IsSummoned { get; set; }
        public int CarriedResourceKind { get; set; }
        public int CarriedAmount { get; set; }
        public int HeroLineage { get; set; }
        public int CampaignHeroId { get; set; }
        public int HeroXp { get; set; }
        public int TalentTier1 { get; set; }
        public int TalentTier2 { get; set; }
        public string RelicsCsv { get; set; } = "";
        public int SquadId { get; set; } = -1;
        public bool HasVenomOrb { get; set; }
        public bool HasFrostArrows { get; set; }
        public bool IsCustomScaledBoss { get; set; }
        public string ConsumablesCsv { get; set; } = "";
        public int KillCount { get; set; }
        public int LtArchetype { get; set; }
        public int ActiveSquadAura { get; set; }
        public float AttackDamage { get; set; }
        public float Armor { get; set; }
        public float HeroSkillCd { get; set; }
        public float HeroUltCd { get; set; }
        public float Skill1Cd { get; set; }
        public float Skill2Cd { get; set; }
        public float CreepNodeCd { get; set; }
        public float BuffTimer { get; set; }
        public float SlowTimer { get; set; }
        public bool SlowIsAcid { get; set; }
        public int Disciplines { get; set; }
        public string Name { get; set; } = "";
        public float ShieldTimer { get; set; }
        public float BossTelegraphTimer { get; set; }
        public float BossTelegraphX { get; set; }
        public float BossTelegraphY { get; set; }
        public float BossTelegraphRadius { get; set; }
        public int TrainingBuildingId { get; set; } = -1;
        public int TrainingTargetType { get; set; } = -1;
        public float TrainingTimer { get; set; }
        public float TrainingTotalTime { get; set; }
        public int AssignedDuty { get; set; }
        public bool ManualDutyOverride { get; set; }
        public bool IsPatrolling { get; set; }
        public float PatrolAX { get; set; }
        public float PatrolAY { get; set; }
        public float PatrolBX { get; set; }
        public float PatrolBY { get; set; }
        public bool IsSleeping { get; set; }
        public bool HasAttackGround { get; set; }
        public float AttackGroundX { get; set; }
        public float AttackGroundY { get; set; }
        public bool HasAttackMove { get; set; }
        public float AttackMoveX { get; set; }
        public float AttackMoveY { get; set; }
        public bool HasManualMove { get; set; }
        public float ManualMoveX { get; set; }
        public float ManualMoveY { get; set; }
        public bool HasTargetTile { get; set; }
        public int TargetTileX { get; set; }
        public int TargetTileY { get; set; }
        public int TargetUnitId { get; set; } = -1;
        public int TargetBuildingId { get; set; } = -1;
        public float WarcallerAuraTimer { get; set; }
        public bool HasLieutenantAura { get; set; }
        public float SummonLifeRemaining { get; set; }
        public string WaypointsCsv { get; set; } = "";
    }

    public sealed class NetCommanderState
    {
        public int Id { get; set; }
        public int Faction { get; set; }
        public int CommanderUnitId { get; set; } = -1;
        public int Directive { get; set; }
        public float TargetX { get; set; }
        public float TargetY { get; set; }
        public string AttachedSquadsCsv { get; set; } = "";
    }

    public sealed class NetSquadState
    {
        public int Id { get; set; }
        public int Faction { get; set; }
        public string Name { get; set; } = "Squad";
        public int ColorIndex { get; set; }
        public int LieutenantUnitId { get; set; } = -1;
        public int Order { get; set; }
        public int Formation { get; set; }
        public float ZoneX { get; set; }
        public float ZoneY { get; set; }
        public float ZoneRadius { get; set; } = 220f;
        public bool AutoRecruit { get; set; } = true;
        public bool AttachedToCommander { get; set; } = true;
        public bool IsRetreating { get; set; }
        public string MembersCsv { get; set; } = "";
    }

    public sealed class NetBeaconState
    {
        public int Id { get; set; }
        public int Owner { get; set; }
        public int CapturingFaction { get; set; } = -1;
        public float CaptureProgress { get; set; }
    }

    public sealed class NetCreepNodeState
    {
        public int Id { get; set; }
        public int Faction { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Hp { get; set; }
        public float MaxHp { get; set; }
        public float CreepRadius { get; set; } = 195f;
        public float VisionTiles { get; set; } = 6f;
    }

    public sealed class NetBuildingState
    {
        public int Id { get; set; }
        public int Faction { get; set; }
        public int Type { get; set; }
        public int TileX { get; set; }
        public int TileY { get; set; }
        public float Hp { get; set; }
        public float MaxHp { get; set; }
        public bool IsConstructed { get; set; }
        public float BuildProgress { get; set; }
        public bool IsMorphing { get; set; }
        public int TowerMode { get; set; }
        public float RallyX { get; set; }
        public float RallyY { get; set; }
        public int RallyTargetUnitId { get; set; } = -1;
        public int RallyResX { get; set; } = -1;
        public int RallyResY { get; set; } = -1;
        public int RallyResKind { get; set; }
        public int LarvaCharges { get; set; }
        public float LarvaTimer { get; set; }
        public bool AutoTrainPeasants { get; set; }
        public int AutoTrainTarget { get; set; } = 6;
        public int ActiveUpgrade { get; set; }
        public float UpgradeTimer { get; set; }
        public float UpgradeTotalTime { get; set; }
        public int PendingTowerUpgrade { get; set; }
        public float TowerUpgradeTimer { get; set; }
        public float TowerUpgradeTotalTime { get; set; }
        public string TrainQueueCsv { get; set; } = "";
        public float CurrentTrainTimer { get; set; }
        public float CurrentTrainTotal { get; set; }
        public string ActiveTraineesCsv { get; set; } = "";
    }

    public sealed class NetFallenHeroState
    {
        public string Name { get; set; } = "";
        public int BaseType { get; set; }
        public int Lineage { get; set; }
        public int Level { get; set; }
        public int Xp { get; set; }
        public int CampaignHeroId { get; set; }
        public int TalentTier1 { get; set; }
        public int TalentTier2 { get; set; }
        public bool HasVenomOrb { get; set; }
        public bool HasFrostArrows { get; set; }
        public int KillCount { get; set; }
        public int VeterancyRank { get; set; }
        public int Rank { get; set; }
        public int LtArchetype { get; set; }
        public float BonusTomeHp { get; set; }
        public float BonusTomeDamage { get; set; }
        public float BonusTomeArmor { get; set; }
        public int BonusTomeWisdomCount { get; set; }
        public string RelicsCsv { get; set; } = "";
        public string ConsumablesCsv { get; set; } = "";
    }

    public sealed class NetRelicDropState
    {
        public int Id { get; set; }
        public int Kind { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public bool Collected { get; set; }
        public int DroppedByUnitId { get; set; } = -1;
        public float DropIgnoreTimer { get; set; }
        public bool IsObjectiveRelic { get; set; }
    }

    public sealed class NetSnapshotMsg
    {
        public float ElapsedTime { get; set; }
        public int Status { get; set; }
        public int PlayerRace { get; set; }
        public int PlayerTimber { get; set; }
        public int PlayerOre { get; set; }
        public int PlayerPopUsed { get; set; }
        public int PlayerPopCap { get; set; }
        public int PlayerKeepTier { get; set; } = 1;
        public int EnemyRace { get; set; }
        public int EnemyTimber { get; set; }
        public int EnemyOre { get; set; }
        public int EnemyPopUsed { get; set; }
        public int EnemyPopCap { get; set; }
        public int EnemyKeepTier { get; set; } = 1;
        public int PlayerDesiredT { get; set; } = 2;
        public int PlayerDesiredO { get; set; } = 2;
        public int PlayerDesiredB { get; set; } = 1;
        public int EnemyDesiredT { get; set; } = 2;
        public int EnemyDesiredO { get; set; } = 2;
        public int EnemyDesiredB { get; set; } = 1;
        public bool PlayerAutoRepair { get; set; } = true;
        public bool EnemyAutoRepair { get; set; } = true;
        public float PlayerCallToArmsCd { get; set; }
        public float EnemyCallToArmsCd { get; set; }
        public int Weather { get; set; }
        public string PlayerUpgradesCsv { get; set; } = "";
        public string EnemyUpgradesCsv { get; set; } = "";
        public int PlayerDoctrine { get; set; }
        public int EnemyDoctrine { get; set; }
        public string MercenaryStockCsv { get; set; } = "";
        public float MercenaryRestockTimer { get; set; } = 90f;
        public string PlayerStatsCsv { get; set; } = "";
        public string EnemyStatsCsv { get; set; } = "";
        public string PlayerLedgerCsv { get; set; } = "";
        public string EnemyLedgerCsv { get; set; } = "";
        public float AlertTimer { get; set; }
        public float AlertX { get; set; }
        public float AlertY { get; set; }
        public int AlertCategory { get; set; }
        public float EnemyAlertTimer { get; set; }
        public float EnemyAlertX { get; set; }
        public float EnemyAlertY { get; set; }
        public int EnemyAlertCategory { get; set; }
        public string DepletedTilesCsv { get; set; } = "";
        public string IncomePerMinCsv { get; set; } = "";
        public string TimelineCsv { get; set; } = "";
        public int SurvivalWave { get; set; }
        public int SurvivalScore { get; set; }
        public float SurvivalWaveTimer { get; set; }
        public string ActiveBlessingsCsv { get; set; } = "";
        public float MissionGoalTimer { get; set; }
        public int MissionRelicsCollected { get; set; }
        public int MissionTargetsDestroyed { get; set; }
        public bool SideQuestCompleted { get; set; }
        public bool HasSideQuestPos { get; set; }
        public float SideQuestTargetX { get; set; }
        public float SideQuestTargetY { get; set; }
        public int MissionWaveIndex { get; set; }
        public int TutorialStep { get; set; }
        public List<NetCommanderState> Commanders { get; } = new();
        public List<NetFallenHeroState> PlayerFallenHeroes { get; } = new();
        public List<NetFallenHeroState> EnemyFallenHeroes { get; } = new();
        public List<NetRelicDropState> RelicDrops { get; } = new();
        public List<NetUnitState> Units { get; } = new();
        public List<NetBuildingState> Buildings { get; } = new();
        public List<NetProjectileState> Projectiles { get; } = new();
        public List<NetBeaconState> Beacons { get; } = new();
        public List<NetCreepNodeState> CreepNodes { get; } = new();
        public List<NetSquadState> Squads { get; } = new();
    }

    /// <summary>
    /// 100% AOT-safe manual JSON serializer & authoritative command/snapshot applier
    /// for LAN / Direct-IP Host+Client multiplayer (pure C#, zero Godot imports).
    /// </summary>
    public static class NetProtocol
    {
        public static string SerializeCommand(NetCommandMsg cmd)
        {
            using var ms = new MemoryStream(128);
            using (var w = new Utf8JsonWriter(ms))
            {
                w.WriteStartObject();
                w.WriteNumber("k", (int)cmd.Kind);
                w.WriteNumber("e", cmd.EntityId);
                w.WriteNumber("t", cmd.TargetId);
                w.WriteNumber("i", cmd.IntArg);
                w.WriteNumber("x", MathF.Round(cmd.X, 1));
                w.WriteNumber("y", MathF.Round(cmd.Y, 1));
                if (!string.IsNullOrEmpty(cmd.Text))
                    w.WriteString("m", cmd.Text);
                w.WriteEndObject();
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        public static NetCommandMsg? DeserializeCommand(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                using var doc = JsonDocument.Parse(json);
                var r = doc.RootElement;
                return new NetCommandMsg
                {
                    Kind = (NetCmdKind)r.GetProperty("k").GetInt32(),
                    EntityId = r.GetProperty("e").GetInt32(),
                    TargetId = r.GetProperty("t").GetInt32(),
                    IntArg = r.GetProperty("i").GetInt32(),
                    X = (float)r.GetProperty("x").GetDouble(),
                    Y = (float)r.GetProperty("y").GetDouble(),
                    Text = r.TryGetProperty("m", out var mp) ? (mp.GetString() ?? "") : ""
                };
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
            {
                return null;
            }
        }

        public static string SerializeSnapshot(NetSnapshotMsg s)
        {
            using var ms = new MemoryStream(2048);
            using (var w = new Utf8JsonWriter(ms))
            {
                w.WriteStartObject();
                w.WriteNumber("t", MathF.Round(s.ElapsedTime, 2));
                w.WriteNumber("st", s.Status);
                w.WriteNumber("pr", s.PlayerRace);
                w.WriteNumber("pt", s.PlayerTimber);
                w.WriteNumber("po", s.PlayerOre);
                w.WriteNumber("ppu", s.PlayerPopUsed);
                w.WriteNumber("ppc", s.PlayerPopCap);
                w.WriteNumber("pkt", s.PlayerKeepTier);
                w.WriteNumber("er", s.EnemyRace);
                w.WriteNumber("et", s.EnemyTimber);
                w.WriteNumber("eo", s.EnemyOre);
                w.WriteNumber("epu", s.EnemyPopUsed);
                w.WriteNumber("epc", s.EnemyPopCap);
                w.WriteNumber("ekt", s.EnemyKeepTier);
                if (!string.IsNullOrEmpty(s.IncomePerMinCsv)) w.WriteString("inc", s.IncomePerMinCsv);
                if (!string.IsNullOrEmpty(s.TimelineCsv)) w.WriteString("tl", s.TimelineCsv);
                if (s.SurvivalWave > 0) w.WriteNumber("sw", s.SurvivalWave);
                if (s.SurvivalScore > 0) w.WriteNumber("ss", s.SurvivalScore);
                if (s.SurvivalWaveTimer > 0.01f) w.WriteNumber("swt", MathF.Round(s.SurvivalWaveTimer, 2));
                if (!string.IsNullOrEmpty(s.ActiveBlessingsCsv)) w.WriteString("sbl", s.ActiveBlessingsCsv);
                if (s.MissionGoalTimer > 0.01f) w.WriteNumber("mgt", MathF.Round(s.MissionGoalTimer, 2));
                if (s.MissionRelicsCollected > 0) w.WriteNumber("mrc", s.MissionRelicsCollected);
                if (s.MissionTargetsDestroyed > 0) w.WriteNumber("mtd", s.MissionTargetsDestroyed);
                if (s.SideQuestCompleted) w.WriteBoolean("sqc", true);
                if (s.HasSideQuestPos) { w.WriteNumber("sqx", MathF.Round(s.SideQuestTargetX, 1)); w.WriteNumber("sqy", MathF.Round(s.SideQuestTargetY, 1)); }
                if (s.MissionWaveIndex > 0) w.WriteNumber("mwi", s.MissionWaveIndex);
                if (s.TutorialStep > 0) w.WriteNumber("tut", s.TutorialStep);

                w.WriteStartArray("u");
                for (int i = 0; i < s.Units.Count; i++)
                {
                    var u = s.Units[i];
                    w.WriteStartObject();
                    w.WriteNumber("id", u.Id);
                    w.WriteNumber("f", u.Faction);
                    w.WriteNumber("ty", u.Type);
                    w.WriteNumber("x", MathF.Round(u.X, 1));
                    w.WriteNumber("y", MathF.Round(u.Y, 1));
                    w.WriteNumber("hp", MathF.Round(u.Hp, 1));
                    w.WriteNumber("mhp", MathF.Round(u.MaxHp, 1));
                    w.WriteNumber("s", u.State);
                    w.WriteNumber("r", u.Rank);
                    w.WriteBoolean("h", u.IsHero);
                    w.WriteNumber("hl", u.HeroLevel);
                    if (u.IsBurrowed) w.WriteBoolean("bur", true);
                    if (u.HoldManualPosition) w.WriteBoolean("hmp", true);
                    if (u.OnCreep) w.WriteBoolean("oc", true);
                    w.WriteNumber("fa", MathF.Round(u.FacingAngle, 2));
                    if (u.VeterancyRank > 0) w.WriteNumber("vr", u.VeterancyRank);
                    if (u.ShieldHp > 0.1f) w.WriteNumber("sh", MathF.Round(u.ShieldHp, 1));
                    if (u.MilitiaTimer > 0.1f) w.WriteNumber("mil", MathF.Round(u.MilitiaTimer, 1));
                    if (!u.AutoCastEnabled) w.WriteBoolean("ac", false);
                    if (u.IsSummoned) w.WriteBoolean("sum", true);
                    if (u.CarriedAmount > 0) { w.WriteNumber("ck", u.CarriedResourceKind); w.WriteNumber("ca", u.CarriedAmount); }
                    if (u.HeroLineage > 0) w.WriteNumber("hlin", u.HeroLineage);
                    if (u.CampaignHeroId > 0) w.WriteNumber("ch", u.CampaignHeroId);
                    if (u.HeroXp > 0) w.WriteNumber("hxp", u.HeroXp);
                    if (u.TalentTier1 > 0) w.WriteNumber("t1", u.TalentTier1);
                    if (u.TalentTier2 > 0) w.WriteNumber("t2", u.TalentTier2);
                    if (!string.IsNullOrEmpty(u.RelicsCsv)) w.WriteString("rel", u.RelicsCsv);
                    if (u.SquadId >= 0) w.WriteNumber("sq", u.SquadId);
                    if (u.HasVenomOrb) w.WriteBoolean("vo", true);
                    if (u.HasFrostArrows) w.WriteBoolean("farr", true);
                    if (u.IsCustomScaledBoss) w.WriteBoolean("csb", true);
                    if (!string.IsNullOrEmpty(u.ConsumablesCsv)) w.WriteString("con", u.ConsumablesCsv);
                    if (u.KillCount > 0) w.WriteNumber("kc", u.KillCount);
                    if (u.LtArchetype > 0) w.WriteNumber("lta", u.LtArchetype);
                    if (u.ActiveSquadAura > 0) w.WriteNumber("asa", u.ActiveSquadAura);
                    if (u.AttackDamage > 0f) w.WriteNumber("dmg", MathF.Round(u.AttackDamage, 1));
                    if (u.Armor != 0f) w.WriteNumber("arm", MathF.Round(u.Armor, 1));
                    if (u.HeroSkillCd > 0f) w.WriteNumber("hcd", MathF.Round(u.HeroSkillCd, 2));
                    if (u.HeroUltCd > 0f) w.WriteNumber("ucd", MathF.Round(u.HeroUltCd, 2));
                    if (u.Skill1Cd > 0f) w.WriteNumber("s1c", MathF.Round(u.Skill1Cd, 2));
                    if (u.Skill2Cd > 0f) w.WriteNumber("s2c", MathF.Round(u.Skill2Cd, 2));
                    if (u.CreepNodeCd > 0f) w.WriteNumber("cnc", MathF.Round(u.CreepNodeCd, 2));
                    if (u.BuffTimer > 0f) w.WriteNumber("bft", MathF.Round(u.BuffTimer, 2));
                    if (u.SlowTimer > 0f) w.WriteNumber("slt", MathF.Round(u.SlowTimer, 2));
                    if (u.SlowIsAcid && u.SlowTimer > 0f) w.WriteBoolean("sia", true);
                    if (u.Disciplines > 0) w.WriteNumber("dis", u.Disciplines);
                    if (!string.IsNullOrEmpty(u.Name)) w.WriteString("nm", u.Name);
                    if (u.ShieldTimer > 0.05f) w.WriteNumber("sht", MathF.Round(u.ShieldTimer, 2));
                    if (u.BossTelegraphTimer > 0.05f)
                    {
                        w.WriteNumber("btt", MathF.Round(u.BossTelegraphTimer, 2));
                        w.WriteNumber("btx", MathF.Round(u.BossTelegraphX, 1));
                        w.WriteNumber("bty", MathF.Round(u.BossTelegraphY, 1));
                        w.WriteNumber("btr", MathF.Round(u.BossTelegraphRadius, 1));
                    }
                    if (u.TrainingBuildingId >= 0) w.WriteNumber("tb", u.TrainingBuildingId);
                    if (u.TrainingTargetType >= 0) { w.WriteNumber("tt", u.TrainingTargetType); w.WriteNumber("trt", MathF.Round(u.TrainingTimer, 2)); w.WriteNumber("trtot", MathF.Round(u.TrainingTotalTime, 2)); }
                    if (u.AssignedDuty != 0) w.WriteNumber("du", u.AssignedDuty);
                    if (u.ManualDutyOverride) w.WriteBoolean("mdo", true);
                    if (u.IsPatrolling)
                    {
                        w.WriteBoolean("pat", true);
                        w.WriteNumber("pax", MathF.Round(u.PatrolAX, 1));
                        w.WriteNumber("pay", MathF.Round(u.PatrolAY, 1));
                        w.WriteNumber("pbx", MathF.Round(u.PatrolBX, 1));
                        w.WriteNumber("pby", MathF.Round(u.PatrolBY, 1));
                    }
                    if (u.IsSleeping) w.WriteBoolean("slp", true);
                    if (u.HasAttackGround)
                    {
                        w.WriteNumber("agx", MathF.Round(u.AttackGroundX, 1));
                        w.WriteNumber("agy", MathF.Round(u.AttackGroundY, 1));
                    }
                    if (u.HasAttackMove)
                    {
                        w.WriteNumber("amx", MathF.Round(u.AttackMoveX, 1));
                        w.WriteNumber("amy", MathF.Round(u.AttackMoveY, 1));
                    }
                    if (u.HasManualMove)
                    {
                        w.WriteNumber("mmx", MathF.Round(u.ManualMoveX, 1));
                        w.WriteNumber("mmy", MathF.Round(u.ManualMoveY, 1));
                    }
                    if (u.HasTargetTile)
                    {
                        w.WriteNumber("ttx", u.TargetTileX);
                        w.WriteNumber("tty", u.TargetTileY);
                    }
                    if (u.TargetUnitId >= 0) w.WriteNumber("tu", u.TargetUnitId);
                    if (u.TargetBuildingId >= 0) w.WriteNumber("tbi", u.TargetBuildingId);
                    if (u.WarcallerAuraTimer > 0.05f) w.WriteNumber("wat", MathF.Round(u.WarcallerAuraTimer, 2));
                    if (u.HasLieutenantAura) w.WriteBoolean("hla", true);
                    if (u.IsSummoned && u.SummonLifeRemaining > 0.05f) w.WriteNumber("slr", MathF.Round(u.SummonLifeRemaining, 2));
                    if (!string.IsNullOrEmpty(u.WaypointsCsv)) w.WriteString("wp", u.WaypointsCsv);
                    w.WriteEndObject();
                }
                w.WriteEndArray();

                w.WriteStartArray("b");
                for (int i = 0; i < s.Buildings.Count; i++)
                {
                    var b = s.Buildings[i];
                    w.WriteStartObject();
                    w.WriteNumber("id", b.Id);
                    w.WriteNumber("f", b.Faction);
                    w.WriteNumber("ty", b.Type);
                    w.WriteNumber("tx", b.TileX);
                    w.WriteNumber("ty2", b.TileY);
                    w.WriteNumber("hp", MathF.Round(b.Hp, 1));
                    w.WriteNumber("mhp", MathF.Round(b.MaxHp, 1));
                    w.WriteBoolean("c", b.IsConstructed);
                    w.WriteNumber("bp", MathF.Round(b.BuildProgress, 2));
                    w.WriteBoolean("m", b.IsMorphing);
                    w.WriteNumber("tm", b.TowerMode);
                    if (b.RallyX != 0f || b.RallyY != 0f) { w.WriteNumber("rx", MathF.Round(b.RallyX, 1)); w.WriteNumber("ry", MathF.Round(b.RallyY, 1)); }
                    if (b.RallyTargetUnitId >= 0) w.WriteNumber("rtu", b.RallyTargetUnitId);
                    if (b.RallyResX >= 0 && b.RallyResY >= 0) { w.WriteNumber("rrx", b.RallyResX); w.WriteNumber("rry", b.RallyResY); }
                    if (b.RallyResKind == (int)TileKind.Forest || b.RallyResKind == (int)TileKind.OreVein) w.WriteNumber("rrk", b.RallyResKind);
                    if (b.LarvaCharges > 0) w.WriteNumber("lv", b.LarvaCharges);
                    if (b.LarvaTimer > 0.05f) w.WriteNumber("lt", MathF.Round(b.LarvaTimer, 2));
                    if (b.AutoTrainPeasants) w.WriteBoolean("atp", true);
                    if (b.AutoTrainTarget != 6) w.WriteNumber("att", b.AutoTrainTarget);
                    if (b.ActiveUpgrade > 0) { w.WriteNumber("au", b.ActiveUpgrade); w.WriteNumber("ut", MathF.Round(b.UpgradeTimer, 2)); w.WriteNumber("utt", MathF.Round(b.UpgradeTotalTime, 2)); }
                    if (b.PendingTowerUpgrade > 0) { w.WriteNumber("ptu", b.PendingTowerUpgrade); w.WriteNumber("tut", MathF.Round(b.TowerUpgradeTimer, 2)); w.WriteNumber("tutt", MathF.Round(b.TowerUpgradeTotalTime, 2)); }
                    if (!string.IsNullOrEmpty(b.TrainQueueCsv)) { w.WriteString("tq", b.TrainQueueCsv); w.WriteNumber("ctt", MathF.Round(b.CurrentTrainTimer, 2)); w.WriteNumber("ctot", MathF.Round(b.CurrentTrainTotal, 2)); }
                    if (!string.IsNullOrEmpty(b.ActiveTraineesCsv)) w.WriteString("atv", b.ActiveTraineesCsv);
                    w.WriteEndObject();
                }
                w.WriteEndArray();

                w.WriteStartArray("p");
                for (int i = 0; i < s.Projectiles.Count; i++)
                {
                    var p = s.Projectiles[i];
                    w.WriteStartObject();
                    w.WriteNumber("k", p.Kind);
                    w.WriteNumber("f", p.Faction);
                    w.WriteNumber("x", MathF.Round(p.X, 1));
                    w.WriteNumber("y", MathF.Round(p.Y, 1));
                    w.WriteNumber("tx", MathF.Round(p.Tx, 1));
                    w.WriteNumber("ty", MathF.Round(p.Ty, 1));
                    if (p.HasStart)
                    {
                        w.WriteNumber("sx", MathF.Round(p.Sx, 1));
                        w.WriteNumber("sy", MathF.Round(p.Sy, 1));
                    }
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                w.WriteBoolean("par", s.PlayerAutoRepair);
                w.WriteBoolean("ear", s.EnemyAutoRepair);
                w.WriteNumber("pdt", s.PlayerDesiredT);
                w.WriteNumber("pdo", s.PlayerDesiredO);
                w.WriteNumber("pdb", s.PlayerDesiredB);
                w.WriteNumber("edt", s.EnemyDesiredT);
                w.WriteNumber("edo", s.EnemyDesiredO);
                w.WriteNumber("edb", s.EnemyDesiredB);
                if (s.PlayerCallToArmsCd > 0f) w.WriteNumber("pcta", MathF.Round(s.PlayerCallToArmsCd, 2));
                if (s.EnemyCallToArmsCd > 0f) w.WriteNumber("ecta", MathF.Round(s.EnemyCallToArmsCd, 2));
                if (s.Weather > 0) w.WriteNumber("wth", s.Weather);
                if (!string.IsNullOrEmpty(s.PlayerUpgradesCsv)) w.WriteString("pu", s.PlayerUpgradesCsv);
                if (!string.IsNullOrEmpty(s.EnemyUpgradesCsv)) w.WriteString("eu", s.EnemyUpgradesCsv);
                if (s.PlayerDoctrine > 0) w.WriteNumber("pdc", s.PlayerDoctrine);
                if (s.EnemyDoctrine > 0) w.WriteNumber("edc", s.EnemyDoctrine);
                if (!string.IsNullOrEmpty(s.MercenaryStockCsv)) w.WriteString("ms", s.MercenaryStockCsv);
                if (!string.IsNullOrEmpty(s.PlayerStatsCsv)) w.WriteString("ps", s.PlayerStatsCsv);
                if (!string.IsNullOrEmpty(s.EnemyStatsCsv)) w.WriteString("es", s.EnemyStatsCsv);
                if (!string.IsNullOrEmpty(s.PlayerLedgerCsv)) w.WriteString("plg", s.PlayerLedgerCsv);
                if (!string.IsNullOrEmpty(s.EnemyLedgerCsv)) w.WriteString("elg", s.EnemyLedgerCsv);
                if (s.AlertTimer > 0.05f)
                {
                    w.WriteNumber("alt", MathF.Round(s.AlertTimer, 2));
                    w.WriteNumber("alx", MathF.Round(s.AlertX, 1));
                    w.WriteNumber("aly", MathF.Round(s.AlertY, 1));
                    w.WriteNumber("alc", s.AlertCategory);
                }
                if (s.EnemyAlertTimer > 0.05f)
                {
                    w.WriteNumber("ealt", MathF.Round(s.EnemyAlertTimer, 2));
                    w.WriteNumber("ealx", MathF.Round(s.EnemyAlertX, 1));
                    w.WriteNumber("ealy", MathF.Round(s.EnemyAlertY, 1));
                    w.WriteNumber("ealc", s.EnemyAlertCategory);
                }
                if (!string.IsNullOrEmpty(s.DepletedTilesCsv)) w.WriteString("dt", s.DepletedTilesCsv);
                if (s.Commanders.Count > 0)
                {
                    w.WriteStartArray("cmd");
                    for (int i = 0; i < s.Commanders.Count; i++)
                    {
                        var c = s.Commanders[i];
                        w.WriteStartObject();
                        w.WriteNumber("id", c.Id);
                        w.WriteNumber("f", c.Faction);
                        w.WriteNumber("u", c.CommanderUnitId);
                        w.WriteNumber("d", c.Directive);
                        w.WriteNumber("tx", MathF.Round(c.TargetX, 1));
                        w.WriteNumber("ty", MathF.Round(c.TargetY, 1));
                        if (!string.IsNullOrEmpty(c.AttachedSquadsCsv)) w.WriteString("sq", c.AttachedSquadsCsv);
                        w.WriteEndObject();
                    }
                    w.WriteEndArray();
                }
                w.WriteNumber("mrt", MathF.Round(s.MercenaryRestockTimer, 1));
                WriteFallenHeroesJson(w, "pfh", s.PlayerFallenHeroes);
                WriteFallenHeroesJson(w, "efh", s.EnemyFallenHeroes);
                if (s.RelicDrops.Count > 0)
                {
                    w.WriteStartArray("rd");
                    for (int i = 0; i < s.RelicDrops.Count; i++)
                    {
                        var rd = s.RelicDrops[i];
                        w.WriteStartObject();
                        w.WriteNumber("id", rd.Id);
                        w.WriteNumber("k", rd.Kind);
                        w.WriteNumber("x", MathF.Round(rd.X, 1));
                        w.WriteNumber("y", MathF.Round(rd.Y, 1));
                        if (rd.Collected) w.WriteBoolean("c", true);
                        if (rd.DroppedByUnitId >= 0) w.WriteNumber("db", rd.DroppedByUnitId);
                        if (rd.DropIgnoreTimer > 0.05f) w.WriteNumber("di", MathF.Round(rd.DropIgnoreTimer, 2));
                        if (rd.IsObjectiveRelic) w.WriteBoolean("obj", true);
                        w.WriteEndObject();
                    }
                    w.WriteEndArray();
                }
                w.WriteStartArray("sq");
                for (int i = 0; i < s.Squads.Count; i++)
                {
                    var sq = s.Squads[i];
                    w.WriteStartObject();
                    w.WriteNumber("id", sq.Id);
                    w.WriteNumber("f", sq.Faction);
                    w.WriteString("n", sq.Name);
                    w.WriteNumber("ci", sq.ColorIndex);
                    w.WriteNumber("lt", sq.LieutenantUnitId);
                    w.WriteNumber("o", sq.Order);
                    w.WriteNumber("fm", sq.Formation);
                    w.WriteNumber("zx", MathF.Round(sq.ZoneX, 1));
                    w.WriteNumber("zy", MathF.Round(sq.ZoneY, 1));
                    w.WriteNumber("zr", MathF.Round(sq.ZoneRadius, 1));
                    w.WriteBoolean("ar", sq.AutoRecruit);
                    w.WriteBoolean("ac", sq.AttachedToCommander);
                    if (sq.IsRetreating) w.WriteBoolean("ret", true);
                    if (!string.IsNullOrEmpty(sq.MembersCsv)) w.WriteString("mb", sq.MembersCsv);
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                w.WriteStartArray("cb");
                for (int i = 0; i < s.Beacons.Count; i++)
                {
                    var cb = s.Beacons[i];
                    w.WriteStartObject();
                    w.WriteNumber("id", cb.Id);
                    w.WriteNumber("ow", cb.Owner);
                    w.WriteNumber("cf", cb.CapturingFaction);
                    w.WriteNumber("cp", MathF.Round(cb.CaptureProgress, 2));
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                w.WriteStartArray("cn");
                for (int i = 0; i < s.CreepNodes.Count; i++)
                {
                    var cn = s.CreepNodes[i];
                    w.WriteStartObject();
                    w.WriteNumber("id", cn.Id);
                    w.WriteNumber("f", cn.Faction);
                    w.WriteNumber("x", MathF.Round(cn.X, 1));
                    w.WriteNumber("y", MathF.Round(cn.Y, 1));
                    w.WriteNumber("hp", MathF.Round(cn.Hp, 1));
                    w.WriteNumber("mhp", MathF.Round(cn.MaxHp, 1));
                    if (MathF.Abs(cn.CreepRadius - 195f) > 0.5f) w.WriteNumber("cr", MathF.Round(cn.CreepRadius, 1));
                    if (MathF.Abs(cn.VisionTiles - 6f) > 0.05f) w.WriteNumber("vt", MathF.Round(cn.VisionTiles, 1));
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                w.WriteEndObject();
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        public static NetSnapshotMsg? DeserializeSnapshot(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            var s = new NetSnapshotMsg
            {
                ElapsedTime = (float)r.GetProperty("t").GetDouble(),
                Status = r.GetProperty("st").GetInt32(),
                PlayerRace = r.GetProperty("pr").GetInt32(),
                PlayerTimber = r.GetProperty("pt").GetInt32(),
                PlayerOre = r.GetProperty("po").GetInt32(),
                PlayerPopUsed = r.GetProperty("ppu").GetInt32(),
                PlayerPopCap = r.GetProperty("ppc").GetInt32(),
                PlayerKeepTier = r.GetProperty("pkt").GetInt32(),
                EnemyRace = r.GetProperty("er").GetInt32(),
                EnemyTimber = r.GetProperty("et").GetInt32(),
                EnemyOre = r.GetProperty("eo").GetInt32(),
                EnemyPopUsed = r.GetProperty("epu").GetInt32(),
                EnemyPopCap = r.GetProperty("epc").GetInt32(),
                EnemyKeepTier = r.GetProperty("ekt").GetInt32(),
                PlayerAutoRepair = !r.TryGetProperty("par", out var parEl) || parEl.GetBoolean(),
                EnemyAutoRepair = !r.TryGetProperty("ear", out var earEl) || earEl.GetBoolean(),
                PlayerDesiredT = r.TryGetProperty("pdt", out var pdtEl) ? pdtEl.GetInt32() : 2,
                PlayerDesiredO = r.TryGetProperty("pdo", out var pdoEl) ? pdoEl.GetInt32() : 2,
                PlayerDesiredB = r.TryGetProperty("pdb", out var pdbEl) ? pdbEl.GetInt32() : 1,
                EnemyDesiredT = r.TryGetProperty("edt", out var edtEl) ? edtEl.GetInt32() : 2,
                EnemyDesiredO = r.TryGetProperty("edo", out var edoEl) ? edoEl.GetInt32() : 2,
                EnemyDesiredB = r.TryGetProperty("edb", out var edbEl) ? edbEl.GetInt32() : 1,
                PlayerCallToArmsCd = r.TryGetProperty("pcta", out var pctaEl) ? (float)pctaEl.GetDouble() : 0f,
                EnemyCallToArmsCd = r.TryGetProperty("ecta", out var ectaEl) ? (float)ectaEl.GetDouble() : 0f,
                Weather = r.TryGetProperty("wth", out var wthEl) ? wthEl.GetInt32() : 0,
                PlayerUpgradesCsv = r.TryGetProperty("pu", out var puEl) ? (puEl.GetString() ?? "") : "",
                EnemyUpgradesCsv = r.TryGetProperty("eu", out var euEl) ? (euEl.GetString() ?? "") : "",
                PlayerDoctrine = r.TryGetProperty("pdc", out var pdcEl) ? pdcEl.GetInt32() : 0,
                EnemyDoctrine = r.TryGetProperty("edc", out var edcEl) ? edcEl.GetInt32() : 0,
                MercenaryStockCsv = r.TryGetProperty("ms", out var msEl) ? (msEl.GetString() ?? "") : "",
                MercenaryRestockTimer = r.TryGetProperty("mrt", out var mrtEl) ? (float)mrtEl.GetDouble() : 90f,
                PlayerStatsCsv = r.TryGetProperty("ps", out var psEl) ? (psEl.GetString() ?? "") : "",
                EnemyStatsCsv = r.TryGetProperty("es", out var esEl) ? (esEl.GetString() ?? "") : "",
                PlayerLedgerCsv = r.TryGetProperty("plg", out var plgEl) ? (plgEl.GetString() ?? "") : "",
                EnemyLedgerCsv = r.TryGetProperty("elg", out var elgEl) ? (elgEl.GetString() ?? "") : "",
                AlertTimer = r.TryGetProperty("alt", out var altEl) ? (float)altEl.GetDouble() : 0f,
                AlertX = r.TryGetProperty("alx", out var alxEl) ? (float)alxEl.GetDouble() : 0f,
                AlertY = r.TryGetProperty("aly", out var alyEl) ? (float)alyEl.GetDouble() : 0f,
                AlertCategory = r.TryGetProperty("alc", out var alcEl) ? alcEl.GetInt32() : 0,
                EnemyAlertTimer = r.TryGetProperty("ealt", out var ealtEl) ? (float)ealtEl.GetDouble() : 0f,
                EnemyAlertX = r.TryGetProperty("ealx", out var ealxEl) ? (float)ealxEl.GetDouble() : 0f,
                EnemyAlertY = r.TryGetProperty("ealy", out var ealyEl) ? (float)ealyEl.GetDouble() : 0f,
                EnemyAlertCategory = r.TryGetProperty("ealc", out var ealcEl) ? ealcEl.GetInt32() : 0,
                DepletedTilesCsv = r.TryGetProperty("dt", out var dtEl) ? (dtEl.GetString() ?? "") : "",
                IncomePerMinCsv = r.TryGetProperty("inc", out var incEl) ? (incEl.GetString() ?? "") : "",
                TimelineCsv = r.TryGetProperty("tl", out var tlEl) ? (tlEl.GetString() ?? "") : "",
                SurvivalWave = r.TryGetProperty("sw", out var swEl) ? swEl.GetInt32() : 0,
                SurvivalScore = r.TryGetProperty("ss", out var ssEl) ? ssEl.GetInt32() : 0,
                SurvivalWaveTimer = r.TryGetProperty("swt", out var swtEl) ? (float)swtEl.GetDouble() : 0f,
                ActiveBlessingsCsv = r.TryGetProperty("sbl", out var sblEl) ? (sblEl.GetString() ?? "") : "",
                MissionGoalTimer = r.TryGetProperty("mgt", out var mgtEl) ? (float)mgtEl.GetDouble() : 0f,
                MissionRelicsCollected = r.TryGetProperty("mrc", out var mrcEl) ? mrcEl.GetInt32() : 0,
                MissionTargetsDestroyed = r.TryGetProperty("mtd", out var mtdEl) ? mtdEl.GetInt32() : 0,
                SideQuestCompleted = r.TryGetProperty("sqc", out var sqcEl) && sqcEl.GetBoolean(),
                HasSideQuestPos = r.TryGetProperty("sqx", out var sqxHas) && r.TryGetProperty("sqy", out var sqyHas),
                SideQuestTargetX = r.TryGetProperty("sqx", out var sqxEl) ? (float)sqxEl.GetDouble() : 0f,
                SideQuestTargetY = r.TryGetProperty("sqy", out var sqyEl) ? (float)sqyEl.GetDouble() : 0f,
                MissionWaveIndex = r.TryGetProperty("mwi", out var mwiEl) ? mwiEl.GetInt32() : 0,
                TutorialStep = r.TryGetProperty("tut", out var tutStepEl) ? tutStepEl.GetInt32() : 0
            };
            if (r.TryGetProperty("cmd", out var cmdArr))
            {
                foreach (var ec in cmdArr.EnumerateArray())
                    s.Commanders.Add(new NetCommanderState
                    {
                        Id = ec.GetProperty("id").GetInt32(),
                        Faction = ec.GetProperty("f").GetInt32(),
                        CommanderUnitId = ec.GetProperty("u").GetInt32(),
                        Directive = ec.GetProperty("d").GetInt32(),
                        TargetX = (float)ec.GetProperty("tx").GetDouble(),
                        TargetY = (float)ec.GetProperty("ty").GetDouble(),
                        AttachedSquadsCsv = ec.TryGetProperty("sq", out var csqEl) ? (csqEl.GetString() ?? "") : ""
                    });
            }
            ReadFallenHeroesJson(r, "pfh", s.PlayerFallenHeroes);
            ReadFallenHeroesJson(r, "efh", s.EnemyFallenHeroes);
            if (r.TryGetProperty("rd", out var rdArr))
            {
                foreach (var er in rdArr.EnumerateArray())
                    s.RelicDrops.Add(new NetRelicDropState
                    {
                        Id = er.GetProperty("id").GetInt32(),
                        Kind = er.GetProperty("k").GetInt32(),
                        X = (float)er.GetProperty("x").GetDouble(),
                        Y = (float)er.GetProperty("y").GetDouble(),
                        Collected = er.TryGetProperty("c", out var rcEl) && rcEl.GetBoolean(),
                        DroppedByUnitId = er.TryGetProperty("db", out var rdbEl) ? rdbEl.GetInt32() : -1,
                        DropIgnoreTimer = er.TryGetProperty("di", out var rdiEl) ? (float)rdiEl.GetDouble() : 0f,
                        IsObjectiveRelic = er.TryGetProperty("obj", out var robjEl) && robjEl.GetBoolean()
                    });
            }
            foreach (var eu in r.GetProperty("u").EnumerateArray())
            {
                s.Units.Add(new NetUnitState
                {
                    Id = eu.GetProperty("id").GetInt32(),
                    Faction = eu.GetProperty("f").GetInt32(),
                    Type = eu.GetProperty("ty").GetInt32(),
                    X = (float)eu.GetProperty("x").GetDouble(),
                    Y = (float)eu.GetProperty("y").GetDouble(),
                    Hp = (float)eu.GetProperty("hp").GetDouble(),
                    MaxHp = (float)eu.GetProperty("mhp").GetDouble(),
                    State = eu.GetProperty("s").GetInt32(),
                    Rank = eu.GetProperty("r").GetInt32(),
                    IsHero = eu.GetProperty("h").GetBoolean(),
                    HeroLevel = eu.GetProperty("hl").GetInt32(),
                    IsBurrowed = eu.TryGetProperty("bur", out var bEl) && bEl.GetBoolean(),
                    HoldManualPosition = eu.TryGetProperty("hmp", out var hmpEl) && hmpEl.GetBoolean(),
                    OnCreep = eu.TryGetProperty("oc", out var ocEl) && ocEl.GetBoolean(),
                    FacingAngle = eu.TryGetProperty("fa", out var faEl) ? (float)faEl.GetDouble() : 0f,
                    VeterancyRank = eu.TryGetProperty("vr", out var vrEl) ? vrEl.GetInt32() : 0,
                    ShieldHp = eu.TryGetProperty("sh", out var shEl) ? (float)shEl.GetDouble() : 0f,
                    MilitiaTimer = eu.TryGetProperty("mil", out var milEl) ? (float)milEl.GetDouble() : 0f,
                    AutoCastEnabled = !eu.TryGetProperty("ac", out var acEl) || acEl.GetBoolean(),
                    IsSummoned = eu.TryGetProperty("sum", out var sumEl) && sumEl.GetBoolean(),
                    CarriedResourceKind = eu.TryGetProperty("ck", out var ckEl) ? ckEl.GetInt32() : 0,
                    CarriedAmount = eu.TryGetProperty("ca", out var caEl) ? caEl.GetInt32() : 0,
                    HeroLineage = eu.TryGetProperty("hlin", out var hlinEl) ? hlinEl.GetInt32() : 0,
                    CampaignHeroId = eu.TryGetProperty("ch", out var chEl) ? chEl.GetInt32() : 0,
                    HeroXp = eu.TryGetProperty("hxp", out var hxpEl) ? hxpEl.GetInt32() : 0,
                    TalentTier1 = eu.TryGetProperty("t1", out var t1El) ? t1El.GetInt32() : 0,
                    TalentTier2 = eu.TryGetProperty("t2", out var t2El) ? t2El.GetInt32() : 0,
                    RelicsCsv = eu.TryGetProperty("rel", out var relEl) ? (relEl.GetString() ?? "") : "",
                    SquadId = eu.TryGetProperty("sq", out var sqEl) ? sqEl.GetInt32() : -1,
                    HasVenomOrb = eu.TryGetProperty("vo", out var voEl) && voEl.GetBoolean(),
                    HasFrostArrows = eu.TryGetProperty("farr", out var farrEl) && farrEl.GetBoolean(),
                    IsCustomScaledBoss = eu.TryGetProperty("csb", out var csbEl) && csbEl.GetBoolean(),
                    ConsumablesCsv = eu.TryGetProperty("con", out var conEl) ? (conEl.GetString() ?? "") : "",
                    KillCount = eu.TryGetProperty("kc", out var kcEl) ? kcEl.GetInt32() : 0,
                    LtArchetype = eu.TryGetProperty("lta", out var ltaEl) ? ltaEl.GetInt32() : 0,
                    ActiveSquadAura = eu.TryGetProperty("asa", out var asaEl) ? asaEl.GetInt32() : 0,
                    AttackDamage = eu.TryGetProperty("dmg", out var dmgEl) ? (float)dmgEl.GetDouble() : 0f,
                    Armor = eu.TryGetProperty("arm", out var armEl) ? (float)armEl.GetDouble() : 0f,
                    HeroSkillCd = eu.TryGetProperty("hcd", out var hcdEl) ? (float)hcdEl.GetDouble() : 0f,
                    HeroUltCd = eu.TryGetProperty("ucd", out var ucdEl) ? (float)ucdEl.GetDouble() : 0f,
                    Skill1Cd = eu.TryGetProperty("s1c", out var s1cEl) ? (float)s1cEl.GetDouble() : 0f,
                    Skill2Cd = eu.TryGetProperty("s2c", out var s2cEl) ? (float)s2cEl.GetDouble() : 0f,
                    CreepNodeCd = eu.TryGetProperty("cnc", out var cncEl) ? (float)cncEl.GetDouble() : 0f,
                    BuffTimer = eu.TryGetProperty("bft", out var bftEl) ? (float)bftEl.GetDouble() : 0f,
                    SlowTimer = eu.TryGetProperty("slt", out var sltEl) ? (float)sltEl.GetDouble() : 0f,
                    SlowIsAcid = eu.TryGetProperty("sia", out var siaEl) && siaEl.GetBoolean(),
                    Disciplines = eu.TryGetProperty("dis", out var disEl) ? disEl.GetInt32() : 0,
                    Name = eu.TryGetProperty("nm", out var nmEl) ? (nmEl.GetString() ?? "") : "",
                    ShieldTimer = eu.TryGetProperty("sht", out var shtEl) ? (float)shtEl.GetDouble() : 0f,
                    BossTelegraphTimer = eu.TryGetProperty("btt", out var bttEl) ? (float)bttEl.GetDouble() : 0f,
                    BossTelegraphX = eu.TryGetProperty("btx", out var btxEl) ? (float)btxEl.GetDouble() : 0f,
                    BossTelegraphY = eu.TryGetProperty("bty", out var btyEl) ? (float)btyEl.GetDouble() : 0f,
                    BossTelegraphRadius = eu.TryGetProperty("btr", out var btrEl) ? (float)btrEl.GetDouble() : 0f,
                    TrainingBuildingId = eu.TryGetProperty("tb", out var tbEl) ? tbEl.GetInt32() : -1,
                    TrainingTargetType = eu.TryGetProperty("tt", out var ttEl) ? ttEl.GetInt32() : -1,
                    TrainingTimer = eu.TryGetProperty("trt", out var trtEl) ? (float)trtEl.GetDouble() : 0f,
                    TrainingTotalTime = eu.TryGetProperty("trtot", out var trtotEl) ? (float)trtotEl.GetDouble() : 0f,
                    AssignedDuty = eu.TryGetProperty("du", out var duEl) ? duEl.GetInt32() : 0,
                    ManualDutyOverride = eu.TryGetProperty("mdo", out var mdoEl) && mdoEl.GetBoolean(),
                    IsPatrolling = eu.TryGetProperty("pat", out var patEl) && patEl.GetBoolean(),
                    PatrolAX = eu.TryGetProperty("pax", out var paxEl) ? (float)paxEl.GetDouble() : 0f,
                    PatrolAY = eu.TryGetProperty("pay", out var payEl) ? (float)payEl.GetDouble() : 0f,
                    PatrolBX = eu.TryGetProperty("pbx", out var pbxEl) ? (float)pbxEl.GetDouble() : 0f,
                    PatrolBY = eu.TryGetProperty("pby", out var pbyEl) ? (float)pbyEl.GetDouble() : 0f,
                    IsSleeping = eu.TryGetProperty("slp", out var slpEl) && slpEl.GetBoolean(),
                    HasAttackGround = eu.TryGetProperty("agx", out var agxEl) && eu.TryGetProperty("agy", out var agyEl),
                    AttackGroundX = eu.TryGetProperty("agx", out var agxv) ? (float)agxv.GetDouble() : 0f,
                    AttackGroundY = eu.TryGetProperty("agy", out var agyv) ? (float)agyv.GetDouble() : 0f,
                    HasAttackMove = eu.TryGetProperty("amx", out var amxEl) && eu.TryGetProperty("amy", out var amyEl),
                    AttackMoveX = eu.TryGetProperty("amx", out var amxv) ? (float)amxv.GetDouble() : 0f,
                    AttackMoveY = eu.TryGetProperty("amy", out var amyv) ? (float)amyv.GetDouble() : 0f,
                    HasManualMove = eu.TryGetProperty("mmx", out var mmxEl) && eu.TryGetProperty("mmy", out var mmyEl),
                    ManualMoveX = eu.TryGetProperty("mmx", out var mmxv) ? (float)mmxv.GetDouble() : 0f,
                    ManualMoveY = eu.TryGetProperty("mmy", out var mmyv) ? (float)mmyv.GetDouble() : 0f,
                    HasTargetTile = eu.TryGetProperty("ttx", out var ttxEl) && eu.TryGetProperty("tty", out var ttyEl),
                    TargetTileX = eu.TryGetProperty("ttx", out var ttxv) ? ttxv.GetInt32() : 0,
                    TargetTileY = eu.TryGetProperty("tty", out var ttyv) ? ttyv.GetInt32() : 0,
                    TargetUnitId = eu.TryGetProperty("tu", out var tuEl) ? tuEl.GetInt32() : -1,
                    TargetBuildingId = eu.TryGetProperty("tbi", out var tbiEl) ? tbiEl.GetInt32() : -1,
                    WarcallerAuraTimer = eu.TryGetProperty("wat", out var watEl) ? (float)watEl.GetDouble() : 0f,
                    HasLieutenantAura = eu.TryGetProperty("hla", out var hlaEl) && hlaEl.GetBoolean(),
                    SummonLifeRemaining = eu.TryGetProperty("slr", out var slrEl) ? (float)slrEl.GetDouble() : 0f,
                    WaypointsCsv = eu.TryGetProperty("wp", out var wpEl) ? (wpEl.GetString() ?? "") : ""
                });
            }
            foreach (var eb in r.GetProperty("b").EnumerateArray())
            {
                s.Buildings.Add(new NetBuildingState
                {
                    Id = eb.GetProperty("id").GetInt32(),
                    Faction = eb.GetProperty("f").GetInt32(),
                    Type = eb.GetProperty("ty").GetInt32(),
                    TileX = eb.GetProperty("tx").GetInt32(),
                    TileY = eb.GetProperty("ty2").GetInt32(),
                    Hp = (float)eb.GetProperty("hp").GetDouble(),
                    MaxHp = (float)eb.GetProperty("mhp").GetDouble(),
                    IsConstructed = eb.GetProperty("c").GetBoolean(),
                    BuildProgress = (float)eb.GetProperty("bp").GetDouble(),
                    IsMorphing = eb.GetProperty("m").GetBoolean(),
                    TowerMode = eb.TryGetProperty("tm", out var tmp) ? tmp.GetInt32() : 0,
                    RallyX = eb.TryGetProperty("rx", out var rxEl) ? (float)rxEl.GetDouble() : 0f,
                    RallyY = eb.TryGetProperty("ry", out var ryEl) ? (float)ryEl.GetDouble() : 0f,
                    RallyTargetUnitId = eb.TryGetProperty("rtu", out var rtuEl) ? rtuEl.GetInt32() : -1,
                    RallyResX = eb.TryGetProperty("rrx", out var rrxEl) ? rrxEl.GetInt32() : -1,
                    RallyResY = eb.TryGetProperty("rry", out var rryEl) ? rryEl.GetInt32() : -1,
                    RallyResKind = eb.TryGetProperty("rrk", out var rrkEl) ? rrkEl.GetInt32() : 0,
                    LarvaCharges = eb.TryGetProperty("lv", out var lvEl) ? lvEl.GetInt32() : 0,
                    LarvaTimer = eb.TryGetProperty("lt", out var ltEl) ? (float)ltEl.GetDouble() : 0f,
                    AutoTrainPeasants = eb.TryGetProperty("atp", out var atpEl) && atpEl.GetBoolean(),
                    AutoTrainTarget = eb.TryGetProperty("att", out var attEl) ? attEl.GetInt32() : 6,
                    ActiveUpgrade = eb.TryGetProperty("au", out var auEl) ? auEl.GetInt32() : 0,
                    UpgradeTimer = eb.TryGetProperty("ut", out var utEl) ? (float)utEl.GetDouble() : 0f,
                    UpgradeTotalTime = eb.TryGetProperty("utt", out var uttEl) ? (float)uttEl.GetDouble() : 0f,
                    PendingTowerUpgrade = eb.TryGetProperty("ptu", out var ptuEl) ? ptuEl.GetInt32() : 0,
                    TowerUpgradeTimer = eb.TryGetProperty("tut", out var tutEl) ? (float)tutEl.GetDouble() : 0f,
                    TowerUpgradeTotalTime = eb.TryGetProperty("tutt", out var tuttEl) ? (float)tuttEl.GetDouble() : 0f,
                    TrainQueueCsv = eb.TryGetProperty("tq", out var tqEl) ? (tqEl.GetString() ?? "") : "",
                    CurrentTrainTimer = eb.TryGetProperty("ctt", out var cttEl) ? (float)cttEl.GetDouble() : 0f,
                    CurrentTrainTotal = eb.TryGetProperty("ctot", out var ctotEl) ? (float)ctotEl.GetDouble() : 0f,
                    ActiveTraineesCsv = eb.TryGetProperty("atv", out var atvEl) ? (atvEl.GetString() ?? "") : ""
                });
            }
            if (r.TryGetProperty("p", out var pa))
            {
                foreach (var ep in pa.EnumerateArray())
                {
                    s.Projectiles.Add(new NetProjectileState
                    {
                        Kind = ep.GetProperty("k").GetInt32(),
                        Faction = ep.GetProperty("f").GetInt32(),
                        X = (float)ep.GetProperty("x").GetDouble(),
                        Y = (float)ep.GetProperty("y").GetDouble(),
                        Tx = (float)ep.GetProperty("tx").GetDouble(),
                        Ty = (float)ep.GetProperty("ty").GetDouble(),
                        HasStart = ep.TryGetProperty("sx", out var sxEl) && ep.TryGetProperty("sy", out var syEl),
                        Sx = ep.TryGetProperty("sx", out var sxv) ? (float)sxv.GetDouble() : 0f,
                        Sy = ep.TryGetProperty("sy", out var syv) ? (float)syv.GetDouble() : 0f
                    });
                }
            }
            if (r.TryGetProperty("cb", out var cba))
            {
                foreach (var eb in cba.EnumerateArray())
                    s.Beacons.Add(new NetBeaconState
                    {
                        Id = eb.GetProperty("id").GetInt32(),
                        Owner = eb.GetProperty("ow").GetInt32(),
                        CapturingFaction = eb.GetProperty("cf").GetInt32(),
                        CaptureProgress = (float)eb.GetProperty("cp").GetDouble()
                    });
            }
            if (r.TryGetProperty("cn", out var cna))
            {
                foreach (var en in cna.EnumerateArray())
                    s.CreepNodes.Add(new NetCreepNodeState
                    {
                        Id = en.GetProperty("id").GetInt32(),
                        Faction = en.GetProperty("f").GetInt32(),
                        X = (float)en.GetProperty("x").GetDouble(),
                        Y = (float)en.GetProperty("y").GetDouble(),
                        Hp = (float)en.GetProperty("hp").GetDouble(),
                        MaxHp = (float)en.GetProperty("mhp").GetDouble(),
                        CreepRadius = en.TryGetProperty("cr", out var crEl) ? (float)crEl.GetDouble() : 195f,
                        VisionTiles = en.TryGetProperty("vt", out var vtEl) ? (float)vtEl.GetDouble() : 6f
                    });
            }
            if (r.TryGetProperty("sq", out var sqa))
            {
                foreach (var es in sqa.EnumerateArray())
                    s.Squads.Add(new NetSquadState
                    {
                        Id = es.GetProperty("id").GetInt32(),
                        Faction = es.GetProperty("f").GetInt32(),
                        Name = es.TryGetProperty("n", out var nEl) ? (nEl.GetString() ?? "Squad") : "Squad",
                        ColorIndex = es.TryGetProperty("ci", out var ciEl) ? ciEl.GetInt32() : 0,
                        LieutenantUnitId = es.TryGetProperty("lt", out var ltEl) ? ltEl.GetInt32() : -1,
                        Order = es.TryGetProperty("o", out var oEl) ? oEl.GetInt32() : 0,
                        Formation = es.TryGetProperty("fm", out var fmEl) ? fmEl.GetInt32() : 0,
                        ZoneX = es.TryGetProperty("zx", out var zxEl) ? (float)zxEl.GetDouble() : 0f,
                        ZoneY = es.TryGetProperty("zy", out var zyEl) ? (float)zyEl.GetDouble() : 0f,
                        ZoneRadius = es.TryGetProperty("zr", out var zrEl) ? (float)zrEl.GetDouble() : 220f,
                        AutoRecruit = !es.TryGetProperty("ar", out var arEl) || arEl.GetBoolean(),
                        AttachedToCommander = !es.TryGetProperty("ac", out var acEl) || acEl.GetBoolean(),
                        IsRetreating = es.TryGetProperty("ret", out var retEl) && retEl.GetBoolean(),
                        MembersCsv = es.TryGetProperty("mb", out var mbEl) ? (mbEl.GetString() ?? "") : ""
                    });
            }
            return s;
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
            {
                return null;
            }
        }

        public static NetSnapshotMsg BuildSnapshot(SimulationWorld w)
        {
            var s = new NetSnapshotMsg
            {
                ElapsedTime = w.ElapsedTime,
                Status = (int)w.Status,
                PlayerRace = (int)w.Player.Race,
                PlayerTimber = w.Player.Timber,
                PlayerOre = w.Player.Ore,
                PlayerPopUsed = w.Player.PopUsed,
                PlayerPopCap = w.Player.PopCap,
                PlayerKeepTier = w.Player.KeepTier,
                EnemyRace = (int)w.Enemy.Race,
                EnemyTimber = w.Enemy.Timber,
                EnemyOre = w.Enemy.Ore,
                EnemyPopUsed = w.Enemy.PopUsed,
                EnemyPopCap = w.Enemy.PopCap,
                EnemyKeepTier = w.Enemy.KeepTier,
                PlayerAutoRepair = w.Player.AutoRepairEnabled,
                EnemyAutoRepair = w.Enemy.AutoRepairEnabled,
                PlayerDesiredT = w.Player.DesiredTimberWorkers,
                PlayerDesiredO = w.Player.DesiredOreWorkers,
                PlayerDesiredB = w.Player.DesiredBuilderWorkers,
                EnemyDesiredT = w.Enemy.DesiredTimberWorkers,
                EnemyDesiredO = w.Enemy.DesiredOreWorkers,
                EnemyDesiredB = w.Enemy.DesiredBuilderWorkers,
                PlayerCallToArmsCd = w.Player.CallToArmsCooldown,
                EnemyCallToArmsCd = w.Enemy.CallToArmsCooldown,
                Weather = (int)w.CurrentWeather,
                PlayerUpgradesCsv = FormatUpgradesCsv(w.Player),
                EnemyUpgradesCsv = FormatUpgradesCsv(w.Enemy),
                PlayerDoctrine = (int)w.Player.Doctrine,
                EnemyDoctrine = (int)w.Enemy.Doctrine,
                MercenaryStockCsv = $"{w.MercenaryStock[0]},{w.MercenaryStock[1]},{w.MercenaryStock[2]}",
                MercenaryRestockTimer = w.MercenaryRestockTimer,
                PlayerStatsCsv = $"{w.TotalTimberHarvested},{w.TotalOreHarvested},{w.EnemiesSlainCount},{w.BuildingsRazedCount},{w.UnitsTrainedCount},{w.PeakArmySize},{w.BossesSlainCount},{w.RelicsCollectedCount},{w.BeaconsCapturedCount},{(int)w.TotalDamageDealt}",
                EnemyStatsCsv = $"{w.EnemyTotalTimberHarvested},{w.EnemyTotalOreHarvested},{w.EnemyEnemiesSlainCount},{w.EnemyBuildingsRazedCount},{w.EnemyUnitsTrainedCount},{w.EnemyPeakArmySize},{w.EnemyBossesSlainCount},{w.EnemyRelicsCollectedCount},{w.EnemyBeaconsCapturedCount},{(int)w.EnemyTotalDamageDealt}",
                PlayerLedgerCsv = w.ExportWarLedgerCsv(FactionId.Player),
                EnemyLedgerCsv = w.ExportWarLedgerCsv(FactionId.Enemy),
                AlertTimer = w.AlertTimer,
                AlertX = w.LastAlertPosition.X,
                AlertY = w.LastAlertPosition.Y,
                AlertCategory = (int)w.LastAlertCategory,
                EnemyAlertTimer = w.GetAlertState(FactionId.Enemy).Timer,
                EnemyAlertX = w.GetAlertState(FactionId.Enemy).Position.X,
                EnemyAlertY = w.GetAlertState(FactionId.Enemy).Position.Y,
                EnemyAlertCategory = (int)w.GetAlertState(FactionId.Enemy).Category,
                DepletedTilesCsv = FormatIntListCsv(w.Map.DepletedTileIndices),
                IncomePerMinCsv = $"{w.PlayerTimberIncomePerMin},{w.PlayerOreIncomePerMin},{w.EnemyTimberIncomePerMin},{w.EnemyOreIncomePerMin}",
                TimelineCsv = FormatTimelineCsv(w.Timeline),
                SurvivalWave = w.IsSurvivalMode ? w.SurvivalWave : 0,
                SurvivalScore = w.IsSurvivalMode ? w.SurvivalScore : 0,
                SurvivalWaveTimer = w.IsSurvivalMode ? w.SurvivalWaveTimer : 0f,
                ActiveBlessingsCsv = w.IsSurvivalMode && w.ActiveBlessings.Count > 0 ? FormatBlessingsCsv(w.ActiveBlessings) : "",
                MissionGoalTimer = w.ActiveMissionId > 0 ? w.MissionGoalTimer : 0f,
                MissionRelicsCollected = w.ActiveMissionId > 0 ? w.MissionRelicsCollectedCount : 0,
                MissionTargetsDestroyed = w.ActiveMissionId > 0 ? w.MissionTargetsDestroyedCount : 0,
                SideQuestCompleted = w.ActiveMissionId > 0 && w.SideQuestCompleted,
                HasSideQuestPos = w.ActiveMissionId > 0 && w.SideQuestActive && !w.SideQuestCompleted && w.SideQuestTargetPos.LengthSquared() > 1f,
                SideQuestTargetX = w.ActiveMissionId > 0 && w.SideQuestActive && !w.SideQuestCompleted ? w.SideQuestTargetPos.X : 0f,
                SideQuestTargetY = w.ActiveMissionId > 0 && w.SideQuestActive && !w.SideQuestCompleted ? w.SideQuestTargetPos.Y : 0f,
                MissionWaveIndex = w.ActiveMissionId > 0 && w.ActiveMissionGoalKind == MissionGoalKind.SurviveTimer ? w.MissionWaveIndex : 0,
                TutorialStep = w.IsTutorialMode ? w.TutorialStep : 0
            };
            for (int i = 0; i < w.Commanders.Count; i++)
            {
                var c = w.Commanders[i];
                s.Commanders.Add(new NetCommanderState
                {
                    Id = c.Id,
                    Faction = (int)c.Faction,
                    CommanderUnitId = c.CommanderUnitId,
                    Directive = (int)c.Directive,
                    TargetX = c.DirectiveTarget.X,
                    TargetY = c.DirectiveTarget.Y,
                    AttachedSquadsCsv = FormatIntListCsv(c.AttachedSquadIds)
                });
            }
            CopyFallenHeroesToNet(w.Player.FallenHeroes, s.PlayerFallenHeroes);
            CopyFallenHeroesToNet(w.Enemy.FallenHeroes, s.EnemyFallenHeroes);
            for (int i = 0; i < w.RelicDrops.Count; i++)
            {
                var rd = w.RelicDrops[i];
                if (rd.Collected) continue;
                s.RelicDrops.Add(new NetRelicDropState
                {
                    Id = rd.Id,
                    Kind = (int)rd.Kind,
                    X = rd.Position.X,
                    Y = rd.Position.Y,
                    Collected = rd.Collected,
                    DroppedByUnitId = rd.DroppedByUnitId,
                    DropIgnoreTimer = rd.DropIgnoreTimer,
                    IsObjectiveRelic = rd.IsObjectiveRelic
                });
            }
            for (int i = 0; i < w.Squads.Count; i++)
            {
                var sq = w.Squads[i];
                s.Squads.Add(new NetSquadState
                {
                    Id = sq.Id,
                    Faction = (int)sq.Faction,
                    Name = sq.Name,
                    ColorIndex = sq.ColorIndex,
                    LieutenantUnitId = sq.LieutenantUnitId,
                    Order = (int)sq.Order,
                    Formation = (int)sq.Formation,
                    ZoneX = sq.ZoneCenter.X,
                    ZoneY = sq.ZoneCenter.Y,
                    ZoneRadius = sq.ZoneRadius,
                    AutoRecruit = sq.AutoRecruit,
                    AttachedToCommander = sq.AttachedToCommander,
                    IsRetreating = sq.IsRetreating,
                    MembersCsv = FormatIntListCsv(sq.MemberIds)
                });
            }
            for (int i = 0; i < w.ControlBeacons.Count; i++)
            {
                var cb = w.ControlBeacons[i];
                s.Beacons.Add(new NetBeaconState { Id = cb.Id, Owner = (int)cb.Owner, CapturingFaction = (int)cb.CapturingFaction, CaptureProgress = cb.CaptureProgress });
            }
            for (int i = 0; i < w.CreepNodes.Count; i++)
            {
                var cn = w.CreepNodes[i];
                if (!cn.IsAlive) continue;
                s.CreepNodes.Add(new NetCreepNodeState { Id = cn.Id, Faction = (int)cn.Faction, X = cn.Position.X, Y = cn.Position.Y, Hp = cn.Hp, MaxHp = cn.MaxHp, CreepRadius = cn.CreepRadius, VisionTiles = cn.VisionTiles });
            }
            for (int i = 0; i < w.Units.Count; i++)
            {
                var u = w.Units[i];
                if (!u.IsAlive) continue;
                s.Units.Add(new NetUnitState
                {
                    Id = u.Id,
                    Faction = (int)u.Faction,
                    Type = (int)u.Type,
                    X = u.Position.X,
                    Y = u.Position.Y,
                    Hp = u.Hp,
                    MaxHp = u.MaxHp,
                    State = (int)u.State,
                    Rank = (int)u.Rank,
                    IsHero = u.IsHero,
                    HeroLevel = u.HeroLevel,
                    IsBurrowed = u.IsBurrowed,
                    HoldManualPosition = u.HoldManualPosition,
                    OnCreep = u.OnCreep,
                    FacingAngle = u.FacingAngle,
                    VeterancyRank = u.VeterancyRank,
                    ShieldHp = u.ShieldHp,
                    MilitiaTimer = u.MilitiaTimer,
                    AutoCastEnabled = u.AutoCastEnabled,
                    IsSummoned = u.IsSummoned,
                    CarriedResourceKind = (int)u.CarriedResourceKind,
                    CarriedAmount = u.CarriedAmount,
                    HeroLineage = (int)u.HeroLineage,
                    CampaignHeroId = (int)u.CampaignHeroId,
                    HeroXp = u.HeroXp,
                    TalentTier1 = (int)u.TalentTier1,
                    TalentTier2 = (int)u.TalentTier2,
                    RelicsCsv = FormatRelicsCsv(u.Relics),
                    SquadId = u.SquadId,
                    HasVenomOrb = u.HasVenomOrb,
                    HasFrostArrows = u.HasFrostArrows,
                    IsCustomScaledBoss = u.IsCustomScaledBoss,
                    ConsumablesCsv = FormatConsumablesCsv(u.Consumables),
                    KillCount = u.KillCount,
                    LtArchetype = (int)u.LtArchetype,
                    ActiveSquadAura = (int)u.ActiveSquadAura,
                    AttackDamage = u.AttackDamage,
                    Armor = u.Armor,
                    HeroSkillCd = u.HeroSkillCooldown,
                    HeroUltCd = u.HeroUltCooldown,
                    Skill1Cd = u.SpecialSkill1Cooldown,
                    Skill2Cd = u.SpecialSkill2Cooldown,
                    CreepNodeCd = u.CreepNodeCooldown,
                    BuffTimer = u.BuffTimer,
                    SlowTimer = u.SlowTimer,
                    SlowIsAcid = u.SlowIsAcid && u.SlowTimer > 0f,
                    Disciplines = (int)u.Disciplines,
                    Name = u.Name,
                    ShieldTimer = u.ShieldTimer,
                    BossTelegraphTimer = u.BossTelegraphTimer,
                    BossTelegraphX = u.BossTelegraphPos.X,
                    BossTelegraphY = u.BossTelegraphPos.Y,
                    BossTelegraphRadius = u.BossTelegraphRadius,
                    TrainingBuildingId = u.TrainingBuildingId,
                    TrainingTargetType = u.TrainingTargetType.HasValue ? (int)u.TrainingTargetType.Value : -1,
                    TrainingTimer = u.TrainingTimer,
                    TrainingTotalTime = u.TrainingTotalTime,
                    AssignedDuty = (int)u.AssignedDuty,
                    ManualDutyOverride = u.ManualDutyOverride,
                    IsPatrolling = u.IsPatrolling && u.PatrolAnchorA.HasValue && u.PatrolAnchorB.HasValue,
                    PatrolAX = u.PatrolAnchorA?.X ?? 0f,
                    PatrolAY = u.PatrolAnchorA?.Y ?? 0f,
                    PatrolBX = u.PatrolAnchorB?.X ?? 0f,
                    PatrolBY = u.PatrolAnchorB?.Y ?? 0f,
                    IsSleeping = u.IsSleeping,
                    HasAttackGround = u.AttackGroundTarget.HasValue,
                    AttackGroundX = u.AttackGroundTarget?.X ?? 0f,
                    AttackGroundY = u.AttackGroundTarget?.Y ?? 0f,
                    HasAttackMove = u.AttackMoveTarget.HasValue,
                    AttackMoveX = u.AttackMoveTarget?.X ?? 0f,
                    AttackMoveY = u.AttackMoveTarget?.Y ?? 0f,
                    HasManualMove = u.ManualMoveTarget.HasValue,
                    ManualMoveX = u.ManualMoveTarget?.X ?? 0f,
                    ManualMoveY = u.ManualMoveTarget?.Y ?? 0f,
                    HasTargetTile = u.TargetTile.HasValue,
                    TargetTileX = u.TargetTile?.X ?? 0,
                    TargetTileY = u.TargetTile?.Y ?? 0,
                    TargetUnitId = u.TargetUnitId,
                    TargetBuildingId = u.TargetBuildingId,
                    WarcallerAuraTimer = u.WarcallerAuraTimer,
                    HasLieutenantAura = u.HasLieutenantAura,
                    SummonLifeRemaining = u.IsSummoned ? u.SummonLifeRemaining : 0f,
                    WaypointsCsv = FormatWaypointsCsv(u.WaypointQueue)
                });
            }
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                var b = w.Buildings[i];
                if (!b.IsAlive) continue;
                s.Buildings.Add(new NetBuildingState
                {
                    Id = b.Id,
                    Faction = (int)b.Faction,
                    Type = (int)b.Type,
                    TileX = b.TileOrigin.X,
                    TileY = b.TileOrigin.Y,
                    Hp = b.Hp,
                    MaxHp = b.MaxHp,
                    IsConstructed = b.IsConstructed,
                    BuildProgress = b.BuildProgress,
                    IsMorphing = b.IsMorphing,
                    TowerMode = (int)b.TowerMode,
                    RallyX = b.RallyPoint.X,
                    RallyY = b.RallyPoint.Y,
                    RallyTargetUnitId = b.RallyTargetUnitId,
                    RallyResX = b.RallyResourceTile.HasValue ? b.RallyResourceTile.Value.X : -1,
                    RallyResY = b.RallyResourceTile.HasValue ? b.RallyResourceTile.Value.Y : -1,
                    RallyResKind = (int)b.RallyResourceKind,
                    LarvaCharges = b.LarvaCharges,
                    LarvaTimer = b.LarvaTimer,
                    AutoTrainPeasants = b.AutoTrainPeasants,
                    AutoTrainTarget = b.AutoTrainTarget,
                    ActiveUpgrade = (int)b.ActiveUpgrade,
                    UpgradeTimer = b.UpgradeTimer,
                    UpgradeTotalTime = b.UpgradeTotalTime,
                    PendingTowerUpgrade = (int)b.PendingTowerUpgrade,
                    TowerUpgradeTimer = b.TowerUpgradeTimer,
                    TowerUpgradeTotalTime = b.TowerUpgradeTotalTime,
                    TrainQueueCsv = FormatTrainQueueCsv(b.TrainQueue),
                    CurrentTrainTimer = b.CurrentTrainTimer,
                    CurrentTrainTotal = b.CurrentTrainTotal,
                    ActiveTraineesCsv = FormatIntListCsv(b.ActiveTraineeIds)
                });
            }
            for (int i = 0; i < w.Projectiles.Count; i++)
            {
                var p = w.Projectiles[i];
                s.Projectiles.Add(new NetProjectileState
                {
                    Kind = (int)p.Kind,
                    Faction = (int)p.Faction,
                    X = p.Position.X,
                    Y = p.Position.Y,
                    Tx = p.FallbackTarget.X,
                    Ty = p.FallbackTarget.Y,
                    Sx = p.StartPos.X,
                    Sy = p.StartPos.Y,
                    HasStart = true
                });
            }
            return s;
        }

        private static string FormatRelicsCsv(List<RelicKind> relics)
        {
            if (relics.Count == 0) return "";
            var sb = new System.Text.StringBuilder(relics.Count * 3);
            for (int i = 0; i < relics.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append((int)relics[i]);
            }
            return sb.ToString();
        }

        public static void ApplySnapshot(SimulationWorld w, NetSnapshotMsg s, bool snapPositions = false)
        {
            w.ElapsedTime = s.ElapsedTime;
            w.Status = (MatchStatus)s.Status;
            w.Player.Race = (RaceId)s.PlayerRace;
            w.Player.Timber = s.PlayerTimber;
            w.Player.Ore = s.PlayerOre;
            w.Player.PopUsed = s.PlayerPopUsed;
            w.Player.PopCap = s.PlayerPopCap;
            w.Player.KeepTier = s.PlayerKeepTier;
            w.Enemy.Race = (RaceId)s.EnemyRace;
            w.Enemy.Timber = s.EnemyTimber;
            w.Enemy.Ore = s.EnemyOre;
            w.Enemy.PopUsed = s.EnemyPopUsed;
            w.Enemy.PopCap = s.EnemyPopCap;
            w.Enemy.KeepTier = s.EnemyKeepTier;
            if ((int)w.CurrentWeather != s.Weather)
                w.SetWeather((WeatherKind)s.Weather, s.Weather == 0 ? 0f : 1f);

            var unitLookup = new Dictionary<int, UnitEntity>(w.Units.Count + s.Units.Count);
            for (int i = 0; i < w.Units.Count; i++) unitLookup[w.Units[i].Id] = w.Units[i];
            var seenUnits = new HashSet<int>(s.Units.Count);
            for (int i = 0; i < s.Units.Count; i++)
            {
                var su = s.Units[i];
                seenUnits.Add(su.Id);
                unitLookup.TryGetValue(su.Id, out var existing);
                if (existing != null && existing.Faction != (FactionId)su.Faction)
                {
                    w.Units.Remove(existing);
                    unitLookup.Remove(su.Id);
                    existing = null;
                }
                if (existing != null)
                {
                    UnitType newType = (UnitType)su.Type;
                    bool typeChanged = existing.Type != newType;
                    if (typeChanged)
                    {
                        existing.Type = newType;
                        var newSpec = GameCatalog.GetUnit(newType);
                        existing.Armor = newSpec.Armor;
                        existing.AttackDamage = newSpec.AttackDamage;
                    }
                    Vec2 prevPos = existing.Position;
                    Vec2 targetPos = new(su.X, su.Y);
                    float d = Vec2.Distance(prevPos, targetPos);
                    existing.Position = (!snapPositions && d > 1f && d < 120f) ? Vec2.Lerp(prevPos, targetPos, 0.55f) : targetPos;
                    existing.Velocity = (!snapPositions && d > 1f && d < 120f) ? (targetPos - prevPos) * 10f : Vec2.Zero;
                    existing.Hp = su.Hp;
                    existing.MaxHp = su.MaxHp;
                    existing.State = (UnitState)su.State;
                    existing.Rank = (OfficerRank)su.Rank;
                    bool wasHero = existing.IsHero;
                    existing.IsHero = su.IsHero;
                    if (!wasHero && existing.IsHero)
                        w.Events.Add(new SimEvent(SimEventKind.HeroAscended, existing.Position, existing.Faction, 0f, $"HERO: {existing.DisplayName}"));
                    existing.HeroLevel = su.HeroLevel;
                    existing.IsBurrowed = su.IsBurrowed;
                    existing.HoldManualPosition = su.HoldManualPosition;
                    existing.OnCreep = su.OnCreep;
                    existing.FacingAngle = su.FacingAngle;
                    existing.VeterancyRank = su.VeterancyRank;
                    existing.ShieldHp = su.ShieldHp;
                    existing.MilitiaTimer = su.MilitiaTimer;
                    existing.AutoCastEnabled = su.AutoCastEnabled;
                    existing.IsSummoned = su.IsSummoned;
                    existing.SummonLifeRemaining = su.SummonLifeRemaining;
                    existing.WarcallerAuraTimer = su.WarcallerAuraTimer;
                    existing.HasLieutenantAura = su.HasLieutenantAura;
                    existing.TargetUnitId = su.TargetUnitId;
                    existing.TargetBuildingId = su.TargetBuildingId;
                    existing.AttackMoveTarget = su.HasAttackMove ? new Vec2(su.AttackMoveX, su.AttackMoveY) : null;
                    existing.ManualMoveTarget = su.HasManualMove ? new Vec2(su.ManualMoveX, su.ManualMoveY) : null;
                    existing.TargetTile = su.HasTargetTile ? new Int2(su.TargetTileX, su.TargetTileY) : null;
                    existing.CarriedResourceKind = (TileKind)su.CarriedResourceKind;
                    existing.CarriedAmount = su.CarriedAmount;
                    existing.HeroLineage = (HeroLineage)su.HeroLineage;
                    existing.CampaignHeroId = (CampaignHeroId)su.CampaignHeroId;
                    existing.HeroXp = su.HeroXp;
                    existing.HeroXpNext = 100 + Math.Max(0, su.HeroLevel - 1) * 85;
                    existing.TalentTier1 = (HeroTalent)su.TalentTier1;
                    existing.TalentTier2 = (HeroTalent)su.TalentTier2;
                    existing.SquadId = su.SquadId;
                    existing.HasVenomOrb = su.HasVenomOrb;
                    existing.HasFrostArrows = su.HasFrostArrows;
                    existing.IsCustomScaledBoss = su.IsCustomScaledBoss;
                    existing.KillCount = su.KillCount;
                    existing.LtArchetype = (LieutenantArchetype)su.LtArchetype;
                    existing.ActiveSquadAura = (LieutenantArchetype)su.ActiveSquadAura;
                    if (!typeChanged)
                    {
                        if (su.AttackDamage > 0f) existing.AttackDamage = su.AttackDamage;
                        if (su.AttackDamage > 0f || su.Armor != 0f) existing.Armor = su.Armor;
                    }
                    else
                    {
                        if (su.AttackDamage > existing.AttackDamage) existing.AttackDamage = su.AttackDamage;
                        if (su.Armor > existing.Armor) existing.Armor = su.Armor;
                    }
                    existing.HeroSkillCooldown = su.HeroSkillCd;
                    existing.HeroUltCooldown = su.HeroUltCd;
                    existing.SpecialSkill1Cooldown = su.Skill1Cd;
                    existing.SpecialSkill2Cooldown = su.Skill2Cd;
                    existing.CreepNodeCooldown = su.CreepNodeCd;
                    existing.BuffTimer = su.BuffTimer;
                    existing.SlowTimer = su.SlowTimer;
                    existing.SlowIsAcid = su.SlowIsAcid && su.SlowTimer > 0f;
                    existing.Disciplines = (TrainingDiscipline)su.Disciplines;
                    if (!string.IsNullOrEmpty(su.Name)) existing.Name = su.Name;
                    existing.ShieldTimer = su.ShieldTimer;
                    existing.BossTelegraphTimer = su.BossTelegraphTimer;
                    existing.BossTelegraphPos = new Vec2(su.BossTelegraphX, su.BossTelegraphY);
                    existing.BossTelegraphRadius = su.BossTelegraphRadius;
                    existing.TrainingBuildingId = su.TrainingBuildingId;
                    existing.TrainingTargetType = su.TrainingTargetType >= 0 ? (UnitType)su.TrainingTargetType : null;
                    existing.TrainingTimer = su.TrainingTimer;
                    existing.TrainingTotalTime = su.TrainingTotalTime;
                    existing.AssignedDuty = Enum.IsDefined((WorkerDuty)su.AssignedDuty) ? (WorkerDuty)su.AssignedDuty : WorkerDuty.Auto;
                    existing.ManualDutyOverride = su.ManualDutyOverride;
                    existing.IsPatrolling = su.IsPatrolling;
                    existing.PatrolAnchorA = su.IsPatrolling ? new Vec2(su.PatrolAX, su.PatrolAY) : null;
                    existing.PatrolAnchorB = su.IsPatrolling ? new Vec2(su.PatrolBX, su.PatrolBY) : null;
                    existing.IsSleeping = su.IsSleeping;
                    existing.AttackGroundTarget = su.HasAttackGround ? new Vec2(su.AttackGroundX, su.AttackGroundY) : null;
                    ApplyWaypointsCsv(su.WaypointsCsv, existing.WaypointQueue);
                    existing.Consumables.Clear();
                    if (!string.IsNullOrEmpty(su.ConsumablesCsv))
                    {
                        var cids = ParseUnitIdsCsv(su.ConsumablesCsv);
                        for (int ci = 0; ci < cids.Count; ci++) existing.Consumables.Add((HeroConsumableKind)cids[ci]);
                    }
                    existing.Relics.Clear();
                    if (!string.IsNullOrEmpty(su.RelicsCsv))
                        foreach (var tok in su.RelicsCsv.Split(','))
                            if (int.TryParse(tok, out int ri)) existing.Relics.Add((RelicKind)ri);
                }
                else
                {
                    var spec = GameCatalog.GetUnit((UnitType)su.Type);
                    var nu = new UnitEntity
                    {
                        Id = su.Id,
                        Faction = (FactionId)su.Faction,
                        Type = (UnitType)su.Type,
                        Position = new Vec2(su.X, su.Y),
                        Hp = su.Hp,
                        MaxHp = su.MaxHp,
                        Armor = spec.Armor,
                        AttackDamage = spec.AttackDamage,
                        State = (UnitState)su.State,
                        Rank = (OfficerRank)su.Rank,
                        IsHero = su.IsHero,
                        HeroLevel = su.HeroLevel,
                        IsBurrowed = su.IsBurrowed,
                        HoldManualPosition = su.HoldManualPosition,
                        OnCreep = su.OnCreep,
                        FacingAngle = su.FacingAngle,
                        VeterancyRank = su.VeterancyRank,
                        ShieldHp = su.ShieldHp,
                        MilitiaTimer = su.MilitiaTimer,
                        AutoCastEnabled = su.AutoCastEnabled,
                        IsSummoned = su.IsSummoned,
                        CarriedResourceKind = (TileKind)su.CarriedResourceKind,
                        CarriedAmount = su.CarriedAmount,
                        HeroLineage = (HeroLineage)su.HeroLineage,
                        CampaignHeroId = (CampaignHeroId)su.CampaignHeroId,
                        HeroXp = su.HeroXp,
                        HeroXpNext = 100 + Math.Max(0, su.HeroLevel - 1) * 85,
                        TalentTier1 = (HeroTalent)su.TalentTier1,
                        TalentTier2 = (HeroTalent)su.TalentTier2,
                        SquadId = su.SquadId,
                        HasVenomOrb = su.HasVenomOrb,
                        HasFrostArrows = su.HasFrostArrows,
                        IsCustomScaledBoss = su.IsCustomScaledBoss,
                        KillCount = su.KillCount,
                        LtArchetype = (LieutenantArchetype)su.LtArchetype,
                        ActiveSquadAura = (LieutenantArchetype)su.ActiveSquadAura,
                        HeroSkillCooldown = su.HeroSkillCd,
                        HeroUltCooldown = su.HeroUltCd,
                        SpecialSkill1Cooldown = su.Skill1Cd,
                        SpecialSkill2Cooldown = su.Skill2Cd,
                        CreepNodeCooldown = su.CreepNodeCd,
                        BuffTimer = su.BuffTimer,
                        SlowTimer = su.SlowTimer,
                        SlowIsAcid = su.SlowIsAcid && su.SlowTimer > 0f,
                        Disciplines = (TrainingDiscipline)su.Disciplines,
                        Name = su.Name ?? "",
                        ShieldTimer = su.ShieldTimer,
                        BossTelegraphTimer = su.BossTelegraphTimer,
                        BossTelegraphPos = new Vec2(su.BossTelegraphX, su.BossTelegraphY),
                        BossTelegraphRadius = su.BossTelegraphRadius,
                        TrainingBuildingId = su.TrainingBuildingId,
                        TrainingTargetType = su.TrainingTargetType >= 0 ? (UnitType)su.TrainingTargetType : null,
                        TrainingTimer = su.TrainingTimer,
                        TrainingTotalTime = su.TrainingTotalTime,
                        AssignedDuty = Enum.IsDefined((WorkerDuty)su.AssignedDuty) ? (WorkerDuty)su.AssignedDuty : WorkerDuty.Auto,
                        ManualDutyOverride = su.ManualDutyOverride,
                        IsPatrolling = su.IsPatrolling,
                        PatrolAnchorA = su.IsPatrolling ? new Vec2(su.PatrolAX, su.PatrolAY) : null,
                        PatrolAnchorB = su.IsPatrolling ? new Vec2(su.PatrolBX, su.PatrolBY) : null,
                        IsSleeping = su.IsSleeping,
                        AttackGroundTarget = su.HasAttackGround ? new Vec2(su.AttackGroundX, su.AttackGroundY) : null,
                        AttackMoveTarget = su.HasAttackMove ? new Vec2(su.AttackMoveX, su.AttackMoveY) : null,
                        ManualMoveTarget = su.HasManualMove ? new Vec2(su.ManualMoveX, su.ManualMoveY) : null,
                        TargetTile = su.HasTargetTile ? new Int2(su.TargetTileX, su.TargetTileY) : null,
                        TargetUnitId = su.TargetUnitId,
                        TargetBuildingId = su.TargetBuildingId,
                        WarcallerAuraTimer = su.WarcallerAuraTimer,
                        HasLieutenantAura = su.HasLieutenantAura,
                        SummonLifeRemaining = su.SummonLifeRemaining
                    };
                    ApplyWaypointsCsv(su.WaypointsCsv, nu.WaypointQueue);
                    if (su.AttackDamage > 0f) nu.AttackDamage = su.AttackDamage;
                    if (su.AttackDamage > 0f || su.Armor != 0f) nu.Armor = su.Armor;
                    if (!string.IsNullOrEmpty(su.ConsumablesCsv))
                    {
                        var cids = ParseUnitIdsCsv(su.ConsumablesCsv);
                        for (int ci = 0; ci < cids.Count; ci++) nu.Consumables.Add((HeroConsumableKind)cids[ci]);
                    }
                    if (!string.IsNullOrEmpty(su.RelicsCsv))
                        foreach (var tok in su.RelicsCsv.Split(','))
                            if (int.TryParse(tok, out int ri)) nu.Relics.Add((RelicKind)ri);
                    w.Units.Add(nu);
                    unitLookup[nu.Id] = nu;
                }
            }
            for (int i = w.Units.Count - 1; i >= 0; i--)
                if (!seenUnits.Contains(w.Units[i].Id)) w.Units.RemoveAt(i);

            var bldgLookup = new Dictionary<int, BuildingEntity>(w.Buildings.Count + s.Buildings.Count);
            for (int i = 0; i < w.Buildings.Count; i++) bldgLookup[w.Buildings[i].Id] = w.Buildings[i];
            var seenBldgs = new HashSet<int>(s.Buildings.Count);
            for (int i = 0; i < s.Buildings.Count; i++)
            {
                var sb = s.Buildings[i];
                seenBldgs.Add(sb.Id);
                bldgLookup.TryGetValue(sb.Id, out var existing);
                if (existing != null && (existing.Faction != (FactionId)sb.Faction || existing.Type != (BuildingType)sb.Type || existing.TileOrigin.X != sb.TileX || existing.TileOrigin.Y != sb.TileY))
                {
                    w.Map.ClearBuildingOccupancy(existing.Id, existing.TileOrigin.X, existing.TileOrigin.Y, existing.WidthTiles, existing.HeightTiles);
                    w.Buildings.Remove(existing);
                    bldgLookup.Remove(sb.Id);
                    existing = null;
                }
                if (existing != null)
                {
                    existing.Hp = sb.Hp;
                    existing.MaxHp = sb.MaxHp;
                    existing.IsConstructed = sb.IsConstructed;
                    existing.BuildProgress = sb.BuildProgress;
                    existing.IsMorphing = sb.IsMorphing;
                    existing.TowerMode = (TowerUpgradeMode)sb.TowerMode;
                    if (sb.RallyX != 0f || sb.RallyY != 0f) existing.RallyPoint = new Vec2(sb.RallyX, sb.RallyY);
                    existing.RallyTargetUnitId = sb.RallyTargetUnitId;
                    existing.RallyResourceTile = (sb.RallyResX >= 0 && sb.RallyResY >= 0) ? new Int2(sb.RallyResX, sb.RallyResY) : null;
                    existing.RallyResourceKind = ResolveSyncedRallyResourceKind(w.Map, existing.RallyResourceTile, sb.RallyResKind);
                    existing.LarvaCharges = sb.LarvaCharges;
                    existing.LarvaTimer = sb.LarvaTimer;
                    existing.AutoTrainPeasants = sb.AutoTrainPeasants;
                    existing.AutoTrainTarget = sb.AutoTrainTarget;
                    existing.ActiveUpgrade = (UpgradeKind)sb.ActiveUpgrade;
                    existing.UpgradeTimer = sb.UpgradeTimer;
                    existing.UpgradeTotalTime = sb.UpgradeTotalTime;
                    existing.PendingTowerUpgrade = (TowerUpgradeMode)sb.PendingTowerUpgrade;
                    existing.TowerUpgradeTimer = sb.TowerUpgradeTimer;
                    existing.TowerUpgradeTotalTime = sb.TowerUpgradeTotalTime;
                    existing.CurrentTrainTimer = sb.CurrentTrainTimer;
                    existing.CurrentTrainTotal = sb.CurrentTrainTotal;
                    existing.TrainQueue.Clear();
                    if (!string.IsNullOrEmpty(sb.TrainQueueCsv))
                    {
                        var qIds = ParseUnitIdsCsv(sb.TrainQueueCsv);
                        for (int qi = 0; qi < qIds.Count; qi++) existing.TrainQueue.Add((UnitType)qIds[qi]);
                    }
                    existing.ActiveTraineeIds.Clear();
                    if (!string.IsNullOrEmpty(sb.ActiveTraineesCsv))
                        existing.ActiveTraineeIds.AddRange(ParseUnitIdsCsv(sb.ActiveTraineesCsv));
                }
                else
                {
                    var bSpec = GameCatalog.GetBuilding((BuildingType)sb.Type);
                    var nb = new BuildingEntity
                    {
                        Id = sb.Id,
                        Faction = (FactionId)sb.Faction,
                        Type = (BuildingType)sb.Type,
                        TileOrigin = new Int2(sb.TileX, sb.TileY),
                        WidthTiles = bSpec.WidthTiles,
                        HeightTiles = bSpec.HeightTiles,
                        Center = new Vec2((sb.TileX + bSpec.WidthTiles * 0.5f) * WorldMap.TileSize, (sb.TileY + bSpec.HeightTiles * 0.5f) * WorldMap.TileSize),
                        Hp = sb.Hp,
                        MaxHp = sb.MaxHp,
                        IsConstructed = sb.IsConstructed,
                        BuildProgress = sb.BuildProgress,
                        IsMorphing = sb.IsMorphing,
                        TowerMode = (TowerUpgradeMode)sb.TowerMode,
                        RallyPoint = (sb.RallyX != 0f || sb.RallyY != 0f) ? new Vec2(sb.RallyX, sb.RallyY) : new Vec2((sb.TileX + bSpec.WidthTiles * 0.5f) * WorldMap.TileSize, (sb.TileY + bSpec.HeightTiles * 0.5f) * WorldMap.TileSize),
                        RallyTargetUnitId = sb.RallyTargetUnitId,
                        RallyResourceTile = (sb.RallyResX >= 0 && sb.RallyResY >= 0) ? new Int2(sb.RallyResX, sb.RallyResY) : null,
                        RallyResourceKind = ResolveSyncedRallyResourceKind(w.Map, (sb.RallyResX >= 0 && sb.RallyResY >= 0) ? new Int2(sb.RallyResX, sb.RallyResY) : null, sb.RallyResKind),
                        LarvaCharges = sb.LarvaCharges,
                        LarvaTimer = sb.LarvaTimer,
                        AutoTrainPeasants = sb.AutoTrainPeasants,
                        AutoTrainTarget = sb.AutoTrainTarget,
                        ActiveUpgrade = (UpgradeKind)sb.ActiveUpgrade,
                        UpgradeTimer = sb.UpgradeTimer,
                        UpgradeTotalTime = sb.UpgradeTotalTime,
                        PendingTowerUpgrade = (TowerUpgradeMode)sb.PendingTowerUpgrade,
                        TowerUpgradeTimer = sb.TowerUpgradeTimer,
                        TowerUpgradeTotalTime = sb.TowerUpgradeTotalTime,
                        CurrentTrainTimer = sb.CurrentTrainTimer,
                        CurrentTrainTotal = sb.CurrentTrainTotal
                    };
                    if (!string.IsNullOrEmpty(sb.TrainQueueCsv))
                    {
                        var qIds = ParseUnitIdsCsv(sb.TrainQueueCsv);
                        for (int qi = 0; qi < qIds.Count; qi++) nb.TrainQueue.Add((UnitType)qIds[qi]);
                    }
                    if (!string.IsNullOrEmpty(sb.ActiveTraineesCsv))
                        nb.ActiveTraineeIds.AddRange(ParseUnitIdsCsv(sb.ActiveTraineesCsv));
                    w.Buildings.Add(nb);
                    bldgLookup[nb.Id] = nb;
                    w.Map.SetBuildingOccupancy(nb.Id, nb.TileOrigin.X, nb.TileOrigin.Y, nb.WidthTiles, nb.HeightTiles);
                }
            }
            for (int i = w.Buildings.Count - 1; i >= 0; i--)
                if (!seenBldgs.Contains(w.Buildings[i].Id))
                {
                    var rb = w.Buildings[i];
                    w.Map.ClearBuildingOccupancy(rb.Id, rb.TileOrigin.X, rb.TileOrigin.Y, rb.WidthTiles, rb.HeightTiles);
                    w.Buildings.RemoveAt(i);
                }

            w.Player.AutoRepairEnabled = s.PlayerAutoRepair;
            w.Enemy.AutoRepairEnabled = s.EnemyAutoRepair;
            w.Player.DesiredTimberWorkers = s.PlayerDesiredT;
            w.Player.DesiredOreWorkers = s.PlayerDesiredO;
            w.Player.DesiredBuilderWorkers = s.PlayerDesiredB;
            w.Enemy.DesiredTimberWorkers = s.EnemyDesiredT;
            w.Enemy.DesiredOreWorkers = s.EnemyDesiredO;
            w.Enemy.DesiredBuilderWorkers = s.EnemyDesiredB;
            w.Player.CallToArmsCooldown = s.PlayerCallToArmsCd;
            w.Enemy.CallToArmsCooldown = s.EnemyCallToArmsCd;
            ApplyUpgradesCsv(w.Player, s.PlayerUpgradesCsv);
            ApplyUpgradesCsv(w.Enemy, s.EnemyUpgradesCsv);
            w.Player.Doctrine = (CommanderDoctrine)s.PlayerDoctrine;
            w.Enemy.Doctrine = (CommanderDoctrine)s.EnemyDoctrine;
            w.MercenaryRestockTimer = s.MercenaryRestockTimer;
            if (!string.IsNullOrEmpty(s.MercenaryStockCsv))
            {
                var msIds = ParseUnitIdsCsv(s.MercenaryStockCsv);
                for (int mi = 0; mi < msIds.Count && mi < w.MercenaryStock.Length; mi++) w.MercenaryStock[mi] = msIds[mi];
            }
            if (!string.IsNullOrEmpty(s.PlayerStatsCsv))
            {
                var pst = ParseUnitIdsCsv(s.PlayerStatsCsv);
                if (pst.Count >= 10) w.ApplySyncedFactionStats(FactionId.Player, pst[0], pst[1], pst[2], pst[3], pst[4], pst[5], pst[6], pst[7], pst[8], pst[9], hasExtended: true);
                else if (pst.Count >= 6) w.ApplySyncedFactionStats(FactionId.Player, pst[0], pst[1], pst[2], pst[3], pst[4], pst[5]);
            }
            if (!string.IsNullOrEmpty(s.EnemyStatsCsv))
            {
                var est = ParseUnitIdsCsv(s.EnemyStatsCsv);
                if (est.Count >= 10) w.ApplySyncedFactionStats(FactionId.Enemy, est[0], est[1], est[2], est[3], est[4], est[5], est[6], est[7], est[8], est[9], hasExtended: true);
                else if (est.Count >= 6) w.ApplySyncedFactionStats(FactionId.Enemy, est[0], est[1], est[2], est[3], est[4], est[5]);
            }
            if (!string.IsNullOrEmpty(s.PlayerLedgerCsv)) w.ApplySyncedWarLedgerCsv(FactionId.Player, s.PlayerLedgerCsv);
            if (!string.IsNullOrEmpty(s.EnemyLedgerCsv)) w.ApplySyncedWarLedgerCsv(FactionId.Enemy, s.EnemyLedgerCsv);
            w.ApplySyncedAlert(FactionId.Player, new Vec2(s.AlertX, s.AlertY), Enum.IsDefined((AlertCategory)s.AlertCategory) ? (AlertCategory)s.AlertCategory : AlertCategory.BaseBuilding, s.AlertTimer);
            w.ApplySyncedAlert(FactionId.Enemy, new Vec2(s.EnemyAlertX, s.EnemyAlertY), Enum.IsDefined((AlertCategory)s.EnemyAlertCategory) ? (AlertCategory)s.EnemyAlertCategory : AlertCategory.BaseBuilding, s.EnemyAlertTimer);
            if (!string.IsNullOrEmpty(s.DepletedTilesCsv))
            {
                var dtIdx = ParseUnitIdsCsv(s.DepletedTilesCsv);
                for (int di = 0; di < dtIdx.Count; di++)
                {
                    int idx = dtIdx[di];
                    if (idx < 0 || idx >= w.Map.Tiles.Length) continue;
                    TileKind prev = w.Map.Tiles[idx];
                    if (prev == TileKind.Forest || prev == TileKind.OreVein)
                    {
                        int tx = idx % w.Map.Width, ty = idx / w.Map.Width;
                        w.Map.Tiles[idx] = TileKind.Dirt;
                        w.Map.TileResource[idx] = 0;
                        w.Map.ChangedTiles.Add(new Int2(tx, ty));
                        if (prev == TileKind.Forest) w.Map.DepletedForestTiles.Add(new Int2(tx, ty));
                        else w.Map.DepletedOreTiles.Add(new Int2(tx, ty));
                        w.Map.DepletedTileIndices.Add(idx);
                        w.Map.TerrainDirty = true;
                    }
                }
            }
            if (s.Commanders.Count > 0 || w.Commanders.Count > 0)
            {
                w.Commanders.Clear();
                for (int ci = 0; ci < s.Commanders.Count; ci++)
                {
                    var nc = s.Commanders[ci];
                    var ce = new CommanderEntity
                    {
                        Id = nc.Id,
                        Faction = (FactionId)nc.Faction,
                        CommanderUnitId = nc.CommanderUnitId,
                        Directive = Enum.IsDefined((CommanderDirective)nc.Directive) ? (CommanderDirective)nc.Directive : CommanderDirective.DefendRealm,
                        DirectiveTarget = new Vec2(nc.TargetX, nc.TargetY)
                    };
                    if (!string.IsNullOrEmpty(nc.AttachedSquadsCsv))
                    {
                        var sqIds = ParseUnitIdsCsv(nc.AttachedSquadsCsv);
                        for (int si = 0; si < sqIds.Count; si++) ce.AttachedSquadIds.Add(sqIds[si]);
                    }
                    w.Commanders.Add(ce);
                }
            }
            ApplyFallenHeroesFromNet(s.PlayerFallenHeroes, w.Player.FallenHeroes);
            ApplyFallenHeroesFromNet(s.EnemyFallenHeroes, w.Enemy.FallenHeroes);
            w.RelicDrops.Clear();
            for (int i = 0; i < s.RelicDrops.Count; i++)
            {
                var rd = s.RelicDrops[i];
                w.RelicDrops.Add(new RelicDropEntity
                {
                    Id = rd.Id,
                    Kind = (RelicKind)rd.Kind,
                    Position = new Vec2(rd.X, rd.Y),
                    Collected = rd.Collected,
                    DroppedByUnitId = rd.DroppedByUnitId,
                    DropIgnoreTimer = rd.DropIgnoreTimer,
                    IsObjectiveRelic = rd.IsObjectiveRelic
                });
            }
            if (s.Squads.Count > 0 || w.Squads.Count > 0)
            {
                w.Squads.Clear();
                for (int i = 0; i < s.Squads.Count; i++)
                {
                    var nsq = s.Squads[i];
                    var sq = new SquadEntity
                    {
                        Id = nsq.Id,
                        Faction = (FactionId)nsq.Faction,
                        Name = nsq.Name,
                        ColorIndex = nsq.ColorIndex,
                        LieutenantUnitId = nsq.LieutenantUnitId,
                        Order = (SquadOrderType)nsq.Order,
                        Formation = (FormationKind)nsq.Formation,
                        ZoneCenter = new Vec2(nsq.ZoneX, nsq.ZoneY),
                        ZoneRadius = nsq.ZoneRadius,
                        AutoRecruit = nsq.AutoRecruit,
                        AttachedToCommander = nsq.AttachedToCommander,
                        IsRetreating = nsq.IsRetreating
                    };
                    var mIds = ParseUnitIdsCsv(nsq.MembersCsv);
                    for (int mi = 0; mi < mIds.Count; mi++) sq.MemberIds.Add(mIds[mi]);
                    w.Squads.Add(sq);
                }
            }
            bool sameBeaconCount = s.Beacons.Count == w.ControlBeacons.Count;
            for (int i = 0; i < s.Beacons.Count; i++)
            {
                var sb = s.Beacons[i];
                ControlBeaconEntity? match = sameBeaconCount ? w.ControlBeacons[i] : null;
                if (match == null)
                {
                    for (int j = 0; j < w.ControlBeacons.Count; j++)
                    {
                        if (w.ControlBeacons[j].Id == sb.Id) { match = w.ControlBeacons[j]; break; }
                    }
                    if (match == null && i < w.ControlBeacons.Count)
                        match = w.ControlBeacons[i];
                }
                if (match != null)
                {
                    match.Owner = (FactionId)sb.Owner;
                    match.CapturingFaction = (FactionId)sb.CapturingFaction;
                    match.CaptureProgress = sb.CaptureProgress;
                }
            }
            if (s.CreepNodes.Count > 0 || w.CreepNodes.Count > 0)
            {
                var seenCn = new HashSet<int>(s.CreepNodes.Count);
                for (int i = 0; i < s.CreepNodes.Count; i++)
                {
                    var sn = s.CreepNodes[i];
                    seenCn.Add(sn.Id);
                    CreepNodeEntity? existingCn = null;
                    for (int j = 0; j < w.CreepNodes.Count; j++)
                    {
                        if (w.CreepNodes[j].Id == sn.Id) { existingCn = w.CreepNodes[j]; break; }
                    }
                    if (existingCn != null)
                    {
                        existingCn.Faction = (FactionId)sn.Faction;
                        existingCn.Position = new Vec2(sn.X, sn.Y);
                        existingCn.Hp = sn.Hp;
                        existingCn.MaxHp = sn.MaxHp;
                        existingCn.CreepRadius = sn.CreepRadius;
                        existingCn.VisionTiles = sn.VisionTiles;
                    }
                    else
                    {
                        w.CreepNodes.Add(new CreepNodeEntity
                        {
                            Id = sn.Id,
                            Faction = (FactionId)sn.Faction,
                            Position = new Vec2(sn.X, sn.Y),
                            Hp = sn.Hp,
                            MaxHp = sn.MaxHp,
                            CreepRadius = sn.CreepRadius,
                            VisionTiles = sn.VisionTiles
                        });
                    }
                }
                for (int i = w.CreepNodes.Count - 1; i >= 0; i--)
                    if (!seenCn.Contains(w.CreepNodes[i].Id)) w.CreepNodes.RemoveAt(i);
            }
            w.RebuildEntityIndex();
            w.Projectiles.Clear();
            for (int i = 0; i < s.Projectiles.Count; i++)
            {
                var sp = s.Projectiles[i];
                w.Projectiles.Add(new ProjectileEntity
                {
                    Id = 900000 + i,
                    Kind = (ProjectileKind)sp.Kind,
                    Faction = (FactionId)sp.Faction,
                    StartPos = sp.HasStart ? new Vec2(sp.Sx, sp.Sy) : new Vec2(sp.X, sp.Y),
                    Position = new Vec2(sp.X, sp.Y),
                    FallbackTarget = new Vec2(sp.Tx, sp.Ty),
                    LifeRemaining = 0.25f
                });
            }
            if (!string.IsNullOrEmpty(s.IncomePerMinCsv))
            {
                var inc = ParseUnitIdsCsv(s.IncomePerMinCsv);
                if (inc.Count >= 4) w.ApplySyncedIncomePerMin(inc[0], inc[1], inc[2], inc[3]);
            }
            if (!string.IsNullOrEmpty(s.TimelineCsv))
                ApplyTimelineCsv(s.TimelineCsv, w.Timeline);
            if (w.IsSurvivalMode || w.ActiveMissionId > 0 || w.IsTutorialMode)
            {
                List<SurvivalBlessingKind>? bl = null;
                if (w.IsSurvivalMode)
                {
                    bl = new List<SurvivalBlessingKind>();
                    if (!string.IsNullOrEmpty(s.ActiveBlessingsCsv))
                    {
                        var bIds = ParseUnitIdsCsv(s.ActiveBlessingsCsv);
                        for (int bi = 0; bi < bIds.Count; bi++)
                            if (Enum.IsDefined((SurvivalBlessingKind)bIds[bi])) bl.Add((SurvivalBlessingKind)bIds[bi]);
                    }
                }
                w.ApplySyncedModeProgress(s.SurvivalWave, s.SurvivalScore, s.SurvivalWaveTimer, bl,
                    s.MissionGoalTimer, s.MissionRelicsCollected, s.MissionTargetsDestroyed, s.SideQuestCompleted,
                    s.HasSideQuestPos, s.SideQuestTargetX, s.SideQuestTargetY, s.MissionWaveIndex, s.TutorialStep);
            }
            w.RefreshPopulation();
            w.Player.PopUsed = s.PlayerPopUsed;
            w.Player.PopCap = s.PlayerPopCap;
            w.Enemy.PopUsed = s.EnemyPopUsed;
            w.Enemy.PopCap = s.EnemyPopCap;
        }

        public static bool ApplyCommandToWorld(SimulationWorld w, FactionId senderFaction, NetCommandMsg cmd)
        {
            if (cmd == null) return false;
            if (cmd.Kind != NetCmdKind.ChatPing && (!float.IsFinite(cmd.X) || !float.IsFinite(cmd.Y))) return false;
            switch (cmd.Kind)
            {
                case NetCmdKind.PlaceBuilding:
                    if (!Enum.IsDefined((BuildingType)cmd.IntArg)) return false;
                    return w.PlaceBuilding(senderFaction, (BuildingType)cmd.IntArg, new Int2((int)cmd.X, (int)cmd.Y), out _);
                case NetCmdKind.QueueUnit:
                    {
                        if (!Enum.IsDefined((UnitType)cmd.IntArg)) return false;
                        var ut = (UnitType)cmd.IntArg;
                        var b = w.GetBuilding(cmd.EntityId);
                        if (b != null)
                        {
                            if (b.Faction != senderFaction) return false;
                            return w.QueueBuildingUnit(b.Id, ut);
                        }
                        if (GameCatalog.IsXenoUnit(ut)) return w.QueueXenoUnit(senderFaction, ut);
                        if (ut == UnitType.Peasant || ut == UnitType.Drone) return w.QueuePeasantAtAnyKeep(senderFaction);
                        if (ut == UnitType.Ballista) return w.QueueBallista(senderFaction);
                        if (ut == UnitType.Sapper) return w.QueueSapper(senderFaction);
                        if (ut == UnitType.Catapult) return w.QueueCatapult(senderFaction);
                        if (ut == UnitType.GryphonRider) return w.QueueGryphon(senderFaction);
                        if (ut == UnitType.Dragon) return w.QueueDragon(senderFaction);
                        return false;
                    }
                case NetCmdKind.MoveUnit:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.IssueUnitMove(u.Id, new Vec2(cmd.X, cmd.Y));
                    }
                case NetCmdKind.AttackUnit:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.IssueUnitAttackUnit(u.Id, cmd.TargetId);
                    }
                case NetCmdKind.AttackBuilding:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.IssueUnitAttackBuilding(u.Id, cmd.TargetId);
                    }
                case NetCmdKind.GatherTile:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        int gx = (int)Math.Clamp(cmd.X, 0f, Math.Max(0, w.Map.Width - 1));
                        int gy = (int)Math.Clamp(cmd.Y, 0f, Math.Max(0, w.Map.Height - 1));
                        return u != null && u.Faction == senderFaction && w.OrderWorkerToGatherTile(u.Id, new Int2(gx, gy));
                    }
                case NetCmdKind.SquadOrder:
                    {
                        if (!Enum.IsDefined((SquadOrderType)cmd.IntArg)) return false;
                        var sq = w.GetSquad(cmd.EntityId);
                        if (sq == null || sq.Faction != senderFaction) return false;
                        var orderType = (SquadOrderType)cmd.IntArg;
                        if (orderType == SquadOrderType.AttackTarget)
                        {
                            if (cmd.TargetId > 0)
                            {
                                var tb = w.GetBuilding(cmd.TargetId);
                                if (tb != null && tb.IsAlive && tb.Faction != senderFaction)
                                    return w.IssueSquadAttackTarget(sq.Id, tb.Center, targetBuildingId: tb.Id);
                                var tu = w.GetUnit(cmd.TargetId);
                                if (tu != null && tu.IsAlive && tu.Faction != senderFaction && w.IsUnitDetected(tu, senderFaction))
                                    return w.IssueSquadAttackTarget(sq.Id, tu.Position, targetUnitId: tu.Id);
                            }
                            return w.IssueSquadAttackTarget(sq.Id, new Vec2(cmd.X, cmd.Y));
                        }
                        return w.IssueSquadOrder(sq.Id, orderType, new Vec2(cmd.X, cmd.Y));
                    }
                case NetCmdKind.ResearchUpgrade:
                    if ((uint)cmd.IntArg > 255 || !Enum.IsDefined((UpgradeKind)(byte)cmd.IntArg)) return false;
                    return w.ResearchUpgrade(senderFaction, (UpgradeKind)(byte)cmd.IntArg);
                case NetCmdKind.CastSkill:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        if (u == null || u.Faction != senderFaction) return false;
                        return cmd.IntArg switch
                        {
                            1 => w.CastUnitSpecial2(u.Id),
                            2 => w.CastHeroSkill(u.Id),
                            3 => w.CastHeroUltimate(u.Id),
                            _ => w.CastUnitSpecial1(u.Id)
                        };
                    }
                case NetCmdKind.CancelQueue:
                    {
                        var b = w.GetBuilding(cmd.EntityId);
                        if (b == null || b.Faction != senderFaction) return false;
                        return w.CancelTrainQueueItem(b.Id, cmd.IntArg);
                    }
                case NetCmdKind.CancelDojoTrainee:
                    {
                        var b = w.GetBuilding(cmd.EntityId);
                        if (b == null || b.Faction != senderFaction) return false;
                        return w.CancelDojoTrainee(b.Id, cmd.TargetId > 0 ? cmd.TargetId : cmd.IntArg);
                    }
                case NetCmdKind.ToggleBurrow:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.ToggleBurrow(u.Id);
                    }
                case NetCmdKind.ChatPing:
                    {
                        float px = float.IsFinite(cmd.X) ? Math.Clamp(cmd.X, 0f, w.Map.WorldWidth) : 0f;
                        float py = float.IsFinite(cmd.Y) ? Math.Clamp(cmd.Y, 0f, w.Map.WorldHeight) : 0f;
                        string raw = string.IsNullOrWhiteSpace(cmd.Text) ? "Ping!" : cmd.Text.Trim();
                        string msg = raw.Length > 80 ? raw.Substring(0, 80) : raw;
                        w.Events.Add(new SimEvent(SimEventKind.OrderIssued, new Vec2(px, py), senderFaction, 0f, $"LAN_PING|{msg}"));
                        return true;
                    }
                case NetCmdKind.UpgradeTower:
                    if ((uint)cmd.IntArg > 255 || !Enum.IsDefined((TowerUpgradeMode)(byte)cmd.IntArg)) return false;
                    return w.StartTowerUpgrade(cmd.EntityId, (TowerUpgradeMode)(byte)cmd.IntArg, senderFaction);
                case NetCmdKind.AttackMove:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.IssueUnitAttackMove(u.Id, new Vec2(cmd.X, cmd.Y));
                    }
                case NetCmdKind.CycleFormation:
                    {
                        var sq = w.GetSquad(cmd.EntityId);
                        return sq != null && sq.Faction == senderFaction && w.CycleSquadFormation(sq.Id);
                    }
                case NetCmdKind.UseConsumable:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.UseHeroConsumable(u.Id, cmd.IntArg);
                    }
                case NetCmdKind.Patrol:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.IssueUnitPatrol(u.Id, new Vec2(cmd.X, cmd.Y));
                    }
                case NetCmdKind.CallToArms:
                    return w.TriggerCallToArms(senderFaction) > 0;
                case NetCmdKind.RepairAll:
                    return w.IssueRepairAll(senderFaction) > 0;
                case NetCmdKind.PlantCreepNode:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.OrderPlantCreepNode(u.Id);
                    }
                case NetCmdKind.HireMercenary:
                    if ((uint)cmd.IntArg > 255 || !Enum.IsDefined((MercenaryKind)(byte)cmd.IntArg)) return false;
                    return w.HireMercenary(cmd.EntityId, (MercenaryKind)(byte)cmd.IntArg, senderFaction);
                case NetCmdKind.ToggleAutoTrain:
                    {
                        var b = w.GetBuilding(cmd.EntityId);
                        var k = (b != null && b.Faction == senderFaction && b.Type is BuildingType.Keep or BuildingType.Overhive)
                            ? b
                            : w.GetKeep(senderFaction);
                        if (k == null) return false;
                        w.ToggleAutoTrain(k.Id);
                        return true;
                    }
                case NetCmdKind.ToggleAutoRepair:
                    {
                        var fs = w.GetFaction(senderFaction);
                        fs.AutoRepairEnabled = !fs.AutoRepairEnabled;
                        return true;
                    }
                case NetCmdKind.EvolveByBuildingType:
                    if (!Enum.IsDefined((BuildingType)cmd.IntArg)) return false;
                    return w.OrderEvolveByBuildingType(senderFaction, (BuildingType)cmd.IntArg);
                case NetCmdKind.CrossTrainUnit:
                    {
                        if (!Enum.IsDefined((UnitType)cmd.IntArg)) return false;
                        var ut = (UnitType)cmd.IntArg;
                        if (ut is UnitType.KnightRider or UnitType.HorseArcher or UnitType.PaladinRider)
                            return w.OrderMountCavalry(senderFaction, ut, cmd.EntityId, out _, out _);
                        if (ut is UnitType.Berserker or UnitType.Crossbowman or UnitType.Warlock)
                            return w.OrderForgeSpecialist(senderFaction, ut, cmd.EntityId, out _, out _);
                        return w.OrderCrossTrain(senderFaction, ut, cmd.EntityId, out _, out _);
                    }
                case NetCmdKind.ToggleAutoCast:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        if (u == null || u.Faction != senderFaction) return false;
                        w.ToggleAutoCast(u.Id);
                        return true;
                    }
                case NetCmdKind.HoldPosition:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.IssueGroupHold(new[] { u.Id }) > 0;
                    }
                case NetCmdKind.Stop:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.IssueGroupStop(new[] { u.Id }) > 0;
                    }
                case NetCmdKind.AscendHero:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.AscendToHero(u.Id);
                    }
                case NetCmdKind.ReviveHero:
                    return w.ReviveFallenHero(senderFaction, cmd.IntArg);
                case NetCmdKind.ChooseHeroTalent:
                    {
                        if ((uint)cmd.IntArg > 255 || !Enum.IsDefined((HeroTalent)(byte)cmd.IntArg)) return false;
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.ChooseHeroTalent(u.Id, (HeroTalent)(byte)cmd.IntArg);
                    }
                case NetCmdKind.PromoteOfficer:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        if (u == null || u.Faction != senderFaction) return false;
                        return cmd.IntArg == 1
                            ? w.PromoteToCommander(u.Id, out _)
                            : w.PromoteToLieutenant(u.Id, out _);
                    }
                case NetCmdKind.AdjustWorkerDuty:
                    if (!Enum.IsDefined((WorkerDuty)cmd.IntArg)) return false;
                    w.AdjustDutyTarget(senderFaction, (WorkerDuty)cmd.IntArg, cmd.TargetId);
                    return true;
                case NetCmdKind.WorkAllIdle:
                    return w.AssignAllIdleWorkersToAuto(senderFaction) > 0;
                case NetCmdKind.SetBuildingRally:
                    {
                        var b = w.GetBuilding(cmd.EntityId);
                        return b != null && b.Faction == senderFaction && w.SetBuildingRallyPoint(b.Id, new Vec2(cmd.X, cmd.Y));
                    }
                case NetCmdKind.GatherToSquad:
                    {
                        if (cmd.IntArg == 1)
                            return w.GatherNearbyCombatUnitsUnderNearestOfficer(senderFaction, new Vec2(cmd.X, cmd.Y), out _) > 0;
                        var sq = w.GetSquad(cmd.EntityId);
                        return sq != null && sq.Faction == senderFaction && w.GatherNearbyToSquad(sq.Id) > 0;
                    }
                case NetCmdKind.CompanyAction:
                    {
                        switch (cmd.IntArg)
                        {
                            case 0:
                                {
                                    var u = w.GetUnit(cmd.EntityId);
                                    var sq = w.GetSquad(cmd.TargetId);
                                    return u != null && u.Faction == senderFaction && sq != null && sq.Faction == senderFaction && w.AssignUnitToSquad(u.Id, sq.Id);
                                }
                            case 1:
                                {
                                    var ids = ParseUnitIdsCsv(cmd.Text);
                                    if (w.FormCompanyFromUnits(senderFaction, ids, out _) != null) return true;
                                    UnitEntity? selLt = null;
                                    for (int i = 0; i < ids.Count; i++)
                                    {
                                        var cand = w.GetUnit(ids[i]);
                                        if (cand != null && cand.IsAlive && cand.Faction == senderFaction && cand.IsLieutenant && cand.SquadId >= 0) { selLt = cand; break; }
                                    }
                                    if (selLt != null)
                                    {
                                        if (w.AssignUnitsToSquad(senderFaction, ids, selLt.SquadId) > 0) return true;
                                        return w.GatherNearbyToSquad(selLt.SquadId, 380f) > 0;
                                    }
                                    return false;
                                }
                            case 2:
                                {
                                    var sq = w.GetSquad(cmd.TargetId);
                                    return sq != null && sq.Faction == senderFaction && w.AssignUnitsToSquad(senderFaction, ParseUnitIdsCsv(cmd.Text), sq.Id) > 0;
                                }
                            case 3:
                                return w.SplitUnitsFromCompanies(senderFaction, ParseUnitIdsCsv(cmd.Text)) > 0;
                            case 4:
                                {
                                    var sq = w.GetSquad(cmd.EntityId);
                                    return sq != null && sq.Faction == senderFaction && (w.SplitSquadHalf(sq.Id, out int moved) != null || moved > 0);
                                }
                            case 5:
                                {
                                    var u = w.GetUnit(cmd.EntityId);
                                    return u != null && u.Faction == senderFaction && w.LeaveSquad(u.Id);
                                }
                            case 6:
                                {
                                    var u = w.GetUnit(cmd.EntityId);
                                    return u != null && u.Faction == senderFaction && w.JoinNearestSquad(u.Id);
                                }
                            case 7:
                                {
                                    var sq = w.GetSquad(cmd.EntityId);
                                    if (sq == null || sq.Faction != senderFaction) return false;
                                    w.ToggleSquadAutoRecruit(sq.Id);
                                    return true;
                                }
                            case 8:
                                {
                                    var srcSq = w.GetSquad(cmd.EntityId);
                                    var dstSq = w.GetSquad(cmd.TargetId);
                                    if (srcSq == null || dstSq == null || srcSq.Faction != senderFaction || dstSq.Faction != senderFaction) return false;
                                    return w.MergeSquadInto(srcSq.Id, dstSq.Id) > 0;
                                }
                            default:
                                return false;
                        }
                    }
                case NetCmdKind.CommanderAction:
                    {
                        switch (cmd.IntArg)
                        {
                            case 0:
                                if (!Enum.IsDefined((CommanderDirective)cmd.TargetId)) return false;
                                w.IssueCommanderDirective(senderFaction, (CommanderDirective)cmd.TargetId);
                                return true;
                            case 1:
                                w.AttachAllSquadsToCommander(senderFaction);
                                return true;
                            case 2:
                                {
                                    var sq = w.GetSquad(cmd.EntityId);
                                    if (sq == null || sq.Faction != senderFaction) return false;
                                    w.ReattachSquadToCommander(sq.Id);
                                    return true;
                                }
                            default:
                                return false;
                        }
                    }
                case NetCmdKind.RelicAction:
                    {
                        if (cmd.IntArg == 0)
                        {
                            var u = w.GetUnit(cmd.EntityId);
                            return u != null && u.Faction == senderFaction && w.DropHeroRelic(u.Id, cmd.TargetId);
                        }
                        int slot = cmd.IntArg - 1;
                        var src = w.GetUnit(cmd.EntityId);
                        var dst = w.GetUnit(cmd.TargetId);
                        return src != null && dst != null && src.Faction == senderFaction && dst.Faction == senderFaction && w.TransferHeroRelic(src.Id, slot, dst.Id);
                    }
                case NetCmdKind.BuyMerchantItem:
                    {
                        if ((uint)cmd.IntArg > 255 || !Enum.IsDefined((MerchantItemKind)(byte)cmd.IntArg)) return false;
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.BuyMerchantItem(u.Id, (MerchantItemKind)(byte)cmd.IntArg);
                    }
                case NetCmdKind.SquadMove:
                    {
                        var sq = w.GetSquad(cmd.EntityId);
                        return sq != null && sq.Faction == senderFaction && w.IssueSquadMove(sq.Id, new Vec2(cmd.X, cmd.Y));
                    }
                case NetCmdKind.AttackGround:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.IssueUnitAttackGround(u.Id, new Vec2(cmd.X, cmd.Y));
                    }
                case NetCmdKind.WorkerBuildOrRepair:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        var b = w.GetBuilding(cmd.TargetId);
                        return u != null && b != null && u.Faction == senderFaction && b.Faction == senderFaction && w.OrderWorkerToBuildOrRepair(u.Id, b.Id);
                    }
                case NetCmdKind.WorkerReturnResources:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.OrderWorkerReturnResources(u.Id);
                    }
                case NetCmdKind.SetWorkerDuty:
                    {
                        if (!Enum.IsDefined((WorkerDuty)cmd.IntArg)) return false;
                        var u = w.GetUnit(cmd.EntityId);
                        if (u == null || !u.IsAlive || u.Faction != senderFaction) return false;
                        return w.SetWorkerDuty(u.Id, (WorkerDuty)cmd.IntArg);
                    }
                case NetCmdKind.SendUnitToBuilding:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        if (u == null || !u.IsAlive || u.Faction != senderFaction) return false;
                        if (cmd.TargetId > 0)
                        {
                            var b = w.GetBuilding(cmd.TargetId);
                            if (b == null || !b.IsAlive || b.Faction != senderFaction) return false;
                            return w.SendUnitToBuilding(u.Id, b.Id);
                        }
                        if (!Enum.IsDefined((BuildingType)cmd.IntArg)) return false;
                        return w.SendUnitToDisciplineBuilding(u.Id, (BuildingType)cmd.IntArg);
                    }
                case NetCmdKind.AssignWorkersToTile:
                    {
                        int gx = float.IsFinite(cmd.X) ? Math.Clamp((int)cmd.X, 0, w.Map.Width - 1) : -1;
                        int gy = float.IsFinite(cmd.Y) ? Math.Clamp((int)cmd.Y, 0, w.Map.Height - 1) : -1;
                        if (gx < 0 || gy < 0) return false;
                        w.AssignWorkersToResourceTile(senderFaction, new Int2(gx, gy));
                        return true;
                    }
                case NetCmdKind.EnqueueWaypoint:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.EnqueueUnitWaypoint(u.Id, new Vec2(cmd.X, cmd.Y), cmd.IntArg != 0);
                    }
                case NetCmdKind.GroupOrder:
                    {
                        var rawIds = ParseUnitIdsCsv(cmd.Text);
                        var owned = new List<int>(rawIds.Count);
                        for (int i = 0; i < rawIds.Count; i++)
                        {
                            var u = w.GetUnit(rawIds[i]);
                            if (u != null && u.IsAlive && !u.IsHiddenInside && u.Faction == senderFaction) owned.Add(u.Id);
                        }
                        if (owned.Count == 0) return false;
                        int subOp = cmd.IntArg & 0xFF;
                        int formIdx = (cmd.IntArg >> 8) & 0xF;
                        int extra = (cmd.IntArg >> 12) & 0xF;
                        FormationKind form = Enum.IsDefined((FormationKind)formIdx) ? (FormationKind)formIdx : FormationKind.Line;
                        Vec2 pos = new(float.IsFinite(cmd.X) ? cmd.X : 0f, float.IsFinite(cmd.Y) ? cmd.Y : 0f);
                        return subOp switch
                        {
                            0 => w.IssueGroupMove(owned, pos, form) > 0,
                            1 => w.IssueGroupAttackMove(owned, pos, form) > 0,
                            2 => w.IssueGroupPatrol(owned, pos, form) > 0,
                            3 => w.IssueGroupHold(owned) > 0,
                            4 => w.IssueGroupStop(owned) > 0,
                            5 => w.EnqueueGroupWaypoint(owned, pos, extra != 0, form) > 0,
                            6 => w.IssueGroupAttackUnit(owned, cmd.TargetId) > 0,
                            7 => w.IssueGroupAttackBuilding(owned, cmd.TargetId) > 0,
                            _ => false
                        };
                    }
                default:
                    return false;
            }
        }

        private static string FormatTimelineCsv(List<MatchTimelinePoint> tl)
        {
            if (tl.Count == 0) return "";
            var sb = new StringBuilder(tl.Count * 18);
            for (int i = 0; i < tl.Count; i++)
            {
                if (i > 0) sb.Append(';');
                var pt = tl[i];
                sb.Append((int)MathF.Round(pt.TimeSec)).Append(':')
                  .Append(pt.PlayerEco).Append(':')
                  .Append(pt.EnemyEco).Append(':')
                  .Append(pt.PlayerArmy).Append(':')
                  .Append(pt.EnemyArmy);
            }
            return sb.ToString();
        }

        private static void ApplyTimelineCsv(string csv, List<MatchTimelinePoint> dst)
        {
            dst.Clear();
            var rows = csv.Split(';');
            for (int i = 0; i < rows.Length; i++)
            {
                var cols = rows[i].Split(':');
                if (cols.Length < 5) continue;
                if (int.TryParse(cols[0], out int t) && int.TryParse(cols[1], out int pe) && int.TryParse(cols[2], out int ee)
                    && int.TryParse(cols[3], out int pa) && int.TryParse(cols[4], out int ea))
                    dst.Add(new MatchTimelinePoint(t, pe, ee, pa, ea));
            }
        }

        private static string FormatBlessingsCsv(List<SurvivalBlessingKind> blessings)
        {
            var sb = new StringBuilder(blessings.Count * 3);
            for (int i = 0; i < blessings.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append((int)blessings[i]);
            }
            return sb.ToString();
        }

        private static string FormatIntListCsv(List<int> ids)
        {
            if (ids.Count == 0) return "";
            var sb = new StringBuilder(ids.Count * 4);
            for (int i = 0; i < ids.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(ids[i]);
            }
            return sb.ToString();
        }

        private static string FormatTrainQueueCsv(List<UnitType> queue)
        {
            if (queue.Count == 0) return "";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < queue.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append((int)queue[i]);
            }
            return sb.ToString();
        }

        private static string FormatConsumablesCsv(List<HeroConsumableKind> items)
        {
            if (items.Count == 0) return "";
            var sb = new StringBuilder(items.Count * 3);
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append((int)items[i]);
            }
            return sb.ToString();
        }

        private static List<int> ParseUnitIdsCsv(string csv)
        {
            var result = new List<int>();
            if (string.IsNullOrWhiteSpace(csv)) return result;
            string[] parts = csv.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                if (int.TryParse(parts[i], out int id) && id >= 0)
                    result.Add(id);
            }
            return result;
        }

        private static string FormatUpgradesCsv(FactionState fs) =>
            $"{fs.WeaponUpgradeLevel},{fs.ArmorUpgradeLevel},{fs.ArcaneUpgradeLevel},{fs.SanctuaryUpgradeLevel},{fs.MasonryUpgradeLevel},{fs.TimberAxesLevel},{fs.WarBardingLevel},{fs.DragonScaleLevel},{fs.SiegeEngineeringLevel},{fs.BattleTacticsLevel}";

        private static void ApplyUpgradesCsv(FactionState fs, string csv)
        {
            if (string.IsNullOrEmpty(csv)) return;
            var u = ParseUnitIdsCsv(csv);
            if (u.Count < 10) return;
            fs.WeaponUpgradeLevel = u[0];
            fs.ArmorUpgradeLevel = u[1];
            fs.ArcaneUpgradeLevel = u[2];
            fs.SanctuaryUpgradeLevel = u[3];
            fs.MasonryUpgradeLevel = u[4];
            fs.TimberAxesLevel = u[5];
            fs.WarBardingLevel = u[6];
            fs.DragonScaleLevel = u[7];
            fs.SiegeEngineeringLevel = u[8];
            fs.BattleTacticsLevel = u[9];
        }

        private static string FormatWaypointsCsv(List<(Vec2 Pos, bool AttackMove)> wps)
        {
            if (wps.Count == 0) return "";
            var sb = new StringBuilder(wps.Count * 16);
            int max = Math.Min(wps.Count, 8);
            for (int i = 0; i < max; i++)
            {
                if (i > 0) sb.Append(';');
                var (pos, am) = wps[i];
                sb.Append(((int)MathF.Round(pos.X)).ToString(System.Globalization.CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(((int)MathF.Round(pos.Y)).ToString(System.Globalization.CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(am ? '1' : '0');
            }
            return sb.ToString();
        }

        private static void ApplyWaypointsCsv(string csv, List<(Vec2 Pos, bool AttackMove)> dst)
        {
            dst.Clear();
            if (string.IsNullOrEmpty(csv)) return;
            var parts = csv.Split(';');
            for (int i = 0; i < parts.Length && i < 8; i++)
            {
                var tok = parts[i].Split(',');
                if (tok.Length >= 3
                    && float.TryParse(tok[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x)
                    && float.TryParse(tok[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y)
                    && float.IsFinite(x) && float.IsFinite(y))
                {
                    dst.Add((new Vec2(x, y), tok[2] == "1"));
                }
            }
        }

        private static void CopyFallenHeroesToNet(List<FallenHeroRecord> src, List<NetFallenHeroState> dst)
        {
            for (int i = 0; i < src.Count; i++)
            {
                var fh = src[i];
                dst.Add(new NetFallenHeroState
                {
                    Name = fh.Name,
                    BaseType = (int)fh.BaseType,
                    Lineage = (int)fh.Lineage,
                    Level = fh.Level,
                    Xp = fh.Xp,
                    CampaignHeroId = (int)fh.CampaignHeroId,
                    TalentTier1 = (int)fh.TalentTier1,
                    TalentTier2 = (int)fh.TalentTier2,
                    HasVenomOrb = fh.HasVenomOrb,
                    HasFrostArrows = fh.HasFrostArrows,
                    KillCount = fh.KillCount,
                    VeterancyRank = fh.VeterancyRank,
                    Rank = (int)fh.Rank,
                    LtArchetype = (int)fh.LtArchetype,
                    BonusTomeHp = fh.BonusTomeHp,
                    BonusTomeDamage = fh.BonusTomeDamage,
                    BonusTomeArmor = fh.BonusTomeArmor,
                    BonusTomeWisdomCount = fh.BonusTomeWisdomCount,
                    RelicsCsv = FormatRelicsCsv(fh.Relics),
                    ConsumablesCsv = FormatConsumablesCsv(fh.Consumables)
                });
            }
        }

        private static TileKind ResolveSyncedRallyResourceKind(WorldMap map, Int2? tile, int rawKind)
        {
            if (rawKind == (int)TileKind.Forest || rawKind == (int)TileKind.OreVein)
                return (TileKind)rawKind;
            if (tile.HasValue)
            {
                var tk = map.GetTile(tile.Value.X, tile.Value.Y);
                if (tk is TileKind.Forest or TileKind.OreVein) return tk;
            }
            return TileKind.Grass;
        }

        private static void WriteFallenHeroesJson(Utf8JsonWriter w, string key, List<NetFallenHeroState> list)
        {
            if (list.Count == 0) return;
            w.WriteStartArray(key);
            for (int i = 0; i < list.Count; i++)
            {
                var fh = list[i];
                w.WriteStartObject();
                if (!string.IsNullOrEmpty(fh.Name)) w.WriteString("n", fh.Name);
                w.WriteNumber("bt", fh.BaseType);
                w.WriteNumber("ln", fh.Lineage);
                w.WriteNumber("lv", fh.Level);
                if (fh.Xp > 0) w.WriteNumber("xp", fh.Xp);
                if (fh.CampaignHeroId > 0) w.WriteNumber("ch", fh.CampaignHeroId);
                if (fh.TalentTier1 > 0) w.WriteNumber("t1", fh.TalentTier1);
                if (fh.TalentTier2 > 0) w.WriteNumber("t2", fh.TalentTier2);
                if (fh.HasVenomOrb) w.WriteBoolean("vo", true);
                if (fh.HasFrostArrows) w.WriteBoolean("fa", true);
                if (fh.KillCount > 0) w.WriteNumber("kc", fh.KillCount);
                if (fh.VeterancyRank > 0) w.WriteNumber("vr", fh.VeterancyRank);
                if (fh.Rank != 0) w.WriteNumber("rk", fh.Rank);
                if (fh.LtArchetype != 0) w.WriteNumber("lta", fh.LtArchetype);
                if (fh.BonusTomeHp > 0f) w.WriteNumber("bth", MathF.Round(fh.BonusTomeHp, 1));
                if (fh.BonusTomeDamage > 0f) w.WriteNumber("btd", MathF.Round(fh.BonusTomeDamage, 1));
                if (fh.BonusTomeArmor > 0f) w.WriteNumber("bta", MathF.Round(fh.BonusTomeArmor, 1));
                if (fh.BonusTomeWisdomCount > 0) w.WriteNumber("btw", fh.BonusTomeWisdomCount);
                if (!string.IsNullOrEmpty(fh.RelicsCsv)) w.WriteString("rel", fh.RelicsCsv);
                if (!string.IsNullOrEmpty(fh.ConsumablesCsv)) w.WriteString("con", fh.ConsumablesCsv);
                w.WriteEndObject();
            }
            w.WriteEndArray();
        }

        private static void ReadFallenHeroesJson(JsonElement r, string key, List<NetFallenHeroState> dst)
        {
            if (!r.TryGetProperty(key, out var arr)) return;
            foreach (var ef in arr.EnumerateArray())
            {
                dst.Add(new NetFallenHeroState
                {
                    Name = ef.TryGetProperty("n", out var nEl) ? (nEl.GetString() ?? "") : "",
                    BaseType = ef.GetProperty("bt").GetInt32(),
                    Lineage = ef.GetProperty("ln").GetInt32(),
                    Level = ef.GetProperty("lv").GetInt32(),
                    Xp = ef.TryGetProperty("xp", out var xpEl) ? xpEl.GetInt32() : 0,
                    CampaignHeroId = ef.TryGetProperty("ch", out var chEl) ? chEl.GetInt32() : 0,
                    TalentTier1 = ef.TryGetProperty("t1", out var t1El) ? t1El.GetInt32() : 0,
                    TalentTier2 = ef.TryGetProperty("t2", out var t2El) ? t2El.GetInt32() : 0,
                    HasVenomOrb = ef.TryGetProperty("vo", out var voEl) && voEl.GetBoolean(),
                    HasFrostArrows = ef.TryGetProperty("fa", out var faEl) && faEl.GetBoolean(),
                    KillCount = ef.TryGetProperty("kc", out var kcEl) ? kcEl.GetInt32() : 0,
                    VeterancyRank = ef.TryGetProperty("vr", out var vrEl) ? vrEl.GetInt32() : 0,
                    Rank = ef.TryGetProperty("rk", out var rkEl) ? rkEl.GetInt32() : 0,
                    LtArchetype = ef.TryGetProperty("lta", out var ltaEl) ? ltaEl.GetInt32() : 0,
                    BonusTomeHp = ef.TryGetProperty("bth", out var bthEl) ? (float)bthEl.GetDouble() : 0f,
                    BonusTomeDamage = ef.TryGetProperty("btd", out var btdEl) ? (float)btdEl.GetDouble() : 0f,
                    BonusTomeArmor = ef.TryGetProperty("bta", out var btaEl) ? (float)btaEl.GetDouble() : 0f,
                    BonusTomeWisdomCount = ef.TryGetProperty("btw", out var btwEl) ? btwEl.GetInt32() : 0,
                    RelicsCsv = ef.TryGetProperty("rel", out var relEl) ? (relEl.GetString() ?? "") : "",
                    ConsumablesCsv = ef.TryGetProperty("con", out var conEl) ? (conEl.GetString() ?? "") : ""
                });
            }
        }

        private static void ApplyFallenHeroesFromNet(List<NetFallenHeroState> src, List<FallenHeroRecord> dst)
        {
            dst.Clear();
            for (int i = 0; i < src.Count; i++)
            {
                var nf = src[i];
                var rec = new FallenHeroRecord
                {
                    Name = nf.Name ?? "",
                    BaseType = (UnitType)nf.BaseType,
                    Lineage = (HeroLineage)nf.Lineage,
                    Level = nf.Level,
                    Xp = nf.Xp,
                    CampaignHeroId = (CampaignHeroId)nf.CampaignHeroId,
                    TalentTier1 = (HeroTalent)nf.TalentTier1,
                    TalentTier2 = (HeroTalent)nf.TalentTier2,
                    HasVenomOrb = nf.HasVenomOrb,
                    HasFrostArrows = nf.HasFrostArrows,
                    KillCount = nf.KillCount,
                    VeterancyRank = nf.VeterancyRank,
                    Rank = Enum.IsDefined((OfficerRank)nf.Rank) ? (OfficerRank)nf.Rank : OfficerRank.Soldier,
                    LtArchetype = Enum.IsDefined((LieutenantArchetype)nf.LtArchetype) ? (LieutenantArchetype)nf.LtArchetype : LieutenantArchetype.None,
                    BonusTomeHp = nf.BonusTomeHp,
                    BonusTomeDamage = nf.BonusTomeDamage,
                    BonusTomeArmor = nf.BonusTomeArmor,
                    BonusTomeWisdomCount = nf.BonusTomeWisdomCount
                };
                if (!string.IsNullOrEmpty(nf.RelicsCsv))
                {
                    var rids = ParseUnitIdsCsv(nf.RelicsCsv);
                    for (int ri = 0; ri < rids.Count; ri++) rec.Relics.Add((RelicKind)rids[ri]);
                }
                if (!string.IsNullOrEmpty(nf.ConsumablesCsv))
                {
                    var cids = ParseUnitIdsCsv(nf.ConsumablesCsv);
                    for (int ci = 0; ci < cids.Count; ci++) rec.Consumables.Add((HeroConsumableKind)cids[ci]);
                }
                dst.Add(rec);
            }
        }
    }
}
