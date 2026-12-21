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
        public int FontSize = 16;
    }

    public struct FxParticle
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public Color Color;
        public float Size;
        public float Life;
        public float MaxLife;
        public bool Rise;
    }

    public struct SpellRingFx
    {
        public Vector2 Pos;
        public float MaxRadius;
        public Color Color;
        public float Life;
        public float MaxLife;
    }

    public struct CommandPingFx
    {
        public Vector2 Pos;
        public Color Color;
        public float Life;
        public float MaxLife;
    }

    public struct LightPillarFx
    {
        public Vector2 Pos;
        public Color Color;
        public float Width;
        public float Life;
        public float MaxLife;
    }

    public sealed class CorpseAnim
    {
        public Sprite2D Sprite = null!;
        public ShaderMaterial? Mat;
        public Vector2 StartPos;
        public Vector2 KnockDir;
        public float FallSign;
        public float BaseScale;
        public float Age;
        public const float Duration = 1.15f;
    }

    public struct BuildingRuinAnim
    {
        public Vector2 Pos;
        public Vector2 Size;
        public float Life;
        public float MaxLife;
    }

    /// <summary>
    /// Forsaken Lords v0.3.0 Hybrid YSort Sprite2D + Living Shader + Full 8-Direction &amp; All-Action
    /// Animation Renderer. Supports Nano Banana front/back-3/4/action sprites, 8-octant directional
    /// banking &amp; stride shear, weapon swings, bow glints, spellcasting sigils, corpse ember dissolve,
    /// per-building living animations (all 9 buildings), damaged smoke/fire, construction scaffolding,
    /// building destruction rubble, animated sprite placement ghosts, command pings, and damage numbers.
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
        private readonly Dictionary<int, float> _buildingSmokeTimers = new();
        private readonly List<Sprite2D> _propSprites = new();
        private readonly List<int> _staleIds = new();

        private readonly List<FloatingText> _floats = new();
        private readonly List<FxParticle> _particles = new();
        private readonly List<SpellRingFx> _spellRings = new();
        private readonly List<CommandPingFx> _commandPings = new();
        private readonly List<LightPillarFx> _pillars = new();
        private readonly List<CorpseAnim> _corpses = new();
        private readonly List<BuildingRuinAnim> _ruins = new();
        private readonly Dictionary<int, float> _unitAmbientTimers = new();

        private float _animTime;
        private float _lastDmgTextTime;
        private const int MaxParticles = 240;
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
            _commandPings.Clear();
            _pillars.Clear();
            _ruins.Clear();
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
            foreach (var c in _corpses) c.Sprite.QueueFree();
            _unitSprites.Clear();
            _unitMats.Clear();
            _unitAmbientTimers.Clear();
            _buildingSprites.Clear();
            _buildingMats.Clear();
            _buildingSmokeTimers.Clear();
            _propSprites.Clear();
            _corpses.Clear();
        }

        public void SpawnFloatingText(Vector2 pos, string text, Color color, float duration = 1.05f, int fontSize = 16)
        {
            if (_floats.Count > 55) _floats.RemoveAt(0);
            _floats.Add(new FloatingText
            {
                Position = pos,
                Text = text,
                Color = color,
                Life = duration,
                MaxLife = duration,
                FontSize = fontSize
            });
        }

        public void SpawnCommandPing(Vector2 worldPos, Color color)
        {
            _commandPings.Add(new CommandPingFx { Pos = worldPos, Color = color, Life = 0.65f, MaxLife = 0.65f });
            SpawnBurst(worldPos, color, 8, 56f, 2.8f, 0.42f);
        }

        private void SpawnBurst(Vector2 pos, Color col, int count, float speed, float size, float life, bool rise = false)
        {
            for (int i = 0; i < count; i++)
            {
                if (_particles.Count >= MaxParticles) _particles.RemoveAt(0);
                float ang = (float)(_fxRng.NextDouble() * Math.PI * 2.0);
                float spd = speed * (0.42f + (float)_fxRng.NextDouble() * 0.78f);
                _particles.Add(new FxParticle
                {
                    Pos = pos + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 10f, (float)(_fxRng.NextDouble() - 0.5) * 8f),
                    Vel = rise
                        ? new Vector2((float)(_fxRng.NextDouble() - 0.5) * speed * 0.45f, -speed * (0.55f + (float)_fxRng.NextDouble() * 0.65f))
                        : new Vector2(MathF.Cos(ang) * spd, MathF.Sin(ang) * spd - 14f),
                    Color = col,
                    Size = size * (0.7f + (float)_fxRng.NextDouble() * 0.65f),
                    Life = life * (0.65f + (float)_fxRng.NextDouble() * 0.5f),
                    MaxLife = life,
                    Rise = rise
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
                        SpawnBurst(p + new Vector2(0, -8), new Color(1f, 0.72f, 0.34f), 4, 62f, 2.8f, 0.32f);
                        if (ev.Value >= 18f && _animTime - _lastDmgTextTime > 0.10f)
                        {
                            _lastDmgTextTime = _animTime;
                            bool crit = ev.Value >= 38f;
                            SpawnFloatingText(p + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 18f, -24f),
                                crit ? $"-{(int)ev.Value}!" : $"-{(int)ev.Value}",
                                crit ? new Color(1f, 0.38f, 0.24f) : new Color(1f, 0.86f, 0.52f),
                                crit ? 0.95f : 0.70f, crit ? 19 : 14);
                        }
                        break;
                    case SimEventKind.AttackMelee:
                        SpawnBurst(p + new Vector2(0, -8), new Color(1f, 0.90f, 0.58f), 5, 80f, 2.4f, 0.25f);
                        break;
                    case SimEventKind.AttackMagic:
                        SpawnBurst(p + new Vector2(0, -10), ev.Text == "HEAL" ? new Color(0.42f, 1f, 0.74f) : new Color(0.48f, 0.88f, 1f), 6, 56f, 2.8f, 0.38f);
                        break;
                    case SimEventKind.GatherChop:
                        SpawnBurst(p + new Vector2(0, -6), new Color(0.66f, 0.44f, 0.20f), 4, 58f, 2.6f, 0.38f);
                        break;
                    case SimEventKind.GatherMine:
                        SpawnBurst(p + new Vector2(0, -6), new Color(1f, 0.86f, 0.28f), 5, 68f, 2.5f, 0.36f);
                        break;
                    case SimEventKind.BuildHammer:
                        SpawnBurst(p + new Vector2(0, -8), new Color(0.98f, 0.84f, 0.44f), 4, 62f, 2.6f, 0.34f);
                        break;
                    case SimEventKind.TowerFired:
                        SpawnBurst(p, new Color(1f, 0.78f, 0.28f), 7, 74f, 3.2f, 0.30f);
                        break;
                    case SimEventKind.ResourceDeposit:
                        bool isTimber = ev.Text.EndsWith('T');
                        Color rc = isTimber ? new Color(0.55f, 0.92f, 0.45f) : new Color(1f, 0.84f, 0.35f);
                        SpawnFloatingText(p + new Vector2(0, -20), ev.Text, rc, 1.15f);
                        SpawnBurst(p + new Vector2(0, -10), rc, 5, 44f, 2.5f, 0.48f);
                        break;
                    case SimEventKind.Heal:
                        SpawnFloatingText(p + new Vector2(0, -18), ev.Text, new Color(0.42f, 1f, 0.72f), 0.95f);
                        SpawnBurst(p + new Vector2(0, -10), new Color(0.42f, 1f, 0.74f), 6, 36f, 3.0f, 0.56f, rise: true);
                        break;
                    case SimEventKind.UnitEvolved:
                    case SimEventKind.Promoted:
                    case SimEventKind.UpgradeComplete:
                    case SimEventKind.CommanderOrder:
                        SpawnFloatingText(p + new Vector2(0, -32), ev.Text, new Color(1f, 0.9f, 0.48f), 1.55f, 17);
                        SpawnBurst(p + new Vector2(0, -10), new Color(1f, 0.86f, 0.36f), 14, 88f, 3.8f, 0.68f);
                        _spellRings.Add(new SpellRingFx { Pos = p, MaxRadius = 72f, Color = new Color(1f, 0.86f, 0.34f), Life = 0.52f, MaxLife = 0.52f });
                        break;
                    case SimEventKind.HeroAscended:
                    case SimEventKind.HeroLevelUp:
                        SpawnFloatingText(p + new Vector2(0, -38), ev.Text, new Color(1f, 0.94f, 0.45f), 1.85f, 19);
                        SpawnBurst(p + new Vector2(0, -12), new Color(1f, 0.88f, 0.30f), 22, 115f, 4.4f, 0.85f);
                        _spellRings.Add(new SpellRingFx { Pos = p, MaxRadius = 120f, Color = new Color(1f, 0.88f, 0.32f), Life = 0.70f, MaxLife = 0.70f });
                        _pillars.Add(new LightPillarFx { Pos = p, Color = new Color(1f, 0.88f, 0.36f), Width = 48f, Life = 1.0f, MaxLife = 1.0f });
                        break;
                    case SimEventKind.HeroAbilityCast:
                        bool isUlt = ev.Text.Contains("ULT");
                        SpawnFloatingText(p + new Vector2(0, -36), ev.Text, isUlt ? new Color(1f, 0.86f, 0.32f) : new Color(0.75f, 0.94f, 1f), isUlt ? 1.65f : 1.35f, isUlt ? 20 : 16);
                        _spellRings.Add(new SpellRingFx { Pos = p, MaxRadius = Math.Max(80f, ev.Value), Color = isUlt ? new Color(1f, 0.72f, 0.24f) : new Color(0.45f, 0.88f, 1f), Life = isUlt ? 0.75f : 0.55f, MaxLife = isUlt ? 0.75f : 0.55f });
                        SpawnBurst(p, isUlt ? new Color(1f, 0.76f, 0.28f) : new Color(0.55f, 0.92f, 1f), isUlt ? 26 : 14, isUlt ? 150f : 120f, isUlt ? 4.4f : 3.6f, 0.62f);
                        if (isUlt) _pillars.Add(new LightPillarFx { Pos = p, Color = new Color(1f, 0.78f, 0.32f), Width = 62f, Life = 0.85f, MaxLife = 0.85f });
                        break;
                    case SimEventKind.RelicCollected:
                        SpawnFloatingText(p + new Vector2(0, -34), ev.Text, new Color(1f, 0.84f, 0.28f), 1.75f, 17);
                        SpawnBurst(p, new Color(1f, 0.88f, 0.36f), 16, 95f, 3.8f, 0.72f);
                        _pillars.Add(new LightPillarFx { Pos = p, Color = new Color(1f, 0.88f, 0.30f), Width = 32f, Life = 0.65f, MaxLife = 0.65f });
                        break;
                    case SimEventKind.BuildingComplete:
                        SpawnFloatingText(p + new Vector2(0, -34), ev.Text, new Color(1f, 0.9f, 0.48f), 1.55f, 17);
                        SpawnBurst(p + new Vector2(0, -4), new Color(0.92f, 0.82f, 0.54f), 18, 92f, 4.4f, 0.72f);
                        _spellRings.Add(new SpellRingFx { Pos = p, MaxRadius = 110f, Color = new Color(1f, 0.86f, 0.36f), Life = 0.60f, MaxLife = 0.60f });
                        break;
                    case SimEventKind.BuildingDestroyed:
                        {
                            float wTiles = 2f, hTiles = 2f;
                            var parts = ev.Text.Split('x');
                            if (parts.Length == 2 && float.TryParse(parts[0], out float wt) && float.TryParse(parts[1], out float ht))
                            { wTiles = wt; hTiles = ht; }
                            _ruins.Add(new BuildingRuinAnim
                            {
                                Pos = p,
                                Size = new Vector2(wTiles * WorldMap.TileSize, hTiles * WorldMap.TileSize),
                                Life = 1.4f,
                                MaxLife = 1.4f
                            });
                            SpawnBurst(p, new Color(0.28f, 0.25f, 0.22f, 0.92f), 26, 120f, 8.5f, 1.25f, rise: true);
                            SpawnBurst(p, new Color(1f, 0.52f, 0.16f), 18, 135f, 4.8f, 0.65f);
                            break;
                        }
                    case SimEventKind.UnitDied:
                        SpawnBurst(p + new Vector2(0, -6), new Color(0.88f, 0.32f, 0.28f), 10, 74f, 3.4f, 0.52f);
                        SpawnCorpseFromEvent(p, ev.Faction, ev.Text);
                        break;
                }
            }
        }

        private void SpawnCorpseFromEvent(Vector2 pos, FactionId faction, string meta)
        {
            if (_spriteLayer == null || _corpses.Count > 24) return;
            UnitType ut = UnitType.Footman;
            OfficerRank rank = OfficerRank.Soldier;
            HeroLineage lineage = HeroLineage.None;
            float facing = 0f;
            if (!string.IsNullOrEmpty(meta))
            {
                var p = meta.Split('|');
                if (p.Length >= 4)
                {
                    if (int.TryParse(p[0], out int ui)) ut = (UnitType)ui;
                    if (int.TryParse(p[1], out int ri)) rank = (OfficerRank)ri;
                    if (int.TryParse(p[2], out int li)) lineage = (HeroLineage)li;
                    if (float.TryParse(p[3], out float parsedFacing)) facing = parsedFacing;
                }
            }

            Texture2D? tex = SpriteVault.ForCorpse(ut, rank, lineage);
            if (tex == null) return;
            ShaderMaterial? mat = SpriteVault.FantasySpriteShader != null
                ? new ShaderMaterial { Shader = SpriteVault.FantasySpriteShader }
                : null;
            if (mat != null)
            {
                mat.SetShaderParameter("u_sway_amp", 0f);
                mat.SetShaderParameter("u_breath_amp", 0f);
                mat.SetShaderParameter("u_hit_flash", 0.55f);
                mat.SetShaderParameter("u_dissolve", 0f);
                ApplyFactionShaderParams(mat, faction, false, Colors.White);
            }

            float size = lineage != HeroLineage.None ? 76f : (rank != OfficerRank.Soldier ? 70f : 58f);
            float baseScale = size / Math.Max(1, tex.GetWidth());
            float fallSign = MathF.Cos(facing) < 0f ? 1f : -1f;
            var sp = new Sprite2D
            {
                Texture = tex,
                Material = mat,
                Position = pos + new Vector2(0, 6f),
                Offset = new Vector2(0, -tex.GetHeight() * 0.24f),
                Scale = Vector2.One * baseScale,
                FlipH = MathF.Cos(facing) < -0.1f,
                TextureFilter = TextureFilterEnum.Linear,
                ZIndex = -1
            };
            _spriteLayer.AddChild(sp);
            _corpses.Add(new CorpseAnim
            {
                Sprite = sp,
                Mat = mat,
                StartPos = pos + new Vector2(0, 6f),
                KnockDir = new Vector2(-MathF.Cos(facing), -MathF.Sin(facing)) * 18f,
                FallSign = fallSign,
                BaseScale = baseScale
            });
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta;
            _animTime += dt;

            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                _floats[i].Life -= dt;
                _floats[i].Position += new Vector2(0f, -30f * dt);
                if (_floats[i].Life <= 0f) _floats.RemoveAt(i);
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var pt = _particles[i];
                pt.Life -= dt;
                if (pt.Life <= 0f) { _particles.RemoveAt(i); continue; }
                pt.Pos += pt.Vel * dt;
                if (!pt.Rise) pt.Vel *= MathF.Exp(-3.4f * dt);
                _particles[i] = pt;
            }

            for (int i = _spellRings.Count - 1; i >= 0; i--)
            {
                var sr = _spellRings[i];
                sr.Life -= dt;
                if (sr.Life <= 0f) _spellRings.RemoveAt(i);
                else _spellRings[i] = sr;
            }

            for (int i = _commandPings.Count - 1; i >= 0; i--)
            {
                var cp = _commandPings[i];
                cp.Life -= dt;
                if (cp.Life <= 0f) _commandPings.RemoveAt(i);
                else _commandPings[i] = cp;
            }

            for (int i = _pillars.Count - 1; i >= 0; i--)
            {
                var lp = _pillars[i];
                lp.Life -= dt;
                if (lp.Life <= 0f) _pillars.RemoveAt(i);
                else _pillars[i] = lp;
            }

            for (int i = _ruins.Count - 1; i >= 0; i--)
            {
                var rn = _ruins[i];
                rn.Life -= dt;
                if (rn.Life <= 0f) _ruins.RemoveAt(i);
                else _ruins[i] = rn;
            }

            for (int i = _corpses.Count - 1; i >= 0; i--)
            {
                var c = _corpses[i];
                c.Age += dt;
                if (c.Age >= CorpseAnim.Duration)
                {
                    c.Sprite.QueueFree();
                    _corpses.RemoveAt(i);
                    continue;
                }
                float t = c.Age / CorpseAnim.Duration;
                float fallT = Math.Clamp(t / 0.42f, 0f, 1f);
                float easeFall = 1f - MathF.Pow(1f - fallT, 3f);
                c.Sprite.Position = c.StartPos + c.KnockDir * easeFall + new Vector2(0, easeFall * 6f);
                c.Sprite.Rotation = c.FallSign * easeFall * 1.36f; // ~78 deg collapse
                c.Sprite.Scale = new Vector2(c.BaseScale * (1f + easeFall * 0.08f), c.BaseScale * (1f - easeFall * 0.24f));
                if (c.Mat != null)
                {
                    c.Mat.SetShaderParameter("u_hit_flash", Math.Max(0f, 0.55f - t * 2.2f));
                    float dissolve = t > 0.48f ? Math.Clamp((t - 0.48f) / 0.52f, 0f, 1f) : 0f;
                    c.Mat.SetShaderParameter("u_dissolve", dissolve);
                }
            }

            if (_world != null && _dayNightMod != null)
            {
                float nf = _world.NightFactor;
                Color dayCol = new(1.0f, 0.99f, 0.96f);
                Color nightCol = new(0.60f, 0.66f, 0.88f);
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
                EmitAmbientBuildingParticles(dt);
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
                bool retreating = u.State == UnitState.Retreating;
                if (!moving && !working) continue;

                float t = _unitAmbientTimers.TryGetValue(u.Id, out float prev) ? prev - dt : 0.1f;
                if (t > 0f) { _unitAmbientTimers[u.Id] = t; continue; }

                Vector2 p = new(u.Position.X, u.Position.Y);
                if (moving)
                {
                    _unitAmbientTimers[u.Id] = retreating ? 0.18f : 0.32f;
                    Vector2 back = new(-MathF.Cos(u.FacingAngle), -MathF.Sin(u.FacingAngle));
                    SpawnBurst(p + back * 8f + new Vector2(0, 8), new Color(0.66f, 0.56f, 0.40f, 0.65f), retreating ? 2 : 1, 22f, 2.8f, 0.40f);
                }
                else if (u.State == UnitState.Gathering && u.TargetTile.HasValue)
                {
                    _unitAmbientTimers[u.Id] = 0.45f;
                    Color chip = _world.Map.GetTile(u.TargetTile.Value.X, u.TargetTile.Value.Y) == TileKind.Forest
                        ? new Color(0.64f, 0.42f, 0.20f)
                        : new Color(1.0f, 0.86f, 0.30f);
                    SpawnBurst(p + new Vector2(MathF.Cos(u.FacingAngle) * 14f, -4f), chip, 2, 48f, 2.4f, 0.36f);
                }
                else if (u.State == UnitState.Building)
                {
                    _unitAmbientTimers[u.Id] = 0.46f;
                    SpawnBurst(p + new Vector2(MathF.Cos(u.FacingAngle) * 12f, -4f), new Color(0.96f, 0.82f, 0.46f), 2, 52f, 2.3f, 0.34f);
                }
            }
        }

        private void EmitAmbientBuildingParticles(float dt)
        {
            if (_world == null) return;
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Faction != FactionId.Player && !IsTileExplored(b.TileOrigin.X + 1, b.TileOrigin.Y + 1)) continue;

                float t = _buildingSmokeTimers.TryGetValue(b.Id, out float prev) ? prev - dt : 0.2f;
                if (t > 0f) { _buildingSmokeTimers[b.Id] = t; continue; }

                Vector2 c = new(b.Center.X, b.Center.Y);
                if (!b.IsConstructed)
                {
                    _buildingSmokeTimers[b.Id] = 0.42f;
                    SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 44f, 8f), new Color(0.82f, 0.74f, 0.58f, 0.55f), 2, 28f, 4.2f, 0.65f, rise: true);
                    continue;
                }

                // Damaged building smoke & flames
                if (b.HpRatio < 0.55f)
                {
                    _buildingSmokeTimers[b.Id] = b.HpRatio < 0.28f ? 0.16f : 0.28f;
                    SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 32f, -12f), new Color(0.18f, 0.18f, 0.20f, 0.72f), 2, 42f, 6.2f, 0.95f, rise: true);
                    if (b.HpRatio < 0.28f)
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 28f, -6f), new Color(1f, 0.48f, 0.12f, 0.92f), 2, 48f, 4.2f, 0.45f, rise: true);
                    continue;
                }

                switch (b.Type)
                {
                    case BuildingType.Keep:
                        _buildingSmokeTimers[b.Id] = 0.48f;
                        SpawnBurst(c + new Vector2(-26f, -54f), new Color(0.82f, 0.84f, 0.88f, 0.42f), 1, 28f, 5.2f, 1.15f, rise: true);
                        break;
                    case BuildingType.Hovel:
                        _buildingSmokeTimers[b.Id] = 0.55f;
                        SpawnBurst(c + new Vector2(18f, -34f), new Color(0.84f, 0.84f, 0.88f, 0.42f), 1, 24f, 4.2f, 1.05f, rise: true);
                        break;
                    case BuildingType.LumberMill:
                        _buildingSmokeTimers[b.Id] = 0.36f;
                        SpawnBurst(c + new Vector2(26f, 6f), new Color(0.84f, 0.66f, 0.36f, 0.85f), 2, 42f, 2.2f, 0.42f);
                        break;
                    case BuildingType.Blacksmith:
                        _buildingSmokeTimers[b.Id] = b.WorkPulseTimer > 0f ? 0.16f : 0.30f;
                        SpawnBurst(c + new Vector2(-14f, -38f), new Color(0.32f, 0.28f, 0.28f, 0.50f), 1, 36f, 5.2f, 1.05f, rise: true);
                        SpawnBurst(c + new Vector2(8f, -2f), new Color(1f, 0.62f, 0.18f, 0.92f), b.WorkPulseTimer > 0f ? 3 : 1, 56f, 2.5f, 0.45f, rise: true);
                        break;
                    case BuildingType.Barracks:
                        _buildingSmokeTimers[b.Id] = b.ActiveTraineeIds.Count > 0 ? 0.24f : 0.95f;
                        if (b.ActiveTraineeIds.Count > 0)
                            SpawnBurst(c + new Vector2(0, -10f), new Color(1f, 0.86f, 0.40f), 2, 54f, 2.4f, 0.36f);
                        break;
                    case BuildingType.ArcaneSanctum:
                        _buildingSmokeTimers[b.Id] = b.ActiveTraineeIds.Count > 0 ? 0.18f : 0.34f;
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 32f, -14f), new Color(0.45f, 0.92f, 1f, 0.85f), 1, 36f, 2.8f, 0.78f, rise: true);
                        break;
                    case BuildingType.Watchtower:
                        _buildingSmokeTimers[b.Id] = 0.26f;
                        SpawnBurst(c + new Vector2(0, -40f), new Color(1f, 0.58f, 0.16f, 0.85f), 1, 44f, 2.6f, 0.52f, rise: true);
                        break;
                    case BuildingType.AltarOfLords:
                        _buildingSmokeTimers[b.Id] = 0.22f;
                        float ang = _animTime * 2.4f + b.Id;
                        SpawnBurst(c + new Vector2(MathF.Cos(ang) * 28f, -16f + MathF.Sin(ang) * 14f), new Color(1f, 0.86f, 0.32f, 0.92f), 1, 34f, 3.0f, 0.72f, rise: true);
                        break;
                    default:
                        _buildingSmokeTimers[b.Id] = 0.8f;
                        break;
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
                _buildingSmokeTimers.Remove(id);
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
                float recoilY = b.Type == BuildingType.Watchtower && b.FireAnimTimer > 0f
                    ? MathF.Sin((b.FireAnimTimer / 0.35f) * MathF.PI) * 3.5f : 0f;
                float workSquash = b.WorkPulseTimer > 0f ? MathF.Sin((b.WorkPulseTimer / 0.50f) * MathF.PI) * 0.032f : 0f;
                float baseScale = targetW / Math.Max(1, tex.GetWidth());

                sp.Position = new Vector2(b.Center.X, b.Center.Y + b.HeightTiles * WorldMap.TileSize * 0.14f + recoilY);
                sp.Offset = new Vector2(0, -tex.GetHeight() * 0.12f);
                sp.Scale = new Vector2(baseScale * (1f + workSquash), baseScale * (1f - workSquash));

                var bm = _buildingMats[b.Id];
                if (bm != null)
                {
                    bm.SetShaderParameter("u_time", _animTime + b.Id * 0.7f);
                    bm.SetShaderParameter("u_sway_amp", b.Type == BuildingType.Keep ? 0.008f : 0.003f);
                    bm.SetShaderParameter("u_breath_amp", b.ActiveTraineeIds.Count > 0 ? 0.008f : 0.0f);
                    bm.SetShaderParameter("u_bank", 0f);
                    bm.SetShaderParameter("u_walk_amp", 0f);
                    bm.SetShaderParameter("u_action_swing", 0f);
                    bm.SetShaderParameter("u_dissolve", 0f);
                    bm.SetShaderParameter("u_hit_flash", b.HitFlashTimer > 0f ? Math.Clamp(b.HitFlashTimer / 0.14f, 0f, 1f) : 0f);
                    bm.SetShaderParameter("u_build_pct", b.BuildRatio);
                    bool emissive = b.Type is BuildingType.ArcaneSanctum or BuildingType.Watchtower or BuildingType.AltarOfLords or BuildingType.Blacksmith;
                    Color eCol = b.Type switch
                    {
                        BuildingType.Watchtower => new Color(1f, 0.62f, 0.20f),
                        BuildingType.Blacksmith => new Color(1f, 0.44f, 0.14f),
                        BuildingType.AltarOfLords => new Color(1f, 0.86f, 0.32f),
                        _ => new Color(0.45f, 0.88f, 1f)
                    };
                    ApplyFactionShaderParams(bm, b.Faction, emissive, eCol);
                }
            }

            // 2. Units (full 8-direction + all-action choreography)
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
                _unitAmbientTimers.Remove(id);
            }

            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive) continue;

                float dirX = MathF.Cos(u.FacingAngle);
                float dirY = MathF.Sin(u.FacingAngle);
                bool facingNorth = dirY < -0.32f;
                bool inAction = u.AttackAnimTimer > 0.04f || u.CastAnimTimer > 0.04f || u.State == UnitState.Gathering || u.State == UnitState.Building;

                Texture2D? tex = SpriteVault.ForUnitDirectional(u, facingNorth, inAction);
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
                bool retreating = u.State == UnitState.Retreating;
                sp.FlipH = dirX < -0.12f;

                // 8-direction octant perspective yaw banking & subtle depth taper
                float absX = MathF.Abs(dirX);
                float bankMag = absX < 0.35f ? 0.0f : (absX > 0.80f ? 0.55f : 0.28f);
                float bank = dirX < 0f ? -bankMag : bankMag;
                float dirScaleY = facingNorth ? 0.96f : (dirY > 0.35f ? 1.03f : 1.0f);

                float hop = moving ? MathF.Abs(MathF.Sin(u.AnimPhase)) * (retreating ? 6.8f : 5.4f) : 0f;
                float tilt = moving ? MathF.Sin(u.AnimPhase) * (retreating ? 0.13f : 0.09f) : 0f;
                float squash = moving ? MathF.Sin(u.AnimPhase * 2f) * 0.048f : MathF.Sin(_animTime * 2.8f + u.Id) * 0.02f;
                float actionSwing = 0f;

                Vector2 lunge = Vector2.Zero;
                if (u.AttackAnimTimer > 0f)
                {
                    float norm = Math.Clamp(u.AttackAnimTimer / 0.28f, 0f, 1f);
                    float parity = u.AttackSwingParity == 0 ? 1f : -1f;
                    if (norm > 0.65f)
                    {
                        // Phase 1: Windup pull-back
                        float wu = (norm - 0.65f) / 0.35f;
                        lunge = new Vector2(-dirX, -dirY) * (wu * 4.5f);
                        actionSwing = -0.75f * parity * wu * (sp.FlipH ? -1f : 1f);
                        tilt -= (sp.FlipH ? -1f : 1f) * wu * 0.14f;
                    }
                    else
                    {
                        // Phase 2: Strike lunge forward
                        float st = MathF.Sin((norm / 0.65f) * MathF.PI);
                        lunge = new Vector2(dirX, dirY) * (st * 11f);
                        actionSwing = 1.0f * parity * st * (sp.FlipH ? -1f : 1f);
                        tilt += (sp.FlipH ? -1f : 1f) * st * 0.25f;
                    }
                }
                else if (u.CastAnimTimer > 0f)
                {
                    float castP = MathF.Sin(Math.Clamp(u.CastAnimTimer / 0.50f, 0f, 1f) * MathF.PI);
                    hop += castP * 6.5f;
                    actionSwing = castP * 0.45f * MathF.Sin(_animTime * 12f);
                }
                else if (u.State == UnitState.Gathering || u.State == UnitState.Building)
                {
                    float sw = MathF.Sin(_animTime * 9.5f + u.Id);
                    actionSwing = sw * 0.65f * (sp.FlipH ? -1f : 1f);
                    tilt += (sp.FlipH ? -1f : 1f) * sw * 0.14f;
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
                sp.Scale = new Vector2(baseScale * (1f - squash * 0.5f), baseScale * (1f + squash) * dirScaleY);

                var um = _unitMats[u.Id];
                if (um != null)
                {
                    um.SetShaderParameter("u_time", _animTime + u.Id * 0.43f);
                    um.SetShaderParameter("u_sway_amp", u.IsLieutenant ? 0.015f : 0.008f);
                    um.SetShaderParameter("u_breath_amp", 0.018f);
                    um.SetShaderParameter("u_bank", bank);
                    um.SetShaderParameter("u_walk_phase", u.AnimPhase);
                    um.SetShaderParameter("u_walk_amp", moving ? (retreating ? 0.042f : 0.032f) : 0.0f);
                    um.SetShaderParameter("u_action_swing", actionSwing);
                    um.SetShaderParameter("u_hit_flash", u.HitFlashTimer > 0f ? Math.Clamp(u.HitFlashTimer / 0.14f, 0f, 1f) : 0f);
                    um.SetShaderParameter("u_heal_flash", u.HealFlashTimer > 0f ? Math.Clamp(u.HealFlashTimer / 0.45f, 0f, 1f) : 0f);
                    um.SetShaderParameter("u_build_pct", 1.0f);
                    um.SetShaderParameter("u_dissolve", 0f);
                    ApplyFactionShaderParams(um, u.Faction,
                        u.Type == UnitType.Acolyte || u.IsHero || u.BuffTimer > 0f || u.CastAnimTimer > 0f,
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
                                float foam = 0f;
                                if (!waterN) foam = Math.Max(foam, 1f - fy * 3.8f);
                                if (!waterS) foam = Math.Max(foam, 1f - (1f - fy) * 3.8f);
                                if (!waterW) foam = Math.Max(foam, 1f - fx * 3.8f);
                                if (!waterE) foam = Math.Max(foam, 1f - (1f - fx) * 3.8f);
                                if (foam > 0f) { r += 0.26f * foam; g += 0.34f * foam; b += 0.36f * foam; }
                            }

                            int ix = tx * pxPerTile + px;
                            int iy = ty * pxPerTile + py;
                            float sub = (((ix * 1973) ^ (iy * 9277)) & 63) / 63f;
                            float grain = (sub - 0.5f) * 0.032f;
                            if (kind == TileKind.Grass && h2 > 0.72f && px >= 8 && px <= 11 && py >= 9 && py <= 11) { grain += 0.05f; g += 0.03f; }
                            if (kind == TileKind.Dirt && h2 > 0.78f && px >= 6 && px <= 8 && py >= 12 && py <= 14) grain -= 0.055f;
                            if (kind == TileKind.Stone && (px == 0 || py == 0 || px == pxPerTile - 1)) grain -= 0.055f;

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
                for (int tx = 0; tx < map.Width; tx++)
                {
                    float v = map.GetFog(tx, ty) switch { FogState.Visible => 1.0f, FogState.Explored => 0.45f, _ => 0.0f };
                    _fogImage.SetPixel(tx, ty, new Color(v, v, v, 1f));
                }
            _fogTex.Update(_fogImage);
        }

        public override void _Draw()
        {
            if (_world == null) return;
            var map = _world.Map;
            if (_terrainTex != null) DrawTextureRect(_terrainTex, new Rect2(0, 0, map.WorldWidth, map.WorldHeight), false);
            DrawTerrainProps(map);
            DrawSquadZones();

            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Faction != FactionId.Player && !IsTileExplored(b.TileOrigin.X + 1, b.TileOrigin.Y + 1)) continue;
                DrawBuildingBase(b, drawFallbackArt: SpriteVault.ForBuilding(b.Type) == null);
            }

            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside) continue;
                Int2 t = map.WorldToTile(u.Position);
                if (u.Faction != FactionId.Player && map.GetFog(t.X, t.Y) != FogState.Visible) continue;
                DrawUnitBase(u);
            }
        }

        private void DrawTopFxOverlay(CanvasItem ci)
        {
            if (_world == null) return;

            // 1. Building overlays (living animated attachments, scaffolding, progress, HP, rally)
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Faction != FactionId.Player && !IsTileExplored(b.TileOrigin.X + 1, b.TileOrigin.Y + 1)) continue;
                DrawBuildingOverlay(ci, b);
            }

            // 2. Unit overlays (slash arcs, bow glints, cast sigils, banners, crowns, HP)
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside) continue;
                Int2 t = _world.Map.WorldToTile(u.Position);
                if (u.Faction != FactionId.Player && _world.Map.GetFog(t.X, t.Y) != FogState.Visible) continue;
                DrawUnitOverlay(ci, u);
            }

            // 3. Projectiles with trails
            for (int i = 0; i < _world.Projectiles.Count; i++) DrawProjectile(ci, _world.Projectiles[i]);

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
                if (chestTex != null) ci.DrawTextureRect(chestTex, new Rect2(rp - new Vector2(19f, 19f), new Vector2(38f, 38f)), false);
                else { ci.DrawRect(new Rect2(rp - new Vector2(11, 8), new Vector2(22, 16)), new Color(0.56f, 0.34f, 0.14f)); ci.DrawRect(new Rect2(rp - new Vector2(11, 8), new Vector2(22, 16)), new Color(1f, 0.84f, 0.30f), false, 2.5f); }
            }

            // 5. Building collapse rubble animations
            for (int i = 0; i < _ruins.Count; i++)
            {
                var rn = _ruins[i];
                float a = Math.Clamp(rn.Life / rn.MaxLife, 0f, 1f);
                ci.DrawRect(new Rect2(rn.Pos - rn.Size * 0.42f, rn.Size * 0.84f), new Color(0.22f, 0.20f, 0.18f, a * 0.72f));
                ci.DrawArc(rn.Pos, rn.Size.X * (0.4f + (1f - a) * 0.5f), 0, Mathf.Tau, 28, new Color(1f, 0.56f, 0.18f, a * 0.65f), 4f * a);
            }

            // 6. Sacred golden light pillars (Ascension / LevelUp / Ult / Relic)
            for (int i = 0; i < _pillars.Count; i++)
            {
                var lp = _pillars[i];
                float a = Math.Clamp(lp.Life / lp.MaxLife, 0f, 1f);
                float w = lp.Width * (0.55f + 0.45f * a);
                ci.DrawRect(new Rect2(lp.Pos.X - w * 0.5f, lp.Pos.Y - 260f, w, 268f), new Color(lp.Color.R, lp.Color.G, lp.Color.B, a * 0.36f));
                ci.DrawRect(new Rect2(lp.Pos.X - w * 0.22f, lp.Pos.Y - 260f, w * 0.44f, 268f), new Color(1f, 0.98f, 0.82f, a * 0.52f));
            }

            // 7. Expanding Spell AoE rings
            for (int i = 0; i < _spellRings.Count; i++)
            {
                var sr = _spellRings[i];
                float t = 1f - Math.Clamp(sr.Life / Math.Max(0.05f, sr.MaxLife), 0f, 1f);
                float r = sr.MaxRadius * (0.25f + 0.75f * t);
                ci.DrawArc(sr.Pos, r, 0, Mathf.Tau, 40, new Color(sr.Color.R, sr.Color.G, sr.Color.B, (1f - t) * 0.9f), 5f * (1f - t) + 1f);
            }

            // 8. Tap Command Ground Pings
            for (int i = 0; i < _commandPings.Count; i++)
            {
                var cp = _commandPings[i];
                float t = 1f - Math.Clamp(cp.Life / cp.MaxLife, 0f, 1f);
                float rOuter = 44f * (1f - t * 0.65f);
                float rInner = 8f + t * 28f;
                ci.DrawArc(cp.Pos, rOuter, 0, Mathf.Tau, 24, new Color(cp.Color.R, cp.Color.G, cp.Color.B, (1f - t) * 0.92f), 3.0f);
                ci.DrawArc(cp.Pos, rInner, 0, Mathf.Tau, 20, new Color(1f, 1f, 1f, (1f - t) * 0.68f), 2.0f);
            }

            // 9. Particles
            for (int i = 0; i < _particles.Count; i++)
            {
                var pt = _particles[i];
                float a = Math.Clamp(pt.Life / Math.Max(0.05f, pt.MaxLife), 0f, 1f);
                ci.DrawCircle(pt.Pos, pt.Size * (pt.Rise ? (1f + (1f - a) * 0.75f) : (0.4f + 0.6f * a)),
                    new Color(pt.Color.R, pt.Color.G, pt.Color.B, a * pt.Color.A));
            }

            // 10. Animated Building placement ghost
            if (PlacingBuildingType.HasValue) DrawBuildingGhost(ci, PlacingBuildingType.Value);

            // 11. Pending zone order reticle
            if (PendingZoneOrder.HasValue)
            {
                Color c = PendingZoneOrder.Value switch
                {
                    SquadOrderType.HoldZone => new Color(0.32f, 0.85f, 1f, 0.85f),
                    SquadOrderType.HuntArea => new Color(1f, 0.72f, 0.25f, 0.85f),
                    SquadOrderType.AttackTarget => new Color(1f, 0.34f, 0.32f, 0.85f),
                    _ => new Color(0.95f, 0.85f, 0.38f, 0.85f)
                };
                float p = 1f + MathF.Sin(_animTime * 6f) * 0.03f;
                ci.DrawArc(CursorWorldPos, 220f * p, 0, Mathf.Tau, 48, new Color(c.R, c.G, c.B, 0.50f), 2.8f);
                ci.DrawCircle(CursorWorldPos, 10f, c);
            }

            // 12. Floating combat/resource texts
            if (_fontBold != null)
            {
                for (int i = 0; i < _floats.Count; i++)
                {
                    var ft = _floats[i];
                    float a = Math.Clamp(ft.Life / Math.Max(0.1f, ft.MaxLife), 0f, 1f);
                    ci.DrawString(_fontBold, ft.Position + new Vector2(-17, 1), ft.Text, HorizontalAlignment.Left, -1, ft.FontSize, new Color(0f, 0f, 0f, a * 0.85f));
                    ci.DrawString(_fontBold, ft.Position + new Vector2(-18, 0), ft.Text, HorizontalAlignment.Left, -1, ft.FontSize, new Color(ft.Color.R, ft.Color.G, ft.Color.B, a));
                }
            }
        }

        private bool IsTileExplored(int tx, int ty) => _world != null && _world.Map.GetFog(tx, ty) != FogState.Unexplored;

        private void DrawTerrainProps(WorldMap map)
        {
            float ts = WorldMap.TileSize;
            bool hasPineTex = SpriteVault.PropPineCluster != null;
            bool hasOreTex = SpriteVault.PropOreVein != null;

            for (int ty = 0; ty < map.Height; ty++)
                for (int tx = 0; tx < map.Width; tx++)
                {
                    TileKind kind = map.GetTile(tx, ty);
                    if (kind != TileKind.Forest && kind != TileKind.OreVein && kind != TileKind.Water) continue;
                    Vector2 c = new((tx + 0.5f) * ts, (ty + 0.5f) * ts);
                    if (kind == TileKind.Forest && hasPineTex)
                        VisualCraft.DrawDropShadow(this, c + new Vector2(4, 10), 34f, 16f, 0.48f);
                    else if (kind == TileKind.OreVein && hasOreTex)
                    {
                        VisualCraft.DrawDropShadow(this, c + new Vector2(3, 10), 30f, 14f, 0.52f);
                        float shimmer = 0.20f + 0.12f * MathF.Sin(_animTime * 2.8f + tx * 1.9f + ty);
                        VisualCraft.DrawSoftGlow(this, c + new Vector2(0, -4), 34f, new Color(1f, 0.84f, 0.30f, shimmer));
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
                    DrawString(_fontBold, zc + new Vector2(-56, -sq.ZoneRadius + 20), glyph, HorizontalAlignment.Left, -1, 14, new Color(col.R, col.G, col.B, isSel ? 1f : 0.65f));
                }
            }
        }

        private void DrawBuildingBase(BuildingEntity b, bool drawFallbackArt)
        {
            float w = b.WidthTiles * WorldMap.TileSize;
            float h = b.HeightTiles * WorldMap.TileSize;
            Vector2 tl = new(b.TileOrigin.X * WorldMap.TileSize + 3, b.TileOrigin.Y * WorldMap.TileSize + 3);
            Rect2 rect = new(tl, new Vector2(w - 6, h - 6));
            float nf = _world?.NightFactor ?? 0f;
            float nightBoost = 1f + nf * 0.75f;

            VisualCraft.DrawDropShadow(this, new Vector2(b.Center.X + 4, b.Center.Y + h * 0.28f), w * 0.62f, h * 0.40f, 0.54f);
            Vector2 c = new(b.Center.X, b.Center.Y);
            if (b.Type == BuildingType.AltarOfLords)
                VisualCraft.DrawSoftGlow(this, c + new Vector2(0, -4), 126f, new Color(1f, 0.78f, 0.28f, (0.34f + 0.09f * MathF.Sin(_animTime * 4.2f + b.Id)) * nightBoost));
            else if (b.Type == BuildingType.Blacksmith)
                VisualCraft.DrawSoftGlow(this, c + new Vector2(0, 2), 96f, new Color(1f, 0.44f, 0.14f, (0.30f + 0.12f * MathF.Sin(_animTime * (b.WorkPulseTimer > 0f ? 14f : 7.5f) + b.Id)) * nightBoost));
            else if (b.Type == BuildingType.ArcaneSanctum)
                VisualCraft.DrawSoftGlow(this, c + new Vector2(0, -6), 114f, new Color(0.38f, 0.78f, 1f, (0.32f + 0.10f * MathF.Sin(_animTime * (b.ActiveTraineeIds.Count > 0 ? 7f : 3.5f))) * nightBoost));
            else if (b.Type == BuildingType.Watchtower)
            {
                VisualCraft.DrawSoftGlow(this, c + new Vector2(0, -14), 90f, new Color(1f, 0.56f, 0.16f, (0.28f + 0.10f * MathF.Sin(_animTime * 9f + b.Id)) * nightBoost));
                if (nf > 0.25f)
                {
                    float sw = _animTime * 0.7f + b.Id;
                    Vector2 beam = c + new Vector2(MathF.Cos(sw), MathF.Sin(sw)) * 120f;
                    DrawLine(c + new Vector2(0, -18), beam, new Color(1f, 0.88f, 0.56f, nf * 0.22f), 26f);
                }
            }
            else if (b.Type == BuildingType.Keep && b.IsConstructed)
                VisualCraft.DrawSoftGlow(this, c + new Vector2(0, 22), 86f, new Color(1f, 0.74f, 0.26f, (0.22f + 0.06f * MathF.Sin(_animTime * 8f)) * nightBoost));
            else if (b.Type == BuildingType.Hovel && b.IsConstructed)
                VisualCraft.DrawSoftGlow(this, c + new Vector2(0, 12), 58f, new Color(1f, 0.76f, 0.28f, 0.20f * nightBoost));

            if (b.Id == SelectedBuildingId)
            {
                float pulse = 0.68f + 0.32f * MathF.Sin(_animTime * 5.0f);
                float pad = 4f + MathF.Sin(_animTime * 5.0f) * 2f;
                DrawRect(new Rect2(rect.Position - new Vector2(pad, pad), rect.Size + new Vector2(pad * 2f, pad * 2f)),
                    new Color(1f, 0.88f, 0.34f, pulse), false, 3.5f);
            }

            if (drawFallbackArt)
            {
                DrawRect(rect, b.IsConstructed ? new Color(0.32f, 0.34f, 0.40f) : new Color(0.20f, 0.22f, 0.26f));
                DrawRect(rect, new Color(0.10f, 0.10f, 0.13f), false, 2.5f);
            }
        }

        private void DrawBuildingOverlay(CanvasItem ci, BuildingEntity b)
        {
            float w = b.WidthTiles * WorldMap.TileSize;
            float h = b.HeightTiles * WorldMap.TileSize;
            Vector2 tl = new(b.TileOrigin.X * WorldMap.TileSize + 3, b.TileOrigin.Y * WorldMap.TileSize + 3);
            Rect2 rect = new(tl, new Vector2(w - 6, h - 6));
            Vector2 c = new(b.Center.X, b.Center.Y);

            // Animated wooden construction scaffolding when building
            if (!b.IsConstructed)
            {
                Color beam = new(0.76f, 0.56f, 0.26f, 0.82f);
                ci.DrawRect(rect, new Color(0.95f, 0.78f, 0.32f, 0.45f), false, 2f);
                ci.DrawLine(tl, new Vector2(rect.End.X, rect.End.Y), beam, 2.2f);
                ci.DrawLine(new Vector2(rect.End.X, tl.Y), new Vector2(tl.X, rect.End.Y), beam, 2.2f);
                // Vertical scaffold poles
                ci.DrawLine(tl, tl + new Vector2(0, -14), beam, 3f);
                ci.DrawLine(new Vector2(rect.End.X, tl.Y), new Vector2(rect.End.X, tl.Y - 14), beam, 3f);
            }
            else
            {
                // Per-building living overlay animations
                switch (b.Type)
                {
                    case BuildingType.Keep:
                        {
                            float fl = MathF.Sin(_animTime * 6.5f + b.Id) * 3.5f;
                            Vector2 flag = c + new Vector2(0, -76);
                            Color fc = b.Faction == FactionId.Player ? new Color(0.24f, 0.62f, 1f) : new Color(0.92f, 0.26f, 0.24f);
                            ci.DrawLine(flag + new Vector2(0, 16), flag, new Color(0.95f, 0.82f, 0.34f), 2f);
                            ci.DrawColoredPolygon(new[] { flag, flag + new Vector2(18, 4 + fl), flag + new Vector2(0, 11) }, fc);
                            if (b.TrainQueue.Count > 0)
                                ci.DrawArc(c, 58f, _animTime * 1.8f, _animTime * 1.8f + Mathf.Tau * 0.65f, 24, new Color(1f, 0.86f, 0.30f, 0.65f), 3f);
                            break;
                        }
                    case BuildingType.LumberMill:
                        {
                            Vector2 saw = c + new Vector2(30, 8);
                            float spin = _animTime * 5.2f;
                            ci.DrawCircle(saw, 10f, new Color(0.68f, 0.72f, 0.78f, 0.9f));
                            for (int k = 0; k < 6; k++)
                            {
                                float a = spin + k * Mathf.Tau / 6f;
                                ci.DrawLine(saw, saw + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 12.5f, new Color(0.92f, 0.95f, 1f), 2f);
                            }
                            break;
                        }
                    case BuildingType.ArcaneSanctum:
                        {
                            float spd = b.ActiveTraineeIds.Count > 0 ? 2.4f : 0.9f;
                            ci.DrawArc(c + new Vector2(0, -16), 34f, _animTime * spd, _animTime * spd + 1.8f, 16, new Color(0.42f, 0.92f, 1f, 0.75f), 2.5f);
                            ci.DrawArc(c + new Vector2(0, -16), 34f, _animTime * spd + MathF.PI, _animTime * spd + MathF.PI + 1.8f, 16, new Color(0.42f, 0.92f, 1f, 0.75f), 2.5f);
                            ci.DrawArc(c + new Vector2(0, -16), 44f, -_animTime * spd * 0.7f, -_animTime * spd * 0.7f + 2.4f, 18, new Color(0.76f, 0.56f, 1f, 0.55f), 2f);
                            break;
                        }
                    case BuildingType.ArcheryRange:
                        if (b.ActiveTraineeIds.Count > 0)
                        {
                            float u = (_animTime * 1.4f + b.Id) % 1f;
                            Vector2 s = c + new Vector2(-42, 10);
                            Vector2 e = c + new Vector2(32, -8);
                            Vector2 pos = s.Lerp(e, u) + new Vector2(0, -MathF.Sin(u * MathF.PI) * 24f);
                            ci.DrawLine(pos - new Vector2(8, -2), pos + new Vector2(8, 2), new Color(1f, 0.92f, 0.62f, 0.9f), 2.2f);
                        }
                        break;
                    case BuildingType.Watchtower:
                        if (b.FireAnimTimer > 0f)
                        {
                            float mt = b.FireAnimTimer / 0.35f;
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -36), 36f * mt + 10f, new Color(1f, 0.80f, 0.30f, mt * 0.85f));
                        }
                        break;
                    case BuildingType.AltarOfLords:
                        {
                            float p = 0.7f + 0.3f * MathF.Sin(_animTime * 4.5f);
                            ci.DrawArc(c + new Vector2(0, -6), 42f, _animTime * 0.8f, _animTime * 0.8f + Mathf.Tau, 28, new Color(1f, 0.86f, 0.32f, 0.38f * p), 2.2f);
                            break;
                        }
                }
            }

            // Keep queue pips
            if (b.Type == BuildingType.Keep && b.Faction == FactionId.Player && b.TrainQueue.Count > 0)
                for (int q = 0; q < b.TrainQueue.Count; q++)
                {
                    Vector2 qp = new(tl.X + 12 + q * 16, tl.Y - 14);
                    ci.DrawCircle(qp, 6f, new Color(0.08f, 0.08f, 0.1f, 0.8f));
                    ci.DrawCircle(qp, 4.5f, q == 0 ? new Color(1f, 0.85f, 0.30f) : new Color(0.65f, 0.65f, 0.72f));
                }

            // Active training progress bar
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

            // HP / Build bar
            if (!b.IsConstructed || b.HpRatio < 0.99f || b.Id == SelectedBuildingId)
            {
                float ratio = b.IsConstructed ? b.HpRatio : b.BuildRatio;
                Color fill = b.IsConstructed ? (b.HpRatio > 0.5f ? new Color(0.32f, 0.86f, 0.36f) : new Color(0.96f, 0.38f, 0.24f)) : new Color(0.95f, 0.74f, 0.26f);
                Rect2 bar = new(tl.X, rect.End.Y + 4, rect.Size.X, 6);
                ci.DrawRect(bar, new Color(0.08f, 0.08f, 0.10f, 0.88f));
                ci.DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * ratio, 6)), fill);
            }

            // Animated rally point banner
            if (b.Id == SelectedBuildingId && b.Faction == FactionId.Player && (b.Type == BuildingType.Keep || b.Spec.EvolvesTo.HasValue))
            {
                Vector2 rp = new(b.RallyPoint.X, b.RallyPoint.Y);
                ci.DrawLine(c, rp, new Color(1f, 0.86f, 0.34f, 0.45f), 2f);
                ci.DrawLine(rp, rp + new Vector2(0, -24), new Color(0.94f, 0.82f, 0.46f), 2.5f);
                float fl = MathF.Sin(_animTime * 7f) * 2.5f;
                ci.DrawColoredPolygon(new[] { rp + new Vector2(0, -24), rp + new Vector2(16, -19 + fl), rp + new Vector2(0, -12) }, new Color(0.32f, 0.72f, 1f, 0.92f));
            }
        }

        private void DrawUnitBase(UnitEntity u)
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

            if (u.CastAnimTimer > 0f)
            {
                float cp = MathF.Sin(Math.Clamp(u.CastAnimTimer / 0.50f, 0f, 1f) * MathF.PI);
                VisualCraft.DrawSoftRing(this, p + new Vector2(0, 3), r + 18f + cp * 10f,
                    u.IsHero ? new Color(1f, 0.84f, 0.28f, cp * 0.85f) : new Color(0.38f, 0.95f, 0.90f, cp * 0.80f));
            }

            if (u.Type == UnitType.Acolyte) VisualCraft.DrawSoftGlow(this, p + new Vector2(0, -6), 28f, new Color(0.42f, 0.92f, 1f, 0.24f));
            if (u.HealFlashTimer > 0f) VisualCraft.DrawSoftGlow(this, p, r + 18f, new Color(0.32f, 1f, 0.68f, Math.Clamp(u.HealFlashTimer * 1.1f, 0f, 0.58f)));
            VisualCraft.DrawDropShadow(this, p + new Vector2(1, 8), r * 1.45f, r * 0.72f, 0.50f);
        }

        private void DrawUnitOverlay(CanvasItem ci, UnitEntity u)
        {
            Vector2 p = new(u.Position.X, u.Position.Y);
            float r = u.Spec.Radius;

            // Directional combat action FX (melee slash arc / bow release glint / cast flare)
            if (u.AttackAnimTimer > 0.06f)
            {
                float t = Math.Clamp((u.AttackAnimTimer - 0.06f) / 0.22f, 0f, 1f);
                if (!u.Spec.IsRanged && u.Type != UnitType.Peasant)
                {
                    ci.DrawArc(p, r + 16f, u.FacingAngle - 1.05f, u.FacingAngle + 1.05f, 14,
                        new Color(u.IsHero ? 1f : 0.94f, u.IsHero ? 0.84f : 0.96f, u.IsHero ? 0.34f : 0.78f, t * 0.95f), 4.2f * t + 1f);
                }
                else if (u.Type is UnitType.Archer or UnitType.Warden or UnitType.Spellbow)
                {
                    Vector2 tip = p + new Vector2(MathF.Cos(u.FacingAngle), MathF.Sin(u.FacingAngle)) * (r + 12f);
                    ci.DrawCircle(tip, 4.5f * t + 1f, new Color(1f, 0.96f, 0.72f, t * 0.88f));
                }
            }

            if (u.IsWorker && u.CarriedAmount > 0)
            {
                Color resCol = u.CarriedResourceKind == TileKind.Forest ? new Color(0.58f, 0.36f, 0.16f) : new Color(1f, 0.84f, 0.24f);
                ci.DrawCircle(p + new Vector2(r * 0.85f, -6), 5.5f, new Color(0.08f, 0.08f, 0.1f));
                ci.DrawCircle(p + new Vector2(r * 0.85f, -6), 4.2f, resCol);
            }

            if (u.IsHero)
            {
                Vector2 cp = p + new Vector2(0, -r - 36f);
                ci.DrawColoredPolygon(new[] { cp + new Vector2(-10, 6), cp + new Vector2(-8, -4), cp + new Vector2(-3, 1), cp + new Vector2(0, -7), cp + new Vector2(3, 1), cp + new Vector2(8, -4), cp + new Vector2(10, 6) },
                    new Color(1f, 0.86f, 0.28f));
                if (_fontBold != null)
                    ci.DrawString(_fontBold, p + new Vector2(-14, -r - 44f), $"LV.{u.HeroLevel}", HorizontalAlignment.Left, -1, 13, new Color(1f, 0.92f, 0.42f));
            }
            else if (u.IsLieutenant)
            {
                Vector2 poleBase = p + new Vector2(8, -8);
                Vector2 poleTop = poleBase + new Vector2(0, -28);
                ci.DrawLine(poleBase, poleTop, new Color(0.92f, 0.80f, 0.48f), 2.4f);
                Color sqCol = SquadColors[Math.Max(0, (_world?.GetSquad(u.SquadId)?.ColorIndex ?? 0)) % SquadColors.Length];
                float flutter = MathF.Sin(_animTime * 6.5f + u.Id) * 2.8f;
                ci.DrawColoredPolygon(new[] { poleTop, poleTop + new Vector2(17, 4 + flutter), poleTop + new Vector2(0, 12) }, sqCol);
            }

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
                    ci.DrawLine(pos - d * 18f, pos, new Color(isTower ? 1f : 0.95f, isTower ? 0.70f : 0.90f, isTower ? 0.28f : 0.72f, 0.38f), isTower ? 4f : 3f);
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
            float pulse = 0.55f + 0.16f * MathF.Sin(_animTime * 6f);
            Color tint = valid ? new Color(0.48f, 1f, 0.62f, pulse) : new Color(1f, 0.38f, 0.34f, pulse);
            ci.DrawRect(rect, new Color(tint.R, tint.G, tint.B, 0.24f));
            ci.DrawRect(rect, tint, false, 3f);

            // Tile footprint grid lines
            for (int x = 1; x < spec.WidthTiles; x++)
                ci.DrawLine(new Vector2(rect.Position.X + x * WorldMap.TileSize, rect.Position.Y), new Vector2(rect.Position.X + x * WorldMap.TileSize, rect.End.Y), new Color(tint.R, tint.G, tint.B, 0.40f), 1.5f);
            for (int y = 1; y < spec.HeightTiles; y++)
                ci.DrawLine(new Vector2(rect.Position.X, rect.Position.Y + y * WorldMap.TileSize), new Vector2(rect.End.X, rect.Position.Y + y * WorldMap.TileSize), new Color(tint.R, tint.G, tint.B, 0.40f), 1.5f);

            // Actual hand-painted building sprite ghost preview
            Texture2D? tex = SpriteVault.ForBuilding(type);
            if (tex != null)
            {
                float targetW = type switch { BuildingType.Keep => 200f, BuildingType.AltarOfLords => 194f, BuildingType.Barracks => 180f, BuildingType.ArcheryRange => 176f, BuildingType.ArcaneSanctum => 176f, BuildingType.Blacksmith => 142f, _ => 132f };
                float bob = MathF.Sin(_animTime * 4.5f) * 3f;
                Vector2 center = rect.GetCenter() + new Vector2(0, -10f + bob);
                float h = targetW * (tex.GetHeight() / (float)Math.Max(1, tex.GetWidth()));
                ci.DrawTextureRect(tex, new Rect2(center - new Vector2(targetW * 0.5f, h * 0.5f), new Vector2(targetW, h)), false, tint);
            }

            // Watchtower attack range preview
            if (spec.AttackRange > 0f)
                ci.DrawArc(rect.GetCenter(), spec.AttackRange, 0, Mathf.Tau, 48, new Color(1f, 0.86f, 0.36f, 0.48f), 2.5f);
        }
    }
}
