using System;
using System.Collections.Generic;

namespace ForsakenLords.Core
{
    public sealed class WorldMap
    {
        public const int DefaultWidth = 64;
        public const int DefaultHeight = 44;
        public const float TileSize = 48f;

        public int Width { get; }
        public int Height { get; }
        public float WorldWidth => Width * TileSize;
        public float WorldHeight => Height * TileSize;

        public TileKind[] Tiles { get; }
        public int[] TileResource { get; }
        public int[] BuildingOccupancy { get; }
        public FogState[] FogOfWar { get; }

        public bool TerrainDirty { get; set; } = true;
        public bool FullTerrainRebuildNeeded { get; set; } = true;
        public List<Int2> ChangedTiles { get; } = new();
        public List<Int2> DepletedForestTiles { get; } = new();
        public List<Int2> DepletedOreTiles { get; } = new();
        public bool FogDirty { get; set; } = true;

        public MapPreset Preset { get; private set; } = MapPreset.TwinFords;
        public int Seed { get; private set; } = 1337;
        public Int2 PlayerKeepTile { get; private set; }
        public Int2 EnemyKeepTile { get; private set; }
        public List<Int2> NeutralCampTiles { get; } = new();
        public List<Int2> ExpansionOreTiles { get; } = new();

        internal void RestoreMetadata(MapPreset preset, int seed, Int2 playerKeep, Int2 enemyKeep)
        {
            Preset = preset;
            Seed = seed;
            PlayerKeepTile = playerKeep;
            EnemyKeepTile = enemyKeep;
        }

        public WorldMap(int width = DefaultWidth, int height = DefaultHeight)
        {
            Width = width;
            Height = height;
            int total = width * height;
            Tiles = new TileKind[total];
            TileResource = new int[total];
            BuildingOccupancy = new int[total];
            FogOfWar = new FogState[total];
            Array.Fill(BuildingOccupancy, -1);
        }

        public bool InBounds(int tx, int ty) => tx >= 0 && ty >= 0 && tx < Width && ty < Height;
        public int Index(int tx, int ty) => ty * Width + tx;

        public TileKind GetTile(int tx, int ty) => InBounds(tx, ty) ? Tiles[Index(tx, ty)] : TileKind.Stone;
        public int GetResource(int tx, int ty) => InBounds(tx, ty) ? TileResource[Index(tx, ty)] : 0;
        public FogState GetFog(int tx, int ty) => InBounds(tx, ty) ? FogOfWar[Index(tx, ty)] : FogState.Unexplored;

        public Int2 WorldToTile(Vec2 pos)
        {
            int tx = Math.Clamp((int)MathF.Floor(pos.X / TileSize), 0, Width - 1);
            int ty = Math.Clamp((int)MathF.Floor(pos.Y / TileSize), 0, Height - 1);
            return new Int2(tx, ty);
        }

        public Vec2 TileToWorldCenter(int tx, int ty) =>
            new((tx + 0.5f) * TileSize, (ty + 0.5f) * TileSize);

        public bool IsWalkable(int tx, int ty)
        {
            if (!InBounds(tx, ty)) return false;
            int idx = Index(tx, ty);
            if (BuildingOccupancy[idx] >= 0) return false;
            TileKind kind = Tiles[idx];
            return kind == TileKind.Grass || kind == TileKind.Dirt;
        }

        public bool IsWalkableIgnoringBuilding(int tx, int ty, int ignoreBuildingId)
        {
            if (!InBounds(tx, ty)) return false;
            int idx = Index(tx, ty);
            int occ = BuildingOccupancy[idx];
            if (occ >= 0 && occ != ignoreBuildingId) return false;
            TileKind kind = Tiles[idx];
            return kind == TileKind.Grass || kind == TileKind.Dirt;
        }

        public void SetTile(int tx, int ty, TileKind kind, int resource = 0)
        {
            if (!InBounds(tx, ty)) return;
            int idx = Index(tx, ty);
            Tiles[idx] = kind;
            TileResource[idx] = resource;
            TerrainDirty = true;
        }

        public int HarvestTile(int tx, int ty, int requestedAmount)
        {
            if (!InBounds(tx, ty) || requestedAmount <= 0) return 0;
            int idx = Index(tx, ty);
            TileKind kind = Tiles[idx];
            if (kind != TileKind.Forest && kind != TileKind.OreVein) return 0;

            int taken = Math.Min(requestedAmount, TileResource[idx]);
            TileResource[idx] -= taken;

            if (TileResource[idx] <= 0)
            {
                TileResource[idx] = 0;
                Tiles[idx] = TileKind.Dirt;
                ChangedTiles.Add(new Int2(tx, ty));
                if (kind == TileKind.Forest) DepletedForestTiles.Add(new Int2(tx, ty));
                else if (kind == TileKind.OreVein) DepletedOreTiles.Add(new Int2(tx, ty));
                TerrainDirty = true;
            }
            return taken;
        }

        public bool CanPlaceBuilding(BuildingType type, int tx, int ty)
        {
            BuildingSpec spec = GameCatalog.GetBuilding(type);
            for (int y = ty; y < ty + spec.HeightTiles; y++)
            {
                for (int x = tx; x < tx + spec.WidthTiles; x++)
                {
                    if (!InBounds(x, y)) return false;
                    int idx = Index(x, y);
                    if (BuildingOccupancy[idx] >= 0) return false;
                    TileKind kind = Tiles[idx];
                    if (kind != TileKind.Grass && kind != TileKind.Dirt) return false;
                }
            }
            // Enforce a 1-tile clearance buffer around Ore veins so buildings never clip crystals
            for (int y = ty - 1; y <= ty + spec.HeightTiles; y++)
            {
                for (int x = tx - 1; x <= tx + spec.WidthTiles; x++)
                {
                    if (!InBounds(x, y)) continue;
                    if (Tiles[Index(x, y)] == TileKind.OreVein) return false;
                }
            }
            return true;
        }

        public void SetBuildingOccupancy(int buildingId, int tx, int ty, int w, int h)
        {
            for (int y = ty; y < ty + h; y++)
                for (int x = tx; x < tx + w; x++)
                    if (InBounds(x, y)) BuildingOccupancy[Index(x, y)] = buildingId;
        }

        public void ClearBuildingOccupancy(int buildingId, int tx, int ty, int w, int h)
        {
            for (int y = ty; y < ty + h; y++)
                for (int x = tx; x < tx + w; x++)
                    if (InBounds(x, y) && BuildingOccupancy[Index(x, y)] == buildingId)
                        BuildingOccupancy[Index(x, y)] = -1;
        }

        public Int2? FindNearestResourceTile(Vec2 fromPos, TileKind resourceKind, int maxSearchRadiusTiles = 32)
        {
            Int2 origin = WorldToTile(fromPos);
            Int2? best = null;
            float bestDistSq = float.MaxValue;

            for (int r = 1; r <= maxSearchRadiusTiles; r++)
            {
                int minX = Math.Max(0, origin.X - r);
                int maxX = Math.Min(Width - 1, origin.X + r);
                int minY = Math.Max(0, origin.Y - r);
                int maxY = Math.Min(Height - 1, origin.Y + r);

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        if (x != minX && x != maxX && y != minY && y != maxY) continue;
                        int idx = Index(x, y);
                        if (Tiles[idx] == resourceKind && TileResource[idx] > 0)
                        {
                            float dx = x - origin.X;
                            float dy = y - origin.Y;
                            float d2 = dx * dx + dy * dy;
                            if (d2 < bestDistSq) { bestDistSq = d2; best = new Int2(x, y); }
                        }
                    }
                }
                if (best.HasValue && r > MathF.Sqrt(bestDistSq) + 2f) break;
            }
            return best;
        }

        public Int2 FindNearestWalkableTile(int tx, int ty, int maxRadius = 10, int ignoreBuildingId = -1)
        {
            tx = Math.Clamp(tx, 0, Width - 1);
            ty = Math.Clamp(ty, 0, Height - 1);
            if (IsWalkableIgnoringBuilding(tx, ty, ignoreBuildingId)) return new Int2(tx, ty);

            for (int r = 1; r <= maxRadius; r++)
            {
                Int2 best = new(tx, ty);
                float bestDist = float.MaxValue;
                bool found = false;
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Abs(dx) != r && Math.Abs(dy) != r) continue;
                        int nx = tx + dx, ny = ty + dy;
                        if (!IsWalkableIgnoringBuilding(nx, ny, ignoreBuildingId)) continue;
                        float d2 = dx * dx + dy * dy;
                        if (d2 < bestDist) { bestDist = d2; best = new Int2(nx, ny); found = true; }
                    }
                }
                if (found) return best;
            }
            return new Int2(tx, ty);
        }

        public void GenerateSkirmishMap(int seed = 1337, MapPreset preset = MapPreset.TwinFords)
        {
            Seed = seed;
            Preset = preset;
            Random rng = new(seed + (int)preset * 97);
            Array.Fill(Tiles, TileKind.Grass);
            Array.Fill(TileResource, 0);
            Array.Fill(BuildingOccupancy, -1);
            Array.Fill(FogOfWar, FogState.Unexplored);
            NeutralCampTiles.Clear();
            ExpansionOreTiles.Clear();
            ChangedTiles.Clear();
            DepletedForestTiles.Clear();
            DepletedOreTiles.Clear();

            for (int x = 0; x < Width; x++) { SetTile(x, 0, TileKind.Stone); SetTile(x, Height - 1, TileKind.Stone); }
            for (int y = 0; y < Height; y++) { SetTile(0, y, TileKind.Stone); SetTile(Width - 1, y, TileKind.Stone); }

            // Scatter forest groves
            int groveCount = preset == MapPreset.ShatteredHighland ? 34 : 42;
            for (int i = 0; i < groveCount; i++)
            {
                int cx = rng.Next(4, Width - 4);
                int cy = rng.Next(4, Height - 4);
                PaintEllipse(cx, cy, 2.0f + (float)rng.NextDouble() * 3.0f, 2.0f + (float)rng.NextDouble() * 2.5f, TileKind.Forest, 120, 0.72f, rng);
            }

            // Scatter natural dirt clearings
            for (int i = 0; i < 16; i++)
            {
                int cx = rng.Next(6, Width - 6);
                int cy = rng.Next(6, Height - 6);
                PaintEllipse(cx, cy, 2.5f + (float)rng.NextDouble() * 2.4f, 2.0f + (float)rng.NextDouble() * 2f, TileKind.Dirt, 0, 0.65f, rng);
            }

            PlayerKeepTile = new Int2(7, 34);
            EnemyKeepTile = new Int2(53, 7);

            if (preset == MapPreset.TwinFords)
            {
                for (int x = 4; x < Width - 4; x++)
                {
                    float t = (x - 4f) / (Width - 8f);
                    int cy = (int)MathF.Round(6f + t * (Height - 12f) + MathF.Sin(t * MathF.PI * 2.5f) * 3.2f);
                    for (int w = -1; w <= 1; w++)
                        if (cy + w > 2 && cy + w < Height - 3) SetTile(x, cy + w, TileKind.Water);
                }
                CarveFord(20, 16, 4);
                CarveFord(31, 21, 3);
                CarveFord(42, 27, 4);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y), new Int2(20, 16), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y + 1), new Int2(31, 21), 2);
                CarveRoad(new Int2(31, 21), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(20, 16), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 4, PlayerKeepTile.Y + 2), new Int2(42, 27), 1);
                CarveRoad(new Int2(42, 27), new Int2(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 4), 1);
            }
            else if (preset == MapPreset.ShatteredHighland)
            {
                // Rocky highland ridges with wide flanking canyons and a central quarry
                PaintEllipse(22, 22, 4.5f, 3.5f, TileKind.Stone, 0, 0.90f, rng);
                PaintEllipse(41, 21, 4.5f, 3.5f, TileKind.Stone, 0, 0.90f, rng);
                CarveClearing(31, 22, 6.2f);
                PaintOreVein(31, 21, 4);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y), new Int2(16, 14), 2);
                CarveRoad(new Int2(16, 14), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y + 1), new Int2(31, 22), 2);
                CarveRoad(new Int2(31, 22), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 4, PlayerKeepTile.Y + 1), new Int2(46, 30), 2);
                CarveRoad(new Int2(46, 30), new Int2(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 3), 2);
            }
            else if (preset == MapPreset.ObsidianCaldera)
            {
                // Twin volcanic stone caldera ridges surrounding a rich central Ore plateau
                int cx = 31, cy = 22;
                PaintEllipse(20, 14, 5.2f, 3.2f, TileKind.Stone, 0, 0.92f, rng);
                PaintEllipse(42, 30, 5.2f, 3.2f, TileKind.Stone, 0, 0.92f, rng);
                PaintEllipse(cx, cy, 4.8f, 3.8f, TileKind.Dirt, 0, 0.95f, rng);
                CarveClearing(cx, cy, 7.2f);
                PaintOreVein(cx - 2, cy, 3);
                PaintOreVein(cx + 2, cy - 1, 3);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y), new Int2(cx, cy), 2);
                CarveRoad(new Int2(cx, cy), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 2, PlayerKeepTile.Y - 2), new Int2(16, 8), 2);
                CarveRoad(new Int2(16, 8), new Int2(EnemyKeepTile.X - 2, EnemyKeepTile.Y + 1), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 4, PlayerKeepTile.Y + 2), new Int2(46, 36), 2);
                CarveRoad(new Int2(46, 36), new Int2(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 4), 2);
            }
            else // CrownBasin
            {
                // Ring moat surrounding a sacred central island clearing
                int cx = 31, cy = 22;
                for (int y = 9; y <= 35; y++)
                {
                    for (int x = 18; x <= 44; x++)
                    {
                        float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        if (d >= 6.8f && d <= 9.6f) SetTile(x, y, TileKind.Water);
                    }
                }
                CarveClearing(cx, cy, 6.5f);
                PaintOreVein(cx - 1, cy - 1, 4);
                CarveFord(cx - 8, cy, 3);
                CarveFord(cx + 8, cy, 3);
                CarveFord(cx, cy - 8, 3);
                CarveFord(cx, cy + 8, 3);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y), new Int2(cx - 8, cy), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 4, PlayerKeepTile.Y + 2), new Int2(cx, cy + 8), 2);
                CarveRoad(new Int2(cx - 8, cy), new Int2(cx + 8, cy), 2);
                CarveRoad(new Int2(cx, cy - 8), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(cx + 8, cy), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 3), 2);
            }

            // Key base clearings & guaranteed resources
            CarveClearing(PlayerKeepTile.X + 1, PlayerKeepTile.Y + 1, 9.5f);
            CarveClearing(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 1, 9.5f);

            PaintCluster(3, 27, 3, 4, TileKind.Forest, 140);
            PaintCluster(15, 39, 3, 2, TileKind.Forest, 140);
            PaintOreVein(4, 39, 3);
            PaintOreVein(13, 31, 2);

            PaintCluster(57, 14, 3, 4, TileKind.Forest, 140);
            PaintCluster(45, 3, 3, 2, TileKind.Forest, 140);
            PaintOreVein(58, 4, 3);
            PaintOreVein(48, 12, 2);

            // 4 Neutral Relic Camps guarding contested Ore expansions
            Int2[] camps = { new(16, 13), new(45, 31), new(31, 22), new(22, 34) };
            foreach (var camp in camps)
            {
                CarveClearing(camp.X, camp.Y, 4.8f);
                PaintOreVein(camp.X - 1, camp.Y - 1, 2);
                NeutralCampTiles.Add(camp);
                ExpansionOreTiles.Add(camp);
            }

            CarveClearing(PlayerKeepTile.X + 1, PlayerKeepTile.Y + 1, 5.5f);
            CarveClearing(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 1, 5.5f);

            FullTerrainRebuildNeeded = true;
            TerrainDirty = true;
            FogDirty = true;
        }

        private void PaintEllipse(int cx, int cy, float rx, float ry, TileKind kind, int resource, float density, Random rng)
        {
            int x0 = Math.Max(1, (int)MathF.Floor(cx - rx));
            int x1 = Math.Min(Width - 2, (int)MathF.Ceiling(cx + rx));
            int y0 = Math.Max(1, (int)MathF.Floor(cy - ry));
            int y1 = Math.Min(Height - 2, (int)MathF.Ceiling(cy + ry));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x - cx) / rx, ny = (y - cy) / ry;
                    if (nx * nx + ny * ny <= 1f && rng.NextDouble() < density)
                        SetTile(x, y, kind, resource);
                }
        }

        private void PaintCluster(int startX, int startY, int w, int h, TileKind kind, int resource)
        {
            for (int y = startY; y < startY + h; y++)
                for (int x = startX; x < startX + w; x++)
                    if (x > 0 && y > 0 && x < Width - 1 && y < Height - 1) SetTile(x, y, kind, resource);
        }

        private void PaintOreVein(int tx, int ty, int count)
        {
            int[][] offsets = { new[] { 0, 0 }, new[] { 1, 0 }, new[] { 0, 1 }, new[] { 1, 1 } };
            for (int i = 0; i < Math.Min(count, offsets.Length); i++)
            {
                int x = tx + offsets[i][0], y = ty + offsets[i][1];
                if (x > 0 && y > 0 && x < Width - 1 && y < Height - 1) SetTile(x, y, TileKind.OreVein, 520);
            }
        }

        private void CarveClearing(int cx, int cy, float radius)
        {
            int r = (int)MathF.Ceiling(radius);
            for (int y = Math.Max(1, cy - r); y <= Math.Min(Height - 2, cy + r); y++)
                for (int x = Math.Max(1, cx - r); x <= Math.Min(Width - 2, cx + r); x++)
                {
                    float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (d <= radius) SetTile(x, y, d < radius * 0.48f ? TileKind.Dirt : TileKind.Grass, 0);
                }
        }

        private void CarveFord(int cx, int cy, int radius)
        {
            for (int y = Math.Max(1, cy - radius); y <= Math.Min(Height - 2, cy + radius); y++)
                for (int x = Math.Max(1, cx - radius); x <= Math.Min(Width - 2, cx + radius); x++)
                    if (Math.Abs(x - cx) + Math.Abs(y - cy) <= radius + 2) SetTile(x, y, TileKind.Dirt, 0);
        }

        private void CarveRoad(Int2 a, Int2 b, int halfWidth)
        {
            int steps = Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
            if (steps == 0) return;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int cx = (int)MathF.Round(a.X + (b.X - a.X) * t);
                int cy = (int)MathF.Round(a.Y + (b.Y - a.Y) * t);
                for (int dy = -halfWidth; dy <= halfWidth; dy++)
                    for (int dx = -halfWidth; dx <= halfWidth; dx++)
                    {
                        int x = cx + dx, y = cy + dy;
                        if (x > 1 && y > 1 && x < Width - 2 && y < Height - 2)
                        {
                            TileKind cur = GetTile(x, y);
                            if (cur == TileKind.Forest || cur == TileKind.Water || cur == TileKind.Stone || (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1))
                                SetTile(x, y, Math.Abs(dx) + Math.Abs(dy) <= 1 ? TileKind.Dirt : TileKind.Grass, 0);
                        }
                    }
            }
        }

        public void BeginFogUpdate()
        {
            for (int i = 0; i < FogOfWar.Length; i++)
                if (FogOfWar[i] == FogState.Visible) FogOfWar[i] = FogState.Explored;
            FogDirty = true;
        }

        public void RevealCircle(Vec2 worldPos, float radiusTiles)
        {
            Int2 center = WorldToTile(worldPos);
            int r = (int)MathF.Ceiling(radiusTiles);
            float r2 = radiusTiles * radiusTiles;
            int minX = Math.Max(0, center.X - r), maxX = Math.Min(Width - 1, center.X + r);
            int minY = Math.Max(0, center.Y - r), maxY = Math.Min(Height - 1, center.Y + r);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    if ((x - center.X) * (x - center.X) + (y - center.Y) * (y - center.Y) <= r2)
                        FogOfWar[Index(x, y)] = FogState.Visible;
        }

        private readonly float[] _gScore = new float[DefaultWidth * DefaultHeight];
        private readonly int[] _cameFrom = new int[DefaultWidth * DefaultHeight];
        private readonly int[] _stamp = new int[DefaultWidth * DefaultHeight];
        private readonly bool[] _closed = new bool[DefaultWidth * DefaultHeight];
        private int _currentStamp;

        private static readonly (int dx, int dy, float cost)[] Dirs =
        {
            (1, 0, 1f), (-1, 0, 1f), (0, 1, 1f), (0, -1, 1f),
            (1, 1, 1.414f), (-1, 1, 1.414f), (1, -1, 1.414f), (-1, -1, 1.414f)
        };

        public List<Vec2> FindPath(Vec2 from, Vec2 to, int maxExpansions = 650, int ignoreBuildingId = -1)
        {
            List<Vec2> result = new();
            Int2 start = WorldToTile(from);
            Int2 goal = WorldToTile(to);
            if (!IsWalkableIgnoringBuilding(start.X, start.Y, ignoreBuildingId))
                start = FindNearestWalkableTile(start.X, start.Y, 6, ignoreBuildingId);
            if (!IsWalkableIgnoringBuilding(goal.X, goal.Y, ignoreBuildingId))
                goal = FindNearestWalkableTile(goal.X, goal.Y, 8, ignoreBuildingId);
            if (start == goal || Width * Height != _gScore.Length)
            {
                result.Add(TileToWorldCenter(goal.X, goal.Y));
                return result;
            }

            _currentStamp++;
            if (_currentStamp >= int.MaxValue - 2) { Array.Clear(_stamp); _currentStamp = 1; }

            PriorityQueue<int, float> open = new();
            int startIdx = Index(start.X, start.Y), goalIdx = Index(goal.X, goal.Y);
            _stamp[startIdx] = _currentStamp; _gScore[startIdx] = 0f; _cameFrom[startIdx] = -1; _closed[startIdx] = false;
            open.Enqueue(startIdx, Heuristic(start.X, start.Y, goal.X, goal.Y));

            int bestIdx = startIdx;
            float bestH = Heuristic(start.X, start.Y, goal.X, goal.Y);
            int expansions = 0;

            while (open.Count > 0 && expansions < maxExpansions)
            {
                int current = open.Dequeue();
                if (_closed[current]) continue;
                _closed[current] = true;
                expansions++;
                if (current == goalIdx) { bestIdx = goalIdx; break; }

                int cx = current % Width, cy = current / Width;
                float ch = Heuristic(cx, cy, goal.X, goal.Y);
                if (ch < bestH) { bestH = ch; bestIdx = current; }

                float curG = _gScore[current];
                for (int i = 0; i < Dirs.Length; i++)
                {
                    int dx = Dirs[i].dx, dy = Dirs[i].dy, nx = cx + dx, ny = cy + dy;
                    if (!IsWalkableIgnoringBuilding(nx, ny, ignoreBuildingId)) continue;
                    if (dx != 0 && dy != 0 && (!IsWalkableIgnoringBuilding(cx + dx, cy, ignoreBuildingId) || !IsWalkableIgnoringBuilding(cx, cy + dy, ignoreBuildingId)))
                        continue;

                    int nIdx = Index(nx, ny);
                    if (_stamp[nIdx] == _currentStamp && _closed[nIdx]) continue;
                    float tentativeG = curG + Dirs[i].cost;
                    if (_stamp[nIdx] != _currentStamp || tentativeG < _gScore[nIdx])
                    {
                        _stamp[nIdx] = _currentStamp; _closed[nIdx] = false;
                        _cameFrom[nIdx] = current; _gScore[nIdx] = tentativeG;
                        open.Enqueue(nIdx, tentativeG + Heuristic(nx, ny, goal.X, goal.Y) * 1.05f);
                    }
                }
            }

            List<Int2> tiles = new();
            int step = bestIdx;
            while (step >= 0) { tiles.Add(new Int2(step % Width, step / Width)); step = _cameFrom[step]; }
            tiles.Reverse();
            for (int i = tiles.Count > 1 ? 1 : 0; i < tiles.Count; i++)
            {
                if (result.Count >= 1 && i < tiles.Count - 1)
                {
                    Int2 prev = tiles[i - 1], curr = tiles[i], next = tiles[i + 1];
                    if ((curr.X - prev.X) == (next.X - curr.X) && (curr.Y - prev.Y) == (next.Y - curr.Y)) continue;
                }
                result.Add(TileToWorldCenter(tiles[i].X, tiles[i].Y));
            }
            return result;
        }

        public void RevealAll()
        {
            Array.Fill(FogOfWar, FogState.Visible);
            FogDirty = true;
        }

        public bool IsProtectedSpawnTile(int tx, int ty)
        {
            if (Math.Abs(tx - PlayerKeepTile.X) <= 3 && Math.Abs(ty - PlayerKeepTile.Y) <= 3) return true;
            if (Math.Abs(tx - EnemyKeepTile.X) <= 3 && Math.Abs(ty - EnemyKeepTile.Y) <= 3) return true;
            return false;
        }

        public bool PaintTileBrush(int cx, int cy, TileKind kind, int radius = 0)
        {
            int r = Math.Clamp(radius, 0, 3);
            int resAmt = kind == TileKind.Forest ? 180 : (kind == TileKind.OreVein ? 320 : 0);
            bool changed = false;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    int tx = cx + dx, ty = cy + dy;
                    if (tx <= 1 || ty <= 1 || tx >= Width - 2 || ty >= Height - 2) continue;
                    if (IsProtectedSpawnTile(tx, ty)) continue;
                    int idx = Index(tx, ty);
                    if (Tiles[idx] == kind && TileResource[idx] == resAmt) continue;
                    Tiles[idx] = kind;
                    TileResource[idx] = resAmt;
                    changed = true;
                }
            }
            if (changed)
            {
                TerrainDirty = true;
                FullTerrainRebuildNeeded = true;
            }
            return changed;
        }

        private static char TileToCode(TileKind k) => k switch
        {
            TileKind.Grass => 'G',
            TileKind.Dirt => 'D',
            TileKind.Forest => 'F',
            TileKind.OreVein => 'O',
            TileKind.Water => 'W',
            TileKind.Stone => 'S',
            _ => 'G'
        };

        private static TileKind CodeToTile(char c) => c switch
        {
            'D' => TileKind.Dirt,
            'F' => TileKind.Forest,
            'O' => TileKind.OreVein,
            'W' => TileKind.Water,
            'S' => TileKind.Stone,
            _ => TileKind.Grass
        };

        public string EncodeCustomMapCode()
        {
            var baseMap = new WorldMap(Width, Height);
            baseMap.GenerateSkirmishMap(Seed, Preset);
            var sb = new System.Text.StringBuilder(256);
            sb.Append($"FLMAP1:{(int)Preset}:{Seed}:");
            for (int y = 2; y < Height - 2; y++)
            {
                for (int x = 2; x < Width - 2; x++)
                {
                    int idx = Index(x, y);
                    if (Tiles[idx] != baseMap.Tiles[idx])
                    {
                        sb.Append(x.ToString("X"));
                        sb.Append(',');
                        sb.Append(y.ToString("X"));
                        sb.Append(',');
                        sb.Append(TileToCode(Tiles[idx]));
                        sb.Append(';');
                    }
                }
            }
            return sb.ToString();
        }

        public bool TryApplyCustomMapCode(string code, out int parsedSeed, out MapPreset parsedPreset)
        {
            parsedSeed = Seed;
            parsedPreset = Preset;
            if (string.IsNullOrWhiteSpace(code)) return false;
            string trimmed = code.Trim();

            if (int.TryParse(trimmed, out int rawSeed))
            {
                parsedSeed = Math.Clamp(rawSeed, 1, 9999999);
                GenerateSkirmishMap(parsedSeed, Preset);
                TerrainDirty = true;
                FullTerrainRebuildNeeded = true;
                return true;
            }

            if (!trimmed.StartsWith("FLMAP1:", StringComparison.Ordinal)) return false;
            var parts = trimmed.Split(':', 4);
            if (parts.Length < 4) return false;
            if (!int.TryParse(parts[1], out int pInt) || pInt < 0 || pInt > 3) return false;
            if (!int.TryParse(parts[2], out int sInt)) return false;
            parsedPreset = (MapPreset)pInt;
            parsedSeed = Math.Clamp(sInt, 1, 9999999);
            GenerateSkirmishMap(parsedSeed, parsedPreset);

            if (!string.IsNullOrEmpty(parts[3]))
            {
                var edits = parts[3].Split(';', StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < edits.Length; i++)
                {
                    var tok = edits[i].Split(',');
                    if (tok.Length != 3 || tok[2].Length != 1) continue;
                    if (!int.TryParse(tok[0], System.Globalization.NumberStyles.HexNumber, null, out int tx)) continue;
                    if (!int.TryParse(tok[1], System.Globalization.NumberStyles.HexNumber, null, out int ty)) continue;
                    PaintTileBrush(tx, ty, CodeToTile(tok[2][0]), 0);
                }
            }
            TerrainDirty = true;
            FullTerrainRebuildNeeded = true;
            return true;
        }

        private static float Heuristic(int ax, int ay, int bx, int by)
        {
            float dx = Math.Abs(ax - bx), dy = Math.Abs(ay - by);
            return (dx + dy) + (1.414f - 2f) * Math.Min(dx, dy);
        }
    }
}
