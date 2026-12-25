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
        CrossTrainUnit = 24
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
        public List<NetUnitState> Units { get; } = new();
        public List<NetBuildingState> Buildings { get; } = new();
        public List<NetProjectileState> Projectiles { get; } = new();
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
                EnemyKeepTier = r.GetProperty("ekt").GetInt32()
            };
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
                    HeroLevel = eu.GetProperty("hl").GetInt32()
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
                    TowerMode = eb.TryGetProperty("tm", out var tmp) ? tmp.GetInt32() : 0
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
                        Ty = (float)ep.GetProperty("ty").GetDouble()
                    });
                }
            }
            return s;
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
                EnemyKeepTier = w.Enemy.KeepTier
            };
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
                    HeroLevel = u.HeroLevel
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
                    TowerMode = (int)b.TowerMode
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
                    Ty = p.FallbackTarget.Y
                });
            }
            return s;
        }

        public static void ApplySnapshot(SimulationWorld w, NetSnapshotMsg s)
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

            var seenUnits = new HashSet<int>(s.Units.Count);
            for (int i = 0; i < s.Units.Count; i++)
            {
                var su = s.Units[i];
                seenUnits.Add(su.Id);
                var existing = w.GetUnit(su.Id);
                if (existing != null)
                {
                    existing.Type = (UnitType)su.Type;
                    Vec2 targetPos = new(su.X, su.Y);
                    float d = Vec2.Distance(existing.Position, targetPos);
                    existing.Position = d > 1f && d < 120f ? Vec2.Lerp(existing.Position, targetPos, 0.55f) : targetPos;
                    existing.Hp = su.Hp;
                    existing.MaxHp = su.MaxHp;
                    existing.State = (UnitState)su.State;
                    existing.Rank = (OfficerRank)su.Rank;
                    existing.IsHero = su.IsHero;
                    existing.HeroLevel = su.HeroLevel;
                }
                else
                {
                    var spec = GameCatalog.GetUnit((UnitType)su.Type);
                    w.Units.Add(new UnitEntity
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
                        HeroLevel = su.HeroLevel
                    });
                }
            }
            for (int i = w.Units.Count - 1; i >= 0; i--)
                if (!seenUnits.Contains(w.Units[i].Id)) w.Units.RemoveAt(i);

            var seenBldgs = new HashSet<int>(s.Buildings.Count);
            for (int i = 0; i < s.Buildings.Count; i++)
            {
                var sb = s.Buildings[i];
                seenBldgs.Add(sb.Id);
                var existing = w.GetBuilding(sb.Id);
                if (existing != null)
                {
                    existing.Hp = sb.Hp;
                    existing.MaxHp = sb.MaxHp;
                    existing.IsConstructed = sb.IsConstructed;
                    existing.BuildProgress = sb.BuildProgress;
                    existing.IsMorphing = sb.IsMorphing;
                    existing.TowerMode = (TowerUpgradeMode)sb.TowerMode;
                }
                else
                {
                    var bSpec = GameCatalog.GetBuilding((BuildingType)sb.Type);
                    w.Buildings.Add(new BuildingEntity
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
                        TowerMode = (TowerUpgradeMode)sb.TowerMode
                    });
                }
            }
            for (int i = w.Buildings.Count - 1; i >= 0; i--)
                if (!seenBldgs.Contains(w.Buildings[i].Id)) w.Buildings.RemoveAt(i);

            w.Projectiles.Clear();
            for (int i = 0; i < s.Projectiles.Count; i++)
            {
                var sp = s.Projectiles[i];
                w.Projectiles.Add(new ProjectileEntity
                {
                    Id = 900000 + i,
                    Kind = (ProjectileKind)sp.Kind,
                    Faction = (FactionId)sp.Faction,
                    StartPos = new Vec2(sp.X, sp.Y),
                    Position = new Vec2(sp.X, sp.Y),
                    FallbackTarget = new Vec2(sp.Tx, sp.Ty),
                    LifeRemaining = 0.25f
                });
            }
        }

        public static bool ApplyCommandToWorld(SimulationWorld w, FactionId senderFaction, NetCommandMsg cmd)
        {
            switch (cmd.Kind)
            {
                case NetCmdKind.PlaceBuilding:
                    return w.PlaceBuilding(senderFaction, (BuildingType)cmd.IntArg, new Int2((int)cmd.X, (int)cmd.Y), out _);
                case NetCmdKind.QueueUnit:
                    {
                        var ut = (UnitType)cmd.IntArg;
                        var b = w.GetBuilding(cmd.EntityId);
                        if (b != null && b.Faction == senderFaction) return w.QueueBuildingUnit(b.Id, ut);
                        if (GameCatalog.IsXenoUnit(ut)) return w.QueueXenoUnit(senderFaction, ut);
                        if (ut == UnitType.Peasant || ut == UnitType.Drone) return w.QueuePeasantAtAnyKeep(senderFaction);
                        if (ut == UnitType.Ballista) return w.QueueBallista(senderFaction);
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
                        return u != null && u.Faction == senderFaction && w.OrderWorkerToGatherTile(u.Id, new Int2((int)cmd.X, (int)cmd.Y));
                    }
                case NetCmdKind.SquadOrder:
                    return w.IssueSquadOrder(cmd.EntityId, (SquadOrderType)cmd.IntArg, new Vec2(cmd.X, cmd.Y));
                case NetCmdKind.ResearchUpgrade:
                    return w.ResearchUpgrade(senderFaction, (UpgradeKind)cmd.IntArg);
                case NetCmdKind.CastSkill:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        if (u == null || u.Faction != senderFaction) return false;
                        return cmd.IntArg == 1 ? w.CastUnitSpecial2(u.Id) : w.CastUnitSpecial1(u.Id);
                    }
                case NetCmdKind.CancelQueue:
                    {
                        var b = w.GetBuilding(cmd.EntityId);
                        if (b == null || b.Faction != senderFaction) return false;
                        return w.CancelTrainQueueItem(b.Id, cmd.IntArg);
                    }
                case NetCmdKind.ToggleBurrow:
                    {
                        var u = w.GetUnit(cmd.EntityId);
                        return u != null && u.Faction == senderFaction && w.ToggleBurrow(u.Id);
                    }
                case NetCmdKind.ChatPing:
                    {
                        string msg = string.IsNullOrWhiteSpace(cmd.Text) ? "Ping!" : cmd.Text;
                        w.Events.Add(new SimEvent(SimEventKind.OrderIssued, new Vec2(cmd.X, cmd.Y), senderFaction, 0f, $"LAN_PING|{msg}"));
                        return true;
                    }
                case NetCmdKind.UpgradeTower:
                    return w.StartTowerUpgrade(cmd.EntityId, (TowerUpgradeMode)cmd.IntArg, senderFaction);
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
                    return w.HireMercenary(cmd.EntityId, (MercenaryKind)cmd.IntArg, senderFaction);
                case NetCmdKind.ToggleAutoTrain:
                    {
                        var k = w.GetKeep(senderFaction);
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
                    return w.OrderEvolveByBuildingType(senderFaction, (BuildingType)cmd.IntArg);
                case NetCmdKind.CrossTrainUnit:
                    {
                        var ut = (UnitType)cmd.IntArg;
                        if (ut is UnitType.KnightRider or UnitType.HorseArcher or UnitType.PaladinRider)
                            return w.OrderMountCavalry(senderFaction, ut, cmd.EntityId, out _, out _);
                        if (ut is UnitType.Berserker or UnitType.Crossbowman or UnitType.Warlock)
                            return w.OrderForgeSpecialist(senderFaction, ut, cmd.EntityId, out _, out _);
                        return w.OrderCrossTrain(senderFaction, ut, cmd.EntityId, out _, out _);
                    }
                default:
                    return false;
            }
        }
    }
}
