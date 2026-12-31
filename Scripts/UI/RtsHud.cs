using System;
using System.Collections.Generic;
using ForsakenLords.Core;
using ForsakenLords.Persistence;
using ForsakenLords.Rendering;
using Godot;

namespace ForsakenLords.UI
{
    public partial class MinimapControl : Control
    {
        public event Action<Vector2>? OnJumpWorld;
        public Func<Vector2, bool>? OnConsumeTacticalOrder;
        public event Action<Vector2>? OnOrderWorld;
        private SimulationWorld? _world;
        public FactionId LocalFaction { get; set; } = FactionId.Player;
        public bool RevealAllUnits { get; set; }
        public bool ColorblindMode { get; set; }
        private Camera2D? _camera;
        private bool _dragging;
        private int _dragTouchIndex = -1;

        private struct BattlePing { public Vector2 WorldPos; public float Life; public float MaxLife; public Color RingColor; }
        private readonly List<BattlePing> _pings = new();
        private readonly Vector2[] _shrineDia = new Vector2[4];
        private readonly Vector2[] _cmdrPoly = new Vector2[4];
        private readonly Vector2[] _cmdrLine = new Vector2[5];
        private Image? _mapImg;
        private ImageTexture? _mapTex;
        private byte[]? _mapPixels;
        private int _cachedMapW;
        private int _cachedMapH;
        private int _lastMapFogVer = -1;
        private int _lastMapTerrVer = -1;
        private float _redrawTimer;
        private bool _mapTexDirty = true;

        public void Bind(SimulationWorld world, Camera2D camera)
        {
            _world = world;
            _camera = camera;
            _pings.Clear();
            _mapTexDirty = true;
            _lastMapFogVer = -1;
            _lastMapTerrVer = -1;
        }
        public void AddBattlePing(Vector2 worldPos, Color? ringColor = null)
        {
            if (_pings.Count >= 16) _pings.RemoveAt(0);
            _pings.Add(new BattlePing { WorldPos = worldPos, Life = 3.2f, MaxLife = 3.2f, RingColor = ringColor ?? new Color(1f, 0.24f, 0.20f) });
        }

        public override void _Ready() { MouseFilter = MouseFilterEnum.Stop; ClipContents = true; CustomMinimumSize = new Vector2(192, 132); }
        public override void _Process(double delta)
        {
            float dt = (float)delta;
            for (int i = _pings.Count - 1; i >= 0; i--)
            {
                var p = _pings[i];
                p.Life -= dt;
                if (p.Life <= 0f) _pings.RemoveAt(i);
                else _pings[i] = p;
            }
            bool texUpdated = false;
            if (_world != null)
            {
                var map = _world.Map;
                if (_mapTexDirty || map.FogVersion != _lastMapFogVer || map.TerrainVersion != _lastMapTerrVer)
                {
                    RefreshMinimapTexture(map);
                    _lastMapFogVer = map.FogVersion;
                    _lastMapTerrVer = map.TerrainVersion;
                    _mapTexDirty = false;
                    texUpdated = true;
                }
            }
            _redrawTimer -= dt;
            if (texUpdated || _dragging || _pings.Count > 0 || _redrawTimer <= 0f)
            {
                _redrawTimer = 0.05f;
                QueueRedraw();
            }
        }

        private void RefreshMinimapTexture(WorldMap map)
        {
            int w = map.Width, h = map.Height;
            if (w <= 0 || h <= 0) return;
            int needBytes = w * h * 4;
            if (_mapImg == null || _mapTex == null || _mapPixels == null || _cachedMapW != w || _cachedMapH != h)
            {
                _cachedMapW = w; _cachedMapH = h;
                _mapPixels = new byte[needBytes];
                _mapImg = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
                _mapTex = ImageTexture.CreateFromImage(_mapImg);
            }
            int idx = 0;
            for (int ty = 0; ty < h; ty++)
            {
                for (int tx = 0; tx < w; tx++)
                {
                    FogState fog = map.GetFog(tx, ty);
                    if (fog == FogState.Unexplored)
                    {
                        _mapPixels[idx++] = 13; _mapPixels[idx++] = 15; _mapPixels[idx++] = 23; _mapPixels[idx++] = 240;
                        continue;
                    }
                    byte r, g, b;
                    switch (map.GetTile(tx, ty))
                    {
                        case TileKind.Dirt: r = 92; g = 71; b = 48; break;
                        case TileKind.Forest: r = 26; g = 56; b = 26; break;
                        case TileKind.OreVein: r = 219; g = 173; b = 61; break;
                        case TileKind.Water: r = 36; g = 87; b = 143; break;
                        case TileKind.Stone: r = 51; g = 54; b = 64; break;
                        case TileKind.Bridge: r = 158; g = 117; b = 71; break;
                        case TileKind.Cliff: r = 36; g = 36; b = 46; break;
                        case TileKind.Lava: r = 235; g = 87; b = 26; break;
                        default: r = 46; g = 77; b = 41; break;
                    }
                    if (fog == FogState.Explored) { r = (byte)(r * 55 / 100); g = (byte)(g * 55 / 100); b = (byte)(b * 55 / 100); }
                    _mapPixels[idx++] = r; _mapPixels[idx++] = g; _mapPixels[idx++] = b; _mapPixels[idx++] = 255;
                }
            }
            _mapImg.SetData(w, h, false, Image.Format.Rgba8, _mapPixels);
            _mapTex.Update(_mapImg);
        }

        public override void _Notification(int what)
        {
            if (what == NotificationApplicationFocusOut || what == NotificationWMWindowFocusOut || what == NotificationVisibilityChanged)
            {
                _dragging = false;
                _dragTouchIndex = -1;
            }
        }

        public override void _Input(InputEvent @event)
        {
            if (!_dragging || _dragTouchIndex < 0 || _world == null) return;
            if (@event is InputEventScreenDrag sd && sd.Index == _dragTouchIndex)
            {
                Vector2 localPos = GetGlobalTransformWithCanvas().AffineInverse() * sd.Position;
                EmitJump(localPos);
                GetViewport().SetInputAsHandled();
            }
            else if (@event is InputEventScreenTouch st && !st.Pressed && st.Index == _dragTouchIndex)
            {
                _dragging = false;
                _dragTouchIndex = -1;
                GetViewport().SetInputAsHandled();
            }
        }

        public override void _GuiInput(InputEvent @event)
        {
            if (_world == null) return;
            if (@event is InputEventScreenTouch st)
            {
                if (st.Pressed)
                {
                    if (!_dragging)
                    {
                        if (TryConsumeTacticalOrder(st.Position)) { _dragging = false; _dragTouchIndex = -1; AcceptEvent(); return; }
                        _dragging = true; _dragTouchIndex = st.Index; EmitJump(st.Position);
                    }
                }
                else if (st.Index == _dragTouchIndex) { _dragging = false; _dragTouchIndex = -1; }
                AcceptEvent();
            }
            else if (@event is InputEventScreenDrag sd)
            {
                if (_dragging && sd.Index == _dragTouchIndex) EmitJump(sd.Position);
                AcceptEvent();
            }
            else if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
            {
                if (mb.Pressed)
                {
                    if (TryConsumeTacticalOrder(mb.Position)) { _dragging = false; AcceptEvent(); return; }
                    _dragging = true;
                    EmitJump(mb.Position);
                }
                else _dragging = false;
                AcceptEvent();
            }
            else if (@event is InputEventMouseButton rmb && rmb.ButtonIndex == MouseButton.Right && rmb.Pressed) { EmitOrder(rmb.Position); AcceptEvent(); }
            else if (@event is InputEventMouseMotion mm && _dragging)
            {
                if ((mm.ButtonMask & MouseButtonMask.Left) == 0) { _dragging = false; return; }
                EmitJump(mm.Position);
                AcceptEvent();
            }
        }

        private bool TryConsumeTacticalOrder(Vector2 localPos)
        {
            if (_world == null || Size.X <= 1f || Size.Y <= 1f || OnConsumeTacticalOrder == null) return false;
            Vector2 wPos = new(Math.Clamp(localPos.X / Size.X, 0f, 1f) * _world.Map.WorldWidth, Math.Clamp(localPos.Y / Size.Y, 0f, 1f) * _world.Map.WorldHeight);
            return OnConsumeTacticalOrder(wPos);
        }

        private void EmitOrder(Vector2 localPos)
        {
            if (_world == null || Size.X <= 1f || Size.Y <= 1f) return;
            OnOrderWorld?.Invoke(new Vector2(Math.Clamp(localPos.X / Size.X, 0f, 1f) * _world.Map.WorldWidth, Math.Clamp(localPos.Y / Size.Y, 0f, 1f) * _world.Map.WorldHeight));
        }

        private void EmitJump(Vector2 localPos)
        {
            if (_world == null || Size.X <= 1f || Size.Y <= 1f) return;
            OnJumpWorld?.Invoke(new Vector2(Math.Clamp(localPos.X / Size.X, 0f, 1f) * _world.Map.WorldWidth, Math.Clamp(localPos.Y / Size.Y, 0f, 1f) * _world.Map.WorldHeight));
        }

        public override void _Draw()
        {
            DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.05f, 0.06f, 0.09f, 0.94f));
            if (_world == null) return;
            var map = _world.Map;
            float sx = Size.X / map.Width, sy = Size.Y / map.Height;

            if (_mapTex == null) RefreshMinimapTexture(map);
            if (_mapTex != null) DrawTextureRect(_mapTex, new Rect2(Vector2.Zero, Size), false);

            // Bio-Creep territory overlay for alive organic Xeno structures & Creep Nodes (fast O(B+N) discs)
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive || !b.IsConstructed || !b.Spec.IsOrganic) continue;
                if (b.Faction != LocalFaction && !IsFootprintExplored(map, b)) continue;
                float rWorld = b.Type == BuildingType.Overhive ? 225f : 145f;
                float rPx = (rWorld / map.WorldWidth) * Size.X;
                Vector2 cp = new(b.Center.X / map.WorldWidth * Size.X, b.Center.Y / map.WorldHeight * Size.Y);
                DrawCircle(cp, rPx, new Color(0.46f, 0.16f, 0.54f, 0.34f));
            }
            for (int i = 0; i < _world.CreepNodes.Count; i++)
            {
                var cn = _world.CreepNodes[i];
                if (!cn.IsAlive) continue;
                Int2 cnt = map.WorldToTile(cn.Position);
                if (cn.Faction != LocalFaction && map.GetFog(cnt.X, cnt.Y) != FogState.Visible) continue;
                float rPx = (cn.CreepRadius / map.WorldWidth) * Size.X;
                Vector2 cp = new(cn.Position.X / map.WorldWidth * Size.X, cn.Position.Y / map.WorldHeight * Size.Y);
                DrawCircle(cp, rPx, new Color(0.56f, 0.18f, 0.66f, 0.36f));
                DrawCircle(cp, 2.2f, new Color(0.76f, 0.34f, 0.96f, 0.92f));
            }

            // Neutral Shrines & Merchant Camp POI markers
            for (int i = 0; i < _world.Shrines.Count; i++)
            {
                var sh = _world.Shrines[i];
                Int2 st = map.WorldToTile(sh.Position);
                bool unexplored = map.GetFog(st.X, st.Y) == FogState.Unexplored;
                Color sc = sh.Kind switch
                {
                    ShrineKind.HealingFountain => new Color(0.28f, 0.94f, 0.80f),
                    ShrineKind.ShrineOfFury => new Color(1f, 0.42f, 0.22f),
                    _ => new Color(1f, 0.86f, 0.34f)
                };
                if (unexplored) sc = new Color(sc.R, sc.G, sc.B, 0.58f);
                Vector2 sp = new(sh.Position.X / map.WorldWidth * Size.X, sh.Position.Y / map.WorldHeight * Size.Y);
                float d = 3.6f;
                _shrineDia[0] = sp + new Vector2(0, -d);
                _shrineDia[1] = sp + new Vector2(d, 0);
                _shrineDia[2] = sp + new Vector2(0, d);
                _shrineDia[3] = sp + new Vector2(-d, 0);
                DrawColoredPolygon(_shrineDia, sc);
            }

            // Starwarden Relay control beacons (keep POI visible; hide hostile owner & capture ring inside fog)
            for (int i = 0; i < _world.ControlBeacons.Count; i++)
            {
                var cb = _world.ControlBeacons[i];
                Int2 bt = map.WorldToTile(cb.Position);
                bool cbVisible = map.GetFog(bt.X, bt.Y) == FogState.Visible;
                bool showHostileOwner = cb.Owner != LocalFaction && cb.Owner != FactionId.Neutral && cbVisible;
                Color bc = cb.Owner == LocalFaction
                    ? (ColorblindMode ? new Color(0.18f, 0.90f, 1f) : new Color(0.32f, 0.76f, 1f))
                    : (showHostileOwner ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f) : new Color(1f, 0.30f, 0.26f)) : new Color(0.62f, 0.94f, 0.96f));
                Vector2 bp = new(cb.Position.X / map.WorldWidth * Size.X, cb.Position.Y / map.WorldHeight * Size.Y);
                DrawArc(bp, 4.6f, 0, Mathf.Tau, 16, new Color(bc.R, bc.G, bc.B, 0.85f), 1.4f);
                DrawCircle(bp, 2.5f, bc);
                if (cb.CaptureProgress > 0.02f && cb.CapturingFaction != FactionId.Neutral && (cb.CapturingFaction == LocalFaction || cbVisible))
                    DrawArc(bp, 6.4f, -MathF.PI * 0.5f, -MathF.PI * 0.5f + cb.CaptureProgress * Mathf.Tau, 14, new Color(1f, 0.90f, 0.28f), 1.6f);
            }

            // Custom Map Editor Objectives (preview POIs not yet materialized into runtime Shrines/Beacons)
            if (map.CustomObjectives != null && map.CustomObjectives.Count > 0)
            {
                for (int i = 0; i < map.CustomObjectives.Count; i++)
                {
                    var obj = map.CustomObjectives[i];
                    Vector2 op = new((obj.Tile.X + 0.5f) * sx, (obj.Tile.Y + 0.5f) * sy);
                    bool alreadyLive = false;
                    Vec2 objW = map.TileToWorldCenter(obj.Tile.X, obj.Tile.Y);
                    for (int si = 0; si < _world.Shrines.Count; si++)
                        if (Vec2.Distance(_world.Shrines[si].Position, objW) <= WorldMap.TileSize * 2.5f) { alreadyLive = true; break; }
                    if (!alreadyLive)
                        for (int bi = 0; bi < _world.ControlBeacons.Count; bi++)
                            if (Vec2.Distance(_world.ControlBeacons[bi].Position, objW) <= WorldMap.TileSize * 2.5f) { alreadyLive = true; break; }
                    if (alreadyLive) continue;
                    if (obj.Kind == 2)
                    {
                        DrawArc(op, 4.6f, 0, Mathf.Tau, 16, new Color(0.56f, 0.96f, 1f, 0.92f), 1.5f);
                        DrawCircle(op, 2.4f, new Color(0.42f, 0.94f, 1f));
                    }
                    else
                    {
                        Color oc = obj.Kind == 0 ? new Color(0.28f, 0.94f, 0.80f) : new Color(1f, 0.86f, 0.34f);
                        float d = 3.6f;
                        _shrineDia[0] = op + new Vector2(0, -d);
                        _shrineDia[1] = op + new Vector2(d, 0);
                        _shrineDia[2] = op + new Vector2(0, d);
                        _shrineDia[3] = op + new Vector2(-d, 0);
                        DrawColoredPolygon(_shrineDia, oc);
                    }
                }
            }

            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (_world.ActiveMissionId > 0 && _world.ActiveMissionGoalKind == MissionGoalKind.DestroyStructures
                    && b.Faction == FactionId.Enemy && b.Type == _world.MissionGoalTargetBuilding)
                {
                    float tPulse = 0.5f + 0.5f * MathF.Sin((float)(Time.GetTicksMsec() % 1100UL) / 1100f * Mathf.Tau);
                    Vector2 tc = new((b.TileOrigin.X + b.WidthTiles * 0.5f) * sx, (b.TileOrigin.Y + b.HeightTiles * 0.5f) * sy);
                    DrawArc(tc, 5.2f + tPulse * 3.0f, 0, Mathf.Tau, 14, ColorblindMode ? new Color(1f, 0.72f, 0.14f, 0.94f) : new Color(1f, 0.42f, 0.24f, 0.90f), 1.6f);
                }
                if (b.IsConstructed && b.IsWardPylon)
                {
                    float pPulse = 0.5f + 0.5f * MathF.Sin((float)(Time.GetTicksMsec() % 1000UL) / 1000f * Mathf.Tau);
                    Vector2 pylonMmPos = new((b.TileOrigin.X + b.WidthTiles * 0.5f) * sx, (b.TileOrigin.Y + b.HeightTiles * 0.5f) * sy);
                    DrawArc(pylonMmPos, 4.8f + pPulse * 2.8f, 0, Mathf.Tau, 14, new Color(1f, 0.88f, 0.28f, 0.94f), 1.6f);
                    DrawCircle(pylonMmPos, 2.4f, new Color(0.56f, 0.96f, 1f, 0.96f));
                }
                if (b.Faction != LocalFaction && b.Faction != FactionId.Ally && !IsFootprintExplored(map, b)) continue;
                Color c = b.Faction == LocalFaction
                    ? (ColorblindMode ? new Color(0.18f, 0.90f, 1f) : new Color(0.32f, 0.72f, 1f))
                    : (b.Faction == FactionId.Ally
                        ? (ColorblindMode ? new Color(0.42f, 0.96f, 0.86f) : new Color(0.28f, 0.94f, 0.54f))
                        : (b.Faction == FactionId.Rogue
                            ? new Color(0.86f, 0.34f, 0.98f)
                            : (ColorblindMode ? new Color(1f, 0.68f, 0.14f) : new Color(0.95f, 0.30f, 0.28f))));
                Rect2 bRect = new(b.TileOrigin.X * sx, b.TileOrigin.Y * sy, Math.Max(3f, b.WidthTiles * sx), Math.Max(3f, b.HeightTiles * sy));
                DrawRect(bRect, c);
                if (b.Type is BuildingType.Keep or BuildingType.Overhive)
                {
                    DrawRect(bRect.Grow(1f), new Color(0.04f, 0.05f, 0.08f, 0.92f), false, 1.2f);
                    DrawRect(bRect, new Color(1f, 0.92f, 0.56f, 0.92f), false, 1.2f);
                    DrawCircle(bRect.GetCenter(), 1.6f, Colors.White);
                }
            }

            for (int i = 0; i < _world.RelicDrops.Count; i++)
            {
                var rd = _world.RelicDrops[i];
                if (rd.Collected) continue;
                Int2 rt = map.WorldToTile(rd.Position);
                bool unexp = map.GetFog(rt.X, rt.Y) == FogState.Unexplored;
                if (unexp && !rd.IsObjectiveRelic) continue;
                Vector2 mp = new(rd.Position.X / map.WorldWidth * Size.X, rd.Position.Y / map.WorldHeight * Size.Y);
                if (rd.IsObjectiveRelic)
                {
                    float pulse = 0.5f + 0.5f * MathF.Sin((float)(Time.GetTicksMsec() % 1200UL) / 1200f * Mathf.Tau);
                    DrawArc(mp, 4.5f + pulse * 3.0f, 0, Mathf.Tau, 14, new Color(0.32f, 0.96f, 1f, 0.85f), 1.6f);
                    DrawCircle(mp, 3.2f, new Color(1f, 0.90f, 0.25f));
                }
                else
                {
                    DrawCircle(mp, 3f, new Color(1f, 0.90f, 0.25f));
                }
            }

            // Classic RTS creep-camp difficulty markers (Green = Easy, Gold = Medium, Red/Magenta = Boss/Apex)
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var nu = _world.Units[i];
                if (!nu.IsAlive || nu.IsHiddenInside || nu.Faction != FactionId.Neutral) continue;
                Int2 nt = map.WorldToTile(nu.Position);
                if (map.GetFog(nt.X, nt.Y) == FogState.Visible) continue; // visible creeps drawn crisply below
                bool isBossCamp = SimulationWorld.IsNeutralBoss(nu.Type);
                bool isMedCamp = !isBossCamp && (nu.MaxHp >= 220f || nu.Spec.Tier >= 2);
                Vector2 np = new(nu.Position.X / map.WorldWidth * Size.X, nu.Position.Y / map.WorldHeight * Size.Y);
                Color campCol = isBossCamp
                    ? (ColorblindMode ? new Color(0.88f, 0.34f, 0.98f, 0.80f) : new Color(1f, 0.34f, 0.16f, 0.72f))
                    : (isMedCamp ? new Color(1f, 0.80f, 0.22f, 0.62f) : (ColorblindMode ? new Color(0.28f, 0.88f, 1f, 0.66f) : new Color(0.36f, 0.88f, 0.42f, 0.56f)));
                DrawCircle(np, isBossCamp ? 3.2f : (isMedCamp ? 2.4f : 1.9f), campCol);
            }

            float idlePulse = (float)(Time.GetTicksMsec() % 1400UL) / 1400f;
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside) continue;
                Int2 t = map.WorldToTile(u.Position);
                bool isBoss = u.Faction == FactionId.Neutral && SimulationWorld.IsNeutralBoss(u.Type);
                bool fogOk = RevealAllUnits || u.Faction == LocalFaction || u.Faction == FactionId.Ally || u.IsBossObjective
                    || (map.GetFog(t.X, t.Y) == FogState.Visible && _world.IsUnitDetected(u, LocalFaction));
                if (!fogOk) continue;
                Vector2 up = new(u.Position.X / map.WorldWidth * Size.X, u.Position.Y / map.WorldHeight * Size.Y);
                if (isBoss || u.IsBossObjective)
                {
                    if (u.IsBossObjective)
                    {
                        Vector2 bossObjMmPos = up;
                        Color bAlert = ColorblindMode ? new Color(0.96f, 0.42f, 1f, (1f - idlePulse) * 0.94f) : new Color(1f, 0.28f, 0.24f, (1f - idlePulse) * 0.94f);
                        DrawArc(bossObjMmPos, 4.8f + idlePulse * 5.2f, 0, Mathf.Tau, 16, bAlert, 1.8f);
                    }
                    DrawCircle(up, 4.4f, new Color(0.12f, 0.04f, 0.04f, 0.92f));
                    DrawCircle(up, 3.3f, ColorblindMode ? new Color(0.88f, 0.32f, 1f) : new Color(1f, 0.44f, 0.16f));
                    if (ColorblindMode) DrawArc(up, 5.2f, 0, Mathf.Tau, 12, new Color(0.96f, 0.56f, 1f, 0.92f), 1.2f);
                    continue;
                }
                Color c = u.Faction == LocalFaction
                    ? (u.IsHero ? new Color(1f, 0.92f, 0.24f) : (u.IsLieutenant ? new Color(1f, 0.76f, 0.32f) : (u.IsWorker && u.State == UnitState.Idle ? new Color(1f, 0.88f, 0.20f) : (ColorblindMode ? new Color(0.24f, 0.92f, 1f) : new Color(0.55f, 0.88f, 1f)))))
                    : (u.Faction == FactionId.Ally
                        ? (ColorblindMode ? new Color(0.46f, 0.98f, 0.88f) : new Color(0.34f, 0.96f, 0.58f))
                        : (u.Faction == FactionId.Rogue
                            ? new Color(0.88f, 0.38f, 0.98f)
                            : (u.Faction != FactionId.Neutral ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f) : new Color(1f, 0.34f, 0.30f)) : new Color(0.90f, 0.66f, 0.30f))));
                if (u.Faction == LocalFaction && u.IsCommander && !u.IsHero)
                {
                    // Distinct golden outlined diamond for Army Commander on minimap (zero per-frame heap allocation)
                    _cmdrPoly[0] = up + new Vector2(0, -4.4f);
                    _cmdrPoly[1] = up + new Vector2(4.4f, 0);
                    _cmdrPoly[2] = up + new Vector2(0, 4.4f);
                    _cmdrPoly[3] = up + new Vector2(-4.4f, 0);
                    _cmdrLine[0] = _cmdrPoly[0]; _cmdrLine[1] = _cmdrPoly[1]; _cmdrLine[2] = _cmdrPoly[2]; _cmdrLine[3] = _cmdrPoly[3]; _cmdrLine[4] = _cmdrPoly[0];
                    DrawColoredPolygon(_cmdrPoly, new Color(1f, 0.84f, 0.24f));
                    DrawPolyline(_cmdrLine, new Color(0.08f, 0.06f, 0.02f, 0.92f), 1.1f);
                }
                else if (u.Faction == LocalFaction && u.IsHero)
                {
                    bool heroMmCrest = true;
                    if (heroMmCrest)
                    {
                        _cmdrPoly[0] = up + new Vector2(0, -5.0f);
                        _cmdrPoly[1] = up + new Vector2(5.0f, 0);
                        _cmdrPoly[2] = up + new Vector2(0, 5.0f);
                        _cmdrPoly[3] = up + new Vector2(-5.0f, 0);
                        _cmdrLine[0] = _cmdrPoly[0]; _cmdrLine[1] = _cmdrPoly[1]; _cmdrLine[2] = _cmdrPoly[2]; _cmdrLine[3] = _cmdrPoly[3]; _cmdrLine[4] = _cmdrPoly[0];
                        DrawColoredPolygon(_cmdrPoly, new Color(1f, 0.92f, 0.24f));
                        DrawPolyline(_cmdrLine, new Color(0.08f, 0.06f, 0.02f, 0.95f), 1.2f);
                        DrawCircle(up, 1.5f, Colors.White);
                    }
                }
                else
                {
                    DrawCircle(up, u.IsHero ? 3.8f : (u.IsLieutenant ? 3.0f : (u.IsWorker && u.State == UnitState.Idle && u.Faction == LocalFaction ? 3.2f : (u.Faction == FactionId.Neutral ? 2.2f : 1.9f))), c);
                }
                if (u.Faction == LocalFaction && u.IsWorker && u.State == UnitState.Idle)
                {
                    Color beacon = ColorblindMode
                        ? new Color(0.24f, 0.92f, 1f, (1f - idlePulse) * 0.95f)
                        : (u.Spec.IsXeno ? new Color(0.74f, 0.98f, 0.28f, (1f - idlePulse) * 0.95f) : new Color(1f, 0.84f, 0.22f, (1f - idlePulse) * 0.95f));
                    DrawArc(up, 3f + idlePulse * 11f, 0, Mathf.Tau, 16, beacon, 1.8f);
                }
            }

            // Pulsing gold marker for active Campaign Side Quest
            if (_world.SideQuestActive && !_world.SideQuestCompleted && _world.SideQuestTargetPos.LengthSquared() > 1f)
            {
                Vector2 qp = new(_world.SideQuestTargetPos.X / map.WorldWidth * Size.X, _world.SideQuestTargetPos.Y / map.WorldHeight * Size.Y);
                float qa = 0.65f + 0.35f * MathF.Sin(idlePulse * Mathf.Tau);
                Vector2 sideQuestMmDiamond = qp;
                DrawArc(sideQuestMmDiamond, 5.0f + idlePulse * 6.0f, 0, Mathf.Tau, 16, new Color(1f, 0.88f, 0.24f, qa * 0.85f), 1.6f);
                _cmdrPoly[0] = sideQuestMmDiamond + new Vector2(0, -4.8f);
                _cmdrPoly[1] = sideQuestMmDiamond + new Vector2(4.8f, 0);
                _cmdrPoly[2] = sideQuestMmDiamond + new Vector2(0, 4.8f);
                _cmdrPoly[3] = sideQuestMmDiamond + new Vector2(-4.8f, 0);
                DrawColoredPolygon(_cmdrPoly, new Color(0.05f, 0.06f, 0.09f, 0.94f));
                _cmdrPoly[0] = sideQuestMmDiamond + new Vector2(0, -3.4f);
                _cmdrPoly[1] = sideQuestMmDiamond + new Vector2(3.4f, 0);
                _cmdrPoly[2] = sideQuestMmDiamond + new Vector2(0, 3.4f);
                _cmdrPoly[3] = sideQuestMmDiamond + new Vector2(-3.4f, 0);
                DrawColoredPolygon(_cmdrPoly, new Color(1f, 0.90f, 0.28f, 0.98f));
            }

            // Pulsing color-coded dual-ripple sonar pings on UnderAttack
            for (int i = 0; i < _pings.Count; i++)
            {
                var ping = _pings[i];
                Vector2 pp = new(ping.WorldPos.X / map.WorldWidth * Size.X, ping.WorldPos.Y / map.WorldHeight * Size.Y);
                float a = Math.Clamp(ping.Life / ping.MaxLife, 0f, 1f);
                float phase1 = ((ping.MaxLife - ping.Life) * 2.2f) % 1f;
                float phase2 = (phase1 + 0.5f) % 1f;
                float r1 = 4f + phase1 * 18f;
                float r2 = 4f + phase2 * 18f;
                Color rc = ping.RingColor;
                DrawArc(pp, r1, 0, Mathf.Tau, 20, new Color(rc.R, rc.G, rc.B, a * (1f - phase1 * 0.55f)), 2.2f);
                DrawArc(pp, r2, 0, Mathf.Tau, 20, new Color(rc.R, rc.G, rc.B, a * (1f - phase2 * 0.65f) * 0.72f), 1.4f);
                const float tickIn = 4.2f, tickOut = 7.5f;
                Color tickCol = new(1f, 0.92f, 0.52f, a * 0.88f);
                DrawLine(pp + new Vector2(tickIn, 0f), pp + new Vector2(tickOut, 0f), tickCol, 1.4f);
                DrawLine(pp - new Vector2(tickIn, 0f), pp - new Vector2(tickOut, 0f), tickCol, 1.4f);
                DrawLine(pp + new Vector2(0f, tickIn), pp + new Vector2(0f, tickOut), tickCol, 1.4f);
                DrawLine(pp - new Vector2(0f, tickIn), pp - new Vector2(0f, tickOut), tickCol, 1.4f);
                DrawCircle(pp, 2.8f, new Color(1f, 0.90f, 0.34f, a));
                DrawCircle(pp, 1.2f, new Color(1f, 1f, 1f, a));
            }

            if (_camera != null)
            {
                Vector2 vpWorld = GetViewport().GetVisibleRect().Size / _camera.Zoom;
                Vector2 tl = _camera.Position - vpWorld * 0.5f;
                Rect2 camRect = new(tl.X / map.WorldWidth * Size.X, tl.Y / map.WorldHeight * Size.Y,
                    vpWorld.X / map.WorldWidth * Size.X, vpWorld.Y / map.WorldHeight * Size.Y);
                camRect = camRect.Intersection(new Rect2(Vector2.Zero, Size));
                if (camRect.Size.X > 1f && camRect.Size.Y > 1f)
                {
                    DrawRect(camRect.Grow(1f), new Color(0.04f, 0.05f, 0.08f, 0.72f), false, 1.4f);
                    DrawRect(camRect, new Color(1f, 0.92f, 0.55f, 0.92f), false, 1.5f);
                    float cl = MathF.Min(6f, MathF.Min(camRect.Size.X, camRect.Size.Y) * 0.35f);
                    Color cc = new(1f, 0.98f, 0.80f, 0.98f);
                    Vector2 camRectCorner = camRect.Position;
                    DrawLine(camRectCorner, camRectCorner + new Vector2(cl, 0), cc, 2.0f);
                    DrawLine(camRectCorner, camRectCorner + new Vector2(0, cl), cc, 2.0f);
                    Vector2 ctr = new(camRect.End.X, camRect.Position.Y);
                    DrawLine(ctr, ctr + new Vector2(-cl, 0), cc, 2.0f);
                    DrawLine(ctr, ctr + new Vector2(0, cl), cc, 2.0f);
                    Vector2 cbl = new(camRect.Position.X, camRect.End.Y);
                    DrawLine(cbl, cbl + new Vector2(cl, 0), cc, 2.0f);
                    DrawLine(cbl, cbl + new Vector2(0, -cl), cc, 2.0f);
                    DrawLine(camRect.End, camRect.End + new Vector2(-cl, 0), cc, 2.0f);
                    DrawLine(camRect.End, camRect.End + new Vector2(0, -cl), cc, 2.0f);
                }
            }
            DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.76f, 0.62f, 0.32f, 0.9f), false, 2f);
        }

        private static bool IsFootprintExplored(WorldMap map, BuildingEntity b)
        {
            for (int y = b.TileOrigin.Y; y < b.TileOrigin.Y + b.HeightTiles; y++)
                for (int x = b.TileOrigin.X; x < b.TileOrigin.X + b.WidthTiles; x++)
                    if (map.GetFog(x, y) != FogState.Unexplored) return true;
            return false;
        }
    }

    public partial class RtsHud : CanvasLayer
    {
        private static bool IsWeb => OperatingSystem.IsBrowser() || OS.HasFeature("web");

        public event Action? OnStartMatch;
        public event Action? OnRestartCurrentMode;
        public event Action<int>? OnStartCampaignMission;
        public event Action<SkirmishDifficulty>? OnSelectCampaignDifficulty;
        public event Action? OnCycleHeroAura;
        public event Action? OnCycleKeepBanner;
        public event Action? OnNextMission;
        public event Action<int>? OnHostLanMatch;
        public event Action<string, int>? OnJoinLanMatch;
        public event Action? OnCancelLanMatch;
        public event Action? OnReturnToTitle;
        public event Action? OnReplayIntro;
        public event Action? OnExitGame;
        public event Action? OnTogglePauseMenu;
        public event Action? OnResumeMatch;
        public event Action? OnToggleMusic;
        public event Action? OnToggleSfx;
        public event Action<bool>? OnToggleCompactHud;
        public event Action? OnCycleUiLayoutOverride;
        public event Action? OnToggleColorblind;
        public event Action<int>? OnUiScalePctChanged;
        public event Action<float>? OnMusicVolumeChanged;
        public event Action<float>? OnSfxVolumeChanged;
        public event Action<float>? OnAmbienceVolumeChanged;
        public event Action<float>? OnVoiceVolumeChanged;
        public event Action<int, WorkerDuty>? OnSetWorkerDuty;
        public event Action<MapPreset>? OnSelectMapPreset;
        public event Action<SkirmishDifficulty>? OnSelectDifficulty;
        public event Action<int>? OnSelectAiStrategy;
        public event Action<RaceId>? OnSelectPlayerRace;
        public event Action<RaceId>? OnSelectEnemyRace;
        public event Action<UnitType>? OnQueueXenoUnit;
        public event Action<float>? OnSetSimSpeed;
        public event Action? OnSnapCamp;
        public event Action? OnSnapCommander;
        public event Action<int>? OnSnapSquad;
        public event Action<int>? OnSnapHero;
        public event Action<int>? OnCastHeroSkill;
        public event Action<int>? OnCastHeroUlt;
        public event Action<int, bool>? OnHoverHeroAbility;
        public event Action<int>? OnCastUnitSpecial1;
        public event Action<int>? OnCastUnitSpecial2;
        public event Action<int>? OnToggleBurrow;
        public event Action<int>? OnToggleAutoCast;
        public event Action? OnSkipCutscene;
        public event Action? OnSnapAlert;
        public event Action? OnToggleZones;
        public event Action<BuildingType?>? OnSelectPlaceBuilding;
        public event Action? OnQueuePeasant;
        public event Action<int>? OnCancelQueue;
        public event Action<int, int>? OnCancelQueueAt;
        public event Action<int, int>? OnCancelDojoTrainee;
        public event Action? OnToggleAutoTrain;
        public event Action? OnCallToArms;
        public event Action? OnRepairAll;
        public event Action? OnToggleAutoRepair;
        public event Action<int>? OnPlantCreepNode;
        public event Action<BuildingType>? OnEvolveByBuildingType;
        public event Action<UnitType>? OnCrossTrainUnit;
        public event Action<UnitType>? OnOrderMountCavalry;
        public event Action<UnitType>? OnOrderForgeSpecialist;
        public event Action? OnQueueBallista;
        public event Action? OnQueueSapper;
        public event Action<int, UnitType>? OnQueueUnitAtBuilding;
        public event Action? OnQueueCatapult;
        public event Action? OnQueueGryphon;
        public event Action? OnQueueDragon;
        public event Action<int, BuildingType>? OnSendUnitToBuilding;
        public event Action<UpgradeKind>? OnResearchUpgrade;
        public event Action<int, TowerUpgradeMode>? OnUpgradeTower;
        public event Action<int>? OnReviveHero;
        public event Action<WorkerDuty, int>? OnAdjustDuty;
        public event Action<int, SquadOrderType>? OnBeginSquadOrder;
        public event Action<int>? OnBeginMoveUnit;
        public event Action<int>? OnBeginMoveSquad;
        public event Action<int>? OnBeginSetRally;
        public event Action<int>? OnBeginAssignToSquad;
        public event Action<int, int>? OnAssignUnitToSquad;
        public event Action? OnFormCompanyFromSelection;
        public event Action<int>? OnAssignSelectionToSquad;
        public event Action? OnSplitSelectionFromCompanies;
        public event Action<int>? OnGatherToSquad;
        public event Action<int>? OnSplitSquadHalf;
        public event Action<int, int>? OnMergeSquad;
        public event Action<int>? OnLeaveSquad;
        public event Action<int>? OnSelectSquad;
        public event Action<CommanderDirective>? OnCommanderDirective;
        public event Action? OnRallyAllSquads;
        public event Action<int>? OnReattachSquad;
        public event Action<int>? OnToggleAutoRecruit;
        public event Action<int>? OnPromoteUnit;
        public event Action<int>? OnPromoteCommander;
        public event Action<int>? OnAscendHero;
        public event Action<int>? OnJoinNearestSquad;
        public event Action<Vector2>? OnMinimapJump;
        public Func<Vector2, bool>? OnMinimapConsumeTacticalOrder;
        public event Action<Vector2>? OnMinimapOrder;
        public event Action? OnCycleIdleWorker;
        public event Action? OnAssignAllIdleToWork;
        public event Action? OnCancelModes;
        public event Action? OnOpenReplay;
        public event Action? OnReplayPlayPause;
        public event Action? OnReplayCycleSpeed;
        public event Action<float>? OnReplaySeek;
        public event Action? OnReplayNextBookmark;
        public event Action? OnReplayCycleFog;
        public event Action? OnReplayToggleFollow;
        public event Action? OnToggleSubtitles;
        public event Action? OnCycleShakeScale;
        public event Action? OnOpenMedals;
        public event Action? OnMapEditorUndo;
        public event Action? OnMapEditorRedo;
        public event Action<byte>? OnMapEditorStampSelect;
        public event Action? OnExitReplay;
        public event Action? OnOpenMapEditor;
        public event Action<TileKind, int>? OnMapEditorBrushChanged;
        public event Action? OnMapEditorPresetCycle;
        public event Action? OnMapEditorNewSeed;
        public event Action? OnMapEditorCopyCode;
        public event Action<string>? OnMapEditorLoadCode;
        public event Action<string>? OnMapEditorPlay;
        public event Action? OnMapEditorExit;
        public event Action<string, int>? OnJoinLanSpectate;
        public event Action? OnLanToggleReady;
        public event Action? OnLanHostLaunch;
        public event Action<string>? OnLanSendChat;
        public event Action? OnStartSurvival;
        public event Action<BattleMutator>? OnToggleMutator;
        public event Action<SurvivalBlessingKind>? OnPickSurvivalBlessing;
        public event Action? OnStartTutorial;
        public event Action<string>? OnPlayLoreVoice;
        public event Action? OnStopLoreVoice;
        public event Action<bool>? OnOpenSaveLoad;
        public event Action<int>? OnSaveSlot;
        public event Action<int>? OnLoadSlot;
        public event Action<int>? OnDeleteSlot;
        public event Action<CommanderDoctrine>? OnSelectDoctrine;
        public event Action<int>? OnBeginAttackMoveUnit;
        public event Action<int>? OnBeginPatrolUnit;
        public event Action<int>? OnHoldUnit;
        public event Action<int>? OnStopUnit;
        public event Action<int>? OnBeginBombardUnit;
        public event Action? OnSelectAllArmy;
        public event Action? OnCycleIdleArmy;
        public event Action? OnRequestUnitsCommandMenu;
        public event Action? OnGroupAttackMove;
        public event Action? OnGroupCycleFormation;
        public event Action? OnGroupHold;
        public event Action? OnGroupStop;
        public event Action<bool>? OnToggleLassoMode;
        public event Action<int, bool>? OnTapControlGroupPin;
        public event Action<int>? OnCycleSquadFormation;
        public event Action<int, HeroTalent>? OnChooseHeroTalent;
        public event Action<int, MerchantItemKind>? OnBuyMerchantItem;
        public event Action<int, MercenaryKind>? OnHireMercenary;
        public event Action<int, int>? OnUseHeroConsumable;
        public event Action<int, int>? OnDropHeroRelic;
        public event Action<int, int, int>? OnTransferHeroRelic;
        public event Action<string, Vector2>? OnRadialCommand; // ("amove"|"move"|"hold"|"rally"|"skill", worldPos)

        private sealed class BuildCardRefs
        {
            public BuildingType Type;
            public Button Button = null!;
            public TextureRect Icon = null!;
            public Label CostLabel = null!;
            public HBoxContainer CostRow = null!;
            public Label? TimberLabel;
            public Label? OreLabel;
        }

        private sealed class TrainBtnRefs
        {
            public UnitType UnitType;
            public Button Button = null!;
            public string BaseTag = "";
            public Label? TitleLabel;
            public Label? TimberLabel;
            public Label? OreLabel;
        }

        private sealed class TechCardRefs
        {
            public UpgradeKind Kind;
            public Button Button = null!;
            public Label TitleLabel = null!;
            public Label SubLabel = null!;
            public HBoxContainer CostRow = null!;
            public Label? TimberLabel;
            public Label? OreLabel;
            public ProgressBar ProgBar = null!;
        }

        private Font? _fontTitle;
        private Font? _fontBold;
        private Font? _fontSemi;
        private Texture2D? _studioLogo;

        private Control _root = null!;
        private Control _hudLayer = null!;
        private Control _titleOverlay = null!;
        private Control _titleMenuChrome = null!;
        private Control? _activeTopModal;
        private readonly Stack<Control> _modalReturnStack = new();
        private TextureRect? _titleBgArt;
        private ShaderMaterial? _titleBgMat;
        private Vector2 _titleParallax;
        private TitleAtmosphereCanvas? _titleAtmos;
        private PanelContainer _battleSetupModal = null!;
        private PanelContainer _workshopModal = null!;
        private GridContainer? _workshopGrid;
        private PanelContainer _loreCodexModal = null!;
        private VBoxContainer _loreContentBox = null!;
        private ScrollContainer _loreScroll = null!;
        private readonly List<ScrollContainer> _touchScrolls = new();
        private readonly List<Control> _touchSliders = new();
        private readonly Dictionary<int, StyleBoxFlat> _techStyleCache = new();
        private static readonly Dictionary<(ulong texId, uint tintRgba, int flags), StyleBoxTexture> _modernBtnStyleCache = new();
        private int _lastBuildCardsHash;
        private int _lastTechDetailHash;
        private int _lastTrainCardsHash;
        private int _lastTopResHash;
        private int _lastPopHash;
        private int _lastDayNightHash;
        private int _lastTimerSec = -1;
        private int _lastIdleUiHash;
        private int _lastDutyUiHash;
        private int _lastXenoSupplyHash;
        private int _lastXenoStatusHash;
        private int _lastMissionPillHash;
        private int _lastSpectatorHash;
        private int _lastQueueHash;
        private int _lastArmyBtnHash;
        private int _lastReviveCardHash;
        private int _lastDutyCountsHash;
        private int _lastHeroHash;
        private bool _heroHashInitialized;
        private readonly List<UnitEntity> _heroScratch = new(4);
        private readonly List<SquadEntity> _squadScratch = new(6);
        private readonly List<UnitType> _sqSubTypesScratch = new(8);
        private readonly List<UnitEntity> _sqUnitsScratch = new(16);
        private readonly Dictionary<Button, Label> _tabLabelCache = new();
        private Button? _editorUndoBtn;
        private Button? _editorRedoBtn;
        private HBoxContainer? _editorRow1;
        public bool IsHudButtonHoldCharging => _hudHoldBtn != null && !_hudHoldTriggered && _hudHoldTimer >= 0.08f;
        public bool IsCampaignBriefingVisible => _briefingModal != null && _briefingModal.Visible;
        private Label? _contextHpChipLbl;
        private bool _touchScrollActive;
        private int _touchScrollFinger = -1;
        private ScrollContainer? _touchScrollTarget;
        private bool _touchScrollDragging;
        private float _touchScrollAccumDist;
        private Vector2 _touchScrollFrac;
        private Vector2 _touchScrollVel;
        private readonly Button[] _loreTabBtns = new Button[6];
        private int _activeLoreTab;
        private int _manualBestiaryFilter;
        private string _activeLoreVoiceId = "lore_chronicle_intro";
        private Button? _loreListenBtn;
        private Button? _loreCloseBtn;
        private Button? _loreZoomBtn;
        private VBoxContainer? _loreBoxRef;
        private Label? _loreSubLbl;
        private readonly List<Label> _modalHeaderTitles = new();
        private Button? _pauseResumeBtn;
        private Button? _pauseEndGameBtn;
        private float _pauseEndConfirmTimer;
        private HBoxContainer? _pausePinnedRow;
        private Button? _manualBtn;
        private HBoxContainer? _pinStrip;
        private readonly Button[] _pinBtns = new Button[4];
        private int _pinHoldIdx = -1;
        private float _pinHoldElapsed;
        private bool _pinHoldFired;
        public UnitType? ActiveSubgroupType { get; private set; }
        public event Action<UnitType>? OnSelectSubgroupType;
        public void SetActiveSubgroup(UnitType? t) { ActiveSubgroupType = t; _lastContextKey = ""; RefreshContextDock(true); }
        private string _ironTechSelectedDetail = "Tap any building node above to inspect its role, prerequisites & unlocked units.";
        private bool _techTreeFitPhone = true;

        private static HBoxContainer MakeCostIconRow(int timber, int ore, Font? font, int iconPx, int fontSize, bool centered, out Label? timberLbl, out Label? oreLbl)
        {
            var row = new HBoxContainer
            {
                Alignment = centered ? BoxContainer.AlignmentMode.Center : BoxContainer.AlignmentMode.Begin,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            row.AddThemeConstantOverride("separation", 3);
            timberLbl = null;
            oreLbl = null;
            if (timber > 0)
            {
                if (SpriteVault.IconTimber != null)
                {
                    row.AddChild(new TextureRect
                    {
                        Texture = SpriteVault.IconTimber,
                        CustomMinimumSize = new Vector2(iconPx, iconPx),
                        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                        MouseFilter = Control.MouseFilterEnum.Ignore
                    });
                }
                timberLbl = new Label { Text = timber.ToString(), MouseFilter = Control.MouseFilterEnum.Ignore };
                if (font != null) timberLbl.AddThemeFontOverride("font", font);
                timberLbl.AddThemeFontSizeOverride("font_size", fontSize);
                timberLbl.AddThemeColorOverride("font_color", new Color(0.84f, 0.96f, 0.72f));
                row.AddChild(timberLbl);
            }
            if (timber > 0 && ore > 0)
            {
                row.AddChild(new Control { CustomMinimumSize = new Vector2(3, 0), MouseFilter = Control.MouseFilterEnum.Ignore });
            }
            if (ore > 0)
            {
                if (SpriteVault.IconOre != null)
                {
                    row.AddChild(new TextureRect
                    {
                        Texture = SpriteVault.IconOre,
                        CustomMinimumSize = new Vector2(iconPx, iconPx),
                        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                        MouseFilter = Control.MouseFilterEnum.Ignore
                    });
                }
                oreLbl = new Label { Text = ore.ToString(), MouseFilter = Control.MouseFilterEnum.Ignore };
                if (font != null) oreLbl.AddThemeFontOverride("font", font);
                oreLbl.AddThemeFontSizeOverride("font_size", fontSize);
                oreLbl.AddThemeColorOverride("font_color", new Color(1f, 0.88f, 0.48f));
                row.AddChild(oreLbl);
            }
            return row;
        }

        private static string FormatCost(int timber, int ore)
        {
            if (timber <= 0 && ore <= 0) return "Free";
            if (timber > 0 && ore > 0) return $"{timber} Timb • {ore} Ore";
            if (ore > 0) return $"{ore} Ore";
            return $"{timber} Timb";
        }
        private string _xenoTechSelectedDetail = "Tap any bio-structure node above to inspect its morph cost, creep bonus & evolutions.";
        private Label? _docDescLbl;
        private Label? _battleSummaryLbl;
        private Button? _quickTutPill;
        private Button? _quickLoadPill;
        private Button? _titleSettingsPill;
        private readonly Dictionary<BattleMutator, Button> _mutatorBtns = new();
        private PanelContainer? _blessingOverlay;
        private Label? _blessingHdrLbl;
        private ColorRect? _blessingRule;
        private GridContainer? _blessingRow;
        private string _lastBlessingKey = "";
        private PanelContainer _saveLoadModal = null!;
        private VBoxContainer _saveLoadListBox = null!;
        private Label _saveLoadHintLbl = null!;
        private bool _saveLoadAllowSave;
        private Control _pauseModal = null!;
        private Button[] _pauseTabBtns = Array.Empty<Button>();
        private readonly Control[] _pauseTabPanels = new Control[3];
        private Control? _pauseTabTray;
        private Label? _pauseHeaderLbl;
        private Label? _pauseSubLbl;
        private Button? _pauseDoneBtn;
        private bool _pauseSettingsOnly;
        private int _activePauseTab;
        private Button[] _setupTabBtns = Array.Empty<Button>();
        private readonly Control[] _setupTabPanels = new Control[3];
        private int _activeSetupTab;
        private Button[] _campTabBtns = Array.Empty<Button>();
        private Control? _campMissionsPanel;
        private Control? _campArmoryPanel;
        private int _activeCampTab;
        private Control _howToPlayModal = null!;
        private Control _endModal = null!;
        private Label? _endEpilogueLbl;
        private PanelContainer? _endRewardsBanner;
        private Label? _endRewardsLbl;
        private PanelContainer _campaignModal = null!;
        private VBoxContainer _campaignListBox = null!;
        private string _campaignArc = "IronCrown";
        private PlayerProfileData? _lastCampaignProfile;
        private readonly Button[] _campDiffBtns = new Button[3];
        private SkirmishDifficulty _selectedCampDiff = SkirmishDifficulty.Lord;
        private GridContainer? _endReportGrid;
        private MatchTimelineGraph? _endTimelineGraph;
        private VBoxContainer? _endWarLedgerBox;
        private Button? _endTabOverviewBtn;
        private Button? _endTabLedgerBtn;
        private Button? _armoryAuraBtn;
        private Button? _armoryBannerBtn;
        private Label? _armoryStarsLbl;
        private Label? _armoryHintLbl;
        private BattleMutator _hudSelectedMutators;
        private PlayerProfileData? _lastSyncedProfile;
        private Label? _endRankBadgeLbl;
        private PanelContainer _briefingModal = null!;
        private Label _briefActLbl = null!;
        private TextureRect _briefPortrait = null!;
        private Label _briefTitleLbl = null!;
        private Label _briefMetaLbl = null!;
        private readonly Button[] _briefDiffBtns = new Button[3];
        private string _briefFactionVsTag = "";
        private Label _briefPrologueLbl = null!;
        private Label _briefBodyLbl = null!;
        private Label _briefUnlockLbl = null!;
        private Label _briefObjLbl = null!;
        private Control _cutsceneOverlay = null!;
        private PanelContainer? _cineTopBar;
        private Label? _cineTopTitleLbl;
        private ColorRect? _cineSpeakerRule;
        private ColorRect? _cineProgressFill;
        private bool _cineHideHud;
        private PanelContainer _cineBotPanel = null!;
        private HBoxContainer _cineRow = null!;
        private Button _cineSkipBtn = null!;
        private bool _cineIsXeno;
        private PanelContainer _cinePortFrame = null!;
        private TextureRect _cinePortrait = null!;
        private Label _cineSpeakerLbl = null!;
        private Label _cineDialogueLbl = null!;
        private float _cineTimer;
        private float _cineMaxDuration = 7.8f;
        private float _cineTypeProgress;
        private int _cineFullLen;
        private readonly record struct CutsceneQueueEntry(string Speaker, string Title, UnitType Portrait, FactionId Faction, string Dialogue, float DurationSec, bool HideHud);
        private readonly Queue<CutsceneQueueEntry> _cutsceneQueue = new();
        private string _cineActiveDialogue = "";
        private int _pendingMissionId = 1;
        private PanelContainer _lanModal = null!;
        private Label _lanStatusLbl = null!;
        private VBoxContainer _lanDiscoveredBox = null!;
        private LineEdit _lanIpEdit = null!;
        private LineEdit _lanPortEdit = null!;
        private PanelContainer _missionPill = null!;
        private Label _missionPillLbl = null!;
        private PanelContainer? _bossWardBar;
        private ColorRect? _bossWardFill;
        private Label? _bossWardLbl;
        private int _lastBossWardHash;
        private int _lastBossWardMode;
        private Button? _callWaveBtn;
        private int _lastCallWaveTipWave = -1;
        public event Action? OnClickMissionPill;
        public event Action? OnCallSurvivalWaveEarly;
        private Button _nextMissionBtn = null!;
        private Label _endTitle = null!;
        private Label _endStats = null!;
        private Label _profileStatsLbl = null!;
        private Button _musicToggleBtn = null!;
        private Button _sfxToggleBtn = null!;
        private HSlider _musicSlider = null!;
        private HSlider _sfxSlider = null!;
        private HSlider _ambSlider = null!;
        private HSlider _voiceSlider = null!;
        private HSlider? _uiScaleSlider;
        private Label _musicVolLbl = null!;
        private Label _sfxVolLbl = null!;
        private Label _ambVolLbl = null!;
        private Label _voiceVolLbl = null!;
        private Label? _uiScaleVolLbl;
        private Label? _pauseTierLbl;
        private bool _syncingSliders;

        private readonly Dictionary<MapPreset, Button> _mapBtns = new();
        private readonly Dictionary<SkirmishDifficulty, Button> _diffBtns = new();
        private readonly Dictionary<int, Button> _aiStyleBtns = new();
        private readonly Dictionary<RaceId, Button> _pRaceBtns = new();
        private readonly Dictionary<RaceId, Button> _eRaceBtns = new();
        private GridContainer _buildGrid = null!;
        private RaceId _builtRace = RaceId.IronCrown;
        private readonly List<BuildCardRefs> _buildCards = new();
        private readonly List<TrainBtnRefs> _trainBtns = new();

        private PanelContainer _timberWell = null!;
        private PanelContainer _oreWell = null!;
        private Label _resTimber = null!;
        private Label _resOre = null!;
        private Label _resPop = null!;
        private Label _dayNightLbl = null!;
        private TextureRect? _dayNightIcon;
        private Label _timerLabel = null!;
        private Button _alertBtn = null!;
        private Button _idleBtn = null!;
        private Button _zonesBtn = null!;
        private Button _cmdBtn = null!;
        private readonly Button[] _coBtns = new Button[4];
        private MinimapControl _minimap = null!;
        private VBoxContainer _heroStrip = null!;

        private Label _modeBanner = null!;
        private Control _bannerPanel = null!;
        private VBoxContainer _toastLane = null!;
        private sealed class ToastEntry { public PanelContainer Panel = null!; public string Text = ""; public float Life; public float MaxLife; }
        private readonly List<ToastEntry> _toasts = new();

        private Control _tabBuild = null!;
        private Control _tabTrain = null!;
        private Control _tabXenoTrain = null!;
        private int _activeTab;
        private static int _savedDrawerTab;
        private Control _tabElite = null!;
        private Control _tabTech = null!;
        private Control _tabDuties = null!;
        private Button _tabBuildBtn = null!;
        private Button _tabTrainBtn = null!;
        private Button _tabEliteBtn = null!;
        private Button _tabTechBtn = null!;
        private Button _tabDutiesBtn = null!;

        private Button _autoTrainBtn = null!;
        private Label _queueLabel = null!;
        private Label _trainSupplyLbl = null!;
        private ProgressBar _keepTrainBar = null!;
        private HBoxContainer? _keepQueueIconRow;
        private string _lastKeepQueueKey = "";
        private HBoxContainer? _bldgQueueIconRow;
        private string _lastBldgQueueKey = "";
        private readonly List<TechCardRefs> _techCards = new();
        private GridContainer? _techGridRef;
        private GridContainer? _xenoGridRef;
        private GridContainer? _forgeGridRef;
        private GridContainer? _legGridRef;
        private PanelContainer? _techDetailBar;
        private TextureRect? _techDetailIcon;
        private Label? _techDetailTitle;
        private Label? _techDetailEffect;
        private Button? _techDetailActionBtn;
        private UpgradeKind _selectedTechKind = UpgradeKind.KeepTierUpgrade;
        private bool _selectedTechIsRevive;
        private bool _techHasExplicitSelection = true;
        private Button _reviveCardBtn = null!;
        private Label _reviveCardTitle = null!;
        private Label _reviveCardSub = null!;
        private PanelContainer _popWell = null!;
        private TextureRect? _timberWellIcon;
        private TextureRect? _oreWellIcon;
        private TextureRect? _popWellIcon;
        private Button _pauseBtn = null!;
        private Button _cycleSpeedBtn = null!;
        private float _lastNonPauseSpeed = 1.0f;
        private Label _timberDutyLbl = null!;
        private Label _oreDutyLbl = null!;
        private Label _buildDutyLbl = null!;
        private Label _dutyIdleLbl = null!;
        private Button _dutyFindIdleBtn = null!;
        private Button _dutyWorkAllBtn = null!;
        private Control _tabXenoElite = null!;
        private Label _xenoSupplyLbl = null!;
        private Label _xenoHiveStatusLbl = null!;
        private TextureRect? _idleBtnIcon;
        private Label? _idleBtnLabel;
        private Label _campProgressLbl = null!;

        private PanelContainer _drawerPanel = null!;
        private PanelContainer? _topBar;
        private PanelContainer? _minimapFrame;
        private PanelContainer? _portraitFrame;
        private RaceId? _hudChromeRace;
        private Button _drawerToggleBtn = null!;
        private Button? _toolsToggleBtn;
        private Button? _ctxHideBtn;
        private Control? _ctxHeaderSpacer;
        private HBoxContainer? _ctxHeaderRow;
        private Button? _bannerCancelBtn;
        private bool _toolsHidden;
        private bool _autoHiddenForPlacement;
        private bool _hasContextSelection;
        private bool _contextCollapsed;
        private Button _compactIdleBtn = null!;
        private Label? _compactIdleBtnLbl;
        private TextureRect? _compactIdleBtnIcon;
        private PanelContainer _replayBar = null!;
        private PanelContainer? _replayVsFrame;
        private Button _replayFogBtn = null!;
        private ColorRect _replayVsPlayer = null!;
        private ColorRect _replayVsEnemy = null!;
        private Label _replayVsLabel = null!;
        private Label _replayEconLbl = null!;
        private Label _replayTimeLbl = null!;
        private Button _replayPlayBtn = null!;
        private Button _replaySpeedBtn = null!;
        private HSlider _replaySlider = null!;
        private ReplayBookmarkTrack? _replayBookmarkTrack;

        private sealed partial class ReplayBookmarkTrack : Control
        {
            private readonly List<(float Ratio, Color Col)> _marks = new();
            private readonly Vector2[] _dia = new Vector2[4];
            private float _playRatio;

            public void SetMarks(IReadOnlyList<ReplayBookmark>? bookmarks, float duration, float startTime = 0f, float currentTime = 0f)
            {
                _marks.Clear();
                float span = MathF.Max(0.5f, duration - startTime);
                _playRatio = Math.Clamp((currentTime - startTime) / span, 0f, 1f);
                if (bookmarks != null && duration > startTime + 0.1f)
                {
                    for (int i = 0; i < bookmarks.Count; i++)
                    {
                        var b = bookmarks[i];
                        float ratio = Math.Clamp((b.TimeSec - startTime) / span, 0f, 1f);
                        string lbl = b.Label ?? "";
                        Color c = lbl.Contains("Hero", StringComparison.OrdinalIgnoreCase) ? new Color(1f, 0.86f, 0.30f)
                            : (lbl.Contains("Razed", StringComparison.OrdinalIgnoreCase) || lbl.Contains("Destroyed", StringComparison.OrdinalIgnoreCase) || lbl.Contains("Fell", StringComparison.OrdinalIgnoreCase) || lbl.Contains("Boss", StringComparison.OrdinalIgnoreCase)
                                ? new Color(1f, 0.38f, 0.34f)
                                : new Color(0.42f, 0.88f, 1f));
                        _marks.Add((ratio, c));
                    }
                }
                QueueRedraw();
            }

            public override void _Draw()
            {
                float w = Size.X;
                float h = Size.Y;
                if (w < 8f) return;
                float midY = h * 0.5f;
                float spanW = MathF.Max(1f, w - 16f);
                float playX = 8f + _playRatio * spanW;
                DrawRect(new Rect2(0, midY - 1.5f, w, 3f), new Color(0.24f, 0.30f, 0.40f, 0.72f));
                if (playX > 8.5f)
                    DrawRect(new Rect2(8f, midY - 1.5f, playX - 8f, 3f), new Color(0.96f, 0.80f, 0.34f, 0.88f));
                for (int i = 0; i < _marks.Count; i++)
                {
                    float x = 8f + _marks[i].Ratio * spanW;
                    Color c = _marks[i].Col;
                    DrawCircle(new Vector2(x, midY), 5.0f, new Color(c.R, c.G, c.B, 0.28f));
                    _dia[0] = new Vector2(x, 0f);
                    _dia[1] = new Vector2(x + 4f, midY);
                    _dia[2] = new Vector2(x, h);
                    _dia[3] = new Vector2(x - 4f, midY);
                    DrawColoredPolygon(_dia, c);
                    DrawCircle(new Vector2(x, midY), 1.2f, Colors.White);
                }
                DrawCircle(new Vector2(playX, midY), 3.6f, new Color(1f, 0.90f, 0.45f, 0.45f));
                DrawCircle(new Vector2(playX, midY), 2.1f, Colors.White);
            }
        }
        private bool _syncingReplaySlider;
        private Button _replayEventBtn = null!;
        private PanelContainer _mapEditorBar = null!;
        private LineEdit _editorCodeEdit = null!;
        private Button _editorBrushSizeBtn = null!;
        private readonly Dictionary<TileKind, Button> _editorBrushBtns = new();
        private readonly Button?[] _editorStampBtns = new Button?[3];
        private int _activeEditorStamp = -1;
        private bool _briefingReturnToEndModal;
        private TileKind _activeEditorBrush = TileKind.Forest;
        private int _activeEditorRadius = 1;
        private PanelContainer _spectatorBanner = null!;
        private Label _spectatorLbl = null!;
        private Button _lanReadyBtn = null!;
        private Button _lanLaunchBtn = null!;
        private ScrollContainer? _lanChatScroll;
        private VBoxContainer _lanChatLog = null!;
        private LineEdit _lanChatInput = null!;
        private PanelContainer _inMatchChatBar = null!;
        private LineEdit _inMatchChatInput = null!;
        private bool _replayModeActive;
        private bool _editorModeActive;
        private bool _spectatorModeActive;
        private Button? _lassoBtn;
        private VBoxContainer? _drawerBoxRef;
        private readonly List<(Control Btn, float PhoneH, float DeskH)> _drawerCompactBtns = new();
        private readonly List<(VBoxContainer Box, int PhoneSep, int DeskSep)> _drawerTabStacks = new();
        private readonly List<(GridContainer Grid, int PhoneSep, int DeskSep)> _drawerCompactGrids = new();
        private Button? _armyBtn;
        private Label? _armyBtnLbl;
        private readonly List<int> _selectedUnitIds = new();
        private Control? _radialOverlay;
        private readonly List<(string Cmd, Button Btn, Color BaseCol)> _radialButtons = new();
        private Control? _radialMenuHost;
        private RadialCompassBackdrop? _radialCompass;
        private LongPressChargeOverlay? _longPressRing;
        private EdgeAlertOverlay? _edgeAlerts;
        private SiegeVignetteOverlay? _siegeVignette;
        public Func<Vec2, Vector2>? WorldToScreenQuery { get; set; }
        private bool _hidContextForQuickPopup;
        private bool _hidDrawerForQuickPopup;
        private PanelContainer? _quickUnitPopup;
        private Label? _quickUnitTitle;
        private ColorRect? _quickUnitRule;
        private bool? _quickUnitLastXeno;
        private GridContainer? _quickUnitGrid;
        private Vector2 _radialWorldPos;
        private Button? _radialSkillBtn;
        private Button? _radialHoldBtn;
        private Button? _radialAmoveBtn;
        private Button? _radialMoveBtn;
        private Button? _radialPatrolBtn;
        private Button? _radialStopBtn;
        private ColorRect? _lassoVisual;
        private Panel? _lassoBorder;
        private Label? _lassoBadge;
        private Button? _editorCopyBtn;
        private Button? _editorLoadBtn;
        private Button? _editorPlayBtn;
        private Button? _editorBackBtn;
        private Button? _survivalTitleBtn;
        private readonly Dictionary<CommanderDoctrine, Button> _docBtns = new();
        private HFlowContainer? _docRow;
        private int _lastIdleCount;
        private Button _compactHudBtn = null!;
        private Button? _colorblindBtn;
        private Button? _hudScaleBtn;
        private Button? _subtitlesBtn;
        private Button? _shakeScaleBtn;
        private Button? _replayFollowBtn;
        public Func<bool>? IsVoiceLoadingCheck;
        private PanelContainer? _subtitlePanel;
        private int _lastSubtitleStyleKey = -1;
        private Label? _subtitleLbl;
        private float _subtitleTimer;
        private PanelContainer? _hudInfoPopover;
        private TextureRect? _hudInfoIcon;
        private PanelContainer? _hudInfoIconFrame;
        private ColorRect? _hudInfoRule;
        private bool? _hudInfoLastXeno;
        private Label? _hudInfoTitle;
        private Label? _hudInfoBody;
        private Label? _hudInfoHint;
        private Control? _hudInfoOwnerBtn;
        private string _hudInfoSuppressedTip = "";
        private Control? _hudHoldBtn;
        private int _hudHoldFinger = -1;
        private Vector2 _hudHoldStartPos;
        private Func<(string Title, string Body, Texture2D? Icon)>? _hudHoldProvider;
        private float _hudHoldTimer;
        private bool _hudHoldTriggered;
        private bool _hudInfoPinnedByTouch;
        private float _hudInfoAutoHideTimer;
        private Control? _hudSuppressNextPressBtn;
        private PanelContainer? _medalsModal;
        private Label? _medalsStatsLbl;
        private GridContainer? _medalsGrid;
        private ProgressBar? _medalsProgBar;
        private ProgressBar? _campProgBar;
        private PanelContainer? _dutyIdleCard;
        private PanelContainer? _briefPortFrame;
        private ColorRect? _briefRule;
        private PanelContainer? _briefStoryCard;
        private Button? _briefLaunchBtn;
        private readonly List<(PanelContainer Card, Color BaseTint)> _dutyCardPanels = new();
        private Button? _pauseRestartBtn;
        private bool _compactHudMode;
        private bool _prevLargeTouchActions;
        private bool IsLargeTouchActionMode => _compactHudMode || _layoutDecision.Tier != UiLayoutTier.Desktop || GetViewport().GetVisibleRect().Size.X < 1080f;
        private int _uiLayoutOverride;
        private UiLayoutDecision _layoutDecision = UiScalePolicy.Compute(1280f, 720f, 96f, false, false, 100, 0);
        private bool _drawerCollapsed;
        private sealed class ResponsiveModalEntry
        {
            public PanelContainer Card = null!;
            public Vector2 IdealSize;
            public ScrollContainer? InnerScroll;
            public float MinScrollHeight;
            public StyleBoxTexture? OrnateStyle;
            public StyleBoxFlat? FlatStyle;
            public int DesktopPadH;
            public int DesktopPadV;
        }
        private readonly List<ResponsiveModalEntry> _responsiveModals = new();
        private VBoxContainer? _titleMenuHost;
        private VBoxContainer? _titleBtnCol;
        private TextureRect? _titleStudioLogo;
        private Label? _titleHookLbl;
        private Label? _titleSubLbl;
        private Label? _titleMainLbl;
        private ColorRect? _titleAccentRule;
        private readonly List<Button> _titlePrimaryBtns = new();
        private BoxContainer? _titleBottomBar;
        private PanelContainer? _titleStatsPill;
        private ScrollContainer? _loreScrollContainerRef;
        private PanelContainer? _loreFrameRef;
        private GridContainer? _setupMapGrid;
        private GridContainer? _setupLaunchGrid;
        private Button? _setupPlayBtn;
        private Button? _setupLanBtn;
        private Button? _setupBackBtn;
        private VBoxContainer? _campBoxRef;
        private Button? _campCloseBtn;
        private ScrollContainer? _briefScrollRef;
        private PanelContainer? _briefingModalCard;
        private PanelContainer? _dayNightWell;
        private PanelContainer? _timerWell;
        private Button? _campTopBtn;
        private Button? _menuTopBtn;
        private PanelContainer _contextPanel = null!;
        private TextureRect _contextPortrait = null!;
        private Label _contextTitle = null!;
        private Label _contextSub = null!;
        private HFlowContainer _unitStatsRow = null!;
        private Label _heroXpLabel = null!;
        private ProgressBar _heroXpBar = null!;
        private HBoxContainer _buildingProgRow = null!;
        private Label _buildingProgLbl = null!;
        private ProgressBar _buildingProgBar = null!;
        private HFlowContainer _relicSocketRow = null!;
        private HFlowContainer _contextActions = null!;

        public readonly struct HudAuditMetrics
        {
            public readonly int ButtonCount;
            public readonly float MinButtonHeight;
            public readonly bool HasOverlap;
            public readonly bool BuildIconsValid;
            public readonly string ViewportSize;
            public HudAuditMetrics(int count, float minH, bool overlap, bool iconsValid, string vp)
            { ButtonCount = count; MinButtonHeight = minH; HasOverlap = overlap; BuildIconsValid = iconsValid; ViewportSize = vp; }
        }

        public HudAuditMetrics GetHudAuditMetrics()
        {
            Rect2 dRect = _drawerPanel.GetGlobalRect();
            Rect2 cRect = _contextPanel.GetGlobalRect();
            bool overlap = (_drawerPanel.Visible && _contextPanel.Visible && dRect.Intersects(cRect))
                || (_drawerToggleBtn != null && _drawerToggleBtn.Visible && _contextPanel.Visible && _drawerToggleBtn.GetGlobalRect().Intersects(cRect));
            bool iconsValid = _buildCards.Count == GameCatalog.GetBuildableList(_builtRace).Length;
            for (int i = 0; i < _buildCards.Count; i++)
            {
                var c = _buildCards[i];
                if (c.Icon.Texture == null || c.Icon.Size.X > 96f || c.Icon.Size.Y > 96f || c.Icon.Size.X < 16f)
                    iconsValid = false;
            }
            int count = 0; float minH = 999f;
            ScanButtons(_hudLayer, ref count, ref minH);
            Vector2 vp = GetViewport().GetVisibleRect().Size;
            return new HudAuditMetrics(count, count > 0 ? minH : 0f, overlap, iconsValid, $"{(int)vp.X}x{(int)vp.Y}");
        }

        private static void ScanButtons(Node node, ref int count, ref float minH)
        {
            if (node is Button b && b.Visible && b.IsVisibleInTree())
            {
                count++;
                float h = b.Size.Y > 1f ? b.Size.Y : b.CustomMinimumSize.Y;
                // Inline queue-cancel portrait chips are intentionally compact (user-requested smaller icons).
                if (b.HasMeta("compact_chip"))
                {
                    if (h > 0f && h < 24f && h < minH) minH = h;
                }
                else if (h > 0f && h < minH)
                {
                    minH = h;
                }
            }
            for (int i = 0; i < node.GetChildCount(); i++) ScanButtons(node.GetChild(i), ref count, ref minH);
        }

        public FormationKind GroupFormation { get; set; } = FormationKind.Line;
        public bool IsIdleWorkerBadgeVisible => _idleBtn != null && _idleBtn.Visible;
        public void CloseCampaignModal()
        {
            if (_briefingModal != null && _briefingModal.Visible) CloseTopModal(_briefingModal);
            if (_campaignModal != null && _campaignModal.Visible) CloseTopModal(_campaignModal);
        }
        public void SelectTab(int tabIdx)
        {
            if ((tabIdx == 2 && _tabEliteBtn != null && !_tabEliteBtn.Visible)
                || (tabIdx == 3 && _tabTechBtn != null && !_tabTechBtn.Visible))
                return;
            _toolsHidden = false;
            _drawerCollapsed = false;
            SwitchDrawerTab(tabIdx);
            ApplyToolsVisibility();
        }

        private readonly Dictionary<float, Button> _speedBtns = new();

        private SimulationWorld? _world;
        private FactionId _localFaction = FactionId.Player;
        public FactionId LocalFaction { get => _localFaction; set { _localFaction = value; if (_minimap != null) _minimap.LocalFaction = value; } }
        public bool IsTouchDevice { get; set; }
        private bool _sawTouchInput;
        private float _voiceLoadPollTimer;
        private bool _cachedWebVoiceLoading;
        private int _lastTechCardsHash;

        public override void _Notification(int what)
        {
            if (what == NotificationApplicationPaused || what == NotificationWMWindowFocusOut)
            {
                _touchScrollActive = false;
                _touchScrollFinger = -1;
                _touchScrollDragging = false;
                _touchScrollTarget = null;
                _touchScrollVel = Vector2.Zero;
                _hudHoldBtn = null;
                _hudHoldFinger = -1;
                _hudHoldProvider = null;
                _hudHoldTimer = 0f;
                _hudHoldTriggered = false;
                _pinHoldIdx = -1;
                _pinHoldElapsed = 0f;
                _pinHoldFired = false;
            }
        }

        private bool _revealAllUnits;
        public bool RevealAllUnits { get => _revealAllUnits; set { _revealAllUnits = value; if (_minimap != null) _minimap.RevealAllUnits = value; } }
        private bool _colorblindMode;
        public bool ColorblindMode
        {
            get => _colorblindMode;
            set
            {
                _colorblindMode = value;
                if (_minimap != null) _minimap.ColorblindMode = value;
                _lastContextKey = "";
                _heroHashInitialized = false;
                _lastPopHash = 0;
                _lastDayNightHash = 0;
                _lastIdleUiHash = 0;
                if (_replayVsPlayer != null) _replayVsPlayer.Color = value ? new Color(0.18f, 0.84f, 0.98f) : new Color(0.26f, 0.62f, 0.98f);
                if (_replayVsEnemy != null) _replayVsEnemy.Color = value ? new Color(0.98f, 0.66f, 0.14f) : new Color(0.94f, 0.28f, 0.24f);
                if (_endTimelineGraph != null) _endTimelineGraph.ColorblindMode = value;
                SyncLassoColorblindVisuals();
            }
        }
        private Color CbPositiveCol => _colorblindMode ? new Color(0.26f, 0.92f, 1f) : new Color(0.56f, 0.96f, 0.62f);
        private Color CbNegativeCol => _colorblindMode ? new Color(1f, 0.66f, 0.16f) : new Color(1f, 0.46f, 0.40f);
        private void SyncLassoColorblindVisuals()
        {
            if (_lassoVisual != null)
                _lassoVisual.Color = _colorblindMode ? new Color(0.20f, 0.86f, 1f, 0.20f) : new Color(0.32f, 0.96f, 0.56f, 0.18f);
            if (_lassoBorder != null)
                _lassoBorder.AddThemeStyleboxOverride("panel", MakePanelStyle(Colors.Transparent, _colorblindMode ? new Color(0.32f, 0.92f, 1f, 0.95f) : new Color(0.42f, 1f, 0.62f, 0.92f), 2, 0, 0));
            if (_lassoBadge != null)
            {
                _lassoBadge.AddThemeColorOverride("font_color", _colorblindMode ? new Color(0.86f, 0.98f, 1f, 0.98f) : new Color(0.84f, 1f, 0.90f, 0.98f));
                var lbStyle = MakePanelStyle(_colorblindMode ? new Color(0.03f, 0.10f, 0.16f, 0.88f) : new Color(0.03f, 0.14f, 0.08f, 0.86f), _colorblindMode ? new Color(0.32f, 0.92f, 1f, 0.78f) : new Color(0.42f, 1f, 0.62f, 0.72f), 1, 4, 2);
                if (lbStyle is StyleBoxFlat lbFlat) lbFlat.SetCornerRadiusAll(4);
                _lassoBadge.AddThemeStyleboxOverride("normal", lbStyle);
            }
        }
        private (float Top, float Bottom, float Left, float Right) GetSafeInsetsLogical()
        {
            try
            {
                Vector2I win = DisplayServer.WindowGetSize();
                Rect2I safe = DisplayServer.GetDisplaySafeArea();
                if (win.X <= 0 || win.Y <= 0 || safe.Size.X <= 0 || safe.Size.Y <= 0) return (0f, 0f, 0f, 0f);
                if (safe.Position.X <= 0 && safe.Position.Y <= 0 && safe.End.X >= win.X && safe.End.Y >= win.Y) return (0f, 0f, 0f, 0f);
                Vector2 vp = GetViewport()?.GetVisibleRect().Size ?? Vector2.Zero;
                float sfFallback = MathF.Max(0.5f, GetTree()?.Root?.ContentScaleFactor ?? 1f);
                float sx = vp.X > 10f ? MathF.Max(0.5f, win.X / vp.X) : sfFallback;
                float sy = vp.Y > 10f ? MathF.Max(0.5f, win.Y / vp.Y) : sfFallback;
                float top = Math.Clamp(safe.Position.Y / sy, 0f, 64f);
                float left = Math.Clamp(safe.Position.X / sx, 0f, 64f);
                float right = Math.Clamp((win.X - safe.End.X) / sx, 0f, 64f);
                float bottom = Math.Clamp((win.Y - safe.End.Y) / sy, 0f, 48f);
                return (top, bottom, left, right);
            }
            catch { return (0f, 0f, 0f, 0f); }
        }
        private static void ReleasePressedButtonsIn(Node? root)
        {
            if (root == null) return;
            foreach (Node ch in root.GetChildren())
            {
                if (ch is BaseButton bb)
                {
                    if (bb.ButtonPressed) bb.ButtonPressed = false;
                    if (bb.HasFocus()) bb.ReleaseFocus();
                }
                if (ch.GetChildCount() > 0) ReleasePressedButtonsIn(ch);
            }
        }
        private int _selectedUnitId = -1;
        private int _selectedBuildingId = -1;
        private int _selectedSquadId = -1;
        private BuildingType? _activePlacingType;
        private string _lastContextKey = "";
        private float _uiAnimTime;
        private bool _isSupplyBlocked;
        private int _lastIdleArmyCount;
        private Color _alertBaseCol = Colors.White;
        private bool _alertIsCritical;
        private Font? _fontTabular;
        private sealed class HeroStripRefs
        {
            public int HeroId;
            public bool CompactIconOnly;
            public Button Pill = null!;
            public Label? LevelBadge;
            public Label? TalentPip;
            public ColorRect HpBar = null!;
            public Button? SkillBtn;
            public ColorRect? SkillBar;
            public Button? UltBtn;
            public ColorRect? UltBar;
            public Button? TalentBtn;
            public int LastLevel = -1;
            public int LastHpPct = -1;
            public int LastRelicCnt = -1;
            public int LastSkillSec = -2;
            public int LastUltSec = -2;
            public float SkillReadyFlash;
            public float UltReadyFlash;
        }
        private readonly List<HeroStripRefs> _heroRefs = new();
        private int _pendingRelicDropHeroId = -1;
        private int _pendingRelicDropSlot = -1;
        private double _pendingRelicDropUntilSec;

        private void ApplyTabularFont(Label lbl)
        {
            if (_fontTabular != null) lbl.AddThemeFontOverride("font", _fontTabular);
        }

        public override void _Ready()
        {
            Layer = 10;
            SpriteVault.EnsureLoaded();
            _fontTitle = GD.Load<Font>("res://Assets/Fonts/Cinzel-Variable.ttf") ?? ThemeDB.FallbackFont;
            _fontBold = GD.Load<Font>("res://Assets/Fonts/Rajdhani-Bold.ttf") ?? ThemeDB.FallbackFont;
            _fontSemi = GD.Load<Font>("res://Assets/Fonts/Rajdhani-SemiBold.ttf") ?? ThemeDB.FallbackFont;
            var tabVar = new FontVariation { BaseFont = _fontBold };
            var feats = new Godot.Collections.Dictionary { { "tnum", 1 } };
            tabVar.OpentypeFeatures = feats;
            _fontTabular = tabVar;
            _studioLogo = ResourceLoader.Exists("res://Assets/Sprites/ui/wonky_wolf_logo.png")
                ? GD.Load<Texture2D>("res://Assets/Sprites/ui/wonky_wolf_logo.png") : null;

            _root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            AddChild(_root);

            BuildHudLayer();
            BuildCutsceneOverlay();
            BuildTitleOverlay();
            BuildPauseModal();
            BuildHowToPlayModal();
            BuildEndModal();
            GetViewport().SizeChanged += OnViewportSizeChanged;
            ApplyResponsiveBottomLayout();
            ApplyResponsiveModalsAndTitle();
            HideAll();
        }

        public override void _ExitTree()
        {
            var vp = GetViewport();
            if (vp != null) vp.SizeChanged -= OnViewportSizeChanged;
        }

        private void OnViewportSizeChanged()
        {
            ApplyResponsiveBottomLayout();
            ApplyResponsiveModalsAndTitle();
        }

        public bool IsCompactHudMode => _compactHudMode;
        public UiLayoutTier CurrentLayoutTier => _layoutDecision.Tier;

        public void ApplyLayoutProfile(UiLayoutDecision decision, int layoutOverride = 0)
        {
            bool wasCompact = _compactHudMode;
            _layoutDecision = decision;
            _uiLayoutOverride = Math.Clamp(layoutOverride, 0, 2);
            _compactHudMode = decision.IsCompactHud;
            if (!wasCompact && _compactHudMode && !_drawerCollapsed) _drawerCollapsed = true;
            if (_uiScaleVolLbl != null && _uiScaleSlider != null)
            {
                int pct = UiScalePolicy.SnapScalePct((int)MathF.Round((float)_uiScaleSlider.Value));
                _uiScaleVolLbl.Text = decision.IsScaleClamped ? $"{pct}% MAX" : $"{pct}%";
            }
            UpdateHudModeButtonLabel();
            ApplyResponsiveBottomLayout();
            ApplyResponsiveModalsAndTitle();
        }

        private void UpdateHudModeButtonLabel()
        {
            if (_compactHudBtn == null) return;
            string tierName = _layoutDecision.Tier switch
            {
                UiLayoutTier.Phone => "PHONE",
                UiLayoutTier.Tablet => "TABLET",
                _ => "DESKTOP"
            };
            _compactHudBtn.Text = _uiLayoutOverride switch
            {
                1 => "LAYOUT: COMPACT (PHONE)",
                2 => "LAYOUT: FULL (DESKTOP)",
                _ => $"LAYOUT: AUTO ({tierName})"
            };
            if (_pauseTierLbl != null)
            {
                int pct = (int)MathF.Round(_layoutDecision.ContentScale * 100f);
                _pauseTierLbl.Text = $"Screen: {tierName} • {(int)MathF.Round(_layoutDecision.LogicalWidth)}×{(int)MathF.Round(_layoutDecision.LogicalHeight)} ({pct}%)";
            }
        }

        public void SetCompactHudMode(bool compact)
        {
            _compactHudMode = compact;
            _drawerCollapsed = compact;
            _uiLayoutOverride = compact ? 1 : 2;
            UpdateHudModeButtonLabel();
            ApplyResponsiveBottomLayout();
            ApplyResponsiveModalsAndTitle();
        }

        private static Theme? _sleekScrollTheme;

        private static Theme GetSleekScrollTheme()
        {
            if (_sleekScrollTheme != null) return _sleekScrollTheme;
            var th = new Theme();
            var track = new StyleBoxFlat
            {
                BgColor = new Color(0.03f, 0.04f, 0.07f, 0.65f),
                CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
                ContentMarginLeft = 2, ContentMarginRight = 2, ContentMarginTop = 2, ContentMarginBottom = 2
            };
            var grab = new StyleBoxFlat
            {
                BgColor = new Color(0.76f, 0.60f, 0.24f, 0.72f),
                CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4
            };
            var grabHi = new StyleBoxFlat
            {
                BgColor = new Color(0.96f, 0.78f, 0.36f, 0.95f),
                CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4
            };
            var empty = new StyleBoxEmpty();
            foreach (string cls in new[] { "VScrollBar", "HScrollBar" })
            {
                th.SetStylebox("scroll", cls, track);
                th.SetStylebox("grabber", cls, grab);
                th.SetStylebox("grabber_highlight", cls, grabHi);
                th.SetStylebox("grabber_pressed", cls, grabHi);
                th.SetStylebox("increment", cls, empty);
                th.SetStylebox("decrement", cls, empty);
                th.SetStylebox("increment_highlight", cls, empty);
                th.SetStylebox("decrement_highlight", cls, empty);
                th.SetStylebox("increment_pressed", cls, empty);
                th.SetStylebox("decrement_pressed", cls, empty);
                th.SetConstant("minimum_grab_size", cls, 28);
            }
            _sleekScrollTheme = th;
            return th;
        }

        private static void ApplySleekScrollbarTheme(ScrollContainer scroll)
        {
            scroll.Theme = GetSleekScrollTheme();
        }

        private void RegisterTouchScroll(ScrollContainer scroll)
        {
            if (!_touchScrolls.Contains(scroll))
                _touchScrolls.Add(scroll);
        }

        private bool IsPointOnVisibleTouchSlider(Vector2 screenPos)
        {
            for (int i = _touchSliders.Count - 1; i >= 0; i--)
            {
                var sl = _touchSliders[i];
                if (!GodotObject.IsInstanceValid(sl)) { _touchSliders.RemoveAt(i); continue; }
                if (!sl.IsVisibleInTree()) continue;
                if (sl.GetGlobalRect().GrowIndividual(8f, 12f, 8f, 12f).HasPoint(screenPos))
                    return true;
            }
            return false;
        }

        private static bool CanScrollContainerScroll(ScrollContainer sc)
        {
            var vb = sc.GetVScrollBar();
            bool canV = sc.VerticalScrollMode != ScrollContainer.ScrollMode.Disabled && vb != null && vb.MaxValue > vb.Page + 1.0;
            var hb = sc.GetHScrollBar();
            bool canH = sc.HorizontalScrollMode != ScrollContainer.ScrollMode.Disabled && hb != null && hb.MaxValue > hb.Page + 1.0;
            return canV || canH;
        }

        private ScrollContainer? FindTopTouchScrollAt(Vector2 screenPos)
        {
            ScrollContainer? best = null;
            int bestDepth = -1;
            int bestOrder = -1;
            for (int i = _touchScrolls.Count - 1; i >= 0; i--)
            {
                var sc = _touchScrolls[i];
                if (!GodotObject.IsInstanceValid(sc)) { _touchScrolls.RemoveAt(i); continue; }
                if (!sc.IsVisibleInTree()) continue;
                if (!sc.GetGlobalRect().HasPoint(screenPos)) continue;
                if (!CanScrollContainerScroll(sc)) continue;

                // Prefer modal/overlay higher in draw order, then deeper nested scroll
                int order = 0;
                int depth = 0;
                Node? cur = sc;
                while (cur != null)
                {
                    depth++;
                    if (cur is Control c && c.GetParent() == _root)
                        order = c.GetIndex() + 10;
                    cur = cur.GetParent();
                }
                if (order > bestOrder || (order == bestOrder && depth > bestDepth))
                {
                    best = sc;
                    bestOrder = order;
                    bestDepth = depth;
                }
            }
            return best;
        }

        private void ApplyTouchScrollDelta(ScrollContainer sc, Vector2 scrollDelta)
        {
            if (sc.VerticalScrollMode != ScrollContainer.ScrollMode.Disabled)
            {
                _touchScrollFrac.Y += scrollDelta.Y;
                int dy = (int)MathF.Truncate(_touchScrollFrac.Y);
                if (dy != 0)
                {
                    _touchScrollFrac.Y -= dy;
                    var vb = sc.GetVScrollBar();
                    int maxV = vb != null ? Math.Max(0, (int)Math.Ceiling(vb.MaxValue - vb.Page)) : int.MaxValue;
                    sc.ScrollVertical = Math.Clamp(sc.ScrollVertical + dy, 0, maxV);
                }
            }
            if (sc.HorizontalScrollMode != ScrollContainer.ScrollMode.Disabled)
            {
                _touchScrollFrac.X += scrollDelta.X;
                int dx = (int)MathF.Truncate(_touchScrollFrac.X);
                if (dx != 0)
                {
                    _touchScrollFrac.X -= dx;
                    var hb = sc.GetHScrollBar();
                    int maxH = hb != null ? Math.Max(0, (int)Math.Ceiling(hb.MaxValue - hb.Page)) : int.MaxValue;
                    sc.ScrollHorizontal = Math.Clamp(sc.ScrollHorizontal + dx, 0, maxH);
                }
            }
        }

        public override void _Input(InputEvent @event)
        {
            // Cancel touch long-press inspector cleanly on finger lift or drag >10px BEFORE touch-scroll consumes events!
            if (_hudHoldBtn != null)
            {
                if (@event is InputEventScreenTouch stHud && !stHud.Pressed && (_hudHoldFinger < 0 || stHud.Index == _hudHoldFinger))
                {
                    if (_hudHoldTriggered && _hudHoldBtn is BaseButton hbb && IsInstanceValid(hbb))
                        hbb.ButtonPressed = false;
                    _hudHoldBtn = null;
                    _hudHoldFinger = -1;
                    _hudHoldProvider = null;
                    _hudHoldTimer = 0f;
                    _hudHoldTriggered = false;
                    _longPressRing?.SetState(false, Vector2.Zero, 0f, false);
                }
                else if (@event is InputEventScreenDrag sdHud && (_hudHoldFinger < 0 || sdHud.Index == _hudHoldFinger))
                {
                    if (sdHud.Position.DistanceTo(_hudHoldStartPos) > 10f)
                    {
                        bool wasTriggered = _hudHoldTriggered;
                        if (wasTriggered && _hudHoldBtn is BaseButton hbb && IsInstanceValid(hbb))
                            hbb.ButtonPressed = false;
                        _hudHoldBtn = null;
                        _hudHoldFinger = -1;
                        _hudHoldProvider = null;
                        _hudHoldTimer = 0f;
                        _hudHoldTriggered = false;
                        if (!wasTriggered && _hudSuppressNextPressBtn != null) _hudSuppressNextPressBtn = null;
                        _longPressRing?.SetState(false, Vector2.Zero, 0f, false);
                    }
                }
            }
            if (_hudInfoPinnedByTouch && _hudInfoPopover != null && _hudInfoPopover.Visible)
            {
                if ((@event is InputEventScreenTouch stPop && stPop.Pressed)
                    || (@event is InputEventMouseButton mbPop && mbPop.Pressed))
                {
                    HideHudInfoPopover();
                }
            }
            if (@event is InputEventScreenTouch st)
            {
                _sawTouchInput = true;
                if (st.Pressed)
                {
                    if (!_touchScrollActive && !IsPointOnVisibleTouchSlider(st.Position)
                        && !(_lassoVisual != null && _lassoVisual.Visible) && !IsRadialOrQuickMenuOpen)
                    {
                        var sc = FindTopTouchScrollAt(st.Position);
                        if (sc != null)
                        {
                            _touchScrollActive = true;
                            _touchScrollFinger = st.Index;
                            _touchScrollTarget = sc;
                            _touchScrollDragging = false;
                            _touchScrollAccumDist = 0f;
                            _touchScrollFrac = Vector2.Zero;
                            _touchScrollVel = Vector2.Zero;
                        }
                    }
                }
                else if (_touchScrollActive && st.Index == _touchScrollFinger)
                {
                    bool wasDragging = _touchScrollDragging;
                    _touchScrollActive = false;
                    _touchScrollFinger = -1;
                    _touchScrollDragging = false;
                    if (wasDragging)
                        GetViewport().SetInputAsHandled();
                }
            }
            else if (@event is InputEventScreenDrag sd && _touchScrollActive && sd.Index == _touchScrollFinger)
            {
                if (_touchScrollTarget == null || !GodotObject.IsInstanceValid(_touchScrollTarget) || !_touchScrollTarget.IsVisibleInTree())
                {
                    _touchScrollActive = false;
                    _touchScrollTarget = null;
                    _touchScrollDragging = false;
                    return;
                }
                _touchScrollAccumDist += MathF.Abs(sd.Relative.X) + MathF.Abs(sd.Relative.Y);
                if (_touchScrollAccumDist >= 8f)
                {
                    if (!_touchScrollDragging)
                    {
                        _touchScrollDragging = true;
                        ReleasePressedButtonsIn(_touchScrollTarget);
                        if (_hudHoldBtn != null)
                        {
                            _hudSuppressNextPressBtn = _hudHoldBtn;
                            _hudHoldBtn.ReleaseFocus();
                            _hudHoldBtn = null;
                            _hudHoldFinger = -1;
                            _hudHoldProvider = null;
                            _hudHoldTimer = 0f;
                            _hudHoldTriggered = false;
                        }
                    }
                }
                if (_touchScrollDragging)
                {
                    Vector2 delta = -sd.Relative;
                    ApplyTouchScrollDelta(_touchScrollTarget, delta);
                    float dt = MathF.Max(0.012f, (float)GetProcessDeltaTime());
                    Vector2 instVel = delta / dt;
                    instVel.X = Math.Clamp(instVel.X, -2200f, 2200f);
                    instVel.Y = Math.Clamp(instVel.Y, -2200f, 2200f);
                    _touchScrollVel = _touchScrollVel.Lerp(instVel, 0.55f);
                    GetViewport().SetInputAsHandled();
                }
            }
        }

        private ScrollContainer WrapScrollableBody(Control body)
        {
            body.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var scroll = new ScrollContainer
            {
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
                VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                FollowFocus = true
            };
            ApplySleekScrollbarTheme(scroll);
            RegisterTouchScroll(scroll);
            scroll.AddChild(body);
            return scroll;
        }

        private static void ResizeIconButton(Button? btn, int minW, int minH, int fontSize, int iconSize)
        {
            if (btn == null) return;
            btn.CustomMinimumSize = new Vector2(minW, minH);
            btn.AddThemeFontSizeOverride("font_size", fontSize);
            var lbl = btn.FindChild("BtnLabel", true, false) as Label;
            if (lbl != null)
            {
                lbl.AddThemeFontSizeOverride("font_size", fontSize);
                if (lbl.GetParent() is HBoxContainer row)
                {
                    row.AddThemeConstantOverride("separation", iconSize <= 16 ? 5 : 8);
                    foreach (Node ch in row.GetChildren())
                    {
                        if (ch is TextureRect tr)
                            tr.CustomMinimumSize = new Vector2(iconSize, iconSize);
                    }
                }
            }
        }

        private void RegisterResponsiveModal(PanelContainer card, Vector2 idealSize, int padH, int padV, ScrollContainer? innerScroll = null, float minScrollHeight = 0f)
        {
            _responsiveModals.Add(new ResponsiveModalEntry
            {
                Card = card,
                IdealSize = idealSize,
                InnerScroll = innerScroll,
                MinScrollHeight = minScrollHeight,
                OrnateStyle = card.GetThemeStylebox("panel") as StyleBoxTexture,
                FlatStyle = card.GetThemeStylebox("panel") as StyleBoxFlat,
                DesktopPadH = padH,
                DesktopPadV = padV
            });
        }

        public void RefreshResponsiveLayoutForJudge()
        {
            ApplyResponsiveBottomLayout();
            ApplyResponsiveModalsAndTitle();
        }

        private void ApplyResponsiveModalsAndTitle()
        {
            Vector2 vp = GetViewport().GetVisibleRect().Size;
            float vpW = MathF.Max(360f, vp.X);
            float vpH = MathF.Max(280f, vp.Y);
            bool phone = _layoutDecision.Tier == UiLayoutTier.Phone || vpW < 820f || vpH < 500f;
            bool compact = phone || _compactHudMode || vpW < 1040f;
            if (_workshopGrid != null) _workshopGrid.Columns = vpW < 560f ? 1 : 2;
            float marginX = phone ? 14f : 36f;
            float marginY = phone ? 12f : 32f;

            for (int i = 0; i < _responsiveModals.Count; i++)
            {
                var e = _responsiveModals[i];
                if (e.Card == null) continue;
                float maxW = MathF.Max(300f, vpW - marginX * 2f);
                float maxH = MathF.Max(240f, vpH - marginY * 2f);
                float idealH = e.IdealSize.Y;
                if (e.Card == _briefingModalCard && _layoutDecision.IsPortrait && vpW < 620f)
                    idealH = MathF.Max(idealH, 540f);
                float w = MathF.Min(e.IdealSize.X, maxW);
                float h = MathF.Min(idealH, maxH);
                // On narrow portrait phones expand to use available width; on wide landscape phones keep balanced card proportions.
                if (phone && vpW < 760f) w = MathF.Min(maxW, MathF.Max(w, maxW * 0.96f));
                e.Card.CustomMinimumSize = new Vector2(w, h);
                int ph = phone ? Math.Min(e.DesktopPadH, 14) : e.DesktopPadH;
                int pv = phone ? Math.Min(e.DesktopPadV, 10) : e.DesktopPadV;
                if (e.OrnateStyle != null)
                {
                    e.OrnateStyle.ContentMarginLeft = ph;
                    e.OrnateStyle.ContentMarginRight = ph;
                    e.OrnateStyle.ContentMarginTop = pv;
                    e.OrnateStyle.ContentMarginBottom = pv;
                }
                if (e.FlatStyle != null)
                {
                    e.FlatStyle.ContentMarginLeft = ph;
                    e.FlatStyle.ContentMarginRight = ph;
                    e.FlatStyle.ContentMarginTop = pv;
                    e.FlatStyle.ContentMarginBottom = pv;
                }
                if (e.InnerScroll != null)
                {
                    float chromeReserve = phone ? 236f : 230f;
                    float sH = MathF.Max(68f, MathF.Min(e.MinScrollHeight, h - chromeReserve));
                    e.InnerScroll.CustomMinimumSize = new Vector2(MathF.Max(220f, w - 56f), sH);
                }
            }

            if (_loreFrameRef != null)
            {
                float maxW = MathF.Max(280f, vpW - marginX * 2f - 36f);
                float maxH = MathF.Max(88f, vpH - marginY * 2f - (phone ? 216f : 210f));
                _loreFrameRef.CustomMinimumSize = new Vector2(MathF.Min(900f, maxW), MathF.Min(412f, maxH));
            }
            if (_loreBoxRef != null)
                _loreBoxRef.AddThemeConstantOverride("separation", phone ? 4 : 10);
            int modalTitleFs = vpW < 460f ? 19 : (vpW < 640f ? 22 : 26);
            for (int i = 0; i < _modalHeaderTitles.Count; i++)
            {
                var mt = _modalHeaderTitles[i];
                if (mt != null && IsInstanceValid(mt))
                    mt.AddThemeFontSizeOverride("font_size", modalTitleFs);
            }
            if (_loreSubLbl != null)
                _loreSubLbl.Visible = vpH >= 480f;
            bool shortModal = vpH < 480f;
            if (_loreListenBtn != null)
                ResizeIconButton(_loreListenBtn, phone ? 186 : 236, shortModal ? 34 : (phone ? 44 : 46), phone ? 11 : 14, phone ? 14 : 18);
            if (_loreZoomBtn != null)
            {
                _loreZoomBtn.CustomMinimumSize = phone ? new Vector2(116, shortModal ? 34 : 44) : new Vector2(138, 46);
                _loreZoomBtn.AddThemeFontSizeOverride("font_size", phone ? 11 : 13);
            }
            if (_loreCloseBtn != null)
            {
                _loreCloseBtn.CustomMinimumSize = phone ? new Vector2(118, shortModal ? 34 : 44) : new Vector2(150, 46);
                _loreCloseBtn.AddThemeFontSizeOverride("font_size", phone ? 12 : 14);
            }
            for (int i = 0; i < _loreTabBtns.Length; i++)
            {
                if (_loreTabBtns[i] == null) continue;
                _loreTabBtns[i].CustomMinimumSize = phone ? new Vector2(108, shortModal ? 32 : 44) : new Vector2(138, 44);
                _loreTabBtns[i].AddThemeFontSizeOverride("font_size", phone ? 10 : 12);
            }
            if (_setupMapGrid != null)
                _setupMapGrid.Columns = vpW < 640f ? 2 : 3;
            if (_setupLaunchGrid != null)
                _setupLaunchGrid.Columns = vpW < 560f ? 2 : 4;
            if (_setupPlayBtn != null)
            {
                bool narrow = vpW < 560f;
                ResizeIconButton(_setupPlayBtn, narrow ? 132 : (phone ? 148 : 162), phone ? 44 : 46, narrow ? 12 : (phone ? 12 : 14), narrow ? 14 : (phone ? 15 : 17));
                ResizeIconButton(_survivalTitleBtn, narrow ? 112 : (phone ? 114 : 118), phone ? 44 : 46, narrow ? 12 : (phone ? 12 : 13), narrow ? 14 : (phone ? 15 : 16));
                ResizeIconButton(_setupLanBtn, narrow ? 118 : (phone ? 118 : 124), phone ? 44 : 46, narrow ? 12 : (phone ? 12 : 13), narrow ? 14 : (phone ? 15 : 16));
                if (_setupBackBtn != null)
                {
                    _setupBackBtn.CustomMinimumSize = new Vector2(narrow ? 92 : (phone ? 84 : 88), phone ? 44 : 46);
                    _setupBackBtn.AddThemeFontSizeOverride("font_size", narrow ? 12 : (phone ? 12 : 13));
                }
            }
            if (_endTitle != null)
                _endTitle.AddThemeFontSizeOverride("font_size", phone ? 26 : 36);
            if (_briefTitleLbl != null)
                _briefTitleLbl.AddThemeFontSizeOverride("font_size", phone ? 18 : 22);
            if (_campBoxRef != null)
                _campBoxRef.AddThemeConstantOverride("separation", shortModal ? 4 : (phone ? 5 : 12));
            if (_campProgBar != null)
            {
                _campProgBar.Visible = !shortModal;
                _campProgBar.CustomMinimumSize = new Vector2(0, phone ? 7 : 9);
            }
            for (int i = 0; i < _campTabBtns.Length; i++)
                if (_campTabBtns[i] != null)
                {
                    _campTabBtns[i].CustomMinimumSize = new Vector2(0, shortModal ? 34 : (phone ? 44 : 46));
                    _campTabBtns[i].AddThemeFontSizeOverride("font_size", phone ? 11 : 13);
                }
            for (int i = 0; i < _campDiffBtns.Length; i++)
                if (_campDiffBtns[i] != null)
                {
                    _campDiffBtns[i].CustomMinimumSize = phone ? new Vector2(114, shortModal ? 40 : 44) : new Vector2(156, 44);
                    _campDiffBtns[i].AddThemeFontSizeOverride("font_size", phone ? 11 : 13);
                }
            if (_campCloseBtn != null)
            {
                _campCloseBtn.CustomMinimumSize = phone ? new Vector2(128, shortModal ? 36 : 44) : new Vector2(156, 48);
                _campCloseBtn.AddThemeFontSizeOverride("font_size", phone ? 13 : 15);
            }
            for (int i = 0; i < _briefDiffBtns.Length; i++)
                if (_briefDiffBtns[i] != null)
                {
                    _briefDiffBtns[i].CustomMinimumSize = phone ? new Vector2(104, shortModal ? 40 : 44) : new Vector2(132, 44);
                    _briefDiffBtns[i].AddThemeFontSizeOverride("font_size", phone ? 10 : 12);
                }

            if (_medalsGrid != null)
                _medalsGrid.Columns = vpW < 620f ? 1 : 2;

            if (_endReportGrid != null)
                _endReportGrid.Columns = vpW < 580f ? 2 : 3;

            if (_endTimelineGraph != null)
                _endTimelineGraph.CustomMinimumSize = new Vector2(MathF.Max(240f, MathF.Min(600f, vpW - marginX * 2f - 72f)), phone ? 90f : 108f);

            if (_endWarLedgerBox != null)
                _endWarLedgerBox.CustomMinimumSize = new Vector2(MathF.Max(240f, MathF.Min(600f, vpW - marginX * 2f - 72f)), phone ? 140f : 198f);

            // Responsive Title Screen column & bottom-right shortcut bar (never overlaps!)
            if (_titleMenuHost != null)
            {
                bool tightW = vpW < 760f;
                bool tightH = vpH < 520f;
                bool ultraShort = vpH < 430f;
                float left = tightW ? 18f : (compact ? 26f : 52f);
                float btnW = Math.Clamp(vpW - left * 2f, 210f, ultraShort ? 248f : (compact ? 290f : 304f));
                if (tightW && _layoutDecision.IsPortrait)
                {
                    _titleMenuHost.AnchorLeft = 0.5f; _titleMenuHost.AnchorRight = 0.5f;
                    _titleMenuHost.OffsetLeft = -btnW * 0.5f - 8f;
                    _titleMenuHost.OffsetRight = btnW * 0.5f + 8f;
                    _titleMenuHost.Alignment = BoxContainer.AlignmentMode.Center;
                }
                else
                {
                    _titleMenuHost.AnchorLeft = 0f; _titleMenuHost.AnchorRight = 0f;
                    _titleMenuHost.OffsetLeft = left;
                    _titleMenuHost.OffsetRight = left + btnW + 16f;
                    _titleMenuHost.Alignment = BoxContainer.AlignmentMode.Center;
                }
                _titleMenuHost.OffsetTop = ultraShort ? 8f : (tightH ? 12f : 24f);
                _titleMenuHost.OffsetBottom = tightW && _layoutDecision.IsPortrait ? -64f : (ultraShort ? -10f : (tightH ? -14f : -36f));
                _titleMenuHost.AddThemeConstantOverride("separation", ultraShort ? 3 : (tightH ? 5 : (phone ? 7 : 10)));
                if (_titleBtnCol != null)
                    _titleBtnCol.AddThemeConstantOverride("separation", ultraShort ? 5 : (tightH ? 6 : 9));

                if (_titleStudioLogo != null)
                {
                    int ls = ultraShort ? 26 : (tightH ? 32 : 40);
                    _titleStudioLogo.CustomMinimumSize = new Vector2(ls, ls);
                }
                if (_titleMainLbl != null)
                {
                    int fs = ultraShort ? 30 : (tightH ? 36 : (tightW ? 38 : 52));
                    _titleMainLbl.AddThemeFontSizeOverride("font_size", fs);
                    _titleMainLbl.AddThemeConstantOverride("line_spacing", ultraShort ? -7 : (tightH ? -8 : -10));
                }
                if (_titleSubLbl != null)
                {
                    _titleSubLbl.AddThemeFontSizeOverride("font_size", ultraShort ? 11 : 13);
                    _titleSubLbl.Visible = vpH >= 355f;
                }
                if (_titleHookLbl != null)
                {
                    _titleHookLbl.AddThemeFontSizeOverride("font_size", ultraShort ? 12 : 14);
                    _titleHookLbl.Visible = vpH >= 435f;
                }
                if (_titleAccentRule != null)
                    _titleAccentRule.CustomMinimumSize = new Vector2(MathF.Min(256f, btnW), 2);

                int btnH = ultraShort ? 38 : (tightH ? 42 : 52);
                int btnFs = ultraShort ? 13 : (tightH ? 14 : 16);
                int btnIc = ultraShort ? 16 : (tightH ? 18 : 21);
                for (int i = 0; i < _titlePrimaryBtns.Count; i++)
                {
                    var tb = _titlePrimaryBtns[i];
                    if (tb == null) continue;
                    int h = i == _titlePrimaryBtns.Count - 1 && !IsWeb ? Math.Max(34, btnH - 6) : btnH;
                    ResizeIconButton(tb, (int)btnW, h, btnFs, btnIc);
                }

                if (_titleBottomBar != null)
                {
                    bool barCompact = vpW < 980f || vpH < 520f;
                    bool portraitBar = tightW && _layoutDecision.IsPortrait;
                    if (portraitBar)
                    {
                        _titleBottomBar.AnchorLeft = 0f; _titleBottomBar.AnchorRight = 1f;
                        _titleBottomBar.OffsetLeft = 8f; _titleBottomBar.OffsetRight = -8f;
                        _titleBottomBar.OffsetTop = -54f; _titleBottomBar.OffsetBottom = -8f;
                        _titleBottomBar.Alignment = BoxContainer.AlignmentMode.Center;
                    }
                    else
                    {
                        _titleBottomBar.AnchorLeft = 0f; _titleBottomBar.AnchorRight = 1f;
                        _titleBottomBar.OffsetLeft = left + btnW + 18f;
                        _titleBottomBar.OffsetRight = -16f;
                        _titleBottomBar.OffsetTop = barCompact ? -48f : -58f;
                        _titleBottomBar.OffsetBottom = barCompact ? -8f : -12f;
                        _titleBottomBar.Alignment = BoxContainer.AlignmentMode.End;
                    }
                    _titleBottomBar.AddThemeConstantOverride("separation", barCompact ? 6 : 10);
                    int pH = barCompact ? 38 : 44;
                    int pFs = barCompact ? 11 : 13;
                    int pIc = barCompact ? 15 : 18;
                    ResizeIconButton(_quickLoadPill, barCompact ? 82 : 102, pH, pFs, pIc);
                    ResizeIconButton(_titleSettingsPill, barCompact ? 104 : 126, pH, pFs, pIc);
                    ResizeIconButton(_quickTutPill, barCompact ? 102 : 128, pH, pFs, pIc);
                }
                if (_titleStatsPill != null)
                {
                    _titleStatsPill.Visible = vpW >= 540f;
                    _titleStatsPill.OffsetRight = -16f;
                    _titleStatsPill.OffsetTop = ultraShort ? 8f : 14f;
                }
            }
        }

        private bool IsPortraitPhoneLayout =>
            (_layoutDecision.IsPortrait && _layoutDecision.Tier == UiLayoutTier.Phone)
            || GetViewport().GetVisibleRect().Size.X < 620f;

        private void ApplyResponsiveBottomLayout()
        {
            if (_drawerPanel == null || _contextPanel == null) return;
            Vector2 vpNow = GetViewport().GetVisibleRect().Size;
            float rawW = Math.Max(240f, vpNow.X);
            float vpW = Math.Max(480f, vpNow.X);
            float vpH = Math.Max(320f, vpNow.Y);
            bool phoneMode = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || (_layoutDecision.Tier != UiLayoutTier.Desktop && vpW < 1040f) || vpW < 760f;
            bool shortPhone = vpH < 520f;
            float drawerW = phoneMode ? Math.Clamp(vpW * 0.42f, 260f, 440f) : Math.Clamp(vpW * 0.365f, 396f, 480f);

            bool portraitPhone = IsPortraitPhoneLayout;
            // Responsive Minimap, PinStrip & TopBar — ZERO overlap and MENU strictly inside viewport!
            int mmW = portraitPhone ? 148 : (vpW < 980f ? 156 : (vpW < 1180f ? 184 : (vpW >= 1760f ? 244 : 208)));
            int mmH = portraitPhone ? 100 : (shortPhone ? 106 : (vpW < 1180f ? 128 : (vpW >= 1760f ? 172 : 152)));
            int mmTop = portraitPhone ? 56 : 6;
            var (inTop, inBot, inLeft, inRight) = GetSafeInsetsLogical();
            float mmTopEff = (portraitPhone ? 60f : mmTop) + inTop;
            if (_minimapFrame != null)
            {
                _minimapFrame.OffsetLeft = -(mmW + 8 + inRight);
                _minimapFrame.OffsetRight = -(8 + inRight);
                _minimapFrame.OffsetTop = mmTopEff;
                _minimapFrame.OffsetBottom = mmTopEff + mmH;
            }
            if (_pinStrip != null)
            {
                int pinH = shortPhone ? 36 : 44;
                _pinStrip.OffsetLeft = -(mmW + 8 + inRight);
                _pinStrip.OffsetRight = -(8 + inRight);
                _pinStrip.OffsetTop = mmTopEff + mmH + 6;
                _pinStrip.OffsetBottom = mmTopEff + mmH + 6 + pinH;
                int pinW = Math.Max(28, (mmW - 12) / 4);
                bool compactPin = vpW < 1000f;
                for (int pi = 0; pi < _pinBtns.Length; pi++)
                    if (_pinBtns[pi] != null)
                    {
                        _pinBtns[pi].CustomMinimumSize = new Vector2(pinW, pinH);
                        _pinBtns[pi].AddThemeFontSizeOverride("font_size", portraitPhone ? 10 : (vpW < 1180f ? 10 : 11));
                        _pinBtns[pi].Text = compactPin ? FormatCompactPinLabel(_lastPinLabels[pi], pi) : _lastPinLabels[pi];
                        foreach (string stName in new[] { "normal", "hover", "pressed" })
                            if (_pinBtns[pi].GetThemeStylebox(stName) is StyleBoxTexture psb)
                            {
                                psb.ContentMarginLeft = portraitPhone ? 2 : 6;
                                psb.ContentMarginRight = portraitPhone ? 2 : 6;
                            }
                    }
            }
            if (_topBar != null)
            {
                _topBar.ClipContents = true;
                _topBar.OffsetLeft = 8 + inLeft;
                _topBar.OffsetRight = portraitPhone ? -(8 + inRight) : -(mmW + 16 + inRight);
                _topBar.OffsetTop = 6 + inTop;
                _topBar.OffsetBottom = (portraitPhone ? 54 : (shortPhone ? 54 : 64)) + inTop;
                if (_topBar.GetThemeStylebox("panel") is StyleBoxTexture tbst)
                {
                    tbst.ContentMarginLeft = portraitPhone ? 6 : 22;
                    tbst.ContentMarginRight = portraitPhone ? 6 : 22;
                    tbst.ContentMarginTop = portraitPhone ? 4 : 10;
                    tbst.ContentMarginBottom = portraitPhone ? 4 : 10;
                }
            }
            if (_mapEditorBar != null)
            {
                _mapEditorBar.OffsetLeft = 10 + inLeft;
                _mapEditorBar.OffsetRight = -(10 + inRight);
                _mapEditorBar.OffsetBottom = -(8 + inBot);
                _mapEditorBar.OffsetTop = -(134 + inBot);
                if (_mapEditorBar.GetThemeStylebox("panel") is StyleBoxTexture mbs)
                {
                    mbs.ContentMarginLeft = portraitPhone ? 8 : 18;
                    mbs.ContentMarginRight = portraitPhone ? 8 : 18;
                }
                bool compactEd = vpW < 960f;
                if (_editorRow1 != null)
                    _editorRow1.AddThemeConstantOverride("separation", compactEd ? 4 : 6);
                foreach (var bb in _editorBrushBtns.Values)
                {
                    bb.CustomMinimumSize = new Vector2(compactEd ? 64 : 76, 44);
                    bb.AddThemeFontSizeOverride("font_size", compactEd ? 11 : 12);
                }
                if (_editorBrushSizeBtn != null) _editorBrushSizeBtn.CustomMinimumSize = new Vector2(compactEd ? 48 : 54, 44);
                if (_editorUndoBtn != null) _editorUndoBtn.CustomMinimumSize = new Vector2(compactEd ? 54 : 60, 44);
                if (_editorRedoBtn != null) _editorRedoBtn.CustomMinimumSize = new Vector2(compactEd ? 54 : 60, 44);
                if (_editorCodeEdit != null) _editorCodeEdit.CustomMinimumSize = new Vector2(portraitPhone ? 76 : 120, 44);
                if (_editorCopyBtn != null) _editorCopyBtn.CustomMinimumSize = new Vector2(portraitPhone ? 48 : 54, 44);
                if (_editorLoadBtn != null) _editorLoadBtn.CustomMinimumSize = new Vector2(portraitPhone ? 48 : 54, 44);
                if (_editorPlayBtn != null) _editorPlayBtn.CustomMinimumSize = new Vector2(portraitPhone ? 74 : 88, 44);
                if (_editorBackBtn != null) _editorBackBtn.CustomMinimumSize = new Vector2(portraitPhone ? 48 : 56, 44);
            }
            if (_timberWell != null && _oreWell != null && _popWell != null)
            {
                int wMin = portraitPhone ? 24 : 44;
                int pMin = portraitPhone ? 50 : (vpW < 1040f ? 74 : 90);
                int fs = portraitPhone ? 12 : 15;
                int icSz = portraitPhone ? 16 : 24;
                if (_resTimber != null) { _resTimber.CustomMinimumSize = new Vector2(wMin, 0); _resTimber.AddThemeFontSizeOverride("font_size", fs); }
                if (_resOre != null) { _resOre.CustomMinimumSize = new Vector2(wMin, 0); _resOre.AddThemeFontSizeOverride("font_size", fs); }
                if (_resPop != null) { _resPop.CustomMinimumSize = new Vector2(pMin, 0); _resPop.AddThemeFontSizeOverride("font_size", fs); }
                if (_timberWellIcon != null) _timberWellIcon.CustomMinimumSize = new Vector2(icSz, icSz);
                if (_oreWellIcon != null) _oreWellIcon.CustomMinimumSize = new Vector2(icSz, icSz);
                if (_popWellIcon != null) _popWellIcon.CustomMinimumSize = new Vector2(icSz, icSz);
                foreach (var w in new[] { _timberWell, _oreWell, _popWell })
                    if (w.GetThemeStylebox("panel") is StyleBoxFlat wf)
                    {
                        wf.ContentMarginLeft = portraitPhone ? 4 : 7;
                        wf.ContentMarginRight = portraitPhone ? 4 : 7;
                        wf.ContentMarginTop = portraitPhone ? 2 : 3;
                        wf.ContentMarginBottom = portraitPhone ? 2 : 3;
                    }
            }
            if (_pauseBtn != null) _pauseBtn.CustomMinimumSize = new Vector2(portraitPhone ? 34 : 36, shortPhone ? 38 : 44);
            if (_dayNightWell != null) _dayNightWell.Visible = vpW >= 1160f;
            if (_zonesBtn != null) _zonesBtn.Visible = vpW >= 900f;
            if (_lassoBtn != null) _lassoBtn.Visible = vpW >= 1040f;
            if (_cycleSpeedBtn != null) _cycleSpeedBtn.Visible = vpW >= 1060f;
            if (_manualBtn != null) _manualBtn.Visible = vpW >= 960f;
            if (_timerWell != null) _timerWell.Visible = vpW >= 960f;
            if (_coBtns.Length > 1 && _coBtns[1] != null) _coBtns[1].Visible = vpW >= 1020f;
            if (_portraitFrame != null)
            {
                _portraitFrame.Visible = !portraitPhone;
                _portraitFrame.CustomMinimumSize = (portraitPhone || shortPhone) ? new Vector2(50, 50) : new Vector2(74, 74);
            }
            if (_contextTitle != null)
            {
                _contextTitle.ClipText = true;
                _contextTitle.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                _contextTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                _contextTitle.AddThemeFontSizeOverride("font_size", portraitPhone ? 13 : (shortPhone ? 14 : 16));
            }
            if (_contextSub != null)
            {
                _contextSub.Visible = true;
                _contextSub.ClipText = true;
                _contextSub.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                _contextSub.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            }
            if (_ctxHeaderSpacer != null) _ctxHeaderSpacer.Visible = !portraitPhone;
            if (_ctxHeaderRow != null) _ctxHeaderRow.AddThemeConstantOverride("separation", portraitPhone ? 6 : 10);
            if (_ctxHideBtn != null)
                _ctxHideBtn.CustomMinimumSize = new Vector2(portraitPhone ? 54 : 74, shortPhone ? 36 : 44);
            if (_contextPortrait != null)
                _contextPortrait.CustomMinimumSize = (portraitPhone || shortPhone) ? new Vector2(36, 36) : new Vector2(56, 56);
            if (_popWell != null) _popWell.CustomMinimumSize = new Vector2(portraitPhone ? 56 : (vpW < 1040f ? 78 : 96), 0);
            if (_campTopBtn != null) _campTopBtn.CustomMinimumSize = new Vector2(portraitPhone ? 46 : (vpW < 980f ? 48 : 50), shortPhone ? 38 : 44);
            if (_menuTopBtn != null) _menuTopBtn.CustomMinimumSize = new Vector2(portraitPhone ? 44 : (vpW < 980f ? 48 : 50), shortPhone ? 38 : 44);

            if (_contextActions != null)
            {
                _contextActions.AddThemeConstantOverride("h_separation", phoneMode ? 6 : 4);
                _contextActions.AddThemeConstantOverride("v_separation", phoneMode ? 6 : 5);
            }
            if (_contextSub != null) _contextSub.AddThemeFontSizeOverride("font_size", portraitPhone ? 11 : (shortPhone ? 11 : 12));

            bool curLarge = IsLargeTouchActionMode;
            if (curLarge != _prevLargeTouchActions)
            {
                _prevLargeTouchActions = curLarge;
                _lastContextKey = "";
            }

            if (_replayModeActive || _editorModeActive || _spectatorModeActive)
            {
                _drawerPanel.Visible = false;
                SetContextSelectionVisible(false);
                if (_pinStrip != null) _pinStrip.Visible = false;
                if (_armyBtn != null) _armyBtn.Visible = false;
                if (_drawerToggleBtn != null) _drawerToggleBtn.Visible = false;
                if (_compactIdleBtn != null) _compactIdleBtn.Visible = false;
                if (_toolsToggleBtn != null) _toolsToggleBtn.Visible = false;
                if (_pauseBtn != null) _pauseBtn.Visible = false;
                if (_cycleSpeedBtn != null) _cycleSpeedBtn.Visible = false;
                if (_campTopBtn != null) _campTopBtn.Visible = false;
                if (_cmdBtn != null) _cmdBtn.Visible = false;
                if (_zonesBtn != null) _zonesBtn.Visible = false;
                if (_alertBtn != null) _alertBtn.Visible = false;
                if (_idleBtn != null) _idleBtn.Visible = false;
                if (_lassoBtn != null) _lassoBtn.Visible = false;
                for (int ci = 0; ci < _coBtns.Length; ci++) if (_coBtns[ci] != null) _coBtns[ci].Visible = false;
                if (_minimap != null)
                    _minimap.CustomMinimumSize = Vector2.Zero;
                return;
            }
            if (_pauseBtn != null) _pauseBtn.Visible = true;
            if (_campTopBtn != null) _campTopBtn.Visible = true;
            if (_pinStrip != null) _pinStrip.Visible = true;
            if (_drawerToggleBtn != null)
            {
                bool drawerShowing = _drawerPanel.Visible;
                _drawerToggleBtn.Visible = true;
                _drawerToggleBtn.Text = drawerShowing ? "HUD -" : "HUD +";
                _drawerToggleBtn.CustomMinimumSize = phoneMode ? new Vector2(96, 46) : new Vector2(88, 44);
                _drawerToggleBtn.AddThemeFontSizeOverride("font_size", phoneMode ? 13 : 12);
            }
            if (_compactIdleBtn != null)
            {
                _compactIdleBtn.Visible = phoneMode && _drawerCollapsed && _lastIdleCount > 0 && !_toolsHidden && !_autoHiddenForPlacement;
                _compactIdleBtn.OffsetLeft = 10 + inLeft; _compactIdleBtn.OffsetRight = 106 + inLeft;
                _compactIdleBtn.OffsetTop = -(154 + inBot); _compactIdleBtn.OffsetBottom = -(110 + inBot);
            }
            if (_replayBar != null)
            {
                _replayBar.OffsetLeft = 10 + inLeft;
                _replayBar.OffsetRight = -(10 + inRight);
                _replayBar.OffsetTop = -(140 + inBot);
                _replayBar.OffsetBottom = -(8 + inBot);
            }
            ApplyToolsVisibility();

            if (phoneMode)
            {
                _drawerPanel.AnchorLeft = 0f; _drawerPanel.AnchorRight = 0f;
                _drawerPanel.AnchorTop = 1f; _drawerPanel.AnchorBottom = 1f;
                float phoneDrawerW = MathF.Max(180f, MathF.Min(rawW - 126f - inLeft - inRight, 648f));
                _drawerPanel.OffsetLeft = 116 + inLeft;
                _drawerPanel.OffsetRight = 116 + inLeft + phoneDrawerW;
                int visBld = 0;
                if (_buildGrid != null)
                    for (int bi = 0; bi < _buildCards.Count; bi++) if (_buildCards[bi].Button.Visible) visBld++;
                bool needsExtraTallPortraitDrawer = portraitPhone && (_activeTab == 1 || _activeTab == 2);
                bool xenoCompactSixTab = portraitPhone && _world != null && _world.GetFaction(LocalFaction).Race == RaceId.XenoHive && (_activeTab == 1 || _activeTab == 2);
                bool needsTallPortraitDrawer = portraitPhone && ((_activeTab == 0 && visBld > 8) || _activeTab == 3);
                bool landscapeCrownTrainDrawer = !portraitPhone && _activeTab == 1 && (_world == null || _world.GetFaction(LocalFaction).Race != RaceId.XenoHive);
                float drawerTopOff = xenoCompactSixTab ? -204 : (needsExtraTallPortraitDrawer ? -278 : (needsTallPortraitDrawer ? -238 : (landscapeCrownTrainDrawer ? -192 : -180)));
                _drawerPanel.OffsetTop = drawerTopOff - inBot;
                _drawerPanel.OffsetBottom = -(8 + inBot);
                // Always reset right-anchor set by >=1520px desktop mode so _contextPanel never flies off-screen on phones!
                _contextPanel.AnchorLeft = 0f; _contextPanel.AnchorRight = 1f;
                _contextPanel.AnchorTop = 1f; _contextPanel.AnchorBottom = 1f;
                _contextPanel.OffsetLeft = 116 + inLeft;
                _contextPanel.OffsetRight = -(10 + inRight);
                _contextPanel.OffsetBottom = -(8 + inBot);
            }
            else
            {
                _drawerPanel.AnchorLeft = 0; _drawerPanel.AnchorRight = 0;
                _drawerPanel.AnchorTop = 1; _drawerPanel.AnchorBottom = 1;
                _drawerPanel.OffsetLeft = 10 + inLeft;
                _drawerPanel.OffsetRight = 10 + inLeft + drawerW;
                _drawerPanel.OffsetTop = -(238 + inBot);
                _drawerPanel.OffsetBottom = -(8 + inBot);
                float maxCtxW = vpW >= 1520f ? Math.Clamp(vpW - drawerW - 220f - inLeft - inRight, 700f, 920f) : (vpW - drawerW - 30f - inLeft - inRight);
                _contextPanel.AnchorTop = 1f; _contextPanel.AnchorBottom = 1f;
                _contextPanel.OffsetLeft = vpW >= 1520f ? -(maxCtxW + 10f + inRight) : (10 + inLeft + drawerW + 10);
                _contextPanel.OffsetRight = -(10 + inRight);
                _contextPanel.OffsetBottom = -(8 + inBot);
                if (vpW >= 1520f) { _contextPanel.AnchorLeft = 1f; _contextPanel.AnchorRight = 1f; }
                else { _contextPanel.AnchorLeft = 0f; _contextPanel.AnchorRight = 1f; }
            }
            ApplyDrawerCompactSizing(phoneMode);

            if (_minimap != null)
            {
                _minimap.CustomMinimumSize = Vector2.Zero;
            }
            if (_world != null && _hudLayer != null && _hudLayer.Visible)
                RefreshContextDock(true);
            AutoFitContextDockHeight();
            ApplyOverlaySafeZones(vpW, vpH, shortPhone, mmH);
            ApplyToolsVisibility();
        }

        private void ApplyOverlaySafeZones(float vpW, float vpH, bool shortPhone, int mmH)
        {
            float realVpW = GetViewport().GetVisibleRect().Size.X;
            bool portraitSafe = realVpW > 10f && IsPortraitPhoneLayout;
            var (inTop, _, inLeft, inRight) = GetSafeInsetsLogical();
            float mpHalfW = MathF.Min(250f, MathF.Max(140f, (vpW - 220f - inLeft - inRight) * 0.5f));
            bool callWaveVis = _callWaveBtn != null && _callWaveBtn.Visible;
            float pillH = callWaveVis ? (shortPhone ? 38f : 44f) : (shortPhone ? 20f : 22f);
            float pillTop = (shortPhone ? 56f : 66f) + inTop;
            if (_missionPill != null)
            {
                if (portraitSafe)
                {
                    _missionPill.AnchorLeft = 0f; _missionPill.AnchorRight = 1f;
                    _missionPill.OffsetLeft = 8f + inLeft;
                    _missionPill.OffsetRight = -(164f + inRight); // stay clear of 148px minimap + 16px margin
                }
                else
                {
                    _missionPill.AnchorLeft = 0.5f; _missionPill.AnchorRight = 0.5f;
                    _missionPill.OffsetLeft = -mpHalfW;
                    _missionPill.OffsetRight = mpHalfW;
                }
                _missionPill.OffsetTop = pillTop;
                _missionPill.OffsetBottom = pillTop + pillH;
                if (_callWaveBtn != null)
                    _callWaveBtn.CustomMinimumSize = shortPhone ? new Vector2(104, 34) : new Vector2(114, 40);
            }
            if (_bossWardBar != null)
            {
                float bwTop = pillTop + pillH + 3f;
                float bwH = shortPhone ? 18f : 22f;
                if (portraitSafe)
                {
                    _bossWardBar.AnchorLeft = 0f; _bossWardBar.AnchorRight = 1f;
                    _bossWardBar.OffsetLeft = 8f + inLeft;
                    _bossWardBar.OffsetRight = -(164f + inRight);
                }
                else
                {
                    float bwHalfW = MathF.Min(210f, mpHalfW);
                    _bossWardBar.AnchorLeft = 0.5f; _bossWardBar.AnchorRight = 0.5f;
                    _bossWardBar.OffsetLeft = -bwHalfW;
                    _bossWardBar.OffsetRight = bwHalfW;
                }
                _bossWardBar.OffsetTop = bwTop;
                _bossWardBar.OffsetBottom = bwTop + bwH;
            }
            float bpHalfW = vpW < 980f ? MathF.Min(215f, (vpW - 40f - inLeft - inRight) * 0.5f) : 238f;
            float bannerBase = (_missionPill != null && _missionPill.Visible ? pillTop + pillH + 4f : (shortPhone ? 79f : 92f) + inTop);
            if (_bossWardBar != null && _bossWardBar.Visible)
                bannerBase = MathF.Max(bannerBase, pillTop + pillH + (shortPhone ? 24f : 28f));
            float bannerTop = MathF.Max((shortPhone ? 79f : 92f) + inTop, bannerBase);
            if (_bannerPanel != null)
            {
                if (portraitSafe)
                {
                    _bannerPanel.AnchorLeft = 0f; _bannerPanel.AnchorRight = 1f;
                    _bannerPanel.OffsetLeft = 8f + inLeft;
                    _bannerPanel.OffsetRight = -(164f + inRight); // stay clear of 148px minimap + 16px margin
                }
                else
                {
                    _bannerPanel.AnchorLeft = 0.5f; _bannerPanel.AnchorRight = 0.5f;
                    _bannerPanel.OffsetLeft = -bpHalfW;
                    _bannerPanel.OffsetRight = bpHalfW;
                }
                _bannerPanel.OffsetTop = bannerTop;
                _bannerPanel.OffsetBottom = bannerTop + (shortPhone ? 48f : 52f);
                if (_bannerCancelBtn != null)
                {
                    _bannerCancelBtn.CustomMinimumSize = shortPhone ? new Vector2(78, 44) : new Vector2(88, 44);
                    _bannerCancelBtn.AddThemeFontSizeOverride("font_size", shortPhone ? 11 : 12);
                }
            }
            if (_heroStrip != null)
            {
                if (_heroStrip.Visible) _heroStrip.ResetSize();
                float heroRowW = _heroStrip.Visible ? MathF.Max(52f, _heroStrip.GetCombinedMinimumSize().X) : 0f;
                bool bannerPush = _bannerPanel != null && _bannerPanel.Visible && (vpW < 1040f || 10f + inLeft + heroRowW > (vpW * 0.5f - bpHalfW - 6f));
                bool pillPush = _missionPill != null && _missionPill.Visible && (vpW < 1080f || 10f + inLeft + heroRowW > (vpW * 0.5f - mpHalfW - 6f));
                float hy = bannerPush
                    ? bannerTop + (shortPhone ? 53f : 56f)
                    : (pillPush ? (pillTop + pillH + 4f) : ((shortPhone ? 58f : 72f) + inTop));
                _heroStrip.Position = new Vector2(10f + inLeft, hy);
                _heroStrip.Scale = (portraitSafe && heroRowW > 268f) ? new Vector2(MathF.Max(0.86f, 268f / heroRowW), MathF.Max(0.86f, 268f / heroRowW)) : Vector2.One;
            }
            if (_armyBtn != null)
            {
                var (inTopA, _, _, inRightA) = GetSafeInsetsLogical();
                bool portraitArmy = IsPortraitPhoneLayout;
                float armyTop = (portraitArmy ? 216f : (6f + mmH + (shortPhone ? 48f : 56f))) + inTopA;
                int armyH = 44;
                _armyBtn.OffsetLeft = -((portraitArmy || shortPhone ? 114f : 124f) + inRightA);
                _armyBtn.OffsetRight = -(8f + inRightA);
                _armyBtn.OffsetTop = armyTop;
                _armyBtn.OffsetBottom = armyTop + armyH;
            }
            if (_blessingOverlay != null)
            {
                var (inTopB, _, inLeftB, inRightB) = GetSafeInsetsLogical();
                bool portBl = portraitSafe || realVpW < 560f;
                if (portBl)
                {
                    float blHalfW = MathF.Min(196f, MathF.Max(150f, (realVpW - 24f - inLeftB - inRightB) * 0.5f));
                    float blTop = 268f + inTopB;
                    _blessingOverlay.AnchorLeft = 0.5f; _blessingOverlay.AnchorRight = 0.5f;
                    _blessingOverlay.OffsetLeft = -blHalfW;
                    _blessingOverlay.OffsetRight = blHalfW;
                    _blessingOverlay.OffsetTop = blTop;
                    _blessingOverlay.OffsetBottom = blTop + 228f;
                    if (_blessingRow != null)
                    {
                        _blessingRow.Columns = 1;
                        float btnW = Math.Clamp(blHalfW * 2f - 28f, 180f, 340f);
                        foreach (Node ch in _blessingRow.GetChildren())
                            if (ch is Button bb) bb.CustomMinimumSize = new Vector2(btnW, 52f);
                    }
                }
                else if (realVpW < 1040f)
                {
                    int mmWBl = shortPhone ? 156 : 186;
                    float blTop = 82f + inTopB;
                    if (_bannerPanel != null && _bannerPanel.Visible)
                        blTop = MathF.Max(blTop, _bannerPanel.OffsetBottom + 6f);
                    float leftEdge = 10f + inLeftB;
                    float rightMargin = mmWBl + 16f + inRightB;
                    if (_heroStrip != null && _heroStrip.Visible)
                    {
                        float heroW = MathF.Max(52f, _heroStrip.GetCombinedMinimumSize().X * _heroStrip.Scale.X);
                        float heroH = MathF.Max(48f, _heroStrip.GetCombinedMinimumSize().Y * _heroStrip.Scale.Y);
                        float heroRight = _heroStrip.Position.X + heroW;
                        float heroBot = _heroStrip.Position.Y + heroH;
                        if (realVpW - rightMargin - (heroRight + 8f) >= 360f)
                            leftEdge = MathF.Max(leftEdge, heroRight + 8f);
                        else
                            blTop = MathF.Max(blTop, heroBot + 6f);
                    }
                    _blessingOverlay.AnchorLeft = 0f; _blessingOverlay.AnchorRight = 1f;
                    _blessingOverlay.OffsetLeft = leftEdge;
                    _blessingOverlay.OffsetRight = -rightMargin;
                    _blessingOverlay.OffsetTop = blTop;
                    _blessingOverlay.OffsetBottom = blTop + 108f;
                    if (_blessingRow != null)
                    {
                        _blessingRow.Columns = 3;
                        float availW = MathF.Max(360f, realVpW - rightMargin - leftEdge);
                        float btnW = Math.Clamp((availW - 44f) / 3f, 110f, 206f);
                        foreach (Node ch in _blessingRow.GetChildren())
                            if (ch is Button bb) bb.CustomMinimumSize = new Vector2(btnW, 62f);
                    }
                }
                else
                {
                    float blHalfW = MathF.Min(330f, MathF.Max(154f, (realVpW - 16f) * 0.5f));
                    float blTop = 86f + inTopB;
                    _blessingOverlay.AnchorLeft = 0.5f; _blessingOverlay.AnchorRight = 0.5f;
                    _blessingOverlay.OffsetLeft = -blHalfW;
                    _blessingOverlay.OffsetRight = blHalfW;
                    _blessingOverlay.OffsetTop = blTop;
                    _blessingOverlay.OffsetBottom = blTop + 108f;
                    if (_blessingRow != null)
                    {
                        _blessingRow.Columns = 3;
                        float btnW = Math.Clamp((blHalfW * 2f - 44f) / 3f, 130f, 206f);
                        foreach (Node ch in _blessingRow.GetChildren())
                            if (ch is Button bb) bb.CustomMinimumSize = new Vector2(btnW, 62f);
                    }
                }
            }
            if (_toastLane != null)
            {
                bool bannerVis = _bannerPanel != null && _bannerPanel.Visible;
                bool pillVis = _missionPill != null && _missionPill.Visible;
                float top = bannerVis
                    ? bannerTop + (shortPhone ? 48f : 54f)
                    : (pillVis ? (pillTop + pillH + 14f) : ((shortPhone ? 60f : 72f) + inTop));
                float toastHalfW = MathF.Min(230f, MathF.Max(140f, (realVpW - 16f) * 0.5f));
                float toastLeftOff = -toastHalfW;
                float toastRightOff = toastHalfW;
                if (_blessingOverlay != null && _blessingOverlay.Visible)
                {
                    float blBot = _blessingOverlay.OffsetBottom > 10f ? _blessingOverlay.OffsetBottom : 200f;
                    top = MathF.Max(top, blBot + 8f);
                }
                if (_heroStrip != null && _heroStrip.Visible)
                {
                    float actualHeroH = _heroStrip.GetGlobalRect().Size.Y;
                    float minHeroH = _heroStrip.GetCombinedMinimumSize().Y;
                    float heroH = MathF.Max(actualHeroH, minHeroH);
                    float heroBot = _heroStrip.Position.Y + (heroH > 10f ? heroH : (portraitSafe ? 92f : 48f));
                    if (vpW < 1080f)
                    {
                        top = MathF.Max(top, heroBot + 6f);
                    }
                    else
                    {
                        float heroW = MathF.Max(_heroStrip.Size.X, _heroStrip.GetCombinedMinimumSize().X);
                        float heroRight = _heroStrip.Position.X + heroW;
                        if (top < heroBot + 4f && (realVpW * 0.5f - toastHalfW) < heroRight + 10f)
                        {
                            float mmLeft = (_minimapFrame != null && _minimapFrame.Visible && _minimapFrame.Position.X > realVpW * 0.5f)
                                ? _minimapFrame.Position.X
                                : (realVpW - 184f);
                            float gapLeft = heroRight + 12f;
                            float gapRight = mmLeft - 12f;
                            if (gapRight - gapLeft >= 240f)
                            {
                                float shiftedHalf = MathF.Min(toastHalfW, (gapRight - gapLeft) * 0.5f);
                                float shiftedCenter = (gapLeft + gapRight) * 0.5f;
                                toastLeftOff = shiftedCenter - realVpW * 0.5f - shiftedHalf;
                                toastRightOff = shiftedCenter - realVpW * 0.5f + shiftedHalf;
                            }
                            else
                            {
                                top = MathF.Max(top, heroBot + 6f);
                            }
                        }
                    }
                }
                if (portraitSafe && _minimapFrame != null && _minimapFrame.Visible)
                {
                    float mmLeft = _minimapFrame.Position.X > 10f ? _minimapFrame.Position.X : (realVpW - 156f);
                    float mmBot = (_minimapFrame.Position.Y > 1f ? _minimapFrame.Position.Y : 58f) + (_minimapFrame.Size.Y > 10f ? _minimapFrame.Size.Y : mmH);
                    if (top < mmBot + 4f && mmLeft > 190f)
                    {
                        float leftCenter = (8f + (mmLeft - 8f)) * 0.5f;
                        float leftHalf = MathF.Max(80f, (mmLeft - 16f) * 0.5f);
                        toastLeftOff = leftCenter - realVpW * 0.5f - leftHalf;
                        toastRightOff = leftCenter - realVpW * 0.5f + leftHalf;
                    }
                }
                _toastLane.OffsetLeft = toastLeftOff;
                _toastLane.OffsetRight = toastRightOff;
                _toastLane.OffsetTop = top;
                _toastLane.OffsetBottom = top + 118f;
            }
            if (_spectatorBanner != null)
            {
                float spHalfW = MathF.Min(420f, MathF.Max(160f, (realVpW - 16f) * 0.5f));
                _spectatorBanner.OffsetLeft = -spHalfW;
                _spectatorBanner.OffsetRight = spHalfW;
            }
            if (_inMatchChatBar != null)
            {
                float chHalfW = MathF.Min(240f, MathF.Max(150f, (realVpW - 16f) * 0.5f));
                _inMatchChatBar.OffsetLeft = -chHalfW;
                _inMatchChatBar.OffsetRight = chHalfW;
            }
        }

        private void ApplyToolsVisibility()
        {
            float vpW = Math.Max(480f, GetViewport().GetVisibleRect().Size.X);
            float vpH = Math.Max(320f, GetViewport().GetVisibleRect().Size.Y);
            bool phoneMode = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || (_layoutDecision.Tier != UiLayoutTier.Desktop && vpW < 1040f) || vpW < 760f;
            bool shortPhone = vpH < 520f;
            bool hideAll = _toolsHidden || _autoHiddenForPlacement;
            bool inSpecial = _replayModeActive || _editorModeActive || _spectatorModeActive;

            if (_drawerPanel != null)
                _drawerPanel.Visible = !inSpecial && !hideAll && !_drawerCollapsed;
            // On phone/compact screens, drawer (BUILD/TRAIN/etc.) and selection dock are mutually exclusive
            // so the right selection panel NEVER hides part of the Build menu!
            if (_contextPanel != null)
                _contextPanel.Visible = !inSpecial && !hideAll && _hasContextSelection && !_contextCollapsed && !(phoneMode && !_drawerCollapsed) && !_hidContextForQuickPopup;

            bool drawerVis = _drawerPanel != null && _drawerPanel.Visible;
            bool ctxVis = _contextPanel != null && _contextPanel.Visible;

            if (_drawerToggleBtn != null)
            {
                _drawerToggleBtn.Visible = !inSpecial;
                _drawerToggleBtn.Text = drawerVis ? "HUD -" : "HUD +";
                _drawerToggleBtn.CustomMinimumSize = phoneMode ? new Vector2(96, 46) : new Vector2(88, 44);
                _drawerToggleBtn.AddThemeFontSizeOverride("font_size", phoneMode ? 13 : 12);
                _drawerToggleBtn.AnchorLeft = 0; _drawerToggleBtn.AnchorRight = 0;
                var (_, inBotT, inLeftT, _) = GetSafeInsetsLogical();
                if (phoneMode)
                {
                    _drawerToggleBtn.OffsetLeft = 10 + inLeftT; _drawerToggleBtn.OffsetRight = 106 + inLeftT;
                    _drawerToggleBtn.OffsetTop = -(56 + inBotT); _drawerToggleBtn.OffsetBottom = -(10 + inBotT);
                }
                else
                {
                    float btnTop = (drawerVis ? -288f : -54f) - inBotT;
                    _drawerToggleBtn.OffsetLeft = 10 + inLeftT; _drawerToggleBtn.OffsetRight = 98 + inLeftT;
                    _drawerToggleBtn.OffsetTop = btnTop; _drawerToggleBtn.OffsetBottom = btnTop + 44f;
                }
            }
            if (_toolsToggleBtn != null)
            {
                _toolsToggleBtn.Visible = !inSpecial;
                SyncCmdToggleButtonText();
                _toolsToggleBtn.CustomMinimumSize = phoneMode ? new Vector2(96, 44) : new Vector2(88, 44);
                _toolsToggleBtn.AddThemeFontSizeOverride("font_size", phoneMode ? 12 : 12);
                _toolsToggleBtn.AnchorLeft = 0; _toolsToggleBtn.AnchorRight = 0;
                var (_, inBotC, inLeftC, _) = GetSafeInsetsLogical();
                if (phoneMode)
                {
                    _toolsToggleBtn.OffsetLeft = 10 + inLeftC; _toolsToggleBtn.OffsetRight = 106 + inLeftC;
                    _toolsToggleBtn.OffsetTop = -(106 + inBotC); _toolsToggleBtn.OffsetBottom = -(62 + inBotC);
                }
                else
                {
                    float btnTop = (drawerVis ? -288f : -54f) - inBotC;
                    _toolsToggleBtn.OffsetLeft = 104 + inLeftC; _toolsToggleBtn.OffsetRight = 192 + inLeftC;
                    _toolsToggleBtn.OffsetTop = btnTop; _toolsToggleBtn.OffsetBottom = btnTop + 44f;
                }
            }
            UpdateArmyButtonVisibility();
            if (_cutsceneOverlay != null && _cutsceneOverlay.Visible) LayoutCutsceneBar();
        }

        private void UpdateArmyButtonVisibility()
        {
            if (_armyBtn == null || _world == null) return;
            Vector2 vpArmy = GetViewport().GetVisibleRect().Size;
            bool phoneOpenDrawer = (_compactHudMode || vpArmy.X < 1040f) && !_drawerCollapsed;
            float armyBot = _armyBtn.OffsetBottom > 0f ? _armyBtn.OffsetBottom : 210f;
            float ctxActualTop = _contextPanel != null ? MathF.Min(_contextPanel.GlobalPosition.Y, vpArmy.Y + _contextPanel.OffsetTop) : vpArmy.Y;
            bool shortCtxOverlap = vpArmy.Y < 520f && _contextPanel != null && _contextPanel.Visible && ctxActualTop < armyBot + 10f;
            int armyCnt = _world.CountCombatUnits(LocalFaction);
            int idleArmyCnt = _world.CountIdleCombatUnits(LocalFaction);
            _lastIdleArmyCount = idleArmyCnt;
            bool vis = armyCnt > 0 && !phoneOpenDrawer && !shortCtxOverlap && !_replayModeActive && !_editorModeActive && !_spectatorModeActive;
            if (_armyBtn.Visible != vis) _armyBtn.Visible = vis;
            int armyHash = HashCode.Combine(armyCnt, idleArmyCnt, _hudIsXeno);
            if (armyHash != _lastArmyBtnHash)
            {
                _lastArmyBtnHash = armyHash;
                string armyTxt = _hudIsXeno
                    ? (idleArmyCnt > 0 ? $"SWARM ×{armyCnt} ({idleArmyCnt})" : $"SWARM ×{armyCnt}")
                    : (idleArmyCnt > 0 ? $"ARMY ×{armyCnt} ({idleArmyCnt})" : $"ARMY ×{armyCnt}");
                if (_armyBtnLbl != null) _armyBtnLbl.Text = armyTxt;
                else _armyBtn.Text = armyTxt;
                string forceName = _hudIsXeno ? "Combat Swarm" : "Combat Army";
                string idleName = _hudIsXeno ? "Idle Swarm" : "Idle Army";
                _armyBtn.TooltipText = idleArmyCnt > 0
                    ? $"Left-click: Select All {forceName} ({armyCnt} total, {idleArmyCnt} idle) [F6]\nRight-click: Cycle {idleName} [,]/[F7]"
                    : $"Select All {forceName} ({armyCnt} units) • [F6]";
            }
        }

        private void TriggerCmdToggle()
        {
            float vpW = Math.Max(480f, GetViewport().GetVisibleRect().Size.X);
            bool phoneMode = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || vpW < 1040f;
            bool ctxShowing = _contextPanel != null && _contextPanel.Visible;
            if (ctxShowing)
            {
                _contextCollapsed = true;
                _hidContextForQuickPopup = false;
                ApplyToolsVisibility();
                return;
            }
            _contextCollapsed = false;
            _toolsHidden = false;
            _autoHiddenForPlacement = false;
            _hidContextForQuickPopup = false;
            if (phoneMode) _drawerCollapsed = true;
            if (!_hasContextSelection)
                OnRequestUnitsCommandMenu?.Invoke();
            ApplyResponsiveBottomLayout();
        }

        public void TriggerCmdToggleForJudge() => TriggerCmdToggle();

        public void SetToolsHidden(bool hidden)
        {
            float vpW = Math.Max(480f, GetViewport().GetVisibleRect().Size.X);
            bool phoneMode = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || vpW < 1040f;
            if (hidden)
            {
                _toolsHidden = true;
                _autoHiddenForPlacement = false;
                _drawerCollapsed = true;
                _contextCollapsed = true;
                ApplyToolsVisibility();
            }
            else
            {
                _toolsHidden = false;
                _autoHiddenForPlacement = false;
                _contextCollapsed = false;
                if (!phoneMode) _drawerCollapsed = false;
                ApplyResponsiveBottomLayout();
            }
        }

        public void SetToolsHiddenForJudge(bool hidden) => SetToolsHidden(hidden);
        public void SetDrawerCollapsedForJudge(bool collapsed)
        {
            float vpW = Math.Max(480f, GetViewport().GetVisibleRect().Size.X);
            bool phoneMode = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || vpW < 1040f;
            _drawerCollapsed = collapsed;
            if (!collapsed && phoneMode) _contextCollapsed = true;
            ApplyResponsiveBottomLayout();
        }
        public void SetContextCollapsed(bool collapsed) => SetContextCollapsedForJudge(collapsed);

        public void SetContextCollapsedForJudge(bool collapsed)
        {
            float vpW = Math.Max(480f, GetViewport().GetVisibleRect().Size.X);
            bool phoneMode = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || vpW < 1040f;
            _contextCollapsed = collapsed;
            if (!collapsed && phoneMode) _drawerCollapsed = true;
            ApplyResponsiveBottomLayout();
        }
        public bool IsContextPanelVisibleForJudge() => _contextPanel != null && _contextPanel.Visible;
        public string GetCmdToggleTextForJudge() => _toolsToggleBtn?.Text ?? "";
        public string GetHudToggleTextForJudge() => _drawerToggleBtn?.Text ?? "";
        public (bool BannerVis, Rect2 BannerRect, bool HeroVis, Rect2 HeroRect) GetBannerAndHeroAuditRects() => (
            _bannerPanel != null && _bannerPanel.IsVisibleInTree(), _bannerPanel?.GetGlobalRect() ?? new Rect2(),
            _heroStrip != null && _heroStrip.IsVisibleInTree(), _heroStrip?.GetGlobalRect() ?? new Rect2()
        );
        public (bool ToastVis, Rect2 ToastRect, bool HeroVis, Rect2 HeroRect, bool BannerVis, Rect2 BannerRect) GetToastAndHeroAuditRects()
        {
            bool tVis = false;
            Rect2 tRect = new Rect2();
            for (int i = 0; i < _toasts.Count; i++)
            {
                var p = _toasts[i].Panel;
                if (p == null || !p.IsVisibleInTree()) continue;
                var pr = p.GetGlobalRect();
                if (pr.Size.X < 2f || pr.Size.Y < 2f) continue;
                tRect = tVis ? tRect.Merge(pr) : pr;
                tVis = true;
            }
            return (
                tVis, tRect,
                _heroStrip != null && _heroStrip.IsVisibleInTree(), _heroStrip?.GetGlobalRect() ?? new Rect2(),
                _bannerPanel != null && _bannerPanel.IsVisibleInTree(), _bannerPanel?.GetGlobalRect() ?? new Rect2()
            );
        }
        public (int TrainCount, int HiveCount, int Duplicates) GetXenoRosterTabAuditForJudge()
        {
            var trainTypes = new HashSet<UnitType>();
            var hiveTypes = new HashSet<UnitType>();
            int trainCount = 0, hiveCount = 0, dups = 0;
            for (int i = 0; i < _trainBtns.Count; i++)
            {
                var tb = _trainBtns[i];
                if (_tabXenoTrain != null && IsDescendantOf(tb.Button, _tabXenoTrain))
                {
                    trainCount++;
                    if (!trainTypes.Add(tb.UnitType)) dups++;
                }
                else if (_tabXenoElite != null && IsDescendantOf(tb.Button, _tabXenoElite))
                {
                    hiveCount++;
                    if (!hiveTypes.Add(tb.UnitType)) dups++;
                }
            }
            foreach (var ut in trainTypes)
                if (hiveTypes.Contains(ut)) dups++;
            return (trainCount, hiveCount, dups);
        }
        public bool HasMapEditorToolbarButtonsForJudge(params string[] labels)
        {
            if (_mapEditorBar == null || !_mapEditorBar.IsVisibleInTree()) return false;
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Node ch in _mapEditorBar.FindChildren("*", "Button", true, false))
            {
                if (ch is Button b)
                {
                    string t = ((b.FindChild("BtnLabel", true, false) as Label)?.Text ?? b.Text ?? "").Trim();
                    if (!string.IsNullOrEmpty(t)) found.Add(t);
                }
            }
            for (int i = 0; i < labels.Length; i++)
                if (!found.Contains(labels[i])) return false;
            return true;
        }
        public bool HasMapEditorButtonsOnScreenForJudge(params string[] labels)
        {
            if (_mapEditorBar == null || !_mapEditorBar.IsVisibleInTree()) return false;
            Vector2 vp = GetViewport().GetVisibleRect().Size;
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Node ch in _mapEditorBar.FindChildren("*", "Button", true, false))
            {
                if (ch is Button b && b.IsVisibleInTree())
                {
                    Rect2 r = b.GetGlobalRect();
                    if (r.Size.X < 8f || r.Position.X < -2f || r.End.X > vp.X + 2f || r.Position.Y < -2f || r.End.Y > vp.Y + 2f)
                        continue;
                    string t = ((b.FindChild("BtnLabel", true, false) as Label)?.Text ?? b.Text ?? "").Trim();
                    if (!string.IsNullOrEmpty(t)) found.Add(t);
                }
            }
            for (int i = 0; i < labels.Length; i++)
                if (!found.Contains(labels[i])) return false;
            return true;
        }
        public void UpdateMapEditorUndoRedoState(bool canUndo, bool canRedo)
        {
            if (_editorUndoBtn != null) _editorUndoBtn.Modulate = canUndo ? Colors.White : new Color(0.76f, 0.78f, 0.86f, 0.94f);
            if (_editorRedoBtn != null) _editorRedoBtn.Modulate = canRedo ? Colors.White : new Color(0.76f, 0.78f, 0.86f, 0.94f);
        }
        public Rect2 GetDrawerRectForJudge() => _drawerPanel?.GetGlobalRect() ?? new Rect2();
        public void SwitchDrawerTabForJudge(int tab) => SwitchDrawerTab(tab);

        private void SyncCmdToggleButtonText()
        {
            if (_toolsToggleBtn == null) return;
            bool ctxVis = _contextPanel != null && _contextPanel.Visible;
            _toolsToggleBtn.Text = ctxVis ? "CMD -" : "CMD +";
        }

        private void ApplyDrawerCompactSizing(bool phoneMode)
        {
            float rawW = Math.Max(240f, GetViewport().GetVisibleRect().Size.X);
            if (_drawerPanel != null && _drawerPanel.GetThemeStylebox("panel") is StyleBoxTexture dst)
            {
                dst.ContentMarginLeft = phoneMode ? 7 : 12;
                dst.ContentMarginRight = phoneMode ? 7 : 12;
                dst.ContentMarginTop = phoneMode ? 5 : 9;
                dst.ContentMarginBottom = phoneMode ? 5 : 9;
            }
            if (_drawerBoxRef != null)
                _drawerBoxRef.AddThemeConstantOverride("separation", phoneMode ? 2 : 4);
            for (int i = 0; i < _drawerCompactBtns.Count; i++)
            {
                var (ctrl, ph, dh) = _drawerCompactBtns[i];
                if (ctrl == null) continue;
                ctrl.CustomMinimumSize = new Vector2(ctrl.CustomMinimumSize.X, phoneMode ? ph : dh);
            }
            for (int i = 0; i < _drawerTabStacks.Count; i++)
            {
                var (box, ps, ds) = _drawerTabStacks[i];
                if (box != null) box.AddThemeConstantOverride("separation", phoneMode ? ps : ds);
            }
            for (int i = 0; i < _drawerCompactGrids.Count; i++)
            {
                var (grid, ps, ds) = _drawerCompactGrids[i];
                if (grid != null)
                {
                    grid.AddThemeConstantOverride("h_separation", phoneMode ? ps : ds);
                    grid.AddThemeConstantOverride("v_separation", phoneMode ? ps : ds);
                }
            }
            bool narrowPortrait = IsPortraitPhoneLayout;
            Button[] dTabs = { _tabBuildBtn, _tabTrainBtn, _tabEliteBtn, _tabTechBtn, _tabDutiesBtn };
            for (int i = 0; i < dTabs.Length; i++)
            {
                var tb = dTabs[i];
                if (tb == null) continue;
                tb.AddThemeFontSizeOverride("font_size", narrowPortrait ? 9 : (phoneMode ? 10 : 11));
                tb.SetMeta("hide_icon", narrowPortrait);
                SetChildIconsVisibleRecursive(tb, !narrowPortrait, narrowPortrait ? 0 : 4);
            }
            if (_buildGrid != null)
                _buildGrid.Columns = narrowPortrait ? 4 : 6;
            for (int i = 0; i < _buildCards.Count; i++)
            {
                var bc = _buildCards[i];
                bc.Button.CustomMinimumSize = phoneMode ? new Vector2(narrowPortrait ? 44 : 56, 52) : new Vector2(68, 60);
                if (bc.Icon != null)
                {
                    bc.Icon.CustomMinimumSize = phoneMode ? new Vector2(22, 22) : new Vector2(28, 28);
                    if (bc.Icon.GetParent() is Control ih)
                        ih.CustomMinimumSize = phoneMode ? new Vector2(22, 22) : new Vector2(28, 28);
                }
            }
            if (_techGridRef != null)
                _techGridRef.Columns = narrowPortrait ? 4 : 6;
            if (_xenoGridRef != null)
                _xenoGridRef.Columns = 3;
            if (_forgeGridRef != null)
                _forgeGridRef.Columns = narrowPortrait ? 2 : 4;
            if (_legGridRef != null)
                _legGridRef.Columns = narrowPortrait ? 3 : 5;
            for (int i = 0; i < _techCards.Count; i++)
            {
                var tc = _techCards[i];
                tc.Button.CustomMinimumSize = phoneMode ? new Vector2(narrowPortrait ? 58 : 74, 36) : new Vector2(64, 48);
                if (tc.CostRow != null) tc.CostRow.Visible = !phoneMode;
            }
            if (_reviveCardBtn != null)
                _reviveCardBtn.CustomMinimumSize = phoneMode ? new Vector2(narrowPortrait ? 58 : 74, 36) : new Vector2(64, 48);
            if (_techDetailBar != null && _techDetailBar.GetThemeStylebox("panel") is StyleBoxFlat tdf)
            {
                tdf.ContentMarginLeft = phoneMode ? 6 : 10;
                tdf.ContentMarginRight = phoneMode ? 6 : 10;
                tdf.ContentMarginTop = phoneMode ? 3 : 6;
                tdf.ContentMarginBottom = phoneMode ? 3 : 6;
            }
            if (_techDetailIcon != null)
                _techDetailIcon.CustomMinimumSize = phoneMode ? new Vector2(28, 28) : new Vector2(36, 36);
            if (_techDetailTitle != null)
                _techDetailTitle.AddThemeFontSizeOverride("font_size", narrowPortrait ? 10 : 11);
            if (_techDetailEffect != null)
            {
                _techDetailEffect.AddThemeFontSizeOverride("font_size", narrowPortrait ? 9 : 10);
                _techDetailEffect.AddThemeConstantOverride("line_spacing", narrowPortrait ? -1 : 0);
                _techDetailEffect.MaxLinesVisible = narrowPortrait ? 3 : 2;
            }
            if (_techDetailActionBtn != null)
            {
                _techDetailActionBtn.CustomMinimumSize = narrowPortrait ? new Vector2(82, 34) : (phoneMode ? new Vector2(96, 34) : new Vector2(114, 42));
                _techDetailActionBtn.AddThemeFontSizeOverride("font_size", phoneMode ? 9 : 10);
            }
            if (_autoTrainBtn != null)
                _autoTrainBtn.CustomMinimumSize = new Vector2(narrowPortrait ? 64 : 82, phoneMode ? 34 : 44);
            if (_queueLabel != null)
                _queueLabel.CustomMinimumSize = new Vector2(narrowPortrait ? 56 : 88, 0);
            if (_dutyFindIdleBtn != null)
                _dutyFindIdleBtn.CustomMinimumSize = new Vector2(narrowPortrait ? 66 : 82, phoneMode ? 34 : 44);
            if (_dutyWorkAllBtn != null)
                _dutyWorkAllBtn.CustomMinimumSize = new Vector2(narrowPortrait ? 72 : 92, phoneMode ? 34 : 44);
            if (_keepTrainBar != null)
                _keepTrainBar.CustomMinimumSize = new Vector2(0, phoneMode ? 4 : 6);
        }

        private static void SetChildIconsVisibleRecursive(Node node, bool visible, int hboxSep)
        {
            foreach (var ch in node.GetChildren())
            {
                if (ch is TextureRect tr) tr.Visible = visible;
                else if (ch is HBoxContainer hb)
                {
                    hb.AddThemeConstantOverride("separation", hboxSep);
                    SetChildIconsVisibleRecursive(hb, visible, hboxSep);
                }
                else if (ch is CenterContainer or MarginContainer)
                    SetChildIconsVisibleRecursive(ch, visible, hboxSep);
            }
        }
        public (bool DrawerVis, Rect2 DrawerRect, bool CtxVis, Rect2 CtxRect, bool HideVis, Rect2 HideRect, bool CmdVis, Rect2 CmdRect) GetBottomDockAuditRects() => (
            _drawerPanel != null && _drawerPanel.IsVisibleInTree(), _drawerPanel?.GetGlobalRect() ?? new Rect2(),
            _contextPanel != null && _contextPanel.IsVisibleInTree(), _contextPanel?.GetGlobalRect() ?? new Rect2(),
            _toolsToggleBtn != null && _toolsToggleBtn.IsVisibleInTree(), _toolsToggleBtn?.GetGlobalRect() ?? new Rect2(),
            _drawerToggleBtn != null && _drawerToggleBtn.IsVisibleInTree(), _drawerToggleBtn?.GetGlobalRect() ?? new Rect2()
        );

        private void SetContextSelectionVisible(bool hasSelection)
        {
            _hasContextSelection = hasSelection;
            if (_contextPanel != null)
            {
                float vpW = Math.Max(480f, GetViewport().GetVisibleRect().Size.X);
                bool phoneMode = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || vpW < 1040f;
                bool inSpecial = _replayModeActive || _editorModeActive || _spectatorModeActive;
                _contextPanel.Visible = hasSelection && !inSpecial && !_toolsHidden && !_autoHiddenForPlacement && !_contextCollapsed && !(phoneMode && !_drawerCollapsed) && !_hidContextForQuickPopup;
            }
            SyncCmdToggleButtonText();
        }

        public override void _Process(double delta)
        {
            _uiAnimTime += (float)delta;
            if (_pinHoldIdx >= 0)
            {
                _pinHoldElapsed += (float)delta;
                if (_pinHoldElapsed >= 0.38f)
                {
                    int heldSlot = _pinHoldIdx;
                    _pinHoldIdx = -1;
                    _pinHoldFired = true;
                    OnTapControlGroupPin?.Invoke(heldSlot, true);
                }
            }
            if (_titleOverlay != null && _titleOverlay.Visible)
            {
                float dtT = (float)delta;
                // Periodic distant storm lightning (subtle double-flicker every ~7.5s)
                float cyc = _uiAnimTime % 7.5f;
                float bolt = 0f;
                if (cyc >= 2.10f && cyc < 2.24f) bolt = MathF.Sin((cyc - 2.10f) / 0.14f * MathF.PI);
                else if (cyc >= 2.34f && cyc < 2.52f) bolt = 0.72f * MathF.Sin((cyc - 2.34f) / 0.18f * MathF.PI);

                if (_titleBgArt != null)
                {
                    Vector2 vpSz = GetViewport().GetVisibleRect().Size;
                    Vector2 targetP = Vector2.Zero;
                    if (vpSz.X > 10f && vpSz.Y > 10f)
                    {
                        Vector2 mp = GetViewport().GetMousePosition();
                        float nx = Math.Clamp((mp.X / vpSz.X) * 2f - 1f, -1f, 1f);
                        float ny = Math.Clamp((mp.Y / vpSz.Y) * 2f - 1f, -1f, 1f);
                        targetP = new Vector2(-nx * 7f, -ny * 5f);
                    }
                    _titleParallax = _titleParallax.Lerp(targetP, Math.Clamp(dtT * 4.2f, 0f, 1f));
                    float s = 1.045f + MathF.Sin(_uiAnimTime * 0.24f) * 0.020f;
                    _titleBgArt.PivotOffset = _titleBgArt.Size * 0.5f;
                    _titleBgArt.Scale = new Vector2(s, s);
                    _titleBgArt.Position = _titleParallax;
                }
                _titleBgMat?.SetShaderParameter("u_time", _uiAnimTime);
                _titleBgMat?.SetShaderParameter("u_lightning", bolt);
                _titleAtmos?.Step(dtT, bolt);
            }
            bool needVoiceCheck = (_cutsceneOverlay != null && _cutsceneOverlay.Visible) || (_subtitlePanel != null && _subtitlePanel.Visible);
            if (needVoiceCheck)
            {
                _voiceLoadPollTimer -= (float)delta;
                if (_voiceLoadPollTimer <= 0f)
                {
                    _voiceLoadPollTimer = 0.10f;
                    _cachedWebVoiceLoading = IsVoiceLoadingCheck?.Invoke() ?? false;
                }
            }
            else
            {
                _voiceLoadPollTimer = 0f;
                _cachedWebVoiceLoading = false;
            }
            bool webVoiceLoading = needVoiceCheck && _cachedWebVoiceLoading;
            if (_cutsceneOverlay != null && _cutsceneOverlay.Visible)
            {
                if (!_cineHideHud) PositionCutsceneAboveDocks();
                float cdt = (float)delta;
                if (!webVoiceLoading) _cineTimer -= cdt;
                if (_cineProgressFill != null)
                    _cineProgressFill.AnchorRight = Math.Clamp(_cineTimer / MathF.Max(0.1f, _cineMaxDuration), 0f, 1f);
                _cineTypeProgress += cdt * 52f;
                int vis = Math.Min(_cineFullLen, (int)_cineTypeProgress);
                _cineDialogueLbl.VisibleCharacters = vis;
                if (_cineTimer <= 0f) HideCutscene();
            }
            if (_subtitlePanel != null && _subtitlePanel.Visible)
            {
                if (!webVoiceLoading) _subtitleTimer -= (float)delta;
                if (_subtitleTimer <= 0f) _subtitlePanel.Visible = false;
                else
                {
                    _subtitlePanel.Modulate = new Color(1f, 1f, 1f, Math.Clamp(_subtitleTimer * 1.4f, 0f, 1f));
                    PositionSubtitleAboveDocks();
                }
            }
            // Touch long-press HUD inspector timer (0.35s hold on any HUD building/unit/upgrade/action card shows explanation without triggering buy/train)
            if (_hudHoldBtn != null)
            {
                if (!IsInstanceValid(_hudHoldBtn) || !_hudHoldBtn.IsVisibleInTree())
                {
                    _hudHoldBtn = null; _hudHoldProvider = null; _hudHoldTimer = 0f; _hudHoldTriggered = false;
                    _longPressRing?.SetState(false, Vector2.Zero, 0f, false);
                }
                else if (!_hudHoldTriggered)
                {
                    _hudHoldTimer += (float)delta;
                    if (_hudHoldTimer >= 0.08f && _hudHoldTimer < 0.35f)
                        _longPressRing?.SetState(true, _hudHoldStartPos, Math.Clamp((_hudHoldTimer - 0.08f) / 0.27f, 0f, 1f), true);
                    if (_hudHoldTimer >= 0.35f)
                    {
                        _hudHoldTriggered = true;
                        _hudSuppressNextPressBtn = _hudHoldBtn;
                        _longPressRing?.SetState(false, Vector2.Zero, 0f, false);
                        if (_hudHoldProvider != null)
                        {
                            var info = _hudHoldProvider();
                            ShowHudInfoPopover(_hudHoldBtn, info.Title, info.Body, info.Icon, fromTouch: true);
                        }
                    }
                }
            }
            if (_edgeAlerts != null)
            {
                bool suppressEdge = (_titleOverlay != null && _titleOverlay.Visible)
                    || (_activeTopModal != null && _activeTopModal.Visible)
                    || (_endModal != null && _endModal.Visible)
                    || (_pauseModal != null && _pauseModal.Visible)
                    || (_howToPlayModal != null && _howToPlayModal.Visible)
                    || (_medalsModal != null && _medalsModal.Visible)
                    || (_loreCodexModal != null && _loreCodexModal.Visible)
                    || (_saveLoadModal != null && _saveLoadModal.Visible)
                    || (_lanModal != null && _lanModal.Visible)
                    || (_battleSetupModal != null && _battleSetupModal.Visible)
                    || (_workshopModal != null && _workshopModal.Visible)
                    || (_campaignModal != null && _campaignModal.Visible)
                    || (_briefingModal != null && _briefingModal.Visible)
                    || IsCutsceneVisible || _replayModeActive || _editorModeActive || _spectatorModeActive;
                Rect2 mmAvoid = (_minimapFrame != null && _minimapFrame.IsVisibleInTree()) ? _minimapFrame.GetGlobalRect() : new Rect2();
                if (_armyBtn != null && _armyBtn.IsVisibleInTree())
                {
                    Rect2 armR = _armyBtn.GetGlobalRect();
                    if (mmAvoid.Size.X > 10f)
                        mmAvoid = mmAvoid.Merge(armR);
                    else
                        mmAvoid = armR;
                }
                float topSafeY = (_topBar != null && _topBar.IsVisibleInTree()) ? _topBar.GetGlobalRect().End.Y : 74f;
                _edgeAlerts.Step((float)delta, WorldToScreenQuery, suppressEdge, mmAvoid, topSafeY);
                if (_siegeVignette != null)
                {
                    float siegeInt = 0f;
                    if (!suppressEdge && _world != null)
                    {
                        var kp = _world.GetKeep(LocalFaction);
                        var alertSt = _world.GetAlertState(LocalFaction);
                        if (kp != null && kp.IsAlive && kp.HpRatio < 0.55f && alertSt.Timer > 0.1f && alertSt.Category == AlertCategory.Keep)
                            siegeInt = Math.Clamp((0.55f - kp.HpRatio) / 0.40f, 0.35f, 1.0f) * (0.65f + 0.35f * MathF.Sin(_uiAnimTime * 5.2f));
                    }
                    _siegeVignette.SetIntensity(siegeInt, _colorblindMode);
                }
            }
            if (_hudInfoPopover != null && _hudInfoPopover.Visible)
            {
                if (_hudInfoOwnerBtn != null && (!IsInstanceValid(_hudInfoOwnerBtn) || !_hudInfoOwnerBtn.IsVisibleInTree()))
                    HideHudInfoPopover();
                else
                {
                    if (_hudInfoOwnerBtn != null && !string.IsNullOrEmpty(_hudInfoOwnerBtn.TooltipText))
                    {
                        _hudInfoSuppressedTip = _hudInfoOwnerBtn.TooltipText;
                        _hudInfoOwnerBtn.TooltipText = "";
                    }
                    if (_hudInfoPinnedByTouch)
                    {
                        _hudInfoAutoHideTimer -= (float)delta;
                        if (_hudInfoAutoHideTimer <= 0f) HideHudInfoPopover();
                    }
                }
            }
            // Subtle animated bob on active build menu card icon & context portrait
            if (_drawerPanel != null && _drawerPanel.Visible && !_drawerCollapsed && _activeTab == 0)
            {
                for (int i = 0; i < _buildCards.Count; i++)
                {
                    var card = _buildCards[i];
                    bool isActive = _activePlacingType.HasValue && _activePlacingType.Value == card.Type;
                    float amp = isActive ? 3.2f : (card.Button.IsHovered() ? 2.2f : 0.0f);
                    if (amp > 0f || card.Icon.Position.Y != 0f)
                        card.Icon.Position = new Vector2(0, MathF.Sin(_uiAnimTime * 5.2f + i) * amp);
                    if (isActive) card.Button.Modulate = new Color(1.08f, 0.96f, 0.56f);
                }
            }
            if (_contextPanel.Visible && _contextPortrait.Texture != null)
            {
                float s = 1f + MathF.Sin(_uiAnimTime * 3.0f) * 0.03f;
                _contextPortrait.Scale = new Vector2(s, s);
            }
            if (_radialOverlay != null && _radialOverlay.Visible && _quickUnitPopup != null && _quickUnitPopup.Visible && _contextPanel != null && _contextPanel.Visible)
            {
                Rect2 ctxR = _contextPanel.GetGlobalRect();
                Rect2 qpR = _quickUnitPopup.GetGlobalRect();
                if (qpR.End.Y > ctxR.Position.Y - 8f && qpR.End.X > ctxR.Position.X && qpR.Position.X < ctxR.End.X)
                {
                    float safeY = MathF.Max(54f, ctxR.Position.Y - qpR.Size.Y - 8f);
                    if (ctxR.Position.Y - 8f - qpR.Size.Y < 54f)
                    {
                        _contextPanel.Visible = false;
                        _hidContextForQuickPopup = true;
                        SyncCmdToggleButtonText();
                    }
                    else if (MathF.Abs(_quickUnitPopup.Position.Y - safeY) > 0.5f)
                        _quickUnitPopup.Position = new Vector2(_quickUnitPopup.Position.X, safeY);
                }
            }
            if (_idleBtn != null && _idleBtn.Visible)
            {
                float ip = 0.5f + 0.5f * MathF.Sin(_uiAnimTime * 6.0f);
                _idleBtn.Modulate = _hudIsXeno
                    ? new Color(0.96f + ip * 0.22f, 0.94f + ip * 0.20f, 1.08f + ip * 0.16f)
                    : new Color(1f + ip * 0.14f, 0.90f + ip * 0.12f, 0.55f + ip * 0.20f);
            }
            if (_compactIdleBtn != null && _compactIdleBtn.Visible)
            {
                float ip = 0.5f + 0.5f * MathF.Sin(_uiAnimTime * 6.0f);
                _compactIdleBtn.Modulate = _hudIsXeno
                    ? new Color(0.96f + ip * 0.24f, 0.94f + ip * 0.20f, 1.08f + ip * 0.18f)
                    : new Color(1f + ip * 0.16f, 0.90f + ip * 0.12f, 0.52f + ip * 0.20f);
            }
            if (_heroRefs.Count > 0)
            {
                float tp = 0.5f + 0.5f * MathF.Sin(_uiAnimTime * 5.8f);
                for (int hi = 0; hi < _heroRefs.Count; hi++)
                {
                    var tb = _heroRefs[hi].TalentBtn;
                    if (tb != null && IsInstanceValid(tb) && tb.Visible)
                        tb.Modulate = new Color(1.0f + 0.14f * tp, 0.96f + 0.12f * tp, 0.84f + 0.16f * tp, 1f);
                }
            }
            if (_alertBtn != null && _alertBtn.Visible)
            {
                float ap = 0.5f + 0.5f * MathF.Sin(_uiAnimTime * (_alertIsCritical ? 8.0f : 5.2f));
                _alertBtn.Modulate = _alertBaseCol.Lightened(ap * 0.22f);
            }
            if (_popWell != null && _isSupplyBlocked)
            {
                float pp = 0.5f + 0.5f * MathF.Sin(_uiAnimTime * 5.0f);
                _popWell.Modulate = new Color(1f + pp * 0.14f, 0.82f - pp * 0.12f, 0.82f - pp * 0.12f);
            }
            else if (_popWell != null) _popWell.Modulate = Colors.White;
            if (_armyBtn != null && _armyBtn.Visible)
            {
                if (_lastIdleArmyCount > 0)
                {
                    float arp = 0.5f + 0.5f * MathF.Sin(_uiAnimTime * 4.8f);
                    _armyBtn.Modulate = _hudIsXeno
                        ? new Color(0.96f + arp * 0.20f, 0.92f + arp * 0.16f, 1.08f + arp * 0.16f)
                        : new Color(1f + arp * 0.12f, 0.94f + arp * 0.10f, 0.72f + arp * 0.16f);
                }
                else _armyBtn.Modulate = Colors.White;
            }
            float dt = (float)delta;
            if (!_touchScrollActive && _touchScrollTarget != null && _touchScrollVel.LengthSquared() > 25f)
            {
                if (!GodotObject.IsInstanceValid(_touchScrollTarget) || !_touchScrollTarget.IsVisibleInTree())
                {
                    _touchScrollTarget = null;
                    _touchScrollVel = Vector2.Zero;
                }
                else
                {
                    ApplyTouchScrollDelta(_touchScrollTarget, _touchScrollVel * dt);
                    _touchScrollVel *= MathF.Exp(-7.5f * dt);
                }
            }
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                var te = _toasts[i];
                te.Life -= dt;
                if (te.Life <= 0f) { te.Panel.QueueFree(); _toasts.RemoveAt(i); continue; }
                float a = te.Life < 0.55f ? Math.Clamp(te.Life / 0.55f, 0f, 1f) : 1f;
                te.Panel.Modulate = new Color(1f, 1f, 1f, a);
            }
            if (_pauseEndConfirmTimer > 0f)
            {
                _pauseEndConfirmTimer -= dt;
                if (_pauseEndConfirmTimer <= 0f && _pauseEndGameBtn != null)
                    _pauseEndGameBtn.Text = "END GAME";
            }
        }

        public void ShowToast(string text, Color accentColor)
        {
            if (_toastLane == null || string.IsNullOrWhiteSpace(text)) return;
            for (int i = 0; i < _toasts.Count; i++)
            {
                if (_toasts[i].Text == text && _toasts[i].Life > _toasts[i].MaxLife - 1.2f)
                {
                    _toasts[i].Life = _toasts[i].MaxLife;
                    return;
                }
            }
            if ((_missionPill != null && _missionPill.Visible)
                || (_heroStrip != null && _heroStrip.Visible)
                || (_bannerPanel != null && _bannerPanel.Visible)
                || (_blessingOverlay != null && _blessingOverlay.Visible))
            {
                Vector2 vpNow = GetViewport().GetVisibleRect().Size;
                int mmHNow = vpNow.Y < 520f ? 106 : (vpNow.X < 1180f ? 128 : (vpNow.X >= 1760f ? 172 : 152));
                ApplyOverlaySafeZones(Math.Max(480f, vpNow.X), Math.Max(320f, vpNow.Y), vpNow.Y < 520f, mmHNow);
            }
            while (_toasts.Count >= 3)
            {
                _toasts[0].Panel.QueueFree();
                _toasts.RemoveAt(0);
            }
            float laneW = _toastLane.Size.X > 80f ? _toastLane.Size.X : MathF.Max(260f, _toastLane.OffsetRight - _toastLane.OffsetLeft);
            float maxLblW = MathF.Max(140f, laneW - 34f);
            float measuredTextW = _fontBold != null ? _fontBold.GetStringSize(text, HorizontalAlignment.Left, -1, 14).X : text.Length * 7.8f;
            float estW = MathF.Min(maxLblW, MathF.Max(140f, measuredTextW + 22f));
            bool wrapToast = measuredTextW + 22f > maxLblW;
            var pc = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
            bool xenoToast = _hudIsXeno && _world != null && _hudLayer.Visible;
            Texture2D? toastTex = xenoToast ? SpriteVault.UiPanelXeno : null;
            Color toastTint = xenoToast
                ? accentColor.Lerp(new Color(0.76f, 0.54f, 0.96f), 0.52f)
                : accentColor.Lerp(new Color(0.58f, 0.56f, 0.64f), 0.58f);
            pc.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(toastTint, 14, 14, 6, toastTex));
            var lbl = new Label
            {
                Text = text,
                HorizontalAlignment = HorizontalAlignment.Center,
                AutowrapMode = wrapToast ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
                CustomMinimumSize = wrapToast ? new Vector2(maxLblW, 0f) : new Vector2(estW, 0f),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            lbl.AddThemeFontOverride("font", _fontBold);
            lbl.AddThemeFontSizeOverride("font_size", 14);
            lbl.AddThemeColorOverride("font_color", accentColor.Lightened(0.28f));
            pc.AddChild(lbl);
            _toastLane.AddChild(pc);
            _toastLane.MoveToFront();
            _toasts.Add(new ToastEntry { Panel = pc, Text = text, Life = 2.85f, MaxLife = 2.85f });
        }

        public void AddMinimapPing(Vec2 worldPos, Color ringColor) =>
            _minimap?.AddBattlePing(new Vector2(worldPos.X, worldPos.Y), ringColor);

        public void ClearToasts()
        {
            for (int i = 0; i < _toasts.Count; i++)
                _toasts[i].Panel?.QueueFree();
            _toasts.Clear();
        }

        public void ClearSubtitle()
        {
            _subtitleTimer = 0f;
            if (_subtitlePanel != null) _subtitlePanel.Visible = false;
            if (_subtitleLbl != null) _subtitleLbl.Text = "";
        }

        public void ClearEdgeAlerts()
        {
            _edgeAlerts?.Clear();
            _siegeVignette?.SetIntensity(0f, _colorblindMode);
        }

        public bool TryHitEdgeAlert(Vector2 screenPos, out Vec2 worldTarget)
        {
            worldTarget = Vec2.Zero;
            return _edgeAlerts != null && _edgeAlerts.Visible && _edgeAlerts.TryHit(screenPos, out worldTarget);
        }

        public void ResetPinHold()
        {
            _pinHoldIdx = -1;
            _pinHoldFired = false;
            _pinHoldElapsed = 0f;
        }

        private void ResetBlessingOverlayState()
        {
            if (_blessingOverlay != null) _blessingOverlay.Visible = false;
            _lastBlessingKey = "";
        }

        public void BindWorld(SimulationWorld world, Camera2D camera)
        {
            _world = world;
            RaceId bindRace = world.GetFaction(LocalFaction).Race;
            _hudIsXeno = bindRace == RaceId.XenoHive;
            _lastSubtitleStyleKey = -1;
            ClearToasts();
            HideRadialWheel(restoreContext: false);
            ClearSubtitle();
            if (_drawerPanel != null) ApplyFactionHudChrome(bindRace);
            TryCloseInMatchChat();
            ResetPinHold();
            ResetBlessingOverlayState();
            SetLassoRect(null);
            SetLassoActive(false);
            _hidContextForQuickPopup = false;
            float bvpW = Math.Max(480f, GetViewport().GetVisibleRect().Size.X);
            _contextCollapsed = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || bvpW < 1040f;
            _toolsHidden = false;
            SyncCmdToggleButtonText();
            _longPressRing?.SetState(false, Vector2.Zero, 0f, false);
            _minimap.Bind(world, camera);
            if (_buildGrid != null && _builtRace != world.GetFaction(LocalFaction).Race)
                RebuildBuildCards(world.GetFaction(LocalFaction).Race);
            if (_tabXenoTrain != null)
                SwitchDrawerTab(_activeTab);
            _lastContextKey = "";
            _heroHashInitialized = false;
            _lastBuildCardsHash = 0;
            _lastTrainCardsHash = 0;
            _lastTechDetailHash = 0;
            _lastTopResHash = 0;
            _lastPopHash = 0;
            _lastDayNightHash = 0;
            _lastTimerSec = -1;
            _lastIdleUiHash = 0;
            _lastDutyUiHash = 0;
            _lastXenoSupplyHash = 0;
            _lastXenoStatusHash = 0;
            _lastMissionPillHash = 0;
            _lastArmyBtnHash = 0;
            _lastReviveCardHash = 0;
            _lastDutyCountsHash = 0;
            Array.Fill(_lastPinStateKey, "");
        }

        private readonly string[] _lastPinLabels = { "1", "2", "3", "4" };
        private readonly string[] _lastPinStateKey = { "", "", "", "" };
        private readonly (Color Col, bool Filled)[] _lastPinStyleData =
        {
            (new Color(0.20f, 0.24f, 0.34f), false),
            (new Color(0.20f, 0.24f, 0.34f), false),
            (new Color(0.20f, 0.24f, 0.34f), false),
            (new Color(0.20f, 0.24f, 0.34f), false)
        };

        public void UpdateControlGroupPins(string[] labels, bool[] filled, Color[]? colors = null, string[]? tooltips = null)
        {
            float vpW = GetViewport().GetVisibleRect().Size.X;
            bool compactPin = vpW < 1000f;
            for (int i = 0; i < 4; i++)
            {
                var btn = _pinBtns[i];
                if (btn == null) continue;
                string raw = i < labels.Length ? labels[i] : $"{i + 1}";
                _lastPinLabels[i] = raw;
                string txt = compactPin ? FormatCompactPinLabel(raw, i) : raw;
                bool isFilled = i < filled.Length && filled[i];
                Color col = (colors != null && i < colors.Length) ? colors[i] : (isFilled ? new Color(0.40f, 0.62f, 0.86f) : new Color(0.20f, 0.24f, 0.34f));
                string tip = (tooltips != null && i < tooltips.Length && !string.IsNullOrEmpty(tooltips[i]))
                    ? tooltips[i]
                    : (raw.EndsWith('+')
                        ? $"Tap to form Group {i + 1} from selected troops!"
                        : (raw.StartsWith('G')
                            ? $"Group {i + 1} (Tap: select • Double-tap: center • Hold / Right-click / Shift+Tap: add selected troops)"
                            : $"Group / Pin {i + 1} (Select troops & tap to form Group {i + 1})"));
                string pKey = $"{txt}|{(isFilled ? 1 : 0)}|{col.ToRgba32()}|{_hudIsXeno}|{tip}";
                if (pKey == _lastPinStateKey[i]) continue;
                _lastPinStateKey[i] = pKey;
                _lastPinStyleData[i] = (col, isFilled);
                btn.Text = txt;
                btn.TooltipText = tip;
                ApplyToggleStyle(btn, col, isFilled, useXenoChitin: _hudIsXeno);
            }
        }

        private static string FormatCompactPinLabel(string raw, int index)
        {
            if (string.IsNullOrEmpty(raw)) return $"{index + 1}";
            if (raw.EndsWith('+')) return raw; // Keep "2+" crystal-clear on phones!
            if (raw.StartsWith('G'))
            {
                int colon = raw.IndexOf(':');
                return colon > 0 ? raw[..colon] : raw; // Crisp 2-char "G1".."G4" fits 48px phone pins cleanly!
            }
            int c2 = raw.IndexOf(':');
            if (c2 > 0 && c2 + 1 < raw.Length)
                return $"{raw[..c2]}{char.ToUpperInvariant(raw[c2 + 1])}";
            return raw.Length <= 2 ? raw : raw[..2];
        }

        public void AddMinimapPing(Vec2 worldPos, AlertCategory category = AlertCategory.BaseBuilding)
        {
            Color col = category switch
            {
                AlertCategory.Keep => ColorblindMode ? new Color(1f, 0.62f, 0.12f) : new Color(1f, 0.14f, 0.16f),
                AlertCategory.Workers => new Color(1f, 0.78f, 0.18f),
                AlertCategory.Hero => new Color(1f, 0.42f, 0.92f),
                AlertCategory.Expansion => new Color(1f, 0.52f, 0.16f),
                AlertCategory.Army => ColorblindMode ? new Color(1f, 0.72f, 0.24f) : new Color(1f, 0.48f, 0.44f),
                _ => ColorblindMode ? new Color(1f, 0.68f, 0.14f) : new Color(1f, 0.28f, 0.24f)
            };
            _minimap.AddBattlePing(new Vector2(worldPos.X, worldPos.Y), col);
            if (_edgeAlerts != null && category is AlertCategory.Keep or AlertCategory.Workers or AlertCategory.Hero or AlertCategory.Expansion or AlertCategory.Army or AlertCategory.BaseBuilding)
            {
                bool xenoEdge = _hudIsXeno;
                string eTag = category switch
                {
                    AlertCategory.Keep => xenoEdge ? "HIVE!" : "KEEP!",
                    AlertCategory.Workers => xenoEdge ? "DRN!" : "WRK!",
                    AlertCategory.Hero => "HERO!",
                    AlertCategory.Expansion => "OUTP!",
                    AlertCategory.Army => "ARMY!",
                    _ => xenoEdge ? "NEST!" : "BASE!"
                };
                _edgeAlerts.AddAlert(worldPos, eTag, col);
            }
        }
        public void SetActivePlacingBuilding(BuildingType? bt) => _activePlacingType = bt;

        public void SetLassoRect(Rect2? screenRect, string? badgeText = null)
        {
            if (_lassoVisual == null) return;
            if (!screenRect.HasValue) { _lassoVisual.Visible = false; return; }
            var r = screenRect.Value;
            _lassoVisual.Visible = true;
            _lassoVisual.Position = r.Position;
            _lassoVisual.Size = r.Size;
            if (_lassoBadge != null)
            {
                _lassoBadge.Text = string.IsNullOrEmpty(badgeText) ? "BOX SELECT" : badgeText;
                _lassoBadge.Visible = r.Size.X >= 28f && r.Size.Y >= 20f;
                float vpW = GetViewport()?.GetVisibleRect().Size.X ?? 1280f;
                float measuredW = _fontBold != null ? _fontBold.GetStringSize(_lassoBadge.Text, HorizontalAlignment.Left, -1, 11).X + 16f : (_lassoBadge.Text.Length * 7.2f + 18f);
                float badgeW = Math.Max(96f, measuredW);
                float bx = Math.Clamp(r.Position.Y >= 78f ? 0f : 5f, -r.Position.X + 8f, Math.Max(-r.Position.X + 8f, vpW - badgeW - r.Position.X - 8f));
                _lassoBadge.Position = r.Position.Y >= 78f ? new Vector2(bx, -22f) : new Vector2(bx, 4f);
            }
        }

        public void SetLassoActive(bool active)
        {
            if (_lassoBtn != null)
            {
                _lassoBtn.Text = active ? "BOX ON" : "BOX";
                _lassoBtn.Modulate = active ? new Color(0.56f, 0.98f, 0.68f) : Colors.White;
            }
        }

        public void ShowRadialWheel(Vector2 screenPos, Vector2 worldPos, bool hasUnit, bool hasSkill, bool isLurker = false, bool isWorker = false, string? skillLabel = null)
        {
            if (_radialOverlay == null || _radialMenuHost == null) return;
            _radialWorldPos = worldPos;
            Vector2 vp = GetViewport().GetVisibleRect().Size;
            float cx = Math.Clamp(screenPos.X, 152f, Math.Max(152f, vp.X - 152f));
            float cy = Math.Clamp(screenPos.Y, 184f, Math.Max(184f, vp.Y - 122f));
            _radialMenuHost.Position = new Vector2(cx, cy);
            _radialMenuHost.Visible = true;
            if (_quickUnitPopup != null) _quickUnitPopup.Visible = false;
            _hudLayer?.MoveChild(_radialOverlay, _hudLayer.GetChildCount() - 1);
            if (_radialSkillBtn != null)
            {
                string centerLbl = !string.IsNullOrWhiteSpace(skillLabel) ? skillLabel : (isLurker ? "BURROW" : "SKILL");
                SetButtonLabelText(_radialSkillBtn, centerLbl);
                bool skEnabled = hasUnit && (hasSkill || isLurker);
                _radialSkillBtn.Disabled = !skEnabled;
                _radialSkillBtn.Modulate = skEnabled ? Colors.White : new Color(0.55f, 0.55f, 0.62f, 0.72f);
            }
            if (_radialHoldBtn != null)
                SetButtonLabelText(_radialHoldBtn, hasUnit ? "HOLD" : "PING");
            if (_radialAmoveBtn != null)
            {
                SetButtonLabelText(_radialAmoveBtn, isWorker ? "WORK" : "A-MOVE");
                _radialAmoveBtn.Disabled = !hasUnit;
                _radialAmoveBtn.Modulate = hasUnit ? Colors.White : new Color(0.55f, 0.55f, 0.62f, 0.72f);
            }
            foreach (var unitBtn in new[] { _radialMoveBtn, _radialPatrolBtn, _radialStopBtn })
            {
                if (unitBtn == null) continue;
                unitBtn.Disabled = !hasUnit;
                unitBtn.Modulate = hasUnit ? Colors.White : new Color(0.55f, 0.55f, 0.62f, 0.72f);
            }
            _radialOverlay.Visible = true;
        }

        public bool IsRadialOrQuickMenuOpen => _radialOverlay != null && _radialOverlay.Visible;

        public void HideRadialWheel() => HideRadialWheel(true);

        public void HideRadialWheel(bool restoreContext)
        {
            ResetHudTooltipState();
            if (_radialOverlay != null) _radialOverlay.Visible = false;
            if (_quickUnitPopup != null) _quickUnitPopup.Visible = false;
            _longPressRing?.SetState(false, Vector2.Zero, 0f, false);
            if (_hidContextForQuickPopup || _hidDrawerForQuickPopup)
            {
                _hidContextForQuickPopup = false;
                _hidDrawerForQuickPopup = false;
                if (restoreContext) ApplyResponsiveBottomLayout();
                else ApplyToolsVisibility();
            }
        }

        public void SetLongPressCharge(bool active, Vector2 screenPos, float progress, bool onEntity) =>
            _longPressRing?.SetState(active, screenPos, progress, onEntity);

        private sealed partial class RadialCompassBackdrop : Control
        {
            private static readonly Vector2[] _spokes = BuildSpokes();
            private static Vector2[] BuildSpokes()
            {
                var arr = new Vector2[7];
                for (int i = 0; i < 7; i++)
                {
                    float a = -MathF.PI * 0.5f + i * (MathF.Tau / 7f);
                    arr[i] = new Vector2(MathF.Cos(a), MathF.Sin(a));
                }
                return arr;
            }

            public bool IsXenoTheme { get; set; }

            public RadialCompassBackdrop()
            {
                MouseFilter = MouseFilterEnum.Ignore;
            }

            public override void _Draw()
            {
                Vector2 c = Size * 0.5f;
                VisualCraft.DrawSoftGlow(this, c, 134f, new Color(0.02f, 0.025f, 0.05f, 0.78f));
                DrawCircle(c, 112f, IsXenoTheme ? new Color(0.11f, 0.06f, 0.16f, 0.88f) : new Color(0.035f, 0.042f, 0.078f, 0.76f));
                VisualCraft.DrawSoftGlow(this, c, 46f, IsXenoTheme ? new Color(0.70f, 0.34f, 0.94f, 0.28f) : new Color(0.86f, 0.70f, 0.30f, 0.24f));
                Color spokeCol = IsXenoTheme ? new Color(0.72f, 0.38f, 0.96f, 0.36f) : new Color(0.88f, 0.72f, 0.32f, 0.30f);
                Color studCol = IsXenoTheme ? new Color(0.50f, 0.96f, 0.32f, 0.80f) : new Color(0.98f, 0.86f, 0.42f, 0.78f);
                for (int i = 0; i < _spokes.Length; i++)
                {
                    Vector2 dir = _spokes[i];
                    DrawLine(c + dir * 34f, c + dir * 103f, spokeCol, 1.4f);
                    DrawCircle(c + dir * 105f, 2.2f, studCol);
                }
                DrawArc(c, 112f, 0f, Mathf.Tau, 64, IsXenoTheme ? new Color(0.72f, 0.36f, 0.96f, 0.82f) : new Color(0.95f, 0.78f, 0.30f, 0.90f), 2.2f);
                DrawArc(c, 105f, 0f, Mathf.Tau, 64, IsXenoTheme ? new Color(0.62f, 0.32f, 0.86f, 0.38f) : new Color(0.88f, 0.72f, 0.32f, 0.34f), 1.1f);
                DrawArc(c, 36f, 0f, Mathf.Tau, 32, IsXenoTheme ? new Color(0.50f, 0.96f, 0.32f, 0.56f) : new Color(0.92f, 0.76f, 0.34f, 0.48f), 1.4f);
            }
        }

        private sealed partial class EdgeAlertOverlay : Control
        {
            private struct EdgeAlert { public Vec2 WorldPos; public string Tag; public Color Col; public float Life; public float MaxLife; }
            private readonly List<EdgeAlert> _alerts = new(4);
            private readonly List<(Rect2 Rect, Vec2 WorldPos)> _hitBoxes = new(4);
            private Func<Vec2, Vector2>? _query;
            private bool _suppressed;
            private float _clock;
            private Rect2 _minimapAvoid;
            private float _topSafeY = 74f;
            public Font? HintFont { get; set; }

            public EdgeAlertOverlay()
            {
                MouseFilter = MouseFilterEnum.Ignore;
                ZAsRelative = false;
                ZIndex = 190;
                Visible = false;
                SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            }

            public void Clear()
            {
                _hitBoxes.Clear();
                if (_alerts.Count == 0 && !Visible) return;
                _alerts.Clear();
                Visible = false;
            }

            public bool TryHit(Vector2 screenPos, out Vec2 worldTarget)
            {
                for (int i = _hitBoxes.Count - 1; i >= 0; i--)
                {
                    if (_hitBoxes[i].Rect.HasPoint(screenPos))
                    {
                        worldTarget = _hitBoxes[i].WorldPos;
                        return true;
                    }
                }
                worldTarget = Vec2.Zero;
                return false;
            }

            public void AddAlert(Vec2 worldPos, string tag, Color col)
            {
                for (int i = 0; i < _alerts.Count; i++)
                {
                    if (Vec2.Distance(_alerts[i].WorldPos, worldPos) <= 240f)
                    {
                        var existing = _alerts[i];
                        existing.WorldPos = worldPos;
                        existing.Tag = tag;
                        existing.Col = col;
                        existing.Life = existing.MaxLife;
                        _alerts[i] = existing;
                        Visible = true;
                        QueueRedraw();
                        return;
                    }
                }
                if (_alerts.Count >= 3)
                {
                    int oldest = 0;
                    for (int i = 1; i < _alerts.Count; i++)
                        if (_alerts[i].Life < _alerts[oldest].Life) oldest = i;
                    _alerts.RemoveAt(oldest);
                }
                _alerts.Add(new EdgeAlert { WorldPos = worldPos, Tag = tag, Col = col, Life = 5.5f, MaxLife = 5.5f });
                Visible = true;
                QueueRedraw();
            }

            public void Step(float dt, Func<Vec2, Vector2>? query, bool suppressed, Rect2 minimapAvoid, float topSafeY)
            {
                _query = query;
                _suppressed = suppressed;
                _minimapAvoid = minimapAvoid;
                _topSafeY = topSafeY;
                if (_alerts.Count == 0) { if (Visible) Visible = false; return; }
                _clock += dt;
                for (int i = _alerts.Count - 1; i >= 0; i--)
                {
                    var a = _alerts[i];
                    a.Life -= dt;
                    if (a.Life <= 0f) _alerts.RemoveAt(i);
                    else _alerts[i] = a;
                }
                bool show = _alerts.Count > 0 && !_suppressed && _query != null;
                Visible = show;
                if (show) QueueRedraw();
            }

            public override void _Draw()
            {
                _hitBoxes.Clear();
                if (_suppressed || _query == null || _alerts.Count == 0 || Size.X < 160f || Size.Y < 160f) return;
                Rect2 safe = new(56f, 92f, MathF.Max(120f, Size.X - 112f), MathF.Max(120f, Size.Y - 196f));
                float minX = 44f, maxX = MathF.Max(minX + 40f, Size.X - 44f);
                float minY = MathF.Max(82f, _topSafeY + 26f), maxY = MathF.Max(minY + 40f, Size.Y - 130f);
                Vector2 vc = Size * 0.5f;
                for (int i = 0; i < _alerts.Count; i++)
                {
                    var a = _alerts[i];
                    Vector2 sp = _query(a.WorldPos);
                    if (safe.HasPoint(sp)) continue;
                    Vector2 dir = sp - vc;
                    float len = dir.Length();
                    if (len < 1f) continue;
                    dir /= len;
                    float tx = dir.X > 0.001f ? (maxX - vc.X) / dir.X : (dir.X < -0.001f ? (minX - vc.X) / dir.X : 9999f);
                    float ty = dir.Y > 0.001f ? (maxY - vc.Y) / dir.Y : (dir.Y < -0.001f ? (minY - vc.Y) / dir.Y : 9999f);
                    float t = MathF.Min(MathF.Abs(tx), MathF.Abs(ty));
                    Vector2 ep = new(Math.Clamp(vc.X + dir.X * t, minX, maxX), Math.Clamp(vc.Y + dir.Y * t, minY, maxY));
                    if (_minimapAvoid.Size.X > 10f && _minimapAvoid.Grow(28f).HasPoint(ep))
                    {
                        if (ep.X >= _minimapAvoid.Position.X - 28f && ep.Y <= _minimapAvoid.End.Y + 28f)
                            ep.Y = MathF.Min(maxY, _minimapAvoid.End.Y + 22f);
                    }
                    float fade = Math.Clamp(a.Life / MathF.Max(0.1f, a.MaxLife * 0.25f), 0f, 1f);
                    float pulse = 0.70f + 0.30f * MathF.Sin(_clock * 8.5f + i * 1.4f);
                    Color col = new(a.Col.R, a.Col.G, a.Col.B, fade * (0.78f + 0.22f * pulse));
                    Vector2 perp = new(-dir.Y, dir.X);
                    Vector2 tip = ep + dir * 18f;
                    Vector2 bL = ep + dir * 5f + perp * 7.8f;
                    Vector2 bR = ep + dir * 5f - perp * 7.8f;
                    VisualCraft.DrawSoftGlow(this, ep, 26f, new Color(a.Col.R, a.Col.G, a.Col.B, fade * 0.22f * pulse));
                    DrawPolygon(new[] { tip + dir * 2f, bL + perp * 1.5f, bR - perp * 1.5f }, new[] { new Color(0.03f, 0.04f, 0.07f, 0.92f * fade) });
                    DrawPolygon(new[] { tip, bL, bR }, new[] { col });
                    if (HintFont != null)
                    {
                        float tw = HintFont.GetStringSize(a.Tag, HorizontalAlignment.Left, -1, 10).X;
                        float pw = MathF.Max(38f, tw + 10f);
                        Rect2 pill = new(ep.X - pw * 0.5f, ep.Y - 9f, pw, 18f);
                        _hitBoxes.Add((pill.Grow(12f), a.WorldPos));
                        DrawRect(new Rect2(pill.Position + new Vector2(1f, 1.5f), pill.Size), new Color(0f, 0f, 0f, 0.48f * fade));
                        DrawRect(pill, new Color(0.05f, 0.06f, 0.10f, 0.90f * fade));
                        DrawRect(pill, col, false, 1.4f);
                        DrawString(HintFont, new Vector2(pill.Position.X + (pw - tw) * 0.5f, pill.Position.Y + 13f), a.Tag, HorizontalAlignment.Left, -1, 10, new Color(1f, 0.98f, 0.92f, fade));
                    }
                }
            }
        }

        private sealed partial class SiegeVignetteOverlay : Control
        {
            private float _intensity;
            private bool _colorblind;

            public SiegeVignetteOverlay()
            {
                MouseFilter = MouseFilterEnum.Ignore;
                ZAsRelative = false;
                ZIndex = 185;
                Visible = false;
                SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            }

            public void SetIntensity(float intensity, bool colorblind)
            {
                bool show = intensity > 0.01f;
                if (!show && !Visible) return;
                _intensity = intensity;
                _colorblind = colorblind;
                Visible = show;
                QueueRedraw();
            }

            public override void _Draw()
            {
                if (_intensity <= 0.01f || Size.X < 64f || Size.Y < 64f) return;
                Color baseCol = _colorblind ? new Color(1.0f, 0.58f, 0.10f) : new Color(0.92f, 0.12f, 0.14f);
                const int layers = 4;
                for (int i = 0; i < layers; i++)
                {
                    float frac = 1f - i / (float)layers;
                    float alpha = _intensity * 0.13f * frac;
                    float t = 14f + i * 18f;
                    Color c = new(baseCol.R, baseCol.G, baseCol.B, alpha);
                    DrawRect(new Rect2(0f, 0f, Size.X, t), c);
                    DrawRect(new Rect2(0f, Size.Y - t, Size.X, t), c);
                    DrawRect(new Rect2(0f, t, t, MathF.Max(0f, Size.Y - t * 2f)), c);
                    DrawRect(new Rect2(Size.X - t, t, t, MathF.Max(0f, Size.Y - t * 2f)), c);
                }
            }
        }

        private sealed partial class LongPressChargeOverlay : Control
        {
            private bool _active;
            private Vector2 _pos;
            private float _progress;
            private bool _onEntity;
            public bool IsXenoTheme { get; set; }
            public Font? HintFont { get; set; }

            public LongPressChargeOverlay()
            {
                MouseFilter = MouseFilterEnum.Ignore;
                ZAsRelative = false;
                ZIndex = 195;
                SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            }

            public void SetState(bool active, Vector2 pos, float progress, bool onEntity)
            {
                bool wasActive = _active;
                if (!active && !wasActive) return;
                _active = active;
                _pos = pos;
                _progress = progress;
                _onEntity = onEntity;
                Visible = active;
                if (active || wasActive) QueueRedraw();
            }

            public override void _Draw()
            {
                if (!_active || _progress <= 0.01f) return;
                Color col = IsXenoTheme
                    ? (_onEntity ? new Color(0.78f, 0.44f, 1.0f, 0.95f) : new Color(0.52f, 0.96f, 0.34f, 0.92f))
                    : (_onEntity ? new Color(1.0f, 0.84f, 0.30f, 0.95f) : new Color(0.36f, 0.88f, 1.0f, 0.95f));
                VisualCraft.DrawSoftGlow(this, _pos, 32f + _progress * 10f, new Color(col.R, col.G, col.B, 0.14f + _progress * 0.14f));
                DrawArc(_pos, 26f, 0f, Mathf.Tau, 36, new Color(0.04f, 0.05f, 0.09f, 0.56f), 5.4f);
                DrawArc(_pos, 29f, 0f, Mathf.Tau, 36, new Color(col.R, col.G, col.B, 0.24f), 1.0f);
                for (int t = 0; t < 4; t++)
                {
                    float ang = t * Mathf.Pi * 0.5f;
                    Vector2 dir = new(MathF.Cos(ang), MathF.Sin(ang));
                    DrawLine(_pos + dir * 28f, _pos + dir * 32f, new Color(col.R, col.G, col.B, 0.55f), 1.6f);
                }
                float start = -Mathf.Pi * 0.5f;
                float endAngle = start + Mathf.Tau * _progress;
                DrawArc(_pos, 26f, start, endAngle, 36, col, 3.6f);
                Vector2 tip = _pos + new Vector2(MathF.Cos(endAngle), MathF.Sin(endAngle)) * 26f;
                DrawCircle(tip, 4.6f, new Color(col.R, col.G, col.B, 0.42f));
                DrawCircle(tip, 2.2f, Colors.White);
                if (HintFont != null && _progress >= 0.25f)
                {
                    float fade = Math.Clamp((_progress - 0.25f) / 0.35f, 0f, 1f);
                    string label = _onEntity ? "ACTIONS" : "BOX SELECT";
                    float pw = _onEntity ? 68f : 84f;
                    float ph = 18f;
                    float pillY = _pos.Y < 58f ? _pos.Y + 38f : _pos.Y - 40f;
                    Rect2 pill = new(_pos.X - pw * 0.5f, pillY - ph * 0.5f, pw, ph);
                    DrawRect(pill, new Color(0.03f, 0.04f, 0.08f, 0.86f * fade));
                    DrawRect(pill, new Color(col.R, col.G, col.B, 0.72f * fade), false, 1.0f);
                    DrawString(HintFont, new Vector2(pill.Position.X, pill.Position.Y + 13f), label, HorizontalAlignment.Center, pw, 10, new Color(0.96f, 0.96f, 0.98f, fade));
                }
            }
        }

        private void AddQuickPopupTile(string label, Texture2D? icon, Color tint, Action onPress, int costTimber = 0, int costOre = 0, bool dimmed = false, string? tooltip = null)
        {
            if (_quickUnitGrid == null) return;
            bool hasBothCosts = costTimber > 0 && costOre > 0;
            bool hasAnyCost = costTimber > 0 || costOre > 0;
            bool canAfford = true;
            bool okT = true, okO = true;
            if (hasAnyCost && _world != null)
            {
                var pFs = _world.GetFaction(LocalFaction);
                okT = pFs.Timber >= costTimber;
                okO = pFs.Ore >= costOre;
                canAfford = okT && okO;
            }
            bool effDimmed = dimmed || !canAfford;
            bool largeTouch = IsLargeTouchActionMode;
            float tileW = hasBothCosts ? 70f : (hasAnyCost ? 60f : (largeTouch ? 56f : 52f));
            float tileH = hasAnyCost ? 54f : (largeTouch ? 50f : 46f);
            if (label.Contains('\n'))
            {
                int nlIdx = label.IndexOf('\n');
                int maxLineLen = Math.Max(nlIdx, label.Length - nlIdx - 1);
                tileW = Math.Max(tileW, maxLineLen >= 14 ? 124f : 84f);
                tileH = Math.Max(tileH, 62f);
            }
            Color effTint = effDimmed ? new Color(tint.R * 0.55f, tint.G * 0.55f, tint.B * 0.55f, 0.90f) : tint;
            var btn = new Button
            {
                CustomMinimumSize = new Vector2(tileW, tileH),
                FocusMode = Control.FocusModeEnum.None,
                TooltipText = string.IsNullOrWhiteSpace(tooltip) ? label : tooltip,
                ClipContents = true,
                Modulate = effDimmed ? new Color(0.76f, 0.78f, 0.84f, 0.88f) : Colors.White
            };
            btn.AddThemeStyleboxOverride("normal", MakeModernButtonStyle(effTint, false, false, false, 6, 3, forceXenoChitin: _hudIsXeno));
            btn.AddThemeStyleboxOverride("hover", MakeModernButtonStyle(effTint.Lightened(0.10f), false, true, false, 6, 3, forceXenoChitin: _hudIsXeno));
            btn.AddThemeStyleboxOverride("pressed", MakeModernButtonStyle(effTint.Darkened(0.10f), false, false, true, 6, 3, forceXenoChitin: _hudIsXeno));
            var vb = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
            vb.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            vb.OffsetLeft = 2; vb.OffsetRight = -2; vb.OffsetTop = 2; vb.OffsetBottom = -2;
            vb.AddThemeConstantOverride("separation", 0);
            if (icon != null)
            {
                vb.AddChild(new TextureRect
                {
                    Texture = icon,
                    CustomMinimumSize = new Vector2(20, 20),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
            }
            var lbl = new Label
            {
                Text = label,
                HorizontalAlignment = HorizontalAlignment.Center,
                ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            lbl.AddThemeFontOverride("font", _fontBold);
            lbl.AddThemeFontSizeOverride("font_size", 10);
            lbl.AddThemeColorOverride("font_color", new Color(0.99f, 0.97f, 0.92f));
            vb.AddChild(lbl);
            if (hasAnyCost)
            {
                var cRow = MakeCostIconRow(costTimber, costOre, _fontSemi, 9, 8, true, out var tLbl, out var oLbl);
                Color defCol = CbNegativeCol;
                if (tLbl != null && !okT) tLbl.AddThemeColorOverride("font_color", defCol);
                if (oLbl != null && !okO) oLbl.AddThemeColorOverride("font_color", defCol);
                vb.AddChild(cRow);
            }
            btn.AddChild(vb);
            string qTitle = label.Replace("\n", " ");
            string qBody = string.IsNullOrWhiteSpace(tooltip) ? qTitle : tooltip;
            AttachHudTooltipInspector(btn, () => (qTitle, qBody, icon));
            btn.Pressed += () =>
            {
                if (ConsumeSuppressedHudPress(btn)) return;
                HideHudInfoPopover();
                HideRadialWheel();
                onPress();
            };
            _quickUnitGrid.AddChild(btn);
        }

        private void PositionQuickPopupNextTo(Vector2 screenPos)
        {
            if (_quickUnitPopup == null || _radialOverlay == null || _radialMenuHost == null) return;
            bool isXenoQuick = _world != null && _world.GetFaction(LocalFaction).Race == RaceId.XenoHive;
            if (_quickUnitLastXeno != isXenoQuick)
            {
                _quickUnitLastXeno = isXenoQuick;
                Color qRim = isXenoQuick ? new Color(0.72f, 0.40f, 0.98f, 0.94f) : new Color(0.95f, 0.78f, 0.30f, 0.94f);
                Color qBg = isXenoQuick ? new Color(0.055f, 0.042f, 0.095f, 0.96f) : new Color(0.045f, 0.055f, 0.095f, 0.96f);
                _quickUnitPopup.AddThemeStyleboxOverride("panel", MakePanelStyle(qBg, qRim, 2, 8, 6));
                if (_quickUnitRule != null) _quickUnitRule.Color = new Color(qRim.R, qRim.G, qRim.B, 0.38f);
                _quickUnitTitle?.AddThemeColorOverride("font_color", isXenoQuick ? new Color(0.84f, 0.98f, 0.56f) : new Color(0.98f, 0.86f, 0.42f));
            }
            _radialMenuHost.Visible = false;
            _quickUnitPopup.Visible = true;
            _quickUnitPopup.ResetSize();
            Vector2 sz = _quickUnitPopup.GetCombinedMinimumSize();
            Vector2 vp = GetViewport().GetVisibleRect().Size;
            float maxRight = vp.X - 10f;
            float mmAvoidX = maxRight;
            float mmAvoidBottom = 54f;
            if (_minimapFrame != null && _minimapFrame.IsVisibleInTree())
            {
                Rect2 mmR = _minimapFrame.GetGlobalRect();
                mmAvoidX = MathF.Min(mmAvoidX, mmR.Position.X - 10f);
                mmAvoidBottom = MathF.Max(mmAvoidBottom, mmR.End.Y + 6f);
            }
            if (_pinStrip != null && _pinStrip.IsVisibleInTree())
            {
                Rect2 psR = _pinStrip.GetGlobalRect();
                mmAvoidX = MathF.Min(mmAvoidX, psR.Position.X - 10f);
                mmAvoidBottom = MathF.Max(mmAvoidBottom, psR.End.Y + 6f);
            }
            if (screenPos.Y < mmAvoidBottom && sz.X <= mmAvoidX - 10f)
                maxRight = MathF.Min(maxRight, mmAvoidX);
            float px = screenPos.X + 34f;
            if (px + sz.X > maxRight) px = screenPos.X - sz.X - 34f;
            px = Math.Clamp(px, 10f, Math.Max(10f, maxRight - sz.X));
            float maxBottom = vp.Y - 12f;
            if (_contextPanel != null && _contextPanel.Visible)
            {
                float ctxH = MathF.Max(_contextPanel.Size.Y, _contextPanel.GetCombinedMinimumSize().Y);
                float ctxPlannedH = MathF.Max(ctxH, MathF.Abs(_contextPanel.OffsetTop - _contextPanel.OffsetBottom));
                float ctxTop = MathF.Min(_contextPanel.GlobalPosition.Y, vp.Y + _contextPanel.OffsetBottom - ctxPlannedH);
                if (ctxTop - 8f - sz.Y < 54f)
                {
                    _contextPanel.Visible = false;
                    _hidContextForQuickPopup = true;
                    SyncCmdToggleButtonText();
                }
                else
                {
                    maxBottom = MathF.Min(maxBottom, ctxTop - 8f);
                }
            }
            if (_drawerPanel != null && _drawerPanel.Visible)
            {
                float drH = MathF.Max(_drawerPanel.Size.Y, _drawerPanel.GetCombinedMinimumSize().Y);
                float drPlannedH = MathF.Max(drH, MathF.Abs(_drawerPanel.OffsetTop - _drawerPanel.OffsetBottom));
                float drTop = MathF.Min(_drawerPanel.GlobalPosition.Y, vp.Y + _drawerPanel.OffsetBottom - drPlannedH);
                if (drTop - 8f - sz.Y < 54f)
                {
                    _drawerPanel.Visible = false;
                    _hidDrawerForQuickPopup = true;
                }
                else
                {
                    maxBottom = MathF.Min(maxBottom, drTop - 8f);
                }
            }
            float minTop = 54f;
            float py = Math.Clamp(screenPos.Y - sz.Y * 0.5f, minTop, Math.Max(minTop, maxBottom - sz.Y));
            var candRect = new Rect2(px, py, sz.X, sz.Y);
            if (_missionPill != null && _missionPill.IsVisibleInTree() && candRect.Intersects(_missionPill.GetGlobalRect()))
            {
                float belowPill = _missionPill.GetGlobalRect().End.Y + 6f;
                if (belowPill + sz.Y <= maxBottom) { py = belowPill; candRect = new Rect2(px, py, sz.X, sz.Y); }
            }
            if (_heroStrip != null && _heroStrip.IsVisibleInTree() && candRect.Intersects(_heroStrip.GetGlobalRect()))
            {
                Rect2 hsR = _heroStrip.GetGlobalRect();
                float rightOfHs = hsR.End.X + 8f;
                if (rightOfHs + sz.X <= maxRight) { px = rightOfHs; candRect = new Rect2(px, py, sz.X, sz.Y); }
                else if (hsR.End.Y + 6f + sz.Y <= maxBottom) { py = hsR.End.Y + 6f; candRect = new Rect2(px, py, sz.X, sz.Y); }
            }
            bool hitsMm = (_minimapFrame != null && _minimapFrame.IsVisibleInTree() && candRect.Intersects(_minimapFrame.GetGlobalRect()))
                || (_pinStrip != null && _pinStrip.IsVisibleInTree() && candRect.Intersects(_pinStrip.GetGlobalRect()));
            if (hitsMm && mmAvoidBottom + sz.Y <= maxBottom)
                py = mmAvoidBottom;
            _quickUnitPopup.Position = new Vector2(px, py);
            _hudLayer?.MoveChild(_radialOverlay, _hudLayer.GetChildCount() - 1);
            _radialOverlay.Visible = true;
        }

        public bool HasQuickPopupDockOverlapForJudge()
        {
            if (_radialOverlay == null || !_radialOverlay.IsVisibleInTree() || _quickUnitPopup == null || !_quickUnitPopup.IsVisibleInTree() || _contextPanel == null || !_contextPanel.IsVisibleInTree())
                return false;
            return _quickUnitPopup.GetGlobalRect().Intersects(_contextPanel.GetGlobalRect());
        }

        public bool IsQuickPopupVisibleForJudge() =>
            _radialOverlay != null && _radialOverlay.IsVisibleInTree() && _quickUnitPopup != null && _quickUnitPopup.IsVisibleInTree();

        public bool IsRadialWheelVisibleForJudge() =>
            _radialOverlay != null && _radialOverlay.IsVisibleInTree() && _radialMenuHost != null && _radialMenuHost.Visible;

        public void ShowUnitQuickMenu(Vector2 screenPos, UnitEntity u)
        {
            if (_quickUnitPopup == null || _quickUnitGrid == null || _quickUnitTitle == null || _world == null) return;
            foreach (Node ch in _quickUnitGrid.GetChildren()) { _quickUnitGrid.RemoveChild(ch); ch.QueueFree(); }
            bool multiCombatSelected = u.IsCombatUnit && !u.IsWorker && _selectedUnitIds.Count > 1;
            _quickUnitTitle.Text = multiCombatSelected
                ? $"WARBAND (×{_selectedUnitIds.Count})"
                : (u.IsHero
                    ? $"{u.Name.ToUpperInvariant()} • LV.{u.HeroLevel} {u.Spec.Name.ToUpperInvariant()}"
                    : (string.Equals(u.DisplayName, u.Spec.Name, StringComparison.OrdinalIgnoreCase)
                        ? $"{u.DisplayName.ToUpperInvariant()} • {GameCatalog.GetUnitClassBadge(u.Type).ToUpperInvariant()}"
                        : $"{u.DisplayName.ToUpperInvariant()} • {u.Spec.Name.ToUpperInvariant()}"));

            AddQuickPopupTile("Move", SpriteVault.IconCmdMove, new Color(0.32f, 0.80f, 0.68f), () => OnBeginMoveUnit?.Invoke(u.Id), tooltip: "Move unit or warband to a target point [M].");
            if (u.IsWorker)
            {
                AddQuickPopupTile("Timber", SpriteVault.IconTimber, new Color(0.46f, 0.82f, 0.48f), () => OnSetWorkerDuty?.Invoke(u.Id, WorkerDuty.GatherTimber), tooltip: "Assign worker to harvest nearby Timber forests.");
                AddQuickPopupTile("Ore", SpriteVault.IconOre, new Color(0.94f, 0.76f, 0.30f), () => OnSetWorkerDuty?.Invoke(u.Id, WorkerDuty.MineOre), tooltip: "Assign worker to mine nearby Ore veins.");
                AddQuickPopupTile("Build", SpriteVault.IconDutyBuild, new Color(0.48f, 0.74f, 0.96f), () => OnSetWorkerDuty?.Invoke(u.Id, WorkerDuty.BuildAndRepair), tooltip: "Assign worker to construct and repair friendly buildings.");
                if (u.AssignedDuty != WorkerDuty.Auto)
                    AddQuickPopupTile("Auto", SpriteVault.IconCmdEvolve, new Color(0.62f, 0.58f, 0.78f), () => OnSetWorkerDuty?.Invoke(u.Id, WorkerDuty.Auto), tooltip: "Return worker to automatic DUTY roster balancing.");
            }
            else if (u.IsCombatUnit)
            {
                AddQuickPopupTile("A-Move", SpriteVault.IconCmdAttack, new Color(0.92f, 0.42f, 0.30f), () => { if (multiCombatSelected) OnGroupAttackMove?.Invoke(); else OnBeginAttackMoveUnit?.Invoke(u.Id); }, tooltip: "Attack-Move toward destination, engaging all enemies along the way [V].");
                AddQuickPopupTile("Defend", SpriteVault.IconCmdHold, new Color(0.46f, 0.68f, 0.90f), () => { if (multiCombatSelected) OnGroupHold?.Invoke(); else OnHoldUnit?.Invoke(u.Id); }, tooltip: "Hold Position [F8]: stand ground and fight enemies in range without chasing.");
                AddQuickPopupTile("Patrol", SpriteVault.IconCmdHunt, new Color(0.36f, 0.78f, 0.98f), () => OnBeginPatrolUnit?.Invoke(u.Id), tooltip: "Patrol back and forth between current location and target point [L].");
                AddQuickPopupTile("Stop", SpriteVault.IconCmdLeave, new Color(0.76f, 0.40f, 0.40f), () => { if (multiCombatSelected) OnGroupStop?.Invoke(); else OnStopUnit?.Invoke(u.Id); }, tooltip: "Cancel current orders and stand ready [Backspace].");
            }
            if (u.CanAttackGround)
                AddQuickPopupTile("Bombard", SpriteVault.IconCmdAttack, new Color(1.0f, 0.62f, 0.20f), () => OnBeginBombardUnit?.Invoke(u.Id), tooltip: "Attack-Ground Bombardment: shell target terrain area even through fog.");
            if (u.Type == UnitType.SporeLurker)
                AddQuickPopupTile(u.IsBurrowed ? "Rise" : "Burrow", SpriteVault.IconCmdHold, new Color(0.66f, 0.42f, 0.94f), () => OnToggleBurrow?.Invoke(u.Id), tooltip: "Toggle Burrow [B]: stealth ambush, +35% DMG, +30% range & rapid bio-regen.");
            if (u.CanHeal)
                AddQuickPopupTile(u.AutoCastEnabled ? "Heal: ON" : "Heal: OFF", SpriteVault.IconStatMagic, u.AutoCastEnabled ? new Color(0.30f, 0.86f, 0.56f) : new Color(0.46f, 0.46f, 0.52f), () => OnToggleAutoCast?.Invoke(u.Id), tooltip: "Toggle automatic healing & support spell casting.");
            if (u.IsHero)
            {
                bool hsReady = u.HeroSkillCooldown <= 0.1f;
                string hsName = GameCatalog.GetHeroSkillName(u.HeroLineage);
                string hsShort = GameCatalog.GetHeroSkillShortLabel(u.HeroLineage);
                string hsLbl = hsReady ? hsShort : $"{(hsShort.Length > 4 ? hsShort.Substring(0, 4) : hsShort)} {(int)MathF.Ceiling(u.HeroSkillCooldown)}s";
                AddQuickPopupTile(hsLbl, SpriteVault.IconStatMagic, hsReady ? new Color(0.44f, 0.74f, 0.98f) : new Color(0.46f, 0.46f, 0.52f), () => OnCastHeroSkill?.Invoke(u.Id), dimmed: !hsReady, tooltip: $"{hsName} [Q] — {GameCatalog.GetUnitMagicSummary(u)}");
                if (u.HeroLevel >= 6)
                {
                    bool huReady = u.HeroUltCooldown <= 0.1f;
                    string huName = GameCatalog.GetHeroUltName(u.HeroLineage);
                    string huShort = GameCatalog.GetHeroUltShortLabel(u.HeroLineage);
                    string huLbl = huReady ? huShort : $"{(huShort.Length > 4 ? huShort.Substring(0, 4) : huShort)} {(int)MathF.Ceiling(u.HeroUltCooldown)}s";
                    AddQuickPopupTile(huLbl, SpriteVault.IconRelicCrown, huReady ? new Color(0.98f, 0.68f, 0.28f) : new Color(0.46f, 0.46f, 0.52f), () => OnCastHeroUlt?.Invoke(u.Id), dimmed: !huReady, tooltip: $"{huName} [E] — Ultimate — {GameCatalog.GetUnitMagicSummary(u)}");
                }
                if (u.HeroLevel >= 3 && u.TalentTier1 == HeroTalent.None)
                {
                    AddQuickPopupTile("Lv3:Might", SpriteVault.IconUpgWeapon, new Color(0.86f, 0.46f, 0.24f), () => OnChooseHeroTalent?.Invoke(u.Id, HeroTalent.VanguardMight), tooltip: GameCatalog.GetTalentTooltip(HeroTalent.VanguardMight));
                    AddQuickPopupTile("Lv3:Swift", SpriteVault.IconCmdMove, new Color(0.34f, 0.78f, 0.94f), () => OnChooseHeroTalent?.Invoke(u.Id, HeroTalent.ArcaneSwiftness), tooltip: GameCatalog.GetTalentTooltip(HeroTalent.ArcaneSwiftness));
                }
                if (u.HeroLevel >= 6 && u.TalentTier2 == HeroTalent.None)
                {
                    AddQuickPopupTile("Lv6:Titan", SpriteVault.IconStatArmor, new Color(0.46f, 0.78f, 0.42f), () => OnChooseHeroTalent?.Invoke(u.Id, HeroTalent.TitanResilience), tooltip: GameCatalog.GetTalentTooltip(HeroTalent.TitanResilience));
                    AddQuickPopupTile("Lv6:Aura", SpriteVault.IconCmdCrown, new Color(0.96f, 0.74f, 0.26f), () => OnChooseHeroTalent?.Invoke(u.Id, HeroTalent.WarcallerAura), tooltip: GameCatalog.GetTalentTooltip(HeroTalent.WarcallerAura));
                }
                for (int ci = 0; ci < u.Consumables.Count && ci < GameCatalog.MaxConsumablesPerHero; ci++)
                {
                    int slot = ci;
                    var ck = u.Consumables[ci];
                    Color cCol = ck == HeroConsumableKind.HealingSalve ? new Color(0.24f, 0.86f, 0.48f)
                        : (ck == HeroConsumableKind.TownPortal ? new Color(0.34f, 0.72f, 0.98f) : new Color(0.96f, 0.78f, 0.30f));
                    AddQuickPopupTile(GameCatalog.GetConsumableShort(ck), SpriteVault.ForConsumable(ck), cCol, () => OnUseHeroConsumable?.Invoke(u.Id, slot), tooltip: $"{GameCatalog.GetConsumableName(ck)}: {GameCatalog.GetConsumableSummary(ck)}");
                }
            }
            if (!u.IsHero || u.IsCommander)
            {
                if (GameCatalog.HasSpecialSkill1(u))
                {
                    bool r1 = u.SpecialSkill1Cooldown <= 0.1f;
                    string n1 = GameCatalog.GetSpecialSkill1Name(u);
                    string lbl1 = r1 ? n1 : $"{(n1.Length > 4 ? n1.Substring(0, 4) : n1)} {(int)MathF.Ceiling(u.SpecialSkill1Cooldown)}s";
                    Color c1 = u.IsCommander ? new Color(0.96f, 0.72f, 0.24f) : (u.Type == UnitType.Acolyte ? new Color(0.98f, 0.54f, 0.22f) : new Color(0.46f, 0.74f, 0.98f));
                    AddQuickPopupTile(lbl1, SpriteVault.IconStatMagic, r1 ? c1 : new Color(0.46f, 0.46f, 0.52f), () => OnCastUnitSpecial1?.Invoke(u.Id), dimmed: !r1, tooltip: GameCatalog.GetSpecialSkill1Tooltip(u));
                }
                if (GameCatalog.HasSpecialSkill2(u))
                {
                    bool r2 = u.SpecialSkill2Cooldown <= 0.1f;
                    string n2 = GameCatalog.GetSpecialSkill2Name(u);
                    string lbl2 = r2 ? n2 : $"{(n2.Length > 4 ? n2.Substring(0, 4) : n2)} {(int)MathF.Ceiling(u.SpecialSkill2Cooldown)}s";
                    Color c2 = u.IsCommander ? new Color(0.92f, 0.52f, 0.28f) : new Color(0.42f, 0.86f, 0.96f);
                    AddQuickPopupTile(lbl2, u.IsCommander ? SpriteVault.IconRelicCrown : SpriteVault.IconStatArmor, r2 ? c2 : new Color(0.46f, 0.46f, 0.52f), () => OnCastUnitSpecial2?.Invoke(u.Id), dimmed: !r2, tooltip: GameCatalog.GetSpecialSkill2Tooltip(u));
                }
            }
            if (u.Type == UnitType.BroodQueen)
            {
                bool rc = u.CreepNodeCooldown <= 0.1f;
                string clbl = rc ? "Creep" : $"Node {(int)MathF.Ceiling(u.CreepNodeCooldown)}s";
                AddQuickPopupTile(clbl, SpriteVault.PropBioCreepNode ?? SpriteVault.IconStatMagic, rc ? new Color(0.72f, 0.30f, 0.94f) : new Color(0.46f, 0.40f, 0.52f), () => OnPlantCreepNode?.Invoke(u.Id), dimmed: !rc, tooltip: "Plant Bio-Creep Node [Alt+C] (22s CD): extends Xeno Creep aura (+18% spd, +2 HP/s) & grants fog vision.");
            }

            BuildingType ascBt = _world.GetFaction(LocalFaction).Race == RaceId.XenoHive ? BuildingType.Overhive : BuildingType.AltarOfLords;
            if (multiCombatSelected)
            {
                var qSquads = _world.GetFactionSquads(LocalFaction);
                if (qSquads.Count < 4)
                    AddQuickPopupTile("New Co.", SpriteVault.IconCmdCrown, new Color(0.94f, 0.76f, 0.32f), () => OnFormCompanyFromSelection?.Invoke(), tooltip: "Create a new Group (Company) from selected troops");
                int addedTargets = 0;
                for (int si = 0; si < qSquads.Count && addedTargets < 4; si++)
                {
                    var sq = qSquads[si];
                    if (sq.MemberIds.Count >= GameCatalog.MaxSquadMembers) continue;
                    int sqIdCap = sq.Id;
                    Color sc = WorldRenderer.GetSquadColor(sq.ColorIndex, _colorblindMode);
                    AddQuickPopupTile($"->Co.{si + 1}", SpriteVault.IconCmdAssign, sc.Darkened(0.16f), () => OnAssignSelectionToSquad?.Invoke(sqIdCap), tooltip: $"Assign selected troops into {sq.Name}");
                    addedTargets++;
                }
                bool anySelInSquad = false;
                for (int wi = 0; wi < _selectedUnitIds.Count; wi++)
                {
                    var wu = _world.GetUnit(_selectedUnitIds[wi]);
                    if (wu != null && wu.IsAlive && !wu.IsLieutenant && wu.SquadId >= 0) { anySelInSquad = true; break; }
                }
                if (anySelInSquad)
                    AddQuickPopupTile("Split", SpriteVault.IconCmdLeave, new Color(0.76f, 0.46f, 0.38f), () => OnSplitSelectionFromCompanies?.Invoke(), tooltip: "Detach selected troops from their Companies");
                AddQuickPopupTile("Formation", SpriteVault.IconCmdRally, new Color(0.46f, 0.80f, 0.94f), () => OnGroupCycleFormation?.Invoke(), tooltip: $"{GameCatalog.GetFormationTooltip(GroupFormation)} [O]");
            }
            else if ((u.IsLieutenant || u.IsCommander) && u.SquadId >= 0)
            {
                int gSqId = u.SquadId;
                var offSq = _world.GetSquad(gSqId);
                AddQuickPopupTile("Select Co.", SpriteVault.IconCmdCrown, new Color(0.44f, 0.72f, 0.96f), () => OnSelectSquad?.Invoke(gSqId), tooltip: "Select entire Company");
                AddQuickPopupTile("Gather", SpriteVault.IconCmdAssign, new Color(0.36f, 0.84f, 0.60f), () => OnGatherToSquad?.Invoke(gSqId), tooltip: "Pull nearby free combat units into this Company");
                if (offSq != null)
                    AddQuickPopupTile(GameCatalog.GetFormationName(offSq.Formation), SpriteVault.IconCmdRally, new Color(0.46f, 0.80f, 0.94f), () => OnCycleSquadFormation?.Invoke(gSqId), tooltip: $"{GameCatalog.GetFormationTooltip(offSq.Formation)} [O]");
                if (offSq != null && offSq.MemberIds.Count >= 2 && _world.GetFactionSquads(LocalFaction).Count < 4)
                    AddQuickPopupTile("Split 1/2", SpriteVault.IconCmdLeave, new Color(0.84f, 0.56f, 0.32f), () => OnSplitSquadHalf?.Invoke(gSqId), tooltip: "Split half of this Company into a new Company");
            }
            else if (u.IsCombatUnit && !u.IsWorker && !u.IsLieutenant && u.SquadId >= 0)
            {
                int curSqId = u.SquadId;
                AddQuickPopupTile("Leave Co.", SpriteVault.IconCmdLeave, new Color(0.76f, 0.46f, 0.38f), () =>
                {
                    if (_selectedUnitIds.Count > 1) OnSplitSelectionFromCompanies?.Invoke();
                    else OnLeaveSquad?.Invoke(u.Id);
                }, tooltip: "Remove from current Company");
                AddQuickPopupTile("Select Co.", SpriteVault.IconCmdCrown, new Color(0.44f, 0.72f, 0.96f), () => OnSelectSquad?.Invoke(curSqId), tooltip: "Select entire Company");
            }
            else if (u.IsCombatUnit && !u.IsWorker && !u.IsLieutenant && u.SquadId < 0)
            {
                var qSquads = _world.GetFactionSquads(LocalFaction);
                if (qSquads.Count < 4)
                    AddQuickPopupTile("New Co.", SpriteVault.IconCmdCrown, new Color(0.94f, 0.76f, 0.32f), () => OnFormCompanyFromSelection?.Invoke(), tooltip: "Create a new Group (Company) from selected troops");
                int addedTargets = 0;
                for (int si = 0; si < qSquads.Count && addedTargets < 3; si++)
                {
                    var sq = qSquads[si];
                    if (sq.MemberIds.Count >= GameCatalog.MaxSquadMembers) continue;
                    int sqIdCap = sq.Id;
                    Color sc = WorldRenderer.GetSquadColor(sq.ColorIndex, _colorblindMode);
                    AddQuickPopupTile($"->Co.{si + 1}", SpriteVault.IconCmdAssign, sc.Darkened(0.16f), () =>
                    {
                        if (_selectedUnitIds.Count > 1) OnAssignSelectionToSquad?.Invoke(sqIdCap);
                        else OnAssignUnitToSquad?.Invoke(u.Id, sqIdCap);
                    }, tooltip: $"Add to Group {si + 1} ({sq.Name})");
                    addedTargets++;
                }
            }
            RaceId qRace = _world.GetFaction(LocalFaction).Race;
            bool hasAscBld = _world.GetBuildingOfType(LocalFaction, ascBt, true) != null
                && (qRace != RaceId.XenoHive || _world.GetFaction(LocalFaction).KeepTier >= 2);
            int qHeroCnt = _world.CountTotalHeroes(LocalFaction);
            bool canAscendMore = hasAscBld && qHeroCnt < GameCatalog.MaxHeroesPerPlayer;
            if (u.CanAscendToHero && canAscendMore)
                AddQuickPopupTile("Hero", SpriteVault.IconRelicCrown, new Color(0.98f, 0.84f, 0.36f), () => OnAscendHero?.Invoke(u.Id), 0, GameCatalog.HeroAscendCostOre, tooltip: $"Ascend veteran to {UnitEntity.FormatHeroLineage(GameCatalog.LineageForUnit(u.Type))} Hero ({GameCatalog.HeroAscendCostOre} Ore)");
            else if (u.IsHeroAscendCandidate && !u.IsMilitia && !multiCombatSelected && qHeroCnt < GameCatalog.MaxHeroesPerPlayer)
            {
                string hintLbl = !hasAscBld ? (qRace == RaceId.XenoHive ? "Need Lair" : "Need Altar") : "Need T2+";
                string hintTip = !hasAscBld
                    ? (qRace == RaceId.XenoHive ? "Upgrade Overhive to Tier 2 (Lair) to ascend Heroes." : "Build an Altar of Lords to ascend T2+ warriors into Heroes.")
                    : "Cross-train or evolve this unit to Tier 2+ before ascending to Hero.";
                AddQuickPopupTile(hintLbl, SpriteVault.IconRelicCrown, new Color(0.46f, 0.44f, 0.48f), () => ShowToast(hintTip, new Color(1f, 0.78f, 0.38f)), dimmed: true, tooltip: hintTip);
            }

            int cnt = _quickUnitGrid.GetChildCount();
            float qVpW = MathF.Max(260f, GetViewport().GetVisibleRect().Size.X);
            int maxCols = IsPortraitPhoneLayout ? 4 : Math.Clamp((int)MathF.Floor((qVpW - 36f) / 72f), 2, IsLargeTouchActionMode ? 5 : 6);
            _quickUnitGrid.Columns = Math.Max(1, Math.Min(cnt, maxCols));
            PositionQuickPopupNextTo(screenPos);
        }

        public bool ShowBuildingQuickMenu(Vector2 screenPos, BuildingEntity b)
        {
            if (_quickUnitPopup == null || _quickUnitGrid == null || _quickUnitTitle == null || _world == null) return false;
            if (!b.IsAlive || !b.IsConstructed || b.Faction != LocalFaction) return false;
            foreach (Node ch in _quickUnitGrid.GetChildren()) { _quickUnitGrid.RemoveChild(ch); ch.QueueFree(); }
            _quickUnitTitle.Text = b.Type == BuildingType.Keep || b.Type == BuildingType.Overhive
                ? GameCatalog.GetKeepTierName(_world.GetFaction(b.Faction).KeepTier, _world.GetFaction(b.Faction).Race).ToUpperInvariant()
                : (b.TowerMode != TowerUpgradeMode.None ? GameCatalog.GetTowerUpgradeName(b.TowerMode).ToUpperInvariant() : b.Spec.ShortName.ToUpperInvariant());

            if (b.TowerMode == TowerUpgradeMode.None && b.PendingTowerUpgrade == TowerUpgradeMode.None)
            {
                var tModes = GameCatalog.GetTowerUpgradeModes(b.Type);
                for (int ti = 0; ti < tModes.Length; ti++)
                {
                    var mode = tModes[ti];
                    var (tt, to) = GameCatalog.GetTowerUpgradeCost(mode);
                    string mLbl = mode switch
                    {
                        TowerUpgradeMode.ArcaneFrost => "Frost",
                        TowerUpgradeMode.HeavyCannon => "Cannon",
                        TowerUpgradeMode.VenomAcid => "Venom",
                        TowerUpgradeMode.BioPlasma => "Plasma",
                        _ => mode.ToString()
                    };
                    Color mCol = mode switch
                    {
                        TowerUpgradeMode.ArcaneFrost => new Color(0.32f, 0.72f, 0.96f),
                        TowerUpgradeMode.HeavyCannon => new Color(0.86f, 0.56f, 0.24f),
                        TowerUpgradeMode.VenomAcid => new Color(0.42f, 0.88f, 0.26f),
                        _ => new Color(0.34f, 0.92f, 0.62f)
                    };
                    int bId = b.Id;
                    TowerUpgradeMode mCap = mode;
                    AddQuickPopupTile(mLbl, mode == TowerUpgradeMode.HeavyCannon ? SpriteVault.IconUpgWeapon : SpriteVault.IconUpgArcane, mCol, () => OnUpgradeTower?.Invoke(bId, mCap), tt, to, tooltip: GameCatalog.GetTowerUpgradeTooltip(mode));
                }
            }
            var pfK = _world.GetFaction(LocalFaction);
            if (b.Type == BuildingType.Keep)
            {
                bool bellReady = pfK.CallToArmsCooldown <= 0.1f;
                bool popFull = pfK.PopFree <= 0;
                AddQuickPopupTile("Peasant", SpriteVault.UnitPeasant, new Color(0.48f, 0.78f, 0.52f), () => OnQueuePeasant?.Invoke(), GameCatalog.Peasant.TrainCostTimber, GameCatalog.Peasant.TrainCostOre, popFull, popFull ? $"Population Full — build a Hovel (+{GameCatalog.Hovel.PopBonus} Pop)" : "Train Peasant (+1 Pop)");
                string bellCdStr = pfK.Doctrine == CommanderDoctrine.IronVanguard ? "56s" : "75s";
                AddQuickPopupTile(bellReady ? "Bell" : $"Bell {(int)MathF.Ceiling(pfK.CallToArmsCooldown)}s", SpriteVault.IconCmdMilitiaBell ?? SpriteVault.IconCmdCrown, bellReady ? new Color(0.96f, 0.74f, 0.24f) : new Color(0.48f, 0.46f, 0.40f), () => OnCallToArms?.Invoke(), dimmed: !bellReady, tooltip: $"Call to Arms [Alt+B] ({bellCdStr} CD): arms nearby Peasants as Militia (+40 HP, +2 Armor) for 35s.");
                AddQuickPopupTile("Repair", SpriteVault.IconDutyBuild, new Color(0.46f, 0.76f, 0.96f), () => OnRepairAll?.Invoke(), tooltip: "Repair All [Alt+R]: dispatch up to 2 nearest Peasants to repair your most damaged structure.");
                int kMaxTier = _world.ActiveMissionId > 0 ? _world.ActiveMaxKeepTier : 3;
                if (pfK.KeepTier < kMaxTier && !_world.HasUpgradeInProgress(LocalFaction, UpgradeKind.KeepTierUpgrade) && _world.IsUpgradeUnlockedInCampaign(LocalFaction, UpgradeKind.KeepTierUpgrade))
                {
                    var (kt, ko) = GameCatalog.GetUpgradeCost(UpgradeKind.KeepTierUpgrade, pfK.KeepTier - 1);
                    AddQuickPopupTile(pfK.KeepTier == 1 ? "Keep T2" : "Citadel", SpriteVault.IconUpgKeepTier ?? SpriteVault.IconCmdCrown, new Color(0.96f, 0.78f, 0.26f), () => OnResearchUpgrade?.Invoke(UpgradeKind.KeepTierUpgrade), kt, ko, tooltip: GameCatalog.GetUpgradeTooltip(UpgradeKind.KeepTierUpgrade, pfK.KeepTier - 1, RaceId.IronCrown));
                }
            }
            else if (b.Type == BuildingType.Overhive)
            {
                bool popFull = pfK.PopFree <= 0;
                AddQuickPopupTile("Drone", SpriteVault.ForUnitType(UnitType.Drone), new Color(0.42f, 0.82f, 0.54f), () => OnQueueXenoUnit?.Invoke(UnitType.Drone), GameCatalog.Drone.TrainCostTimber, GameCatalog.Drone.TrainCostOre, popFull, popFull ? $"Population Full — morph a Brood Pit (+{GameCatalog.BroodPit.PopBonus} Pop)" : "Spawn Drone (+1 Pop)");
                if (pfK.KeepTier >= 2 && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Cerebrate))
                    AddQuickPopupTile("Synapse", SpriteVault.ForUnitType(UnitType.Cerebrate), new Color(0.84f, 0.36f, 0.94f), () => OnQueueXenoUnit?.Invoke(UnitType.Cerebrate), GameCatalog.Cerebrate.TrainCostTimber, GameCatalog.Cerebrate.TrainCostOre, popFull, popFull ? $"Population Full — morph a Brood Pit (+{GameCatalog.BroodPit.PopBonus} Pop)" : GameCatalog.GetUnitTooltip(UnitType.Cerebrate));
                int xMaxTier = _world.ActiveMissionId > 0 ? _world.ActiveMaxKeepTier : 3;
                if (pfK.KeepTier < xMaxTier && !_world.HasUpgradeInProgress(LocalFaction, UpgradeKind.KeepTierUpgrade) && _world.IsUpgradeUnlockedInCampaign(LocalFaction, UpgradeKind.KeepTierUpgrade))
                {
                    var (kt, ko) = GameCatalog.GetUpgradeCost(UpgradeKind.KeepTierUpgrade, pfK.KeepTier - 1);
                    AddQuickPopupTile(pfK.KeepTier == 1 ? "Lair" : "Apex Hive", SpriteVault.IconUpgKeepTier ?? SpriteVault.IconCmdCrown, new Color(0.82f, 0.36f, 0.96f), () => OnResearchUpgrade?.Invoke(UpgradeKind.KeepTierUpgrade), kt, ko, tooltip: GameCatalog.GetUpgradeTooltip(UpgradeKind.KeepTierUpgrade, pfK.KeepTier - 1, RaceId.XenoHive));
                }
                if (pfK.FallenHeroes.Count > 0 && (pfK.KeepTier >= 2 || _world.IsSurvivalMode) && _world.IsHeroReviveUnlockedInCampaign(LocalFaction))
                {
                    var fh = pfK.FallenHeroes[0];
                    AddQuickPopupTile("Revive", SpriteVault.IconRelicCrown, new Color(0.86f, 0.42f, 0.94f), () => OnReviveHero?.Invoke(0), 0, fh.ReviveCostOre, tooltip: $"Revive fallen Hero {fh.Name} (Lv.{fh.Level})");
                }
            }
            else if (b.Spec.EvolvesTo.HasValue)
            {
                var evType = b.Spec.EvolvesTo.Value;
                var evSpec = GameCatalog.GetUnit(evType);
                var btCap = b.Type;
                int availWorkers = _world.CountAvailableWorkersForDojo(LocalFaction);
                bool noWorker = availWorkers == 0;
                AddQuickPopupTile(evSpec.Name, SpriteVault.ForUnitType(evType), new Color(0.52f, 0.72f, 0.94f), () => OnEvolveByBuildingType?.Invoke(btCap), evSpec.TrainCostTimber, evSpec.TrainCostOre, noWorker, noWorker ? "No idle or surplus Peasant! Train one at the Keep or lower DUTY targets." : $"Evolves 1 idle/surplus Peasant -> {evSpec.Name} (net +0 Pop)");
                if (b.Type == BuildingType.Barracks && pfK.KeepTier >= 2 && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.RoyalGuard))
                {
                    int bIdCap = b.Id;
                    bool popFull = pfK.PopFree <= 0;
                    AddQuickPopupTile("Bulwark", SpriteVault.ForUnitType(UnitType.RoyalGuard), new Color(0.92f, 0.76f, 0.32f), () => OnQueueUnitAtBuilding?.Invoke(bIdCap, UnitType.RoyalGuard), GameCatalog.RoyalGuard.TrainCostTimber, GameCatalog.RoyalGuard.TrainCostOre, popFull, popFull ? $"Population Full — build a Hovel (+{GameCatalog.Hovel.PopBonus} Pop)" : GameCatalog.GetUnitTooltip(UnitType.RoyalGuard));
                }
            }
            else if (b.Type == BuildingType.Blacksmith)
            {
                bool popFull = pfK.PopFree <= 0;
                string pfTip = $"Population Full — build a Hovel (+{GameCatalog.Hovel.PopBonus} Pop)";
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Berserker))
                    AddQuickPopupTile("Ironbreak", SpriteVault.ForUnitType(UnitType.Berserker), new Color(0.84f, 0.44f, 0.34f), () => OnOrderForgeSpecialist?.Invoke(UnitType.Berserker), GameCatalog.Berserker.TrainCostTimber, GameCatalog.Berserker.TrainCostOre, tooltip: GameCatalog.GetUnitTooltip(UnitType.Berserker));
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Crossbowman))
                    AddQuickPopupTile("Arbalest", SpriteVault.ForUnitType(UnitType.Crossbowman), new Color(0.46f, 0.72f, 0.52f), () => OnOrderForgeSpecialist?.Invoke(UnitType.Crossbowman), GameCatalog.Crossbowman.TrainCostTimber, GameCatalog.Crossbowman.TrainCostOre, tooltip: GameCatalog.GetUnitTooltip(UnitType.Crossbowman));
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Warlock))
                    AddQuickPopupTile("Pyromancr", SpriteVault.ForUnitType(UnitType.Warlock), new Color(0.92f, 0.54f, 0.24f), () => OnOrderForgeSpecialist?.Invoke(UnitType.Warlock), GameCatalog.Warlock.TrainCostTimber, GameCatalog.Warlock.TrainCostOre, tooltip: GameCatalog.GetUnitTooltip(UnitType.Warlock));
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Ballista))
                    AddQuickPopupTile("Ballista", SpriteVault.ForUnitType(UnitType.Ballista), new Color(0.76f, 0.56f, 0.34f), () => OnQueueBallista?.Invoke(), GameCatalog.Ballista.TrainCostTimber, GameCatalog.Ballista.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Ballista));
            }
            else if (b.Type == BuildingType.SiegeWorkshop)
            {
                bool popFull = pfK.PopFree <= 0;
                string pfTip = $"Population Full — build a Hovel (+{GameCatalog.Hovel.PopBonus} Pop)";
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Ballista))
                    AddQuickPopupTile("Ballista", SpriteVault.ForUnitType(UnitType.Ballista), new Color(0.76f, 0.56f, 0.34f), () => OnQueueBallista?.Invoke(), GameCatalog.Ballista.TrainCostTimber, GameCatalog.Ballista.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Ballista));
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Sapper))
                    AddQuickPopupTile("Sapper", SpriteVault.ForUnitType(UnitType.Sapper), new Color(0.96f, 0.62f, 0.22f), () => OnQueueSapper?.Invoke(), GameCatalog.Sapper.TrainCostTimber, GameCatalog.Sapper.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Sapper));
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Catapult))
                    AddQuickPopupTile("Trebuchet", SpriteVault.ForUnitType(UnitType.Catapult), new Color(0.88f, 0.48f, 0.26f), () => OnQueueCatapult?.Invoke(), GameCatalog.Catapult.TrainCostTimber, GameCatalog.Catapult.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Catapult));
            }
            else if (b.Type == BuildingType.Stables)
            {
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.KnightRider))
                    AddQuickPopupTile("Sunlance", SpriteVault.ForUnitType(UnitType.KnightRider), new Color(0.46f, 0.68f, 0.94f), () => OnOrderMountCavalry?.Invoke(UnitType.KnightRider), GameCatalog.KnightRider.TrainCostTimber, GameCatalog.KnightRider.TrainCostOre, tooltip: GameCatalog.GetUnitTooltip(UnitType.KnightRider));
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.HorseArcher))
                    AddQuickPopupTile("Windstrider", SpriteVault.ForUnitType(UnitType.HorseArcher), new Color(0.46f, 0.78f, 0.56f), () => OnOrderMountCavalry?.Invoke(UnitType.HorseArcher), GameCatalog.HorseArcher.TrainCostTimber, GameCatalog.HorseArcher.TrainCostOre, tooltip: GameCatalog.GetUnitTooltip(UnitType.HorseArcher));
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.PaladinRider))
                    AddQuickPopupTile("Dawnstrdr", SpriteVault.ForUnitType(UnitType.PaladinRider), new Color(0.88f, 0.74f, 0.38f), () => OnOrderMountCavalry?.Invoke(UnitType.PaladinRider), GameCatalog.PaladinRider.TrainCostTimber, GameCatalog.PaladinRider.TrainCostOre, tooltip: GameCatalog.GetUnitTooltip(UnitType.PaladinRider));
                if (pfK.KeepTier >= 2 && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.GryphonRider))
                {
                    bool popFull = pfK.PopFree <= 0;
                    AddQuickPopupTile("Griffin", SpriteVault.ForUnitType(UnitType.GryphonRider), new Color(0.42f, 0.80f, 0.96f), () => OnQueueGryphon?.Invoke(), GameCatalog.GryphonRider.TrainCostTimber, GameCatalog.GryphonRider.TrainCostOre, popFull, popFull ? $"Population Full — build a Hovel (+{GameCatalog.Hovel.PopBonus} Pop)" : GameCatalog.GetUnitTooltip(UnitType.GryphonRider));
                }
            }
            else if (b.Type == BuildingType.DragonRoost)
            {
                bool popFull = pfK.PopFree <= 0;
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Dragon))
                    AddQuickPopupTile("Emberwyrm", SpriteVault.ForUnitType(UnitType.Dragon), new Color(0.94f, 0.44f, 0.24f), () => OnQueueDragon?.Invoke(), GameCatalog.Dragon.TrainCostTimber, GameCatalog.Dragon.TrainCostOre, popFull, popFull ? $"Population Full — build a Hovel (+{GameCatalog.Hovel.PopBonus} Pop)" : GameCatalog.GetUnitTooltip(UnitType.Dragon));
            }
            else if (b.Type == BuildingType.SpawningPool)
            {
                bool popFull = pfK.PopFree <= 0;
                string pfTip = $"Population Full — morph a Brood Pit (+{GameCatalog.BroodPit.PopBonus} Pop)";
                AddQuickPopupTile("Scytheling", SpriteVault.ForUnitType(UnitType.Scytheling), new Color(0.68f, 0.38f, 0.84f), () => OnQueueXenoUnit?.Invoke(UnitType.Scytheling), GameCatalog.Scytheling.TrainCostTimber, GameCatalog.Scytheling.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Scytheling));
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.BileBomber))
                    AddQuickPopupTile("Bile Bomb", SpriteVault.ForUnitType(UnitType.BileBomber), new Color(0.56f, 0.94f, 0.22f), () => OnQueueXenoUnit?.Invoke(UnitType.BileBomber), GameCatalog.BileBomber.TrainCostTimber, GameCatalog.BileBomber.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.BileBomber));
                if (pfK.KeepTier >= 2)
                {
                    if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Ravager))
                        AddQuickPopupTile("Ravager", SpriteVault.ForUnitType(UnitType.Ravager), new Color(0.84f, 0.32f, 0.42f), () => OnQueueXenoUnit?.Invoke(UnitType.Ravager), GameCatalog.Ravager.TrainCostTimber, GameCatalog.Ravager.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Ravager));
                    if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.VoidStinger))
                        AddQuickPopupTile("V.Stinger", SpriteVault.ForUnitType(UnitType.VoidStinger), new Color(0.58f, 0.28f, 0.94f), () => OnQueueXenoUnit?.Invoke(UnitType.VoidStinger), GameCatalog.VoidStinger.TrainCostTimber, GameCatalog.VoidStinger.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.VoidStinger));
                }
            }
            else if (b.Type == BuildingType.SporeNest)
            {
                bool popFull = pfK.PopFree <= 0;
                string pfTip = $"Population Full — morph a Brood Pit (+{GameCatalog.BroodPit.PopBonus} Pop)";
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.AcidSpitter))
                    AddQuickPopupTile("Spitter", SpriteVault.ForUnitType(UnitType.AcidSpitter), new Color(0.46f, 0.88f, 0.28f), () => OnQueueXenoUnit?.Invoke(UnitType.AcidSpitter), GameCatalog.AcidSpitter.TrainCostTimber, GameCatalog.AcidSpitter.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.AcidSpitter));
                if (pfK.KeepTier >= 2 && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.SporeLurker))
                    AddQuickPopupTile("Lurker", SpriteVault.ForUnitType(UnitType.SporeLurker), new Color(0.72f, 0.34f, 0.86f), () => OnQueueXenoUnit?.Invoke(UnitType.SporeLurker), GameCatalog.SporeLurker.TrainCostTimber, GameCatalog.SporeLurker.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.SporeLurker));
            }
            else if (b.Type == BuildingType.BioSpire)
            {
                bool popFull = pfK.PopFree <= 0;
                string pfTip = $"Population Full — morph a Brood Pit (+{GameCatalog.BroodPit.PopBonus} Pop)";
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Mutalisk))
                    AddQuickPopupTile("Vesperwing", SpriteVault.ForUnitType(UnitType.Mutalisk), new Color(0.64f, 0.36f, 0.92f), () => OnQueueXenoUnit?.Invoke(UnitType.Mutalisk), GameCatalog.Mutalisk.TrainCostTimber, GameCatalog.Mutalisk.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Mutalisk));
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.VoidStinger))
                    AddQuickPopupTile("V.Stinger", SpriteVault.ForUnitType(UnitType.VoidStinger), new Color(0.58f, 0.28f, 0.94f), () => OnQueueXenoUnit?.Invoke(UnitType.VoidStinger), GameCatalog.VoidStinger.TrainCostTimber, GameCatalog.VoidStinger.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.VoidStinger));
            }
            else if (b.Type == BuildingType.AbyssalDen)
            {
                bool popFull = pfK.PopFree <= 0;
                string pfTip = $"Population Full — morph a Brood Pit (+{GameCatalog.BroodPit.PopBonus} Pop)";
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.BroodQueen))
                    AddQuickPopupTile("Queen", SpriteVault.ForUnitType(UnitType.BroodQueen), new Color(0.42f, 0.88f, 0.44f), () => OnQueueXenoUnit?.Invoke(UnitType.BroodQueen), GameCatalog.BroodQueen.TrainCostTimber, GameCatalog.BroodQueen.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.BroodQueen));
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Broodlord))
                    AddQuickPopupTile("Broodlord", SpriteVault.ForUnitType(UnitType.Broodlord), new Color(0.62f, 0.92f, 0.28f), () => OnQueueXenoUnit?.Invoke(UnitType.Broodlord), GameCatalog.Broodlord.TrainCostTimber, GameCatalog.Broodlord.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Broodlord));
                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.HiveLeviathan))
                    AddQuickPopupTile("Leviathan", SpriteVault.ForUnitType(UnitType.HiveLeviathan), new Color(0.86f, 0.34f, 0.28f), () => OnQueueXenoUnit?.Invoke(UnitType.HiveLeviathan), GameCatalog.HiveLeviathan.TrainCostTimber, GameCatalog.HiveLeviathan.TrainCostOre, popFull, popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.HiveLeviathan));
            }
            void AddQuickUpgradeTile(UpgradeKind uk, string shortLbl, Color accent)
            {
                int curLvl = pfK.GetUpgradeLevel(uk);
                if (curLvl >= GameCatalog.GetMaxUpgradeLevel(uk) || !_world.IsUpgradeUnlockedInCampaign(LocalFaction, uk)) return;
                bool inProg = _world.HasUpgradeInProgress(LocalFaction, uk);
                var (ut, uo) = GameCatalog.GetUpgradeCost(uk, curLvl);
                AddQuickPopupTile(inProg ? $"{shortLbl}..." : shortLbl, SpriteVault.ForUpgrade(uk), accent, () => OnResearchUpgrade?.Invoke(uk), inProg ? 0 : ut, inProg ? 0 : uo, dimmed: inProg, tooltip: inProg ? $"{GameCatalog.GetUpgradeShortName(uk, pfK.Race)} researching..." : GameCatalog.GetUpgradeTooltip(uk, curLvl, pfK.Race));
            }
            switch (b.Type)
            {
                case BuildingType.Barracks:
                    AddQuickUpgradeTile(UpgradeKind.BattleTactics, "Drums", new Color(0.94f, 0.66f, 0.28f));
                    break;
                case BuildingType.Blacksmith:
                    AddQuickUpgradeTile(UpgradeKind.Weapons, "Weapons", new Color(0.86f, 0.44f, 0.32f));
                    AddQuickUpgradeTile(UpgradeKind.Armor, "Armor", new Color(0.46f, 0.74f, 0.94f));
                    AddQuickUpgradeTile(UpgradeKind.SiegeEngineering, "Siege", new Color(0.88f, 0.62f, 0.30f));
                    break;
                case BuildingType.ArcaneSanctum:
                    AddQuickUpgradeTile(UpgradeKind.ArcaneMastery, "Arcane", new Color(0.62f, 0.48f, 0.96f));
                    break;
                case BuildingType.Stables:
                    AddQuickUpgradeTile(UpgradeKind.WarBarding, "Barding", new Color(0.56f, 0.78f, 0.96f));
                    break;
                case BuildingType.DragonRoost:
                    AddQuickUpgradeTile(UpgradeKind.DragonfireScale, "Scales", new Color(0.96f, 0.48f, 0.24f));
                    break;
                case BuildingType.LumberMill:
                    AddQuickUpgradeTile(UpgradeKind.TimberAxes, "Keen Axes", new Color(0.44f, 0.78f, 0.46f));
                    AddQuickUpgradeTile(UpgradeKind.FortifiedMasonry, "Masonry", new Color(0.56f, 0.72f, 0.88f));
                    break;
                case BuildingType.AltarOfLords:
                    if (pfK.FallenHeroes.Count > 0 && _world.IsHeroReviveUnlockedInCampaign(LocalFaction))
                    {
                        var fh = pfK.FallenHeroes[0];
                        AddQuickPopupTile("Revive", SpriteVault.IconRelicCrown, new Color(0.98f, 0.78f, 0.32f), () => OnReviveHero?.Invoke(0), 0, fh.ReviveCostOre, tooltip: $"Revive fallen Hero {fh.Name} (Lv.{fh.Level} {UnitEntity.FormatHeroLineage(fh.Lineage)})");
                    }
                    AddQuickUpgradeTile(UpgradeKind.SacredVigor, "Vigor", new Color(0.86f, 0.68f, 0.96f));
                    break;
                case BuildingType.SpawningPool:
                    AddQuickUpgradeTile(UpgradeKind.BattleTactics, "Adrenal", new Color(0.84f, 0.42f, 0.94f));
                    break;
                case BuildingType.EvoChamber:
                    AddQuickUpgradeTile(UpgradeKind.Weapons, "Claws", new Color(0.68f, 0.34f, 0.88f));
                    AddQuickUpgradeTile(UpgradeKind.Armor, "Carapace", new Color(0.46f, 0.84f, 0.56f));
                    AddQuickUpgradeTile(UpgradeKind.ArcaneMastery, "Acid", new Color(0.52f, 0.94f, 0.34f));
                    AddQuickUpgradeTile(UpgradeKind.FortifiedMasonry, "Chitin", new Color(0.68f, 0.44f, 0.88f));
                    AddQuickUpgradeTile(UpgradeKind.TimberAxes, "Harvest", new Color(0.44f, 0.82f, 0.48f));
                    AddQuickUpgradeTile(UpgradeKind.SiegeEngineering, "Siege", new Color(0.86f, 0.54f, 0.32f));
                    AddQuickUpgradeTile(UpgradeKind.SacredVigor, "Vigor", new Color(0.86f, 0.68f, 0.96f));
                    AddQuickUpgradeTile(UpgradeKind.DragonfireScale, "Wings", new Color(0.76f, 0.44f, 0.96f));
                    break;
            }
            if (b.SupportsRallyPoint)
                AddQuickPopupTile("Rally", SpriteVault.IconCmdRally, new Color(0.92f, 0.74f, 0.30f), () => OnBeginSetRally?.Invoke(b.Id), tooltip: "Set Rally Point: newly trained units march directly to the tapped point or resource.");

            if (_quickUnitGrid.GetChildCount() == 0)
            {
                if (b.Hp < b.MaxHp && !b.Spec.IsOrganic)
                    AddQuickPopupTile("Repair", SpriteVault.IconDutyBuild, new Color(0.46f, 0.76f, 0.96f), () => OnRepairAll?.Invoke(), tooltip: "Send workers to repair damaged buildings.");
                AddQuickPopupTile("Inspect", SpriteVault.IconCmdGuard, new Color(0.46f, 0.64f, 0.86f), () => SetContextCollapsed(false), tooltip: $"Open {b.Spec.Name} details panel.");
            }
            int cnt = _quickUnitGrid.GetChildCount();
            if (cnt == 0) return false;
            float bVpW = MathF.Max(260f, GetViewport().GetVisibleRect().Size.X);
            int maxBCols = Math.Clamp((int)MathF.Floor((bVpW - 36f) / 72f), 2, 5);
            _quickUnitGrid.Columns = Math.Max(1, Math.Min(maxBCols, cnt));
            PositionQuickPopupNextTo(screenPos);
            return true;
        }

        private static void SetButtonLabelText(Button btn, string text)
        {
            if (btn.GetChildCount() > 0 && btn.GetChild(0).GetChildCount() > 0)
            {
                var lbl = btn.GetChild(0).GetChild(0).GetNodeOrNull<Label>("BtnLabel");
                if (lbl != null) { lbl.Text = text; return; }
            }
            btn.Text = text;
        }

        public void SyncTitleConfig(PlayerProfileData profile)
        {
            _lastCampaignProfile = profile;
            _selectedCampDiff = (SkirmishDifficulty)Math.Clamp(profile.CampaignDifficulty, 0, 2);
            SyncMasteryArmory(profile);
            foreach (var kv in _mapBtns)
                ApplyToggleStyle(kv.Value, new Color(0.20f, 0.30f, 0.40f), (int)kv.Key == profile.LastMapPreset);
            foreach (var kv in _diffBtns)
                ApplyToggleStyle(kv.Value, new Color(0.28f, 0.24f, 0.36f), (int)kv.Key == profile.LastDifficulty);
            foreach (var kv in _aiStyleBtns)
                ApplyToggleStyle(kv.Value, new Color(0.22f, 0.28f, 0.38f), kv.Key == profile.LastAiStrategy);
            foreach (var kv in _pRaceBtns)
                ApplyToggleStyle(kv.Value, kv.Key == RaceId.XenoHive ? new Color(0.42f, 0.18f, 0.48f) : new Color(0.22f, 0.36f, 0.54f), (int)kv.Key == profile.LastPlayerRace);
            foreach (var kv in _eRaceBtns)
                ApplyToggleStyle(kv.Value, kv.Key == RaceId.XenoHive ? new Color(0.48f, 0.18f, 0.42f) : new Color(0.32f, 0.28f, 0.44f), (int)kv.Key == profile.LastEnemyRace);
            if (_docRow != null)
            {
                RaceId pr = (RaceId)Math.Clamp(profile.LastPlayerRace, 0, 1);
                var validDocs = GameCatalog.GetDoctrinesForRace(pr);
                foreach (var kv in _docBtns)
                {
                    bool show = Array.IndexOf(validDocs, kv.Key) >= 0;
                    kv.Value.Visible = show;
                    if (show) ApplyToggleStyle(kv.Value, new Color(0.56f, 0.42f, 0.22f), (int)kv.Key == profile.LastDoctrine);
                }
                if (_docDescLbl != null)
                {
                    var curDoc = (CommanderDoctrine)Math.Clamp(profile.LastDoctrine, 0, 4);
                    _docDescLbl.Text = LoreCatalog.GetDoctrineLore(curDoc);
                }
            }
            if (_quickTutPill != null)
            {
                bool done = profile.TutorialCompleted;
                SetIconButtonLabel(_quickTutPill, done ? "TUTORIAL [OK]" : "TUTORIAL");
                ApplyToggleStyle(_quickTutPill, done ? new Color(0.24f, 0.34f, 0.32f) : new Color(0.68f, 0.50f, 0.16f), !done);
            }
            if (_survivalTitleBtn != null)
            {
                string bestW = profile.BestSurvivalWave > 0 ? $" (W{profile.BestSurvivalWave})" : "";
                SetButtonLabelText(_survivalTitleBtn, $"SURVIVAL{bestW}");
            }
            if (_battleSummaryLbl != null)
            {
                string mapName = WorldMap.GetPresetMeta((MapPreset)Math.Clamp(profile.LastMapPreset, 0, WorldMap.PresetCount - 1)).ShortName;
                string diffName = (SkirmishDifficulty)Math.Clamp(profile.LastDifficulty, 0, 2) switch
                {
                    SkirmishDifficulty.Squire => "Squire",
                    SkirmishDifficulty.Forsaken => "Forsaken",
                    _ => "Lord"
                };
                string pRace = profile.LastPlayerRace == (int)RaceId.XenoHive ? "Xeno Hive" : "Iron Crown";
                string eRace = profile.LastEnemyRace == (int)RaceId.XenoHive ? "Xeno Hive" : "Iron Crown";
                string aiName = profile.LastAiStrategy switch
                {
                    (int)AiStrategyStyle.Balanced => "Balanced AI",
                    (int)AiStrategyStyle.Rush => "Rush AI",
                    (int)AiStrategyStyle.EcoExpand => "Eco AI",
                    (int)AiStrategyStyle.TechAirSiege => "Air/Siege AI",
                    (int)AiStrategyStyle.Turtle => "Turtle AI",
                    _ => "Random AI"
                };
                _lastSyncedProfile = profile;
                RefreshBattleSummaryLabel(profile);
            }
            string appVer = ProjectSettings.GetSetting("application/config/version", "1.0.0").AsString();
            string bestSeg = profile.BestWinSeconds >= 1f ? $"  •  Best: {(int)(profile.BestWinSeconds / 60f):00}:{(int)(profile.BestWinSeconds % 60f):00}" : "";
            string survSeg = profile.BestSurvivalWave > 0 ? $"  •  Survival: W{profile.BestSurvivalWave}" : "";
            _profileStatsLbl.Text = profile.MatchesPlayed > 0
                ? $"v{appVer}  •  Wins: {profile.Wins}/{profile.MatchesPlayed}{bestSeg}{survSeg}"
                : $"v{appVer}  •  Wonky Wolf Games  •  Ready for Battle";
            _musicToggleBtn.Text = profile.MusicMuted ? "MUSIC: OFF" : "MUSIC: ON";
            _sfxToggleBtn.Text = profile.SfxMuted ? "SFX: OFF" : "SFX: ON";
            _syncingSliders = true;
            _musicSlider.Value = Math.Clamp(profile.MusicVolume, 0f, 1f) * 100f;
            _sfxSlider.Value = Math.Clamp(profile.SfxVolume, 0f, 1f) * 100f;
            if (_ambSlider != null) _ambSlider.Value = Math.Clamp(profile.AmbienceVolume, 0f, 1f) * 100f;
            if (_voiceSlider != null) _voiceSlider.Value = Math.Clamp(profile.VoiceVolume, 0f, 1f) * 100f;
            int snappedScale = UiScalePolicy.SnapScalePct(profile.HudScalePct);
            if (_uiScaleSlider != null) _uiScaleSlider.Value = snappedScale;
            if (_uiScaleVolLbl != null) _uiScaleVolLbl.Text = _layoutDecision.IsScaleClamped ? $"{snappedScale}% MAX" : $"{snappedScale}%";
            _musicVolLbl.Text = $"{(int)MathF.Round(profile.MusicVolume * 100f)}%";
            _sfxVolLbl.Text = $"{(int)MathF.Round(profile.SfxVolume * 100f)}%";
            if (_ambVolLbl != null) _ambVolLbl.Text = $"{(int)MathF.Round(profile.AmbienceVolume * 100f)}%";
            RefreshVoiceSliderMuteVisual(profile.SfxMuted, profile.SfxVolume, profile.VoiceVolume);
            _syncingSliders = false;
            _uiLayoutOverride = Math.Clamp(profile.UiLayoutOverride, 0, 2);
            UpdateHudModeButtonLabel();
        }

        private void RefreshVoiceSliderMuteVisual(bool sfxMuted, float sfxVol01, float voiceVol01)
        {
            if (_voiceVolLbl == null) return;
            bool sfxBlocksVoices = sfxMuted || sfxVol01 <= 0.001f;
            _voiceVolLbl.Text = sfxBlocksVoices ? "MUTED (SFX)" : $"{(int)MathF.Round(Math.Clamp(voiceVol01, 0f, 1f) * 100f)}%";
            _voiceVolLbl.AddThemeColorOverride("font_color", sfxBlocksVoices ? new Color(1f, 0.56f, 0.44f) : new Color(0.98f, 0.90f, 0.62f));
            if (_voiceSlider != null) _voiceSlider.Modulate = sfxBlocksVoices ? new Color(0.60f, 0.60f, 0.64f, 0.72f) : Colors.White;
        }

        private void OpenTopModal(Control modal, bool preservePauseReturn = true)
        {
            ResetHudTooltipState();
            HideRadialWheel(restoreContext: false);
            SetLassoRect(null);
            if (!preservePauseReturn)
                _modalReturnStack.Clear();
            if (_activeTopModal != null && _activeTopModal != modal)
            {
                if (preservePauseReturn && (_modalReturnStack.Count == 0 || _modalReturnStack.Peek() != _activeTopModal))
                    _modalReturnStack.Push(_activeTopModal);
                _activeTopModal.Visible = false;
            }
            if (preservePauseReturn && _pauseModal != null && _pauseModal.Visible && modal != _pauseModal)
            {
                if (_modalReturnStack.Count == 0 || _modalReturnStack.Peek() != _pauseModal)
                    _modalReturnStack.Push(_pauseModal);
                _pauseModal.Visible = false;
            }
            if (_titleOverlay != null && _titleOverlay.Visible && _titleMenuChrome != null)
                _titleMenuChrome.Visible = false;
            modal.MoveToFront();
            modal.Visible = true;
            _activeTopModal = modal;
            ApplyResponsiveModalsAndTitle();
        }

        private void CloseTopModal(Control? modal = null)
        {
            var m = modal ?? _activeTopModal;
            if (m == null) return;
            if (m == _lanModal)
            {
                _lanChatInput?.ReleaseFocus();
                _lanIpEdit?.ReleaseFocus();
                _lanPortEdit?.ReleaseFocus();
            }
            m.Visible = false;
            if (_activeTopModal == m) _activeTopModal = null;
            if (_activeTopModal == null)
            {
                while (_modalReturnStack.Count > 0)
                {
                    var prev = _modalReturnStack.Pop();
                    if (prev == null || !IsInstanceValid(prev) || prev == m) continue;
                    prev.MoveToFront();
                    prev.Visible = true;
                    if (prev != _pauseModal || _pauseSettingsOnly) _activeTopModal = prev;
                    ApplyResponsiveModalsAndTitle();
                    return;
                }
                if (_titleOverlay != null && _titleOverlay.Visible && _titleMenuChrome != null)
                {
                    _titleMenuChrome.Visible = true;
                }
            }
        }

        public bool HasOpenSubModal => _activeTopModal != null && _activeTopModal.Visible;
        public bool IsLoreCodexVisible => _loreCodexModal != null && _loreCodexModal.Visible;

        public bool TryCloseTopModal()
        {
            if (!HasOpenSubModal) return false;
            if (_activeTopModal == _loreCodexModal)
            {
                OnStopLoreVoice?.Invoke();
                CloseTopModal(_loreCodexModal);
                return true;
            }
            if (_activeTopModal == _briefingModal && _campaignModal != null)
            {
                OnStopLoreVoice?.Invoke();
                if (_briefingReturnToEndModal && _endModal != null)
                {
                    _briefingReturnToEndModal = false;
                    CloseTopModal(_briefingModal);
                    _endModal.Visible = true;
                    _endModal.MoveToFront();
                    return true;
                }
                PopulateCampaignList();
                OpenTopModal(_campaignModal, preservePauseReturn: false);
                return true;
            }
            if (_activeTopModal == _lanModal)
            {
                CloseTopModal(_lanModal);
                OnCancelLanMatch?.Invoke();
                return true;
            }
            if (_activeTopModal == _pauseModal)
            {
                CloseTopModal(_pauseModal);
                _pauseSettingsOnly = false;
                return true;
            }
            CloseTopModal(_activeTopModal);
            return true;
        }

        public string GetTopVisibleModalName()
        {
            if (_activeTopModal != null && _activeTopModal.Visible)
            {
                if (_pauseModal != null && _pauseModal.Visible && _activeTopModal != _pauseModal) return "ERROR_PAUSE_VISIBLE_UNDER_MODAL";
                if (_activeTopModal == _pauseModal) return "Settings";
                if (_activeTopModal == _saveLoadModal) return "SaveLoad";
                if (_activeTopModal == _loreCodexModal) return "LoreCodex";
                if (_activeTopModal == _howToPlayModal) return "HowToPlay";
                if (_activeTopModal == _battleSetupModal) return "BattleSetup";
                if (_activeTopModal == _workshopModal) return "Workshop";
                if (_activeTopModal == _campaignModal) return "Campaign";
                if (_activeTopModal == _briefingModal) return "Briefing";
                if (_activeTopModal == _medalsModal) return "Medals";
                if (_activeTopModal == _lanModal) return "Lan";
            }
            if (_pauseModal != null && _pauseModal.Visible) return "Pause";
            if (_endModal != null && _endModal.Visible) return "End";
            return "None";
        }

        public bool IsCutsceneVisible => _cutsceneOverlay != null && _cutsceneOverlay.Visible;
        public bool IsBlockingCutsceneVisible => _cutsceneOverlay != null && _cutsceneOverlay.Visible && _cineHideHud;

        public void ShowCutsceneLine(string speaker, string title, UnitType portrait, FactionId faction, string dialogue, float durationSec = 7.8f, bool hideHud = true)
        {
            if (_cutsceneOverlay == null) return;
            // Queue rapid back-to-back dialogue instead of overwriting the active line!
            if (_cutsceneOverlay.Visible && _cineTimer > 0.25f && !string.Equals(_cineActiveDialogue, dialogue, StringComparison.Ordinal))
            {
                if (_cutsceneQueue.Count < 4)
                    _cutsceneQueue.Enqueue(new CutsceneQueueEntry(speaker, title, portrait, faction, dialogue, durationSec, hideHud));
                return;
            }
            DisplayCutsceneLineImmediate(speaker, title, portrait, faction, dialogue, durationSec, hideHud);
        }

        private void DisplayCutsceneLineImmediate(string speaker, string title, UnitType portrait, FactionId faction, string dialogue, float durationSec, bool hideHud)
        {
            ResetHudTooltipState();
            ClearSubtitle();
            _cineActiveDialogue = dialogue;
            _cineSpeakerLbl.Text = string.IsNullOrWhiteSpace(title) ? speaker : $"{speaker}  •  {title}";
            bool isXenoCine = GameCatalog.GetUnit(portrait).IsXeno;
            _cineIsXeno = isXenoCine;
            bool isXeno = isXenoCine;
            if (_cineBotPanel != null)
            {
                Texture2D? cineTex = isXenoCine ? SpriteVault.UiPanelXeno : SpriteVault.UiPanelStone;
                _cineBotPanel.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(isXenoCine ? new Color(0.96f, 0.90f, 1.0f, 0.98f) : new Color(0.90f, 0.88f, 0.84f, 0.98f), 40, 18, 12, cineTex));
            }
            ApplyOrnateButtonTint(_cineSkipBtn, isXenoCine ? new Color(0.56f, 0.30f, 0.78f) : new Color(0.32f, 0.34f, 0.42f));
            Color accent = isXeno ? new Color(0.76f, 0.48f, 0.98f)
                : (faction == FactionId.Ally ? new Color(0.28f, 0.92f, 0.68f)
                    : (faction == FactionId.Rogue ? new Color(0.98f, 0.62f, 0.20f)
                        : (faction == FactionId.Enemy ? (_colorblindMode ? new Color(1f, 0.68f, 0.16f) : new Color(0.98f, 0.38f, 0.34f)) : new Color(0.98f, 0.86f, 0.40f))));
            _cineSpeakerLbl.AddThemeColorOverride("font_color", accent);
            if (_cineSpeakerRule != null) _cineSpeakerRule.Color = new Color(accent.R, accent.G, accent.B, 0.38f);
            if (_cineProgressFill != null)
            {
                _cineProgressFill.Color = new Color(accent.R, accent.G, accent.B, 0.74f);
                _cineProgressFill.AnchorRight = 1f;
            }
            _cinePortFrame.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.98f), accent, 2, 6, 6));
            _cinePortrait.Texture = SpriteVault.ForSpeakerPortrait(speaker, portrait);
            _cineDialogueLbl.Text = dialogue;
            _cineFullLen = dialogue.Length;
            _cineTypeProgress = 0f;
            _cineDialogueLbl.VisibleCharacters = 0;
            _cineMaxDuration = Math.Max(3.5f, durationSec);
            _cineTimer = _cineMaxDuration;
            _cineHideHud = hideHud;
            if (_cineTopBar != null)
            {
                if (_cineTopTitleLbl != null)
                {
                    var cm = (_world != null && _world.ActiveMissionId > 0) ? CampaignCatalog.GetMission(_world.ActiveMissionId) : null;
                    if (cm != null)
                    {
                        _cineTopTitleLbl.Text = string.IsNullOrWhiteSpace(cm.ActLabel)
                            ? $"{cm.Code}: {cm.Title.ToUpperInvariant()}"
                            : $"{cm.ActLabel.ToUpperInvariant()}  •  {cm.Code}: {cm.Title.ToUpperInvariant()}";
                    }
                    else
                    {
                        _cineTopTitleLbl.Text = "FORSAKEN LORDS  •  CHRONICLES OF VALENREACH";
                    }
                }
                Color topRim = isXenoCine ? new Color(0.72f, 0.36f, 0.96f, 0.72f) : new Color(0.92f, 0.76f, 0.30f, 0.65f);
                _cineTopBar.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.01f, 0.012f, 0.022f, 0.96f), topRim, 1, 12, 0));
                if (_cineTopTitleLbl != null)
                    _cineTopTitleLbl.AddThemeColorOverride("font_color", isXenoCine ? new Color(0.84f, 0.98f, 0.56f) : new Color(0.98f, 0.86f, 0.46f));
                _cineTopBar.Visible = hideHud;
            }
            LayoutCutsceneBar();
            if (_hudLayer != null && hideHud) _hudLayer.Visible = false;
            _cutsceneOverlay.MoveToFront();
            _cutsceneOverlay.Visible = true;
        }

        private void PositionCutsceneAboveDocks()
        {
            if (_cineBotPanel == null || _cineHideHud) return;
            float vpH = Math.Max(320f, GetViewport().GetVisibleRect().Size.Y);
            float vpW = _root != null && _root.Size.X > 10f ? _root.Size.X : 1280f;
            float barH = vpW < 560f ? 104f : 98f;
            float dockTop = vpH;
            if (_drawerPanel != null && _drawerPanel.Visible && _drawerPanel.Size.Y > 4f)
                dockTop = MathF.Min(dockTop, _drawerPanel.Position.Y);
            if (_contextPanel != null && _contextPanel.Visible && _contextPanel.Size.Y > 4f)
                dockTop = MathF.Min(dockTop, _contextPanel.Position.Y);
            float bot = dockTop >= vpH - 4f ? (vpH - 12f) : (dockTop - 8f);
            float targetOffBot = bot - vpH;
            float targetOffTop = targetOffBot - barH;
            if (MathF.Abs(_cineBotPanel.OffsetBottom - targetOffBot) > 0.5f || MathF.Abs(_cineBotPanel.OffsetTop - targetOffTop) > 0.5f)
            {
                _cineBotPanel.OffsetBottom = targetOffBot;
                _cineBotPanel.OffsetTop = targetOffTop;
            }
        }

        private void LayoutCutsceneBar()
        {
            if (_cineBotPanel == null || _cineRow == null || _cinePortFrame == null || _cinePortrait == null || _cineSkipBtn == null) return;
            float vpW = _root != null && _root.Size.X > 10f ? _root.Size.X : 1280f;
            bool narrowPort = vpW < 560f;
            if (_cineTopTitleLbl != null)
                _cineTopTitleLbl.AddThemeFontSizeOverride("font_size", narrowPort ? 11 : 13);
            Texture2D? cineTex = _cineIsXeno ? SpriteVault.UiPanelXeno : SpriteVault.UiPanelStone;
            Color cineTint = _cineIsXeno ? new Color(0.96f, 0.90f, 1.0f, 0.98f) : new Color(0.90f, 0.88f, 0.84f, 0.98f);
            if (narrowPort)
            {
                _cineBotPanel.OffsetLeft = 8; _cineBotPanel.OffsetRight = -8;
                _cineBotPanel.OffsetTop = -148; _cineBotPanel.OffsetBottom = -10;
                _cineBotPanel.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(cineTint, 28, 10, 10, cineTex));
                _cineRow.AddThemeConstantOverride("separation", 10);
                _cinePortFrame.CustomMinimumSize = new Vector2(58, 58);
                _cinePortrait.CustomMinimumSize = new Vector2(46, 46);
                _cineSpeakerLbl.AddThemeFontSizeOverride("font_size", 13);
                _cineDialogueLbl.AddThemeFontSizeOverride("font_size", 13);
                _cineSkipBtn.Text = "SKIP";
                _cineSkipBtn.CustomMinimumSize = new Vector2(62, 46);
            }
            else
            {
                _cineBotPanel.OffsetLeft = 14; _cineBotPanel.OffsetRight = -14;
                _cineBotPanel.OffsetTop = -126; _cineBotPanel.OffsetBottom = -12;
                _cineBotPanel.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(cineTint, 40, 18, 12, cineTex));
                _cineRow.AddThemeConstantOverride("separation", 14);
                _cinePortFrame.CustomMinimumSize = new Vector2(82, 82);
                _cinePortrait.CustomMinimumSize = new Vector2(68, 68);
                _cineSpeakerLbl.AddThemeFontSizeOverride("font_size", 16);
                _cineDialogueLbl.AddThemeFontSizeOverride("font_size", 16);
                _cineSkipBtn.Text = "SKIP\n[SPACE]";
                _cineSkipBtn.CustomMinimumSize = new Vector2(88, 50);
            }
            if (!_cineHideHud) PositionCutsceneAboveDocks();
        }

        public void HideCutscene()
        {
            if (_cutsceneQueue.Count > 0)
            {
                var next = _cutsceneQueue.Dequeue();
                DisplayCutsceneLineImmediate(next.Speaker, next.Title, next.Portrait, next.Faction, next.Dialogue, next.DurationSec, next.HideHud);
                return;
            }
            if (_cutsceneOverlay != null) _cutsceneOverlay.Visible = false;
            _cineTimer = 0f;
            _cineActiveDialogue = "";
            if (_hudLayer != null && (_titleOverlay == null || !_titleOverlay.Visible)) _hudLayer.Visible = true;
        }

        public void HideAll()
        {
            _cutsceneQueue.Clear();
            _cineActiveDialogue = "";
            HideCutscene();
            TryCloseInMatchChat();
            ResetPinHold();
            ResetBlessingOverlayState();
            ResetHudTooltipState();
            _activeTopModal = null;
            _modalReturnStack.Clear();
            _pauseSettingsOnly = false;
            _titleOverlay.Visible = false;
            if (_titleMenuChrome != null) _titleMenuChrome.Visible = true;
            _hudLayer.Visible = false;
            _pauseModal.Visible = false;
            _howToPlayModal.Visible = false;
            _endModal.Visible = false;
            if (_campaignModal != null) _campaignModal.Visible = false;
            if (_briefingModal != null) _briefingModal.Visible = false;
            if (_lanModal != null) _lanModal.Visible = false;
            if (_medalsModal != null) _medalsModal.Visible = false;
            if (_battleSetupModal != null) _battleSetupModal.Visible = false;
            if (_workshopModal != null) _workshopModal.Visible = false;
            if (_loreCodexModal != null) _loreCodexModal.Visible = false;
            if (_saveLoadModal != null) _saveLoadModal.Visible = false;
        }

        public void ShowLanModal(string status = "Host or join a LAN / Direct-IP rival.")
        {
            if (_lanModal == null) return;
            if (_lanChatLog != null)
            {
                foreach (Node ch in _lanChatLog.GetChildren()) { _lanChatLog.RemoveChild(ch); ch.QueueFree(); }
            }
            _lanStatusLbl.Text = IsWeb
                ? "LAN / Direct-IP multiplayer is available in the Desktop & Android editions."
                : status;
            OpenTopModal(_lanModal);
        }

        public void SetLanStatus(string status)
        {
            if (_lanStatusLbl != null) _lanStatusLbl.Text = status;
        }

        public void SetReplayMode(bool active)
        {
            _replayModeActive = active;
            if (_replayBar != null) _replayBar.Visible = active;
            if (active) { HideCutscene(); _editorModeActive = false; if (_mapEditorBar != null) _mapEditorBar.Visible = false; }
            ApplyResponsiveBottomLayout();
            ApplyToolsVisibility();
        }

        public void UpdateReplayBar(float cur, float dur, bool playing, float speed, SimulationWorld world, int bookmarkCount, IReadOnlyList<ReplayBookmark>? bookmarks = null, float startTime = 0f)
        {
            if (_replayBar == null || !_replayBar.Visible) return;
            string pTag = world.Player.Race == RaceId.XenoHive ? "Xeno" : "Crown";
            string eTag = world.Enemy.Race == RaceId.XenoHive ? "Xeno" : "Crown";
            float vpW = GetViewport().GetVisibleRect().Size.X;
            _replayEconLbl.Text = vpW < 780f
                ? $"{pTag}: {world.Player.Timber} Timb / {world.Player.Ore} Ore vs {eTag}: {world.Enemy.Timber} Timb / {world.Enemy.Ore} Ore"
                : $"REPLAY  •  {pTag}: {world.Player.Timber} Timb / {world.Player.Ore} Ore ({world.Player.PopUsed}/{world.Player.PopCap})   vs   {eTag}: {world.Enemy.Timber} Timb / {world.Enemy.Ore} Ore ({world.Enemy.PopUsed}/{world.Enemy.PopCap})";
            _replayTimeLbl.Text = $"{(int)(cur / 60f):00}:{(int)(cur % 60f):00} / {(int)(dur / 60f):00}:{(int)(dur % 60f):00}";
            _replayPlayBtn.Text = playing ? "||" : ">";
            _replaySpeedBtn.Text = $"{speed:0.#}×";
            _replayEventBtn.Text = bookmarkCount > 0 ? $"EVENT ({bookmarkCount})" : "EVENT";
            _replayEventBtn.Disabled = bookmarkCount == 0;
            if (_replayVsPlayer != null && _replayVsEnemy != null && _replayVsLabel != null)
            {
                int pArmy = 0, eArmy = 0;
                for (int i = 0; i < world.Units.Count; i++)
                {
                    var u = world.Units[i];
                    if (!u.IsAlive || u.IsHiddenInside || u.IsWorker) continue;
                    int val = u.IsHero ? 6 : Math.Max(1, u.Spec.Tier + 1);
                    if (u.Faction == FactionId.Player) pArmy += val;
                    else if (u.Faction == FactionId.Enemy) eArmy += val;
                }
                int tot = Math.Max(1, pArmy + eArmy);
                _replayVsPlayer.Color = _colorblindMode ? new Color(0.18f, 0.84f, 1.0f) : new Color(0.26f, 0.62f, 0.98f);
                _replayVsEnemy.Color = _colorblindMode ? new Color(1.0f, 0.60f, 0.14f) : new Color(0.94f, 0.28f, 0.24f);
                _replayVsPlayer.SizeFlagsStretchRatio = Math.Max(0.08f, (float)pArmy / tot);
                _replayVsEnemy.SizeFlagsStretchRatio = Math.Max(0.08f, (float)eArmy / tot);
                _replayVsLabel.Text = $"ARMY POWER  {pArmy}  vs  {eArmy}";
            }
            _syncingReplaySlider = true;
            _replaySlider.MinValue = MathF.Max(0f, startTime);
            _replaySlider.MaxValue = Math.Max(startTime + 1f, dur);
            _replaySlider.Value = Math.Clamp(cur, _replaySlider.MinValue, _replaySlider.MaxValue);
            _syncingReplaySlider = false;
            _replayBookmarkTrack?.SetMarks(bookmarks, dur, startTime, cur);
        }

        public void SetMapEditorMode(bool active)
        {
            _editorModeActive = active;
            if (_mapEditorBar != null) _mapEditorBar.Visible = active;
            if (active)
            {
                HideCutscene();
                _replayModeActive = false;
                if (_replayBar != null) _replayBar.Visible = false;
                SetActiveBrush(_activeEditorBrush, _activeEditorRadius);
            }
            ApplyResponsiveBottomLayout();
            ApplyToolsVisibility();
        }

        public void SetReplayFogModeLabel(int mode)
        {
            if (_replayFogBtn == null) return;
            _replayFogBtn.Text = mode switch { 1 => "FOG: P1", 2 => "FOG: P2", _ => "FOG: ALL" };
        }

        public void SetActiveBrush(TileKind kind, int radius)
        {
            _activeEditorBrush = kind;
            _activeEditorRadius = radius;
            _activeEditorStamp = -1;
            foreach (var kv in _editorBrushBtns)
                ApplyToggleStyle(kv.Value, kv.Key switch
                {
                    TileKind.Forest => new Color(0.22f, 0.48f, 0.24f),
                    TileKind.OreVein => new Color(0.68f, 0.52f, 0.16f),
                    TileKind.Water => new Color(0.18f, 0.40f, 0.68f),
                    TileKind.Bridge => new Color(0.58f, 0.42f, 0.24f),
                    TileKind.Stone => new Color(0.32f, 0.34f, 0.40f),
                    TileKind.Cliff => new Color(0.42f, 0.34f, 0.30f),
                    TileKind.Lava => new Color(0.84f, 0.30f, 0.14f),
                    TileKind.Dirt => new Color(0.46f, 0.36f, 0.24f),
                    _ => new Color(0.28f, 0.46f, 0.28f)
                }, kv.Key == kind);
            RefreshEditorStampHighlights();
            if (_editorBrushSizeBtn != null)
                _editorBrushSizeBtn.Text = radius <= 0 ? "1×1" : (radius == 1 ? "3×3" : "5×5");
        }

        public void SetActiveEditorStamp(int stampKind)
        {
            _activeEditorStamp = stampKind;
            if (stampKind >= 0)
            {
                foreach (var kv in _editorBrushBtns)
                    ApplyToggleStyle(kv.Value, new Color(0.28f, 0.40f, 0.36f), false);
            }
            else
            {
                SetActiveBrush(_activeEditorBrush, _activeEditorRadius);
                return;
            }
            RefreshEditorStampHighlights();
        }

        private void RefreshEditorStampHighlights()
        {
            Color[] cols = { new Color(0.22f, 0.58f, 0.52f), new Color(0.66f, 0.52f, 0.22f), new Color(0.26f, 0.56f, 0.76f) };
            for (int i = 0; i < _editorStampBtns.Length; i++)
                if (_editorStampBtns[i] != null) ApplyToggleStyle(_editorStampBtns[i]!, cols[i], _activeEditorStamp == i);
        }

        public void ClearMapEditorCodeFocus()
        {
            if (_editorCodeEdit != null && _editorCodeEdit.HasFocus())
                _editorCodeEdit.ReleaseFocus();
        }

        public void SetMapEditorCode(string code)
        {
            if (_editorCodeEdit != null && !_editorCodeEdit.HasFocus())
                _editorCodeEdit.Text = code;
        }

        public void SetSpectatorMode(bool active)
        {
            _spectatorModeActive = active;
            if (_spectatorBanner != null) _spectatorBanner.Visible = active;
            ApplyToolsVisibility();
            ApplyResponsiveBottomLayout();
        }

        public void ToggleInMatchChatBar()
        {
            if (_inMatchChatBar == null) return;
            if (_inMatchChatBar.Visible) { TryCloseInMatchChat(); return; }
            _inMatchChatBar.Visible = true;
            _inMatchChatInput.GrabFocus();
        }

        public bool TryCloseInMatchChat()
        {
            if (_inMatchChatBar == null) return false;
            bool wasVisible = _inMatchChatBar.Visible;
            _inMatchChatBar.Visible = false;
            if (_inMatchChatInput != null && _inMatchChatInput.HasFocus()) _inMatchChatInput.ReleaseFocus();
            return wasVisible;
        }

        public bool IsChatInputFocused => (_lanChatInput != null && _lanChatInput.IsVisibleInTree() && _lanChatInput.HasFocus())
            || (_lanIpEdit != null && _lanIpEdit.IsVisibleInTree() && _lanIpEdit.HasFocus())
            || (_lanPortEdit != null && _lanPortEdit.IsVisibleInTree() && _lanPortEdit.HasFocus())
            || (_inMatchChatInput != null && _inMatchChatInput.IsVisibleInTree() && _inMatchChatInput.HasFocus())
            || (_editorCodeEdit != null && _editorCodeEdit.IsVisibleInTree() && _editorCodeEdit.HasFocus());

        public void SetLanLobbyControls(bool inLobby, bool isHost, bool localReady, bool canLaunch)
        {
            if (_lanReadyBtn != null)
            {
                _lanReadyBtn.Visible = inLobby;
                _lanReadyBtn.Text = localReady ? "READY!" : "READY?";
                _lanReadyBtn.Modulate = localReady ? new Color(0.58f, 1f, 0.64f) : Colors.White;
            }
            if (_lanLaunchBtn != null)
            {
                _lanLaunchBtn.Visible = inLobby && isHost;
                _lanLaunchBtn.Disabled = !canLaunch;
                _lanLaunchBtn.Modulate = canLaunch ? Colors.White : new Color(0.55f, 0.55f, 0.60f);
            }
        }

        public void AppendLanChat(string sender, string text)
        {
            if (_lanChatLog == null) return;
            while (_lanChatLog.GetChildCount() >= 12)
            {
                var oldest = _lanChatLog.GetChild(0);
                _lanChatLog.RemoveChild(oldest);
                oldest.QueueFree();
            }
            var lbl = new Label { Text = $"[{sender}] {text}", AutowrapMode = TextServer.AutowrapMode.WordSmart };
            lbl.AddThemeFontOverride("font", _fontSemi);
            lbl.AddThemeFontSizeOverride("font_size", 11);
            lbl.AddThemeColorOverride("font_color", sender switch
            {
                "Host" => new Color(0.56f, 0.90f, 1f),
                "Rival" => new Color(1f, 0.62f, 0.56f),
                "Spectator" => new Color(0.84f, 0.68f, 1f),
                _ => new Color(0.96f, 0.86f, 0.44f)
            });
            _lanChatLog.AddChild(lbl);
            if (_lanChatScroll != null) CallDeferred(nameof(ScrollLanChatToBottom));
        }

        private void ScrollLanChatToBottom()
        {
            if (_lanChatScroll != null && IsInstanceValid(_lanChatScroll))
                _lanChatScroll.ScrollVertical = int.MaxValue / 4;
        }

        public void CloseLanModal()
        {
            if (_lanModal != null) CloseTopModal(_lanModal);
        }

        public void SetDiscoveredLanHosts(System.Collections.Generic.List<ForsakenLords.Net.DiscoveredLanHost> hosts)
        {
            if (_lanDiscoveredBox == null) return;
            foreach (Node ch in _lanDiscoveredBox.GetChildren()) ch.QueueFree();
            for (int i = 0; i < hosts.Count && i < 4; i++)
            {
                var h = hosts[i];
                string ip = h.Ip;
                int port = h.Port;
                var hb = MakeButton($"JOIN {ip} ({h.MapName} • {h.HostRace})", new Color(0.24f, 0.46f, 0.62f), 38, 12);
                hb.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                hb.Pressed += () => OnJoinLanMatch?.Invoke(ip, port);
                _lanDiscoveredBox.AddChild(hb);
            }
        }

        public void ShowCampaignModal(PlayerProfileData profile)
        {
            if (_campaignModal == null) return;
            _briefingReturnToEndModal = false;
            _lastCampaignProfile = profile;
            _selectedCampDiff = (SkirmishDifficulty)Math.Clamp(profile.CampaignDifficulty, 0, 2);
            PopulateCampaignList();
            OpenTopModal(_campaignModal);
        }

        private void PopulateCampaignList()
        {
            var profile = _lastCampaignProfile;
            if (profile == null) return;
            bool prevHudXeno = _hudIsXeno;
            _hudIsXeno = _campaignArc == "XenoHive";
            try
            {
            foreach (Node ch in _campaignListBox.GetChildren()) ch.QueueFree();
            int crownUnlocked = Math.Max(1, profile.HighestCampaignMissionUnlocked);
            int xenoUnlocked = Math.Max(9, profile.HighestXenoCampaignUnlocked);
            int clearedTotal = 0;
            int starsTotal = 0;
            foreach (var cm in CampaignCatalog.Missions)
            {
                bool cmDone = (profile.CompletedMissionMask & (1 << (cm.Id - 1))) != 0;
                if (cmDone) clearedTotal++;
                int cmDiff = (profile.MissionBestDifficulty != null && cm.Id < profile.MissionBestDifficulty.Length) ? Math.Clamp(profile.MissionBestDifficulty[cm.Id], 0, 3) : 0;
                starsTotal += cmDiff > 0 ? cmDiff : (cmDone ? 1 : 0);
            }
            if (_campProgressLbl != null)
                _campProgressLbl.Text = $"{clearedTotal} / {CampaignCatalog.Missions.Length} Missions Cleared  •  {starsTotal} / {CampaignCatalog.Missions.Length * 3} Mastery Stars";
            if (_campProgBar != null)
            {
                _campProgBar.MaxValue = CampaignCatalog.Missions.Length;
                _campProgBar.Value = clearedTotal;
            }
            if (_campTabBtns.Length == 3 && _activeCampTab != 2)
            {
                int target = _campaignArc == "XenoHive" ? 1 : 0;
                _activeCampTab = target;
                StyleSegmentedControl(_campTabBtns, target, target == 1 ? new Color(0.56f, 0.26f, 0.68f) : new Color(0.28f, 0.48f, 0.78f));
            }
            for (int di = 0; di < 3; di++)
                if (_campDiffBtns[di] != null)
                    ApplyToggleStyle(_campDiffBtns[di], di == 0 ? new Color(0.24f, 0.46f, 0.34f) : (di == 1 ? new Color(0.32f, 0.44f, 0.62f) : new Color(0.62f, 0.24f, 0.24f)), (int)_selectedCampDiff == di);
            foreach (var m in CampaignCatalog.Missions)
            {
                if (m.CampaignArc != _campaignArc) continue;
                bool isUnlocked = _campaignArc == "XenoHive" ? m.Id <= xenoUnlocked : m.Id <= crownUnlocked;
                bool isDone = (profile.CompletedMissionMask & (1 << (m.Id - 1))) != 0;
                int bestDiff = (profile.MissionBestDifficulty != null && m.Id < profile.MissionBestDifficulty.Length) ? profile.MissionBestDifficulty[m.Id] : 0;
                string stars = bestDiff == 1 ? " I" : (bestDiff == 2 ? " II" : (bestDiff >= 3 ? " III" : ""));
                bool bonusDone = (profile.SideQuestsCompletedMask & (1 << m.Id)) != 0;
                string badge = isDone ? $" [CLEARED{stars}]" : (isUnlocked ? " [PLAY]" : " [LOCKED]");
                if (bonusDone) badge += " • BONUS OK";
                MissionGoalKind primaryGoal = (m.Stages != null && m.Stages.Length > 0) ? m.Stages[0].GoalKind : m.GoalKind;
                string baseGoal = primaryGoal switch
                {
                    MissionGoalKind.SurviveTimer => $"DEFEND {(int)(MathF.Max(60f, m.GoalTimerSeconds) / 60f)}:00",
                    MissionGoalKind.CollectRelics => $"RELICS ×{m.GoalTargetCount}",
                    MissionGoalKind.DestroyStructures => $"RAZE ×{m.GoalTargetCount}",
                    MissionGoalKind.CaptureRelays => $"RELAYS ×{m.GoalTargetCount}",
                    MissionGoalKind.BreakWards => "BREAK WARDS",
                    MissionGoalKind.RescueGarrisons => "RESCUE",
                    MissionGoalKind.EscortConvoy => "ESCORT",
                    MissionGoalKind.HoldRelaysTimer => "HOLD RELAYS",
                    MissionGoalKind.SlayBosses => "SLAY BOSS",
                    _ => "SIEGE"
                };
                string goalTag = (m.Stages != null && m.Stages.Length > 1) ? $"{m.Stages.Length} STAGES • {baseGoal}" : baseGoal;
                string mapTag = WorldMap.GetPresetMeta(m.Preset).ShortName;
                Color btnCol = isDone ? new Color(0.16f, 0.34f, 0.22f) : (isUnlocked ? (m.PlayerRace == RaceId.XenoHive ? new Color(0.32f, 0.16f, 0.40f) : new Color(0.16f, 0.26f, 0.40f)) : new Color(0.13f, 0.14f, 0.18f));
                var b = MakeAppleButton($"{m.Code}: {m.Title}{badge}\n[{goalTag}] • {mapTag} • {m.Objective}", btnCol, 62, 13);
                b.Disabled = !isUnlocked;
                b.Alignment = HorizontalAlignment.Left;
                b.ClipText = false;
                b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                b.TooltipText = m.Briefing;
                int mid = m.Id;
                b.Pressed += () => { ShowBriefingModal(mid); };
                _campaignListBox.AddChild(b);
            }
            }
            finally
            {
                _hudIsXeno = prevHudXeno;
            }
        }

        public void ShowBriefingModalForJudge(int missionId) => ShowBriefingModal(missionId, playVoice: false);
        public void OpenMissionBriefing(int missionId) { _briefingReturnToEndModal = _endModal != null && _endModal.Visible; if (_endModal != null) _endModal.Visible = false; ShowBriefingModal(missionId, playVoice: true); }
        public void ShowWorkshopModalForJudge() { if (_workshopModal != null) OpenTopModal(_workshopModal, preservePauseReturn: false); }
        public void ShowHowToPlayModalForJudge() { if (_howToPlayModal != null) OpenTopModal(_howToPlayModal, preservePauseReturn: false); }
        public void ShowSaveLoadModalForJudge() => ShowSaveLoadModal(new SaveSlotMeta?[3], true);

        public bool AuditSaveOverwriteConfirmForJudge()
        {
            if (_saveLoadListBox == null) return false;
            Button? ovBtn = null, delBtn = null;
            void Scan(Node n)
            {
                if (n is Button b)
                {
                    if (b.Text == "OVERWRITE" && ovBtn == null) ovBtn = b;
                    else if (b.Text == "DEL" && delBtn == null) delBtn = b;
                }
                foreach (Node ch in n.GetChildren()) Scan(ch);
            }
            Scan(_saveLoadListBox);
            if (ovBtn == null || delBtn == null) return false;
            ovBtn.EmitSignal(BaseButton.SignalName.Pressed);
            bool armedOv = ovBtn.Text == "CONFIRM?";
            delBtn.EmitSignal(BaseButton.SignalName.Pressed);
            bool armedDelDisarmedOv = delBtn.Text == "SURE?" && ovBtn.Text == "OVERWRITE";
            return armedOv && armedDelDisarmedOv;
        }

        public void HideAllModalsForJudge()
        {
            HideCutscene();
            ClearSubtitle();
            TryCloseInMatchChat();
            ResetPinHold();
            ResetBlessingOverlayState();
            HideRadialWheel();
            if (_campaignModal != null) _campaignModal.Visible = false;
            if (_briefingModal != null) _briefingModal.Visible = false;
            if (_battleSetupModal != null) _battleSetupModal.Visible = false;
            if (_workshopModal != null) _workshopModal.Visible = false;
            if (_loreCodexModal != null) _loreCodexModal.Visible = false;
            if (_saveLoadModal != null) _saveLoadModal.Visible = false;
            if (_pauseModal != null) _pauseModal.Visible = false;
            if (_medalsModal != null) _medalsModal.Visible = false;
            if (_howToPlayModal != null) _howToPlayModal.Visible = false;
            if (_endModal != null) _endModal.Visible = false;
            if (_lanModal != null) _lanModal.Visible = false;
            if (_medalsModal != null) _medalsModal.Visible = false;
            _activeTopModal = null;
            _modalReturnStack.Clear();
            _pauseSettingsOnly = false;
        }

        public (Rect2 MenuHost, Rect2 BottomBar, Rect2 StatsPill, bool HasStatsPill) GetTitleAuditRects()
        {
            return (
                _titleMenuHost != null && _titleMenuHost.IsVisibleInTree() ? _titleMenuHost.GetGlobalRect() : new Rect2(),
                _titleBottomBar != null && _titleBottomBar.IsVisibleInTree() ? _titleBottomBar.GetGlobalRect() : new Rect2(),
                _titleStatsPill != null && _titleStatsPill.IsVisibleInTree() ? _titleStatsPill.GetGlobalRect() : new Rect2(),
                _titleStatsPill != null && _titleStatsPill.IsVisibleInTree()
            );
        }

        private void ShowBriefingModal(int missionId, bool playVoice = true)
        {
            var m = CampaignCatalog.GetMission(missionId);
            if (m == null || _briefingModal == null) { OnStartCampaignMission?.Invoke(missionId); return; }
            _pendingMissionId = m.Id;
            _briefActLbl.Text = m.ActLabel;
            bool xenoBrief = m.PlayerRace == RaceId.XenoHive;
            _briefActLbl.AddThemeColorOverride("font_color", xenoBrief ? new Color(0.62f, 0.96f, 0.56f) : new Color(0.68f, 0.88f, 1f));
            _briefTitleLbl.AddThemeColorOverride("font_color", xenoBrief ? new Color(0.84f, 0.98f, 0.56f) : new Color(0.98f, 0.86f, 0.42f));
            if (_briefPortFrame != null)
                _briefPortFrame.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(
                    xenoBrief ? new Color(0.88f, 1f, 0.88f, 1f) : new Color(0.98f, 0.86f, 0.56f, 1f),
                    16, 6, 6, xenoBrief ? SpriteVault.UiPanelXeno : null));
            if (_briefRule != null)
                _briefRule.Color = xenoBrief ? new Color(0.68f, 0.42f, 0.98f, 0.48f) : new Color(0.98f, 0.86f, 0.42f, 0.35f);
            if (_briefStoryCard != null)
                _briefStoryCard.AddThemeStyleboxOverride("panel", MakePanelStyle(
                    xenoBrief ? new Color(0.06f, 0.042f, 0.105f, 0.92f) : new Color(0.05f, 0.06f, 0.10f, 0.86f),
                    xenoBrief ? new Color(0.64f, 0.38f, 0.94f, 0.72f) : new Color(0.84f, 0.68f, 0.34f, 0.52f),
                    1, 10, 6));
            _briefPrologueLbl.AddThemeColorOverride("font_color", xenoBrief ? new Color(0.88f, 0.96f, 0.78f) : new Color(0.96f, 0.88f, 0.64f));
            ApplyOrnateButtonTint(_briefLaunchBtn, xenoBrief ? new Color(0.56f, 0.30f, 0.82f) : new Color(0.86f, 0.62f, 0.22f));
            // Show each mission's own distinct showcase unit/hero portrait instead of repeating Aldric/Krax'thul on 12/16 missions!
            _briefPortrait.Texture = SpriteVault.ForUnitPortrait(m.PortraitUnit)
                ?? SpriteVault.ForSpeakerPortrait(m.HeroSpawns.Length > 0 ? m.HeroSpawns[0].Name : "", m.PortraitUnit);
            _briefTitleLbl.Text = $"{m.Code}: {m.Title}";
            string pTag = m.PlayerRace == RaceId.XenoHive ? "XENO HIVE" : "IRON CROWN";
            string eTag = m.EnemyRace == RaceId.XenoHive ? "XENO HIVE" : "IRON CROWN";
            _briefFactionVsTag = $"{pTag}  vs  {eTag}";
            RefreshBriefingDifficultyRow();
            _briefPrologueLbl.Text = $"\"{m.StoryPrologue}\"";
            _briefBodyLbl.Text = m.Briefing;
            if (_briefUnlockLbl != null)
            {
                _briefUnlockLbl.Visible = !string.IsNullOrEmpty(m.UnlockCallout);
                _briefUnlockLbl.Text = m.UnlockCallout;
            }
            var bSq = CampaignCatalog.GetSideQuest(m.Id);
            string objLine = (m.Stages != null && m.Stages.Length > 1)
                ? $"OBJECTIVE ({m.Stages.Length} STAGES): {m.Objective}"
                : $"OBJECTIVE: {m.Objective}";
            _briefObjLbl.Text = bSq != null
                ? $"{objLine}\nBONUS: {bSq.Title} — {bSq.RewardSummary}"
                : objLine;
            OpenTopModal(_briefingModal, preservePauseReturn: false);
            if (_briefScrollRef != null) _briefScrollRef.ScrollVertical = 0;
            if (playVoice && !string.IsNullOrEmpty(m.NarratorVoiceId))
                OnPlayLoreVoice?.Invoke(m.NarratorVoiceId);
        }

        private static string FormatCampaignDiffLabel(SkirmishDifficulty d) => d switch
        {
            SkirmishDifficulty.Squire => "STORY I",
            SkirmishDifficulty.Forsaken => "FORSAKEN III",
            _ => "VETERAN II"
        };

        private void RefreshBriefingDifficultyRow()
        {
            if (_briefMetaLbl != null)
                _briefMetaLbl.Text = $"{_briefFactionVsTag}   •   {FormatCampaignDiffLabel(_selectedCampDiff)}";
            for (int di = 0; di < 3; di++)
            {
                if (_briefDiffBtns[di] == null) continue;
                Color baseCol = di == 0 ? new Color(0.24f, 0.46f, 0.34f) : (di == 1 ? new Color(0.32f, 0.44f, 0.62f) : new Color(0.62f, 0.24f, 0.24f));
                ApplyToggleStyle(_briefDiffBtns[di], baseCol, (int)_selectedCampDiff == di);
            }
        }

        public void ShowLoreCodex(int tabIndex = 0)
        {
            if (_loreCodexModal == null) return;
            _activeLoreTab = Math.Clamp(tabIndex, 0, 5);
            PopulateLoreCodex();
            OpenTopModal(_loreCodexModal);
        }

        public void CloseLoreCodex()
        {
            OnStopLoreVoice?.Invoke();
            if (_loreCodexModal != null) CloseTopModal(_loreCodexModal);
        }

        public void ShowSaveLoadModal(SaveSlotMeta?[] metas, bool allowSave)
        {
            if (_saveLoadModal == null) return;
            _saveLoadAllowSave = allowSave;
            _saveLoadHintLbl.Text = allowSave
                ? "Save or resume a match • [F5] Quick Save • [F9] Quick Load"
                : "Select a saved battle to resume  •  Auto-Save runs every 2 minutes in solo play";
            PopulateSaveLoadSlots(metas);
            OpenTopModal(_saveLoadModal);
        }

        public void RefreshSaveLoadSlots(SaveSlotMeta?[] metas)
        {
            if (_saveLoadModal != null && _saveLoadModal.Visible)
                PopulateSaveLoadSlots(metas);
        }

        public void CloseSaveLoadModal()
        {
            if (_saveLoadModal != null) CloseTopModal(_saveLoadModal);
        }

        private void PopulateSaveLoadSlots(SaveSlotMeta?[] metas)
        {
            foreach (Node ch in _saveLoadListBox.GetChildren()) { _saveLoadListBox.RemoveChild(ch); ch.QueueFree(); }
            float slVpW = GetViewport() != null ? GetViewport().GetVisibleRect().Size.X : 1280f;
            bool narrowSaveCard = slVpW < 560f;
            for (int slot = 0; slot < metas.Length; slot++)
            {
                var meta = metas[slot];
                bool isAuto = slot == 0;
                int capSlot = slot;

                var card = new PanelContainer();
                Color border = meta != null
                    ? (isAuto ? new Color(0.46f, 0.80f, 0.96f, 0.78f) : new Color(0.94f, 0.76f, 0.30f, 0.78f))
                    : new Color(0.42f, 0.44f, 0.50f, 0.48f);
                card.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.06f, 0.075f, 0.12f, 0.94f), border, 1, narrowSaveCard ? 10 : 14, 10));

                BoxContainer row = narrowSaveCard ? new VBoxContainer() : new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
                row.AddThemeConstantOverride("separation", narrowSaveCard ? 8 : 10);

                var info = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                info.AddThemeConstantOverride("separation", 2);
                string slotTitle = isAuto ? "AUTO-SAVE" : $"SLOT {slot}";
                var titleLbl = new Label { Text = meta != null ? $"{slotTitle}  •  {meta.ModeTag}{(string.IsNullOrEmpty(meta.MissionCode) ? "" : $" {meta.MissionCode}")}{(meta.SurvivalWave > 0 ? $" W{meta.SurvivalWave}" : "")}" : $"{slotTitle}  •  EMPTY" };
                titleLbl.AddThemeFontOverride("font", _fontBold);
                titleLbl.AddThemeFontSizeOverride("font_size", 14);
                titleLbl.AddThemeColorOverride("font_color", meta != null ? (isAuto ? new Color(0.58f, 0.90f, 1f) : new Color(0.98f, 0.86f, 0.42f)) : new Color(0.62f, 0.64f, 0.70f));
                info.AddChild(titleLbl);

                string detail;
                if (meta != null)
                {
                    string pR = meta.PlayerRace == (int)RaceId.XenoHive ? "Xeno Hive" : "Iron Crown";
                    string eR = meta.EnemyRace == (int)RaceId.XenoHive ? "Xeno Hive" : "Iron Crown";
                    string mName = WorldMap.GetPresetMeta((MapPreset)Math.Clamp(meta.MapPreset, 0, WorldMap.PresetCount - 1)).Name;
                    string tStr = $"{(int)(meta.ElapsedSec / 60f):00}:{(int)(meta.ElapsedSec % 60f):00}";
                    detail = $"{pR} vs {eR}  •  {mName}  •  {tStr}  •  {meta.AliveUnits} units\nSaved {meta.Timestamp}";
                }
                else
                {
                    detail = isAuto ? "No auto-save yet — created automatically during solo play." : "Available save slot.";
                }
                var subLbl = new Label { Text = detail, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                subLbl.AddThemeFontOverride("font", _fontSemi);
                subLbl.AddThemeFontSizeOverride("font_size", 12);
                subLbl.AddThemeColorOverride("font_color", new Color(0.82f, 0.84f, 0.90f));
                info.AddChild(subLbl);
                row.AddChild(info);

                var btnRow = new HBoxContainer { Alignment = narrowSaveCard ? BoxContainer.AlignmentMode.End : BoxContainer.AlignmentMode.Center };
                btnRow.AddThemeConstantOverride("separation", 8);

                Action? disarmSlotConfirm = null;
                void DisarmAllSlotConfirms()
                {
                    disarmSlotConfirm?.Invoke();
                    disarmSlotConfirm = null;
                }

                if (_saveLoadAllowSave && !isAuto)
                {
                    var saveBtn = MakeButton(meta != null ? "OVERWRITE" : "SAVE", new Color(0.30f, 0.60f, 0.36f), 44, 12);
                    saveBtn.CustomMinimumSize = new Vector2(narrowSaveCard ? 96 : 102, 44);
                    saveBtn.TooltipText = meta != null ? "Click twice to overwrite this save slot" : "Save current match into this slot";
                    double ovArmedUntil = 0;
                    saveBtn.Pressed += () =>
                    {
                        if (meta != null)
                        {
                            double nowS = Time.GetTicksMsec() * 0.001;
                            if (nowS > ovArmedUntil)
                            {
                                DisarmAllSlotConfirms();
                                ovArmedUntil = nowS + 4.0;
                                saveBtn.Text = "CONFIRM?";
                                saveBtn.AddThemeStyleboxOverride("normal", MakeOrnateButtonStyle(new Color(0.86f, 0.52f, 0.16f), false, false, 8, 5));
                                disarmSlotConfirm = () =>
                                {
                                    ovArmedUntil = 0;
                                    if (IsInstanceValid(saveBtn))
                                    {
                                        saveBtn.Text = "OVERWRITE";
                                        saveBtn.AddThemeStyleboxOverride("normal", MakeOrnateButtonStyle(new Color(0.30f, 0.60f, 0.36f), false, false, 8, 5));
                                    }
                                };
                                return;
                            }
                            DisarmAllSlotConfirms();
                        }
                        OnSaveSlot?.Invoke(capSlot);
                    };
                    btnRow.AddChild(saveBtn);
                }

                var loadBtn = MakeButton("LOAD", new Color(0.30f, 0.52f, 0.84f), 44, 12);
                loadBtn.CustomMinimumSize = new Vector2(narrowSaveCard ? 76 : 82, 44);
                loadBtn.Disabled = meta == null;
                loadBtn.TooltipText = meta != null ? "Load saved match from this slot" : "Empty save slot";
                loadBtn.Pressed += () => { DisarmAllSlotConfirms(); OnLoadSlot?.Invoke(capSlot); };
                btnRow.AddChild(loadBtn);

                if (meta != null)
                {
                    var delBtn = MakeButton("DEL", new Color(0.60f, 0.24f, 0.24f), 44, 12);
                    delBtn.CustomMinimumSize = new Vector2(64, 44);
                    delBtn.TooltipText = "Click twice to permanently delete this save slot";
                    double delArmedUntil = 0;
                    delBtn.Pressed += () =>
                    {
                        double nowS = Time.GetTicksMsec() * 0.001;
                        if (nowS > delArmedUntil)
                        {
                            DisarmAllSlotConfirms();
                            delArmedUntil = nowS + 4.0;
                            delBtn.Text = "SURE?";
                            delBtn.AddThemeStyleboxOverride("normal", MakeOrnateButtonStyle(new Color(0.88f, 0.22f, 0.18f), false, false, 8, 5));
                            disarmSlotConfirm = () =>
                            {
                                delArmedUntil = 0;
                                if (IsInstanceValid(delBtn))
                                {
                                    delBtn.Text = "DEL";
                                    delBtn.AddThemeStyleboxOverride("normal", MakeOrnateButtonStyle(new Color(0.60f, 0.24f, 0.24f), false, false, 8, 5));
                                }
                            };
                            return;
                        }
                        DisarmAllSlotConfirms();
                        OnDeleteSlot?.Invoke(capSlot);
                    };
                    btnRow.AddChild(delBtn);
                }

                row.AddChild(btnRow);
                card.AddChild(row);
                _saveLoadListBox.AddChild(card);
            }
        }

        public void ShowTitleScreen()
        {
            ClearSubtitle();
            _hudIsXeno = false;
            ClearEdgeAlerts();
            TryCloseInMatchChat();
            ResetPinHold();
            ResetBlessingOverlayState();
            ResetHudTooltipState();
            _activeTopModal = null;
            _modalReturnStack.Clear();
            _pauseSettingsOnly = false;
            _titleOverlay.Visible = true;
            if (_titleMenuChrome != null) _titleMenuChrome.Visible = true;
            _hudLayer.Visible = false;
            _pauseModal.Visible = false;
            _howToPlayModal.Visible = false;
            _endModal.Visible = false;
            if (_battleSetupModal != null) _battleSetupModal.Visible = false;
            if (_workshopModal != null) _workshopModal.Visible = false;
            if (_loreCodexModal != null) _loreCodexModal.Visible = false;
            if (_saveLoadModal != null) _saveLoadModal.Visible = false;
            if (_campaignModal != null) _campaignModal.Visible = false;
            if (_briefingModal != null) _briefingModal.Visible = false;
            if (_lanModal != null) _lanModal.Visible = false;
            if (_medalsModal != null) _medalsModal.Visible = false;
        }
        public void ShowGameplayHud()
        {
            ResetHudTooltipState();
            ResetBlessingOverlayState();
            _activeTopModal = null;
            _modalReturnStack.Clear();
            _pauseSettingsOnly = false;
            _titleOverlay.Visible = false;
            if (_titleMenuChrome != null) _titleMenuChrome.Visible = true;
            _hudLayer.Visible = true;
            if (_drawerPanel != null) SwitchDrawerTab(_savedDrawerTab);
            _pauseModal.Visible = false;
            _howToPlayModal.Visible = false;
            _endModal.Visible = false;
            if (_battleSetupModal != null) _battleSetupModal.Visible = false;
            if (_workshopModal != null) _workshopModal.Visible = false;
            if (_loreCodexModal != null) _loreCodexModal.Visible = false;
            if (_saveLoadModal != null) _saveLoadModal.Visible = false;
            if (_campaignModal != null) _campaignModal.Visible = false;
            if (_briefingModal != null) _briefingModal.Visible = false;
            if (_lanModal != null) _lanModal.Visible = false;
            if (_medalsModal != null) _medalsModal.Visible = false;
        }
        public void SelectPauseTab(int idx)
        {
            int minTab = _pauseSettingsOnly ? 1 : 0;
            _activePauseTab = Math.Clamp(idx, minTab, 2);
            for (int i = 0; i < _pauseTabPanels.Length; i++)
                if (_pauseTabPanels[i] != null) _pauseTabPanels[i].Visible = (i == _activePauseTab);
            if (_pauseTabBtns.Length == 3)
                StyleSegmentedControl(_pauseTabBtns, _activePauseTab, new Color(0.84f, 0.64f, 0.24f));
        }

        public void SelectBattleSetupTab(int idx)
        {
            _activeSetupTab = Math.Clamp(idx, 0, 2);
            for (int i = 0; i < _setupTabPanels.Length; i++)
                if (_setupTabPanels[i] != null) _setupTabPanels[i].Visible = (i == _activeSetupTab);
            if (_setupTabBtns.Length == 3)
                StyleSegmentedControl(_setupTabBtns, _activeSetupTab, new Color(0.84f, 0.64f, 0.24f));
        }

        public void SelectCampaignTab(int idx)
        {
            _activeCampTab = Math.Clamp(idx, 0, 2);
            if (_activeCampTab == 0) _campaignArc = "IronCrown";
            else if (_activeCampTab == 1) _campaignArc = "XenoHive";
            bool showArmory = _activeCampTab == 2;
            if (_campMissionsPanel != null) _campMissionsPanel.Visible = !showArmory;
            if (_campArmoryPanel != null) _campArmoryPanel.Visible = showArmory;
            if (_campTabBtns.Length == 3)
            {
                Color accent = _activeCampTab == 1 ? new Color(0.56f, 0.26f, 0.68f) : (_activeCampTab == 2 ? new Color(0.82f, 0.62f, 0.22f) : new Color(0.28f, 0.48f, 0.78f));
                StyleSegmentedControl(_campTabBtns, _activeCampTab, accent);
            }
            if (!showArmory) PopulateCampaignList();
        }

        public void ShowSettingsModal()
        {
            if (_pauseModal == null) return;
            _pauseSettingsOnly = true;
            if (_pauseHeaderLbl != null) _pauseHeaderLbl.Text = "SETTINGS";
            if (_pauseSubLbl != null) _pauseSubLbl.Text = "Audio, display & accessibility preferences";
            if (_pauseTabBtns.Length == 3) _pauseTabBtns[0].Visible = false;
            if (_pauseResumeBtn != null) _pauseResumeBtn.Visible = false;
            if (_pausePinnedRow != null) _pausePinnedRow.Visible = false;
            if (_pauseDoneBtn != null) _pauseDoneBtn.Visible = true;
            SelectPauseTab(1);
            OpenTopModal(_pauseModal, preservePauseReturn: false);
        }

        public void SetPauseMenuVisible(bool visible, bool isLanLive = false)
        {
            if (visible)
            {
                HideCutscene();
                HideRadialWheel(restoreContext: false);
                SetLassoRect(null);
                TryCloseInMatchChat();
                ResetPinHold();
                if (_activeTopModal != null) { _activeTopModal.Visible = false; _activeTopModal = null; }
                _modalReturnStack.Clear();
                _pauseSettingsOnly = false;
                _pauseEndConfirmTimer = 0f;
                if (_pauseEndGameBtn != null) _pauseEndGameBtn.Text = "END GAME";
                if (_pauseHeaderLbl != null) _pauseHeaderLbl.Text = "PAUSED";
                if (_pauseSubLbl != null)
                {
                    if (_world != null && _world.Mutators != BattleMutator.None)
                        _pauseSubLbl.Text = $"Match halted  •  Mutators: {FormatMutatorSummary(_world.Mutators)}";
                    else
                        _pauseSubLbl.Text = "Match halted — quick actions & settings";
                }
                if (_pauseTabBtns.Length == 3) _pauseTabBtns[0].Visible = true;
                if (_pauseResumeBtn != null) _pauseResumeBtn.Visible = true;
                if (_pausePinnedRow != null) _pausePinnedRow.Visible = true;
                if (_pauseDoneBtn != null) _pauseDoneBtn.Visible = false;
                if (_pauseRestartBtn != null && _world != null)
                {
                    _pauseRestartBtn.Disabled = isLanLive;
                    SetIconButtonLabel(_pauseRestartBtn, isLanLive
                        ? "RESTART (SOLO)"
                        : (_world.ActiveMissionId > 0
                            ? "RESTART MISSION"
                            : (_world.IsTutorialMode ? "RESTART TUTORIAL" : (_world.IsSurvivalMode ? "RESTART SURVIVAL" : "RESTART SKIRMISH"))));
                }
                SelectPauseTab(0);
                _pauseModal.MoveToFront();
                _pauseModal.Visible = true;
                ApplyResponsiveModalsAndTitle();
            }
            else
            {
                _pauseEndConfirmTimer = 0f;
                if (_pauseEndGameBtn != null) _pauseEndGameBtn.Text = "END GAME";
                _activeTopModal = null;
                _modalReturnStack.Clear();
                _pauseSettingsOnly = false;
                _pauseModal.Visible = false;
                _howToPlayModal.Visible = false;
                if (_loreCodexModal != null) _loreCodexModal.Visible = false;
                if (_saveLoadModal != null) _saveLoadModal.Visible = false;
                if (_campaignModal != null) _campaignModal.Visible = false;
                if (_briefingModal != null) _briefingModal.Visible = false;
                if (_lanModal != null) _lanModal.Visible = false;
                if (_medalsModal != null) _medalsModal.Visible = false;
                if (_battleSetupModal != null) _battleSetupModal.Visible = false;
                if (_workshopModal != null) _workshopModal.Visible = false;
            }
        }
        public void SetHowToPlayVisible(bool visible)
        {
            if (visible) OpenTopModal(_howToPlayModal);
            else CloseTopModal(_howToPlayModal);
        }
        public bool IsHowToPlayVisible => _howToPlayModal != null && _howToPlayModal.Visible;
        public bool IsEndModalVisible => _endModal != null && _endModal.Visible;
        public string EndModalTitleText => _endTitle?.Text ?? "";
        public string EndModalSummaryText => _endStats?.Text ?? "";

        public void SetEndModalTabForJudge(bool showLedger) => SetEndModalTab(showLedger);
        public (bool Visible, bool TimelineColorblind, int LedgerRows, bool MinimapColorblind, bool RewardsBannerVisible) GetEndModalAuditForJudge() => (
            _endModal != null && _endModal.Visible,
            _endTimelineGraph != null && _endTimelineGraph.ColorblindMode,
            _endWarLedgerBox != null ? _endWarLedgerBox.GetChildCount() : 0,
            _minimap != null && _minimap.ColorblindMode,
            _endRewardsBanner != null && _endRewardsBanner.Visible);

        public void ShowEndModal(MatchStatus status, float elapsedSeconds, int activeMissionId = 0, SimulationWorld? world = null, IReadOnlyList<string>? rewards = null)
        {
            TryCloseInMatchChat();
            ResetPinHold();
            ResetBlessingOverlayState();
            if (status == MatchStatus.Playing && world != null && world.Status != MatchStatus.Playing)
            {
                status = (LocalFaction == FactionId.Enemy && world.Status is MatchStatus.Victory or MatchStatus.Defeat)
                    ? (world.Status == MatchStatus.Victory ? MatchStatus.Defeat : MatchStatus.Victory)
                    : world.Status;
            }
            _activeTopModal = null;
            _modalReturnStack.Clear();
            _pauseSettingsOnly = false;
            HideCutscene();
            HideRadialWheel(restoreContext: false);
            ResetHudTooltipState();
            ClearToasts();
            ClearSubtitle();
            _pauseModal.Visible = false;
            if (_howToPlayModal != null) _howToPlayModal.Visible = false;
            if (_loreCodexModal != null) _loreCodexModal.Visible = false;
            if (_saveLoadModal != null) _saveLoadModal.Visible = false;
            if (_campaignModal != null) _campaignModal.Visible = false;
            if (_briefingModal != null) _briefingModal.Visible = false;
            if (_lanModal != null) _lanModal.Visible = false;
            if (_medalsModal != null) _medalsModal.Visible = false;
            if (_battleSetupModal != null) _battleSetupModal.Visible = false;
            if (_workshopModal != null) _workshopModal.Visible = false;
            if (_blessingOverlay != null) _blessingOverlay.Visible = false;
            _endModal.MoveToFront();
            _endModal.Visible = true;
            ApplyResponsiveModalsAndTitle();
            _toastLane?.MoveToFront();
            PositionSubtitleAboveDocks();
            bool won = status == MatchStatus.Victory;
            string rank = world != null ? world.ComputeMatchRating(status, LocalFaction) : (won ? "A" : "B");
            if (world != null && world.IsSurvivalMode)
            {
                _endTitle.Text = "SURVIVAL COMPLETE";
                _endTitle.AddThemeColorOverride("font_color", (rank == "S" || rank == "A") ? new Color(1f, 0.86f, 0.36f) : new Color(0.76f, 0.82f, 0.92f));
            }
            else
            {
                _endTitle.Text = won ? "VICTORY" : "DEFEAT";
                _endTitle.AddThemeColorOverride("font_color", won ? new Color(1f, 0.86f, 0.36f) : CbNegativeCol);
            }
            if (_endRankBadgeLbl != null)
            {
                _endRankBadgeLbl.Text = $"RANK [{rank}]";
                _endRankBadgeLbl.AddThemeColorOverride("font_color",
                    rank == "S" ? new Color(1f, 0.88f, 0.30f)
                    : (rank == "A" ? CbPositiveCol
                    : (rank == "C" ? CbNegativeCol : new Color(0.84f, 0.86f, 0.92f))));
            }
            string timeStr = $"{(int)(elapsedSeconds / 60f):00}:{(int)(elapsedSeconds % 60f):00}";
            RaceId myEndRace = world?.GetFaction(LocalFaction).Race ?? RaceId.IronCrown;
            RaceId foeEndRace = world?.GetFaction(LocalFaction == FactionId.Player ? FactionId.Enemy : FactionId.Player).Race ?? RaceId.IronCrown;
            string myBaseName = myEndRace == RaceId.XenoHive ? "Overhive" : "stronghold";
            string foeBaseName = foeEndRace == RaceId.XenoHive ? "Enemy Overhive" : "Enemy stronghold";
            string summary;
            if (world != null && world.IsTutorialMode)
                summary = won ? $"Tutorial complete in {timeStr}." : $"Tutorial ended after {timeStr}.";
            else if (world != null && world.IsSurvivalMode)
                summary = world.SurvivalWave <= 0
                    ? $"Fell on Wave 1 ({timeStr})."
                    : $"Survived {world.SurvivalWave} {(world.SurvivalWave == 1 ? "wave" : "waves")} ({timeStr}).";
            else if (won && world != null && world.ActiveMissionId > 0 && world.ActiveMissionGoalKind != MissionGoalKind.DestroyStronghold)
                summary = $"Objective complete in {timeStr}.";
            else
                summary = won ? $"{foeBaseName} fell in {timeStr}." : $"Your {myBaseName} fell after {timeStr}.";
            _endStats.Text = summary;
            bool narrowEnd = (_root != null && _root.Size.X > 10f ? _root.Size.X : 1280f) < 560f;
            if (_endReportGrid != null)
            {
                foreach (Node ch in _endReportGrid.GetChildren()) ch.QueueFree();
                void AddCell(string k, string v, Color vc)
                {
                    var pc = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    Color cardBorder = vc.Lerp(new Color(0.76f, 0.62f, 0.30f), 0.45f);
                    cardBorder.A = 0.56f;
                    pc.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.055f, 0.068f, 0.115f, 0.94f), cardBorder, 1, narrowEnd ? 6 : 10, narrowEnd ? 6 : 8));
                    var vb = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
                    var kl = new Label { Text = k, HorizontalAlignment = HorizontalAlignment.Center, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
                    kl.AddThemeFontOverride("font", _fontBold); kl.AddThemeFontSizeOverride("font_size", narrowEnd ? 10 : 11); kl.AddThemeColorOverride("font_color", new Color(0.68f, 0.78f, 0.92f));
                    var vl = new Label { Text = v, HorizontalAlignment = HorizontalAlignment.Center, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
                    vl.AddThemeFontOverride("font", _fontTitle); vl.AddThemeFontSizeOverride("font_size", narrowEnd ? 12 : 15); vl.AddThemeColorOverride("font_color", vc);
                    vb.AddChild(kl); vb.AddChild(vl); pc.AddChild(vb); _endReportGrid.AddChild(pc);
                }
                string diffTxt = world == null ? "VETERAN"
                    : (world.IsSurvivalMode ? "ENDLESS"
                    : (world.IsTutorialMode ? "TUTORIAL"
                    : (world.ActiveMissionId > 0
                        ? (world.Difficulty == SkirmishDifficulty.Squire ? "STORY I" : (world.Difficulty == SkirmishDifficulty.Forsaken ? "FORSAKEN III" : "VETERAN II"))
                        : (world.Difficulty == SkirmishDifficulty.Squire ? "SQUIRE" : (world.Difficulty == SkirmishDifficulty.Forsaken ? "FORSAKEN" : "LORD")))));
                AddCell("TIME & DIFFICULTY", $"{timeStr} • {diffTxt}", new Color(0.98f, 0.88f, 0.48f));
                var st = world != null ? world.GetFactionStats(LocalFaction) : (Timber: 0, Ore: 0, Slain: 0, Razed: 0, Trained: 0, PeakArmy: 0);
                AddCell("HARVESTED", world != null ? $"{st.Timber} Timb / {st.Ore} Ore" : "—", CbPositiveCol);
                AddCell("COMBAT LEDGER", world != null ? $"{st.Slain} Slain • {st.Razed} Razed" : "—", CbNegativeCol);
                AddCell("PEAK ARMY & TRAINED", world != null ? $"Peak {st.PeakArmy} • {st.Trained} Built" : "—", new Color(0.58f, 0.86f, 1f));
                var mvp = world != null ? world.GetHeroMvpSummary(LocalFaction) : (Name: "None", Level: 0, Kills: 0);
                string mvpLabel = mvp.Level > 0 ? "HERO MVP" : (mvp.Kills > 0 ? "VETERAN MVP" : "HERO MVP");
                string mvpVal = mvp.Level > 0 ? $"{mvp.Name} • Lv.{mvp.Level}" : (mvp.Kills > 0 ? $"{mvp.Name} • {mvp.Kills}K" : "No Hero Ascended");
                AddCell(mvpLabel, mvpVal, new Color(0.98f, 0.82f, 0.32f));
                string sqLabel = (world != null && world.IsSurvivalMode) ? "SURVIVAL RUN" : ((world != null && world.SideQuestActive) ? "BONUS QUEST" : "MODE");
                string sqTxt = (world != null && world.IsSurvivalMode)
                    ? $"W{world.SurvivalWave} • {world.SurvivalScore} PTS"
                    : ((world != null && world.IsTutorialMode) ? "TUTORIAL"
                    : ((world != null && world.SideQuestActive) ? (world.SideQuestCompleted ? "CLEARED!" : "INCOMPLETE") : "SKIRMISH"));
                AddCell(sqLabel, sqTxt, (world != null && (world.SideQuestCompleted || world.IsSurvivalMode)) ? CbPositiveCol : new Color(0.76f, 0.80f, 0.88f));
            }
            if (_endTimelineGraph != null)
            {
                _endTimelineGraph.ColorblindMode = _colorblindMode;
                _endTimelineGraph.SetData(world?.Timeline, _fontBold, LocalFaction);
            }
            if (_endWarLedgerBox != null)
            {
                foreach (Node ch in _endWarLedgerBox.GetChildren()) ch.QueueFree();
                if (world != null)
                {
                    float ledgerNameW = narrowEnd ? 88f : 150f;
                    float ledgerRowNameW = narrowEnd ? 62f : 122f;
                    float ledgerNumW = narrowEnd ? 38f : 68f;
                    int ledgerFont = narrowEnd ? 11 : 12;
                    int rowPadX = narrowEnd ? 4 : 8;
                    var rows = world.GetTopWarLedgerEntries(LocalFaction, 6);
                    var hdrPanel = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    hdrPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.08f, 0.09f, 0.15f, 0.96f), new Color(0.86f, 0.70f, 0.30f, 0.55f), 1, rowPadX, 3));
                    var hdrRow = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    void AddH(string t, float expand) { var l = new Label { Text = t, SizeFlagsHorizontal = expand > 0 ? Control.SizeFlags.ExpandFill : Control.SizeFlags.Fill, CustomMinimumSize = new Vector2(expand > 0 ? ledgerNameW : ledgerNumW, 18), HorizontalAlignment = expand > 0 ? HorizontalAlignment.Left : HorizontalAlignment.Center, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis }; l.AddThemeFontOverride("font", _fontBold); l.AddThemeFontSizeOverride("font_size", narrowEnd ? 10 : 11); l.AddThemeColorOverride("font_color", new Color(0.96f, 0.84f, 0.44f)); hdrRow.AddChild(l); }
                    AddH(narrowEnd ? "UNIT" : "UNIT CLASS", 1); AddH(narrowEnd ? "BLT" : "TRAINED", 0); AddH(narrowEnd ? "K" : "KILLS", 0); AddH(narrowEnd ? "L" : "LOST", 0); AddH("K/D", 0);
                    hdrPanel.AddChild(hdrRow);
                    _endWarLedgerBox.AddChild(hdrPanel);
                    if (rows.Count == 0)
                    {
                        var empty = new Label { Text = "No unit combat telemetry recorded yet.", HorizontalAlignment = HorizontalAlignment.Center };
                        empty.AddThemeFontOverride("font", _fontSemi); empty.AddThemeFontSizeOverride("font_size", 12);
                        empty.AddThemeColorOverride("font_color", new Color(0.72f, 0.76f, 0.84f));
                        _endWarLedgerBox.AddChild(empty);
                    }
                    else
                    {
                        for (int ri = 0; ri < rows.Count; ri++)
                        {
                            var r = rows[ri];
                            float kd = r.Lost > 0 ? (float)r.Kills / r.Lost : r.Kills;
                            var rowPanel = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                            Color rowBg = ri == 0 ? new Color(0.11f, 0.095f, 0.065f, 0.94f)
                                : (ri % 2 == 0 ? new Color(0.055f, 0.065f, 0.105f, 0.88f) : new Color(0.042f, 0.050f, 0.082f, 0.82f));
                            Color rowBorder = ri == 0 ? new Color(0.92f, 0.76f, 0.30f, 0.58f)
                                : (ri % 2 == 0 ? new Color(0.36f, 0.42f, 0.58f, 0.24f) : new Color(0.30f, 0.36f, 0.50f, 0.18f));
                            rowPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(rowBg, rowBorder, 1, rowPadX, 2));
                            var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                            var tex = SpriteVault.ForUnitType(r.Type);
                            if (tex != null) row.AddChild(new TextureRect { Texture = tex, CustomMinimumSize = new Vector2(narrowEnd ? 18 : 22, narrowEnd ? 18 : 22), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
                            void AddC(string t, float expand, Color col) { var l = new Label { Text = t, SizeFlagsHorizontal = expand > 0 ? Control.SizeFlags.ExpandFill : Control.SizeFlags.Fill, CustomMinimumSize = new Vector2(expand > 0 ? ledgerRowNameW : ledgerNumW, 22), HorizontalAlignment = expand > 0 ? HorizontalAlignment.Left : HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis }; l.AddThemeFontOverride("font", _fontSemi); l.AddThemeFontSizeOverride("font_size", ledgerFont); l.AddThemeColorOverride("font_color", col); row.AddChild(l); }
                            AddC(GameCatalog.GetUnit(r.Type).Name, 1, new Color(0.92f, 0.94f, 0.98f));
                            AddC(r.Trained.ToString(), 0, new Color(0.68f, 0.86f, 1f));
                            AddC(r.Kills.ToString(), 0, CbPositiveCol);
                            AddC(r.Lost.ToString(), 0, CbNegativeCol);
                            AddC(kd.ToString("F1"), 0, new Color(1f, 0.88f, 0.42f));
                            rowPanel.AddChild(row);
                            _endWarLedgerBox.AddChild(rowPanel);
                        }
                    }
                    // Tactical Accolades gilded medal pills
                    var acc = new List<string>();
                    var accSt = world.GetFactionStats(LocalFaction);
                    var accExt = world.GetFactionAccoladeStats(LocalFaction);
                    if (accExt.Bosses >= 1) acc.Add($"Boss Slayer ({accExt.Bosses})");
                    if (accExt.Relics >= 2) acc.Add($"Relic Hunter ({accExt.Relics})");
                    if (accExt.Beacons >= 1) acc.Add($"Relay Warden ({accExt.Beacons})");
                    if (accSt.Razed >= 3) acc.Add($"Siege Breaker ({accSt.Razed})");
                    if (accSt.Slain >= 15) acc.Add($"Master Tactician ({accSt.Slain}K)");
                    if (accExt.Damage >= 1500f) acc.Add($"Warforged ({(int)accExt.Damage} DMG)");
                    if (acc.Count > 0)
                    {
                        var medalFlow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                        medalFlow.AddThemeConstantOverride("h_separation", 6);
                        medalFlow.AddThemeConstantOverride("v_separation", 4);
                        for (int ai = 0; ai < acc.Count; ai++)
                        {
                            var mp = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
                            mp.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.12f, 0.095f, 0.045f, 0.94f), new Color(0.96f, 0.80f, 0.30f, 0.68f), 1, 8, 2));
                            var al = new Label { Text = acc[ai], HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
                            al.AddThemeFontOverride("font", _fontBold);
                            al.AddThemeFontSizeOverride("font_size", narrowEnd ? 10 : 11);
                            al.AddThemeColorOverride("font_color", new Color(1f, 0.86f, 0.36f));
                            mp.AddChild(al);
                            medalFlow.AddChild(mp);
                        }
                        _endWarLedgerBox.AddChild(medalFlow);
                    }
                }
            }
            SetEndModalTab(showLedger: false);
            if (_endRewardsBanner != null && _endRewardsLbl != null)
            {
                if (rewards != null && rewards.Count > 0)
                {
                    _endRewardsLbl.Text = "PROGRESSION & REWARDS:  " + string.Join("   •   ", rewards);
                    _endRewardsBanner.Visible = true;
                }
                else
                {
                    _endRewardsBanner.Visible = false;
                }
            }
            if (_endEpilogueLbl != null)
            {
                var ms = activeMissionId > 0 ? CampaignCatalog.GetMission(activeMissionId) : null;
                if (won && ms != null && !string.IsNullOrEmpty(ms.VictoryEpilogue))
                {
                    _endEpilogueLbl.Text = $"\"{ms.VictoryEpilogue}\"";
                    _endEpilogueLbl.Visible = true;
                    OnPlayLoreVoice?.Invoke(myEndRace == RaceId.XenoHive ? "hivemind_victory" : "lore_victory_chronicler");
                }
                else
                {
                    _endEpilogueLbl.Visible = false;
                }
            }
            if (_nextMissionBtn != null)
            {
                bool tutorialWin = won && world != null && world.IsTutorialMode;
                bool hasNext = activeMissionId > 0 && activeMissionId != 8 && activeMissionId < CampaignCatalog.Missions.Length;
                bool arcFinale = won && (activeMissionId == 8 || activeMissionId == 16);
                _nextMissionBtn.Visible = tutorialWin || (won && hasNext) || arcFinale;
                if (tutorialWin)
                    _nextMissionBtn.Text = "START CAMPAIGN";
                else if (arcFinale)
                    _nextMissionBtn.Text = activeMissionId == 8 ? "BEGIN XENO ARC" : "BEGIN CROWN ARC";
                else
                    _nextMissionBtn.Text = "NEXT MISSION";
            }
        }

        public void SetModeBanner(string? text)
        {
            bool show = !string.IsNullOrEmpty(text);
            _bannerPanel.Visible = show;
            if (show) _modeBanner.Text = text!;
            Vector2 vp = GetViewport().GetVisibleRect().Size;
            bool compactView = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || vp.X < 1100f || vp.Y < 560f;
            if (show && compactView && !_toolsHidden)
                _autoHiddenForPlacement = true;
            else if (!show)
                _autoHiddenForPlacement = false;
            ApplyToolsVisibility();
            int mmH = vp.Y < 520f ? 106 : (vp.X < 1180f ? 128 : (vp.X >= 1760f ? 172 : 152));
            ApplyOverlaySafeZones(Math.Max(480f, vp.X), Math.Max(320f, vp.Y), vp.Y < 520f, mmH);
        }

        public void UpdateSelection(int unitId, int buildingId, int squadId, IReadOnlyList<int>? multiIds = null)
        {
            _selectedUnitId = unitId; _selectedBuildingId = buildingId; _selectedSquadId = squadId;
            _selectedUnitIds.Clear();
            if (multiIds != null)
                for (int i = 0; i < multiIds.Count; i++) _selectedUnitIds.Add(multiIds[i]);
            bool hasSel = unitId >= 0 || buildingId >= 0 || squadId >= 0 || _selectedUnitIds.Count > 0;
            if (hasSel)
            {
                float vpW = Math.Max(480f, GetViewport().GetVisibleRect().Size.X);
                bool phoneMode = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || vpW < 1040f;
                // On phone screens, do NOT auto-re-pop CMD on unit tap (saves screen space; long-press Quick Menu & CMD + remain 1-tap away!).
                if (!phoneMode)
                {
                    _contextCollapsed = false;
                    _toolsHidden = false;
                }
                ApplyToolsVisibility();
            }
            RefreshContextDock(force: true);
        }

        public void Refresh(float simSpeed, bool showZones)
        {
            if (_world == null) return;
            var p = _world.GetFaction(LocalFaction);
            if (_hudChromeRace != p.Race)
                ApplyFactionHudChrome(p.Race);
            int tInc = LocalFaction == FactionId.Player ? _world.PlayerTimberIncomePerMin : _world.EnemyTimberIncomePerMin;
            int oInc = LocalFaction == FactionId.Player ? _world.PlayerOreIncomePerMin : _world.EnemyOreIncomePerMin;
            float vpTopW = GetViewport().GetVisibleRect().Size.X;
            bool wideTop = vpTopW >= 1360f;
            int topResHash = HashCode.Combine(p.Timber, p.Ore, tInc, oInc, wideTop);
            if (topResHash != _lastTopResHash)
            {
                _lastTopResHash = topResHash;
                _resTimber.Text = (wideTop && tInc > 0) ? $"{p.Timber} +{tInc}" : $"{p.Timber}";
                _resOre.Text = (wideTop && oInc > 0) ? $"{p.Ore} +{oInc}" : $"{p.Ore}";
                if (_timberWell != null) _timberWell.TooltipText = $"Timber: {p.Timber}\nIncome: ~{tInc}/min (30s avg)";
                if (_oreWell != null) _oreWell.TooltipText = $"Ore: {p.Ore}\nIncome: ~{oInc}/min (30s avg)";
            }
            _isSupplyBlocked = p.PopFree == 0;
            int popHash = HashCode.Combine(p.PopUsed, p.PopCap, p.PopFree, p.AliveUnits, p.QueuedUnits, p.ConstructedHovels, p.KeepTier, HashCode.Combine(p.MasonryUpgradeLevel, (int)p.Race, _colorblindMode));
            if (popHash != _lastPopHash)
            {
                _lastPopHash = popHash;
                _resPop.Text = p.PopFree > 0 ? $"{p.PopUsed}/{p.PopCap} (+{p.PopFree})" : $"{p.PopUsed}/{p.PopCap} FULL";
                Color popCol = p.PopFree == 0 ? CbNegativeCol
                    : (p.PopFree == 1 ? new Color(1f, 0.80f, 0.30f) : new Color(0.90f, 0.96f, 1f));
                _resPop.AddThemeColorOverride("font_color", popCol);
                string hovelBonus = p.MasonryUpgradeLevel >= 2 ? $" (+2 {GameCatalog.GetUpgradeShortName(UpgradeKind.FortifiedMasonry, p.Race)})" : "";
                string baseName = p.Race == RaceId.XenoHive ? "Overhive" : "Keep";
                string houseName = p.Race == RaceId.XenoHive ? "Brood Pits" : "Hovels";
                int basePop = 6 + (p.KeepTier - 1) * 3;
                int wrkCnt = 0, armyCnt = 0, heroCnt = 0;
                for (int ui = 0; ui < _world.Units.Count; ui++)
                {
                    var lu = _world.Units[ui];
                    if (!lu.IsAlive || lu.Faction != LocalFaction) continue;
                    if (lu.IsWorker && !lu.IsMilitia) wrkCnt++;
                    else if (lu.IsHero) heroCnt++;
                    else armyCnt++;
                }
                _popWell.TooltipText = $"Population — Alive: {p.AliveUnits} • Queued: {p.QueuedUnits}\nBreakdown: {wrkCnt} Workers • {armyCnt} Army • {heroCnt} Heroes\nLimit: {p.PopCap} ({baseName} +{basePop}, {p.ConstructedHovels} {houseName}{hovelBonus})\nFree Recruit Slots: {p.PopFree}";
                string supplyHouse = p.Race == RaceId.XenoHive ? "Brood Pit" : "Hovel";
                string supplyHouseAction = p.Race == RaceId.XenoHive ? "Morph a Brood Pit" : "Build a Hovel";
                _trainSupplyLbl.Text = p.PopFree > 0
                    ? $"Alive: {p.AliveUnits}{(p.QueuedUnits > 0 ? $" (+{p.QueuedUnits} Q)" : "")}  •  Cap: {p.PopCap}  •  +{p.PopFree} Free  ({p.ConstructedHovels} {supplyHouse}{(p.ConstructedHovels == 1 ? "" : "s")})"
                    : $"SUPPLY FULL ({p.PopUsed}/{p.PopCap}) — {supplyHouseAction} (+{(p.MasonryUpgradeLevel >= 2 ? 7 : 5)} Pop)!";
                _trainSupplyLbl.AddThemeColorOverride("font_color", p.PopFree == 0 ? new Color(1f, 0.42f, 0.36f)
                    : (p.PopFree == 1 ? new Color(1f, 0.84f, 0.36f) : new Color(0.68f, 0.94f, 0.72f)));
            }
            int dnHash = HashCode.Combine(_world.IsNight, (int)_world.CurrentWeather);
            if (dnHash != _lastDayNightHash)
            {
                _lastDayNightHash = dnHash;
                string tod = _world.IsNight ? "NIGHT" : "DAY";
                string wn = GameCatalog.GetWeatherName(_world.CurrentWeather);
                _dayNightLbl.Text = $"{tod} • {wn}";
                if (_dayNightIcon != null)
                {
                    _dayNightIcon.Texture = (_world.CurrentWeather == WeatherKind.Rain || _world.CurrentWeather == WeatherKind.Storm)
                        ? (SpriteVault.IconWeatherRain ?? (_world.IsNight ? SpriteVault.IconMoon : SpriteVault.IconSun))
                        : (_world.IsNight ? (SpriteVault.IconMoon ?? SpriteVault.IconSun) : (SpriteVault.IconSun ?? SpriteVault.IconMoon));
                }
                Color dnc = _world.CurrentWeather switch
                {
                    WeatherKind.Storm => new Color(0.76f, 0.72f, 1.0f),
                    WeatherKind.Rain => new Color(0.58f, 0.84f, 1.0f),
                    WeatherKind.Misty => new Color(0.78f, 0.90f, 0.88f),
                    _ => _world.IsNight ? new Color(0.68f, 0.80f, 1f) : new Color(1f, 0.90f, 0.50f)
                };
                _dayNightLbl.AddThemeColorOverride("font_color", dnc);
                if (_dayNightWell != null)
                {
                    string wxFx = _world.CurrentWeather switch
                    {
                        WeatherKind.Storm => "Heavy storm — crackling lightning & wind-swept rain.",
                        WeatherKind.Rain => "Steady rain — softened dust & puddle ripples.",
                        WeatherKind.Misty => "Drifting mist — atmospheric low-visibility shroud.",
                        _ => "Clear skies — crisp battlefield visibility."
                    };
                    string todFx = _world.IsNight ? "Night — torches lit & Stealth/Ambush bonus active!" : "Day — full sunlight visibility.";
                    _dayNightWell.TooltipText = $"{tod} • {wn}\n{todFx}\n{wxFx}";
                }
            }
            int timerSec = (int)_world.ElapsedTime;
            if (timerSec != _lastTimerSec)
            {
                _lastTimerSec = timerSec;
                _timerLabel.Text = $"{timerSec / 60:00}:{timerSec % 60:00}";
                if (_timerWell != null)
                    _timerWell.TooltipText = $"Match Time: {_timerLabel.Text}\nSpeed: {(simSpeed <= 0.01f ? "Paused" : $"{simSpeed:0.##}×")}";
            }
            int idleCnt = _world.CountIdleWorkers(LocalFaction);
            _lastIdleCount = idleCnt;
            bool phoneModeIdle = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || vpTopW < 1040f;
            if (_idleBtn != null)
            {
                bool idleVis = !phoneModeIdle && idleCnt > 0 && !_replayModeActive && !_editorModeActive && !_spectatorModeActive;
                if (_idleBtn.Visible != idleVis) _idleBtn.Visible = idleVis;
            }
            if (_compactIdleBtn != null)
            {
                bool cIdleVis = (_compactHudMode || vpTopW < 1040f) && _drawerCollapsed && idleCnt > 0 && !_toolsHidden && !_autoHiddenForPlacement && !_replayModeActive && !_editorModeActive && !_spectatorModeActive;
                if (_compactIdleBtn.Visible != cIdleVis) _compactIdleBtn.Visible = cIdleVis;
            }
            int idleUiHash = HashCode.Combine(idleCnt, (int)p.Race);
            if (idleUiHash != _lastIdleUiHash)
            {
                _lastIdleUiHash = idleUiHash;
                Texture2D? workerTex = p.Race == RaceId.XenoHive ? (SpriteVault.UnitXenoDrone ?? SpriteVault.IconTimber) : (SpriteVault.UnitPeasant ?? SpriteVault.IconTimber);
                if (_idleBtn != null && idleCnt > 0)
                {
                    string it = $"IDLE ×{idleCnt}";
                    if (_idleBtnLabel != null) _idleBtnLabel.Text = it;
                    else _idleBtn.Text = it;
                    if (_idleBtnIcon != null) _idleBtnIcon.Texture = workerTex;
                }
                if (_compactIdleBtn != null)
                {
                    if (_compactIdleBtnLbl != null) _compactIdleBtnLbl.Text = $"Zzz ×{idleCnt}";
                    if (_compactIdleBtnIcon != null) _compactIdleBtnIcon.Texture = workerTex;
                }
            }
            UpdateArmyButtonVisibility();
            if (_spectatorModeActive && _spectatorLbl != null)
            {
                int pArmy = _world.GetCombatArmyCount(FactionId.Player);
                int eArmy = _world.GetCombatArmyCount(FactionId.Enemy);
                int pInc = _world.PlayerTimberIncomePerMin + _world.PlayerOreIncomePerMin;
                int eInc = _world.EnemyTimberIncomePerMin + _world.EnemyOreIncomePerMin;
                int spHash = HashCode.Combine(
                    _world.Player.Race, _world.Enemy.Race,
                    _world.Player.Timber, _world.Player.Ore, _world.Enemy.Timber, _world.Enemy.Ore,
                    HashCode.Combine(pArmy, eArmy, _world.Player.PopUsed, _world.Player.PopCap, _world.Enemy.PopUsed, _world.Enemy.PopCap, pInc, eInc));
                if (spHash != _lastSpectatorHash)
                {
                    _lastSpectatorHash = spHash;
                    string pt = _world.Player.Race == RaceId.XenoHive ? "Xeno" : "Crown";
                    string et = _world.Enemy.Race == RaceId.XenoHive ? "Xeno" : "Crown";
                    int aDelta = pArmy - eArmy;
                    string aTag = aDelta == 0 ? "EVEN" : (aDelta > 0 ? $"+{aDelta} {pt}" : $"+{-aDelta} {et}");
                    int iDelta = pInc - eInc;
                    string iTag = iDelta == 0 ? "EVEN/m" : (iDelta > 0 ? $"+{iDelta}/m {pt}" : $"+{-iDelta}/m {et}");
                    _spectatorLbl.Text = $"LIVE  •  {pt}: {_world.Player.Timber} Timb / {_world.Player.Ore} Ore  Army {pArmy} ({_world.Player.PopUsed}/{_world.Player.PopCap})  {pInc}/m   |   {et}: {_world.Enemy.Timber} Timb / {_world.Enemy.Ore} Ore  Army {eArmy} ({_world.Enemy.PopUsed}/{_world.Enemy.PopCap})  {eInc}/m   •  DIFF {aTag} / {iTag}";
                    _spectatorLbl.TooltipText = "Live Spectator Telemetry — Army counts, resources, supply & rolling 30s income per minute";
                }
            }
            int dutyHash = HashCode.Combine(idleCnt, _hudIsXeno);
            if (_dutyIdleLbl != null && _lastDutyUiHash != dutyHash)
            {
                _lastDutyUiHash = dutyHash;
                _dutyIdleLbl.Text = _hudIsXeno
                    ? (idleCnt > 0 ? $"Idle Drones: {idleCnt}" : "All Drones are harvesting!")
                    : (idleCnt > 0 ? $"Lazy / Idle Peasants: {idleCnt}" : "All Peasants are busy!");
                _dutyIdleLbl.AddThemeColorOverride("font_color", idleCnt > 0 ? new Color(1f, 0.86f, 0.28f) : new Color(0.58f, 0.94f, 0.68f));
                _dutyFindIdleBtn.Disabled = idleCnt == 0;
                _dutyWorkAllBtn.Disabled = idleCnt == 0;
                _dutyFindIdleBtn.Modulate = idleCnt > 0 ? Colors.White : new Color(0.55f, 0.55f, 0.60f);
                _dutyWorkAllBtn.Modulate = idleCnt > 0 ? Colors.White : new Color(0.55f, 0.55f, 0.60f);
            }
            // Live subtle tab notification dots (show exact idle worker count on inactive DUTY tab so phone players never miss lazy workers!)
            SetTabBadge(_tabDutiesBtn, _activeTab != 4 && idleCnt > 0, idleCnt > 0 && _activeTab != 4 ? $"DUTY ({idleCnt})" : "DUTY");
            {
                int totalQueued = 0;
                float activeUpgRatio = -1f;
                for (int bi = 0; bi < _world.Buildings.Count; bi++)
                {
                    var bb = _world.Buildings[bi];
                    if (!bb.IsAlive || bb.Faction != LocalFaction) continue;
                    totalQueued += bb.TrainQueue.Count;
                    if (bb.ActiveUpgrade != UpgradeKind.None && bb.UpgradeRatio > activeUpgRatio)
                        activeUpgRatio = bb.UpgradeRatio;
                }
                var kp = _world.GetKeep(LocalFaction);
                bool trainReady = kp != null && kp.TrainQueue.Count == 0 && p.PopFree > 0 && p.Ore >= GameCatalog.GetUnit(p.Race == RaceId.XenoHive ? UnitType.Drone : UnitType.Peasant).TrainCostOre;
                if (_activeTab != 1 && totalQueued > 0)
                    SetTabBadge(_tabTrainBtn, false, IsPortraitPhoneLayout ? $"TRAIN({totalQueued})" : $"TRAIN ({totalQueued})");
                else
                    SetTabBadge(_tabTrainBtn, _activeTab != 1 && trainReady, "TRAIN");
                bool techReady = false;
                for (int tci = 0; tci < _techCards.Count && !techReady; tci++)
                {
                    var tk = _techCards[tci].Kind;
                    if (!_world.IsUpgradeUnlockedInCampaign(LocalFaction, tk)) continue;
                    int lv = p.GetUpgradeLevel(tk);
                    if (lv >= GameCatalog.GetMaxUpgradeLevel(tk)) continue;
                    if (_world.HasUpgradeInProgress(LocalFaction, tk)) continue;
                    var reqB = GameCatalog.GetUpgradeRequiredBuilding(tk, p.Race);
                    if (_world.GetBuildingOfType(LocalFaction, reqB, true) == null) continue;
                    var (ut, uo) = GameCatalog.GetUpgradeCost(tk, lv);
                    if (p.Timber >= ut && p.Ore >= uo) techReady = true;
                }
                if (_activeTab != 3 && activeUpgRatio >= 0f)
                {
                    int pct = (int)MathF.Round(activeUpgRatio * 100f);
                    SetTabBadge(_tabTechBtn, false, IsPortraitPhoneLayout ? $"TECH{pct}%" : $"TECH {pct}%");
                }
                else
                    SetTabBadge(_tabTechBtn, _activeTab != 3 && techReady, "TECH");
            }
            if ((_xenoSupplyLbl != null || _xenoHiveStatusLbl != null) && p.Race == RaceId.XenoHive)
            {
                int larva = 0, larvaCap = 0, xQueued = 0;
                float lt = 999f;
                for (int bi = 0; bi < _world.Buildings.Count; bi++)
                {
                    var bb = _world.Buildings[bi];
                    if (!bb.IsAlive || bb.Faction != LocalFaction) continue;
                    xQueued += bb.TrainQueue.Count;
                    if (bb.Type == BuildingType.Overhive && bb.IsConstructed)
                    {
                        larva += bb.LarvaCharges;
                        larvaCap += bb.LarvaCharges > 3 ? 4 : 3;
                        if (bb.LarvaCharges < 3 && bb.LarvaTimer < lt) lt = bb.LarvaTimer;
                    }
                }
                if (larvaCap == 0) larvaCap = 3;
                if (lt > 900f) lt = 0f;
                if (_xenoSupplyLbl != null)
                {
                    int xsHash = HashCode.Combine(p.PopUsed, p.PopCap, p.PopFree, xQueued, larva, larvaCap);
                    if (xsHash != _lastXenoSupplyHash)
                    {
                        _lastXenoSupplyHash = xsHash;
                        string qTag = xQueued > 0 ? $"  •  Q: {xQueued}" : "";
                        _xenoSupplyLbl.Text = p.PopFree > 0
                            ? $"Brood: {p.PopUsed}/{p.PopCap} (+{p.PopFree}){qTag}  •  Larva: {larva}/{larvaCap} (2×)"
                            : $"BROOD FULL ({p.PopUsed}/{p.PopCap}){qTag} — Morph Brood Pit!  •  Larva: {larva}/{larvaCap}";
                        _xenoSupplyLbl.AddThemeColorOverride("font_color", p.PopFree == 0 ? new Color(1f, 0.42f, 0.36f) : new Color(0.76f, 0.98f, 0.54f));
                    }
                }
                if (_xenoHiveStatusLbl != null)
                {
                    int ltSec = (int)MathF.Round(lt);
                    int xstHash = HashCode.Combine(p.KeepTier, larva, larvaCap, ltSec);
                    if (xstHash != _lastXenoStatusHash)
                    {
                        _lastXenoStatusHash = xstHash;
                        string tierName = GameCatalog.GetKeepTierName(p.KeepTier, RaceId.XenoHive);
                        _xenoHiveStatusLbl.Text = $"{tierName}  •  Larva: {larva}/{larvaCap} ({ltSec}s)  •  Bio-Creep: +18% Spd, +2 HP/s";
                    }
                }
            }
            if (_missionPill != null)
            {
                bool showPill = _world.ActiveMissionId > 0 || _world.IsSurvivalMode || _world.IsTutorialMode;
                bool pillChanged = _missionPill.Visible != showPill;
                _missionPill.Visible = showPill;
                if (showPill)
                {
                    int mpHash = HashCode.Combine(
                        _world.ActiveMissionId, _world.IsSurvivalMode, _world.IsTutorialMode,
                        _world.SideQuestActive, _world.SideQuestCompleted,
                        _world.SurvivalWave, (int)_world.SurvivalWaveTimer,
                        HashCode.Combine(
                            _world.TutorialStep, _world.ActiveBlessings.Count, _world.MissionRelicsCollectedCount,
                            _world.MissionTargetsDestroyedCount, _world.BeaconsCapturedCount, (int)_world.ElapsedTime,
                            HashCode.Combine(_world.ActiveStageIndex, _world.RescuedGarrisonsCount, _world.EscortArrivedCount, _world.StageBossesSlainCount, (int)_world.StageHoldElapsed, IsPortraitPhoneLayout)));
                    if (mpHash != _lastMissionPillHash || pillChanged)
                    {
                        _lastMissionPillHash = mpHash;
                        string stagePrefix = _world.ActiveStageCount > 1 ? $"[S{_world.ActiveStageIndex + 1}/{_world.ActiveStageCount}] " : "";
                        string progTxt = (_world.IsSurvivalMode && _world.SurvivalWave == 0)
                            ? _world.GetMissionProgressText().Replace("W0", "PREP", StringComparison.Ordinal)
                            : _world.GetMissionProgressText();
                        if (_world.IsSurvivalMode && _world.SurvivalScore == 0 && (IsPortraitPhoneLayout || _world.SurvivalWave == 0))
                            progTxt = progTxt.Replace("  •  0 PTS", "", StringComparison.Ordinal).Replace(" • 0 PTS", "", StringComparison.Ordinal);
                        string pText = (_world.IsSurvivalMode && IsPortraitPhoneLayout)
                            ? $"SURVIVAL  •  {progTxt}"
                            : $"{stagePrefix}{_world.ActiveMissionTitle}  •  {progTxt}";
                        if (_world.SideQuestActive)
                            pText += _world.SideQuestCompleted ? "  |  BONUS CLEARED" : $"  |  BONUS: {_world.SideQuestTitle}";
                        _missionPillLbl.Text = pText;
                        if (_world.IsSurvivalMode)
                        {
                            string bls;
                            if (_world.ActiveBlessings.Count > 0)
                            {
                                var sb = new System.Text.StringBuilder($"\nActive Blessings ({_world.ActiveBlessings.Count}): ");
                                for (int bi = 0; bi < _world.ActiveBlessings.Count; bi++)
                                {
                                    if (bi > 0) sb.Append(", ");
                                    sb.Append(SimulationWorld.GetBlessingMeta(_world.ActiveBlessings[bi]).Title);
                                }
                                bls = sb.ToString();
                            }
                            else bls = "\nNo War Blessings yet (first draft at Wave 2).";
                            _missionPill.TooltipText = $"Endless Survival — Next Wave: {_world.GetNextSurvivalWaveTheme()}{bls}";
                        }
                        else if (_world.IsTutorialMode)
                        {
                            _missionPill.TooltipText = $"Interactive Tutorial — {_world.GetTutorialObjectiveText()}\nClick to pan camera to the active step target!";
                        }
                        else if (_world.ActiveMissionId > 0)
                        {
                            var sqSpec = CampaignCatalog.GetSideQuest(_world.ActiveMissionId);
                            string sqTip = sqSpec != null
                                ? $"\nBONUS ({(_world.SideQuestCompleted ? "CLEARED" : "ACTIVE")}): {sqSpec.Description}\nReward: {sqSpec.RewardSummary}"
                                : "";
                            _missionPill.TooltipText = $"Objective: {_world.ActiveMissionObjective}{sqTip}\nClick to pan camera to objective / Side Quest!";
                        }
                    }
                }
                bool inSpecial = _replayModeActive || _editorModeActive || _spectatorModeActive;
                bool waveBtnChanged = false;
                if (_callWaveBtn != null)
                {
                    bool nextWaveVis = !inSpecial && showPill && _world.CanCallSurvivalWaveEarly;
                    waveBtnChanged = _callWaveBtn.Visible != nextWaveVis;
                    _callWaveBtn.Visible = nextWaveVis;
                    if (nextWaveVis && _lastCallWaveTipWave != _world.SurvivalWave)
                    {
                        _lastCallWaveTipWave = _world.SurvivalWave;
                        _callWaveBtn.TooltipText = $"Call Wave {_world.SurvivalWave + 1} ({_world.GetNextSurvivalWaveTheme()}) immediately for +50 Bonus Ore!";
                    }
                    else if (!nextWaveVis && _lastCallWaveTipWave != -1)
                    {
                        _lastCallWaveTipWave = -1;
                    }
                }
                if (pillChanged || waveBtnChanged)
                {
                    Vector2 vpNow = GetViewport().GetVisibleRect().Size;
                    int mmHNow = vpNow.Y < 520f ? 106 : (vpNow.X < 1180f ? 128 : (vpNow.X >= 1760f ? 172 : 152));
                    ApplyOverlaySafeZones(Math.Max(480f, vpNow.X), Math.Max(320f, vpNow.Y), vpNow.Y < 520f, mmHNow);
                }
            }
            if (_bossWardBar != null && _bossWardFill != null && _bossWardLbl != null)
            {
                bool modalOrCine = (_activeTopModal != null && _activeTopModal.Visible) || IsCutsceneVisible;
                var warded = !modalOrCine && _world.ActiveMissionId > 0 ? _world.GetWardedStronghold() : null;
                var objBoss = warded == null && !modalOrCine && _world.ActiveMissionId > 0 ? _world.GetPrimaryObjectiveBoss() : null;
                bool showBw = warded != null || objBoss != null;
                bool bwChanged = _bossWardBar.Visible != showBw;
                _bossWardBar.Visible = showBw;
                if (showBw)
                {
                    if (warded != null)
                    {
                        int pyl = _world.CountAliveWardPylons(warded.ShieldNodeGroupId);
                        int bwHash = HashCode.Combine(1, warded.Id, pyl);
                        if (_lastBossWardMode != 1)
                        {
                            _lastBossWardMode = 1;
                            _bossWardBar.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.05f, 0.06f, 0.12f, 0.90f), new Color(0.42f, 0.78f, 1.0f, 0.80f), 1, 8, 1));
                        }
                        if (bwHash != _lastBossWardHash || bwChanged)
                        {
                            _lastBossWardHash = bwHash;
                            _bossWardFill.Color = new Color(0.24f, 0.72f, 0.98f, 0.56f);
                            _bossWardFill.AnchorRight = Math.Clamp(pyl / 3f, 0.2f, 1.0f);
                            _bossWardLbl.Text = $"WARD SHIELD  •  {pyl} PYLON{(pyl == 1 ? "" : "S")} REMAINING";
                        }
                    }
                    else if (objBoss != null)
                    {
                        int modeKey = _colorblindMode ? 3 : 2;
                        if (_lastBossWardMode != modeKey)
                        {
                            _lastBossWardMode = modeKey;
                            Color bCol = _colorblindMode ? new Color(1f, 0.68f, 0.16f, 0.85f) : new Color(0.96f, 0.34f, 0.28f, 0.82f);
                            _bossWardBar.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.08f, 0.05f, 0.06f, 0.92f), bCol, 1, 8, 1));
                        }
                        int bwHash = HashCode.Combine(2, objBoss.Id, (int)objBoss.Hp, (int)objBoss.MaxHp, _colorblindMode);
                        if (bwHash != _lastBossWardHash || bwChanged)
                        {
                            _lastBossWardHash = bwHash;
                            _bossWardFill.Color = _colorblindMode ? new Color(0.95f, 0.56f, 0.12f, 0.66f) : new Color(0.86f, 0.22f, 0.20f, 0.62f);
                            _bossWardFill.AnchorRight = Math.Clamp(objBoss.HpRatio, 0.02f, 1.0f);
                            _bossWardLbl.Text = $"BOSS: {(string.IsNullOrEmpty(objBoss.Name) ? objBoss.Spec.Name : objBoss.Name).ToUpperInvariant()}  •  {(int)MathF.Ceiling(objBoss.Hp)}/{(int)MathF.Ceiling(objBoss.MaxHp)}";
                        }
                    }
                }
                if (bwChanged)
                {
                    Vector2 vpNow = GetViewport().GetVisibleRect().Size;
                    int mmHNow = vpNow.Y < 520f ? 106 : (vpNow.X < 1180f ? 128 : (vpNow.X >= 1760f ? 172 : 152));
                    ApplyOverlaySafeZones(Math.Max(480f, vpNow.X), Math.Max(320f, vpNow.Y), vpNow.Y < 520f, mmHNow);
                }
            }
            bool inSpecialMode = _replayModeActive || _editorModeActive || _spectatorModeActive;
            RefreshBlessingOverlay();
            var (alertTimer, _, alertCat) = _world.GetAlertState(LocalFaction);
            _alertBtn.Visible = !inSpecialMode && alertTimer > 0.1f;
            if (_alertBtn.Visible)
            {
                bool xenoAlert = p.Race == RaceId.XenoHive;
                var (tag, tip, col) = alertCat switch
                {
                    AlertCategory.Keep => (xenoAlert ? "HIVE!" : "KEEP!", xenoAlert ? "Jump to Overhive under siege" : "Jump to Keep under siege", _colorblindMode ? new Color(1f, 0.62f, 0.10f) : new Color(1f, 0.20f, 0.22f)),
                    AlertCategory.Workers => (xenoAlert ? "DRN!" : "WRK!", xenoAlert ? "Jump to Drones under attack" : "Jump to Peasants under attack", new Color(1f, 0.78f, 0.20f)),
                    AlertCategory.Hero => ("HERO!", "Jump to wounded Hero in danger", new Color(1f, 0.44f, 0.90f)),
                    AlertCategory.Expansion => ("OUTP!", xenoAlert ? "Jump to Hive Outpost under assault" : "Jump to Outpost under assault", new Color(1f, 0.54f, 0.18f)),
                    AlertCategory.Army => (xenoAlert ? "BROOD!" : "ARMY!", xenoAlert ? "Jump to engaged Brood" : "Jump to engaged Army", new Color(1f, 0.48f, 0.42f)),
                    _ => (xenoAlert ? "NEST!" : "BASE!", xenoAlert ? "Jump to Hive Nest under attack" : "Jump to Settlement under attack", _colorblindMode ? new Color(1f, 0.68f, 0.16f) : new Color(0.98f, 0.36f, 0.34f))
                };
                _alertBtn.Text = tag;
                _alertBtn.TooltipText = tip;
                _alertBaseCol = col;
                _alertIsCritical = alertCat is AlertCategory.Keep or AlertCategory.Hero;
                _alertBtn.Modulate = col;
                _alertBtn.CustomMinimumSize = new Vector2(52, 44);
            }
            _zonesBtn.Text = showZones ? "ZONE" : "ZONE ×";

            bool isPaused = simSpeed <= 0.01f;
            if (!isPaused) _lastNonPauseSpeed = simSpeed;
            _pauseBtn.Text = isPaused ? ">" : "||";
            _pauseBtn.Modulate = isPaused ? new Color(1f, 0.84f, 0.34f) : Colors.White;
            float shownSpd = isPaused ? _lastNonPauseSpeed : simSpeed;
            _cycleSpeedBtn.Text = shownSpd < 0.6f ? ".35×" : (shownSpd > 1.75f ? "2×" : (shownSpd > 1.25f ? "1.5×" : "1×"));
            _cycleSpeedBtn.Modulate = Math.Abs(shownSpd - 1f) > 0.1f ? new Color(0.68f, 0.94f, 1f) : Colors.White;

            _cmdBtn.Visible = !inSpecialMode && !IsPortraitPhoneLayout && _world.GetCommander(LocalFaction) != null;
            float realCoW = GetViewport().GetVisibleRect().Size.X;
            float coVpW = Math.Max(480f, realCoW);
            bool portraitTight = IsPortraitPhoneLayout;
            _squadScratch.Clear();
            for (int si = 0; si < _world.Squads.Count; si++)
                if (_world.Squads[si].Faction == LocalFaction) _squadScratch.Add(_world.Squads[si]);
            for (int ci = 0; ci < _coBtns.Length; ci++)
            {
                bool vis = !inSpecialMode && ci < _squadScratch.Count && (ci == 0 ? !portraitTight : coVpW >= 1020f);
                _coBtns[ci].Visible = vis;
                if (vis)
                {
                    Color sc = WorldRenderer.GetSquadColor(_squadScratch[ci].ColorIndex, _colorblindMode);
                    Color coMod = _hudIsXeno ? sc.Lerp(new Color(0.94f, 0.86f, 1.0f), 0.48f) : sc;
                    _coBtns[ci].Modulate = _squadScratch[ci].Id == _selectedSquadId ? coMod.Lightened(0.28f) : coMod;
                }
            }
            if (_dayNightWell != null)
            {
                int visibleCos = 0;
                for (int ci = 0; ci < _coBtns.Length; ci++) if (_coBtns[ci].Visible) visibleCos++;
                int crowdedCount = (_cmdBtn.Visible ? 1 : 0) + visibleCos + (_alertBtn.Visible ? 1 : 0) + (_idleBtn != null && _idleBtn.Visible ? 1 : 0);
                float vpW = GetViewport().GetVisibleRect().Size.X;
                _dayNightWell.Visible = vpW >= 1160f && !(vpW < 1460f && crowdedCount >= 5);
            }

            // Live affordability & tech-tree dependency lock tinting on Build Sprite Cards (zero-alloc HashCode guard!)
            // In Campaign missions, HIDE buildings that haven't been unlocked yet to keep future tech a surprise!
            var buildHc = new HashCode();
            buildHc.Add(_activeTab); buildHc.Add(p.Race); buildHc.Add(p.Timber); buildHc.Add(p.Ore);
            buildHc.Add(p.KeepTier); buildHc.Add(_world.Buildings.Count); buildHc.Add(_activePlacingType);
            buildHc.Add(_world.ActiveMissionId); buildHc.Add(_world.ActiveAllowedBuildingsMask);
            int buildHash = buildHc.ToHashCode();
            if (buildHash != _lastBuildCardsHash)
            {
                _lastBuildCardsHash = buildHash;
                for (int i = 0; i < _buildCards.Count; i++)
                {
                    var card = _buildCards[i];
                    bool campUnlocked = _world.IsBuildingUnlockedInCampaign(LocalFaction, card.Type);
                    card.Button.Visible = campUnlocked;
                    if (!campUnlocked) continue;
                    var spec = GameCatalog.GetBuilding(card.Type);
                    bool hasReq = _world.HasBuildingRequirement(LocalFaction, card.Type, out string reqMsg);
                    bool canAfford = p.Timber >= spec.CostTimber && p.Ore >= spec.CostOre;
                    bool isActive = _activePlacingType.HasValue && _activePlacingType.Value == card.Type;
                    if (!hasReq)
                    {
                        bool laterMission = reqMsg.Contains("later campaign", StringComparison.OrdinalIgnoreCase);
                        string shortReq = laterMission ? "LOCKED" : GameCatalog.GetBuildingRequirementText(card.Type);
                        card.CostRow.Visible = false;
                        card.CostLabel.Visible = true;
                        card.CostLabel.Text = shortReq.Length > 14 ? shortReq.Replace("Need Stronghold", "T2") : shortReq;
                        card.CostLabel.AddThemeColorOverride("font_color", laterMission ? new Color(1f, 0.62f, 0.42f) : new Color(0.90f, 0.66f, 0.50f));
                        string unlockTip = GameCatalog.GetBuildingUnlocksSummary(card.Type);
                        card.Button.TooltipText = $"{spec.Name} — LOCKED ({reqMsg})\nCost: {spec.CostTimber} Timb • {spec.CostOre} Ore{(unlockTip.Length > 0 ? $"\nUnlocks: {unlockTip}" : "")}";
                        if (!isActive) card.Button.Modulate = new Color(0.58f, 0.54f, 0.62f);
                    }
                    else
                    {
                        card.CostLabel.Visible = false;
                        card.CostRow.Visible = true;
                        if (card.TimberLabel != null)
                        {
                            card.TimberLabel.Text = spec.CostTimber.ToString();
                            card.TimberLabel.AddThemeColorOverride("font_color", p.Timber >= spec.CostTimber ? new Color(0.84f, 0.96f, 0.72f) : new Color(1f, 0.40f, 0.36f));
                        }
                        if (card.OreLabel != null)
                        {
                            card.OreLabel.Text = spec.CostOre.ToString();
                            card.OreLabel.AddThemeColorOverride("font_color", p.Ore >= spec.CostOre ? new Color(1f, 0.88f, 0.48f) : new Color(1f, 0.40f, 0.36f));
                        }
                        string extraTip = "";
                        if (spec.PopBonus > 0) extraTip += $"\n+{spec.PopBonus} Pop Supply";
                        if (spec.IsDropOff) extraTip += "\nResource Drop-off";
                        if (spec.SelfRegen > 0f) extraTip += $"\nSelf-Heal: {spec.SelfRegen:0.#}/s";
                        if (spec.AttackDamage > 0f) extraTip += $"\nDefense: {spec.AttackDamage:0} DMG • {spec.AttackRange:0} RNG";
                        string unlockInfo = GameCatalog.GetBuildingUnlocksSummary(card.Type);
                        if (unlockInfo.Length > 0) extraTip += $"\nUnlocks: {unlockInfo}";
                        card.Button.TooltipText = $"{spec.Name}\nCost: {FormatCost(spec.CostTimber, spec.CostOre)}\nHP: {spec.MaxHp:0} • Build: {spec.BuildTime:0}s{extraTip}";
                        if (!isActive) card.Button.Modulate = canAfford ? Colors.White : new Color(0.68f, 0.62f, 0.62f);
                    }
                }
            }

            var tHc = new HashCode();
            tHc.Add(p.AliveUnits); tHc.Add(p.QueuedUnits); tHc.Add(p.Ore); tHc.Add(p.Timber);
            tHc.Add(p.Race); tHc.Add(p.KeepTier); tHc.Add(_world.ActiveMissionId);
            tHc.Add(_world.ActiveAllowedBuildingsMask); tHc.Add(_world.ActiveMaxKeepTier);
            int trainHash = tHc.ToHashCode();
            if (trainHash != _lastTrainCardsHash)
            {
                _lastTrainCardsHash = trainHash;
                bool anyEliteUnlocked = false;
                var affectedContainers = new HashSet<Container>();
                for (int i = 0; i < _trainBtns.Count; i++)
                {
                    var tb = _trainBtns[i];
                    bool unitUnlocked = _world.IsUnitUnlockedInCampaign(LocalFaction, tb.UnitType);
                    tb.Button.Visible = unitUnlocked;
                    if (tb.Button.GetParent() is Container pc)
                        affectedContainers.Add(pc);
                    if (unitUnlocked && (IsDescendantOf(tb.Button, _tabElite) || (_tabXenoElite != null && IsDescendantOf(tb.Button, _tabXenoElite) && !(_world.ActiveMissionId > 0 && tb.UnitType == UnitType.BileBomber && _world.ActiveMaxKeepTier < 2))))
                        anyEliteUnlocked = true;
                    if (!unitUnlocked) continue;
                    var spec = GameCatalog.GetUnit(tb.UnitType);
                    bool canAfford = p.Timber >= spec.TrainCostTimber && p.Ore >= spec.TrainCostOre;
                    tb.Button.Modulate = canAfford ? Colors.White : new Color(0.68f, 0.62f, 0.62f);
                    if (tb.TitleLabel != null && !string.IsNullOrEmpty(tb.BaseTag))
                    {
                        int aliveCnt = _world.CountAliveUnitsOfType(LocalFaction, tb.UnitType);
                        tb.TitleLabel.Text = FormatTrainBtnLabel(tb.BaseTag, aliveCnt);
                    }
                    else if (!string.IsNullOrEmpty(tb.BaseTag))
                    {
                        int aliveCnt = _world.CountAliveUnitsOfType(LocalFaction, tb.UnitType);
                        tb.Button.Text = FormatTrainBtnLabel(tb.BaseTag, aliveCnt);
                    }
                    if (tb.TimberLabel != null)
                        tb.TimberLabel.AddThemeColorOverride("font_color", p.Timber >= spec.TrainCostTimber ? new Color(0.84f, 0.96f, 0.72f) : new Color(1f, 0.42f, 0.36f));
                    if (tb.OreLabel != null)
                        tb.OreLabel.AddThemeColorOverride("font_color", p.Ore >= spec.TrainCostOre ? new Color(1f, 0.88f, 0.48f) : new Color(1f, 0.42f, 0.36f));
                }
                foreach (var pc in affectedContainers)
                {
                    if (pc == _buildGrid) continue;
                    bool anyVis = false;
                    foreach (var ch in pc.GetChildren())
                        if (ch is Control cc && cc.Visible) { anyVis = true; break; }
                    pc.Visible = anyVis;
                }
                if (_tabEliteBtn != null)
                {
                    bool showEliteTab = _world.ActiveMissionId <= 0 || anyEliteUnlocked;
                    _tabEliteBtn.Visible = showEliteTab;
                    if (!showEliteTab && _activeTab == 2) SwitchDrawerTab(0);
                }
            }

            var keep = _world.GetKeep(LocalFaction);
            if (keep != null)
            {
                _autoTrainBtn.Text = keep.AutoTrainPeasants ? "AUTO: ON" : "AUTO: OFF";
                _autoTrainBtn.Modulate = keep.AutoTrainPeasants ? new Color(0.55f, 1f, 0.62f) : Colors.White;
                _keepTrainBar.Visible = true;
                if (keep.TrainQueue.Count > 0)
                {
                    int pct = (int)MathF.Round(keep.KeepTrainRatio * 100f);
                    int tenthSec = (int)MathF.Round(keep.CurrentTrainTimer * 10f);
                    int qHash = HashCode.Combine(keep.TrainQueue.Count, pct, tenthSec);
                    if (qHash != _lastQueueHash)
                    {
                        _lastQueueHash = qHash;
                        _queueLabel.Text = $"Q:{keep.TrainQueue.Count}/{GameCatalog.MaxKeepQueue} ({pct}% • {keep.CurrentTrainTimer:F1}s)";
                    }
                    _keepTrainBar.Modulate = Colors.White;
                    _keepTrainBar.Value = keep.KeepTrainRatio * 100f;
                }
                else
                {
                    if (_lastQueueHash != -1)
                    {
                        _lastQueueHash = -1;
                        _queueLabel.Text = $"Q: 0/{GameCatalog.MaxKeepQueue}";
                    }
                    _keepTrainBar.Modulate = new Color(1f, 1f, 1f, 0.25f);
                    _keepTrainBar.Value = 0f;
                }
                SyncQueueIconStrip(_keepQueueIconRow, keep, 20, ref _lastKeepQueueKey);
            }
            else
            {
                _autoTrainBtn.Text = "AUTO: OFF";
                _autoTrainBtn.Modulate = Colors.White;
                _queueLabel.Text = "NO KEEP";
                _keepTrainBar.Modulate = new Color(1f, 1f, 1f, 0.2f);
                _keepTrainBar.Value = 0f;
                if (_keepQueueIconRow != null) _keepQueueIconRow.Visible = false;
                _lastKeepQueueKey = "";
            }

            // Organized drawn-icon Tech Grid (Base & Econ -> Core Army -> Specialists & Apex)
            // Hides campaign-locked upgrades & updates interactive Selected-Upgrade Detail Panel!
            bool phoneTech = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || GetViewport().GetVisibleRect().Size.X < 1040f;
            var techHash = new HashCode();
            techHash.Add(p.Race);
            techHash.Add(p.Timber);
            techHash.Add(p.Ore);
            techHash.Add(p.KeepTier);
            techHash.Add(_world.ActiveMissionId);
            techHash.Add(_activeTab == 3);
            techHash.Add(phoneTech);
            techHash.Add(_techHasExplicitSelection);
            techHash.Add(_selectedTechIsRevive);
            techHash.Add(_selectedTechKind);
            techHash.Add(p.WeaponUpgradeLevel); techHash.Add(p.ArmorUpgradeLevel); techHash.Add(p.ArcaneUpgradeLevel);
            techHash.Add(p.SanctuaryUpgradeLevel); techHash.Add(p.MasonryUpgradeLevel); techHash.Add(p.TimberAxesLevel);
            techHash.Add(p.WarBardingLevel); techHash.Add(p.DragonScaleLevel); techHash.Add(p.SiegeEngineeringLevel); techHash.Add(p.BattleTacticsLevel);
            for (int bi = 0; bi < _world.Buildings.Count; bi++)
            {
                var wb = _world.Buildings[bi];
                if (!wb.IsAlive || wb.Faction != LocalFaction) continue;
                techHash.Add(wb.Type); techHash.Add(wb.IsConstructed); techHash.Add(wb.ActiveUpgrade);
                if (wb.ActiveUpgrade != UpgradeKind.None) techHash.Add((int)MathF.Round(wb.UpgradeRatio * 100f));
            }
            int curTechHash = techHash.ToHashCode();
            Color cardBaseBg = p.Race == RaceId.XenoHive ? new Color(0.14f, 0.08f, 0.18f) : new Color(0.11f, 0.13f, 0.18f);
            bool reviveUnlocked = _world.IsHeroReviveUnlockedInCampaign(LocalFaction);
            if (curTechHash != _lastTechCardsHash)
            {
                _lastTechCardsHash = curTechHash;
                bool anyTechUnlocked = false;
                bool selectedStillVisible = false;
                UpgradeKind firstUnlocked = UpgradeKind.None;
                for (int ti = 0; ti < _techCards.Count; ti++)
                {
                    var tc = _techCards[ti];
                    bool unlocked = _world.IsUpgradeUnlockedInCampaign(LocalFaction, tc.Kind);
                    tc.Button.Visible = unlocked;
                    if (!unlocked) continue;
                    anyTechUnlocked = true;
                    if (firstUnlocked == UpgradeKind.None) firstUnlocked = tc.Kind;
                    if (!_selectedTechIsRevive && _selectedTechKind == tc.Kind) selectedStillVisible = true;
                    if (_activeTab != 3) continue;

                    int curLv = p.GetUpgradeLevel(tc.Kind);
                    int maxLv = GameCatalog.GetMaxUpgradeLevel(tc.Kind);
                    BuildingType reqBt = GameCatalog.GetUpgradeRequiredBuilding(tc.Kind, p.Race);
                    bool hasBldg = _world.GetBuildingOfType(LocalFaction, reqBt, true) != null;
                    var activeB = _world.GetActiveUpgradeBuilding(LocalFaction, tc.Kind);
                    var (ut, uo) = GameCatalog.GetUpgradeCost(tc.Kind, curLv);
                    string upgName = GameCatalog.GetUpgradeShortName(tc.Kind, p.Race);
                    tc.Button.TooltipText = GameCatalog.GetUpgradeTooltip(tc.Kind, curLv, p.Race);
                    bool isSel = _techHasExplicitSelection && !_selectedTechIsRevive && _selectedTechKind == tc.Kind;
                    int styleKey = (p.Race == RaceId.XenoHive ? 16 : 0) + (isSel ? 8 : (activeB != null ? 4 : (curLv >= maxLv ? 2 : 0)));
                    bool isXenoTech = p.Race == RaceId.XenoHive;
                    Color borderTint = isXenoTech
                        ? (isSel ? new Color(0.62f, 0.98f, 0.44f) : (activeB != null ? new Color(0.84f, 0.46f, 1.0f) : (curLv >= maxLv ? new Color(0.42f, 0.90f, 0.56f) : new Color(0.58f, 0.36f, 0.84f))))
                        : (isSel ? new Color(1f, 0.84f, 0.30f) : (activeB != null ? new Color(1f, 0.72f, 0.24f) : (curLv >= maxLv ? new Color(0.36f, 0.82f, 0.48f) : new Color(0.46f, 0.42f, 0.34f))));
                    if (!_techStyleCache.TryGetValue(styleKey, out var nStyle))
                    {
                        nStyle = MakePanelStyle(isSel ? cardBaseBg.Lightened(0.16f) : cardBaseBg, borderTint, isSel ? 2 : 1, 3, 2);
                        _techStyleCache[styleKey] = nStyle;
                    }
                    if (!_techStyleCache.TryGetValue(styleKey + 64, out var hStyle))
                    {
                        hStyle = MakePanelStyle(cardBaseBg.Lightened(0.20f), borderTint.Lightened(0.15f), 2, 3, 2);
                        _techStyleCache[styleKey + 64] = hStyle;
                    }
                    if (!ReferenceEquals(tc.Button.GetThemeStylebox("normal"), nStyle))
                    {
                        tc.Button.AddThemeStyleboxOverride("normal", nStyle);
                        tc.Button.AddThemeStyleboxOverride("hover", hStyle);
                    }

                    tc.ProgBar.Visible = true;
                    if (activeB != null)
                    {
                        int pct = (int)MathF.Round(activeB.UpgradeRatio * 100f);
                        tc.TitleLabel.Text = $"{curLv + 1}/{maxLv}";
                        tc.TitleLabel.AddThemeColorOverride("font_color", new Color(1f, 0.94f, 0.72f));
                        tc.CostRow.Visible = false; tc.SubLabel.Visible = !phoneTech;
                        tc.SubLabel.Text = $"{pct}%";
                        tc.SubLabel.AddThemeColorOverride("font_color", new Color(1f, 0.90f, 0.44f));
                        tc.Button.Modulate = new Color(1.06f, 0.98f, 0.84f);
                        tc.ProgBar.Modulate = Colors.White;
                        tc.ProgBar.Value = activeB.UpgradeRatio * 100f;
                    }
                    else if (curLv >= maxLv)
                    {
                        tc.TitleLabel.Text = "MAX";
                        tc.TitleLabel.AddThemeColorOverride("font_color", new Color(0.56f, 0.96f, 0.68f));
                        tc.CostRow.Visible = false; tc.SubLabel.Visible = !phoneTech;
                        tc.SubLabel.Text = $"Lv.{maxLv}";
                        tc.SubLabel.AddThemeColorOverride("font_color", new Color(0.56f, 0.96f, 0.68f));
                        tc.Button.Modulate = Colors.White;
                        tc.ProgBar.Modulate = new Color(1f, 1f, 1f, 0f);
                        tc.ProgBar.Value = 0f;
                    }
                    else if (!hasBldg)
                    {
                        tc.TitleLabel.Text = $"{curLv}/{maxLv}";
                        tc.TitleLabel.AddThemeColorOverride("font_color", new Color(0.84f, 0.72f, 0.66f));
                        tc.CostRow.Visible = false; tc.SubLabel.Visible = false;
                        tc.Button.Modulate = new Color(0.84f, 0.80f, 0.86f);
                        tc.ProgBar.Modulate = new Color(1f, 1f, 1f, 0f);
                        tc.ProgBar.Value = 0f;
                    }
                    else
                    {
                        bool afford = p.Timber >= ut && p.Ore >= uo;
                        tc.TitleLabel.Text = $"{curLv}/{maxLv}";
                        tc.TitleLabel.AddThemeColorOverride("font_color", afford ? new Color(0.98f, 0.95f, 0.86f) : new Color(0.86f, 0.64f, 0.58f));
                        tc.SubLabel.Visible = false; tc.CostRow.Visible = !phoneTech;
                        if (tc.TimberLabel != null)
                        {
                            tc.TimberLabel.Text = ut.ToString();
                            tc.TimberLabel.AddThemeColorOverride("font_color", p.Timber >= ut ? new Color(0.84f, 0.96f, 0.72f) : new Color(1f, 0.42f, 0.36f));
                        }
                        if (tc.OreLabel != null)
                        {
                            tc.OreLabel.Text = uo.ToString();
                            tc.OreLabel.AddThemeColorOverride("font_color", p.Ore >= uo ? new Color(1f, 0.88f, 0.48f) : new Color(1f, 0.42f, 0.36f));
                        }
                        tc.Button.Modulate = afford ? Colors.White : new Color(0.76f, 0.70f, 0.70f);
                        tc.ProgBar.Modulate = new Color(1f, 1f, 1f, 0f);
                        tc.ProgBar.Value = 0f;
                    }
                }

                // Hero Revive / Cap card
                _reviveCardBtn.Visible = reviveUnlocked;
                if (reviveUnlocked)
                {
                    anyTechUnlocked = true;
                    if (_selectedTechIsRevive) selectedStillVisible = true;
                }
                if (_tabTechBtn != null)
                {
                    bool showTechTab = _world.ActiveMissionId <= 0 || anyTechUnlocked;
                    _tabTechBtn.Visible = showTechTab;
                    if (!showTechTab && _activeTab == 3) SwitchDrawerTab(0);
                }
                if (!selectedStillVisible)
                {
                    if (firstUnlocked != UpgradeKind.None)
                    {
                        _selectedTechKind = firstUnlocked;
                        _selectedTechIsRevive = false;
                        _techHasExplicitSelection = true;
                    }
                    else if (reviveUnlocked)
                    {
                        _selectedTechIsRevive = true;
                        _techHasExplicitSelection = true;
                    }
                }
            }
            bool revSel = _techHasExplicitSelection && _selectedTechIsRevive && reviveUnlocked;
            int revStyleKey = 128 + (p.Race == RaceId.XenoHive ? 16 : 0) + (revSel ? 1 : 0);
            if (!_techStyleCache.TryGetValue(revStyleKey, out var revStyle))
            {
                Color revBorder = p.Race == RaceId.XenoHive
                    ? (revSel ? new Color(0.62f, 0.98f, 0.44f) : new Color(0.56f, 0.36f, 0.76f))
                    : (revSel ? new Color(1f, 0.84f, 0.30f) : new Color(0.68f, 0.56f, 0.30f));
                revStyle = MakePanelStyle(revSel ? cardBaseBg.Lightened(0.16f) : cardBaseBg, revBorder, revSel ? 2 : 1, 3, 2);
                _techStyleCache[revStyleKey] = revStyle;
            }
            if (!ReferenceEquals(_reviveCardBtn.GetThemeStylebox("normal"), revStyle))
                _reviveCardBtn.AddThemeStyleboxOverride("normal", revStyle);
            var selActB = _selectedTechIsRevive ? null : _world.GetActiveUpgradeBuilding(LocalFaction, _selectedTechKind);
            bool selHasB = _selectedTechIsRevive || _world.GetBuildingOfType(LocalFaction, GameCatalog.GetUpgradeRequiredBuilding(_selectedTechKind, p.Race), true) != null;
            var tdHc = new HashCode();
            tdHc.Add(p.Race); tdHc.Add(_selectedTechKind); tdHc.Add(_selectedTechIsRevive); tdHc.Add(p.Timber); tdHc.Add(p.Ore);
            tdHc.Add(p.KeepTier); tdHc.Add(p.FallenHeroes.Count); tdHc.Add(_activeTab);
            tdHc.Add(p.WeaponUpgradeLevel); tdHc.Add(p.ArmorUpgradeLevel); tdHc.Add(p.ArcaneUpgradeLevel);
            tdHc.Add(p.SanctuaryUpgradeLevel); tdHc.Add(p.MasonryUpgradeLevel); tdHc.Add(p.TimberAxesLevel);
            tdHc.Add(p.WarBardingLevel); tdHc.Add(p.DragonScaleLevel); tdHc.Add(p.SiegeEngineeringLevel);
            tdHc.Add(p.BattleTacticsLevel); tdHc.Add(selActB != null ? (int)MathF.Ceiling(selActB.UpgradeTimer) : -1); tdHc.Add(selHasB);
            int techDetailHash = tdHc.ToHashCode();
            if (techDetailHash != _lastTechDetailHash)
            {
                _lastTechDetailHash = techDetailHash;
                RefreshTechDetailBar(p, cardBaseBg);
            }

            // 6th Tech Card: Hero Revive / Altar (or Lair Overhive for Xeno Hive) Hero Cap Status
            int activeH = _world.CountActiveHeroes(LocalFaction);
            BuildingType heroAltarBt = p.Race == RaceId.XenoHive ? BuildingType.Overhive : BuildingType.AltarOfLords;
            bool hasAltar = _world.GetBuildingOfType(LocalFaction, heroAltarBt, true) != null && (p.Race != RaceId.XenoHive || p.KeepTier >= 2);
            int revCardHash = HashCode.Combine(activeH, hasAltar, phoneTech, p.FallenHeroes.Count, p.FallenHeroes.Count > 0 ? p.FallenHeroes[0].ReviveCostOre : 0, p.FallenHeroes.Count > 0 && p.Ore >= p.FallenHeroes[0].ReviveCostOre, (int)p.Race);
            if (revCardHash != _lastReviveCardHash)
            {
                _lastReviveCardHash = revCardHash;
                if (p.FallenHeroes.Count > 0)
                {
                    var fh = p.FallenHeroes[0];
                    bool canRev = hasAltar && p.Ore >= fh.ReviveCostOre;
                    _reviveCardTitle.Text = "Revive";
                    _reviveCardSub.Text = $"{fh.ReviveCostOre} Ore";
                    _reviveCardSub.Visible = !phoneTech;
                    _reviveCardSub.AddThemeColorOverride("font_color", canRev ? new Color(1f, 0.88f, 0.42f) : new Color(1f, 0.46f, 0.40f));
                    _reviveCardBtn.Modulate = canRev ? new Color(1.06f, 0.96f, 0.78f) : new Color(0.68f, 0.62f, 0.62f);
                    _reviveCardBtn.TooltipText = $"Revive fallen Hero {fh.Name} (Lv.{fh.Level} {UnitEntity.FormatHeroLineage(fh.Lineage)}) keeping level & relics.";
                }
                else
                {
                    _reviveCardTitle.Text = $"{activeH}/{GameCatalog.MaxHeroesPerPlayer}";
                    _reviveCardSub.Text = hasAltar ? "Heroes" : (p.Race == RaceId.XenoHive ? "Lair" : "Altar");
                    _reviveCardSub.Visible = !phoneTech;
                    _reviveCardSub.AddThemeColorOverride("font_color", hasAltar ? new Color(0.62f, 0.90f, 1f) : new Color(0.76f, 0.62f, 0.54f));
                    _reviveCardBtn.Modulate = hasAltar ? Colors.White : new Color(0.66f, 0.62f, 0.68f);
                    _reviveCardBtn.TooltipText = p.Race == RaceId.XenoHive
                        ? "Ascend Tier 2+ Xeno champions into Apex Heroes at a Lair-tier Overhive (max 3)."
                        : "Ascend Tier 2+ veteran soldiers into Heroes at the Altar of Lords (max 3).";
                }
            }

            int tdCur = _world.CountWorkersByDuty(LocalFaction, WorkerDuty.GatherTimber);
            int odCur = _world.CountWorkersByDuty(LocalFaction, WorkerDuty.MineOre);
            int bdCur = _world.CountWorkersByDuty(LocalFaction, WorkerDuty.BuildAndRepair);
            int dutyCountsHash = HashCode.Combine(tdCur, p.DesiredTimberWorkers, odCur, p.DesiredOreWorkers, bdCur, p.DesiredBuilderWorkers);
            if (dutyCountsHash != _lastDutyCountsHash)
            {
                _lastDutyCountsHash = dutyCountsHash;
                _timberDutyLbl.Text = $"{tdCur}/{p.DesiredTimberWorkers}";
                _oreDutyLbl.Text = $"{odCur}/{p.DesiredOreWorkers}";
                _buildDutyLbl.Text = $"{bdCur}/{p.DesiredBuilderWorkers}";
            }

            RefreshHeroStrip();
            RefreshContextDock(force: false);
        }

        private void RefreshHeroStrip()
        {
            if (_world == null) return;
            if (_replayModeActive || _editorModeActive || _spectatorModeActive)
            {
                if (_heroStrip != null) _heroStrip.Visible = false;
                OnHoverHeroAbility?.Invoke(-1, false);
                return;
            }
            _heroScratch.Clear();
            for (int ui = 0; ui < _world.Units.Count; ui++)
            {
                var u = _world.Units[ui];
                if (u.IsAlive && u.Faction == LocalFaction && u.IsHero) _heroScratch.Add(u);
            }
            var heroes = _heroScratch;
            var pfHero = _world.GetFaction(LocalFaction);
            var fallenHeroes = _world.IsHeroReviveUnlockedInCampaign(LocalFaction) ? pfHero.FallenHeroes : null;
            int fallenCnt = fallenHeroes?.Count ?? 0;
            float vpW = GetViewport() != null ? GetViewport().GetVisibleRect().Size.X : 1280f;
            bool isXenoHero = _world.GetFaction(LocalFaction).Race == RaceId.XenoHive;
            bool compactHeroIcons = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || IsPortraitPhoneLayout || vpW < 1040f;
            var hc = new HashCode();
            hc.Add(compactHeroIcons); hc.Add(fallenCnt); hc.Add(_selectedUnitId); hc.Add(_colorblindMode); hc.Add(isXenoHero);
            if (fallenHeroes != null)
            {
                for (int fi = 0; fi < fallenHeroes.Count; fi++)
                {
                    hc.Add(fallenHeroes[fi].Name);
                    hc.Add(fallenHeroes[fi].Level);
                    hc.Add(pfHero.Ore >= fallenHeroes[fi].ReviveCostOre);
                }
            }
            for (int i = 0; i < heroes.Count; i++)
            {
                var h = heroes[i];
                hc.Add(h.Id); hc.Add(h.HeroLevel); hc.Add(h.Relics.Count);
                hc.Add(h.Consumables.Count);
                for (int ci = 0; ci < h.Consumables.Count && ci < 2; ci++) hc.Add((int)h.Consumables[ci]);
                hc.Add(h.HeroSkillCooldown <= 0.05f);
                hc.Add(h.HeroLevel >= 6);
                hc.Add(h.HeroUltCooldown <= 0.05f);
                hc.Add(h.HeroLevel >= 3 && h.TalentTier1 == HeroTalent.None);
                hc.Add(h.HeroLevel >= 6 && h.TalentTier2 == HeroTalent.None);
            }
            int hHash = hc.ToHashCode();
            if (_heroHashInitialized && hHash == _lastHeroHash && _heroRefs.Count == heroes.Count)
            {
                // Lightweight in-place update — zero button destruction, zero lost clicks, zero per-frame string churn!
                for (int i = 0; i < heroes.Count; i++)
                {
                    var h = heroes[i];
                    var rf = _heroRefs[i];
                    int hpPct = (int)(h.HpRatio * 100);
                    if (rf.CompactIconOnly)
                    {
                        if (rf.LevelBadge != null && rf.LastLevel != h.HeroLevel)
                        { rf.LastLevel = h.HeroLevel; rf.LevelBadge.Text = $"L{h.HeroLevel}"; }
                        if (rf.TalentPip != null)
                        {
                            bool hasTal = (h.HeroLevel >= 3 && h.TalentTier1 == HeroTalent.None) || (h.HeroLevel >= 6 && h.TalentTier2 == HeroTalent.None);
                            rf.TalentPip.Visible = hasTal;
                            if (hasTal)
                            {
                                float tp = 0.65f + 0.35f * MathF.Sin(_uiAnimTime * 6.0f);
                                rf.TalentPip.Modulate = new Color(1f, 0.94f, 0.48f, tp);
                            }
                        }
                    }
                    else if (rf.LastLevel != h.HeroLevel || rf.LastHpPct != hpPct || rf.LastRelicCnt != h.Relics.Count)
                    {
                        rf.LastLevel = h.HeroLevel; rf.LastHpPct = hpPct; rf.LastRelicCnt = h.Relics.Count;
                        rf.Pill.Text = $"{h.Name} L{h.HeroLevel} {hpPct}%{(h.Relics.Count > 0 ? $" • {h.Relics.Count}R" : "")}";
                    }
                    rf.HpBar.AnchorRight = Math.Clamp(h.HpRatio, 0.04f, 1f);
                    rf.HpBar.Color = _colorblindMode
                        ? (h.HpRatio > 0.55f ? new Color(0.18f, 0.88f, 1f, 0.94f) : (h.HpRatio > 0.30f ? new Color(1f, 0.78f, 0.16f, 0.94f) : new Color(0.98f, 0.46f, 0.08f, 0.98f)))
                        : (h.HpRatio > 0.55f ? new Color(0.32f, 0.90f, 0.40f, 0.94f) : (h.HpRatio > 0.30f ? new Color(0.98f, 0.76f, 0.22f, 0.94f) : new Color(1f, 0.26f, 0.22f, 0.98f)));
                    if (h.HpRatio < 0.35f || h.HitFlashTimer > 0f)
                    {
                        float dp = 0.5f + 0.5f * MathF.Sin(_uiAnimTime * 8.0f);
                        rf.Pill.Modulate = new Color(1f + dp * 0.22f, 0.68f - dp * 0.14f, 0.64f - dp * 0.14f);
                    }
                    else rf.Pill.Modulate = Colors.White;
                    if (rf.TalentBtn != null)
                    {
                        float tp = 0.5f + 0.5f * MathF.Sin(_uiAnimTime * 5.8f);
                        rf.TalentBtn.Modulate = new Color(1f + tp * 0.14f, 0.90f + tp * 0.14f, 0.44f + tp * 0.24f);
                    }
                    if (rf.SkillBtn != null && rf.SkillBar != null)
                    {
                        bool skReady = h.HeroSkillCooldown <= 0.05f;
                        int skSec = skReady ? 0 : (int)MathF.Ceiling(h.HeroSkillCooldown);
                        if (rf.LastSkillSec > 0 && skSec == 0) rf.SkillReadyFlash = 0.90f;
                        if (rf.LastSkillSec != skSec)
                        {
                            rf.LastSkillSec = skSec;
                            string skCompact = GameCatalog.GetHeroSkillShortLabel(h.HeroLineage);
                            rf.SkillBtn.Text = skReady ? skCompact : FormatHeroCooldownLabel(skCompact, skSec);
                            rf.SkillBtn.AddThemeFontSizeOverride("font_size", skReady ? 12 : 11);
                        }
                        if (rf.SkillReadyFlash > 0f)
                        {
                            rf.SkillReadyFlash = MathF.Max(0f, rf.SkillReadyFlash - 0.025f);
                            float f = rf.SkillReadyFlash;
                            rf.SkillBtn.Modulate = new Color(1f + f * 0.26f, 1f + f * 0.22f, 0.86f + f * 0.14f);
                            if (rf.SkillReadyFlash <= 0f) rf.SkillBtn.Modulate = Colors.White;
                        }
                        rf.SkillBar.Visible = !skReady;
                        if (!skReady) rf.SkillBar.AnchorRight = Math.Clamp(1f - h.HeroSkillCooldown / GameCatalog.GetHeroSkillBaseCooldown(h.HeroLineage), 0.06f, 0.96f);
                    }
                    if (rf.UltBtn != null && rf.UltBar != null && h.HeroLevel >= 6)
                    {
                        bool uReady = h.HeroUltCooldown <= 0.05f;
                        int uSec = uReady ? 0 : (int)MathF.Ceiling(h.HeroUltCooldown);
                        if (rf.LastUltSec > 0 && uSec == 0) rf.UltReadyFlash = 0.90f;
                        if (rf.LastUltSec != uSec)
                        {
                            rf.LastUltSec = uSec;
                            string uCompact = GameCatalog.GetHeroUltShortLabel(h.HeroLineage);
                            rf.UltBtn.Text = uReady ? uCompact : FormatHeroCooldownLabel(uCompact, uSec);
                            rf.UltBtn.AddThemeFontSizeOverride("font_size", uReady ? 12 : 11);
                        }
                        if (rf.UltReadyFlash > 0f)
                        {
                            rf.UltReadyFlash = MathF.Max(0f, rf.UltReadyFlash - 0.025f);
                            float f = rf.UltReadyFlash;
                            rf.UltBtn.Modulate = new Color(1f + f * 0.26f, 1f + f * 0.22f, 0.86f + f * 0.14f);
                            if (rf.UltReadyFlash <= 0f) rf.UltBtn.Modulate = Colors.White;
                        }
                        rf.UltBar.Visible = !uReady;
                        if (!uReady) rf.UltBar.AnchorRight = Math.Clamp(1f - h.HeroUltCooldown / GameCatalog.GetHeroUltBaseCooldown(h.HeroLineage), 0.06f, 0.96f);
                    }
                }
                return;
            }
            OnHoverHeroAbility?.Invoke(-1, false);
            _lastHeroHash = hHash;
            _heroHashInitialized = true;
            _heroRefs.Clear();

            foreach (Node ch in _heroStrip.GetChildren()) { _heroStrip.RemoveChild(ch); ch.QueueFree(); }
            bool hasAnyHeroCard = heroes.Count > 0 || fallenCnt > 0;
            _heroStrip.Visible = hasAnyHeroCard;
            if (!hasAnyHeroCard)
            {
                OnHoverHeroAbility?.Invoke(-1, false);
                if (GetViewport() != null)
                {
                    Vector2 vszEmpty = GetViewport().GetVisibleRect().Size;
                    bool spEmpty = vszEmpty.Y < 520f && _layoutDecision.Tier != UiLayoutTier.Desktop;
                    int mmHEmpty = IsPortraitPhoneLayout ? 104 : (spEmpty ? 106 : 128);
                    ApplyOverlaySafeZones(MathF.Max(430f, vszEmpty.X), MathF.Max(390f, vszEmpty.Y), spEmpty, mmHEmpty);
                }
                return;
            }
            if (compactHeroIcons)
            {
                // Mobile / Compact: sleek portrait-only horizontal row (52x52 each) — actions live in Quick Menu & Full CMD!
                var iconRow = new HBoxContainer();
                iconRow.AddThemeConstantOverride("separation", 6);
                for (int i = 0; i < heroes.Count; i++)
                {
                    var h = heroes[i];
                    int hid = h.Id;
                    var portrait = SpriteVault.ForCampaignHero(h.CampaignHeroId) ?? SpriteVault.ForHeroPortrait(h.HeroLineage) ?? SpriteVault.ForUnit(h);
                    var btn = new Button
                    {
                        CustomMinimumSize = new Vector2(52, 52),
                        FocusMode = Control.FocusModeEnum.None,
                        ClipContents = true,
                        TooltipText = $"{h.DisplayName} (Lv.{h.HeroLevel} {h.Spec.Name}) — Tap to focus; skills in Quick Menu & CMD"
                    };
                    bool isHeroSel = h.Id == _selectedUnitId;
                    Color hNormCol = isXenoHero
                        ? (isHeroSel ? new Color(0.62f, 1f, 0.36f) : new Color(0.66f, 0.36f, 0.88f))
                        : (isHeroSel ? new Color(1.0f, 0.88f, 0.36f) : new Color(0.84f, 0.68f, 0.34f));
                    Color hHovCol = isXenoHero ? new Color(0.74f, 0.96f, 0.48f) : new Color(1f, 0.86f, 0.46f);
                    Color hPrsCol = isXenoHero ? new Color(0.48f, 0.26f, 0.66f) : new Color(0.72f, 0.56f, 0.24f);
                    btn.AddThemeStyleboxOverride("normal", MakeOrnateButtonStyle(hNormCol, isHeroSel, false, 3, 3));
                    btn.AddThemeStyleboxOverride("hover", MakeOrnateButtonStyle(hHovCol, true, false, 3, 3));
                    btn.AddThemeStyleboxOverride("pressed", MakeOrnateButtonStyle(hPrsCol, false, true, 3, 3));
                    if (portrait != null)
                    {
                        var tr = new TextureRect
                        {
                            Texture = portrait,
                            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                            MouseFilter = Control.MouseFilterEnum.Ignore
                        };
                        tr.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                        tr.OffsetLeft = 3; tr.OffsetRight = -3; tr.OffsetTop = 3; tr.OffsetBottom = -6;
                        btn.AddChild(tr);
                    }
                    var lvLbl = new Label
                    {
                        Text = $"L{h.HeroLevel}",
                        Position = new Vector2(2, 2),
                        MouseFilter = Control.MouseFilterEnum.Ignore
                    };
                    lvLbl.AddThemeFontOverride("font", _fontBold);
                    lvLbl.AddThemeFontSizeOverride("font_size", 9);
                    lvLbl.AddThemeColorOverride("font_color", new Color(1f, 0.94f, 0.56f));
                    lvLbl.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.96f));
                    lvLbl.AddThemeConstantOverride("shadow_offset_y", 1);
                    var lvBg = MakePanelStyle(new Color(0.04f, 0.05f, 0.09f, 0.86f), new Color(0.84f, 0.68f, 0.30f, 0.62f), 1, 3, 1);
                    if (lvBg is StyleBoxFlat lvFlat) lvFlat.SetCornerRadiusAll(3);
                    lvLbl.AddThemeStyleboxOverride("normal", lvBg);
                    btn.AddChild(lvLbl);

                    bool hasTal = (h.HeroLevel >= 3 && h.TalentTier1 == HeroTalent.None) || (h.HeroLevel >= 6 && h.TalentTier2 == HeroTalent.None);
                    var talPip = new Label
                    {
                        Text = "TAL",
                        Visible = hasTal,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        MouseFilter = Control.MouseFilterEnum.Ignore
                    };
                    talPip.AnchorLeft = 1; talPip.AnchorRight = 1; talPip.AnchorTop = 1; talPip.AnchorBottom = 1; talPip.OffsetLeft = -27; talPip.OffsetRight = -2; talPip.OffsetTop = -19; talPip.OffsetBottom = -5;
                    talPip.AddThemeFontOverride("font", _fontBold);
                    talPip.AddThemeFontSizeOverride("font_size", 8);
                    talPip.AddThemeColorOverride("font_color", new Color(1f, 0.94f, 0.34f));
                    talPip.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.98f));
                    talPip.AddThemeConstantOverride("shadow_offset_y", 1);
                    var talBg = MakePanelStyle(new Color(0.18f, 0.11f, 0.02f, 0.92f), new Color(1f, 0.82f, 0.24f, 0.92f), 1, 2, 1);
                    if (talBg is StyleBoxFlat talFlat) talFlat.SetCornerRadiusAll(3);
                    talPip.AddThemeStyleboxOverride("normal", talBg);
                    btn.AddChild(talPip);

                    var hpBar = new ColorRect
                    {
                        Color = h.HpRatio > 0.55f ? (_colorblindMode ? new Color(0.18f, 0.88f, 1f, 0.95f) : new Color(0.32f, 0.90f, 0.40f, 0.94f))
                            : (h.HpRatio > 0.30f ? new Color(0.98f, 0.76f, 0.22f, 0.94f)
                            : (_colorblindMode ? new Color(1f, 0.56f, 0.12f, 0.98f) : new Color(1f, 0.26f, 0.22f, 0.98f))),
                        MouseFilter = Control.MouseFilterEnum.Ignore
                    };
                    hpBar.AnchorLeft = 0; hpBar.AnchorRight = Math.Clamp(h.HpRatio, 0.04f, 1f); hpBar.AnchorTop = 1; hpBar.AnchorBottom = 1;
                    hpBar.OffsetTop = -4; hpBar.OffsetBottom = 0;
                    btn.AddChild(hpBar);

                    AttachHudTooltipInspector(btn, () =>
                    {
                        var liveH = _world?.GetUnit(hid);
                        if (liveH == null) return ("Hero", "Tap to select Hero", portrait);
                        return ($"{liveH.DisplayName} • Lv.{liveH.HeroLevel} {liveH.Spec.Name}",
                            $"HP {(int)liveH.Hp}/{(int)liveH.MaxHp} • DMG {(int)liveH.AttackDamage} • ARM {(int)liveH.Armor}\n{GameCatalog.GetUnitMagicSummary(liveH)}\nTap portrait to select & use skills in Quick Menu or CMD.",
                            portrait);
                    });
                    btn.Pressed += () =>
                    {
                        if (ConsumeSuppressedHudPress(btn)) return;
                        HideHudInfoPopover();
                        OnSnapHero?.Invoke(hid);
                        var liveH = _world?.GetUnit(hid);
                        if (liveH != null && ((liveH.HeroLevel >= 3 && liveH.TalentTier1 == HeroTalent.None) || (liveH.HeroLevel >= 6 && liveH.TalentTier2 == HeroTalent.None)))
                            ShowHeroTalentPicker(hid, btn.GetGlobalRect().GetCenter() + new Vector2(0, 38f));
                    };
                    iconRow.AddChild(btn);
                    _heroRefs.Add(new HeroStripRefs { HeroId = hid, CompactIconOnly = true, Pill = btn, LevelBadge = lvLbl, TalentPip = talPip, HpBar = hpBar });
                }
                if (fallenHeroes != null)
                {
                    for (int fi = 0; fi < fallenHeroes.Count; fi++)
                    {
                        var fh = fallenHeroes[fi];
                        int capIdx = fi;
                        bool canAfford = pfHero.Ore >= fh.ReviveCostOre;
                        var fPortrait = SpriteVault.ForCampaignHero(fh.CampaignHeroId) ?? SpriteVault.ForHeroPortrait(fh.Lineage) ?? SpriteVault.ForUnitType(fh.BaseType);
                        var fBtn = new Button
                        {
                            CustomMinimumSize = new Vector2(52, 52),
                            FocusMode = Control.FocusModeEnum.None,
                            ClipContents = true,
                            TooltipText = $"Fallen Hero {fh.Name} (Lv.{fh.Level}) — Tap to revive for {fh.ReviveCostOre} Ore (keeps all Relics & Talents)"
                        };
                        fBtn.AddThemeStyleboxOverride("normal", MakeOrnateButtonStyle(canAfford ? new Color(0.86f, 0.34f, 0.34f) : new Color(0.42f, 0.34f, 0.38f), false, false, 3, 3));
                        fBtn.AddThemeStyleboxOverride("hover", MakeOrnateButtonStyle(new Color(1f, 0.48f, 0.42f), true, false, 3, 3));
                        fBtn.AddThemeStyleboxOverride("pressed", MakeOrnateButtonStyle(new Color(0.68f, 0.24f, 0.24f), false, true, 3, 3));
                        if (fPortrait != null)
                        {
                            var ftr = new TextureRect
                            {
                                Texture = fPortrait,
                                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                                Modulate = new Color(0.55f, 0.48f, 0.56f, 0.88f),
                                MouseFilter = Control.MouseFilterEnum.Ignore
                            };
                            ftr.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                            ftr.OffsetLeft = 3; ftr.OffsetRight = -3; ftr.OffsetTop = 3; ftr.OffsetBottom = -12;
                            fBtn.AddChild(ftr);
                        }
                        var revLbl = new Label
                        {
                            Text = $"REV {fh.ReviveCostOre}",
                            HorizontalAlignment = HorizontalAlignment.Center,
                            MouseFilter = Control.MouseFilterEnum.Ignore
                        };
                        revLbl.AnchorLeft = 0; revLbl.AnchorRight = 1; revLbl.AnchorTop = 1; revLbl.AnchorBottom = 1;
                        revLbl.OffsetTop = -14; revLbl.OffsetBottom = -1;
                        revLbl.AddThemeFontOverride("font", _fontBold);
                        revLbl.AddThemeFontSizeOverride("font_size", 9);
                        revLbl.AddThemeColorOverride("font_color", canAfford ? new Color(1f, 0.88f, 0.36f) : new Color(1f, 0.46f, 0.40f));
                        revLbl.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.98f));
                        fBtn.AddChild(revLbl);
                        string revSiteCompact = pfHero.Race == RaceId.XenoHive ? "Overhive" : "Altar of Lords";
                        AttachHudTooltipInspector(fBtn, () => ($"Revive {fh.Name} (Lv.{fh.Level})", $"Fallen Hero — Tap to revive at {revSiteCompact} for {fh.ReviveCostOre} Ore.\nKeeps Level, Talents & all {fh.Relics.Count} equipped Relics.", fPortrait));
                        fBtn.Pressed += () => { if (ConsumeSuppressedHudPress(fBtn)) return; HideHudInfoPopover(); OnReviveHero?.Invoke(capIdx); };
                        iconRow.AddChild(fBtn);
                    }
                }
                _heroStrip.AddChild(iconRow);
            }
            else
            {
                for (int i = 0; i < heroes.Count; i++)
                {
                    var h = heroes[i];
                    var row = new HBoxContainer();
                    row.AddThemeConstantOverride("separation", 4);
                    var portrait = SpriteVault.ForCampaignHero(h.CampaignHeroId) ?? SpriteVault.ForHeroPortrait(h.HeroLineage);
                    if (portrait != null)
                    {
                        var pFrame = new PanelContainer
                        {
                            CustomMinimumSize = new Vector2(38, 38),
                            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                            MouseFilter = Control.MouseFilterEnum.Ignore
                        };
                        pFrame.AddThemeStyleboxOverride("panel", MakePanelStyle(
                            new Color(0.05f, 0.06f, 0.10f, 0.96f),
                            isXenoHero ? new Color(0.68f, 0.38f, 0.96f, 0.90f) : new Color(0.92f, 0.76f, 0.34f, 0.88f),
                            1, 2, 2));
                        pFrame.AddChild(new TextureRect
                        {
                            Texture = portrait,
                            CustomMinimumSize = new Vector2(32, 32),
                            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                            MouseFilter = Control.MouseFilterEnum.Ignore
                        });
                        row.AddChild(pFrame);
                    }
                    var pill = MakeButton($"{h.Name} L{h.HeroLevel} {(int)(h.HpRatio * 100)}%{(h.Relics.Count > 0 ? $" • {h.Relics.Count}R" : "")}",
                        isXenoHero ? new Color(0.46f, 0.24f, 0.64f) : new Color(0.68f, 0.54f, 0.30f), 44, 12);
                    pill.CustomMinimumSize = new Vector2(184, 44);
                    var hpBar = new ColorRect
                    {
                        Color = h.HpRatio > 0.55f ? (_colorblindMode ? new Color(0.18f, 0.88f, 1f, 0.95f) : new Color(0.32f, 0.90f, 0.40f, 0.94f))
                            : (h.HpRatio > 0.30f ? new Color(0.98f, 0.76f, 0.22f, 0.94f)
                            : (_colorblindMode ? new Color(1f, 0.56f, 0.12f, 0.98f) : new Color(1f, 0.26f, 0.22f, 0.98f))),
                        MouseFilter = Control.MouseFilterEnum.Ignore
                    };
                    hpBar.AnchorLeft = 0; hpBar.AnchorRight = Math.Clamp(h.HpRatio, 0.04f, 1f); hpBar.AnchorTop = 1; hpBar.AnchorBottom = 1;
                    hpBar.OffsetTop = -4; hpBar.OffsetBottom = 0;
                    pill.AddChild(hpBar);
                    int hid = h.Id;
                    AttachHudTooltipInspector(pill, () =>
                    {
                        var liveH = _world?.GetUnit(hid);
                        if (liveH == null) return ("Hero", "Click to select Hero", portrait);
                        return ($"{liveH.DisplayName} • Lv.{liveH.HeroLevel} {liveH.Spec.Name}",
                            $"HP {(int)liveH.Hp}/{(int)liveH.MaxHp} • DMG {(int)liveH.AttackDamage} • ARM {(int)liveH.Armor}\n{GameCatalog.GetUnitMagicSummary(liveH)}",
                            portrait);
                    });
                    pill.Pressed += () => { if (ConsumeSuppressedHudPress(pill)) return; OnSnapHero?.Invoke(hid); };
                    row.AddChild(pill);

                    bool skReady = h.HeroSkillCooldown <= 0.05f;
                    string skName = GameCatalog.GetHeroSkillName(h.HeroLineage);
                    string skCompact = GameCatalog.GetHeroSkillShortLabel(h.HeroLineage);
                    int skSecInit = skReady ? 0 : (int)MathF.Ceiling(h.HeroSkillCooldown);
                    var skBtn = MakeButton(skReady ? skCompact : FormatHeroCooldownLabel(skCompact, skSecInit),
                        skReady ? (isXenoHero ? new Color(0.26f, 0.68f, 0.34f) : new Color(0.28f, 0.56f, 0.84f)) : new Color(0.32f, 0.34f, 0.42f), 44, skReady ? 12 : 11);
                    skBtn.CustomMinimumSize = new Vector2(82, 44);
                    skBtn.TooltipText = $"{skName} [Q] — {GameCatalog.GetUnitMagicSummary(h)}";
                    var bar = new ColorRect { Visible = !skReady, Color = isXenoHero ? new Color(0.46f, 0.98f, 0.36f, 0.92f) : new Color(0.42f, 0.84f, 1f, 0.92f), MouseFilter = Control.MouseFilterEnum.Ignore };
                    bar.AnchorLeft = 0; bar.AnchorRight = Math.Clamp(1f - h.HeroSkillCooldown / GameCatalog.GetHeroSkillBaseCooldown(h.HeroLineage), 0.06f, 0.96f); bar.AnchorTop = 1; bar.AnchorBottom = 1;
                    bar.OffsetTop = -4; bar.OffsetBottom = 0;
                    skBtn.AddChild(bar);
                    AttachHudTooltipInspector(skBtn, () => (skName, skBtn.TooltipText, SpriteVault.IconStatMagic));
                    skBtn.MouseEntered += () => OnHoverHeroAbility?.Invoke(hid, false);
                    skBtn.MouseExited += () => OnHoverHeroAbility?.Invoke(-1, false);
                    skBtn.Pressed += () => { if (ConsumeSuppressedHudPress(skBtn)) return; OnHoverHeroAbility?.Invoke(-1, false); OnCastHeroSkill?.Invoke(hid); };
                    row.AddChild(skBtn);

                    Button? uBtn = null;
                    ColorRect? uBar = null;
                    if (h.HeroLevel >= 6)
                    {
                        bool uReady = h.HeroUltCooldown <= 0.05f;
                        string uName = GameCatalog.GetHeroUltName(h.HeroLineage);
                        string uCompact = GameCatalog.GetHeroUltShortLabel(h.HeroLineage);
                        int uSecInit = uReady ? 0 : (int)MathF.Ceiling(h.HeroUltCooldown);
                        uBtn = MakeButton(uReady ? uCompact : FormatHeroCooldownLabel(uCompact, uSecInit),
                            uReady ? (isXenoHero ? new Color(0.64f, 0.24f, 0.84f) : new Color(0.84f, 0.52f, 0.16f)) : new Color(0.32f, 0.34f, 0.42f), 44, uReady ? 12 : 11);
                        uBtn.CustomMinimumSize = new Vector2(86, 44);
                        uBtn.TooltipText = $"{uName} [E] — Ultimate — {GameCatalog.GetUnitMagicSummary(h)}";
                        uBar = new ColorRect { Visible = !uReady, Color = isXenoHero ? new Color(0.80f, 0.42f, 1.0f, 0.92f) : new Color(1f, 0.76f, 0.26f, 0.92f), MouseFilter = Control.MouseFilterEnum.Ignore };
                        uBar.AnchorLeft = 0; uBar.AnchorRight = Math.Clamp(1f - h.HeroUltCooldown / GameCatalog.GetHeroUltBaseCooldown(h.HeroLineage), 0.06f, 0.96f); uBar.AnchorTop = 1; uBar.AnchorBottom = 1;
                        uBar.OffsetTop = -4; uBar.OffsetBottom = 0;
                        uBtn.AddChild(uBar);
                        var capUBtn = uBtn;
                        AttachHudTooltipInspector(uBtn, () => (uName, capUBtn.TooltipText, SpriteVault.IconRelicCrown));
                        uBtn.MouseEntered += () => OnHoverHeroAbility?.Invoke(hid, true);
                        uBtn.MouseExited += () => OnHoverHeroAbility?.Invoke(-1, false);
                        uBtn.Pressed += () => { if (ConsumeSuppressedHudPress(capUBtn)) return; OnHoverHeroAbility?.Invoke(-1, false); OnCastHeroUlt?.Invoke(hid); };
                        row.AddChild(uBtn);
                    }
                    for (int ci = 0; ci < h.Consumables.Count && ci < 2; ci++)
                    {
                        var ck = h.Consumables[ci];
                        int slotIdx = ci;
                        Color cCol = ck == HeroConsumableKind.HealingSalve ? new Color(0.22f, 0.62f, 0.34f)
                            : (ck == HeroConsumableKind.TownPortal ? new Color(0.24f, 0.52f, 0.80f) : new Color(0.60f, 0.40f, 0.78f));
                        var cBtn = MakeButton(GameCatalog.GetConsumableShort(ck), cCol, 44, 12, SpriteVault.ForConsumable(ck), 20);
                        cBtn.CustomMinimumSize = new Vector2(MathF.Max(cBtn.CustomMinimumSize.X, 102f), 44);
                        string cHot = slotIdx == 0 ? "[C]" : "[N]";
                        cBtn.TooltipText = $"{GameCatalog.GetConsumableName(ck)} {cHot}: {GameCatalog.GetConsumableSummary(ck)}";
                        AttachHudTooltipInspector(cBtn, () => ($"{GameCatalog.GetConsumableName(ck)} {cHot}", GameCatalog.GetConsumableSummary(ck), SpriteVault.ForConsumable(ck)));
                        cBtn.Pressed += () => { if (ConsumeSuppressedHudPress(cBtn)) return; OnUseHeroConsumable?.Invoke(hid, slotIdx); };
                        row.AddChild(cBtn);
                    }
                    Button? tBtn = null;
                    bool pendTalent1 = h.HeroLevel >= 3 && h.TalentTier1 == HeroTalent.None;
                    bool pendTalent2 = h.HeroLevel >= 6 && h.TalentTier2 == HeroTalent.None;
                    if (pendTalent1 || pendTalent2)
                    {
                        tBtn = MakeButton("+TALENT", isXenoHero ? new Color(0.66f, 0.32f, 0.94f) : new Color(0.96f, 0.74f, 0.18f), 44, 11, SpriteVault.IconCmdCrown, 16);
                        tBtn.CustomMinimumSize = new Vector2(96, 44);
                        tBtn.TooltipText = pendTalent1
                            ? $"Choose {h.Name}'s Level 3 Hero Talent!"
                            : $"Choose {h.Name}'s Level 6 Hero Talent!";
                        var capTBtn = tBtn;
                        AttachHudTooltipInspector(tBtn, () => (pendTalent1 ? "Level 3 Hero Talent" : "Level 6 Hero Talent", capTBtn.TooltipText, SpriteVault.IconCmdCrown));
                        tBtn.Pressed += () => { if (ConsumeSuppressedHudPress(capTBtn)) return; HideHudInfoPopover(); ShowHeroTalentPicker(hid, capTBtn.GetGlobalRect().GetCenter() + new Vector2(0f, 34f)); };
                        row.AddChild(tBtn);
                    }
                    _heroRefs.Add(new HeroStripRefs { HeroId = hid, CompactIconOnly = false, Pill = pill, HpBar = hpBar, SkillBtn = skBtn, SkillBar = bar, UltBtn = uBtn, UltBar = uBar, TalentBtn = tBtn });
                    _heroStrip.AddChild(row);
                }
                if (fallenHeroes != null)
                {
                    for (int fi = 0; fi < fallenHeroes.Count; fi++)
                    {
                        var fh = fallenHeroes[fi];
                        int capIdx = fi;
                        bool canAfford = pfHero.Ore >= fh.ReviveCostOre;
                        var fRow = new HBoxContainer();
                        fRow.AddThemeConstantOverride("separation", 4);
                        var fPortrait = SpriteVault.ForCampaignHero(fh.CampaignHeroId) ?? SpriteVault.ForHeroPortrait(fh.Lineage) ?? SpriteVault.ForUnitType(fh.BaseType);
                        if (fPortrait != null)
                        {
                            fRow.AddChild(new TextureRect
                            {
                                Texture = fPortrait,
                                CustomMinimumSize = new Vector2(32, 32),
                                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                                Modulate = new Color(0.55f, 0.48f, 0.56f, 0.88f),
                                MouseFilter = Control.MouseFilterEnum.Ignore
                            });
                        }
                        var revBtn = MakeButton($"REVIVE {fh.Name} L{fh.Level} ({fh.ReviveCostOre} Ore)",
                            canAfford ? new Color(0.76f, 0.30f, 0.30f) : new Color(0.36f, 0.30f, 0.34f), 44, 12, SpriteVault.IconCmdCrown, 16);
                        revBtn.CustomMinimumSize = new Vector2(MathF.Max(revBtn.CustomMinimumSize.X, 210f), 44);
                        string revSite = pfHero.Race == RaceId.XenoHive ? "Overhive" : "Altar of Lords";
                        revBtn.TooltipText = $"Fallen Hero {fh.Name} (Lv.{fh.Level}) — Click to revive at {revSite} for {fh.ReviveCostOre} Ore (keeps all {fh.Relics.Count} Relics & Talents)";
                        AttachHudTooltipInspector(revBtn, () => ($"Revive {fh.Name} (Lv.{fh.Level})", $"Fallen Hero — Revive at {revSite} for {fh.ReviveCostOre} Ore.\nKeeps Level, Talents & all {fh.Relics.Count} equipped Relics.", fPortrait));
                        revBtn.Pressed += () => { if (ConsumeSuppressedHudPress(revBtn)) return; HideHudInfoPopover(); OnReviveHero?.Invoke(capIdx); };
                        fRow.AddChild(revBtn);
                        _heroStrip.AddChild(fRow);
                    }
                }
            }
            _heroStrip.ResetSize();
            if (GetViewport() != null)
            {
                Vector2 vsz = GetViewport().GetVisibleRect().Size;
                bool sp = vsz.Y < 520f && _layoutDecision.Tier != UiLayoutTier.Desktop;
                int mmH = IsPortraitPhoneLayout ? 104 : (sp ? 106 : 128);
                ApplyOverlaySafeZones(MathF.Max(430f, vsz.X), MathF.Max(390f, vsz.Y), sp, mmH);
            }
        }

        public bool ShowHeroTalentPicker(int heroId, Vector2 screenPos)
        {
            if (_quickUnitPopup == null || _quickUnitGrid == null || _quickUnitTitle == null || _world == null) return false;
            var h = _world.GetUnit(heroId);
            if (h == null || !h.IsAlive || !h.IsHero) return false;
            bool p1 = h.HeroLevel >= 3 && h.TalentTier1 == HeroTalent.None;
            bool p2 = h.HeroLevel >= 6 && h.TalentTier2 == HeroTalent.None;
            if (!p1 && !p2) return false;
            foreach (Node ch in _quickUnitGrid.GetChildren()) { _quickUnitGrid.RemoveChild(ch); ch.QueueFree(); }
            _quickUnitTitle.Text = $"{h.Name.ToUpperInvariant()} — {(p1 ? "LV.3" : "LV.6")} TALENT";
            if (p1)
            {
                AddQuickPopupTile("Vanguard Might\n+18% DMG • +2 Arm", SpriteVault.IconUpgWeapon, new Color(0.88f, 0.44f, 0.24f), () => OnChooseHeroTalent?.Invoke(h.Id, HeroTalent.VanguardMight), tooltip: GameCatalog.GetTalentTooltip(HeroTalent.VanguardMight));
                AddQuickPopupTile("Arcane Swiftness\n-22% CD • +15% Spd", SpriteVault.IconCmdMove, new Color(0.32f, 0.78f, 0.96f), () => OnChooseHeroTalent?.Invoke(h.Id, HeroTalent.ArcaneSwiftness), tooltip: GameCatalog.GetTalentTooltip(HeroTalent.ArcaneSwiftness));
            }
            else
            {
                AddQuickPopupTile("Titan Resilience\n+160 HP • +4 HP/s", SpriteVault.IconStatArmor, new Color(0.44f, 0.80f, 0.42f), () => OnChooseHeroTalent?.Invoke(h.Id, HeroTalent.TitanResilience), tooltip: GameCatalog.GetTalentTooltip(HeroTalent.TitanResilience));
                AddQuickPopupTile("Warcaller Aura\n+14% DMG • +10% Spd", SpriteVault.IconCmdCrown, new Color(0.96f, 0.74f, 0.24f), () => OnChooseHeroTalent?.Invoke(h.Id, HeroTalent.WarcallerAura), tooltip: GameCatalog.GetTalentTooltip(HeroTalent.WarcallerAura));
            }
            _quickUnitGrid.Columns = 2;
            PositionQuickPopupNextTo(screenPos);
            return true;
        }

        public void SetSelectedMutators(BattleMutator mut)
        {
            _hudSelectedMutators = mut;
            foreach (var kv in _mutatorBtns)
            {
                bool on = (mut & kv.Key) != 0;
                ApplyToggleStyle(kv.Value, new Color(0.84f, 0.44f, 0.20f), on);
            }
            if (_lastSyncedProfile != null) RefreshBattleSummaryLabel(_lastSyncedProfile);
        }

        private void RefreshBattleSummaryLabel(PlayerProfileData profile)
        {
            if (_battleSummaryLbl == null) return;
            string mapName = WorldMap.GetPresetMeta((MapPreset)Math.Clamp(profile.LastMapPreset, 0, WorldMap.PresetCount - 1)).ShortName;
            string diffName = (SkirmishDifficulty)Math.Clamp(profile.LastDifficulty, 0, 2) switch
            {
                SkirmishDifficulty.Squire => "Squire",
                SkirmishDifficulty.Forsaken => "Forsaken",
                _ => "Lord"
            };
            string pRace = profile.LastPlayerRace == (int)RaceId.XenoHive ? "Xeno Hive" : "Iron Crown";
            string eRace = profile.LastEnemyRace == (int)RaceId.XenoHive ? "Xeno Hive" : "Iron Crown";
            string aiName = profile.LastAiStrategy switch
            {
                (int)AiStrategyStyle.Balanced => "Balanced AI",
                (int)AiStrategyStyle.Rush => "Rush AI",
                (int)AiStrategyStyle.EcoExpand => "Eco AI",
                (int)AiStrategyStyle.TechAirSiege => "Air/Siege AI",
                (int)AiStrategyStyle.Turtle => "Turtle AI",
                _ => "Random AI"
            };
            var parts = new List<string> { mapName, diffName, $"{pRace} vs {eRace}", aiName };
            var doc = (CommanderDoctrine)Math.Clamp(profile.LastDoctrine, 0, 4);
            if (doc != CommanderDoctrine.Default)
                parts.Add(GameCatalog.GetDoctrineName(doc));
            if (_hudSelectedMutators != BattleMutator.None)
            {
                var activeMuts = new List<string>();
                if ((_hudSelectedMutators & BattleMutator.BloodMoon) != 0) activeMuts.Add("Blood Moon");
                if ((_hudSelectedMutators & BattleMutator.RichVeins) != 0) activeMuts.Add("Rich Veins");
                if ((_hudSelectedMutators & BattleMutator.FoglessWar) != 0) activeMuts.Add("Fogless");
                if ((_hudSelectedMutators & BattleMutator.HeroicAwakening) != 0) activeMuts.Add("Heroic");
                if ((_hudSelectedMutators & BattleMutator.RapidSiege) != 0) activeMuts.Add("Rapid Siege");
                if ((_hudSelectedMutators & BattleMutator.RelicStorm) != 0) activeMuts.Add("Relic Storm");
                if ((_hudSelectedMutators & BattleMutator.BountyFrenzy) != 0) activeMuts.Add("Bounty Frenzy");
                parts.Add(activeMuts.Count == 1 ? activeMuts[0] : $"{activeMuts.Count} Mutators");
            }
            _battleSummaryLbl.Text = string.Join("  •  ", parts);
        }

        private static string FormatMutatorSummary(BattleMutator m)
        {
            var names = new List<string>(7);
            if ((m & BattleMutator.BloodMoon) != 0) names.Add("Blood Moon");
            if ((m & BattleMutator.RichVeins) != 0) names.Add("Rich Veins");
            if ((m & BattleMutator.FoglessWar) != 0) names.Add("Fogless");
            if ((m & BattleMutator.HeroicAwakening) != 0) names.Add("Heroic");
            if ((m & BattleMutator.RapidSiege) != 0) names.Add("Rapid Siege");
            if ((m & BattleMutator.RelicStorm) != 0) names.Add("Relic Storm");
            if ((m & BattleMutator.BountyFrenzy) != 0) names.Add("Bounty Frenzy");
            return string.Join(", ", names);
        }

        private void RefreshBlessingOverlay()
        {
            if (_world == null) return;
            if (_blessingOverlay == null)
            {
                Texture2D? blTex = _hudIsXeno ? SpriteVault.UiPanelXeno : (SpriteVault.UiSheetOrnate ?? SpriteVault.UiPanelStone);
                _blessingOverlay = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
                _blessingOverlay.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(_hudIsXeno ? new Color(1.0f, 0.96f, 1.04f, 0.98f) : new Color(0.95f, 0.90f, 0.80f, 0.98f), blTex == SpriteVault.UiPanelStone ? 34 : 28, 12, 8, blTex));
                _blessingOverlay.AnchorLeft = 0.5f; _blessingOverlay.AnchorRight = 0.5f;
                _blessingOverlay.AnchorTop = 0; _blessingOverlay.AnchorBottom = 0;
                _blessingOverlay.OffsetLeft = -330; _blessingOverlay.OffsetRight = 330;
                _blessingOverlay.OffsetTop = 86; _blessingOverlay.OffsetBottom = 194;
                var vb = new VBoxContainer(); vb.AddThemeConstantOverride("separation", 6);
                var hdr = new Label { Text = _hudIsXeno ? "HIVE MUTATION — CHOOSE 1 OF 3" : "WAR BLESSING — CHOOSE 1 OF 3", HorizontalAlignment = HorizontalAlignment.Center };
                hdr.AddThemeFontOverride("font", _fontTitle); hdr.AddThemeFontSizeOverride("font_size", 13);
                hdr.AddThemeColorOverride("font_color", _hudIsXeno ? new Color(0.84f, 0.98f, 0.56f) : new Color(1f, 0.86f, 0.34f));
                _blessingHdrLbl = hdr;
                vb.AddChild(hdr);
                var bRule = new ColorRect { Color = _hudIsXeno ? new Color(0.68f, 0.40f, 0.96f, 0.52f) : new Color(0.96f, 0.80f, 0.34f, 0.38f), CustomMinimumSize = new Vector2(0, 1), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
                _blessingRule = bRule;
                vb.AddChild(bRule);
                _blessingRow = new GridContainer { Columns = IsPortraitPhoneLayout ? 1 : 3, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                _blessingRow.AddThemeConstantOverride("h_separation", 8);
                _blessingRow.AddThemeConstantOverride("v_separation", 6);
                vb.AddChild(_blessingRow);
                _blessingOverlay.AddChild(vb);
                _hudLayer.AddChild(_blessingOverlay);
            }
            if (_world.PendingBlessingChoices.Count == 0)
            {
                _blessingOverlay.Visible = false;
                _lastBlessingKey = "";
                return;
            }
            string key = string.Join(",", _world.PendingBlessingChoices);
            bool needLayout = !_blessingOverlay.Visible;
            if (key != _lastBlessingKey && _blessingRow != null)
            {
                _lastBlessingKey = key;
                needLayout = true;
                foreach (Node ch in _blessingRow.GetChildren()) { _blessingRow.RemoveChild(ch); ch.QueueFree(); }
                for (int i = 0; i < _world.PendingBlessingChoices.Count; i++)
                {
                    var kind = _world.PendingBlessingChoices[i];
                    var meta = SimulationWorld.GetBlessingMeta(kind);
                    (Texture2D? icon, Color col) = kind switch
                    {
                        SurvivalBlessingKind.ForgeOfTitans => (SpriteVault.IconUpgWeapon, new Color(0.84f, 0.38f, 0.22f)),
                        SurvivalBlessingKind.AegisBastion => (SpriteVault.IconStatArmor, new Color(0.24f, 0.62f, 0.78f)),
                        SurvivalBlessingKind.GoldenTribute => (SpriteVault.IconOre, new Color(0.86f, 0.68f, 0.18f)),
                        SurvivalBlessingKind.SwiftMarch => (SpriteVault.IconCmdMove, new Color(0.26f, 0.70f, 0.52f)),
                        SurvivalBlessingKind.ArcaneSurge => (SpriteVault.IconUpgArcane, new Color(0.46f, 0.36f, 0.86f)),
                        SurvivalBlessingKind.VampiricFury => (SpriteVault.IconStatHp, new Color(0.78f, 0.22f, 0.36f)),
                        SurvivalBlessingKind.BastionArtillery => (SpriteVault.IconUpgMasonry, new Color(0.64f, 0.48f, 0.24f)),
                        SurvivalBlessingKind.VanguardChampion => (SpriteVault.IconCmdCrown, new Color(0.90f, 0.68f, 0.18f)),
                        _ => (SpriteVault.IconCmdAttack, new Color(0.52f, 0.30f, 0.68f))
                    };
                    var b = MakeButton("", _hudIsXeno ? new Color(0.54f, 0.30f, 0.88f) : col, 62, 11);
                    if (_hudIsXeno)
                    {
                        b.AddThemeStyleboxOverride("normal", MakeModernButtonStyle(new Color(0.54f, 0.30f, 0.88f), false, false, false, 6, 4, forceXenoChitin: true));
                        b.AddThemeStyleboxOverride("hover", MakeModernButtonStyle(new Color(0.64f, 0.36f, 0.96f), false, true, false, 6, 4, forceXenoChitin: true));
                        b.AddThemeStyleboxOverride("pressed", MakeModernButtonStyle(new Color(0.42f, 0.22f, 0.72f), false, false, true, 6, 4, forceXenoChitin: true));
                    }
                    b.CustomMinimumSize = new Vector2(196, 62);
                    b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                    b.ClipText = false;
                    b.TooltipText = $"{meta.Title}: {meta.ShortDesc}";
                    string bTitle = meta.Title;
                    string bDesc = meta.ShortDesc;
                    Texture2D? bIcon = icon;
                    AttachHudTooltipInspector(b, () => (bTitle, bDesc, bIcon));
                    var cardBox = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
                    cardBox.SetAnchorsPreset(Control.LayoutPreset.FullRect);
                    cardBox.OffsetLeft = 8; cardBox.OffsetRight = -8; cardBox.OffsetTop = 5; cardBox.OffsetBottom = -5;
                    cardBox.AddThemeConstantOverride("separation", 6);
                    if (icon != null)
                    {
                        cardBox.AddChild(new TextureRect
                        {
                            Texture = icon,
                            CustomMinimumSize = new Vector2(24, 24),
                            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                            MouseFilter = Control.MouseFilterEnum.Ignore
                        });
                    }
                    var txtBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
                    txtBox.AddThemeConstantOverride("separation", 1);
                    var tLbl = new Label { Text = meta.Title, AutowrapMode = TextServer.AutowrapMode.Off, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, MouseFilter = Control.MouseFilterEnum.Ignore };
                    tLbl.AddThemeFontOverride("font", _fontBold); tLbl.AddThemeFontSizeOverride("font_size", 11);
                    tLbl.AddThemeColorOverride("font_color", new Color(1f, 0.94f, 0.72f));
                    var dLbl = new Label { Text = meta.ShortDesc, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Ignore };
                    dLbl.AddThemeFontOverride("font", _fontSemi); dLbl.AddThemeFontSizeOverride("font_size", 10);
                    dLbl.AddThemeColorOverride("font_color", new Color(0.92f, 0.94f, 0.98f));
                    txtBox.AddChild(tLbl); txtBox.AddChild(dLbl);
                    cardBox.AddChild(txtBox);
                    b.AddChild(cardBox);
                    SurvivalBlessingKind cap = kind;
                    b.Pressed += () =>
                    {
                        if (ConsumeSuppressedHudPress(b)) return;
                        HideHudInfoPopover();
                        if (_blessingOverlay != null) _blessingOverlay.Visible = false;
                        OnPickSurvivalBlessing?.Invoke(cap);
                    };
                    _blessingRow.AddChild(b);
                }
            }
            _blessingOverlay.Visible = true;
            if (needLayout)
            {
                Vector2 vpNow = GetViewport().GetVisibleRect().Size;
                int mmHNow = vpNow.Y < 520f ? 106 : (vpNow.X < 1180f ? 128 : (vpNow.X >= 1760f ? 172 : 152));
                ApplyOverlaySafeZones(Math.Max(480f, vpNow.X), Math.Max(320f, vpNow.Y), vpNow.Y < 520f, mmHNow);
            }
        }

        public (bool Visible, int Cards, float MinCardH, int Overlaps, string Sample) GetBlessingAuditForJudge()
        {
            if (_blessingOverlay == null || !_blessingOverlay.IsVisibleInTree() || _blessingRow == null)
                return (false, 0, 0f, 0, "hidden");
            Rect2 blR = _blessingOverlay.GetGlobalRect();
            Vector2 vp = GetViewport().GetVisibleRect().Size;
            int cards = 0;
            float minH = float.MaxValue;
            int overlaps = 0;
            string sample = "";
            if (blR.Position.X < -2f || blR.Position.Y < -2f || blR.End.X > vp.X + 2f || blR.End.Y > vp.Y + 2f)
            { overlaps++; sample = $"offscreen({blR} vs {vp})"; }
            foreach (Node ch in _blessingRow.GetChildren())
            {
                if (ch is Button b && b.IsVisibleInTree())
                {
                    cards++;
                    float h = b.GetGlobalRect().Size.Y;
                    if (h < minH) minH = h;
                }
            }
            if (cards == 0) minH = 0f;
            (string Name, Control? Ctrl)[] checks =
            {
                ("TopBar", _topBar), ("Minimap", _minimapFrame), ("PinStrip", _pinStrip),
                ("ArmyBtn", _armyBtn), ("MissionPill", _missionPill), ("HeroStrip", _heroStrip), ("ToastLane", _toastLane)
            };
            for (int i = 0; i < checks.Length; i++)
            {
                var ctrl = checks[i].Ctrl;
                if (ctrl == null || !ctrl.IsVisibleInTree()) continue;
                Rect2 cr = ctrl.GetGlobalRect();
                if (cr.Size.X < 4f || cr.Size.Y < 4f) continue;
                if (blR.Intersects(cr))
                {
                    overlaps++;
                    if (string.IsNullOrEmpty(sample)) sample = $"hits {checks[i].Name}({cr} vs {blR})";
                }
            }
            return (true, cards, minH, overlaps, sample);
        }

        private void RefreshContextDock(bool force)
        {
            if (_world == null) return;
            RaceId locRace = _world.GetFaction(LocalFaction).Race;
            BuildingType ascBt = locRace == RaceId.XenoHive ? BuildingType.Overhive : BuildingType.AltarOfLords;
            bool hasAltar = _world.GetBuildingOfType(LocalFaction, ascBt, true) != null
                && (locRace != RaceId.XenoHive || _world.GetFaction(LocalFaction).KeepTier >= 2);
            int heroCount = _world.CountTotalHeroes(LocalFaction);
            bool canAscendMore = hasAltar && heroCount < GameCatalog.MaxHeroesPerPlayer;
            var cmdr = _world.GetCommander(LocalFaction);

            string key = $"u{_selectedUnitId}_m{_selectedUnitIds.Count}_b{_selectedBuildingId}_s{_selectedSquadId}_c{canAscendMore}_a{hasAltar}_h{heroCount}";
            if (_selectedUnitIds.Count > 1 && _selectedSquadId < 0)
            {
                for (int ri = _selectedUnitIds.Count - 1; ri >= 0; ri--)
                {
                    var cu = _world.GetUnit(_selectedUnitIds[ri]);
                    if (cu == null || !cu.IsAlive || cu.IsHiddenInside) _selectedUnitIds.RemoveAt(ri);
                }
                if (_selectedUnitIds.Count == 1)
                    _selectedUnitId = _selectedUnitIds[0];
                if (_selectedUnitIds.Count > 1)
                {
                    int xorIds = 0;
                    for (int xi = 0; xi < _selectedUnitIds.Count; xi++) xorIds ^= _selectedUnitIds[xi] * (xi + 17);
                    var pSquads = _world.GetFactionSquads(LocalFaction);
                    int inSqCount = 0;
                    bool hasCombat = false, anyInSquad = false;
                    for (int wi = 0; wi < _selectedUnitIds.Count; wi++)
                    {
                        var wu = _world.GetUnit(_selectedUnitIds[wi]);
                        if (wu == null || !wu.IsAlive) continue;
                        if (!wu.IsWorker && wu.IsCombatUnit) hasCombat = true;
                        if (!wu.IsLieutenant && wu.SquadId >= 0) { anyInSquad = true; inSqCount++; }
                    }
                    int burCount = 0;
                    for (int wi = 0; wi < _selectedUnitIds.Count; wi++)
                    {
                        var wu = _world.GetUnit(_selectedUnitIds[wi]);
                        if (wu != null && wu.IsAlive && wu.IsBurrowed) burCount++;
                    }
                    key = $"grp{_selectedUnitIds.Count}_{xorIds}_sq{pSquads.Count}_in{inSqCount}_bur{burCount}_fm{(int)GroupFormation}_sg{(ActiveSubgroupType.HasValue ? (int)ActiveSubgroupType.Value : -1)}";
                    if (!force && key == _lastContextKey) return;
                    _lastContextKey = key;

                    var counts = new Dictionary<UnitType, int>();
                    var orderedTypes = new List<UnitType>();
                    UnitEntity? lead = null;
                    UnitEntity? subLead = null;
                    for (int i = 0; i < _selectedUnitIds.Count; i++)
                    {
                        var mu = _world.GetUnit(_selectedUnitIds[i]);
                        if (mu == null) continue;
                        lead ??= mu;
                        if (ActiveSubgroupType.HasValue && mu.Type == ActiveSubgroupType.Value) subLead ??= mu;
                        if (!counts.ContainsKey(mu.Type)) orderedTypes.Add(mu.Type);
                        counts[mu.Type] = counts.TryGetValue(mu.Type, out int c) ? c + 1 : 1;
                    }
                    UnitType? effSub = (ActiveSubgroupType.HasValue && counts.ContainsKey(ActiveSubgroupType.Value)) ? ActiveSubgroupType : (orderedTypes.Count > 0 ? orderedTypes[0] : (UnitType?)null);
                    if (subLead == null) subLead = lead;

                    SetContextSelectionVisible(true);
                    _contextPortrait.Texture = subLead != null ? (SpriteVault.ForUnitPortrait(subLead.Type) ?? SpriteVault.ForUnit(subLead)) : SpriteVault.UnitFootman;
                    _contextTitle.Text = $"WARBAND ×{_selectedUnitIds.Count}";
                    var parts = new List<string>();
                    foreach (var ut in orderedTypes)
                    {
                        if (parts.Count >= 3) { parts.Add("..."); break; }
                        string sn = GameCatalog.GetUnit(ut).Name;
                        if (sn.Length > 12) sn = sn[..12];
                        bool isAct = orderedTypes.Count > 1 && effSub == ut;
                        parts.Add(isAct ? $"[{counts[ut]}× {sn}]" : $"{counts[ut]}× {sn}");
                    }
                    _contextSub.Text = orderedTypes.Count > 1 ? $"{string.Join(" • ", parts)}  [Tab]" : string.Join(" • ", parts);
                    ClearStatChips();
                    if (orderedTypes.Count >= 2)
                    {
                        _unitStatsRow.Visible = true;
                        for (int sti = 0; sti < orderedTypes.Count && sti < 4; sti++)
                        {
                            UnitType subUt = orderedTypes[sti];
                            bool isActSub = effSub.HasValue && effSub.Value == subUt;
                            string subShort = ShortSubgroupLabel(subUt);
                            var subBtn = new Button
                            {
                                CustomMinimumSize = new Vector2(0, 24),
                                FocusMode = Control.FocusModeEnum.None,
                                TooltipText = $"Switch active subgroup to {GameCatalog.GetUnit(subUt).Name} ({counts[subUt]}×) [Tab]"
                            };
                            Color subBg = isActSub
                                ? (_hudIsXeno ? new Color(0.24f, 0.14f, 0.36f, 0.96f) : new Color(0.22f, 0.18f, 0.08f, 0.96f))
                                : new Color(0.08f, 0.10f, 0.15f, 0.92f);
                            Color subRim = isActSub
                                ? (_hudIsXeno ? new Color(0.76f, 0.44f, 1.0f, 0.94f) : new Color(0.98f, 0.82f, 0.32f, 0.94f))
                                : new Color(0.36f, 0.42f, 0.56f, 0.62f);
                            subBtn.AddThemeStyleboxOverride("normal", MakePanelStyle(subBg, subRim, 1, 6, 2));
                            subBtn.AddThemeStyleboxOverride("hover", MakePanelStyle(subBg.Lightened(0.10f), subRim, 1, 6, 2));
                            subBtn.AddThemeStyleboxOverride("pressed", MakePanelStyle(subBg.Darkened(0.10f), subRim, 1, 6, 2));
                            var shb = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
                            shb.AddThemeConstantOverride("separation", 4);
                            var stex = SpriteVault.ForUnitType(subUt);
                            if (stex != null)
                                shb.AddChild(new TextureRect { Texture = stex, CustomMinimumSize = new Vector2(16, 16), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore });
                            var slbl = new Label { Text = $"{counts[subUt]}× {subShort}", VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
                            slbl.AddThemeFontOverride("font", _fontBold);
                            slbl.AddThemeFontSizeOverride("font_size", 11);
                            slbl.AddThemeColorOverride("font_color", isActSub ? (_hudIsXeno ? new Color(0.86f, 1.0f, 0.58f) : new Color(1f, 0.92f, 0.52f)) : new Color(0.86f, 0.90f, 0.96f));
                            shb.AddChild(slbl);
                            subBtn.AddChild(shb);
                            UnitType capSubUt = subUt;
                            subBtn.Pressed += () => OnSelectSubgroupType?.Invoke(capSubUt);
                            _unitStatsRow.AddChild(subBtn);
                        }
                    }
                    else
                        _unitStatsRow.Visible = false;
                    _heroXpBar.Visible = false;
                    _heroXpLabel.Visible = false;
                    _relicSocketRow.Visible = false;
                    _buildingProgRow.Visible = false;
                    ClearActions();

                    AddCmdTile("Move", SpriteVault.IconCmdMove, new Color(0.32f, 0.80f, 0.68f), () => OnBeginMoveUnit?.Invoke(_selectedUnitIds[0]), "Move entire selected warband in formation.");
                    AddCmdTile("A-Move\n[V]", SpriteVault.IconCmdAttack, new Color(0.92f, 0.40f, 0.30f), () => OnGroupAttackMove?.Invoke(), "Attack-Move entire selected group [V].");
                    AddCmdTile("Defend", SpriteVault.IconCmdHold, new Color(0.46f, 0.68f, 0.90f), () => OnGroupHold?.Invoke(), "Defend / Hold current positions [F8].");
                    AddCmdTile("Stop", SpriteVault.IconCmdLeave, new Color(0.76f, 0.40f, 0.40f), () => OnGroupStop?.Invoke(), "Cancel orders & stand ready [Backspace].");
                    // Active Subgroup cycling + subgroup caster/burrow quick-cast tiles
                    if (orderedTypes.Count > 1 && effSub.HasValue)
                    {
                        int curSubIdx = orderedTypes.IndexOf(effSub.Value);
                        UnitType nextSub = orderedTypes[(curSubIdx + 1) % orderedTypes.Count];
                        string curName = ShortSubgroupLabel(effSub.Value);
                        AddCmdTile($"Sub: {curName}\n[Tab]", SpriteVault.ForUnitType(effSub.Value) ?? SpriteVault.IconCmdAssign, new Color(0.48f, 0.72f, 0.96f), () => OnSelectSubgroupType?.Invoke(nextSub), $"Cycle active subgroup [Tab] ({curSubIdx + 1}/{orderedTypes.Count}) to cast subgroup abilities with [Q]/[E].");
                    }
                    UnitEntity? subCaster = null;
                    UnitEntity? subLurker = null;
                    for (int wi = 0; wi < _selectedUnitIds.Count; wi++)
                    {
                        var wu = _world.GetUnit(_selectedUnitIds[wi]);
                        if (wu == null || !wu.IsAlive || wu.IsHiddenInside) continue;
                        if (effSub.HasValue && wu.Type != effSub.Value) continue;
                        if (wu.Type == UnitType.SporeLurker) subLurker ??= wu;
                        if (wu.IsHero || GameCatalog.HasSpecialSkill1(wu))
                        {
                            if (subCaster == null || (wu.IsHero && wu.HeroSkillCooldown <= 0.05f) || (!wu.IsHero && wu.SpecialSkill1Cooldown <= 0.05f))
                                subCaster = wu;
                        }
                    }
                    if (subCaster != null)
                    {
                        int capCasterId = subCaster.Id;
                        if (subCaster.IsHero)
                        {
                            string skNm = GameCatalog.GetHeroSkillName(subCaster.HeroLineage);
                            AddCmdTile($"{(skNm.Length > 10 ? skNm[..10] : skNm)}\n[Q]", SpriteVault.IconStatMagic, new Color(0.96f, 0.78f, 0.28f), () => OnCastHeroSkill?.Invoke(capCasterId), $"Cast {skNm} [Q] with active subgroup Hero {subCaster.DisplayName}.");
                        }
                        else if (GameCatalog.HasSpecialSkill1(subCaster))
                        {
                            string skNm = GameCatalog.GetSpecialSkill1Name(subCaster);
                            AddCmdTile($"{(skNm.Length > 10 ? skNm[..10] : skNm)}\n[Q]", SpriteVault.IconStatMagic, new Color(0.54f, 0.76f, 1f), () => OnCastUnitSpecial1?.Invoke(capCasterId), $"Cast {skNm} [Q] with active subgroup {subCaster.Spec.Name}.");
                        }
                    }
                    if (subLurker != null)
                    {
                        int capLurkId = subLurker.Id;
                        AddCmdTile(subLurker.IsBurrowed ? "Unburrow\n[B]" : "Burrow\n[B]", SpriteVault.ForUnitType(UnitType.SporeLurker) ?? SpriteVault.IconCmdHold, new Color(0.76f, 0.36f, 0.96f), () => OnToggleBurrow?.Invoke(capLurkId), "Toggle Burrow ambush on Spore Lurker(s) [B].");
                    }
                    if (hasCombat)
                    {
                        bool canFormNew = pSquads.Count < 4;
                        AddCmdTile("New Co.", SpriteVault.IconCmdCrown, canFormNew ? new Color(0.94f, 0.76f, 0.32f) : new Color(0.44f, 0.44f, 0.48f), () => OnFormCompanyFromSelection?.Invoke(), canFormNew ? "Form a new Company from selected troops (workers excluded)" : "Max 4/4 companies active — assign to an existing Co. or Split", dimmed: !canFormNew);
                        int addedAssign = 0;
                        for (int si = 0; si < pSquads.Count && addedAssign < 4; si++)
                        {
                            var sq = pSquads[si];
                            if (sq.MemberIds.Count >= GameCatalog.MaxSquadMembers) continue;
                            int sqIdCap = sq.Id;
                            Color sc = WorldRenderer.GetSquadColor(sq.ColorIndex, _colorblindMode);
                            AddCmdTile($"->Co.{si + 1}", SpriteVault.IconCmdAssign, sc.Darkened(0.18f), () => OnAssignSelectionToSquad?.Invoke(sqIdCap), $"Assign all selected troops to {sq.Name}");
                            addedAssign++;
                        }
                        if (anyInSquad)
                            AddCmdTile("Split", SpriteVault.IconCmdLeave, new Color(0.84f, 0.56f, 0.32f), () => OnSplitSelectionFromCompanies?.Invoke(), "Detach selected troops from their company");
                    }
                    AddCmdTile($"Form:\n{GameCatalog.GetFormationName(GroupFormation)}", SpriteVault.IconCmdRally, new Color(0.46f, 0.80f, 0.94f), () => OnGroupCycleFormation?.Invoke(), $"{GameCatalog.GetFormationTooltip(GroupFormation)} [O]");
                    AutoFitContextDockHeight();
                    return;
                }
            }
            if (_selectedSquadId >= 0)
            {
                var sq = _world.GetSquad(_selectedSquadId);
                if (sq == null) _selectedSquadId = -1;
                else
                {
                    var lt = _world.GetUnit(sq.LieutenantUnitId);
                    SquadEntity? mergeTarget = null;
                    if (lt?.IsCommander != true)
                    {
                        var sibsForKey = _world.GetFactionSquads(LocalFaction);
                        int needSlots = sq.MemberIds.Count + (lt != null && lt.IsAlive ? 1 : 0);
                        float bestScore = float.MaxValue;
                        for (int si = 0; si < sibsForKey.Count; si++)
                        {
                            var cand = sibsForKey[si];
                            if (cand.Id == sq.Id) continue;
                            int free = GameCatalog.MaxSquadMembers - cand.MemberIds.Count;
                            if (free <= 0) continue;
                            var cLt = _world.GetUnit(cand.LieutenantUnitId);
                            bool isCmdrSq = cLt?.IsCommander == true;
                            float dist = lt != null && cLt != null ? Vec2.Distance(lt.Position, cLt.Position) : 0f;
                            // Prefer non-Commander siblings with enough room for all troops, then nearest
                            float score = (isCmdrSq ? 100000f : 0f) + (free >= needSlots ? 0f : 20000f) + dist - free * 10f;
                            if (score < bestScore) { bestScore = score; mergeTarget = cand; }
                        }
                    }
                    // Collect distinct live UnitTypes across Company (Lieutenant + Members) for mobile/desktop Subgroup [Tab] parity!
                    _sqSubTypesScratch.Clear();
                    _sqUnitsScratch.Clear();
                    var sqOrderedTypes = _sqSubTypesScratch;
                    var sqAllUnits = _sqUnitsScratch;
                    if (lt != null && lt.IsAlive && !lt.IsHiddenInside)
                    {
                        sqAllUnits.Add(lt);
                        sqOrderedTypes.Add(lt.Type);
                    }
                    for (int mi = 0; mi < sq.MemberIds.Count; mi++)
                    {
                        var mu = _world.GetUnit(sq.MemberIds[mi]);
                        if (mu == null || !mu.IsAlive || mu.IsHiddenInside || (lt != null && mu.Id == lt.Id)) continue;
                        sqAllUnits.Add(mu);
                        if (!sqOrderedTypes.Contains(mu.Type)) sqOrderedTypes.Add(mu.Type);
                    }
                    UnitType? sqEffSub = (ActiveSubgroupType.HasValue && sqOrderedTypes.Contains(ActiveSubgroupType.Value))
                        ? ActiveSubgroupType.Value
                        : (sqOrderedTypes.Count > 0 ? sqOrderedTypes[0] : (UnitType?)null);
                    UnitEntity? sqSubCaster = null;
                    UnitEntity? sqSubLurker = null;
                    for (int mi = 0; mi < sqAllUnits.Count; mi++)
                    {
                        var mu = sqAllUnits[mi];
                        if (sqEffSub.HasValue && mu.Type != sqEffSub.Value) continue;
                        if (mu.Type == UnitType.SporeLurker) sqSubLurker ??= mu;
                        if (lt != null && mu.Id == lt.Id) continue; // Officer's own skills already have dedicated tiles
                        if (mu.IsHero || GameCatalog.HasSpecialSkill1(mu))
                        {
                            if (sqSubCaster == null || (mu.IsHero && mu.HeroSkillCooldown <= 0.05f) || (!mu.IsHero && mu.SpecialSkill1Cooldown <= 0.05f))
                                sqSubCaster = mu;
                        }
                    }
                    string ltRelicKey = "";
                    if (lt != null && lt.Relics.Count > 0)
                        for (int ri = 0; ri < lt.Relics.Count; ri++) ltRelicKey += $"{(int)lt.Relics[ri]},";
                    key += $"_{sq.Order}_{sq.Formation}_{sq.MemberIds.Count}_{sq.AutoRecruit}_{sq.AttachedToCommander}_{sqOrderedTypes.Count}_{sqEffSub}_{sqSubCaster?.Id ?? -1}_{sqSubLurker?.IsBurrowed}_{lt?.IsCommander}_{lt?.IsHero}_{lt?.HeroLevel}_{lt?.TalentTier1}_{lt?.TalentTier2}_{lt?.Relics.Count}_{ltRelicKey}_{lt?.Consumables.Count}_{lt?.HasVenomOrb}_{lt?.Disciplines}_{lt?.LtArchetype}_{cmdr != null}_{cmdr?.Directive}_{mergeTarget?.Id ?? -1}_{(int)MathF.Ceiling(lt?.HeroSkillCooldown ?? 0f)}_{(int)MathF.Ceiling(lt?.HeroUltCooldown ?? 0f)}_{(int)MathF.Ceiling(lt?.SpecialSkill1Cooldown ?? 0f)}_{(int)MathF.Ceiling(lt?.SpecialSkill2Cooldown ?? 0f)}_{(lt != null && _world.IsHeroNearMerchant(lt))}_{(lt != null && _world.IsUnitNearMerchant(lt))}_{_world.MercenaryStock[0]}{_world.MercenaryStock[1]}{_world.MercenaryStock[2]}";
                    if (!force && key == _lastContextKey) return;
                    _lastContextKey = key;

                    SetContextSelectionVisible(true);
                    _contextPortrait.Texture = lt != null
                        ? (lt.IsHero
                            ? (SpriteVault.ForCampaignHero(lt.CampaignHeroId) ?? SpriteVault.ForHeroPortrait(lt.HeroLineage))
                            : (SpriteVault.ForUnitPortrait(lt.Type) ?? SpriteVault.ForUnit(lt)))
                        : SpriteVault.UnitLieutenant;
                    string coTag = FormatCompanyNumberTag(sq.Id);
                    _contextTitle.Text = (lt?.IsCommander == true ? "CMDR " : "") + $"{coTag}{sq.Name.ToUpperInvariant()}";
                    string leadLabel = lt != null ? $"{lt.DisplayName} ({lt.Spec.Name}) • " : "";
                    string subTag = (sqOrderedTypes.Count > 1 && sqEffSub.HasValue && (lt == null || sqEffSub.Value != lt.Type)) ? $" • [{GameCatalog.GetUnit(sqEffSub.Value).Name}]" : "";
                    _contextSub.Text = $"{leadLabel}{sq.MemberIds.Count + 1}/{GameCatalog.MaxSquadMembers + 1} • {FormatSquadOrder(sq.Order)}{subTag}";
                    RebuildCompanyStatChips(sq, lt);
                    _heroXpBar.Visible = lt?.IsHero == true;
                    _heroXpLabel.Visible = lt?.IsHero == true;
                    if (lt?.IsHero == true)
                    {
                        _heroXpBar.MaxValue = Math.Max(1, lt.HeroXpNext); _heroXpBar.Value = lt.HeroXp;
                        _heroXpLabel.Text = $"XP {lt.HeroXp}/{lt.HeroXpNext}";
                        RefreshRelicSockets(lt);
                    }
                    else _relicSocketRow.Visible = false;
                    _buildingProgRow.Visible = false;
                    ClearActions();

                    AddCmdTile("Move", SpriteVault.IconCmdMove, new Color(0.32f, 0.80f, 0.68f), () => OnBeginMoveSquad?.Invoke(sq.Id), "Move company to location");
                    AddCmdTile($"Form:\n{GameCatalog.GetFormationName(sq.Formation)}", SpriteVault.IconCmdRally, new Color(0.46f, 0.80f, 0.94f), () => OnCycleSquadFormation?.Invoke(sq.Id), $"{GameCatalog.GetFormationTooltip(sq.Formation)} [O]");
                    if (lt?.IsCommander == true)
                    {
                        bool s1Ready = lt.SpecialSkill1Cooldown <= 0.1f;
                        bool s2Ready = lt.SpecialSkill2Cooldown <= 0.1f;
                        int cid = lt.Id;
                        bool isXCmdr = lt.Spec.IsXeno;
                        AddCmdTile(s1Ready ? (isXCmdr ? "Hive\nPulse" : "Warhorn") : $"{(isXCmdr ? "Pulse" : "Horn")} {(int)MathF.Ceiling(lt.SpecialSkill1Cooldown)}s", SpriteVault.IconCmdCrown,
                            s1Ready ? (isXCmdr ? new Color(0.64f, 0.92f, 0.30f) : new Color(0.96f, 0.72f, 0.24f)) : new Color(0.46f, 0.46f, 0.52f),
                            () => OnCastUnitSpecial1?.Invoke(cid), GameCatalog.GetSpecialSkill1Tooltip(lt), dimmed: !s1Ready);
                        AddCmdTile(s2Ready ? (isXCmdr ? "Hive\nCall" : "Banner") : $"{(isXCmdr ? "Call" : "Ban")} {(int)MathF.Ceiling(lt.SpecialSkill2Cooldown)}s", SpriteVault.IconRelicCrown,
                            s2Ready ? (isXCmdr ? new Color(0.76f, 0.38f, 0.92f) : new Color(0.92f, 0.52f, 0.28f)) : new Color(0.46f, 0.46f, 0.52f),
                            () => OnCastUnitSpecial2?.Invoke(cid), GameCatalog.GetSpecialSkill2Tooltip(lt), dimmed: !s2Ready);
                        var curDir = cmdr?.Directive ?? CommanderDirective.DefendRealm;
                        AddCmdTile(curDir == CommanderDirective.DefendRealm ? "• Defend" : "Defend", SpriteVault.IconCmdGuard, curDir == CommanderDirective.DefendRealm ? new Color(0.58f, 0.86f, 1.0f) : new Color(0.46f, 0.72f, 0.96f), () => OnCommanderDirective?.Invoke(CommanderDirective.DefendRealm), "All squads guard camp");
                        AddCmdTile(curDir == CommanderDirective.CreepAndLevel ? "• Creep" : "Creep", SpriteVault.IconCmdHunt, curDir == CommanderDirective.CreepAndLevel ? new Color(1.0f, 0.86f, 0.48f) : new Color(0.96f, 0.72f, 0.36f), () => OnCommanderDirective?.Invoke(CommanderDirective.CreepAndLevel), "Hunt neutral camps for relics & XP");
                        AddCmdTile(curDir == CommanderDirective.ExpandAndFortify ? "• Expand" : "Expand", SpriteVault.IconDutyBuild, curDir == CommanderDirective.ExpandAndFortify ? new Color(0.58f, 0.96f, 0.70f) : new Color(0.46f, 0.82f, 0.58f), () => OnCommanderDirective?.Invoke(CommanderDirective.ExpandAndFortify), "Hold expansion ore veins");
                        AddCmdTile(curDir == CommanderDirective.GrandAssault ? "• Assault" : "Assault", SpriteVault.IconCmdAttack, curDir == CommanderDirective.GrandAssault ? new Color(1.0f, 0.58f, 0.52f) : new Color(0.96f, 0.44f, 0.40f), () => OnCommanderDirective?.Invoke(CommanderDirective.GrandAssault), "Grand assault on enemy Keep");
                        AddCmdTile("Assign", SpriteVault.IconCmdAssign, new Color(0.32f, 0.84f, 0.66f), () => OnBeginAssignToSquad?.Invoke(sq.Id), "Tap soldiers on map to assign");
                        AddCmdTile(sq.AutoRecruit ? "Auto: On" : "Auto: Off", SpriteVault.IconCmdEvolve, sq.AutoRecruit ? new Color(0.44f, 0.74f, 0.60f) : new Color(0.52f, 0.52f, 0.58f), () => OnToggleAutoRecruit?.Invoke(sq.Id), "Toggle balanced auto-recruit");
                        AddCmdTile("Gather", SpriteVault.IconPop, new Color(0.50f, 0.82f, 0.54f), () => OnGatherToSquad?.Invoke(sq.Id), "Gather all nearby free combat units (never workers) under this banner");
                        if (sq.MemberIds.Count >= 2)
                            AddCmdTile("Split 1/2", SpriteVault.IconCmdLeave, new Color(0.84f, 0.56f, 0.32f), () => OnSplitSquadHalf?.Invoke(sq.Id), "Split half of this company into a new Company (or detach if 4/4)");
                        AddCmdTile("Rally All", SpriteVault.IconCmdCrown, new Color(0.84f, 0.68f, 0.36f), () => OnRallyAllSquads?.Invoke(), "Attach all squads to Commander");
                    }
                    else
                    {
                        AddCmdTile("Guard", SpriteVault.IconCmdGuard, new Color(0.48f, 0.76f, 0.98f), () => OnBeginSquadOrder?.Invoke(sq.Id, SquadOrderType.GuardCamp), "Guard camp perimeter");
                        AddCmdTile("Hold", SpriteVault.IconCmdHold, new Color(0.44f, 0.82f, 0.94f), () => OnBeginSquadOrder?.Invoke(sq.Id, SquadOrderType.HoldZone), "Hold tapped area");
                        AddCmdTile("Hunt", SpriteVault.IconCmdHunt, new Color(0.96f, 0.72f, 0.34f), () => OnBeginSquadOrder?.Invoke(sq.Id, SquadOrderType.HuntArea), "Patrol & hunt enemies");
                        AddCmdTile("Attack", SpriteVault.IconCmdAttack, new Color(0.96f, 0.44f, 0.40f), () => OnBeginSquadOrder?.Invoke(sq.Id, SquadOrderType.AttackTarget), "Attack target zone");
                        AddCmdTile("Assign", SpriteVault.IconCmdAssign, new Color(0.32f, 0.84f, 0.66f), () => OnBeginAssignToSquad?.Invoke(sq.Id), "Tap soldiers on map to assign");
                        AddCmdTile("Gather", SpriteVault.IconPop, new Color(0.50f, 0.82f, 0.54f), () => OnGatherToSquad?.Invoke(sq.Id), "Gather all nearby free combat units (never workers) under this banner");
                        if (sq.MemberIds.Count >= 2)
                            AddCmdTile("Split 1/2", SpriteVault.IconCmdLeave, new Color(0.84f, 0.56f, 0.32f), () => OnSplitSquadHalf?.Invoke(sq.Id), "Split half of this company into a new Company (or detach if 4/4)");
                        if (mergeTarget != null && lt?.IsCommander != true)
                        {
                            int srcIdCap = sq.Id, dstIdCap = mergeTarget.Id;
                            string dstTag = FormatCompanyNumberTag(mergeTarget.Id).Trim();
                            if (string.IsNullOrEmpty(dstTag)) dstTag = mergeTarget.Name;
                            AddCmdTile($"Merge\n-> {dstTag}", SpriteVault.IconCmdAssign, new Color(0.40f, 0.78f, 0.58f), () => OnMergeSquad?.Invoke(srcIdCap, dstIdCap), $"Merge this company into {mergeTarget.Name}");
                        }
                        AddCmdTile(sq.AutoRecruit ? "Auto: On" : "Auto: Off", SpriteVault.IconCmdEvolve, sq.AutoRecruit ? new Color(0.44f, 0.74f, 0.60f) : new Color(0.52f, 0.52f, 0.58f), () => OnToggleAutoRecruit?.Invoke(sq.Id), "Toggle balanced auto-recruit");
                        if (lt != null && lt.Rank == OfficerRank.Lieutenant && cmdr == null)
                            AddCmdTile("Cmdr", SpriteVault.IconCmdCrown, new Color(0.96f, 0.78f, 0.34f), () => OnPromoteCommander?.Invoke(lt.Id), "Promote Lieutenant to Army Commander", 0, GameCatalog.CommanderPromoteCostOre);
                        else if (cmdr != null && !sq.AttachedToCommander)
                            AddCmdTile("Join Cmd", SpriteVault.IconCmdCrown, new Color(0.68f, 0.58f, 0.88f), () => OnReattachSquad?.Invoke(sq.Id), "Reattach company to Commander");
                    }
                    if (lt != null && lt.IsHero)
                    {
                        bool hSkR = lt.HeroSkillCooldown <= 0.05f;
                        string hSkN = GameCatalog.GetHeroSkillName(lt.HeroLineage);
                        string hSkCd = FormatHeroCooldownLabel(GameCatalog.GetHeroSkillShortLabel(lt.HeroLineage), (int)MathF.Ceiling(lt.HeroSkillCooldown));
                        int hLid = lt.Id;
                        AddCmdTile(hSkR ? hSkN : hSkCd, SpriteVault.IconStatMagic,
                            hSkR ? new Color(0.44f, 0.74f, 0.98f) : new Color(0.46f, 0.46f, 0.52f),
                            () => OnCastHeroSkill?.Invoke(hLid), $"{hSkN} [Q] — {GameCatalog.GetUnitMagicSummary(lt)}", dimmed: !hSkR);
                        if (lt.HeroLevel >= 6)
                        {
                            bool hUlR = lt.HeroUltCooldown <= 0.05f;
                            string hUlN = GameCatalog.GetHeroUltName(lt.HeroLineage);
                            string hUlCd = FormatHeroCooldownLabel(GameCatalog.GetHeroUltShortLabel(lt.HeroLineage), (int)MathF.Ceiling(lt.HeroUltCooldown));
                            AddCmdTile(hUlR ? hUlN : hUlCd, SpriteVault.IconRelicCrown,
                                hUlR ? new Color(0.98f, 0.68f, 0.28f) : new Color(0.46f, 0.46f, 0.52f),
                                () => OnCastHeroUlt?.Invoke(hLid), $"{hUlN} [E] — Ultimate — {GameCatalog.GetUnitMagicSummary(lt)}", dimmed: !hUlR);
                        }
                        if (lt.HeroLevel >= 3 && lt.TalentTier1 == HeroTalent.None)
                        {
                            AddCmdTile("Lv3:Might", SpriteVault.IconUpgWeapon, new Color(0.86f, 0.46f, 0.24f), () => OnChooseHeroTalent?.Invoke(hLid, HeroTalent.VanguardMight), GameCatalog.GetTalentTooltip(HeroTalent.VanguardMight));
                            AddCmdTile("Lv3:Swift", SpriteVault.IconCmdMove, new Color(0.34f, 0.78f, 0.94f), () => OnChooseHeroTalent?.Invoke(hLid, HeroTalent.ArcaneSwiftness), GameCatalog.GetTalentTooltip(HeroTalent.ArcaneSwiftness));
                        }
                        if (lt.HeroLevel >= 6 && lt.TalentTier2 == HeroTalent.None)
                        {
                            AddCmdTile("Lv6:Titan", SpriteVault.IconStatArmor, new Color(0.46f, 0.78f, 0.42f), () => OnChooseHeroTalent?.Invoke(hLid, HeroTalent.TitanResilience), GameCatalog.GetTalentTooltip(HeroTalent.TitanResilience));
                            AddCmdTile("Lv6:Aura", SpriteVault.IconCmdCrown, new Color(0.96f, 0.74f, 0.26f), () => OnChooseHeroTalent?.Invoke(hLid, HeroTalent.WarcallerAura), GameCatalog.GetTalentTooltip(HeroTalent.WarcallerAura));
                        }
                        if (_world.IsHeroNearMerchant(lt))
                        {
                            bool bagFull = lt.Consumables.Count >= GameCatalog.MaxConsumablesPerHero;
                            int sCost = GameCatalog.GetMerchantItemCost(MerchantItemKind.HealingSalve);
                            int pCost = GameCatalog.GetMerchantItemCost(MerchantItemKind.TownPortal);
                            int vCost = GameCatalog.GetMerchantItemCost(MerchantItemKind.OrbOfVenom);
                            int curOre = _world.GetFaction(LocalFaction).Ore;
                            AddCmdTile("Salve", SpriteVault.IconItemSalve ?? SpriteVault.IconRelicChalice, new Color(0.34f, 0.84f, 0.46f), () => OnBuyMerchantItem?.Invoke(hLid, MerchantItemKind.HealingSalve), bagFull ? "Consumable bag full (2/2)" : GameCatalog.GetMerchantItemTooltip(MerchantItemKind.HealingSalve), costOre: sCost, dimmed: bagFull || curOre < sCost);
                            AddCmdTile("Portal", SpriteVault.IconItemPortal ?? SpriteVault.IconCmdRally, new Color(0.42f, 0.72f, 0.96f), () => OnBuyMerchantItem?.Invoke(hLid, MerchantItemKind.TownPortal), bagFull ? "Consumable bag full (2/2)" : GameCatalog.GetMerchantItemTooltip(MerchantItemKind.TownPortal), costOre: pCost, dimmed: bagFull || curOre < pCost);
                            if (!lt.HasVenomOrb)
                                AddCmdTile("Venom", SpriteVault.IconRelicFang, new Color(0.56f, 0.90f, 0.26f), () => OnBuyMerchantItem?.Invoke(hLid, MerchantItemKind.OrbOfVenom), GameCatalog.GetMerchantItemTooltip(MerchantItemKind.OrbOfVenom), costOre: vCost, dimmed: curOre < vCost);
                        }
                        for (int ci = 0; ci < lt.Consumables.Count && ci < GameCatalog.MaxConsumablesPerHero; ci++)
                        {
                            int slot = ci;
                            var ck = lt.Consumables[ci];
                            string keyTag = ci == 0 ? "[C]" : "[N]";
                            Color cCol = ck == HeroConsumableKind.HealingSalve ? new Color(0.24f, 0.86f, 0.48f)
                                : (ck == HeroConsumableKind.TownPortal ? new Color(0.34f, 0.72f, 0.98f) : new Color(0.96f, 0.78f, 0.30f));
                            AddCmdTile($"{GameCatalog.GetConsumableShort(ck)}\n{keyTag}", SpriteVault.ForConsumable(ck), cCol,
                                () => OnUseHeroConsumable?.Invoke(hLid, slot),
                                $"{GameCatalog.GetConsumableName(ck)} {keyTag}: {GameCatalog.GetConsumableSummary(ck)}");
                        }
                    }
                    if (lt != null && _world.IsUnitNearMerchant(lt) && sq.Faction == LocalFaction)
                    {
                        var mFs = _world.GetFaction(LocalFaction);
                        bool mPopFull = mFs.PopUsed >= mFs.PopCap;
                        string mPfTip = mFs.Race == RaceId.XenoHive ? "Population Full — morph a Brood Pit to hire mercenaries." : "Population Full — build a Hovel to hire mercenaries.";
                        var ms0 = SimulationWorld.GetMercenarySpec(MercenaryKind.IroncladSellsword);
                        var ms1 = SimulationWorld.GetMercenarySpec(MercenaryKind.FrostbowOutrider);
                        var ms2 = SimulationWorld.GetMercenarySpec(MercenaryKind.PowderSapper);
                        int ltHireId = lt.Id;
                        if (_world.MercenaryStock[0] > 0)
                            AddCmdTile($"Sellsword ×{_world.MercenaryStock[0]}", SpriteVault.ForUnitType(ms0.BaseType), new Color(0.84f, 0.72f, 0.40f), () => OnHireMercenary?.Invoke(ltHireId, MercenaryKind.IroncladSellsword), mPopFull ? mPfTip : "Mercenary Guild: Hire Ironclad Sellsword (+55 HP, +2 Armor, +4 Dmg).", 0, ms0.CostOre, dimmed: mPopFull || mFs.Ore < ms0.CostOre);
                        if (_world.MercenaryStock[1] > 0)
                            AddCmdTile($"Outrider ×{_world.MercenaryStock[1]}", SpriteVault.ForUnitType(ms1.BaseType), new Color(0.46f, 0.80f, 0.92f), () => OnHireMercenary?.Invoke(ltHireId, MercenaryKind.FrostbowOutrider), mPopFull ? mPfTip : "Mercenary Guild: Hire Frostbow Outrider (+25 HP, +4 Dmg, Frost slow arrows).", 0, ms1.CostOre, dimmed: mPopFull || mFs.Ore < ms1.CostOre);
                        if (_world.MercenaryStock[2] > 0)
                            AddCmdTile($"Sapper ×{_world.MercenaryStock[2]}", SpriteVault.ForUnitType(ms2.BaseType), new Color(0.96f, 0.56f, 0.28f), () => OnHireMercenary?.Invoke(ltHireId, MercenaryKind.PowderSapper), mPopFull ? mPfTip : "Mercenary Guild: Hire Powder Sapper (+35 HP, +8 Dmg).", 0, ms2.CostOre, dimmed: mPopFull || mFs.Ore < ms2.CostOre);
                    }
                    if (sqOrderedTypes.Count > 1 && sqEffSub.HasValue)
                    {
                        int curSqSubIdx = sqOrderedTypes.IndexOf(sqEffSub.Value);
                        UnitType nextSqSub = sqOrderedTypes[(curSqSubIdx + 1) % sqOrderedTypes.Count];
                        string curSqName = ShortSubgroupLabel(sqEffSub.Value);
                        AddCmdTile($"Sub: {curSqName}\n[Tab]", SpriteVault.ForUnitType(sqEffSub.Value) ?? SpriteVault.IconCmdAssign, new Color(0.48f, 0.72f, 0.96f), () => OnSelectSubgroupType?.Invoke(nextSqSub), $"Cycle Company subgroup [Tab] ({curSqSubIdx + 1}/{sqOrderedTypes.Count}) to cast member skills with [Q]/[E].");
                    }
                    if (sqSubCaster != null)
                    {
                        int capSqCasterId = sqSubCaster.Id;
                        if (sqSubCaster.IsHero)
                        {
                            string skNm = GameCatalog.GetHeroSkillName(sqSubCaster.HeroLineage);
                            AddCmdTile($"{(skNm.Length > 10 ? skNm[..10] : skNm)}\n[Q]", SpriteVault.IconStatMagic, new Color(0.96f, 0.78f, 0.28f), () => OnCastHeroSkill?.Invoke(capSqCasterId), $"Cast {skNm} [Q] with Company Hero {sqSubCaster.DisplayName}.");
                        }
                        else if (GameCatalog.HasSpecialSkill1(sqSubCaster))
                        {
                            string skNm = GameCatalog.GetSpecialSkill1Name(sqSubCaster);
                            AddCmdTile($"{(skNm.Length > 10 ? skNm[..10] : skNm)}\n[Q]", SpriteVault.IconStatMagic, new Color(0.54f, 0.76f, 1f), () => OnCastUnitSpecial1?.Invoke(capSqCasterId), $"Cast {skNm} [Q] with Company {sqSubCaster.Spec.Name}.");
                        }
                    }
                    if (sqSubLurker != null)
                    {
                        int capSqLurkId = sqSubLurker.Id;
                        AddCmdTile(sqSubLurker.IsBurrowed ? "Unburrow\n[B]" : "Burrow\n[B]", SpriteVault.ForUnitType(UnitType.SporeLurker) ?? SpriteVault.IconCmdHold, new Color(0.76f, 0.36f, 0.96f), () => OnToggleBurrow?.Invoke(capSqLurkId), "Toggle Burrow ambush on Company Spore Lurker(s) [B].");
                    }
                    if (lt != null)
                        AddHeroAscendOrHintTile(lt, canAscendMore, hasAltar, heroCount, locRace);
                    if (lt != null && !lt.IsHero && lt.Disciplines != TrainingDiscipline.AllThree && GameCatalog.CountDisciplines(lt.Disciplines) == 2)
                        AddMissingDojoButtons(lt, compactChampionLabel: true);
                    AutoFitContextDockHeight();
                    return;
                }
            }

            if (_selectedUnitId >= 0)
            {
                var u = _world.GetUnit(_selectedUnitId);
                if (u != null && u.IsAlive)
                {
                    key += $"_{u.Type}_{u.Rank}_{u.State}_{u.SquadId}_{u.TrainingBuildingId}_{u.HoldManualPosition}_{u.IsBurrowed}_{u.AutoCastEnabled}_{u.HealCooldownTimer <= 0.1f}_{u.IsHero}_{u.HeroLevel}_{u.TalentTier1}_{u.TalentTier2}_{u.HasVenomOrb}_{(int)u.AttackDamage}_{(int)u.Armor}_{u.AssignedDuty}_{u.Relics.Count}_{u.Consumables.Count}_{u.Disciplines}_{u.LtArchetype}_{(int)MathF.Ceiling(u.HeroSkillCooldown)}_{(int)MathF.Ceiling(u.HeroUltCooldown)}_{(int)MathF.Ceiling(u.SpecialSkill1Cooldown)}_{(int)MathF.Ceiling(u.SpecialSkill2Cooldown)}_{(int)MathF.Ceiling(u.CreepNodeCooldown)}_{u.IsMilitia}_{(u.IsShielded ? (int)MathF.Ceiling(u.ShieldHp) : 0)}_{_world.IsUnitNearMerchant(u)}_{_world.IsHeroNearMerchant(u)}_{_world.MercenaryStock[0]}{_world.MercenaryStock[1]}{_world.MercenaryStock[2]}";
                    if (!force && key == _lastContextKey)
                    {
                        if (_contextHpChipLbl != null && IsInstanceValid(_contextHpChipLbl))
                        {
                            string hpTxt = $"{(int)u.Hp}/{(int)u.MaxHp}";
                            if (_contextHpChipLbl.Text != hpTxt) _contextHpChipLbl.Text = hpTxt;
                        }
                        if (u.IsHero)
                        {
                            _heroXpBar.MaxValue = Math.Max(1, u.HeroXpNext);
                            _heroXpBar.Value = u.HeroXp;
                            string xpTxt = $"XP {u.HeroXp}/{u.HeroXpNext}";
                            if (_heroXpLabel.Text != xpTxt) _heroXpLabel.Text = xpTxt;
                        }
                        return;
                    }
                    _lastContextKey = key;

                    SetContextSelectionVisible(true);
                    _contextPortrait.Texture = u.IsHero
                        ? (SpriteVault.ForCampaignHero(u.CampaignHeroId) ?? SpriteVault.ForHeroPortrait(u.HeroLineage))
                        : (SpriteVault.ForUnitPortrait(u.Type) ?? SpriteVault.ForUnit(u));
                    _contextTitle.Text = u.DisplayName.ToUpperInvariant();
                    string coBadge = u.IsCombatUnit ? (u.SquadId >= 0 ? FormatCompanyBadge(u.SquadId) : "FREE") : FormatUnitAction(u);
                    string clsBadge = GameCatalog.GetUnitClassBadge(u.Type);
                    string unitTypeTag = string.Equals(u.DisplayName, u.Spec.Name, StringComparison.OrdinalIgnoreCase)
                        ? clsBadge
                        : $"{u.Spec.Name} ({clsBadge})";
                    _contextSub.Text = u.IsHero ? $"LV.{u.HeroLevel} • {unitTypeTag} • {coBadge}" : $"{unitTypeTag} • {coBadge}";
                    RebuildUnitStatChips(u);
                    _heroXpBar.Visible = u.IsHero;
                    _heroXpLabel.Visible = u.IsHero;
                    if (u.IsHero)
                    {
                        _heroXpBar.MaxValue = Math.Max(1, u.HeroXpNext); _heroXpBar.Value = u.HeroXp;
                        _heroXpLabel.Text = $"XP {u.HeroXp}/{u.HeroXpNext}";
                        RefreshRelicSockets(u);
                    }
                    else _relicSocketRow.Visible = false;
                    _buildingProgRow.Visible = false;
                    ClearActions();
                    if (u.Faction == LocalFaction)
                    {
                        AddCmdTile("Move", SpriteVault.IconCmdMove, new Color(0.32f, 0.80f, 0.68f), () => OnBeginMoveUnit?.Invoke(u.Id), "Move unit directly");
                        if (u.IsCombatUnit)
                        {
                            AddCmdTile("A-Move", SpriteVault.IconCmdAttack, new Color(0.92f, 0.44f, 0.32f), () => OnBeginAttackMoveUnit?.Invoke(u.Id), "Attack-Move [V]: engage hostiles along the path.");
                            AddCmdTile("Defend", SpriteVault.IconCmdHold, new Color(0.46f, 0.68f, 0.90f), () => OnHoldUnit?.Invoke(u.Id), "Defend / Hold Position [F8]: guard this spot without chasing.");
                            AddCmdTile("Patrol", SpriteVault.IconCmdHunt, new Color(0.36f, 0.78f, 0.98f), () => OnBeginPatrolUnit?.Invoke(u.Id), "Patrol [L]: loop between here and tapped point, engaging hostiles.");
                            AddCmdTile("Stop", SpriteVault.IconCmdLeave, new Color(0.76f, 0.40f, 0.40f), () => OnStopUnit?.Invoke(u.Id), "Stop [Backspace]: cancel current order immediately.");
                        }
                        if (u.CanAttackGround)
                            AddCmdTile("Bombard", SpriteVault.IconCmdAttack, new Color(1.0f, 0.62f, 0.20f), () => OnBeginBombardUnit?.Invoke(u.Id), "Bombard Ground: shell ground area with splash (hits burrowed units & fog).");
                        if (u.Type == UnitType.SporeLurker)
                            AddCmdTile(u.IsBurrowed ? "Unburrow" : "Burrow", SpriteVault.IconCmdHold, u.IsBurrowed ? new Color(0.84f, 0.36f, 0.96f) : new Color(0.46f, 0.86f, 0.28f), () => OnToggleBurrow?.Invoke(u.Id), "Burrow [B]: stealth, +30% range, +35% dmg, +3 HP/s regen (immobile).");
                        if (u.CanHeal)
                            AddCmdTile(u.AutoCastEnabled ? "Heal: ON" : "Heal: OFF", SpriteVault.IconStatMagic, u.AutoCastEnabled ? new Color(0.30f, 0.86f, 0.56f) : new Color(0.46f, 0.46f, 0.52f), () => OnToggleAutoCast?.Invoke(u.Id), "Toggle autonomous healing spell casting on nearby wounded allies.");
                        if (u.IsWorker)
                        {
                            AddCmdTile("Timber", SpriteVault.IconTimber, u.AssignedDuty == WorkerDuty.GatherTimber ? new Color(0.50f, 0.86f, 0.52f) : new Color(0.46f, 0.62f, 0.48f), () => OnSetWorkerDuty?.Invoke(u.Id, WorkerDuty.GatherTimber), "Gather Timber");
                            AddCmdTile("Ore", SpriteVault.IconOre, u.AssignedDuty == WorkerDuty.MineOre ? new Color(0.96f, 0.78f, 0.34f) : new Color(0.66f, 0.56f, 0.36f), () => OnSetWorkerDuty?.Invoke(u.Id, WorkerDuty.MineOre), "Mine Ore");
                            AddCmdTile("Build", SpriteVault.IconDutyBuild, u.AssignedDuty == WorkerDuty.BuildAndRepair ? new Color(0.52f, 0.76f, 0.98f) : new Color(0.48f, 0.58f, 0.72f), () => OnSetWorkerDuty?.Invoke(u.Id, WorkerDuty.BuildAndRepair), "Build & repair structures");
                            if (u.AssignedDuty != WorkerDuty.Auto)
                                AddCmdTile("Auto", SpriteVault.IconCmdEvolve, new Color(0.62f, 0.58f, 0.78f), () => OnSetWorkerDuty?.Invoke(u.Id, WorkerDuty.Auto), "Resume autonomous duty balance");
                        }
                        if (u.IsHero)
                        {
                            bool hSkR = u.HeroSkillCooldown <= 0.05f;
                            string hSkN = GameCatalog.GetHeroSkillName(u.HeroLineage);
                            string hSkCd = FormatHeroCooldownLabel(GameCatalog.GetHeroSkillShortLabel(u.HeroLineage), (int)MathF.Ceiling(u.HeroSkillCooldown));
                            AddCmdTile(hSkR ? hSkN : hSkCd, SpriteVault.IconStatMagic,
                                hSkR ? new Color(0.44f, 0.74f, 0.98f) : new Color(0.46f, 0.46f, 0.52f),
                                () => OnCastHeroSkill?.Invoke(u.Id), $"{hSkN} [Q] — {GameCatalog.GetUnitMagicSummary(u)}", dimmed: !hSkR);
                            if (u.HeroLevel >= 6)
                            {
                                bool hUlR = u.HeroUltCooldown <= 0.05f;
                                string hUlN = GameCatalog.GetHeroUltName(u.HeroLineage);
                                string hUlCd = FormatHeroCooldownLabel(GameCatalog.GetHeroUltShortLabel(u.HeroLineage), (int)MathF.Ceiling(u.HeroUltCooldown));
                                AddCmdTile(hUlR ? hUlN : hUlCd, SpriteVault.IconRelicCrown,
                                    hUlR ? new Color(0.98f, 0.68f, 0.28f) : new Color(0.46f, 0.46f, 0.52f),
                                    () => OnCastHeroUlt?.Invoke(u.Id), $"{hUlN} [E] — Ultimate — {GameCatalog.GetUnitMagicSummary(u)}", dimmed: !hUlR);
                            }
                            if (u.HeroLevel >= 3 && u.TalentTier1 == HeroTalent.None)
                            {
                                AddCmdTile("Lv3:Might", SpriteVault.IconUpgWeapon, new Color(0.86f, 0.46f, 0.24f), () => OnChooseHeroTalent?.Invoke(u.Id, HeroTalent.VanguardMight), GameCatalog.GetTalentTooltip(HeroTalent.VanguardMight));
                                AddCmdTile("Lv3:Swift", SpriteVault.IconCmdMove, new Color(0.34f, 0.78f, 0.94f), () => OnChooseHeroTalent?.Invoke(u.Id, HeroTalent.ArcaneSwiftness), GameCatalog.GetTalentTooltip(HeroTalent.ArcaneSwiftness));
                            }
                            if (u.HeroLevel >= 6 && u.TalentTier2 == HeroTalent.None)
                            {
                                AddCmdTile("Lv6:Titan", SpriteVault.IconStatArmor, new Color(0.46f, 0.78f, 0.42f), () => OnChooseHeroTalent?.Invoke(u.Id, HeroTalent.TitanResilience), GameCatalog.GetTalentTooltip(HeroTalent.TitanResilience));
                                AddCmdTile("Lv6:Aura", SpriteVault.IconCmdCrown, new Color(0.96f, 0.74f, 0.26f), () => OnChooseHeroTalent?.Invoke(u.Id, HeroTalent.WarcallerAura), GameCatalog.GetTalentTooltip(HeroTalent.WarcallerAura));
                            }
                            if (_world.IsHeroNearMerchant(u))
                            {
                                bool bagFull = u.Consumables.Count >= GameCatalog.MaxConsumablesPerHero;
                                int sCost = GameCatalog.GetMerchantItemCost(MerchantItemKind.HealingSalve);
                                int pCost = GameCatalog.GetMerchantItemCost(MerchantItemKind.TownPortal);
                                int vCost = GameCatalog.GetMerchantItemCost(MerchantItemKind.OrbOfVenom);
                                int curOre = _world.GetFaction(LocalFaction).Ore;
                                AddCmdTile("Salve", SpriteVault.IconItemSalve ?? SpriteVault.IconRelicChalice, new Color(0.34f, 0.84f, 0.46f), () => OnBuyMerchantItem?.Invoke(u.Id, MerchantItemKind.HealingSalve), bagFull ? "Consumable bag full (2/2)" : GameCatalog.GetMerchantItemTooltip(MerchantItemKind.HealingSalve), costOre: sCost, dimmed: bagFull || curOre < sCost);
                                AddCmdTile("Portal", SpriteVault.IconItemPortal ?? SpriteVault.IconCmdRally, new Color(0.42f, 0.72f, 0.96f), () => OnBuyMerchantItem?.Invoke(u.Id, MerchantItemKind.TownPortal), bagFull ? "Consumable bag full (2/2)" : GameCatalog.GetMerchantItemTooltip(MerchantItemKind.TownPortal), costOre: pCost, dimmed: bagFull || curOre < pCost);
                                if (!u.HasVenomOrb)
                                    AddCmdTile("Venom", SpriteVault.IconRelicFang, new Color(0.56f, 0.90f, 0.26f), () => OnBuyMerchantItem?.Invoke(u.Id, MerchantItemKind.OrbOfVenom), GameCatalog.GetMerchantItemTooltip(MerchantItemKind.OrbOfVenom), costOre: vCost, dimmed: curOre < vCost);
                            }
                            for (int ci = 0; ci < u.Consumables.Count && ci < GameCatalog.MaxConsumablesPerHero; ci++)
                            {
                                int slot = ci;
                                var ck = u.Consumables[ci];
                                string keyTag = ci == 0 ? "[C]" : "[N]";
                                Color cCol = ck == HeroConsumableKind.HealingSalve ? new Color(0.24f, 0.86f, 0.48f)
                                    : (ck == HeroConsumableKind.TownPortal ? new Color(0.34f, 0.72f, 0.98f) : new Color(0.96f, 0.78f, 0.30f));
                                AddCmdTile($"{GameCatalog.GetConsumableShort(ck)}\n{keyTag}", SpriteVault.ForConsumable(ck), cCol,
                                    () => OnUseHeroConsumable?.Invoke(u.Id, slot),
                                    $"{GameCatalog.GetConsumableName(ck)} {keyTag}: {GameCatalog.GetConsumableSummary(ck)}");
                            }
                        }
                        if (!u.IsHero || u.IsCommander)
                        {
                            if (GameCatalog.HasSpecialSkill1(u))
                            {
                                bool r1 = u.SpecialSkill1Cooldown <= 0.1f;
                                string n1 = GameCatalog.GetSpecialSkill1Name(u);
                                string lbl1 = r1 ? n1 : $"{(n1.Length > 4 ? n1.Substring(0, 4) : n1)} {(int)MathF.Ceiling(u.SpecialSkill1Cooldown)}s";
                                Color c1 = u.IsCommander ? new Color(0.96f, 0.72f, 0.24f) : (u.Type == UnitType.Acolyte ? new Color(0.98f, 0.54f, 0.22f) : new Color(0.46f, 0.74f, 0.98f));
                                AddCmdTile(lbl1, SpriteVault.IconStatMagic, r1 ? c1 : new Color(0.46f, 0.46f, 0.52f), () => OnCastUnitSpecial1?.Invoke(u.Id), GameCatalog.GetSpecialSkill1Tooltip(u), dimmed: !r1);
                            }
                            if (GameCatalog.HasSpecialSkill2(u))
                            {
                                bool r2 = u.SpecialSkill2Cooldown <= 0.1f;
                                string n2 = GameCatalog.GetSpecialSkill2Name(u);
                                string lbl2 = r2 ? n2 : $"{(n2.Length > 4 ? n2.Substring(0, 4) : n2)} {(int)MathF.Ceiling(u.SpecialSkill2Cooldown)}s";
                                Color c2 = u.IsCommander ? new Color(0.92f, 0.52f, 0.28f) : new Color(0.42f, 0.86f, 0.96f);
                                AddCmdTile(lbl2, u.IsCommander ? SpriteVault.IconRelicCrown : SpriteVault.IconStatArmor, r2 ? c2 : new Color(0.46f, 0.46f, 0.52f), () => OnCastUnitSpecial2?.Invoke(u.Id), GameCatalog.GetSpecialSkill2Tooltip(u), dimmed: !r2);
                            }
                        }
                        if (u.Type == UnitType.BroodQueen)
                        {
                            bool rc = u.CreepNodeCooldown <= 0.1f;
                            string clbl = rc ? "Creep\nNode" : $"Node\n{(int)MathF.Ceiling(u.CreepNodeCooldown)}s";
                            AddCmdTile(clbl, SpriteVault.PropBioCreepNode ?? SpriteVault.IconStatMagic, rc ? new Color(0.72f, 0.30f, 0.94f) : new Color(0.46f, 0.40f, 0.52f), () => OnPlantCreepNode?.Invoke(u.Id), "Plant Bio-Creep Node [Alt+C] (22s CD): extends Xeno Creep aura (+18% spd, +2 HP/s) & grants fog vision.", dimmed: !rc);
                        }
                        if (_world.IsUnitNearMerchant(u) && u.Faction == LocalFaction)
                        {
                            var mFs = _world.GetFaction(LocalFaction);
                            bool mPopFull = mFs.PopUsed >= mFs.PopCap;
                            string mPfTip = mFs.Race == RaceId.XenoHive ? "Population Full — morph a Brood Pit to hire mercenaries." : "Population Full — build a Hovel to hire mercenaries.";
                            var ms0 = SimulationWorld.GetMercenarySpec(MercenaryKind.IroncladSellsword);
                            var ms1 = SimulationWorld.GetMercenarySpec(MercenaryKind.FrostbowOutrider);
                            var ms2 = SimulationWorld.GetMercenarySpec(MercenaryKind.PowderSapper);
                            if (_world.MercenaryStock[0] > 0)
                                AddCmdTile($"Sellsword ×{_world.MercenaryStock[0]}", SpriteVault.ForUnitType(ms0.BaseType), new Color(0.84f, 0.72f, 0.40f), () => OnHireMercenary?.Invoke(u.Id, MercenaryKind.IroncladSellsword), mPopFull ? mPfTip : "Mercenary Guild: Hire Ironclad Sellsword (+55 HP, +2 Armor, +4 Dmg).", 0, ms0.CostOre, dimmed: mPopFull || mFs.Ore < ms0.CostOre);
                            if (_world.MercenaryStock[1] > 0)
                                AddCmdTile($"Outrider ×{_world.MercenaryStock[1]}", SpriteVault.ForUnitType(ms1.BaseType), new Color(0.46f, 0.80f, 0.92f), () => OnHireMercenary?.Invoke(u.Id, MercenaryKind.FrostbowOutrider), mPopFull ? mPfTip : "Mercenary Guild: Hire Frostbow Outrider (+25 HP, +4 Dmg, Frost slow arrows).", 0, ms1.CostOre, dimmed: mPopFull || mFs.Ore < ms1.CostOre);
                            if (_world.MercenaryStock[2] > 0)
                                AddCmdTile($"Sapper ×{_world.MercenaryStock[2]}", SpriteVault.ForUnitType(ms2.BaseType), new Color(0.96f, 0.56f, 0.28f), () => OnHireMercenary?.Invoke(u.Id, MercenaryKind.PowderSapper), mPopFull ? mPfTip : "Mercenary Guild: Hire Powder Sapper (+35 HP, +8 Dmg).", 0, ms2.CostOre, dimmed: mPopFull || mFs.Ore < ms2.CostOre);
                        }
                        if (!u.IsHero && !u.IsSummoned)
                        {
                            AddMissingDojoButtons(u, compactChampionLabel: false);
                        }
                        if ((u.IsLieutenant || u.IsCommander) && u.SquadId >= 0)
                        {
                            int gSqId = u.SquadId;
                            var offSq = _world.GetSquad(gSqId);
                            AddCmdTile("Select Co.", SpriteVault.IconCmdCrown, new Color(0.44f, 0.72f, 0.96f), () => OnSelectSquad?.Invoke(gSqId), "Select entire Company led by this Officer");
                            AddCmdTile("Gather", SpriteVault.IconCmdAssign, new Color(0.36f, 0.84f, 0.60f), () => OnGatherToSquad?.Invoke(gSqId), "Pull nearby free combat units (never workers) into this Company");
                            if (offSq != null && offSq.MemberIds.Count >= 2 && _world.GetFactionSquads(LocalFaction).Count < 4)
                                AddCmdTile("Split 1/2", SpriteVault.IconCmdLeave, new Color(0.84f, 0.56f, 0.32f), () => OnSplitSquadHalf?.Invoke(gSqId), "Split half of this Company into a new Company");
                        }
                        else if (u.IsCombatUnit && !u.IsLieutenant)
                        {
                            if (!u.IsHero && u.CanPromoteToLieutenant)
                            {
                                var targetArch = GameCatalog.ResolveLieutenantArchetype(u);
                                string ltShort = targetArch switch
                                {
                                    LieutenantArchetype.VanguardCaptain => "Marshal",
                                    LieutenantArchetype.RunebladeMarshal => "Dawnlord",
                                    LieutenantArchetype.AstralRanger => "Starfall",
                                    LieutenantArchetype.StormriderCaptain => "Stormrider",
                                    LieutenantArchetype.GrandChampionOfficer => "Archon",
                                    _ => "Captain"
                                };
                                AddCmdTile(ltShort, SpriteVault.IconCmdCrown, new Color(0.94f, 0.76f, 0.34f), () => OnPromoteUnit?.Invoke(u.Id), $"Promote to {GameCatalog.GetLieutenantArchetypeName(targetArch)}", 0, GameCatalog.LieutenantPromoteCostOre);
                            }
                            if (u.SquadId >= 0)
                            {
                                int coId = u.SquadId;
                                AddCmdTile(FormatCompanyBadge(coId), SpriteVault.IconCmdGuard, new Color(0.44f, 0.72f, 0.94f), () => OnSelectSquad?.Invoke(coId), "Select this warrior's company");
                                AddCmdTile("Leave", SpriteVault.IconCmdLeave, new Color(0.72f, 0.42f, 0.40f), () => OnLeaveSquad?.Invoke(u.Id), "Detach warrior from company");
                            }
                            else
                            {
                                var pSquads = _world.GetFactionSquads(LocalFaction);
                                if (pSquads.Count < 4)
                                    AddCmdTile("New Co.", SpriteVault.IconCmdCrown, new Color(0.94f, 0.76f, 0.32f), () => OnFormCompanyFromSelection?.Invoke(), "Start a new Company led by this warrior");
                                int addedAssign = 0;
                                for (int si = 0; si < pSquads.Count && addedAssign < 4; si++)
                                {
                                    var sq = pSquads[si];
                                    if (sq.MemberIds.Count >= GameCatalog.MaxSquadMembers) continue;
                                    int sqId = sq.Id;
                                    Color sc = WorldRenderer.GetSquadColor(sq.ColorIndex, _colorblindMode);
                                    AddCmdTile($"->Co.{si + 1}", SpriteVault.IconCmdAssign, sc.Darkened(0.18f), () => OnAssignUnitToSquad?.Invoke(u.Id, sqId), $"Assign to {sq.Name}");
                                    addedAssign++;
                                }
                                if (addedAssign == 0 && pSquads.Count > 0)
                                    AddCmdTile("Join", SpriteVault.IconCmdAssign, new Color(0.50f, 0.76f, 0.94f), () => OnJoinNearestSquad?.Invoke(u.Id), "Join nearest open company");
                            }
                        }
                        AddHeroAscendOrHintTile(u, canAscendMore, hasAltar, heroCount, locRace);
                    }
                    AutoFitContextDockHeight();
                    return;
                }
            }

            if (_selectedBuildingId >= 0)
            {
                var b = _world.GetBuilding(_selectedBuildingId);
                if (b != null && b.IsAlive)
                {
                    var pf = _world.GetFaction(LocalFaction);
                    bool bellReady = pf.CallToArmsCooldown <= 0.1f;
                    int bellSec = (int)MathF.Ceiling(pf.CallToArmsCooldown);
                    int availWorkers = _world.CountAvailableWorkersForDojo(LocalFaction);
                    key += $"_{b.Type}_{b.IsConstructed}_{b.TrainQueue.Count}_{b.AutoTrainPeasants}_{b.ActiveUpgrade}_{b.TowerMode}_{b.PendingTowerUpgrade}_{b.ActiveTraineeIds.Count > 0}_{b.LarvaCharges}_{pf.PopCap}_{pf.PopFree > 0}_{availWorkers}_{pf.KeepTier}_{bellSec}_{pf.Timber / 25}_{pf.Ore / 25}_{pf.AutoRepairEnabled}_{pf.WeaponUpgradeLevel}_{pf.ArmorUpgradeLevel}_{pf.ArcaneUpgradeLevel}_{pf.SanctuaryUpgradeLevel}_{pf.MasonryUpgradeLevel}_{pf.TimberAxesLevel}_{pf.WarBardingLevel}_{pf.DragonScaleLevel}_{pf.SiegeEngineeringLevel}_{pf.BattleTacticsLevel}_{pf.FallenHeroes.Count}_{b.RallyTargetUnitId}_{(int)b.RallyResourceKind}_{(int)b.RallyPoint.X}_{(int)b.RallyPoint.Y}_{(b.Hp < b.MaxHp ? 1 : 0)}";
                    if (!force && key == _lastContextKey)
                    {
                        if (_contextHpChipLbl != null && IsInstanceValid(_contextHpChipLbl))
                        {
                            string bHpTxt = $"{(int)b.Hp}/{(int)b.MaxHp}";
                            if (_contextHpChipLbl.Text != bHpTxt) _contextHpChipLbl.Text = bHpTxt;
                        }
                        string subTxt = FormatBuildingContextSubtitle(b, availWorkers);
                        if (_contextSub.Text != subTxt) _contextSub.Text = subTxt;
                        RefreshBuildingProgressBar(b);
                        return;
                    }
                    _lastContextKey = key;

                    SetContextSelectionVisible(true);
                    _contextPortrait.Texture = SpriteVault.ForBuilding(b.Type);
                    _contextTitle.Text = b.Type == BuildingType.Keep || b.Type == BuildingType.Overhive
                        ? GameCatalog.GetKeepTierName(_world.GetFaction(b.Faction).KeepTier, _world.GetFaction(b.Faction).Race).ToUpperInvariant()
                        : (b.TowerMode != TowerUpgradeMode.None ? GameCatalog.GetTowerUpgradeName(b.TowerMode).ToUpperInvariant() : b.Spec.Name.ToUpperInvariant());
                    _contextSub.Text = FormatBuildingContextSubtitle(b, availWorkers);
                    RebuildBuildingStatChips(b);
                    _heroXpBar.Visible = false;
                    _heroXpLabel.Visible = false;
                    _relicSocketRow.Visible = false;
                    RefreshBuildingProgressBar(b);
                    ClearActions();
                    if (b.Faction == LocalFaction && b.IsConstructed)
                    {
                        if (b.Type == BuildingType.Keep)
                        {
                            AddCmdTile("Peasant", SpriteVault.UnitPeasant, new Color(0.48f, 0.78f, 0.52f), () => OnQueuePeasant?.Invoke(), pf.PopFree <= 0 ? $"Population Full — build a Hovel (+{GameCatalog.Hovel.PopBonus} Pop)" : GameCatalog.GetUnitTooltip(UnitType.Peasant), GameCatalog.Peasant.TrainCostTimber, GameCatalog.Peasant.TrainCostOre, dimmed: pf.PopFree <= 0);
                            AddCmdTile(b.AutoTrainPeasants ? "Auto: On" : "Auto: Off", SpriteVault.IconCmdEvolve, new Color(0.50f, 0.62f, 0.74f), () => OnToggleAutoTrain?.Invoke(), "Toggle auto-training Peasants");
                            string bellCdDock = pf.Doctrine == CommanderDoctrine.IronVanguard ? "56s" : "75s";
                            AddCmdTile(bellReady ? "Militia\nBell" : $"Bell\n{(int)MathF.Ceiling(pf.CallToArmsCooldown)}s", SpriteVault.IconCmdMilitiaBell ?? SpriteVault.IconCmdCrown, bellReady ? new Color(0.96f, 0.74f, 0.24f) : new Color(0.48f, 0.46f, 0.40f), () => OnCallToArms?.Invoke(), $"Call to Arms [Alt+B] ({bellCdDock} CD): arms nearby Peasants as Militia for 35s (+40 HP, +2 Armor).", dimmed: !bellReady);
                            AddCmdTile("Repair\nAll", SpriteVault.IconDutyBuild, new Color(0.46f, 0.76f, 0.96f), () => OnRepairAll?.Invoke(), "Repair All [Alt+R]: send up to 2 nearest Peasants to repair your most damaged structure.");
                            AddCmdTile(pf.AutoRepairEnabled ? "AutoRep:\nOn" : "AutoRep:\nOff", SpriteVault.IconStatArmor, pf.AutoRepairEnabled ? new Color(0.44f, 0.84f, 0.58f) : new Color(0.50f, 0.50f, 0.56f), () => OnToggleAutoRepair?.Invoke(), "Toggle automatic Peasant repair for damaged buildings (<75% HP).");
                            AddUpgradeCmdTile(UpgradeKind.KeepTierUpgrade);
                        }
                        else if (b.Spec.EvolvesTo.HasValue)
                        {
                            var evType = b.Spec.EvolvesTo.Value;
                            var evSpec = GameCatalog.GetUnit(evType);
                            if (availWorkers > 0)
                                AddCmdTile(evSpec.Name, SpriteVault.ForUnitType(evType), new Color(0.52f, 0.72f, 0.94f), () => OnEvolveByBuildingType?.Invoke(b.Type), $"{GameCatalog.GetUnitTooltip(evType)}\nEvolves 1 idle/surplus Peasant (net +0 Pop) • {availWorkers} ready", evSpec.TrainCostTimber, evSpec.TrainCostOre);
                            else
                                AddCmdTile(evSpec.Name, SpriteVault.ForUnitType(evType), new Color(0.36f, 0.38f, 0.44f), () => OnEvolveByBuildingType?.Invoke(b.Type), "No idle or surplus Peasant! Train one at the Keep or lower DUTY targets.", evSpec.TrainCostTimber, evSpec.TrainCostOre, dimmed: true);
                            if (b.Type == BuildingType.Barracks && pf.KeepTier >= 2 && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.RoyalGuard))
                                AddCmdTile("Bulwark", SpriteVault.ForUnitType(UnitType.RoyalGuard), new Color(0.92f, 0.76f, 0.32f), () => OnQueueUnitAtBuilding?.Invoke(b.Id, UnitType.RoyalGuard), pf.PopFree <= 0 ? $"Population Full — build a Hovel (+{GameCatalog.Hovel.PopBonus} Pop)" : GameCatalog.GetUnitTooltip(UnitType.RoyalGuard), GameCatalog.RoyalGuard.TrainCostTimber, GameCatalog.RoyalGuard.TrainCostOre, dimmed: pf.PopFree <= 0);
                            // Direct Hybrid Cross-Train tiles right inside the Dojo context dock!
                            bool hasBarD = _world.GetBuildingOfType(LocalFaction, BuildingType.Barracks, true) != null;
                            bool hasArcD = _world.GetBuildingOfType(LocalFaction, BuildingType.ArcheryRange, true) != null;
                            bool hasSanD = _world.GetBuildingOfType(LocalFaction, BuildingType.ArcaneSanctum, true) != null;
                            if ((b.Type == BuildingType.Barracks || b.Type == BuildingType.ArcheryRange) && hasBarD && hasArcD && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Warden))
                                AddCmdTile("-> Warden", SpriteVault.ForUnitType(UnitType.Warden), new Color(0.42f, 0.78f, 0.62f), () => OnCrossTrainUnit?.Invoke(UnitType.Warden), $"Cross-Train Shieldguard/Longbowman -> Bladewarden\n{GameCatalog.GetUnitTooltip(UnitType.Warden)}", GameCatalog.Warden.TrainCostTimber, GameCatalog.Warden.TrainCostOre);
                            if ((b.Type == BuildingType.Barracks || b.Type == BuildingType.ArcaneSanctum) && hasBarD && hasSanD && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Templar))
                                AddCmdTile("-> Dawnblade", SpriteVault.ForUnitType(UnitType.Templar), new Color(0.94f, 0.76f, 0.32f), () => OnCrossTrainUnit?.Invoke(UnitType.Templar), $"Cross-Train Shieldguard/Sunpriest -> Dawnblade\n{GameCatalog.GetUnitTooltip(UnitType.Templar)}", GameCatalog.Templar.TrainCostTimber, GameCatalog.Templar.TrainCostOre);
                            if ((b.Type == BuildingType.ArcheryRange || b.Type == BuildingType.ArcaneSanctum) && hasArcD && hasSanD && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Spellbow))
                                AddCmdTile("-> Starweaver", SpriteVault.ForUnitType(UnitType.Spellbow), new Color(0.44f, 0.68f, 0.96f), () => OnCrossTrainUnit?.Invoke(UnitType.Spellbow), $"Cross-Train Longbowman/Sunpriest -> Starweaver\n{GameCatalog.GetUnitTooltip(UnitType.Spellbow)}", GameCatalog.Spellbow.TrainCostTimber, GameCatalog.Spellbow.TrainCostOre);
                            if (hasBarD && hasArcD && hasSanD && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Champion))
                                AddCmdTile("-> Archon", SpriteVault.ForUnitType(UnitType.Champion), new Color(0.96f, 0.56f, 0.24f), () => OnCrossTrainUnit?.Invoke(UnitType.Champion), $"Tri-Master: Train any T2 Hybrid at its 3rd Dojo -> Grand Archon\n{GameCatalog.GetUnitTooltip(UnitType.Champion)}", GameCatalog.Champion.TrainCostTimber, GameCatalog.Champion.TrainCostOre);
                            if (b.Type == BuildingType.Barracks)
                                AddUpgradeCmdTile(UpgradeKind.BattleTactics);
                        }
                        if (b.Type == BuildingType.Blacksmith)
                        {
                            bool popFull = pf.PopFree <= 0;
                            string pfTip = $"Population Full — build a Hovel (+{GameCatalog.Hovel.PopBonus} Pop)";
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Berserker))
                                AddCmdTile("Ironbreaker", SpriteVault.ForUnitType(UnitType.Berserker), new Color(0.84f, 0.44f, 0.34f), () => OnOrderForgeSpecialist?.Invoke(UnitType.Berserker), GameCatalog.GetUnitTooltip(UnitType.Berserker), GameCatalog.Berserker.TrainCostTimber, GameCatalog.Berserker.TrainCostOre);
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Crossbowman))
                                AddCmdTile("Arbalest", SpriteVault.ForUnitType(UnitType.Crossbowman), new Color(0.46f, 0.72f, 0.52f), () => OnOrderForgeSpecialist?.Invoke(UnitType.Crossbowman), GameCatalog.GetUnitTooltip(UnitType.Crossbowman), GameCatalog.Crossbowman.TrainCostTimber, GameCatalog.Crossbowman.TrainCostOre);
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Warlock))
                                AddCmdTile("Pyromancer", SpriteVault.ForUnitType(UnitType.Warlock), new Color(0.92f, 0.54f, 0.24f), () => OnOrderForgeSpecialist?.Invoke(UnitType.Warlock), GameCatalog.GetUnitTooltip(UnitType.Warlock), GameCatalog.Warlock.TrainCostTimber, GameCatalog.Warlock.TrainCostOre);
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Ballista))
                                AddCmdTile("Ballista", SpriteVault.ForUnitType(UnitType.Ballista), new Color(0.76f, 0.56f, 0.34f), () => OnQueueBallista?.Invoke(), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Ballista), GameCatalog.Ballista.TrainCostTimber, GameCatalog.Ballista.TrainCostOre, dimmed: popFull);
                            AddUpgradeCmdTile(UpgradeKind.Weapons);
                            AddUpgradeCmdTile(UpgradeKind.Armor);
                            AddUpgradeCmdTile(UpgradeKind.SiegeEngineering);
                        }
                        else if (b.Type == BuildingType.SiegeWorkshop)
                        {
                            bool popFull = pf.PopFree <= 0;
                            string pfTip = $"Population Full — build a Hovel (+{GameCatalog.Hovel.PopBonus} Pop)";
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Ballista))
                                AddCmdTile("Ballista", SpriteVault.ForUnitType(UnitType.Ballista), new Color(0.76f, 0.56f, 0.34f), () => OnQueueBallista?.Invoke(), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Ballista), GameCatalog.Ballista.TrainCostTimber, GameCatalog.Ballista.TrainCostOre, dimmed: popFull);
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Sapper))
                                AddCmdTile("Sapper", SpriteVault.ForUnitType(UnitType.Sapper), new Color(0.96f, 0.62f, 0.22f), () => OnQueueSapper?.Invoke(), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Sapper), GameCatalog.Sapper.TrainCostTimber, GameCatalog.Sapper.TrainCostOre, dimmed: popFull);
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Catapult))
                                AddCmdTile("Trebuchet", SpriteVault.ForUnitType(UnitType.Catapult), new Color(0.88f, 0.48f, 0.26f), () => OnQueueCatapult?.Invoke(), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Catapult), GameCatalog.Catapult.TrainCostTimber, GameCatalog.Catapult.TrainCostOre, dimmed: popFull);
                        }
                        else if (b.Type == BuildingType.Stables)
                        {
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.KnightRider))
                                AddCmdTile("Sunlance", SpriteVault.ForUnitType(UnitType.KnightRider), new Color(0.46f, 0.68f, 0.94f), () => OnOrderMountCavalry?.Invoke(UnitType.KnightRider), GameCatalog.GetUnitTooltip(UnitType.KnightRider), GameCatalog.KnightRider.TrainCostTimber, GameCatalog.KnightRider.TrainCostOre);
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.HorseArcher))
                                AddCmdTile("Windstrider", SpriteVault.ForUnitType(UnitType.HorseArcher), new Color(0.46f, 0.78f, 0.56f), () => OnOrderMountCavalry?.Invoke(UnitType.HorseArcher), GameCatalog.GetUnitTooltip(UnitType.HorseArcher), GameCatalog.HorseArcher.TrainCostTimber, GameCatalog.HorseArcher.TrainCostOre);
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.PaladinRider))
                                AddCmdTile("Dawnstrider", SpriteVault.ForUnitType(UnitType.PaladinRider), new Color(0.88f, 0.74f, 0.38f), () => OnOrderMountCavalry?.Invoke(UnitType.PaladinRider), GameCatalog.GetUnitTooltip(UnitType.PaladinRider), GameCatalog.PaladinRider.TrainCostTimber, GameCatalog.PaladinRider.TrainCostOre);
                            if (pf.KeepTier >= 2 && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.GryphonRider))
                                AddCmdTile("Griffin", SpriteVault.ForUnitType(UnitType.GryphonRider), new Color(0.42f, 0.80f, 0.96f), () => OnQueueGryphon?.Invoke(), pf.PopFree <= 0 ? $"Population Full — build a Hovel (+{GameCatalog.Hovel.PopBonus} Pop)" : GameCatalog.GetUnitTooltip(UnitType.GryphonRider), GameCatalog.GryphonRider.TrainCostTimber, GameCatalog.GryphonRider.TrainCostOre, dimmed: pf.PopFree <= 0);
                            else if (_world.ActiveMissionId <= 0 || _world.ActiveMaxKeepTier >= 2)
                                AddCmdTile("Griffin T2", SpriteVault.ForUnitType(UnitType.GryphonRider), new Color(0.36f, 0.38f, 0.44f), () => ShowToast("Upgrade Keep to Stronghold (T2) to train Skyclaw Griffin.", new Color(0.98f, 0.84f, 0.36f)), "Requires Keep Tier 2 (Stronghold).", dimmed: true);
                            AddUpgradeCmdTile(UpgradeKind.WarBarding);
                        }
                        else if (b.Type == BuildingType.DragonRoost)
                        {
                            AddCmdTile("Emberwyrm", SpriteVault.ForUnitType(UnitType.Dragon), new Color(0.94f, 0.44f, 0.24f), () => OnQueueDragon?.Invoke(), pf.PopFree <= 0 ? $"Population Full — build a Hovel (+{GameCatalog.Hovel.PopBonus} Pop)" : GameCatalog.GetUnitTooltip(UnitType.Dragon), GameCatalog.Dragon.TrainCostTimber, GameCatalog.Dragon.TrainCostOre, dimmed: pf.PopFree <= 0);
                            AddUpgradeCmdTile(UpgradeKind.DragonfireScale);
                        }
                        else if (b.Type == BuildingType.Overhive)
                        {
                            bool popFull = pf.PopFree <= 0;
                            string pfTip = $"Population Full — morph a Brood Pit (+{GameCatalog.BroodPit.PopBonus} Pop)";
                            AddCmdTile("Drone", SpriteVault.ForUnitType(UnitType.Drone), new Color(0.42f, 0.82f, 0.54f), () => OnQueueXenoUnit?.Invoke(UnitType.Drone), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Drone), GameCatalog.Drone.TrainCostTimber, GameCatalog.Drone.TrainCostOre, dimmed: popFull);
                            AddCmdTile(b.AutoTrainPeasants ? "Auto: On" : "Auto: Off", SpriteVault.IconCmdEvolve, new Color(0.46f, 0.72f, 0.58f), () => OnToggleAutoTrain?.Invoke(), "Toggle auto-spawning Drones");
                            if (pf.KeepTier >= 2 && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Cerebrate))
                                AddCmdTile("Synapse", SpriteVault.ForUnitType(UnitType.Cerebrate), new Color(0.84f, 0.36f, 0.94f), () => OnQueueXenoUnit?.Invoke(UnitType.Cerebrate), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Cerebrate), GameCatalog.Cerebrate.TrainCostTimber, GameCatalog.Cerebrate.TrainCostOre, dimmed: popFull);
                            else if (_world.ActiveMissionId <= 0 || _world.ActiveMaxKeepTier >= 2)
                                AddCmdTile("Synapse T2", SpriteVault.ForUnitType(UnitType.Cerebrate), new Color(0.36f, 0.38f, 0.44f), () => ShowToast("Evolve Overhive to Lair (T2) to hatch Synapse Lord.", new Color(0.84f, 0.48f, 0.98f)), "Requires Overhive Tier 2 (Lair).", dimmed: true);
                            AddUpgradeCmdTile(UpgradeKind.KeepTierUpgrade);
                            if (pf.FallenHeroes.Count > 0 && (pf.KeepTier >= 2 || _world.IsSurvivalMode) && _world.IsHeroReviveUnlockedInCampaign(LocalFaction))
                            {
                                var fh = pf.FallenHeroes[0];
                                AddCmdTile("Revive", SpriteVault.IconCmdCrown, new Color(0.86f, 0.42f, 0.94f), () => OnReviveHero?.Invoke(0), $"Revive {fh.Name} (Lv.{fh.Level})", 0, fh.ReviveCostOre);
                            }
                        }
                        else if (b.Type == BuildingType.SpawningPool)
                        {
                            bool popFull = pf.PopFree <= 0;
                            string pfTip = $"Population Full — morph a Brood Pit (+{GameCatalog.BroodPit.PopBonus} Pop)";
                            AddCmdTile("Scytheling", SpriteVault.ForUnitType(UnitType.Scytheling), new Color(0.68f, 0.38f, 0.84f), () => OnQueueXenoUnit?.Invoke(UnitType.Scytheling), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Scytheling), GameCatalog.Scytheling.TrainCostTimber, GameCatalog.Scytheling.TrainCostOre, dimmed: popFull);
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.BileBomber))
                                AddCmdTile("Bile Bomb", SpriteVault.ForUnitType(UnitType.BileBomber), new Color(0.56f, 0.94f, 0.22f), () => OnQueueXenoUnit?.Invoke(UnitType.BileBomber), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.BileBomber), GameCatalog.BileBomber.TrainCostTimber, GameCatalog.BileBomber.TrainCostOre, dimmed: popFull);
                            if (pf.KeepTier >= 2)
                            {
                                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Ravager))
                                    AddCmdTile("Ravager", SpriteVault.ForUnitType(UnitType.Ravager), new Color(0.84f, 0.32f, 0.42f), () => OnQueueXenoUnit?.Invoke(UnitType.Ravager), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Ravager), GameCatalog.Ravager.TrainCostTimber, GameCatalog.Ravager.TrainCostOre, dimmed: popFull);
                                if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.VoidStinger))
                                    AddCmdTile("V.Stinger", SpriteVault.ForUnitType(UnitType.VoidStinger), new Color(0.58f, 0.28f, 0.94f), () => OnQueueXenoUnit?.Invoke(UnitType.VoidStinger), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.VoidStinger), GameCatalog.VoidStinger.TrainCostTimber, GameCatalog.VoidStinger.TrainCostOre, dimmed: popFull);
                            }
                            else if (_world.ActiveMissionId <= 0 || _world.ActiveMaxKeepTier >= 2)
                            {
                                AddCmdTile("Ravager T2", SpriteVault.ForUnitType(UnitType.Ravager), new Color(0.36f, 0.38f, 0.44f), () => ShowToast("Evolve Overhive to Lair (T2) to hatch Ravager & Void Stinger.", new Color(0.84f, 0.48f, 0.98f)), "Requires Overhive Tier 2 (Lair).", dimmed: true);
                            }
                            AddUpgradeCmdTile(UpgradeKind.BattleTactics);
                        }
                        else if (b.Type == BuildingType.SporeNest)
                        {
                            bool popFull = pf.PopFree <= 0;
                            string pfTip = $"Population Full — morph a Brood Pit (+{GameCatalog.BroodPit.PopBonus} Pop)";
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.AcidSpitter))
                                AddCmdTile("Spitter", SpriteVault.ForUnitType(UnitType.AcidSpitter), new Color(0.46f, 0.88f, 0.28f), () => OnQueueXenoUnit?.Invoke(UnitType.AcidSpitter), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.AcidSpitter), GameCatalog.AcidSpitter.TrainCostTimber, GameCatalog.AcidSpitter.TrainCostOre, dimmed: popFull);
                            if (pf.KeepTier >= 2 && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.SporeLurker))
                                AddCmdTile("Lurker", SpriteVault.ForUnitType(UnitType.SporeLurker), new Color(0.72f, 0.34f, 0.86f), () => OnQueueXenoUnit?.Invoke(UnitType.SporeLurker), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.SporeLurker), GameCatalog.SporeLurker.TrainCostTimber, GameCatalog.SporeLurker.TrainCostOre, dimmed: popFull);
                            else if (_world.ActiveMissionId <= 0 || _world.ActiveMaxKeepTier >= 2)
                                AddCmdTile("Lurker T2", SpriteVault.ForUnitType(UnitType.SporeLurker), new Color(0.36f, 0.38f, 0.44f), () => ShowToast("Evolve Overhive to Lair (T2) to hatch Spore Lurker.", new Color(0.84f, 0.48f, 0.98f)), "Requires Overhive Tier 2 (Lair).", dimmed: true);
                        }
                        else if (b.Type == BuildingType.BioSpire)
                        {
                            bool popFull = pf.PopFree <= 0;
                            string pfTip = $"Population Full — morph a Brood Pit (+{GameCatalog.BroodPit.PopBonus} Pop)";
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Mutalisk))
                                AddCmdTile("Vesperwing", SpriteVault.ForUnitType(UnitType.Mutalisk), new Color(0.64f, 0.36f, 0.92f), () => OnQueueXenoUnit?.Invoke(UnitType.Mutalisk), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Mutalisk), GameCatalog.Mutalisk.TrainCostTimber, GameCatalog.Mutalisk.TrainCostOre, dimmed: popFull);
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.VoidStinger))
                                AddCmdTile("V.Stinger", SpriteVault.ForUnitType(UnitType.VoidStinger), new Color(0.58f, 0.28f, 0.94f), () => OnQueueXenoUnit?.Invoke(UnitType.VoidStinger), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.VoidStinger), GameCatalog.VoidStinger.TrainCostTimber, GameCatalog.VoidStinger.TrainCostOre, dimmed: popFull);
                        }
                        else if (b.Type == BuildingType.AbyssalDen)
                        {
                            bool popFull = pf.PopFree <= 0;
                            string pfTip = $"Population Full — morph a Brood Pit (+{GameCatalog.BroodPit.PopBonus} Pop)";
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.BroodQueen))
                                AddCmdTile("Queen", SpriteVault.ForUnitType(UnitType.BroodQueen), new Color(0.42f, 0.88f, 0.44f), () => OnQueueXenoUnit?.Invoke(UnitType.BroodQueen), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.BroodQueen), GameCatalog.BroodQueen.TrainCostTimber, GameCatalog.BroodQueen.TrainCostOre, dimmed: popFull);
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Broodlord))
                                AddCmdTile("Broodlord", SpriteVault.ForUnitType(UnitType.Broodlord), new Color(0.62f, 0.92f, 0.28f), () => OnQueueXenoUnit?.Invoke(UnitType.Broodlord), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.Broodlord), GameCatalog.Broodlord.TrainCostTimber, GameCatalog.Broodlord.TrainCostOre, dimmed: popFull);
                            if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.HiveLeviathan))
                                AddCmdTile("Leviathan", SpriteVault.ForUnitType(UnitType.HiveLeviathan), new Color(0.86f, 0.34f, 0.28f), () => OnQueueXenoUnit?.Invoke(UnitType.HiveLeviathan), popFull ? pfTip : GameCatalog.GetUnitTooltip(UnitType.HiveLeviathan), GameCatalog.HiveLeviathan.TrainCostTimber, GameCatalog.HiveLeviathan.TrainCostOre, dimmed: popFull);
                        }
                        if (b.TowerMode == TowerUpgradeMode.None && b.PendingTowerUpgrade == TowerUpgradeMode.None)
                        {
                            var tModes = GameCatalog.GetTowerUpgradeModes(b.Type);
                            for (int ti = 0; ti < tModes.Length; ti++)
                            {
                                var mode = tModes[ti];
                                var (tt, to) = GameCatalog.GetTowerUpgradeCost(mode);
                                string mLbl = mode switch
                                {
                                    TowerUpgradeMode.ArcaneFrost => "Frost",
                                    TowerUpgradeMode.HeavyCannon => "Cannon",
                                    TowerUpgradeMode.VenomAcid => "Venom",
                                    TowerUpgradeMode.BioPlasma => "Plasma",
                                    _ => mode.ToString()
                                };
                                Color mCol = mode switch
                                {
                                    TowerUpgradeMode.ArcaneFrost => new Color(0.32f, 0.72f, 0.96f),
                                    TowerUpgradeMode.HeavyCannon => new Color(0.86f, 0.56f, 0.24f),
                                    TowerUpgradeMode.VenomAcid => new Color(0.42f, 0.88f, 0.26f),
                                    TowerUpgradeMode.BioPlasma => new Color(0.34f, 0.92f, 0.62f),
                                    _ => new Color(0.56f, 0.62f, 0.72f)
                                };
                                int bIdCap = b.Id;
                                TowerUpgradeMode mCap = mode;
                                AddCmdTile(mLbl, mode == TowerUpgradeMode.HeavyCannon ? SpriteVault.IconUpgWeapon : SpriteVault.IconUpgArcane, mCol, () => OnUpgradeTower?.Invoke(bIdCap, mCap), GameCatalog.GetTowerUpgradeTooltip(mode), tt, to);
                            }
                        }
                        if (b.Type == BuildingType.EvoChamber)
                        {
                            AddUpgradeCmdTile(UpgradeKind.Weapons);
                            AddUpgradeCmdTile(UpgradeKind.Armor);
                            AddUpgradeCmdTile(UpgradeKind.ArcaneMastery);
                            AddUpgradeCmdTile(UpgradeKind.FortifiedMasonry);
                            AddUpgradeCmdTile(UpgradeKind.TimberAxes);
                            AddUpgradeCmdTile(UpgradeKind.SiegeEngineering);
                            AddUpgradeCmdTile(UpgradeKind.SacredVigor);
                            AddUpgradeCmdTile(UpgradeKind.DragonfireScale);
                        }
                        else if (b.Type == BuildingType.ArcaneSanctum)
                            AddUpgradeCmdTile(UpgradeKind.ArcaneMastery);
                        else if (b.Type == BuildingType.LumberMill)
                        {
                            AddUpgradeCmdTile(UpgradeKind.FortifiedMasonry);
                            AddUpgradeCmdTile(UpgradeKind.TimberAxes);
                        }
                        else if (b.Type == BuildingType.AltarOfLords)
                        {
                            AddUpgradeCmdTile(UpgradeKind.SacredVigor);
                            if (pf.FallenHeroes.Count > 0 && _world.IsHeroReviveUnlockedInCampaign(LocalFaction))
                            {
                                var fh = pf.FallenHeroes[0];
                                AddCmdTile("Revive", SpriteVault.IconCmdCrown, new Color(0.92f, 0.70f, 0.34f), () => OnReviveHero?.Invoke(0), $"Revive {fh.Name} (Lv.{fh.Level})", 0, fh.ReviveCostOre);
                            }
                        }
                        if (b.TrainQueue.Count > 0)
                            AddCmdTile($"Cancel\nQueue ({b.TrainQueue.Count})", SpriteVault.IconCmdLeave, new Color(0.88f, 0.34f, 0.30f), () => OnCancelQueue?.Invoke(b.Id), "Cancel last queued unit (100% resource refund)");
                        if (b.IsConstructed && !b.Spec.IsOrganic && b.Hp < b.MaxHp && b.Type != BuildingType.Keep)
                            AddCmdTile("Repair", SpriteVault.IconDutyBuild, new Color(0.32f, 0.72f, 0.44f), () => OnRepairAll?.Invoke(), "Dispatch nearby Peasants to repair damaged structures [Alt+R]");
                        if (b.SupportsRallyPoint)
                            AddCmdTile("Rally", SpriteVault.IconCmdRally, new Color(0.38f, 0.68f, 0.94f), () => OnBeginSetRally?.Invoke(b.Id), "Set building rally point [R]");
                    }
                    AutoFitContextDockHeight();
                    return;
                }
            }

            _lastContextKey = key;
            SetContextSelectionVisible(false);
        }

        private string FormatBuildingContextSubtitle(BuildingEntity b, int availWorkers)
        {
            if (b.Faction == FactionId.Ally) return "ALLIED STRUCTURE";
            if (b.Faction != LocalFaction) return b.Spec.IsOrganic ? "HOSTILE XENO STRUCTURE" : "ENEMY STRUCTURE";
            if (!b.IsConstructed)
                return b.Spec.IsOrganic ? $"MORPHING {(int)(b.BuildRatio * 100)}%" : $"BUILDING {(int)(b.BuildRatio * 100)}%";
            if (b.Spec.EvolvesTo.HasValue) return $"Idle/Surplus Peasants: {availWorkers}";
            if (b.Type is BuildingType.Watchtower or BuildingType.SpineCrawler or BuildingType.SporeCannon)
            {
                if (b.PendingTowerUpgrade != TowerUpgradeMode.None)
                    return b.Spec.IsOrganic ? "Mutating bio-defense..." : "Upgrading fortification...";
                if (b.TowerMode != TowerUpgradeMode.None)
                    return GameCatalog.GetTowerUpgradeName(b.TowerMode);
                if (b.Hp < b.MaxHp)
                    return b.Spec.IsOrganic ? "Regenerating Bio-Chitin" : "Damaged — Repairable [Alt+R]";
                return b.Spec.IsOrganic ? "Living Defense" : "Defensive Tower";
            }
            if (b.Type == BuildingType.EvoChamber) return "Hive Evolution Chamber • Bio-Upgrades";
            if (b.Type == BuildingType.LumberMill) return "Timber & Masonry Economy Hall";
            if (b.Type == BuildingType.Hovel) return "+5 Population Housing";
            if (b.Type == BuildingType.BroodPit) return "+6 Hive Population • Living Brood";
            bool canRally = b.Type is BuildingType.Keep or BuildingType.Overhive or BuildingType.Barracks or BuildingType.ArcheryRange or BuildingType.ArcaneSanctum or BuildingType.Stables or BuildingType.SiegeWorkshop or BuildingType.DragonRoost or BuildingType.SpawningPool or BuildingType.SporeNest or BuildingType.BioSpire or BuildingType.AbyssalDen or BuildingType.AltarOfLords;
            if (!canRally || _world == null) return "";
            string qSfx = b.TrainQueue.Count > 0 ? $" • {b.TrainQueue.Count} Q" : "";
            if (b.RallyTargetUnitId >= 0)
            {
                var fu = _world.GetUnit(b.RallyTargetUnitId);
                if (fu != null && fu.IsAlive) return $"Rally: Follow {fu.DisplayName}{qSfx}";
            }
            if (b.RallyResourceKind == TileKind.OreVein) return $"Rally: Auto-Ore{qSfx}";
            if (b.RallyResourceKind == TileKind.Forest) return $"Rally: Auto-Timber{qSfx}";
            return $"{(Vec2.Distance(b.RallyPoint, b.Center + new Vec2(0f, 64f)) > 16f ? "Rally: Custom [R]" : "Rally: Default [R]")}{qSfx}";
        }

        private void AutoFitContextDockHeight()
        {
            if (_contextPanel == null || _contextActions == null) return;
            int n = _contextActions.GetChildCount();
            bool hasRelics = _relicSocketRow != null && _relicSocketRow.Visible;
            bool hasProg = _buildingProgRow != null && _buildingProgRow.Visible;
            bool hasXp = _heroXpBar != null && _heroXpBar.Visible;
            bool large = IsLargeTouchActionMode;
            Vector2 vp = GetViewport().GetVisibleRect().Size;
            float vpW = MathF.Max(260f, vp.X);
            float vpH = MathF.Max(320f, vp.Y);
            bool narrowPortCtx = IsPortraitPhoneLayout;
            float panelW = _contextPanel.AnchorLeft >= 0.5f
                ? MathF.Abs(_contextPanel.OffsetRight - _contextPanel.OffsetLeft)
                : MathF.Max(220f, vpW - _contextPanel.OffsetLeft + _contextPanel.OffsetRight);
            if (_contextPanel.GetThemeStylebox("panel") is StyleBoxTexture cbst && narrowPortCtx)
            {
                cbst.ContentMarginLeft = 8; cbst.ContentMarginRight = 8; cbst.ContentMarginTop = 6; cbst.ContentMarginBottom = 6;
            }
            float portraitReserve = narrowPortCtx ? 24f : 118f;
            float availW = MathF.Max(160f, panelW - portraitReserve);
            int rows = 1;
            float lineW = 0f;
            for (int ci = 0; ci < n; ci++)
            {
                if (_contextActions.GetChild(ci) is not Control cc || !cc.Visible) continue;
                float cw = MathF.Max(cc.CustomMinimumSize.X, large ? 78f : 66f);
                if (lineW > 0f && lineW + 3f + cw > availW)
                {
                    rows++;
                    lineW = cw;
                }
                else lineW += (lineW > 0f ? 3f : 0f) + cw;
            }
            bool twoRows = rows >= 2;
            int extraProg = hasProg ? 28 : 0;
            int extraXp = hasXp ? 14 : 0;
            int top;
            if (vpH < 520f)
            {
                // Keep 65%+ of battlefield open while preventing 2-row phone docks from jumping upward
                top = hasRelics ? (twoRows ? -236 : -154) : (twoRows ? -214 : -132);
                if (large && !twoRows) top -= hasRelics ? 56 : 28;
                else if (large && twoRows && !hasRelics) top -= 14;
                if (hasProg) top -= twoRows ? 34 : (hasRelics ? 22 : 34);
            }
            else if (narrowPortCtx)
            {
                int rowH = large ? 58 : 50;
                int headerH = (hasRelics ? 116 : 82) + extraProg + extraXp;
                top = -Math.Clamp(headerH + rows * rowH + 18, 176, 400);
            }
            else if (large)
                top = (hasRelics ? (twoRows ? -280 : -214) : (twoRows ? -232 : -182)) - extraProg - extraXp;
            else
                top = (hasRelics ? (twoRows ? -258 : -204) : (twoRows ? -212 : -174)) - extraProg - extraXp;
            var (_, inBotCtx, _, _) = GetSafeInsetsLogical();
            _contextPanel.OffsetTop = top - inBotCtx;
            UpdateArmyButtonVisibility();
            if (_cutsceneOverlay != null && _cutsceneOverlay.Visible) LayoutCutsceneBar();
        }

        private void AddUpgradeCmdTile(UpgradeKind kind)
        {
            if (_world == null) return;
            if (!_world.IsUpgradeUnlockedInCampaign(LocalFaction, kind)) return;
            var lf = _world.GetFaction(LocalFaction);
            int lv = lf.GetUpgradeLevel(kind);
            int max = GameCatalog.GetMaxUpgradeLevel(kind);
            if (lv >= max) return;
            var (t, o) = GameCatalog.GetUpgradeCost(kind, lv);
            bool active = _world.HasUpgradeInProgress(LocalFaction, kind);
            RaceId uRace = _world?.GetFaction(LocalFaction).Race ?? RaceId.IronCrown;
            Color col = kind switch
            {
                UpgradeKind.Weapons => uRace == RaceId.XenoHive ? new Color(0.68f, 0.34f, 0.88f) : new Color(0.84f, 0.50f, 0.42f),
                UpgradeKind.Armor => new Color(0.50f, 0.66f, 0.88f),
                UpgradeKind.ArcaneMastery => new Color(0.68f, 0.48f, 0.92f),
                UpgradeKind.SacredVigor => new Color(0.94f, 0.76f, 0.34f),
                UpgradeKind.FortifiedMasonry => new Color(0.76f, 0.64f, 0.44f),
                UpgradeKind.TimberAxes => new Color(0.46f, 0.76f, 0.44f),
                UpgradeKind.WarBarding => new Color(0.86f, 0.68f, 0.36f),
                UpgradeKind.DragonfireScale => uRace == RaceId.XenoHive ? new Color(0.62f, 0.32f, 0.90f) : new Color(0.94f, 0.42f, 0.24f),
                UpgradeKind.SiegeEngineering => new Color(0.88f, 0.56f, 0.26f),
                UpgradeKind.BattleTactics => new Color(0.76f, 0.42f, 0.52f),
                UpgradeKind.KeepTierUpgrade => new Color(0.96f, 0.82f, 0.30f),
                _ => new Color(0.6f, 0.6f, 0.7f)
            };
            string uName = kind == UpgradeKind.KeepTierUpgrade
                ? (uRace == RaceId.XenoHive ? (lv == 0 ? "Lair" : "Apex Hive") : (lv == 0 ? "Keep T2" : "Citadel"))
                : GameCatalog.GetUpgradeShortName(kind, uRace);
            AddCmdTile(active ? $"{uName}..." : uName,
                SpriteVault.ForUpgrade(kind), col, () => OnResearchUpgrade?.Invoke(kind), GameCatalog.GetUpgradeTooltip(kind, lv, uRace), active ? 0 : t, active ? 0 : o);
        }

        private PanelContainer MakeStatChip(Texture2D? icon, string text, Color textColor, string tooltip = "")
        {
            bool large = IsLargeTouchActionMode;
            var chip = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop, TooltipText = tooltip };
            chip.AddThemeStyleboxOverride("panel", MakePanelStyle(
                _hudIsXeno ? new Color(0.065f, 0.045f, 0.105f, 0.94f) : new Color(0.06f, 0.075f, 0.115f, 0.92f),
                _hudIsXeno ? new Color(0.60f, 0.38f, 0.90f, 0.78f) : new Color(0.72f, 0.58f, 0.30f, 0.72f),
                1, large ? 8 : 6, large ? 3 : 2));
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", large ? 5 : 4);
            if (icon != null)
            {
                int sz = large ? 22 : 20;
                row.AddChild(new TextureRect
                {
                    Texture = icon,
                    CustomMinimumSize = new Vector2(sz, sz),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
            }
            var lbl = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            lbl.AddThemeFontOverride("font", _fontBold);
            lbl.AddThemeFontSizeOverride("font_size", large ? 13 : 12);
            lbl.AddThemeColorOverride("font_color", textColor);
            row.AddChild(lbl);
            chip.AddChild(row);
            if (!string.IsNullOrEmpty(tooltip))
            {
                string chipTitle = text;
                string chipTip = tooltip;
                Texture2D? chipIcon = icon;
                AttachHudTooltipInspector(chip, () => (chipTitle, chipTip, chipIcon));
            }
            return chip;
        }

        private void ClearStatChips()
        {
            _contextHpChipLbl = null;
            foreach (Node ch in _unitStatsRow.GetChildren()) { _unitStatsRow.RemoveChild(ch); ch.QueueFree(); }
        }

        private void RebuildUnitStatChips(UnitEntity u)
        {
            ClearStatChips();
            _unitStatsRow.Visible = true;
            var hpChip = MakeStatChip(SpriteVault.IconStatHp, $"{(int)u.Hp}/{(int)u.MaxHp}", new Color(1f, 0.62f, 0.58f), "Hit Points");
            if (hpChip.GetChildCount() > 0 && hpChip.GetChild(0) is HBoxContainer hpRow && hpRow.GetChildCount() > 0)
                _contextHpChipLbl = hpRow.GetChild(hpRow.GetChildCount() - 1) as Label;
            _unitStatsRow.AddChild(hpChip);
            if (u.IsShielded)
                _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconStatArmor, $"+{(int)MathF.Ceiling(u.ShieldHp)} Shld", new Color(0.62f, 0.94f, 1f),
                    $"Active Barrier Shield: absorbs {(int)MathF.Ceiling(u.ShieldHp)} incoming damage ({u.ShieldTimer:F1}s left)"));
            Texture2D? atkIcon = u.Spec.Style switch
            {
                CombatStyle.Hybrid => SpriteVault.IconStatHybrid,
                CombatStyle.Ranged => SpriteVault.IconStatRanged,
                _ => SpriteVault.IconStatMelee
            };
            DamageType dType = GameCatalog.GetUnitDamageType(u);
            ArmorType aType = GameCatalog.GetUnitArmorType(u);
            string dTypeName = GameCatalog.GetDamageTypeName(dType);
            string aTypeName = GameCatalog.GetArmorTypeName(aType);
            string dTag = dType switch { DamageType.Pierce => "Prc", DamageType.Magic => "Mag", DamageType.Siege => "Sge", DamageType.Chaos => "Chs", _ => "Nrm" };
            string aTag = aType switch { ArmorType.Light => "Lgt", ArmorType.Heavy => "Hvy", ArmorType.Fortified => "Frt", ArmorType.Hero => "Hro", _ => "Unr" };
            _unitStatsRow.AddChild(MakeStatChip(atkIcon, $"{(int)u.AttackDamage} {dTag}", new Color(1f, 0.88f, 0.52f),
                $"Attack Damage: {(int)u.AttackDamage} ({dTypeName}) • {GameCatalog.GetCombatStyleLabel(u)} • CD {u.Spec.AttackCooldown:F2}s"));
            _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconStatArmor, $"{(int)u.Armor} {aTag}", new Color(0.76f, 0.88f, 1f),
                $"Armor: {(int)u.Armor} ({aTypeName} armor)"));
            if (u.Spec.IsFlying)
                _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconCmdEvolve, "FLY", new Color(1f, 0.66f, 0.26f), "Flying: crosses water/forests & immune to ground melee!"));
            if (u.Spec.IsSiege)
                _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconUpgWeapon, $"SIEGE {u.Spec.BuildingDamageMult:F1}×", new Color(1f, 0.80f, 0.36f), "Siege: bonus damage vs buildings!"));
            else if (!u.Spec.IsFlying && u.Spec.IsMounted)
                _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconCmdMove, "MOUNTED", new Color(0.54f, 0.90f, 1f), "Warsteed Cavalry: fast speed & promotes to Stormrider Captain!"));
            if (!u.IsHero && u.VeterancyRank > 0)
            {
                int vHp = (int)MathF.Round((MathF.Pow(1.08f, u.VeterancyRank) - 1f) * 100f);
                int vDmg = (int)MathF.Round((MathF.Pow(1.10f, u.VeterancyRank) - 1f) * 100f);
                string vSpd = u.VeterancyRank >= 2 ? ", +10% AtkSpd" : "";
                _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconRelicCrown, new string('*', u.VeterancyRank), new Color(1f, 0.88f, 0.26f),
                    $"Veteran Rank {u.VeterancyRank} ({u.KillCount} kills): +{vHp}% HP, +{vDmg}% DMG, +{u.VeterancyRank} Armor{vSpd}"));
            }
            string mTag = GameCatalog.GetUnitMagicShortTag(u);
            if (!string.IsNullOrEmpty(mTag))
                _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconStatMagic, mTag, new Color(0.72f, 0.92f, 1f), GameCatalog.GetUnitMagicSummary(u)));
            else if (!u.IsHero && !u.IsWorker && u.Spec.Tier == 1)
                _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconCmdEvolve, "1/2 Arts", new Color(0.96f, 0.82f, 0.44f), "Train at a 2nd Dojo to unlock Officer & Hero ascension."));
            // Tactical Counter-Intel chip when inspecting hostile/neutral units
            if (u.Faction != LocalFaction)
            {
                string counterShort = u.Spec.IsFlying
                    ? "Weak: Ranged/AA"
                    : aType switch
                    {
                        ArmorType.Heavy => "Weak: Magic",
                        ArmorType.Light => "Weak: Pierce",
                        ArmorType.Unarmored => "Weak: Pierce",
                        ArmorType.Fortified => "Weak: Siege",
                        _ => "Weak: Focus Fire"
                    };
                string counterTip = u.Spec.IsFlying
                    ? "Counter Intel: Flying unit — immune to ground melee. Use Archers, Arbalests, Acid Spitters, or Brood Queens."
                    : aType switch
                    {
                        ArmorType.Heavy => "Counter Intel: Heavy armor takes +25% bonus damage from Magic attacks (Sunpriests, Starweavers, Pyromancers, Synapse Lords).",
                        ArmorType.Light => "Counter Intel: Light armor takes +25% bonus from Pierce & +15% from Normal attacks (Longbowmen, Shieldguards, Scythelings, Sunlances).",
                        ArmorType.Unarmored => "Counter Intel: Unarmored takes +20% bonus damage from Pierce attacks (Longbowmen, Arbalests, Acid Spitters).",
                        ArmorType.Fortified => "Counter Intel: Fortified armor takes +35% bonus damage from Siege weapons (Ballistas, Trebuchets, Sappers, Bile Bombers, Hive Leviathans).",
                        _ => "Counter Intel: Hero armor resists generic bursts — focus fire with mixed damage or disable with slows/stuns."
                    };
                _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconCmdAttack, counterShort, new Color(1f, 0.62f, 0.34f), counterTip));
            }
        }

        private void RebuildCompanyStatChips(SquadEntity sq, UnitEntity? lt)
        {
            if (_world == null) return;
            ClearStatChips();
            _unitStatsRow.Visible = true;
            var counts = new Dictionary<string, int>();
            for (int i = 0; i < sq.MemberIds.Count; i++)
            {
                var m = _world.GetUnit(sq.MemberIds[i]);
                if (m == null || !m.IsAlive) continue;
                string n = m.Spec.Name.Length > 13 ? string.Concat(m.Spec.Name.AsSpan(0, 11), "..") : m.Spec.Name;
                counts[n] = counts.TryGetValue(n, out int c) ? c + 1 : 1;
            }
            var parts = new List<string>(4);
            foreach (var kv in counts) parts.Add($"{kv.Value} {kv.Key}");
            string roster = parts.Count > 0 ? string.Join(" • ", parts) : "Empty (+Assign)";
            _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconPop, roster, new Color(0.90f, 0.94f, 1f), BuildCompanyCompositionLine(sq, lt)));
            if (lt != null && lt.LtArchetype != LieutenantArchetype.None)
                _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconStatMagic, GameCatalog.GetLieutenantAuraSummary(lt.LtArchetype), new Color(0.72f, 0.92f, 1f), $"Passive Aura from {lt.DisplayName}"));
        }

        private void RebuildBuildingStatChips(BuildingEntity b)
        {
            if (_world == null) return;
            ClearStatChips();
            _unitStatsRow.Visible = true;
            var bHpChip = MakeStatChip(SpriteVault.IconStatHp, $"{(int)b.Hp}/{(int)b.MaxHp}", new Color(1f, 0.68f, 0.62f), "Structure HP");
            if (bHpChip.GetChildCount() > 0 && bHpChip.GetChild(0) is HBoxContainer bHpRow && bHpRow.GetChildCount() > 0)
                _contextHpChipLbl = bHpRow.GetChild(bHpRow.GetChildCount() - 1) as Label;
            _unitStatsRow.AddChild(bHpChip);
            if (b.Type == BuildingType.Hovel || b.Type == BuildingType.Keep || b.Type == BuildingType.Overhive || b.Type == BuildingType.BroodPit)
            {
                var pf = _world.GetFaction(b.Faction);
                int bonus = b.Spec.PopBonus
                    + (b.Type is BuildingType.Keep or BuildingType.Overhive ? (pf.KeepTier - 1) * 3 : 0)
                    + (b.Type is BuildingType.Hovel or BuildingType.BroodPit && pf.MasonryUpgradeLevel >= 2 ? 2 : 0);
                bool isOrgPop = b.Spec.IsOrganic;
                string popWord = isOrgPop ? "Brood" : "Pop";
                var popChip = MakeStatChip(isOrgPop ? (SpriteVault.UnitXenoDrone ?? SpriteVault.IconPop) : SpriteVault.IconPop, $"+{bonus} {popWord} (Free: {pf.PopFree})", pf.PopFree == 0 ? new Color(1f, 0.42f, 0.36f) : new Color(0.72f, 0.96f, 0.78f),
                    $"Alive: {pf.AliveUnits} • Queued: {pf.QueuedUnits} • Cap: {pf.PopCap}");
                if (isOrgPop && popChip.GetChildCount() > 0 && popChip.GetChild(0) is HBoxContainer pRow && pRow.GetChildCount() > 0 && pRow.GetChild(0) is TextureRect pIco)
                    pIco.Modulate = new Color(1.85f, 2.05f, 1.65f);
                _unitStatsRow.AddChild(popChip);
                if (b.Type == BuildingType.Overhive)
                    _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconCmdEvolve, $"Larva {b.LarvaCharges}/{(b.LarvaCharges > 3 ? 4 : 3)}", new Color(0.78f, 0.98f, 0.44f), "Each Larva charge halves Xeno hatch time (+1 every 14s, up to 4 via Inject Larva)."));
            }
            else if (b.Spec.AttackDamage > 0f)
            {
                var pf = _world.GetFaction(b.Faction);
                int dmg = (int)(b.Spec.AttackDamage * (1f + pf.MasonryUpgradeLevel * 0.20f) * b.TowerMode switch
                {
                    TowerUpgradeMode.ArcaneFrost => 1.35f,
                    TowerUpgradeMode.HeavyCannon => 1.65f,
                    TowerUpgradeMode.VenomAcid => 1.50f,
                    TowerUpgradeMode.BioPlasma => 1.45f,
                    _ => 1.0f
                });
                int rng = (int)_world.GetEffectiveTowerRange(b);
                string tLabel = b.TowerMode != TowerUpgradeMode.None ? GameCatalog.GetTowerUpgradeName(b.TowerMode) : b.Spec.Name;
                _unitStatsRow.AddChild(MakeStatChip(SpriteVault.IconStatRanged, $"{dmg} ({rng})", new Color(1f, 0.88f, 0.52f), $"{tLabel} Damage & Range"));
            }
        }

        private static string ShortSubgroupLabel(UnitType ut) => ut switch
        {
            UnitType.Footman => "Shield",
            UnitType.Archer => "Longbow",
            UnitType.Acolyte => "Priest",
            UnitType.Warden => "Warden",
            UnitType.Templar => "Dawn",
            UnitType.Spellbow => "Starwvr",
            UnitType.Champion => "Archon",
            UnitType.KnightRider => "Knight",
            UnitType.HorseArcher => "Outridr",
            UnitType.PaladinRider => "Paladin",
            UnitType.GryphonRider => "Griffin",
            UnitType.Dragon => "Wyrm",
            UnitType.Berserker => "Breaker",
            UnitType.Crossbowman => "Arbalst",
            UnitType.Warlock => "Pyro",
            UnitType.Catapult => "Treb",
            UnitType.Scytheling => "Scythe",
            UnitType.AcidSpitter => "Spitter",
            UnitType.Ravager => "Ravager",
            UnitType.Mutalisk => "Vesper",
            UnitType.Cerebrate => "Synapse",
            UnitType.BileBomber => "Bile",
            UnitType.SporeLurker => "Lurker",
            UnitType.BroodQueen => "Queen",
            UnitType.HiveLeviathan => "Leviath",
            UnitType.Broodlord => "Brood",
            UnitType.RoyalGuard => "Bulwark",
            UnitType.VoidStinger => "Stinger",
            _ => GameCatalog.GetUnit(ut).Name is string n && n.Length > 7 ? n[..7] : GameCatalog.GetUnit(ut).Name
        };

        private static bool _hudIsXeno;

        private static void ApplyOrnateButtonTint(Button? btn, Color bg)
        {
            if (btn == null) return;
            btn.AddThemeStyleboxOverride("normal", MakeOrnateButtonStyle(bg, false, false, 8, 5));
            btn.AddThemeStyleboxOverride("hover", MakeOrnateButtonStyle(bg, true, false, 8, 5));
            btn.AddThemeStyleboxOverride("pressed", MakeOrnateButtonStyle(bg, false, true, 8, 5));
            btn.AddThemeStyleboxOverride("disabled", MakePanelStyle(new Color(0.11f, 0.13f, 0.18f, 0.84f), new Color(0.36f, 0.40f, 0.50f, 0.62f), 1, 8, 5));
            btn.AddThemeColorOverride("font_disabled_color", new Color(0.58f, 0.63f, 0.72f, 0.90f));
        }

        private void ApplyFactionHudChrome(RaceId race)
        {
            _hudChromeRace = race;
            _hudIsXeno = race == RaceId.XenoHive;
            bool xeno = _hudIsXeno;
            for (int pi = 0; pi < _lastPinStateKey.Length; pi++) _lastPinStateKey[pi] = "";
            for (int pi = 0; pi < _pinBtns.Length; pi++)
                if (_pinBtns[pi] != null)
                    ApplyToggleStyle(_pinBtns[pi], _lastPinStyleData[pi].Col, _lastPinStyleData[pi].Filled, useXenoChitin: xeno);
            Texture2D? panelTex = xeno ? SpriteVault.UiPanelXeno : (SpriteVault.UiSheetOrnate ?? SpriteVault.UiPanelStone);
            Color tint = xeno ? new Color(1.0f, 0.96f, 1.04f, 0.98f) : new Color(0.96f, 0.94f, 0.92f, 0.98f);
            float rawChromeW = GetViewport().GetVisibleRect().Size.X;
            bool isNarrowPortChrome = rawChromeW > 10f && rawChromeW < 520f;
            if (_topBar != null)
                _topBar.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(tint, panelTex == SpriteVault.UiPanelStone ? 22 : 24, isNarrowPortChrome ? 6 : 10, 7, panelTex));
            if (_minimapFrame != null)
                _minimapFrame.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(tint, panelTex == SpriteVault.UiPanelStone ? 34 : 28, 12, 12, panelTex));
            if (_drawerPanel != null)
                _drawerPanel.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(tint, panelTex == SpriteVault.UiPanelStone ? 44 : 32, 12, 9, panelTex));
            if (_replayBar != null)
                _replayBar.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(tint, panelTex == SpriteVault.UiPanelStone ? 44 : 32, 18, 12, panelTex));
            if (_replayVsFrame != null)
            {
                var rvFb = MakePanelStyle(
                    xeno ? new Color(0.06f, 0.04f, 0.10f, 0.96f) : new Color(0.05f, 0.06f, 0.10f, 0.96f),
                    xeno ? new Color(0.68f, 0.40f, 0.96f, 0.90f) : new Color(0.84f, 0.68f, 0.30f, 0.88f), 1, 2, 2);
                if (rvFb is StyleBoxFlat rvFbF) rvFbF.SetCornerRadiusAll(5);
                _replayVsFrame.AddThemeStyleboxOverride("panel", rvFb);
            }
            if (_replayPlayBtn != null)
                ApplyOrnateButtonTint(_replayPlayBtn, xeno ? new Color(0.46f, 0.28f, 0.78f) : new Color(0.32f, 0.62f, 0.36f));
            if (_replaySpeedBtn != null)
                ApplyOrnateButtonTint(_replaySpeedBtn, xeno ? new Color(0.44f, 0.26f, 0.74f) : new Color(0.34f, 0.48f, 0.68f));
            if (_replayFollowBtn != null)
                ApplyOrnateButtonTint(_replayFollowBtn, xeno ? new Color(0.50f, 0.30f, 0.82f) : new Color(0.28f, 0.56f, 0.44f));
            if (_replayFogBtn != null)
                ApplyOrnateButtonTint(_replayFogBtn, xeno ? new Color(0.56f, 0.32f, 0.88f) : new Color(0.42f, 0.38f, 0.62f));
            if (_replayEventBtn != null)
                ApplyOrnateButtonTint(_replayEventBtn, xeno ? new Color(0.64f, 0.34f, 0.92f) : new Color(0.86f, 0.64f, 0.24f));
            if (_contextPanel != null)
                _contextPanel.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(tint, panelTex == SpriteVault.UiPanelStone ? 44 : 32, isNarrowPortChrome ? 22 : 12, isNarrowPortChrome ? 14 : 8, panelTex));
            if (_portraitFrame != null)
                _portraitFrame.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(xeno ? new Color(0.92f, 1.0f, 0.92f, 1f) : new Color(1f, 0.94f, 0.80f, 1f), 20, 6, 6, panelTex));
            ApplyOrnateButtonTint(_drawerToggleBtn, xeno ? new Color(0.58f, 0.34f, 0.86f) : new Color(0.86f, 0.64f, 0.24f));
            ApplyOrnateButtonTint(_toolsToggleBtn, xeno ? new Color(0.46f, 0.28f, 0.78f) : new Color(0.28f, 0.48f, 0.72f));
            ApplyOrnateButtonTint(_compactIdleBtn, xeno ? new Color(0.54f, 0.30f, 0.86f) : new Color(0.96f, 0.70f, 0.16f));
            ApplyOrnateButtonTint(_pauseBtn, xeno ? new Color(0.44f, 0.26f, 0.74f) : new Color(0.42f, 0.48f, 0.62f));
            ApplyOrnateButtonTint(_cycleSpeedBtn, xeno ? new Color(0.44f, 0.26f, 0.74f) : new Color(0.34f, 0.44f, 0.58f));
            ApplyOrnateButtonTint(_campTopBtn, xeno ? new Color(0.48f, 0.28f, 0.78f) : new Color(0.24f, 0.46f, 0.72f));
            ApplyOrnateButtonTint(_zonesBtn, xeno ? new Color(0.44f, 0.26f, 0.74f) : new Color(0.36f, 0.40f, 0.50f));
            ApplyOrnateButtonTint(_lassoBtn, xeno ? new Color(0.46f, 0.28f, 0.76f) : new Color(0.24f, 0.48f, 0.62f));
            ApplyOrnateButtonTint(_manualBtn, xeno ? new Color(0.52f, 0.30f, 0.84f) : new Color(0.42f, 0.28f, 0.66f));
            ApplyOrnateButtonTint(_idleBtn, xeno ? new Color(0.54f, 0.30f, 0.86f) : new Color(0.82f, 0.54f, 0.12f));
            ApplyOrnateButtonTint(_ctxHideBtn, xeno ? new Color(0.46f, 0.28f, 0.78f) : new Color(0.32f, 0.38f, 0.50f));
            ApplyOrnateButtonTint(_cmdBtn, xeno ? new Color(0.60f, 0.34f, 0.88f) : new Color(0.76f, 0.56f, 0.16f));
            ApplyOrnateButtonTint(_armyBtn, xeno ? new Color(0.56f, 0.24f, 0.84f) : new Color(0.82f, 0.38f, 0.28f));
            if (_callWaveBtn != null)
                ApplyOrnateButtonTint(_callWaveBtn, xeno ? new Color(0.68f, 0.28f, 0.88f) : new Color(0.76f, 0.36f, 0.18f));
            for (int ci = 0; ci < _coBtns.Length; ci++)
                if (_coBtns[ci] != null)
                    ApplyOrnateButtonTint(_coBtns[ci], xeno ? new Color(0.56f, 0.30f, 0.88f) : WorldRenderer.SquadColors[ci % WorldRenderer.SquadColors.Length]);
            for (int ri = 0; ri < _radialButtons.Count; ri++)
            {
                var (rcmd, rbtn, rcol) = _radialButtons[ri];
                Color rt = (xeno && rcmd != "stop") ? new Color(0.56f, 0.30f, 0.88f) : rcol;
                ApplyOrnateButtonTint(rbtn, rt);
            }
            if (_blessingOverlay != null)
                _blessingOverlay.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(tint, panelTex == SpriteVault.UiPanelStone ? 34 : 28, 12, 8, panelTex));
            if (_blessingHdrLbl != null)
            {
                _blessingHdrLbl.Text = xeno ? "HIVE MUTATION — CHOOSE 1 OF 3" : "WAR BLESSING — CHOOSE 1 OF 3";
                _blessingHdrLbl.AddThemeColorOverride("font_color", xeno ? new Color(0.84f, 0.98f, 0.56f) : new Color(1f, 0.86f, 0.34f));
            }
            if (_blessingRule != null)
                _blessingRule.Color = xeno ? new Color(0.68f, 0.40f, 0.96f, 0.52f) : new Color(0.96f, 0.80f, 0.34f, 0.38f);
            if (_radialCompass != null && _radialCompass.IsXenoTheme != xeno) { _radialCompass.IsXenoTheme = xeno; _radialCompass.QueueRedraw(); }
            if (_longPressRing != null) _longPressRing.IsXenoTheme = xeno;
            if (_compactIdleBtn != null)
                _compactIdleBtn.TooltipText = xeno ? "Find idle Drone [.]" : "Find idle Peasant [.]";
            if (_compactIdleBtnIcon != null)
                _compactIdleBtnIcon.Texture = xeno ? (SpriteVault.UnitXenoDrone ?? SpriteVault.IconTimber) : (SpriteVault.UnitPeasant ?? SpriteVault.IconTimber);
            if (_idleBtn != null)
                _idleBtn.TooltipText = xeno ? "Idle Drones — Click or press [.] to cycle idle Drones" : "Idle Peasants — Click or press [.] to cycle idle Peasants";
            if (_idleBtnIcon != null)
                _idleBtnIcon.Texture = xeno ? (SpriteVault.UnitXenoDrone ?? SpriteVault.IconTimber) : (SpriteVault.UnitPeasant ?? SpriteVault.IconTimber);
            var wellStyle = MakePanelStyle(
                xeno ? new Color(0.055f, 0.042f, 0.090f, 0.92f) : new Color(0.05f, 0.06f, 0.09f, 0.90f),
                xeno ? new Color(0.62f, 0.36f, 0.88f, 0.82f) : new Color(0.68f, 0.54f, 0.28f, 0.78f),
                1, 7, 3);
            foreach (var well in new[] { _timberWell, _oreWell, _popWell, _dayNightWell, _timerWell })
                well?.AddThemeStyleboxOverride("panel", wellStyle);
            if (_popWellIcon != null)
            {
                _popWellIcon.Texture = xeno ? (SpriteVault.UnitXenoDrone ?? SpriteVault.IconPop) : SpriteVault.IconPop;
                _popWellIcon.Modulate = xeno ? new Color(1.85f, 2.05f, 1.65f) : Colors.White;
            }
            if (_buildingProgBar != null)
            {
                var bpBg = MakePanelStyle(xeno ? new Color(0.06f, 0.04f, 0.10f, 0.96f) : new Color(0.06f, 0.07f, 0.11f, 0.96f), xeno ? new Color(0.66f, 0.38f, 0.94f, 0.90f) : new Color(0.82f, 0.66f, 0.28f, 0.88f), 1, 0, 0);
                if (bpBg is StyleBoxFlat bpBgF) bpBgF.SetCornerRadiusAll(4);
                var bpFill = MakePanelStyle(xeno ? new Color(0.48f, 0.94f, 0.36f) : new Color(0.34f, 0.88f, 0.54f), xeno ? new Color(0.78f, 1f, 0.66f, 0.72f) : new Color(0.74f, 0.98f, 0.82f, 0.70f), 1, 0, 0);
                if (bpFill is StyleBoxFlat bpFillF) bpFillF.SetCornerRadiusAll(3);
                _buildingProgBar.AddThemeStyleboxOverride("background", bpBg);
                _buildingProgBar.AddThemeStyleboxOverride("fill", bpFill);
            }
            if (_buildingProgLbl != null)
                _buildingProgLbl.AddThemeColorOverride("font_color", xeno ? new Color(0.82f, 0.98f, 0.52f) : new Color(1f, 0.90f, 0.50f));
            if (_heroXpBar != null)
            {
                var xBg = MakePanelStyle(xeno ? new Color(0.06f, 0.04f, 0.10f, 0.96f) : new Color(0.08f, 0.08f, 0.13f, 0.96f), xeno ? new Color(0.66f, 0.38f, 0.94f, 0.90f) : new Color(0.68f, 0.54f, 0.22f, 0.86f), 1, 0, 0);
                if (xBg is StyleBoxFlat xBgF) xBgF.SetCornerRadiusAll(4);
                var xFill = MakePanelStyle(xeno ? new Color(0.36f, 0.92f, 0.66f) : new Color(0.38f, 0.76f, 1.0f), xeno ? new Color(0.76f, 1f, 0.86f, 0.74f) : new Color(0.74f, 0.92f, 1.0f, 0.72f), 1, 0, 0);
                if (xFill is StyleBoxFlat xFillF) xFillF.SetCornerRadiusAll(3);
                _heroXpBar.AddThemeStyleboxOverride("background", xBg);
                _heroXpBar.AddThemeStyleboxOverride("fill", xFill);
            }
            if (_heroXpLabel != null)
                _heroXpLabel.AddThemeColorOverride("font_color", xeno ? new Color(0.76f, 0.98f, 0.64f) : new Color(0.62f, 0.88f, 1.0f));
            if (_missionPill != null)
                _missionPill.AddThemeStyleboxOverride("panel", MakePanelStyle(
                    xeno ? new Color(0.055f, 0.040f, 0.095f, 0.92f) : new Color(0.05f, 0.06f, 0.10f, 0.90f),
                    xeno ? new Color(0.66f, 0.40f, 0.96f, 0.86f) : new Color(0.88f, 0.72f, 0.32f, 0.78f),
                    1, 10, 2));
            if (_missionPillLbl != null)
                _missionPillLbl.AddThemeColorOverride("font_color", xeno ? new Color(0.84f, 0.98f, 0.56f) : new Color(0.98f, 0.90f, 0.48f));
            if (_bannerPanel != null)
                _bannerPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(
                    xeno ? new Color(0.055f, 0.040f, 0.095f, 0.95f) : new Color(0.05f, 0.06f, 0.10f, 0.94f),
                    xeno ? new Color(0.66f, 0.40f, 0.96f, 0.90f) : new Color(0.96f, 0.80f, 0.34f, 0.88f),
                    1, 10, 4));
            if (_modeBanner != null)
                _modeBanner.AddThemeColorOverride("font_color", xeno ? new Color(0.86f, 0.98f, 0.58f) : new Color(1f, 0.92f, 0.56f));
            if (_dutyIdleCard != null)
                _dutyIdleCard.AddThemeStyleboxOverride("panel", MakePanelStyle(
                    xeno ? new Color(0.07f, 0.045f, 0.11f, 0.94f) : new Color(0.08f, 0.06f, 0.04f, 0.92f),
                    xeno ? new Color(0.64f, 0.38f, 0.94f, 0.86f) : new Color(0.92f, 0.72f, 0.22f, 0.80f),
                    1, 8, 3));
            ApplyOrnateButtonTint(_dutyFindIdleBtn, xeno ? new Color(0.54f, 0.30f, 0.86f) : new Color(0.92f, 0.68f, 0.18f));
            ApplyOrnateButtonTint(_dutyWorkAllBtn, xeno ? new Color(0.46f, 0.28f, 0.78f) : new Color(0.32f, 0.68f, 0.36f));
            for (int di = 0; di < _dutyCardPanels.Count; di++)
            {
                var (dc, dt) = _dutyCardPanels[di];
                dc.AddThemeStyleboxOverride("panel", MakePanelStyle(
                    xeno ? new Color(0.065f, 0.045f, 0.105f, 0.95f) : new Color(0.06f, 0.075f, 0.115f, 0.94f),
                    xeno ? new Color(0.58f, 0.36f, 0.88f, 0.76f) : new Color(dt.R * 0.65f, dt.G * 0.65f, dt.B * 0.65f, 0.65f),
                    1, 8, 6));
            }
            if (_techDetailBar != null && _techDetailBar.GetThemeStylebox("panel") is StyleBoxFlat tdSb)
            {
                tdSb.BgColor = xeno ? new Color(0.065f, 0.045f, 0.105f, 0.96f) : new Color(0.06f, 0.07f, 0.11f, 0.96f);
                tdSb.BorderColor = xeno ? new Color(0.64f, 0.38f, 0.92f, 0.86f) : new Color(0.76f, 0.62f, 0.30f, 0.80f);
            }
            if (_techDetailTitle != null)
                _techDetailTitle.AddThemeColorOverride("font_color", xeno ? new Color(0.84f, 0.98f, 0.56f) : new Color(1f, 0.88f, 0.46f));
            if (_techDetailActionBtn != null)
            {
                ApplyOrnateButtonTint(_techDetailActionBtn, xeno ? new Color(0.56f, 0.30f, 0.84f) : new Color(0.84f, 0.62f, 0.22f));
                _techDetailActionBtn.AddThemeStyleboxOverride("disabled", MakePanelStyle(
                    xeno ? new Color(0.18f, 0.10f, 0.28f, 0.96f) : new Color(0.22f, 0.20f, 0.18f, 0.92f),
                    xeno ? new Color(0.68f, 0.42f, 0.96f, 0.88f) : new Color(0.66f, 0.54f, 0.32f, 0.72f),
                    1, 8, 5));
            }
            if (_reviveCardBtn != null)
            {
                _reviveCardBtn.AddThemeStyleboxOverride("hover", MakePanelStyle(
                    xeno ? new Color(0.20f, 0.11f, 0.28f) : new Color(0.18f, 0.21f, 0.28f),
                    xeno ? new Color(0.68f, 0.98f, 0.48f) : new Color(1f, 0.84f, 0.30f),
                    2, 3, 2));
                _reviveCardBtn.AddThemeStyleboxOverride("pressed", MakePanelStyle(
                    xeno ? new Color(0.12f, 0.06f, 0.18f) : new Color(0.08f, 0.10f, 0.14f),
                    xeno ? new Color(0.62f, 0.98f, 0.44f) : new Color(1f, 0.84f, 0.30f),
                    2, 3, 2));
            }
            if (_subtitlePanel != null)
                _subtitlePanel.AddThemeStyleboxOverride("panel", MakePanelStyle(
                    xeno ? new Color(0.045f, 0.032f, 0.080f, 0.90f) : new Color(0.03f, 0.04f, 0.07f, 0.86f),
                    xeno ? new Color(0.70f, 0.40f, 0.96f, 0.78f) : new Color(0.88f, 0.74f, 0.34f, 0.65f),
                    1, 14, 6));
            if (_subtitleLbl != null)
                _subtitleLbl.AddThemeColorOverride("font_color", xeno ? new Color(0.88f, 0.98f, 0.72f) : new Color(0.98f, 0.94f, 0.80f));
            float fVpW = Math.Max(480f, GetViewport().GetVisibleRect().Size.X);
            ApplyDrawerCompactSizing(_compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || fVpW < 1040f);
            SwitchDrawerTab(_activeTab);
        }

        private void AddHeroAscendOrHintTile(UnitEntity u, bool canAscendMore, bool hasAltar, int heroCount, RaceId race)
        {
            if (u.CanAscendToHero && canAscendMore)
            {
                AddCmdTile("Hero", SpriteVault.IconRelicCrown, new Color(0.98f, 0.84f, 0.36f), () => OnAscendHero?.Invoke(u.Id), $"Ascend veteran to {UnitEntity.FormatHeroLineage(GameCatalog.LineageForUnit(u.Type))} Hero", 0, GameCatalog.HeroAscendCostOre);
                return;
            }
            if (!u.IsHeroAscendCandidate) return;
            string reqLabel, toastMsg;
            if (!hasAltar)
            {
                reqLabel = race == RaceId.XenoHive ? "Need Lair" : "Need Altar";
                toastMsg = race == RaceId.XenoHive
                    ? "Evolve your Overhive to Lair (T2) to ascend T2+ Xeno veterans into Heroes (100 Ore, max 3)."
                    : "Build an Altar of Lords and cross-train to T2+ to ascend Heroes (100 Ore, max 3).";
            }
            else if (heroCount >= GameCatalog.MaxHeroesPerPlayer)
            {
                reqLabel = $"Max {GameCatalog.MaxHeroesPerPlayer}/{GameCatalog.MaxHeroesPerPlayer}";
                toastMsg = $"Hero cap reached ({GameCatalog.MaxHeroesPerPlayer}/{GameCatalog.MaxHeroesPerPlayer}). Revive fallen Heroes at the {(race == RaceId.XenoHive ? "Overhive" : "Altar of Lords")}.";
            }
            else
            {
                reqLabel = "Need T2+";
                toastMsg = race == RaceId.XenoHive
                    ? "Only Tier 2+ Xeno strains can ascend to Hero (100 Ore)."
                    : "Cross-train at a 2nd Dojo (or mount at Stables) to reach T2+, then ascend to Hero (100 Ore).";
            }
            AddCmdTile(reqLabel, SpriteVault.IconRelicCrown, new Color(0.36f, 0.38f, 0.44f), () => ShowToast(toastMsg, new Color(0.98f, 0.84f, 0.36f)), toastMsg, 0, 0, dimmed: true);
        }

        private void AddCmdTile(string label, Texture2D? icon, Color tint, Action onPress, string tooltip = "", int costTimber = 0, int costOre = 0, bool dimmed = false)
        {
            bool large = IsLargeTouchActionMode;
            bool shortLandTile = large && (GetViewport()?.GetVisibleRect().Size.Y ?? 720f) < 520f;
            bool multiLine = label.Contains('\n');
            bool dualBigCost = costTimber > 0 && costOre > 0 && (costTimber >= 100 || costOre >= 100);
            bool wideLabel = multiLine || costTimber > 0 || costOre > 0 || label.Length >= 8;
            int tileW = dualBigCost
                ? (large ? (shortLandTile ? 86 : 92) : 84)
                : (large ? ((wideLabel && !shortLandTile) ? 84 : 78) : (wideLabel ? 74 : 66));
            if (!large && label.StartsWith("->Co.", StringComparison.Ordinal)) tileW = 56;
            bool compactIcon = multiLine || costTimber > 0 || costOre > 0;
            int tileH = large ? (multiLine ? 66 : 62) : (compactIcon ? 56 : 52);
            int iconSz = large ? (compactIcon ? 18 : 24) : (compactIcon ? 15 : 20);
            int fontSz = large ? 11 : 10;

            var btn = new Button
            {
                CustomMinimumSize = new Vector2(tileW, tileH),
                FocusMode = Control.FocusModeEnum.None,
                TooltipText = tooltip,
                ClipContents = true
            };
            btn.AddThemeStyleboxOverride("normal", MakeModernButtonStyle(tint, false, false, false, 6, 4, forceXenoChitin: _hudIsXeno));
            btn.AddThemeStyleboxOverride("hover", MakeModernButtonStyle(tint.Lightened(0.10f), false, true, false, 6, 4, forceXenoChitin: _hudIsXeno));
            btn.AddThemeStyleboxOverride("pressed", MakeModernButtonStyle(tint.Darkened(0.10f), false, false, true, 6, 4, forceXenoChitin: _hudIsXeno));

            var vb = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
            vb.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            vb.OffsetLeft = 4; vb.OffsetRight = -4; vb.OffsetTop = 3; vb.OffsetBottom = -3;
            vb.AddThemeConstantOverride("separation", large ? 1 : 0);

            if (icon != null)
            {
                vb.AddChild(new TextureRect
                {
                    Texture = icon,
                    CustomMinimumSize = new Vector2(iconSz, iconSz),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
            }
            var lbl = new Label
            {
                Text = label,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            lbl.AddThemeFontOverride("font", _fontBold);
            lbl.AddThemeFontSizeOverride("font_size", fontSz);
            lbl.AddThemeConstantOverride("line_spacing", -1);
            lbl.AddThemeColorOverride("font_color", new Color(0.99f, 0.97f, 0.92f));
            lbl.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.92f));
            lbl.AddThemeConstantOverride("shadow_offset_y", 1);
            vb.AddChild(lbl);

            if (costTimber > 0 || costOre > 0)
            {
                var cRow = MakeCostIconRow(costTimber, costOre, _fontSemi, large ? 11 : 10, large ? 10 : 9, true, out Label? tLbl, out Label? oLbl);
                if (_world != null)
                {
                    var pfCost = _world.GetFaction(LocalFaction);
                    Color defCol = CbNegativeCol;
                    if (tLbl != null && pfCost.Timber < costTimber)
                        tLbl.AddThemeColorOverride("font_color", defCol);
                    if (oLbl != null && pfCost.Ore < costOre)
                        oLbl.AddThemeColorOverride("font_color", defCol);
                    if (pfCost.Timber < costTimber || pfCost.Ore < costOre)
                        btn.Modulate = new Color(0.76f, 0.70f, 0.70f);
                }
                vb.AddChild(cRow);
            }

            if (dimmed)
                btn.Modulate = new Color(0.76f, 0.76f, 0.82f, 0.88f);
            btn.AddChild(vb);
            string cmdTitle = label.Replace("\n", " ");
            string cmdBody = string.IsNullOrWhiteSpace(tooltip) ? cmdTitle : tooltip;
            AttachHudTooltipInspector(btn, () => (cmdTitle, cmdBody, icon));
            btn.Pressed += () =>
            {
                if (ConsumeSuppressedHudPress(btn)) return;
                HideHudInfoPopover();
                onPress();
            };
            _contextActions.AddChild(btn);
        }

        private string FormatCompanyBadge(int squadId)
        {
            if (_world == null || squadId < 0) return "";
            var sqs = _world.GetFactionSquads(LocalFaction);
            for (int i = 0; i < sqs.Count; i++)
                if (sqs[i].Id == squadId) return $"CO. {i + 1}";
            return "CO.";
        }

        private string FormatCompanyNumberTag(int squadId)
        {
            string b = FormatCompanyBadge(squadId);
            return string.IsNullOrEmpty(b) ? "" : $"[{b}] ";
        }

        private string BuildCompanyCompositionLine(SquadEntity sq, UnitEntity? lt)
        {
            if (_world == null) return "";
            var counts = new Dictionary<string, int>();
            for (int i = 0; i < sq.MemberIds.Count; i++)
            {
                var m = _world.GetUnit(sq.MemberIds[i]);
                if (m == null || !m.IsAlive) continue;
                string n = m.Spec.Name;
                counts[n] = counts.TryGetValue(n, out int c) ? c + 1 : 1;
            }
            var parts = new List<string>(4);
            foreach (var kv in counts) parts.Add($"{kv.Value} {kv.Key}");
            string roster = parts.Count > 0 ? string.Join(" • ", parts) : "No soldiers yet (+ASSIGN)";
            string aura = (lt != null && lt.LtArchetype != LieutenantArchetype.None)
                ? $"  |  Aura: {GameCatalog.GetLieutenantAuraSummary(lt.LtArchetype)} (Passive)"
                : "";
            return $"Members: {roster}{aura}";
        }

        private string FormatUnitAction(UnitEntity u)
        {
            if (u.CastAnimTimer > 0.05f) return "CASTING";
            if (u.AttackAnimTimer > 0.05f) return u.IsWorker ? "WORKING" : "ATTACKING";
            if (u.State == UnitState.Gathering && u.TargetTile.HasValue && _world != null)
                return _world.Map.GetTile(u.TargetTile.Value.X, u.TargetTile.Value.Y) == TileKind.Forest ? "CHOPPING TIMBER" : "MINING ORE";
            return u.State switch
            {
                UnitState.Building => "BUILDING",
                UnitState.ReturningResource => "RETURNING",
                UnitState.Combat => "FIGHTING",
                UnitState.Retreating => "RETREATING",
                UnitState.Moving => "MARCHING",
                UnitState.EnteringTraining or UnitState.TrainingInside => "EVOLVING",
                _ => "READY"
            };
        }

        private static string FormatTrainBtnLabel(string baseTag, int aliveCnt)
        {
            if (aliveCnt <= 0) return baseTag.Replace("{C}", "");
            string label = baseTag.Replace("{C}", $" ×{aliveCnt}");
            int roleIdx = label.LastIndexOf(" [", StringComparison.Ordinal);
            if (roleIdx > 0 && label.EndsWith(']'))
                label = label.Substring(0, roleIdx);
            return label;
        }

        private static string FormatHeroCooldownLabel(string compact, int sec)
        {
            if (compact.Length <= 6) return $"{compact} {sec}s";
            string shortLbl = compact switch
            {
                "PSIONIC" => "PSI",
                "BARRAGE" => "BARR",
                "STARFALL" => "STAR",
                "CALL BANNER" => "BANNER",
                _ => compact.Substring(0, 5)
            };
            return $"{shortLbl} {sec}s";
        }

        private static string FormatSquadOrder(SquadOrderType ord) => ord switch
        {
            SquadOrderType.GuardCamp => "GUARDING CAMP",
            SquadOrderType.HoldZone => "HOLDING ZONE",
            SquadOrderType.HuntArea => "HUNTING",
            SquadOrderType.AttackTarget => "ATTACKING",
            _ => "READY"
        };

        private void AddMissingDojoButtons(UnitEntity u, bool compactChampionLabel)
        {
            if (_world == null || u.Spec.IsFlying || u.Spec.IsSiege || u.Spec.IsMounted) return;
            (BuildingType bt, TrainingDiscipline disc, Color tint, Texture2D? icon)[] dojos =
            {
                (BuildingType.Barracks, TrainingDiscipline.Combat, new Color(0.76f, 0.44f, 0.40f), SpriteVault.IconStatMelee),
                (BuildingType.ArcheryRange, TrainingDiscipline.Archery, new Color(0.46f, 0.76f, 0.56f), SpriteVault.IconStatRanged),
                (BuildingType.ArcaneSanctum, TrainingDiscipline.Arcane, new Color(0.56f, 0.64f, 0.96f), SpriteVault.IconStatMagic)
            };
            foreach (var (bt, disc, tint, icon) in dojos)
            {
                if ((u.Disciplines & disc) != 0) continue;
                var b = _world.GetBuildingOfType(LocalFaction, bt, requireConstructed: true);
                if (b == null) continue;
                UnitType nextType = GameCatalog.ResolveUnitTypeForDisciplines(u.Disciplines | disc);
                var nextSpec = GameCatalog.GetUnit(nextType);
                string shortHybrid = nextType switch
                {
                    UnitType.Champion => "-> Archon",
                    UnitType.Warden => "-> Warden",
                    UnitType.Templar => "-> Dawnblade",
                    UnitType.Spellbow => "-> Starweaver",
                    _ => $"-> {nextSpec.Name}"
                };
                int uid = u.Id;
                BuildingType capturedBt = bt;
                AddCmdTile(shortHybrid, SpriteVault.ForUnitType(nextType) ?? icon, tint,
                    () => OnSendUnitToBuilding?.Invoke(uid, capturedBt),
                    $"Send to {b.Spec.Name} -> {nextSpec.Name}\n{GameCatalog.GetUnitTooltip(nextType)}",
                    nextSpec.TrainCostTimber, nextSpec.TrainCostOre);
            }
            if (GameCatalog.CanForgeSpecialize(u))
            {
                var forge = _world.GetBuildingOfType(LocalFaction, BuildingType.Blacksmith, requireConstructed: true);
                var specType = GameCatalog.ResolveForgeSpecialist(u.Type);
                if (forge != null && specType.HasValue)
                {
                    int uid = u.Id;
                    var fSpec = GameCatalog.GetUnit(specType.Value);
                    AddCmdTile($"-> {fSpec.Name}", SpriteVault.ForUnitType(specType.Value), new Color(0.88f, 0.52f, 0.28f),
                        () => OnSendUnitToBuilding?.Invoke(uid, BuildingType.Blacksmith),
                        $"Forge-train at Blacksmith -> {fSpec.Name}\n{GameCatalog.GetUnitTooltip(specType.Value)}",
                        fSpec.TrainCostTimber, fSpec.TrainCostOre);
                }
            }
            if (GameCatalog.CanMountAtStables(u))
            {
                var stables = _world.GetBuildingOfType(LocalFaction, BuildingType.Stables, requireConstructed: true);
                var mounted = GameCatalog.ResolveMountedType(u.Type);
                if (stables != null && mounted.HasValue)
                {
                    int uid = u.Id;
                    var mSpec = GameCatalog.GetUnit(mounted.Value);
                    AddCmdTile("-> Stables", SpriteVault.ForUnitType(mounted.Value), new Color(0.46f, 0.72f, 0.96f),
                        () => OnSendUnitToBuilding?.Invoke(uid, BuildingType.Stables),
                        $"Mount at Warhorse Stables -> {mSpec.Name}\n{GameCatalog.GetUnitTooltip(mounted.Value)}",
                        mSpec.TrainCostTimber, mSpec.TrainCostOre);
                }
            }
        }

        private readonly System.Text.StringBuilder _queueStripSb = new(64);

        private void SyncQueueIconStrip(HBoxContainer? row, BuildingEntity b, int iconPx, ref string cacheKey)
        {
            if (row == null) return;
            _queueStripSb.Clear();
            _queueStripSb.Append(b.Id).Append(':').Append(b.TrainQueue.Count).Append(':');
            for (int i = 0; i < b.TrainQueue.Count; i++)
                _queueStripSb.Append((int)b.TrainQueue[i]).Append(',');
            string key = _queueStripSb.ToString();
            row.Visible = b.TrainQueue.Count > 0;
            if (key == cacheKey) return;
            cacheKey = key;

            foreach (Node ch in row.GetChildren()) { row.RemoveChild(ch); ch.QueueFree(); }
            int show = Math.Min(b.TrainQueue.Count, GameCatalog.MaxKeepQueue);
            int bIdCap = b.Id;
            for (int i = 0; i < show; i++)
            {
                UnitType ut = b.TrainQueue[i];
                int idxCap = i;
                bool activeSlot = i == 0;
                string qTitle = GameCatalog.GetUnit(ut).Name;
                string qTip = activeSlot
                    ? $"Training #{i + 1}: {qTitle} (tap to cancel, 100% refund)"
                    : $"Queued #{i + 1}: {qTitle} (tap to cancel, 100% refund)";
                var slot = new Button
                {
                    CustomMinimumSize = new Vector2(iconPx + 4, iconPx + 4),
                    FocusMode = Control.FocusModeEnum.None,
                    TooltipText = qTip,
                    ClipContents = true
                };
                slot.SetMeta("compact_chip", true);
                Color border = activeSlot ? new Color(1f, 0.84f, 0.30f, 0.98f) : new Color(0.56f, 0.62f, 0.74f, 0.82f);
                Color bg = activeSlot ? new Color(0.18f, 0.16f, 0.08f, 0.96f) : new Color(0.06f, 0.08f, 0.12f, 0.94f);
                slot.AddThemeStyleboxOverride("normal", MakePanelStyle(bg, border, activeSlot ? 2 : 1, 1, 1));
                slot.AddThemeStyleboxOverride("hover", MakePanelStyle(new Color(0.36f, 0.14f, 0.14f, 0.96f), new Color(1f, 0.42f, 0.36f), 2, 1, 1));
                slot.AddThemeStyleboxOverride("pressed", MakePanelStyle(new Color(0.46f, 0.16f, 0.16f, 0.98f), new Color(1f, 0.56f, 0.46f), 2, 1, 1));
                var tex = SpriteVault.ForUnitPortrait(ut) ?? SpriteVault.ForUnitType(ut);
                if (tex != null)
                {
                    var tr = new TextureRect
                    {
                        Texture = tex,
                        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                        MouseFilter = Control.MouseFilterEnum.Ignore
                    };
                    tr.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                    tr.OffsetLeft = 2; tr.OffsetRight = -2; tr.OffsetTop = 2; tr.OffsetBottom = -2;
                    slot.AddChild(tr);
                }
                AttachHudTooltipInspector(slot, () => (qTitle, qTip, tex));
                slot.Pressed += () =>
                {
                    if (ConsumeSuppressedHudPress(slot)) return;
                    HideHudInfoPopover();
                    if (OnCancelQueueAt != null) OnCancelQueueAt.Invoke(bIdCap, idxCap);
                    else OnCancelQueue?.Invoke(bIdCap);
                };
                row.AddChild(slot);
            }
            if (b.TrainQueue.Count >= 2)
            {
                string clrTip = $"Cancel ALL {b.TrainQueue.Count} queued units (100% refund)";
                var clearAll = new Button
                {
                    Text = "×",
                    CustomMinimumSize = new Vector2(iconPx + 2, iconPx + 4),
                    FocusMode = Control.FocusModeEnum.None,
                    TooltipText = clrTip
                };
                clearAll.SetMeta("compact_chip", true);
                clearAll.AddThemeFontOverride("font", _fontBold);
                clearAll.AddThemeFontSizeOverride("font_size", 13);
                clearAll.AddThemeColorOverride("font_color", new Color(1f, 0.78f, 0.72f));
                clearAll.AddThemeStyleboxOverride("normal", MakePanelStyle(new Color(0.28f, 0.10f, 0.10f, 0.94f), new Color(0.88f, 0.36f, 0.32f, 0.88f), 1, 1, 1));
                clearAll.AddThemeStyleboxOverride("hover", MakePanelStyle(new Color(0.46f, 0.14f, 0.14f, 0.98f), new Color(1f, 0.50f, 0.42f), 2, 1, 1));
                AttachHudTooltipInspector(clearAll, () => ("Clear Queue", clrTip, SpriteVault.IconCmdLeave));
                clearAll.Pressed += () =>
                {
                    if (ConsumeSuppressedHudPress(clearAll)) return;
                    HideHudInfoPopover();
                    if (OnCancelQueueAt != null)
                    {
                        for (int k = b.TrainQueue.Count - 1; k >= 0; k--) OnCancelQueueAt.Invoke(bIdCap, k);
                    }
                    else
                    {
                        int n = b.TrainQueue.Count;
                        for (int k = 0; k < n; k++) OnCancelQueue?.Invoke(bIdCap);
                    }
                };
                row.AddChild(clearAll);
            }
        }

        private void SyncDojoQueueIconStrip(HBoxContainer? row, BuildingEntity b, int iconPx, ref string cacheKey)
        {
            if (row == null || _world == null) return;
            var sb = new System.Text.StringBuilder();
            sb.Append("D:").Append(b.Id).Append(':').Append(b.ActiveTraineeIds.Count).Append(':');
            for (int i = 0; i < b.ActiveTraineeIds.Count; i++)
            {
                var tr = _world.GetUnit(b.ActiveTraineeIds[i]);
                if (tr != null) sb.Append(tr.Id).Append('.').Append((int)(tr.TrainingTargetType ?? tr.Type)).Append('.').Append((int)tr.State).Append(',');
            }
            string key = sb.ToString();
            row.Visible = b.ActiveTraineeIds.Count > 0;
            if (key == cacheKey) return;
            cacheKey = key;

            foreach (Node ch in row.GetChildren()) { row.RemoveChild(ch); ch.QueueFree(); }
            int show = Math.Min(b.ActiveTraineeIds.Count, GameCatalog.MaxDojoQueue);
            int bIdCap = b.Id;
            var activeTr = _world.GetActiveDojoTrainee(b);
            for (int i = 0; i < show; i++)
            {
                var tr = _world.GetUnit(b.ActiveTraineeIds[i]);
                if (tr == null) continue;
                int uIdCap = tr.Id;
                UnitType ut = tr.TrainingTargetType ?? tr.Type;
                bool activeSlot = activeTr != null && tr.Id == activeTr.Id && tr.State == UnitState.TrainingInside;
                bool waitingInside = !activeSlot && tr.State == UnitState.TrainingInside;
                string dTitle = GameCatalog.GetUnit(ut).Name;
                string dTip = activeSlot
                    ? $"Training now: {dTitle} (tap to cancel & refund 100%)"
                    : (waitingInside
                        ? $"Queued inside #{i + 1}: {dTitle} (tap to cancel & refund 100%)"
                        : $"Walking in #{i + 1}: -> {dTitle} (tap to cancel & refund 100%)");
                var slot = new Button
                {
                    CustomMinimumSize = new Vector2(iconPx + 4, iconPx + 4),
                    FocusMode = Control.FocusModeEnum.None,
                    ClipContents = true,
                    TooltipText = dTip
                };
                slot.SetMeta("compact_chip", true);
                Color border = activeSlot ? new Color(1f, 0.84f, 0.30f, 0.98f) : new Color(0.46f, 0.68f, 0.92f, 0.78f);
                Color bg = activeSlot ? new Color(0.18f, 0.16f, 0.08f, 0.96f) : new Color(0.06f, 0.08f, 0.12f, 0.88f);
                slot.AddThemeStyleboxOverride("normal", MakePanelStyle(bg, border, activeSlot ? 2 : 1, 1, 1));
                slot.AddThemeStyleboxOverride("hover", MakePanelStyle(new Color(0.36f, 0.14f, 0.14f, 0.96f), new Color(1f, 0.42f, 0.36f), 2, 1, 1));
                slot.AddThemeStyleboxOverride("pressed", MakePanelStyle(new Color(0.46f, 0.16f, 0.16f, 0.98f), new Color(1f, 0.56f, 0.46f), 2, 1, 1));
                var tex = SpriteVault.ForUnitPortrait(ut) ?? SpriteVault.ForUnitType(ut);
                if (tex != null)
                {
                    var trImg = new TextureRect
                    {
                        Texture = tex,
                        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                        Modulate = activeSlot ? Colors.White : new Color(0.76f, 0.84f, 0.96f, 0.85f),
                        MouseFilter = Control.MouseFilterEnum.Ignore
                    };
                    trImg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                    trImg.OffsetLeft = 2; trImg.OffsetRight = -2; trImg.OffsetTop = 2; trImg.OffsetBottom = -2;
                    slot.AddChild(trImg);
                }
                AttachHudTooltipInspector(slot, () => (dTitle, dTip, tex));
                slot.Pressed += () =>
                {
                    if (ConsumeSuppressedHudPress(slot)) return;
                    HideHudInfoPopover();
                    OnCancelDojoTrainee?.Invoke(bIdCap, uIdCap);
                };
                row.AddChild(slot);
            }
            if (b.ActiveTraineeIds.Count >= 2)
            {
                string dClrTip = $"Cancel ALL {b.ActiveTraineeIds.Count} evolving trainees (100% refund & release Peasants)";
                var clearAll = new Button
                {
                    Text = "×",
                    CustomMinimumSize = new Vector2(iconPx + 2, iconPx + 4),
                    FocusMode = Control.FocusModeEnum.None,
                    TooltipText = dClrTip
                };
                clearAll.SetMeta("compact_chip", true);
                clearAll.AddThemeFontOverride("font", _fontBold);
                clearAll.AddThemeFontSizeOverride("font_size", 13);
                clearAll.AddThemeColorOverride("font_color", new Color(1f, 0.78f, 0.72f));
                clearAll.AddThemeStyleboxOverride("normal", MakePanelStyle(new Color(0.28f, 0.10f, 0.10f, 0.94f), new Color(0.88f, 0.36f, 0.32f, 0.88f), 1, 1, 1));
                clearAll.AddThemeStyleboxOverride("hover", MakePanelStyle(new Color(0.46f, 0.14f, 0.14f, 0.98f), new Color(1f, 0.50f, 0.42f), 2, 1, 1));
                var snapshotIds = b.ActiveTraineeIds.ToArray();
                AttachHudTooltipInspector(clearAll, () => ("Clear Dojo Queue", dClrTip, SpriteVault.IconCmdLeave));
                clearAll.Pressed += () =>
                {
                    if (ConsumeSuppressedHudPress(clearAll)) return;
                    HideHudInfoPopover();
                    for (int k = snapshotIds.Length - 1; k >= 0; k--)
                        OnCancelDojoTrainee?.Invoke(bIdCap, snapshotIds[k]);
                };
                row.AddChild(clearAll);
            }
        }

        private void RefreshBuildingProgressBar(BuildingEntity b)
        {
            if (_buildingProgRow == null) return;
            bool prevProgVis = _buildingProgRow.Visible;
            RefreshBuildingProgressBarCore(b);
            if (_buildingProgRow.Visible != prevProgVis) AutoFitContextDockHeight();
        }

        private void RefreshBuildingProgressBarCore(BuildingEntity b)
        {
            if (_world == null) { _buildingProgRow.Visible = false; return; }
            if (b.Faction != LocalFaction)
            {
                if (_bldgQueueIconRow != null) _bldgQueueIconRow.Visible = false;
                if (!b.IsConstructed)
                {
                    bool vis = false;
                    for (int dy = 0; dy < b.HeightTiles && !vis; dy++)
                        for (int dx = 0; dx < b.WidthTiles && !vis; dx++)
                            if (_world.Map.GetFog(b.TileOrigin.X + dx, b.TileOrigin.Y + dy) == FogState.Visible) vis = true;
                    if (vis)
                    {
                        _buildingProgRow.Visible = true;
                        _buildingProgLbl.Text = b.Spec.IsOrganic ? $"MORPHING {(int)(b.BuildRatio * 100)}%" : $"BUILDING {(int)(b.BuildRatio * 100)}%";
                        _buildingProgBar.Value = b.BuildRatio * 100f;
                        return;
                    }
                }
                _buildingProgRow.Visible = false;
                return;
            }
            if (!b.IsConstructed)
            {
                _buildingProgRow.Visible = true;
                if (_bldgQueueIconRow != null) _bldgQueueIconRow.Visible = false;
                _buildingProgLbl.Text = b.Spec.IsOrganic ? $"MORPHING {(int)(b.BuildRatio * 100)}%" : $"BUILDING {(int)(b.BuildRatio * 100)}%";
                _buildingProgBar.Value = b.BuildRatio * 100f;
                return;
            }
            if (b.Type is BuildingType.Keep or BuildingType.Barracks or BuildingType.Blacksmith or BuildingType.SiegeWorkshop or BuildingType.Stables or BuildingType.DragonRoost or BuildingType.Overhive or BuildingType.SpawningPool or BuildingType.SporeNest or BuildingType.BioSpire or BuildingType.AbyssalDen && b.TrainQueue.Count > 0)
            {
                string qn = b.TrainQueue[0] == UnitType.Ballista ? "BALLISTA" : GameCatalog.GetUnit(b.TrainQueue[0]).Name.ToUpperInvariant();
                _buildingProgRow.Visible = true;
                _buildingProgLbl.Text = $"{qn} {(int)(b.KeepTrainRatio * 100)}% • {b.CurrentTrainTimer:F1}s  [{b.TrainQueue.Count}/{GameCatalog.MaxKeepQueue}]";
                _buildingProgBar.Value = b.KeepTrainRatio * 100f;
                SyncQueueIconStrip(_bldgQueueIconRow, b, 24, ref _lastBldgQueueKey);
                return;
            }
            if (_bldgQueueIconRow != null) _bldgQueueIconRow.Visible = false;
            if (b.PendingTowerUpgrade != TowerUpgradeMode.None)
            {
                string tn = GameCatalog.GetTowerUpgradeName(b.PendingTowerUpgrade).ToUpperInvariant();
                _buildingProgRow.Visible = true;
                string tVerb = b.Spec.IsOrganic ? "MUTATING" : "UPGRADING";
                _buildingProgLbl.Text = $"{tVerb} {tn} {(int)(b.TowerUpgradeRatio * 100)}% • {b.TowerUpgradeTimer:F1}s";
                _buildingProgBar.Value = b.TowerUpgradeRatio * 100f;
                return;
            }
            if (b.ActiveUpgrade != UpgradeKind.None)
            {
                string un = GameCatalog.GetUpgradeShortName(b.ActiveUpgrade, b.Spec.IsOrganic ? RaceId.XenoHive : RaceId.IronCrown).ToUpperInvariant();
                _buildingProgRow.Visible = true;
                string verb = b.Spec.IsOrganic ? "EVOLVING" : "RESEARCHING";
                _buildingProgLbl.Text = $"{verb} {un} {(int)(b.UpgradeRatio * 100)}% • {b.UpgradeTimer:F1}s";
                _buildingProgBar.Value = b.UpgradeRatio * 100f;
                return;
            }
            if (b.ActiveTraineeIds.Count > 0)
            {
                SyncDojoQueueIconStrip(_bldgQueueIconRow, b, 24, ref _lastBldgQueueKey);
                var tr = _world.GetActiveDojoTrainee(b);
                if (tr != null && tr.TrainingTargetType.HasValue)
                {
                    string tn = GameCatalog.GetUnit(tr.TrainingTargetType.Value).Name.ToUpperInvariant();
                    if (tr.State == UnitState.TrainingInside && tr.TrainingTotalTime > 0f)
                    {
                        float pct = 1f - Math.Clamp(tr.TrainingTimer / tr.TrainingTotalTime, 0f, 1f);
                        _buildingProgRow.Visible = true;
                        _buildingProgLbl.Text = $"EVOLVING {tn} {(int)(pct * 100)}% • {tr.TrainingTimer:F1}s  [{b.ActiveTraineeIds.Count}/{GameCatalog.MaxDojoQueue}]";
                        _buildingProgBar.Value = pct * 100f;
                        return;
                    }
                    if (tr.State == UnitState.EnteringTraining)
                    {
                        _buildingProgRow.Visible = true;
                        _buildingProgLbl.Text = $"INCOMING -> {tn} ({tr.Spec.Name})  [{b.ActiveTraineeIds.Count}/{GameCatalog.MaxDojoQueue}]";
                        _buildingProgBar.Value = 0f;
                        return;
                    }
                }
            }
            _buildingProgRow.Visible = false;
        }

        private void ClearActions() { foreach (Node c in _contextActions.GetChildren()) { _contextActions.RemoveChild(c); c.QueueFree(); } }
        private void RefreshRelicSockets(UnitEntity hero)
        {
            _relicSocketRow.Visible = true;
            foreach (Node ch in _relicSocketRow.GetChildren()) { _relicSocketRow.RemoveChild(ch); ch.QueueFree(); }
            bool portRelic = GetViewport().GetVisibleRect().Size.X < 520f;
            bool shortLandRelic = !portRelic && GetViewport().GetVisibleRect().Size.Y < 520f;
            bool isXenoHeroRelic = hero.Spec.IsXeno || (_world != null && _world.GetFaction(hero.Faction).Race == RaceId.XenoHive);
            for (int i = 0; i < GameCatalog.MaxRelicsPerHero; i++)
            {
                bool filled = i < hero.Relics.Count;
                if (!filled)
                {
                    var emptySock = new PanelContainer
                    {
                        CustomMinimumSize = portRelic ? new Vector2(44, 28) : (shortLandRelic ? new Vector2(68, 26) : new Vector2(68, 38)),
                        MouseFilter = Control.MouseFilterEnum.Stop,
                        TooltipText = "Empty Relic Socket — Defeat Neutral Guardians or visit the Wandering Merchant to equip up to 4 Relics per Hero."
                    };
                    var esStyle = MakePanelStyle(
                        isXenoHeroRelic ? new Color(0.065f, 0.045f, 0.105f, 0.90f) : new Color(0.06f, 0.07f, 0.10f, 0.88f),
                        isXenoHeroRelic ? new Color(0.48f, 0.32f, 0.66f, 0.72f) : new Color(0.54f, 0.46f, 0.30f, 0.68f),
                        1, portRelic ? 3 : 5, 2);
                    if (esStyle is StyleBoxFlat esFlat) esFlat.SetCornerRadiusAll(5);
                    emptySock.AddThemeStyleboxOverride("panel", esStyle);
                    var eLbl = new Label { Text = portRelic ? "—" : "EMPTY", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
                    eLbl.AddThemeFontOverride("font", _fontBold); eLbl.AddThemeFontSizeOverride("font_size", portRelic ? 10 : 11); eLbl.AddThemeColorOverride("font_color", isXenoHeroRelic ? new Color(0.60f, 0.54f, 0.72f) : new Color(0.52f, 0.52f, 0.58f));
                    emptySock.AddChild(eLbl);
                    AttachHudTooltipInspector(emptySock, () => ("Empty Relic Socket", emptySock.TooltipText, SpriteVault.IconRelicCrown));
                    _relicSocketRow.AddChild(emptySock);
                    continue;
                }
                int slotIdx = i;
                var rk = hero.Relics[i];
                bool ownedHero = hero.Faction == LocalFaction;
                string badgeTxt = FormatRelicShort(rk);
                string rName = GameCatalog.GetRelicName(rk);
                string tipText = ownedHero
                    ? $"{rName}\n{GameCatalog.GetRelicBonusSummary(rk)}\n1x Tap/Click: Inspect • 2x Tap/Click: Pass to allied Hero (or Drop)"
                    : $"{rName}\n{GameCatalog.GetRelicBonusSummary(rk)}\nEnemy Relic (inspect only)";
                Texture2D? rIcon = SpriteVault.ForRelic(rk);
                var sockBtn = MakeButton(badgeTxt, isXenoHeroRelic ? new Color(0.38f, 0.22f, 0.54f) : new Color(0.48f, 0.34f, 0.14f), portRelic ? 44 : 40, portRelic ? 10 : 11, rIcon, portRelic ? 18 : 22);
                sockBtn.CustomMinimumSize = portRelic ? new Vector2(64, 44) : new Vector2(96, 40);
                sockBtn.TooltipText = tipText;
                AttachHudTooltipInspector(sockBtn, () => (rName, tipText, rIcon));
                sockBtn.Pressed += () =>
                {
                    if (ConsumeSuppressedHudPress(sockBtn)) return;
                    HideHudInfoPopover();
                    if (_world == null) return;
                    if (!ownedHero)
                    {
                        ShowToast($"Enemy Relic: {rName} ({GameCatalog.GetRelicBonusSummary(rk)})", new Color(1f, 0.72f, 0.44f));
                        return;
                    }
                    double nowSec = Time.GetTicksMsec() * 0.001;
                    bool confirmed = _pendingRelicDropHeroId == hero.Id && _pendingRelicDropSlot == slotIdx && nowSec <= _pendingRelicDropUntilSec;
                    UnitEntity? allyTarget = null;
                    float bestD = float.MaxValue;
                    var allies = _world.GetActiveHeroes(hero.Faction);
                    for (int ai = 0; ai < allies.Count; ai++)
                    {
                        var a = allies[ai];
                        if (a.Id == hero.Id || a.Relics.Count >= GameCatalog.MaxRelicsPerHero) continue;
                        float d = Vec2.DistanceSquared(hero.Position, a.Position);
                        if (d < bestD) { bestD = d; allyTarget = a; }
                    }
                    if (!confirmed)
                    {
                        _pendingRelicDropHeroId = hero.Id;
                        _pendingRelicDropSlot = slotIdx;
                        _pendingRelicDropUntilSec = nowSec + 4.0;
                        string actVerb = allyTarget != null ? $"Tap again to pass -> {allyTarget.Name}" : "Tap again to DROP on ground";
                        ShowToast($"{GameCatalog.GetRelicName(rk)} ({GameCatalog.GetRelicBonusSummary(rk)}) — {actVerb}", new Color(1f, 0.86f, 0.36f));
                        return;
                    }
                    _pendingRelicDropHeroId = -1;
                    _pendingRelicDropSlot = -1;
                    if (allyTarget != null) OnTransferHeroRelic?.Invoke(hero.Id, slotIdx, allyTarget.Id);
                    else OnDropHeroRelic?.Invoke(hero.Id, slotIdx);
                };
                _relicSocketRow.AddChild(sockBtn);
            }
        }

        private static string FormatRelicShort(RelicKind kind) => kind switch
        {
            RelicKind.VampiricFang => "FANG",
            RelicKind.BannerOfHaste => "HASTE",
            RelicKind.AegisShard => "AEGIS",
            RelicKind.FrostbiteOrb => "FROST",
            RelicKind.CrownOfValor => "CROWN",
            RelicKind.ChaliceOfRenewal => "CHALICE",
            RelicKind.TomeOfStrength => "STR",
            RelicKind.TomeOfWisdom => "WIS",
            RelicKind.TomeOfFortitude => "FORT",
            RelicKind.BootsOfSwiftness => "BOOTS",
            RelicKind.CloakOfShadows => "CLOAK",
            RelicKind.RunebladeOfDawn => "BLADE",
            RelicKind.VoidSymbioteCore => "VOID",
            RelicKind.CrystalOfMana => "MANA",
            RelicKind.HornOfTheAncients => "HORN",
            RelicKind.ScrollOfProtection => "WARD",
            _ => "ITEM"
        };

        private void AddActionBtn(string text, Color tint, Action onPress, Texture2D? icon = null)
        {
            bool large = IsLargeTouchActionMode;
            var btn = MakeButton(text, tint, large ? 52 : 46, large ? 14 : 12, icon, large ? 24 : 20);
            btn.Pressed += onPress;
            _contextActions.AddChild(btn);
        }

        private PanelContainer MakeStatWell(Texture2D? icon, string initText, Color textColor, out Label label, out TextureRect? iconRect, int minTextWidth = 36)
        {
            var well = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            well.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.05f, 0.06f, 0.09f, 0.90f), new Color(0.68f, 0.54f, 0.28f, 0.78f), 1, 7, 3));
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            row.AddThemeConstantOverride("separation", 5);
            iconRect = null;
            if (icon != null)
            {
                iconRect = new TextureRect
                {
                    Texture = icon,
                    CustomMinimumSize = new Vector2(24, 24),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                row.AddChild(iconRect);
            }
            label = new Label { Text = initText, VerticalAlignment = VerticalAlignment.Center, CustomMinimumSize = new Vector2(minTextWidth, 0) };
            label.AddThemeFontOverride("font", _fontBold);
            label.AddThemeFontSizeOverride("font_size", 15);
            label.AddThemeColorOverride("font_color", textColor);
            row.AddChild(label);
            well.AddChild(row);
            return well;
        }

        private void BuildHudLayer()
        {
            _hudLayer = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            _hudLayer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _root.AddChild(_hudLayer);

            _topBar = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
            _topBar.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(new Color(0.94f, 0.92f, 0.96f, 0.98f), 22, 10, 7));
            _topBar.AnchorLeft = 0; _topBar.AnchorRight = 1; _topBar.AnchorTop = 0; _topBar.AnchorBottom = 0;
            _topBar.OffsetLeft = 8; _topBar.OffsetRight = -222; _topBar.OffsetTop = 6; _topBar.OffsetBottom = 64;
            _hudLayer.AddChild(_topBar);

            var topRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; topRow.AddThemeConstantOverride("separation", 2); _topBar.AddChild(topRow);
            _timberWell = MakeStatWell(SpriteVault.IconTimber, "220", new Color(0.62f, 0.95f, 0.52f), out _resTimber, out _timberWellIcon, 44);
            ApplyTabularFont(_resTimber);
            _timberWell.MouseFilter = Control.MouseFilterEnum.Stop;
            AttachHudTooltipInspector(_timberWell, () => (_world?.GetFaction(LocalFaction).Race == RaceId.XenoHive ? "Biomass (Timber)" : "Timber", string.IsNullOrEmpty(_timberWell.TooltipText) ? "Harvested from forests for structures, Siege & units." : _timberWell.TooltipText, _timberWellIcon?.Texture));
            topRow.AddChild(_timberWell);
            _oreWell = MakeStatWell(SpriteVault.IconOre, "240", new Color(1f, 0.86f, 0.36f), out _resOre, out _oreWellIcon, 44);
            ApplyTabularFont(_resOre);
            _oreWell.MouseFilter = Control.MouseFilterEnum.Stop;
            AttachHudTooltipInspector(_oreWell, () => (_world?.GetFaction(LocalFaction).Race == RaceId.XenoHive ? "Minerals (Ore)" : "Ore", string.IsNullOrEmpty(_oreWell.TooltipText) ? "Mined from ore veins for armies, upgrades, Officers & Heroes." : _oreWell.TooltipText, _oreWellIcon?.Texture));
            topRow.AddChild(_oreWell);
            _popWell = MakeStatWell(SpriteVault.IconPop, "8/11 (+3)", new Color(0.90f, 0.94f, 1f), out _resPop, out _popWellIcon, 90);
            ApplyTabularFont(_resPop);
            _popWell.MouseFilter = Control.MouseFilterEnum.Stop;
            AttachHudTooltipInspector(_popWell, () => (_world?.GetFaction(LocalFaction).Race == RaceId.XenoHive ? "Brood Supply" : "Population Supply", string.IsNullOrEmpty(_popWell.TooltipText) ? "Current Army / Supply Cap (+Free Slots). Build Hovels or Brood Pits to expand." : _popWell.TooltipText, _popWellIcon?.Texture));
            topRow.AddChild(_popWell);
            _dayNightWell = MakeStatWell(SpriteVault.IconSun, "DAY • CLEAR", new Color(1f, 0.90f, 0.50f), out _dayNightLbl, out _dayNightIcon, 82);
            topRow.AddChild(_dayNightWell);
            _timerWell = MakeStatWell(null, "00:00", new Color(0.86f, 0.86f, 0.92f), out _timerLabel, out _, 46);
            topRow.AddChild(_timerWell);
            ApplyTabularFont(_timerLabel);
            topRow.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });

            _pauseBtn = MakeButton("||", new Color(0.42f, 0.48f, 0.62f), 44, 13);
            _pauseBtn.CustomMinimumSize = new Vector2(36, 44);
            _pauseBtn.TooltipText = "Pause / Resume match";
            _pauseBtn.Pressed += () =>
            {
                if (_world == null) return;
                OnSetSimSpeed?.Invoke(_world.SimSpeed <= 0.01f ? _lastNonPauseSpeed : 0f);
            };
            topRow.AddChild(_pauseBtn);

            _cycleSpeedBtn = MakeButton("1×", new Color(0.34f, 0.44f, 0.58f), 44, 12);
            _cycleSpeedBtn.CustomMinimumSize = new Vector2(36, 44);
            _cycleSpeedBtn.TooltipText = "Cycle game speed (1× -> 1.5× -> 0.35×)";
            _cycleSpeedBtn.Pressed += () =>
            {
                float cur = _lastNonPauseSpeed;
                float next = cur < 0.6f ? 1.0f : (cur > 1.25f ? 0.35f : 1.5f);
                _lastNonPauseSpeed = next;
                OnSetSimSpeed?.Invoke(next);
            };
            topRow.AddChild(_cycleSpeedBtn);

            var campBtn = MakeButton("CAMP", new Color(0.24f, 0.46f, 0.72f), 44, 11);
            campBtn.CustomMinimumSize = new Vector2(44, 44);
            campBtn.TooltipText = "Snap camera to your Keep / Overhive [H]";
            _campTopBtn = campBtn;
            campBtn.Pressed += () => OnSnapCamp?.Invoke(); topRow.AddChild(campBtn);
            _cmdBtn = MakeButton("CMDR", new Color(0.76f, 0.56f, 0.16f), 44, 11); _cmdBtn.Visible = false;
            _cmdBtn.CustomMinimumSize = new Vector2(44, 44);
            _cmdBtn.TooltipText = "Select your Commander";
            _cmdBtn.Pressed += () => OnSnapCommander?.Invoke(); topRow.AddChild(_cmdBtn);
            for (int ci = 0; ci < _coBtns.Length; ci++)
            {
                int idx = ci;
                var cb = MakeButton($"C{ci + 1}", WorldRenderer.SquadColors[ci % WorldRenderer.SquadColors.Length], 44, 12);
                cb.CustomMinimumSize = new Vector2(30, 44);
                cb.TooltipText = $"Select Company {ci + 1}";
                cb.Visible = ci < 2;
                cb.Pressed += () => OnSnapSquad?.Invoke(idx);
                _coBtns[ci] = cb;
                topRow.AddChild(cb);
            }
            _zonesBtn = MakeButton("ZONE", new Color(0.36f, 0.40f, 0.50f), 44, 11);
            _zonesBtn.CustomMinimumSize = new Vector2(44, 44);
            _zonesBtn.TooltipText = "Toggle tactical Company guard/hunt zone overlays on the map";
            _zonesBtn.Pressed += () => OnToggleZones?.Invoke(); topRow.AddChild(_zonesBtn);
            _alertBtn = MakeButton("ALERT", new Color(0.84f, 0.24f, 0.22f), 44, 11); _alertBtn.Visible = false;
            _alertBtn.CustomMinimumSize = new Vector2(40, 44);
            _alertBtn.TooltipText = "Jump to latest Alert";
            _alertBtn.Pressed += () => OnSnapAlert?.Invoke(); topRow.AddChild(_alertBtn);
            _idleBtn = MakeButton("IDLE ×0", new Color(0.82f, 0.54f, 0.12f), 44, 11, SpriteVault.UnitPeasant ?? SpriteVault.IconTimber, 18);
            _idleBtn.Visible = false;
            _idleBtn.CustomMinimumSize = new Vector2(88, 44);
            _idleBtn.TooltipText = "Lazy Peasants/Drones — Click or press [.] to cycle idle workers";
            _idleBtn.Pressed += () => OnCycleIdleWorker?.Invoke();
            var icCenter = _idleBtn.GetChildCount() > 0 ? _idleBtn.GetChild(0) : null;
            if (icCenter != null && icCenter.GetChildCount() > 0)
            {
                var icRow = icCenter.GetChild(0);
                if (icRow.GetChildCount() > 0) _idleBtnIcon = icRow.GetChild(0) as TextureRect;
                _idleBtnLabel = icRow.GetNodeOrNull<Label>("BtnLabel");
            }
            topRow.AddChild(_idleBtn);
            _lassoBtn = MakeButton("BOX", new Color(0.24f, 0.48f, 0.62f), 44, 11);
            _lassoBtn.CustomMinimumSize = new Vector2(40, 44);
            _lassoBtn.TooltipText = "Box-Select Units (also: Hold & Drag on touch, or Left-Drag / Shift+Drag on mouse)";
            _lassoBtn.Pressed += () => OnToggleLassoMode?.Invoke(true);
            topRow.AddChild(_lassoBtn);
            _manualBtn = MakeButton("?", new Color(0.42f, 0.28f, 0.66f), 44, 15);
            _manualBtn.CustomMinimumSize = new Vector2(36, 44);
            _manualBtn.TooltipText = "Field Manual, Tech Trees & Bestiary";
            _manualBtn.Pressed += () => ShowLoreCodex(0);
            topRow.AddChild(_manualBtn);
            var menuBtn = MakeButton("MENU", new Color(0.62f, 0.30f, 0.28f), 44, 11);
            menuBtn.CustomMinimumSize = new Vector2(48, 44);
            menuBtn.TooltipText = "Open Pause & Settings menu [Esc / Pause]";
            _menuTopBtn = menuBtn;
            menuBtn.Pressed += () => OnTogglePauseMenu?.Invoke(); topRow.AddChild(menuBtn);

            _heroStrip = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            _heroStrip.AddThemeConstantOverride("separation", 4);
            _heroStrip.Position = new Vector2(10, 72);
            _hudLayer.AddChild(_heroStrip);

            _minimapFrame = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
            _minimapFrame.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(new Color(0.96f, 0.94f, 0.92f, 0.99f), 34, 12, 12));
            _minimapFrame.AnchorLeft = 1; _minimapFrame.AnchorRight = 1; _minimapFrame.AnchorTop = 0; _minimapFrame.AnchorBottom = 0;
            _minimapFrame.OffsetLeft = -216; _minimapFrame.OffsetRight = -8; _minimapFrame.OffsetTop = 6; _minimapFrame.OffsetBottom = 158;
            _hudLayer.AddChild(_minimapFrame);

            _minimap = new MinimapControl { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            _minimap.OnJumpWorld += pos => OnMinimapJump?.Invoke(pos);
            _minimap.OnConsumeTacticalOrder = pos => OnMinimapConsumeTacticalOrder?.Invoke(pos) == true;
            _minimap.OnOrderWorld += pos => OnMinimapOrder?.Invoke(pos);
            _minimapFrame.AddChild(_minimap);

            // Sleek 4-slot Touch+Desktop Army Pin strip tucked cleanly beneath the Minimap
            _pinStrip = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Stop };
            _pinStrip.AddThemeConstantOverride("separation", 4);
            _pinStrip.AnchorLeft = 1; _pinStrip.AnchorRight = 1; _pinStrip.AnchorTop = 0; _pinStrip.AnchorBottom = 0;
            _pinStrip.OffsetLeft = -212; _pinStrip.OffsetRight = -8; _pinStrip.OffsetTop = 166; _pinStrip.OffsetBottom = 210;
            for (int pi = 0; pi < 4; pi++)
            {
                int slotIdx = pi;
                var pinBtn = MakeButton($"{pi + 1}", new Color(0.20f, 0.24f, 0.34f), 44, 11);
                pinBtn.CustomMinimumSize = new Vector2(48, 44);
                pinBtn.TooltipText = $"Army Pin {pi + 1} (Tap: Select • Double-tap: Center • Hold / Right-click / Shift+{pi + 1}: Add/Bind • Ctrl+{pi + 1}: Rebind)";
                pinBtn.ButtonDown += () => { _pinHoldIdx = slotIdx; _pinHoldElapsed = 0f; _pinHoldFired = false; };
                pinBtn.ButtonUp += () => { if (_pinHoldIdx == slotIdx) _pinHoldIdx = -1; };
                pinBtn.Pressed += () =>
                {
                    if (_pinHoldFired) { _pinHoldFired = false; return; }
                    OnTapControlGroupPin?.Invoke(slotIdx, Godot.Input.IsKeyPressed(Key.Shift));
                };
                pinBtn.GuiInput += ev =>
                {
                    if (ev is InputEventMouseButton rmb && rmb.Pressed && rmb.ButtonIndex == MouseButton.Right)
                    { _pinHoldIdx = -1; OnTapControlGroupPin?.Invoke(slotIdx, true); pinBtn.AcceptEvent(); }
                };
                _pinBtns[pi] = pinBtn;
                _pinStrip.AddChild(pinBtn);
            }
            _armyBtn = MakeButton("ARMY ×0", new Color(0.82f, 0.38f, 0.28f), 44, 11, SpriteVault.IconCmdAttack, 18);
            _armyBtn.Visible = false;
            _armyBtn.AnchorLeft = 1; _armyBtn.AnchorRight = 1; _armyBtn.AnchorTop = 0; _armyBtn.AnchorBottom = 0;
            _armyBtn.OffsetLeft = -124; _armyBtn.OffsetRight = -8; _armyBtn.OffsetTop = 216; _armyBtn.OffsetBottom = 260;
            _armyBtn.TooltipText = "Left-click: Select All Combat Units [F6] • Right-click: Cycle Idle Army [,]";
            _armyBtn.Pressed += () => OnSelectAllArmy?.Invoke();
            _armyBtn.GuiInput += ev =>
            {
                if (ev is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Right)
                {
                    OnCycleIdleArmy?.Invoke();
                    _armyBtn.AcceptEvent();
                }
            };
            if (_armyBtn.GetChildCount() > 0 && _armyBtn.GetChild(0).GetChildCount() > 0)
                _armyBtnLbl = _armyBtn.GetChild(0).GetChild(0).GetNodeOrNull<Label>("BtnLabel");
            _hudLayer.AddChild(_armyBtn);
            _hudLayer.AddChild(_pinStrip);

            _bannerPanel = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _bannerPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.94f), new Color(0.96f, 0.80f, 0.34f, 0.88f), 1, 10, 4));
            _bannerPanel.AnchorLeft = 0.5f; _bannerPanel.AnchorRight = 0.5f; _bannerPanel.AnchorTop = 0; _bannerPanel.AnchorBottom = 0;
            _bannerPanel.OffsetLeft = -215; _bannerPanel.OffsetRight = 215; _bannerPanel.OffsetTop = 80; _bannerPanel.OffsetBottom = 118;
            var bRow = new HBoxContainer(); bRow.AddThemeConstantOverride("separation", 8);
            _modeBanner = MakeStatLabel("", new Color(1f, 0.92f, 0.56f)); _modeBanner.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; _modeBanner.ClipText = true;
            var cBtn = MakeButton("CANCEL", new Color(0.84f, 0.40f, 0.38f), 32, 11);
            cBtn.CustomMinimumSize = new Vector2(82, 44);
            _bannerCancelBtn = cBtn;
            cBtn.Pressed += () => OnCancelModes?.Invoke();
            bRow.AddChild(_modeBanner); bRow.AddChild(cBtn); _bannerPanel.AddChild(bRow); _hudLayer.AddChild(_bannerPanel);

            // Top-center non-blocking Event Toast Lane (parented to _root so Medal & Armory toasts remain visible above modals & Title Screen!)
            _toastLane = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            _toastLane.AddThemeConstantOverride("separation", 4);
            _toastLane.AnchorLeft = 0.5f; _toastLane.AnchorRight = 0.5f; _toastLane.AnchorTop = 0; _toastLane.AnchorBottom = 0;
            _toastLane.OffsetLeft = -230; _toastLane.OffsetRight = 230; _toastLane.OffsetTop = 72; _toastLane.OffsetBottom = 190;
            _root.AddChild(_toastLane);

            // Compact interactive top-center Campaign / Survival Objective Pill (click to pan to Side Quest / Objective!)
            _missionPill = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _missionPill.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.90f), new Color(0.88f, 0.72f, 0.32f, 0.78f), 1, 10, 2));
            _missionPill.AnchorLeft = 0.5f; _missionPill.AnchorRight = 0.5f; _missionPill.AnchorTop = 0; _missionPill.AnchorBottom = 0;
            _missionPill.OffsetLeft = -240; _missionPill.OffsetRight = 240; _missionPill.OffsetTop = 66; _missionPill.OffsetBottom = 88;
            _missionPill.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
            AttachHudTooltipInspector(_missionPill, () => ("Active Objective", string.IsNullOrEmpty(_missionPill.TooltipText) ? (_missionPillLbl?.Text ?? "Tap to pan camera to the active objective or Side Quest.") : _missionPill.TooltipText, SpriteVault.IconRelicCrown));
            _missionPill.GuiInput += ev =>
            {
                if (ev is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
                {
                    HideHudInfoPopover();
                    OnClickMissionPill?.Invoke();
                    _missionPill.AcceptEvent();
                }
                else if (ev is InputEventScreenTouch st && !st.Pressed)
                {
                    if (ConsumeSuppressedHudPress(_missionPill)) return;
                    HideHudInfoPopover();
                    OnClickMissionPill?.Invoke();
                    _missionPill.AcceptEvent();
                }
            };
            var pillRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            pillRow.AddThemeConstantOverride("separation", 6);
            _missionPillLbl = new Label
            {
                Text = "",
                HorizontalAlignment = HorizontalAlignment.Center,
                ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            _missionPillLbl.AddThemeFontOverride("font", _fontBold);
            _missionPillLbl.AddThemeFontSizeOverride("font_size", 11);
            _missionPillLbl.AddThemeColorOverride("font_color", new Color(0.98f, 0.90f, 0.48f));
            _callWaveBtn = MakeButton("NEXT WAVE +50", new Color(0.76f, 0.36f, 0.18f), 34, 11);
            _callWaveBtn.CustomMinimumSize = new Vector2(104, 34);
            _callWaveBtn.Visible = false;
            _callWaveBtn.TooltipText = "Call the next Survival wave immediately for +50 Bonus Ore!";
            AttachHudTooltipInspector(_callWaveBtn, () => _world != null
                ? ($"Call Wave {_world.SurvivalWave + 1}", $"Call Wave {_world.SurvivalWave + 1} ({_world.GetNextSurvivalWaveTheme()}) immediately for +50 Bonus Ore!", SpriteVault.IconOre)
                : ("Call Next Wave", "Call the next Survival wave immediately for +50 Bonus Ore!", SpriteVault.IconOre));
            _callWaveBtn.Pressed += () =>
            {
                if (ConsumeSuppressedHudPress(_callWaveBtn)) return;
                HideHudInfoPopover();
                OnCallSurvivalWaveEarly?.Invoke();
            };
            pillRow.AddChild(_missionPillLbl);
            pillRow.AddChild(_callWaveBtn);
            _missionPill.AddChild(pillRow);
            _hudLayer.AddChild(_missionPill);

            // Slim Boss / Ward Shield bar tucked neatly under _missionPill when active
            _bossWardBar = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            _bossWardBar.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.05f, 0.06f, 0.12f, 0.90f), new Color(0.42f, 0.78f, 1.0f, 0.78f), 1, 8, 1));
            _bossWardBar.AnchorLeft = 0.5f; _bossWardBar.AnchorRight = 0.5f; _bossWardBar.AnchorTop = 0; _bossWardBar.AnchorBottom = 0;
            _bossWardBar.OffsetLeft = -200; _bossWardBar.OffsetRight = 200; _bossWardBar.OffsetTop = 91; _bossWardBar.OffsetBottom = 113;
            var bwOverlay = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            _bossWardFill = new ColorRect { Color = new Color(0.24f, 0.72f, 0.98f, 0.55f), MouseFilter = Control.MouseFilterEnum.Ignore };
            _bossWardFill.AnchorLeft = 0f; _bossWardFill.AnchorTop = 0f; _bossWardFill.AnchorBottom = 1f; _bossWardFill.AnchorRight = 1f;
            var bwShine = new ColorRect { Color = new Color(1f, 1f, 1f, 0.28f), MouseFilter = Control.MouseFilterEnum.Ignore };
            bwShine.AnchorLeft = 0f; bwShine.AnchorRight = 1f; bwShine.AnchorTop = 0f; bwShine.AnchorBottom = 0f;
            bwShine.OffsetTop = 0f; bwShine.OffsetBottom = 2f;
            _bossWardFill.AddChild(bwShine);
            bwOverlay.AddChild(_bossWardFill);
            _bossWardLbl = new Label
            {
                Text = "",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                ClipText = true,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            _bossWardLbl.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _bossWardLbl.AddThemeFontOverride("font", _fontBold);
            _bossWardLbl.AddThemeFontSizeOverride("font_size", 10);
            _bossWardLbl.AddThemeColorOverride("font_color", new Color(0.96f, 0.98f, 1.0f));
            bwOverlay.AddChild(_bossWardLbl);
            _bossWardBar.AddChild(bwOverlay);
            _hudLayer.AddChild(_bossWardBar);

            // Live Drag-Box Lasso visual marquee
            _lassoVisual = new ColorRect { Visible = false, Color = new Color(0.32f, 0.96f, 0.56f, 0.18f), MouseFilter = Control.MouseFilterEnum.Ignore, ZAsRelative = false, ZIndex = 190 };
            _lassoBorder = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore };
            _lassoBorder.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _lassoBorder.AddThemeStyleboxOverride("panel", MakePanelStyle(Colors.Transparent, new Color(0.42f, 1f, 0.62f, 0.92f), 2, 0, 0));
            _lassoVisual.AddChild(_lassoBorder);
            _lassoBadge = new Label { Text = "BOX SELECT", Position = new Vector2(6, 5), MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
            _lassoBadge.AddThemeFontOverride("font", _fontBold);
            _lassoBadge.AddThemeFontSizeOverride("font_size", 11);
            _lassoBadge.AddThemeColorOverride("font_color", new Color(0.84f, 1f, 0.90f, 0.98f));
            _lassoBadge.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.90f));
            _lassoBadge.AddThemeConstantOverride("shadow_offset_y", 1);
            _lassoBadge.AddThemeStyleboxOverride("normal", MakePanelStyle(new Color(0.03f, 0.14f, 0.08f, 0.86f), new Color(0.42f, 1f, 0.62f, 0.72f), 1, 4, 2));
            _lassoVisual.AddChild(_lassoBadge);
            SyncLassoColorblindVisuals();
            _hudLayer.AddChild(_lassoVisual);

            // Radial Thumb Command Wheel (opens on Long-Press)
            _longPressRing = new LongPressChargeOverlay { Visible = false, HintFont = _fontBold };
            _hudLayer.AddChild(_longPressRing);
            _edgeAlerts = new EdgeAlertOverlay { Visible = false, HintFont = _fontBold };
            _hudLayer.AddChild(_edgeAlerts);
            _siegeVignette = new SiegeVignetteOverlay { Visible = false };
            _hudLayer.AddChild(_siegeVignette);
            _radialOverlay = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop, ZAsRelative = false, ZIndex = 200 };
            _radialOverlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var rDismiss = new Button { Flat = true, FocusMode = Control.FocusModeEnum.None, Modulate = new Color(1, 1, 1, 0) };
            rDismiss.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            rDismiss.Pressed += HideRadialWheel;
            _radialOverlay.AddChild(rDismiss);
            _radialMenuHost = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            _radialOverlay.AddChild(_radialMenuHost);
            var rCompass = new RadialCompassBackdrop { Position = new Vector2(-128, -128), Size = new Vector2(256, 256) };
            _radialCompass = rCompass;
            _radialMenuHost.AddChild(rCompass);
            // 7-wedge outer context ring (51.4° spacing) + center Skill/Burrow button
            (string cmd, string lbl, Color col, Vector2 off, string tip)[] rItems =
            {
                ("amove",  "A-MOVE", new Color(0.92f, 0.40f, 0.30f), new Vector2(-38, -122), "Attack-Move selected troops toward this point [V]"),
                ("move",   "MOVE",   new Color(0.28f, 0.82f, 0.66f), new Vector2(43, -85),   "Move selected troops to this point [M]"),
                ("patrol", "PATROL", new Color(0.32f, 0.74f, 0.94f), new Vector2(63, -2),    "Patrol selected troops between here and current position [L]"),
                ("gather", "GATHER", new Color(0.42f, 0.84f, 0.50f), new Vector2(7, 64),     "Order nearby idle/selected workers or squad to gather here"),
                ("hold",   "HOLD",   new Color(0.46f, 0.62f, 0.86f), new Vector2(-83, 64),   "Hold position and defend this area [F8]"),
                ("stop",   "STOP",   new Color(0.70f, 0.42f, 0.40f), new Vector2(-139, -2),  "Cancel current orders and halt selected troops [Backspace]"),
                ("rally",  "RALLY",  new Color(0.92f, 0.72f, 0.28f), new Vector2(-119, -85), "Set building rally point to this location [R]"),
                ("skill",  "SKILL",  new Color(0.66f, 0.42f, 0.96f), new Vector2(-38, -24),  "Cast selected unit or Hero active ability / burrow")
            };
            foreach (var (cmd, lbl, col, off, tip) in rItems)
            {
                var rb = MakeButton(lbl, col, 48, 11);
                rb.CustomMinimumSize = new Vector2(76, 48);
                rb.Position = off;
                rb.TooltipText = tip;
                _radialButtons.Add((cmd, rb, col));
                string capCmd = cmd;
                rb.Pressed += () => { Vector2 wp = _radialWorldPos; HideRadialWheel(); OnRadialCommand?.Invoke(capCmd, wp); };
                if (cmd == "skill") _radialSkillBtn = rb;
                else if (cmd == "hold") _radialHoldBtn = rb;
                else if (cmd == "amove") _radialAmoveBtn = rb;
                else if (cmd == "move") _radialMoveBtn = rb;
                else if (cmd == "patrol") _radialPatrolBtn = rb;
                else if (cmd == "stop") _radialStopBtn = rb;
                _radialMenuHost.AddChild(rb);
            }
            // Compact floating Quick-Action Popup (opens right next to long-pressed Unit or Tower!)
            _quickUnitPopup = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _quickUnitPopup.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.045f, 0.055f, 0.095f, 0.96f), new Color(0.95f, 0.78f, 0.30f, 0.94f), 2, 8, 6));
            var qpV = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
            qpV.AddThemeConstantOverride("separation", 5);
            _quickUnitTitle = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, MouseFilter = Control.MouseFilterEnum.Ignore };
            _quickUnitTitle.AddThemeFontOverride("font", _fontTitle);
            _quickUnitTitle.AddThemeFontSizeOverride("font_size", 11);
            _quickUnitTitle.AddThemeColorOverride("font_color", new Color(0.98f, 0.86f, 0.42f));
            qpV.AddChild(_quickUnitTitle);
            _quickUnitRule = new ColorRect
            {
                Color = new Color(0.95f, 0.78f, 0.30f, 0.38f),
                CustomMinimumSize = new Vector2(0, 1),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            qpV.AddChild(_quickUnitRule);
            _quickUnitGrid = new GridContainer { Columns = 3, MouseFilter = Control.MouseFilterEnum.Ignore };
            _quickUnitGrid.AddThemeConstantOverride("h_separation", 4);
            _quickUnitGrid.AddThemeConstantOverride("v_separation", 4);
            qpV.AddChild(_quickUnitGrid);
            _quickUnitPopup.AddChild(qpV);
            _radialOverlay.AddChild(_quickUnitPopup);
            _hudLayer.AddChild(_radialOverlay);

            // Bottom-Left Command Drawer (ornate carved stone & gold 9-slice frame)
            _drawerPanel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop, GrowVertical = Control.GrowDirection.Begin };
            _drawerPanel.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(new Color(0.86f, 0.84f, 0.88f, 0.98f), 44, 12, 9));
            _drawerPanel.AnchorLeft = 0; _drawerPanel.AnchorRight = 0; _drawerPanel.AnchorTop = 1; _drawerPanel.AnchorBottom = 1;
            _drawerPanel.OffsetLeft = 8; _drawerPanel.OffsetRight = 480; _drawerPanel.OffsetTop = -238; _drawerPanel.OffsetBottom = -8;
            _hudLayer.AddChild(_drawerPanel);

            // Dedicated HUD Macro Menu toggle (Build / Train / Elite / Tech / Duty)
            _drawerToggleBtn = MakeButton("HUD +", new Color(0.86f, 0.64f, 0.24f), 48, 13);
            _drawerToggleBtn.Visible = true;
            _drawerToggleBtn.AnchorLeft = 0; _drawerToggleBtn.AnchorRight = 0; _drawerToggleBtn.AnchorTop = 1; _drawerToggleBtn.AnchorBottom = 1;
            _drawerToggleBtn.OffsetLeft = 10; _drawerToggleBtn.OffsetRight = 116; _drawerToggleBtn.OffsetTop = -64; _drawerToggleBtn.OffsetBottom = -10;
            _drawerToggleBtn.TooltipText = "Show / Hide Build, Train, Elite, Tech & Duty HUD menu";
            AttachHudTooltipInspector(_drawerToggleBtn, () => ("HUD Menu", "Show or hide Build, Train, Elite, Tech & Duty tabs.", SpriteVault.IconDutyBuild));
            _drawerToggleBtn.Pressed += () =>
            {
                ResetHudTooltipState();
                bool phoneMode = _compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || GetViewport().GetVisibleRect().Size.X < 1040f;
                bool drawerShowing = _drawerPanel.Visible;
                if (drawerShowing)
                {
                    _drawerCollapsed = true;
                }
                else
                {
                    _drawerCollapsed = false;
                    _toolsHidden = false;
                    _autoHiddenForPlacement = false;
                    if (phoneMode) _contextCollapsed = true;
                }
                ApplyResponsiveBottomLayout();
            };
            _hudLayer.AddChild(_drawerToggleBtn);

            // Dedicated CMD Unit & Selection Commands toggle (auto-selects army/units if none selected!)
            _toolsToggleBtn = MakeButton("CMD +", new Color(0.28f, 0.48f, 0.72f), 42, 12);
            _toolsToggleBtn.AnchorLeft = 0; _toolsToggleBtn.AnchorRight = 0; _toolsToggleBtn.AnchorTop = 1; _toolsToggleBtn.AnchorBottom = 1;
            _toolsToggleBtn.OffsetLeft = 10; _toolsToggleBtn.OffsetRight = 106; _toolsToggleBtn.OffsetTop = -104; _toolsToggleBtn.OffsetBottom = -62;
            _toolsToggleBtn.TooltipText = "Show / Hide Unit & Selection Commands menu (auto-selects units if none selected)";
            AttachHudTooltipInspector(_toolsToggleBtn, () => ("Command Dock", "Show or hide Unit & Selection Commands. Auto-selects your army if nothing is selected.", SpriteVault.IconCmdAttack));
            _toolsToggleBtn.Pressed += TriggerCmdToggle;
            _hudLayer.AddChild(_toolsToggleBtn);

            // Compact Phone Mode pulsing Lazy-Worker pill (sits cleanly above CMD + when drawer is collapsed)
            _compactIdleBtn = MakeButton("Zzz ×0", new Color(0.96f, 0.70f, 0.16f), 48, 12, SpriteVault.UnitPeasant ?? SpriteVault.IconTimber, 18);
            _compactIdleBtn.Visible = false;
            _compactIdleBtn.AnchorLeft = 0; _compactIdleBtn.AnchorRight = 0; _compactIdleBtn.AnchorTop = 1; _compactIdleBtn.AnchorBottom = 1;
            _compactIdleBtn.OffsetLeft = 10; _compactIdleBtn.OffsetRight = 116; _compactIdleBtn.OffsetTop = -112; _compactIdleBtn.OffsetBottom = -64;
            _compactIdleBtn.TooltipText = "Find lazy Peasant/Drone [.]";
            _compactIdleBtn.Pressed += () => OnCycleIdleWorker?.Invoke();
            if (_compactIdleBtn.GetChildCount() > 0 && _compactIdleBtn.GetChild(0).GetChildCount() > 0)
            {
                var cBox = _compactIdleBtn.GetChild(0).GetChild(0);
                _compactIdleBtnLbl = cBox.GetNodeOrNull<Label>("BtnLabel");
                for (int ci = 0; ci < cBox.GetChildCount(); ci++)
                    if (cBox.GetChild(ci) is TextureRect tr) { _compactIdleBtnIcon = tr; break; }
            }
            _hudLayer.AddChild(_compactIdleBtn);

            // Spectator Top Banner
            _spectatorBanner = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _spectatorBanner.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(new Color(0.92f, 0.94f, 0.98f, 0.98f), 20, 14, 6));
            _spectatorBanner.AnchorLeft = 0.5f; _spectatorBanner.AnchorRight = 0.5f; _spectatorBanner.AnchorTop = 0; _spectatorBanner.AnchorBottom = 0;
            _spectatorBanner.OffsetLeft = -420; _spectatorBanner.OffsetRight = 420; _spectatorBanner.OffsetTop = 72; _spectatorBanner.OffsetBottom = 128;
            var spRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; spRow.AddThemeConstantOverride("separation", 10);
            _spectatorLbl = MakeStatLabel("SPECTATING LAN MATCH", new Color(0.96f, 0.95f, 0.90f));
            _spectatorLbl.AddThemeFontSizeOverride("font_size", 12);
            _spectatorLbl.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var spChat = MakeButton("CHAT", new Color(0.38f, 0.54f, 0.82f), 44, 11);
            spChat.CustomMinimumSize = new Vector2(72, 44);
            spChat.TooltipText = "Toggle LAN Spectator Chat [Enter]";
            spChat.Pressed += ToggleInMatchChatBar;
            spRow.AddChild(_spectatorLbl); spRow.AddChild(spChat);
            _spectatorBanner.AddChild(spRow);
            _hudLayer.AddChild(_spectatorBanner);

            // In-Match LAN Chat Bar (toggle with Enter)
            _inMatchChatBar = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _inMatchChatBar.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.94f), new Color(0.56f, 0.82f, 1f, 0.86f), 2, 10, 6));
            _inMatchChatBar.AnchorLeft = 0.5f; _inMatchChatBar.AnchorRight = 0.5f; _inMatchChatBar.AnchorTop = 0; _inMatchChatBar.AnchorBottom = 0;
            _inMatchChatBar.OffsetLeft = -240; _inMatchChatBar.OffsetRight = 240; _inMatchChatBar.OffsetTop = 134; _inMatchChatBar.OffsetBottom = 192;
            var mcRow = new HBoxContainer(); mcRow.AddThemeConstantOverride("separation", 6);
            _inMatchChatInput = new LineEdit { PlaceholderText = "Send LAN message (Enter)...", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 44) };
            _inMatchChatInput.AddThemeStyleboxOverride("normal", MakePanelStyle(new Color(0.04f, 0.05f, 0.08f), new Color(0.46f, 0.56f, 0.72f), 1, 8, 4));
            _inMatchChatInput.TextSubmitted += txt => { if (!string.IsNullOrWhiteSpace(txt)) OnLanSendChat?.Invoke(txt); _inMatchChatInput.Text = ""; TryCloseInMatchChat(); };
            var mcSend = MakeButton("SEND", new Color(0.28f, 0.54f, 0.84f), 44, 12);
            mcSend.CustomMinimumSize = new Vector2(74, 44);
            mcSend.Pressed += () => { if (!string.IsNullOrWhiteSpace(_inMatchChatInput.Text)) OnLanSendChat?.Invoke(_inMatchChatInput.Text); _inMatchChatInput.Text = ""; TryCloseInMatchChat(); };
            mcRow.AddChild(_inMatchChatInput); mcRow.AddChild(mcSend);
            _inMatchChatBar.AddChild(mcRow);
            _hudLayer.AddChild(_inMatchChatBar);

            // Replay Theater Bottom Bar
            _replayBar = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop, GrowVertical = Control.GrowDirection.Begin, ClipContents = true };
            _replayBar.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(new Color(0.86f, 0.78f, 0.96f, 0.98f), 44, 18, 12));
            _replayBar.AnchorLeft = 0; _replayBar.AnchorRight = 1; _replayBar.AnchorTop = 1; _replayBar.AnchorBottom = 1;
            _replayBar.OffsetLeft = 10; _replayBar.OffsetRight = -10; _replayBar.OffsetTop = -140; _replayBar.OffsetBottom = -8;
            var rpBox = new VBoxContainer(); rpBox.AddThemeConstantOverride("separation", 6);
            var rpInfo = new HBoxContainer(); rpInfo.AddThemeConstantOverride("separation", 12);
            _replayEconLbl = MakeStatLabel("REPLAY THEATER", new Color(0.96f, 0.88f, 0.54f));
            _replayEconLbl.AddThemeFontSizeOverride("font_size", 13);
            _replayEconLbl.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _replayEconLbl.ClipText = true;
            _replayEconLbl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            _replayTimeLbl = MakeStatLabel("00:00 / 00:00", new Color(0.80f, 0.92f, 1f));
            _replayTimeLbl.AddThemeFontSizeOverride("font_size", 13);
            rpInfo.AddChild(_replayEconLbl); rpInfo.AddChild(_replayTimeLbl); rpBox.AddChild(rpInfo);
            var vsFrame = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _replayVsFrame = vsFrame;
            var vsFb = MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.96f), new Color(0.84f, 0.68f, 0.30f, 0.88f), 1, 2, 2);
            if (vsFb is StyleBoxFlat vsFbF) vsFbF.SetCornerRadiusAll(5);
            vsFrame.AddThemeStyleboxOverride("panel", vsFb);
            var vsWrap = new HBoxContainer { CustomMinimumSize = new Vector2(0, 12), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            vsWrap.AddThemeConstantOverride("separation", 2);
            _replayVsPlayer = new ColorRect { Color = new Color(0.26f, 0.62f, 0.98f), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 0.5f, CustomMinimumSize = new Vector2(0, 10) };
            _replayVsEnemy = new ColorRect { Color = new Color(0.94f, 0.28f, 0.24f), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 0.5f, CustomMinimumSize = new Vector2(0, 10) };
            _replayVsLabel = new Label { Text = "ARMY POWER  0  vs  0", HorizontalAlignment = HorizontalAlignment.Center };
            _replayVsLabel.AddThemeFontOverride("font", _fontBold); _replayVsLabel.AddThemeFontSizeOverride("font_size", 12);
            _replayVsLabel.AddThemeColorOverride("font_color", new Color(0.94f, 0.92f, 0.84f));
            vsWrap.AddChild(_replayVsPlayer); vsWrap.AddChild(_replayVsEnemy);
            vsFrame.AddChild(vsWrap);
            rpBox.AddChild(vsFrame); rpBox.AddChild(_replayVsLabel);
            var rpCtrls = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; rpCtrls.AddThemeConstantOverride("h_separation", 6); rpCtrls.AddThemeConstantOverride("v_separation", 4);
            _replayPlayBtn = MakeButton("||", new Color(0.32f, 0.62f, 0.36f), 44, 14); _replayPlayBtn.CustomMinimumSize = new Vector2(56, 44);
            _replayPlayBtn.TooltipText = "Play or pause replay playback [Space]";
            _replayPlayBtn.Pressed += () => OnReplayPlayPause?.Invoke();
            _replaySpeedBtn = MakeButton("1×", new Color(0.34f, 0.48f, 0.68f), 44, 13); _replaySpeedBtn.CustomMinimumSize = new Vector2(58, 44);
            _replaySpeedBtn.TooltipText = "Cycle replay playback speed (1x / 2x / 4x)";
            _replaySpeedBtn.Pressed += () => OnReplayCycleSpeed?.Invoke();
            var sliderCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            sliderCol.AddThemeConstantOverride("separation", 2);
            _replaySlider = CreateTouchSlider(0, 10, 0.1, 0, 120, 44);
            _replaySlider.ValueChanged += v => { if (!_syncingReplaySlider) OnReplaySeek?.Invoke((float)v); };
            _replayBookmarkTrack = new ReplayBookmarkTrack { CustomMinimumSize = new Vector2(120, 8), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
            sliderCol.AddChild(_replaySlider);
            sliderCol.AddChild(_replayBookmarkTrack);
            _replayEventBtn = MakeButton("EVENT", new Color(0.86f, 0.64f, 0.24f), 44, 12); _replayEventBtn.CustomMinimumSize = new Vector2(94, 44);
            _replayEventBtn.TooltipText = "Jump to the next major battle, boss, or capture event bookmark.";
            _replayEventBtn.Pressed += () => OnReplayNextBookmark?.Invoke();
            _replayFollowBtn = MakeButton("FOLLOW: ON", new Color(0.28f, 0.56f, 0.44f), 44, 11); _replayFollowBtn.CustomMinimumSize = new Vector2(92, 44);
            _replayFollowBtn.TooltipText = "Auto-pan camera to active combat & bookmark events.";
            _replayFollowBtn.Pressed += () => OnReplayToggleFollow?.Invoke();
            _replayFogBtn = MakeButton("FOG: ALL", new Color(0.42f, 0.38f, 0.62f), 44, 11); _replayFogBtn.CustomMinimumSize = new Vector2(84, 44);
            _replayFogBtn.TooltipText = "Cycle Fog of War perspective (All / Player / Enemy)";
            _replayFogBtn.Pressed += () => OnReplayCycleFog?.Invoke();
            var rpExit = MakeButton("EXIT", new Color(0.72f, 0.36f, 0.34f), 44, 12); rpExit.CustomMinimumSize = new Vector2(68, 44);
            rpExit.TooltipText = "Exit Replay Theater and return to the previous screen.";
            rpExit.Pressed += () => OnExitReplay?.Invoke();
            rpCtrls.AddChild(_replayPlayBtn); rpCtrls.AddChild(_replaySpeedBtn); rpCtrls.AddChild(sliderCol); rpCtrls.AddChild(_replayFollowBtn); rpCtrls.AddChild(_replayFogBtn); rpCtrls.AddChild(_replayEventBtn); rpCtrls.AddChild(rpExit);
            rpBox.AddChild(rpCtrls);
            _replayBar.AddChild(rpBox);
            _hudLayer.AddChild(_replayBar);

            // Custom Map Editor Bottom Toolbar
            _mapEditorBar = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _mapEditorBar.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(new Color(0.84f, 0.90f, 0.86f, 0.98f), 44, 18, 10));
            _mapEditorBar.AnchorLeft = 0; _mapEditorBar.AnchorRight = 1; _mapEditorBar.AnchorTop = 1; _mapEditorBar.AnchorBottom = 1;
            _mapEditorBar.OffsetLeft = 10; _mapEditorBar.OffsetRight = -10; _mapEditorBar.OffsetTop = -134; _mapEditorBar.OffsetBottom = -8;
            var edBox = new VBoxContainer(); edBox.AddThemeConstantOverride("separation", 6);
            var edRow1Scroll = new ScrollContainer
            {
                HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
                VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
                ClipContents = true,
                CustomMinimumSize = new Vector2(0, 48),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            };
            var edRow1 = new HBoxContainer(); edRow1.AddThemeConstantOverride("separation", 6);
            _editorRow1 = edRow1;
            (string bl, TileKind tk)[] brushes =
            {
                ("GRASS", TileKind.Grass), ("DIRT", TileKind.Dirt), ("FOREST", TileKind.Forest),
                ("ORE", TileKind.OreVein), ("WATER", TileKind.Water), ("BRIDGE", TileKind.Bridge),
                ("STONE", TileKind.Stone), ("CLIFF", TileKind.Cliff), ("LAVA", TileKind.Lava)
            };
            foreach (var (bl, tk) in brushes)
            {
                var bb = MakeButton(bl, new Color(0.28f, 0.40f, 0.36f), 44, 12);
                bb.CustomMinimumSize = new Vector2(76, 44);
                bb.TooltipText = $"Paint {bl} terrain — click or drag across the map";
                TileKind capTk = tk;
                bb.Pressed += () => { SetActiveBrush(capTk, _activeEditorRadius); OnMapEditorBrushChanged?.Invoke(capTk, _activeEditorRadius); };
                _editorBrushBtns[tk] = bb;
                edRow1.AddChild(bb);
            }
            _editorBrushSizeBtn = MakeButton("3×3", new Color(0.46f, 0.50f, 0.62f), 44, 12); _editorBrushSizeBtn.CustomMinimumSize = new Vector2(54, 44);
            _editorBrushSizeBtn.TooltipText = "Cycle brush size: 1×1 / 3×3 / 5×5";
            _editorBrushSizeBtn.Pressed += () => { int nr = (_activeEditorRadius + 1) % 3; SetActiveBrush(_activeEditorBrush, nr); OnMapEditorBrushChanged?.Invoke(_activeEditorBrush, nr); };
            var edPreset = MakeButton("PRESET", new Color(0.32f, 0.48f, 0.64f), 44, 12); edPreset.CustomMinimumSize = new Vector2(78, 44);
            edPreset.TooltipText = "Cycle base map terrain preset (11 handcrafted battlefields)";
            edPreset.Pressed += () => OnMapEditorPresetCycle?.Invoke();
            var edSeed = MakeButton("SEED", new Color(0.54f, 0.44f, 0.72f), 44, 12); edSeed.CustomMinimumSize = new Vector2(68, 44);
            edSeed.TooltipText = "Generate a new random map seed.";
            edSeed.Pressed += () => OnMapEditorNewSeed?.Invoke();
            var edUndo = MakeButton("UNDO", new Color(0.62f, 0.48f, 0.26f), 44, 12); edUndo.CustomMinimumSize = new Vector2(60, 44);
            edUndo.TooltipText = "Undo last stroke [Ctrl+Z]";
            edUndo.Pressed += () => OnMapEditorUndo?.Invoke();
            _editorUndoBtn = edUndo;
            var edRedo = MakeButton("REDO", new Color(0.54f, 0.56f, 0.32f), 44, 12); edRedo.CustomMinimumSize = new Vector2(60, 44);
            edRedo.TooltipText = "Redo undone stroke [Ctrl+Y / Ctrl+Shift+Z]";
            edRedo.Pressed += () => OnMapEditorRedo?.Invoke();
            _editorRedoBtn = edRedo;
            var edHeal = MakeButton("+HEAL", new Color(0.22f, 0.58f, 0.52f), 44, 11); edHeal.CustomMinimumSize = new Vector2(66, 44);
            edHeal.TooltipText = "Stamp a Healing Fountain (+9 HP/s) on the map";
            edHeal.Pressed += () => OnMapEditorStampSelect?.Invoke(0);
            var edShop = MakeButton("+SHOP", new Color(0.66f, 0.52f, 0.22f), 44, 11); edShop.CustomMinimumSize = new Vector2(66, 44);
            edShop.TooltipText = "Stamp a Wayfarer Merchant (Wares & Mercenaries) on the map";
            edShop.Pressed += () => OnMapEditorStampSelect?.Invoke(1);
            var edRelay = MakeButton("+RELAY", new Color(0.26f, 0.56f, 0.76f), 44, 11); edRelay.CustomMinimumSize = new Vector2(72, 44);
            edRelay.TooltipText = "Stamp a contested Starwarden Relay (+8 Ore / +5 Timb) on the map";
            edRelay.Pressed += () => OnMapEditorStampSelect?.Invoke(2);
            _editorStampBtns[0] = edHeal; _editorStampBtns[1] = edShop; _editorStampBtns[2] = edRelay;
            edRow1.AddChild(edPreset); edRow1.AddChild(edSeed); edRow1.AddChild(edHeal); edRow1.AddChild(edShop); edRow1.AddChild(edRelay);
            edRow1Scroll.AddChild(edRow1);
            ApplySleekScrollbarTheme(edRow1Scroll);
            RegisterTouchScroll(edRow1Scroll);
            var edRow1Wrap = new HBoxContainer(); edRow1Wrap.AddThemeConstantOverride("separation", 6);
            edRow1Wrap.AddChild(edRow1Scroll);
            var edPinSep = new ColorRect { CustomMinimumSize = new Vector2(1, 38), Color = new Color(0.84f, 0.68f, 0.30f, 0.40f), SizeFlagsVertical = Control.SizeFlags.ShrinkBegin, MouseFilter = Control.MouseFilterEnum.Ignore };
            edRow1Wrap.AddChild(edPinSep);
            var edPinnedTools = new HBoxContainer(); edPinnedTools.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; edPinnedTools.AddThemeConstantOverride("separation", 4);
            edPinnedTools.AddChild(_editorBrushSizeBtn); edPinnedTools.AddChild(edUndo); edPinnedTools.AddChild(edRedo);
            edRow1Wrap.AddChild(edPinnedTools);
            edBox.AddChild(edRow1Wrap);
            var edRow2 = new HBoxContainer(); edRow2.AddThemeConstantOverride("separation", 4);
            _editorCodeEdit = new LineEdit { Text = "", PlaceholderText = "FLMAP2:... or seed", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(120, 44) };
            _editorCodeEdit.AddThemeStyleboxOverride("normal", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.96f), new Color(0.56f, 0.72f, 0.54f, 0.80f), 1, 8, 6));
            _editorCodeEdit.AddThemeStyleboxOverride("focus", MakePanelStyle(new Color(0.07f, 0.09f, 0.14f, 0.98f), new Color(1f, 0.84f, 0.34f, 0.98f), 2, 8, 6));
            _editorCopyBtn = MakeButton("COPY", new Color(0.36f, 0.56f, 0.68f), 44, 11); _editorCopyBtn.CustomMinimumSize = new Vector2(54, 44);
            _editorCopyBtn.TooltipText = "Copy shareable FLMAP2 map code to clipboard";
            _editorCopyBtn.Pressed += () => OnMapEditorCopyCode?.Invoke();
            _editorLoadBtn = MakeButton("LOAD", new Color(0.68f, 0.54f, 0.28f), 44, 11); _editorLoadBtn.CustomMinimumSize = new Vector2(54, 44);
            _editorLoadBtn.TooltipText = "Load map terrain & stamps from the code field";
            _editorLoadBtn.Pressed += () => OnMapEditorLoadCode?.Invoke(_editorCodeEdit.Text);
            _editorPlayBtn = MakeButton("PLAY MAP", new Color(0.28f, 0.64f, 0.34f), 44, 11); _editorPlayBtn.CustomMinimumSize = new Vector2(88, 44);
            _editorPlayBtn.TooltipText = "Validate and play this custom map";
            _editorPlayBtn.Pressed += () => OnMapEditorPlay?.Invoke(_editorCodeEdit.Text);
            _editorBackBtn = MakeButton("BACK", new Color(0.62f, 0.34f, 0.32f), 44, 11); _editorBackBtn.CustomMinimumSize = new Vector2(56, 44);
            _editorBackBtn.TooltipText = "Return to the Title screen";
            _editorBackBtn.Pressed += () => OnMapEditorExit?.Invoke();
            edRow2.AddChild(_editorCodeEdit); edRow2.AddChild(_editorCopyBtn); edRow2.AddChild(_editorLoadBtn); edRow2.AddChild(_editorPlayBtn); edRow2.AddChild(_editorBackBtn);
            edBox.AddChild(edRow2);
            _mapEditorBar.AddChild(edBox);
            _hudLayer.AddChild(_mapEditorBar);

            var dBox = new VBoxContainer(); dBox.AddThemeConstantOverride("separation", 4); _drawerPanel.AddChild(dBox);
            _drawerBoxRef = dBox;
            var tabRow = new HBoxContainer(); tabRow.AddThemeConstantOverride("separation", 3); dBox.AddChild(tabRow);
            _tabBuildBtn = MakeTabBtn(tabRow, "BUILD", 0, SpriteVault.IconDutyBuild);
            _tabTrainBtn = MakeTabBtn(tabRow, "TRAIN", 1, SpriteVault.IconCmdAttack);
            _tabEliteBtn = MakeTabBtn(tabRow, "ELITE", 2, SpriteVault.IconCmdCrown);
            _tabTechBtn = MakeTabBtn(tabRow, "TECH", 3, SpriteVault.IconUpgWeapon);
            _tabDutiesBtn = MakeTabBtn(tabRow, "DUTY", 4, SpriteVault.IconTimber);

            // Illustrated Build Tab (6×2 hand-painted sprite cards — adapts to Iron Crown or Xeno Hive!)
            _buildGrid = new GridContainer { Columns = 6 };
            _buildGrid.AddThemeConstantOverride("h_separation", 4); _buildGrid.AddThemeConstantOverride("v_separation", 4);
            _drawerCompactGrids.Add((_buildGrid, 3, 4));
            RebuildBuildCards(RaceId.IronCrown);
            _tabBuild = _buildGrid; dBox.AddChild(_tabBuild);

            // Illustrated Train Tab (Supply/Farm bar + Peasant + AUTO + Tier 1 + Tier 2/3 with live counts!)
            var trainVBox = new VBoxContainer(); trainVBox.AddThemeConstantOverride("separation", 2);
            _drawerTabStacks.Add((trainVBox, 2, 2));
            var supPanel = new PanelContainer();
            supPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.92f), new Color(0.62f, 0.50f, 0.24f, 0.72f), 1, 7, 1));
            _trainSupplyLbl = new Label
            {
                Text = "Alive: 8 • Cap: 11 • +3 Free (1 Hovel)",
                HorizontalAlignment = HorizontalAlignment.Center,
                ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis
            };
            ApplyTabularFont(_trainSupplyLbl);
            _trainSupplyLbl.AddThemeFontOverride("font", _fontTabular ?? _fontBold);
            _trainSupplyLbl.AddThemeFontSizeOverride("font_size", 11);
            _trainSupplyLbl.AddThemeColorOverride("font_color", new Color(0.68f, 0.94f, 0.72f));
            supPanel.AddChild(_trainSupplyLbl);
            trainVBox.AddChild(supPanel);

            var kr = new HBoxContainer(); kr.AddThemeConstantOverride("separation", 5);
            var pb = MakePortraitButton("Peasant", UnitType.Peasant, new Color(0.50f, 0.78f, 0.52f), 44, 11, "Peasant", showIconCost: true);
            pb.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; pb.Pressed += () => { if (ConsumeSuppressedHudPress(pb)) return; HideHudInfoPopover(); OnQueuePeasant?.Invoke(); };
            _drawerCompactBtns.Add((pb, 34f, 44f));
            _autoTrainBtn = MakeButton("AUTO: OFF", new Color(0.58f, 0.60f, 0.68f), 44, 11);
            _autoTrainBtn.CustomMinimumSize = new Vector2(82, 44);
            _autoTrainBtn.TooltipText = "Automatically train Peasants at your Keep when Ore and Population are available";
            _drawerCompactBtns.Add((_autoTrainBtn, 34f, 44f));
            AttachHudTooltipInspector(_autoTrainBtn, () => ("Auto-Train Peasants", "Automatically trains Peasants at your Keep whenever Ore and Population are available.", SpriteVault.UnitPeasant));
            _autoTrainBtn.Pressed += () => { if (ConsumeSuppressedHudPress(_autoTrainBtn)) return; HideHudInfoPopover(); OnToggleAutoTrain?.Invoke(); };
            _queueLabel = MakeStatLabel($"Q: 0/{GameCatalog.MaxKeepQueue}", new Color(0.92f, 0.90f, 0.82f));
            _queueLabel.CustomMinimumSize = new Vector2(88, 0);
            _queueLabel.HorizontalAlignment = HorizontalAlignment.Right;
            _queueLabel.AddThemeFontSizeOverride("font_size", 11);
            _queueLabel.ClipText = true;
            ApplyTabularFont(_queueLabel);
            _keepQueueIconRow = new HBoxContainer { Visible = false, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            _keepQueueIconRow.AddThemeConstantOverride("separation", 2);
            kr.AddChild(pb); kr.AddChild(_autoTrainBtn); kr.AddChild(_queueLabel); kr.AddChild(_keepQueueIconRow); trainVBox.AddChild(kr);
            _keepTrainBar = new ProgressBar { Visible = true, Modulate = new Color(1f, 1f, 1f, 0.25f), ShowPercentage = false, MaxValue = 100, CustomMinimumSize = new Vector2(0, 6), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _keepTrainBar.AddThemeStyleboxOverride("background", MakePanelStyle(new Color(0.08f, 0.10f, 0.14f), new Color(0.55f, 0.44f, 0.20f), 1, 0, 0));
            _keepTrainBar.AddThemeStyleboxOverride("fill", MakePanelStyle(new Color(0.32f, 0.90f, 0.48f), Colors.Transparent, 0, 0, 0));
            trainVBox.AddChild(_keepTrainBar);

            var t1 = new HBoxContainer(); t1.AddThemeConstantOverride("separation", 5);
            AddEvolveBtn(t1, "Shield", UnitType.Footman, BuildingType.Barracks, new Color(0.50f, 0.68f, 0.90f));
            AddEvolveBtn(t1, "Longbow", UnitType.Archer, BuildingType.ArcheryRange, new Color(0.46f, 0.76f, 0.56f));
            AddEvolveBtn(t1, "Sunpriest", UnitType.Acolyte, BuildingType.ArcaneSanctum, new Color(0.68f, 0.54f, 0.88f));
            trainVBox.AddChild(t1);

            var t2 = new HBoxContainer(); t2.AddThemeConstantOverride("separation", 4);
            AddCrossBtn(t2, "Warden", UnitType.Warden, new Color(0.46f, 0.74f, 0.84f));
            AddCrossBtn(t2, "Dawnblade", UnitType.Templar, new Color(0.84f, 0.70f, 0.42f));
            AddCrossBtn(t2, "Starweaver", UnitType.Spellbow, new Color(0.58f, 0.62f, 0.92f));
            AddCrossBtn(t2, "Archon", UnitType.Champion, new Color(0.88f, 0.48f, 0.44f));
            trainVBox.AddChild(t2);
            _tabTrain = trainVBox; dBox.AddChild(_tabTrain);

            // Xeno Hive 1-Tap Spawn Panel (shown automatically on TRAIN tab when playing as Xeno Hive)
            var xenoVBox = new VBoxContainer { Visible = false };
            xenoVBox.AddThemeConstantOverride("separation", 4);
            _drawerTabStacks.Add((xenoVBox, 2, 4));
            var xSupPanel = new PanelContainer();
            xSupPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.08f, 0.04f, 0.11f, 0.94f), new Color(0.68f, 0.34f, 0.88f, 0.80f), 1, 7, 3));
            _xenoSupplyLbl = new Label { Text = "Brood: 8/12 (+4)  •  Larva: 2/3 (2× Hatch)", HorizontalAlignment = HorizontalAlignment.Center, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
            _xenoSupplyLbl.AddThemeFontOverride("font", _fontBold);
            _xenoSupplyLbl.AddThemeFontSizeOverride("font_size", 11);
            _xenoSupplyLbl.AddThemeColorOverride("font_color", new Color(0.76f, 0.98f, 0.54f));
            xSupPanel.AddChild(_xenoSupplyLbl);
            xenoVBox.AddChild(xSupPanel);

            var xenoGrid = new GridContainer { Columns = 3 };
            _xenoGridRef = xenoGrid;
            xenoGrid.AddThemeConstantOverride("h_separation", 6);
            xenoGrid.AddThemeConstantOverride("v_separation", 6);
            _drawerCompactGrids.Add((xenoGrid, 3, 6));
            (string lbl, UnitType ut, Color col)[] xRoster =
            {
                ("Drone", UnitType.Drone, new Color(0.42f, 0.80f, 0.54f)),
                ("Scythe", UnitType.Scytheling, new Color(0.68f, 0.38f, 0.84f)),
                ("Bile", UnitType.BileBomber, new Color(0.56f, 0.94f, 0.22f)),
                ("Spitter", UnitType.AcidSpitter, new Color(0.46f, 0.86f, 0.28f)),
                ("Ravager", UnitType.Ravager, new Color(0.84f, 0.32f, 0.42f)),
                ("Vesperwing", UnitType.Mutalisk, new Color(0.64f, 0.36f, 0.92f)),
            };
            foreach (var (lbl, ut, col) in xRoster)
            {
                string xTpl = $"{lbl}{{C}}";
                var xb = MakePortraitButton(lbl, ut, col, 52, 10, xTpl, showIconCost: true, compactPortrait: 20);
                xb.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                UnitType capUt = ut;
                xb.Pressed += () => { if (ConsumeSuppressedHudPress(xb)) return; HideHudInfoPopover(); OnQueueXenoUnit?.Invoke(capUt); };
                _drawerCompactBtns.Add((xb, 46f, 52f));
                xenoGrid.AddChild(xb);
            }
            xenoVBox.AddChild(xenoGrid);
            _tabXenoTrain = xenoVBox; dBox.AddChild(_tabXenoTrain);

            // Elite Tab: Forge Specialists, Cavalry, Siege Foundry & Airborne Beasts
            var eliteVBox = new VBoxContainer(); eliteVBox.AddThemeConstantOverride("separation", 5);
            _drawerTabStacks.Add((eliteVBox, 3, 5));
            var cavRow = new HBoxContainer(); cavRow.AddThemeConstantOverride("separation", 4);
            AddMountBtn(cavRow, "Sunlance", UnitType.KnightRider, new Color(0.46f, 0.68f, 0.94f));
            AddMountBtn(cavRow, "Windstrider", UnitType.HorseArcher, new Color(0.46f, 0.78f, 0.56f));
            AddMountBtn(cavRow, "Dawnstrider", UnitType.PaladinRider, new Color(0.88f, 0.74f, 0.38f));
            eliteVBox.AddChild(cavRow);

            var forgeRow = new GridContainer { Columns = 4 };
            _forgeGridRef = forgeRow;
            forgeRow.AddThemeConstantOverride("h_separation", 4);
            forgeRow.AddThemeConstantOverride("v_separation", 4);
            foreach (var (lbl, ft, col) in new[] { ("Ironbreaker", UnitType.Berserker, new Color(0.84f, 0.44f, 0.34f)), ("Arbalest", UnitType.Crossbowman, new Color(0.46f, 0.72f, 0.52f)), ("Pyro", UnitType.Warlock, new Color(0.92f, 0.54f, 0.24f)), ("Bulwark", UnitType.RoyalGuard, new Color(0.92f, 0.76f, 0.32f)) })
            {
                string fTpl = $"{lbl}{{C}}";
                var fBtn = MakePortraitButton(lbl, ft, col, 44, 9, fTpl, showIconCost: true, compactPortrait: 15);
                fBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                UnitType capFt = ft;
                fBtn.Pressed += () =>
                {
                    if (ConsumeSuppressedHudPress(fBtn)) return;
                    HideHudInfoPopover();
                    if (capFt == UnitType.RoyalGuard)
                    {
                        var bar = _world?.GetBuildingOfType(LocalFaction, BuildingType.Barracks, true);
                        if (bar != null) OnQueueUnitAtBuilding?.Invoke(bar.Id, UnitType.RoyalGuard);
                        else ShowToast("Build a Barracks & Keep T2+ first!", new Color(1f, 0.46f, 0.36f));
                    }
                    else OnOrderForgeSpecialist?.Invoke(capFt);
                };
                _drawerCompactBtns.Add((fBtn, 38f, 44f));
                forgeRow.AddChild(fBtn);
            }
            eliteVBox.AddChild(forgeRow);

            var legRow = new GridContainer { Columns = 5 };
            legRow.AddThemeConstantOverride("h_separation", 4);
            legRow.AddThemeConstantOverride("v_separation", 4);
            _drawerCompactGrids.Add((legRow, 3, 4));
            _legGridRef = legRow;
            var ballBtn = MakePortraitButton("Ballista", UnitType.Ballista, new Color(0.76f, 0.54f, 0.32f), 44, 10, "Ballista{C}", showIconCost: true, compactPortrait: 15);
            ballBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            ballBtn.Pressed += () => { if (ConsumeSuppressedHudPress(ballBtn)) return; HideHudInfoPopover(); OnQueueBallista?.Invoke(); };
            _drawerCompactBtns.Add((ballBtn, 38f, 44f));
            legRow.AddChild(ballBtn);

            var sapBtn = MakePortraitButton("Sapper", UnitType.Sapper, new Color(0.96f, 0.62f, 0.22f), 44, 10, "Sapper{C}", showIconCost: true, compactPortrait: 15);
            sapBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            sapBtn.Pressed += () => { if (ConsumeSuppressedHudPress(sapBtn)) return; HideHudInfoPopover(); OnQueueSapper?.Invoke(); };
            _drawerCompactBtns.Add((sapBtn, 38f, 44f));
            legRow.AddChild(sapBtn);

            var trebBtn = MakePortraitButton("Trebuchet", UnitType.Catapult, new Color(0.88f, 0.48f, 0.26f), 44, 10, "Trebuchet{C}", showIconCost: true, compactPortrait: 15);
            trebBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            trebBtn.Pressed += () => { if (ConsumeSuppressedHudPress(trebBtn)) return; HideHudInfoPopover(); OnQueueCatapult?.Invoke(); };
            _drawerCompactBtns.Add((trebBtn, 38f, 44f));
            legRow.AddChild(trebBtn);

            var grifBtn = MakePortraitButton("Griffin", UnitType.GryphonRider, new Color(0.42f, 0.80f, 0.96f), 44, 10, "Griffin{C}", showIconCost: true, compactPortrait: 15);
            grifBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            grifBtn.Pressed += () => { if (ConsumeSuppressedHudPress(grifBtn)) return; HideHudInfoPopover(); OnQueueGryphon?.Invoke(); };
            _drawerCompactBtns.Add((grifBtn, 38f, 44f));
            legRow.AddChild(grifBtn);

            var drgBtn = MakePortraitButton("Dragon", UnitType.Dragon, new Color(0.94f, 0.44f, 0.24f), 44, 10, "Dragon{C}", showIconCost: true, compactPortrait: 15);
            drgBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            drgBtn.Pressed += () => { if (ConsumeSuppressedHudPress(drgBtn)) return; HideHudInfoPopover(); OnQueueDragon?.Invoke(); };
            _drawerCompactBtns.Add((drgBtn, 38f, 44f));
            legRow.AddChild(drgBtn);
            eliteVBox.AddChild(legRow);

            _tabElite = eliteVBox; dBox.AddChild(_tabElite);

            // Xeno Hive "HIVE" sub-menu (replaces Iron Crown ELITE tab when playing Xeno Hive)
            var xEliteVBox = new VBoxContainer { Visible = false };
            xEliteVBox.AddThemeConstantOverride("separation", 6);
            _drawerTabStacks.Add((xEliteVBox, 3, 6));
            var xStatusPanel = new PanelContainer();
            xStatusPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.08f, 0.04f, 0.12f, 0.94f), new Color(0.72f, 0.38f, 0.92f, 0.80f), 1, 8, 5));
            _xenoHiveStatusLbl = new Label { Text = "Overhive  •  Larva: 2/3  •  Bio-Creep: +18% Spd, +2 HP/s", HorizontalAlignment = HorizontalAlignment.Center, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
            _xenoHiveStatusLbl.AddThemeFontOverride("font", _fontBold);
            _xenoHiveStatusLbl.AddThemeFontSizeOverride("font_size", 11);
            _xenoHiveStatusLbl.AddThemeColorOverride("font_color", new Color(0.82f, 0.98f, 0.56f));
            xStatusPanel.AddChild(_xenoHiveStatusLbl);
            xEliteVBox.AddChild(xStatusPanel);

            var xApexRow = new GridContainer { Columns = 3 };
            xApexRow.AddThemeConstantOverride("h_separation", 6);
            xApexRow.AddThemeConstantOverride("v_separation", 6);
            _drawerCompactGrids.Add((xApexRow, 3, 6));
            (string name, string tag, UnitType ut, Color col)[] xApex =
            {
                ("Lurker", "BUR", UnitType.SporeLurker, new Color(0.72f, 0.34f, 0.86f)),
                ("V.Stinger", "CHA", UnitType.VoidStinger, new Color(0.58f, 0.28f, 0.94f)),
                ("Synapse", "PSI", UnitType.Cerebrate, new Color(0.84f, 0.36f, 0.94f)),
                ("Queen", "BIO", UnitType.BroodQueen, new Color(0.42f, 0.88f, 0.44f)),
                ("Broodlord", "AIR", UnitType.Broodlord, new Color(0.62f, 0.92f, 0.28f)),
                ("Leviathan", "T3", UnitType.HiveLeviathan, new Color(0.86f, 0.34f, 0.28f)),
            };
            foreach (var (name, tag, ut, col) in xApex)
            {
                string aTpl = $"{name}{{C}} [{tag}]";
                var ab = MakePortraitButton($"{name} [{tag}]", ut, col, 52, 10, aTpl, showIconCost: true, compactPortrait: 20);
                ab.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                UnitType capUt = ut;
                ab.Pressed += () => { if (ConsumeSuppressedHudPress(ab)) return; HideHudInfoPopover(); OnQueueXenoUnit?.Invoke(capUt); };
                _drawerCompactBtns.Add((ab, 46f, 52f));
                xApexRow.AddChild(ab);
            }
            xEliteVBox.AddChild(xApexRow);
            _tabXenoElite = xEliteVBox; dBox.AddChild(_tabXenoElite);

            // Redesigned Tech Tab: Ordered drawn-icon cards (Base & Econ -> Core Army -> Specialists & Apex)
            // + interactive Selected-Upgrade Detail Panel with plain-English effect text & 1-tap RESEARCH button!
            var techVBox = new VBoxContainer();
            techVBox.AddThemeConstantOverride("separation", 3);
            _drawerTabStacks.Add((techVBox, 2, 4));
            var techGrid = new GridContainer { Columns = 6 };
            _techGridRef = techGrid;
            techGrid.AddThemeConstantOverride("h_separation", 4);
            techGrid.AddThemeConstantOverride("v_separation", 3);
            _drawerCompactGrids.Add((techGrid, 3, 4));
            // Row 1 — Base, Economy, Core Combat & Tactics
            techGrid.AddChild(MakeTechCard(UpgradeKind.KeepTierUpgrade, new Color(0.96f, 0.78f, 0.30f)));
            techGrid.AddChild(MakeTechCard(UpgradeKind.TimberAxes, new Color(0.50f, 0.80f, 0.46f)));
            techGrid.AddChild(MakeTechCard(UpgradeKind.FortifiedMasonry, new Color(0.78f, 0.64f, 0.42f)));
            techGrid.AddChild(MakeTechCard(UpgradeKind.Weapons, new Color(0.86f, 0.50f, 0.42f)));
            techGrid.AddChild(MakeTechCard(UpgradeKind.Armor, new Color(0.48f, 0.68f, 0.90f)));
            techGrid.AddChild(MakeTechCard(UpgradeKind.BattleTactics, new Color(0.86f, 0.60f, 0.34f)));
            // Row 2 — Specialists, Magic, Siege, Air & Heroes
            techGrid.AddChild(MakeTechCard(UpgradeKind.WarBarding, new Color(0.46f, 0.74f, 0.92f)));
            techGrid.AddChild(MakeTechCard(UpgradeKind.ArcaneMastery, new Color(0.68f, 0.46f, 0.92f)));
            techGrid.AddChild(MakeTechCard(UpgradeKind.SiegeEngineering, new Color(0.78f, 0.54f, 0.32f)));
            techGrid.AddChild(MakeTechCard(UpgradeKind.DragonfireScale, new Color(0.94f, 0.42f, 0.24f)));
            techGrid.AddChild(MakeTechCard(UpgradeKind.SacredVigor, new Color(0.94f, 0.76f, 0.34f)));
            techGrid.AddChild(MakeHeroReviveCard());
            techVBox.AddChild(techGrid);

            _techDetailBar = new PanelContainer();
            _techDetailBar.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.06f, 0.07f, 0.11f, 0.96f), new Color(0.76f, 0.62f, 0.30f, 0.80f), 1, 8, 4));
            var tdRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            tdRow.AddThemeConstantOverride("separation", 8);
            _techDetailIcon = new TextureRect
            {
                Texture = SpriteVault.ForUpgrade(UpgradeKind.Weapons),
                CustomMinimumSize = new Vector2(36, 36),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            var tdText = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            tdText.AddThemeConstantOverride("separation", 1);
            _techDetailTitle = new Label
            {
                Text = "Select an upgrade",
                ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis
            };
            _techDetailTitle.AddThemeFontOverride("font", _fontBold);
            _techDetailTitle.AddThemeFontSizeOverride("font_size", 11);
            _techDetailTitle.AddThemeColorOverride("font_color", new Color(1f, 0.88f, 0.46f));
            _techDetailEffect = new Label
            {
                Text = "Tap any icon above to inspect what it upgrades.",
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MaxLinesVisible = 2,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis
            };
            _techDetailEffect.AddThemeFontOverride("font", _fontSemi);
            _techDetailEffect.AddThemeFontSizeOverride("font_size", 10);
            _techDetailEffect.AddThemeColorOverride("font_color", new Color(0.86f, 0.90f, 0.96f));
            tdText.AddChild(_techDetailTitle);
            tdText.AddChild(_techDetailEffect);
            _techDetailActionBtn = MakeButton("RESEARCH", new Color(0.24f, 0.52f, 0.32f), 44, 10);
            _techDetailActionBtn.AddThemeStyleboxOverride("disabled", MakePanelStyle(new Color(0.22f, 0.24f, 0.30f), new Color(0.62f, 0.54f, 0.38f), 1, 6, 4));
            _techDetailActionBtn.CustomMinimumSize = new Vector2(96, 44);
            _techDetailActionBtn.Pressed += () =>
            {
                if (_selectedTechIsRevive) OnReviveHero?.Invoke(0);
                else OnResearchUpgrade?.Invoke(_selectedTechKind);
            };
            tdRow.AddChild(_techDetailIcon);
            tdRow.AddChild(tdText);
            tdRow.AddChild(_techDetailActionBtn);
            _techDetailBar.AddChild(tdRow);
            techVBox.AddChild(_techDetailBar);
            _tabTech = techVBox; dBox.AddChild(_tabTech);

            // Duties Tab (3-column cards fit comfortably on phones with full 44px thumb buttons!)
            var dutyVBox = new VBoxContainer(); dutyVBox.AddThemeConstantOverride("separation", 6);
            _drawerTabStacks.Add((dutyVBox, 3, 6));
            var idleCard = new PanelContainer();
            _dutyIdleCard = idleCard;
            idleCard.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.08f, 0.06f, 0.04f, 0.92f), new Color(0.92f, 0.72f, 0.22f, 0.80f), 1, 8, 3));
            var idleRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            idleRow.AddThemeConstantOverride("separation", 6);
            _dutyIdleLbl = MakeStatLabel("All workers are busy!", new Color(0.58f, 0.94f, 0.68f));
            _dutyIdleLbl.AddThemeFontSizeOverride("font_size", 12);
            _dutyIdleLbl.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _dutyFindIdleBtn = MakeButton("FIND [.]", new Color(0.92f, 0.68f, 0.18f), 44, 11);
            _dutyFindIdleBtn.CustomMinimumSize = new Vector2(82, 44);
            _drawerCompactBtns.Add((_dutyFindIdleBtn, 34f, 44f));
            AttachHudTooltipInspector(_dutyFindIdleBtn, () => (_hudIsXeno ? "Find Idle Drone [.]" : "Find Idle Peasant [.]", _hudIsXeno ? "Centers camera and selects your next idle Drone." : "Centers camera and selects your next idle Peasant.", _hudIsXeno ? SpriteVault.UnitXenoDrone : SpriteVault.UnitPeasant));
            _dutyFindIdleBtn.Pressed += () => { if (ConsumeSuppressedHudPress(_dutyFindIdleBtn)) return; HideHudInfoPopover(); OnCycleIdleWorker?.Invoke(); };
            _dutyWorkAllBtn = MakeButton("WORK ALL", new Color(0.32f, 0.68f, 0.36f), 44, 11);
            _dutyWorkAllBtn.CustomMinimumSize = new Vector2(92, 44);
            _drawerCompactBtns.Add((_dutyWorkAllBtn, 34f, 44f));
            AttachHudTooltipInspector(_dutyWorkAllBtn, () => (_hudIsXeno ? "Assign All Idle Drones" : "Assign All Idle Peasants", _hudIsXeno ? "Immediately sends every idle Drone to harvest Biomass & Minerals." : "Immediately sends every idle Peasant to harvest Timber, mine Ore, or repair structures.", SpriteVault.IconDutyBuild));
            _dutyWorkAllBtn.Pressed += () => { if (ConsumeSuppressedHudPress(_dutyWorkAllBtn)) return; HideHudInfoPopover(); OnAssignAllIdleToWork?.Invoke(); };
            idleRow.AddChild(_dutyIdleLbl); idleRow.AddChild(_dutyFindIdleBtn); idleRow.AddChild(_dutyWorkAllBtn);
            idleCard.AddChild(idleRow);
            dutyVBox.AddChild(idleCard);
            var dutyGrid = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            dutyGrid.AddThemeConstantOverride("h_separation", 6); dutyGrid.AddThemeConstantOverride("v_separation", 4);
            _timberDutyLbl = AddDutyCard(dutyGrid, "Timber", WorkerDuty.GatherTimber, new Color(0.58f, 0.92f, 0.52f), SpriteVault.IconTimber);
            _oreDutyLbl = AddDutyCard(dutyGrid, "Ore", WorkerDuty.MineOre, new Color(1f, 0.84f, 0.34f), SpriteVault.IconOre);
            _buildDutyLbl = AddDutyCard(dutyGrid, "Build", WorkerDuty.BuildAndRepair, new Color(0.76f, 0.86f, 0.98f), SpriteVault.IconDutyBuild);
            dutyVBox.AddChild(dutyGrid);
            _tabDuties = dutyVBox; dBox.AddChild(_tabDuties);

            SwitchDrawerTab(0);

            // Bottom-Right Context Selection & Command Dock (compact ornate frame + 46×46 portrait!)
            _contextPanel = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop, GrowVertical = Control.GrowDirection.Begin };
            _contextPanel.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(new Color(0.92f, 0.88f, 0.82f, 0.98f), 44, 12, 8));
            _contextPanel.AnchorLeft = 0; _contextPanel.AnchorRight = 1; _contextPanel.AnchorTop = 1; _contextPanel.AnchorBottom = 1;
            _contextPanel.OffsetLeft = 498; _contextPanel.OffsetRight = -8; _contextPanel.OffsetTop = -174; _contextPanel.OffsetBottom = -8;
            _hudLayer.AddChild(_contextPanel);

            var ctxRow = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill }; ctxRow.AddThemeConstantOverride("separation", 8); _contextPanel.AddChild(ctxRow);
            _portraitFrame = new PanelContainer { CustomMinimumSize = new Vector2(60, 60), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            _portraitFrame.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(new Color(0.98f, 0.90f, 0.74f, 1f), 20, 6, 6));
            _contextPortrait = new TextureRect
            {
                CustomMinimumSize = new Vector2(46, 46),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                PivotOffset = new Vector2(23, 23),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            _portraitFrame.AddChild(_contextPortrait);
            ctxRow.AddChild(_portraitFrame);

            var ctxVBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill }; ctxVBox.AddThemeConstantOverride("separation", 3); ctxRow.AddChild(ctxVBox);
            var ctxHeader = new HBoxContainer(); ctxHeader.AddThemeConstantOverride("separation", 10);
            _ctxHeaderRow = ctxHeader;
            var ctxTitleStack = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            ctxTitleStack.AddThemeConstantOverride("separation", 0);
            _contextTitle = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
            _contextTitle.AddThemeFontOverride("font", _fontTitle);
            _contextTitle.AddThemeFontSizeOverride("font_size", 16);
            _contextTitle.AddThemeColorOverride("font_color", new Color(1f, 0.88f, 0.44f));
            _contextSub = MakeStatLabel("", new Color(0.82f, 0.86f, 0.94f));
            _contextSub.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _contextSub.ClipText = true;
            _contextSub.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            ctxTitleStack.AddChild(_contextTitle);
            ctxTitleStack.AddChild(_contextSub);
            ctxHeader.AddChild(ctxTitleStack);
            _ctxHeaderSpacer = new Control { CustomMinimumSize = Vector2.Zero, MouseFilter = Control.MouseFilterEnum.Ignore };
            ctxHeader.AddChild(_ctxHeaderSpacer);
            _ctxHideBtn = MakeButton("HIDE", new Color(0.32f, 0.38f, 0.50f), 44, 11);
            _ctxHideBtn.CustomMinimumSize = new Vector2(74, 44);
            _ctxHideBtn.TooltipText = "Collapse Unit Commands panel";
            _ctxHideBtn.Pressed += () => { ResetHudTooltipState(); _contextCollapsed = true; ApplyToolsVisibility(); };
            ctxHeader.AddChild(_ctxHideBtn);
            ctxVBox.AddChild(ctxHeader);

            _unitStatsRow = new HFlowContainer { Visible = false };
            _unitStatsRow.AddThemeConstantOverride("h_separation", 4);
            _unitStatsRow.AddThemeConstantOverride("v_separation", 3);
            ctxVBox.AddChild(_unitStatsRow);

            var xpRow = new HBoxContainer(); xpRow.AddThemeConstantOverride("separation", 6);
            _heroXpLabel = new Label { Visible = false, VerticalAlignment = VerticalAlignment.Center };
            _heroXpLabel.AddThemeFontOverride("font", _fontSemi); _heroXpLabel.AddThemeFontSizeOverride("font_size", 11);
            _heroXpLabel.AddThemeColorOverride("font_color", new Color(0.62f, 0.88f, 1f));
            _heroXpBar = new ProgressBar { Visible = false, ShowPercentage = false, CustomMinimumSize = new Vector2(120, 10), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            var xpBg = MakePanelStyle(new Color(0.08f, 0.08f, 0.13f, 0.96f), new Color(0.68f, 0.54f, 0.22f, 0.86f), 1, 0, 0);
            if (xpBg is StyleBoxFlat xpBgF) xpBgF.SetCornerRadiusAll(4);
            var xpFill = MakePanelStyle(new Color(0.38f, 0.76f, 1.0f), new Color(0.74f, 0.92f, 1.0f, 0.72f), 1, 0, 0);
            if (xpFill is StyleBoxFlat xpFillF) xpFillF.SetCornerRadiusAll(3);
            _heroXpBar.AddThemeStyleboxOverride("background", xpBg);
            _heroXpBar.AddThemeStyleboxOverride("fill", xpFill);
            xpRow.AddChild(_heroXpLabel); xpRow.AddChild(_heroXpBar); ctxVBox.AddChild(xpRow);

            _buildingProgRow = new HBoxContainer { Visible = false }; _buildingProgRow.AddThemeConstantOverride("separation", 6);
            _buildingProgLbl = new Label { VerticalAlignment = VerticalAlignment.Center };
            ApplyTabularFont(_buildingProgLbl);
            _buildingProgLbl.AddThemeFontOverride("font", _fontTabular ?? _fontBold); _buildingProgLbl.AddThemeFontSizeOverride("font_size", 11);
            _buildingProgLbl.AddThemeColorOverride("font_color", new Color(1f, 0.90f, 0.50f));
            _buildingProgBar = new ProgressBar { ShowPercentage = false, MaxValue = 100, CustomMinimumSize = new Vector2(68, 12), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            var initBpBg = MakePanelStyle(new Color(0.06f, 0.07f, 0.11f, 0.96f), new Color(0.82f, 0.66f, 0.28f, 0.88f), 1, 0, 0);
            if (initBpBg is StyleBoxFlat initBpBgF) initBpBgF.SetCornerRadiusAll(4);
            var initBpFill = MakePanelStyle(new Color(0.34f, 0.88f, 0.54f), new Color(0.74f, 0.98f, 0.82f, 0.70f), 1, 0, 0);
            if (initBpFill is StyleBoxFlat initBpFillF) initBpFillF.SetCornerRadiusAll(3);
            _buildingProgBar.AddThemeStyleboxOverride("background", initBpBg);
            _buildingProgBar.AddThemeStyleboxOverride("fill", initBpFill);
            _bldgQueueIconRow = new HBoxContainer { Visible = false };
            _bldgQueueIconRow.AddThemeConstantOverride("separation", 3);
            _buildingProgRow.AddChild(_buildingProgLbl); _buildingProgRow.AddChild(_buildingProgBar); _buildingProgRow.AddChild(_bldgQueueIconRow); ctxVBox.AddChild(_buildingProgRow);

            _relicSocketRow = new HFlowContainer { Visible = false };
            _relicSocketRow.AddThemeConstantOverride("h_separation", 4);
            _relicSocketRow.AddThemeConstantOverride("v_separation", 3);
            ctxVBox.AddChild(_relicSocketRow);

            var ctxActScroll = new ScrollContainer
            {
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
                VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill
            };
            ApplySleekScrollbarTheme(ctxActScroll);
            RegisterTouchScroll(ctxActScroll);
            _contextActions = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _contextActions.AddThemeConstantOverride("h_separation", 3);
            _contextActions.AddThemeConstantOverride("v_separation", 4);
            ctxActScroll.AddChild(_contextActions);
            ctxVBox.AddChild(ctxActScroll);

            // Desktop hover & Touch long-press HUD Explanation Popover (buildings, upgrades, units & actions)
            _hudInfoPopover = new PanelContainer
            {
                Visible = false,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                ZAsRelative = false,
                ZIndex = 245,
                CustomMinimumSize = new Vector2(220, 0)
            };
            _hudInfoPopover.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.04f, 0.05f, 0.09f, 0.96f), new Color(0.95f, 0.78f, 0.30f, 0.94f), 2, 10, 8));
            var hiRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            hiRow.AddThemeConstantOverride("separation", 8);
            _hudInfoIcon = new TextureRect
            {
                CustomMinimumSize = new Vector2(36, 36),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            _hudInfoIconFrame = new PanelContainer
            {
                CustomMinimumSize = new Vector2(44, 44),
                SizeFlagsVertical = Control.SizeFlags.ShrinkBegin,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            _hudInfoIconFrame.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.06f, 0.07f, 0.12f, 0.96f), new Color(0.95f, 0.78f, 0.30f, 0.85f), 1, 3, 3));
            _hudInfoIconFrame.AddChild(_hudInfoIcon);
            var hiCol = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            hiCol.AddThemeConstantOverride("separation", 3);
            _hudInfoTitle = new Label { Text = "", MouseFilter = Control.MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(210, 0) };
            _hudInfoTitle.AddThemeFontOverride("font", _fontTitle);
            _hudInfoTitle.AddThemeFontSizeOverride("font_size", 13);
            _hudInfoTitle.AddThemeColorOverride("font_color", new Color(1f, 0.88f, 0.44f));
            _hudInfoRule = new ColorRect
            {
                Color = new Color(0.95f, 0.78f, 0.30f, 0.38f),
                CustomMinimumSize = new Vector2(0, 1),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            _hudInfoBody = new Label { Text = "", MouseFilter = Control.MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(210, 0) };
            _hudInfoBody.AddThemeFontOverride("font", _fontSemi);
            _hudInfoBody.AddThemeFontSizeOverride("font_size", 11);
            _hudInfoBody.AddThemeColorOverride("font_color", new Color(0.90f, 0.93f, 0.98f));
            _hudInfoHint = new Label { Text = "Tap anywhere to close", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            _hudInfoHint.AddThemeFontOverride("font", _fontSemi);
            _hudInfoHint.AddThemeFontSizeOverride("font_size", 9);
            _hudInfoHint.AddThemeColorOverride("font_color", new Color(0.72f, 0.76f, 0.86f));
            hiCol.AddChild(_hudInfoTitle);
            hiCol.AddChild(_hudInfoRule);
            hiCol.AddChild(_hudInfoBody);
            hiCol.AddChild(_hudInfoHint);
            hiRow.AddChild(_hudInfoIconFrame);
            hiRow.AddChild(hiCol);
            _hudInfoPopover.AddChild(hiRow);
            _root.AddChild(_hudInfoPopover);
        }

        private bool ConsumeSuppressedHudPress(Control btn)
        {
            if (_hudSuppressNextPressBtn == btn)
            {
                _hudSuppressNextPressBtn = null;
                return true;
            }
            return false;
        }

        private void RestoreSuppressedNativeTooltip()
        {
            if (_hudInfoOwnerBtn != null && IsInstanceValid(_hudInfoOwnerBtn) && string.IsNullOrEmpty(_hudInfoOwnerBtn.TooltipText) && !string.IsNullOrEmpty(_hudInfoSuppressedTip))
                _hudInfoOwnerBtn.TooltipText = _hudInfoSuppressedTip;
            _hudInfoSuppressedTip = "";
        }

        public void HideHudInfoPopover()
        {
            RestoreSuppressedNativeTooltip();
            if (_hudInfoPopover != null) _hudInfoPopover.Visible = false;
            _hudInfoOwnerBtn = null;
            _hudInfoPinnedByTouch = false;
            _hudInfoAutoHideTimer = 0f;
        }

        private void ResetHudTooltipState()
        {
            HideHudInfoPopover();
            _hudHoldBtn = null;
            _hudHoldFinger = -1;
            _hudHoldProvider = null;
            _hudHoldTimer = 0f;
            _hudHoldTriggered = false;
            _hudSuppressNextPressBtn = null;
        }

        public bool IsHudInfoPopoverVisibleForJudge() =>
            _hudInfoPopover != null && _hudInfoPopover.IsVisibleInTree();

        public (bool Visible, Rect2 Rect) GetHudInfoPopoverAuditForJudge() =>
            (_hudInfoPopover != null && _hudInfoPopover.IsVisibleInTree(), _hudInfoPopover?.GetGlobalRect() ?? new Rect2());

        public bool TriggerHudTooltipPopoverForJudge(string title, string body, bool fromTouch = true)
        {
            Control? anchor = null;
            if (_toolsToggleBtn != null && _toolsToggleBtn.IsVisibleInTree())
                anchor = _toolsToggleBtn;
            else if (_drawerToggleBtn != null && _drawerToggleBtn.IsVisibleInTree())
                anchor = _drawerToggleBtn;
            else if (_buildCards.Count > 0 && _buildCards[0].Button != null && _buildCards[0].Button.IsVisibleInTree())
                anchor = _buildCards[0].Button;
            else if (_contextActions != null && _contextActions.GetChildCount() > 0 && _contextActions.GetChild(0) is Control c0 && c0.IsVisibleInTree())
                anchor = c0;
            else if (_setupPlayBtn != null && _setupPlayBtn.IsVisibleInTree())
                anchor = _setupPlayBtn;
            if (anchor == null) return false;
            ShowHudInfoPopover(anchor, title, body, SpriteVault.IconCmdCrown, fromTouch);
            RepositionHudInfoPopoverDeferred();
            return _hudInfoPopover != null && _hudInfoPopover.IsVisibleInTree();
        }

        public (string Title, float TitleW, string Sub, float SubW) GetContextHeaderAuditForJudge() =>
            (_contextTitle?.Text ?? "", _contextTitle?.Size.X ?? 0f, _contextSub?.Text ?? "", _contextSub?.Size.X ?? 0f);

        public (bool Visible, Rect2 Rect, int Count, bool CompactIcons) GetHeroStripAuditForJudge()
        {
            bool vis = _heroStrip != null && _heroStrip.IsVisibleInTree();
            int cnt = 0;
            bool compact = false;
            if (_heroStrip != null && _heroStrip.GetChildCount() > 0)
            {
                if (_heroRefs.Count > 0 && _heroRefs[0].CompactIconOnly)
                {
                    compact = true;
                    cnt = _heroStrip.GetChild(0).GetChildCount();
                }
                else cnt = _heroStrip.GetChildCount();
            }
            return (vis, _heroStrip?.GetGlobalRect() ?? new Rect2(), cnt, compact);
        }

        private void RepositionHudInfoPopoverDeferred()
        {
            if (_hudInfoPopover == null || !_hudInfoPopover.Visible || _hudInfoOwnerBtn == null || !IsInstanceValid(_hudInfoOwnerBtn)) return;
            Vector2 vp = GetViewport() != null ? GetViewport().GetVisibleRect().Size : new Vector2(1280f, 720f);
            float maxW = MathF.Min(310f, MathF.Max(220f, vp.X - 24f));
            _hudInfoPopover.ResetSize();
            Vector2 popSz = _hudInfoPopover.GetCombinedMinimumSize();
            popSz.X = MathF.Min(maxW, MathF.Max(popSz.X, 220f));
            popSz.Y = MathF.Max(popSz.Y, _hudInfoPopover.Size.Y);
            Rect2 ar = _hudInfoOwnerBtn.GetGlobalRect();
            float px = Math.Clamp(ar.GetCenter().X - popSz.X * 0.5f, 8f, Math.Max(8f, vp.X - popSz.X - 8f));
            float minTopY = vp.Y > popSz.Y + 72f ? 56f : 8f;
            float py = ar.Position.Y - popSz.Y - 10f;
            if (py < minTopY) py = Math.Min(vp.Y - popSz.Y - 8f, ar.End.Y + 10f);
            py = Math.Clamp(py, minTopY, Math.Max(minTopY, vp.Y - popSz.Y - 8f));
            _hudInfoPopover.Position = new Vector2(px, py);
        }

        private void ShowHudInfoPopover(Control anchor, string title, string body, Texture2D? icon, bool fromTouch)
        {
            if (_hudInfoPopover == null || _hudInfoTitle == null || _hudInfoBody == null || _hudInfoIcon == null || _hudInfoHint == null) return;
            if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(body)) return;
            RestoreSuppressedNativeTooltip();
            _hudInfoOwnerBtn = anchor;
            if (_hudInfoOwnerBtn != null && IsInstanceValid(_hudInfoOwnerBtn) && !string.IsNullOrEmpty(_hudInfoOwnerBtn.TooltipText))
            {
                _hudInfoSuppressedTip = _hudInfoOwnerBtn.TooltipText;
                _hudInfoOwnerBtn.TooltipText = "";
            }
            _hudInfoPinnedByTouch = fromTouch;
            _hudInfoAutoHideTimer = fromTouch ? 6.5f : 0f;
            string displayBody = body ?? "";
            if (fromTouch)
            {
                string trimmedBody = displayBody.TrimEnd();
                if (trimmedBody.EndsWith("\nTap anywhere to close.", StringComparison.OrdinalIgnoreCase))
                    displayBody = trimmedBody[..^"\nTap anywhere to close.".Length].TrimEnd();
                else if (trimmedBody.EndsWith("\nTap anywhere to close", StringComparison.OrdinalIgnoreCase))
                    displayBody = trimmedBody[..^"\nTap anywhere to close".Length].TrimEnd();
            }
            int nlIdx = displayBody.IndexOf('\n');
            if (nlIdx > 0 && !string.IsNullOrWhiteSpace(title))
            {
                string firstLine = displayBody[..nlIdx].Trim();
                if (firstLine.Equals(title.Trim(), StringComparison.OrdinalIgnoreCase)
                    || title.Trim().StartsWith(firstLine + " (", StringComparison.OrdinalIgnoreCase))
                    displayBody = displayBody[(nlIdx + 1)..].TrimStart('\r', '\n');
            }
            _hudInfoTitle.Text = title;
            _hudInfoBody.Text = displayBody;
            _hudInfoIcon.Texture = icon;
            _hudInfoIcon.Visible = icon != null;
            if (_hudInfoIconFrame != null) _hudInfoIconFrame.Visible = icon != null;
            _hudInfoHint.Visible = fromTouch && !displayBody.Contains("Tap anywhere to close", StringComparison.OrdinalIgnoreCase);

            bool isXenoPop = _world != null && _world.GetFaction(LocalFaction).Race == RaceId.XenoHive;
            if (_hudInfoLastXeno != isXenoPop)
            {
                _hudInfoLastXeno = isXenoPop;
                Color popRim = isXenoPop ? new Color(0.72f, 0.40f, 0.98f, 0.94f) : new Color(0.95f, 0.78f, 0.30f, 0.94f);
                Color popBg = isXenoPop ? new Color(0.055f, 0.042f, 0.095f, 0.96f) : new Color(0.04f, 0.05f, 0.09f, 0.96f);
                _hudInfoPopover.AddThemeStyleboxOverride("panel", MakePanelStyle(popBg, popRim, 2, 10, 8));
                _hudInfoIconFrame?.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.06f, 0.07f, 0.12f, 0.96f), new Color(popRim.R, popRim.G, popRim.B, 0.85f), 1, 3, 3));
                if (_hudInfoRule != null) _hudInfoRule.Color = new Color(popRim.R, popRim.G, popRim.B, 0.38f);
                _hudInfoTitle.AddThemeColorOverride("font_color", isXenoPop ? new Color(0.84f, 0.98f, 0.56f) : new Color(1f, 0.88f, 0.44f));
            }

            Vector2 vp = GetViewport() != null ? GetViewport().GetVisibleRect().Size : new Vector2(1280f, 720f);
            float maxW = MathF.Min(310f, MathF.Max(220f, vp.X - 24f));
            float txtW = MathF.Max(150f, maxW - (icon != null ? 72f : 24f));
            _hudInfoTitle.CustomMinimumSize = new Vector2(txtW, 0);
            _hudInfoBody.CustomMinimumSize = new Vector2(txtW, 0);
            _hudInfoPopover.Visible = true;
            RepositionHudInfoPopoverDeferred();
            CallDeferred(nameof(RepositionHudInfoPopoverDeferred));
            _hudInfoPopover.MoveToFront();
        }

        private void AttachHudTooltipInspector(Control btn, Func<(string Title, string Body, Texture2D? Icon)> provider)
        {
            btn.MouseEntered += () =>
            {
                if (OS.HasFeature("android") || OS.HasFeature("ios") || OS.HasFeature("mobile") || IsTouchDevice || _sawTouchInput) return;
                if (_hudHoldBtn != null || _hudInfoPinnedByTouch) return;
                var info = provider();
                ShowHudInfoPopover(btn, info.Title, info.Body, info.Icon, fromTouch: false);
            };
            btn.MouseExited += () =>
            {
                if (_hudInfoOwnerBtn == btn && !_hudInfoPinnedByTouch)
                    HideHudInfoPopover();
            };
            btn.GuiInput += ev =>
            {
                if (ev is InputEventScreenTouch st)
                {
                    if (st.Pressed)
                    {
                        if (_hudInfoPinnedByTouch && _hudInfoOwnerBtn != btn) HideHudInfoPopover();
                        _hudHoldBtn = btn;
                        _hudHoldFinger = st.Index;
                        _hudHoldStartPos = btn.GetGlobalTransformWithCanvas() * st.Position;
                        _hudHoldProvider = provider;
                        _hudHoldTimer = 0f;
                        _hudHoldTriggered = false;
                    }
                    else if (_hudHoldBtn == btn)
                    {
                        bool wasLong = _hudHoldTriggered;
                        _hudHoldBtn = null;
                        _hudHoldFinger = -1;
                        _hudHoldProvider = null;
                        _hudHoldTimer = 0f;
                        _hudHoldTriggered = false;
                        if (wasLong)
                        {
                            if (btn is BaseButton bb) bb.ButtonPressed = false;
                            btn.AcceptEvent();
                        }
                    }
                }
            };
        }

        private void RebuildBuildCards(RaceId race)
        {
            _builtRace = race;
            _buildCards.Clear();
            foreach (Node ch in _buildGrid.GetChildren()) ch.QueueFree();
            foreach (var bt in GameCatalog.GetBuildableList(race))
                _buildGrid.AddChild(MakeBuildSpriteCard(bt));
            float rvpW = GetViewport() != null ? GetViewport().GetVisibleRect().Size.X : 1280f;
            ApplyDrawerCompactSizing(_compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || rvpW < 1040f);
        }

        private Button MakeBuildSpriteCard(BuildingType bt)
        {
            var spec = GameCatalog.GetBuilding(bt);
            var btn = new Button
            {
                CustomMinimumSize = new Vector2(68, 60),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                FocusMode = Control.FocusModeEnum.None,
                ClipContents = true
            };
            btn.AddThemeStyleboxOverride("normal", MakeOrnateButtonStyle(new Color(0.62f, 0.66f, 0.74f), false, false, 3, 2));
            btn.AddThemeStyleboxOverride("hover", MakeOrnateButtonStyle(new Color(1f, 0.90f, 0.62f), true, false, 3, 2));
            btn.AddThemeStyleboxOverride("pressed", MakeOrnateButtonStyle(new Color(0.76f, 0.66f, 0.42f), false, true, 3, 2));

            var vb = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center, ClipContents = true };
            vb.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            vb.OffsetLeft = 2; vb.OffsetRight = -2; vb.OffsetTop = 1; vb.OffsetBottom = -1;
            vb.AddThemeConstantOverride("separation", 0);

            var iconHost = new Control
            {
                CustomMinimumSize = new Vector2(28, 28),
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            var icon = new TextureRect
            {
                Texture = SpriteVault.ForBuilding(bt),
                CustomMinimumSize = new Vector2(28, 28),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            iconHost.AddChild(icon);
            vb.AddChild(iconHost);

            var nameLbl = new Label { Text = spec.ShortName, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            nameLbl.AddThemeFontOverride("font", _fontBold); nameLbl.AddThemeFontSizeOverride("font_size", 11);
            nameLbl.AddThemeColorOverride("font_color", new Color(0.96f, 0.94f, 0.88f));
            vb.AddChild(nameLbl);

            var costLbl = new Label { Text = "", Visible = false, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            costLbl.AddThemeFontOverride("font", _fontSemi); costLbl.AddThemeFontSizeOverride("font_size", 10);
            costLbl.AddThemeColorOverride("font_color", new Color(0.95f, 0.88f, 0.52f));
            vb.AddChild(costLbl);
            var costRow = MakeCostIconRow(spec.CostTimber, spec.CostOre, _fontSemi, 11, 10, true, out Label? tLbl, out Label? oLbl);
            vb.AddChild(costRow);

            btn.AddChild(vb);
            int tier = GameCatalog.GetBuildingVisualTier(bt);
            var tierBadge = new Label
            {
                Text = tier switch { 3 => "III", 2 => "II", _ => "I" },
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Position = new Vector2(5, 2)
            };
            tierBadge.AddThemeFontOverride("font", _fontBold);
            tierBadge.AddThemeFontSizeOverride("font_size", 10);
            tierBadge.AddThemeColorOverride("font_color", tier switch { 3 => new Color(1f, 0.66f, 0.32f), 2 => new Color(0.62f, 0.88f, 1f), _ => new Color(0.82f, 0.86f, 0.90f) });
            tierBadge.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.95f));
            tierBadge.AddThemeConstantOverride("shadow_offset_y", 1);
            btn.AddChild(tierBadge);
            BuildingType captured = bt;
            AttachHudTooltipInspector(btn, () =>
            {
                var bs = GameCatalog.GetBuilding(captured);
                string tip = !string.IsNullOrWhiteSpace(btn.TooltipText) ? btn.TooltipText : $"{bs.Name}: {bs.CostTimber} Timb • {bs.CostOre} Ore • {bs.MaxHp} HP";
                return ($"{bs.Name} (Tier {GameCatalog.GetBuildingVisualTier(captured)})", tip, SpriteVault.ForBuilding(captured));
            });
            btn.Pressed += () =>
            {
                if (ConsumeSuppressedHudPress(btn)) return;
                HideHudInfoPopover();
                OnSelectPlaceBuilding?.Invoke(captured);
            };
            _buildCards.Add(new BuildCardRefs { Type = bt, Button = btn, Icon = icon, CostLabel = costLbl, CostRow = costRow, TimberLabel = tLbl, OreLabel = oLbl });
            return btn;
        }

        private static bool IsDescendantOf(Node node, Node? ancestor)
        {
            if (ancestor == null) return false;
            Node? cur = node.GetParent();
            while (cur != null)
            {
                if (cur == ancestor) return true;
                cur = cur.GetParent();
            }
            return false;
        }

        private void RefreshTechDetailBar(FactionState p, Color cardBaseBg)
        {
            if (_world == null || _techDetailBar == null || _techDetailIcon == null || _techDetailTitle == null || _techDetailEffect == null || _techDetailActionBtn == null)
                return;
            if (_selectedTechIsRevive)
            {
                int activeH = _world.CountActiveHeroes(LocalFaction);
                BuildingType heroAltarBt = p.Race == RaceId.XenoHive ? BuildingType.Overhive : BuildingType.AltarOfLords;
                bool hasAltar = _world.GetBuildingOfType(LocalFaction, heroAltarBt, true) != null && (p.Race != RaceId.XenoHive || p.KeepTier >= 2);
                _techDetailIcon.Texture = SpriteVault.IconCmdCrown;
                if (p.FallenHeroes.Count > 0)
                {
                    var fh = p.FallenHeroes[0];
                    bool canRev = hasAltar && p.Ore >= fh.ReviveCostOre;
                    _techDetailTitle.Text = $"Revive {fh.Name} (Lv.{fh.Level} {UnitEntity.FormatHeroLineage(fh.Lineage)})  •  {fh.ReviveCostOre} Ore";
                    _techDetailEffect.Text = "Restores fallen Hero keeping level, XP & Relics.";
                    _techDetailActionBtn.Text = hasAltar ? "REVIVE" : (p.Race == RaceId.XenoHive ? "NEED LAIR" : "NEED ALTAR");
                    _techDetailActionBtn.Disabled = !canRev;
                    _techDetailActionBtn.TooltipText = !hasAltar
                        ? (p.Race == RaceId.XenoHive ? "Evolve your Overhive to Lair (T2) to revive fallen Heroes." : "Build an Altar of Lords in the BUILD tab to revive fallen Heroes.")
                        : (canRev ? $"Revive {fh.Name} for {fh.ReviveCostOre} Ore keeping level, XP & Relics." : $"Need {fh.ReviveCostOre} Ore to revive {fh.Name}.");
                    _techDetailActionBtn.AddThemeColorOverride("font_disabled_color", p.Race == RaceId.XenoHive ? new Color(0.92f, 0.86f, 1.0f) : new Color(0.96f, 0.90f, 0.78f));
                    _techDetailActionBtn.Modulate = canRev ? Colors.White : (p.Race == RaceId.XenoHive ? new Color(0.94f, 0.90f, 1.0f) : new Color(0.90f, 0.82f, 0.80f));
                }
                else
                {
                    _techDetailTitle.Text = $"Heroes ({activeH}/{GameCatalog.MaxHeroesPerPlayer})  •  {(p.Race == RaceId.XenoHive ? "Overhive Lair T2+" : "Altar of Lords")}";
                    _techDetailEffect.Text = p.Race == RaceId.XenoHive
                        ? "Ascend T2+ Xeno veterans into Apex Heroes (100 Ore, max 3)."
                        : "Ascend T2+ veteran soldiers into Heroes (100 Ore, max 3).";
                    _techDetailActionBtn.Text = hasAltar ? "READY" : (p.Race == RaceId.XenoHive ? "NEED LAIR" : "NEED ALTAR");
                    _techDetailActionBtn.Disabled = true;
                    _techDetailActionBtn.TooltipText = hasAltar
                        ? "Select any Tier 2+ veteran soldier to ascend them into a Hero (100 Ore)."
                        : (p.Race == RaceId.XenoHive ? "Evolve your Overhive to Lair (T2) to unlock Hero ascension." : "Build an Altar of Lords in the BUILD tab to unlock Hero ascension.");
                    _techDetailActionBtn.AddThemeColorOverride("font_disabled_color", p.Race == RaceId.XenoHive ? new Color(0.92f, 0.86f, 1.0f) : new Color(0.94f, 0.90f, 0.82f));
                    _techDetailActionBtn.Modulate = hasAltar ? new Color(0.86f, 0.96f, 1f) : (p.Race == RaceId.XenoHive ? new Color(0.94f, 0.90f, 1.0f) : new Color(0.92f, 0.82f, 0.78f));
                }
                return;
            }
            var k = _selectedTechKind;
            int curLv = p.GetUpgradeLevel(k);
            int maxLv = GameCatalog.GetMaxUpgradeLevel(k);
            BuildingType reqBt = GameCatalog.GetUpgradeRequiredBuilding(k, p.Race);
            string bName = GameCatalog.GetBuilding(reqBt).Name;
            bool hasBldg = _world.GetBuildingOfType(LocalFaction, reqBt, true) != null;
            var activeB = _world.GetActiveUpgradeBuilding(LocalFaction, k);
            var (ut, uo) = GameCatalog.GetUpgradeCost(k, curLv);
            string upgName = GameCatalog.GetUpgradeShortName(k, p.Race);
            _techDetailIcon.Texture = SpriteVault.ForUpgrade(k);
            _techDetailEffect.Text = GameCatalog.GetUpgradeEffectText(k, p.Race);
            if (activeB != null)
            {
                int pct = (int)MathF.Round(activeB.UpgradeRatio * 100f);
                _techDetailTitle.Text = $"{upgName} (Lv.{curLv}->{curLv + 1}/{maxLv})  •  {bName}";
                _techDetailActionBtn.Text = $"{pct}% ({activeB.UpgradeTimer:F0}s)";
                _techDetailActionBtn.Disabled = true;
                _techDetailActionBtn.TooltipText = $"{upgName} is currently {pct}% complete at your {bName}.";
                _techDetailActionBtn.AddThemeColorOverride("font_disabled_color", new Color(1f, 0.92f, 0.56f));
                _techDetailActionBtn.Modulate = Colors.White;
            }
            else if (curLv >= maxLv)
            {
                _techDetailTitle.Text = $"{upgName}  •  MAX (Lv.{maxLv}/{maxLv})";
                _techDetailActionBtn.Text = "MAX";
                _techDetailActionBtn.Disabled = true;
                _techDetailActionBtn.TooltipText = $"{upgName} has reached maximum level (Lv.{maxLv}).";
                _techDetailActionBtn.AddThemeColorOverride("font_disabled_color", new Color(0.68f, 0.98f, 0.74f));
                _techDetailActionBtn.Modulate = Colors.White;
            }
            else if (!hasBldg)
            {
                string needTag = reqBt switch
                {
                    BuildingType.EvoChamber => "EVO",
                    BuildingType.Overhive => "HIVE",
                    BuildingType.DragonRoost => "SPIRE",
                    BuildingType.SiegeWorkshop => "FOUNDRY",
                    BuildingType.AltarOfLords => "ALTAR",
                    BuildingType.Blacksmith => "FORGE",
                    BuildingType.LumberMill => "MILL",
                    BuildingType.ArcaneSanctum => "SANCTUM",
                    BuildingType.SpawningPool => "POOL",
                    _ => bName.ToUpperInvariant()
                };
                bool isNarrowTech = (GetViewport()?.GetVisibleRect().Size.X ?? 1280f) < 520f;
                string costStr = FormatCost(ut, uo);
                _techDetailTitle.Text = isNarrowTech
                    ? $"{upgName} {curLv}/{maxLv} • {costStr}"
                    : $"{upgName} {curLv}/{maxLv} • {costStr} • Needs {bName}";
                _techDetailActionBtn.Text = $"NEED {needTag}";
                _techDetailActionBtn.Disabled = true;
                _techDetailActionBtn.TooltipText = p.Race == RaceId.XenoHive
                    ? $"Morph a {bName} in the BUILD tab to unlock {upgName}."
                    : $"Build a {bName} in the BUILD tab to unlock {upgName}.";
                _techDetailActionBtn.AddThemeColorOverride("font_disabled_color", p.Race == RaceId.XenoHive ? new Color(0.92f, 0.86f, 1.0f) : new Color(0.98f, 0.88f, 0.78f));
                _techDetailActionBtn.Modulate = p.Race == RaceId.XenoHive ? new Color(0.94f, 0.90f, 1.0f) : new Color(0.94f, 0.84f, 0.80f);
            }
            else
            {
                bool afford = p.Timber >= ut && p.Ore >= uo;
                bool isNarrowTech = (GetViewport()?.GetVisibleRect().Size.X ?? 1280f) < 520f;
                string costStr = FormatCost(ut, uo);
                _techDetailTitle.Text = isNarrowTech
                    ? $"{upgName} {curLv}->{curLv + 1}/{maxLv} • {costStr}"
                    : $"{upgName} {curLv}->{curLv + 1}/{maxLv} • {costStr} • {GameCatalog.GetUpgradeTime(k, curLv):F0}s";
                _techDetailActionBtn.Text = p.Race == RaceId.XenoHive ? "EVOLVE" : "RESEARCH";
                _techDetailActionBtn.Disabled = !afford;
                _techDetailActionBtn.TooltipText = afford
                    ? $"{(p.Race == RaceId.XenoHive ? "Evolve" : "Research")} {upgName} ({ut} Timb, {uo} Ore)"
                    : $"Need more resources for {upgName}: {ut} Timb, {uo} Ore";
                _techDetailActionBtn.AddThemeColorOverride("font_disabled_color", p.Race == RaceId.XenoHive ? new Color(0.92f, 0.86f, 1.0f) : new Color(0.98f, 0.76f, 0.72f));
                _techDetailActionBtn.Modulate = afford ? new Color(0.76f, 1f, 0.80f) : (p.Race == RaceId.XenoHive ? new Color(0.94f, 0.90f, 1.0f) : new Color(0.94f, 0.78f, 0.76f));
            }
        }

        private Button MakeTechCard(UpgradeKind kind, Color tint)
        {
            var btn = new Button
            {
                CustomMinimumSize = new Vector2(64, 48),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                FocusMode = Control.FocusModeEnum.None,
                ClipContents = true,
                TooltipText = GameCatalog.GetUpgradeTooltip(kind, 0, _world?.GetFaction(LocalFaction).Race ?? RaceId.IronCrown)
            };
            btn.AddThemeStyleboxOverride("normal", MakePanelStyle(new Color(0.11f, 0.13f, 0.18f), new Color(0.46f, 0.42f, 0.34f), 1, 3, 2));
            btn.AddThemeStyleboxOverride("hover", MakePanelStyle(new Color(0.18f, 0.21f, 0.28f), new Color(0.92f, 0.78f, 0.36f), 2, 3, 2));
            btn.AddThemeStyleboxOverride("pressed", MakePanelStyle(new Color(0.08f, 0.10f, 0.14f), new Color(1f, 0.84f, 0.30f), 2, 3, 2));

            var vb = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
            vb.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            vb.OffsetLeft = 3; vb.OffsetRight = -3; vb.OffsetTop = 2; vb.OffsetBottom = -2;
            vb.AddThemeConstantOverride("separation", 1);

            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 4);
            row.AddChild(new TextureRect
            {
                Texture = SpriteVault.ForUpgrade(kind),
                CustomMinimumSize = new Vector2(28, 28),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
            var txtCol = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
            txtCol.AddThemeConstantOverride("separation", 0);
            var title = new Label { Text = $"0/{GameCatalog.GetMaxUpgradeLevel(kind)}", MouseFilter = Control.MouseFilterEnum.Ignore, ClipText = true };
            title.AddThemeFontOverride("font", _fontBold); title.AddThemeFontSizeOverride("font_size", 11);
            title.AddThemeColorOverride("font_color", new Color(0.98f, 0.96f, 0.90f));
            var sub = new Label { Text = "", MouseFilter = Control.MouseFilterEnum.Ignore, ClipText = true };
            sub.AddThemeFontOverride("font", _fontSemi); sub.AddThemeFontSizeOverride("font_size", 9);
            sub.AddThemeColorOverride("font_color", new Color(0.95f, 0.88f, 0.52f));
            var (baseUt, baseUo) = GameCatalog.GetUpgradeCost(kind, 0);
            var techCostRow = MakeCostIconRow(Math.Max(1, baseUt), Math.Max(1, baseUo), _fontSemi, 9, 9, false, out Label? tTimber, out Label? tOre);
            techCostRow.Visible = false;
            txtCol.AddChild(title); txtCol.AddChild(sub); txtCol.AddChild(techCostRow);
            row.AddChild(txtCol);
            vb.AddChild(row);

            var bar = new ProgressBar { Visible = true, Modulate = new Color(1f, 1f, 1f, 0f), ShowPercentage = false, MaxValue = 100, CustomMinimumSize = new Vector2(0, 4), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
            bar.AddThemeStyleboxOverride("background", MakePanelStyle(new Color(0.08f, 0.08f, 0.12f), new Color(0.68f, 0.52f, 0.24f), 1, 0, 0));
            bar.AddThemeStyleboxOverride("fill", MakePanelStyle(tint.Lightened(0.28f), Colors.Transparent, 0, 0, 0));
            vb.AddChild(bar);

            btn.AddChild(vb);
            UpgradeKind captured = kind;
            AttachHudTooltipInspector(btn, () =>
            {
                var race = _world?.GetFaction(LocalFaction).Race ?? RaceId.IronCrown;
                int lv = _world?.GetFaction(LocalFaction).GetUpgradeLevel(captured) ?? 0;
                int maxLv = GameCatalog.GetMaxUpgradeLevel(captured);
                string name = GameCatalog.GetUpgradeShortName(captured, race);
                string tip = !string.IsNullOrWhiteSpace(btn.TooltipText) ? btn.TooltipText : GameCatalog.GetUpgradeTooltip(captured, lv, race);
                return ($"{name} (Lv.{lv}/{maxLv})", tip, SpriteVault.ForUpgrade(captured));
            });
            btn.Pressed += () =>
            {
                if (ConsumeSuppressedHudPress(btn)) return;
                _selectedTechKind = captured;
                _selectedTechIsRevive = false;
                _techHasExplicitSelection = true;
                if (_world != null)
                {
                    var pf = _world.GetFaction(LocalFaction);
                    RefreshTechDetailBar(pf, pf.Race == RaceId.XenoHive ? new Color(0.14f, 0.08f, 0.18f) : new Color(0.11f, 0.13f, 0.18f));
                }
            };
            _techCards.Add(new TechCardRefs { Kind = kind, Button = btn, TitleLabel = title, SubLabel = sub, CostRow = techCostRow, TimberLabel = tTimber, OreLabel = tOre, ProgBar = bar });
            return btn;
        }

        private Button MakeHeroReviveCard()
        {
            _reviveCardBtn = new Button
            {
                CustomMinimumSize = new Vector2(64, 48),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                FocusMode = Control.FocusModeEnum.None,
                ClipContents = true
            };
            _reviveCardBtn.AddThemeStyleboxOverride("normal", MakePanelStyle(new Color(0.11f, 0.13f, 0.18f), new Color(0.68f, 0.56f, 0.30f), 1, 3, 2));
            _reviveCardBtn.AddThemeStyleboxOverride("hover", MakePanelStyle(new Color(0.18f, 0.21f, 0.28f), new Color(1f, 0.84f, 0.30f), 2, 3, 2));
            _reviveCardBtn.AddThemeStyleboxOverride("pressed", MakePanelStyle(new Color(0.08f, 0.10f, 0.14f), new Color(1f, 0.84f, 0.30f), 2, 3, 2));

            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            row.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            row.OffsetLeft = 3; row.OffsetRight = -3;
            row.AddThemeConstantOverride("separation", 4);
            row.AddChild(new TextureRect
            {
                Texture = SpriteVault.IconCmdCrown,
                CustomMinimumSize = new Vector2(28, 28),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
            var col = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            col.AddThemeConstantOverride("separation", 0);
            _reviveCardTitle = new Label { Text = "0/3", MouseFilter = Control.MouseFilterEnum.Ignore, ClipText = true };
            _reviveCardTitle.AddThemeFontOverride("font", _fontBold); _reviveCardTitle.AddThemeFontSizeOverride("font_size", 11);
            _reviveCardTitle.AddThemeColorOverride("font_color", new Color(0.98f, 0.96f, 0.90f));
            _reviveCardSub = new Label { Text = "Heroes", MouseFilter = Control.MouseFilterEnum.Ignore, ClipText = true };
            _reviveCardSub.AddThemeFontOverride("font", _fontSemi); _reviveCardSub.AddThemeFontSizeOverride("font_size", 9);
            _reviveCardSub.AddThemeColorOverride("font_color", new Color(0.62f, 0.90f, 1f));
            col.AddChild(_reviveCardTitle); col.AddChild(_reviveCardSub);
            row.AddChild(col);
            _reviveCardBtn.AddChild(row);
            AttachHudTooltipInspector(_reviveCardBtn, () =>
                ("Hero Ascension & Revival",
                 string.IsNullOrWhiteSpace(_reviveCardBtn.TooltipText) ? "Ascend Tier 2+ units into Heroes or revive fallen Heroes." : _reviveCardBtn.TooltipText,
                 SpriteVault.IconCmdCrown));
            _reviveCardBtn.Pressed += () =>
            {
                if (ConsumeSuppressedHudPress(_reviveCardBtn)) return;
                _selectedTechIsRevive = true;
                _techHasExplicitSelection = true;
                if (_world != null)
                {
                    var pf = _world.GetFaction(LocalFaction);
                    RefreshTechDetailBar(pf, pf.Race == RaceId.XenoHive ? new Color(0.14f, 0.08f, 0.18f) : new Color(0.11f, 0.13f, 0.18f));
                }
            };
            return _reviveCardBtn;
        }

        private Button MakePortraitButton(string label, UnitType ut, Color col, int minH, int fontSize, string baseTag = "", bool showIconCost = false, int compactPortrait = 24, string? subTextOverride = null)
        {
            var btn = new Button
            {
                Text = showIconCost ? "" : label,
                Icon = showIconCost ? null : SpriteVault.ForUnitType(ut),
                ExpandIcon = !showIconCost,
                ClipText = true,
                ClipContents = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                CustomMinimumSize = new Vector2(0, minH),
                FocusMode = Control.FocusModeEnum.None,
                Alignment = HorizontalAlignment.Center
            };
            btn.AddThemeConstantOverride("icon_max_width", compactPortrait);
            btn.AddThemeFontOverride("font", _fontBold); btn.AddThemeFontSizeOverride("font_size", fontSize);
            btn.AddThemeColorOverride("font_color", new Color(0.96f, 0.94f, 0.88f));
            bool isXenoUnit = GameCatalog.GetUnit(ut).IsXeno;
            btn.AddThemeStyleboxOverride("normal", MakeOrnateButtonStyle(col, false, false, 4, 2, forceXenoChitin: isXenoUnit, allowXenoCrimson: false));
            btn.AddThemeStyleboxOverride("hover", MakeOrnateButtonStyle(col, true, false, 4, 2, forceXenoChitin: isXenoUnit, allowXenoCrimson: false));
            btn.AddThemeStyleboxOverride("pressed", MakeOrnateButtonStyle(col, false, true, 4, 2, forceXenoChitin: isXenoUnit, allowXenoCrimson: false));
            btn.TooltipText = GameCatalog.GetUnitTooltip(ut);

            Label? titleLbl = null;
            Label? timberLbl = null;
            Label? oreLbl = null;
            if (showIconCost)
            {
                var spec = GameCatalog.GetUnit(ut);
                var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
                row.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                row.OffsetLeft = 3; row.OffsetRight = -3; row.OffsetTop = 2; row.OffsetBottom = -2;
                row.AddThemeConstantOverride("separation", 3);
                var pTex = SpriteVault.ForUnitType(ut);
                if (pTex != null)
                {
                    row.AddChild(new TextureRect
                    {
                        Texture = pTex,
                        CustomMinimumSize = new Vector2(compactPortrait, compactPortrait),
                        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                        MouseFilter = Control.MouseFilterEnum.Ignore
                    });
                }
                var txtCol = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                txtCol.AddThemeConstantOverride("separation", 0);
                titleLbl = new Label
                {
                    Text = label,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    ClipText = true,
                    TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                titleLbl.AddThemeFontOverride("font", _fontBold);
                titleLbl.AddThemeFontSizeOverride("font_size", fontSize);
                titleLbl.AddThemeColorOverride("font_color", new Color(0.98f, 0.96f, 0.90f));
                titleLbl.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.92f));
                titleLbl.AddThemeConstantOverride("shadow_offset_y", 1);
                txtCol.AddChild(titleLbl);
                if (!string.IsNullOrEmpty(subTextOverride))
                {
                    var sub = new Label
                    {
                        Text = subTextOverride,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        MouseFilter = Control.MouseFilterEnum.Ignore
                    };
                    sub.AddThemeFontOverride("font", _fontSemi);
                    sub.AddThemeFontSizeOverride("font_size", Math.Max(9, fontSize - 1));
                    sub.AddThemeColorOverride("font_color", new Color(1f, 0.88f, 0.48f));
                    txtCol.AddChild(sub);
                }
                else
                {
                    txtCol.AddChild(MakeCostIconRow(spec.TrainCostTimber, spec.TrainCostOre, _fontSemi, 10, Math.Max(9, fontSize - 1), true, out timberLbl, out oreLbl));
                }
                row.AddChild(txtCol);
                btn.AddChild(row);
            }

            UnitType capturedUt = ut;
            AttachHudTooltipInspector(btn, () =>
            {
                var us = GameCatalog.GetUnit(capturedUt);
                string tip = !string.IsNullOrWhiteSpace(btn.TooltipText) ? btn.TooltipText : GameCatalog.GetUnitTooltip(capturedUt);
                return ($"{us.Name} • {GameCatalog.GetUnitClassBadge(capturedUt)}", tip, SpriteVault.ForUnitPortrait(capturedUt) ?? SpriteVault.ForUnitType(capturedUt));
            });
            _trainBtns.Add(new TrainBtnRefs { UnitType = ut, Button = btn, BaseTag = baseTag, TitleLabel = titleLbl, TimberLabel = timberLbl, OreLabel = oreLbl });
            return btn;
        }

        private Button MakeTabBtn(HBoxContainer row, string label, int tabIdx, Texture2D? icon = null)
        {
            var b = MakeButton(label, new Color(0.60f, 0.68f, 0.80f), 44, 11, icon, 16);
            b.CustomMinimumSize = new Vector2(0, 44);
            _drawerCompactBtns.Add((b, 30f, 44f));
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.Pressed += () => SwitchDrawerTab(tabIdx);
            row.AddChild(b); return b;
        }

        private void AddMountBtn(HBoxContainer row, string label, UnitType ut, Color col)
        {
            string tpl = $"{label}{{C}}";
            var b = MakePortraitButton(label, ut, col, 44, 10, tpl, showIconCost: true, compactPortrait: 20);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _drawerCompactBtns.Add((b, 38f, 44f));
            b.Pressed += () => { if (ConsumeSuppressedHudPress(b)) return; HideHudInfoPopover(); OnOrderMountCavalry?.Invoke(ut); };
            row.AddChild(b);
        }

        private void AddSpeedBtn(HBoxContainer row, string label, float speed)
        {
            bool isPause = speed == 0f;
            var b = MakeButton(label, isPause ? new Color(0.68f, 0.72f, 0.82f) : new Color(0.54f, 0.56f, 0.64f), 44, isPause ? 13 : 11);
            if (isPause) b.CustomMinimumSize = new Vector2(36, 44);
            b.Pressed += () => OnSetSimSpeed?.Invoke(speed);
            _speedBtns[speed] = b; row.AddChild(b);
        }

        private void AddEvolveBtn(HBoxContainer row, string label, UnitType ut, BuildingType bt, Color col)
        {
            string tag = ut switch { UnitType.Footman => "M", UnitType.Archer => "R", UnitType.Acolyte => "SUP", _ => "" };
            string tpl = $"{label}{{C}} [{tag}]";
            var b = MakePortraitButton($"{label} [{tag}]", ut, col, 44, 10, tpl, showIconCost: true, compactPortrait: 20);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _drawerCompactBtns.Add((b, 34f, 44f));
            b.Pressed += () => { if (ConsumeSuppressedHudPress(b)) return; HideHudInfoPopover(); OnEvolveByBuildingType?.Invoke(bt); }; row.AddChild(b);
        }

        private void AddCrossBtn(HBoxContainer row, string label, UnitType ut, Color col)
        {
            string mode = ut switch { UnitType.Warden => "M+R", UnitType.Templar => "M+A", UnitType.Spellbow => "R+A", _ => "3A" };
            string tpl = $"{label}{{C}} [{mode}]";
            var b = MakePortraitButton($"{label} [{mode}]", ut, col, 44, 10, tpl, showIconCost: true, compactPortrait: 20, subTextOverride: ut == UnitType.Champion ? "All 3 Arts" : null);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _drawerCompactBtns.Add((b, 34f, 44f));
            b.Pressed += () => { if (ConsumeSuppressedHudPress(b)) return; HideHudInfoPopover(); OnCrossTrainUnit?.Invoke(ut); }; row.AddChild(b);
        }

        private Label AddDutyCard(GridContainer grid, string title, WorkerDuty duty, Color tint, Texture2D? icon = null)
        {
            var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _dutyCardPanels.Add((card, tint));
            card.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.06f, 0.075f, 0.115f, 0.94f), new Color(tint.R * 0.65f, tint.G * 0.65f, tint.B * 0.65f, 0.65f), 1, 8, 6));
            var vb = new VBoxContainer(); vb.AddThemeConstantOverride("separation", 6);
            var hdr = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; hdr.AddThemeConstantOverride("separation", 6);
            if (icon != null)
            {
                hdr.AddChild(new TextureRect
                {
                    Texture = icon,
                    CustomMinimumSize = new Vector2(24, 24),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
            }
            var lbl = MakeStatLabel(title, tint); lbl.AddThemeFontSizeOverride("font_size", 12);
            lbl.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var val = MakeStatLabel("0/0", Colors.White); val.AddThemeFontSizeOverride("font_size", 13);
            val.HorizontalAlignment = HorizontalAlignment.Right;
            ApplyTabularFont(val);
            hdr.AddChild(lbl); hdr.AddChild(val);
            vb.AddChild(hdr);
            var btns = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; btns.AddThemeConstantOverride("separation", 6);
            var minus = MakeButton("-", new Color(0.76f, 0.50f, 0.48f), 44, 18);
            minus.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _drawerCompactBtns.Add((minus, 36f, 44f));
            minus.TooltipText = $"Decrease target {title} workers";
            minus.Pressed += () => OnAdjustDuty?.Invoke(duty, -1);
            var plus = MakeButton("+", new Color(0.50f, 0.80f, 0.56f), 44, 18);
            plus.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _drawerCompactBtns.Add((plus, 36f, 44f));
            plus.TooltipText = $"Increase target {title} workers";
            plus.Pressed += () => OnAdjustDuty?.Invoke(duty, 1);
            btns.AddChild(minus); btns.AddChild(plus);
            vb.AddChild(btns);
            card.AddChild(vb);
            grid.AddChild(card);
            return val;
        }

        private void SwitchDrawerTab(int tab)
        {
            ResetHudTooltipState();
            _activeTab = Math.Clamp(tab, 0, 4);
            _savedDrawerTab = _activeTab;
            bool isXeno = _world?.GetFaction(LocalFaction).Race == RaceId.XenoHive;
            _tabBuild.Visible = tab == 0;
            _tabTrain.Visible = tab == 1 && !isXeno;
            _tabXenoTrain.Visible = tab == 1 && isXeno;
            _tabElite.Visible = tab == 2 && !isXeno;
            if (_tabXenoElite != null) _tabXenoElite.Visible = tab == 2 && isXeno;
            _tabTech.Visible = tab == 3;
            _tabDuties.Visible = tab == 4;

            var elLbl = _tabEliteBtn.GetChildCount() > 0 && _tabEliteBtn.GetChild(0).GetChildCount() > 0
                ? _tabEliteBtn.GetChild(0).GetChild(0).GetNodeOrNull<Label>("BtnLabel") : null;
            if (elLbl != null) elLbl.Text = isXeno ? "HIVE" : "ELITE";
            if (_drawerPanel != null && GetViewport() != null)
            {
                float swVpW = GetViewport().GetVisibleRect().Size.X;
                if (_compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || swVpW < 1040f)
                    ApplyResponsiveBottomLayout();
            }

            ApplyTabStyle(_tabBuildBtn, tab == 0);
            ApplyTabStyle(_tabTrainBtn, tab == 1);
            ApplyTabStyle(_tabEliteBtn, tab == 2);
            ApplyTabStyle(_tabTechBtn, tab == 3);
            ApplyTabStyle(_tabDutiesBtn, tab == 4);
        }

        private void SetTabBadge(Button btn, bool activeBadge, string baseLabel)
        {
            if (!_tabLabelCache.TryGetValue(btn, out var lbl) || !IsInstanceValid(lbl))
            {
                lbl = btn.GetChildCount() > 0 && btn.GetChild(0).GetChildCount() > 0
                    ? btn.GetChild(0).GetChild(0).GetNodeOrNull<Label>("BtnLabel") : null;
                if (lbl == null) return;
                _tabLabelCache[btn] = lbl;
            }
            string desired = activeBadge ? $"{baseLabel} •" : baseLabel;
            if (lbl.Text != desired) lbl.Text = desired;
        }

        private static void ApplyTabStyle(Button btn, bool active)
        {
            Color bg = _hudIsXeno
                ? (active ? new Color(0.58f, 0.32f, 0.94f) : new Color(0.24f, 0.20f, 0.34f))
                : (active ? new Color(0.86f, 0.68f, 0.28f) : new Color(0.28f, 0.32f, 0.42f));
            btn.AddThemeStyleboxOverride("normal", MakeOrnateButtonStyle(bg, active, false, 6, 4));
            btn.AddThemeStyleboxOverride("hover", MakeOrnateButtonStyle(bg, true, false, 6, 4));
            btn.Modulate = _hudIsXeno
                ? (active ? new Color(1.18f, 1.36f, 1.12f) : new Color(0.66f, 0.62f, 0.78f))
                : (active ? new Color(1.06f, 1.0f, 0.88f) : new Color(0.82f, 0.84f, 0.90f));
            var lbl = btn.GetChildCount() > 0 && btn.GetChild(0).GetChildCount() > 0
                ? btn.GetChild(0).GetChild(0).GetNodeOrNull<Label>("BtnLabel") : null;
            if (lbl != null)
            {
                lbl.AddThemeColorOverride("font_color", _hudIsXeno
                    ? (active ? new Color(0.86f, 1.0f, 0.56f) : new Color(0.82f, 0.84f, 0.90f))
                    : (active ? new Color(1.0f, 0.96f, 0.78f) : new Color(0.84f, 0.86f, 0.92f)));
            }
        }

        private static StyleBox MakeAppleSheetStyle(int padH = 24, int padV = 20)
        {
            if (SpriteVault.UiSheetOrnate != null)
            {
                return new StyleBoxTexture
                {
                    Texture = SpriteVault.UiSheetOrnate,
                    TextureMarginLeft = 32,
                    TextureMarginRight = 32,
                    TextureMarginTop = 32,
                    TextureMarginBottom = 32,
                    AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.Stretch,
                    AxisStretchVertical = StyleBoxTexture.AxisStretchMode.Stretch,
                    ModulateColor = new Color(1f, 1f, 1f, 0.985f),
                    ContentMarginLeft = padH,
                    ContentMarginRight = padH,
                    ContentMarginTop = padV,
                    ContentMarginBottom = padV
                };
            }
            return new StyleBoxFlat
            {
                BgColor = new Color(0.062f, 0.072f, 0.102f, 0.96f),
                BorderColor = new Color(0.88f, 0.74f, 0.38f, 0.54f),
                BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
                CornerRadiusTopLeft = 18, CornerRadiusTopRight = 18, CornerRadiusBottomLeft = 18, CornerRadiusBottomRight = 18,
                ShadowColor = new Color(0f, 0f, 0f, 0.55f),
                ShadowSize = 20,
                ContentMarginLeft = padH, ContentMarginRight = padH, ContentMarginTop = padV, ContentMarginBottom = padV
            };
        }

        private static StyleBoxFlat MakeAppleGroupCardStyle(int padH = 16, int padV = 12) => new()
        {
            BgColor = new Color(0.105f, 0.118f, 0.160f, 0.92f),
            BorderColor = new Color(1f, 1f, 1f, 0.09f),
            BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
            CornerRadiusTopLeft = 14, CornerRadiusTopRight = 14, CornerRadiusBottomLeft = 14, CornerRadiusBottomRight = 14,
            ContentMarginLeft = padH, ContentMarginRight = padH, ContentMarginTop = padV, ContentMarginBottom = padV
        };

        private static ColorRect MakeAppleDivider() => new()
        {
            CustomMinimumSize = new Vector2(0, 1),
            Color = new Color(1f, 1f, 1f, 0.08f),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };

        private Label MakeAppleSectionLabel(string text)
        {
            var lbl = new Label { Text = "  " + text.ToUpperInvariant() };
            lbl.AddThemeFontOverride("font", _fontBold);
            lbl.AddThemeFontSizeOverride("font_size", 12);
            lbl.AddThemeColorOverride("font_color", new Color(0.72f, 0.77f, 0.86f));
            return lbl;
        }

        private static StyleBoxFlat MakeAppleBtnBox(Color bg, Color border, int bw, int padH = 14, int padV = 8, int radius = 12) => new()
        {
            BgColor = bg, BorderColor = border,
            BorderWidthLeft = bw, BorderWidthRight = bw, BorderWidthTop = bw, BorderWidthBottom = bw,
            CornerRadiusTopLeft = radius, CornerRadiusTopRight = radius, CornerRadiusBottomLeft = radius, CornerRadiusBottomRight = radius,
            ContentMarginLeft = padH, ContentMarginRight = padH, ContentMarginTop = padV, ContentMarginBottom = padV
        };

        private static ImageTexture? _btnTexNormal;
        private static ImageTexture? _btnTexHover;
        private static ImageTexture? _btnTexPressed;
        private static ImageTexture? _btnTexPrimary;
        private static ImageTexture? _btnTexPrimaryHover;

        private static ImageTexture BuildModernButtonTexture(int size, bool primary, bool hovered, bool pressed)
        {
            var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
            const float insetX = 1.5f;
            const float insetTop = 1.0f;
            const float insetBot = 2.5f;
            const float radius = 12f;
            float cx = (size - 1) * 0.5f;
            float cy = insetTop + (size - insetTop - insetBot - 1) * 0.5f;
            float hx = (size - 1) * 0.5f - insetX - radius;
            float hy = (size - insetTop - insetBot - 1) * 0.5f - radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = MathF.Abs(x - cx) - hx;
                    float py = MathF.Abs(y - cy) - hy;
                    float qx = MathF.Max(px, 0f);
                    float qy = MathF.Max(py, 0f);
                    float sd = MathF.Sqrt(qx * qx + qy * qy) + MathF.Min(MathF.Max(px, py), 0f) - radius;

                    if (sd > 0.6f)
                    {
                        // Soft bottom elevation drop shadow
                        float spy = MathF.Abs((y - 2.0f) - cy) - hy;
                        float sqy = MathF.Max(spy, 0f);
                        float ssd = MathF.Sqrt(qx * qx + sqy * sqy) + MathF.Min(MathF.Max(px, spy), 0f) - radius;
                        if (ssd < 2.2f && !pressed)
                        {
                            float sa = Math.Clamp(1f - MathF.Max(0f, ssd) / 2.2f, 0f, 1f) * 0.34f;
                            img.SetPixel(x, y, new Color(0f, 0f, 0f, sa));
                        }
                        else
                        {
                            img.SetPixel(x, y, Colors.Transparent);
                        }
                        continue;
                    }

                    float aa = Math.Clamp(0.6f - sd, 0f, 1f);
                    float v = Math.Clamp((y - insetTop) / MathF.Max(1f, size - insetTop - insetBot), 0f, 1f);

                    float lum;
                    if (pressed)
                    {
                        lum = 0.72f + v * 0.16f;
                    }
                    else
                    {
                        float top = primary ? 1.24f : 1.16f;
                        float mid = primary ? 1.00f : 0.94f;
                        float bot = primary ? 0.78f : 0.74f;
                        float gloss = v < 0.38f
                            ? Mathf.Lerp(top, mid, v / 0.38f)
                            : Mathf.Lerp(mid, bot, (v - 0.38f) / 0.62f);
                        lum = gloss + (hovered ? 0.10f : 0f);
                    }

                    // Crisp metallic rim border & subtle top specular glass highlight
                    if (sd > -1.35f)
                    {
                        float bLum = (primary || hovered) ? 1.38f : 1.18f;
                        if (pressed) bLum = 0.88f;
                        float mix = v < 0.5f ? 1f : Mathf.Lerp(1f, 0.72f, (v - 0.5f) * 2f);
                        float r = Math.Clamp(bLum * mix, 0f, 1f);
                        float g = Math.Clamp(bLum * mix * ((primary || hovered) ? 0.96f : 0.99f), 0f, 1f);
                        float b = Math.Clamp(bLum * mix * ((primary || hovered) ? 0.84f : 1.02f), 0f, 1f);
                        img.SetPixel(x, y, new Color(r, g, b, aa));
                    }
                    else if (!pressed && sd > -2.5f && v < 0.35f)
                    {
                        float rim = Math.Clamp(lum + 0.22f * (1f - v / 0.35f), 0f, 1f);
                        img.SetPixel(x, y, new Color(rim, rim, rim, aa));
                    }
                    else
                    {
                        float c = Math.Clamp(lum, 0f, 1f);
                        img.SetPixel(x, y, new Color(c, c, c, aa));
                    }
                }
            }
            return ImageTexture.CreateFromImage(img);
        }

        private static Texture2D? PickAaaButtonTexture(Color tint, bool primary, bool forceXenoChitin = false, bool allowXenoCrimson = true)
        {
            if (SpriteVault.UiBtnCrownGold == null) return null;
            bool isGold = tint.R > 0.56f && tint.G > 0.38f && tint.B < 0.38f;
            bool isCrimson = !isGold && tint.R > tint.G + 0.14f && tint.R > tint.B + 0.14f;
            bool isEmerald = tint.G > tint.R + 0.08f && tint.G > tint.B + 0.04f;
            bool isArcane = tint.B > tint.G + 0.10f && tint.R > 0.24f && tint.R > tint.G * 0.85f;
            if (forceXenoChitin && SpriteVault.UiBtnXenoChitin != null)
                return (allowXenoCrimson && isCrimson) ? (SpriteVault.UiBtnCrownCrimson ?? SpriteVault.UiBtnXenoChitin) : SpriteVault.UiBtnXenoChitin;

            if (isGold || (primary && !isCrimson && !isEmerald && !isArcane && tint.R > tint.B + 0.08f))
                return SpriteVault.UiBtnCrownGold;
            if (isCrimson)
                return SpriteVault.UiBtnCrownCrimson ?? SpriteVault.UiBtnCrownGold;
            if (isEmerald)
                return SpriteVault.UiBtnCrownEmerald ?? SpriteVault.UiBtnCrownGold;
            if (isArcane)
                return (_hudIsXeno && SpriteVault.UiBtnXenoChitin != null) ? SpriteVault.UiBtnXenoChitin : (SpriteVault.UiBtnCrownArcane ?? SpriteVault.UiBtnCrownSteel);
            return SpriteVault.UiBtnCrownSteel ?? SpriteVault.UiBtnCrownGold;
        }

        private static StyleBoxTexture MakeModernButtonStyle(Color tint, bool primary = false, bool hovered = false, bool pressed = false, int padH = 14, int padV = 8, bool forceXenoChitin = false, bool allowXenoCrimson = true)
        {
            Texture2D? aaaTex = PickAaaButtonTexture(tint, primary, forceXenoChitin, allowXenoCrimson);
            ulong texKey = aaaTex != null ? aaaTex.GetInstanceId() : 0UL;
            int flags = (primary ? 1 : 0) | (hovered ? 2 : 0) | (pressed ? 4 : 0) | ((padH & 63) << 4) | ((padV & 63) << 10) | (forceXenoChitin ? (1 << 16) : 0) | (allowXenoCrimson ? (1 << 17) : 0);
            uint tintKey = aaaTex != null ? 0U : tint.ToRgba32();
            var cacheKey = (texKey, tintKey, flags);
            if (_modernBtnStyleCache.TryGetValue(cacheKey, out var cached)) return cached;

            StyleBoxTexture style;
            if (aaaTex != null)
            {
                Color stateMod = pressed
                    ? new Color(0.78f, 0.76f, 0.80f, 0.99f)
                    : (hovered ? new Color(1.14f, 1.11f, 1.04f, 1f) : new Color(0.98f, 0.98f, 0.98f, 0.98f));
                style = new StyleBoxTexture
                {
                    Texture = aaaTex,
                    TextureMarginLeft = 22,
                    TextureMarginRight = 22,
                    TextureMarginTop = 16,
                    TextureMarginBottom = 16,
                    AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.Stretch,
                    AxisStretchVertical = StyleBoxTexture.AxisStretchMode.Stretch,
                    ModulateColor = stateMod,
                    ContentMarginLeft = padH,
                    ContentMarginRight = padH,
                    ContentMarginTop = padV,
                    ContentMarginBottom = padV
                };
            }
            else
            {
                ImageTexture tex;
                if (pressed)
                    tex = _btnTexPressed ??= BuildModernButtonTexture(64, false, false, true);
                else if (primary && hovered)
                    tex = _btnTexPrimaryHover ??= BuildModernButtonTexture(64, true, true, false);
                else if (primary)
                    tex = _btnTexPrimary ??= BuildModernButtonTexture(64, true, false, false);
                else if (hovered)
                    tex = _btnTexHover ??= BuildModernButtonTexture(64, false, true, false);
                else
                    tex = _btnTexNormal ??= BuildModernButtonTexture(64, false, false, false);

                Color mod = tint;
                mod.A = Math.Clamp(tint.A < 0.92f ? 0.96f : tint.A, 0.85f, 1f);
                style = new StyleBoxTexture
                {
                    Texture = tex,
                    TextureMarginLeft = 16,
                    TextureMarginRight = 16,
                    TextureMarginTop = 16,
                    TextureMarginBottom = 16,
                    AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.Stretch,
                    AxisStretchVertical = StyleBoxTexture.AxisStretchMode.Stretch,
                    ModulateColor = mod,
                    ContentMarginLeft = padH,
                    ContentMarginRight = padH,
                    ContentMarginTop = padV,
                    ContentMarginBottom = padV
                };
            }
            if (_modernBtnStyleCache.Count < 512) _modernBtnStyleCache[cacheKey] = style;
            return style;
        }

        private Button MakeAppleButton(string text, Color accentBg, int minHeight = 48, int fontSize = 15, bool primary = false, Texture2D? icon = null, int iconSize = 20)
        {
            var btn = new Button
            {
                Text = icon == null ? text : "",
                ClipText = icon == null,
                ClipContents = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                CustomMinimumSize = new Vector2(0, minHeight),
                FocusMode = Control.FocusModeEnum.None
            };
            btn.AddThemeFontOverride("font", _fontBold);
            btn.AddThemeFontSizeOverride("font_size", fontSize);
            btn.AddThemeColorOverride("font_color", new Color(0.99f, 0.97f, 0.93f));
            btn.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.90f));
            btn.AddThemeConstantOverride("shadow_offset_y", 1);
            btn.AddThemeColorOverride("font_disabled_color", new Color(0.60f, 0.63f, 0.70f));
            btn.AddThemeStyleboxOverride("normal", MakeModernButtonStyle(accentBg, primary, false, false, 16, 8));
            btn.AddThemeStyleboxOverride("hover", MakeModernButtonStyle(accentBg.Lightened(0.08f), primary, true, false, 16, 8));
            btn.AddThemeStyleboxOverride("pressed", MakeModernButtonStyle(accentBg.Darkened(0.10f), primary, false, true, 16, 8));
            btn.AddThemeStyleboxOverride("disabled", MakeAppleBtnBox(new Color(0.12f, 0.13f, 0.17f, 0.78f), new Color(1f, 1f, 1f, 0.08f), 1, 16, 8, 8));

            if (icon != null)
            {
                int longestLine = 0;
                foreach (string line in text.Split('\n'))
                    if (line.Length > longestLine) longestLine = line.Length;
                float estW = iconSize + 10f + longestLine * (fontSize * 0.64f) + 38f;
                btn.CustomMinimumSize = new Vector2(MathF.Ceiling(estW), minHeight);

                var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
                center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                center.OffsetLeft = 8; center.OffsetRight = -8; center.OffsetTop = 3; center.OffsetBottom = -3;
                var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
                row.AddThemeConstantOverride("separation", 8);
                row.AddChild(new TextureRect
                {
                    Texture = icon,
                    CustomMinimumSize = new Vector2(iconSize, iconSize),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
                var lbl = new Label
                {
                    Name = "BtnLabel",
                    Text = text,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                lbl.AddThemeFontOverride("font", _fontBold);
                lbl.AddThemeFontSizeOverride("font_size", fontSize);
                lbl.AddThemeColorOverride("font_color", new Color(0.99f, 0.97f, 0.93f));
                lbl.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.90f));
                lbl.AddThemeConstantOverride("shadow_offset_y", 1);
                row.AddChild(lbl);
                center.AddChild(row);
                btn.AddChild(center);
            }
            return btn;
        }

        private PanelContainer CreateSegmentedControl(string[] labels, Action<int> onSelected, out Button[] buttons, int height = 44, int fontSize = 14)
        {
            var tray = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            tray.AddThemeStyleboxOverride("panel", MakeAppleBtnBox(new Color(0.036f, 0.042f, 0.064f, 0.96f), new Color(1f, 1f, 1f, 0.08f), 1, 4, 4, 12));
            var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            row.AddThemeConstantOverride("separation", 4);
            buttons = new Button[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                var b = new Button
                {
                    Text = labels[i],
                    ClipText = true,
                    TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                    CustomMinimumSize = new Vector2(0, height),
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                    FocusMode = Control.FocusModeEnum.None
                };
                b.AddThemeFontOverride("font", _fontBold);
                b.AddThemeFontSizeOverride("font_size", fontSize);
                b.Pressed += () => onSelected(idx);
                buttons[i] = b;
                row.AddChild(b);
            }
            tray.AddChild(row);
            StyleSegmentedControl(buttons, 0, new Color(0.84f, 0.64f, 0.24f));
            return tray;
        }

        private static void StyleSegmentedControl(Button[] buttons, int activeIdx, Color activeTint)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                var b = buttons[i];
                if (b == null) continue;
                bool active = i == activeIdx;
                if (active)
                {
                    b.AddThemeStyleboxOverride("normal", MakeModernButtonStyle(activeTint, true, false, false, 10, 6));
                    b.AddThemeStyleboxOverride("hover", MakeModernButtonStyle(activeTint.Lightened(0.08f), true, true, false, 10, 6));
                    b.AddThemeStyleboxOverride("pressed", MakeModernButtonStyle(activeTint.Darkened(0.08f), true, false, true, 10, 6));
                    b.AddThemeColorOverride("font_color", new Color(1f, 0.98f, 0.90f));
                    b.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.90f));
                    b.AddThemeConstantOverride("shadow_offset_y", 1);
                }
                else
                {
                    b.AddThemeStyleboxOverride("normal", MakeAppleBtnBox(Colors.Transparent, Colors.Transparent, 0, 10, 6, 9));
                    b.AddThemeStyleboxOverride("hover", MakeAppleBtnBox(new Color(1f, 1f, 1f, 0.09f), Colors.Transparent, 0, 10, 6, 9));
                    b.AddThemeStyleboxOverride("pressed", MakeAppleBtnBox(new Color(1f, 1f, 1f, 0.15f), Colors.Transparent, 0, 10, 6, 9));
                    b.AddThemeColorOverride("font_color", new Color(0.80f, 0.84f, 0.90f));
                }
            }
        }

        private static void SetIconButtonLabel(Button btn, string text)
        {
            var lbl = btn.FindChild("BtnLabel", true, false) as Label;
            if (lbl != null)
            {
                btn.Text = "";
                lbl.Text = text;
            }
            else
            {
                btn.Text = text;
            }
        }

        private static void ApplyToggleStyle(Button btn, Color baseTint, bool selected, bool useXenoChitin = false)
        {
            if (SpriteVault.UiBtnCrownGold != null)
            {
                bool isPurple = baseTint.R > baseTint.G + 0.10f && baseTint.B > baseTint.G + 0.14f && baseTint.B >= baseTint.R;
                bool isCrimson = !isPurple && baseTint.R > baseTint.G + 0.16f && baseTint.R > baseTint.B + 0.08f;
                Texture2D tex = (useXenoChitin && SpriteVault.UiBtnXenoChitin != null)
                    ? SpriteVault.UiBtnXenoChitin
                    : (selected
                        ? (isPurple
                            ? (SpriteVault.UiBtnCrownArcane ?? SpriteVault.UiBtnXenoChitin ?? SpriteVault.UiBtnCrownGold)
                            : (isCrimson ? (SpriteVault.UiBtnCrownCrimson ?? SpriteVault.UiBtnCrownGold) : SpriteVault.UiBtnCrownGold))
                        : (SpriteVault.UiBtnCrownSteel ?? SpriteVault.UiBtnCrownGold));
                Color normMod = (useXenoChitin && SpriteVault.UiBtnXenoChitin != null)
                    ? (selected ? (isCrimson ? new Color(1.32f, 0.88f, 1.18f, 1f) : new Color(1.18f, 1.10f, 1.28f, 1f)) : new Color(0.66f, 0.62f, 0.74f, 0.95f))
                    : (selected ? new Color(1.06f, 1.03f, 0.98f, 1f) : new Color(0.62f, 0.66f, 0.74f, 0.95f));
                var normal = MakeDirectAaaStyle(tex, normMod, 12, 4);
                var hover = MakeDirectAaaStyle(tex, selected ? new Color(1.16f, 1.12f, 1.04f, 1f) : new Color(0.86f, 0.90f, 0.98f, 1f), 12, 4);
                var pressed = MakeDirectAaaStyle(tex, new Color(0.76f, 0.74f, 0.78f, 1f), 12, 4);
                btn.AddThemeStyleboxOverride("normal", normal);
                btn.AddThemeStyleboxOverride("hover", hover);
                btn.AddThemeStyleboxOverride("pressed", pressed);
                btn.AddThemeColorOverride("font_color", selected ? new Color(1f, 0.99f, 0.92f) : new Color(0.78f, 0.83f, 0.90f));
                btn.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.92f));
                btn.AddThemeConstantOverride("shadow_offset_y", 1);
                btn.Modulate = Colors.White;
                return;
            }
            Color bg = selected ? baseTint.Lightened(0.22f) : new Color(baseTint.R * 0.42f + 0.08f, baseTint.G * 0.42f + 0.08f, baseTint.B * 0.42f + 0.10f, 0.95f);
            btn.AddThemeStyleboxOverride("normal", MakeModernButtonStyle(bg, selected, false, false, 12, 6));
            btn.AddThemeStyleboxOverride("hover", MakeModernButtonStyle(bg.Lightened(0.10f), selected, true, false, 12, 6));
            btn.AddThemeStyleboxOverride("pressed", MakeModernButtonStyle(bg.Darkened(0.10f), selected, false, true, 12, 6));
            btn.AddThemeColorOverride("font_color", selected ? new Color(1f, 0.97f, 0.84f) : new Color(0.84f, 0.88f, 0.94f));
            btn.Modulate = Colors.White;
        }

        private static readonly Dictionary<(ulong TexId, uint ModRgba, int PadH, int PadV), StyleBoxTexture> _directAaaStyleCache = new();

        private static StyleBoxTexture MakeDirectAaaStyle(Texture2D tex, Color mod, int padH, int padV)
        {
            var key = (tex.GetInstanceId(), mod.ToRgba32(), padH, padV);
            if (_directAaaStyleCache.TryGetValue(key, out var cached)) return cached;
            var sb = new StyleBoxTexture
            {
                Texture = tex,
                TextureMarginLeft = 22,
                TextureMarginRight = 22,
                TextureMarginTop = 16,
                TextureMarginBottom = 16,
                AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.Stretch,
                AxisStretchVertical = StyleBoxTexture.AxisStretchMode.Stretch,
                ModulateColor = mod,
                ContentMarginLeft = padH,
                ContentMarginRight = padH,
                ContentMarginTop = padV,
                ContentMarginBottom = padV
            };
            if (_directAaaStyleCache.Count < 128) _directAaaStyleCache[key] = sb;
            return sb;
        }

        private (Label Title, Label? Sub) AddModalHeader(VBoxContainer box, string title, string subtitle, Color accent)
        {
            var t = new Label { Text = title, HorizontalAlignment = HorizontalAlignment.Center };
            t.AddThemeFontOverride("font", _fontTitle);
            t.AddThemeFontSizeOverride("font_size", 26);
            t.AddThemeColorOverride("font_color", accent);
            box.AddChild(t);
            _modalHeaderTitles.Add(t);
            Label? s = null;
            if (!string.IsNullOrEmpty(subtitle))
            {
                s = new Label { Text = subtitle, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                s.AddThemeFontOverride("font", _fontSemi);
                s.AddThemeFontSizeOverride("font_size", 13);
                s.AddThemeColorOverride("font_color", new Color(0.70f, 0.76f, 0.85f));
                box.AddChild(s);
            }
            if (SpriteVault.UiCrestDivider != null)
            {
                box.AddChild(new TextureRect
                {
                    Texture = SpriteVault.UiCrestDivider,
                    CustomMinimumSize = new Vector2(0, 22),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
            }
            else
            {
                box.AddChild(new ColorRect { CustomMinimumSize = new Vector2(0, 1), Color = new Color(accent.R, accent.G, accent.B, 0.30f), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
            }
            return (t, s);
        }

        private static ImageTexture? _sliderKnobNormal;
        private static ImageTexture? _sliderKnobHighlight;

        private static ImageTexture BuildSliderKnobTexture(int size, bool highlight)
        {
            var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
            float c = (size - 1) * 0.5f;
            float r = size * 0.44f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d > r + 1.0f) { img.SetPixel(x, y, Colors.Transparent); continue; }
                    float aa = Math.Clamp(r + 1.0f - d, 0f, 1f);
                    float nx = dx / r;
                    float ny = dy / r;
                    float spec = MathF.Max(0f, -(nx * 0.45f + ny * 0.65f));
                    Color col;
                    if (d > r - 2.2f)
                    {
                        col = highlight ? new Color(1f, 0.94f, 0.62f, aa) : new Color(0.28f, 0.20f, 0.08f, aa);
                    }
                    else if (d > r - 4.0f)
                    {
                        col = highlight ? new Color(0.98f, 0.80f, 0.30f, aa) : new Color(0.76f, 0.58f, 0.22f, aa);
                    }
                    else
                    {
                        Color inner = highlight ? new Color(1f, 0.86f, 0.36f, aa) : new Color(0.94f, 0.72f, 0.24f, aa);
                        float lift = 0.28f * spec;
                        col = new Color(Math.Clamp(inner.R + lift, 0f, 1f), Math.Clamp(inner.G + lift * 0.85f, 0f, 1f), Math.Clamp(inner.B + lift * 0.5f, 0f, 1f), aa);
                    }
                    img.SetPixel(x, y, col);
                }
            }
            return ImageTexture.CreateFromImage(img);
        }

        /// <summary>
        /// Touch-first gold HSlider that directly processes InputEventScreenTouch/Drag
        /// (essential because project.godot sets pointing/emulate_mouse_from_touch=false)
        /// alongside desktop mouse input, with a large beveled knob and thick track.
        /// </summary>
        private sealed partial class TouchGoldSlider : HSlider
        {
            private bool _pointerDragging;
            private int _activeTouchId = -1;
            public event Action<double>? OnCommitValue;

            public TouchGoldSlider()
            {
                Scrollable = false;
                FocusMode = FocusModeEnum.None;
                MouseFilter = MouseFilterEnum.Stop;
                MouseDefaultCursorShape = CursorShape.PointingHand;
            }

            public override void _Notification(int what)
            {
                if (what == (int)Node.NotificationApplicationFocusOut || what == (int)CanvasItem.NotificationVisibilityChanged)
                {
                    if (!IsVisibleInTree() || what == (int)Node.NotificationApplicationFocusOut)
                    {
                        _activeTouchId = -1;
                        _pointerDragging = false;
                    }
                }
            }

            public override void _Input(InputEvent @event)
            {
                if (_activeTouchId < 0) return;
                if (!Editable || !IsVisibleInTree())
                {
                    _activeTouchId = -1;
                    _pointerDragging = false;
                    return;
                }
                if (@event is InputEventScreenDrag sd && sd.Index == _activeTouchId)
                {
                    float lx = (GetGlobalTransformWithCanvas().AffineInverse() * sd.Position).X;
                    SetValueFromLocalX(lx);
                    GetViewport()?.SetInputAsHandled();
                }
                else if (@event is InputEventScreenTouch st && !st.Pressed && st.Index == _activeTouchId)
                {
                    float lx = (GetGlobalTransformWithCanvas().AffineInverse() * st.Position).X;
                    SetValueFromLocalX(lx);
                    _activeTouchId = -1;
                    _pointerDragging = false;
                    OnCommitValue?.Invoke(Value);
                    GetViewport()?.SetInputAsHandled();
                }
            }

            public override void _GuiInput(InputEvent @event)
            {
                if (!Editable) return;
                if (@event is InputEventScreenTouch st)
                {
                    if (st.Pressed && _activeTouchId < 0)
                    {
                        _activeTouchId = st.Index;
                        _pointerDragging = true;
                        SetValueFromLocalX(st.Position.X);
                        AcceptEvent();
                    }
                    else if (!st.Pressed && st.Index == _activeTouchId)
                    {
                        SetValueFromLocalX(st.Position.X);
                        _activeTouchId = -1;
                        _pointerDragging = false;
                        OnCommitValue?.Invoke(Value);
                        AcceptEvent();
                    }
                    return;
                }
                if (@event is InputEventScreenDrag sd && _activeTouchId == sd.Index)
                {
                    SetValueFromLocalX(sd.Position.X);
                    AcceptEvent();
                    return;
                }
                if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
                {
                    if (mb.Pressed)
                    {
                        _pointerDragging = true;
                        SetValueFromLocalX(mb.Position.X);
                    }
                    else
                    {
                        if (_pointerDragging)
                        {
                            SetValueFromLocalX(mb.Position.X);
                            _pointerDragging = false;
                            OnCommitValue?.Invoke(Value);
                        }
                    }
                    AcceptEvent();
                    return;
                }
                if (@event is InputEventMouseMotion mm && _pointerDragging)
                {
                    SetValueFromLocalX(mm.Position.X);
                    AcceptEvent();
                }
            }

            private void SetValueFromLocalX(float localX)
            {
                float knobPad = 14f;
                float usable = MathF.Max(1f, Size.X - knobPad * 2f);
                double t = Math.Clamp((localX - knobPad) / usable, 0.0, 1.0);
                double range = MaxValue - MinValue;
                if (range <= 0.000001) return;
                double next = MinValue + t * range;
                if (Step > 0.000001)
                    next = MinValue + Math.Round((next - MinValue) / Step) * Step;
                next = Math.Clamp(next, MinValue, MaxValue);
                if (Math.Abs(next - Value) > 0.0001)
                    Value = next;
            }
        }

        private TouchGoldSlider CreateTouchSlider(double minVal, double maxVal, double step, double value, float minWidth = 110f, float minHeight = 40f)
        {
            var slider = new TouchGoldSlider
            {
                MinValue = minVal,
                MaxValue = maxVal,
                Step = step,
                Value = value,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                CustomMinimumSize = new Vector2(minWidth, minHeight)
            };
            StyleGoldSlider(slider);
            _touchSliders.Add(slider);
            return slider;
        }

        private static void StyleGoldSlider(HSlider slider)
        {
            _sliderKnobNormal ??= BuildSliderKnobTexture(28, false);
            _sliderKnobHighlight ??= BuildSliderKnobTexture(32, true);
            slider.AddThemeStyleboxOverride("slider", MakePanelStyle(new Color(0.08f, 0.09f, 0.14f, 0.96f), new Color(0.62f, 0.52f, 0.30f, 0.80f), 1, 6, 5));
            slider.AddThemeStyleboxOverride("grabber_area", MakePanelStyle(new Color(0.88f, 0.66f, 0.22f, 0.98f), Colors.Transparent, 0, 6, 5));
            slider.AddThemeStyleboxOverride("grabber_area_highlight", MakePanelStyle(new Color(1f, 0.82f, 0.34f, 1f), Colors.Transparent, 0, 6, 5));
            slider.AddThemeIconOverride("grabber", _sliderKnobNormal);
            slider.AddThemeIconOverride("grabber_highlight", _sliderKnobHighlight);
            slider.AddThemeIconOverride("grabber_disabled", _sliderKnobNormal);
        }

        private sealed partial class TitleAtmosphereCanvas : Control
        {
            // Kind: 0=DragonBreathEmber, 1=RampartSpark, 2=XenoSpore, 3=MeteorSpark
            private struct Mote { public float X, Y, Vx, Vy, R, Phase, Life, MaxLife; public byte Kind; }
            private readonly Mote[] _motes = new Mote[64];
            private readonly Random _rng = new(3901);
            private float _t;
            private float _lightning;

            public TitleAtmosphereCanvas()
            {
                MouseFilter = MouseFilterEnum.Ignore;
                for (int i = 0; i < _motes.Length; i++)
                {
                    byte kind = i < 20 ? (byte)0 : (i < 34 ? (byte)1 : (i < 52 ? (byte)2 : (byte)3));
                    SpawnMote(ref _motes[i], kind, randomAge: true);
                }
            }

            private void SpawnMote(ref Mote m, byte kind, bool randomAge)
            {
                m.Kind = kind;
                m.Phase = (float)_rng.NextDouble() * MathF.Tau;
                switch (kind)
                {
                    case 0: // Roaring Dragon breath embers streaming diagonally down-right
                        m.X = 0.59f + (float)_rng.NextDouble() * 0.04f;
                        m.Y = 0.28f + (float)_rng.NextDouble() * 0.06f;
                        m.Vx = 0.075f + (float)_rng.NextDouble() * 0.065f;
                        m.Vy = 0.095f + (float)_rng.NextDouble() * 0.075f;
                        m.R = 1.6f + (float)_rng.NextDouble() * 2.8f;
                        m.MaxLife = 1.4f + (float)_rng.NextDouble() * 1.1f;
                        break;
                    case 1: // Rising catapult & castle rampart sparks
                        m.X = 0.34f + (float)_rng.NextDouble() * 0.29f;
                        m.Y = 0.50f + (float)_rng.NextDouble() * 0.22f;
                        m.Vx = (float)(_rng.NextDouble() - 0.38) * 0.022f;
                        m.Vy = -0.028f - (float)_rng.NextDouble() * 0.042f;
                        m.R = 1.4f + (float)_rng.NextDouble() * 2.2f;
                        m.MaxLife = 2.6f + (float)_rng.NextDouble() * 2.0f;
                        break;
                    case 2: // Bioluminescent emerald & violet Xeno spores along right Hive
                        m.X = 0.72f + (float)_rng.NextDouble() * 0.27f;
                        m.Y = 0.24f + (float)_rng.NextDouble() * 0.76f;
                        m.Vx = (float)(_rng.NextDouble() - 0.5) * 0.018f;
                        m.Vy = -0.020f - (float)_rng.NextDouble() * 0.032f;
                        m.R = 1.8f + (float)_rng.NextDouble() * 3.0f;
                        m.MaxLife = 3.2f + (float)_rng.NextDouble() * 2.5f;
                        break;
                    default: // Violet Starfall meteor tail sparks peeling up-right
                        m.X = 0.72f + (float)_rng.NextDouble() * 0.04f;
                        m.Y = 0.19f + (float)_rng.NextDouble() * 0.05f;
                        m.Vx = 0.065f + (float)_rng.NextDouble() * 0.055f;
                        m.Vy = -0.085f - (float)_rng.NextDouble() * 0.065f;
                        m.R = 1.5f + (float)_rng.NextDouble() * 2.4f;
                        m.MaxLife = 1.2f + (float)_rng.NextDouble() * 0.9f;
                        break;
                }
                m.Life = randomAge ? (float)_rng.NextDouble() * m.MaxLife : 0f;
                if (randomAge)
                {
                    m.X += m.Vx * m.Life;
                    m.Y += m.Vy * m.Life;
                }
            }

            public void Step(float dt, float lightning)
            {
                _t += dt;
                _lightning = lightning;
                for (int i = 0; i < _motes.Length; i++)
                {
                    _motes[i].Life += dt;
                    float sway = MathF.Sin(_t * 2.8f + _motes[i].Phase) * 0.008f;
                    _motes[i].X += (_motes[i].Vx + (_motes[i].Kind == 2 ? sway : 0f)) * dt;
                    _motes[i].Y += _motes[i].Vy * dt;
                    if (_motes[i].Life >= _motes[i].MaxLife || _motes[i].X < -0.05f || _motes[i].X > 1.05f || _motes[i].Y < -0.05f || _motes[i].Y > 1.05f)
                        SpawnMote(ref _motes[i], _motes[i].Kind, randomAge: false);
                }
                QueueRedraw();
            }

            private void DrawSoftRadialGlow(Vector2 c, float r, Color col) =>
                VisualCraft.DrawSoftGlow(this, c, r * 1.45f, col);

            private readonly Vector2[] _scrimL1 = new Vector2[4];
            private readonly Vector2[] _scrimL2 = new Vector2[4];
            private readonly Vector2[] _scrimBot = new Vector2[4];
            private static readonly Color[] ScrimL1Cols = { new(0.024f, 0.030f, 0.058f, 0.90f), new(0.024f, 0.030f, 0.058f, 0.48f), new(0.024f, 0.030f, 0.058f, 0.48f), new(0.024f, 0.030f, 0.058f, 0.90f) };
            private static readonly Color[] ScrimL2Cols = { new(0.024f, 0.030f, 0.058f, 0.48f), new(0.024f, 0.030f, 0.058f, 0f), new(0.024f, 0.030f, 0.058f, 0f), new(0.024f, 0.030f, 0.058f, 0.48f) };
            private static readonly Color[] ScrimBotCols = { new(0.02f, 0.024f, 0.045f, 0f), new(0.02f, 0.024f, 0.045f, 0f), new(0.02f, 0.024f, 0.045f, 0.46f), new(0.02f, 0.024f, 0.045f, 0.46f) };

            public override void _Draw()
            {
                Vector2 sz = Size;
                if (sz.X < 4 || sz.Y < 4) return;

                // Subtle soft pulsing atmospheric glows aligned to key-art focal points
                float dPulse = 0.72f + 0.28f * MathF.Sin(_t * 6.8f);
                DrawSoftRadialGlow(new Vector2(sz.X * 0.605f, sz.Y * 0.305f), 46f + 12f * dPulse, new Color(1f, 0.56f, 0.14f, 0.40f * dPulse));
                float cPulse = 0.75f + 0.25f * MathF.Sin(_t * 8.1f + 1.3f);
                DrawSoftRadialGlow(new Vector2(sz.X * 0.585f, sz.Y * 0.545f), 32f + 8f * cPulse, new Color(1f, 0.52f, 0.12f, 0.34f * cPulse));
                float mPulse = 0.70f + 0.30f * MathF.Sin(_t * 4.9f + 0.8f);
                DrawSoftRadialGlow(new Vector2(sz.X * 0.735f, sz.Y * 0.205f), 48f + 14f * mPulse, new Color(0.76f, 0.34f, 1f, 0.38f * mPulse));
                float xPulse = 0.66f + 0.34f * MathF.Sin(_t * 2.6f + 2.1f);
                DrawSoftRadialGlow(new Vector2(sz.X * 0.865f, sz.Y * 0.38f), 64f + 16f * xPulse, new Color(0.28f, 1f, 0.46f, 0.26f * xPulse));

                // Silky-smooth GPU-interpolated left twilight scrim (zero vertical band seams & zero per-frame allocations!)
                float maxW = sz.X * 0.56f;
                float midX = maxW * 0.46f;
                _scrimL1[0] = new Vector2(0, 0); _scrimL1[1] = new Vector2(midX, 0); _scrimL1[2] = new Vector2(midX, sz.Y); _scrimL1[3] = new Vector2(0, sz.Y);
                DrawPolygon(_scrimL1, ScrimL1Cols);
                _scrimL2[0] = new Vector2(midX, 0); _scrimL2[1] = new Vector2(maxW, 0); _scrimL2[2] = new Vector2(maxW, sz.Y); _scrimL2[3] = new Vector2(midX, sz.Y);
                DrawPolygon(_scrimL2, ScrimL2Cols);
                // Subtle bottom fade for the compact status pill
                _scrimBot[0] = new Vector2(0, sz.Y - 72f); _scrimBot[1] = new Vector2(sz.X, sz.Y - 72f); _scrimBot[2] = new Vector2(sz.X, sz.Y); _scrimBot[3] = new Vector2(0, sz.Y);
                DrawPolygon(_scrimBot, ScrimBotCols);

                // Brief cool sky flash & forked storm lightning synced to shader storm lightning
                if (_lightning > 0.02f)
                {
                    DrawRect(new Rect2(0, 0, sz.X, sz.Y * 0.55f), new Color(0.72f, 0.84f, 1f, _lightning * 0.07f));
                    if (_lightning > 0.14f)
                    {
                        float la = Math.Clamp((_lightning - 0.14f) / 0.55f, 0f, 1f);
                        Color glowCol = new(0.68f, 0.54f, 1f, la * 0.52f);
                        Color coreCol = new(0.95f, 0.97f, 1f, la * 0.88f);
                        Vector2 p0 = new(sz.X * 0.78f, 0f);
                        Vector2 p1 = new(sz.X * 0.76f, sz.Y * 0.07f);
                        Vector2 p2 = new(sz.X * 0.775f, sz.Y * 0.13f);
                        Vector2 p3 = new(sz.X * 0.74f, sz.Y * 0.24f);
                        Vector2 f1 = new(sz.X * 0.805f, sz.Y * 0.19f);
                        DrawLine(p0, p1, glowCol, 3.4f); DrawLine(p1, p2, glowCol, 3.4f); DrawLine(p2, p3, glowCol, 3.4f); DrawLine(p2, f1, glowCol, 2.6f);
                        DrawLine(p0, p1, coreCol, 1.3f); DrawLine(p1, p2, coreCol, 1.3f); DrawLine(p2, p3, coreCol, 1.3f); DrawLine(p2, f1, coreCol, 1.0f);
                    }
                }

                // 4-layer living embers, sparks, Xeno spores & Starfall meteor trail
                for (int i = 0; i < _motes.Length; i++)
                {
                    var m = _motes[i];
                    float frac = Math.Clamp(m.Life / Math.Max(0.1f, m.MaxLife), 0f, 1f);
                    float env = MathF.Sin(frac * MathF.PI);
                    float pulse = 0.55f + 0.45f * MathF.Sin(_t * 4.2f + m.Phase);
                    Vector2 mp = new(m.X * sz.X, m.Y * sz.Y);
                    Color c = m.Kind switch
                    {
                        0 => new Color(1f, 0.68f - frac * 0.30f, 0.16f, env * pulse * 0.90f),
                        1 => new Color(1f, 0.82f, 0.34f, env * pulse * 0.78f),
                        2 => (i & 1) == 0
                            ? new Color(0.36f, 0.98f, 0.48f, env * pulse * 0.72f)
                            : new Color(0.78f, 0.44f, 1f, env * pulse * 0.60f),
                        _ => new Color(0.86f, 0.48f, 1f, env * pulse * 0.88f)
                    };
                    if (m.Kind == 0 || m.Kind == 3)
                        DrawLine(mp - new Vector2(m.Vx * sz.X * 0.08f, m.Vy * sz.Y * 0.08f), mp, new Color(c.R, c.G, c.B, c.A * 0.55f), m.R * 0.85f);
                    DrawCircle(mp, m.R * (0.75f + 0.25f * pulse), c);
                }
            }
        }

        private void BuildCutsceneOverlay()
        {
            _cutsceneOverlay = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            _cutsceneOverlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _root.AddChild(_cutsceneOverlay);

            // Top letterbox bar
            var topBar = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            topBar.AnchorLeft = 0f; topBar.AnchorRight = 1f; topBar.AnchorTop = 0f; topBar.AnchorBottom = 0f;
            topBar.OffsetTop = 0; topBar.OffsetBottom = 46;
            topBar.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.01f, 0.012f, 0.022f, 0.96f), new Color(0.84f, 0.68f, 0.30f, 0.52f), 1, 12, 0));
            _cineTopTitleLbl = new Label
            {
                Text = "FORSAKEN LORDS  •  CHRONICLES OF VALENREACH",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            _cineTopTitleLbl.AddThemeFontOverride("font", _fontTitle);
            _cineTopTitleLbl.AddThemeFontSizeOverride("font_size", 13);
            _cineTopTitleLbl.AddThemeColorOverride("font_color", new Color(0.92f, 0.80f, 0.46f, 0.94f));
            topBar.AddChild(_cineTopTitleLbl);
            _cineTopBar = topBar;
            _cutsceneOverlay.AddChild(topBar);

            // Bottom cinematic dialogue bar
            _cineBotPanel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
            _cineBotPanel.AnchorLeft = 0f; _cineBotPanel.AnchorRight = 1f; _cineBotPanel.AnchorTop = 1f; _cineBotPanel.AnchorBottom = 1f;
            _cineBotPanel.OffsetLeft = 14; _cineBotPanel.OffsetRight = -14;
            _cineBotPanel.OffsetTop = -126; _cineBotPanel.OffsetBottom = -12;
            _cineBotPanel.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(new Color(0.90f, 0.88f, 0.84f, 0.98f), 40, 18, 12));
            _cutsceneOverlay.AddChild(_cineBotPanel);

            _cineRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            _cineRow.AddThemeConstantOverride("separation", 14);
            _cineBotPanel.AddChild(_cineRow);

            _cinePortFrame = new PanelContainer { CustomMinimumSize = new Vector2(82, 82), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            _cinePortFrame.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.98f), new Color(0.98f, 0.86f, 0.40f), 2, 6, 6));
            _cinePortrait = new TextureRect { CustomMinimumSize = new Vector2(68, 68), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
            _cinePortFrame.AddChild(_cinePortrait);
            _cineRow.AddChild(_cinePortFrame);

            var textCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
            textCol.AddThemeConstantOverride("separation", 4);
            _cineSpeakerLbl = new Label { Text = "COMMANDER ALDRIC", ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _cineSpeakerLbl.AddThemeFontOverride("font", _fontTitle);
            _cineSpeakerLbl.AddThemeFontSizeOverride("font_size", 16);
            _cineSpeakerLbl.AddThemeColorOverride("font_color", new Color(0.98f, 0.86f, 0.40f));
            _cineDialogueLbl = new Label { Text = "", AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(0, 44), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _cineDialogueLbl.AddThemeFontOverride("font", _fontSemi);
            _cineDialogueLbl.AddThemeFontSizeOverride("font_size", 16);
            _cineDialogueLbl.AddThemeColorOverride("font_color", new Color(0.95f, 0.94f, 0.90f));
            textCol.AddChild(_cineSpeakerLbl);
            _cineSpeakerRule = new ColorRect
            {
                Color = new Color(0.98f, 0.86f, 0.40f, 0.36f),
                CustomMinimumSize = new Vector2(0, 1),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            textCol.AddChild(_cineSpeakerRule);
            textCol.AddChild(_cineDialogueLbl);
            var cineProgTrack = new Control
            {
                CustomMinimumSize = new Vector2(0, 2),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            var cineProgBg = new ColorRect { Color = new Color(1f, 1f, 1f, 0.09f), MouseFilter = Control.MouseFilterEnum.Ignore };
            cineProgBg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            cineProgTrack.AddChild(cineProgBg);
            _cineProgressFill = new ColorRect { Color = new Color(0.98f, 0.86f, 0.40f, 0.74f), MouseFilter = Control.MouseFilterEnum.Ignore };
            _cineProgressFill.AnchorLeft = 0f; _cineProgressFill.AnchorRight = 1f; _cineProgressFill.AnchorTop = 0f; _cineProgressFill.AnchorBottom = 1f;
            cineProgTrack.AddChild(_cineProgressFill);
            textCol.AddChild(cineProgTrack);
            _cineRow.AddChild(textCol);

            _cineSkipBtn = MakeButton("SKIP\n[SPACE]", new Color(0.32f, 0.34f, 0.42f), 50, 11);
            _cineSkipBtn.CustomMinimumSize = new Vector2(88, 50);
            _cineSkipBtn.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            _cineSkipBtn.Pressed += () => { HideCutscene(); OnSkipCutscene?.Invoke(); };
            _cineRow.AddChild(_cineSkipBtn);
        }

        private void BuildTitleOverlay()
        {
            _titleOverlay = new Control { MouseFilter = Control.MouseFilterEnum.Stop };
            _titleOverlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _root.AddChild(_titleOverlay);

            // Dark backing behind covered key art
            var bgFill = new ColorRect { Color = new Color(0.024f, 0.030f, 0.055f, 1f), MouseFilter = Control.MouseFilterEnum.Ignore };
            bgFill.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _titleOverlay.AddChild(bgFill);

            // Full-bleed painted 16:9 Dragon vs Xeno Hive key art with slow Ken Burns breathing motion
            if (SpriteVault.TitleKeyArt != null)
            {
                _titleBgMat = SpriteVault.TitleKeyArtShader != null
                    ? new ShaderMaterial { Shader = SpriteVault.TitleKeyArtShader }
                    : null;
                _titleBgArt = new TextureRect
                {
                    Texture = SpriteVault.TitleKeyArt,
                    Material = _titleBgMat,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                _titleBgArt.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                _titleOverlay.AddChild(_titleBgArt);
            }

            // Left twilight gradient + ambient drifting embers & bio-spores
            _titleAtmos = new TitleAtmosphereCanvas();
            _titleAtmos.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _titleOverlay.AddChild(_titleAtmos);

            _titleMenuChrome = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            _titleMenuChrome.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _titleOverlay.AddChild(_titleMenuChrome);

            // Left-aligned Hero Command Column (only 5 clean primary choices!)
            var menuHost = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            _titleMenuHost = menuHost;
            menuHost.AnchorLeft = 0f; menuHost.AnchorRight = 0f;
            menuHost.AnchorTop = 0f; menuHost.AnchorBottom = 1f;
            menuHost.OffsetLeft = 52; menuHost.OffsetRight = 408;
            menuHost.OffsetTop = 24; menuHost.OffsetBottom = -36;
            menuHost.AddThemeConstantOverride("separation", 10);
            _titleMenuChrome.AddChild(menuHost);

            var studioRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            studioRow.AddThemeConstantOverride("separation", 10);
            if (_studioLogo != null)
            {
                _titleStudioLogo = new TextureRect
                {
                    Texture = _studioLogo,
                    CustomMinimumSize = new Vector2(40, 40),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                studioRow.AddChild(_titleStudioLogo);
            }
            var tag = new Label { Text = "WONKY WOLF GAMES", VerticalAlignment = VerticalAlignment.Center };
            tag.AddThemeFontOverride("font", _fontBold);
            tag.AddThemeFontSizeOverride("font_size", 13);
            tag.AddThemeColorOverride("font_color", new Color(0.56f, 0.90f, 1f));
            tag.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.9f));
            tag.AddThemeConstantOverride("shadow_offset_y", 1);
            studioRow.AddChild(tag);
            menuHost.AddChild(studioRow);

            var title = new Label { Text = "FORSAKEN\nLORDS" };
            _titleMainLbl = title;
            title.AddThemeFontOverride("font", _fontTitle);
            title.AddThemeFontSizeOverride("font_size", 52);
            title.AddThemeConstantOverride("line_spacing", -10);
            title.AddThemeColorOverride("font_color", new Color(0.98f, 0.85f, 0.42f));
            title.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.94f));
            title.AddThemeConstantOverride("shadow_offset_y", 3);
            menuHost.AddChild(title);

            _titleAccentRule = new ColorRect { CustomMinimumSize = new Vector2(260, 2), SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, Color = new Color(0.94f, 0.76f, 0.32f, 0.85f), MouseFilter = Control.MouseFilterEnum.Ignore };
            menuHost.AddChild(_titleAccentRule);

            var sub = new Label { Text = LoreCatalog.ChronicleSubtitle };
            _titleSubLbl = sub;
            sub.AddThemeFontOverride("font", _fontBold);
            sub.AddThemeFontSizeOverride("font_size", 13);
            sub.AddThemeColorOverride("font_color", new Color(0.94f, 0.90f, 0.80f));
            sub.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.9f));
            sub.AddThemeConstantOverride("shadow_offset_y", 1);
            menuHost.AddChild(sub);

            var hook = new Label { Text = "Medieval steel & dragons vs. the alien Xeno Hive." };
            _titleHookLbl = hook;
            hook.AddThemeFontOverride("font", _fontSemi);
            hook.AddThemeFontSizeOverride("font_size", 14);
            hook.AddThemeColorOverride("font_color", new Color(0.76f, 0.84f, 0.94f));
            hook.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.9f));
            hook.AddThemeConstantOverride("shadow_offset_y", 1);
            menuHost.AddChild(hook);

            menuHost.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4), MouseFilter = Control.MouseFilterEnum.Ignore });

            var btnCol = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            _titleBtnCol = btnCol;
            btnCol.AddThemeConstantOverride("separation", 9);

            var campBtn = MakeAppleButton("CAMPAIGN", new Color(0.78f, 0.56f, 0.14f), 54, 17, primary: true, SpriteVault.IconCmdCrown, 22);
            campBtn.CustomMinimumSize = new Vector2(304, 54);
            campBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            campBtn.TooltipText = "Play the 16-mission Iron Crown & Xeno Hive story campaign and unlock Armory cosmetics";
            campBtn.Pressed += () => { if (_onOpenCampaign != null) _onOpenCampaign(); };
            btnCol.AddChild(campBtn); _titlePrimaryBtns.Add(campBtn);

            var playBattleBtn = MakeAppleButton("PLAY BATTLE", new Color(0.80f, 0.24f, 0.20f), 54, 17, primary: true, SpriteVault.IconCmdAttack, 22);
            playBattleBtn.CustomMinimumSize = new Vector2(304, 54);
            playBattleBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            playBattleBtn.TooltipText = "Configure Skirmish, Endless Survival 2.0, or LAN Multiplayer matches";
            playBattleBtn.Pressed += () => { if (_battleSetupModal != null) OpenTopModal(_battleSetupModal); };
            btnCol.AddChild(playBattleBtn); _titlePrimaryBtns.Add(playBattleBtn);

            var loreBtn = MakeAppleButton("MANUAL & LORE", new Color(0.42f, 0.24f, 0.64f), 52, 16, primary: false, SpriteVault.IconStatMagic, 21);
            loreBtn.CustomMinimumSize = new Vector2(304, 52);
            loreBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            loreBtn.TooltipText = "Open the 6-tab Field Manual, interactive Tech Tree DAG, Bestiary & voiced Chronicles";
            loreBtn.Pressed += () => ShowLoreCodex(0);
            btnCol.AddChild(loreBtn); _titlePrimaryBtns.Add(loreBtn);

            var extraBtn = MakeAppleButton("WORKSHOP & EXTRAS", new Color(0.18f, 0.38f, 0.48f), 50, 15, primary: false, SpriteVault.IconDutyBuild, 20);
            extraBtn.CustomMinimumSize = new Vector2(304, 50);
            extraBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            extraBtn.TooltipText = "Access Tutorial Mission 0, Custom Map Editor, Replay Theater & Saved Games";
            extraBtn.Pressed += () => { if (_workshopModal != null) OpenTopModal(_workshopModal); };
            btnCol.AddChild(extraBtn); _titlePrimaryBtns.Add(extraBtn);

            if (!IsWeb)
            {
                var exitBtn = MakeAppleButton("EXIT GAME", new Color(0.44f, 0.16f, 0.16f), 46, 15);
                exitBtn.CustomMinimumSize = new Vector2(304, 46);
                exitBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
                exitBtn.TooltipText = "Save preferences and exit Forsaken Lords";
                exitBtn.Pressed += () => OnExitGame?.Invoke();
                btnCol.AddChild(exitBtn); _titlePrimaryBtns.Add(exitBtn);
            }
            menuHost.AddChild(btnCol);

            // Top-right compact version & lifetime stats pill (never overlaps left menu or bottom buttons!)
            var statsPill = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, GrowHorizontal = Control.GrowDirection.Begin };
            _titleStatsPill = statsPill;
            statsPill.AnchorLeft = 1f; statsPill.AnchorRight = 1f;
            statsPill.AnchorTop = 0f; statsPill.AnchorBottom = 0f;
            statsPill.OffsetLeft = -320f; statsPill.OffsetRight = -16f;
            statsPill.OffsetTop = 14f; statsPill.OffsetBottom = 46f;
            statsPill.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.04f, 0.05f, 0.09f, 0.78f), new Color(0.72f, 0.58f, 0.28f, 0.56f), 1, 12, 4));
            _profileStatsLbl = new Label { Text = "", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            _profileStatsLbl.AddThemeFontOverride("font", _fontSemi);
            _profileStatsLbl.AddThemeFontSizeOverride("font_size", 12);
            _profileStatsLbl.AddThemeColorOverride("font_color", new Color(0.92f, 0.86f, 0.62f));
            statsPill.AddChild(_profileStatsLbl);
            _titleMenuChrome.AddChild(statsPill);

            // Clean bottom-right 1-tap shortcuts (LOAD • SETTINGS • TUTORIAL)
            var brBar = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End, MouseFilter = Control.MouseFilterEnum.Ignore };
            _titleBottomBar = brBar;
            brBar.AnchorLeft = 0f; brBar.AnchorRight = 1f;
            brBar.AnchorTop = 1f; brBar.AnchorBottom = 1f;
            brBar.OffsetLeft = 360; brBar.OffsetRight = -16;
            brBar.OffsetTop = -58; brBar.OffsetBottom = -12;
            brBar.AddThemeConstantOverride("separation", 10);

            _quickLoadPill = MakeAppleButton("LOAD", new Color(0.18f, 0.30f, 0.46f, 0.92f), 44, 13, false, SpriteVault.IconMenuSave, 18);
            _quickLoadPill.CustomMinimumSize = new Vector2(102, 44);
            _quickLoadPill.TooltipText = "Load a saved Campaign, Skirmish, or Survival match";
            _quickLoadPill.Pressed += () => OnOpenSaveLoad?.Invoke(false);
            brBar.AddChild(_quickLoadPill);

            _titleSettingsPill = MakeAppleButton("SETTINGS", new Color(0.20f, 0.24f, 0.34f, 0.92f), 44, 13, false, SpriteVault.IconMenuSettings, 18);
            _titleSettingsPill.CustomMinimumSize = new Vector2(126, 44);
            _titleSettingsPill.TooltipText = "Adjust Audio, UI Scale, Colorblind Palette, Subtitles & Screen Shake";
            _titleSettingsPill.Pressed += () => ShowSettingsModal();
            brBar.AddChild(_titleSettingsPill);

            _quickTutPill = MakeAppleButton("TUTORIAL", new Color(0.76f, 0.56f, 0.14f, 0.94f), 44, 13, primary: true, SpriteVault.IconMenuMedals, 18);
            _quickTutPill.CustomMinimumSize = new Vector2(128, 44);
            _quickTutPill.TooltipText = "Launch interactive 5-step Tutorial Mission 0";
            _quickTutPill.Pressed += () => OnStartTutorial?.Invoke();
            brBar.AddChild(_quickTutPill);
            _titleMenuChrome.AddChild(brBar);

            // Build Sub-Modals moved cleanly off the first page
            BuildBattleSetupModal();
            BuildWorkshopModal();
            BuildLoreCodexModal();
            BuildSaveLoadModal();
        }

        private static readonly string[] BattleSetupTabLabels = { "MATCH", "ARMY", "RULES" };
        private static readonly string[] PauseTabLabels = { "GAME", "AUDIO", "DISPLAY" };
        private static readonly string[] CampaignTabLabels = { "IRON CROWN (8)", "XENO HIVE (8)", "ARMORY" };

        private void BuildBattleSetupModal()
        {
            _battleSetupModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _battleSetupModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _battleSetupModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.015f, 0.02f, 0.035f, 0.80f), Colors.Transparent, 0));
            _root.AddChild(_battleSetupModal);

            var center = new CenterContainer(); _battleSetupModal.AddChild(center);
            var card = new PanelContainer { CustomMinimumSize = new Vector2(640, 648) };
            card.AddThemeStyleboxOverride("panel", MakeAppleSheetStyle(24, 16));
            center.AddChild(card);
            RegisterResponsiveModal(card, new Vector2(640, 648), 24, 16);

            var rootBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
            rootBox.AddThemeConstantOverride("separation", 8);
            card.AddChild(rootBox);

            AddModalHeader(rootBox, "BATTLE SETUP", "Configure your match across three simple tabs", new Color(0.98f, 0.85f, 0.44f));

            var segTray = CreateSegmentedControl(BattleSetupTabLabels, SelectBattleSetupTab, out _setupTabBtns, 44, 14);
            rootBox.AddChild(segTray);

            var sumPill = new PanelContainer();
            sumPill.AddThemeStyleboxOverride("panel", MakeAppleBtnBox(new Color(0.09f, 0.11f, 0.16f, 0.92f), new Color(0.88f, 0.74f, 0.36f, 0.28f), 1, 14, 7, 10));
            _battleSummaryLbl = new Label { Text = "Twin Fords  •  Lord  •  Iron Crown vs Xeno Hive  •  Random AI", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _battleSummaryLbl.AddThemeFontOverride("font", _fontSemi);
            _battleSummaryLbl.AddThemeFontSizeOverride("font_size", 13);
            _battleSummaryLbl.AddThemeColorOverride("font_color", new Color(0.92f, 0.86f, 0.62f));
            sumPill.AddChild(_battleSummaryLbl);
            rootBox.AddChild(sumPill);

            var bodyWrap = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            bodyWrap.AddThemeConstantOverride("separation", 10);
            rootBox.AddChild(WrapScrollableBody(bodyWrap));

            // TAB 0: MATCH (Battlefield + Difficulty)
            var tabMatch = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            tabMatch.AddThemeConstantOverride("separation", 10);
            _setupTabPanels[0] = tabMatch;

            tabMatch.AddChild(MakeAppleSectionLabel("Battlefield"));
            var mapGroup = new PanelContainer();
            mapGroup.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(14, 12));
            var mapGrid = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _setupMapGrid = mapGrid;
            mapGrid.AddThemeConstantOverride("h_separation", 8); mapGrid.AddThemeConstantOverride("v_separation", 8);
            foreach (var mp in WorldMap.AllPresets)
            {
                var meta = WorldMap.GetPresetMeta(mp);
                AddMapBtn(mapGrid, $"{meta.ShortName.ToUpperInvariant()}\n{meta.Width}x{meta.Height} · {meta.Tag}", mp);
            }
            var rndMapBtn = MakeAppleButton("RANDOM MAP\nAny Size", new Color(0.28f, 0.36f, 0.50f), 54, 12, primary: false, SpriteVault.IconStatMagic, 16);
            rndMapBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            rndMapBtn.CustomMinimumSize = new Vector2(128, 54);
            rndMapBtn.TooltipText = "Pick a random battlefield across all 11 standard and large maps.";
            rndMapBtn.Pressed += () =>
            {
                var allMaps = WorldMap.AllPresets;
                var pick = allMaps[System.Random.Shared.Next(allMaps.Length)];
                OnSelectMapPreset?.Invoke(pick);
            };
            mapGrid.AddChild(rndMapBtn);
            mapGroup.AddChild(mapGrid);
            tabMatch.AddChild(mapGroup);

            tabMatch.AddChild(MakeAppleSectionLabel("Difficulty"));
            var diffGroup = new PanelContainer();
            diffGroup.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(14, 12));
            var diffRow = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            diffRow.AddThemeConstantOverride("separation", 10);
            AddDiffBtn(diffRow, "SQUIRE", SkirmishDifficulty.Squire);
            AddDiffBtn(diffRow, "LORD", SkirmishDifficulty.Lord);
            AddDiffBtn(diffRow, "FORSAKEN", SkirmishDifficulty.Forsaken);
            diffGroup.AddChild(diffRow);
            tabMatch.AddChild(diffGroup);
            bodyWrap.AddChild(tabMatch);

            // TAB 1: ARMY (Your Faction, Rival Faction, Doctrine)
            var tabArmy = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            tabArmy.AddThemeConstantOverride("separation", 10);
            _setupTabPanels[1] = tabArmy;

            tabArmy.AddChild(MakeAppleSectionLabel("Your Faction"));
            var pGroup = new PanelContainer();
            pGroup.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(14, 12));
            var pRow = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            pRow.AddThemeConstantOverride("separation", 10);
            AddRaceBtn(pRow, "IRON CROWN", RaceId.IronCrown, true);
            AddRaceBtn(pRow, "XENO HIVE", RaceId.XenoHive, true);
            pGroup.AddChild(pRow);
            tabArmy.AddChild(pGroup);

            tabArmy.AddChild(MakeAppleSectionLabel("Rival Faction"));
            var eGroup = new PanelContainer();
            eGroup.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(14, 12));
            var eRow = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            eRow.AddThemeConstantOverride("separation", 10);
            AddRaceBtn(eRow, "IRON CROWN", RaceId.IronCrown, false);
            AddRaceBtn(eRow, "XENO HIVE", RaceId.XenoHive, false);
            eGroup.AddChild(eRow);
            tabArmy.AddChild(eGroup);

            tabArmy.AddChild(MakeAppleSectionLabel("Commander Doctrine"));
            var docGroup = new PanelContainer();
            docGroup.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(14, 12));
            var docCol = new VBoxContainer();
            docCol.AddThemeConstantOverride("separation", 8);
            _docRow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center };
            _docRow.AddThemeConstantOverride("h_separation", 8); _docRow.AddThemeConstantOverride("v_separation", 8);
            foreach (CommanderDoctrine doc in Enum.GetValues<CommanderDoctrine>())
            {
                string dName = GameCatalog.GetDoctrineName(doc);
                string dTip = GameCatalog.GetDoctrineTooltip(doc);
                var db = MakeAppleButton(dName.ToUpperInvariant(), new Color(0.32f, 0.27f, 0.20f), 46, 13);
                db.CustomMinimumSize = new Vector2(146, 46);
                db.TooltipText = dTip;
                AttachHudTooltipInspector(db, () => (dName, dTip, SpriteVault.IconCmdCrown));
                CommanderDoctrine capDoc = doc;
                db.Pressed += () =>
                {
                    if (ConsumeSuppressedHudPress(db)) return;
                    HideHudInfoPopover();
                    OnSelectDoctrine?.Invoke(capDoc);
                };
                _docBtns[doc] = db;
                _docRow.AddChild(db);
            }
            _docDescLbl = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _docDescLbl.AddThemeFontOverride("font", _fontSemi);
            _docDescLbl.AddThemeFontSizeOverride("font_size", 13);
            _docDescLbl.AddThemeColorOverride("font_color", new Color(0.82f, 0.88f, 0.96f));
            docCol.AddChild(_docRow);
            docCol.AddChild(_docDescLbl);
            docGroup.AddChild(docCol);
            tabArmy.AddChild(docGroup);
            bodyWrap.AddChild(tabArmy);

            // TAB 2: RULES (AI Personality + Battle Mutators)
            var tabRules = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            tabRules.AddThemeConstantOverride("separation", 10);
            _setupTabPanels[2] = tabRules;

            tabRules.AddChild(MakeAppleSectionLabel("AI Personality"));
            var aiGroup = new PanelContainer();
            aiGroup.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(14, 12));
            var aiRow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center };
            aiRow.AddThemeConstantOverride("h_separation", 8); aiRow.AddThemeConstantOverride("v_separation", 8);
            AddAiStyleBtn(aiRow, "RANDOM", -1);
            AddAiStyleBtn(aiRow, "BALANCED", (int)AiStrategyStyle.Balanced);
            AddAiStyleBtn(aiRow, "RUSH", (int)AiStrategyStyle.Rush);
            AddAiStyleBtn(aiRow, "ECO", (int)AiStrategyStyle.EcoExpand);
            AddAiStyleBtn(aiRow, "AIR/SIEGE", (int)AiStrategyStyle.TechAirSiege);
            AddAiStyleBtn(aiRow, "TURTLE", (int)AiStrategyStyle.Turtle);
            aiGroup.AddChild(aiRow);
            tabRules.AddChild(aiGroup);

            tabRules.AddChild(MakeAppleSectionLabel("Battle Mutators (7)"));
            var mutGroup = new PanelContainer();
            mutGroup.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(14, 12));
            var mutRow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center };
            mutRow.AddThemeConstantOverride("h_separation", 8); mutRow.AddThemeConstantOverride("v_separation", 8);
            (BattleMutator Flag, string Name, string Tip)[] mutDefs =
            {
                (BattleMutator.BloodMoon, "BLOOD MOON", "Permanent night + 20% damage for all units."),
                (BattleMutator.RichVeins, "RICH VEINS", "2× Ore/Forest reserves & +180 starting resources."),
                (BattleMutator.FoglessWar, "FOGLESS", "Entire battlefield revealed continuously."),
                (BattleMutator.HeroicAwakening, "HEROIC", "Start with a Lv.2 Hero & +40% Hero XP."),
                (BattleMutator.RapidSiege, "RAPID SIEGE", "2× construction, training & upgrade speed."),
                (BattleMutator.RelicStorm, "RELIC STORM", "Drops a Relic or Tome at mid-map every 60s."),
                (BattleMutator.BountyFrenzy, "BOUNTY FRENZY", "2× kill Ore, +30% XP & 15% heal on every kill.")
            };
            foreach (var md in mutDefs)
            {
                var mb = MakeAppleButton(md.Name, new Color(0.22f, 0.21f, 0.28f), 44, 13);
                mb.CustomMinimumSize = new Vector2(126, 44);
                mb.TooltipText = md.Tip;
                string mTitle = md.Name;
                string mTip = md.Tip;
                AttachHudTooltipInspector(mb, () => (mTitle, mTip, SpriteVault.IconRelicCrown));
                BattleMutator capFlag = md.Flag;
                mb.Pressed += () =>
                {
                    if (ConsumeSuppressedHudPress(mb)) return;
                    HideHudInfoPopover();
                    OnToggleMutator?.Invoke(capFlag);
                };
                _mutatorBtns[md.Flag] = mb;
                mutRow.AddChild(mb);
            }
            mutGroup.AddChild(mutRow);
            tabRules.AddChild(mutGroup);
            bodyWrap.AddChild(tabRules);

            rootBox.AddChild(MakeAppleDivider());

            var launchRow = new GridContainer { Columns = 4, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _setupLaunchGrid = launchRow;
            launchRow.AddThemeConstantOverride("h_separation", 8);
            launchRow.AddThemeConstantOverride("v_separation", 6);
            var playBtn = MakeAppleButton("LAUNCH SKIRMISH", new Color(0.84f, 0.28f, 0.22f), 46, 13, primary: true, SpriteVault.IconCmdAttack, 17);
            playBtn.CustomMinimumSize = new Vector2(152, 46);
            playBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            playBtn.TooltipText = "Start a custom Skirmish match with the selected map, factions, AI & mutators";
            playBtn.Pressed += () => { CloseTopModal(_battleSetupModal); OnStartMatch?.Invoke(); };
            _setupPlayBtn = playBtn;
            _survivalTitleBtn = MakeAppleButton("SURVIVAL", new Color(0.52f, 0.24f, 0.66f), 46, 13, primary: false, SpriteVault.IconStatMagic, 16);
            _survivalTitleBtn.CustomMinimumSize = new Vector2(106, 46);
            _survivalTitleBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _survivalTitleBtn.TooltipText = "Launch Endless Survival 2.0 against themed waves, bosses & War Blessings";
            _survivalTitleBtn.Pressed += () => { CloseTopModal(_battleSetupModal); OnStartSurvival?.Invoke(); };
            var lanBtn = MakeAppleButton("MULTIPLAYER", new Color(0.22f, 0.42f, 0.72f), 46, 13, primary: false, SpriteVault.IconCmdCrown, 18);
            lanBtn.CustomMinimumSize = new Vector2(118, 46);
            lanBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            lanBtn.TooltipText = "Host or join a Direct-IP / LAN multiplayer match or Spectator lobby";
            lanBtn.Pressed += () => { ShowLanModal(); };
            _setupLanBtn = lanBtn;
            var backBtn = MakeAppleButton("BACK", new Color(0.18f, 0.20f, 0.26f), 46, 13);
            backBtn.CustomMinimumSize = new Vector2(78, 46);
            backBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            backBtn.TooltipText = "Return to the Title Screen [Esc]";
            backBtn.Pressed += () => CloseTopModal(_battleSetupModal);
            _setupBackBtn = backBtn;
            launchRow.AddChild(playBtn); launchRow.AddChild(_survivalTitleBtn); launchRow.AddChild(lanBtn); launchRow.AddChild(backBtn);
            rootBox.AddChild(launchRow);
            SelectBattleSetupTab(0);
        }

        private void BuildWorkshopModal()
        {
            _workshopModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _workshopModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _workshopModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.015f, 0.02f, 0.035f, 0.80f), Colors.Transparent, 0));
            _root.AddChild(_workshopModal);

            var center = new CenterContainer(); _workshopModal.AddChild(center);
            var card = new PanelContainer { CustomMinimumSize = new Vector2(680, 390) };
            card.AddThemeStyleboxOverride("panel", MakeAppleSheetStyle(24, 18));
            center.AddChild(card);
            RegisterResponsiveModal(card, new Vector2(680, 390), 24, 18);

            var rootBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
            rootBox.AddThemeConstantOverride("separation", 10);
            card.AddChild(rootBox);
            AddModalHeader(rootBox, "WORKSHOP & EXTRAS", "Training, map creation, replays & guides", new Color(0.60f, 0.88f, 0.96f));

            var bodyBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            bodyBox.AddThemeConstantOverride("separation", 10);
            var grp = new PanelContainer();
            grp.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(14, 12));
            _workshopGrid = new GridContainer { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _workshopGrid.AddThemeConstantOverride("h_separation", 10);
            _workshopGrid.AddThemeConstantOverride("v_separation", 9);
            var gBox = _workshopGrid;
            var tutBtn = MakeAppleButton("TUTORIAL: MISSION 0", new Color(0.20f, 0.48f, 0.28f), 46, 14, primary: true, SpriteVault.IconMenuMedals, 20);
            tutBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            tutBtn.TooltipText = "Interactive 5-step guided training mission for new commanders";
            tutBtn.Pressed += () => { CloseTopModal(_workshopModal); OnStartTutorial?.Invoke(); }; gBox.AddChild(tutBtn);
            var loadBtn = MakeAppleButton("LOAD SAVED GAME", new Color(0.20f, 0.36f, 0.56f), 46, 14, false, SpriteVault.IconMenuSave, 20);
            loadBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            loadBtn.TooltipText = "Resume a saved Campaign, Skirmish, or Survival match";
            loadBtn.Pressed += () => { OnOpenSaveLoad?.Invoke(false); }; gBox.AddChild(loadBtn);
            var edBtn = MakeAppleButton("CUSTOM MAP EDITOR", new Color(0.18f, 0.44f, 0.40f), 46, 14, false, SpriteVault.IconDutyBuild, 20);
            edBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            edBtn.TooltipText = "Paint custom battlefields, stamp objectives & share FLMAP2 map codes";
            edBtn.Pressed += () => { CloseTopModal(_workshopModal); OnOpenMapEditor?.Invoke(); }; gBox.AddChild(edBtn);
            var rpBtn = MakeAppleButton("REPLAY THEATER", new Color(0.42f, 0.26f, 0.58f), 46, 14, false, SpriteVault.IconMenuTrophy, 20);
            rpBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            rpBtn.TooltipText = "Watch, scrub, and analyze recorded battles with VS Army bars";
            rpBtn.Pressed += () => { CloseTopModal(_workshopModal); OnOpenReplay?.Invoke(); }; gBox.AddChild(rpBtn);
            var howBtn = MakeAppleButton("HOW TO PLAY", new Color(0.20f, 0.46f, 0.36f), 46, 14, false, SpriteVault.IconMenuDisplay, 20);
            howBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            howBtn.TooltipText = "Open the 6-tab Field Manual, Tech Tree DAG, Bestiary & Chronicles";
            howBtn.Pressed += () => { ShowLoreCodex(0); }; gBox.AddChild(howBtn);
            var introBtn = MakeAppleButton("REPLAY STUDIO INTRO", new Color(0.24f, 0.34f, 0.50f), 46, 14, false, SpriteVault.IconMenuAudio, 20);
            introBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            introBtn.TooltipText = "Replay the Wonky Wolf Games animated studio intro";
            introBtn.Pressed += () => { CloseTopModal(_workshopModal); OnReplayIntro?.Invoke(); }; gBox.AddChild(introBtn);
            grp.AddChild(gBox);
            bodyBox.AddChild(grp);
            rootBox.AddChild(WrapScrollableBody(bodyBox));

            rootBox.AddChild(MakeAppleDivider());
            var backBtn = MakeAppleButton("BACK", new Color(0.18f, 0.20f, 0.26f), 44, 15);
            backBtn.CustomMinimumSize = new Vector2(150, 44);
            backBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            backBtn.TooltipText = "Return to the Title Screen [Esc]";
            backBtn.Pressed += () => CloseTopModal(_workshopModal); rootBox.AddChild(backBtn);
        }

        private sealed class TechNode
        {
            public string Label = "";
            public string SubLabel = "";
            public string CostText = "";
            public int CostTimber;
            public int CostOre;
            public Vector2 Pos; // center in logical canvas coordinates
            public Texture2D? Icon;
            public Color Accent;
            public string Detail = "";
            public bool RequiresTier2;
        }

        private sealed partial class MatchTimelineGraph : Control
        {
            private readonly List<MatchTimelinePoint> _pts = new();
            private readonly Vector2[] _areaQuad = new Vector2[4];
            private Font? _font;
            private FactionId _localFaction = FactionId.Player;
            private bool _colorblindMode;
            public bool ColorblindMode
            {
                get => _colorblindMode;
                set { if (_colorblindMode != value) { _colorblindMode = value; QueueRedraw(); } }
            }

            public void SetData(List<MatchTimelinePoint>? source, Font? font, FactionId localFaction = FactionId.Player)
            {
                _font = font;
                _localFaction = localFaction;
                _pts.Clear();
                if (source != null)
                {
                    for (int i = 0; i < source.Count; i++) _pts.Add(source[i]);
                }
                QueueRedraw();
            }

            private static string FormatAxisTime(float sec)
            {
                int s = Math.Max(0, (int)sec);
                return $"{s / 60:D2}:{s % 60:D2}";
            }

            public override void _Draw()
            {
                float w = Size.X, h = Size.Y;
                if (w < 60f || h < 40f) return;
                DrawRect(new Rect2(0, 0, w, h), new Color(0.045f, 0.056f, 0.095f, 0.94f));
                DrawRect(new Rect2(0, 0, w, h), new Color(0.76f, 0.62f, 0.30f, 0.45f), false, 1.0f);
                bool compactLegend = w < 365f;
                float padL = 10f, padR = 10f, padT = compactLegend ? 32f : 22f, padB = 16f;
                float pw = w - padL - padR, ph = MathF.Max(12f, h - padT - padB);
                float baseY = padT + ph;
                Color youArmyCol = _colorblindMode ? new Color(0.18f, 0.90f, 1.0f, 0.98f) : new Color(0.98f, 0.84f, 0.32f, 0.98f);
                Color youEcoCol = _colorblindMode ? new Color(0.62f, 0.96f, 1.0f, 0.72f) : new Color(0.36f, 0.88f, 0.96f, 0.70f);
                Color foeArmyCol = _colorblindMode ? new Color(1.0f, 0.62f, 0.14f, 0.98f) : new Color(0.98f, 0.36f, 0.34f, 0.98f);
                Color foeEcoCol = _colorblindMode ? new Color(0.98f, 0.84f, 0.36f, 0.72f) : new Color(0.74f, 0.44f, 0.98f, 0.70f);
                for (int g = 1; g <= 3; g++)
                {
                    float gy = padT + ph * (g / 4f);
                    DrawLine(new Vector2(padL, gy), new Vector2(w - padR, gy), new Color(0.32f, 0.38f, 0.50f, 0.25f), 1f);
                    float gx = padL + pw * (g / 4f);
                    DrawLine(new Vector2(gx, padT), new Vector2(gx, baseY), new Color(0.32f, 0.38f, 0.50f, 0.16f), 1f);
                }
                DrawLine(new Vector2(padL, baseY), new Vector2(w - padR, baseY), new Color(0.76f, 0.62f, 0.30f, 0.32f), 1f);
                if (_font != null)
                {
                    DrawString(_font, new Vector2(10f, 14f), "WAR TIMELINE", HorizontalAlignment.Left, -1, compactLegend ? 9 : 10, new Color(0.92f, 0.84f, 0.58f));
                    if (compactLegend)
                    {
                        float stepX = MathF.Max(56f, (w - 20f) * 0.25f);
                        DrawString(_font, new Vector2(10f, 26f), "• You Army", HorizontalAlignment.Left, -1, 9, youArmyCol);
                        DrawString(_font, new Vector2(10f + stepX, 26f), "• You Eco", HorizontalAlignment.Left, -1, 9, youEcoCol);
                        DrawString(_font, new Vector2(10f + stepX * 2f, 26f), "• Foe Army", HorizontalAlignment.Left, -1, 9, foeArmyCol);
                        DrawString(_font, new Vector2(10f + stepX * 3f, 26f), "• Foe Eco", HorizontalAlignment.Left, -1, 9, foeEcoCol);
                    }
                    else
                    {
                        DrawString(_font, new Vector2(w - 256f, 15f), "• You Army", HorizontalAlignment.Left, -1, 10, youArmyCol);
                        DrawString(_font, new Vector2(w - 190f, 15f), "• You Eco", HorizontalAlignment.Left, -1, 10, youEcoCol);
                        DrawString(_font, new Vector2(w - 130f, 15f), "• Foe Army", HorizontalAlignment.Left, -1, 10, foeArmyCol);
                        DrawString(_font, new Vector2(w - 64f, 15f), "• Foe Eco", HorizontalAlignment.Left, -1, 10, foeEcoCol);
                    }
                }
                if (_pts.Count < 2 || _pts[_pts.Count - 1].TimeSec - _pts[0].TimeSec < 1f)
                {
                    if (_font != null)
                    {
                        const string shortMsg = "Short match — timeline records longer battles";
                        float tw = _font.GetStringSize(shortMsg, HorizontalAlignment.Left, -1, 11).X;
                        DrawString(_font, new Vector2(MathF.Max(padL, (w - tw) * 0.5f), padT + ph * 0.55f), shortMsg, HorizontalAlignment.Left, -1, 11, new Color(0.68f, 0.72f, 0.82f));
                    }
                    return;
                }
                // Normalize Army and Eco on independent scales so live Army power isn't squashed under lifetime Eco!
                float maxEco = 100f;
                float maxArmy = 100f;
                for (int i = 0; i < _pts.Count; i++)
                {
                    var p = _pts[i];
                    if (p.PlayerEco > maxEco) maxEco = p.PlayerEco;
                    if (p.EnemyEco > maxEco) maxEco = p.EnemyEco;
                    if (p.PlayerArmy > maxArmy) maxArmy = p.PlayerArmy;
                    if (p.EnemyArmy > maxArmy) maxArmy = p.EnemyArmy;
                }
                bool flip = _localFaction == FactionId.Enemy;
                float t0 = _pts[0].TimeSec;
                float tEnd = _pts[_pts.Count - 1].TimeSec;
                float tSpan = MathF.Max(1f, tEnd - t0);
                void DrawAreaFill(Func<MatchTimelinePoint, int> getter, float maxScale, Color fillCol)
                {
                    for (int i = 0; i < _pts.Count - 1; i++)
                    {
                        float x0 = padL + Math.Clamp((_pts[i].TimeSec - t0) / tSpan, 0f, 1f) * pw;
                        float x1 = padL + Math.Clamp((_pts[i + 1].TimeSec - t0) / tSpan, 0f, 1f) * pw;
                        if (x1 - x0 < 0.25f) continue;
                        float y0 = padT + ph * (1f - Math.Clamp(getter(_pts[i]) / maxScale, 0f, 1f));
                        float y1 = padT + ph * (1f - Math.Clamp(getter(_pts[i + 1]) / maxScale, 0f, 1f));
                        if (MathF.Abs(baseY - y0) < 0.25f && MathF.Abs(baseY - y1) < 0.25f) continue;
                        _areaQuad[0] = new Vector2(x0, baseY);
                        _areaQuad[1] = new Vector2(x0, y0);
                        _areaQuad[2] = new Vector2(x1, y1);
                        _areaQuad[3] = new Vector2(x1, baseY);
                        DrawColoredPolygon(_areaQuad, fillCol);
                    }
                }
                void DrawCurve(Func<MatchTimelinePoint, int> getter, float maxScale, Color col, float width)
                {
                    for (int i = 0; i < _pts.Count - 1; i++)
                    {
                        float x0 = padL + Math.Clamp((_pts[i].TimeSec - t0) / tSpan, 0f, 1f) * pw;
                        float x1 = padL + Math.Clamp((_pts[i + 1].TimeSec - t0) / tSpan, 0f, 1f) * pw;
                        float y0 = padT + ph * (1f - Math.Clamp(getter(_pts[i]) / maxScale, 0f, 1f));
                        float y1 = padT + ph * (1f - Math.Clamp(getter(_pts[i + 1]) / maxScale, 0f, 1f));
                        DrawLine(new Vector2(x0, y0), new Vector2(x1, y1), col, width, true);
                    }
                }
                void DrawEndpointDot(Func<MatchTimelinePoint, int> getter, float maxScale, Color col, bool glow)
                {
                    var last = _pts[_pts.Count - 1];
                    Vector2 ep = new(padL + Math.Clamp((last.TimeSec - t0) / tSpan, 0f, 1f) * pw,
                        padT + ph * (1f - Math.Clamp(getter(last) / maxScale, 0f, 1f)));
                    if (glow)
                    {
                        DrawCircle(ep, 4.2f, new Color(col.R, col.G, col.B, 0.35f));
                        DrawCircle(ep, 2.4f, col);
                        DrawCircle(ep, 1.1f, Colors.White);
                    }
                    else
                    {
                        DrawCircle(ep, 2.0f, col);
                    }
                }
                DrawAreaFill(p => flip ? p.EnemyArmy : p.PlayerArmy, maxArmy, new Color(youArmyCol.R, youArmyCol.G, youArmyCol.B, 0.16f));
                DrawAreaFill(p => flip ? p.PlayerArmy : p.EnemyArmy, maxArmy, new Color(foeArmyCol.R, foeArmyCol.G, foeArmyCol.B, 0.10f));
                DrawCurve(p => flip ? p.EnemyEco : p.PlayerEco, maxEco, youEcoCol, 1.7f);
                DrawCurve(p => flip ? p.PlayerEco : p.EnemyEco, maxEco, foeEcoCol, 1.7f);
                DrawCurve(p => flip ? p.EnemyArmy : p.PlayerArmy, maxArmy, youArmyCol, 2.4f);
                DrawCurve(p => flip ? p.PlayerArmy : p.EnemyArmy, maxArmy, foeArmyCol, 2.4f);
                DrawEndpointDot(p => flip ? p.EnemyEco : p.PlayerEco, maxEco, youEcoCol, false);
                DrawEndpointDot(p => flip ? p.PlayerEco : p.EnemyEco, maxEco, foeEcoCol, false);
                DrawEndpointDot(p => flip ? p.EnemyArmy : p.PlayerArmy, maxArmy, youArmyCol, true);
                DrawEndpointDot(p => flip ? p.PlayerArmy : p.EnemyArmy, maxArmy, foeArmyCol, true);
                if (_font != null)
                {
                    Color axisCol = new(0.68f, 0.72f, 0.80f, 0.78f);
                    float axisY = h - 4f;
                    DrawString(_font, new Vector2(padL, axisY), FormatAxisTime(t0), HorizontalAlignment.Left, -1, 9, axisCol);
                    if (!compactLegend || w >= 280f)
                    {
                        string midStr = FormatAxisTime(t0 + (tEnd - t0) * 0.5f);
                        DrawString(_font, new Vector2(padL + pw * 0.5f - 14f, axisY), midStr, HorizontalAlignment.Left, -1, 9, axisCol);
                    }
                    string endStr = FormatAxisTime(tEnd);
                    DrawString(_font, new Vector2(w - padR - 28f, axisY), endStr, HorizontalAlignment.Right, 28f, 9, axisCol);
                }
            }
        }

        private sealed partial class TechTreeCanvas : Control
        {
            public List<TechNode> Nodes { get; } = new();
            public List<(int From, int To)> Edges { get; } = new();
            public string[] TierLabels { get; set; } = { "TIER 0", "TIER 1", "TIER 2", "TIER 3" };
            public int SelectedIndex { get; set; }
            public Font? FontBold { get; set; }
            public Font? FontSemi { get; set; }
            public Color BgColor { get; set; } = new(0.035f, 0.045f, 0.075f, 0.96f);
            public Vector2 LogicalSize { get; set; } = new(868, 376);
            public float Zoom { get; set; } = 1f;
            public event Action<string>? OnSelectDetail;

            private const float NodeW = 148f;
            private const float NodeH = 60f;
            private readonly Vector2[] _techArrowTri = new Vector2[3];
            private int _hoveredIndex = -1;

            public override void _Ready()
            {
                MouseFilter = MouseFilterEnum.Stop;
                MouseDefaultCursorShape = CursorShape.PointingHand;
                MouseExited += () => { if (_hoveredIndex != -1) { _hoveredIndex = -1; QueueRedraw(); } };
            }

            public override void _GuiInput(InputEvent @event)
            {
                if (@event is InputEventMouseMotion mm)
                {
                    Vector2 mp = mm.Position / MathF.Max(0.1f, Zoom);
                    int nh = -1;
                    for (int i = 0; i < Nodes.Count; i++)
                    {
                        Rect2 nr = new(Nodes[i].Pos - new Vector2(NodeW * 0.5f, NodeH * 0.5f), new Vector2(NodeW, NodeH));
                        if (nr.HasPoint(mp)) { nh = i; break; }
                    }
                    if (nh != _hoveredIndex) { _hoveredIndex = nh; QueueRedraw(); }
                    return;
                }
                Vector2? hit = null;
                if (@event is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
                    hit = mb.Position;
                else if (@event is InputEventScreenTouch st && st.Pressed)
                    hit = st.Position;
                if (!hit.HasValue) return;
                Vector2 lp = hit.Value / MathF.Max(0.1f, Zoom);
                for (int i = 0; i < Nodes.Count; i++)
                {
                    Rect2 nr = new(Nodes[i].Pos - new Vector2(NodeW * 0.5f, NodeH * 0.5f), new Vector2(NodeW, NodeH));
                    if (nr.HasPoint(lp))
                    {
                        SelectedIndex = i;
                        OnSelectDetail?.Invoke(Nodes[i].Detail);
                        QueueRedraw();
                        AcceptEvent();
                        return;
                    }
                }
            }

            public override void _Draw()
            {
                DrawSetTransform(Vector2.Zero, 0f, new Vector2(Zoom, Zoom));
                Vector2 sz = LogicalSize;
                DrawRect(new Rect2(Vector2.Zero, sz), BgColor);
                float colW = sz.X / Math.Max(1, TierLabels.Length);
                for (int t = 0; t < TierLabels.Length; t++)
                {
                    Color band = (t & 1) == 0 ? new Color(1f, 1f, 1f, 0.025f) : new Color(0f, 0f, 0f, 0.14f);
                    DrawRect(new Rect2(t * colW, 0, colW, sz.Y), band);
                    DrawRect(new Rect2(t * colW, 0, colW, 24f), new Color(0.10f, 0.12f, 0.18f, 0.85f));
                    DrawLine(new Vector2(t * colW, 24f), new Vector2((t + 1) * colW, 24f), new Color(0.76f, 0.62f, 0.30f, 0.34f), 1f);
                    if (t > 0)
                        DrawLine(new Vector2(t * colW, 0f), new Vector2(t * colW, sz.Y), new Color(0.76f, 0.62f, 0.30f, 0.14f), 1f);
                    if (FontBold != null)
                        DrawString(FontBold, new Vector2(t * colW + 10f, 16f), TierLabels[t], HorizontalAlignment.Left, colW - 20f, 11, new Color(0.92f, 0.82f, 0.48f));
                }

                bool IsConnectedToSelected(int idx)
                {
                    for (int e = 0; e < Edges.Count; e++)
                    {
                        var (fi, ti) = Edges[e];
                        if ((fi == SelectedIndex && ti == idx) || (ti == SelectedIndex && fi == idx))
                            return true;
                    }
                    return false;
                }

                // Orthogonal routed dependency arrows (two-pass so highlighted edges always sit cleanly on top!)
                for (int pass = 0; pass < 2; pass++)
                {
                    bool drawHi = pass == 1;
                    for (int e = 0; e < Edges.Count; e++)
                    {
                        var (fi, ti) = Edges[e];
                        if (fi < 0 || fi >= Nodes.Count || ti < 0 || ti >= Nodes.Count) continue;
                        bool hi = fi == SelectedIndex || ti == SelectedIndex;
                        bool hovHi = !hi && _hoveredIndex >= 0 && (fi == _hoveredIndex || ti == _hoveredIndex);
                        if ((hi || hovHi) != drawHi) continue;
                        Vector2 a = Nodes[fi].Pos + new Vector2(NodeW * 0.5f, 0f);
                        Vector2 b = Nodes[ti].Pos - new Vector2(NodeW * 0.5f, 0f);
                        Color lc = hi ? new Color(1f, 0.86f, 0.34f, 0.96f)
                            : (hovHi ? new Color(0.56f, 0.88f, 1f, 0.90f) : new Color(0.66f, 0.74f, 0.88f, 0.58f));
                        float lw = hi ? 2.6f : (hovHi ? 2.2f : 1.7f);
                        float midX = (a.X + b.X) * 0.5f;
                        bool sameCol = MathF.Abs(Nodes[fi].Pos.X - Nodes[ti].Pos.X) < 40f;
                        Vector2 dotStart = a;
                        if (sameCol)
                        {
                            Vector2 aLeft = Nodes[fi].Pos - new Vector2(NodeW * 0.5f, 0f);
                            float leftBusX = aLeft.X - 14f;
                            DrawLine(aLeft, new Vector2(leftBusX, aLeft.Y), lc, lw);
                            DrawLine(new Vector2(leftBusX, aLeft.Y), new Vector2(leftBusX, b.Y), lc, lw);
                            DrawLine(new Vector2(leftBusX, b.Y), b, lc, lw);
                            dotStart = aLeft;
                        }
                        else if (MathF.Abs(b.X - a.X) > 250f)
                        {
                            float gutterY = 30f;
                            float stubX = a.X + 16f;
                            float dropX = b.X - 18f;
                            DrawLine(a, new Vector2(stubX, a.Y), lc, lw);
                            DrawLine(new Vector2(stubX, a.Y), new Vector2(stubX, gutterY), lc, lw);
                            DrawLine(new Vector2(stubX, gutterY), new Vector2(dropX, gutterY), lc, lw);
                            DrawLine(new Vector2(dropX, gutterY), new Vector2(dropX, b.Y), lc, lw);
                            DrawLine(new Vector2(dropX, b.Y), b, lc, lw);
                        }
                        else if (MathF.Abs(a.Y - b.Y) < 2f)
                            DrawLine(a, b, lc, lw);
                        else
                        {
                            DrawLine(a, new Vector2(midX, a.Y), lc, lw);
                            DrawLine(new Vector2(midX, a.Y), new Vector2(midX, b.Y), lc, lw);
                            DrawLine(new Vector2(midX, b.Y), b, lc, lw);
                        }
                        if (hi)
                            DrawCircle(dotStart, 2.6f, lc);
                        _techArrowTri[0] = b;
                        _techArrowTri[1] = b + new Vector2(-7f, -4.5f);
                        _techArrowTri[2] = b + new Vector2(-7f, 4.5f);
                        DrawColoredPolygon(_techArrowTri, lc);
                    }
                }

                // Interactive beveled tech cards with framed icon backplates & chain highlights
                for (int i = 0; i < Nodes.Count; i++)
                {
                    var n = Nodes[i];
                    bool sel = i == SelectedIndex;
                    bool hov = !sel && i == _hoveredIndex;
                    bool linked = !sel && IsConnectedToSelected(i);
                    Rect2 r = new(n.Pos - new Vector2(NodeW * 0.5f, NodeH * 0.5f), new Vector2(NodeW, NodeH));
                    if (sel)
                        DrawRect(new Rect2(r.Position - new Vector2(3f, 3f), r.Size + new Vector2(6f, 6f)), new Color(1f, 0.86f, 0.34f, 0.22f));
                    else if (hov)
                        DrawRect(new Rect2(r.Position - new Vector2(2f, 2f), r.Size + new Vector2(4f, 4f)), new Color(0.56f, 0.88f, 1f, 0.16f));
                    DrawRect(new Rect2(r.Position + new Vector2(2f, 3f), r.Size), new Color(0f, 0f, 0f, 0.45f));
                    DrawRect(r, sel ? new Color(0.14f, 0.16f, 0.26f, 0.98f) : (hov ? new Color(0.11f, 0.13f, 0.21f, 0.97f) : new Color(0.075f, 0.09f, 0.14f, 0.96f)));
                    DrawLine(r.Position + new Vector2(4f, 1f), r.Position + new Vector2(r.Size.X - 1f, 1f), new Color(1f, 1f, 1f, sel ? 0.18f : (hov ? 0.14f : 0.08f)), 1f);
                    DrawRect(new Rect2(r.Position, new Vector2(4f, r.Size.Y)), n.Accent);
                    Color borderCol = sel
                        ? new Color(1f, 0.88f, 0.36f)
                        : (hov ? new Color(0.62f, 0.90f, 1f, 0.92f) : (linked ? new Color(0.96f, 0.84f, 0.44f, 0.78f) : new Color(n.Accent.R, n.Accent.G, n.Accent.B, 0.58f)));
                    float borderW = sel ? 2.4f : (hov ? 2.0f : (linked ? 1.8f : 1.3f));
                    DrawRect(r, borderCol, false, borderW);
                    if (n.RequiresTier2)
                    {
                        Rect2 t2Rect = new(r.End.X - 24f, r.Position.Y + 4f, 20f, 12f);
                        DrawRect(t2Rect, new Color(0.06f, 0.05f, 0.10f, 0.94f));
                        DrawRect(t2Rect, new Color(n.Accent.R, n.Accent.G, n.Accent.B, 0.85f), false, 1f);
                        if (FontBold != null)
                            DrawString(FontBold, new Vector2(t2Rect.Position.X + 3.5f, t2Rect.Position.Y + 9.5f), "T2", HorizontalAlignment.Left, 16f, 8, new Color(1f, 0.90f, 0.56f));
                    }
                    Rect2 iconRect = new(r.Position + new Vector2(8f, 8f), new Vector2(44f, 44f));
                    DrawRect(iconRect, new Color(0.03f, 0.04f, 0.07f, 0.78f));
                    DrawRect(iconRect, new Color(n.Accent.R, n.Accent.G, n.Accent.B, sel ? 0.55f : 0.28f), false, 1f);
                    if (n.Icon != null)
                        DrawTextureRect(n.Icon, iconRect, false);
                    float tx = r.Position.X + 56f;
                    float tw = NodeW - 60f;
                    if (FontBold != null)
                        DrawString(FontBold, new Vector2(tx, r.Position.Y + 19f), n.Label, HorizontalAlignment.Left, tw, 11, sel ? new Color(1f, 0.92f, 0.50f) : new Color(0.96f, 0.95f, 0.92f));
                    if (FontSemi != null)
                    {
                        DrawString(FontSemi, new Vector2(tx, r.Position.Y + 35f), n.SubLabel, HorizontalAlignment.Left, tw, 9, new Color(0.76f, 0.84f, 0.94f));
                        if (n.CostTimber > 0 || n.CostOre > 0)
                        {
                            float cx = tx;
                            float cy = r.Position.Y + 42f;
                            if (n.CostTimber > 0)
                            {
                                if (SpriteVault.IconTimber != null)
                                {
                                    DrawTextureRect(SpriteVault.IconTimber, new Rect2(cx, cy, 10f, 10f), false);
                                    cx += 12f;
                                }
                                string ts = n.CostTimber.ToString();
                                DrawString(FontSemi, new Vector2(cx, r.Position.Y + 51f), ts, HorizontalAlignment.Left, 36f, 9, new Color(0.84f, 0.96f, 0.72f));
                                cx += ts.Length * 5.8f + 6f;
                            }
                            if (n.CostOre > 0)
                            {
                                if (SpriteVault.IconOre != null)
                                {
                                    DrawTextureRect(SpriteVault.IconOre, new Rect2(cx, cy, 10f, 10f), false);
                                    cx += 12f;
                                }
                                DrawString(FontSemi, new Vector2(cx, r.Position.Y + 51f), n.CostOre.ToString(), HorizontalAlignment.Left, 36f, 9, new Color(1f, 0.88f, 0.48f));
                            }
                        }
                        else
                        {
                            DrawString(FontSemi, new Vector2(tx, r.Position.Y + 50f), n.CostText, HorizontalAlignment.Left, tw, 9, new Color(0.96f, 0.82f, 0.36f));
                        }
                    }
                }
                DrawRect(new Rect2(Vector2.Zero, sz), new Color(0.76f, 0.62f, 0.30f, 0.52f), false, 1.5f);
                DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
            }
        }

        private void BuildLoreCodexModal()
        {
            _loreCodexModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _loreCodexModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _loreCodexModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.02f, 0.025f, 0.045f, 0.88f), Colors.Transparent, 0));
            _root.AddChild(_loreCodexModal);

            var center = new CenterContainer(); _loreCodexModal.AddChild(center);
            var card = new PanelContainer { CustomMinimumSize = new Vector2(960, 620) };
            card.AddThemeStyleboxOverride("panel", MakeAppleSheetStyle(22, 18));
            center.AddChild(card);
            RegisterResponsiveModal(card, new Vector2(960, 620), 22, 18);

            var box = new VBoxContainer();
            box.AddThemeConstantOverride("separation", 10);
            _loreBoxRef = box;
            card.AddChild(box);
            var lHdr = AddModalHeader(box, "FIELD MANUAL & LORE CODEX", "Guides • Tech Trees • Bestiary • " + LoreCatalog.WorldName, new Color(0.98f, 0.85f, 0.44f));
            _loreSubLbl = lHdr.Sub;

            var tabTray = new PanelContainer();
            tabTray.AddThemeStyleboxOverride("panel", MakeAppleBtnBox(new Color(0.036f, 0.042f, 0.064f, 0.96f), new Color(1f, 1f, 1f, 0.08f), 1, 5, 5, 12));
            var tabRow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center };
            tabRow.AddThemeConstantOverride("h_separation", 6); tabRow.AddThemeConstantOverride("v_separation", 6);
            string[] tabLabels = { "HOW TO PLAY", "IRON CROWN", "XENO HIVE", "BESTIARY", "ITEMS & SHRINES", "CHRONICLES" };
            string[] tabTips =
            {
                "Controls, gestures, economy, Dojo evolution & combat guides",
                "Interactive Iron Crown building & unit evolution tree",
                "Interactive Xeno Hive bio-structure & brood evolution tree",
                "Full 39-unit & boss Bestiary with stats, counters & abilities",
                "Neutral Shrines, Wayfarer Merchant wares & all 16 World Relics",
                "Voiced 4-chapter Valenreach story chronicles & faction lore"
            };
            for (int i = 0; i < 6; i++)
            {
                int ti = i;
                var tb = MakeAppleButton(tabLabels[i], new Color(0.18f, 0.22f, 0.30f), 44, 12);
                tb.CustomMinimumSize = new Vector2(138, 44);
                tb.TooltipText = tabTips[i];
                tb.Pressed += () => { _activeLoreTab = ti; PopulateLoreCodex(); };
                _loreTabBtns[i] = tb;
                tabRow.AddChild(tb);
            }
            tabTray.AddChild(tabRow);
            box.AddChild(tabTray);

            var frame = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(900, 412) };
            _loreFrameRef = frame;
            frame.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(14, 12));
            _loreScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            ApplySleekScrollbarTheme(_loreScroll);
            RegisterTouchScroll(_loreScroll);
            _loreScrollContainerRef = _loreScroll;
            _loreContentBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _loreContentBox.AddThemeConstantOverride("separation", 8);
            _loreScroll.AddChild(_loreContentBox);
            frame.AddChild(_loreScroll);
            box.AddChild(frame);

            var footRow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            footRow.AddThemeConstantOverride("h_separation", 10);
            footRow.AddThemeConstantOverride("v_separation", 6);
            _loreListenBtn = MakeAppleButton("LISTEN TO CHRONICLE", new Color(0.46f, 0.28f, 0.68f), 46, 14, primary: true, SpriteVault.IconStatMagic, 18);
            _loreListenBtn.CustomMinimumSize = new Vector2(236, 46);
            _loreListenBtn.TooltipText = "Play or stop voiced narration for the active Chronicle";
            _loreListenBtn.Pressed += () => OnPlayLoreVoice?.Invoke(_activeLoreVoiceId);
            _loreZoomBtn = MakeAppleButton("ZOOM: FIT", new Color(0.24f, 0.34f, 0.50f), 46, 13);
            _loreZoomBtn.CustomMinimumSize = new Vector2(138, 46);
            _loreZoomBtn.Visible = false;
            _loreZoomBtn.TooltipText = "Toggle Tech Tree zoom between Fit-to-View and 100% scrollable";
            _loreZoomBtn.Pressed += () => { _techTreeFitPhone = !_techTreeFitPhone; PopulateLoreCodex(); };
            var closeBtn = MakeAppleButton("CLOSE", new Color(0.18f, 0.20f, 0.26f), 46, 14);
            closeBtn.CustomMinimumSize = new Vector2(150, 46);
            closeBtn.TooltipText = "Close the Field Manual & Lore Codex [Esc]";
            closeBtn.Pressed += () => CloseLoreCodex();
            _loreCloseBtn = closeBtn;
            footRow.AddChild(_loreListenBtn);
            footRow.AddChild(_loreZoomBtn);
            footRow.AddChild(closeBtn);
            box.AddChild(footRow);
        }

        private PanelContainer MakeManualMiniBar(string label, float value, float maxVal, Color barColor, string valText)
        {
            var pc = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            pc.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.02f, 0.025f, 0.04f, 0.0f), Colors.Transparent, 0, 0, 0));
            var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 4);
            var kl = new Label { Text = label, CustomMinimumSize = new Vector2(28, 0) };
            kl.AddThemeFontOverride("font", _fontBold); kl.AddThemeFontSizeOverride("font_size", 11); kl.AddThemeColorOverride("font_color", new Color(0.76f, 0.80f, 0.88f));
            var bar = new ProgressBar { MinValue = 0, MaxValue = maxVal, Value = Math.Clamp(value, 0f, maxVal), ShowPercentage = false, CustomMinimumSize = new Vector2(68, 8), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            var bg = new StyleBoxFlat { BgColor = new Color(0.10f, 0.12f, 0.18f), CornerRadiusTopLeft = 3, CornerRadiusTopRight = 3, CornerRadiusBottomLeft = 3, CornerRadiusBottomRight = 3 };
            var fg = new StyleBoxFlat { BgColor = barColor, CornerRadiusTopLeft = 3, CornerRadiusTopRight = 3, CornerRadiusBottomLeft = 3, CornerRadiusBottomRight = 3 };
            bar.AddThemeStyleboxOverride("background", bg); bar.AddThemeStyleboxOverride("fill", fg);
            var vl = new Label { Text = valText, CustomMinimumSize = new Vector2(32, 0), HorizontalAlignment = HorizontalAlignment.Right };
            vl.AddThemeFontOverride("font", _fontBold); vl.AddThemeFontSizeOverride("font_size", 11); vl.AddThemeColorOverride("font_color", barColor.Lightened(0.28f));
            row.AddChild(kl); row.AddChild(bar); row.AddChild(vl);
            pc.AddChild(row);
            return pc;
        }

        private void PopulateLoreCodex()
        {
            if (_loreContentBox == null) return;
            foreach (Node ch in _loreContentBox.GetChildren()) ch.QueueFree();
            for (int i = 0; i < 6; i++)
                if (_loreTabBtns[i] != null)
                    ApplyToggleStyle(_loreTabBtns[i], i == 2 ? new Color(0.46f, 0.24f, 0.56f) : (i == 1 ? new Color(0.32f, 0.44f, 0.62f) : new Color(0.28f, 0.38f, 0.56f)), i == _activeLoreTab);

            if (_loreScroll != null)
                _loreScroll.HorizontalScrollMode = (_activeLoreTab == 1 || _activeLoreTab == 2)
                    ? ScrollContainer.ScrollMode.Auto
                    : ScrollContainer.ScrollMode.Disabled;
            if (_loreZoomBtn != null)
            {
                Vector2 zVp = GetViewport().GetVisibleRect().Size;
                bool showZoom = (_activeLoreTab == 1 || _activeLoreTab == 2) && (zVp.X < 980f || zVp.Y < 540f);
                _loreZoomBtn.Visible = showZoom;
                _loreZoomBtn.Text = _techTreeFitPhone ? "ZOOM: 100%" : "ZOOM: FIT";
            }
            int manualCols = GetViewport().GetVisibleRect().Size.X < 680f ? 1 : 2;
            if (_activeLoreTab == 0) // HOW TO PLAY
            {
                _activeLoreVoiceId = "lore_chronicle_intro";
                var grid = new GridContainer { Columns = manualCols, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                grid.AddThemeConstantOverride("h_separation", 10); grid.AddThemeConstantOverride("v_separation", 8);
                foreach (var g in LoreCatalog.HowToPlayCards)
                {
                    var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    card.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.06f, 0.08f, 0.13f, 0.94f), new Color(0.84f, 0.68f, 0.32f, 0.52f), 1, 12, 10));
                    var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 10);
                    Texture2D? icon = g.UnitIcon.HasValue ? SpriteVault.ForUnitType(g.UnitIcon.Value) : (g.BuildingIcon.HasValue ? SpriteVault.ForBuilding(g.BuildingIcon.Value) : SpriteVault.IconStatMagic);
                    if (icon != null)
                        row.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(58, 58), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
                    var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; col.AddThemeConstantOverride("separation", 3);
                    var bgLbl = new Label { Text = g.Badge };
                    bgLbl.AddThemeFontOverride("font", _fontBold); bgLbl.AddThemeFontSizeOverride("font_size", 11); bgLbl.AddThemeColorOverride("font_color", new Color(0.56f, 0.88f, 1f));
                    var tt = new Label { Text = g.Title };
                    tt.AddThemeFontOverride("font", _fontTitle); tt.AddThemeFontSizeOverride("font_size", 16); tt.AddThemeColorOverride("font_color", new Color(0.98f, 0.86f, 0.42f));
                    var sm = new Label { Text = g.Summary, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                    sm.AddThemeFontOverride("font", _fontSemi); sm.AddThemeFontSizeOverride("font_size", 12); sm.AddThemeColorOverride("font_color", new Color(0.90f, 0.90f, 0.88f));
                    var ct = new Label { Text = g.Controls, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                    ct.AddThemeFontOverride("font", _fontBold); ct.AddThemeFontSizeOverride("font_size", 11); ct.AddThemeColorOverride("font_color", new Color(0.58f, 0.94f, 0.66f));
                    col.AddChild(bgLbl); col.AddChild(tt); col.AddChild(sm); col.AddChild(ct);
                    row.AddChild(col); card.AddChild(row);
                    grid.AddChild(card);
                }
                _loreContentBox.AddChild(grid);

                var keysCard = new PanelContainer();
                keysCard.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.95f), new Color(0.62f, 0.72f, 0.88f, 0.48f), 1, 12, 8));
                var kl = new Label { Text = "QUICK SHORTCUTS:  [WASD] Pan  [+/-] Zoom  [M] Move  [V] A-Move  [L] Patrol  [F8] Hold  [Backspace] Stop  [R] Rally  [Shift+RClick] Queue  [O] Form  [1–4 / Ctrl+1–4 / Shift+1–4] Groups  [5/0] Cmdr  [Tab / Shift+Tab] Subgroup  [Q/E] Skill/Ult  [C/N] Items  [F1–F3] Heroes  [F6] Army  [, / F7] Idle Army  [.] Idle Worker  [P] Worker  [/] Prod  [I] Wounded  [B] Burrow/Build  [Alt+C] Creep  [Z] Zones  [T/Y/U/J] Tabs  [H] Keep  [Space] Alert  [K] Ping  [F4] LAN Ping  [Enter] Chat  [[ / ]] Speed  [F5/F9] Save/Load  [Alt+B/R/M] Militia/Repair/Mute  [`] Pause  [Ctrl+Z/Y] Editor Undo/Redo", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                kl.AddThemeFontOverride("font", _fontBold); kl.AddThemeFontSizeOverride("font_size", 11); kl.AddThemeColorOverride("font_color", new Color(0.94f, 0.86f, 0.56f));
                keysCard.AddChild(kl);
                _loreContentBox.AddChild(keysCard);
            }
            else if (_activeLoreTab == 1) // IRON CROWN INTERACTIVE DAG TECH TREE
            {
                _activeLoreVoiceId = "lore_iron_crown_prologue";
                Vector2 vpSz = GetViewport().GetVisibleRect().Size;
                bool isCompactTree = vpSz.X < 980f || vpSz.Y < 540f;
                float fitH = MathF.Max(148f, vpSz.Y - 224f);
                float fitScale = Math.Clamp(MathF.Min((vpSz.X - 104f) / 868f, fitH / 376f), 0.34f, 1f);
                float activeZoom = isCompactTree && _techTreeFitPhone ? fitScale : 1f;

                var tree = new TechTreeCanvas
                {
                    LogicalSize = new Vector2(868, 376),
                    CustomMinimumSize = new Vector2(868, 376) * activeZoom,
                    Zoom = activeZoom,
                    FontBold = _fontBold,
                    FontSemi = _fontSemi,
                    TierLabels = new[] { "TIER 0 • BASE", "TIER 1 • DOJOS", "TIER 2 • SPECIALISTS", "TIER 3 • APEX" },
                    BgColor = new Color(0.032f, 0.044f, 0.078f, 0.98f)
                };
                Color gold = new(0.96f, 0.82f, 0.36f), steel = new(0.48f, 0.74f, 0.96f), arc = new(0.62f, 0.56f, 1f), fire = new(1f, 0.52f, 0.22f);
                tree.Nodes.Add(new TechNode { Label = "KEEP (T1->T3)", SubLabel = "Peasant • Rally", CostTimber = GameCatalog.Keep.CostTimber, CostOre = GameCatalog.Keep.CostOre, Pos = new(108, 200), Icon = SpriteVault.BldKeepT2 ?? SpriteVault.BldKeep, Accent = gold, Detail = "Keep (T1) -> Stronghold (T2) -> Grand Citadel (T3). Trains Peasants, accepts resources, and unlocks Tier 2 & 3 buildings." });
                tree.Nodes.Add(new TechNode { Label = "HOVEL", SubLabel = $"+{GameCatalog.Hovel.PopBonus} Pop Cap", CostTimber = GameCatalog.Hovel.CostTimber, CostOre = GameCatalog.Hovel.CostOre, Pos = new(324, 64), Icon = SpriteVault.BldHovel, Accent = gold, Detail = $"Hovel — Provides +{GameCatalog.Hovel.PopBonus} population slots (+{GameCatalog.Hovel.PopBonus + 2} with Fortified Masonry Lv.2) and benefits from Masonry HP upgrades." });
                tree.Nodes.Add(new TechNode { Label = "LUMBER MILL", SubLabel = "Timber • Masonry", CostTimber = GameCatalog.LumberMill.CostTimber, CostOre = GameCatalog.LumberMill.CostOre, Pos = new(324, 132), Icon = SpriteVault.BldLumberMill, Accent = gold, Detail = "Lumber Mill — Timber drop-off; unlocks Arcane Sanctum, Keen Axes, and Fortified Masonry upgrades." });
                tree.Nodes.Add(new TechNode { Label = "BARRACKS", SubLabel = "Shield • Bulwark", CostTimber = GameCatalog.Barracks.CostTimber, CostOre = GameCatalog.Barracks.CostOre, Pos = new(324, 200), Icon = SpriteVault.BldBarracks, Accent = steel, Detail = "Barracks — Combat Dojo. Evolves Peasants into Shieldguards, teaches Combat art, and trains T3 Sunshield Bulwarks (Keep T2+, reflects 22% melee!)." });
                tree.Nodes.Add(new TechNode { Label = "ARCHERY", SubLabel = "Longbowman", CostTimber = GameCatalog.ArcheryRange.CostTimber, CostOre = GameCatalog.ArcheryRange.CostOre, Pos = new(324, 268), Icon = SpriteVault.BldArcheryRange, Accent = steel, Detail = "Archery Range — Ranged Dojo. Evolves Peasants into Longbowmen (anti-air) and teaches the Archery art." });
                tree.Nodes.Add(new TechNode { Label = "SANCTUM", SubLabel = "Sunpriest", CostTimber = GameCatalog.ArcaneSanctum.CostTimber, CostOre = GameCatalog.ArcaneSanctum.CostOre, Pos = new(324, 336), Icon = SpriteVault.BldArcaneSanctum, Accent = arc, Detail = "Arcane Sanctum — Trains Sunpriests (heal + Sunfire), teaches Arcane art, and researches Arcane Mastery." });
                tree.Nodes.Add(new TechNode { Label = "WATCHTOWER", SubLabel = "Frost / Cannon", CostTimber = GameCatalog.Watchtower.CostTimber, CostOre = GameCatalog.Watchtower.CostOre, Pos = new(540, 74), Icon = SpriteVault.BldWatchtower, Accent = steel, Detail = "Watchtower — Upgrades into Arcane Frost Spire (single-target slow) or Iron Cannon Bastion (AoE splash)." });
                tree.Nodes.Add(new TechNode { Label = "STABLES", SubLabel = "Mounted • Griffin", CostTimber = GameCatalog.Stables.CostTimber, CostOre = GameCatalog.Stables.CostOre, Pos = new(540, 152), Icon = SpriteVault.BldStables, Accent = gold, Detail = "Warhorse Stables — Mounts Shieldguard->Sunlance, Longbowman->Windstrider, Sunpriest->Dawnstrider, Stormrider Captain & Skyclaw Griffins (Keep T2+)." });
                tree.Nodes.Add(new TechNode { Label = "BLACKSMITH", SubLabel = "Arms • Siege Tech", CostTimber = GameCatalog.Blacksmith.CostTimber, CostOre = GameCatalog.Blacksmith.CostOre, Pos = new(540, 232), Icon = SpriteVault.BldBlacksmith, Accent = fire, Detail = "Blacksmith — Researches Weapons, Armor & Torsion Guild siege upgrades; crafts Ironbolt Ballistas and trains Ironbreaker, Arbalest & Pyromancer." });
                tree.Nodes.Add(new TechNode { Label = "ALTAR", SubLabel = "3 Heroes • Vigor", RequiresTier2 = true, CostTimber = GameCatalog.AltarOfLords.CostTimber, CostOre = GameCatalog.AltarOfLords.CostOre, Pos = new(540, 310), Icon = SpriteVault.BldAltar, Accent = arc, Detail = "Altar of Lords (Requires Keep T2 + Barracks) — Ascends up to 3 Heroes, revives fallen Heroes keeping Relics, and researches Sacred Vigor." });
                tree.Nodes.Add(new TechNode { Label = "FOUNDRY", SubLabel = "Sapper • Trebuchet", RequiresTier2 = true, CostTimber = GameCatalog.SiegeWorkshop.CostTimber, CostOre = GameCatalog.SiegeWorkshop.CostOre, Pos = new(756, 134), Icon = SpriteVault.BldSiegeWorkshop, Accent = fire, Detail = "Siege Foundry (Requires Keep T2 + Blacksmith) — Builds Ballistas, Alchemist Sappers (2.8× fire splash) & Brimstone Trebuchets." });
                tree.Nodes.Add(new TechNode { Label = "WYRMSPIRE", SubLabel = "Emberwyrm Dragon", RequiresTier2 = true, CostTimber = GameCatalog.DragonRoost.CostTimber, CostOre = GameCatalog.DragonRoost.CostOre, Pos = new(756, 252), Icon = SpriteVault.BldDragonRoost, Accent = fire, Detail = "Wyrmspire (Requires Keep T2 + Altar) — Hatches flying Emberwyrm Dragons & researches Volcanic Scales." });

                tree.Edges.AddRange(new[] { (0,1),(0,2),(0,3),(0,4),(2,5),(0,6),(3,7),(3,8),(3,9),(8,10),(9,11) });
                var detailLbl = new Label { Text = _ironTechSelectedDetail, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                detailLbl.AddThemeFontOverride("font", _fontBold); detailLbl.AddThemeFontSizeOverride("font_size", 12); detailLbl.AddThemeColorOverride("font_color", new Color(0.98f, 0.88f, 0.48f));
                tree.OnSelectDetail += msg => { _ironTechSelectedDetail = msg; detailLbl.Text = msg; };
                var treeCenter = new CenterContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                treeCenter.AddChild(tree);
                _loreContentBox.AddChild(treeCenter);

                var detailBar = new PanelContainer();
                detailBar.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.08f, 0.10f, 0.16f, 0.94f), new Color(0.96f, 0.82f, 0.36f, 0.52f), 1, 10, 6));
                detailBar.AddChild(detailLbl);
                _loreContentBox.AddChild(detailBar);

                // Visual Dojo Cross-Training & Stables Matrix (responsive columns for portrait phones)
                var matTitle = new Label { Text = "DOJO CROSS-TRAINING & CAVALRY COMBINATIONS", AutowrapMode = TextServer.AutowrapMode.WordSmart };
                matTitle.AddThemeFontOverride("font", _fontBold); matTitle.AddThemeFontSizeOverride("font_size", 11); matTitle.AddThemeColorOverride("font_color", new Color(0.60f, 0.88f, 1f));
                _loreContentBox.AddChild(matTitle);
                int mCols = vpSz.X < 520f ? 1 : (vpSz.X < 880f ? 2 : 3);
                var mGrid = new GridContainer { Columns = mCols, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                mGrid.AddThemeConstantOverride("h_separation", 6); mGrid.AddThemeConstantOverride("v_separation", 6);
                (string formula, string result, UnitType ut)[] combos =
                {
                    ("Combat + Archery", "Bladewarden (Hybrid)", UnitType.Warden),
                    ("Combat + Arcane", "Dawnblade (Holy Melee)", UnitType.Templar),
                    ("Archery + Arcane", "Starweaver (Frost)", UnitType.Spellbow),
                    ("All 3 Arts", "Grand Archon (T3)", UnitType.Champion),
                    ("Stables + Shieldguard", "Sunlance (Cavalry)", UnitType.KnightRider),
                    ("Stables + Longbow/Priest", "Windstrider / Dawnstrider", UnitType.HorseArcher)
                };
                foreach (var (fm, rs, ut) in combos)
                {
                    var cc = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    cc.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.06f, 0.08f, 0.14f, 0.92f), new Color(0.68f, 0.76f, 0.94f, 0.44f), 1, 8, 5));
                    var rr = new HBoxContainer(); rr.AddThemeConstantOverride("separation", 6);
                    var ic = SpriteVault.ForUnitPortrait(ut) ?? SpriteVault.ForUnitType(ut);
                    if (ic != null) rr.AddChild(new TextureRect { Texture = ic, CustomMinimumSize = new Vector2(36, 36), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
                    var vc = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    var fl = new Label { Text = fm, AutowrapMode = TextServer.AutowrapMode.WordSmart }; fl.AddThemeFontOverride("font", _fontSemi); fl.AddThemeFontSizeOverride("font_size", 10); fl.AddThemeColorOverride("font_color", new Color(0.76f, 0.84f, 0.96f));
                    var rl = new Label { Text = rs, AutowrapMode = TextServer.AutowrapMode.WordSmart }; rl.AddThemeFontOverride("font", _fontBold); rl.AddThemeFontSizeOverride("font_size", 11); rl.AddThemeColorOverride("font_color", new Color(0.98f, 0.86f, 0.42f));
                    vc.AddChild(fl); vc.AddChild(rl); rr.AddChild(vc); cc.AddChild(rr); mGrid.AddChild(cc);
                }
                _loreContentBox.AddChild(mGrid);
            }
            else if (_activeLoreTab == 2) // XENO HIVE INTERACTIVE DAG TECH TREE
            {
                _activeLoreVoiceId = "lore_xeno_hive_prologue";
                Vector2 vpSz = GetViewport().GetVisibleRect().Size;
                bool isCompactTree = vpSz.X < 980f || vpSz.Y < 540f;
                float fitH = MathF.Max(148f, vpSz.Y - 224f);
                float fitScale = Math.Clamp(MathF.Min((vpSz.X - 104f) / 868f, fitH / 356f), 0.34f, 1f);
                float activeZoom = isCompactTree && _techTreeFitPhone ? fitScale : 1f;

                var tree = new TechTreeCanvas
                {
                    LogicalSize = new Vector2(868, 356),
                    CustomMinimumSize = new Vector2(868, 356) * activeZoom,
                    Zoom = activeZoom,
                    FontBold = _fontBold,
                    FontSemi = _fontSemi,
                    TierLabels = new[] { "TIER 0 • HIVE", "TIER 1 • BROOD", "TIER 2 • LAIR", "TIER 3 • APEX" },
                    BgColor = new Color(0.055f, 0.025f, 0.078f, 0.98f)
                };
                Color bio = new(0.76f, 0.44f, 0.98f), acid = new(0.46f, 0.96f, 0.48f), apex = new(1f, 0.40f, 0.56f);
                tree.Nodes.Add(new TechNode { Label = "OVERHIVE", SubLabel = "Drone • Larva ×2", CostTimber = GameCatalog.Overhive.CostTimber, CostOre = GameCatalog.Overhive.CostOre, CostText = "Base / Lair -> Apex", Pos = new(108, 178), Icon = SpriteVault.BldXenoOverhiveT2 ?? SpriteVault.BldXenoOverhive, Accent = bio, Detail = "Overhive (T1) -> Lair (T2) -> Apex Overhive (T3). Spawns Drones with Larva speed boost, hatches Synapse Lords (Lair T2), spreads Bio-Creep & ascends Xeno Heroes (Lair T2)." });
                tree.Nodes.Add(new TechNode { Label = "BROOD PIT", SubLabel = $"+{GameCatalog.BroodPit.PopBonus} Pop • Creep", CostTimber = GameCatalog.BroodPit.CostTimber, CostOre = GameCatalog.BroodPit.CostOre, Pos = new(324, 68), Icon = SpriteVault.BldXenoBroodPit, Accent = bio, Detail = $"Brood Pit — Drone morphs permanently into a living sac adding +{GameCatalog.BroodPit.PopBonus} Population cap (+{GameCatalog.BroodPit.PopBonus + 2} with Bio-Walls Lv.2) and pulsing Bio-Creep." });
                tree.Nodes.Add(new TechNode { Label = "SPAWNING POOL", SubLabel = "Scythe • Stinger", CostTimber = GameCatalog.SpawningPool.CostTimber, CostOre = GameCatalog.SpawningPool.CostOre, Pos = new(324, 152), Icon = SpriteVault.BldXenoSpawningPool, Accent = acid, Detail = "Spawning Pool — Hatches swift Scythelings, Bile Bombers (3× structure detonation), plus Lair (T2) Ravagers & Void Stinger Chaos assassins." });
                tree.Nodes.Add(new TechNode { Label = "SPORE NEST", SubLabel = "Spitter • Lurker", CostTimber = GameCatalog.SporeNest.CostTimber, CostOre = GameCatalog.SporeNest.CostOre, Pos = new(324, 238), Icon = SpriteVault.BldXenoSporeNest, Accent = acid, Detail = "Spore Nest — Hatches anti-air Acid Spitters and Tier 2 ambushing Spore Lurkers ([B] Burrow)." });
                tree.Nodes.Add(new TechNode { Label = "EVO CHAMBER", SubLabel = "Bio-Upgrades", CostTimber = GameCatalog.EvoChamber.CostTimber, CostOre = GameCatalog.EvoChamber.CostOre, Pos = new(324, 318), Icon = SpriteVault.BldXenoEvoChamber, Accent = bio, Detail = "Evolution Chamber — Researches sharp Chitin/Claw weapons, Carapace armor, and Hive brood upgrades." });
                tree.Nodes.Add(new TechNode { Label = "SPINE CRAWLER", SubLabel = "Venom Upgrade", CostTimber = GameCatalog.SpineCrawler.CostTimber, CostOre = GameCatalog.SpineCrawler.CostOre, Pos = new(540, 102), Icon = SpriteVault.BldXenoSpineCrawler, Accent = acid, Detail = "Spine Crawler — Living ground defense tentacle. Upgrades into dripping Venom Spine Crown against heavy armor." });
                tree.Nodes.Add(new TechNode { Label = "SPORE CANNON", SubLabel = "Anti-Air Plasma", CostTimber = GameCatalog.SporeCannon.CostTimber, CostOre = GameCatalog.SporeCannon.CostOre, Pos = new(540, 198), Icon = SpriteVault.BldXenoSporeCannon, Accent = acid, Detail = "Spore Cannon — Priority anti-air spire (1.6× Air bonus). Upgrades into Bio-Plasma Spire (1.85× vs Dragons/Griffins)." });
                tree.Nodes.Add(new TechNode { Label = "BIO-SPIRE", SubLabel = "Vesper • Stinger", RequiresTier2 = true, CostTimber = GameCatalog.BioSpire.CostTimber, CostOre = GameCatalog.BioSpire.CostOre, Pos = new(756, 134), Icon = SpriteVault.BldXenoBioSpire, Accent = bio, Detail = "Bio-Spire (Requires Tier 2 Overhive + Spawning Pool) — Hatches flying Vesperwings (bouncing Bio-Glaive) & swift Void Stinger Chaos backline assassins." });
                tree.Nodes.Add(new TechNode { Label = "ABYSSAL DEN", SubLabel = "Queen • Brood • Lev", RequiresTier2 = true, CostTimber = GameCatalog.AbyssalDen.CostTimber, CostOre = GameCatalog.AbyssalDen.CostOre, Pos = new(756, 256), Icon = SpriteVault.BldXenoAbyssalDen, Accent = apex, Detail = "Abyssal Den (Requires Tier 2 Overhive + Spawning Pool) — Hatches Brood Queens, flying Spore Broodlords (spawn Scythelings!) & colossal Hive Leviathans." });

                tree.Edges.AddRange(new[] { (0,1),(0,2),(0,5),(2,3),(2,4),(3,6),(2,7),(2,8) });
                var detailLbl = new Label { Text = _xenoTechSelectedDetail, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                detailLbl.AddThemeFontOverride("font", _fontBold); detailLbl.AddThemeFontSizeOverride("font_size", 12); detailLbl.AddThemeColorOverride("font_color", new Color(0.84f, 0.96f, 0.60f));
                tree.OnSelectDetail += msg => { _xenoTechSelectedDetail = msg; detailLbl.Text = msg; };
                var treeCenter = new CenterContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                treeCenter.AddChild(tree);
                _loreContentBox.AddChild(treeCenter);

                var detailBar = new PanelContainer();
                detailBar.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.10f, 0.05f, 0.14f, 0.94f), new Color(0.76f, 0.44f, 0.98f, 0.56f), 1, 10, 6));
                detailBar.AddChild(detailLbl);
                _loreContentBox.AddChild(detailBar);

                var ruleCard = new PanelContainer();
                ruleCard.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.08f, 0.04f, 0.11f, 0.94f), new Color(0.46f, 0.96f, 0.48f, 0.48f), 1, 12, 8));
                var rl = new Label { Text = "XENO ASYMMETRY:   • Drone Morphs Permanently into Living Buildings   • All Hive Structures Slowly Self-Heal   • Bio-Creep Grants +Speed & HP Regen   • Overhive Larva Charges Cut Hatch Time in Half   • Spore Lurker [B] Burrows for Stealth & Range", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                rl.AddThemeFontOverride("font", _fontBold); rl.AddThemeFontSizeOverride("font_size", 11); rl.AddThemeColorOverride("font_color", new Color(0.76f, 0.98f, 0.66f));
                ruleCard.AddChild(rl);
                _loreContentBox.AddChild(ruleCard);

                // Visual Xeno Specialist Mutations Matrix (responsive columns matching Iron Crown Dojo Matrix)
                var xMatTitle = new Label { Text = "XENO SPECIALIST MUTATIONS & APEX STRAINS", AutowrapMode = TextServer.AutowrapMode.WordSmart };
                xMatTitle.AddThemeFontOverride("font", _fontBold); xMatTitle.AddThemeFontSizeOverride("font_size", 11); xMatTitle.AddThemeColorOverride("font_color", new Color(0.78f, 0.54f, 1f));
                _loreContentBox.AddChild(xMatTitle);
                int xCols = vpSz.X < 520f ? 1 : (vpSz.X < 880f ? 2 : 3);
                var xGrid = new GridContainer { Columns = xCols, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                xGrid.AddThemeConstantOverride("h_separation", 6); xGrid.AddThemeConstantOverride("v_separation", 6);
                (string formula, string result, UnitType ut)[] xMutations =
                {
                    ("Spawning Pool (T2+)", "Void Stinger (Chaos)", UnitType.VoidStinger),
                    ("Spore Nest (T2)", "Spore Lurker ([B] Burrow)", UnitType.SporeLurker),
                    ("Spawning Pool", "Bile Bomber (3× Siege)", UnitType.BileBomber),
                    ("Bio-Spire (T2 Overhive + Pool)", "Vesperwing (Bio-Glaive)", UnitType.Mutalisk),
                    ("Abyssal Den (T2 Overhive + Pool)", "Spore Broodlord (Siege Air)", UnitType.Broodlord),
                    ("Abyssal Den (T2 Overhive + Pool)", "Hive Leviathan (Behemoth)", UnitType.HiveLeviathan)
                };
                foreach (var (fm, rs, ut) in xMutations)
                {
                    var cc = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    cc.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.08f, 0.04f, 0.12f, 0.92f), new Color(0.72f, 0.42f, 0.96f, 0.48f), 1, 8, 5));
                    var rr = new HBoxContainer(); rr.AddThemeConstantOverride("separation", 6);
                    var ic = SpriteVault.ForUnitPortrait(ut) ?? SpriteVault.ForUnitType(ut);
                    if (ic != null) rr.AddChild(new TextureRect { Texture = ic, CustomMinimumSize = new Vector2(36, 36), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
                    var vc = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    var fl = new Label { Text = fm, AutowrapMode = TextServer.AutowrapMode.WordSmart }; fl.AddThemeFontOverride("font", _fontSemi); fl.AddThemeFontSizeOverride("font_size", 10); fl.AddThemeColorOverride("font_color", new Color(0.78f, 0.92f, 0.72f));
                    var rLbl = new Label { Text = rs, AutowrapMode = TextServer.AutowrapMode.WordSmart }; rLbl.AddThemeFontOverride("font", _fontBold); rLbl.AddThemeFontSizeOverride("font_size", 11); rLbl.AddThemeColorOverride("font_color", new Color(0.92f, 0.72f, 1f));
                    vc.AddChild(fl); vc.AddChild(rLbl); rr.AddChild(vc); cc.AddChild(rr); xGrid.AddChild(cc);
                }
                _loreContentBox.AddChild(xGrid);
            }
            else if (_activeLoreTab == 3) // 39-UNIT FILTERABLE BESTIARY WITH STAT BARS & COUNTERS
            {
                _activeLoreVoiceId = "lore_caldera_finale";
                Vector2 bVpSz = GetViewport().GetVisibleRect().Size;
                var filterRow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                filterRow.AddThemeConstantOverride("h_separation", 8);
                filterRow.AddThemeConstantOverride("v_separation", 6);
                int totCnt = 0, crownCnt = 0, xenoCnt = 0, bossCnt = 0;
                foreach (UnitType cu in Enum.GetValues<UnitType>())
                {
                    totCnt++;
                    bool cb = cu is UnitType.ForestGolem or UnitType.EmberDrake or UnitType.VoidStalker or UnitType.BoneColossus
                        or UnitType.DireWolf or UnitType.CrystalBasilisk or UnitType.MagmaBehemoth;
                    if (cb) bossCnt++;
                    else if (GameCatalog.GetUnit(cu).IsXeno) xenoCnt++;
                    else crownCnt++;
                }
                string[] fNames = { $"ALL ({totCnt})", $"IRON CROWN ({crownCnt})", $"XENO HIVE ({xenoCnt})", $"BOSSES ({bossCnt})" };
                string[] fTips =
                {
                    "Show all 39 units, heroes, and world bosses",
                    "Filter Bestiary to the 20 Iron Crown human & dragon units",
                    "Filter Bestiary to the 12 Xeno Hive alien brood organisms",
                    "Filter Bestiary to the 7 neutral World Monsters & Bosses"
                };
                float fBtnW = bVpSz.X < 520f ? 124f : 146f;
                for (int fi = 0; fi < 4; fi++)
                {
                    int idx = fi;
                    var fb = MakeButton(fNames[fi], fi == 2 ? new Color(0.46f, 0.24f, 0.56f) : (fi == 3 ? new Color(0.62f, 0.28f, 0.24f) : new Color(0.28f, 0.40f, 0.58f)), 44, bVpSz.X < 520f ? 10 : 11);
                    fb.CustomMinimumSize = new Vector2(fBtnW, 44);
                    fb.TooltipText = fTips[fi];
                    ApplyToggleStyle(fb, fi == 2 ? new Color(0.46f, 0.24f, 0.56f) : (fi == 3 ? new Color(0.62f, 0.28f, 0.24f) : new Color(0.28f, 0.40f, 0.58f)), _manualBestiaryFilter == fi);
                    fb.Pressed += () => { _manualBestiaryFilter = idx; PopulateLoreCodex(); };
                    filterRow.AddChild(fb);
                }
                _loreContentBox.AddChild(filterRow);

                var grid = new GridContainer { Columns = manualCols, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8);
                foreach (UnitType ut in Enum.GetValues<UnitType>())
                {
                    bool isBoss = ut is UnitType.ForestGolem or UnitType.EmberDrake or UnitType.VoidStalker or UnitType.BoneColossus
                        or UnitType.DireWolf or UnitType.CrystalBasilisk or UnitType.MagmaBehemoth;
                    var spec = GameCatalog.GetUnit(ut);
                    bool isXeno = spec.IsXeno;
                    if (_manualBestiaryFilter == 1 && (isXeno || isBoss)) continue;
                    if (_manualBestiaryFilter == 2 && (!isXeno || isBoss)) continue;
                    if (_manualBestiaryFilter == 3 && !isBoss) continue;

                    var info = LoreCatalog.GetUnitTacticalInfo(ut);
                    Color acc = isBoss ? new Color(1f, 0.46f, 0.34f) : (isXeno ? new Color(0.76f, 0.46f, 0.96f) : new Color(0.96f, 0.82f, 0.40f));
                    var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    card.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.055f, 0.068f, 0.115f, 0.94f), new Color(acc.R, acc.G, acc.B, 0.52f), 1, 10, 8));
                    var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 10);
                    var icon = SpriteVault.ForUnitPortrait(ut) ?? SpriteVault.ForUnitType(ut);
                    if (icon != null)
                        row.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(62, 62), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
                    var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; col.AddThemeConstantOverride("separation", 2);
                    var head = new HBoxContainer();
                    var nm = new Label { Text = spec.Name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    nm.AddThemeFontOverride("font", _fontTitle); nm.AddThemeFontSizeOverride("font_size", 14); nm.AddThemeColorOverride("font_color", acc.Lightened(0.12f));
                    head.AddChild(nm);
                    if (isBoss)
                    {
                        bool trueBoss = SimulationWorld.IsNeutralBoss(ut);
                        var bossTag = new Label { Text = trueBoss ? "BOSS" : "CREEP" };
                        bossTag.AddThemeFontOverride("font", _fontBold); bossTag.AddThemeFontSizeOverride("font_size", 11); bossTag.AddThemeColorOverride("font_color", trueBoss ? new Color(1f, 0.56f, 0.40f) : new Color(0.84f, 0.78f, 0.52f));
                        head.AddChild(bossTag);
                    }
                    else
                    {
                        head.AddChild(MakeCostIconRow(spec.TrainCostTimber, spec.TrainCostOre, _fontBold, 12, 11, false, out _, out _));
                    }
                    string dtTag = GameCatalog.GetDamageTypeName(GameCatalog.GetUnitSpecDamageType(spec));
                    string atTag = GameCatalog.GetArmorTypeName(GameCatalog.GetUnitSpecArmorType(spec));
                    var rt = new Label { Text = $"{info.RoleTag}  •  {dtTag} / {atTag}" };
                    rt.AddThemeFontOverride("font", _fontBold); rt.AddThemeFontSizeOverride("font_size", 11); rt.AddThemeColorOverride("font_color", new Color(0.68f, 0.82f, 0.96f));
                    var bars = new GridContainer { Columns = 2 };
                    bars.AddThemeConstantOverride("h_separation", 8); bars.AddThemeConstantOverride("v_separation", 2);
                    bars.AddChild(MakeManualMiniBar("HP", spec.MaxHp, 1000f, new Color(0.32f, 0.88f, 0.46f), $"{(int)spec.MaxHp}"));
                    bars.AddChild(MakeManualMiniBar("DMG", spec.AttackDamage, 70f, new Color(0.96f, 0.44f, 0.34f), $"{(int)spec.AttackDamage}"));
                    string armTxt = spec.Armor % 1f > 0.01f ? $"{spec.Armor:F1}" : $"{(int)spec.Armor}";
                    bars.AddChild(MakeManualMiniBar("ARM", spec.Armor, 12f, new Color(0.46f, 0.74f, 0.98f), armTxt));
                    bars.AddChild(MakeManualMiniBar("RNG", spec.AttackRange, 320f, new Color(0.96f, 0.80f, 0.32f), $"{(int)spec.AttackRange}"));
                    var counters = new Label { Text = $"+ {info.StrongVs}   •   × {info.WeakVs}", AutowrapMode = TextServer.AutowrapMode.WordSmart };
                    counters.AddThemeFontOverride("font", _fontBold); counters.AddThemeFontSizeOverride("font_size", 11); counters.AddThemeColorOverride("font_color", new Color(0.62f, 0.96f, 0.68f));
                    var note = new Label { Text = info.AbilityNote, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                    note.AddThemeFontOverride("font", _fontSemi); note.AddThemeFontSizeOverride("font_size", 11); note.AddThemeColorOverride("font_color", new Color(0.84f, 0.86f, 0.92f));
                    var cmdLbl = new Label { Text = GameCatalog.GetUnitCommandSummary(ut), AutowrapMode = TextServer.AutowrapMode.WordSmart };
                    cmdLbl.AddThemeFontOverride("font", _fontBold); cmdLbl.AddThemeFontSizeOverride("font_size", 10); cmdLbl.AddThemeColorOverride("font_color", new Color(0.56f, 0.88f, 1f));
                    col.AddChild(head); col.AddChild(rt); col.AddChild(bars); col.AddChild(counters); col.AddChild(note); col.AddChild(cmdLbl);
                    row.AddChild(col); card.AddChild(row);
                    grid.AddChild(card);
                }
                _loreContentBox.AddChild(grid);
            }
            else if (_activeLoreTab == 4) // ITEMS (16) & SHRINES (3)
            {
                _activeLoreVoiceId = "lore_chronicle_intro";
                var shTitle = new Label { Text = "NEUTRAL SHRINES & WAYFARER MERCHANT" };
                shTitle.AddThemeFontOverride("font", _fontBold); shTitle.AddThemeFontSizeOverride("font_size", 11); shTitle.AddThemeColorOverride("font_color", new Color(0.56f, 0.92f, 1f));
                _loreContentBox.AddChild(shTitle);
                var shRow = new GridContainer { Columns = manualCols == 1 ? 1 : 3, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                shRow.AddThemeConstantOverride("h_separation", 8); shRow.AddThemeConstantOverride("v_separation", 8);
                (string name, string desc, Color sc)[] shrines =
                {
                    ("Healing Fountain", "Gentle silver spring restoring +9 HP/s to any friendly or rival unit standing inside its ring.", new Color(0.32f, 0.86f, 1f)),
                    ("Wayfarer Merchant", "Sells 3 wares: Healing Salve & Town Portal (carried consumables, [C]/[N]) plus Orb of Venom (poison splash). Also hires Mercenaries (Sellsword, Outrider, Alchemist Sapper; restocks every 90s).", new Color(1f, 0.82f, 0.30f)),
                    ("Shrine of Fury", "Crimson-gold war brazier empowering nearby units with +35% DMG, +20% attack speed, +18% move speed & +3 Armor.", new Color(1f, 0.40f, 0.20f))
                };
                foreach (var (sn, sd, sc) in shrines)
                {
                    var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    card.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.06f, 0.075f, 0.12f, 0.94f), new Color(sc.R, sc.G, sc.B, 0.62f), 1, 10, 8));
                    var vc = new VBoxContainer(); vc.AddThemeConstantOverride("separation", 3);
                    var nl = new Label { Text = sn }; nl.AddThemeFontOverride("font", _fontTitle); nl.AddThemeFontSizeOverride("font_size", 14); nl.AddThemeColorOverride("font_color", sc);
                    var dl = new Label { Text = sd, AutowrapMode = TextServer.AutowrapMode.WordSmart }; dl.AddThemeFontOverride("font", _fontSemi); dl.AddThemeFontSizeOverride("font_size", 11); dl.AddThemeColorOverride("font_color", new Color(0.88f, 0.90f, 0.92f));
                    vc.AddChild(nl); vc.AddChild(dl); card.AddChild(vc); shRow.AddChild(card);
                }
                _loreContentBox.AddChild(shRow);

                var itTitle = new Label { Text = "ALL 16 WORLD RELICS, TOMES & SCROLLS" };
                itTitle.AddThemeFontOverride("font", _fontBold); itTitle.AddThemeFontSizeOverride("font_size", 11); itTitle.AddThemeColorOverride("font_color", new Color(1f, 0.86f, 0.40f));
                _loreContentBox.AddChild(itTitle);
                var grid = new GridContainer { Columns = manualCols, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8);
                foreach (var r in LoreCatalog.Relics)
                {
                    bool instant = GameCatalog.IsInstantConsumableRelic(r.Kind);
                    Color badgeCol = instant ? new Color(0.36f, 0.90f, 1f) : new Color(1f, 0.84f, 0.34f);
                    var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    card.AddThemeStyleboxOverride("panel", MakePanelStyle(instant ? new Color(0.05f, 0.08f, 0.11f, 0.94f) : new Color(0.08f, 0.065f, 0.045f, 0.94f), new Color(badgeCol.R, badgeCol.G, badgeCol.B, 0.62f), 1, 10, 8));
                    var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 10);
                    Texture2D? rTex = SpriteVault.ForRelic(r.Kind) ?? SpriteVault.IconRelicCrown;
                    if (rTex != null)
                        row.AddChild(new TextureRect { Texture = rTex, CustomMinimumSize = new Vector2(44, 44), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
                    var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; col.AddThemeConstantOverride("separation", 2);
                    var hd = new HBoxContainer();
                    var nm = new Label { Text = r.Name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    nm.AddThemeFontOverride("font", _fontTitle); nm.AddThemeFontSizeOverride("font_size", 14); nm.AddThemeColorOverride("font_color", badgeCol);
                    var bg = new Label { Text = r.Kind == RelicKind.ScrollOfProtection ? "CONSUMABLE" : (instant ? "INSTANT" : "RELIC") };
                    bg.AddThemeFontOverride("font", _fontBold); bg.AddThemeFontSizeOverride("font_size", 11); bg.AddThemeColorOverride("font_color", badgeCol.Lightened(0.25f));
                    hd.AddChild(nm); hd.AddChild(bg);
                    var ol = new Label { Text = r.OriginLore, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                    ol.AddThemeFontOverride("font", _fontSemi); ol.AddThemeFontSizeOverride("font_size", 11); ol.AddThemeColorOverride("font_color", new Color(0.88f, 0.88f, 0.86f));
                    var ef = new Label { Text = r.EffectSummary, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                    ef.AddThemeFontOverride("font", _fontBold); ef.AddThemeFontSizeOverride("font_size", 11); ef.AddThemeColorOverride("font_color", new Color(0.58f, 0.96f, 0.68f));
                    col.AddChild(hd); col.AddChild(ol); col.AddChild(ef);
                    row.AddChild(col); card.AddChild(row);
                    grid.AddChild(card);
                }
                _loreContentBox.AddChild(grid);
            }
            else // 5: CHRONICLES & FACTIONS
            {
                _activeLoreVoiceId = "lore_chronicle_intro";
                foreach (var ch in LoreCatalog.Chapters)
                {
                    var card = new PanelContainer();
                    card.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.07f, 0.08f, 0.13f, 0.90f), new Color(0.84f, 0.68f, 0.32f, 0.52f), 1, 14, 10));
                    var cb = new VBoxContainer(); cb.AddThemeConstantOverride("separation", 4);
                    var headRow = new HBoxContainer();
                    var titleCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                    var era = new Label { Text = ch.EraTag };
                    era.AddThemeFontOverride("font", _fontBold); era.AddThemeFontSizeOverride("font_size", 11);
                    era.AddThemeColorOverride("font_color", new Color(0.58f, 0.88f, 1f));
                    var ttl = new Label { Text = ch.Title };
                    ttl.AddThemeFontOverride("font", _fontTitle); ttl.AddThemeFontSizeOverride("font_size", 18);
                    ttl.AddThemeColorOverride("font_color", new Color(0.98f, 0.86f, 0.42f));
                    titleCol.AddChild(era); titleCol.AddChild(ttl);
                    headRow.AddChild(titleCol);
                    string vId = ch.VoiceId;
                    var hear = MakeButton("LISTEN", new Color(0.52f, 0.36f, 0.72f), 44, 11);
                    hear.CustomMinimumSize = new Vector2(88, 44);
                    hear.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                    hear.Pressed += () => OnPlayLoreVoice?.Invoke(vId);
                    headRow.AddChild(hear);
                    cb.AddChild(headRow);
                    var body = new Label { Text = ch.Body, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                    body.AddThemeFontOverride("font", _fontSemi); body.AddThemeFontSizeOverride("font_size", 12);
                    body.AddThemeColorOverride("font_color", new Color(0.90f, 0.90f, 0.86f));
                    cb.AddChild(body);
                    card.AddChild(cb);
                    _loreContentBox.AddChild(card);
                }
                foreach (var fac in LoreCatalog.Factions)
                {
                    bool xeno = fac.Race == RaceId.XenoHive;
                    Color acc = xeno ? new Color(0.76f, 0.46f, 0.96f) : new Color(0.98f, 0.82f, 0.36f);
                    var card = new PanelContainer();
                    card.AddThemeStyleboxOverride("panel", MakePanelStyle(xeno ? new Color(0.08f, 0.045f, 0.11f, 0.92f) : new Color(0.055f, 0.075f, 0.13f, 0.92f), new Color(acc.R, acc.G, acc.B, 0.64f), 1, 14, 12));
                    var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 12);
                    Texture2D? emblem = xeno ? SpriteVault.BldXenoOverhiveT3 ?? SpriteVault.BldXenoOverhive : SpriteVault.BldKeepT3 ?? SpriteVault.BldKeep;
                    if (emblem != null)
                        row.AddChild(new TextureRect { Texture = emblem, CustomMinimumSize = new Vector2(76, 76), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
                    var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; col.AddThemeConstantOverride("separation", 3);
                    var nm = new Label { Text = fac.Name + "  —  " + fac.Subtitle };
                    nm.AddThemeFontOverride("font", _fontTitle); nm.AddThemeFontSizeOverride("font_size", 18); nm.AddThemeColorOverride("font_color", acc);
                    var sum = new Label { Text = fac.Summary, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                    sum.AddThemeFontOverride("font", _fontSemi); sum.AddThemeFontSizeOverride("font_size", 12); sum.AddThemeColorOverride("font_color", new Color(0.88f, 0.90f, 0.94f));
                    var kf = new Label { Text = $"Key Figures: {fac.KeyFigures}", AutowrapMode = TextServer.AutowrapMode.WordSmart };
                    kf.AddThemeFontOverride("font", _fontBold); kf.AddThemeFontSizeOverride("font_size", 11); kf.AddThemeColorOverride("font_color", acc.Lightened(0.15f));
                    col.AddChild(nm); col.AddChild(sum); col.AddChild(kf);
                    string vId = fac.VoiceId;
                    var hear = MakeButton("HEAR VOICE", xeno ? new Color(0.52f, 0.24f, 0.68f) : new Color(0.28f, 0.44f, 0.68f), 44, 11);
                    hear.CustomMinimumSize = new Vector2(120, 44); hear.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
                    hear.Pressed += () => OnPlayLoreVoice?.Invoke(vId);
                    col.AddChild(hear);
                    row.AddChild(col); card.AddChild(row);
                    _loreContentBox.AddChild(card);
                }
            }
            if (_loreScroll != null) _loreScroll.ScrollVertical = 0;
        }

        private void BuildSaveLoadModal()
        {
            _saveLoadModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _saveLoadModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _saveLoadModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.02f, 0.025f, 0.045f, 0.86f), Colors.Transparent, 0));
            _root.AddChild(_saveLoadModal);

            var center = new CenterContainer(); _saveLoadModal.AddChild(center);
            var card = new PanelContainer { CustomMinimumSize = new Vector2(690, 588) };
            card.AddThemeStyleboxOverride("panel", MakeAppleSheetStyle(24, 20));
            center.AddChild(card);
            RegisterResponsiveModal(card, new Vector2(690, 588), 24, 20);

            var rootBox = new VBoxContainer();
            rootBox.AddThemeConstantOverride("separation", 10);
            card.AddChild(rootBox);
            AddModalHeader(rootBox, "SAVE / LOAD GAME", "Persist your campaign, skirmish or survival progress", new Color(0.98f, 0.85f, 0.44f));

            _saveLoadHintLbl = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _saveLoadHintLbl.AddThemeFontOverride("font", _fontSemi);
            _saveLoadHintLbl.AddThemeFontSizeOverride("font_size", 13);
            _saveLoadHintLbl.AddThemeColorOverride("font_color", new Color(0.76f, 0.86f, 0.96f));
            rootBox.AddChild(_saveLoadHintLbl);

            _saveLoadListBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _saveLoadListBox.AddThemeConstantOverride("separation", 8);
            rootBox.AddChild(WrapScrollableBody(_saveLoadListBox));

            rootBox.AddChild(MakeAppleDivider());
            var closeBtn = MakeAppleButton("CLOSE", new Color(0.18f, 0.20f, 0.26f), 44, 15);
            closeBtn.CustomMinimumSize = new Vector2(156, 44);
            closeBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            closeBtn.TooltipText = "Close Save / Load menu [Esc]";
            closeBtn.Pressed += () => CloseSaveLoadModal();
            rootBox.AddChild(closeBtn);
        }

        private void AddMapBtn(Container row, string label, MapPreset preset)
        {
            var meta = WorldMap.GetPresetMeta(preset);
            var b = MakeAppleButton(label, new Color(0.16f, 0.22f, 0.30f), 54, 11);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.CustomMinimumSize = new Vector2(128, 54);
            b.TooltipText = $"{meta.Name} ({meta.Width}x{meta.Height} · {meta.Tag}): {meta.Summary}";
            AttachHudTooltipInspector(b, () => ($"{meta.Name} ({meta.Width}x{meta.Height})", $"{meta.Tag} — {meta.Summary}", SpriteVault.IconDutyBuild));
            b.Pressed += () =>
            {
                if (ConsumeSuppressedHudPress(b)) return;
                HideHudInfoPopover();
                OnSelectMapPreset?.Invoke(preset);
            };
            _mapBtns[preset] = b; row.AddChild(b);
        }

        public void HideEndModal()
        {
            if (_endModal != null) _endModal.Visible = false;
        }

        public void HideBattleSetupModal()
        {
            if (_battleSetupModal != null) _battleSetupModal.Visible = false;
            if (_activeTopModal == _battleSetupModal) _activeTopModal = null;
        }

        public void ShowBattleSetupModal()
        {
            if (_battleSetupModal != null) OpenTopModal(_battleSetupModal);
        }

        private void AddAiStyleBtn(Container row, string label, int styleId)
        {
            var b = MakeAppleButton(label, new Color(0.16f, 0.22f, 0.30f), 44, 13);
            b.CustomMinimumSize = new Vector2(118, 44);
            string aiTip = styleId switch
            {
                (int)AiStrategyStyle.Balanced => "Well-rounded economy, steady expansion, mixed army & Hero raiding.",
                (int)AiStrategyStyle.Rush => "Early aggressive raids with fast Barracks/Spawning Pool pressure and flanking.",
                (int)AiStrategyStyle.EcoExpand => "Booms workers early, contests Starwarden Relays & fields massive late-game armies.",
                (int)AiStrategyStyle.TechAirSiege => "Fast-techs to Tier 2/3 air wings (Dragons, Griffins, Vesperwings) and siege.",
                (int)AiStrategyStyle.Turtle => "Fortifies with layered upgraded towers before launching heavy late-game pushes.",
                _ => "Randomizes the rival AI commander's build order and army doctrine each match."
            };
            b.TooltipText = aiTip;
            AttachHudTooltipInspector(b, () => ($"{label} AI", aiTip, SpriteVault.IconCmdCrown));
            b.Pressed += () =>
            {
                if (ConsumeSuppressedHudPress(b)) return;
                HideHudInfoPopover();
                OnSelectAiStrategy?.Invoke(styleId);
            };
            _aiStyleBtns[styleId] = b; row.AddChild(b);
        }

        private void AddDiffBtn(Container row, string label, SkirmishDifficulty diff)
        {
            var b = MakeAppleButton(label, new Color(0.22f, 0.20f, 0.30f), 48, 14);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.CustomMinimumSize = new Vector2(110, 48);
            b.TooltipText = diff switch
            {
                SkirmishDifficulty.Squire => "Easy (Casual) — Relaxed AI pace, zero AI resource bonuses, extra starting funds & forgiving combat.",
                SkirmishDifficulty.Lord => "Normal — Classic RTS pace with modest AI pressure and a gentle opening.",
                _ => "Hard — Full tactical AI with upgrades, expansions, flanking & equal combat stats."
            };
            b.Pressed += () => OnSelectDifficulty?.Invoke(diff);
            _diffBtns[diff] = b; row.AddChild(b);
        }

        private void AddRaceBtn(Container row, string label, RaceId race, bool isPlayer)
        {
            Color col = race == RaceId.XenoHive ? new Color(0.36f, 0.16f, 0.44f) : new Color(0.18f, 0.26f, 0.40f);
            var b = MakeAppleButton(label, col, 50, 15);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.CustomMinimumSize = new Vector2(140, 50);
            b.Pressed += () => { if (isPlayer) OnSelectPlayerRace?.Invoke(race); else OnSelectEnemyRace?.Invoke(race); };
            if (isPlayer) _pRaceBtns[race] = b; else _eRaceBtns[race] = b;
            row.AddChild(b);
        }

        private void BuildPauseModal()
        {
            // Non-blocking Voice Subtitle/Caption pill centered above bottom dock
            _subtitlePanel = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, GrowHorizontal = Control.GrowDirection.Both, GrowVertical = Control.GrowDirection.Begin };
            _subtitlePanel.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.03f, 0.04f, 0.07f, 0.86f), new Color(0.88f, 0.74f, 0.34f, 0.65f), 1, 14, 6));
            _subtitlePanel.AnchorLeft = 0.5f; _subtitlePanel.AnchorRight = 0.5f; _subtitlePanel.AnchorTop = 1f; _subtitlePanel.AnchorBottom = 1f;
            _subtitlePanel.OffsetLeft = -280f; _subtitlePanel.OffsetRight = 280f; _subtitlePanel.OffsetTop = -256f; _subtitlePanel.OffsetBottom = -222f;
            _subtitleLbl = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
            _subtitleLbl.AddThemeFontOverride("font", _fontSemi); _subtitleLbl.AddThemeFontSizeOverride("font_size", 13);
            _subtitleLbl.AddThemeColorOverride("font_color", new Color(0.98f, 0.94f, 0.80f));
            _subtitleLbl.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.92f));
            _subtitleLbl.AddThemeConstantOverride("shadow_offset_y", 1);
            _subtitlePanel.AddChild(_subtitleLbl);
            _subtitlePanel.ZIndex = 240;
            _root.AddChild(_subtitlePanel);

            // Dedicated Commander Medals & Lifetime Stats Modal
            _medalsModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _medalsModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _medalsModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.02f, 0.025f, 0.045f, 0.84f), Colors.Transparent, 0));
            _root.AddChild(_medalsModal);
            var mCenter = new CenterContainer(); _medalsModal.AddChild(mCenter);
            var mCard = new PanelContainer { CustomMinimumSize = new Vector2(620, 500) };
            mCard.AddThemeStyleboxOverride("panel", MakeAppleSheetStyle(24, 20));
            mCenter.AddChild(mCard);
            var mBox = new VBoxContainer(); mBox.AddThemeConstantOverride("separation", 10); mCard.AddChild(mBox);
            AddModalHeader(mBox, "COMMANDER MEDALS", "Lifetime battle honors & achievements", new Color(1f, 0.86f, 0.36f));
            _medalsStatsLbl = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _medalsStatsLbl.AddThemeFontOverride("font", _fontBold); _medalsStatsLbl.AddThemeFontSizeOverride("font_size", 13);
            _medalsStatsLbl.AddThemeColorOverride("font_color", new Color(0.78f, 0.90f, 1f));
            mBox.AddChild(_medalsStatsLbl);
            _medalsProgBar = new ProgressBar { ShowPercentage = false, MaxValue = 16, CustomMinimumSize = new Vector2(0, 10), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            var mpBg = MakePanelStyle(new Color(0.06f, 0.07f, 0.11f, 0.96f), new Color(0.82f, 0.66f, 0.28f, 0.85f), 1, 0, 0);
            if (mpBg is StyleBoxFlat mpBgF) mpBgF.SetCornerRadiusAll(4);
            var mpFill = MakePanelStyle(new Color(0.96f, 0.78f, 0.26f), new Color(1f, 0.92f, 0.60f, 0.78f), 1, 0, 0);
            if (mpFill is StyleBoxFlat mpFillF) mpFillF.SetCornerRadiusAll(3);
            _medalsProgBar.AddThemeStyleboxOverride("background", mpBg);
            _medalsProgBar.AddThemeStyleboxOverride("fill", mpFill);
            mBox.AddChild(_medalsProgBar);
            var mScroll = new ScrollContainer { CustomMinimumSize = new Vector2(560, 310), SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            ApplySleekScrollbarTheme(mScroll);
            RegisterTouchScroll(mScroll);
            _medalsGrid = new GridContainer { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _medalsGrid.AddThemeConstantOverride("h_separation", 10); _medalsGrid.AddThemeConstantOverride("v_separation", 8);
            mScroll.AddChild(_medalsGrid);
            mBox.AddChild(mScroll);
            var mClose = MakeAppleButton("CLOSE", new Color(0.18f, 0.20f, 0.26f), 46, 15);
            mClose.CustomMinimumSize = new Vector2(150, 46); mClose.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            mClose.TooltipText = "Close Commander Medals [Esc]";
            mClose.Pressed += () => CloseTopModal(_medalsModal);
            mBox.AddChild(mClose);
            RegisterResponsiveModal(mCard, new Vector2(620, 500), 24, 20, mScroll, 310f);

            _pauseModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _pauseModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _pauseModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.015f, 0.02f, 0.035f, 0.78f), Colors.Transparent, 0));
            _root.AddChild(_pauseModal);

            var center = new CenterContainer(); _pauseModal.AddChild(center);
            var card = new PanelContainer { CustomMinimumSize = new Vector2(540, 564) };
            card.AddThemeStyleboxOverride("panel", MakeAppleSheetStyle(24, 16));
            center.AddChild(card);
            RegisterResponsiveModal(card, new Vector2(540, 564), 24, 16);

            var rootBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
            rootBox.AddThemeConstantOverride("separation", 9);
            card.AddChild(rootBox);

            var pHdr = AddModalHeader(rootBox, "PAUSED", "Match halted — quick actions & settings", new Color(0.98f, 0.85f, 0.44f));
            _pauseHeaderLbl = pHdr.Title;
            _pauseSubLbl = pHdr.Sub;

            _pauseTabTray = CreateSegmentedControl(PauseTabLabels, SelectPauseTab, out _pauseTabBtns, 46, 14);
            if (_pauseTabBtns.Length >= 3)
            {
                _pauseTabBtns[0].TooltipText = "Match actions: Save/Load, Lore Codex, How to Play & Restart";
                _pauseTabBtns[1].TooltipText = "Adjust Music, SFX, Ambience, Voice volume & subtitle captions";
                _pauseTabBtns[2].TooltipText = "Configure UI Scale, HUD Layout, Colorblind Palette, Screen Shake & Medals";
            }
            rootBox.AddChild(_pauseTabTray);

            // Pinned quick-action bar strictly outside scroll container so RESUME & END GAME are always 1-tap visible
            var pinnedTopRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            _pausePinnedRow = pinnedTopRow;
            pinnedTopRow.AddThemeConstantOverride("separation", 10);
            var resume = MakeAppleButton("RESUME MATCH", new Color(0.20f, 0.50f, 0.28f), 44, 15, primary: true);
            resume.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            resume.TooltipText = "Resume the current match [Esc / Pause]";
            resume.Pressed += () => OnResumeMatch?.Invoke();
            _pauseResumeBtn = resume;
            var endGame = MakeAppleButton("END GAME", new Color(0.56f, 0.18f, 0.18f), 44, 15);
            endGame.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            endGame.TooltipText = "Tap twice to end the current match and return to the Main Menu";
            _pauseEndGameBtn = endGame;
            endGame.Pressed += () =>
            {
                if (_pauseEndConfirmTimer > 0f)
                {
                    _pauseEndConfirmTimer = 0f;
                    endGame.Text = "END GAME";
                    OnReturnToTitle?.Invoke();
                }
                else
                {
                    _pauseEndConfirmTimer = 3.5f;
                    endGame.Text = "CONFIRM END?";
                }
            };
            pinnedTopRow.AddChild(resume);
            pinnedTopRow.AddChild(endGame);
            rootBox.AddChild(pinnedTopRow);

            var tabStack = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            tabStack.AddThemeConstantOverride("separation", 10);
            rootBox.AddChild(WrapScrollableBody(tabStack));

            // TAB 0: GAME (clean, focused, zero clutter)
            var tabGame = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            tabGame.AddThemeConstantOverride("separation", 12);
            _pauseTabPanels[0] = tabGame;

            tabGame.AddChild(MakeAppleSectionLabel("Match Actions"));
            var actionsCard = new PanelContainer();
            actionsCard.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(14, 14));
            var actionsGrid = new GridContainer { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            actionsGrid.AddThemeConstantOverride("h_separation", 10);
            actionsGrid.AddThemeConstantOverride("v_separation", 10);
            var saveLoadPauseBtn = MakeAppleButton("SAVE / LOAD", new Color(0.20f, 0.36f, 0.56f), 48, 14, false, SpriteVault.IconMenuSave, 18);
            saveLoadPauseBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            saveLoadPauseBtn.TooltipText = "Save your match to a slot or load a previous save [F5 / F9]";
            saveLoadPauseBtn.Pressed += () => OnOpenSaveLoad?.Invoke(true);
            var lorePauseBtn = MakeAppleButton("LORE CODEX", new Color(0.40f, 0.24f, 0.56f), 48, 14, false, SpriteVault.IconMenuDisplay, 18);
            lorePauseBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            lorePauseBtn.TooltipText = "Read and listen to the Chronicles of Valenreach";
            lorePauseBtn.Pressed += () => ShowLoreCodex(5);
            var howBtn = MakeAppleButton("HOW TO PLAY", new Color(0.18f, 0.44f, 0.32f), 48, 14, false, SpriteVault.IconMenuMedals, 18);
            howBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            howBtn.TooltipText = "Open the Field Manual, Tech Tree DAG & Bestiary";
            howBtn.Pressed += () => ShowLoreCodex(0);
            _pauseRestartBtn = MakeAppleButton("RESTART", new Color(0.24f, 0.34f, 0.52f), 48, 14, false, SpriteVault.IconCmdAttack, 18);
            _pauseRestartBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _pauseRestartBtn.TooltipText = "Restart the current mission or battle from the beginning";
            _pauseRestartBtn.Pressed += () => (OnRestartCurrentMode ?? OnStartMatch)?.Invoke();
            actionsGrid.AddChild(saveLoadPauseBtn);
            actionsGrid.AddChild(lorePauseBtn);
            actionsGrid.AddChild(howBtn);
            actionsGrid.AddChild(_pauseRestartBtn);
            actionsCard.AddChild(actionsGrid);
            tabGame.AddChild(actionsCard);

            if (!IsWeb)
            {
                tabGame.AddChild(MakeAppleDivider());
                var navExitRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
                navExitRow.AddThemeConstantOverride("separation", 10);
                var exit = MakeAppleButton("EXIT TO DESKTOP", new Color(0.42f, 0.16f, 0.16f), 48, 15);
                exit.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                exit.TooltipText = "Save preferences and exit Forsaken Lords to desktop";
                exit.Pressed += () => OnExitGame?.Invoke();
                navExitRow.AddChild(exit);
                tabGame.AddChild(navExitRow);
            }
            tabStack.AddChild(tabGame);

            // TAB 1: AUDIO (spacious sliders with hairline dividers)
            var tabAudio = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            tabAudio.AddThemeConstantOverride("separation", 10);
            _pauseTabPanels[1] = tabAudio;

            tabAudio.AddChild(MakeAppleSectionLabel("Volume"));
            var audioPanel = new PanelContainer();
            audioPanel.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(16, 12));
            var audioBox = new VBoxContainer();
            audioBox.AddThemeConstantOverride("separation", 6);
            audioPanel.AddChild(audioBox);

            var musicRow = new HBoxContainer(); musicRow.AddThemeConstantOverride("separation", 12);
            _musicToggleBtn = MakeAppleButton("MUSIC: ON", new Color(0.18f, 0.28f, 0.42f), 44, 13);
            _musicToggleBtn.CustomMinimumSize = new Vector2(118, 44);
            _musicToggleBtn.TooltipText = "Mute or unmute orchestral & Xeno Hive music tracks [Alt+M]";
            _musicToggleBtn.Pressed += () => OnToggleMusic?.Invoke();
            _musicSlider = CreateTouchSlider(0, 100, 5, 85, 110, 44);
            _musicSlider.TooltipText = "Drag to adjust background music volume (0%–100%)";
            _musicSlider.ValueChanged += v => { if (_syncingSliders) return; _musicVolLbl.Text = $"{(int)MathF.Round((float)v)}%"; OnMusicVolumeChanged?.Invoke((float)v / 100f); };
            _musicVolLbl = MakeStatLabel("85%", new Color(0.98f, 0.90f, 0.62f)); _musicVolLbl.CustomMinimumSize = new Vector2(50, 0); _musicVolLbl.HorizontalAlignment = HorizontalAlignment.Right;
            musicRow.AddChild(_musicToggleBtn); musicRow.AddChild(_musicSlider); musicRow.AddChild(_musicVolLbl); audioBox.AddChild(musicRow);
            audioBox.AddChild(MakeAppleDivider());

            var sfxRow = new HBoxContainer(); sfxRow.AddThemeConstantOverride("separation", 12);
            _sfxToggleBtn = MakeAppleButton("SFX: ON", new Color(0.18f, 0.28f, 0.42f), 44, 13);
            _sfxToggleBtn.CustomMinimumSize = new Vector2(118, 44);
            _sfxToggleBtn.TooltipText = "Mute or unmute combat sound effects and unit voices";
            _sfxToggleBtn.Pressed += () => OnToggleSfx?.Invoke();
            _sfxSlider = CreateTouchSlider(0, 100, 5, 90, 110, 44);
            _sfxSlider.TooltipText = "Drag to adjust combat & UI sound effects volume (0%–100%)";
            _sfxSlider.ValueChanged += v =>
            {
                if (_syncingSliders) return;
                _sfxVolLbl.Text = $"{(int)MathF.Round((float)v)}%";
                bool sfxOff = _sfxToggleBtn != null && _sfxToggleBtn.Text.Contains("OFF");
                RefreshVoiceSliderMuteVisual(sfxOff, (float)v / 100f, _voiceSlider != null ? (float)_voiceSlider.Value / 100f : 0.95f);
                OnSfxVolumeChanged?.Invoke((float)v / 100f);
            };
            _sfxVolLbl = MakeStatLabel("90%", new Color(0.98f, 0.90f, 0.62f)); _sfxVolLbl.CustomMinimumSize = new Vector2(50, 0); _sfxVolLbl.HorizontalAlignment = HorizontalAlignment.Right;
            sfxRow.AddChild(_sfxToggleBtn); sfxRow.AddChild(_sfxSlider); sfxRow.AddChild(_sfxVolLbl); audioBox.AddChild(sfxRow);
            audioBox.AddChild(MakeAppleDivider());

            var ambRow = new HBoxContainer(); ambRow.AddThemeConstantOverride("separation", 12);
            var ambTag = MakeStatLabel("AMBIENCE", new Color(0.68f, 0.88f, 0.96f)); ambTag.CustomMinimumSize = new Vector2(118, 44); ambTag.VerticalAlignment = VerticalAlignment.Center; ambTag.AddThemeFontSizeOverride("font_size", 14);
            _ambSlider = CreateTouchSlider(0, 100, 5, 70, 110, 44);
            _ambSlider.TooltipText = "Drag to adjust map weather & ambient environment volume (0%–100%)";
            _ambSlider.ValueChanged += v => { if (_syncingSliders) return; _ambVolLbl.Text = $"{(int)MathF.Round((float)v)}%"; OnAmbienceVolumeChanged?.Invoke((float)v / 100f); };
            _ambVolLbl = MakeStatLabel("70%", new Color(0.98f, 0.90f, 0.62f)); _ambVolLbl.CustomMinimumSize = new Vector2(50, 0); _ambVolLbl.HorizontalAlignment = HorizontalAlignment.Right;
            ambRow.AddChild(ambTag); ambRow.AddChild(_ambSlider); ambRow.AddChild(_ambVolLbl); audioBox.AddChild(ambRow);
            audioBox.AddChild(MakeAppleDivider());

            var vocRow = new HBoxContainer(); vocRow.AddThemeConstantOverride("separation", 12);
            var vocTag = MakeStatLabel("VOICES", new Color(0.98f, 0.84f, 0.56f)); vocTag.CustomMinimumSize = new Vector2(118, 44); vocTag.VerticalAlignment = VerticalAlignment.Center; vocTag.AddThemeFontSizeOverride("font_size", 14);
            _voiceSlider = CreateTouchSlider(0, 100, 5, 95, 110, 44);
            _voiceSlider.TooltipText = "Drag to adjust unit voice lines & cutscene narration volume (0%–100%)";
            _voiceSlider.ValueChanged += v =>
            {
                if (_syncingSliders) return;
                bool sfxOff = _sfxToggleBtn != null && _sfxToggleBtn.Text.Contains("OFF");
                RefreshVoiceSliderMuteVisual(sfxOff, _sfxSlider != null ? (float)_sfxSlider.Value / 100f : 0.90f, (float)v / 100f);
                OnVoiceVolumeChanged?.Invoke((float)v / 100f);
            };
            _voiceVolLbl = MakeStatLabel("95%", new Color(0.98f, 0.90f, 0.62f)); _voiceVolLbl.CustomMinimumSize = new Vector2(50, 0); _voiceVolLbl.HorizontalAlignment = HorizontalAlignment.Right;
            vocRow.AddChild(vocTag); vocRow.AddChild(_voiceSlider); vocRow.AddChild(_voiceVolLbl); audioBox.AddChild(vocRow);
            tabAudio.AddChild(audioPanel);

            tabAudio.AddChild(MakeAppleSectionLabel("Captions"));
            var capCard = new PanelContainer();
            capCard.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(14, 10));
            _subtitlesBtn = MakeAppleButton("SUBS: ON", new Color(0.20f, 0.34f, 0.40f), 48, 15);
            _subtitlesBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _subtitlesBtn.TooltipText = "Toggle on-screen voice subtitle captions for unit lines and cutscenes";
            _subtitlesBtn.Pressed += () => OnToggleSubtitles?.Invoke();
            capCard.AddChild(_subtitlesBtn);
            tabAudio.AddChild(capCard);
            tabStack.AddChild(tabAudio);

            // TAB 2: DISPLAY (screen scaling, layout mode, accessibility & medals)
            var tabDisplay = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            tabDisplay.AddThemeConstantOverride("separation", 10);
            _pauseTabPanels[2] = tabDisplay;

            tabDisplay.AddChild(MakeAppleSectionLabel("Screen & Size"));
            var screenCard = new PanelContainer();
            screenCard.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(16, 12));
            var screenBox = new VBoxContainer(); screenBox.AddThemeConstantOverride("separation", 8);

            var scaleRow = new HBoxContainer(); scaleRow.AddThemeConstantOverride("separation", 12);
            var scaleTag = MakeStatLabel("UI SCALE", new Color(0.66f, 0.94f, 0.76f)); scaleTag.CustomMinimumSize = new Vector2(96, 44); scaleTag.VerticalAlignment = VerticalAlignment.Center; scaleTag.AddThemeFontSizeOverride("font_size", 14);
            var scaleSlider = CreateTouchSlider(UiScalePolicy.MinScalePct, UiScalePolicy.MaxScalePct, 5, 100, 110, 44);
            _uiScaleSlider = scaleSlider;
            _uiScaleSlider.TooltipText = "Drag to scale the HUD and menus (75%–150%)";
            scaleSlider.ValueChanged += v => { if (_syncingSliders) return; int pct = UiScalePolicy.SnapScalePct((int)MathF.Round((float)v)); if (_uiScaleVolLbl != null) _uiScaleVolLbl.Text = $"{pct}%"; };
            scaleSlider.OnCommitValue += v => { if (_syncingSliders) return; int pct = UiScalePolicy.SnapScalePct((int)MathF.Round((float)v)); OnUiScalePctChanged?.Invoke(pct); };
            _uiScaleVolLbl = MakeStatLabel("100%", new Color(0.66f, 0.96f, 0.78f)); _uiScaleVolLbl.CustomMinimumSize = new Vector2(82, 0); _uiScaleVolLbl.HorizontalAlignment = HorizontalAlignment.Right;
            scaleRow.AddChild(scaleTag); scaleRow.AddChild(_uiScaleSlider); scaleRow.AddChild(_uiScaleVolLbl);
            screenBox.AddChild(scaleRow);

            var infoRow = new HBoxContainer(); infoRow.AddThemeConstantOverride("separation", 10);
            _pauseTierLbl = new Label { Text = "Screen: AUTO", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Center };
            _pauseTierLbl.AddThemeFontOverride("font", _fontSemi); _pauseTierLbl.AddThemeFontSizeOverride("font_size", 12);
            _pauseTierLbl.AddThemeColorOverride("font_color", new Color(0.68f, 0.80f, 0.94f));
            _hudScaleBtn = MakeAppleButton("SCALE: DEFAULT", new Color(0.24f, 0.28f, 0.38f), 44, 13);
            _hudScaleBtn.CustomMinimumSize = new Vector2(146, 44);
            _hudScaleBtn.TooltipText = "Reset interface scale back to the automatic 100% default";
            _hudScaleBtn.Pressed += () => OnUiScalePctChanged?.Invoke(100);
            infoRow.AddChild(_pauseTierLbl); infoRow.AddChild(_hudScaleBtn);
            screenBox.AddChild(infoRow);
            screenBox.AddChild(MakeAppleDivider());

            _compactHudBtn = MakeAppleButton("LAYOUT: AUTO (DESKTOP)", new Color(0.22f, 0.32f, 0.46f), 48, 14);
            _compactHudBtn.TooltipText = "Switch HUD layout between Auto, Compact Phone, and Desktop modes";
            _compactHudBtn.Pressed += () =>
            {
                if (OnCycleUiLayoutOverride != null) OnCycleUiLayoutOverride.Invoke();
                else { SetCompactHudMode(!_compactHudMode); OnToggleCompactHud?.Invoke(_compactHudMode); }
            };
            screenBox.AddChild(_compactHudBtn);
            screenCard.AddChild(screenBox);
            tabDisplay.AddChild(screenCard);

            tabDisplay.AddChild(MakeAppleSectionLabel("Accessibility & Honors"));
            var accCard = new PanelContainer();
            accCard.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(14, 12));
            var accBox = new VBoxContainer(); accBox.AddThemeConstantOverride("separation", 8);
            var accRow = new HBoxContainer(); accRow.AddThemeConstantOverride("separation", 10);
            _colorblindBtn = MakeAppleButton("PALETTE: STANDARD", new Color(0.20f, 0.28f, 0.42f), 48, 13);
            _colorblindBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _colorblindBtn.TooltipText = "Toggle high-contrast Cyan/Amber colorblind palette across units, relays, creep & minimap";
            _colorblindBtn.Pressed += () => OnToggleColorblind?.Invoke();
            _shakeScaleBtn = MakeAppleButton("SHAKE: 100%", new Color(0.30f, 0.26f, 0.36f), 48, 13);
            _shakeScaleBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _shakeScaleBtn.TooltipText = "Adjust camera screen-shake intensity for siege, spells & explosions (0% / 50% / 100%)";
            _shakeScaleBtn.Pressed += () => OnCycleShakeScale?.Invoke();
            accRow.AddChild(_colorblindBtn); accRow.AddChild(_shakeScaleBtn);
            accBox.AddChild(accRow);

            var medalsBtn = MakeAppleButton("COMMANDER MEDALS  >", new Color(0.46f, 0.34f, 0.14f), 48, 14);
            medalsBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            medalsBtn.TooltipText = "View all 16 unlockable Commander Medals and lifetime achievements";
            medalsBtn.Pressed += () => OnOpenMedals?.Invoke();
            accBox.AddChild(medalsBtn);
            accCard.AddChild(accBox);
            tabDisplay.AddChild(accCard);
            tabStack.AddChild(tabDisplay);

            // Title-screen Settings footer button (hidden during in-match Pause)
            _pauseDoneBtn = MakeAppleButton("DONE", new Color(0.22f, 0.48f, 0.30f), 48, 16, primary: true);
            _pauseDoneBtn.Visible = false;
            _pauseDoneBtn.CustomMinimumSize = new Vector2(180, 48);
            _pauseDoneBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            _pauseDoneBtn.TooltipText = "Save settings and close [Esc]";
            _pauseDoneBtn.Pressed += () => { _pauseSettingsOnly = false; CloseTopModal(_pauseModal); };
            rootBox.AddChild(_pauseDoneBtn);

            SelectPauseTab(0);
        }

        private void BuildHowToPlayModal()
        {
            _howToPlayModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _howToPlayModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _howToPlayModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.015f, 0.02f, 0.035f, 0.80f), Colors.Transparent, 0));
            _root.AddChild(_howToPlayModal);

            var center = new CenterContainer(); _howToPlayModal.AddChild(center);
            var card = new PanelContainer { CustomMinimumSize = new Vector2(720, 560) };
            card.AddThemeStyleboxOverride("panel", MakeAppleSheetStyle(22, 16));
            center.AddChild(card);
            RegisterResponsiveModal(card, new Vector2(720, 560), 22, 16);

            var rootBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
            rootBox.AddThemeConstantOverride("separation", 6); card.AddChild(rootBox);
            AddModalHeader(rootBox, "HOW TO COMMAND", "Touch-first RTS controls • Classic Command, Hybrid Dojos & Asymmetric Warfare", new Color(0.96f, 0.84f, 0.42f));

            var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            box.AddThemeConstantOverride("separation", 5);
            (string head, string body, Color accent)[] sections =
            {
                ("TOUCH, QUICK MENUS & SMART COMMANDS",
                 "Use bottom-left CMD to open/hide Unit Commands and HUD for Build/Train/Elite/Tech/Duty. Tap any unit/building or double-tap ground to gather, build, enter Dojos, or attack. Hold+Drag on open terrain to box-select troops. Long-press any friendly unit, tower, or Keep for its Quick Menu, or long-press any HUD card for full stats & tooltips. Drag inside menus/codex to touch-scroll.",
                 new Color(0.56f, 0.90f, 0.64f)),
                ("HOTKEYS, SAVES & MAP EDITOR",
                 "WASD/Arrows pan · +/- Zoom · 1–4 / Ctrl+1–4 / Shift+1–4 Groups · Tab/Shift+Tab Subgroup · 5/0 Cmdr · F1–F3 Heroes · F6 All Army · , / F7 Idle Army · I Wounded · / Prod · P Train Worker · T/Y/U/J HUD Tabs · M Move · V A-Move · L Patrol · F8 Hold · Backspace Stop · R Rally · Shift+RClick Queue · O Formation · Q/E Skill/Ult · C/N Items · B Burrow/Build · Alt+C Creep · Z Zones · H Keep · [.] Idle Worker · Space Alert · K/F4 Ping · Enter LAN Chat · [ / ] Speed · F5/F9 Save/Load · Alt+B/R/M Militia/Repair/Mute · ` Pause · Map Editor: pinned 3×3 / UNDO [Ctrl+Z] / REDO [Ctrl+Y].",
                 new Color(1f, 0.84f, 0.34f)),
                ("HEROES, FACTIONS & 16-MISSION STORY",
                 "Ascend up to 3 T2+ veterans into Heroes at the Altar or Overhive (100 Ore) — combat units show a dimmed 'Need Altar' / 'Need Lair' / 'Need T2+' hint tile until ready. Iron Crown cross-trains at Dojos; Xeno Hive morphs Drones on Bio-Creep with Overhive Larva (2× hatch). Includes LAN PvP & Survival 2.0.",
                 new Color(0.76f, 0.62f, 0.98f))
            };
            foreach (var (head, body, accent) in sections)
            {
                var sec = new PanelContainer();
                sec.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.88f), new Color(accent.R, accent.G, accent.B, 0.56f), 1, 14, 6));
                var sb = new VBoxContainer(); sb.AddThemeConstantOverride("separation", 3);
                var hl = new Label { Text = head };
                hl.AddThemeFontOverride("font", _fontBold); hl.AddThemeFontSizeOverride("font_size", 13);
                hl.AddThemeColorOverride("font_color", accent);
                var bl = new Label { Text = body, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                bl.AddThemeFontOverride("font", _fontSemi); bl.AddThemeFontSizeOverride("font_size", 13);
                bl.AddThemeColorOverride("font_color", new Color(0.88f, 0.90f, 0.94f));
                sb.AddChild(hl); sb.AddChild(bl); sec.AddChild(sb); box.AddChild(sec);
            }
            rootBox.AddChild(WrapScrollableBody(box));

            rootBox.AddChild(MakeAppleDivider());
            var close = MakeButton("GOT IT", new Color(0.28f, 0.56f, 0.32f), 44, 16);
            close.CustomMinimumSize = new Vector2(180, 44);
            close.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            close.TooltipText = "Close How to Command guide [Esc]";
            close.Pressed += () => SetHowToPlayVisible(false);
            rootBox.AddChild(close);
        }

        private void SetEndModalTab(bool showLedger)
        {
            if (_endReportGrid != null) _endReportGrid.Visible = !showLedger;
            if (_endTimelineGraph != null) _endTimelineGraph.Visible = !showLedger;
            if (_endWarLedgerBox != null) _endWarLedgerBox.Visible = showLedger;
            if (_endTabOverviewBtn != null) ApplyToggleStyle(_endTabOverviewBtn, new Color(0.32f, 0.46f, 0.68f), !showLedger);
            if (_endTabLedgerBtn != null) ApplyToggleStyle(_endTabLedgerBtn, new Color(0.68f, 0.44f, 0.22f), showLedger);
        }

        public void SyncMasteryArmory(PlayerProfileData profile)
        {
            int auraUnlocked = 0, bannerUnlocked = 0;
            for (int i = 0; i < 4; i++) { if (profile.IsAuraUnlocked(i)) auraUnlocked++; if (profile.IsBannerUnlocked(i)) bannerUnlocked++; }
            if (_armoryStarsLbl != null) _armoryStarsLbl.Text = $"MASTERY: {profile.CountTotalCampaignStars()}/48 STARS  •  {profile.Wins} WINS";
            if (_armoryAuraBtn != null) _armoryAuraBtn.Text = $"Aura: {PlayerProfileData.GetAuraName(profile.SelectedHeroAura)} ({auraUnlocked}/4)";
            if (_armoryBannerBtn != null) _armoryBannerBtn.Text = $"Banner: {PlayerProfileData.GetBannerName(profile.SelectedKeepBanner)} ({bannerUnlocked}/4)";
            if (_armoryHintLbl != null)
            {
                string nextAura = !profile.IsAuraUnlocked(1) ? "Next Aura: Solar Halo (3 Stars)"
                    : (!profile.IsAuraUnlocked(2) ? "Next Aura: Astral Frost (10 Stars)"
                    : (!profile.IsAuraUnlocked(3) ? "Next Aura: Voidflame (18 Stars or Survival W5)" : "All Hero Auras Unlocked!"));
                string nextBanner = !profile.IsBannerUnlocked(1) ? "Next Banner: Gilded Sun (2 Wins)"
                    : (!profile.IsBannerUnlocked(2) ? "Next Banner: Obsidian (5 Wins)"
                    : (!profile.IsBannerUnlocked(3) ? "Next Banner: Starwarden (8 Stars or Survival W3)" : "All Keep Banners Unlocked!"));
                _armoryHintLbl.Text = $"{nextAura}  •  {nextBanner}";
            }
            ColorblindMode = profile.ColorblindMode;
            if (_minimap != null) _minimap.ColorblindMode = profile.ColorblindMode;
            if (_colorblindBtn != null) _colorblindBtn.Text = profile.ColorblindMode ? "PALETTE: COLORBLIND" : "PALETTE: STANDARD";
            if (_hudScaleBtn != null) _hudScaleBtn.Text = UiScalePolicy.SnapScalePct(profile.HudScalePct) == 100 ? "SCALE: DEFAULT" : "RESET TO 100%";
            int snapped = UiScalePolicy.SnapScalePct(profile.HudScalePct);
            _syncingSliders = true;
            if (_uiScaleSlider != null) _uiScaleSlider.Value = snapped;
            if (_uiScaleVolLbl != null) _uiScaleVolLbl.Text = $"{snapped}%";
            _syncingSliders = false;
            _uiLayoutOverride = Math.Clamp(profile.UiLayoutOverride, 0, 2);
            UpdateHudModeButtonLabel();
            if (_subtitlesBtn != null) _subtitlesBtn.Text = profile.SubtitlesEnabled ? "SUBS: ON" : "SUBS: OFF";
            if (_shakeScaleBtn != null) _shakeScaleBtn.Text = profile.ShakeScalePct <= 0 ? "SHAKE: OFF" : $"SHAKE: {profile.ShakeScalePct}%";
        }

        public void SetReplayFollowLabel(bool on)
        {
            if (_replayFollowBtn != null) _replayFollowBtn.Text = on ? "FOLLOW: ON" : "FOLLOW: OFF";
        }

        public void ShowSubtitle(string text, float duration = 3.8f)
        {
            if (_subtitlePanel == null || _subtitleLbl == null || string.IsNullOrWhiteSpace(text)) return;
            float halfW = MathF.Min(280f, GetViewport().GetVisibleRect().Size.X * 0.44f);
            _subtitlePanel.OffsetLeft = -halfW;
            _subtitlePanel.OffsetRight = halfW;
            int styleKey = (text.Contains("[ALERT]", StringComparison.OrdinalIgnoreCase) || text.Contains("[HERO FALLEN]", StringComparison.OrdinalIgnoreCase) || text.Contains("[BOSS]", StringComparison.OrdinalIgnoreCase)) ? 2
                : ((text.Contains("[MATCH]", StringComparison.OrdinalIgnoreCase) || text.Contains("[SURVIVAL]", StringComparison.OrdinalIgnoreCase) || text.Contains("[OBJECTIVE]", StringComparison.OrdinalIgnoreCase)) ? 3
                : (_hudIsXeno ? 1 : 0));
            if (styleKey != _lastSubtitleStyleKey)
            {
                _lastSubtitleStyleKey = styleKey;
                var (sBg, sRim, sTxt) = styleKey switch
                {
                    2 => (new Color(0.12f, 0.035f, 0.045f, 0.94f), new Color(0.98f, 0.40f, 0.28f, 0.92f), new Color(1f, 0.90f, 0.72f)),
                    3 => (new Color(0.055f, 0.07f, 0.11f, 0.94f), new Color(1f, 0.84f, 0.34f, 0.94f), new Color(1f, 0.95f, 0.74f)),
                    1 => (new Color(0.06f, 0.038f, 0.105f, 0.92f), new Color(0.68f, 0.42f, 0.98f, 0.88f), new Color(0.88f, 0.98f, 0.70f)),
                    _ => (new Color(0.035f, 0.045f, 0.08f, 0.92f), new Color(0.92f, 0.76f, 0.34f, 0.86f), new Color(0.99f, 0.95f, 0.82f))
                };
                var sBox = MakePanelStyle(sBg, sRim, 1, 14, 6);
                if (sBox is StyleBoxFlat sFlat) sFlat.SetCornerRadiusAll(6);
                _subtitlePanel.AddThemeStyleboxOverride("panel", sBox);
                _subtitleLbl.AddThemeColorOverride("font_color", sTxt);
            }
            _subtitleLbl.Text = text;
            _subtitleTimer = duration;
            _subtitlePanel.Modulate = Colors.White;
            _subtitlePanel.Visible = true;
            PositionSubtitleAboveDocks();
            CallDeferred(nameof(PositionSubtitleAboveDocks));
        }

        private float GetActiveModalCardTop(float vpH)
        {
            float top = vpH;
            for (int i = 0; i < _responsiveModals.Count; i++)
            {
                var c = _responsiveModals[i].Card;
                if (c == null || !IsInstanceValid(c) || !c.IsVisibleInTree()) continue;
                float cy = c.Size.Y > 4f ? c.GetGlobalRect().Position.Y : (vpH - c.CustomMinimumSize.Y) * 0.5f;
                if (cy < top) top = cy;
            }
            return top;
        }

        public bool IsSubtitleOverlappingModalForJudge()
        {
            if (_subtitlePanel == null || !_subtitlePanel.IsVisibleInTree()) return false;
            Rect2 sr = _subtitlePanel.GetGlobalRect();
            for (int i = 0; i < _responsiveModals.Count; i++)
            {
                var c = _responsiveModals[i].Card;
                if (c != null && IsInstanceValid(c) && c.IsVisibleInTree() && sr.Intersects(c.GetGlobalRect()))
                    return true;
            }
            return false;
        }

        private void PositionSubtitleAboveDocks()
        {
            if (_subtitlePanel == null || _subtitleLbl == null) return;
            Vector2 vp = GetViewport().GetVisibleRect().Size;
            float vpW = Math.Max(320f, vp.X);
            float vpH = Math.Max(320f, vp.Y);
            float halfW = MathF.Min(280f, vpW * 0.44f);
            _subtitlePanel.OffsetLeft = -halfW;
            _subtitlePanel.OffsetRight = halfW;
            float dockTop = vpH;
            if (_drawerPanel != null && _drawerPanel.Visible && _drawerPanel.Size.Y > 4f)
                dockTop = MathF.Min(dockTop, _drawerPanel.Position.Y);
            if (_contextPanel != null && _contextPanel.Visible && _contextPanel.Size.Y > 4f)
                dockTop = MathF.Min(dockTop, _contextPanel.Position.Y);
            if (_cutsceneOverlay != null && _cutsceneOverlay.Visible && _cineBotPanel != null && _cineBotPanel.Size.Y > 4f)
                dockTop = MathF.Min(dockTop, _cineBotPanel.Position.Y);
            float subH = Math.Clamp(_subtitleLbl.GetCombinedMinimumSize().Y + 16f, 34f, 168f);
            bool modalOpen = (_endModal != null && _endModal.Visible)
                || (_pauseModal != null && _pauseModal.Visible)
                || HasOpenSubModal;
            float bot = modalOpen ? (14f + subH) : (dockTop >= vpH - 4f ? (vpH - 24f) : (dockTop - 10f));
            if (modalOpen)
            {
                float headroom = GetActiveModalCardTop(vpH);
                if (headroom < subH + 14f)
                {
                    _subtitlePanel.Visible = false;
                    return;
                }
                bot = MathF.Min(bot, headroom - 6f);
            }
            float targetOffBot = bot - vpH;
            float targetOffTop = targetOffBot - subH;
            if (MathF.Abs(_subtitlePanel.OffsetBottom - targetOffBot) > 0.5f
                || MathF.Abs(_subtitlePanel.OffsetTop - targetOffTop) > 0.5f)
            {
                _subtitlePanel.OffsetBottom = targetOffBot;
                _subtitlePanel.OffsetTop = targetOffTop;
            }
        }

        public void ShowMedalsSummary(PlayerProfileData profile)
        {
            if (_medalsModal == null || _medalsStatsLbl == null || _medalsGrid == null)
            {
                ShowToast($"MEDALS {profile.CountUnlockedAchievements()}/16", new Color(1f, 0.86f, 0.34f));
                return;
            }
            _medalsStatsLbl.Text = $"{profile.CountUnlockedAchievements()} / 16 Unlocked  •  Wins {profile.Wins} (Crown {profile.CrownWins} / Xeno {profile.XenoWins})  •  Slain {profile.TotalEnemiesSlain}  •  Bosses {profile.TotalBossesSlain}  •  Relics {profile.TotalRelicsClaimed}  •  Best Wave {profile.BestSurvivalWave}";
            if (_medalsProgBar != null)
            {
                _medalsProgBar.MaxValue = PlayerProfileData.AchievementCatalog.Length;
                _medalsProgBar.Value = profile.CountUnlockedAchievements();
            }
            foreach (Node ch in _medalsGrid.GetChildren()) ch.QueueFree();
            for (int i = 0; i < PlayerProfileData.AchievementCatalog.Length; i++)
            {
                bool got = (profile.UnlockedAchievementMask & (1 << i)) != 0;
                var (name, desc) = PlayerProfileData.AchievementCatalog[i];
                var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                card.AddThemeStyleboxOverride("panel", MakePanelStyle(
                    got ? new Color(0.14f, 0.11f, 0.055f, 0.95f) : new Color(0.06f, 0.07f, 0.10f, 0.86f),
                    got ? new Color(1f, 0.82f, 0.28f, 0.92f) : new Color(0.32f, 0.36f, 0.44f, 0.62f),
                    1, 10, 7));
                var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                row.AddThemeConstantOverride("separation", 9);
                var icoFrame = new PanelContainer { CustomMinimumSize = new Vector2(36, 36), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
                icoFrame.AddThemeStyleboxOverride("panel", MakePanelStyle(
                    got ? new Color(0.20f, 0.15f, 0.06f, 0.98f) : new Color(0.08f, 0.09f, 0.13f, 0.92f),
                    got ? new Color(1f, 0.84f, 0.32f, 0.92f) : new Color(0.34f, 0.38f, 0.46f, 0.58f),
                    1, 3, 3));
                var ico = new TextureRect
                {
                    Texture = SpriteVault.IconMenuTrophy ?? SpriteVault.IconMenuMedals,
                    CustomMinimumSize = new Vector2(28, 28),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    Modulate = got ? Colors.White : new Color(0.45f, 0.48f, 0.56f, 0.68f),
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                icoFrame.AddChild(ico);
                row.AddChild(icoFrame);
                var vb = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
                vb.AddThemeConstantOverride("separation", 2);
                var hdr = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                hdr.AddThemeConstantOverride("separation", 6);
                var tl = new Label { Text = name, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                tl.AddThemeFontOverride("font", _fontBold); tl.AddThemeFontSizeOverride("font_size", 12);
                tl.AddThemeColorOverride("font_color", got ? new Color(1f, 0.88f, 0.36f) : new Color(0.68f, 0.72f, 0.80f));
                var badge = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
                badge.AddThemeStyleboxOverride("panel", MakePanelStyle(
                    got ? new Color(0.16f, 0.34f, 0.18f, 0.94f) : new Color(0.12f, 0.14f, 0.20f, 0.90f),
                    got ? new Color(0.46f, 0.92f, 0.54f, 0.88f) : new Color(0.36f, 0.40f, 0.48f, 0.60f),
                    1, 5, 1));
                var bl = new Label { Text = got ? "EARNED" : "LOCKED", HorizontalAlignment = HorizontalAlignment.Center };
                bl.AddThemeFontOverride("font", _fontBold); bl.AddThemeFontSizeOverride("font_size", 9);
                bl.AddThemeColorOverride("font_color", got ? new Color(0.76f, 1f, 0.78f) : new Color(0.54f, 0.58f, 0.66f));
                badge.AddChild(bl);
                hdr.AddChild(tl); hdr.AddChild(badge);
                var dl = new Label { Text = desc, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                dl.AddThemeFontOverride("font", _fontSemi); dl.AddThemeFontSizeOverride("font_size", 11);
                dl.AddThemeColorOverride("font_color", got ? new Color(0.92f, 0.90f, 0.82f) : new Color(0.50f, 0.54f, 0.62f));
                vb.AddChild(hdr); vb.AddChild(dl); row.AddChild(vb); card.AddChild(row);
                _medalsGrid.AddChild(card);
            }
            OpenTopModal(_medalsModal);
        }

        private void BuildEndModal()
        {
            _endModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _endModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _endModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.03f, 0.03f, 0.05f, 0.78f), Colors.Transparent, 0));
            _root.AddChild(_endModal);

            var center = new CenterContainer(); _endModal.AddChild(center);
            var card = new PanelContainer { CustomMinimumSize = new Vector2(780, 560) };
            card.AddThemeStyleboxOverride("panel", MakeAppleSheetStyle(24, 20));
            center.AddChild(card);
            RegisterResponsiveModal(card, new Vector2(780, 560), 24, 20);

            var endRootBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
            endRootBox.AddThemeConstantOverride("separation", 8); card.AddChild(endRootBox);
            _endRankBadgeLbl = new Label { Text = "RANK [S]", HorizontalAlignment = HorizontalAlignment.Center };
            _endRankBadgeLbl.AddThemeFontOverride("font", _fontBold); _endRankBadgeLbl.AddThemeFontSizeOverride("font_size", 13);
            _endRankBadgeLbl.AddThemeColorOverride("font_color", new Color(1f, 0.88f, 0.30f)); endRootBox.AddChild(_endRankBadgeLbl);
            _endTitle = new Label { Text = "VICTORY", HorizontalAlignment = HorizontalAlignment.Center };
            _endTitle.AddThemeFontOverride("font", _fontTitle); _endTitle.AddThemeFontSizeOverride("font_size", 36); endRootBox.AddChild(_endTitle);
            endRootBox.AddChild(MakeAppleDivider());
            var endTabTray = new PanelContainer { CustomMinimumSize = new Vector2(300, 0), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
            endTabTray.AddThemeStyleboxOverride("panel", MakeAppleBtnBox(new Color(0.036f, 0.042f, 0.064f, 0.96f), new Color(1f, 1f, 1f, 0.08f), 1, 4, 4, 12));
            var endTabRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; endTabRow.AddThemeConstantOverride("separation", 4);
            _endTabOverviewBtn = MakeAppleButton("OVERVIEW", new Color(0.24f, 0.38f, 0.58f), 44, 13);
            _endTabOverviewBtn.CustomMinimumSize = new Vector2(146, 44);
            _endTabOverviewBtn.TooltipText = "View match KPI summary, rank badge, and War Timeline graph";
            _endTabOverviewBtn.Pressed += () => SetEndModalTab(false);
            _endTabLedgerBtn = MakeAppleButton("WAR LEDGER", new Color(0.20f, 0.22f, 0.28f), 44, 13);
            _endTabLedgerBtn.CustomMinimumSize = new Vector2(146, 44);
            _endTabLedgerBtn.TooltipText = "Inspect detailed per-unit Trained, Kills, Losses, and K/D table";
            _endTabLedgerBtn.Pressed += () => SetEndModalTab(true);
            endTabRow.AddChild(_endTabOverviewBtn); endTabRow.AddChild(_endTabLedgerBtn);
            endTabTray.AddChild(endTabRow);
            endRootBox.AddChild(endTabTray);

            var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            box.AddThemeConstantOverride("separation", 8);
            endRootBox.AddChild(WrapScrollableBody(box));
            _endStats = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _endStats.AddThemeFontOverride("font", _fontSemi); _endStats.AddThemeFontSizeOverride("font_size", 15); box.AddChild(_endStats);
            _endRewardsBanner = new PanelContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _endRewardsBanner.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.16f, 0.12f, 0.04f, 0.94f), new Color(1f, 0.84f, 0.30f, 0.78f), 1, 10, 6));
            _endRewardsLbl = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _endRewardsLbl.AddThemeFontOverride("font", _fontBold); _endRewardsLbl.AddThemeFontSizeOverride("font_size", 12);
            _endRewardsLbl.AddThemeColorOverride("font_color", new Color(1f, 0.92f, 0.46f));
            _endRewardsBanner.AddChild(_endRewardsLbl);
            box.AddChild(_endRewardsBanner);
            _endReportGrid = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _endReportGrid.AddThemeConstantOverride("h_separation", 8); _endReportGrid.AddThemeConstantOverride("v_separation", 8);
            box.AddChild(_endReportGrid);
            _endTimelineGraph = new MatchTimelineGraph { CustomMinimumSize = new Vector2(600, 108), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            box.AddChild(_endTimelineGraph);
            _endWarLedgerBox = new VBoxContainer { Visible = false, CustomMinimumSize = new Vector2(600, 198), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _endWarLedgerBox.AddThemeConstantOverride("separation", 5);
            box.AddChild(_endWarLedgerBox);
            _endEpilogueLbl = new Label { Text = "", Visible = false, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _endEpilogueLbl.AddThemeFontOverride("font", _fontSemi); _endEpilogueLbl.AddThemeFontSizeOverride("font_size", 14);
            _endEpilogueLbl.AddThemeColorOverride("font_color", new Color(0.96f, 0.88f, 0.62f)); box.AddChild(_endEpilogueLbl);

            endRootBox.AddChild(MakeAppleDivider());
            var btnRow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center }; btnRow.AddThemeConstantOverride("h_separation", 10); btnRow.AddThemeConstantOverride("v_separation", 6);
            _nextMissionBtn = MakeButton("NEXT MISSION", new Color(0.86f, 0.64f, 0.24f), 46, 15);
            _nextMissionBtn.CustomMinimumSize = new Vector2(150, 46);
            _nextMissionBtn.Visible = false;
            _nextMissionBtn.TooltipText = "Continue directly to the next Campaign mission briefing";
            _nextMissionBtn.Pressed += () => OnNextMission?.Invoke();
            var watchReplay = MakeButton("WATCH REPLAY", new Color(0.56f, 0.42f, 0.72f), 46, 14);
            watchReplay.CustomMinimumSize = new Vector2(144, 46);
            watchReplay.TooltipText = "Open Replay Theater to scrub and review this match";
            watchReplay.Pressed += () => { _endModal.Visible = false; OnOpenReplay?.Invoke(); };
            var replay = MakeButton("PLAY AGAIN", new Color(0.28f, 0.56f, 0.32f), 46, 15); replay.CustomMinimumSize = new Vector2(126, 46); replay.TooltipText = "Restart this mission or skirmish immediately"; replay.Pressed += () => (OnRestartCurrentMode ?? OnStartMatch)?.Invoke();
            var menu = MakeButton("MAIN MENU", new Color(0.32f, 0.34f, 0.40f), 46, 15); menu.CustomMinimumSize = new Vector2(126, 46); menu.TooltipText = "Return to the Title Screen"; menu.Pressed += () => OnReturnToTitle?.Invoke();
            btnRow.AddChild(_nextMissionBtn); btnRow.AddChild(watchReplay); btnRow.AddChild(replay); btnRow.AddChild(menu);
            if (!IsWeb) { var exit = MakeButton("EXIT", new Color(0.56f, 0.20f, 0.20f), 46, 15); exit.CustomMinimumSize = new Vector2(96, 46); exit.TooltipText = "Exit Forsaken Lords to desktop"; exit.Pressed += () => OnExitGame?.Invoke(); btnRow.AddChild(exit); }
            endRootBox.AddChild(btnRow);

            // Campaign Mission Select Modal (Apple-inspired 3-tab sheet: IRON CROWN | XENO HIVE | ARMORY)
            _campaignModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _campaignModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _campaignModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.015f, 0.02f, 0.035f, 0.80f), Colors.Transparent, 0));
            _root.AddChild(_campaignModal);
            var cCenter = new CenterContainer(); _campaignModal.AddChild(cCenter);
            var cCard = new PanelContainer { CustomMinimumSize = new Vector2(620, 560) };
            cCard.AddThemeStyleboxOverride("panel", MakeAppleSheetStyle(24, 20));
            cCenter.AddChild(cCard);
            var cBox = new VBoxContainer(); cBox.AddThemeConstantOverride("separation", 12); cCard.AddChild(cBox);
            _campBoxRef = cBox;
            AddModalHeader(cBox, "CAMPAIGN", "Dual-arc storyline & mastery armory", new Color(0.98f, 0.85f, 0.44f));
            _campProgressLbl = new Label { Text = "0 / 16 Missions Cleared", HorizontalAlignment = HorizontalAlignment.Center };
            _campProgressLbl.AddThemeFontOverride("font", _fontBold); _campProgressLbl.AddThemeFontSizeOverride("font_size", 13);
            _campProgressLbl.AddThemeColorOverride("font_color", new Color(0.72f, 0.90f, 0.74f)); cBox.AddChild(_campProgressLbl);
            _campProgBar = new ProgressBar { ShowPercentage = false, MaxValue = CampaignCatalog.Missions.Length, CustomMinimumSize = new Vector2(0, 9), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            var cpBg = MakePanelStyle(new Color(0.06f, 0.07f, 0.11f, 0.96f), new Color(0.82f, 0.66f, 0.28f, 0.85f), 1, 0, 0);
            if (cpBg is StyleBoxFlat cpBgF) cpBgF.SetCornerRadiusAll(4);
            var cpFill = MakePanelStyle(new Color(0.36f, 0.86f, 0.56f), new Color(0.76f, 1f, 0.84f, 0.78f), 1, 0, 0);
            if (cpFill is StyleBoxFlat cpFillF) cpFillF.SetCornerRadiusAll(3);
            _campProgBar.AddThemeStyleboxOverride("background", cpBg);
            _campProgBar.AddThemeStyleboxOverride("fill", cpFill);
            cBox.AddChild(_campProgBar);

            cBox.AddChild(CreateSegmentedControl(CampaignTabLabels, SelectCampaignTab, out _campTabBtns, 46, 13));

            var cMissions = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            cMissions.AddThemeConstantOverride("separation", 10);
            _campMissionsPanel = cMissions;
            var diffRow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center };
            diffRow.AddThemeConstantOverride("h_separation", 8); diffRow.AddThemeConstantOverride("v_separation", 6);
            string[] dLabels = { "STORY I", "VETERAN II", "FORSAKEN III" };
            string[] dTips =
            {
                "Story I (1 Star): Relaxed pacing, generous starting economy & forgiving rival AI.",
                "Veteran II (2 Stars): Balanced tactical challenge with flanking raids & counter-pushes.",
                "Forsaken III (3 Stars): Relentless warlord AI, elite waves & maximum Armory Mastery Stars."
            };
            for (int di = 0; di < 3; di++)
            {
                var dv = (SkirmishDifficulty)di;
                var db = MakeAppleButton(dLabels[di], di == 0 ? new Color(0.18f, 0.36f, 0.26f) : (di == 1 ? new Color(0.22f, 0.32f, 0.48f) : new Color(0.46f, 0.18f, 0.18f)), 44, 13);
                db.CustomMinimumSize = new Vector2(156, 44);
                db.TooltipText = dTips[di];
                db.Pressed += () => { _selectedCampDiff = dv; OnSelectCampaignDifficulty?.Invoke(dv); PopulateCampaignList(); };
                _campDiffBtns[di] = db;
                diffRow.AddChild(db);
            }
            cMissions.AddChild(diffRow);
            var cScroll = new ScrollContainer
            {
                CustomMinimumSize = new Vector2(540, 290),
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
            };
            ApplySleekScrollbarTheme(cScroll);
            RegisterTouchScroll(cScroll);
            cMissions.AddChild(cScroll);
            _campaignListBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _campaignListBox.AddThemeConstantOverride("separation", 8);
            cScroll.AddChild(_campaignListBox);
            cBox.AddChild(cMissions);

            var cArmory = new VBoxContainer { Visible = false, SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            cArmory.AddThemeConstantOverride("separation", 12);
            _campArmoryPanel = cArmory;
            cArmory.AddChild(MakeAppleSectionLabel("Campaign Mastery Cosmetics"));
            var armCard = new PanelContainer();
            armCard.AddThemeStyleboxOverride("panel", MakeAppleGroupCardStyle(18, 16));
            var armBox = new VBoxContainer(); armBox.AddThemeConstantOverride("separation", 12);
            _armoryStarsLbl = new Label { Text = "MASTERY: 0/48 STARS", HorizontalAlignment = HorizontalAlignment.Center };
            _armoryStarsLbl.AddThemeFontOverride("font", _fontBold); _armoryStarsLbl.AddThemeFontSizeOverride("font_size", 18);
            _armoryStarsLbl.AddThemeColorOverride("font_color", new Color(1f, 0.86f, 0.34f));
            armBox.AddChild(_armoryStarsLbl);
            armBox.AddChild(MakeAppleDivider());
            _armoryAuraBtn = MakeAppleButton("Aura: Classic Gold", new Color(0.26f, 0.22f, 0.38f), 52, 15);
            _armoryAuraBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _armoryAuraBtn.TooltipText = "Cycle unlocked Campaign Mastery Hero Aura cosmetics";
            _armoryAuraBtn.Pressed += () => OnCycleHeroAura?.Invoke();
            armBox.AddChild(_armoryAuraBtn);
            _armoryBannerBtn = MakeAppleButton("Banner: Royal Blue", new Color(0.18f, 0.28f, 0.44f), 52, 15);
            _armoryBannerBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _armoryBannerBtn.TooltipText = "Cycle unlocked Keep & Overhive Banner cosmetics";
            _armoryBannerBtn.Pressed += () => OnCycleKeepBanner?.Invoke();
            armBox.AddChild(_armoryBannerBtn);
            _armoryHintLbl = new Label { Text = "Next Aura: Solar Halo (3 Stars)  •  Next Banner: Gilded Sun (2 Wins)", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _armoryHintLbl.AddThemeFontOverride("font", _fontSemi); _armoryHintLbl.AddThemeFontSizeOverride("font_size", 12);
            _armoryHintLbl.AddThemeColorOverride("font_color", new Color(0.76f, 0.84f, 0.94f));
            armBox.AddChild(_armoryHintLbl);
            armCard.AddChild(armBox);
            cArmory.AddChild(armCard);
            cBox.AddChild(cArmory);

            var cClose = MakeAppleButton("CLOSE", new Color(0.18f, 0.20f, 0.26f), 48, 15);
            cClose.CustomMinimumSize = new Vector2(156, 48); cClose.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            cClose.TooltipText = "Close Campaign Mission Select [Esc]";
            _campCloseBtn = cClose;
            cClose.Pressed += () => CloseTopModal(_campaignModal); cBox.AddChild(cClose);
            RegisterResponsiveModal(cCard, new Vector2(620, 560), 24, 20, cScroll, 290f);

            // Pre-Mission Story Briefing Modal
            _briefingModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _briefingModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _briefingModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.015f, 0.02f, 0.035f, 0.82f), Colors.Transparent, 0));
            _root.AddChild(_briefingModal);
            var bCenter = new CenterContainer(); _briefingModal.AddChild(bCenter);
            var bCard = new PanelContainer { CustomMinimumSize = new Vector2(620, 450) };
            _briefingModalCard = bCard;
            bCard.AddThemeStyleboxOverride("panel", MakeAppleSheetStyle(24, 20));
            bCenter.AddChild(bCard);
            RegisterResponsiveModal(bCard, new Vector2(620, 450), 24, 20);
            var bRootBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin }; bRootBox.AddThemeConstantOverride("separation", 8); bCard.AddChild(bRootBox);
            _briefActLbl = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center };
            _briefActLbl.AddThemeFontOverride("font", _fontBold); _briefActLbl.AddThemeFontSizeOverride("font_size", 11);
            _briefActLbl.AddThemeColorOverride("font_color", new Color(0.68f, 0.88f, 1f)); bRootBox.AddChild(_briefActLbl);
            var bHeadRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; bHeadRow.AddThemeConstantOverride("separation", 12);
            var bPortFrame = new PanelContainer { CustomMinimumSize = new Vector2(62, 62), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            _briefPortFrame = bPortFrame;
            bPortFrame.AddThemeStyleboxOverride("panel", MakeOrnatePanelStyle(new Color(0.98f, 0.86f, 0.56f, 1f), 16, 6, 6));
            _briefPortrait = new TextureRect { CustomMinimumSize = new Vector2(48, 48), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
            bPortFrame.AddChild(_briefPortrait);
            bHeadRow.AddChild(bPortFrame);
            var bHeadCol = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _briefTitleLbl = new Label { Text = "", AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _briefTitleLbl.AddThemeFontOverride("font", _fontTitle); _briefTitleLbl.AddThemeFontSizeOverride("font_size", 22);
            _briefTitleLbl.AddThemeColorOverride("font_color", new Color(0.98f, 0.86f, 0.42f));
            _briefMetaLbl = new Label { Text = "", AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _briefMetaLbl.AddThemeFontOverride("font", _fontBold); _briefMetaLbl.AddThemeFontSizeOverride("font_size", 12);
            _briefMetaLbl.AddThemeColorOverride("font_color", new Color(0.76f, 0.90f, 1f));
            bHeadCol.AddChild(_briefTitleLbl); bHeadCol.AddChild(_briefMetaLbl);
            bHeadRow.AddChild(bHeadCol);
            bRootBox.AddChild(bHeadRow);
            _briefRule = new ColorRect { CustomMinimumSize = new Vector2(0, 1), Color = new Color(0.98f, 0.86f, 0.42f, 0.35f), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
            bRootBox.AddChild(_briefRule);

            var bBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            bBox.AddThemeConstantOverride("separation", 5);
            var storyCard = new PanelContainer();
            _briefStoryCard = storyCard;
            storyCard.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.86f), new Color(0.84f, 0.68f, 0.34f, 0.52f), 1, 10, 6));
            _briefPrologueLbl = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _briefPrologueLbl.AddThemeFontOverride("font", _fontSemi); _briefPrologueLbl.AddThemeFontSizeOverride("font_size", 12);
            _briefPrologueLbl.AddThemeColorOverride("font_color", new Color(0.96f, 0.88f, 0.64f));
            storyCard.AddChild(_briefPrologueLbl);
            bBox.AddChild(storyCard);
            _briefBodyLbl = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _briefBodyLbl.AddThemeFontOverride("font", _fontSemi); _briefBodyLbl.AddThemeFontSizeOverride("font_size", 12);
            _briefBodyLbl.AddThemeColorOverride("font_color", new Color(0.92f, 0.90f, 0.86f)); bBox.AddChild(_briefBodyLbl);
            _briefUnlockLbl = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _briefUnlockLbl.AddThemeFontOverride("font", _fontBold); _briefUnlockLbl.AddThemeFontSizeOverride("font_size", 11);
            _briefUnlockLbl.AddThemeColorOverride("font_color", new Color(1f, 0.86f, 0.36f)); bBox.AddChild(_briefUnlockLbl);
            _briefObjLbl = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _briefObjLbl.AddThemeFontOverride("font", _fontBold); _briefObjLbl.AddThemeFontSizeOverride("font_size", 12);
            _briefObjLbl.AddThemeColorOverride("font_color", new Color(0.56f, 0.96f, 0.62f)); bBox.AddChild(_briefObjLbl);
            var bDiffRow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center }; bDiffRow.AddThemeConstantOverride("h_separation", 8); bDiffRow.AddThemeConstantOverride("v_separation", 6);
            string[] bdLabels = { "STORY I", "VETERAN II", "FORSAKEN III" };
            string[] bdTips =
            {
                "Story I (1 Star): Relaxed pacing, generous starting economy & forgiving rival AI.",
                "Veteran II (2 Stars): Balanced tactical challenge with flanking raids & counter-pushes.",
                "Forsaken III (3 Stars): Relentless warlord AI, elite waves & maximum Armory Mastery Stars."
            };
            for (int bdi = 0; bdi < 3; bdi++)
            {
                SkirmishDifficulty bdv = (SkirmishDifficulty)bdi;
                var bdb = MakeButton(bdLabels[bdi], bdi == 0 ? new Color(0.24f, 0.46f, 0.34f) : (bdi == 1 ? new Color(0.32f, 0.44f, 0.62f) : new Color(0.62f, 0.24f, 0.24f)), 44, 12);
                bdb.CustomMinimumSize = new Vector2(132, 44);
                bdb.TooltipText = bdTips[bdi];
                bdb.Pressed += () => { _selectedCampDiff = bdv; OnSelectCampaignDifficulty?.Invoke(bdv); RefreshBriefingDifficultyRow(); ShowToast($"Difficulty: {FormatCampaignDiffLabel(bdv)}", new Color(0.96f, 0.88f, 0.44f)); };
                _briefDiffBtns[bdi] = bdb;
                bDiffRow.AddChild(bdb);
            }
            bBox.AddChild(bDiffRow);
            var bScroll = WrapScrollableBody(bBox);
            _briefScrollRef = bScroll;
            bRootBox.AddChild(bScroll);

            // Pinned sticky footer — LAUNCH MISSION & BACK are ALWAYS visible without scrolling!
            bRootBox.AddChild(MakeAppleDivider());
            var bRow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center }; bRow.AddThemeConstantOverride("h_separation", 12); bRow.AddThemeConstantOverride("v_separation", 6);
            var bGo = MakeButton("LAUNCH MISSION", new Color(0.86f, 0.62f, 0.22f), 44, 15);
            _briefLaunchBtn = bGo;
            bGo.CustomMinimumSize = new Vector2(182, 44);
            bGo.TooltipText = "Launch this campaign mission at the selected difficulty";
            bGo.Pressed += () => { OnStopLoreVoice?.Invoke(); CloseTopModal(_briefingModal); OnStartCampaignMission?.Invoke(_pendingMissionId); };
            var bBack = MakeButton("BACK", new Color(0.32f, 0.34f, 0.40f), 44, 14);
            bBack.CustomMinimumSize = new Vector2(114, 44);
            bBack.TooltipText = "Return to Campaign Mission Select [Esc]";
            bBack.Pressed += () =>
            {
                OnStopLoreVoice?.Invoke();
                if (_briefingReturnToEndModal && _endModal != null)
                {
                    _briefingReturnToEndModal = false;
                    CloseTopModal(_briefingModal);
                    _endModal.Visible = true;
                    _endModal.MoveToFront();
                }
                else
                {
                    PopulateCampaignList();
                    OpenTopModal(_campaignModal, preservePauseReturn: false);
                }
            };
            bRow.AddChild(bGo); bRow.AddChild(bBack); bRootBox.AddChild(bRow);

            // LAN / Direct-IP Multiplayer Modal
            _lanModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _lanModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _lanModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.02f, 0.025f, 0.045f, 0.84f), Colors.Transparent, 0));
            _root.AddChild(_lanModal);
            var lCenter = new CenterContainer(); _lanModal.AddChild(lCenter);
            var lCard = new PanelContainer { CustomMinimumSize = new Vector2(520, 420) };
            lCard.AddThemeStyleboxOverride("panel", MakeAppleSheetStyle(24, 20));
            lCenter.AddChild(lCard);
            RegisterResponsiveModal(lCard, new Vector2(520, 420), 24, 20);
            var lRootBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin }; lRootBox.AddThemeConstantOverride("separation", 8); lCard.AddChild(lRootBox);
            AddModalHeader(lRootBox, "LAN / IP MULTIPLAYER", "Host or join a local rival via UDP discovery or Direct IP", new Color(0.56f, 0.86f, 1f));
            _lanStatusLbl = new Label { Text = "Host or join a LAN / Direct-IP rival.", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _lanStatusLbl.AddThemeFontOverride("font", _fontSemi); _lanStatusLbl.AddThemeFontSizeOverride("font_size", 13);
            _lanStatusLbl.AddThemeColorOverride("font_color", new Color(0.96f, 0.88f, 0.56f)); lRootBox.AddChild(_lanStatusLbl);
            var lBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; lBox.AddThemeConstantOverride("separation", 8);
            lRootBox.AddChild(WrapScrollableBody(lBox));
            var fieldRow = new HBoxContainer(); fieldRow.AddThemeConstantOverride("separation", 8);
            _lanIpEdit = new LineEdit { Text = "127.0.0.1", PlaceholderText = "Host IP (e.g. 192.168.1.25)", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 44) };
            _lanIpEdit.AddThemeStyleboxOverride("normal", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.96f), new Color(0.46f, 0.56f, 0.72f, 0.80f), 1, 10, 6));
            _lanIpEdit.AddThemeStyleboxOverride("focus", MakePanelStyle(new Color(0.07f, 0.09f, 0.14f, 0.98f), new Color(1f, 0.84f, 0.34f, 0.98f), 2, 10, 6));
            _lanPortEdit = new LineEdit { Text = "24810", PlaceholderText = "Port", CustomMinimumSize = new Vector2(96, 44) };
            _lanPortEdit.AddThemeStyleboxOverride("normal", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f, 0.96f), new Color(0.46f, 0.56f, 0.72f, 0.80f), 1, 10, 6));
            _lanPortEdit.AddThemeStyleboxOverride("focus", MakePanelStyle(new Color(0.07f, 0.09f, 0.14f, 0.98f), new Color(1f, 0.84f, 0.34f, 0.98f), 2, 10, 6));
            fieldRow.AddChild(_lanIpEdit); fieldRow.AddChild(_lanPortEdit); lBox.AddChild(fieldRow);
            var actRow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center }; actRow.AddThemeConstantOverride("h_separation", 8); actRow.AddThemeConstantOverride("v_separation", 6);
            var hostBtn = MakeButton("HOST", new Color(0.28f, 0.58f, 0.36f), 44, 14);
            hostBtn.CustomMinimumSize = new Vector2(118, 44);
            hostBtn.Disabled = IsWeb;
            hostBtn.TooltipText = IsWeb ? "LAN hosting requires Windows or Android" : "Host a new LAN / Direct-IP match on this port";
            hostBtn.Pressed += () => { int p = int.TryParse(_lanPortEdit.Text, out int pv) && pv > 0 ? pv : 24810; OnHostLanMatch?.Invoke(p); };
            var joinBtn = MakeButton("JOIN RIVAL", new Color(0.30f, 0.52f, 0.84f), 44, 14);
            joinBtn.CustomMinimumSize = new Vector2(132, 44);
            joinBtn.Disabled = IsWeb;
            joinBtn.TooltipText = IsWeb ? "LAN joining requires Windows or Android" : "Connect to a hosted match at the entered IP and port";
            joinBtn.Pressed += () => { int p = int.TryParse(_lanPortEdit.Text, out int pv) && pv > 0 ? pv : 24810; OnJoinLanMatch?.Invoke(_lanIpEdit.Text, p); };
            var specBtn = MakeButton("SPECTATE", new Color(0.56f, 0.36f, 0.72f), 44, 14);
            specBtn.CustomMinimumSize = new Vector2(126, 44);
            specBtn.Disabled = IsWeb;
            specBtn.TooltipText = IsWeb ? "Spectator mode requires Windows or Android" : "Watch a live LAN match with full fog vision & Army/Income telemetry";
            specBtn.Pressed += () => { int p = int.TryParse(_lanPortEdit.Text, out int pv) && pv > 0 ? pv : 24810; OnJoinLanSpectate?.Invoke(_lanIpEdit.Text, p); };
            actRow.AddChild(hostBtn); actRow.AddChild(joinBtn); actRow.AddChild(specBtn); lBox.AddChild(actRow);

            var lobbyRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; lobbyRow.AddThemeConstantOverride("separation", 8);
            _lanReadyBtn = MakeButton("READY?", new Color(0.38f, 0.62f, 0.36f), 44, 13); _lanReadyBtn.CustomMinimumSize = new Vector2(140, 44); _lanReadyBtn.Visible = false;
            _lanReadyBtn.TooltipText = "Toggle your Ready status in the multiplayer lobby";
            _lanReadyBtn.Pressed += () => OnLanToggleReady?.Invoke();
            _lanLaunchBtn = MakeButton("LAUNCH MATCH", new Color(0.86f, 0.62f, 0.22f), 44, 13); _lanLaunchBtn.CustomMinimumSize = new Vector2(160, 44); _lanLaunchBtn.Visible = false;
            _lanLaunchBtn.TooltipText = "Start the multiplayer match once players are ready";
            _lanLaunchBtn.Pressed += () => OnLanHostLaunch?.Invoke();
            lobbyRow.AddChild(_lanReadyBtn); lobbyRow.AddChild(_lanLaunchBtn); lBox.AddChild(lobbyRow);

            var lanListLbl = new Label { Text = "LOCAL NETWORK GAMES", HorizontalAlignment = HorizontalAlignment.Center };
            lanListLbl.AddThemeFontOverride("font", _fontBold); lanListLbl.AddThemeFontSizeOverride("font_size", 11);
            lanListLbl.AddThemeColorOverride("font_color", new Color(0.76f, 0.82f, 0.92f)); lBox.AddChild(lanListLbl);
            _lanDiscoveredBox = new VBoxContainer();
            _lanDiscoveredBox.AddThemeConstantOverride("separation", 4);
            lBox.AddChild(_lanDiscoveredBox);

            var chatCard = new PanelContainer { CustomMinimumSize = new Vector2(0, 88), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            chatCard.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.04f, 0.05f, 0.09f, 0.94f), new Color(0.42f, 0.56f, 0.72f, 0.70f), 1, 8, 6));
            var chatScroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 74), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            _lanChatScroll = chatScroll;
            ApplySleekScrollbarTheme(chatScroll);
            RegisterTouchScroll(chatScroll);
            _lanChatLog = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _lanChatLog.AddThemeConstantOverride("separation", 2);
            chatScroll.AddChild(_lanChatLog); chatCard.AddChild(chatScroll); lBox.AddChild(chatCard);
            var chatInputRow = new HBoxContainer(); chatInputRow.AddThemeConstantOverride("separation", 6);
            _lanChatInput = new LineEdit { PlaceholderText = "Lobby chat message...", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 44) };
            _lanChatInput.AddThemeStyleboxOverride("normal", MakePanelStyle(new Color(0.05f, 0.06f, 0.10f), new Color(0.46f, 0.56f, 0.72f), 1, 8, 4));
            _lanChatInput.TextSubmitted += txt => { if (!string.IsNullOrWhiteSpace(txt)) OnLanSendChat?.Invoke(txt); _lanChatInput.Text = ""; };
            var sendBtn = MakeButton("SEND", new Color(0.28f, 0.52f, 0.80f), 44, 12); sendBtn.CustomMinimumSize = new Vector2(72, 44);
            sendBtn.TooltipText = "Send chat message to everyone in the lobby [Enter]";
            sendBtn.Pressed += () => { if (!string.IsNullOrWhiteSpace(_lanChatInput.Text)) OnLanSendChat?.Invoke(_lanChatInput.Text); _lanChatInput.Text = ""; };
            chatInputRow.AddChild(_lanChatInput); chatInputRow.AddChild(sendBtn); lBox.AddChild(chatInputRow);
            lRootBox.AddChild(MakeAppleDivider());
            var lClose = MakeButton("CANCEL", new Color(0.36f, 0.30f, 0.34f), 44, 14);
            lClose.CustomMinimumSize = new Vector2(140, 44); lClose.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            lClose.TooltipText = "Leave multiplayer lobby and close [Esc]";
            lClose.Pressed += () => { CloseTopModal(_lanModal); OnCancelLanMatch?.Invoke(); }; lRootBox.AddChild(lClose);
        }

        private Action? _onOpenCampaign;
        public void SetOpenCampaignHandler(Action handler) => _onOpenCampaign = handler;

        private Label MakeStatLabel(string text, Color color)
        {
            var lbl = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
            lbl.AddThemeFontOverride("font", _fontBold); lbl.AddThemeFontSizeOverride("font_size", 16);
            lbl.AddThemeColorOverride("font_color", color); return lbl;
        }

        private Button MakeButton(string text, Color bg, int minHeight, int fontSize, Texture2D? icon = null, int iconSize = 20)
        {
            var btn = new Button
            {
                Text = icon == null ? text : "",
                ClipText = icon == null,
                ClipContents = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                CustomMinimumSize = new Vector2(0, minHeight),
                FocusMode = Control.FocusModeEnum.None
            };
            btn.AddThemeFontOverride("font", _fontBold); btn.AddThemeFontSizeOverride("font_size", fontSize);
            btn.AddThemeColorOverride("font_color", new Color(0.99f, 0.96f, 0.90f));
            btn.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.90f));
            btn.AddThemeConstantOverride("shadow_offset_x", 1);
            btn.AddThemeConstantOverride("shadow_offset_y", 1);
            btn.AddThemeStyleboxOverride("normal", MakeOrnateButtonStyle(bg, false, false, 8, 5));
            btn.AddThemeStyleboxOverride("hover", MakeOrnateButtonStyle(bg, true, false, 8, 5));
            btn.AddThemeStyleboxOverride("pressed", MakeOrnateButtonStyle(bg, false, true, 8, 5));
            btn.AddThemeStyleboxOverride("disabled", MakePanelStyle(new Color(0.11f, 0.13f, 0.18f, 0.84f), new Color(0.36f, 0.40f, 0.50f, 0.62f), 1, 8, 5));
            btn.AddThemeColorOverride("font_disabled_color", new Color(0.58f, 0.63f, 0.72f, 0.90f));

            if (icon != null)
            {
                int longestLine = 0;
                foreach (string line in text.Split('\n'))
                    if (line.Length > longestLine) longestLine = line.Length;
                float estW = iconSize + 8f + longestLine * (fontSize * 0.64f) + 30f;
                btn.CustomMinimumSize = new Vector2(MathF.Ceiling(estW), minHeight);

                var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
                center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                center.OffsetLeft = 6; center.OffsetRight = -6; center.OffsetTop = 2; center.OffsetBottom = -2;
                var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
                row.AddThemeConstantOverride("separation", 6);
                row.AddChild(new TextureRect
                {
                    Texture = icon,
                    CustomMinimumSize = new Vector2(iconSize, iconSize),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
                var lbl = new Label
                {
                    Name = "BtnLabel",
                    Text = text,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                lbl.AddThemeFontOverride("font", _fontBold);
                lbl.AddThemeFontSizeOverride("font_size", fontSize);
                lbl.AddThemeColorOverride("font_color", new Color(0.99f, 0.96f, 0.90f));
                lbl.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.90f));
                lbl.AddThemeConstantOverride("shadow_offset_x", 1);
                lbl.AddThemeConstantOverride("shadow_offset_y", 1);
                row.AddChild(lbl);
                center.AddChild(row);
                btn.AddChild(center);
            }
            return btn;
        }

        private static StyleBox MakeOrnatePanelStyle(Color tint, int texMargin = 44, int padH = 14, int padV = 12, Texture2D? overrideTex = null)
        {
            Texture2D? tex = overrideTex ?? SpriteVault.UiSheetOrnate ?? SpriteVault.UiPanelStone;
            if (tex != null)
            {
                return new StyleBoxTexture
                {
                    Texture = tex,
                    TextureMarginLeft = texMargin,
                    TextureMarginRight = texMargin,
                    TextureMarginTop = texMargin,
                    TextureMarginBottom = texMargin,
                    AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.Stretch,
                    AxisStretchVertical = StyleBoxTexture.AxisStretchMode.Stretch,
                    ModulateColor = tint,
                    ContentMarginLeft = padH,
                    ContentMarginRight = padH,
                    ContentMarginTop = padV,
                    ContentMarginBottom = padV
                };
            }
            return MakePanelStyle(new Color(0.07f, 0.08f, 0.11f, 0.92f), new Color(0.76f, 0.62f, 0.32f), 2, padH, padV);
        }

        private static StyleBoxTexture MakeOrnateButtonStyle(Color tint, bool hovered = false, bool pressed = false, int padH = 8, int padV = 5, bool forceXenoChitin = false, bool allowXenoCrimson = true)
        {
            return MakeModernButtonStyle(tint, primary: false, hovered: hovered, pressed: pressed, padH: padH, padV: padV, forceXenoChitin: forceXenoChitin, allowXenoCrimson: allowXenoCrimson);
        }

        private static StyleBoxFlat MakePanelStyle(Color bg, Color border, int borderWidth = 2, int padH = 8, int padV = 5) => new()
        {
            BgColor = bg, BorderColor = border,
            BorderWidthLeft = borderWidth, BorderWidthRight = borderWidth, BorderWidthTop = borderWidth, BorderWidthBottom = borderWidth,
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
            ContentMarginLeft = padH, ContentMarginRight = padH, ContentMarginTop = padV, ContentMarginBottom = padV
        };
    }
}
