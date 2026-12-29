using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace ForsakenLords.Core
{
    public sealed class SaveSlotMeta
    {
        public int Slot { get; set; }
        public string Label { get; set; } = "";
        public string Timestamp { get; set; } = "";
        public string Version { get; set; } = "1.0.0";
        public string ModeTag { get; set; } = "SKIRMISH";
        public int MapPreset { get; set; }
        public int PlayerRace { get; set; }
        public int EnemyRace { get; set; }
        public float ElapsedSec { get; set; }
        public int AliveUnits { get; set; }
        public int SurvivalWave { get; set; }
        public int MissionId { get; set; }
        public string MissionCode { get; set; } = "";
    }

    /// <summary>
    /// 100% AOT-safe full-world Save/Load codec using Utf8JsonWriter / JsonDocument.
    /// Zero reflection, zero Godot dependencies, zero LINQ — safe on .NET 10 WebAssembly AOT.
    /// </summary>
    public static class WorldSaveCodec
    {
        public const int FormatVersion = 2;
        private static float Fin(float v, float fallback = 0f) => float.IsFinite(v) ? v : fallback;

        public static string DetectModeTag(SimulationWorld world)
        {
            if (world.IsTutorialMode) return "TUTORIAL";
            if (world.IsSurvivalMode) return "SURVIVAL";
            if (world.ActiveMissionId > 0) return "CAMPAIGN";
            return "SKIRMISH";
        }

        public static SaveSlotMeta BuildMeta(SimulationWorld world, int slot, string version, string? customLabel = null)
        {
            int alive = 0;
            for (int i = 0; i < world.Units.Count; i++)
                if (world.Units[i].IsAlive) alive++;
            string mCode = "";
            if (world.ActiveMissionId > 0)
            {
                var ms = CampaignCatalog.GetMission(world.ActiveMissionId);
                if (ms != null) mCode = ms.Code;
            }
            string mode = DetectModeTag(world);
            string label = !string.IsNullOrWhiteSpace(customLabel) ? customLabel : (slot == 0 ? "Auto-Save" : $"Save Slot {slot}");
            return new SaveSlotMeta
            {
                Slot = slot,
                Label = label,
                Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                Version = version,
                ModeTag = mode,
                MapPreset = (int)world.Preset,
                PlayerRace = (int)world.Player.Race,
                EnemyRace = (int)world.Enemy.Race,
                ElapsedSec = world.ElapsedTime,
                AliveUnits = alive,
                SurvivalWave = world.SurvivalWave,
                MissionId = world.ActiveMissionId,
                MissionCode = mCode
            };
        }

        public static string Serialize(SimulationWorld world, SaveSlotMeta meta)
        {
            var st = world.ExportInternalState();
            using var ms = new MemoryStream(32768);
            using (var w = new Utf8JsonWriter(ms))
            {
                w.WriteStartObject();
                w.WriteNumber("fv", FormatVersion);

                // Metadata header
                w.WriteStartObject("meta");
                w.WriteNumber("slot", meta.Slot);
                w.WriteString("lbl", meta.Label ?? "");
                w.WriteString("ts", meta.Timestamp ?? "");
                w.WriteString("ver", meta.Version ?? "");
                w.WriteString("mode", meta.ModeTag ?? "SKIRMISH");
                w.WriteNumber("mp", meta.MapPreset);
                w.WriteNumber("pr", meta.PlayerRace);
                w.WriteNumber("er", meta.EnemyRace);
                w.WriteNumber("el", float.IsFinite(meta.ElapsedSec) ? MathF.Round(Math.Max(0f, meta.ElapsedSec), 2) : 0f);
                w.WriteNumber("au", meta.AliveUnits);
                w.WriteNumber("sw", meta.SurvivalWave);
                w.WriteNumber("mid", meta.MissionId);
                w.WriteString("mc", meta.MissionCode ?? "");
                w.WriteEndObject();

                // World header & timers
                w.WriteStartObject("w");
                w.WriteNumber("seed", world.Seed);
                w.WriteNumber("preset", (int)world.Preset);
                w.WriteNumber("diff", (int)world.Difficulty);
                w.WriteString("cmc", world.CustomMapCode ?? "");
                w.WriteNumber("status", (int)world.Status);
                w.WriteNumber("elapsed", float.IsFinite(world.ElapsedTime) ? world.ElapsedTime : 0f);
                float saveSpeed = (float.IsFinite(world.SimSpeed) && world.SimSpeed > 0.01f) ? Math.Clamp(world.SimSpeed, 0.5f, 2.0f) : 1.0f;
                w.WriteNumber("speed", saveSpeed);
                w.WriteBoolean("noAi", world.DisableEnemyAi);
                w.WriteBoolean("isSurv", world.IsSurvivalMode);
                w.WriteNumber("sWave", world.SurvivalWave);
                w.WriteNumber("sScore", world.SurvivalScore);
                w.WriteNumber("sTimer", world.SurvivalWaveTimer);
                w.WriteBoolean("isTut", world.IsTutorialMode);
                w.WriteNumber("tStep", world.TutorialStep);
                w.WriteBoolean("tMA", st.TutMovedOrAttacked);
                w.WriteBoolean("tTB", st.TutTrainedOrBuilt);
                w.WriteBoolean("tEv", st.TutEvolved);
                w.WriteBoolean("tUT", st.TutUpgradedTower);
                w.WriteNumber("mId", world.ActiveMissionId);
                w.WriteNumber("mMask", world.ActiveAllowedBuildingsMask);
                w.WriteNumber("mMaxT", world.ActiveMaxKeepTier);
                w.WriteNumber("eMask", world.ActiveEnemyAllowedBuildingsMask);
                w.WriteNumber("eMaxT", world.ActiveEnemyMaxKeepTier);
                w.WriteString("mUnl", world.ActiveMissionUnlockCallout ?? "");
                w.WriteString("mTitle", world.ActiveMissionTitle ?? "");
                w.WriteString("mObj", world.ActiveMissionObjective ?? "");
                w.WriteNumber("mGoal", (int)world.ActiveMissionGoalKind);
                w.WriteNumber("mGT", world.MissionGoalTimer);
                w.WriteNumber("mGTC", world.MissionGoalTargetCount);
                w.WriteNumber("mGTB", (int)world.MissionGoalTargetBuilding);
                w.WriteNumber("mRC", world.MissionRelicsCollectedCount);
                w.WriteNumber("mTD", world.MissionTargetsDestroyedCount);
                w.WriteNumber("uTr", world.UnitsTrainedCount);
                w.WriteNumber("eSl", world.EnemiesSlainCount);
                w.WriteNumber("bRz", world.BuildingsRazedCount);
                w.WriteNumber("totT", world.TotalTimberHarvested);
                w.WriteNumber("totO", world.TotalOreHarvested);
                w.WriteNumber("pkA", world.PeakArmySize);
                w.WriteBoolean("sqA", world.SideQuestActive);
                w.WriteBoolean("sqC", world.SideQuestCompleted);
                w.WriteString("sqT", world.SideQuestTitle);
                w.WriteString("sqR", world.SideQuestRewardText);
                w.WriteNumber("sqX", world.SideQuestTargetPos.X);
                w.WriteNumber("sqY", world.SideQuestTargetPos.Y);
                w.WriteNumber("cEv", st.CampaignEventStage);
                w.WriteNumber("lcbt", st.LastCampaignBeatTime);
                w.WriteBoolean("cPh2", st.CampaignPhase2Triggered);
                w.WriteNumber("sqB", st.SideQuestBossUnitId);
                w.WriteNumber("rst", st.RelicStormTimer);
                w.WriteBoolean("fers", st.ForsakenEarlyRaidSent);
                w.WriteBoolean("hrs", st.HoldoutReliefSent);
                w.WriteBoolean("etts", st.EnemyTurtleTauntSent);
                w.WriteBoolean("eets", st.EnemyExpandTauntSent);
                w.WriteNumber("mstg", st.ActiveStageIndex);
                w.WriteNumber("mshld", st.StageHoldElapsed);
                w.WriteNumber("mrsc", st.RescuedGarrisonsCount);
                w.WriteNumber("mesc", st.EscortArrivedCount);
                w.WriteNumber("mbsl", st.StageBossesSlainCount);
                w.WriteNumber("aiStr", (int)st.EnemyStrategy);
                w.WriteNumber("mut", (int)world.Mutators);
                w.WriteNumber("pdm", world.PlayerDamageMult);
                w.WriteNumber("psm", world.PlayerSpeedMult);
                w.WriteNumber("phm", world.PlayerHpMult);
                w.WriteStartArray("sbl");
                for (int i = 0; i < world.ActiveBlessings.Count; i++) w.WriteNumberValue((int)world.ActiveBlessings[i]);
                w.WriteEndArray();
                w.WriteStartArray("sbp");
                for (int i = 0; i < world.PendingBlessingChoices.Count; i++) w.WriteNumberValue((int)world.PendingBlessingChoices[i]);
                w.WriteEndArray();
                w.WriteNumber("qbd", world.QueuedBlessingDrafts);
                w.WriteStartArray("tl");
                for (int ti = 0; ti < world.Timeline.Count; ti++)
                {
                    var tp = world.Timeline[ti];
                    w.WriteStartArray();
                    w.WriteNumberValue(tp.TimeSec);
                    w.WriteNumberValue(tp.PlayerEco);
                    w.WriteNumberValue(tp.EnemyEco);
                    w.WriteNumberValue(tp.PlayerArmy);
                    w.WriteNumberValue(tp.EnemyArmy);
                    w.WriteEndArray();
                }
                w.WriteEndArray();
                w.WriteNumber("cw", (int)world.CurrentWeather);
                w.WriteNumber("wi", world.WeatherIntensity);
                w.WriteNumber("ws", world.WindStrength);
                w.WriteNumber("tw", (int)st.TargetWeather);
                w.WriteNumber("wt", st.WeatherTimer);
                w.WriteNumber("wst", st.WeatherStep);
                w.WriteNumber("ewt", st.EnemyWaveTimer);
                w.WriteNumber("ewi", st.EnemyWaveIndex);
                w.WriteNumber("eawc", st.EnemyAttackWaveCount);
                w.WriteNumber("eapc", st.EnemyArmyProducedCount);
                w.WriteNumber("eacd", st.EnemyAttackCooldown);
                w.WriteNumber("etuc", st.EnemyTowersUpgradedCount);
                w.WriteNumber("erx", st.EnemyRallyPos.X);
                w.WriteNumber("ery", st.EnemyRallyPos.Y);
                w.WriteNumber("eit", st.EnemyIncomeTimer);
                w.WriteNumber("eat", st.EnemyAiTimer);
                w.WriteNumber("ebs", st.EnemyBuildStage);
                w.WriteBoolean("eha", st.EnemyHeroAscended);
                w.WriteNumber("erc", st.EnemyRecallCooldown);
                w.WriteNumber("fut", st.FogUpdateTimer);
                w.WriteNumber("drt", st.DutyRebalanceTimer);
                w.WriteNumber("cmt", st.CommanderTimer);
                w.WriteNumber("nid", st.NextId);
                w.WriteNumber("nsn", st.NextSquadNumber);
                w.WriteNumber("nc", st.NameCursor);
                w.WriteNumber("alx", st.LastAlertPosition.X);
                w.WriteNumber("aly", st.LastAlertPosition.Y);
                w.WriteNumber("alc", (int)st.LastAlertCategory);
                w.WriteNumber("alt", st.AlertTimer);
                w.WriteNumber("ealx", st.EnemyLastAlertPosition.X);
                w.WriteNumber("ealy", st.EnemyLastAlertPosition.Y);
                w.WriteNumber("ealc", (int)st.EnemyLastAlertCategory);
                w.WriteNumber("ealt", st.EnemyAlertTimer);
                w.WriteNumber("ecf", (int)st.EnemyCounterFocus);
                w.WriteNumber("emt", st.EnemyMacroTimer);
                w.WriteNumber("est", st.EnemyScoutTimer);
                w.WriteNumber("ect", st.EnemyCounterTimer);
                w.WriteNumber("ett", st.EnemyTacticsTimer);
                w.WriteNumber("eht", st.EnemyHarassTimer);
                w.WriteNumber("ecrt", st.EnemyCreepTimer);
                w.WriteNumber("ebt", st.EnemyBeaconTimer);
                w.WriteNumber("emrt", st.EnemyMerchantTimer);
                w.WriteNumber("eect", st.EnemyExpandClearTimer);
                w.WriteNumber("ewrt", st.EnemyWorkerRebalanceTimer);
                w.WriteNumber("tlt", st.TimelineTimer);
                w.WriteNumber("etc", st.EnemyTauntCooldown);
                if (st.EnemyNeedsSiege) w.WriteBoolean("ens", true);
                if (st.EnemyNeedsDetection) w.WriteBoolean("end", true);
                w.WriteNumber("bsc", st.BossesSlainCount);
                w.WriteNumber("bcc", st.BeaconsCapturedCount);
                w.WriteNumber("rcc", st.RelicsCollectedCount);
                w.WriteNumber("tdd", st.TotalDamageDealt);
                w.WriteNumber("euTr", st.EnemyUnitsTrainedCount);
                w.WriteNumber("eeSl", st.EnemyEnemiesSlainCount);
                w.WriteNumber("ebRz", st.EnemyBuildingsRazedCount);
                w.WriteNumber("etotT", st.EnemyTotalTimberHarvested);
                w.WriteNumber("etotO", st.EnemyTotalOreHarvested);
                w.WriteNumber("epkA", st.EnemyPeakArmySize);
                w.WriteNumber("ebsc", st.EnemyBossesSlainCount);
                w.WriteNumber("ebcc", st.EnemyBeaconsCapturedCount);
                w.WriteNumber("ercc", st.EnemyRelicsCollectedCount);
                w.WriteNumber("etdd", st.EnemyTotalDamageDealt);
                if (st.PlayerUnitsTrained != null) { w.WriteStartArray("lut"); for (int i = 0; i < st.PlayerUnitsTrained.Length; i++) w.WriteNumberValue(st.PlayerUnitsTrained[i]); w.WriteEndArray(); }
                if (st.PlayerUnitsLost != null) { w.WriteStartArray("lul"); for (int i = 0; i < st.PlayerUnitsLost.Length; i++) w.WriteNumberValue(st.PlayerUnitsLost[i]); w.WriteEndArray(); }
                if (st.PlayerKills != null) { w.WriteStartArray("luk"); for (int i = 0; i < st.PlayerKills.Length; i++) w.WriteNumberValue(st.PlayerKills[i]); w.WriteEndArray(); }
                if (st.EnemyUnitsTrained != null) { w.WriteStartArray("elut"); for (int i = 0; i < st.EnemyUnitsTrained.Length; i++) w.WriteNumberValue(st.EnemyUnitsTrained[i]); w.WriteEndArray(); }
                if (st.EnemyUnitsLost != null) { w.WriteStartArray("elul"); for (int i = 0; i < st.EnemyUnitsLost.Length; i++) w.WriteNumberValue(st.EnemyUnitsLost[i]); w.WriteEndArray(); }
                if (st.EnemyKills != null) { w.WriteStartArray("eluk"); for (int i = 0; i < st.EnemyKills.Length; i++) w.WriteNumberValue(st.EnemyKills[i]); w.WriteEndArray(); }

                w.WriteStartArray("camps");
                for (int i = 0; i < st.CampStates.Count; i++)
                {
                    w.WriteStartArray();
                    w.WriteNumberValue(st.CampStates[i].Center.X);
                    w.WriteNumberValue(st.CampStates[i].Center.Y);
                    w.WriteBooleanValue(st.CampStates[i].Rewarded);
                    if (st.CampGuardIds.TryGetValue(i, out var gIds) && gIds.Count > 0)
                    {
                        w.WriteStartArray();
                        for (int gi = 0; gi < gIds.Count; gi++) w.WriteNumberValue(gIds[gi]);
                        w.WriteEndArray();
                    }
                    w.WriteEndArray();
                }
                w.WriteEndArray();
                w.WriteEndObject();

                // Map state
                var map = world.Map;
                w.WriteStartObject("map");
                w.WriteNumber("w", map.Width);
                w.WriteNumber("h", map.Height);
                w.WriteNumber("pkx", map.PlayerKeepTile.X);
                w.WriteNumber("pky", map.PlayerKeepTile.Y);
                w.WriteNumber("ekx", map.EnemyKeepTile.X);
                w.WriteNumber("eky", map.EnemyKeepTile.Y);
                byte[] tileBytes = new byte[map.Tiles.Length];
                byte[] fogBytes = new byte[map.FogOfWar.Length];
                for (int i = 0; i < tileBytes.Length; i++) tileBytes[i] = (byte)map.Tiles[i];
                for (int i = 0; i < fogBytes.Length; i++) fogBytes[i] = (byte)map.FogOfWar[i];
                w.WriteBase64String("tiles", tileBytes);
                w.WriteBase64String("fog", fogBytes);
                w.WriteBase64String("elev", map.Elevation);
                // Sparse non-zero resource tiles for compact size
                w.WriteStartArray("res");
                for (int i = 0; i < map.TileResource.Length; i++)
                {
                    if (map.TileResource[i] > 0)
                    {
                        w.WriteNumberValue(i);
                        w.WriteNumberValue(map.TileResource[i]);
                    }
                }
                w.WriteEndArray();
                WriteInt2List(w, "nc", map.NeutralCampTiles);
                WriteInt2List(w, "eo", map.ExpansionOreTiles);
                if (map.DepletedTileIndices.Count > 0)
                {
                    w.WriteStartArray("dt");
                    for (int i = 0; i < map.DepletedTileIndices.Count; i++) w.WriteNumberValue(map.DepletedTileIndices[i]);
                    w.WriteEndArray();
                }
                w.WriteStartArray("lm");
                for (int i = 0; i < map.Landmarks.Count; i++)
                {
                    var lm = map.Landmarks[i];
                    w.WriteStartArray();
                    w.WriteNumberValue((int)lm.Kind);
                    w.WriteNumberValue(lm.Position.X);
                    w.WriteNumberValue(lm.Position.Y);
                    w.WriteEndArray();
                }
                w.WriteEndArray();
                if (map.CustomObjectives.Count > 0)
                {
                    w.WriteStartArray("co");
                    for (int i = 0; i < map.CustomObjectives.Count; i++)
                    {
                        var (ct, ck) = map.CustomObjectives[i];
                        w.WriteStartArray();
                        w.WriteNumberValue(ct.X);
                        w.WriteNumberValue(ct.Y);
                        w.WriteNumberValue(ck);
                        w.WriteEndArray();
                    }
                    w.WriteEndArray();
                }
                w.WriteEndObject();

                // Factions
                w.WritePropertyName("fp"); WriteFaction(w, world.Player);
                w.WritePropertyName("fe"); WriteFaction(w, world.Enemy);

                // Buildings
                w.WriteStartArray("bld");
                for (int i = 0; i < world.Buildings.Count; i++)
                {
                    var b = world.Buildings[i];
                    if (!b.IsAlive) continue;
                    w.WriteStartObject();
                    w.WriteNumber("id", b.Id);
                    w.WriteNumber("f", (int)b.Faction);
                    w.WriteNumber("t", (int)b.Type);
                    w.WriteNumber("ox", b.TileOrigin.X);
                    w.WriteNumber("oy", b.TileOrigin.Y);
                    w.WriteNumber("wt", b.WidthTiles);
                    w.WriteNumber("ht", b.HeightTiles);
                    w.WriteNumber("cx", Fin(b.Center.X));
                    w.WriteNumber("cy", Fin(b.Center.Y));
                    w.WriteNumber("hp", Fin(b.Hp, 1f));
                    w.WriteNumber("mhp", Fin(b.MaxHp, 1f));
                    w.WriteBoolean("con", b.IsConstructed);
                    w.WriteBoolean("mrp", b.IsMorphing);
                    w.WriteNumber("lc", b.LarvaCharges);
                    w.WriteNumber("lt", b.LarvaTimer);
                    w.WriteNumber("bp", b.BuildProgress);
                    w.WriteNumber("acd", b.AttackCooldownTimer);
                    w.WriteNumber("ctt", b.CurrentTrainTimer);
                    w.WriteNumber("ctot", b.CurrentTrainTotal);
                    w.WriteBoolean("atp", b.AutoTrainPeasants);
                    w.WriteNumber("att", b.AutoTrainTarget);
                    w.WriteNumber("rx", b.RallyPoint.X);
                    w.WriteNumber("ry", b.RallyPoint.Y);
                    if (b.RallyResourceTile.HasValue)
                    {
                        w.WriteNumber("rrx", b.RallyResourceTile.Value.X);
                        w.WriteNumber("rry", b.RallyResourceTile.Value.Y);
                    }
                    if (b.RallyResourceKind is TileKind.Forest or TileKind.OreVein)
                        w.WriteNumber("rrk", (int)b.RallyResourceKind);
                    if (b.RallyTargetUnitId >= 0) w.WriteNumber("rtu", b.RallyTargetUnitId);
                    w.WriteNumber("au", (int)b.ActiveUpgrade);
                    w.WriteNumber("ut", b.UpgradeTimer);
                    w.WriteNumber("utot", b.UpgradeTotalTime);
                    w.WriteNumber("tm", (int)b.TowerMode);
                    w.WriteNumber("ptm", (int)b.PendingTowerUpgrade);
                    w.WriteNumber("tut", b.TowerUpgradeTimer);
                    w.WriteNumber("tutot", b.TowerUpgradeTotalTime);
                    if (b.ShieldNodeGroupId > 0) w.WriteNumber("sng", b.ShieldNodeGroupId);
                    if (b.IsWardPylon) w.WriteBoolean("iwp", true);
                    if (b.WardGroupId > 0) w.WriteNumber("wg", b.WardGroupId);
                    if (b.IsObjectiveNode) w.WriteBoolean("ion", true);
                    w.WriteStartArray("q");
                    for (int q = 0; q < b.TrainQueue.Count; q++) w.WriteNumberValue((int)b.TrainQueue[q]);
                    w.WriteEndArray();
                    w.WriteStartArray("tr");
                    for (int k = 0; k < b.ActiveTraineeIds.Count; k++) w.WriteNumberValue(b.ActiveTraineeIds[k]);
                    w.WriteEndArray();
                    w.WriteEndObject();
                }
                w.WriteEndArray();

                // Units
                w.WriteStartArray("u");
                for (int i = 0; i < world.Units.Count; i++)
                {
                    var u = world.Units[i];
                    if (!u.IsAlive) continue;
                    w.WriteStartObject();
                    w.WriteNumber("id", u.Id);
                    w.WriteNumber("f", (int)u.Faction);
                    w.WriteNumber("t", (int)u.Type);
                    w.WriteNumber("rk", (int)u.Rank);
                    w.WriteString("nm", u.Name ?? "");
                    w.WriteNumber("x", Fin(u.Position.X));
                    w.WriteNumber("y", Fin(u.Position.Y));
                    w.WriteNumber("vx", Fin(u.Velocity.X));
                    w.WriteNumber("vy", Fin(u.Velocity.Y));
                    w.WriteNumber("fa", Fin(u.FacingAngle));
                    w.WriteNumber("hp", Fin(u.Hp, 1f));
                    w.WriteNumber("mhp", Fin(u.MaxHp, 1f));
                    w.WriteNumber("arm", Fin(u.Armor));
                    w.WriteNumber("dmg", Fin(u.AttackDamage));
                    w.WriteNumber("acd", u.AttackCooldownTimer);
                    w.WriteNumber("hcd", u.HealCooldownTimer);
                    w.WriteNumber("sl", u.SlowTimer);
                    if (u.SlowIsAcid && u.SlowTimer > 0f) w.WriteBoolean("sia", true);
                    w.WriteNumber("bf", u.BuffTimer);
                    if (u.WarcallerAuraTimer > 0.01f) w.WriteNumber("wat", u.WarcallerAuraTimer);
                    w.WriteBoolean("sum", u.IsSummoned);
                    w.WriteNumber("slr", u.SummonLifeRemaining);
                    w.WriteBoolean("h", u.IsHero);
                    w.WriteNumber("chid", (int)u.CampaignHeroId);
                    w.WriteNumber("hl", (int)u.HeroLineage);
                    w.WriteNumber("hlv", u.HeroLevel);
                    w.WriteNumber("hxp", u.HeroXp);
                    w.WriteNumber("hxn", u.HeroXpNext);
                    w.WriteNumber("hsc", u.HeroSkillCooldown);
                    w.WriteNumber("huc", u.HeroUltCooldown);
                    w.WriteNumber("s1c", u.SpecialSkill1Cooldown);
                    w.WriteNumber("s2c", u.SpecialSkill2Cooldown);
                    w.WriteNumber("sh", u.ShieldHp);
                    w.WriteNumber("sht", u.ShieldTimer);
                    w.WriteStartArray("rel");
                    for (int r = 0; r < u.Relics.Count; r++) w.WriteNumberValue((int)u.Relics[r]);
                    w.WriteEndArray();
                    if (u.Consumables.Count > 0)
                    {
                        w.WriteStartArray("cons");
                        for (int ci = 0; ci < u.Consumables.Count; ci++) w.WriteNumberValue((int)u.Consumables[ci]);
                        w.WriteEndArray();
                    }
                    w.WriteNumber("st", (int)u.State);
                    w.WriteNumber("du", (int)u.AssignedDuty);
                    w.WriteBoolean("mdo", u.ManualDutyOverride);
                    w.WriteNumber("sq", u.SquadId);
                    w.WriteNumber("tu", u.TargetUnitId);
                    w.WriteNumber("tb", u.TargetBuildingId);
                    if (u.TargetTile.HasValue)
                    {
                        w.WriteNumber("ttx", u.TargetTile.Value.X);
                        w.WriteNumber("tty", u.TargetTile.Value.Y);
                    }
                    w.WriteNumber("crk", (int)u.CarriedResourceKind);
                    w.WriteNumber("cra", u.CarriedAmount);
                    w.WriteNumber("gp", u.GatherProgress);
                    w.WriteNumber("disc", (int)u.Disciplines);
                    w.WriteNumber("lta", (int)u.LtArchetype);
                    w.WriteNumber("asa", (int)u.ActiveSquadAura);
                    w.WriteNumber("trb", u.TrainingBuildingId);
                    if (u.TrainingTargetType.HasValue) w.WriteNumber("trt", (int)u.TrainingTargetType.Value);
                    w.WriteNumber("trtm", u.TrainingTimer);
                    w.WriteNumber("trtt", u.TrainingTotalTime);
                    if (u.ManualMoveTarget.HasValue)
                    {
                        w.WriteNumber("mmx", u.ManualMoveTarget.Value.X);
                        w.WriteNumber("mmy", u.ManualMoveTarget.Value.Y);
                    }
                    if (u.ManualGuardPos.HasValue)
                    {
                        w.WriteNumber("mgx", u.ManualGuardPos.Value.X);
                        w.WriteNumber("mgy", u.ManualGuardPos.Value.Y);
                    }
                    if (u.MoveGoal != Vec2.Zero)
                    {
                        w.WriteNumber("mvx", u.MoveGoal.X);
                        w.WriteNumber("mvy", u.MoveGoal.Y);
                    }
                    if (u.AttackMoveTarget.HasValue)
                    {
                        w.WriteNumber("amx", u.AttackMoveTarget.Value.X);
                        w.WriteNumber("amy", u.AttackMoveTarget.Value.Y);
                    }
                    if (u.IsPatrolling && u.PatrolAnchorA.HasValue && u.PatrolAnchorB.HasValue)
                    {
                        w.WriteBoolean("pat", true);
                        w.WriteNumber("pax", u.PatrolAnchorA.Value.X);
                        w.WriteNumber("pay", u.PatrolAnchorA.Value.Y);
                        w.WriteNumber("pbx", u.PatrolAnchorB.Value.X);
                        w.WriteNumber("pby", u.PatrolAnchorB.Value.Y);
                    }
                    if (u.MilitiaTimer > 0f) w.WriteNumber("mil", u.MilitiaTimer);
                    if (u.CreepNodeCooldown > 0f) w.WriteNumber("cncd", u.CreepNodeCooldown);
                    if (!u.AutoCastEnabled) w.WriteBoolean("ac", false);
                    if (u.WaypointQueue.Count > 0)
                    {
                        w.WriteStartArray("wpq");
                        for (int wi = 0; wi < u.WaypointQueue.Count; wi++)
                        {
                            w.WriteNumberValue(u.WaypointQueue[wi].Pos.X);
                            w.WriteNumberValue(u.WaypointQueue[wi].Pos.Y);
                            w.WriteNumberValue(u.WaypointQueue[wi].AttackMove ? 1 : 0);
                        }
                        w.WriteEndArray();
                    }
                    w.WriteBoolean("hmp", u.HoldManualPosition);
                    w.WriteNumber("tal1", (int)u.TalentTier1);
                    w.WriteNumber("tal2", (int)u.TalentTier2);
                    w.WriteBoolean("vorb", u.HasVenomOrb);
                    w.WriteBoolean("farr", u.HasFrostArrows);
                    if (u.IsCustomScaledBoss) w.WriteBoolean("csb", true);
                    if (u.BonusTomeHp > 0f) w.WriteNumber("bth", u.BonusTomeHp);
                    if (u.BonusTomeDamage > 0f) w.WriteNumber("btd", u.BonusTomeDamage);
                    if (u.BonusTomeArmor > 0f) w.WriteNumber("bta", u.BonusTomeArmor);
                    if (u.BonusTomeWisdomCount > 0) w.WriteNumber("btw", u.BonusTomeWisdomCount);
                    w.WriteBoolean("oc", u.OnCreep);
                    w.WriteBoolean("bur", u.IsBurrowed);
                    w.WriteNumber("kc", u.KillCount);
                    w.WriteNumber("vr", u.VeterancyRank);
                    if (u.AttackGroundTarget.HasValue)
                    {
                        w.WriteNumber("agx", u.AttackGroundTarget.Value.X);
                        w.WriteNumber("agy", u.AttackGroundTarget.Value.Y);
                    }
                    if (u.IsSleeping) w.WriteBoolean("slp", true);
                    if (u.SleepProvokeTimer > 0f) w.WriteNumber("slpt", u.SleepProvokeTimer);
                    if (u.FleeTimer > 0f) w.WriteNumber("fltm", u.FleeTimer);
                    if (u.BossTelegraphTimer > 0f)
                    {
                        w.WriteNumber("btt", u.BossTelegraphTimer);
                        w.WriteNumber("btx", u.BossTelegraphPos.X);
                        w.WriteNumber("bty", u.BossTelegraphPos.Y);
                        w.WriteNumber("btr", u.BossTelegraphRadius);
                    }
                    if (u.IsRescuable) w.WriteBoolean("irs", true);
                    if (u.RescueGroupId > 0) w.WriteNumber("rgd", u.RescueGroupId);
                    if (u.IsEscortVip) w.WriteBoolean("iev", true);
                    if (u.IsBossObjective) w.WriteBoolean("ibo", true);
                    if (u.BossSpecialCooldown > 0f || SimulationWorld.IsNeutralBoss(u.Type)) w.WriteNumber("bsc", float.IsFinite(u.BossSpecialCooldown) ? u.BossSpecialCooldown : 0f);
                    w.WriteEndObject();
                }
                w.WriteEndArray();

                // Squads
                w.WriteStartArray("sq");
                for (int i = 0; i < world.Squads.Count; i++)
                {
                    var s = world.Squads[i];
                    w.WriteStartObject();
                    w.WriteNumber("id", s.Id);
                    w.WriteNumber("f", (int)s.Faction);
                    w.WriteString("nm", s.Name ?? "");
                    w.WriteNumber("lt", s.LieutenantUnitId);
                    w.WriteNumber("ord", (int)s.Order);
                    w.WriteNumber("zx", s.ZoneCenter.X);
                    w.WriteNumber("zy", s.ZoneCenter.Y);
                    w.WriteNumber("zr", s.ZoneRadius);
                    w.WriteBoolean("ar", s.AutoRecruit);
                    w.WriteBoolean("atc", s.AttachedToCommander);
                    w.WriteBoolean("ret", s.IsRetreating);
                    w.WriteNumber("pa", s.PatrolAngle);
                    w.WriteNumber("ci", s.ColorIndex);
                    w.WriteNumber("frm", (int)s.Formation);
                    w.WriteStartArray("m");
                    for (int m = 0; m < s.MemberIds.Count; m++) w.WriteNumberValue(s.MemberIds[m]);
                    w.WriteEndArray();
                    w.WriteEndObject();
                }
                w.WriteEndArray();

                // Commanders
                w.WriteStartArray("cmd");
                for (int i = 0; i < world.Commanders.Count; i++)
                {
                    var c = world.Commanders[i];
                    w.WriteStartObject();
                    w.WriteNumber("id", c.Id);
                    w.WriteNumber("f", (int)c.Faction);
                    w.WriteNumber("cu", c.CommanderUnitId);
                    w.WriteNumber("dir", (int)c.Directive);
                    w.WriteNumber("tx", c.DirectiveTarget.X);
                    w.WriteNumber("ty", c.DirectiveTarget.Y);
                    w.WriteStartArray("sq");
                    for (int k = 0; k < c.AttachedSquadIds.Count; k++) w.WriteNumberValue(c.AttachedSquadIds[k]);
                    w.WriteEndArray();
                    w.WriteEndObject();
                }
                w.WriteEndArray();

                // Relic drops
                w.WriteStartArray("rd");
                for (int i = 0; i < world.RelicDrops.Count; i++)
                {
                    var r = world.RelicDrops[i];
                    w.WriteStartObject();
                    w.WriteNumber("id", r.Id);
                    w.WriteNumber("k", (int)r.Kind);
                    w.WriteNumber("x", r.Position.X);
                    w.WriteNumber("y", r.Position.Y);
                    w.WriteBoolean("c", r.Collected);
                    w.WriteNumber("db", r.DroppedByUnitId);
                    w.WriteNumber("di", r.DropIgnoreTimer);
                    if (r.IsObjectiveRelic) w.WriteBoolean("obj", true);
                    w.WriteEndObject();
                }
                w.WriteEndArray();

                // Shrines
                w.WriteStartArray("sh");
                for (int i = 0; i < world.Shrines.Count; i++)
                {
                    var s = world.Shrines[i];
                    w.WriteStartObject();
                    w.WriteNumber("id", s.Id);
                    w.WriteNumber("k", (int)s.Kind);
                    w.WriteNumber("x", s.Position.X);
                    w.WriteNumber("y", s.Position.Y);
                    w.WriteNumber("r", s.Radius);
                    w.WriteNumber("p", s.PulseTimer);
                    w.WriteEndObject();
                }
                w.WriteEndArray();

                // Creep Nodes
                w.WriteStartArray("cnodes");
                for (int i = 0; i < world.CreepNodes.Count; i++)
                {
                    var cn = world.CreepNodes[i];
                    if (!cn.IsAlive) continue;
                    w.WriteStartObject();
                    w.WriteNumber("id", cn.Id);
                    w.WriteNumber("f", (int)cn.Faction);
                    w.WriteNumber("x", cn.Position.X);
                    w.WriteNumber("y", cn.Position.Y);
                    w.WriteNumber("hp", cn.Hp);
                    w.WriteNumber("mhp", cn.MaxHp);
                    w.WriteNumber("cr", cn.CreepRadius);
                    w.WriteNumber("vt", cn.VisionTiles);
                    w.WriteEndObject();
                }
                w.WriteEndArray();

                // Starwarden Relay Beacons
                w.WriteStartArray("beacons");
                for (int i = 0; i < world.ControlBeacons.Count; i++)
                {
                    var cb = world.ControlBeacons[i];
                    w.WriteStartObject();
                    w.WriteNumber("id", cb.Id);
                    w.WriteString("lbl", cb.Label);
                    w.WriteNumber("x", cb.Position.X);
                    w.WriteNumber("y", cb.Position.Y);
                    w.WriteNumber("o", (int)cb.Owner);
                    w.WriteNumber("cf", (int)cb.CapturingFaction);
                    w.WriteNumber("cp", cb.CaptureProgress);
                    w.WriteNumber("it", cb.IncomeTimer);
                    w.WriteEndObject();
                }
                w.WriteEndArray();

                // Mercenary Guild stock
                w.WriteStartArray("mstock");
                for (int i = 0; i < world.MercenaryStock.Length; i++) w.WriteNumberValue(world.MercenaryStock[i]);
                w.WriteEndArray();
                w.WriteNumber("mrestock", world.MercenaryRestockTimer);

                // Projectiles
                w.WriteStartArray("pr");
                for (int i = 0; i < world.Projectiles.Count; i++)
                {
                    var p = world.Projectiles[i];
                    w.WriteStartObject();
                    w.WriteNumber("id", p.Id);
                    w.WriteNumber("k", (int)p.Kind);
                    w.WriteNumber("f", (int)p.Faction);
                    w.WriteNumber("sx", Fin(p.StartPos.X));
                    w.WriteNumber("sy", Fin(p.StartPos.Y));
                    w.WriteNumber("x", Fin(p.Position.X));
                    w.WriteNumber("y", Fin(p.Position.Y));
                    w.WriteNumber("vx", Fin(p.Velocity.X));
                    w.WriteNumber("vy", Fin(p.Velocity.Y));
                    w.WriteNumber("tu", p.TargetUnitId);
                    w.WriteNumber("tb", p.TargetBuildingId);
                    w.WriteNumber("fx", Fin(p.FallbackTarget.X));
                    w.WriteNumber("fy", Fin(p.FallbackTarget.Y));
                    w.WriteNumber("sp", Fin(p.Speed, 300f));
                    w.WriteNumber("amt", Fin(p.Amount));
                    w.WriteNumber("sr", Fin(p.SplashRadius));
                    w.WriteNumber("bdm", Fin(p.BuildingDamageMult, 1f));
                    w.WriteBoolean("sl", p.AppliesSlow);
                    w.WriteNumber("su", p.ShooterUnitId);
                    if (!p.AllowOnHitSplash) w.WriteBoolean("ohs", false);
                    w.WriteNumber("lr", Fin(p.LifeRemaining, 0.1f));
                    w.WriteEndObject();
                }
                w.WriteEndArray();

                w.WriteEndObject();
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        public static SaveSlotMeta? DeserializeMeta(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (!root.TryGetProperty("fv", out var fvEl)) return null;
                int fv = fvEl.GetInt32();
                if (fv < 1 || fv > FormatVersion) return null;
                if (!root.TryGetProperty("w", out var wEl) || wEl.ValueKind != JsonValueKind.Object) return null;
                var m = root.GetProperty("meta");
                return new SaveSlotMeta
                {
                    Slot = m.GetProperty("slot").GetInt32(),
                    Label = m.GetProperty("lbl").GetString() ?? "",
                    Timestamp = m.GetProperty("ts").GetString() ?? "",
                    Version = m.GetProperty("ver").GetString() ?? "",
                    ModeTag = m.GetProperty("mode").GetString() ?? "SKIRMISH",
                    MapPreset = m.GetProperty("mp").GetInt32(),
                    PlayerRace = m.GetProperty("pr").GetInt32(),
                    EnemyRace = m.GetProperty("er").GetInt32(),
                    ElapsedSec = (float)m.GetProperty("el").GetDouble(),
                    AliveUnits = m.GetProperty("au").GetInt32(),
                    SurvivalWave = m.GetProperty("sw").GetInt32(),
                    MissionId = m.GetProperty("mid").GetInt32(),
                    MissionCode = m.GetProperty("mc").GetString() ?? ""
                };
            }
            catch { return null; }
        }

        public static SimulationWorld? Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (!root.TryGetProperty("fv", out var fvEl)) return null;
                int fv = fvEl.GetInt32();
                if (fv < 1 || fv > FormatVersion) return null;
                var we = root.GetProperty("w");
                var me = root.GetProperty("map");

                int mw = me.GetProperty("w").GetInt32();
                int mh = me.GetProperty("h").GetInt32();
                if (mw < 16 || mw > 256 || mh < 16 || mh > 256) return null;
                var map = new WorldMap(mw, mh);
                int presetRaw = we.GetProperty("preset").GetInt32();
                int diffRaw = we.GetProperty("diff").GetInt32();
                int statusRaw = we.GetProperty("status").GetInt32();
                if (!Enum.IsDefined((MapPreset)presetRaw) || !Enum.IsDefined((SkirmishDifficulty)diffRaw) || !Enum.IsDefined((MatchStatus)statusRaw))
                    return null;
                var preset = (MapPreset)presetRaw;
                int seed = we.GetProperty("seed").GetInt32();
                map.RestoreMetadata(
                    preset,
                    seed,
                    new Int2(me.GetProperty("pkx").GetInt32(), me.GetProperty("pky").GetInt32()),
                    new Int2(me.GetProperty("ekx").GetInt32(), me.GetProperty("eky").GetInt32()));
                byte[] tileBytes = me.GetProperty("tiles").GetBytesFromBase64();
                byte[] fogBytes = me.GetProperty("fog").GetBytesFromBase64();
                if (tileBytes.Length != map.Tiles.Length || fogBytes.Length != map.FogOfWar.Length) return null;
                for (int i = 0; i < tileBytes.Length; i++)
                {
                    if (!Enum.IsDefined((TileKind)tileBytes[i])) return null;
                    map.Tiles[i] = (TileKind)tileBytes[i];
                }
                for (int i = 0; i < fogBytes.Length; i++)
                {
                    if (!Enum.IsDefined((FogState)fogBytes[i])) return null;
                    map.FogOfWar[i] = (FogState)fogBytes[i];
                }
                if (me.TryGetProperty("elev", out var elevEl))
                {
                    byte[] elevBytes = elevEl.GetBytesFromBase64();
                    for (int i = 0; i < Math.Min(elevBytes.Length, map.Elevation.Length); i++) map.Elevation[i] = elevBytes[i];
                }
                var resArr = me.GetProperty("res");
                int resCount = resArr.GetArrayLength();
                for (int i = 0; i + 1 < resCount; i += 2)
                {
                    int idx = resArr[i].GetInt32();
                    if (idx >= 0 && idx < map.TileResource.Length)
                        map.TileResource[idx] = resArr[i + 1].GetInt32();
                }
                ReadInt2List(me, "nc", map.NeutralCampTiles);
                ReadInt2List(me, "eo", map.ExpansionOreTiles);
                map.DepletedTileIndices.Clear();
                if (me.TryGetProperty("dt", out var dtArr))
                {
                    foreach (var dEl in dtArr.EnumerateArray())
                    {
                        int di = dEl.GetInt32();
                        if (di >= 0 && di < map.Tiles.Length) map.DepletedTileIndices.Add(di);
                    }
                }
                map.Landmarks.Clear();
                if (me.TryGetProperty("lm", out var lmArr))
                {
                    foreach (var entry in lmArr.EnumerateArray())
                        map.Landmarks.Add(new MapLandmark((LandmarkKind)entry[0].GetInt32(), new Vec2((float)entry[1].GetDouble(), (float)entry[2].GetDouble())));
                }
                map.CustomObjectives.Clear();
                if (me.TryGetProperty("co", out var coArr) && coArr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var entry in coArr.EnumerateArray())
                    {
                        if (map.CustomObjectives.Count >= 8 || entry.ValueKind != JsonValueKind.Array || entry.GetArrayLength() < 3) continue;
                        int cx = entry[0].GetInt32();
                        int cy = entry[1].GetInt32();
                        int ck = entry[2].GetInt32();
                        if (map.InBounds(cx, cy) && ck is >= 0 and <= 2)
                            map.CustomObjectives.Add((new Int2(cx, cy), (byte)ck));
                    }
                }
                map.TerrainDirty = true;
                map.FullTerrainRebuildNeeded = true;
                map.FogDirty = true;

                float rawSpd = (float)we.GetProperty("speed").GetDouble();
                float rawElapsed = (float)we.GetProperty("elapsed").GetDouble();
                var world = new SimulationWorld(
                    map,
                    seed,
                    preset,
                    (SkirmishDifficulty)we.GetProperty("diff").GetInt32(),
                    we.GetProperty("cmc").GetString() ?? "")
                {
                    Status = (MatchStatus)we.GetProperty("status").GetInt32(),
                    ElapsedTime = float.IsFinite(rawElapsed) ? Math.Max(0f, rawElapsed) : 0f,
                    SimSpeed = (float.IsFinite(rawSpd) && rawSpd > 0.01f) ? Math.Clamp(rawSpd, 0.5f, 2.0f) : 1.0f,
                    DisableEnemyAi = we.GetProperty("noAi").GetBoolean()
                };
                ulong mMask = we.TryGetProperty("mMask", out var mMaskEl) ? mMaskEl.GetUInt64() : ulong.MaxValue;
                int mMaxT = we.TryGetProperty("mMaxT", out var mMaxTEl) ? mMaxTEl.GetInt32() : 3;
                ulong eMask = we.TryGetProperty("eMask", out var eMaskEl) ? eMaskEl.GetUInt64() : ulong.MaxValue;
                int eMaxT = we.TryGetProperty("eMaxT", out var eMaxTEl) ? eMaxTEl.GetInt32() : 3;
                string mUnl = we.TryGetProperty("mUnl", out var mUnlEl) ? (mUnlEl.GetString() ?? "") : "";
                world.RestoreCampaignTech(mMask, mMaxT, mUnl, eMask, eMaxT);
                world.RestoreMutatorsAndBlessings(
                    we.TryGetProperty("mut", out var mutEl) ? (BattleMutator)mutEl.GetInt32() : BattleMutator.None,
                    we.TryGetProperty("pdm", out var pdmEl) ? (float)pdmEl.GetDouble() : 1f,
                    we.TryGetProperty("psm", out var psmEl) ? (float)psmEl.GetDouble() : 1f,
                    we.TryGetProperty("phm", out var phmEl) ? (float)phmEl.GetDouble() : 1f);
                world.ActiveBlessings.Clear();
                if (we.TryGetProperty("sbl", out var sblArr) && sblArr.ValueKind == JsonValueKind.Array)
                    foreach (var el in sblArr.EnumerateArray()) { int bv = el.GetInt32(); if (Enum.IsDefined((SurvivalBlessingKind)bv)) world.ActiveBlessings.Add((SurvivalBlessingKind)bv); }
                world.PendingBlessingChoices.Clear();
                if (we.TryGetProperty("sbp", out var sbpArr) && sbpArr.ValueKind == JsonValueKind.Array)
                    foreach (var el in sbpArr.EnumerateArray()) { int bv = el.GetInt32(); if (Enum.IsDefined((SurvivalBlessingKind)bv)) world.PendingBlessingChoices.Add((SurvivalBlessingKind)bv); }
                world.RestoreQueuedBlessingDrafts(we.TryGetProperty("qbd", out var qbdEl) ? qbdEl.GetInt32() : 0);
                world.RestoreSideQuestState(
                    we.TryGetProperty("sqA", out var sqAE) && sqAE.GetBoolean(),
                    we.TryGetProperty("sqC", out var sqCE) && sqCE.GetBoolean(),
                    we.TryGetProperty("sqT", out var sqTE) ? (sqTE.GetString() ?? "") : "",
                    we.TryGetProperty("sqR", out var sqRE) ? (sqRE.GetString() ?? "") : "",
                    new Vec2(we.TryGetProperty("sqX", out var sqXE) ? (float)sqXE.GetDouble() : 0f, we.TryGetProperty("sqY", out var sqYE) ? (float)sqYE.GetDouble() : 0f),
                    we.TryGetProperty("totT", out var ttE) ? ttE.GetInt32() : 0,
                    we.TryGetProperty("totO", out var toE) ? toE.GetInt32() : 0,
                    we.TryGetProperty("pkA", out var paE) ? paE.GetInt32() : 0);

                world.SetLoadedModes(
                    we.GetProperty("isSurv").GetBoolean(),
                    we.GetProperty("sWave").GetInt32(),
                    we.GetProperty("sScore").GetInt32(),
                    (float)we.GetProperty("sTimer").GetDouble(),
                    we.GetProperty("isTut").GetBoolean(),
                    we.GetProperty("tStep").GetInt32(),
                    we.GetProperty("mId").GetInt32(),
                    we.GetProperty("mTitle").GetString() ?? "",
                    we.GetProperty("mObj").GetString() ?? "",
                    (MissionGoalKind)we.GetProperty("mGoal").GetInt32(),
                    (float)we.GetProperty("mGT").GetDouble(),
                    we.GetProperty("mGTC").GetInt32(),
                    (BuildingType)we.GetProperty("mGTB").GetInt32(),
                    we.GetProperty("mRC").GetInt32(),
                    we.GetProperty("mTD").GetInt32(),
                    we.GetProperty("uTr").GetInt32(),
                    we.GetProperty("eSl").GetInt32(),
                    we.GetProperty("bRz").GetInt32(),
                    (WeatherKind)we.GetProperty("cw").GetInt32(),
                    (float)we.GetProperty("wi").GetDouble(),
                    (float)we.GetProperty("ws").GetDouble());

                var st = new SimulationWorld.SavedInternalState
                {
                    TutMovedOrAttacked = we.GetProperty("tMA").GetBoolean(),
                    TutTrainedOrBuilt = we.GetProperty("tTB").GetBoolean(),
                    TutEvolved = we.GetProperty("tEv").GetBoolean(),
                    TutUpgradedTower = we.GetProperty("tUT").GetBoolean(),
                    CampaignEventStage = we.GetProperty("cEv").GetInt32(),
                    LastCampaignBeatTime = we.TryGetProperty("lcbt", out var lcbtEl) ? (float)lcbtEl.GetDouble() : -30f,
                    CampaignPhase2Triggered = we.TryGetProperty("cPh2", out var cp2El) && cp2El.GetBoolean(),
                    SideQuestBossUnitId = we.TryGetProperty("sqB", out var sqbEl) ? sqbEl.GetInt32() : -1,
                    RelicStormTimer = we.TryGetProperty("rst", out var rstEl) ? (float)rstEl.GetDouble() : 60f,
                    ForsakenEarlyRaidSent = we.TryGetProperty("fers", out var fersEl) && fersEl.GetBoolean(),
                    HoldoutReliefSent = we.TryGetProperty("hrs", out var hrsEl) && hrsEl.GetBoolean(),
                    EnemyTurtleTauntSent = we.TryGetProperty("etts", out var ettsEl) && ettsEl.GetBoolean(),
                    EnemyExpandTauntSent = we.TryGetProperty("eets", out var eetsEl) && eetsEl.GetBoolean(),
                    ActiveStageIndex = we.TryGetProperty("mstg", out var mstgEl) ? mstgEl.GetInt32() : 0,
                    StageHoldElapsed = we.TryGetProperty("mshld", out var mshldEl) ? (float)mshldEl.GetDouble() : 0f,
                    RescuedGarrisonsCount = we.TryGetProperty("mrsc", out var mrscEl) ? mrscEl.GetInt32() : 0,
                    EscortArrivedCount = we.TryGetProperty("mesc", out var mescEl) ? mescEl.GetInt32() : 0,
                    StageBossesSlainCount = we.TryGetProperty("mbsl", out var mbslEl) ? mbslEl.GetInt32() : 0,
                    EnemyStrategy = we.TryGetProperty("aiStr", out var aiStrEl) ? (AiStrategyStyle)aiStrEl.GetInt32() : AiStrategyStyle.Balanced,
                    TargetWeather = (WeatherKind)we.GetProperty("tw").GetInt32(),
                    WeatherTimer = (float)we.GetProperty("wt").GetDouble(),
                    WeatherStep = we.GetProperty("wst").GetInt32(),
                    EnemyWaveTimer = (float)we.GetProperty("ewt").GetDouble(),
                    EnemyWaveIndex = we.GetProperty("ewi").GetInt32(),
                    EnemyAttackWaveCount = we.TryGetProperty("eawc", out var eawcEl) ? eawcEl.GetInt32() : 0,
                    EnemyArmyProducedCount = we.TryGetProperty("eapc", out var eapcEl) ? Math.Max(0, eapcEl.GetInt32()) : 0,
                    EnemyAttackCooldown = we.TryGetProperty("eacd", out var eacdEl) ? (float)eacdEl.GetDouble() : 0f,
                    EnemyTowersUpgradedCount = we.TryGetProperty("etuc", out var etucEl) ? etucEl.GetInt32() : 0,
                    EnemyRallyPos = (we.TryGetProperty("erx", out var erxEl) && we.TryGetProperty("ery", out var eryEl)) ? new Vec2((float)erxEl.GetDouble(), (float)eryEl.GetDouble()) : Vec2.Zero,
                    EnemyIncomeTimer = (float)we.GetProperty("eit").GetDouble(),
                    EnemyAiTimer = (float)we.GetProperty("eat").GetDouble(),
                    EnemyBuildStage = we.GetProperty("ebs").GetInt32(),
                    EnemyHeroAscended = we.GetProperty("eha").GetBoolean(),
                    EnemyRecallCooldown = (float)we.GetProperty("erc").GetDouble(),
                    FogUpdateTimer = (float)we.GetProperty("fut").GetDouble(),
                    DutyRebalanceTimer = (float)we.GetProperty("drt").GetDouble(),
                    CommanderTimer = (float)we.GetProperty("cmt").GetDouble(),
                    NextId = we.GetProperty("nid").GetInt32(),
                    NextSquadNumber = we.GetProperty("nsn").GetInt32(),
                    NameCursor = we.GetProperty("nc").GetInt32(),
                    LastAlertPosition = new Vec2((float)we.GetProperty("alx").GetDouble(), (float)we.GetProperty("aly").GetDouble()),
                    LastAlertCategory = we.TryGetProperty("alc", out var alcEl) ? (AlertCategory)alcEl.GetInt32() : AlertCategory.BaseBuilding,
                    AlertTimer = (float)we.GetProperty("alt").GetDouble(),
                    EnemyLastAlertPosition = (we.TryGetProperty("ealx", out var ealxEl) && we.TryGetProperty("ealy", out var ealyEl)) ? new Vec2((float)ealxEl.GetDouble(), (float)ealyEl.GetDouble()) : Vec2.Zero,
                    EnemyLastAlertCategory = we.TryGetProperty("ealc", out var ealcEl) ? (AlertCategory)ealcEl.GetInt32() : AlertCategory.BaseBuilding,
                    EnemyAlertTimer = we.TryGetProperty("ealt", out var ealtEl) ? (float)ealtEl.GetDouble() : 0f,
                    EnemyCounterFocus = we.TryGetProperty("ecf", out var ecfEl) ? (AiCounterFocus)ecfEl.GetInt32() : AiCounterFocus.None,
                    EnemyMacroTimer = we.TryGetProperty("emt", out var emtEl) ? (float)emtEl.GetDouble() : 2.0f,
                    EnemyScoutTimer = we.TryGetProperty("est", out var estEl) ? (float)estEl.GetDouble() : 18f,
                    EnemyCounterTimer = we.TryGetProperty("ect", out var ectEl) ? (float)ectEl.GetDouble() : 5f,
                    EnemyTacticsTimer = we.TryGetProperty("ett", out var ettEl) ? (float)ettEl.GetDouble() : 2.2f,
                    EnemyHarassTimer = we.TryGetProperty("eht", out var ehtEl) ? (float)ehtEl.GetDouble() : 52f,
                    EnemyCreepTimer = we.TryGetProperty("ecrt", out var ecrtEl) ? (float)ecrtEl.GetDouble() : 26f,
                    EnemyBeaconTimer = we.TryGetProperty("ebt", out var ebtEl) ? (float)ebtEl.GetDouble() : 65f,
                    EnemyMerchantTimer = we.TryGetProperty("emrt", out var emrtEl) ? (float)emrtEl.GetDouble() : 45f,
                    EnemyExpandClearTimer = we.TryGetProperty("eect", out var eectEl) ? (float)eectEl.GetDouble() : 0f,
                    EnemyWorkerRebalanceTimer = we.TryGetProperty("ewrt", out var ewrtEl) ? (float)ewrtEl.GetDouble() : 3.5f,
                    TimelineTimer = we.TryGetProperty("tlt", out var tltEl) ? (float)tltEl.GetDouble() : 0f,
                    EnemyTauntCooldown = we.TryGetProperty("etc", out var etcEl) ? (float)etcEl.GetDouble() : 12f,
                    EnemyNeedsSiege = we.TryGetProperty("ens", out var ensEl) && ensEl.GetBoolean(),
                    EnemyNeedsDetection = we.TryGetProperty("end", out var endEl) && endEl.GetBoolean(),
                    BossesSlainCount = we.TryGetProperty("bsc", out var bscEl) ? bscEl.GetInt32() : 0,
                    BeaconsCapturedCount = we.TryGetProperty("bcc", out var bccEl) ? bccEl.GetInt32() : 0,
                    RelicsCollectedCount = we.TryGetProperty("rcc", out var rccEl) ? rccEl.GetInt32() : 0,
                    TotalDamageDealt = we.TryGetProperty("tdd", out var tddEl) ? (float)tddEl.GetDouble() : 0f,
                    EnemyUnitsTrainedCount = we.TryGetProperty("euTr", out var euTrEl) ? euTrEl.GetInt32() : 0,
                    EnemyEnemiesSlainCount = we.TryGetProperty("eeSl", out var eeSlEl) ? eeSlEl.GetInt32() : 0,
                    EnemyBuildingsRazedCount = we.TryGetProperty("ebRz", out var ebRzEl) ? ebRzEl.GetInt32() : 0,
                    EnemyTotalTimberHarvested = we.TryGetProperty("etotT", out var etotTEl) ? etotTEl.GetInt32() : 0,
                    EnemyTotalOreHarvested = we.TryGetProperty("etotO", out var etotOEl) ? etotOEl.GetInt32() : 0,
                    EnemyPeakArmySize = we.TryGetProperty("epkA", out var epkAEl) ? epkAEl.GetInt32() : 0,
                    EnemyBossesSlainCount = we.TryGetProperty("ebsc", out var ebscEl) ? ebscEl.GetInt32() : 0,
                    EnemyBeaconsCapturedCount = we.TryGetProperty("ebcc", out var ebccEl) ? ebccEl.GetInt32() : 0,
                    EnemyRelicsCollectedCount = we.TryGetProperty("ercc", out var erccEl) ? erccEl.GetInt32() : 0,
                    EnemyTotalDamageDealt = we.TryGetProperty("etdd", out var etddEl) ? (float)etddEl.GetDouble() : 0f
                };
                static int[] ReadCappedLedger(JsonElement arr)
                {
                    var a = new int[40];
                    int idx = 0;
                    foreach (var x in arr.EnumerateArray()) { if (idx >= 40) break; a[idx++] = Math.Max(0, x.GetInt32()); }
                    return a;
                }
                if (we.TryGetProperty("lut", out var lutEl) && lutEl.ValueKind == JsonValueKind.Array) st.PlayerUnitsTrained = ReadCappedLedger(lutEl);
                if (we.TryGetProperty("lul", out var lulEl) && lulEl.ValueKind == JsonValueKind.Array) st.PlayerUnitsLost = ReadCappedLedger(lulEl);
                if (we.TryGetProperty("luk", out var lukEl) && lukEl.ValueKind == JsonValueKind.Array) st.PlayerKills = ReadCappedLedger(lukEl);
                if (we.TryGetProperty("elut", out var elutEl) && elutEl.ValueKind == JsonValueKind.Array) st.EnemyUnitsTrained = ReadCappedLedger(elutEl);
                if (we.TryGetProperty("elul", out var elulEl) && elulEl.ValueKind == JsonValueKind.Array) st.EnemyUnitsLost = ReadCappedLedger(elulEl);
                if (we.TryGetProperty("eluk", out var elukEl) && elukEl.ValueKind == JsonValueKind.Array) st.EnemyKills = ReadCappedLedger(elukEl);
                int campIdx = 0;
                foreach (var ce in we.GetProperty("camps").EnumerateArray())
                {
                    st.CampStates.Add((new Vec2((float)ce[0].GetDouble(), (float)ce[1].GetDouble()), ce[2].GetBoolean()));
                    if (ce.GetArrayLength() >= 4 && ce[3].ValueKind == JsonValueKind.Array)
                    {
                        var gList = new List<int>();
                        foreach (var ge in ce[3].EnumerateArray()) gList.Add(ge.GetInt32());
                        st.CampGuardIds[campIdx] = gList;
                    }
                    campIdx++;
                }
                if (we.TryGetProperty("tl", out var tlEl) && tlEl.ValueKind == JsonValueKind.Array)
                {
                    world.Timeline.Clear();
                    foreach (var te in tlEl.EnumerateArray())
                    {
                        if (te.GetArrayLength() >= 5)
                            world.Timeline.Add(new MatchTimelinePoint(
                                (float)te[0].GetDouble(), te[1].GetInt32(), te[2].GetInt32(), te[3].GetInt32(), te[4].GetInt32()));
                    }
                }
                world.ImportInternalState(st);

                ReadFaction(root.GetProperty("fp"), world.Player);
                ReadFaction(root.GetProperty("fe"), world.Enemy);

                // Buildings + occupancy rebuild
                foreach (var be in root.GetProperty("bld").EnumerateArray())
                {
                    int bfRaw = be.GetProperty("f").GetInt32();
                    int btRaw = be.GetProperty("t").GetInt32();
                    if (!Enum.IsDefined((FactionId)bfRaw) || !Enum.IsDefined((BuildingType)btRaw)) return null;
                    float bcx = (float)be.GetProperty("cx").GetDouble();
                    float bcy = (float)be.GetProperty("cy").GetDouble();
                    float bhp = (float)be.GetProperty("hp").GetDouble();
                    float bmhp = (float)be.GetProperty("mhp").GetDouble();
                    if (!float.IsFinite(bcx) || !float.IsFinite(bcy) || !float.IsFinite(bhp) || !float.IsFinite(bmhp) || bmhp <= 0f) return null;
                    Int2? parsedRallyResTile = be.TryGetProperty("rrx", out var rrxEl) ? new Int2(rrxEl.GetInt32(), be.GetProperty("rry").GetInt32()) : null;
                    int parsedRallyResKindRaw = be.TryGetProperty("rrk", out var rrkEl) ? rrkEl.GetInt32() : 0;
                    TileKind parsedRallyResKind = parsedRallyResKindRaw == (int)TileKind.Forest || parsedRallyResKindRaw == (int)TileKind.OreVein
                        ? (TileKind)parsedRallyResKindRaw
                        : (parsedRallyResTile.HasValue && map.GetTile(parsedRallyResTile.Value.X, parsedRallyResTile.Value.Y) is TileKind.Forest or TileKind.OreVein
                            ? map.GetTile(parsedRallyResTile.Value.X, parsedRallyResTile.Value.Y)
                            : TileKind.Grass);
                    var b = new BuildingEntity
                    {
                        Id = be.GetProperty("id").GetInt32(),
                        Faction = (FactionId)bfRaw,
                        Type = (BuildingType)btRaw,
                        TileOrigin = new Int2(be.GetProperty("ox").GetInt32(), be.GetProperty("oy").GetInt32()),
                        WidthTiles = Math.Clamp(be.GetProperty("wt").GetInt32(), 1, 6),
                        HeightTiles = Math.Clamp(be.GetProperty("ht").GetInt32(), 1, 6),
                        Center = new Vec2(bcx, bcy),
                        Hp = bhp,
                        MaxHp = bmhp,
                        IsConstructed = be.GetProperty("con").GetBoolean(),
                        IsMorphing = be.GetProperty("mrp").GetBoolean(),
                        LarvaCharges = be.GetProperty("lc").GetInt32(),
                        LarvaTimer = (float)be.GetProperty("lt").GetDouble(),
                        BuildProgress = (float)be.GetProperty("bp").GetDouble(),
                        AttackCooldownTimer = (float)be.GetProperty("acd").GetDouble(),
                        CurrentTrainTimer = (float)be.GetProperty("ctt").GetDouble(),
                        CurrentTrainTotal = (float)be.GetProperty("ctot").GetDouble(),
                        AutoTrainPeasants = be.GetProperty("atp").GetBoolean(),
                        AutoTrainTarget = be.GetProperty("att").GetInt32(),
                        RallyPoint = new Vec2((float)be.GetProperty("rx").GetDouble(), (float)be.GetProperty("ry").GetDouble()),
                        RallyResourceTile = parsedRallyResTile,
                        RallyResourceKind = parsedRallyResKind,
                        RallyTargetUnitId = be.TryGetProperty("rtu", out var rtuEl) ? rtuEl.GetInt32() : -1,
                        ActiveUpgrade = (UpgradeKind)be.GetProperty("au").GetInt32(),
                        UpgradeTimer = (float)be.GetProperty("ut").GetDouble(),
                        UpgradeTotalTime = (float)be.GetProperty("utot").GetDouble(),
                        TowerMode = (TowerUpgradeMode)be.GetProperty("tm").GetInt32(),
                        PendingTowerUpgrade = (TowerUpgradeMode)be.GetProperty("ptm").GetInt32(),
                        TowerUpgradeTimer = (float)be.GetProperty("tut").GetDouble(),
                        TowerUpgradeTotalTime = (float)be.GetProperty("tutot").GetDouble(),
                        ShieldNodeGroupId = be.TryGetProperty("sng", out var sngEl) ? sngEl.GetInt32() : 0,
                        IsWardPylon = be.TryGetProperty("iwp", out var iwpEl) && iwpEl.GetBoolean(),
                        WardGroupId = be.TryGetProperty("wg", out var wgEl) ? wgEl.GetInt32() : 0,
                        IsObjectiveNode = be.TryGetProperty("ion", out var ionEl) && ionEl.GetBoolean()
                    };
                    foreach (var qe in be.GetProperty("q").EnumerateArray()) b.TrainQueue.Add((UnitType)qe.GetInt32());
                    foreach (var te in be.GetProperty("tr").EnumerateArray()) b.ActiveTraineeIds.Add(te.GetInt32());
                    world.Buildings.Add(b);
                    map.SetBuildingOccupancy(b.Id, b.TileOrigin.X, b.TileOrigin.Y, b.WidthTiles, b.HeightTiles);
                }

                // Units
                foreach (var ue in root.GetProperty("u").EnumerateArray())
                {
                    int ufRaw = ue.GetProperty("f").GetInt32();
                    int utRaw = ue.GetProperty("t").GetInt32();
                    if (!Enum.IsDefined((FactionId)ufRaw) || !Enum.IsDefined((UnitType)utRaw)) return null;
                    float ux = (float)ue.GetProperty("x").GetDouble();
                    float uy = (float)ue.GetProperty("y").GetDouble();
                    float uhp = (float)ue.GetProperty("hp").GetDouble();
                    float umhp = (float)ue.GetProperty("mhp").GetDouble();
                    if (!float.IsFinite(ux) || !float.IsFinite(uy) || !float.IsFinite(uhp) || !float.IsFinite(umhp) || umhp <= 0f) return null;
                    var u = new UnitEntity
                    {
                        Id = ue.GetProperty("id").GetInt32(),
                        Faction = (FactionId)ufRaw,
                        Type = (UnitType)utRaw,
                        Rank = (OfficerRank)ue.GetProperty("rk").GetInt32(),
                        Name = ue.GetProperty("nm").GetString() ?? "",
                        Position = new Vec2(ux, uy),
                        Velocity = new Vec2((float)ue.GetProperty("vx").GetDouble(), (float)ue.GetProperty("vy").GetDouble()),
                        FacingAngle = (float)ue.GetProperty("fa").GetDouble(),
                        Hp = uhp,
                        MaxHp = umhp,
                        Armor = (float)ue.GetProperty("arm").GetDouble(),
                        AttackDamage = (float)ue.GetProperty("dmg").GetDouble(),
                        AttackCooldownTimer = (float)ue.GetProperty("acd").GetDouble(),
                        HealCooldownTimer = (float)ue.GetProperty("hcd").GetDouble(),
                        SlowTimer = (float)ue.GetProperty("sl").GetDouble(),
                        SlowIsAcid = ue.TryGetProperty("sia", out var siaEl) && siaEl.GetBoolean(),
                        BuffTimer = (float)ue.GetProperty("bf").GetDouble(),
                        WarcallerAuraTimer = ue.TryGetProperty("wat", out var watEl) ? (float)watEl.GetDouble() : 0f,
                        IsSummoned = ue.GetProperty("sum").GetBoolean(),
                        SummonLifeRemaining = (float)ue.GetProperty("slr").GetDouble(),
                        IsHero = ue.GetProperty("h").GetBoolean(),
                        CampaignHeroId = ue.TryGetProperty("chid", out var chidEl) ? (CampaignHeroId)chidEl.GetInt32() : CampaignHeroId.None,
                        HeroLineage = (HeroLineage)ue.GetProperty("hl").GetInt32(),
                        HeroLevel = ue.GetProperty("hlv").GetInt32(),
                        HeroXp = ue.GetProperty("hxp").GetInt32(),
                        HeroXpNext = ue.GetProperty("hxn").GetInt32(),
                        HeroSkillCooldown = (float)ue.GetProperty("hsc").GetDouble(),
                        HeroUltCooldown = (float)ue.GetProperty("huc").GetDouble(),
                        SpecialSkill1Cooldown = (float)ue.GetProperty("s1c").GetDouble(),
                        SpecialSkill2Cooldown = (float)ue.GetProperty("s2c").GetDouble(),
                        ShieldHp = (float)ue.GetProperty("sh").GetDouble(),
                        ShieldTimer = (float)ue.GetProperty("sht").GetDouble(),
                        State = (UnitState)ue.GetProperty("st").GetInt32(),
                        AssignedDuty = (WorkerDuty)ue.GetProperty("du").GetInt32(),
                        ManualDutyOverride = ue.GetProperty("mdo").GetBoolean(),
                        SquadId = ue.GetProperty("sq").GetInt32(),
                        TargetUnitId = ue.GetProperty("tu").GetInt32(),
                        TargetBuildingId = ue.GetProperty("tb").GetInt32(),
                        CarriedResourceKind = (TileKind)ue.GetProperty("crk").GetInt32(),
                        CarriedAmount = ue.GetProperty("cra").GetInt32(),
                        GatherProgress = (float)ue.GetProperty("gp").GetDouble(),
                        Disciplines = (TrainingDiscipline)ue.GetProperty("disc").GetInt32(),
                        LtArchetype = (LieutenantArchetype)ue.GetProperty("lta").GetInt32(),
                        ActiveSquadAura = (LieutenantArchetype)ue.GetProperty("asa").GetInt32(),
                        TrainingBuildingId = ue.GetProperty("trb").GetInt32(),
                        TrainingTimer = (float)ue.GetProperty("trtm").GetDouble(),
                        TrainingTotalTime = (float)ue.GetProperty("trtt").GetDouble(),
                        HoldManualPosition = ue.GetProperty("hmp").GetBoolean(),
                        TalentTier1 = ue.TryGetProperty("tal1", out var t1El) ? (HeroTalent)t1El.GetInt32() : HeroTalent.None,
                        TalentTier2 = ue.TryGetProperty("tal2", out var t2El) ? (HeroTalent)t2El.GetInt32() : HeroTalent.None,
                        HasVenomOrb = ue.TryGetProperty("vorb", out var vbEl) && vbEl.GetBoolean(),
                        HasFrostArrows = ue.TryGetProperty("farr", out var faEl) && faEl.GetBoolean(),
                        IsCustomScaledBoss = ue.TryGetProperty("csb", out var csbEl) && csbEl.GetBoolean(),
                        BonusTomeHp = ue.TryGetProperty("bth", out var bthEl) ? (float)bthEl.GetDouble() : 0f,
                        BonusTomeDamage = ue.TryGetProperty("btd", out var btdEl) ? (float)btdEl.GetDouble() : 0f,
                        BonusTomeArmor = ue.TryGetProperty("bta", out var btaEl) ? (float)btaEl.GetDouble() : 0f,
                        BonusTomeWisdomCount = ue.TryGetProperty("btw", out var btwEl) ? btwEl.GetInt32() : 0,
                        OnCreep = ue.TryGetProperty("oc", out var ocEl) && ocEl.GetBoolean(),
                        IsBurrowed = ue.TryGetProperty("bur", out var brEl) && brEl.GetBoolean(),
                        KillCount = ue.TryGetProperty("kc", out var kcEl) ? kcEl.GetInt32() : 0,
                        VeterancyRank = ue.TryGetProperty("vr", out var vrEl) ? vrEl.GetInt32() : 0
                    };
                    foreach (var re in ue.GetProperty("rel").EnumerateArray()) u.Relics.Add((RelicKind)re.GetInt32());
                    if (ue.TryGetProperty("cons", out var consArr))
                        foreach (var ce in consArr.EnumerateArray()) u.Consumables.Add((HeroConsumableKind)ce.GetInt32());
                    if (ue.TryGetProperty("ttx", out var ttx) && ue.TryGetProperty("tty", out var tty))
                        u.TargetTile = new Int2(ttx.GetInt32(), tty.GetInt32());
                    if (ue.TryGetProperty("trt", out var trt))
                        u.TrainingTargetType = (UnitType)trt.GetInt32();
                    if (ue.TryGetProperty("mmx", out var mmx) && ue.TryGetProperty("mmy", out var mmy))
                        u.ManualMoveTarget = new Vec2((float)mmx.GetDouble(), (float)mmy.GetDouble());
                    if (ue.TryGetProperty("mgx", out var mgx) && ue.TryGetProperty("mgy", out var mgy))
                        u.ManualGuardPos = new Vec2((float)mgx.GetDouble(), (float)mgy.GetDouble());
                    if (ue.TryGetProperty("mvx", out var mvx) && ue.TryGetProperty("mvy", out var mvy))
                        u.MoveGoal = new Vec2((float)mvx.GetDouble(), (float)mvy.GetDouble());
                    if (ue.TryGetProperty("amx", out var amx) && ue.TryGetProperty("amy", out var amy))
                        u.AttackMoveTarget = new Vec2((float)amx.GetDouble(), (float)amy.GetDouble());
                    if (ue.TryGetProperty("pat", out var patEl) && patEl.GetBoolean()
                        && ue.TryGetProperty("pax", out var pax) && ue.TryGetProperty("pay", out var pay)
                        && ue.TryGetProperty("pbx", out var pbx) && ue.TryGetProperty("pby", out var pby))
                    {
                        u.IsPatrolling = true;
                        u.PatrolAnchorA = new Vec2((float)pax.GetDouble(), (float)pay.GetDouble());
                        u.PatrolAnchorB = new Vec2((float)pbx.GetDouble(), (float)pby.GetDouble());
                    }
                    if (ue.TryGetProperty("mil", out var milEl)) u.MilitiaTimer = (float)milEl.GetDouble();
                    if (ue.TryGetProperty("cncd", out var cncdEl)) u.CreepNodeCooldown = (float)cncdEl.GetDouble();
                    if (ue.TryGetProperty("ac", out var acEl)) u.AutoCastEnabled = acEl.GetBoolean();
                    if (ue.TryGetProperty("agx", out var agx) && ue.TryGetProperty("agy", out var agy))
                        u.AttackGroundTarget = new Vec2((float)agx.GetDouble(), (float)agy.GetDouble());
                    if (ue.TryGetProperty("slp", out var slpEl)) u.IsSleeping = slpEl.GetBoolean();
                    if (ue.TryGetProperty("slpt", out var slptEl)) u.SleepProvokeTimer = (float)slptEl.GetDouble();
                    if (ue.TryGetProperty("fltm", out var fltmEl)) u.FleeTimer = (float)fltmEl.GetDouble();
                    if (ue.TryGetProperty("btt", out var bttEl)) u.BossTelegraphTimer = (float)bttEl.GetDouble();
                    if (ue.TryGetProperty("btx", out var btx) && ue.TryGetProperty("bty", out var bty))
                        u.BossTelegraphPos = new Vec2((float)btx.GetDouble(), (float)bty.GetDouble());
                    if (ue.TryGetProperty("btr", out var btrEl)) u.BossTelegraphRadius = (float)btrEl.GetDouble();
                    if (ue.TryGetProperty("irs", out var irsEl)) u.IsRescuable = irsEl.GetBoolean();
                    if (ue.TryGetProperty("rgd", out var rgdEl)) u.RescueGroupId = rgdEl.GetInt32();
                    if (ue.TryGetProperty("iev", out var ievEl)) u.IsEscortVip = ievEl.GetBoolean();
                    if (ue.TryGetProperty("ibo", out var iboEl)) u.IsBossObjective = iboEl.GetBoolean();
                    if (ue.TryGetProperty("bsc", out var bsCdEl)) u.BossSpecialCooldown = (float)bsCdEl.GetDouble();
                    if (ue.TryGetProperty("wpq", out var wpqEl) && wpqEl.ValueKind == JsonValueKind.Array)
                    {
                        var enumer = wpqEl.EnumerateArray();
                        while (enumer.MoveNext())
                        {
                            float wx = (float)enumer.Current.GetDouble();
                            if (!enumer.MoveNext()) break;
                            float wy = (float)enumer.Current.GetDouble();
                            if (!enumer.MoveNext()) break;
                            bool wam = enumer.Current.GetInt32() != 0;
                            u.WaypointQueue.Add((new Vec2(wx, wy), wam));
                        }
                    }
                    world.Units.Add(u);
                }

                // Squads
                foreach (var se in root.GetProperty("sq").EnumerateArray())
                {
                    var s = new SquadEntity
                    {
                        Id = se.GetProperty("id").GetInt32(),
                        Faction = (FactionId)se.GetProperty("f").GetInt32(),
                        Name = se.GetProperty("nm").GetString() ?? "Squad",
                        LieutenantUnitId = se.GetProperty("lt").GetInt32(),
                        Order = (SquadOrderType)se.GetProperty("ord").GetInt32(),
                        ZoneCenter = new Vec2((float)se.GetProperty("zx").GetDouble(), (float)se.GetProperty("zy").GetDouble()),
                        ZoneRadius = (float)se.GetProperty("zr").GetDouble(),
                        AutoRecruit = se.GetProperty("ar").GetBoolean(),
                        AttachedToCommander = se.GetProperty("atc").GetBoolean(),
                        IsRetreating = se.GetProperty("ret").GetBoolean(),
                        PatrolAngle = (float)se.GetProperty("pa").GetDouble(),
                        ColorIndex = se.GetProperty("ci").GetInt32(),
                        Formation = se.TryGetProperty("frm", out var frmEl) ? (FormationKind)frmEl.GetInt32() : FormationKind.Line
                    };
                    foreach (var meId in se.GetProperty("m").EnumerateArray()) s.MemberIds.Add(meId.GetInt32());
                    world.Squads.Add(s);
                }

                // Commanders
                foreach (var ce in root.GetProperty("cmd").EnumerateArray())
                {
                    var c = new CommanderEntity
                    {
                        Id = ce.GetProperty("id").GetInt32(),
                        Faction = (FactionId)ce.GetProperty("f").GetInt32(),
                        CommanderUnitId = ce.GetProperty("cu").GetInt32(),
                        Directive = (CommanderDirective)ce.GetProperty("dir").GetInt32(),
                        DirectiveTarget = new Vec2((float)ce.GetProperty("tx").GetDouble(), (float)ce.GetProperty("ty").GetDouble())
                    };
                    foreach (var sqId in ce.GetProperty("sq").EnumerateArray()) c.AttachedSquadIds.Add(sqId.GetInt32());
                    world.Commanders.Add(c);
                }

                // Relic drops
                foreach (var re in root.GetProperty("rd").EnumerateArray())
                {
                    world.RelicDrops.Add(new RelicDropEntity
                    {
                        Id = re.GetProperty("id").GetInt32(),
                        Kind = (RelicKind)re.GetProperty("k").GetInt32(),
                        Position = new Vec2((float)re.GetProperty("x").GetDouble(), (float)re.GetProperty("y").GetDouble()),
                        Collected = re.GetProperty("c").GetBoolean(),
                        DroppedByUnitId = re.TryGetProperty("db", out var rdb) ? rdb.GetInt32() : -1,
                        DropIgnoreTimer = re.TryGetProperty("di", out var rdi) ? (float)rdi.GetDouble() : 0f,
                        IsObjectiveRelic = re.TryGetProperty("obj", out var robj) && robj.GetBoolean()
                    });
                }

                // Shrines
                foreach (var se in root.GetProperty("sh").EnumerateArray())
                {
                    world.Shrines.Add(new MapShrineEntity
                    {
                        Id = se.GetProperty("id").GetInt32(),
                        Kind = (ShrineKind)se.GetProperty("k").GetInt32(),
                        Position = new Vec2((float)se.GetProperty("x").GetDouble(), (float)se.GetProperty("y").GetDouble()),
                        Radius = (float)se.GetProperty("r").GetDouble(),
                        PulseTimer = (float)se.GetProperty("p").GetDouble()
                    });
                }

                // Creep Nodes
                world.CreepNodes.Clear();
                if (root.TryGetProperty("cnodes", out var cnArr) && cnArr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var ce in cnArr.EnumerateArray())
                    {
                        world.CreepNodes.Add(new CreepNodeEntity
                        {
                            Id = ce.GetProperty("id").GetInt32(),
                            Faction = (FactionId)ce.GetProperty("f").GetInt32(),
                            Position = new Vec2((float)ce.GetProperty("x").GetDouble(), (float)ce.GetProperty("y").GetDouble()),
                            Hp = (float)ce.GetProperty("hp").GetDouble(),
                            MaxHp = (float)ce.GetProperty("mhp").GetDouble(),
                            CreepRadius = ce.TryGetProperty("cr", out var crEl) ? (float)crEl.GetDouble() : 195f,
                            VisionTiles = ce.TryGetProperty("vt", out var vtEl) ? (float)vtEl.GetDouble() : 6f
                        });
                    }
                }

                // Starwarden Relay Beacons
                world.ControlBeacons.Clear();
                if (root.TryGetProperty("beacons", out var cbArr) && cbArr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var be in cbArr.EnumerateArray())
                    {
                        world.ControlBeacons.Add(new ControlBeaconEntity
                        {
                            Id = be.GetProperty("id").GetInt32(),
                            Label = be.TryGetProperty("lbl", out var lblEl) ? (lblEl.GetString() ?? "Starwarden Relay") : "Starwarden Relay",
                            Position = new Vec2((float)be.GetProperty("x").GetDouble(), (float)be.GetProperty("y").GetDouble()),
                            Owner = (FactionId)be.GetProperty("o").GetInt32(),
                            CapturingFaction = (FactionId)be.GetProperty("cf").GetInt32(),
                            CaptureProgress = (float)be.GetProperty("cp").GetDouble(),
                            IncomeTimer = be.TryGetProperty("it", out var itEl) ? (float)itEl.GetDouble() : 12f
                        });
                    }
                }

                // Mercenary Guild stock
                if (root.TryGetProperty("mstock", out var msArr) && msArr.ValueKind == JsonValueKind.Array)
                {
                    int idx = 0;
                    foreach (var mEl in msArr.EnumerateArray())
                        if (idx < world.MercenaryStock.Length) world.MercenaryStock[idx++] = mEl.GetInt32();
                }
                if (root.TryGetProperty("mrestock", out var mrEl))
                    world.MercenaryRestockTimer = (float)mrEl.GetDouble();

                // Projectiles
                foreach (var pe in root.GetProperty("pr").EnumerateArray())
                {
                    var proj = new ProjectileEntity
                    {
                        Id = pe.GetProperty("id").GetInt32(),
                        Kind = (ProjectileKind)pe.GetProperty("k").GetInt32(),
                        Faction = (FactionId)pe.GetProperty("f").GetInt32(),
                        StartPos = new Vec2((float)pe.GetProperty("sx").GetDouble(), (float)pe.GetProperty("sy").GetDouble()),
                        Position = new Vec2((float)pe.GetProperty("x").GetDouble(), (float)pe.GetProperty("y").GetDouble()),
                        Velocity = new Vec2((float)pe.GetProperty("vx").GetDouble(), (float)pe.GetProperty("vy").GetDouble()),
                        TargetUnitId = pe.GetProperty("tu").GetInt32(),
                        TargetBuildingId = pe.GetProperty("tb").GetInt32(),
                        FallbackTarget = new Vec2((float)pe.GetProperty("fx").GetDouble(), (float)pe.GetProperty("fy").GetDouble()),
                        Speed = (float)pe.GetProperty("sp").GetDouble(),
                        Amount = float.IsFinite((float)pe.GetProperty("amt").GetDouble()) ? Math.Max(0f, (float)pe.GetProperty("amt").GetDouble()) : 0f,
                        SplashRadius = (float)pe.GetProperty("sr").GetDouble(),
                        BuildingDamageMult = (float)pe.GetProperty("bdm").GetDouble(),
                        AppliesSlow = pe.GetProperty("sl").GetBoolean(),
                        ShooterUnitId = pe.GetProperty("su").GetInt32(),
                        AllowOnHitSplash = !pe.TryGetProperty("ohs", out var ohsEl) || ohsEl.GetBoolean(),
                        LifeRemaining = (float)pe.GetProperty("lr").GetDouble()
                    };
                    world.Projectiles.Add(proj);
                    if (proj.TargetUnitId >= 0 && proj.Kind != ProjectileKind.HealOrb)
                    {
                        var tu = world.GetUnit(proj.TargetUnitId);
                        if (tu != null && tu.IsAlive) tu.PendingIncomingDamage += proj.Amount;
                    }
                }

                world.RebuildEntityIndex();
                world.RefreshPopulation();
                return world;
            }
            catch { return null; }
        }

        private static void WriteFaction(Utf8JsonWriter w, FactionState f)
        {
            w.WriteStartObject();
            w.WriteNumber("r", (int)f.Race);
            w.WriteNumber("d", (int)f.Doctrine);
            w.WriteNumber("t", f.Timber);
            w.WriteNumber("o", f.Ore);
            w.WriteNumber("kt", f.KeepTier);
            w.WriteNumber("uW", f.WeaponUpgradeLevel);
            w.WriteNumber("uA", f.ArmorUpgradeLevel);
            w.WriteNumber("uAr", f.ArcaneUpgradeLevel);
            w.WriteNumber("uS", f.SanctuaryUpgradeLevel);
            w.WriteNumber("uM", f.MasonryUpgradeLevel);
            w.WriteNumber("uTA", f.TimberAxesLevel);
            w.WriteNumber("uWB", f.WarBardingLevel);
            w.WriteNumber("uDS", f.DragonScaleLevel);
            w.WriteNumber("uSE", f.SiegeEngineeringLevel);
            w.WriteNumber("uBT", f.BattleTacticsLevel);
            w.WriteNumber("dT", f.DesiredTimberWorkers);
            w.WriteNumber("dO", f.DesiredOreWorkers);
            w.WriteNumber("dB", f.DesiredBuilderWorkers);
            w.WriteNumber("cta", f.CallToArmsCooldown);
            w.WriteBoolean("arep", f.AutoRepairEnabled);
            w.WriteStartArray("fh");
            for (int i = 0; i < f.FallenHeroes.Count; i++)
            {
                var fh = f.FallenHeroes[i];
                w.WriteStartObject();
                w.WriteString("nm", fh.Name ?? "");
                w.WriteNumber("bt", (int)fh.BaseType);
                w.WriteNumber("ln", (int)fh.Lineage);
                w.WriteNumber("lv", fh.Level);
                w.WriteNumber("xp", fh.Xp);
                if (fh.VeterancyRank > 0) w.WriteNumber("vr", fh.VeterancyRank);
                if (fh.KillCount > 0) w.WriteNumber("kc", fh.KillCount);
                if (fh.Rank != OfficerRank.Soldier) w.WriteNumber("rk", (int)fh.Rank);
                if (fh.LtArchetype != LieutenantArchetype.None) w.WriteNumber("lta", (int)fh.LtArchetype);
                w.WriteNumber("cId", (int)fh.CampaignHeroId);
                w.WriteNumber("t1", (int)fh.TalentTier1);
                w.WriteNumber("t2", (int)fh.TalentTier2);
                w.WriteBoolean("vo", fh.HasVenomOrb);
                w.WriteBoolean("fa", fh.HasFrostArrows);
                if (fh.BonusTomeHp > 0f) w.WriteNumber("bth", fh.BonusTomeHp);
                if (fh.BonusTomeDamage > 0f) w.WriteNumber("btd", fh.BonusTomeDamage);
                if (fh.BonusTomeArmor > 0f) w.WriteNumber("bta", fh.BonusTomeArmor);
                if (fh.BonusTomeWisdomCount > 0) w.WriteNumber("btw", fh.BonusTomeWisdomCount);
                w.WriteStartArray("rel");
                for (int r = 0; r < fh.Relics.Count; r++) w.WriteNumberValue((int)fh.Relics[r]);
                w.WriteEndArray();
                w.WriteStartArray("cons");
                for (int c = 0; c < fh.Consumables.Count; c++) w.WriteNumberValue((int)fh.Consumables[c]);
                w.WriteEndArray();
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }

        private static void ReadFaction(JsonElement e, FactionState f)
        {
            f.Race = (RaceId)e.GetProperty("r").GetInt32();
            f.Doctrine = (CommanderDoctrine)e.GetProperty("d").GetInt32();
            f.Timber = e.GetProperty("t").GetInt32();
            f.Ore = e.GetProperty("o").GetInt32();
            f.KeepTier = e.GetProperty("kt").GetInt32();
            f.WeaponUpgradeLevel = e.GetProperty("uW").GetInt32();
            f.ArmorUpgradeLevel = e.GetProperty("uA").GetInt32();
            f.ArcaneUpgradeLevel = e.GetProperty("uAr").GetInt32();
            f.SanctuaryUpgradeLevel = e.GetProperty("uS").GetInt32();
            f.MasonryUpgradeLevel = e.GetProperty("uM").GetInt32();
            f.TimberAxesLevel = e.GetProperty("uTA").GetInt32();
            f.WarBardingLevel = e.GetProperty("uWB").GetInt32();
            f.DragonScaleLevel = e.GetProperty("uDS").GetInt32();
            f.SiegeEngineeringLevel = e.GetProperty("uSE").GetInt32();
            f.BattleTacticsLevel = e.GetProperty("uBT").GetInt32();
            f.DesiredTimberWorkers = e.GetProperty("dT").GetInt32();
            f.DesiredOreWorkers = e.GetProperty("dO").GetInt32();
            f.DesiredBuilderWorkers = e.GetProperty("dB").GetInt32();
            f.CallToArmsCooldown = e.TryGetProperty("cta", out var ctaEl) ? (float)ctaEl.GetDouble() : 0f;
            f.AutoRepairEnabled = !e.TryGetProperty("arep", out var arepEl) || arepEl.GetBoolean();
            f.FallenHeroes.Clear();
            foreach (var fe in e.GetProperty("fh").EnumerateArray())
            {
                var fh = new FallenHeroRecord
                {
                    Name = fe.GetProperty("nm").GetString() ?? "",
                    BaseType = (UnitType)fe.GetProperty("bt").GetInt32(),
                    Lineage = (HeroLineage)fe.GetProperty("ln").GetInt32(),
                    Level = fe.GetProperty("lv").GetInt32(),
                    Xp = fe.GetProperty("xp").GetInt32(),
                    VeterancyRank = fe.TryGetProperty("vr", out var vrEl) ? vrEl.GetInt32() : 0,
                    KillCount = fe.TryGetProperty("kc", out var kcEl) ? kcEl.GetInt32() : 0,
                    Rank = fe.TryGetProperty("rk", out var rkEl) ? (OfficerRank)rkEl.GetInt32() : OfficerRank.Soldier,
                    LtArchetype = fe.TryGetProperty("lta", out var ltaEl) ? (LieutenantArchetype)ltaEl.GetInt32() : LieutenantArchetype.None,
                    CampaignHeroId = fe.TryGetProperty("cId", out var cIdEl) ? (CampaignHeroId)cIdEl.GetInt32() : CampaignHeroId.None,
                    TalentTier1 = fe.TryGetProperty("t1", out var t1El) ? (HeroTalent)t1El.GetInt32() : HeroTalent.None,
                    TalentTier2 = fe.TryGetProperty("t2", out var t2El) ? (HeroTalent)t2El.GetInt32() : HeroTalent.None,
                    HasVenomOrb = fe.TryGetProperty("vo", out var voEl) && voEl.GetBoolean(),
                    HasFrostArrows = fe.TryGetProperty("fa", out var faEl) && faEl.GetBoolean(),
                    BonusTomeHp = fe.TryGetProperty("bth", out var bthEl) ? (float)bthEl.GetDouble() : 0f,
                    BonusTomeDamage = fe.TryGetProperty("btd", out var btdEl) ? (float)btdEl.GetDouble() : 0f,
                    BonusTomeArmor = fe.TryGetProperty("bta", out var btaEl) ? (float)btaEl.GetDouble() : 0f,
                    BonusTomeWisdomCount = fe.TryGetProperty("btw", out var btwEl) ? btwEl.GetInt32() : 0
                };
                foreach (var re in fe.GetProperty("rel").EnumerateArray()) fh.Relics.Add((RelicKind)re.GetInt32());
                if (fe.TryGetProperty("cons", out var consEl) && consEl.ValueKind == JsonValueKind.Array)
                    foreach (var ce in consEl.EnumerateArray()) fh.Consumables.Add((HeroConsumableKind)ce.GetInt32());
                f.FallenHeroes.Add(fh);
            }
        }

        private static void WriteInt2List(Utf8JsonWriter w, string name, List<Int2> list)
        {
            w.WriteStartArray(name);
            for (int i = 0; i < list.Count; i++) { w.WriteNumberValue(list[i].X); w.WriteNumberValue(list[i].Y); }
            w.WriteEndArray();
        }

        private static void ReadInt2List(JsonElement parent, string name, List<Int2> list)
        {
            list.Clear();
            var arr = parent.GetProperty(name);
            int n = arr.GetArrayLength();
            for (int i = 0; i + 1 < n; i += 2) list.Add(new Int2(arr[i].GetInt32(), arr[i + 1].GetInt32()));
        }
    }
}
