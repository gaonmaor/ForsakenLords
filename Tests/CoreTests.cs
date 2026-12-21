using System;
using System.Collections.Generic;
using System.Linq;
using ForsakenLords.Core;

namespace ForsakenLords.Tests
{
    internal static class CoreTests
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            Console.WriteLine("=== Forsaken Lords Core Tests ===");

            Run("Deterministic map & valid Keep-to-Keep A* path", TestMapAndPathfinding);
            Run("Keep queued Peasant training + Auto-Train toggle", TestKeepQueuedAndAutoTrain);
            Run("Autonomous Timber/Ore gathering & Forest depletion", TestGatheringAndDepletion);
            Run("Battle Realms unit evolution at Barracks", TestBattleRealmsEvolution);
            Run("Lieutenant promotion, HoldZone & HuntArea", TestLieutenantAndSquadOrders);
            Run("Acolyte autonomous healing of damaged ally", TestAcolyteHealing);
            Run("120-second full skirmish soak test", TestSkirmishSoak);

            Console.WriteLine($"\nSummary: {_passed} passed, {_failed} failed.");
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"[FAIL] {name}: {ex.Message}");
            }
        }

        private static void Assert(bool cond, string msg)
        {
            if (!cond) throw new InvalidOperationException(msg);
        }

        private static void StepSeconds(SimulationWorld world, float seconds, float dt = 1f / 30f)
        {
            int steps = (int)MathF.Ceiling(seconds / dt);
            for (int i = 0; i < steps; i++)
                world.Step(dt);
        }

        private static void TestMapAndPathfinding()
        {
            var a = new WorldMap();
            a.GenerateSkirmishMap(1337);
            var b = new WorldMap();
            b.GenerateSkirmishMap(1337);

            Assert(a.PlayerKeepTile == b.PlayerKeepTile && a.EnemyKeepTile == b.EnemyKeepTile, "Map generation must be deterministic.");
            for (int i = 0; i < a.Tiles.Length; i++)
                Assert(a.Tiles[i] == b.Tiles[i], $"Tile mismatch at {i}");

            Vec2 start = a.TileToWorldCenter(a.PlayerKeepTile.X + 4, a.PlayerKeepTile.Y);
            Vec2 end = a.TileToWorldCenter(a.EnemyKeepTile.X - 2, a.EnemyKeepTile.Y + 2);
            var path = a.FindPath(start, end, maxExpansions: 1800);
            Assert(path.Count >= 4, $"Expected valid path, got {path.Count} waypoints.");
            Assert(Vec2.Distance(path[^1], end) < WorldMap.TileSize * 4f, $"Path did not reach enemy Keep area. Last={path[^1]}, End={end}");
        }

        private static void TestKeepQueuedAndAutoTrain()
        {
            var world = new SimulationWorld(101);
            var keep = world.GetKeep(FactionId.Player)!;
            int oreBefore = world.Player.Ore;
            int peasantsBefore = world.Units.Count(u => u.Faction == FactionId.Player && u.IsWorker);

            // Manual queued training
            Assert(world.QueuePeasant(keep.Id), "First QueuePeasant should succeed.");
            Assert(world.Player.Ore == oreBefore - GameCatalog.Peasant.TrainCostOre, "Ore should be deducted on queue.");
            Assert(keep.TrainQueue.Count == 1, "Queue should contain 1 Peasant.");

            StepSeconds(world, 6.2f);
            int peasantsAfter = world.Units.Count(u => u.Faction == FactionId.Player && u.IsWorker);
            Assert(peasantsAfter == peasantsBefore + 1, $"Expected {peasantsBefore + 1} peasants, got {peasantsAfter}.");

            // Test Auto-Train toggle
            Assert(!keep.AutoTrainPeasants, "Auto-Train should start OFF.");
            Assert(world.ToggleAutoTrain(keep.Id), "Auto-Train should toggle ON.");
            world.Player.Ore = 200;
            StepSeconds(world, 1.0f);
            Assert(keep.TrainQueue.Count == 1, "Auto-Train should automatically enqueue a Peasant when idle.");

            // Respects pop cap
            world.Player.Ore = 500;
            StepSeconds(world, 18.0f);
            Assert(world.Player.PopUsed <= world.Player.PopCap, $"Pop cap exceeded: {world.Player.PopUsed}/{world.Player.PopCap}");
        }

        private static void TestGatheringAndDepletion()
        {
            var world = new SimulationWorld(202);
            int t0 = world.Player.Timber;
            int o0 = world.Player.Ore;

            StepSeconds(world, 22.0f);
            Assert(world.Player.Timber > t0, $"Expected Timber to rise from {t0}, got {world.Player.Timber}.");
            Assert(world.Player.Ore > o0, $"Expected Ore to rise from {o0}, got {world.Player.Ore}.");

            // Forest depletion converts tile to walkable Dirt
            var treeTile = world.Map.FindNearestResourceTile(world.GetKeep(FactionId.Player)!.Center, TileKind.Forest)!.Value;
            int res = world.Map.GetResource(treeTile.X, treeTile.Y);
            world.Map.HarvestTile(treeTile.X, treeTile.Y, res);
            Assert(world.Map.GetTile(treeTile.X, treeTile.Y) == TileKind.Dirt, "Depleted forest tile must become Dirt.");
            Assert(world.Map.IsWalkable(treeTile.X, treeTile.Y), "Depleted forest tile must be walkable.");
        }

        private static void TestBattleRealmsEvolution()
        {
            var world = new SimulationWorld(303);
            var keep = world.GetKeep(FactionId.Player)!;
            var barracks = world.SpawnBuilding(FactionId.Player, BuildingType.Barracks,
                new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), constructed: true);

            world.Player.Timber = 200;
            world.Player.Ore = 200;
            int footmenBefore = world.Units.Count(u => u.Faction == FactionId.Player && u.Type == UnitType.Footman);
            int peasantsBefore = world.Units.Count(u => u.Faction == FactionId.Player && u.IsWorker);

            Assert(world.OrderEvolveUnit(barracks.Id), "OrderEvolveUnit at Barracks should succeed.");
            StepSeconds(world, 12.0f);

            int footmenAfter = world.Units.Count(u => u.Faction == FactionId.Player && u.Type == UnitType.Footman);
            int peasantsAfter = world.Units.Count(u => u.Faction == FactionId.Player && u.IsWorker);
            Assert(footmenAfter == footmenBefore + 1, $"Expected +1 Footman after evolution, before={footmenBefore}, after={footmenAfter}.");
            Assert(peasantsAfter == peasantsBefore - 1, $"Peasant should transform (not clone): before={peasantsBefore}, after={peasantsAfter}.");
        }

        private static void TestLieutenantAndSquadOrders()
        {
            var world = new SimulationWorld(404);
            var keep = world.GetKeep(FactionId.Player)!;
            var starterSq = world.GetFactionSquads(FactionId.Player)[0];
            Assert(starterSq.MemberIds.Count >= 2, "Starter squad should have members.");

            // Issue HoldZone forward
            Vec2 zone = keep.Center + new Vec2(280f, -180f);
            Assert(world.IssueSquadOrder(starterSq.Id, SquadOrderType.HoldZone, zone, 190f), "Issue HoldZone failed.");
            StepSeconds(world, 6.0f);

            var lt = world.GetUnit(starterSq.LieutenantUnitId)!;
            Assert(Vec2.Distance(lt.Position, zone) < 160f, $"Lieutenant did not move to HoldZone. Pos={lt.Position}, Zone={zone}");

            // Promote a newly spawned Footman to a second Lieutenant
            world.Player.Ore = 200;
            var extra = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(60f, -140f));
            Assert(world.PromoteToLieutenant(extra.Id, out var sq2) && sq2 != null, "PromoteToLieutenant failed.");
            Assert(extra.IsLieutenant, "Promoted unit must have Lieutenant rank.");

            // HuntArea engages a nearby enemy unit
            var enemy = world.SpawnUnit(FactionId.Enemy, UnitType.Peasant, zone + new Vec2(40f, -40f));
            world.IssueSquadOrder(starterSq.Id, SquadOrderType.HuntArea, zone, 220f);
            StepSeconds(world, 5.0f);
            Assert(!enemy.IsAlive || enemy.Hp < enemy.MaxHp, "HuntArea squad should engage and damage enemies in zone.");
        }

        private static void TestAcolyteHealing()
        {
            var world = new SimulationWorld(505);
            var keep = world.GetKeep(FactionId.Player)!;
            var wounded = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(160f, -200f));
            wounded.Hp = wounded.MaxHp * 0.4f;
            float beforeHp = wounded.Hp;

            var acolyte = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, keep.Center + new Vec2(120f, -200f));
            // Keep them outside passive Keep heal range
            StepSeconds(world, 4.0f);

            Assert(wounded.Hp > beforeHp + 15f, $"Acolyte should heal wounded ally. Before={beforeHp:F1}, After={wounded.Hp:F1}, AcolyteState={acolyte.State}");
        }

        private static void TestSkirmishSoak()
        {
            var world = new SimulationWorld(9001);
            var keep = world.GetKeep(FactionId.Player)!;
            world.ToggleAutoTrain(keep.Id);

            var sq = world.GetFactionSquads(FactionId.Player)[0];
            world.IssueSquadOrder(sq.Id, SquadOrderType.HoldZone, keep.Center + new Vec2(220f, -150f), 220f);

            StepSeconds(world, 120.0f);

            Assert(world.ElapsedTime >= 119f || world.Status != MatchStatus.Playing, "Soak test did not advance full time.");
            foreach (var u in world.Units)
            {
                Assert(!float.IsNaN(u.Position.X) && !float.IsNaN(u.Position.Y), $"NaN position detected on unit {u.Id}");
                Assert(!float.IsInfinity(u.Position.X) && !float.IsInfinity(u.Position.Y), $"Infinity position detected on unit {u.Id}");
            }
            Assert(world.Player.Timber > 180 || world.Player.Ore > 0, "Economy should remain active during soak.");
        }
    }
}
