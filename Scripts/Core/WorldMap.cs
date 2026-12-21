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
        public bool FogDirty { get; set; } = true;

        public Int2 PlayerKeepTile { get; private set; }
        public Int2 EnemyKeepTile { get; private set; }
        public List<Int2> NeutralCampTiles { get; } = new();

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
            return true;
        }

        public void SetBuildingOccupancy(int buildingId, int tx, int ty, int w, int h)
        {
            for (int y = ty; y < ty + h; y++)
            {
                for (int x = tx; x < tx + w; x++)
                {
                    if (InBounds(x, y))
                        BuildingOccupancy[Index(x, y)] = buildingId;
                }
            }
        }

        public void ClearBuildingOccupancy(int buildingId, int tx, int ty, int w, int h)
        {
            for (int y = ty; y < ty + h; y++)
            {
                for (int x = tx; x < tx + w; x++)
                {
                    if (InBounds(x, y) && BuildingOccupancy[Index(x, y)] == buildingId)
                        BuildingOccupancy[Index(x, y)] = -1;
                }
            }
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
                            if (d2 < bestDistSq)
                            {
                                bestDistSq = d2;
                                best = new Int2(x, y);
                            }
                        }
                    }
                }
                if (best.HasValue && r > MathF.Sqrt(bestDistSq) + 2f)
                    break;
            }
            return best;
        }

        public Int2 FindNearestWalkableTile(int tx, int ty, int maxRadius = 10, int ignoreBuildingId = -1)
        {
            tx = Math.Clamp(tx, 0, Width - 1);
            ty = Math.Clamp(ty, 0, Height - 1);
            if (IsWalkableIgnoringBuilding(tx, ty, ignoreBuildingId))
                return new Int2(tx, ty);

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
                        int nx = tx + dx;
                        int ny = ty + dy;
                        if (!IsWalkableIgnoringBuilding(nx, ny, ignoreBuildingId)) continue;
                        float d2 = dx * dx + dy * dy;
                        if (d2 < bestDist)
                        {
                            bestDist = d2;
                            best = new Int2(nx, ny);
                            found = true;
                        }
                    }
                }
                if (found) return best;
            }
            return new Int2(tx, ty);
        }

        public void GenerateSkirmishMap(int seed = 1337)
        {
            Random rng = new(seed);
            Array.Fill(Tiles, TileKind.Grass);
            Array.Fill(TileResource, 0);
            Array.Fill(BuildingOccupancy, -1);
            Array.Fill(FogOfWar, FogState.Unexplored);
            NeutralCampTiles.Clear();

            // Outer stone border
            for (int x = 0; x < Width; x++)
            {
                SetTile(x, 0, TileKind.Stone);
                SetTile(x, Height - 1, TileKind.Stone);
            }
            for (int y = 0; y < Height; y++)
            {
                SetTile(0, y, TileKind.Stone);
                SetTile(Width - 1, y, TileKind.Stone);
            }

            // Scatter scenic forest groves across the map (leaving bases clear later)
            for (int i = 0; i < 42; i++)
            {
                int cx = rng.Next(4, Width - 4);
                int cy = rng.Next(4, Height - 4);
                float rx = 2.0f + (float)rng.NextDouble() * 3.0f;
                float ry = 2.0f + (float)rng.NextDouble() * 2.6f;
                PaintEllipse(cx, cy, rx, ry, TileKind.Forest, 110, 0.72f, rng);
            }

            // Scattered dirt roads/patches for natural fantasy look
            for (int i = 0; i < 16; i++)
            {
                int cx = rng.Next(6, Width - 6);
                int cy = rng.Next(6, Height - 6);
                PaintEllipse(cx, cy, 2.5f + (float)rng.NextDouble() * 2.5f, 2.0f + (float)rng.NextDouble() * 2f, TileKind.Dirt, 0, 0.65f, rng);
            }

            // Central diagonal river running NW -> SE with two generous passable fords
            for (int x = 4; x < Width - 4; x++)
            {
                float t = (x - 4f) / (Width - 8f);
                int centerY = (int)MathF.Round(6f + t * (Height - 12f) + MathF.Sin(t * MathF.PI * 2.5f) * 3.2f);
                for (int w = -1; w <= 1; w++)
                {
                    int y = centerY + w;
                    if (y > 2 && y < Height - 3)
                        SetTile(x, y, TileKind.Water);
                }
            }

            // Carve two wide dirt fords across the river (north-mid & south-mid crossings)
            CarveFord(20, 16, 4);
            CarveFord(42, 27, 4);
            // Also ensure a central crossing for bold pushes
            CarveFord(31, 21, 3);

            // Key base clearings
            PlayerKeepTile = new Int2(7, 34);
            EnemyKeepTile = new Int2(53, 7);

            CarveClearing(PlayerKeepTile.X + 1, PlayerKeepTile.Y + 1, 9.5f);
            CarveClearing(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 1, 9.5f);

            // Main road linking bases through the central valley
            CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y), new Int2(20, 16), 2);
            CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y + 1), new Int2(31, 21), 2);
            CarveRoad(new Int2(31, 21), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
            CarveRoad(new Int2(20, 16), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
            CarveRoad(new Int2(PlayerKeepTile.X + 4, PlayerKeepTile.Y + 2), new Int2(42, 27), 1);
            CarveRoad(new Int2(42, 27), new Int2(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 4), 1);

            // Player guaranteed Timber & Ore near Southwest Keep
            PaintCluster(3, 27, 3, 4, TileKind.Forest, 140);
            PaintCluster(15, 39, 3, 2, TileKind.Forest, 140);
            PaintOreVein(4, 39, 3);
            PaintOreVein(13, 31, 2);

            // Enemy guaranteed Timber & Ore near Northeast Keep
            PaintCluster(57, 14, 3, 4, TileKind.Forest, 140);
            PaintCluster(45, 3, 3, 2, TileKind.Forest, 140);
            PaintOreVein(58, 4, 3);
            PaintOreVein(48, 12, 2);

            // Contested expansion Ore Veins & Neutral Raider Camps
            var camp1 = new Int2(16, 13);
            var camp2 = new Int2(45, 31);
            CarveClearing(camp1.X, camp1.Y, 5.2f);
            CarveClearing(camp2.X, camp2.Y, 5.2f);
            PaintOreVein(camp1.X - 2, camp1.Y - 2, 2);
            PaintOreVein(camp2.X + 1, camp2.Y + 1, 2);
            NeutralCampTiles.Add(camp1);
            NeutralCampTiles.Add(camp2);

            // Re-clear immediate base pads so nothing blocks Keep/Hovel placement
            CarveClearing(PlayerKeepTile.X + 1, PlayerKeepTile.Y + 1, 5.5f);
            CarveClearing(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 1, 5.5f);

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
            {
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x - cx) / rx;
                    float ny = (y - cy) / ry;
                    if (nx * nx + ny * ny <= 1f && rng.NextDouble() < density)
                    {
                        SetTile(x, y, kind, resource);
                    }
                }
            }
        }

        private void PaintCluster(int startX, int startY, int w, int h, TileKind kind, int resource)
        {
            for (int y = startY; y < startY + h; y++)
            {
                for (int x = startX; x < startX + w; x++)
                {
                    if (InBounds(x, y) && x > 0 && y > 0 && x < Width - 1 && y < Height - 1)
                        SetTile(x, y, kind, resource);
                }
            }
        }

        private void PaintOreVein(int tx, int ty, int count)
        {
            int[][] offsets =
            {
                new[] { 0, 0 }, new[] { 1, 0 }, new[] { 0, 1 }, new[] { 1, 1 }
            };
            for (int i = 0; i < Math.Min(count, offsets.Length); i++)
            {
                int x = tx + offsets[i][0];
                int y = ty + offsets[i][1];
                if (x > 0 && y > 0 && x < Width - 1 && y < Height - 1)
                    SetTile(x, y, TileKind.OreVein, 520);
            }
        }

        private void CarveClearing(int cx, int cy, float radius)
        {
            int r = (int)MathF.Ceiling(radius);
            for (int y = Math.Max(1, cy - r); y <= Math.Min(Height - 2, cy + r); y++)
            {
                for (int x = Math.Max(1, cx - r); x <= Math.Min(Width - 2, cx + r); x++)
                {
                    float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (d <= radius)
                        SetTile(x, y, d < radius * 0.48f ? TileKind.Dirt : TileKind.Grass, 0);
                }
            }
        }

        private void CarveFord(int cx, int cy, int radius)
        {
            for (int y = Math.Max(1, cy - radius); y <= Math.Min(Height - 2, cy + radius); y++)
            {
                for (int x = Math.Max(1, cx - radius); x <= Math.Min(Width - 2, cx + radius); x++)
                {
                    int d = Math.Abs(x - cx) + Math.Abs(y - cy);
                    if (d <= radius + 2)
                        SetTile(x, y, TileKind.Dirt, 0);
                }
            }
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
                {
                    for (int dx = -halfWidth; dx <= halfWidth; dx++)
                    {
                        int x = cx + dx;
                        int y = cy + dy;
                        if (x > 1 && y > 1 && x < Width - 2 && y < Height - 2)
                        {
                            TileKind cur = GetTile(x, y);
                            if (cur == TileKind.Forest || cur == TileKind.Water || (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1))
                                SetTile(x, y, Math.Abs(dx) + Math.Abs(dy) <= 1 ? TileKind.Dirt : TileKind.Grass, 0);
                        }
                    }
                }
            }
        }

        public void BeginFogUpdate()
        {
            for (int i = 0; i < FogOfWar.Length; i++)
            {
                if (FogOfWar[i] == FogState.Visible)
                    FogOfWar[i] = FogState.Explored;
            }
            FogDirty = true;
        }

        public void RevealCircle(Vec2 worldPos, float radiusTiles)
        {
            Int2 center = WorldToTile(worldPos);
            int r = (int)MathF.Ceiling(radiusTiles);
            float r2 = radiusTiles * radiusTiles;
            int minX = Math.Max(0, center.X - r);
            int maxX = Math.Min(Width - 1, center.X + r);
            int minY = Math.Max(0, center.Y - r);
            int maxY = Math.Min(Height - 1, center.Y + r);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = x - center.X;
                    float dy = y - center.Y;
                    if (dx * dx + dy * dy <= r2)
                        FogOfWar[Index(x, y)] = FogState.Visible;
                }
            }
        }

        // Reusable scratch buffers for zero-churn A* pathfinding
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

            if (start == goal)
            {
                result.Add(TileToWorldCenter(goal.X, goal.Y));
                return result;
            }

            if (Width * Height != _gScore.Length)
            {
                result.Add(TileToWorldCenter(goal.X, goal.Y));
                return result;
            }

            _currentStamp++;
            if (_currentStamp >= int.MaxValue - 2)
            {
                Array.Clear(_stamp);
                _currentStamp = 1;
            }

            PriorityQueue<int, float> open = new();
            int startIdx = Index(start.X, start.Y);
            int goalIdx = Index(goal.X, goal.Y);

            _stamp[startIdx] = _currentStamp;
            _gScore[startIdx] = 0f;
            _cameFrom[startIdx] = -1;
            _closed[startIdx] = false;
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

                if (current == goalIdx)
                {
                    bestIdx = goalIdx;
                    break;
                }

                int cx = current % Width;
                int cy = current / Width;
                float ch = Heuristic(cx, cy, goal.X, goal.Y);
                if (ch < bestH)
                {
                    bestH = ch;
                    bestIdx = current;
                }

                float curG = _gScore[current];
                for (int i = 0; i < Dirs.Length; i++)
                {
                    int dx = Dirs[i].dx;
                    int dy = Dirs[i].dy;
                    int nx = cx + dx;
                    int ny = cy + dy;
                    if (!IsWalkableIgnoringBuilding(nx, ny, ignoreBuildingId)) continue;

                    // Prevent diagonal corner cutting
                    if (dx != 0 && dy != 0)
                    {
                        if (!IsWalkableIgnoringBuilding(cx + dx, cy, ignoreBuildingId) ||
                            !IsWalkableIgnoringBuilding(cx, cy + dy, ignoreBuildingId))
                            continue;
                    }

                    int nIdx = Index(nx, ny);
                    if (_stamp[nIdx] == _currentStamp && _closed[nIdx]) continue;

                    float tentativeG = curG + Dirs[i].cost;
                    if (_stamp[nIdx] != _currentStamp || tentativeG < _gScore[nIdx])
                    {
                        _stamp[nIdx] = _currentStamp;
                        _closed[nIdx] = false;
                        _cameFrom[nIdx] = current;
                        _gScore[nIdx] = tentativeG;
                        float f = tentativeG + Heuristic(nx, ny, goal.X, goal.Y) * 1.05f;
                        open.Enqueue(nIdx, f);
                    }
                }
            }

            // Reconstruct path
            List<Int2> tiles = new();
            int step = bestIdx;
            while (step >= 0)
            {
                tiles.Add(new Int2(step % Width, step / Width));
                step = _cameFrom[step];
            }
            tiles.Reverse();

            // Skip start tile if we have more steps
            int startOffset = tiles.Count > 1 ? 1 : 0;

            // Prune collinear waypoints for cleaner movement
            for (int i = startOffset; i < tiles.Count; i++)
            {
                if (result.Count >= 1 && i < tiles.Count - 1)
                {
                    Int2 prev = tiles[i - 1];
                    Int2 curr = tiles[i];
                    Int2 next = tiles[i + 1];
                    if ((curr.X - prev.X) == (next.X - curr.X) &&
                        (curr.Y - prev.Y) == (next.Y - curr.Y))
                        continue;
                }
                result.Add(TileToWorldCenter(tiles[i].X, tiles[i].Y));
            }

            return result;
        }

        private static float Heuristic(int ax, int ay, int bx, int by)
        {
            float dx = Math.Abs(ax - bx);
            float dy = Math.Abs(ay - by);
            return (dx + dy) + (1.414f - 2f) * Math.Min(dx, dy);
        }
    }
}
