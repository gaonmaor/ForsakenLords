using System;
using System.Collections.Generic;

namespace ForsakenLords.Core
{
    public sealed class WorldMap
    {
        public const int DefaultWidth = 88;
        public const int DefaultHeight = 60;
        public const float TileSize = 48f;

        public static (int width, int height) GetPresetDimensions(MapPreset preset) => preset switch
        {
            MapPreset.ObsidianCaldera => (96, 64),
            MapPreset.SunkenCitadel => (88, 60),
            _ => (DefaultWidth, DefaultHeight)
        };

        public int Width { get; }
        public int Height { get; }
        public float WorldWidth => Width * TileSize;
        public float WorldHeight => Height * TileSize;

        public TileKind[] Tiles { get; }
        public byte[] Elevation { get; }
        public int[] TileResource { get; }
        public int[] BuildingOccupancy { get; }
        public FogState[] FogOfWar { get; }

        private bool _terrainDirty = true;
        public int TerrainVersion { get; private set; } = 1;
        public bool TerrainDirty
        {
            get => _terrainDirty;
            set { _terrainDirty = value; if (value) TerrainVersion++; }
        }
        public bool FullTerrainRebuildNeeded { get; set; } = true;
        public List<Int2> ChangedTiles { get; } = new();
        public List<Int2> DepletedForestTiles { get; } = new();
        public List<Int2> DepletedOreTiles { get; } = new();
        public List<int> DepletedTileIndices { get; } = new();
        public List<(Int2 Tile, byte Kind)> CustomObjectives { get; } = new();
        private readonly List<(TileKind[] Tiles, int[] Resources, List<(Int2 Tile, byte Kind)> Objectives)> _editorUndoStack = new();
        private readonly List<(TileKind[] Tiles, int[] Resources, List<(Int2 Tile, byte Kind)> Objectives)> _editorRedoStack = new();
        public int EditorUndoCount => _editorUndoStack.Count;
        public int EditorRedoCount => _editorRedoStack.Count;

        private (TileKind[] Tiles, int[] Resources, List<(Int2 Tile, byte Kind)> Objectives) CaptureEditorSnapshot()
        {
            var tCopy = new TileKind[Tiles.Length];
            var rCopy = new int[TileResource.Length];
            Array.Copy(Tiles, tCopy, Tiles.Length);
            Array.Copy(TileResource, rCopy, TileResource.Length);
            return (tCopy, rCopy, new List<(Int2 Tile, byte Kind)>(CustomObjectives));
        }

        public void PushEditorUndo()
        {
            _editorUndoStack.Add(CaptureEditorSnapshot());
            if (_editorUndoStack.Count > 20) _editorUndoStack.RemoveAt(0);
            _editorRedoStack.Clear();
        }

        public bool UndoEditorStroke()
        {
            if (_editorUndoStack.Count == 0) return false;
            _editorRedoStack.Add(CaptureEditorSnapshot());
            if (_editorRedoStack.Count > 20) _editorRedoStack.RemoveAt(0);
            var snap = _editorUndoStack[^1];
            _editorUndoStack.RemoveAt(_editorUndoStack.Count - 1);
            Array.Copy(snap.Tiles, Tiles, Math.Min(snap.Tiles.Length, Tiles.Length));
            Array.Copy(snap.Resources, TileResource, Math.Min(snap.Resources.Length, TileResource.Length));
            CustomObjectives.Clear();
            CustomObjectives.AddRange(snap.Objectives);
            BuildElevationMap();
            TerrainDirty = true;
            FullTerrainRebuildNeeded = true;
            return true;
        }

        public bool RedoEditorStroke()
        {
            if (_editorRedoStack.Count == 0) return false;
            _editorUndoStack.Add(CaptureEditorSnapshot());
            if (_editorUndoStack.Count > 20) _editorUndoStack.RemoveAt(0);
            var snap = _editorRedoStack[^1];
            _editorRedoStack.RemoveAt(_editorRedoStack.Count - 1);
            Array.Copy(snap.Tiles, Tiles, Math.Min(snap.Tiles.Length, Tiles.Length));
            Array.Copy(snap.Resources, TileResource, Math.Min(snap.Resources.Length, TileResource.Length));
            CustomObjectives.Clear();
            CustomObjectives.AddRange(snap.Objectives);
            BuildElevationMap();
            TerrainDirty = true;
            FullTerrainRebuildNeeded = true;
            return true;
        }

        public bool StampObjective(int tx, int ty, byte kind)
        {
            if (tx <= 2 || ty <= 2 || tx >= Width - 3 || ty >= Height - 3) return false;
            if (!IsWalkable(tx, ty) || IsProtectedSpawnTile(tx, ty)) return false;
            PushEditorUndo();
            for (int i = CustomObjectives.Count - 1; i >= 0; i--)
                if (Math.Abs(CustomObjectives[i].Tile.X - tx) <= 2 && Math.Abs(CustomObjectives[i].Tile.Y - ty) <= 2)
                    CustomObjectives.RemoveAt(i);
            if (CustomObjectives.Count >= 8) CustomObjectives.RemoveAt(0);
            CustomObjectives.Add((new Int2(tx, ty), kind));
            return true;
        }
        private bool _fogDirty = true;
        public int FogVersion { get; private set; } = 1;
        public bool FogDirty
        {
            get => _fogDirty;
            set { _fogDirty = value; if (value) FogVersion++; }
        }

        public MapPreset Preset { get; private set; } = MapPreset.TwinFords;
        public int Seed { get; private set; } = 1337;
        public Int2 PlayerKeepTile { get; private set; }
        public Int2 EnemyKeepTile { get; private set; }
        public List<Int2> NeutralCampTiles { get; } = new();
        public List<Int2> ExpansionOreTiles { get; } = new();
        public List<MapLandmark> Landmarks { get; } = new();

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
            Elevation = new byte[total];
            Array.Fill(Elevation, (byte)1);
            TileResource = new int[total];
            BuildingOccupancy = new int[total];
            FogOfWar = new FogState[total];
            Array.Fill(BuildingOccupancy, -1);
            _gScore = new float[total];
            _cameFrom = new int[total];
            _stamp = new int[total];
            _closed = new bool[total];
            _tileCongestion = new byte[total];
            _open = new PriorityQueue<int, float>(256);
        }

        public bool InBounds(int tx, int ty) => tx >= 0 && ty >= 0 && tx < Width && ty < Height;
        public int Index(int tx, int ty) => ty * Width + tx;

        public TileKind GetTile(int tx, int ty) => InBounds(tx, ty) ? Tiles[Index(tx, ty)] : TileKind.Stone;
        public byte GetElevation(int tx, int ty) => InBounds(tx, ty) ? Elevation[Index(tx, ty)] : (byte)1;
        public byte GetElevationAt(Vec2 worldPos) { var t = WorldToTile(worldPos); return GetElevation(t.X, t.Y); }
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
            return kind == TileKind.Grass || kind == TileKind.Dirt || kind == TileKind.Bridge;
        }

        public bool IsWalkableIgnoringBuilding(int tx, int ty, int ignoreBuildingId)
        {
            if (!InBounds(tx, ty)) return false;
            int idx = Index(tx, ty);
            int occ = BuildingOccupancy[idx];
            if (occ >= 0 && occ != ignoreBuildingId) return false;
            TileKind kind = Tiles[idx];
            return kind == TileKind.Grass || kind == TileKind.Dirt || kind == TileKind.Bridge;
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
                DepletedTileIndices.Add(idx);
                TerrainDirty = true;
            }
            return taken;
        }

        public bool CanPlaceBuilding(BuildingType type, int tx, int ty) => CheckCanPlaceBuilding(type, tx, ty, out _);

        public bool CheckCanPlaceBuilding(BuildingType type, int tx, int ty, out string reason)
        {
            reason = "";
            BuildingSpec spec = GameCatalog.GetBuilding(type);
            for (int y = ty; y < ty + spec.HeightTiles; y++)
            {
                for (int x = tx; x < tx + spec.WidthTiles; x++)
                {
                    if (!InBounds(x, y)) { reason = "Outside map bounds"; return false; }
                    int idx = Index(x, y);
                    if (BuildingOccupancy[idx] >= 0) { reason = "Blocked by structure"; return false; }
                    TileKind kind = Tiles[idx];
                    if (kind != TileKind.Grass && kind != TileKind.Dirt)
                    {
                        reason = kind switch
                        {
                            TileKind.Water => "Cannot build on water",
                            TileKind.Forest => "Clear forest first",
                            TileKind.OreVein => "Cannot build on Ore Vein",
                            TileKind.Bridge => "Cannot build on bridge",
                            _ => "Blocked terrain"
                        };
                        return false;
                    }
                }
            }
            // Enforce a 1-tile clearance buffer around Ore veins so buildings never clip crystals
            for (int y = ty - 1; y <= ty + spec.HeightTiles; y++)
            {
                for (int x = tx - 1; x <= tx + spec.WidthTiles; x++)
                {
                    if (!InBounds(x, y)) continue;
                    if (Tiles[Index(x, y)] == TileKind.OreVein) { reason = "Keep 1-tile buffer from Ore"; return false; }
                }
            }
            return true;
        }

        public bool HasBuildingClearanceGap(BuildingType type, int tx, int ty)
        {
            BuildingSpec spec = GameCatalog.GetBuilding(type);
            for (int y = ty - 1; y <= ty + spec.HeightTiles; y++)
            {
                for (int x = tx - 1; x <= tx + spec.WidthTiles; x++)
                {
                    if (!InBounds(x, y)) continue;
                    if (BuildingOccupancy[Index(x, y)] >= 0) return false;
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

        public Int2? FindNearestResourceTile(Vec2 fromPos, TileKind resourceKind, int maxSearchRadiusTiles = 32, Func<Int2, int>? workerOccupancyFn = null, Func<Int2, bool>? isUnsafeFn = null)
        {
            Int2 origin = WorldToTile(fromPos);
            Int2? best = null;
            float bestScore = float.MaxValue;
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
                            if (!HasAdjacentWalkable(x, y)) continue; // Never trap workers on unreachable interior forest tiles!
                            Int2 cand = new(x, y);
                            if (isUnsafeFn != null && isUnsafeFn(cand)) continue;
                            float dx = x - origin.X;
                            float dy = y - origin.Y;
                            float d2 = dx * dx + dy * dy;
                            float dist = MathF.Sqrt(d2);
                            int occ = workerOccupancyFn != null ? workerOccupancyFn(cand) : 0;
                            float score = dist + Math.Max(0, occ - 1) * 1.4f;
                            if (score < bestScore) { bestScore = score; bestDistSq = d2; best = cand; }
                        }
                    }
                }
                if (best.HasValue && r > bestScore + 2f) break;
            }
            return best;
        }

        public Int2 FindNearestWalkableTile(int tx, int ty, int maxRadius = 10, int ignoreBuildingId = -1, Int2? biasFrom = null)
        {
            tx = Math.Clamp(tx, 0, Width - 1);
            ty = Math.Clamp(ty, 0, Height - 1);
            if (IsWalkableIgnoringBuilding(tx, ty, ignoreBuildingId)) return new Int2(tx, ty);

            for (int r = 1; r <= maxRadius; r++)
            {
                Int2 best = new(tx, ty);
                float bestDist = float.MaxValue;
                float bestBias = float.MaxValue;
                bool found = false;
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Abs(dx) != r && Math.Abs(dy) != r) continue;
                        int nx = tx + dx, ny = ty + dy;
                        if (!IsWalkableIgnoringBuilding(nx, ny, ignoreBuildingId)) continue;
                        float d2 = dx * dx + dy * dy;
                        float b2 = biasFrom.HasValue
                            ? (nx - biasFrom.Value.X) * (nx - biasFrom.Value.X) + (ny - biasFrom.Value.Y) * (ny - biasFrom.Value.Y)
                            : 0f;
                        if (d2 < bestDist - 0.01f || (MathF.Abs(d2 - bestDist) <= 0.01f && b2 < bestBias))
                        {
                            bestDist = d2;
                            bestBias = b2;
                            best = new Int2(nx, ny);
                            found = true;
                        }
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
            Landmarks.Clear();
            ChangedTiles.Clear();
            DepletedForestTiles.Clear();
            DepletedOreTiles.Clear();
            DepletedTileIndices.Clear();
            CustomObjectives.Clear();
            _editorUndoStack.Clear();
            _editorRedoStack.Clear();

            for (int x = 0; x < Width; x++) { SetTile(x, 0, TileKind.Stone); SetTile(x, Height - 1, TileKind.Stone); }
            for (int y = 0; y < Height; y++) { SetTile(0, y, TileKind.Stone); SetTile(Width - 1, y, TileKind.Stone); }

            // Scatter lush forest groves scaled to larger 88x60 / 96x64 maps
            int groveCount = preset == MapPreset.ShatteredHighland ? 56 : 66;
            for (int i = 0; i < groveCount; i++)
            {
                int cx = rng.Next(4, Width - 4);
                int cy = rng.Next(4, Height - 4);
                PaintEllipse(cx, cy, 2.2f + (float)rng.NextDouble() * 3.4f, 2.0f + (float)rng.NextDouble() * 2.8f, TileKind.Forest, 120, 0.72f, rng);
            }

            // Scatter natural dirt clearings
            for (int i = 0; i < 24; i++)
            {
                int cx = rng.Next(6, Width - 6);
                int cy = rng.Next(6, Height - 6);
                PaintEllipse(cx, cy, 2.5f + (float)rng.NextDouble() * 2.8f, 2.0f + (float)rng.NextDouble() * 2.4f, TileKind.Dirt, 0, 0.65f, rng);
            }

            PlayerKeepTile = new Int2(8, Height - 11);
            EnemyKeepTile = new Int2(Width - 12, 8);
            int midX = Width / 2;
            int midY = Height / 2;

            if (preset == MapPreset.TwinFords)
            {
                int TwinFordRiverY(int x)
                {
                    float t = (x - 4f) / (Width - 8f);
                    return (int)MathF.Round(7f + t * (Height - 14f) + MathF.Sin(t * MathF.PI * 2.5f) * 4.2f);
                }
                for (int x = 4; x < Width - 4; x++)
                {
                    int cy = TwinFordRiverY(x);
                    for (int w = -1; w <= 1; w++)
                        if (cy + w > 2 && cy + w < Height - 3) SetTile(x, cy + w, TileKind.Water);
                }
                int bx1 = (int)(Width * 0.30f), by1 = TwinFordRiverY(bx1);
                int bx2 = midX, by2 = TwinFordRiverY(bx2);
                int bx3 = (int)(Width * 0.70f), by3 = TwinFordRiverY(bx3);
                CarveBridge(bx1, by1, 3);
                CarveBridge(bx2, by2, 3);
                CarveBridge(bx3, by3, 3);
                // Flanking Cliff bluffs creating tactical choke approaches
                PaintEllipse((int)(Width * 0.22f), (int)(Height * 0.20f), 3.4f, 2.4f, TileKind.Cliff, 0, 0.90f, rng);
                PaintEllipse((int)(Width * 0.78f), (int)(Height * 0.80f), 3.4f, 2.4f, TileKind.Cliff, 0, 0.90f, rng);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y), new Int2(bx1, by1), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y + 1), new Int2(bx2, by2), 2);
                CarveRoad(new Int2(bx2, by2), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(bx1, by1), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 4, PlayerKeepTile.Y + 2), new Int2(bx3, by3), 1);
                CarveRoad(new Int2(bx3, by3), new Int2(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 4), 1);
                Landmarks.Add(new MapLandmark(LandmarkKind.Watermill, TileToWorldCenter(bx1 - 4, by1 + 3)));
                Landmarks.Add(new MapLandmark(LandmarkKind.Watermill, TileToWorldCenter(bx3 + 4, by3 - 3)));
            }
            else if (preset == MapPreset.ShatteredHighland)
            {
                // Towering Cliff ridges with wide canyon passes and central Ore plateau
                PaintEllipse((int)(Width * 0.34f), midY, 5.2f, 4.2f, TileKind.Cliff, 0, 0.92f, rng);
                PaintEllipse((int)(Width * 0.66f), midY - 1, 5.2f, 4.2f, TileKind.Cliff, 0, 0.92f, rng);
                CarveClearing(midX, midY, 7.2f);
                PaintOreVein(midX - 1, midY - 1, 4);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y), new Int2((int)(Width * 0.24f), (int)(Height * 0.28f)), 2);
                CarveRoad(new Int2((int)(Width * 0.24f), (int)(Height * 0.28f)), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y + 1), new Int2(midX, midY), 2);
                CarveRoad(new Int2(midX, midY), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 4, PlayerKeepTile.Y + 1), new Int2((int)(Width * 0.76f), (int)(Height * 0.72f)), 2);
                CarveRoad(new Int2((int)(Width * 0.76f), (int)(Height * 0.72f)), new Int2(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 3), 2);
            }
            else if (preset == MapPreset.ObsidianCaldera)
            {
                // Glowing Lava moat channels crossed by 3 fortified stone Bridges surrounding volcanic Ore crater!
                PaintEllipse((int)(Width * 0.30f), (int)(Height * 0.28f), 6.2f, 3.8f, TileKind.Cliff, 0, 0.92f, rng);
                PaintEllipse((int)(Width * 0.70f), (int)(Height * 0.72f), 6.2f, 3.8f, TileKind.Cliff, 0, 0.92f, rng);
                for (int y = midY - 15; y <= midY + 15; y++)
                {
                    for (int x = midX - 16; x <= midX + 16; x++)
                    {
                        float d = MathF.Sqrt((x - midX) * (x - midX) + (y - midY) * (y - midY));
                        if (d >= 9.0f && d <= 12.2f) SetTile(x, y, TileKind.Lava);
                    }
                }
                CarveClearing(midX, midY, 8.2f);
                PaintOreVein(midX - 2, midY, 4);
                PaintOreVein(midX + 2, midY - 1, 3);
                CarveBridge(midX - 10, midY, 3);
                CarveBridge(midX + 10, midY, 3);
                CarveBridge(midX, midY - 10, 3);
                CarveBridge(midX, midY + 10, 3);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y), new Int2(midX - 10, midY), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 4, PlayerKeepTile.Y + 2), new Int2(midX, midY + 10), 2);
                CarveRoad(new Int2(midX - 10, midY), new Int2(midX + 10, midY), 2);
                CarveRoad(new Int2(midX, midY - 10), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(midX + 10, midY), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 3), 2);
                Landmarks.Add(new MapLandmark(LandmarkKind.CrashedPod, TileToWorldCenter(midX + 5, midY - 5)));
            }
            else if (preset == MapPreset.SunkenCitadel)
            {
                // Tournament-symmetric 4-bridge sunken stone island ringed by deep water & flanked by twin highland Ore ridges!
                PaintEllipse((int)(Width * 0.25f), (int)(Height * 0.26f), 5.6f, 3.6f, TileKind.Cliff, 0, 0.90f, rng);
                PaintEllipse((int)(Width * 0.75f), (int)(Height * 0.74f), 5.6f, 3.6f, TileKind.Cliff, 0, 0.90f, rng);
                for (int y = midY - 14; y <= midY + 14; y++)
                {
                    for (int x = midX - 18; x <= midX + 18; x++)
                    {
                        float dx = (x - midX) / 14.5f;
                        float dy = (y - midY) / 11.0f;
                        float d = MathF.Sqrt(dx * dx + dy * dy);
                        if (d >= 0.72f && d <= 0.98f) SetTile(x, y, TileKind.Water);
                    }
                }
                CarveClearing(midX, midY, 8.8f);
                PaintOreVein(midX - 3, midY, 4);
                PaintOreVein(midX + 3, midY, 4);
                CarveBridge(midX - 12, midY, 3);
                CarveBridge(midX + 12, midY, 3);
                CarveBridge(midX, midY - 9, 3);
                CarveBridge(midX, midY + 9, 3);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y), new Int2(midX - 12, midY), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 4, PlayerKeepTile.Y + 2), new Int2(midX, midY + 9), 2);
                CarveRoad(new Int2(midX - 12, midY), new Int2(midX + 12, midY), 2);
                CarveRoad(new Int2(midX, midY - 9), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(midX + 12, midY), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 3), 2);
                Landmarks.Add(new MapLandmark(LandmarkKind.Watermill, TileToWorldCenter(midX - 14, midY - 5)));
                Landmarks.Add(new MapLandmark(LandmarkKind.VarionStatue, TileToWorldCenter(midX + 14, midY + 5)));
            }
            else // CrownBasin
            {
                // Ring moat surrounding a sacred central island clearing with 4 Bridges
                for (int y = midY - 14; y <= midY + 14; y++)
                {
                    for (int x = midX - 15; x <= midX + 15; x++)
                    {
                        float d = MathF.Sqrt((x - midX) * (x - midX) + (y - midY) * (y - midY));
                        if (d >= 8.2f && d <= 11.4f) SetTile(x, y, TileKind.Water);
                    }
                }
                CarveClearing(midX, midY, 7.6f);
                PaintOreVein(midX - 1, midY - 1, 4);
                CarveBridge(midX - 9, midY, 3);
                CarveBridge(midX + 9, midY, 3);
                CarveBridge(midX, midY - 9, 3);
                CarveBridge(midX, midY + 9, 3);
                CarveRoad(new Int2(PlayerKeepTile.X + 3, PlayerKeepTile.Y), new Int2(midX - 9, midY), 2);
                CarveRoad(new Int2(PlayerKeepTile.X + 4, PlayerKeepTile.Y + 2), new Int2(midX, midY + 9), 2);
                CarveRoad(new Int2(midX - 9, midY), new Int2(midX + 9, midY), 2);
                CarveRoad(new Int2(midX, midY - 9), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 2), 2);
                CarveRoad(new Int2(midX + 9, midY), new Int2(EnemyKeepTile.X - 1, EnemyKeepTile.Y + 3), 2);
                Landmarks.Add(new MapLandmark(LandmarkKind.Watermill, TileToWorldCenter(midX - 13, midY + 5)));
            }

            // Key base clearings & guaranteed resources relative to Keep positions
            CarveClearing(PlayerKeepTile.X + 1, PlayerKeepTile.Y + 1, 10.0f);
            CarveClearing(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 1, 10.0f);

            PaintCluster(PlayerKeepTile.X - 4, PlayerKeepTile.Y - 7, 3, 4, TileKind.Forest, 140);
            PaintCluster(PlayerKeepTile.X + 8, PlayerKeepTile.Y + 5, 3, 2, TileKind.Forest, 140);
            PaintOreVein(PlayerKeepTile.X - 3, PlayerKeepTile.Y + 5, 3);
            PaintOreVein(PlayerKeepTile.X + 6, PlayerKeepTile.Y - 3, 2);

            PaintCluster(EnemyKeepTile.X + 5, EnemyKeepTile.Y + 6, 3, 4, TileKind.Forest, 140);
            PaintCluster(EnemyKeepTile.X - 8, EnemyKeepTile.Y - 4, 3, 2, TileKind.Forest, 140);
            PaintOreVein(EnemyKeepTile.X + 5, EnemyKeepTile.Y - 3, 3);
            PaintOreVein(EnemyKeepTile.X - 5, EnemyKeepTile.Y + 5, 2);

            // 6 Tournament-Symmetric Neutral Boss & Relic Camps guarding contested Ore expansions (clear of center bridge & Heart Relay!)
            int c0x = (int)(Width * 0.24f), c0y = (int)(Height * 0.26f);
            int c2x = (int)(Width * 0.34f), c2y = (int)(Height * 0.78f);
            int c4x = (int)(Width * 0.16f), c4y = (int)(Height * 0.50f);
            Int2[] camps =
            {
                new(c0x, c0y),
                new(Width - 1 - c0x, Height - 1 - c0y),
                new(c2x, c2y),
                new(Width - 1 - c2x, Height - 1 - c2y),
                new(c4x, c4y),
                new(Width - 1 - c4x, Height - 1 - c4y)
            };
            foreach (var camp in camps)
            {
                CarveClearing(camp.X, camp.Y, 5.2f);
                PaintOreVein(camp.X - 1, camp.Y - 1, 2);
                NeutralCampTiles.Add(camp);
                ExpansionOreTiles.Add(camp);
            }

            // 2 Tournament-Symmetric Natural Expansions (safe unguarded 2nd-base Ore clusters flanking each Keep on full-size maps!)
            if (Width >= 76 && Height >= 52)
            {
                Int2 natP = new(Math.Max(23, (int)(Width * 0.26f)), Height - 7);
                Int2 natE = new(Width - 1 - natP.X, Height - 1 - natP.Y);
                foreach (var nat in new[] { natP, natE })
                {
                    CarveClearing(nat.X, nat.Y, 4.0f);
                    PaintOreVein(nat.X - 1, nat.Y - 1, 2);
                    ExpansionOreTiles.Add(nat);
                }
            }

            // Iconic world Landmarks framing story & sightlines (safe clear of Keeps)
            Landmarks.Add(new MapLandmark(LandmarkKind.VarionStatue, TileToWorldCenter(PlayerKeepTile.X + 9, PlayerKeepTile.Y - 6)));
            Landmarks.Add(new MapLandmark(LandmarkKind.RuinedCastle, TileToWorldCenter(camps[0].X - 3, camps[0].Y + 4)));
            Landmarks.Add(new MapLandmark(LandmarkKind.CrashedPod, TileToWorldCenter(camps[1].X + 3, camps[1].Y - 4)));
            Landmarks.Add(new MapLandmark(LandmarkKind.StarwardenObelisk, TileToWorldCenter(midX + 5, midY + 4)));
            Landmarks.Add(new MapLandmark(LandmarkKind.RuinedCastle, TileToWorldCenter(camps[3].X + 4, camps[3].Y + 3)));

            // Tight Keep footprint clearing (4.5f) so starting Ore veins at d=5.0..5.66 are 100% preserved!
            CarveClearing(PlayerKeepTile.X + 1, PlayerKeepTile.Y + 1, 4.5f);
            CarveClearing(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 1, 4.5f);
            BuildElevationMap();

            FullTerrainRebuildNeeded = true;
            TerrainDirty = true;
            FogDirty = true;
        }

        private void BuildElevationMap()
        {
            Array.Fill(Elevation, (byte)1);
            // Mark lowlands around Water and Lava basins
            for (int ty = 0; ty < Height; ty++)
                for (int tx = 0; tx < Width; tx++)
                {
                    TileKind k = Tiles[Index(tx, ty)];
                    if (k is TileKind.Water or TileKind.Lava)
                    {
                        for (int dy = -2; dy <= 2; dy++)
                            for (int dx = -2; dx <= 2; dx++)
                            {
                                int nx = tx + dx, ny = ty + dy;
                                if (!InBounds(nx, ny)) continue;
                                TileKind nk = Tiles[Index(nx, ny)];
                                if (nk != TileKind.Cliff) Elevation[Index(nx, ny)] = 0;
                            }
                    }
                }
            // Symmetric Highland ridges flanking key corridors & central overlooks
            int midX = Width / 2, midY = Height / 2;
            void PaintHigh(int cx, int cy, float rx, float ry)
            {
                int x0 = Math.Max(2, (int)(cx - rx)), x1 = Math.Min(Width - 3, (int)(cx + rx));
                int y0 = Math.Max(2, (int)(cy - ry)), y1 = Math.Min(Height - 3, (int)(cy + ry));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = ((x - cx) / rx) * ((x - cx) / rx) + ((y - cy) / ry) * ((y - cy) / ry);
                        if (d <= 1.0f && Tiles[Index(x, y)] is not TileKind.Water and not TileKind.Lava)
                            Elevation[Index(x, y)] = 2;
                    }
            }
            if (Preset == MapPreset.ShatteredHighland || Preset == MapPreset.ObsidianCaldera || Preset == MapPreset.SunkenCitadel)
            {
                PaintHigh((int)(Width * 0.28f), (int)(Height * 0.28f), 8.5f, 6.0f);
                PaintHigh((int)(Width * 0.72f), (int)(Height * 0.72f), 8.5f, 6.0f);
                PaintHigh(midX, midY, 7.5f, 5.5f);
            }
            else
            {
                PaintHigh((int)(Width * 0.26f), (int)(Height * 0.24f), 6.5f, 5.0f);
                PaintHigh((int)(Width * 0.74f), (int)(Height * 0.76f), 6.5f, 5.0f);
                PaintHigh((int)(Width * 0.66f), (int)(Height * 0.22f), 5.5f, 4.5f);
                PaintHigh((int)(Width * 0.34f), (int)(Height * 0.78f), 5.5f, 4.5f);
            }
            for (int i = 0; i < Tiles.Length; i++)
                if (Tiles[i] == TileKind.Cliff) Elevation[i] = 2;
        }

        private void CarveBridge(int cx, int cy, int radius)
        {
            for (int y = Math.Max(1, cy - radius); y <= Math.Min(Height - 2, cy + radius); y++)
                for (int x = Math.Max(1, cx - radius); x <= Math.Min(Width - 2, cx + radius); x++)
                {
                    if (Math.Abs(x - cx) + Math.Abs(y - cy) <= radius + 2)
                    {
                        var cur = GetTile(x, y);
                        SetTile(x, y, (cur == TileKind.Water || cur == TileKind.Lava) ? TileKind.Bridge : TileKind.Dirt, 0);
                    }
                }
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
                if (x > 0 && y > 0 && x < Width - 1 && y < Height - 1) SetTile(x, y, TileKind.OreVein, 760);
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
                            if (cur is TileKind.Bridge or TileKind.OreVein or TileKind.Lava or TileKind.Water) continue;
                            if (cur == TileKind.Forest || cur == TileKind.Stone || (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1))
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

        private readonly float[] _gScore;
        private readonly int[] _cameFrom;
        private readonly int[] _stamp;
        private readonly bool[] _closed;
        private readonly byte[] _tileCongestion;
        private readonly PriorityQueue<int, float> _open;
        private readonly List<Int2> _pathTilesBuf = new(128);
        private int _currentStamp;

        public void ClearTileCongestion() => Array.Clear(_tileCongestion);
        public void AddTileCongestion(int tx, int ty)
        {
            if (!InBounds(tx, ty)) return;
            int idx = Index(tx, ty);
            if (_tileCongestion[idx] < 15) _tileCongestion[idx]++;
        }

        public bool HasAdjacentWalkable(int tx, int ty)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if ((dx != 0 || dy != 0) && IsWalkable(tx + dx, ty + dy)) return true;
            return false;
        }

        public bool HasWalkableLineOfSight(Vec2 a, Vec2 b)
        {
            Int2 prev = WorldToTile(a);
            Int2 endTile = WorldToTile(b);
            if (!IsWalkable(endTile.X, endTile.Y)) return false;
            if (prev == endTile) return IsWalkable(prev.X, prev.Y);
            Vec2 d = b - a;
            float dist = d.Length();
            int steps = Math.Max(2, (int)MathF.Ceiling(dist / (TileSize * 0.45f)));
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                Int2 tile = i == steps ? endTile : WorldToTile(new Vec2(a.X + d.X * t, a.Y + d.Y * t));
                if (!IsWalkable(tile.X, tile.Y)) return false;
                if (tile.X != prev.X && tile.Y != prev.Y)
                {
                    // Prevent diagonal corner-cutting through narrow orthogonal cliff/building pinches
                    if (!IsWalkable(prev.X, tile.Y) || !IsWalkable(tile.X, prev.Y)) return false;
                }
                prev = tile;
            }
            return true;
        }

        private static readonly (int dx, int dy, float cost)[] Dirs =
        {
            (1, 0, 1f), (-1, 0, 1f), (0, 1, 1f), (0, -1, 1f),
            (1, 1, 1.414f), (-1, 1, 1.414f), (1, -1, 1.414f), (-1, -1, 1.414f)
        };

        public List<Vec2> FindPath(Vec2 from, Vec2 to, int maxExpansions = 3200, int ignoreBuildingId = -1)
        {
            var result = new List<Vec2>(16);
            FindPathInto(from, to, result, maxExpansions, ignoreBuildingId);
            return result;
        }

        public void FindPathInto(Vec2 from, Vec2 to, List<Vec2> result, int maxExpansions = 3200, int ignoreBuildingId = -1)
        {
            result.Clear();
            Int2 start = WorldToTile(from);
            Int2 rawGoal = WorldToTile(to);
            bool exactGoalWalkable = IsWalkableIgnoringBuilding(rawGoal.X, rawGoal.Y, ignoreBuildingId);
            Int2 goal = exactGoalWalkable ? rawGoal : FindNearestWalkableTile(rawGoal.X, rawGoal.Y, 8, ignoreBuildingId, start);
            if (!IsWalkableIgnoringBuilding(start.X, start.Y, ignoreBuildingId))
                start = FindNearestWalkableTile(start.X, start.Y, 6, ignoreBuildingId, goal);
            if (start == goal || Width * Height != _gScore.Length)
            {
                result.Add(exactGoalWalkable ? to : TileToWorldCenter(goal.X, goal.Y));
                return;
            }

            _currentStamp++;
            if (_currentStamp >= int.MaxValue - 2) { Array.Clear(_stamp); _currentStamp = 1; }

            var open = _open;
            open.Clear();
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
                    // Soft clearance & local congestion bias: fan smoothly around nearby allies without ever distorting far bridge choices!
                    bool wE = IsWalkableIgnoringBuilding(nx + 1, ny, ignoreBuildingId);
                    bool wW = IsWalkableIgnoringBuilding(nx - 1, ny, ignoreBuildingId);
                    bool wS = IsWalkableIgnoringBuilding(nx, ny + 1, ignoreBuildingId);
                    bool wN = IsWalkableIgnoringBuilding(nx, ny - 1, ignoreBuildingId);
                    bool isChoke = (!wE && !wW) || (!wS && !wN);
                    float edgeBias = (!isChoke && (!wE || !wW || !wS || !wN)) ? 0.06f : 0f;
                    int distFromStart = Math.Abs(nx - start.X) + Math.Abs(ny - start.Y);
                    float congBias = (distFromStart <= 8 && _tileCongestion[nIdx] > 0) ? Math.Min(2, (int)_tileCongestion[nIdx]) * 0.10f : 0f;
                    float tentativeG = curG + Dirs[i].cost + edgeBias + congBias;
                    if (_stamp[nIdx] != _currentStamp || tentativeG < _gScore[nIdx])
                    {
                        _stamp[nIdx] = _currentStamp; _closed[nIdx] = false;
                        _cameFrom[nIdx] = current; _gScore[nIdx] = tentativeG;
                        open.Enqueue(nIdx, tentativeG + Heuristic(nx, ny, goal.X, goal.Y) * 1.05f);
                    }
                }
            }

            var tiles = _pathTilesBuf;
            tiles.Clear();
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
                if (i == tiles.Count - 1 && bestIdx == goalIdx && exactGoalWalkable)
                    result.Add(to);
                else
                    result.Add(TileToWorldCenter(tiles[i].X, tiles[i].Y));
            }
        }

        public void RevealAll()
        {
            Array.Fill(FogOfWar, FogState.Visible);
            FogDirty = true;
        }

        public void ResetFog()
        {
            Array.Fill(FogOfWar, FogState.Unexplored);
            FogDirty = true;
        }

        public bool IsProtectedSpawnTile(int tx, int ty)
        {
            if (tx >= PlayerKeepTile.X - 4 && tx <= PlayerKeepTile.X + 5 && ty >= PlayerKeepTile.Y - 3 && ty <= PlayerKeepTile.Y + 4) return true;
            if (tx >= EnemyKeepTile.X - 4 && tx <= EnemyKeepTile.X + 5 && ty >= EnemyKeepTile.Y - 3 && ty <= EnemyKeepTile.Y + 4) return true;
            return false;
        }

        public static bool TryPeekCustomMapPreset(string? code, out MapPreset preset)
        {
            preset = MapPreset.TwinFords;
            if (string.IsNullOrWhiteSpace(code)) return false;
            string trimmed = code.Trim();
            if (!trimmed.StartsWith("FLMAP2:", StringComparison.Ordinal) && !trimmed.StartsWith("FLMAP1:", StringComparison.Ordinal))
                return false;
            var parts = trimmed.Split(':', 4);
            if (parts.Length < 4 || !int.TryParse(parts[1], out int pInt) || pInt < 0 || pInt > 4) return false;
            preset = (MapPreset)pInt;
            return true;
        }

        public bool ValidateCustomMap(out string reason)
        {
            reason = "";
            Vec2 from = TileToWorldCenter(PlayerKeepTile.X + 1, PlayerKeepTile.Y + 1);
            Vec2 to = TileToWorldCenter(EnemyKeepTile.X + 1, EnemyKeepTile.Y + 1);
            var path = FindPath(from, to, maxExpansions: 5000);
            if (path.Count == 0 || Vec2.Distance(path[path.Count - 1], to) > TileSize * 5.5f)
            {
                reason = "No walkable ground path between Player Keep and Enemy Keep!";
                return false;
            }
            return true;
        }

        public bool CanPaintTileBrushChange(int cx, int cy, TileKind kind, int radius = 0)
        {
            int r = Math.Clamp(radius, 0, 3);
            int resAmt = kind == TileKind.Forest ? 180 : (kind == TileKind.OreVein ? 320 : 0);
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    int tx = cx + dx, ty = cy + dy;
                    if (tx <= 1 || ty <= 1 || tx >= Width - 2 || ty >= Height - 2) continue;
                    if (IsProtectedSpawnTile(tx, ty)) continue;
                    int idx = Index(tx, ty);
                    if (Tiles[idx] != kind || TileResource[idx] != resAmt) return true;
                }
            }
            return false;
        }

        public bool PaintTileBrush(int cx, int cy, TileKind kind, int radius = 0)
        {
            int r = Math.Clamp(radius, 0, 3);
            int resAmt = kind == TileKind.Forest ? 180 : (kind == TileKind.OreVein ? 320 : 0);
            bool changed = false;
            bool elevChanged = false;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    int tx = cx + dx, ty = cy + dy;
                    if (tx <= 1 || ty <= 1 || tx >= Width - 2 || ty >= Height - 2) continue;
                    if (IsProtectedSpawnTile(tx, ty)) continue;
                    int idx = Index(tx, ty);
                    if (Tiles[idx] == kind && TileResource[idx] == resAmt) continue;
                    TileKind prev = Tiles[idx];
                    if (prev is TileKind.Water or TileKind.Lava or TileKind.Cliff
                        || kind is TileKind.Water or TileKind.Lava or TileKind.Cliff)
                        elevChanged = true;
                    Tiles[idx] = kind;
                    TileResource[idx] = resAmt;
                    changed = true;
                }
            }
            if (changed)
            {
                if (elevChanged) BuildElevationMap();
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
            TileKind.Bridge => 'B',
            TileKind.Cliff => 'C',
            TileKind.Lava => 'L',
            _ => 'G'
        };

        private static TileKind CodeToTile(char c) => c switch
        {
            'D' => TileKind.Dirt,
            'F' => TileKind.Forest,
            'O' => TileKind.OreVein,
            'W' => TileKind.Water,
            'S' => TileKind.Stone,
            'B' => TileKind.Bridge,
            'C' => TileKind.Cliff,
            'L' => TileKind.Lava,
            _ => TileKind.Grass
        };

        public string EncodeCustomMapCode()
        {
            var baseMap = new WorldMap(Width, Height);
            baseMap.GenerateSkirmishMap(Seed, Preset);
            var sb = new System.Text.StringBuilder(256);
            sb.Append($"FLMAP2:{(int)Preset}:{Seed}:");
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
            sb.Append('|');
            for (int i = 0; i < CustomObjectives.Count; i++)
            {
                sb.Append(CustomObjectives[i].Tile.X.ToString("X"));
                sb.Append(',');
                sb.Append(CustomObjectives[i].Tile.Y.ToString("X"));
                sb.Append(',');
                sb.Append(CustomObjectives[i].Kind);
                sb.Append(';');
            }
            return sb.ToString();
        }

        public bool TryApplyCustomMapCode(string code, out int parsedSeed, out MapPreset parsedPreset, MapPreset? defaultPreset = null)
        {
            parsedSeed = Seed;
            parsedPreset = defaultPreset ?? Preset;
            if (string.IsNullOrWhiteSpace(code)) return false;
            string trimmed = code.Trim();

            if (int.TryParse(trimmed, out int rawSeed))
            {
                parsedSeed = Math.Clamp(rawSeed, 1, 9999999);
                parsedPreset = defaultPreset ?? Preset;
                GenerateSkirmishMap(parsedSeed, parsedPreset);
                TerrainDirty = true;
                FullTerrainRebuildNeeded = true;
                return true;
            }

            bool isV2 = trimmed.StartsWith("FLMAP2:", StringComparison.Ordinal);
            bool isV1 = trimmed.StartsWith("FLMAP1:", StringComparison.Ordinal);
            if (!isV1 && !isV2) return false;
            var parts = trimmed.Split(':', 4);
            if (parts.Length < 4) return false;
            if (!int.TryParse(parts[1], out int pInt) || pInt < 0 || pInt > 4) return false;
            if (!int.TryParse(parts[2], out int sInt)) return false;
            parsedPreset = (MapPreset)pInt;
            parsedSeed = Math.Clamp(sInt, 1, 9999999);
            GenerateSkirmishMap(parsedSeed, parsedPreset);

            string tileSection = parts[3];
            string objSection = "";
            if (isV2)
            {
                int sep = parts[3].IndexOf('|');
                if (sep >= 0) { tileSection = parts[3].Substring(0, sep); objSection = parts[3].Substring(sep + 1); }
            }

            if (!string.IsNullOrEmpty(tileSection))
            {
                var edits = tileSection.Split(';', StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < edits.Length; i++)
                {
                    var tok = edits[i].Split(',');
                    if (tok.Length != 3 || tok[2].Length != 1) continue;
                    if (!int.TryParse(tok[0], System.Globalization.NumberStyles.HexNumber, null, out int tx)) continue;
                    if (!int.TryParse(tok[1], System.Globalization.NumberStyles.HexNumber, null, out int ty)) continue;
                    if (!InBounds(tx, ty) || tx == 0 || ty == 0 || tx == Width - 1 || ty == Height - 1 || IsProtectedSpawnTile(tx, ty)) continue;
                    TileKind tk = CodeToTile(tok[2][0]);
                    int res = tk == TileKind.Forest ? 120 : (tk == TileKind.OreVein ? 240 : 0);
                    SetTile(tx, ty, tk, res);
                }
            }
            if (!string.IsNullOrEmpty(objSection))
            {
                var objs = objSection.Split(';', StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < objs.Length; i++)
                {
                    var tok = objs[i].Split(',');
                    if (tok.Length != 3) continue;
                    if (!int.TryParse(tok[0], System.Globalization.NumberStyles.HexNumber, null, out int tx)) continue;
                    if (!int.TryParse(tok[1], System.Globalization.NumberStyles.HexNumber, null, out int ty)) continue;
                    if (!byte.TryParse(tok[2], out byte okind)) continue;
                    if (okind > 2 || tx <= 2 || ty <= 2 || tx >= Width - 3 || ty >= Height - 3 || !IsWalkable(tx, ty) || IsProtectedSpawnTile(tx, ty)) continue;
                    if (CustomObjectives.Count >= 8) break;
                    CustomObjectives.Add((new Int2(tx, ty), okind));
                }
            }
            BuildElevationMap();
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
