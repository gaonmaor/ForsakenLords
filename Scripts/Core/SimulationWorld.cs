using System;
using System.Collections.Generic;

namespace ForsakenLords.Core
{
    public sealed class SimulationWorld
    {
        private static readonly string[] OfficerNames =
        {
            "Aldric", "Maren", "Garrick", "Sera", "Torin", "Lyra", "Bram", "Kael", "Vesper", "Orin", "Daria", "Halden"
        };

        public WorldMap Map { get; }
        public FactionState Player { get; } = new() { Id = FactionId.Player };
        public FactionState Enemy { get; } = new() { Id = FactionId.Enemy };

        public List<UnitEntity> Units { get; } = new();
        public List<BuildingEntity> Buildings { get; } = new();
        public List<SquadEntity> Squads { get; } = new();
        public List<ProjectileEntity> Projectiles { get; } = new();
        public List<SimEvent> Events { get; } = new();

        public MatchStatus Status { get; private set; } = MatchStatus.Playing;
        public float ElapsedTime { get; private set; }
        public float SimSpeed { get; set; } = 1.0f;

        // Alert notification for quick-snap button
        public Vec2 LastAlertPosition { get; private set; }
        public float AlertTimer { get; private set; }

        // Wave / Enemy AI state
        private float _enemyWaveTimer = 45f;
        private int _enemyWaveIndex;
        private float _enemyIncomeTimer;
        private float _fogUpdateTimer;
        private float _dutyRebalanceTimer;
        private int _nextId = 1;
        private int _nextSquadNumber = 1;
        private int _nameCursor;
        private readonly Random _rng;

        public SimulationWorld(int seed = 1337)
        {
            _rng = new Random(seed);
            Map = new WorldMap(WorldMap.DefaultWidth, WorldMap.DefaultHeight);
            Map.GenerateSkirmishMap(seed);
            SetupInitialMatch();
            RefreshPopulation();
            UpdateFogOfWar();
        }

        public List<SimEvent> DrainEvents()
        {
            var copy = new List<SimEvent>(Events);
            Events.Clear();
            return copy;
        }

        public FactionState GetFaction(FactionId id) => id == FactionId.Player ? Player : Enemy;

        public UnitEntity? GetUnit(int id)
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].Id == id) return Units[i];
            return null;
        }

        public BuildingEntity? GetBuilding(int id)
        {
            for (int i = 0; i < Buildings.Count; i++)
                if (Buildings[i].Id == id) return Buildings[i];
            return null;
        }

        public SquadEntity? GetSquad(int id)
        {
            for (int i = 0; i < Squads.Count; i++)
                if (Squads[i].Id == id) return Squads[i];
            return null;
        }

        public BuildingEntity? GetKeep(FactionId faction)
        {
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.Faction == faction && b.Type == BuildingType.Keep)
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
            Player.Timber = 180;
            Player.Ore = 200;
            Player.DesiredTimberWorkers = 2;
            Player.DesiredOreWorkers = 2;
            Player.DesiredBuilderWorkers = 1;

            Enemy.Timber = 240;
            Enemy.Ore = 260;

            // Player Keep & starter Hovel
            var pKeep = SpawnBuilding(FactionId.Player, BuildingType.Keep, Map.PlayerKeepTile, true);
            pKeep.AutoTrainPeasants = false;
            SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(Map.PlayerKeepTile.X + 4, Map.PlayerKeepTile.Y + 1), true);

            // Starter workers (4 Peasants)
            Vec2 keepPos = pKeep.Center;
            for (int i = 0; i < 4; i++)
            {
                var p = SpawnUnit(FactionId.Player, UnitType.Peasant, keepPos + new Vec2(-85f + i * 32f, 92f));
                p.AssignedDuty = i < 2 ? WorkerDuty.GatherTimber : WorkerDuty.MineOre;
            }

            // Starter combat squad ("1st Vanguard") so the player can command immediately
            var lt = SpawnUnit(FactionId.Player, UnitType.Footman, keepPos + new Vec2(125f, -72f));
            var f1 = SpawnUnit(FactionId.Player, UnitType.Footman, keepPos + new Vec2(158f, -52f));
            var f2 = SpawnUnit(FactionId.Player, UnitType.Footman, keepPos + new Vec2(142f, -106f));
            var a1 = SpawnUnit(FactionId.Player, UnitType.Archer, keepPos + new Vec2(96f, -92f));

            var vanguard = PromoteUnitInternal(lt, "1st Vanguard");
            AddUnitToSquad(f1, vanguard);
            AddUnitToSquad(f2, vanguard);
            AddUnitToSquad(a1, vanguard);
            vanguard.Order = SquadOrderType.GuardCamp;
            vanguard.ZoneCenter = keepPos + new Vec2(130f, -85f);
            vanguard.ZoneRadius = 210f;

            // Enemy Raider Keep, Barracks, Watchtowers
            var eKeep = SpawnBuilding(FactionId.Enemy, BuildingType.Keep, Map.EnemyKeepTile, true);
            SpawnBuilding(FactionId.Enemy, BuildingType.Barracks, new Int2(Map.EnemyKeepTile.X - 4, Map.EnemyKeepTile.Y + 1), true);
            SpawnBuilding(FactionId.Enemy, BuildingType.Watchtower, new Int2(Map.EnemyKeepTile.X - 3, Map.EnemyKeepTile.Y + 4), true);
            SpawnBuilding(FactionId.Enemy, BuildingType.Watchtower, new Int2(Map.EnemyKeepTile.X + 2, Map.EnemyKeepTile.Y + 4), true);

            for (int i = 0; i < 3; i++)
                SpawnUnit(FactionId.Enemy, UnitType.Peasant, eKeep.Center + new Vec2(-65f + i * 36f, 95f));

            SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-120f, 120f));
            SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-80f, 150f));
            SpawnUnit(FactionId.Enemy, UnitType.Archer, eKeep.Center + new Vec2(-40f, 125f));

            // Neutral raider camps guarding expansion Ore Veins
            foreach (var campTile in Map.NeutralCampTiles)
            {
                Vec2 campPos = Map.TileToWorldCenter(campTile.X, campTile.Y);
                SpawnUnit(FactionId.Neutral, UnitType.Footman, campPos + new Vec2(-22f, 10f));
                SpawnUnit(FactionId.Neutral, UnitType.Footman, campPos + new Vec2(24f, -12f));
                SpawnUnit(FactionId.Neutral, UnitType.Archer, campPos + new Vec2(4f, 26f));
            }
        }

        private string NextOfficerName()
        {
            string name = OfficerNames[_nameCursor % OfficerNames.Length];
            _nameCursor++;
            return name;
        }

        public UnitEntity SpawnUnit(FactionId faction, UnitType type, Vec2 pos)
        {
            UnitSpec spec = GameCatalog.GetUnit(type);
            Int2 tile = Map.WorldToTile(pos);
            if (!Map.IsWalkable(tile.X, tile.Y))
                tile = Map.FindNearestWalkableTile(tile.X, tile.Y, 6);
            Vec2 safePos = Map.TileToWorldCenter(tile.X, tile.Y) + new Vec2((float)(_rng.NextDouble() - 0.5) * 14f, (float)(_rng.NextDouble() - 0.5) * 14f);

            var unit = new UnitEntity
            {
                Id = _nextId++,
                Faction = faction,
                Type = type,
                Position = safePos,
                LastProgressPos = safePos,
                MoveGoal = safePos,
                Hp = spec.MaxHp,
                MaxHp = spec.MaxHp,
                Armor = spec.Armor,
                AttackDamage = spec.AttackDamage,
                AnimPhase = (float)(_rng.NextDouble() * MathF.PI * 2f)
            };
            Units.Add(unit);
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

            var b = new BuildingEntity
            {
                Id = _nextId++,
                Faction = faction,
                Type = type,
                TileOrigin = tileOrigin,
                WidthTiles = spec.WidthTiles,
                HeightTiles = spec.HeightTiles,
                Center = center,
                MaxHp = spec.MaxHp,
                Hp = constructed ? spec.MaxHp : Math.Max(40f, spec.MaxHp * 0.2f),
                IsConstructed = constructed,
                BuildProgress = constructed ? spec.BuildTime : 0f,
                RallyPoint = new Vec2(
                    Math.Clamp(center.X + rallyOffsetX, 96f, Map.WorldWidth - 96f),
                    Math.Clamp(center.Y + rallyOffsetY, 96f, Map.WorldHeight - 96f)
                )
            };
            Buildings.Add(b);
            Map.SetBuildingOccupancy(b.Id, tileOrigin.X, tileOrigin.Y, spec.WidthTiles, spec.HeightTiles);
            return b;
        }

        public void RefreshPopulation()
        {
            int pUsed = 0, pCap = 0;
            int eUsed = 0, eCap = 0;

            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive) continue;
                if (u.Faction == FactionId.Player) pUsed++;
                else if (u.Faction == FactionId.Enemy) eUsed++;
            }

            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Faction == FactionId.Player)
                {
                    pUsed += b.TrainQueue.Count;
                    if (b.IsConstructed) pCap += b.Spec.PopBonus;
                }
                else if (b.Faction == FactionId.Enemy)
                {
                    eUsed += b.TrainQueue.Count;
                    if (b.IsConstructed) eCap += b.Spec.PopBonus;
                }
            }

            Player.PopUsed = pUsed;
            Player.PopCap = Math.Max(6, pCap);
            Enemy.PopUsed = eUsed;
            Enemy.PopCap = Math.Max(10, eCap);
        }

        // ---- PLAYER COMMAND API ----

        public bool PlaceBuilding(FactionId faction, BuildingType type, Int2 tileOrigin, out BuildingEntity? created)
        {
            created = null;
            BuildingSpec spec = GameCatalog.GetBuilding(type);
            FactionState fs = GetFaction(faction);
            if (fs.Timber < spec.CostTimber || fs.Ore < spec.CostOre) return false;
            if (!Map.CanPlaceBuilding(type, tileOrigin.X, tileOrigin.Y)) return false;

            fs.Timber -= spec.CostTimber;
            fs.Ore -= spec.CostOre;
            created = SpawnBuilding(faction, type, tileOrigin, false);
            RefreshPopulation();

            // Immediately pull one idle/available worker to start building
            var builder = FindAvailableWorker(faction, created.Center, preferBuilders: true);
            if (builder != null)
            {
                builder.TargetBuildingId = created.Id;
                builder.State = UnitState.Building;
                AssignPath(builder, NearestPointAroundBuilding(created, builder.Position));
            }
            return true;
        }

        public bool QueuePeasant(int keepId)
        {
            var keep = GetBuilding(keepId);
            if (keep == null || !keep.IsAlive || !keep.IsConstructed || keep.Type != BuildingType.Keep)
                return false;
            return TryEnqueuePeasant(keep);
        }

        public bool QueuePeasantAtAnyKeep(FactionId faction)
        {
            var keep = GetKeep(faction);
            return keep != null && TryEnqueuePeasant(keep);
        }

        private bool TryEnqueuePeasant(BuildingEntity keep)
        {
            RefreshPopulation();
            FactionState fs = GetFaction(keep.Faction);
            if (keep.TrainQueue.Count >= GameCatalog.MaxKeepQueue) return false;
            if (fs.PopUsed >= fs.PopCap) return false;
            if (fs.Ore < GameCatalog.Peasant.TrainCostOre) return false;

            fs.Ore -= GameCatalog.Peasant.TrainCostOre;
            keep.TrainQueue.Add(UnitType.Peasant);
            if (keep.TrainQueue.Count == 1)
            {
                keep.CurrentTrainTotal = GameCatalog.Peasant.TrainTime;
                keep.CurrentTrainTimer = GameCatalog.Peasant.TrainTime;
            }
            RefreshPopulation();
            return true;
        }

        public bool ToggleAutoTrain(int keepId)
        {
            var keep = GetBuilding(keepId);
            if (keep == null || keep.Type != BuildingType.Keep) return false;
            keep.AutoTrainPeasants = !keep.AutoTrainPeasants;
            return keep.AutoTrainPeasants;
        }

        public bool OrderEvolveUnit(int buildingId)
        {
            var b = GetBuilding(buildingId);
            if (b == null || !b.IsAlive || !b.IsConstructed || !b.Spec.EvolvesTo.HasValue)
                return false;

            UnitType targetType = b.Spec.EvolvesTo.Value;
            UnitSpec targetSpec = GameCatalog.GetUnit(targetType);
            FactionState fs = GetFaction(b.Faction);
            if (fs.Ore < targetSpec.TrainCostOre || fs.Timber < targetSpec.TrainCostTimber)
                return false;

            var worker = FindAvailableWorker(b.Faction, b.Center, preferBuilders: false);
            if (worker == null) return false;

            fs.Ore -= targetSpec.TrainCostOre;
            fs.Timber -= targetSpec.TrainCostTimber;

            worker.CarriedAmount = 0;
            worker.TargetTile = null;
            worker.TargetBuildingId = b.Id;
            worker.TrainingBuildingId = b.Id;
            worker.TrainingTargetType = targetType;
            worker.TrainingTotalTime = targetSpec.TrainTime;
            worker.TrainingTimer = targetSpec.TrainTime;
            worker.State = UnitState.EnteringTraining;
            b.ActiveTraineeIds.Add(worker.Id);
            AssignPath(worker, NearestPointAroundBuilding(b, worker.Position));
            return true;
        }

        public bool OrderEvolveByBuildingType(FactionId faction, BuildingType buildingType)
        {
            BuildingEntity? best = null;
            int minQueue = int.MaxValue;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.IsConstructed && b.Faction == faction && b.Type == buildingType)
                {
                    if (b.ActiveTraineeIds.Count < minQueue)
                    {
                        minQueue = b.ActiveTraineeIds.Count;
                        best = b;
                    }
                }
            }
            return best != null && OrderEvolveUnit(best.Id);
        }

        public bool PromoteToLieutenant(int unitId, out SquadEntity? squad)
        {
            squad = null;
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || !u.IsCombatUnit || u.IsLieutenant) return false;

            FactionState fs = GetFaction(u.Faction);
            if (fs.Ore < GameCatalog.LieutenantPromoteCostOre) return false;
            fs.Ore -= GameCatalog.LieutenantPromoteCostOre;

            // Remove from old squad if any
            RemoveUnitFromSquad(u);
            squad = PromoteUnitInternal(u);
            Events.Add(new SimEvent(SimEventKind.Promoted, u.Position, u.Faction, 0f, $"{u.DisplayName}"));
            return true;
        }

        private SquadEntity PromoteUnitInternal(UnitEntity u, string? customSquadName = null)
        {
            u.Rank = OfficerRank.Lieutenant;
            if (string.IsNullOrEmpty(u.Name)) u.Name = NextOfficerName();
            float hpPct = u.HpRatio;
            u.MaxHp *= GameCatalog.LieutenantHpMult;
            u.Hp = u.MaxHp * Math.Max(0.75f, hpPct);
            u.AttackDamage *= GameCatalog.LieutenantDamageMult;

            var squad = new SquadEntity
            {
                Id = _nextId++,
                Faction = u.Faction,
                Name = customSquadName ?? $"{_nextSquadNumber.ToString()} Squad",
                LieutenantUnitId = u.Id,
                Order = SquadOrderType.GuardCamp,
                ZoneCenter = GetKeep(u.Faction)?.Center ?? u.Position,
                ZoneRadius = 220f,
                ColorIndex = (_nextSquadNumber - 1) % 4
            };
            _nextSquadNumber++;
            Squads.Add(squad);
            u.SquadId = squad.Id;
            return squad;
        }

        public bool IssueSquadOrder(int squadId, SquadOrderType order, Vec2 zoneCenter, float zoneRadius = 220f)
        {
            var squad = GetSquad(squadId);
            if (squad == null) return false;

            squad.Order = order;
            squad.ZoneRadius = Math.Clamp(zoneRadius, 120f, 380f);
            squad.IsRetreating = false;

            if (order == SquadOrderType.GuardCamp)
            {
                var keep = GetKeep(squad.Faction);
                squad.ZoneCenter = keep?.Center ?? zoneCenter;
            }
            else
            {
                squad.ZoneCenter = new Vec2(
                    Math.Clamp(zoneCenter.X, 96f, Map.WorldWidth - 96f),
                    Math.Clamp(zoneCenter.Y, 96f, Map.WorldHeight - 96f)
                );
            }

            Events.Add(new SimEvent(SimEventKind.SquadOrder, squad.ZoneCenter, squad.Faction, 0f, $"{squad.Name}: {order}"));
            return true;
        }

        public int RecruitNearestToSquad(int squadId, int maxToRecruit = 2)
        {
            var squad = GetSquad(squadId);
            if (squad == null) return 0;
            var lt = GetUnit(squad.LieutenantUnitId);
            Vec2 anchor = lt?.Position ?? squad.ZoneCenter;
            int added = 0;

            while (squad.MemberIds.Count < GameCatalog.MaxSquadMembers && added < maxToRecruit)
            {
                UnitEntity? best = null;
                float bestDistSq = float.MaxValue;
                for (int i = 0; i < Units.Count; i++)
                {
                    var u = Units[i];
                    if (!u.IsAlive || u.Faction != squad.Faction || !u.IsCombatUnit || u.IsLieutenant || u.SquadId >= 0)
                        continue;
                    float d2 = Vec2.DistanceSquared(anchor, u.Position);
                    if (d2 < bestDistSq)
                    {
                        bestDistSq = d2;
                        best = u;
                    }
                }
                if (best == null) break;
                AddUnitToSquad(best, squad);
                added++;
            }
            return added;
        }

        public bool JoinNearestSquad(int unitId)
        {
            var u = GetUnit(unitId);
            if (u == null || !u.IsAlive || !u.IsCombatUnit || u.IsLieutenant) return false;
            SquadEntity? best = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < Squads.Count; i++)
            {
                var sq = Squads[i];
                if (sq.Faction != u.Faction || sq.MemberIds.Count >= GameCatalog.MaxSquadMembers) continue;
                var lt = GetUnit(sq.LieutenantUnitId);
                Vec2 anchor = lt?.Position ?? sq.ZoneCenter;
                float d2 = Vec2.DistanceSquared(u.Position, anchor);
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    best = sq;
                }
            }
            if (best == null) return false;
            AddUnitToSquad(u, best);
            return true;
        }

        public void ToggleSquadAutoRecruit(int squadId)
        {
            var squad = GetSquad(squadId);
            if (squad != null) squad.AutoRecruit = !squad.AutoRecruit;
        }

        public void AdjustDutyTarget(FactionId faction, WorkerDuty duty, int delta)
        {
            var fs = GetFaction(faction);
            switch (duty)
            {
                case WorkerDuty.GatherTimber:
                    fs.DesiredTimberWorkers = Math.Clamp(fs.DesiredTimberWorkers + delta, 0, 12);
                    break;
                case WorkerDuty.MineOre:
                    fs.DesiredOreWorkers = Math.Clamp(fs.DesiredOreWorkers + delta, 0, 12);
                    break;
                case WorkerDuty.BuildAndRepair:
                    fs.DesiredBuilderWorkers = Math.Clamp(fs.DesiredBuilderWorkers + delta, 0, 6);
                    break;
            }
            RebalanceWorkerDuties(faction);
        }

        public void AssignWorkersToResourceTile(FactionId faction, Int2 tile)
        {
            TileKind kind = Map.GetTile(tile.X, tile.Y);
            if (kind != TileKind.Forest && kind != TileKind.OreVein) return;
            WorkerDuty duty = kind == TileKind.Forest ? WorkerDuty.GatherTimber : WorkerDuty.MineOre;
            Vec2 tilePos = Map.TileToWorldCenter(tile.X, tile.Y);

            int assigned = 0;
            for (int i = 0; i < Units.Count && assigned < 2; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.Faction != faction || !u.IsWorker) continue;
                if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) continue;
                if (u.AssignedDuty == duty || u.State == UnitState.Idle)
                {
                    u.AssignedDuty = duty;
                    u.TargetTile = tile;
                    u.State = UnitState.Gathering;
                    AssignPath(u, NearestAdjacentWalkable(tile));
                    assigned++;
                }
            }
        }

        private void AddUnitToSquad(UnitEntity u, SquadEntity squad)
        {
            RemoveUnitFromSquad(u);
            if (!squad.MemberIds.Contains(u.Id))
                squad.MemberIds.Add(u.Id);
            u.SquadId = squad.Id;
        }

        private void RemoveUnitFromSquad(UnitEntity u)
        {
            if (u.SquadId < 0) return;
            var old = GetSquad(u.SquadId);
            old?.MemberIds.Remove(u.Id);
            u.SquadId = -1;
        }

        // ---- MAIN SIMULATION STEP ----

        public void Step(float rawDt)
        {
            if (Status != MatchStatus.Playing || rawDt <= 0f) return;
            float dt = Math.Min(rawDt, 0.1f) * Math.Max(0f, SimSpeed);
            if (dt <= 0f) return;

            ElapsedTime += dt;
            if (AlertTimer > 0f) AlertTimer = Math.Max(0f, AlertTimer - dt);

            UpdateAuras();
            UpdateBuildings(dt);

            _dutyRebalanceTimer -= dt;
            if (_dutyRebalanceTimer <= 0f)
            {
                _dutyRebalanceTimer = 1.25f;
                RebalanceWorkerDuties(FactionId.Player);
            }

            UpdateSquads(dt);
            UpdateUnits(dt);
            ApplySoftSeparation(dt);
            UpdateProjectiles(dt);
            UpdateEnemyWaves(dt);
            CleanupDeadEntities();
            RefreshPopulation();

            _fogUpdateTimer -= dt;
            if (_fogUpdateTimer <= 0f)
            {
                _fogUpdateTimer = 0.2f;
                UpdateFogOfWar();
            }

            CheckVictoryDefeat();
        }

        private void UpdateAuras()
        {
            for (int i = 0; i < Units.Count; i++)
                Units[i].HasLieutenantAura = false;

            for (int i = 0; i < Squads.Count; i++)
            {
                var sq = Squads[i];
                var lt = GetUnit(sq.LieutenantUnitId);
                if (lt == null || !lt.IsAlive) continue;
                float r2 = GameCatalog.LieutenantAuraRadius * GameCatalog.LieutenantAuraRadius;
                for (int j = 0; j < sq.MemberIds.Count; j++)
                {
                    var m = GetUnit(sq.MemberIds[j]);
                    if (m != null && m.IsAlive && Vec2.DistanceSquared(lt.Position, m.Position) <= r2)
                        m.HasLieutenantAura = true;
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
                if (!b.IsConstructed) continue;

                // Keep Peasant queued training + optional Auto-Train toggle
                if (b.Type == BuildingType.Keep)
                {
                    if (b.TrainQueue.Count > 0)
                    {
                        b.CurrentTrainTimer -= dt;
                        if (b.CurrentTrainTimer <= 0f)
                        {
                            UnitType trained = b.TrainQueue[0];
                            b.TrainQueue.RemoveAt(0);
                            var u = SpawnUnit(b.Faction, trained, b.RallyPoint);
                            u.AssignedDuty = WorkerDuty.Auto;
                            Events.Add(new SimEvent(SimEventKind.UnitTrained, u.Position, b.Faction, 0f, $"{u.Spec.Name} ready"));

                            if (b.TrainQueue.Count > 0)
                            {
                                b.CurrentTrainTotal = GameCatalog.GetUnit(b.TrainQueue[0]).TrainTime;
                                b.CurrentTrainTimer = b.CurrentTrainTotal;
                            }
                            else
                            {
                                b.CurrentTrainTotal = 0f;
                                b.CurrentTrainTimer = 0f;
                            }
                            RefreshPopulation();
                        }
                    }
                    else if (b.AutoTrainPeasants && b.Faction == FactionId.Player)
                    {
                        int workerCount = CountWorkers(b.Faction);
                        if (workerCount < b.AutoTrainTarget)
                            TryEnqueuePeasant(b);
                    }
                }

                // Watchtower combat
                if (b.Spec.AttackDamage > 0f)
                {
                    b.AttackCooldownTimer = Math.Max(0f, b.AttackCooldownTimer - dt);
                    if (b.AttackCooldownTimer <= 0f)
                    {
                        var target = FindNearestHostileUnit(b.Faction, b.Center, b.Spec.AttackRange);
                        if (target != null)
                        {
                            b.AttackCooldownTimer = b.Spec.AttackCooldown;
                            SpawnProjectile(ProjectileKind.TowerBolt, b.Faction, b.Center + new Vec2(0f, -24f), target.Id, -1, target.Position, 420f, b.Spec.AttackDamage);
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

                // Clean dead members
                for (int m = sq.MemberIds.Count - 1; m >= 0; m--)
                {
                    var member = GetUnit(sq.MemberIds[m]);
                    if (member == null || !member.IsAlive)
                        sq.MemberIds.RemoveAt(m);
                }

                // If lieutenant died, field-promote oldest surviving member or disband
                if (lt == null || !lt.IsAlive)
                {
                    if (sq.MemberIds.Count > 0)
                    {
                        var successor = GetUnit(sq.MemberIds[0]);
                        if (successor != null && successor.IsAlive)
                        {
                            sq.MemberIds.RemoveAt(0);
                            successor.Rank = OfficerRank.Lieutenant;
                            if (string.IsNullOrEmpty(successor.Name)) successor.Name = NextOfficerName();
                            successor.MaxHp *= 1.15f;
                            successor.Hp = Math.Min(successor.MaxHp, successor.Hp * 1.15f);
                            sq.LieutenantUnitId = successor.Id;
                            lt = successor;
                        }
                    }
                    else
                    {
                        Squads.RemoveAt(i);
                        continue;
                    }
                }

                if (sq.Order == SquadOrderType.GuardCamp)
                {
                    var keep = GetKeep(sq.Faction);
                    if (keep != null) sq.ZoneCenter = keep.Center;
                }

                // Auto-recruit unassigned soldiers if space
                if (sq.AutoRecruit && sq.MemberIds.Count < GameCatalog.MaxSquadMembers && lt != null)
                {
                    for (int uIdx = 0; uIdx < Units.Count && sq.MemberIds.Count < GameCatalog.MaxSquadMembers; uIdx++)
                    {
                        var cand = Units[uIdx];
                        if (!cand.IsAlive || cand.Faction != sq.Faction || !cand.IsCombatUnit || cand.IsLieutenant || cand.SquadId >= 0)
                            continue;
                        AddUnitToSquad(cand, sq);
                    }
                }

                // Tactical retreat threshold based on squad average HP
                float hpSum = lt != null ? lt.HpRatio : 1f;
                int count = lt != null ? 1 : 0;
                for (int m = 0; m < sq.MemberIds.Count; m++)
                {
                    var member = GetUnit(sq.MemberIds[m]);
                    if (member != null && member.IsAlive)
                    {
                        hpSum += member.HpRatio;
                        count++;
                    }
                }
                float avgHp = count > 0 ? hpSum / count : 1f;
                var homeKeep = GetKeep(sq.Faction);
                if (homeKeep != null && sq.Order != SquadOrderType.GuardCamp)
                {
                    if (!sq.IsRetreating && avgHp < 0.30f) sq.IsRetreating = true;
                    else if (sq.IsRetreating && avgHp > 0.68f) sq.IsRetreating = false;
                }
                else
                {
                    sq.IsRetreating = false;
                }

                // Slowly rotate patrol angle for HuntArea
                if (sq.Order == SquadOrderType.HuntArea)
                    sq.PatrolAngle += dt * 0.38f;
            }
        }

        private void UpdateUnits(float dt)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive) continue;

                u.AnimPhase += dt * (u.Velocity.Length() > 5f ? 9.5f : 2.5f);
                if (u.AttackCooldownTimer > 0f) u.AttackCooldownTimer = Math.Max(0f, u.AttackCooldownTimer - dt);
                if (u.HealCooldownTimer > 0f) u.HealCooldownTimer = Math.Max(0f, u.HealCooldownTimer - dt);
                if (u.HitFlashTimer > 0f) u.HitFlashTimer = Math.Max(0f, u.HitFlashTimer - dt);
                if (u.HealFlashTimer > 0f) u.HealFlashTimer = Math.Max(0f, u.HealFlashTimer - dt);
                if (u.AttackAnimTimer > 0f) u.AttackAnimTimer = Math.Max(0f, u.AttackAnimTimer - dt);
                if (u.RepathTimer > 0f) u.RepathTimer = Math.Max(0f, u.RepathTimer - dt);
                if (u.FleeTimer > 0f) u.FleeTimer = Math.Max(0f, u.FleeTimer - dt);

                // Passive camp healing near friendly Keep
                var homeKeep = GetKeep(u.Faction);
                if (homeKeep != null && Vec2.DistanceSquared(u.Position, homeKeep.Center) <= 220f * 220f && u.Hp < u.MaxHp)
                    u.Hp = Math.Min(u.MaxHp, u.Hp + dt * 4.5f);

                if (u.IsWorker)
                    UpdateWorker(u, dt);
                else
                    UpdateCombatUnit(u, dt);
            }
        }

        private void UpdateWorker(UnitEntity u, float dt)
        {
            // Entering training building
            if (u.State == UnitState.EnteringTraining)
            {
                var b = GetBuilding(u.TrainingBuildingId);
                if (b == null || !b.IsAlive)
                {
                    u.State = UnitState.Idle;
                    u.TrainingBuildingId = -1;
                    u.TrainingTargetType = null;
                    return;
                }

                Vec2 entry = NearestPointAroundBuilding(b, u.Position);
                if (Vec2.Distance(u.Position, b.Center) <= Math.Max(b.WidthTiles, b.HeightTiles) * WorldMap.TileSize * 0.55f + 48f)
                {
                    u.State = UnitState.TrainingInside;
                    u.Velocity = Vec2.Zero;
                    u.Path.Clear();
                }
                else
                {
                    MoveAlongPath(u, entry, dt);
                }
                return;
            }

            // Inside training building evolving (Battle Realms style)
            if (u.State == UnitState.TrainingInside)
            {
                var b = GetBuilding(u.TrainingBuildingId);
                if (b == null || !b.IsAlive || !u.TrainingTargetType.HasValue)
                {
                    u.State = UnitState.Idle;
                    u.TrainingBuildingId = -1;
                    u.TrainingTargetType = null;
                    return;
                }

                u.TrainingTimer -= dt;
                if (u.TrainingTimer <= 0f)
                {
                    UnitType evolved = u.TrainingTargetType.Value;
                    UnitSpec spec = GameCatalog.GetUnit(evolved);
                    b.ActiveTraineeIds.Remove(u.Id);
                    u.Type = evolved;
                    u.MaxHp = spec.MaxHp;
                    u.Hp = spec.MaxHp;
                    u.Armor = spec.Armor;
                    u.AttackDamage = spec.AttackDamage;
                    u.AssignedDuty = WorkerDuty.Auto;
                    u.TrainingBuildingId = -1;
                    u.TrainingTargetType = null;
                    u.TrainingTimer = 0f;
                    u.TrainingTotalTime = 0f;
                    Int2 rallyTile = Map.WorldToTile(b.RallyPoint);
                    if (!Map.IsWalkable(rallyTile.X, rallyTile.Y))
                        rallyTile = Map.FindNearestWalkableTile(rallyTile.X, rallyTile.Y, 6);
                    u.Position = Map.TileToWorldCenter(rallyTile.X, rallyTile.Y);
                    u.LastProgressPos = u.Position;
                    u.State = UnitState.Idle;

                    Events.Add(new SimEvent(SimEventKind.UnitEvolved, u.Position, u.Faction, 0f, $"Evolved: {spec.Name}"));

                    // Auto-join a squad with AutoRecruit
                    if (u.Faction == FactionId.Player)
                        TryAutoJoinSquad(u);
                }
                return;
            }

            // Enemy peasants stay near their base unless gathering
            if (u.FleeTimer > 0f)
            {
                var keep = GetKeep(u.Faction);
                if (keep != null)
                {
                    u.State = UnitState.Retreating;
                    MoveAlongPath(u, NearestPointAroundBuilding(keep, u.Position), dt);
                }
                return;
            }

            // Returning resource to Keep / Lumber Mill
            if (u.State == UnitState.ReturningResource && u.CarriedAmount > 0)
            {
                var dropOff = FindNearestDropOff(u.Faction, u.Position);
                if (dropOff == null) { u.State = UnitState.Idle; return; }

                Vec2 dropPt = NearestPointAroundBuilding(dropOff, u.Position);
                if (Vec2.Distance(u.Position, dropOff.Center) <= Math.Max(dropOff.WidthTiles, dropOff.HeightTiles) * WorldMap.TileSize * 0.55f + 48f)
                {
                    FactionState fs = GetFaction(u.Faction);
                    if (u.CarriedResourceKind == TileKind.Forest)
                        fs.Timber += u.CarriedAmount;
                    else
                        fs.Ore += u.CarriedAmount;

                    Events.Add(new SimEvent(SimEventKind.ResourceDeposit, dropOff.Center, u.Faction, u.CarriedAmount,
                        u.CarriedResourceKind == TileKind.Forest ? $"+{u.CarriedAmount}T" : $"+{u.CarriedAmount}O"));

                    u.CarriedAmount = 0;
                    u.State = UnitState.Gathering;
                    if (!u.TargetTile.HasValue || Map.GetResource(u.TargetTile.Value.X, u.TargetTile.Value.Y) <= 0)
                        u.TargetTile = Map.FindNearestResourceTile(u.Position, u.CarriedResourceKind);
                    if (u.TargetTile.HasValue)
                        AssignPath(u, NearestAdjacentWalkable(u.TargetTile.Value));
                }
                else
                {
                    MoveAlongPath(u, dropPt, dt);
                }
                return;
            }

            // Building / repairing
            if (u.AssignedDuty == WorkerDuty.BuildAndRepair || u.State == UnitState.Building)
            {
                var buildTarget = GetBuilding(u.TargetBuildingId);
                if (buildTarget == null || !buildTarget.IsAlive || (buildTarget.IsConstructed && buildTarget.Hp >= buildTarget.MaxHp))
                {
                    buildTarget = FindBuildingNeedingWork(u.Faction, u.Position);
                    u.TargetBuildingId = buildTarget?.Id ?? -1;
                }

                if (buildTarget != null)
                {
                    u.State = UnitState.Building;
                    Vec2 workPt = NearestPointAroundBuilding(buildTarget, u.Position);
                    if (Vec2.Distance(u.Position, buildTarget.Center) <= Math.Max(buildTarget.WidthTiles, buildTarget.HeightTiles) * WorldMap.TileSize * 0.55f + 48f)
                    {
                        u.Velocity = Vec2.Zero;
                        if (!buildTarget.IsConstructed)
                        {
                            buildTarget.BuildProgress += dt;
                            buildTarget.Hp = Math.Min(buildTarget.MaxHp, buildTarget.Hp + (buildTarget.MaxHp * 0.8f / buildTarget.Spec.BuildTime) * dt);
                            if (buildTarget.BuildProgress >= buildTarget.Spec.BuildTime)
                            {
                                buildTarget.IsConstructed = true;
                                buildTarget.BuildProgress = buildTarget.Spec.BuildTime;
                                buildTarget.Hp = buildTarget.MaxHp;
                                RefreshPopulation();
                                Events.Add(new SimEvent(SimEventKind.BuildingComplete, buildTarget.Center, buildTarget.Faction, 0f, $"{buildTarget.Spec.Name} Built!"));
                            }
                        }
                        else if (buildTarget.Hp < buildTarget.MaxHp)
                        {
                            buildTarget.Hp = Math.Min(buildTarget.MaxHp, buildTarget.Hp + dt * 28f);
                        }
                    }
                    else
                    {
                        MoveAlongPath(u, workPt, dt);
                    }
                    return;
                }
            }

            // Gathering Timber or Ore
            TileKind desiredKind = u.AssignedDuty switch
            {
                WorkerDuty.GatherTimber => TileKind.Forest,
                WorkerDuty.MineOre => TileKind.OreVein,
                _ => TileKind.Forest
            };

            if (!u.TargetTile.HasValue || Map.GetTile(u.TargetTile.Value.X, u.TargetTile.Value.Y) != desiredKind || Map.GetResource(u.TargetTile.Value.X, u.TargetTile.Value.Y) <= 0)
            {
                u.TargetTile = Map.FindNearestResourceTile(u.Position, desiredKind);
                if (!u.TargetTile.HasValue)
                {
                    TileKind fallback = desiredKind == TileKind.Forest ? TileKind.OreVein : TileKind.Forest;
                    u.TargetTile = Map.FindNearestResourceTile(u.Position, fallback);
                    if (u.TargetTile.HasValue) desiredKind = fallback;
                }
                if (u.TargetTile.HasValue)
                    AssignPath(u, NearestAdjacentWalkable(u.TargetTile.Value));
            }

            if (u.TargetTile.HasValue)
            {
                u.State = UnitState.Gathering;
                Vec2 resPos = Map.TileToWorldCenter(u.TargetTile.Value.X, u.TargetTile.Value.Y);
                if (Vec2.Distance(u.Position, resPos) <= WorldMap.TileSize * 1.55f)
                {
                    u.Velocity = Vec2.Zero;
                    u.FacingAngle = MathF.Atan2(resPos.Y - u.Position.Y, resPos.X - u.Position.X);
                    float speedBonus = HasLumberMill(u.Faction) && desiredKind == TileKind.Forest ? 1.25f : 1.0f;
                    u.GatherProgress += dt * speedBonus;

                    float gatherTime = desiredKind == TileKind.Forest ? 1.65f : 1.95f;
                    if (u.GatherProgress >= gatherTime)
                    {
                        u.GatherProgress = 0f;
                        u.AttackAnimTimer = 0.24f;
                        int carryCap = desiredKind == TileKind.Forest ? u.Spec.TimberCarry : u.Spec.OreCarry;
                        int harvested = Map.HarvestTile(u.TargetTile.Value.X, u.TargetTile.Value.Y, carryCap);
                        if (harvested > 0)
                        {
                            u.CarriedResourceKind = desiredKind;
                            u.CarriedAmount = harvested;
                            u.State = UnitState.ReturningResource;
                            var drop = FindNearestDropOff(u.Faction, u.Position);
                            if (drop != null)
                                AssignPath(u, NearestPointAroundBuilding(drop, u.Position));
                        }
                        else
                        {
                            u.TargetTile = null;
                        }
                    }
                }
                else
                {
                    MoveAlongPath(u, NearestAdjacentWalkable(u.TargetTile.Value), dt);
                }
            }
            else
            {
                u.State = UnitState.Idle;
                u.Velocity = Vec2.Zero;
            }
        }

        private void UpdateCombatUnit(UnitEntity u, float dt)
        {
            SquadEntity? squad = u.SquadId >= 0 ? GetSquad(u.SquadId) : null;

            // Neutral camp defenders leash tightly around their home camp
            if (u.Faction == FactionId.Neutral)
            {
                var enemy = FindNearestHostileUnit(u.Faction, u.Position, 210f);
                if (enemy != null)
                    ExecuteCombatAgainstUnit(u, enemy, dt);
                else
                {
                    u.State = UnitState.Idle;
                    u.Velocity = Vec2.Zero;
                }
                return;
            }

            // Enemy units obey simple skirmish AI
            if (u.Faction == FactionId.Enemy)
            {
                var targetUnit = FindNearestHostileUnit(u.Faction, u.Position, 280f);
                if (targetUnit != null)
                {
                    ExecuteCombatAgainstUnit(u, targetUnit, dt);
                    return;
                }
                var targetBld = FindNearestHostileBuilding(u.Faction, u.Position, 340f);
                if (targetBld != null)
                {
                    ExecuteCombatAgainstBuilding(u, targetBld, dt);
                    return;
                }
                if (u.MoveGoal != Vec2.Zero && Vec2.Distance(u.Position, u.MoveGoal) > 65f)
                {
                    u.State = UnitState.Moving;
                    MoveAlongPath(u, u.MoveGoal, dt);
                }
                else
                {
                    u.State = UnitState.Idle;
                    u.Velocity = Vec2.Zero;
                }
                return;
            }

            // Player squad tactical retreat
            if (squad != null && squad.IsRetreating)
            {
                var keep = GetKeep(u.Faction);
                if (keep != null)
                {
                    u.State = UnitState.Retreating;
                    // Acolytes still heal teammates while retreating
                    if (u.CanHeal && TryHealAlly(u)) return;
                    MoveAlongPath(u, keep.Center + new Vec2(95f, -55f), dt);
                    return;
                }
            }

            // Solo severely wounded unit briefly backs toward Keep
            if (squad == null && u.HpRatio < 0.22f)
            {
                var keep = GetKeep(u.Faction);
                if (keep != null && Vec2.Distance(u.Position, keep.Center) > 150f)
                {
                    u.State = UnitState.Retreating;
                    MoveAlongPath(u, keep.Center + new Vec2(75f, -45f), dt);
                    return;
                }
            }

            // Acolyte priority: heal wounded allies within HealRange
            if (u.CanHeal && TryHealAlly(u))
                return;

            // Compute squad anchor & leash parameters
            Vec2 anchor = squad?.ZoneCenter ?? u.Position;
            float leashRadius = squad != null ? squad.ZoneRadius + 100f : 280f;
            float aggroRadius = squad?.Order switch
            {
                SquadOrderType.GuardCamp => 300f,
                SquadOrderType.HoldZone => squad.ZoneRadius + 75f,
                SquadOrderType.HuntArea => squad.ZoneRadius + 115f,
                SquadOrderType.AttackTarget => 420f,
                _ => 240f
            };

            if (squad != null && squad.Order == SquadOrderType.HuntArea)
            {
                float pr = Math.Max(70f, squad.ZoneRadius * 0.58f);
                anchor = squad.ZoneCenter + new Vec2(MathF.Cos(squad.PatrolAngle) * pr, MathF.Sin(squad.PatrolAngle) * pr);
            }

            // Acquire hostile target
            UnitEntity? hostile = FindNearestHostileUnit(u.Faction, squad != null ? squad.ZoneCenter : u.Position, aggroRadius);
            if (hostile == null && squad != null && squad.Order != SquadOrderType.HoldZone)
                hostile = FindNearestHostileUnit(u.Faction, u.Position, 260f);

            if (hostile != null && Vec2.Distance(hostile.Position, squad?.ZoneCenter ?? u.Position) <= leashRadius + 140f)
            {
                ExecuteCombatAgainstUnit(u, hostile, dt);
                return;
            }

            // Attack enemy buildings if on AttackTarget or HuntArea
            if (squad != null && (squad.Order == SquadOrderType.AttackTarget || squad.Order == SquadOrderType.HuntArea))
            {
                var hostileBld = FindNearestHostileBuilding(u.Faction, u.Position, 340f);
                if (hostileBld != null)
                {
                    ExecuteCombatAgainstBuilding(u, hostileBld, dt);
                    return;
                }
            }

            // Move into formation slot (melee forward, ranged/Acolytes behind)
            Vec2 slot = squad != null ? ComputeFormationSlot(u, squad, anchor) : anchor;
            if (Vec2.Distance(u.Position, slot) > 26f)
            {
                u.State = UnitState.Moving;
                MoveAlongPath(u, slot, dt);
            }
            else
            {
                u.State = UnitState.Idle;
                u.Velocity = Vec2.Zero;
            }
        }

        private Vec2 ComputeFormationSlot(UnitEntity u, SquadEntity squad, Vec2 anchor)
        {
            // Determine forward vector facing enemy Keep
            var enemyKeep = GetKeep(FactionId.Enemy);
            Vec2 towardEnemy = enemyKeep != null
                ? (enemyKeep.Center - anchor).Normalized()
                : new Vec2(0.707f, -0.707f);
            if (towardEnemy.LengthSquared() < 0.01f) towardEnemy = new Vec2(1f, 0f);
            Vec2 right = new(-towardEnemy.Y, towardEnemy.X);

            if (u.Id == squad.LieutenantUnitId)
                return anchor + towardEnemy * 8f;

            int idx = squad.MemberIds.IndexOf(u.Id);
            if (idx < 0) idx = 0;

            bool backline = u.Spec.IsRanged || u.CanHeal;
            float forwardOffset = backline ? -72f : 38f;
            int rowIdx = idx % 3;
            float lateralOffset = (rowIdx - 1) * 44f + (idx >= 3 ? 18f : 0f);

            return anchor + towardEnemy * forwardOffset + right * lateralOffset;
        }

        private bool TryHealAlly(UnitEntity healer)
        {
            if (healer.HealCooldownTimer > 0f) return false;
            UnitEntity? mostWounded = null;
            float lowestRatio = 0.86f;
            float r2 = healer.Spec.HealRange * healer.Spec.HealRange;

            for (int i = 0; i < Units.Count; i++)
            {
                var ally = Units[i];
                if (!ally.IsAlive || ally.IsHiddenInside || ally.Faction != healer.Faction || ally.Id == healer.Id)
                    continue;
                if (ally.HpRatio < lowestRatio && Vec2.DistanceSquared(healer.Position, ally.Position) <= r2)
                {
                    lowestRatio = ally.HpRatio;
                    mostWounded = ally;
                }
            }

            if (mostWounded == null) return false;
            healer.HealCooldownTimer = healer.Spec.HealCooldown;
            healer.FacingAngle = MathF.Atan2(mostWounded.Position.Y - healer.Position.Y, mostWounded.Position.X - healer.Position.X);
            healer.Velocity = Vec2.Zero;
            SpawnProjectile(ProjectileKind.HealOrb, healer.Faction, healer.Position, mostWounded.Id, -1, mostWounded.Position, 310f, healer.Spec.HealAmount);
            return true;
        }

        private void ExecuteCombatAgainstUnit(UnitEntity u, UnitEntity target, float dt)
        {
            u.State = UnitState.Combat;
            float dist = Vec2.Distance(u.Position, target.Position);
            u.FacingAngle = MathF.Atan2(target.Position.Y - u.Position.Y, target.Position.X - u.Position.X);

            // Archer kiting step when melee rushes inside 65px during cooldown
            if (u.Spec.IsRanged && dist < 65f && u.AttackCooldownTimer > 0.25f)
            {
                Vec2 away = (u.Position - target.Position).Normalized();
                Vec2 dest = u.Position + away * 55f;
                MoveDirect(u, dest, dt);
                return;
            }

            float effectiveRange = u.Spec.AttackRange + target.Spec.Radius;
            if (dist <= effectiveRange)
            {
                u.Velocity = Vec2.Zero;
                if (u.AttackCooldownTimer <= 0f)
                {
                    u.AttackCooldownTimer = u.Spec.AttackCooldown;
                    u.AttackAnimTimer = 0.28f;
                    if (u.Spec.IsRanged)
                    {
                        var pKind = u.Type == UnitType.Acolyte ? ProjectileKind.ArcaneBolt : ProjectileKind.Arrow;
                        SpawnProjectile(pKind, u.Faction, u.Position, target.Id, -1, target.Position, 390f, u.AttackDamage);
                    }
                    else
                    {
                        ApplyDamageToUnit(target, u.AttackDamage, u.Faction);
                    }
                }
            }
            else
            {
                MoveAlongPath(u, target.Position, dt);
            }
        }

        private void ExecuteCombatAgainstBuilding(UnitEntity u, BuildingEntity target, float dt)
        {
            u.State = UnitState.Combat;
            float bRadius = Math.Max(target.WidthTiles, target.HeightTiles) * WorldMap.TileSize * 0.5f;
            float dist = Vec2.Distance(u.Position, target.Center);
            u.FacingAngle = MathF.Atan2(target.Center.Y - u.Position.Y, target.Center.X - u.Position.X);

            if (dist <= u.Spec.AttackRange + bRadius + 10f)
            {
                u.Velocity = Vec2.Zero;
                if (u.AttackCooldownTimer <= 0f)
                {
                    u.AttackCooldownTimer = u.Spec.AttackCooldown;
                    u.AttackAnimTimer = 0.28f;
                    if (u.Spec.IsRanged)
                    {
                        var pKind = u.Type == UnitType.Acolyte ? ProjectileKind.ArcaneBolt : ProjectileKind.Arrow;
                        SpawnProjectile(pKind, u.Faction, u.Position, -1, target.Id, target.Center, 390f, u.AttackDamage);
                    }
                    else
                    {
                        ApplyDamageToBuilding(target, u.AttackDamage, u.Faction);
                    }
                }
            }
            else
            {
                MoveAlongPath(u, NearestPointAroundBuilding(target, u.Position), dt);
            }
        }

        private void ApplyDamageToUnit(UnitEntity target, float rawDamage, FactionId attackerFaction)
        {
            if (!target.IsAlive) return;
            float armorMult = target.HasLieutenantAura ? 1f + GameCatalog.LieutenantAuraArmorBonus : 1f;
            float mitigation = target.Armor * armorMult * 0.55f;
            float dmg = Math.Max(2f, rawDamage - mitigation);
            target.Hp -= dmg;
            target.HitFlashTimer = 0.14f;

            // Worker self-preservation: flee briefly toward Keep when struck
            if (target.IsWorker && target.FleeTimer <= 0f)
                target.FleeTimer = 2.6f;

            if (target.Faction == FactionId.Player)
                TriggerAlert(target.Position);

            Events.Add(new SimEvent(SimEventKind.Damage, target.Position, attackerFaction, dmg));

            if (target.Hp <= 0f)
            {
                target.Hp = 0f;
                target.State = UnitState.Dead;
                RemoveUnitFromSquad(target);

                // Bounty for killing enemies or neutral raiders
                if (attackerFaction == FactionId.Player && target.Faction != FactionId.Player)
                {
                    int bounty = target.Faction == FactionId.Neutral ? 18 : 14;
                    Player.Ore += bounty;
                    Events.Add(new SimEvent(SimEventKind.ResourceDeposit, target.Position, FactionId.Player, bounty, $"+{bounty}O"));
                }
                Events.Add(new SimEvent(SimEventKind.UnitDied, target.Position, target.Faction));
            }
        }

        private void ApplyDamageToBuilding(BuildingEntity target, float rawDamage, FactionId attackerFaction)
        {
            if (!target.IsAlive) return;
            float dmg = Math.Max(2f, rawDamage * 0.9f);
            target.Hp -= dmg;
            target.HitFlashTimer = 0.14f;

            if (target.Faction == FactionId.Player)
                TriggerAlert(target.Center);

            Events.Add(new SimEvent(SimEventKind.Damage, target.Center, attackerFaction, dmg));

            if (target.Hp <= 0f)
            {
                target.Hp = 0f;
                Map.ClearBuildingOccupancy(target.Id, target.TileOrigin.X, target.TileOrigin.Y, target.WidthTiles, target.HeightTiles);
                if (attackerFaction == FactionId.Player && target.Faction == FactionId.Enemy)
                {
                    Player.Ore += 55;
                    Events.Add(new SimEvent(SimEventKind.ResourceDeposit, target.Center, FactionId.Player, 55, "+55O"));
                }
            }
        }

        private void TriggerAlert(Vec2 pos)
        {
            if (AlertTimer <= 0.1f)
                Events.Add(new SimEvent(SimEventKind.UnderAttack, pos, FactionId.Player));
            LastAlertPosition = pos;
            AlertTimer = 6.0f;
        }

        private void SpawnProjectile(ProjectileKind kind, FactionId faction, Vec2 pos, int targetUnitId, int targetBuildingId, Vec2 fallback, float speed, float amount)
        {
            Projectiles.Add(new ProjectileEntity
            {
                Id = _nextId++,
                Kind = kind,
                Faction = faction,
                Position = pos,
                TargetUnitId = targetUnitId,
                TargetBuildingId = targetBuildingId,
                FallbackTarget = fallback,
                Speed = speed,
                Amount = amount
            });
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                var p = Projectiles[i];
                p.LifeRemaining -= dt;
                if (p.LifeRemaining <= 0f)
                {
                    Projectiles.RemoveAt(i);
                    continue;
                }

                Vec2 dest = p.FallbackTarget;
                UnitEntity? tu = p.TargetUnitId >= 0 ? GetUnit(p.TargetUnitId) : null;
                BuildingEntity? tb = p.TargetBuildingId >= 0 ? GetBuilding(p.TargetBuildingId) : null;

                if (tu != null && tu.IsAlive) dest = tu.Position;
                else if (tb != null && tb.IsAlive) dest = tb.Center;

                Vec2 to = dest - p.Position;
                float dist = to.Length();
                float step = p.Speed * dt;
                if (dist <= step + 8f)
                {
                    if (p.Kind == ProjectileKind.HealOrb)
                    {
                        if (tu != null && tu.IsAlive)
                        {
                            tu.Hp = Math.Min(tu.MaxHp, tu.Hp + p.Amount);
                            tu.HealFlashTimer = 0.45f;
                            Events.Add(new SimEvent(SimEventKind.Heal, tu.Position, p.Faction, p.Amount, $"+{(int)p.Amount}"));
                        }
                    }
                    else
                    {
                        if (tu != null && tu.IsAlive)
                            ApplyDamageToUnit(tu, p.Amount, p.Faction);
                        else if (tb != null && tb.IsAlive)
                            ApplyDamageToBuilding(tb, p.Amount, p.Faction);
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

        private void ApplySoftSeparation(float dt)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                var a = Units[i];
                if (!a.IsAlive || a.IsHiddenInside) continue;
                Vec2 push = Vec2.Zero;
                float ra = a.Spec.Radius;

                for (int j = 0; j < Units.Count; j++)
                {
                    if (i == j) continue;
                    var b = Units[j];
                    if (!b.IsAlive || b.IsHiddenInside) continue;
                    float minDist = ra + b.Spec.Radius + 2f;
                    Vec2 diff = a.Position - b.Position;
                    float d2 = diff.LengthSquared();
                    if (d2 > 0.01f && d2 < minDist * minDist)
                    {
                        float d = MathF.Sqrt(d2);
                        push += (diff / d) * ((minDist - d) * 3.5f);
                    }
                }

                if (push.LengthSquared() > 0.1f)
                {
                    Vec2 next = ClampWalkable(a.Position, a.Position + push * dt);
                    a.Position = next;
                }
            }
        }

        private void MoveAlongPath(UnitEntity u, Vec2 destination, float dt)
        {
            bool needRepath = u.Path.Count == 0 || u.PathIndex >= u.Path.Count ||
                              (u.RepathTimer <= 0f && Vec2.Distance(u.MoveGoal, destination) > WorldMap.TileSize * 1.4f);

            if (needRepath)
                AssignPath(u, destination);

            if (u.PathIndex < u.Path.Count)
            {
                Vec2 wp = u.Path[u.PathIndex];
                if (Vec2.Distance(u.Position, wp) < 16f)
                {
                    u.PathIndex++;
                    if (u.PathIndex < u.Path.Count) wp = u.Path[u.PathIndex];
                }
                MoveDirect(u, wp, dt);
            }
            else
            {
                MoveDirect(u, destination, dt);
            }

            // Stuck recovery
            if (Vec2.Distance(u.Position, u.LastProgressPos) < 4f)
            {
                u.StuckTimer += dt;
                if (u.StuckTimer > 1.4f)
                {
                    u.StuckTimer = 0f;
                    AssignPath(u, destination);
                }
            }
            else
            {
                u.StuckTimer = 0f;
                u.LastProgressPos = u.Position;
            }
        }

        private void MoveDirect(UnitEntity u, Vec2 target, float dt)
        {
            Vec2 diff = target - u.Position;
            float dist = diff.Length();
            if (dist < 1f)
            {
                u.Velocity = Vec2.Zero;
                return;
            }
            float speed = u.Spec.MoveSpeed * (u.HasLieutenantAura ? GameCatalog.LieutenantAuraSpeedMult : 1f);
            Vec2 dir = diff / dist;
            u.Velocity = dir * speed;
            u.FacingAngle = MathF.Atan2(dir.Y, dir.X);
            float moveDist = Math.Min(dist, speed * dt);
            u.Position = ClampWalkable(u.Position, u.Position + dir * moveDist);
        }

        private Vec2 ClampWalkable(Vec2 current, Vec2 candidate)
        {
            float margin = 24f;
            float cx = Math.Clamp(candidate.X, margin, Map.WorldWidth - margin);
            float cy = Math.Clamp(candidate.Y, margin, Map.WorldHeight - margin);
            Int2 tile = Map.WorldToTile(new Vec2(cx, cy));
            if (Map.IsWalkable(tile.X, tile.Y))
                return new Vec2(cx, cy);

            // Slide axis fallback
            Int2 tx = Map.WorldToTile(new Vec2(cx, current.Y));
            if (Map.IsWalkable(tx.X, tx.Y)) return new Vec2(cx, current.Y);
            Int2 ty = Map.WorldToTile(new Vec2(current.X, cy));
            if (Map.IsWalkable(ty.X, ty.Y)) return new Vec2(current.X, cy);
            return current;
        }

        private void AssignPath(UnitEntity u, Vec2 destination)
        {
            u.MoveGoal = destination;
            u.Path.Clear();
            var path = Map.FindPath(u.Position, destination);
            u.Path.AddRange(path);
            u.PathIndex = 0;
            u.RepathTimer = 0.75f;
        }

        private void RebalanceWorkerDuties(FactionId faction)
        {
            FactionState fs = GetFaction(faction);
            bool anyBuildWork = FindBuildingNeedingWork(faction, GetKeep(faction)?.Center ?? Vec2.Zero) != null;

            List<UnitEntity> pool = new();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.Faction != faction || !u.IsWorker) continue;
                if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) continue;
                pool.Add(u);
            }

            int timberTarget = fs.DesiredTimberWorkers;
            int oreTarget = fs.DesiredOreWorkers;
            int buildTarget = anyBuildWork ? fs.DesiredBuilderWorkers : 0;

            int timber = 0, ore = 0, build = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                var u = pool[i];
                if (u.AssignedDuty == WorkerDuty.GatherTimber) timber++;
                else if (u.AssignedDuty == WorkerDuty.MineOre) ore++;
                else if (u.AssignedDuty == WorkerDuty.BuildAndRepair && anyBuildWork) build++;
                else u.AssignedDuty = WorkerDuty.Auto;
            }

            for (int i = 0; i < pool.Count; i++)
            {
                var u = pool[i];
                if (u.AssignedDuty != WorkerDuty.Auto) continue;
                if (build < buildTarget) { u.AssignedDuty = WorkerDuty.BuildAndRepair; build++; }
                else if (timber < timberTarget) { u.AssignedDuty = WorkerDuty.GatherTimber; timber++; }
                else if (ore < oreTarget) { u.AssignedDuty = WorkerDuty.MineOre; ore++; }
                else { u.AssignedDuty = timber <= ore ? WorkerDuty.GatherTimber : WorkerDuty.MineOre; if (u.AssignedDuty == WorkerDuty.GatherTimber) timber++; else ore++; }
            }

            // Trim over-allocated duties if player reduced targets
            for (int i = pool.Count - 1; i >= 0; i--)
            {
                var u = pool[i];
                if (u.AssignedDuty == WorkerDuty.GatherTimber && timber > timberTarget && ore < oreTarget)
                { u.AssignedDuty = WorkerDuty.MineOre; u.TargetTile = null; timber--; ore++; }
                else if (u.AssignedDuty == WorkerDuty.MineOre && ore > oreTarget && timber < timberTarget)
                { u.AssignedDuty = WorkerDuty.GatherTimber; u.TargetTile = null; ore--; timber++; }
                else if (u.AssignedDuty == WorkerDuty.BuildAndRepair && build > buildTarget)
                { u.AssignedDuty = timber <= ore ? WorkerDuty.GatherTimber : WorkerDuty.MineOre; u.TargetTile = null; build--; }
            }
        }

        private void UpdateEnemyWaves(float dt)
        {
            _enemyIncomeTimer += dt;
            if (_enemyIncomeTimer >= 4f)
            {
                _enemyIncomeTimer = 0f;
                Enemy.Ore += 20;
                Enemy.Timber += 14;
            }

            var eKeep = GetKeep(FactionId.Enemy);
            var pKeep = GetKeep(FactionId.Player);
            if (eKeep == null || pKeep == null) return;

            _enemyWaveTimer -= dt;
            if (_enemyWaveTimer <= 0f)
            {
                _enemyWaveIndex++;
                _enemyWaveTimer = Math.Max(34f, 52f - _enemyWaveIndex * 2.5f);

                int footmen = 2 + Math.Min(3, _enemyWaveIndex / 2);
                int archers = Math.Min(3, (_enemyWaveIndex + 1) / 2);
                Vec2 spawnAnchor = eKeep.Center + new Vec2(-130f, 130f);

                for (int i = 0; i < footmen; i++)
                {
                    var u = SpawnUnit(FactionId.Enemy, UnitType.Footman, spawnAnchor + new Vec2(i * 22f - 20f, 0f));
                    AssignPath(u, pKeep.Center);
                }
                for (int i = 0; i < archers; i++)
                {
                    var u = SpawnUnit(FactionId.Enemy, UnitType.Archer, spawnAnchor + new Vec2(i * 22f - 10f, 34f));
                    AssignPath(u, pKeep.Center);
                }
            }
        }

        private void CleanupDeadEntities()
        {
            for (int i = Units.Count - 1; i >= 0; i--)
                if (!Units[i].IsAlive) Units.RemoveAt(i);
            for (int i = Buildings.Count - 1; i >= 0; i--)
                if (!Buildings[i].IsAlive) Buildings.RemoveAt(i);
        }

        private void CheckVictoryDefeat()
        {
            if (GetKeep(FactionId.Enemy) == null)
            {
                Status = MatchStatus.Victory;
                Events.Add(new SimEvent(SimEventKind.MatchEnded, Map.TileToWorldCenter(Map.EnemyKeepTile.X, Map.EnemyKeepTile.Y), FactionId.Player, 1f, "VICTORY"));
            }
            else if (GetKeep(FactionId.Player) == null)
            {
                Status = MatchStatus.Defeat;
                Events.Add(new SimEvent(SimEventKind.MatchEnded, Map.TileToWorldCenter(Map.PlayerKeepTile.X, Map.PlayerKeepTile.Y), FactionId.Enemy, 0f, "DEFEAT"));
            }
        }

        public void UpdateFogOfWar()
        {
            Map.BeginFogUpdate();
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (b.IsAlive && b.Faction == FactionId.Player)
                    Map.RevealCircle(b.Center, b.Spec.VisionTiles);
            }
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.IsAlive && !u.IsHiddenInside && u.Faction == FactionId.Player)
                    Map.RevealCircle(u.Position, u.Spec.VisionTiles);
            }
        }

        // ---- HELPERS ----

        private int CountWorkers(FactionId faction)
        {
            int c = 0;
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlive && Units[i].Faction == faction && Units[i].IsWorker) c++;
            return c;
        }

        private bool HasLumberMill(FactionId faction)
        {
            for (int i = 0; i < Buildings.Count; i++)
                if (Buildings[i].IsAlive && Buildings[i].IsConstructed && Buildings[i].Faction == faction && Buildings[i].Type == BuildingType.LumberMill)
                    return true;
            return false;
        }

        private void TryAutoJoinSquad(UnitEntity u)
        {
            for (int i = 0; i < Squads.Count; i++)
            {
                var sq = Squads[i];
                if (sq.Faction == u.Faction && sq.AutoRecruit && sq.MemberIds.Count < GameCatalog.MaxSquadMembers)
                {
                    AddUnitToSquad(u, sq);
                    return;
                }
            }
        }

        private UnitEntity? FindAvailableWorker(FactionId faction, Vec2 targetPos, bool preferBuilders)
        {
            UnitEntity? best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.Faction != faction || !u.IsWorker) continue;
                if (u.State == UnitState.EnteringTraining || u.State == UnitState.TrainingInside) continue;
                float dist = Vec2.Distance(u.Position, targetPos);
                float bias = 0f;
                if (u.State == UnitState.Idle) bias = -500f;
                else if (preferBuilders && u.AssignedDuty == WorkerDuty.BuildAndRepair) bias = -350f;
                else if (!preferBuilders && u.AssignedDuty == WorkerDuty.GatherTimber) bias = -120f;
                float score = dist + bias;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = u;
                }
            }
            return best;
        }

        private BuildingEntity? FindNearestDropOff(FactionId faction, Vec2 pos)
        {
            BuildingEntity? best = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive || !b.IsConstructed || b.Faction != faction || !b.Spec.IsDropOff) continue;
                float d2 = Vec2.DistanceSquared(pos, b.Center);
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    best = b;
                }
            }
            return best;
        }

        private BuildingEntity? FindBuildingNeedingWork(FactionId faction, Vec2 pos)
        {
            BuildingEntity? best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive || b.Faction != faction) continue;
                if (b.IsConstructed && b.Hp >= b.MaxHp) continue;
                float score = Vec2.Distance(pos, b.Center) + (b.IsConstructed ? 400f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = b;
                }
            }
            return best;
        }

        private UnitEntity? FindNearestHostileUnit(FactionId myFaction, Vec2 origin, float radius)
        {
            UnitEntity? best = null;
            float bestDistSq = radius * radius;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.IsAlive || u.IsHiddenInside || !AreHostile(myFaction, u.Faction)) continue;
                float d2 = Vec2.DistanceSquared(origin, u.Position);
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    best = u;
                }
            }
            return best;
        }

        private BuildingEntity? FindNearestHostileBuilding(FactionId myFaction, Vec2 origin, float radius)
        {
            BuildingEntity? best = null;
            float bestDistSq = radius * radius;
            for (int i = 0; i < Buildings.Count; i++)
            {
                var b = Buildings[i];
                if (!b.IsAlive || !AreHostile(myFaction, b.Faction)) continue;
                float d2 = Vec2.DistanceSquared(origin, b.Center);
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    best = b;
                }
            }
            return best;
        }

        public static bool AreHostile(FactionId a, FactionId b) => a != b;

        private Vec2 NearestAdjacentWalkable(Int2 tile)
        {
            int[][] cardinals = { new[] { 0, 1 }, new[] { 0, -1 }, new[] { 1, 0 }, new[] { -1, 0 } };
            foreach (var c in cardinals)
            {
                int nx = tile.X + c[0];
                int ny = tile.Y + c[1];
                if (Map.IsWalkable(nx, ny))
                    return Map.TileToWorldCenter(nx, ny);
            }
            Int2 w = Map.FindNearestWalkableTile(tile.X, tile.Y, 3);
            return Map.TileToWorldCenter(w.X, w.Y);
        }

        private Vec2 NearestPointAroundBuilding(BuildingEntity b, Vec2 fromPos)
        {
            Vec2 dir = (fromPos - b.Center).Normalized();
            if (dir.LengthSquared() < 0.01f) dir = new Vec2(0f, 1f);
            float dist = Math.Max(b.WidthTiles, b.HeightTiles) * WorldMap.TileSize * 0.5f + 22f;
            Vec2 candidate = b.Center + dir * dist;
            Int2 tile = Map.WorldToTile(candidate);
            if (!Map.IsWalkable(tile.X, tile.Y))
                tile = Map.FindNearestWalkableTile(tile.X, tile.Y, 5);
            return Map.TileToWorldCenter(tile.X, tile.Y);
        }
    }
}
