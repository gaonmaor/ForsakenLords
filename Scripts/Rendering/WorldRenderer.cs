using System;
using System.Collections.Generic;
using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.Rendering
{
    public sealed class FloatingText
    {
        public Vector2 Position;
        public string Text = "";
        public Color Color;
        public float Life;
        public float MaxLife;
    }

    public struct FxParticle
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public Color Color;
        public float Size;
        public float Life;
        public float MaxLife;
    }

    public struct SpellRingFx
    {
        public Vector2 Pos;
        public float MaxRadius;
        public Color Color;
        public float Life;
        public float MaxLife;
    }

    /// <summary>
    /// Hybrid YSort Sprite2D + Living Shader + Rich Illustrated Fallback Renderer.
    /// Automatically mounts Nano Banana hand-painted PNGs from SpriteVault when available,
    /// and renders richly animated multi-part dark-fantasy art with particles, slash arcs,
    /// glowing projectiles, and painterly terrain right out of the box.
    /// </summary>
    public partial class WorldRenderer : Node2D
    {
        private SimulationWorld? _world;
        private Image? _terrainImage;
        private ImageTexture? _terrainTex;
        private Image? _fogImage;
        private ImageTexture? _fogTex;
        private Sprite2D? _fogSprite;
        private Font? _fontBold;

        private Node2D? _spriteLayer;
        private TopFxCanvas? _topFxLayer;
        private CanvasModulate? _dayNightMod;

        private ShaderMaterial? _sharedForestMat;
        private readonly Dictionary<int, Sprite2D> _unitSprites = new();
        private readonly Dictionary<int, ShaderMaterial?> _unitMats = new();
        private readonly Dictionary<int, Sprite2D> _buildingSprites = new();
        private readonly Dictionary<int, ShaderMaterial?> _buildingMats = new();
        private readonly List<Sprite2D> _propSprites = new();
        private readonly List<int> _staleIds = new();

        private readonly List<FloatingText> _floats = new();
        private readonly List<FxParticle> _particles = new();
        private readonly List<SpellRingFx> _spellRings = new();
        private readonly Dictionary<int, float> _unitAmbientTimers = new();
        private float _animTime;
        private const int MaxParticles = 160;
        private readonly Random _fxRng = new(77);

        // UI state reflected in world space
        public int SelectedUnitId { get; set; } = -1;
        public int SelectedBuildingId { get; set; } = -1;
        public int SelectedSquadId { get; set; } = -1;
        public bool ShowAllZones { get; set; } = true;
        public BuildingType? PlacingBuildingType { get; set; }
        public Vector2 CursorWorldPos { get; set; }
        public SquadOrderType? PendingZoneOrder { get; set; }

        private static readonly Color[] SquadColors =
        {
            new(0.95f, 0.78f, 0.28f),
            new(0.32f, 0.82f, 0.96f),
            new(0.76f, 0.48f, 0.98f),
            new(0.42f, 0.92f, 0.56f)
        };

        private sealed partial class TopFxCanvas : Node2D
        {
            public WorldRenderer OwnerRenderer = null!;
            public override void _Draw() => OwnerRenderer.DrawTopFxOverlay(this);
        }

        public override void _Ready()
        {
            _fontBold = GD.Load<Font>("res://Assets/Fonts/Rajdhani-Bold.ttf") ?? ThemeDB.FallbackFont;
            SpriteVault.EnsureLoaded();

            _spriteLayer = new Node2D
            {
                Name = "YSortSprites",
                YSortEnabled = true,
                ZIndex = 2
            };
            AddChild(_spriteLayer);

            _dayNightMod = new CanvasModulate { Color = Colors.White };
            AddChild(_dayNightMod);

            _topFxLayer = new TopFxCanvas
            {
                Name = "TopFxLayer",
                ZIndex = 10,
                OwnerRenderer = this
            };
            AddChild(_topFxLayer);

            if (SpriteVault.FantasySpriteShader != null)
            {
                _sharedForestMat = new ShaderMaterial { Shader = SpriteVault.FantasySpriteShader };
                _sharedForestMat.SetShaderParameter("u_sway_amp", 0.016f);
                _sharedForestMat.SetShaderParameter("u_sway_speed", 2.0f);
                _sharedForestMat.SetShaderParameter("u_breath_amp", 0.008f);
                _sharedForestMat.SetShaderParameter("u_rim_col", new Color(0.46f, 0.82f, 0.44f));
                _sharedForestMat.SetShaderParameter("u_rim_strength", 0.16f);
            }
        }

        public void BindWorld(SimulationWorld world)
        {
            _world = world;
            _floats.Clear();
            _particles.Clear();
            _spellRings.Clear();
            ClearDynamicSprites();
            BakeTerrainTexture();
            RebuildPropSprites();
            InitFogOverlay();
            SyncFogTexture();
        }

        private void ClearDynamicSprites()
        {
            foreach (var sp in _unitSprites.Values) sp.QueueFree();
            foreach (var sp in _buildingSprites.Values) sp.QueueFree();
            foreach (var sp in _propSprites) sp.QueueFree();
            _unitSprites.Clear();
            _unitMats.Clear();
            _unitAmbientTimers.Clear();
            _buildingSprites.Clear();
            _buildingMats.Clear();
            _propSprites.Clear();
        }

        public void SpawnFloatingText(Vector2 pos, string text, Color color, float duration = 1.05f)
        {
            if (_floats.Count > 45) _floats.RemoveAt(0);
            _floats.Add(new FloatingText
            {
                Position = pos,
                Text = text,
                Color = color,
                Life = duration,
                MaxLife = duration
            });
        }

        private void SpawnBurst(Vector2 pos, Color col, int count, float speed, float size, float life)
        {
            for (int i = 0; i < count; i++)
            {
                if (_particles.Count >= MaxParticles) _particles.RemoveAt(0);
                float ang = (float)(_fxRng.NextDouble() * Math.PI * 2.0);
                float spd = speed * (0.45f + (float)_fxRng.NextDouble() * 0.75f);
                _particles.Add(new FxParticle
                {
                    Pos = pos + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 8f, (float)(_fxRng.NextDouble() - 0.5) * 8f),
                    Vel = new Vector2(MathF.Cos(ang) * spd, MathF.Sin(ang) * spd - 14f),
                    Color = col,
                    Size = size * (0.7f + (float)_fxRng.NextDouble() * 0.6f),
                    Life = life * (0.65f + (float)_fxRng.NextDouble() * 0.5f),
                    MaxLife = life
                });
            }
        }

        public void ConsumeSimEvents(List<SimEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                var p = new Vector2(ev.Position.X, ev.Position.Y);
                switch (ev.Kind)
                {
                    case SimEventKind.Damage:
                        SpawnBurst(p + new Vector2(0, -8), new Color(1f, 0.72f, 0.34f), 4, 62f, 2.8f, 0.34f);
                        break;
                    case SimEventKind.ResourceDeposit:
                        bool isTimber = ev.Text.EndsWith('T');
                        Color rc = isTimber ? new Color(0.55f, 0.92f, 0.45f) : new Color(1f, 0.84f, 0.35f);
                        SpawnFloatingText(p + new Vector2(0, -20), ev.Text, rc, 1.15f);
                        SpawnBurst(p + new Vector2(0, -10), rc, 5, 44f, 2.5f, 0.48f);
                        break;
                    case SimEventKind.Heal:
                        SpawnFloatingText(p + new Vector2(0, -18), ev.Text, new Color(0.42f, 1f, 0.72f), 0.95f);
                        SpawnBurst(p + new Vector2(0, -10), new Color(0.42f, 1f, 0.74f), 6, 36f, 3.0f, 0.56f);
                        break;
                    case SimEventKind.UnitEvolved:
                    case SimEventKind.Promoted:
                    case SimEventKind.UpgradeComplete:
                    case SimEventKind.CommanderOrder:
                        SpawnFloatingText(p + new Vector2(0, -32), ev.Text, new Color(1f, 0.9f, 0.48f), 1.55f);
                        SpawnBurst(p + new Vector2(0, -10), new Color(1f, 0.86f, 0.36f), 14, 88f, 3.8f, 0.68f);
                        break;
                    case SimEventKind.HeroAscended:
                    case SimEventKind.HeroLevelUp:
                        SpawnFloatingText(p + new Vector2(0, -38), ev.Text, new Color(1f, 0.94f, 0.45f), 1.85f);
                        SpawnBurst(p + new Vector2(0, -12), new Color(1f, 0.88f, 0.30f), 20, 110f, 4.4f, 0.82f);
                        _spellRings.Add(new SpellRingFx { Pos = p, MaxRadius = 115f, Color = new Color(1f, 0.88f, 0.32f), Life = 0.65f, MaxLife = 0.65f });
                        break;
                    case SimEventKind.HeroAbilityCast:
                        SpawnFloatingText(p + new Vector2(0, -36), ev.Text, new Color(0.75f, 0.94f, 1f), 1.35f);
                        _spellRings.Add(new SpellRingFx { Pos = p, MaxRadius = Math.Max(80f, ev.Value), Color = new Color(0.45f, 0.88f, 1f), Life = 0.55f, MaxLife = 0.55f });
                        SpawnBurst(p, new Color(0.55f, 0.92f, 1f), 14, 120f, 3.6f, 0.52f);
                        break;
                    case SimEventKind.RelicCollected:
                        SpawnFloatingText(p + new Vector2(0, -34), ev.Text, new Color(1f, 0.84f, 0.28f), 1.75f);
                        SpawnBurst(p, new Color(1f, 0.88f, 0.36f), 16, 95f, 3.8f, 0.72f);
                        break;
                    case SimEventKind.BuildingComplete:
                        SpawnFloatingText(p + new Vector2(0, -34), ev.Text, new Color(1f, 0.9f, 0.48f), 1.55f);
                        SpawnBurst(p + new Vector2(0, -4), new Color(0.86f, 0.76f, 0.54f), 12, 76f, 4.2f, 0.62f);
                        break;
                    case SimEventKind.UnitDied:
                        SpawnBurst(p + new Vector2(0, -6), new Color(0.88f, 0.32f, 0.28f), 8, 70f, 3.2f, 0.48f);
                        break;
                }
            }
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta;
            _animTime += dt;

            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                _floats[i].Life -= dt;
                _floats[i].Position += new Vector2(0f, -28f * dt);
                if (_floats[i].Life <= 0f) _floats.RemoveAt(i);
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var pt = _particles[i];
                pt.Life -= dt;
                if (pt.Life <= 0f) { _particles.RemoveAt(i); continue; }
                pt.Pos += pt.Vel * dt;
                pt.Vel *= MathF.Exp(-3.4f * dt);
                _particles[i] = pt;
            }

            for (int i = _spellRings.Count - 1; i >= 0; i--)
            {
                var sr = _spellRings[i];
                sr.Life -= dt;
                if (sr.Life <= 0f) _spellRings.RemoveAt(i);
                else _spellRings[i] = sr;
            }

            if (_world != null && _dayNightMod != null)
            {
                float nf = _world.NightFactor;
                Color dayCol = new(1.0f, 0.99f, 0.96f);
                Color nightCol = new(0.62f, 0.68f, 0.88f);
                _dayNightMod.Color = dayCol.Lerp(nightCol, nf);
            }

            if (_sharedForestMat != null)
                _sharedForestMat.SetShaderParameter("u_time", _animTime);

            if (_world != null)
            {
                if (_world.Map.TerrainDirty)
                {
                    BakeTerrainTexture();
                    RebuildPropSprites();
                }
                if (_world.Map.FogDirty) SyncFogTexture();
                EmitAmbientUnitParticles(dt);
                SyncEntitySprites();
            }

            QueueRedraw();
            _topFxLayer?.QueueRedraw();
        }

        private void EmitAmbientUnitParticles(float dt)
        {
            if (_world == null) return;
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside) continue;

                bool moving = u.Velocity.Length() > 14f;
                bool working = u.State == UnitState.Gathering || u.State == UnitState.Building;
                if (!moving && !working) continue;

                float t = _unitAmbientTimers.TryGetValue(u.Id, out float prev) ? prev - dt : 0.1f;
                if (t > 0f) { _unitAmbientTimers[u.Id] = t; continue; }

                Vector2 p = new(u.Position.X, u.Position.Y);
                if (moving)
                {
                    _unitAmbientTimers[u.Id] = 0.34f;
                    SpawnBurst(p + new Vector2(0, 8), new Color(0.62f, 0.54f, 0.38f, 0.65f), 1, 18f, 2.6f, 0.38f);
                }
                else if (u.State == UnitState.Gathering && u.TargetTile.HasValue)
                {
                    _unitAmbientTimers[u.Id] = 0.42f;
                    Color chip = _world.Map.GetTile(u.TargetTile.Value.X, u.TargetTile.Value.Y) == TileKind.Forest
                        ? new Color(0.64f, 0.42f, 0.20f)
                        : new Color(1.0f, 0.86f, 0.30f);
                    SpawnBurst(p + new Vector2(MathF.Cos(u.FacingAngle) * 14f, -4f), chip, 2, 46f, 2.4f, 0.36f);
                }
                else if (u.State == UnitState.Building)
                {
                    _unitAmbientTimers[u.Id] = 0.45f;
                    SpawnBurst(p + new Vector2(MathF.Cos(u.FacingAngle) * 12f, -4f), new Color(0.95f, 0.82f, 0.46f), 2, 50f, 2.3f, 0.34f);
                }
            }
        }

        private void RebuildPropSprites()
        {
            foreach (var sp in _propSprites) sp.QueueFree();
            _propSprites.Clear();

            if (_world == null || _spriteLayer == null) return;
            Texture2D? pineTex = SpriteVault.PropPineCluster;
            Texture2D? oreTex = SpriteVault.PropOreVein;
            if (pineTex == null && oreTex == null) return;

            var map = _world.Map;
            float ts = WorldMap.TileSize;
            for (int ty = 0; ty < map.Height; ty++)
            {
                for (int tx = 0; tx < map.Width; tx++)
                {
                    TileKind kind = map.GetTile(tx, ty);
                    if (kind == TileKind.Forest && pineTex != null)
                    {
                        var sp = new Sprite2D
                        {
                            Texture = pineTex,
                            Position = new Vector2((tx + 0.5f) * ts, (ty + 0.5f) * ts + 8f),
                            Offset = new Vector2(0, -pineTex.GetHeight() * 0.22f),
                            Scale = Vector2.One * (78f / Math.Max(1, pineTex.GetWidth())),
                            FlipH = ((tx * 17 + ty * 31) & 1) == 1,
                            Material = _sharedForestMat,
                            TextureFilter = TextureFilterEnum.Linear
                        };
                        _spriteLayer.AddChild(sp);
                        _propSprites.Add(sp);
                    }
                    else if (kind == TileKind.OreVein && oreTex != null)
                    {
                        var sp = new Sprite2D
                        {
                            Texture = oreTex,
                            Position = new Vector2((tx + 0.5f) * ts, (ty + 0.5f) * ts + 4f),
                            Offset = new Vector2(0, -oreTex.GetHeight() * 0.08f),
                            Scale = Vector2.One * (64f / Math.Max(1, oreTex.GetWidth())),
                            FlipH = ((tx * 13 + ty * 7) & 1) == 1,
                            TextureFilter = TextureFilterEnum.Linear
                        };
                        _spriteLayer.AddChild(sp);
                        _propSprites.Add(sp);
                    }
                }
            }
        }

        private void SyncEntitySprites()
        {
            if (_world == null || _spriteLayer == null) return;
            var map = _world.Map;

            // 1. Buildings
            _staleIds.Clear();
            foreach (var id in _buildingSprites.Keys)
            {
                var b = _world.GetBuilding(id);
                if (b == null || !b.IsAlive) _staleIds.Add(id);
            }
            for (int i = 0; i < _staleIds.Count; i++)
            {
                int id = _staleIds[i];
                _buildingSprites[id].QueueFree();
                _buildingSprites.Remove(id);
                _buildingMats.Remove(id);
            }

            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                Texture2D? tex = SpriteVault.ForBuilding(b.Type);
                if (tex == null) continue;

                if (!_buildingSprites.TryGetValue(b.Id, out var sp))
                {
                    ShaderMaterial? mat = SpriteVault.FantasySpriteShader != null
                        ? new ShaderMaterial { Shader = SpriteVault.FantasySpriteShader }
                        : null;
                    sp = new Sprite2D
                    {
                        Texture = tex,
                        Material = mat,
                        TextureFilter = TextureFilterEnum.Linear
                    };
                    _spriteLayer.AddChild(sp);
                    _buildingSprites[b.Id] = sp;
                    _buildingMats[b.Id] = mat;
                }

                bool visible = b.Faction == FactionId.Player || IsTileExplored(b.TileOrigin.X + 1, b.TileOrigin.Y + 1);
                sp.Visible = visible;
                if (!visible) continue;

                float targetW = b.Type switch
                {
                    BuildingType.Keep => 200f,
                    BuildingType.AltarOfLords => 194f,
                    BuildingType.Barracks => 180f,
                    BuildingType.ArcheryRange => 176f,
                    BuildingType.ArcaneSanctum => 176f,
                    BuildingType.Blacksmith => 142f,
                    _ => 132f
                };
                sp.Position = new Vector2(b.Center.X, b.Center.Y + b.HeightTiles * WorldMap.TileSize * 0.14f);
                sp.Offset = new Vector2(0, -tex.GetHeight() * 0.12f);
                sp.Scale = Vector2.One * (targetW / Math.Max(1, tex.GetWidth()));

                var bm = _buildingMats[b.Id];
                if (bm != null)
                {
                    bm.SetShaderParameter("u_time", _animTime + b.Id * 0.7f);
                    bm.SetShaderParameter("u_sway_amp", b.Type == BuildingType.Keep ? 0.008f : 0.003f);
                    bm.SetShaderParameter("u_breath_amp", 0.0f);
                    bm.SetShaderParameter("u_hit_flash", b.HitFlashTimer > 0f ? Math.Clamp(b.HitFlashTimer / 0.14f, 0f, 1f) : 0f);
                    bm.SetShaderParameter("u_build_pct", b.BuildRatio);
                    ApplyFactionShaderParams(bm, b.Faction, b.Type == BuildingType.ArcaneSanctum || b.Type == BuildingType.Watchtower,
                        b.Type == BuildingType.Watchtower ? new Color(1f, 0.65f, 0.22f) : new Color(0.45f, 0.88f, 1f));
                }
            }

            // 2. Units
            _staleIds.Clear();
            foreach (var id in _unitSprites.Keys)
            {
                var u = _world.GetUnit(id);
                if (u == null || !u.IsAlive) _staleIds.Add(id);
            }
            for (int i = 0; i < _staleIds.Count; i++)
            {
                int id = _staleIds[i];
                _unitSprites[id].QueueFree();
                _unitSprites.Remove(id);
                _unitMats.Remove(id);
            }

            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive) continue;
                Texture2D? tex = SpriteVault.ForUnit(u);
                if (tex == null) continue;

                if (!_unitSprites.TryGetValue(u.Id, out var sp))
                {
                    ShaderMaterial? mat = SpriteVault.FantasySpriteShader != null
                        ? new ShaderMaterial { Shader = SpriteVault.FantasySpriteShader }
                        : null;
                    sp = new Sprite2D
                    {
                        Texture = tex,
                        Material = mat,
                        TextureFilter = TextureFilterEnum.Linear
                    };
                    _spriteLayer.AddChild(sp);
                    _unitSprites[u.Id] = sp;
                    _unitMats[u.Id] = mat;
                }

                Int2 t = map.WorldToTile(u.Position);
                bool visible = !u.IsHiddenInside && (u.Faction == FactionId.Player || map.GetFog(t.X, t.Y) == FogState.Visible);
                sp.Visible = visible;
                if (!visible) continue;

                sp.Texture = tex;
                bool moving = u.Velocity.Length() > 5f;
                float dirX = MathF.Cos(u.FacingAngle);
                sp.FlipH = dirX < -0.15f;

                float hop = moving ? MathF.Abs(MathF.Sin(u.AnimPhase)) * 5.2f : 0f;
                float tilt = moving ? MathF.Sin(u.AnimPhase) * 0.085f : 0f;
                float squash = moving ? MathF.Sin(u.AnimPhase * 2f) * 0.045f : MathF.Sin(_animTime * 2.8f + u.Id) * 0.02f;

                Vector2 lunge = Vector2.Zero;
                if (u.AttackAnimTimer > 0f)
                {
                    float atk = MathF.Sin((u.AttackAnimTimer / 0.28f) * MathF.PI);
                    lunge = new Vector2(MathF.Cos(u.FacingAngle), MathF.Sin(u.FacingAngle)) * (atk * 9f);
                    tilt += (sp.FlipH ? -1f : 1f) * atk * 0.22f;
                }
                else if (u.State == UnitState.Gathering || u.State == UnitState.Building)
                {
                    tilt += (sp.FlipH ? -1f : 1f) * MathF.Sin(_animTime * 9.5f + u.Id) * 0.14f;
                }

                float desiredSize = u.IsHero ? 78f : (u.IsCommander ? 76f : (u.IsLieutenant ? 70f : u.Type switch
                {
                    UnitType.Champion => 68f,
                    UnitType.Templar => 65f,
                    UnitType.Warden => 63f,
                    UnitType.Footman => 62f,
                    UnitType.Spellbow => 60f,
                    UnitType.Archer => 58f,
                    UnitType.Acolyte => 60f,
                    _ => 54f
                }));
                float baseScale = desiredSize / Math.Max(1, tex.GetWidth());
                sp.Position = new Vector2(u.Position.X, u.Position.Y + 6f - hop) + lunge;
                sp.Offset = new Vector2(0, -tex.GetHeight() * 0.24f);
                sp.Rotation = tilt;
                sp.Scale = new Vector2(baseScale * (1f - squash * 0.5f), baseScale * (1f + squash));

                var um = _unitMats[u.Id];
                if (um != null)
                {
                    um.SetShaderParameter("u_time", _animTime + u.Id * 0.43f);
                    um.SetShaderParameter("u_sway_amp", u.IsLieutenant ? 0.015f : 0.008f);
                    um.SetShaderParameter("u_breath_amp", 0.018f);
                    um.SetShaderParameter("u_hit_flash", u.HitFlashTimer > 0f ? Math.Clamp(u.HitFlashTimer / 0.14f, 0f, 1f) : 0f);
                    um.SetShaderParameter("u_heal_flash", u.HealFlashTimer > 0f ? Math.Clamp(u.HealFlashTimer / 0.45f, 0f, 1f) : 0f);
                    um.SetShaderParameter("u_build_pct", 1.0f);
                    ApplyFactionShaderParams(um, u.Faction, u.Type == UnitType.Acolyte || u.IsHero || u.BuffTimer > 0f,
                        u.IsHero ? new Color(1f, 0.86f, 0.34f) : new Color(0.45f, 0.96f, 0.88f));
                    if (u.SlowTimer > 0f)
                        sp.Modulate = new Color(0.68f, 0.86f, 1f);
                    else if (u.IsSummoned)
                        sp.Modulate = new Color(0.72f, 0.92f, 1f, 0.82f);
                    else
                        sp.Modulate = Colors.White;
                }
            }
        }

        private static void ApplyFactionShaderParams(ShaderMaterial mat, FactionId faction, bool emissive, Color emissiveCol)
        {
            if (faction == FactionId.Player)
            {
                mat.SetShaderParameter("u_team_col", new Color(0.24f, 0.58f, 0.98f));
                mat.SetShaderParameter("u_team_tint", 0.0f);
                mat.SetShaderParameter("u_rim_col", new Color(0.55f, 0.84f, 1.0f));
                mat.SetShaderParameter("u_rim_strength", 0.24f);
            }
            else if (faction == FactionId.Enemy)
            {
                mat.SetShaderParameter("u_team_col", new Color(0.88f, 0.20f, 0.18f));
                mat.SetShaderParameter("u_team_tint", 0.72f);
                mat.SetShaderParameter("u_rim_col", new Color(1.0f, 0.42f, 0.34f));
                mat.SetShaderParameter("u_rim_strength", 0.30f);
            }
            else
            {
                mat.SetShaderParameter("u_team_col", new Color(0.76f, 0.56f, 0.24f));
                mat.SetShaderParameter("u_team_tint", 0.55f);
                mat.SetShaderParameter("u_rim_col", new Color(0.95f, 0.78f, 0.42f));
                mat.SetShaderParameter("u_rim_strength", 0.22f);
            }

            mat.SetShaderParameter("u_emissive_col", emissiveCol);
            mat.SetShaderParameter("u_emissive_boost", emissive ? 0.65f : 0.0f);
        }

        private void BakeTerrainTexture()
        {
            if (_world == null) return;
            var map = _world.Map;
            map.TerrainDirty = false;

            const int pxPerTile = 20;
            int iw = map.Width * pxPerTile;
            int ih = map.Height * pxPerTile;
            byte[] data = new byte[iw * ih * 3];

            for (int ty = 0; ty < map.Height; ty++)
            {
                for (int tx = 0; tx < map.Width; tx++)
                {
                    TileKind kind = map.GetTile(tx, ty);
                    float h1 = (((tx * 73856093) ^ (ty * 19349663)) & 255) / 255f;
                    float h2 = (((tx * 83492791) ^ (ty * 297121507)) & 255) / 255f;
                    float jitter = (h1 - 0.5f) * 0.065f;
                    float dapple = MathF.Sin(tx * 0.42f + ty * 0.18f) * MathF.Cos(ty * 0.38f - tx * 0.15f) * 0.036f;

                    Color baseCol = kind switch
                    {
                        TileKind.Grass => new Color(0.19f + jitter + dapple, 0.33f + jitter * 1.15f + dapple * 1.25f, 0.14f + jitter * 0.55f),
                        TileKind.Dirt => new Color(0.39f + jitter + dapple * 0.4f, 0.30f + jitter * 0.85f, 0.19f + jitter * 0.55f),
                        TileKind.Forest => new Color(0.11f + jitter * 0.6f, 0.23f + jitter * 0.8f, 0.11f + jitter * 0.45f),
                        TileKind.OreVein => new Color(0.24f + jitter, 0.22f + jitter, 0.24f + jitter),
                        TileKind.Water => new Color(0.08f, 0.24f + jitter * 0.4f, 0.45f + jitter * 0.55f),
                        TileKind.Stone => new Color(0.13f + jitter * 0.4f, 0.14f + jitter * 0.4f, 0.18f + jitter * 0.4f),
                        _ => new Color(0.19f, 0.33f, 0.14f)
                    };

                    bool waterN = map.GetTile(tx, ty - 1) == TileKind.Water;
                    bool waterS = map.GetTile(tx, ty + 1) == TileKind.Water;
                    bool waterW = map.GetTile(tx - 1, ty) == TileKind.Water;
                    bool waterE = map.GetTile(tx + 1, ty) == TileKind.Water;
                    bool dirtN = map.GetTile(tx, ty - 1) == TileKind.Dirt;
                    bool dirtS = map.GetTile(tx, ty + 1) == TileKind.Dirt;
                    bool dirtW = map.GetTile(tx - 1, ty) == TileKind.Dirt;
                    bool dirtE = map.GetTile(tx + 1, ty) == TileKind.Dirt;

                    for (int py = 0; py < pxPerTile; py++)
                    {
                        float fy = (py + 0.5f) / pxPerTile;
                        int rowBase = (ty * pxPerTile + py) * iw;
                        for (int px = 0; px < pxPerTile; px++)
                        {
                            float fx = (px + 0.5f) / pxPerTile;
                            float r = baseCol.R, g = baseCol.G, b = baseCol.B;

                            // Soft shoreline blend & water foam edge
                            if (kind != TileKind.Water)
                            {
                                float shore = 0f;
                                if (waterN) shore = Math.Max(shore, 1f - fy * 1.4f);
                                if (waterS) shore = Math.Max(shore, 1f - (1f - fy) * 1.4f);
                                if (waterW) shore = Math.Max(shore, 1f - fx * 1.4f);
                                if (waterE) shore = Math.Max(shore, 1f - (1f - fx) * 1.4f);
                                if (shore > 0f)
                                {
                                    r = r * (1f - shore * 0.72f) + 0.34f * shore * 0.72f;
                                    g = g * (1f - shore * 0.72f) + 0.28f * shore * 0.72f;
                                    b = b * (1f - shore * 0.72f) + 0.18f * shore * 0.72f;
                                }
                                // Soft grass-to-dirt road feathering
                                if (kind == TileKind.Grass)
                                {
                                    float blend = 0f;
                                    if (dirtN) blend = Math.Max(blend, 1f - fy * 2.1f);
                                    if (dirtS) blend = Math.Max(blend, 1f - (1f - fy) * 2.1f);
                                    if (dirtW) blend = Math.Max(blend, 1f - fx * 2.1f);
                                    if (dirtE) blend = Math.Max(blend, 1f - (1f - fx) * 2.1f);
                                    if (blend > 0f)
                                    {
                                        float bf = blend * 0.55f;
                                        r = r * (1f - bf) + 0.38f * bf;
                                        g = g * (1f - bf) + 0.29f * bf;
                                        b = b * (1f - bf) + 0.19f * bf;
                                    }
                                }
                            }
                            else
                            {
                                // Subtle shoreline foam highlight inside water
                                float foam = 0f;
                                if (!waterN) foam = Math.Max(foam, 1f - fy * 3.8f);
                                if (!waterS) foam = Math.Max(foam, 1f - (1f - fy) * 3.8f);
                                if (!waterW) foam = Math.Max(foam, 1f - fx * 3.8f);
                                if (!waterE) foam = Math.Max(foam, 1f - (1f - fx) * 3.8f);
                                if (foam > 0f)
                                {
                                    r += 0.26f * foam; g += 0.34f * foam; b += 0.36f * foam;
                                }
                            }

                            // Crisp organic micro-grain & subtle grass tufts / pebbles
                            int ix = tx * pxPerTile + px;
                            int iy = ty * pxPerTile + py;
                            float sub = (((ix * 1973) ^ (iy * 9277)) & 63) / 63f;
                            float grain = (sub - 0.5f) * 0.032f;
                            if (kind == TileKind.Grass && h2 > 0.72f && px >= 8 && px <= 11 && py >= 9 && py <= 11)
                            { grain += 0.05f; g += 0.03f; }
                            if (kind == TileKind.Dirt && h2 > 0.78f && px >= 6 && px <= 8 && py >= 12 && py <= 14)
                                grain -= 0.055f;
                            if (kind == TileKind.Stone && (px == 0 || py == 0 || px == pxPerTile - 1))
                                grain -= 0.055f;

                            int off = (rowBase + ix) * 3;
                            data[off] = (byte)Math.Clamp((int)((r + grain) * 255f), 0, 255);
                            data[off + 1] = (byte)Math.Clamp((int)((g + grain) * 255f), 0, 255);
                            data[off + 2] = (byte)Math.Clamp((int)((b + grain) * 255f), 0, 255);
                        }
                    }
                }
            }

            _terrainImage = Image.CreateFromData(iw, ih, false, Image.Format.Rgb8, data);
            _terrainTex = ImageTexture.CreateFromImage(_terrainImage);
        }

        private void InitFogOverlay()
        {
            if (_world == null) return;
            _fogSprite?.QueueFree();

            var map = _world.Map;
            _fogImage = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.R8);
            _fogTex = ImageTexture.CreateFromImage(_fogImage);

            _fogSprite = new Sprite2D
            {
                Name = "FogOverlay",
                Centered = false,
                Texture = _fogTex,
                ZIndex = 20,
                Scale = new Vector2(WorldMap.TileSize, WorldMap.TileSize),
                TextureFilter = TextureFilterEnum.Linear
            };

            var shader = GD.Load<Shader>("res://Shaders/fog_of_war.gdshader");
            if (shader != null)
            {
                var mat = new ShaderMaterial { Shader = shader };
                mat.SetShaderParameter("fog_tex", _fogTex);
                _fogSprite.Material = mat;
            }
            AddChild(_fogSprite);
        }

        private void SyncFogTexture()
        {
            if (_world == null || _fogImage == null || _fogTex == null) return;
            var map = _world.Map;
            map.FogDirty = false;

            for (int ty = 0; ty < map.Height; ty++)
            {
                for (int tx = 0; tx < map.Width; tx++)
                {
                    FogState f = map.GetFog(tx, ty);
                    float v = f switch
                    {
                        FogState.Visible => 1.0f,
                        FogState.Explored => 0.45f,
                        _ => 0.0f
                    };
                    _fogImage.SetPixel(tx, ty, new Color(v, v, v, 1f));
                }
            }
            _fogTex.Update(_fogImage);
        }

        public override void _Draw()
        {
            if (_world == null) return;
            var map = _world.Map;

            // 1. Painterly terrain background
            if (_terrainTex != null)
                DrawTextureRect(_terrainTex, new Rect2(0, 0, map.WorldWidth, map.WorldHeight), false);

            // 2. Water shimmers & illustrated fallback terrain props
            DrawTerrainProps(map);

            // 3. Squad Zone Rings & tether lines
            DrawSquadZones();

            // 4. Buildings (ground shadows, selection rings, and rich fallback art if no PNG sprite)
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Faction != FactionId.Player && !IsTileExplored(b.TileOrigin.X + 1, b.TileOrigin.Y + 1))
                    continue;
                DrawBuildingBase(b, drawFallbackArt: SpriteVault.ForBuilding(b.Type) == null);
            }

            // 5. Units (ground shadows, selection/aura rings, and rich animated fallback art if no PNG sprite)
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside) continue;
                Int2 t = map.WorldToTile(u.Position);
                if (u.Faction != FactionId.Player && map.GetFog(t.X, t.Y) != FogState.Visible)
                    continue;
                DrawUnitBase(u, drawFallbackArt: SpriteVault.ForUnit(u) == null);
            }
        }

        private void DrawTopFxOverlay(CanvasItem ci)
        {
            if (_world == null) return;

            // 1. Building overlays (progress bars, queue pips, HP)
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Faction != FactionId.Player && !IsTileExplored(b.TileOrigin.X + 1, b.TileOrigin.Y + 1))
                    continue;
                DrawBuildingOverlay(ci, b);
            }

            // 2. Unit overlays (Lieutenant banners, carried nuggets, slash arcs, HP bars)
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside) continue;
                Int2 t = _world.Map.WorldToTile(u.Position);
                if (u.Faction != FactionId.Player && _world.Map.GetFog(t.X, t.Y) != FogState.Visible)
                    continue;
                DrawUnitOverlay(ci, u);
            }

            // 3. Projectiles with trails
            for (int i = 0; i < _world.Projectiles.Count; i++)
                DrawProjectile(ci, _world.Projectiles[i]);

            // 4. Relic drops
            Texture2D? chestTex = SpriteVault.PropRelicChest;
            for (int i = 0; i < _world.RelicDrops.Count; i++)
            {
                var rd = _world.RelicDrops[i];
                if (rd.Collected) continue;
                Int2 rt = _world.Map.WorldToTile(rd.Position);
                if (_world.Map.GetFog(rt.X, rt.Y) == FogState.Unexplored) continue;
                Vector2 rp = new(rd.Position.X, rd.Position.Y + MathF.Sin(_animTime * 4f + rd.Id) * 4f);
                VisualCraft.DrawSoftGlow(ci, rp, 34f, new Color(1f, 0.84f, 0.28f, 0.48f + 0.10f * MathF.Sin(_animTime * 4.5f + rd.Id)));
                if (chestTex != null)
                {
                    ci.DrawTextureRect(chestTex, new Rect2(rp - new Vector2(19f, 19f), new Vector2(38f, 38f)), false);
                }
                else
                {
                    ci.DrawRect(new Rect2(rp - new Vector2(11, 8), new Vector2(22, 16)), new Color(0.56f, 0.34f, 0.14f));
                    ci.DrawRect(new Rect2(rp - new Vector2(11, 8), new Vector2(22, 16)), new Color(1f, 0.84f, 0.30f), false, 2.5f);
                    ci.DrawCircle(rp, 4f, Colors.White);
                }
            }

            // 5. Expanding Hero spell AoE rings
            for (int i = 0; i < _spellRings.Count; i++)
            {
                var sr = _spellRings[i];
                float t = 1f - Math.Clamp(sr.Life / Math.Max(0.05f, sr.MaxLife), 0f, 1f);
                float r = sr.MaxRadius * (0.25f + 0.75f * t);
                ci.DrawArc(sr.Pos, r, 0, Mathf.Tau, 40, new Color(sr.Color.R, sr.Color.G, sr.Color.B, (1f - t) * 0.9f), 5f * (1f - t) + 1f);
            }

            // 6. Particles
            for (int i = 0; i < _particles.Count; i++)
            {
                var pt = _particles[i];
                float a = Math.Clamp(pt.Life / Math.Max(0.05f, pt.MaxLife), 0f, 1f);
                ci.DrawCircle(pt.Pos, pt.Size * (0.4f + 0.6f * a), new Color(pt.Color.R, pt.Color.G, pt.Color.B, a));
            }

            // 5. Building placement ghost
            if (PlacingBuildingType.HasValue)
                DrawBuildingGhost(ci, PlacingBuildingType.Value);

            // 6. Pending zone order reticle
            if (PendingZoneOrder.HasValue)
            {
                Color c = PendingZoneOrder.Value switch
                {
                    SquadOrderType.HoldZone => new Color(0.32f, 0.85f, 1f, 0.85f),
                    SquadOrderType.HuntArea => new Color(1f, 0.72f, 0.25f, 0.85f),
                    SquadOrderType.AttackTarget => new Color(1f, 0.34f, 0.32f, 0.85f),
                    _ => new Color(0.95f, 0.85f, 0.38f, 0.85f)
                };
                ci.DrawArc(CursorWorldPos, 220f, 0, Mathf.Tau, 48, new Color(c.R, c.G, c.B, 0.45f), 2.5f);
                ci.DrawCircle(CursorWorldPos, 10f, c);
            }

            // 7. Floating combat/resource texts
            if (_fontBold != null)
            {
                for (int i = 0; i < _floats.Count; i++)
                {
                    var ft = _floats[i];
                    float a = Math.Clamp(ft.Life / Math.Max(0.1f, ft.MaxLife), 0f, 1f);
                    ci.DrawString(_fontBold, ft.Position + new Vector2(-17, 1), ft.Text,
                        HorizontalAlignment.Left, -1, 16, new Color(0f, 0f, 0f, a * 0.8f));
                    ci.DrawString(_fontBold, ft.Position + new Vector2(-18, 0), ft.Text,
                        HorizontalAlignment.Left, -1, 16, new Color(ft.Color.R, ft.Color.G, ft.Color.B, a));
                }
            }
        }

        private bool IsTileExplored(int tx, int ty) =>
            _world != null && _world.Map.GetFog(tx, ty) != FogState.Unexplored;

        private void DrawTerrainProps(WorldMap map)
        {
            float ts = WorldMap.TileSize;
            bool hasPineTex = SpriteVault.PropPineCluster != null;
            bool hasOreTex = SpriteVault.PropOreVein != null;

            for (int ty = 0; ty < map.Height; ty++)
            {
                for (int tx = 0; tx < map.Width; tx++)
                {
                    TileKind kind = map.GetTile(tx, ty);
                    if (kind != TileKind.Forest && kind != TileKind.OreVein && kind != TileKind.Water)
                        continue;

                    Vector2 c = new((tx + 0.5f) * ts, (ty + 0.5f) * ts);
                    if (kind == TileKind.Forest)
                    {
                        if (hasPineTex)
                        {
                            VisualCraft.DrawDropShadow(this, c + new Vector2(4, 10), 34f, 16f, 0.48f);
                            continue;
                        }
                        float sway = MathF.Sin(_animTime * 1.6f + tx * 0.7f + ty * 0.5f) * 1.9f;
                        // Ground shadow & trunks
                        DrawCircle(c + new Vector2(4, 7), 20f, new Color(0.04f, 0.07f, 0.04f, 0.42f));
                        DrawRect(new Rect2(c + new Vector2(-9, 2), new Vector2(4, 10)), new Color(0.26f, 0.17f, 0.10f));
                        DrawRect(new Rect2(c + new Vector2(4, 4), new Vector2(4, 9)), new Color(0.24f, 0.15f, 0.09f));
                        // Layered conifer crowns
                        DrawPineTriangle(c + new Vector2(-7 + sway * 0.7f, 6), 14f, 22f, new Color(0.08f, 0.24f, 0.11f), new Color(0.14f, 0.36f, 0.16f));
                        DrawPineTriangle(c + new Vector2(7 + sway * 0.9f, 8), 13f, 20f, new Color(0.09f, 0.26f, 0.12f), new Color(0.16f, 0.40f, 0.17f));
                        DrawPineTriangle(c + new Vector2(sway, 1), 15f, 26f, new Color(0.10f, 0.30f, 0.13f), new Color(0.22f, 0.50f, 0.22f));
                    }
                    else if (kind == TileKind.OreVein)
                    {
                        if (hasOreTex)
                        {
                            VisualCraft.DrawDropShadow(this, c + new Vector2(3, 10), 30f, 14f, 0.52f);
                            float shimmer = 0.20f + 0.12f * MathF.Sin(_animTime * 2.8f + tx * 1.9f + ty);
                            VisualCraft.DrawSoftGlow(this, c + new Vector2(0, -4), 34f, new Color(1f, 0.84f, 0.30f, shimmer));
                            continue;
                        }
                        float glint = 0.55f + 0.45f * MathF.Sin(_animTime * 3.2f + tx * 1.9f + ty * 2.3f);
                        DrawCircle(c + new Vector2(3, 7), 19f, new Color(0.05f, 0.05f, 0.06f, 0.46f));
                        Vector2[] rock = { c + new Vector2(-17, 7), c + new Vector2(-13, -10), c + new Vector2(1, -15), c + new Vector2(15, -7), c + new Vector2(17, 9), c + new Vector2(-2, 13) };
                        DrawColoredPolygon(rock, new Color(0.24f, 0.23f, 0.26f));
                        DrawPolyline(new[] { rock[0], rock[1], rock[2], rock[3], rock[4], rock[5], rock[0] }, new Color(0.10f, 0.10f, 0.12f, 0.85f), 2f);
                        // Faceted gold ore crystals
                        Vector2[] g1 = { c + new Vector2(-10, 3), c + new Vector2(-4, -10), c + new Vector2(5, -4), c + new Vector2(-1, 8) };
                        Vector2[] g2 = { c + new Vector2(3, 6), c + new Vector2(9, -8), c + new Vector2(14, 1), c + new Vector2(8, 10) };
                        DrawColoredPolygon(g1, new Color(0.92f, 0.72f, 0.22f));
                        DrawColoredPolygon(g2, new Color(0.84f, 0.62f, 0.18f));
                        DrawCircle(c + new Vector2(-3, -4), 3.6f * glint, new Color(1f, 0.94f, 0.64f, 0.9f));
                        DrawCircle(c + new Vector2(9, -2), 2.8f * (1.2f - glint * 0.4f), new Color(1f, 0.94f, 0.64f, 0.8f));
                    }
                    else if (kind == TileKind.Water)
                    {
                        float shimmer = 0.5f + 0.5f * MathF.Sin(_animTime * 2.3f + tx * 1.1f + ty * 0.8f);
                        if (shimmer > 0.62f)
                        {
                            float drift = MathF.Sin(_animTime * 1.4f + tx) * 4f;
                            DrawLine(c + new Vector2(-10 + drift, -2), c + new Vector2(9 + drift, -2),
                                new Color(0.58f, 0.84f, 1.0f, 0.34f * (shimmer - 0.5f) * 2f), 2f);
                        }
                    }
                }
            }
        }

        private void DrawPineTriangle(Vector2 baseCenter, float halfW, float h, Color darkCol, Color lightCol)
        {
            DrawColoredPolygon(new[] { baseCenter + new Vector2(-halfW, 0), baseCenter + new Vector2(0, -h), baseCenter + new Vector2(halfW, 0) }, darkCol);
            DrawColoredPolygon(new[] { baseCenter + new Vector2(-halfW * 0.72f, -h * 0.34f), baseCenter + new Vector2(0, -h * 1.08f), baseCenter + new Vector2(halfW * 0.72f, -h * 0.34f) }, lightCol);
        }

        private void DrawSquadZones()
        {
            if (_world == null) return;
            for (int i = 0; i < _world.Squads.Count; i++)
            {
                var sq = _world.Squads[i];
                if (sq.Faction != FactionId.Player) continue;
                bool isSel = sq.Id == SelectedSquadId;
                if (!ShowAllZones && !isSel) continue;

                Color col = SquadColors[sq.ColorIndex % SquadColors.Length];
                float alpha = isSel ? 0.80f : 0.28f;
                Vector2 zc = new(sq.ZoneCenter.X, sq.ZoneCenter.Y);
                DrawArc(zc, sq.ZoneRadius, 0, Mathf.Tau, 44, new Color(col.R, col.G, col.B, alpha), isSel ? 3.0f : 1.6f);

                if (isSel)
                {
                    DrawCircle(zc, 8f, new Color(col.R, col.G, col.B, 0.85f));
                    var lt = _world.GetUnit(sq.LieutenantUnitId);
                    if (lt != null && lt.IsAlive)
                    {
                        Vector2 lp = new(lt.Position.X, lt.Position.Y);
                        DrawLine(lp, zc, new Color(col.R, col.G, col.B, 0.45f), 2f);
                        for (int m = 0; m < sq.MemberIds.Count; m++)
                        {
                            var mem = _world.GetUnit(sq.MemberIds[m]);
                            if (mem != null && mem.IsAlive && !mem.IsHiddenInside)
                                DrawLine(lp, new Vector2(mem.Position.X, mem.Position.Y), new Color(col.R, col.G, col.B, 0.35f), 1.5f);
                        }
                    }
                }

                if (_fontBold != null && (isSel || ShowAllZones))
                {
                    string glyph = sq.Order switch
                    {
                        SquadOrderType.GuardCamp => $"{sq.Name} [GUARD]",
                        SquadOrderType.HoldZone => $"{sq.Name} [HOLD]",
                        SquadOrderType.HuntArea => $"{sq.Name} [HUNT]",
                        SquadOrderType.AttackTarget => $"{sq.Name} [ATTACK]",
                        _ => sq.Name
                    };
                    DrawString(_fontBold, zc + new Vector2(-56, -sq.ZoneRadius + 20), glyph,
                        HorizontalAlignment.Left, -1, 14, new Color(col.R, col.G, col.B, isSel ? 1f : 0.65f));
                }
            }
        }

        private void DrawBuildingBase(BuildingEntity b, bool drawFallbackArt)
        {
            float w = b.WidthTiles * WorldMap.TileSize;
            float h = b.HeightTiles * WorldMap.TileSize;
            Vector2 tl = new(b.TileOrigin.X * WorldMap.TileSize + 3, b.TileOrigin.Y * WorldMap.TileSize + 3);
            Rect2 rect = new(tl, new Vector2(w - 6, h - 6));

            Color team = b.Faction switch
            {
                FactionId.Player => new Color(0.22f, 0.52f, 0.90f),
                FactionId.Enemy => new Color(0.84f, 0.22f, 0.20f),
                _ => new Color(0.65f, 0.55f, 0.35f)
            };

            // Ground shadow & pulsing selection frame
            VisualCraft.DrawDropShadow(this, new Vector2(b.Center.X + 4, b.Center.Y + b.HeightTiles * WorldMap.TileSize * 0.28f),
                b.WidthTiles * WorldMap.TileSize * 0.62f, b.HeightTiles * WorldMap.TileSize * 0.40f, 0.54f);
            if (b.Type == BuildingType.AltarOfLords)
                VisualCraft.DrawSoftGlow(this, new Vector2(b.Center.X, b.Center.Y - 4), 124f, new Color(1f, 0.78f, 0.28f, 0.34f + 0.09f * MathF.Sin(_animTime * 4.2f + b.Id)));
            else if (b.Type == BuildingType.Blacksmith)
                VisualCraft.DrawSoftGlow(this, new Vector2(b.Center.X, b.Center.Y + 2), 92f, new Color(1f, 0.44f, 0.14f, 0.30f + 0.10f * MathF.Sin(_animTime * 7.5f + b.Id)));
            else if (b.Type == BuildingType.ArcaneSanctum)
                VisualCraft.DrawSoftGlow(this, new Vector2(b.Center.X, b.Center.Y - 6), 112f, new Color(0.38f, 0.78f, 1f, 0.32f + 0.08f * MathF.Sin(_animTime * 3.5f)));
            else if (b.Type == BuildingType.Watchtower)
                VisualCraft.DrawSoftGlow(this, new Vector2(b.Center.X, b.Center.Y - 14), 88f, new Color(1f, 0.56f, 0.16f, 0.28f + 0.09f * MathF.Sin(_animTime * 9f + b.Id)));
            else if (b.Type == BuildingType.Hovel && b.IsConstructed)
                VisualCraft.DrawSoftGlow(this, new Vector2(b.Center.X, b.Center.Y + 12), 54f, new Color(1f, 0.76f, 0.28f, 0.18f));
            if (b.Id == SelectedBuildingId)
            {
                float pulse = 0.68f + 0.32f * MathF.Sin(_animTime * 5.0f);
                float pad = 4f + MathF.Sin(_animTime * 5.0f) * 2f;
                DrawRect(new Rect2(rect.Position - new Vector2(pad, pad), rect.Size + new Vector2(pad * 2f, pad * 2f)),
                    new Color(1f, 0.88f, 0.34f, pulse), false, 3.5f);
            }

            if (!drawFallbackArt) return;

            Color wall = b.Type switch
            {
                BuildingType.Keep => new Color(0.32f, 0.34f, 0.40f),
                BuildingType.Hovel => new Color(0.46f, 0.34f, 0.23f),
                BuildingType.LumberMill => new Color(0.43f, 0.31f, 0.20f),
                BuildingType.Barracks => new Color(0.36f, 0.34f, 0.38f),
                BuildingType.ArcheryRange => new Color(0.29f, 0.36f, 0.24f),
                BuildingType.ArcaneSanctum => new Color(0.25f, 0.24f, 0.40f),
                BuildingType.Watchtower => new Color(0.38f, 0.39f, 0.44f),
                _ => new Color(0.35f, 0.35f, 0.35f)
            };
            if (!b.IsConstructed) wall = wall.Darkened(0.38f);
            if (b.HitFlashTimer > 0f) wall = Colors.White;

            DrawRect(rect, wall);
            DrawRect(rect, new Color(0.10f, 0.10f, 0.13f), false, 2.5f);

            Vector2 c = new(b.Center.X, b.Center.Y);
            if (b.Type == BuildingType.Keep)
            {
                Rect2 inner = new(c - new Vector2(w * 0.29f, h * 0.29f), new Vector2(w * 0.58f, h * 0.58f));
                DrawRect(inner, team.Darkened(0.18f));
                DrawRect(inner, new Color(0.92f, 0.76f, 0.30f), false, 2.5f);
                // Arched oak gate
                DrawRect(new Rect2(c.X - 16, rect.End.Y - 22, 32, 22), new Color(0.24f, 0.15f, 0.08f));
                // 4 crenellated corner towers
                Vector2[] corners =
                {
                    tl + new Vector2(12, 12),
                    new(rect.End.X - 12, tl.Y + 12),
                    new(tl.X + 12, rect.End.Y - 12),
                    rect.End - new Vector2(12, 12)
                };
                foreach (var cp in corners)
                {
                    DrawCircle(cp, 14f, new Color(0.46f, 0.48f, 0.54f));
                    DrawCircle(cp, 9f, team.Darkened(0.12f));
                    DrawArc(cp, 14f, 0, Mathf.Tau, 18, new Color(0.14f, 0.14f, 0.18f), 2f);
                }
                // Gold crest & banner sway
                DrawCircle(c, 11f, new Color(0.95f, 0.78f, 0.28f));
            }
            else if (b.Type == BuildingType.Hovel)
            {
                // Pitched roof + chimney + glowing windows
                DrawRect(new Rect2(rect.Position + new Vector2(6, 6), rect.Size - new Vector2(12, 18)), new Color(0.58f, 0.41f, 0.22f));
                DrawLine(new Vector2(rect.Position.X + 6, c.Y - 4), new Vector2(rect.End.X - 6, c.Y - 4), new Color(0.76f, 0.58f, 0.32f), 3f);
                DrawRect(new Rect2(rect.End.X - 24, rect.Position.Y + 10, 11, 14), new Color(0.30f, 0.29f, 0.32f));
                DrawRect(new Rect2(c.X - 18, rect.End.Y - 18, 10, 10), new Color(1f, 0.80f, 0.34f));
                DrawRect(new Rect2(c.X + 8, rect.End.Y - 18, 10, 10), new Color(1f, 0.80f, 0.34f));
            }
            else if (b.Type == BuildingType.LumberMill)
            {
                DrawRect(new Rect2(rect.Position + new Vector2(8, 8), rect.Size - new Vector2(16, 16)), new Color(0.34f, 0.22f, 0.13f));
                // Stacked logs
                for (int l = 0; l < 3; l++)
                    DrawRect(new Rect2(rect.Position.X + 12, rect.End.Y - 22 + l * 6, 36, 5), new Color(0.62f, 0.40f, 0.20f));
                // Spinning saw wheel
                float spin = _animTime * 4.5f;
                Vector2 sw = new(rect.End.X - 22, c.Y);
                DrawCircle(sw, 13f, new Color(0.64f, 0.68f, 0.72f));
                for (int t = 0; t < 6; t++)
                {
                    float a = spin + t * Mathf.Tau / 6f;
                    DrawLine(sw, sw + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 15f, new Color(0.84f, 0.88f, 0.94f), 2f);
                }
            }
            else if (b.Type == BuildingType.Barracks)
            {
                DrawRect(new Rect2(rect.Position + new Vector2(10, 10), rect.Size - new Vector2(20, 20)), team.Darkened(0.24f));
                DrawRect(new Rect2(rect.Position + new Vector2(10, 10), rect.Size - new Vector2(20, 20)), new Color(0.76f, 0.78f, 0.84f), false, 2f);
                // Mounted shields
                DrawCircle(new Vector2(c.X - 26, rect.End.Y - 10), 6.5f, new Color(0.92f, 0.76f, 0.30f));
                DrawCircle(new Vector2(c.X + 26, rect.End.Y - 10), 6.5f, new Color(0.92f, 0.76f, 0.30f));
                DrawRect(new Rect2(c.X - 12, rect.End.Y - 16, 24, 16), new Color(0.22f, 0.16f, 0.12f));
            }
            else if (b.Type == BuildingType.ArcheryRange)
            {
                DrawRect(new Rect2(rect.Position + new Vector2(8, 8), new Vector2(rect.Size.X * 0.56f, rect.Size.Y - 16)), new Color(0.18f, 0.44f, 0.24f));
                // Bullseye target
                Vector2 tgt = new(rect.End.X - 26, c.Y);
                DrawCircle(tgt, 13f, new Color(0.88f, 0.76f, 0.46f));
                DrawCircle(tgt, 8f, new Color(0.88f, 0.26f, 0.22f));
                DrawCircle(tgt, 3.5f, new Color(0.98f, 0.90f, 0.38f));
            }
            else if (b.Type == BuildingType.ArcaneSanctum)
            {
                float pulse = 1f + MathF.Sin(_animTime * 3.8f) * 0.12f;
                DrawArc(c, 32f, _animTime * 0.7f, _animTime * 0.7f + Mathf.Tau, 24, new Color(0.45f, 0.76f, 1f, 0.55f), 2f);
                DrawCircle(c, 22f * pulse, new Color(0.40f, 0.72f, 1f, 0.34f));
                float floatY = MathF.Sin(_animTime * 3.2f + b.Id) * 3.5f;
                Vector2[] crystal = { c + new Vector2(0, -18 + floatY), c + new Vector2(11, floatY), c + new Vector2(0, 14 + floatY), c + new Vector2(-11, floatY) };
                DrawColoredPolygon(crystal, new Color(0.58f, 0.88f, 1f));
                DrawCircle(c + new Vector2(-2, -5 + floatY), 3.5f, Colors.White);
            }
            else if (b.Type == BuildingType.Watchtower)
            {
                DrawCircle(c, 22f, new Color(0.42f, 0.44f, 0.48f));
                DrawArc(c, 22f, 0, Mathf.Tau, 20, new Color(0.14f, 0.14f, 0.18f), 2.5f);
                DrawCircle(c, 15f, team.Darkened(0.22f));
                float flick = 1f + MathF.Sin(_animTime * 11f + b.Id) * 0.16f;
                DrawCircle(c, 12f * flick, new Color(1f, 0.48f, 0.12f, 0.72f));
                DrawCircle(c, 6.5f * flick, new Color(1f, 0.88f, 0.36f));
            }

            // Wooden scaffolding during construction
            if (!b.IsConstructed)
            {
                Color wood = new(0.76f, 0.56f, 0.28f, 0.78f);
                DrawLine(tl, rect.End, wood, 2.5f);
                DrawLine(new Vector2(rect.End.X, tl.Y), new Vector2(tl.X, rect.End.Y), wood, 2.5f);
            }
        }

        private void DrawBuildingOverlay(CanvasItem ci, BuildingEntity b)
        {
            float w = b.WidthTiles * WorldMap.TileSize;
            Vector2 tl = new(b.TileOrigin.X * WorldMap.TileSize + 3, b.TileOrigin.Y * WorldMap.TileSize + 3);
            Rect2 rect = new(tl, new Vector2(w - 6, b.HeightTiles * WorldMap.TileSize - 6));

            if (_fontBold != null && SpriteVault.ForBuilding(b.Type) == null)
            {
                string label = b.IsConstructed ? b.Spec.ShortName : $"{(int)(b.BuildRatio * 100)}%";
                ci.DrawString(_fontBold, new Vector2(tl.X + 6, rect.End.Y - 6), label, HorizontalAlignment.Left, -1, 13, new Color(0.95f, 0.94f, 0.88f, 0.92f));
            }

            // Keep queue pips
            if (b.Type == BuildingType.Keep && b.Faction == FactionId.Player && b.TrainQueue.Count > 0)
            {
                for (int q = 0; q < b.TrainQueue.Count; q++)
                {
                    Vector2 qp = new(tl.X + 12 + q * 16, tl.Y - 14);
                    ci.DrawCircle(qp, 6f, new Color(0.08f, 0.08f, 0.1f, 0.8f));
                    ci.DrawCircle(qp, 4.5f, q == 0 ? new Color(1f, 0.85f, 0.30f) : new Color(0.65f, 0.65f, 0.72f));
                }
            }

            // Active training progress bar (Battle Realms evolution)
            if (b.ActiveTraineeIds.Count > 0 && _world != null)
            {
                var tr = _world.GetUnit(b.ActiveTraineeIds[0]);
                if (tr != null && tr.State == UnitState.TrainingInside && tr.TrainingTotalTime > 0f)
                {
                    float pct = 1f - Math.Clamp(tr.TrainingTimer / tr.TrainingTotalTime, 0f, 1f);
                    Rect2 bar = new(tl.X, tl.Y - 10, rect.Size.X, 6);
                    ci.DrawRect(bar, new Color(0.1f, 0.1f, 0.12f, 0.88f));
                    ci.DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * pct, 6)), new Color(0.98f, 0.78f, 0.25f));
                }
            }

            // HP bar when damaged or under construction
            if (!b.IsConstructed || b.HpRatio < 0.99f || b.Id == SelectedBuildingId)
            {
                float ratio = b.IsConstructed ? b.HpRatio : b.BuildRatio;
                Color fill = b.IsConstructed ? new Color(0.32f, 0.86f, 0.36f) : new Color(0.95f, 0.74f, 0.26f);
                Rect2 bar = new(tl.X, rect.End.Y + 4, rect.Size.X, 6);
                ci.DrawRect(bar, new Color(0.08f, 0.08f, 0.10f, 0.88f));
                ci.DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * ratio, 6)), fill);
            }

            // Animated rally point banner when a Keep or training building is selected
            if (b.Id == SelectedBuildingId && b.Faction == FactionId.Player &&
                (b.Type == BuildingType.Keep || b.Spec.EvolvesTo.HasValue))
            {
                Vector2 rp = new(b.RallyPoint.X, b.RallyPoint.Y);
                Vector2 bc = new(b.Center.X, b.Center.Y);
                ci.DrawLine(bc, rp, new Color(1f, 0.86f, 0.34f, 0.45f), 2f);
                ci.DrawLine(rp, rp + new Vector2(0, -24), new Color(0.94f, 0.82f, 0.46f), 2.5f);
                float fl = MathF.Sin(_animTime * 7f) * 2.5f;
                ci.DrawColoredPolygon(new[] { rp + new Vector2(0, -24), rp + new Vector2(16, -19 + fl), rp + new Vector2(0, -12) },
                    new Color(0.32f, 0.72f, 1f, 0.92f));
            }
        }

        private void DrawUnitBase(UnitEntity u, bool drawFallbackArt)
        {
            Vector2 p = new(u.Position.X, u.Position.Y);
            float r = u.Spec.Radius;

            bool isSelected = u.Id == SelectedUnitId || (u.SquadId >= 0 && u.SquadId == SelectedSquadId);
            if (isSelected)
            {
                float selPulse = 1f + MathF.Sin(_animTime * 5.2f) * 0.08f;
                VisualCraft.DrawSoftRing(this, p + new Vector2(0, 3), (r + 13f) * selPulse, new Color(1f, 0.90f, 0.36f, 0.88f));
            }

            if (u.IsLieutenant)
            {
                Color sqCol = SquadColors[Math.Max(0, (_world?.GetSquad(u.SquadId)?.ColorIndex ?? 0)) % SquadColors.Length];
                float auraPulse = 1f + MathF.Sin(_animTime * 4f + u.Id) * 0.08f;
                VisualCraft.DrawSoftRing(this, p + new Vector2(0, 3), (r + 17f) * auraPulse, new Color(sqCol.R, sqCol.G, sqCol.B, 0.68f));
            }

            if (u.Type == UnitType.Acolyte)
                VisualCraft.DrawSoftGlow(this, p + new Vector2(0, -6), 28f, new Color(0.42f, 0.92f, 1f, 0.24f));

            if (u.HealFlashTimer > 0f)
                VisualCraft.DrawSoftGlow(this, p, r + 18f, new Color(0.32f, 1f, 0.68f, Math.Clamp(u.HealFlashTimer * 1.1f, 0f, 0.58f)));

            // Feathered ground shadow
            VisualCraft.DrawDropShadow(this, p + new Vector2(1, 8), r * 1.45f, r * 0.72f, 0.50f);

            if (!drawFallbackArt) return;

            bool moving = u.Velocity.Length() > 5f;
            float hop = moving ? MathF.Abs(MathF.Sin(u.AnimPhase)) * 4.0f : MathF.Sin(_animTime * 2.5f + u.Id) * 0.8f;
            float facingSign = MathF.Cos(u.FacingAngle) < -0.1f ? -1f : 1f;
            Vector2 dir = new(MathF.Cos(u.FacingAngle), MathF.Sin(u.FacingAngle));

            Vector2 lunge = Vector2.Zero;
            float swingTilt = 0f;
            if (u.AttackAnimTimer > 0f)
            {
                float atk = MathF.Sin((u.AttackAnimTimer / 0.28f) * MathF.PI);
                lunge = dir * (atk * 8f);
                swingTilt = atk * 0.9f * facingSign;
            }
            else if (u.State == UnitState.Gathering || u.State == UnitState.Building)
            {
                swingTilt = MathF.Sin(_animTime * 9.5f + u.Id) * 0.6f * facingSign;
            }

            Vector2 bp = p + new Vector2(0, -hop) + lunge;

            Color team = u.Faction switch
            {
                FactionId.Player => new Color(0.24f, 0.58f, 0.96f),
                FactionId.Enemy => new Color(0.88f, 0.24f, 0.22f),
                _ => new Color(0.76f, 0.56f, 0.24f)
            };
            if (u.HitFlashTimer > 0f) team = Colors.White;

            // Animated stride legs
            float legOff = moving ? MathF.Sin(u.AnimPhase) * 4.2f : 0f;
            DrawLine(bp + new Vector2(-4, 4), p + new Vector2(-4 + legOff, 8), new Color(0.18f, 0.14f, 0.10f), 3.2f);
            DrawLine(bp + new Vector2(4, 4), p + new Vector2(4 - legOff, 8), new Color(0.18f, 0.14f, 0.10f), 3.2f);

            // Cloak/cape behind officers & archers
            if (u.IsLieutenant || u.Type == UnitType.Archer)
            {
                float flutter = MathF.Sin(_animTime * 6f + u.Id) * 3f;
                Color capeCol = u.IsLieutenant ? team.Darkened(0.15f) : new Color(0.14f, 0.36f, 0.18f);
                DrawColoredPolygon(new[] { bp + new Vector2(0, -6), bp + new Vector2(-facingSign * (r + 7), 8 + flutter), bp + new Vector2(-facingSign * 3, 9) }, capeCol);
            }

            // Torso / armor
            DrawCircle(bp, r, new Color(0.10f, 0.10f, 0.12f));
            DrawCircle(bp, r - 1.5f, u.Type == UnitType.Acolyte ? new Color(0.38f, 0.24f, 0.66f) : (u.Type == UnitType.Archer ? new Color(0.18f, 0.44f, 0.24f) : team));

            // Head & helmet/hood
            Vector2 head = bp + new Vector2(0, -r * 0.58f);
            if (u.Type == UnitType.Peasant)
            {
                DrawCircle(head, 5.5f, new Color(0.92f, 0.78f, 0.62f));
                DrawLine(head + new Vector2(-7, -3), head + new Vector2(7, -3), new Color(0.56f, 0.40f, 0.20f), 3.5f);
                // Swinging axe
                Vector2 axBase = bp + new Vector2(facingSign * 7, 0);
                Vector2 axTip = axBase + new Vector2(MathF.Cos(-0.7f + swingTilt) * 14f * facingSign, MathF.Sin(-0.7f + swingTilt) * 12f);
                DrawLine(axBase, axTip, new Color(0.58f, 0.38f, 0.18f), 2.5f);
                DrawCircle(axTip, 3.8f, new Color(0.80f, 0.84f, 0.90f));
            }
            else if (u.Type == UnitType.Footman || u.IsLieutenant)
            {
                DrawCircle(head, 6f, new Color(0.76f, 0.80f, 0.86f));
                if (u.IsLieutenant)
                {
                    // Gilded pauldrons & plume
                    DrawCircle(bp + new Vector2(-8, -3), 4.8f, new Color(0.96f, 0.78f, 0.26f));
                    DrawCircle(bp + new Vector2(8, -3), 4.8f, new Color(0.96f, 0.78f, 0.26f));
                    DrawLine(head + new Vector2(0, -5), head + new Vector2(-facingSign * 7, -11), new Color(0.98f, 0.82f, 0.28f), 3.5f);
                }
                // Kite shield
                Vector2 sh = bp + new Vector2(facingSign * 9, 2);
                DrawCircle(sh, 6.2f, new Color(0.86f, 0.70f, 0.26f));
                DrawCircle(sh, 4.2f, team.Lightened(0.15f));
                // Broadsword
                Vector2 swBase = bp + new Vector2(-facingSign * 3, -2);
                float a = -0.8f + swingTilt;
                Vector2 swTip = swBase + new Vector2(MathF.Cos(a) * (u.IsLieutenant ? 20f : 16f) * facingSign, MathF.Sin(a) * 15f);
                DrawLine(swBase, swTip, new Color(0.92f, 0.95f, 1f), 3f);
            }
            else if (u.Type == UnitType.Archer)
            {
                DrawCircle(head, 5.8f, new Color(0.16f, 0.42f, 0.22f));
                DrawArc(bp + dir * 5f, r * 0.95f, u.FacingAngle - 0.95f, u.FacingAngle + 0.95f, 10, new Color(0.76f, 0.50f, 0.22f), 2.8f);
            }
            else // Acolyte
            {
                DrawCircle(head, 5.6f, team.Lightened(0.15f));
                Vector2 stBase = bp + new Vector2(facingSign * 9, 6);
                Vector2 stTop = bp + new Vector2(facingSign * 11, -13);
                DrawLine(stBase, stTop, new Color(0.68f, 0.52f, 0.26f), 2.5f);
                float gp = 1f + MathF.Sin(_animTime * 6f + u.Id) * 0.22f;
                DrawCircle(stTop, 6f * gp, new Color(0.40f, 1f, 0.86f, 0.45f));
                DrawCircle(stTop, 3.6f, new Color(0.76f, 1f, 0.96f));
            }
        }

        private void DrawUnitOverlay(CanvasItem ci, UnitEntity u)
        {
            Vector2 p = new(u.Position.X, u.Position.Y);
            float r = u.Spec.Radius;

            // Melee attack slash arc!
            if (u.AttackAnimTimer > 0.08f && !u.Spec.IsRanged)
            {
                float t = (u.AttackAnimTimer - 0.08f) / 0.20f;
                ci.DrawArc(p, r + 14f, u.FacingAngle - 0.9f, u.FacingAngle + 0.9f, 12,
                    new Color(1f, 0.94f, 0.72f, t * 0.9f), 3.5f * t + 1f);
            }

            // Carried Timber/Ore nugget
            if (u.IsWorker && u.CarriedAmount > 0)
            {
                Color resCol = u.CarriedResourceKind == TileKind.Forest ? new Color(0.58f, 0.36f, 0.16f) : new Color(1f, 0.84f, 0.24f);
                ci.DrawCircle(p + new Vector2(r * 0.85f, -6), 5.5f, new Color(0.08f, 0.08f, 0.1f));
                ci.DrawCircle(p + new Vector2(r * 0.85f, -6), 4.2f, resCol);
            }

            // Hero golden crown + LV badge
            if (u.IsHero)
            {
                Vector2 cp = p + new Vector2(0, -r - 36f);
                ci.DrawColoredPolygon(new[] { cp + new Vector2(-10, 6), cp + new Vector2(-8, -4), cp + new Vector2(-3, 1), cp + new Vector2(0, -7), cp + new Vector2(3, 1), cp + new Vector2(8, -4), cp + new Vector2(10, 6) },
                    new Color(1f, 0.86f, 0.28f));
                if (_fontBold != null)
                    ci.DrawString(_fontBold, p + new Vector2(-14, -r - 44f), $"LV.{u.HeroLevel}", HorizontalAlignment.Left, -1, 13, new Color(1f, 0.92f, 0.42f));
            }
            // Lieutenant / Commander tall banner flag
            else if (u.IsLieutenant)
            {
                Vector2 poleBase = p + new Vector2(8, -8);
                Vector2 poleTop = poleBase + new Vector2(0, -28);
                ci.DrawLine(poleBase, poleTop, new Color(0.92f, 0.80f, 0.48f), 2.4f);
                Color sqCol = SquadColors[Math.Max(0, (_world?.GetSquad(u.SquadId)?.ColorIndex ?? 0)) % SquadColors.Length];
                float flutter = MathF.Sin(_animTime * 6.5f + u.Id) * 2.8f;
                ci.DrawColoredPolygon(new[] { poleTop, poleTop + new Vector2(17, 4 + flutter), poleTop + new Vector2(0, 12) }, sqCol);
            }

            // HP bar
            bool isSelected = u.Id == SelectedUnitId || (u.SquadId >= 0 && u.SquadId == SelectedSquadId);
            if (u.HpRatio < 0.98f || isSelected || u.IsLieutenant)
            {
                float bw = u.IsLieutenant ? 32f : 24f;
                float topY = p.Y - (u.IsLieutenant ? r + 24f : r + 18f);
                Rect2 bar = new(p.X - bw * 0.5f, topY, bw, 4.5f);
                ci.DrawRect(bar, new Color(0.08f, 0.08f, 0.1f, 0.88f));
                Color hpCol = u.HpRatio > 0.55f ? new Color(0.32f, 0.90f, 0.38f) : u.HpRatio > 0.28f ? new Color(0.96f, 0.78f, 0.22f) : new Color(0.95f, 0.28f, 0.26f);
                ci.DrawRect(new Rect2(bar.Position, new Vector2(bw * u.HpRatio, 4.5f)), hpCol);
            }
        }

        private static void DrawProjectile(CanvasItem ci, ProjectileEntity p)
        {
            Vector2 pos = new(p.Position.X, p.Position.Y);
            Vector2 d = new Vector2(p.Velocity.X, p.Velocity.Y).Normalized();
            if (d.LengthSquared() < 0.01f) d = Vector2.Right;

            switch (p.Kind)
            {
                case ProjectileKind.Arrow:
                case ProjectileKind.TowerBolt:
                    bool isTower = p.Kind == ProjectileKind.TowerBolt;
                    ci.DrawLine(pos - d * 18f, pos, new Color(isTower ? 1f : 0.95f, isTower ? 0.70f : 0.90f, isTower ? 0.28f : 0.72f, 0.35f), 3f);
                    ci.DrawLine(pos - d * 10f, pos + d * 6f, isTower ? new Color(1f, 0.84f, 0.36f) : new Color(0.96f, 0.92f, 0.80f), 2.5f);
                    break;
                case ProjectileKind.ArcaneBolt:
                    ci.DrawLine(pos - d * 18f, pos, new Color(0.42f, 0.72f, 1f, 0.40f), 5f);
                    ci.DrawCircle(pos, 7f, new Color(0.48f, 0.78f, 1f, 0.45f));
                    ci.DrawCircle(pos, 3.6f, Colors.White);
                    break;
                case ProjectileKind.FrostBolt:
                    ci.DrawLine(pos - d * 18f, pos, new Color(0.45f, 0.88f, 1f, 0.45f), 5f);
                    ci.DrawCircle(pos, 7f, new Color(0.55f, 0.92f, 1f, 0.50f));
                    ci.DrawCircle(pos, 3.6f, Colors.White);
                    break;
                case ProjectileKind.HealOrb:
                    ci.DrawLine(pos - d * 14f, pos, new Color(0.32f, 1f, 0.68f, 0.35f), 5f);
                    ci.DrawCircle(pos, 8f, new Color(0.35f, 1f, 0.68f, 0.45f));
                    ci.DrawCircle(pos, 4.2f, new Color(0.78f, 1f, 0.90f));
                    break;
            }
        }

        private void DrawBuildingGhost(CanvasItem ci, BuildingType type)
        {
            if (_world == null) return;
            BuildingSpec spec = GameCatalog.GetBuilding(type);
            Int2 origin = _world.Map.WorldToTile(new Vec2(CursorWorldPos.X, CursorWorldPos.Y));
            origin = new Int2(origin.X - spec.WidthTiles / 2, origin.Y - spec.HeightTiles / 2);
            bool valid = _world.Map.CanPlaceBuilding(type, origin.X, origin.Y);

            Rect2 rect = new(
                origin.X * WorldMap.TileSize,
                origin.Y * WorldMap.TileSize,
                spec.WidthTiles * WorldMap.TileSize,
                spec.HeightTiles * WorldMap.TileSize
            );
            Color c = valid ? new Color(0.28f, 0.92f, 0.42f, 0.42f) : new Color(0.95f, 0.28f, 0.26f, 0.42f);
            ci.DrawRect(rect, c);
            ci.DrawRect(rect, valid ? new Color(0.45f, 1f, 0.56f) : new Color(1f, 0.42f, 0.38f), false, 3f);
        }
    }
}
